using System;
using System.IO;
using System.Reflection;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using ComputeSharp.BokehBlur.Processors;

#pragma warning disable CA1063

namespace ComputeSharp.Benchmark.Imaging;

/// <summary>
/// A <see langword="class"/> that benchmarks the image processors.
/// </summary>
[SimpleJob(RunStrategy.Monitoring)]
public class ImagingBenchmark : IDisposable
{
    /// <summary>
    /// The texture with the loaded image.
    /// </summary>
    private ReadWriteTexture2D<Rgba32, float4>? texture;

    /// <summary>
    /// Initial setup for a benchmarking session.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "Imaging", "city.jpg");

        this.texture = GraphicsDevice.GetDefault().LoadReadWriteTexture2D<Rgba32, float4>(path);

        Bokeh();
        Gaussian();
    }

    /// <inheritdoc/>
    [GlobalCleanup]
    public void Dispose()
    {
        this.texture!.Dispose();
    }

    /// <summary>
    /// Runs a bokeh blur effect.
    /// </summary>
    [Benchmark]
    public void Bokeh()
    {
        new HlslBokehBlurProcessor(80, 2).Apply(this.texture!);
    }

    /// <summary>
    /// Runs a gaussian blur effect.
    /// </summary>
    [Benchmark]
    public void Gaussian()
    {
        new HlslGaussianBlurProcessor(80).Apply(this.texture!);
    }
}