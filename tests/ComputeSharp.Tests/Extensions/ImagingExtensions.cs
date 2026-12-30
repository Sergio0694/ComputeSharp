using System;
using System.Runtime.InteropServices;
using ComputeSharp.Resources;
using ComputeSharp.Tests.Helpers;

namespace ComputeSharp.Tests.Extensions;

/// <summary>
/// A helper class for loading images into resources.
/// </summary>
internal static class ImagingExtensions
{
    /// <summary>
    /// Creates a new <see cref="Image"/> instance with the specified texture data.
    /// </summary>
    /// <typeparam name="T">The pixel format used in the texture.</typeparam>
    /// <param name="texture">The source <see cref="Texture2D{T}"/> instance to read data from.</param>
    /// <returns>An image with the data from the input texture.</returns>
    public static unsafe Image ToImage<T>(this Texture2D<T> texture)
        where T : unmanaged
    {
        byte[] pixels = new byte[texture.Width * texture.Height * sizeof(T)];

        texture.CopyTo(MemoryMarshal.Cast<byte, T>(pixels.AsSpan()));

        return new(pixels, texture.Width, texture.Height);
    }

    /// <summary>
    /// Creates a new <see cref="Image"/> instance with the specified texture data.
    /// </summary>
    /// <typeparam name="T">The pixel format used in the texture.</typeparam>
    /// <param name="texture">The source <see cref="Texture3D{T}"/> instance to read data from.</param>
    /// <param name="depth">The depth layer to read the image from.</param>
    /// <returns>An image with the data from the input texture at a specified depth layer.</returns>
    public static unsafe Image ToImage<T>(this Texture3D<T> texture, int depth)
        where T : unmanaged
    {
        byte[] pixels = new byte[texture.Width * texture.Height * sizeof(T)];

        texture.CopyTo(MemoryMarshal.Cast<byte, T>(pixels.AsSpan()), 0, 0, depth, texture.Width, texture.Height, 1);

        return new(pixels, texture.Width, texture.Height);
    }
}