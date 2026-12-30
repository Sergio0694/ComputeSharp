using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests.Helpers;

/// <summary>
/// An tolerant image comparer type, inspired from <see href="https://github.com/SixLabors/ImageSharp">ImageSharp</see>.
/// </summary>
internal static class TolerantImageComparer
{
    /// <summary>
    /// Asserts that two images are equal.
    /// </summary>
    /// <param name="expectedPath">The path to the reference image.</param>
    /// <param name="actualPath">The path to the expected image.</param>
    /// <param name="threshold">The allowed difference threshold for the normalized delta.</param>
    public static void AssertEqual(string expectedPath, string actualPath, float threshold)
    {
        AssertEqual(Image.LoadAsRgba32(expectedPath), Image.LoadAsRgba32(actualPath), threshold);
    }

    /// <summary>
    /// Asserts that two images are equal.
    /// </summary>
    /// <param name="expected">The reference image.</param>
    /// <param name="actual">The expected image (it must have the same pixel format as <paramref name="expected"/>).</param>
    /// <param name="threshold">The allowed difference threshold for the normalized delta.</param>
    public static void AssertEqual(Image expected, Image actual, float threshold)
    {
        if (expected.Width != actual.Width || expected.Height != actual.Height)
        {
            Assert.Fail($"The input images have different sizes: {expected.Width}x{expected.Height} and {actual.Width}x{actual.Height}");
        }

        Assert.AreEqual(expected.Stride, actual.Stride, "The input images have different pixel formats");

        int bytesPerPixel = actual.Stride / actual.Width;

        float totalDifference = 0F;

        List<string> differences = new(20);

        for (int i = 0; i < actual.Pixels.Length; i += bytesPerPixel)
        {
            ReadOnlySpan<byte> expectedPixel = expected.Pixels.AsSpan(i, bytesPerPixel);
            ReadOnlySpan<byte> actualPixel = actual.Pixels.AsSpan(i, bytesPerPixel);

            int difference = GetManhattanDistance(expectedPixel, actualPixel);

            if (difference > 0)
            {
                if (differences.Count < 20)
                {
                    int offsetY = Math.DivRem(i / bytesPerPixel, actual.Width, out int offsetX);

                    differences.Add($"[expected({string.Join(',', expectedPixel.ToArray())}), actual({string.Join(',', actualPixel.ToArray())}) @ ({offsetX},{offsetY})]");
                }

                totalDifference += difference;
            }
        }

        float normalizedDifference = totalDifference / (actual.Width * (float)actual.Height);

        normalizedDifference /= 4F * 65535F;

        if (normalizedDifference > threshold)
        {
            StringBuilder builder = new();

            _ = builder.AppendLine($"The input images don't match. Normalized delta: {normalizedDifference}%");
            _ = builder.AppendLine($"First {differences.Count} pixel deltas:");

            foreach (string difference in differences)
            {
                _ = builder.AppendLine(difference);
            }

            Assert.Fail(builder.ToString());
        }
    }

    /// <summary>
    /// Gets the Manhattan distance between two pixels.
    /// </summary>
    /// <param name="expected">The channels of the reference pixel.</param>
    /// <param name="actual">The channels of the expected pixel.</param>
    /// <returns>The sum of the absolute differences between all channels.</returns>
    private static int GetManhattanDistance(ReadOnlySpan<byte> expected, ReadOnlySpan<byte> actual)
    {
        int distance = 0;

        for (int i = 0; i < expected.Length; i++)
        {
            distance += Math.Abs(expected[i] - actual[i]);
        }

        return distance;
    }
}