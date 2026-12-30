using System;
using System.Runtime.CompilerServices;

namespace ComputeSharp.BokehBlur.Processors;

/// <summary>
/// Applies gaussian blur processing to a texture.
/// </summary>
/// <param name="radius">The radius value representing the size of the area to sample.</param>
public sealed partial class HlslGaussianBlurProcessor(int radius)
{
    /// <summary>
    /// The 1D kernel to apply.
    /// </summary>
    private readonly float[] kernel = CreateGaussianBlurKernel((radius * 2) + 1, radius / 3F);

    /// <summary>
    /// Creates a 1 dimensional Gaussian kernel using the Gaussian G(x) function.
    /// </summary>
    private static float[] CreateGaussianBlurKernel(int size, float weight)
    {
        float[] kernel = new float[size];
        ref float rKernel = ref kernel[0];

        float sum = 0F;
        float midpoint = (size - 1) / 2F;

        for (int i = 0; i < size; i++)
        {
            float x = i - midpoint;
            float gx = Gaussian(x, weight);
            sum += gx;
            Unsafe.Add(ref rKernel, i) = gx;
        }

        // Normalize kernel so that the sum of all weights equals 1
        for (int i = 0; i < size; i++)
        {
            Unsafe.Add(ref rKernel, i) /= sum;
        }

        return kernel;
    }

    /// <summary>
    /// Implementation of 1D Gaussian G(x) function.
    /// </summary>
    /// <param name="x">The x provided to G(x)</param>
    /// <param name="sigma">The spread of the blur.</param>
    /// <returns>The Gaussian G(x)</returns>
    private static float Gaussian(float x, float sigma)
    {
        const float Numerator = 1.0f;
        float denominator = (float)(Math.Sqrt(2 * Math.PI) * sigma);

        float exponentNumerator = -x * x;
        float exponentDenominator = 2 * sigma * sigma;

        float left = Numerator / denominator;
        float right = (float)Math.Exp(exponentNumerator / exponentDenominator);

        return left * right;
    }

    /// <summary>
    /// Applies the effect to a given texture, in place.
    /// </summary>
    /// <param name="texture">The texture to process.</param>
    public void Apply(ReadWriteTexture2D<Rgba32, float4> texture)
    {
        GraphicsDevice device = texture.GraphicsDevice;

        using ReadWriteTexture2D<Rgba32, float4> firstPassTexture = device.AllocateReadWriteTexture2D<Rgba32, float4>(texture.Width, texture.Height);
        using ReadOnlyBuffer<float> kernelBuffer = device.AllocateReadOnlyBuffer(this.kernel);
        using ComputeContext context = device.CreateComputeContext();

        context.For<VerticalConvolutionProcessor>(texture.Width, texture.Height, new(texture, firstPassTexture, kernelBuffer));
        context.Barrier(firstPassTexture);
        context.For<HorizontalConvolutionProcessor>(texture.Width, texture.Height, new(firstPassTexture, texture, kernelBuffer));
    }

    /// <summary>
    /// Kernel for the vertical convolution pass.
    /// </summary>
    [ThreadGroupSize(DefaultThreadGroupSizes.XY)]
    [GeneratedComputeShaderDescriptor]
    internal readonly partial struct VerticalConvolutionProcessor(
        IReadWriteNormalizedTexture2D<float4> source,
        IReadWriteNormalizedTexture2D<float4> target,
        ReadOnlyBuffer<float> kernel) : IComputeShader
    {
        /// <inheritdoc/>
        public void Execute()
        {
            float4 result = float4.Zero;
            int maxY = source.Height - 1;
            int maxX = source.Width - 1;
            int kernelLength = kernel.Length;
            int radiusY = kernelLength >> 1;

            for (int i = 0; i < kernelLength; i++)
            {
                int offsetY = Hlsl.Clamp(ThreadIds.Y + i - radiusY, 0, maxY);
                int offsetX = Hlsl.Clamp(ThreadIds.X, 0, maxX);
                float4 color = source[offsetX, offsetY];

                result += kernel[i] * color;
            }

            target[ThreadIds.XY] = result;
        }
    }

    /// <summary>
    /// Kernel for the horizontal convolution pass.
    /// </summary>
    [ThreadGroupSize(DefaultThreadGroupSizes.XY)]
    [GeneratedComputeShaderDescriptor]
    internal readonly partial struct HorizontalConvolutionProcessor(
        IReadWriteNormalizedTexture2D<float4> source,
        IReadWriteNormalizedTexture2D<float4> target,
        ReadOnlyBuffer<float> kernel) : IComputeShader
    {
        /// <inheritdoc/>
        public void Execute()
        {
            float4 result = float4.Zero;
            int maxY = source.Height - 1;
            int maxX = source.Width - 1;
            int kernelLength = kernel.Length;
            int radiusX = kernelLength >> 1;
            int offsetY = Hlsl.Clamp(ThreadIds.Y, 0, maxY);

            for (int i = 0; i < kernelLength; i++)
            {
                int offsetX = Hlsl.Clamp(ThreadIds.X + i - radiusX, 0, maxX);
                float4 color = source[offsetX, offsetY];

                result += kernel[i] * color;
            }

            target[ThreadIds.XY] = result;
        }
    }
}