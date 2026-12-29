using System.IO;
using System.Reflection;
using ComputeSharp.BokehBlur.Processors;
using ComputeSharp.Tests.Attributes;
using ComputeSharp.Tests.Extensions;
using ComputeSharp.Tests.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests;

[TestClass]
public class ImageProcessingTests
{
    [CombinatorialTestMethod]
    [AllDevices]
    public void BokehBlur(Device device)
    {
        // Early test to ensure the device is available. This saves time when running the
        // unit test if the target device is not available, as we skip the preprocessing.
        _ = device.Get();

        string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "Assets", "CityWith1920x1280Resizing.png");

        Image expected = BlurHelper.BokehBlur(Image.LoadAsRgba32(path), 40, 2);

        using ReadWriteTexture2D<Rgba32, float4> texture = device.Get().LoadReadWriteTexture2D<Rgba32, float4>(path);

        new HlslBokehBlurProcessor(40, 2).Apply(texture);

        TolerantImageComparer.AssertEqual(expected, texture.ToImage(), 0.000009f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    public void GaussianBlur(Device device)
    {
        _ = device.Get();

        string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "Assets", "CityWith1920x1280Resizing.png");

        Image expected = BlurHelper.GaussianBlur(Image.LoadAsRgba32(path), 90);

        using ReadWriteTexture2D<Rgba32, float4> texture = device.Get().LoadReadWriteTexture2D<Rgba32, float4>(path);

        new HlslGaussianBlurProcessor(90).Apply(texture);

        TolerantImageComparer.AssertEqual(expected, texture.ToImage(), 0.0000046f);
    }
}