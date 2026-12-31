using System;
using System.IO;
using System.Runtime.InteropServices;
using ComputeSharp.Resources;
using ComputeSharp.Tests.Attributes;
using ComputeSharp.Tests.Extensions;
using ComputeSharp.Tests.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests;

partial class Texture1DTests
{
    [CombinatorialTestMethod]
    [AllDevices]
    [Resource(typeof(ReadOnlyTexture1D<,>))]
    [Resource(typeof(ReadWriteTexture1D<,>))]
    [Data(typeof(Bgra32), typeof(float4))]
    [Data(typeof(R16), typeof(float))]
    [Data(typeof(R8), typeof(float))]
    [Data(typeof(Rg16), typeof(float2))]
    [Data(typeof(Rg32), typeof(float2))]
    [Data(typeof(Rgba32), typeof(float4))]
    [Data(typeof(Rgba64), typeof(float4))]
    public void Allocate_Uninitialized_Pixel_Ok(Device device, Type textureType, Type t, Type tPixel)
    {
        TestHelper.Run<AllocateUninitializedPixelTest>(t, tPixel, device, textureType);
    }

    private readonly struct AllocateUninitializedPixelTest : IPixelTypeTest
    {
        public static void Run<T, TPixel>(Device device, Type? textureType)
            where T : unmanaged, IPixel<T, TPixel>
            where TPixel : unmanaged
        {
            using Texture1D<T> texture = device.Get().AllocateTexture1D<T, TPixel>(textureType!, 128);

            Assert.IsNotNull(texture);
            Assert.AreEqual(128, texture.Width);
            Assert.AreSame(texture.GraphicsDevice, device.Get());

            if (textureType == typeof(ReadOnlyTexture1D<,>))
            {
                Assert.IsTrue(texture is ReadOnlyTexture1D<T, TPixel>);
            }
            else
            {
                Assert.IsTrue(texture is ReadWriteTexture1D<T, TPixel>);
            }
        }
    }

    [CombinatorialTestMethod]
    [AllDevices]
    public void SampleFromSourceTexture_ComputeShader(Device device)
    {
        _ = device.Get();

        string imagingPath = Path.Combine(AppContext.BaseDirectory, "Imaging");
        string assetsPath = Path.Combine(AppContext.BaseDirectory, "Assets");

        Image original = Image.LoadAsRgba32(Path.Combine(imagingPath, "city.jpg"));
        Image sampled = Image.LoadAsRgba32(Path.Combine(assetsPath, "CityAfter1024x1024Sampling.png"));

        Span<Rgba32> row = MemoryMarshal.Cast<byte, Rgba32>(original.Pixels.AsSpan(0, original.Stride));

        using ReadOnlyTexture1D<Rgba32, float4> source = device.Get().AllocateReadOnlyTexture1D<Rgba32, float4>(row);
        using ReadWriteTexture1D<Rgba32, float4> destination = device.Get().AllocateReadWriteTexture1D<Rgba32, float4>(sampled.Width);

        device.Get().For(sampled.Width, new SamplingComputeShader(source, destination));

        Rgba32[] processed = destination.ToArray();

        Image sampledRow = new(sampled.Pixels[..sampled.Stride], sampled.Width, 1);
        Image processedRow = new(MemoryMarshal.AsBytes(processed.AsSpan()).ToArray(), sampled.Width, 1);

        TolerantImageComparer.AssertEqual(sampledRow, processedRow, 0.0000017f);
    }

    [AutoConstructor]
    [ThreadGroupSize(DefaultThreadGroupSizes.X)]
    [GeneratedComputeShaderDescriptor]
    public readonly partial struct SamplingComputeShader : IComputeShader
    {
        public readonly IReadOnlyNormalizedTexture1D<float4> source;
        public readonly IReadWriteNormalizedTexture1D<float4> destination;

        public void Execute()
        {
            this.destination[ThreadIds.X] = this.source.Sample(ThreadIds.Normalized.X);
        }
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(Bgra32), typeof(float4))]
    [Data(typeof(R16), typeof(float))]
    [Data(typeof(R8), typeof(float))]
    [Data(typeof(Rg16), typeof(float2))]
    [Data(typeof(Rg32), typeof(float2))]
    [Data(typeof(Rgba32), typeof(float4))]
    [Data(typeof(Rgba64), typeof(float4))]
    public void AsReadOnly_MultipleCalls_SameInstance(Device device, Type t, Type tPixel)
    {
        TestHelper.Run<AsReadOnlyMultipleCallsTest>(t, tPixel, device);
    }

    private readonly struct AsReadOnlyMultipleCallsTest : IPixelTypeTest
    {
        public static void Run<T, TPixel>(Device device, Type? textureType)
            where T : unmanaged, IPixel<T, TPixel>
            where TPixel : unmanaged
        {
            using ReadWriteTexture1D<T, TPixel> texture = device.Get().AllocateReadWriteTexture1D<T, TPixel>(64);

            using ComputeContext context = device.Get().CreateComputeContext();

            context.Transition(texture, ResourceState.ReadOnly);

            IReadOnlyNormalizedTexture1D<TPixel> wrapper1 = texture.AsReadOnly();

            Assert.IsNotNull(wrapper1);

            IReadOnlyNormalizedTexture1D<TPixel> wrapper2 = texture.AsReadOnly();

            Assert.IsNotNull(wrapper2);
            Assert.AreSame(wrapper1, wrapper2);

            context.Transition(texture, ResourceState.ReadWrite);
        }
    }

    [CombinatorialTestMethod]
    [AllDevices]
    [Data(typeof(Bgra32), typeof(float4))]
    [Data(typeof(R16), typeof(float))]
    [Data(typeof(R8), typeof(float))]
    [Data(typeof(Rg16), typeof(float2))]
    [Data(typeof(Rg32), typeof(float2))]
    [Data(typeof(Rgba32), typeof(float4))]
    [Data(typeof(Rgba64), typeof(float4))]
    public void AsReadOnly_InvalidState_ThrowInvalidOperationException(Device device, Type t, Type tPixel)
    {
        TestHelper.Run<AsReadOnlyInvalidStateTest>(t, tPixel, device);
    }

    private readonly struct AsReadOnlyInvalidStateTest : IPixelTypeTest
    {
        public static void Run<T, TPixel>(Device device, Type? textureType)
            where T : unmanaged, IPixel<T, TPixel>
            where TPixel : unmanaged
        {
            using ReadWriteTexture1D<T, TPixel> texture = device.Get().AllocateReadWriteTexture1D<T, TPixel>(64);

            _ = Assert.ThrowsExactly<InvalidOperationException>(() =>
            {
                _ = texture.AsReadOnly();
            });
        }
    }
}