using System;
using System.IO;
using System.Runtime.InteropServices;
using ComputeSharp.Descriptors;
using ComputeSharp.Interop;
using ComputeSharp.SwapChain.Shaders;
using ComputeSharp.Tests.Attributes;
using ComputeSharp.Tests.Extensions;
using ComputeSharp.Tests.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests;

[TestClass]
public class ShadersTests
{
    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(HelloWorld))]
    [Data(typeof(SwapChain.Shaders.Compute.HelloWorld))]
    public void HelloWorld(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.HelloWorld(texture, 0),
            static texture => new HelloWorld(0),
            0.0000004f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(ColorfulInfinity))]
    [Data(typeof(SwapChain.Shaders.Compute.ColorfulInfinity))]
    public void ColorfulInfinity(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.ColorfulInfinity(texture, 0),
            static texture => new ColorfulInfinity(0),
            0.0000004f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(FourColorGradient))]
    [Data(typeof(SwapChain.Shaders.Compute.FourColorGradient))]
    public void FourColorGradient(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.FourColorGradient(texture, 0),
            static texture => new FourColorGradient(0),
            0.00021f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(FractalTiling))]
    [Data(typeof(SwapChain.Shaders.Compute.FractalTiling))]
    public void FractalTiling(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.FractalTiling(texture, 0),
            static texture => new FractalTiling(0),
            0.0000005f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(MengerJourney))]
    [Data(typeof(SwapChain.Shaders.Compute.MengerJourney))]
    public void MengerJourney(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.MengerJourney(texture, 0),
            static texture => new MengerJourney(0),
            0.000011f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(TwoTiledTruchet))]
    [Data(typeof(SwapChain.Shaders.Compute.TwoTiledTruchet))]
    public void TwoTiledTruchet(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.TwoTiledTruchet(texture, 0),
            static texture => new TwoTiledTruchet(0),
            0.00032f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(Octagrams))]
    [Data(typeof(SwapChain.Shaders.Compute.Octagrams))]
    public void Octagrams(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.Octagrams(texture, 0),
            static texture => new Octagrams(0),
            0.0000006f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(ProteanClouds))]
    [Data(typeof(SwapChain.Shaders.Compute.ProteanClouds))]
    public void ProteanClouds(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.ProteanClouds(texture, 0),
            static texture => new ProteanClouds(0),
            0.0000004f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(ExtrudedTruchetPattern))]
    [Data(typeof(SwapChain.Shaders.Compute.ExtrudedTruchetPattern))]
    public void ExtrudedTruchetPattern(Device device, Type shaderType)
    {
        ShaderInfo info = ReflectionServices.GetShaderInfo<SwapChain.Shaders.Compute.ExtrudedTruchetPattern>();

        Assert.IsFalse(info.RequiresDoublePrecisionSupport);

        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.ExtrudedTruchetPattern(texture, 0),
            static texture => new ExtrudedTruchetPattern(0),
            0.00011f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(PyramidPattern))]
    [Data(typeof(SwapChain.Shaders.Compute.PyramidPattern))]
    public void PyramidPattern(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.PyramidPattern(texture, 0),
            static texture => new PyramidPattern(0),
            0.00021f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(TriangleGridContouring))]
    [Data(typeof(SwapChain.Shaders.Compute.TriangleGridContouring))]
    public void TriangleGridContouring(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.TriangleGridContouring(texture, 0),
            static texture => new TriangleGridContouring(0),
            0.0006f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(ContouredLayers))]
    [Data(typeof(SwapChain.Shaders.Compute.ContouredLayers))]
    public void ContouredLayers(Device device, Type shaderType)
    {
        string filename = Path.Combine(AppContext.BaseDirectory, "Shaders", "Textures", "RustyMetal.png");

        using ReadOnlyTexture2D<Rgba32, float4> background = device.Get().LoadReadOnlyTexture2D<Rgba32, float4>(filename);

        RunAndCompareShader(
            device,
            shaderType,
            texture => new SwapChain.Shaders.Compute.ContouredLayers(texture, 0, background),
            texture => new ContouredLayers(0, background),
            0.000703f);
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(TerracedHills))]
    [Data(typeof(SwapChain.Shaders.Compute.TerracedHills))]
    public void TerracedHills(Device device, Type shaderType)
    {
        RunAndCompareShader(
            device,
            shaderType,
            static texture => new SwapChain.Shaders.Compute.TerracedHills(texture, 0),
            static texture => new TerracedHills(0),
            0.000026f);
    }

    /// <summary>
    /// Executes a given test for a specified shader.
    /// </summary>
    /// <typeparam name="TCompute">The type of compute shader to test.</typeparam>
    /// <typeparam name="TPixel">The type of pixel shader to test.</typeparam>
    /// <param name="device">The device to use.</param>
    /// <param name="shaderType">The type of shader being executed.</param>
    /// <param name="computeFactory">The factory of compute shaders.</param>
    /// <param name="pixelFactory">The factory of pixel shaders.</param>
    /// <param name="delta">The comparison delta.</param>
    private static void RunAndCompareShader<TCompute, TPixel>(
        Device device,
        Type shaderType,
        Func<ReadWriteTexture2D<Rgba32, float4>, TCompute> computeFactory,
        Func<ReadWriteTexture2D<Rgba32, float4>, TPixel> pixelFactory,
        float delta)
        where TCompute : struct, IComputeShader, IComputeShaderDescriptor<TCompute>
        where TPixel : struct, IComputeShader<float4>, IComputeShaderDescriptor<TPixel>
    {
        _ = device.Get();

        string expectedPath = Path.Combine(AppContext.BaseDirectory, "Assets", $"{shaderType.Name}.png");

        Image expected = Image.LoadAsRgba32(expectedPath);

        using ReadWriteTexture2D<Rgba32, float4> texture = device.Get().AllocateReadWriteTexture2D<Rgba32, float4>(expected.Width, expected.Height);

        if (typeof(IComputeShader).IsAssignableFrom(shaderType))
        {
            ShaderInfo info = ReflectionServices.GetShaderInfo<TCompute>();

            Assert.IsFalse(info.RequiresDoublePrecisionSupport);

            Assert.AreEqual(typeof(TCompute), shaderType);

            texture.GraphicsDevice.For(texture.Width, texture.Height, computeFactory(texture));
        }
        else
        {
            ShaderInfo info = ReflectionServices.GetShaderInfo<TPixel, float4>();

            Assert.IsFalse(info.RequiresDoublePrecisionSupport);

            Assert.AreEqual(typeof(TPixel), shaderType);

            texture.GraphicsDevice.ForEach(texture, pixelFactory(texture));
        }

        SaveAndCompareTexture(texture, expected, shaderType.Name, delta);
    }

    /// <summary>
    /// Saves the output of a shader to disk, and compares it with the expected image.
    /// </summary>
    /// <param name="texture">The texture with the shader output.</param>
    /// <param name="expected">The expected image.</param>
    /// <param name="shaderName">The name of the shader being tested.</param>
    /// <param name="delta">The comparison delta.</param>
    private static void SaveAndCompareTexture(ReadWriteTexture2D<Rgba32, float4> texture, Image expected, string shaderName, float delta)
    {
        string actualPath = Path.Combine(AppContext.BaseDirectory, "Shaders", $"{shaderName}.png");

        _ = Directory.CreateDirectory(Path.GetDirectoryName(actualPath)!);

        texture.Save(actualPath);

        Image actual = texture.ToImage();

        // Some shaders don't produce opaque pixels, but the reference images are opaque, so the alpha channel is ignored
        foreach (ref Rgba32 pixel in MemoryMarshal.Cast<byte, Rgba32>(actual.Pixels.AsSpan()))
        {
            pixel.A = byte.MaxValue;
        }

        TolerantImageComparer.AssertEqual(expected, actual, delta);
    }
}