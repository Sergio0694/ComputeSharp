using System;
using ComputeSharp.D2D1.Tests.Extensions;
using ComputeSharp.Tests.Helpers;
using TerraFX.Interop.Windows;

namespace ComputeSharp.D2D1.Tests.Helpers;

/// <summary>
/// A <see langword="class"/> with helpers to load and save images.
/// </summary>
internal static class ImageHelper
{
    /// <summary>
    /// Loads a <see cref="ReadOnlyMemory{T}"/> instance from a given path.
    /// </summary>
    /// <param name="filename">The path to load the image from.</param>
    /// <param name="width">The resulting image width.</param>
    /// <param name="height">The resulting image height.</param>
    /// <returns>The resulting <see cref="ReadOnlyMemory{T}"/> instance.</returns>
    public static ReadOnlyMemory<byte> LoadBitmapFromFile(string filename, out uint width, out uint height)
    {
        Image image = Image.LoadAsBgra32(filename);

        width = (uint)image.Width;
        height = (uint)image.Height;

        return image.Pixels;
    }

    /// <summary>
    /// Saves a given image buffer to a target path, as a PNG image.
    /// </summary>
    /// <param name="filename">The path to save the image to.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <param name="strideInBytes">The image stride in bytes.</param>
    /// <param name="buffer">The image pixel buffer.</param>
    public static unsafe void SaveBitmapToFile(string filename, uint width, uint height, uint strideInBytes, byte* buffer)
    {
        using ComPtr<IWICImagingFactory2> wicImagingFactory2 = default;
        using ComPtr<IWICStream> wicStream = default;
        using ComPtr<IWICBitmapEncoder> wicBitmapEncoder = default;
        using ComPtr<IWICBitmapFrameEncode> wicBitmapFrameEncode = default;

        Guid wicImagingFactory2Clsid = CLSID.CLSID_WICImagingFactory2;

        Windows.CoCreateInstance(
            rclsid: &wicImagingFactory2Clsid,
            pUnkOuter: null,
            dwClsContext: (uint)CLSCTX.CLSCTX_INPROC_SERVER,
            riid: Windows.__uuidof<IWICImagingFactory2>(),
            ppv: (void**)wicImagingFactory2.GetAddressOf()).Assert();

        wicImagingFactory2.Get()->CreateStream(wicStream.GetAddressOf()).Assert();

        fixed (char* p = filename)
        {
            wicStream.Get()->InitializeFromFilename(p, Windows.GENERIC_WRITE).Assert();
        }

        Guid containerFormat = GUID.GUID_ContainerFormatPng;

        wicImagingFactory2.Get()->CreateEncoder(&containerFormat, null, wicBitmapEncoder.GetAddressOf()).Assert();

        wicBitmapEncoder.Get()->Initialize((IStream*)wicStream.Get(), WICBitmapEncoderCacheOption.WICBitmapEncoderNoCache).Assert();
        wicBitmapEncoder.Get()->CreateNewFrame(wicBitmapFrameEncode.GetAddressOf(), null).Assert();

        // The buffers from D2D use premultiplied alpha, but the reference images store the same raw values as if they
        // were using straight alpha. So the same is done here, to avoid WIC doing any conversions on the pixel values.
        Guid pixelFormat = GUID.GUID_WICPixelFormat32bppBGRA;

        wicBitmapFrameEncode.Get()->Initialize(null).Assert();
        wicBitmapFrameEncode.Get()->SetSize(width, height).Assert();
        wicBitmapFrameEncode.Get()->SetPixelFormat(&pixelFormat).Assert();
        wicBitmapFrameEncode.Get()->WritePixels(height, strideInBytes, strideInBytes * height, buffer).Assert();
        wicBitmapFrameEncode.Get()->Commit().Assert();
        wicBitmapEncoder.Get()->Commit().Assert();
    }
}