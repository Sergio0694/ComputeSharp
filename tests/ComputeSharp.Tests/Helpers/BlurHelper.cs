using System;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

namespace ComputeSharp.Tests.Helpers;

/// <summary>
/// A helper with reference CPU implementations of blur effects, used to validate the results of the GPU ones.
/// </summary>
/// <remarks>
/// This intentionally doesn't share any code with the GPU effects, so that issues there can't also affect the expected results.
/// </remarks>
internal static class BlurHelper
{
    /// <summary>
    /// The parameters of each complex component, for bokeh blur kernels with 1, 2 and 3 components.
    /// </summary>
    /// <remarks>See <see href="https://github.com/mikepound/convolve"/>.</remarks>
    private static readonly (double ExponentReal, double ExponentImaginary, double WeightReal, double WeightImaginary)[][] BokehParameters =
    [
        [
            (0.862325, 1.624835, 0.767583, 1.862321)
        ],
        [
            (0.886528, 5.268909, 0.411259, -0.548794),
            (1.960518, 1.558213, 0.513282, 4.56111)
        ],
        [
            (2.17649, 5.043495, 1.621035, -2.105439),
            (1.019306, 9.027613, -0.28086, -0.162882),
            (2.81511, 1.597273, -0.366471, 10.300301)
        ]
    ];

    /// <summary>
    /// Applies a gaussian blur to an image.
    /// </summary>
    /// <param name="image">The source image, with 4 channels per pixel.</param>
    /// <param name="radius">The blur radius (the sigma value is a third of this).</param>
    /// <returns>The blurred image.</returns>
    public static Image GaussianBlur(Image image, int radius)
    {
        double sigma = radius / 3.0;
        double[] weights = [.. Enumerable.Range(-radius, (radius * 2) + 1).Select(x => Math.Exp(-(x * x) / (2 * sigma * sigma)))];
        double sum = weights.Sum();
        float[] kernel = [.. weights.Select(weight => (float)(weight / sum))];

        Vector4[] pixels = LoadPixels(image);

        pixels = ConvolveVertically(pixels, image.Width, image.Height, kernel);
        pixels = ConvolveHorizontally(pixels, image.Width, image.Height, kernel);

        return CreateImage(pixels, image.Width, image.Height);
    }

    /// <summary>
    /// Applies a bokeh blur to an image, with a gamma exposure of 3.
    /// </summary>
    /// <param name="image">The source image, with 4 channels per pixel (the last one being alpha).</param>
    /// <param name="radius">The blur radius.</param>
    /// <param name="componentsCount">The number of complex components used to approximate the 2D kernel.</param>
    /// <returns>The blurred image.</returns>
    public static Image BokehBlur(Image image, int radius, int componentsCount)
    {
        (double ExponentReal, double ExponentImaginary, double WeightReal, double WeightImaginary)[] parameters = BokehParameters[componentsCount - 1];
        double scale = componentsCount == 1 ? 1.4 : 1.2;

        // Each complex component is a 1D kernel in the form e^((-a + bi) * x^2)
        Complex[][] kernels = [.. parameters.Select(p => Enumerable.Range(-radius, (radius * 2) + 1).Select(x =>
        {
            double position = x * scale / radius;

            return Complex.Exp(new Complex(-p.ExponentReal, p.ExponentImaginary) * position * position);
        }).ToArray())];

        // The sum of all values in a separable 2D kernel is just the square of the sum of the values in the 1D kernel
        double total = parameters.Zip(kernels, (p, kernel) =>
        {
            Complex sum = kernel.Aggregate(Complex.Add);
            Complex sumSquared = sum * sum;

            return (p.WeightReal * sumSquared.Real) + (p.WeightImaginary * sumSquared.Imaginary);
        }).Sum();

        double normalization = 1 / Math.Sqrt(total);

        Vector4[] source = [.. LoadPixels(image).Select(ApplyGamma)];
        Vector4[] result = new Vector4[source.Length];

        foreach (((_, _, double weightReal, double weightImaginary), Complex[] kernel) in parameters.Zip(kernels))
        {
            float[] kernelReal = [.. kernel.Select(value => (float)(value.Real * normalization))];
            float[] kernelImaginary = [.. kernel.Select(value => (float)(value.Imaginary * normalization))];

            Vector4[] real = ConvolveVertically(source, image.Width, image.Height, kernelReal);
            Vector4[] imaginary = ConvolveVertically(source, image.Width, image.Height, kernelImaginary);

            // Only the weighted sum of the real and imaginary parts of the final result is needed. So rather than computing the two
            // separately, the weights can be moved into the kernels, by expanding the complex products and grouping by each input.
            float[] weightedKernelForReal = [.. kernelReal.Zip(kernelImaginary, (r, i) => (float)((weightReal * r) + (weightImaginary * i)))];
            float[] weightedKernelForImaginary = [.. kernelReal.Zip(kernelImaginary, (r, i) => (float)((weightImaginary * r) - (weightReal * i)))];

            real = ConvolveHorizontally(real, image.Width, image.Height, weightedKernelForReal);
            imaginary = ConvolveHorizontally(imaginary, image.Width, image.Height, weightedKernelForImaginary);

            for (int i = 0; i < result.Length; i++)
            {
                result[i] += real[i] + imaginary[i];
            }
        }

        return CreateImage([.. result.Select(ApplyInverseGamma)], image.Width, image.Height);
    }

    /// <summary>
    /// Applies the gamma exposure to a pixel.
    /// </summary>
    /// <param name="pixel">The input pixel.</param>
    /// <returns>The resulting pixel.</returns>
    /// <remarks>
    /// The result is rounded to 8 bits per channel, as <c>HlslBokehBlurProcessor</c> also stores it in an RGBA32 texture. This
    /// has a visible effect on dark areas, so not doing the same here would require using a much higher comparison threshold.
    /// </remarks>
    private static Vector4 ApplyGamma(Vector4 pixel)
    {
        Vector4 result = (pixel * pixel * pixel) with { W = pixel.W };

        return Vector4.Round(result * byte.MaxValue) / byte.MaxValue;
    }

    /// <summary>
    /// Applies the inverse gamma exposure to a pixel.
    /// </summary>
    /// <param name="pixel">The input pixel.</param>
    /// <returns>The resulting pixel.</returns>
    private static Vector4 ApplyInverseGamma(Vector4 pixel)
    {
        pixel = Vector4.Max(pixel, Vector4.Zero);

        return new(MathF.Cbrt(pixel.X), MathF.Cbrt(pixel.Y), MathF.Cbrt(pixel.Z), pixel.W);
    }

    /// <summary>
    /// Applies a 1D convolution along the vertical axis, clamping coordinates to the image edges.
    /// </summary>
    /// <param name="source">The source pixels.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <param name="kernel">The kernel to apply.</param>
    /// <returns>The resulting pixels.</returns>
    private static Vector4[] ConvolveVertically(Vector4[] source, int width, int height, float[] kernel)
    {
        Vector4[] result = new Vector4[source.Length];

        _ = Parallel.For(0, height, y =>
        {
            Span<Vector4> resultRow = result.AsSpan(y * width, width);

            for (int i = 0; i < kernel.Length; i++)
            {
                int offsetY = Math.Clamp(y + i - (kernel.Length / 2), 0, height - 1);
                ReadOnlySpan<Vector4> sourceRow = source.AsSpan(offsetY * width, width);

                for (int x = 0; x < width; x++)
                {
                    resultRow[x] += kernel[i] * sourceRow[x];
                }
            }
        });

        return result;
    }

    /// <summary>
    /// Applies a 1D convolution along the horizontal axis, clamping coordinates to the image edges.
    /// </summary>
    /// <param name="source">The source pixels.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <param name="kernel">The kernel to apply.</param>
    /// <returns>The resulting pixels.</returns>
    private static Vector4[] ConvolveHorizontally(Vector4[] source, int width, int height, float[] kernel)
    {
        Vector4[] result = new Vector4[source.Length];

        _ = Parallel.For(0, height, y =>
        {
            Span<Vector4> resultRow = result.AsSpan(y * width, width);
            ReadOnlySpan<Vector4> sourceRow = source.AsSpan(y * width, width);

            for (int x = 0; x < width; x++)
            {
                for (int i = 0; i < kernel.Length; i++)
                {
                    int offsetX = Math.Clamp(x + i - (kernel.Length / 2), 0, width - 1);

                    resultRow[x] += kernel[i] * sourceRow[offsetX];
                }
            }
        });

        return result;
    }

    /// <summary>
    /// Loads the normalized pixels from an image.
    /// </summary>
    /// <param name="image">The source image, with 4 channels per pixel.</param>
    /// <returns>The normalized pixels.</returns>
    private static Vector4[] LoadPixels(Image image)
    {
        Vector4[] pixels = new Vector4[image.Width * image.Height];

        for (int i = 0; i < pixels.Length; i++)
        {
            ReadOnlySpan<byte> pixel = image.Pixels.AsSpan(i * 4, 4);

            pixels[i] = new Vector4(pixel[0], pixel[1], pixel[2], pixel[3]) / byte.MaxValue;
        }

        return pixels;
    }

    /// <summary>
    /// Creates an image from a set of normalized pixels.
    /// </summary>
    /// <param name="pixels">The normalized pixels.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>The resulting image.</returns>
    private static Image CreateImage(Vector4[] pixels, int width, int height)
    {
        byte[] bytes = new byte[pixels.Length * 4];

        for (int i = 0; i < pixels.Length; i++)
        {
            Vector4 pixel = Vector4.Round(Vector4.Clamp(pixels[i], Vector4.Zero, Vector4.One) * byte.MaxValue);

            for (int j = 0; j < 4; j++)
            {
                bytes[(i * 4) + j] = (byte)pixel[j];
            }
        }

        return new(bytes, width, height);
    }
}