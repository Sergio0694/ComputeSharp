using System;
using TerraFX.Interop.Windows;

namespace ComputeSharp.Tests.Helpers;

/// <summary>
/// A simple in-memory image with 8 bits per channel, which can be loaded from a file using the WIC APIs.
/// </summary>
/// <param name="pixels">The raw pixel data, with no padding between rows.</param>
/// <param name="width">The image width.</param>
/// <param name="height">The image height.</param>
internal sealed class Image(byte[] pixels, int width, int height)
{
    /// <summary>
    /// Gets the raw pixel data, with no padding between rows.
    /// </summary>
    public byte[] Pixels { get; } = pixels;

    /// <summary>
    /// Gets the image width.
    /// </summary>
    public int Width { get; } = width;

    /// <summary>
    /// Gets the image height.
    /// </summary>
    public int Height { get; } = height;

    /// <summary>
    /// Gets the size in bytes of each row.
    /// </summary>
    public int Stride => Pixels.Length / Height;

    /// <summary>
    /// Loads an image from a specified file, in the BGRA32 format.
    /// </summary>
    /// <param name="filename">The path of the image file to load.</param>
    /// <returns>The resulting <see cref="Image"/> instance.</returns>
    public static Image LoadAsBgra32(string filename)
    {
        return Load(filename, GUID.GUID_WICPixelFormat32bppBGRA, 4);
    }

    /// <summary>
    /// Loads an image from a specified file, in the RGBA32 format.
    /// </summary>
    /// <param name="filename">The path of the image file to load.</param>
    /// <returns>The resulting <see cref="Image"/> instance.</returns>
    public static Image LoadAsRgba32(string filename)
    {
        return Load(filename, GUID.GUID_WICPixelFormat32bppRGBA, 4);
    }

    /// <summary>
    /// Loads an image from a specified file, in the R8 (grayscale) format.
    /// </summary>
    /// <param name="filename">The path of the image file to load.</param>
    /// <returns>The resulting <see cref="Image"/> instance.</returns>
    public static Image LoadAsR8(string filename)
    {
        return Load(filename, GUID.GUID_WICPixelFormat8bppGray, 1);
    }

    /// <summary>
    /// Loads an image from a specified file, in a given format.
    /// </summary>
    /// <param name="filename">The path of the image file to load.</param>
    /// <param name="pixelFormat">The WIC pixel format to convert the image to.</param>
    /// <param name="bytesPerPixel">The number of bytes per pixel for <paramref name="pixelFormat"/>.</param>
    /// <returns>The resulting <see cref="Image"/> instance.</returns>
    private static unsafe Image Load(string filename, Guid pixelFormat, int bytesPerPixel)
    {
        using ComPtr<IWICImagingFactory2> wicImagingFactory2 = default;
        using ComPtr<IWICBitmapDecoder> wicBitmapDecoder = default;
        using ComPtr<IWICBitmapFrameDecode> wicBitmapFrameDecode = default;
        using ComPtr<IWICBitmapSource> wicBitmapSource = default;

        Guid wicImagingFactory2Clsid = CLSID.CLSID_WICImagingFactory2;

        Windows.ThrowIfFailed(Windows.CoCreateInstance(
            rclsid: &wicImagingFactory2Clsid,
            pUnkOuter: null,
            dwClsContext: (uint)CLSCTX.CLSCTX_INPROC_SERVER,
            riid: Windows.__uuidof<IWICImagingFactory2>(),
            ppv: (void**)wicImagingFactory2.GetAddressOf()));

        fixed (char* p = filename)
        {
            Windows.ThrowIfFailed(wicImagingFactory2.Get()->CreateDecoderFromFilename(
                wzFilename: p,
                pguidVendor: null,
                dwDesiredAccess: Windows.GENERIC_READ,
                metadataOptions: WICDecodeOptions.WICDecodeMetadataCacheOnDemand,
                ppIDecoder: wicBitmapDecoder.GetAddressOf()));
        }

        Windows.ThrowIfFailed(wicBitmapDecoder.Get()->GetFrame(0, wicBitmapFrameDecode.GetAddressOf()));
        Windows.ThrowIfFailed(Windows.WICConvertBitmapSource(&pixelFormat, (IWICBitmapSource*)wicBitmapFrameDecode.Get(), wicBitmapSource.GetAddressOf()));

        uint width;
        uint height;

        Windows.ThrowIfFailed(wicBitmapSource.Get()->GetSize(&width, &height));

        uint stride = width * (uint)bytesPerPixel;
        byte[] pixels = new byte[stride * height];

        fixed (byte* p = pixels)
        {
            Windows.ThrowIfFailed(wicBitmapSource.Get()->CopyPixels(null, stride, (uint)pixels.Length, p));
        }

        return new(pixels, (int)width, (int)height);
    }
}