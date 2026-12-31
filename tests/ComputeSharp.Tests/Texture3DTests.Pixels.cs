using System;
using ComputeSharp.Resources;
using ComputeSharp.Tests.Attributes;
using ComputeSharp.Tests.Extensions;
using ComputeSharp.Tests.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests;

partial class Texture3DTests
{
    [CombinatorialTestMethod]
    [AllDevices]
    [Resource(typeof(ReadOnlyTexture3D<,>))]
    [Resource(typeof(ReadWriteTexture3D<,>))]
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
            using Texture3D<T> texture = device.Get().AllocateTexture3D<T, TPixel>(textureType!, 128, 128, 2);

            Assert.IsNotNull(texture);
            Assert.AreEqual(128, texture.Width);
            Assert.AreEqual(128, texture.Height);
            Assert.AreEqual(2, texture.Depth);
            Assert.AreSame(texture.GraphicsDevice, device.Get());

            if (textureType == typeof(ReadOnlyTexture3D<,>))
            {
                Assert.IsTrue(texture is ReadOnlyTexture3D<T, TPixel>);
            }
            else
            {
                Assert.IsTrue(texture is ReadWriteTexture3D<T, TPixel>);
            }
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
            using ReadWriteTexture3D<T, TPixel> texture = device.Get().AllocateReadWriteTexture3D<T, TPixel>(32, 32, 2);

            using ComputeContext context = device.Get().CreateComputeContext();

            context.Transition(texture, ResourceState.ReadOnly);

            IReadOnlyNormalizedTexture3D<TPixel> wrapper1 = texture.AsReadOnly();

            Assert.IsNotNull(wrapper1);

            IReadOnlyNormalizedTexture3D<TPixel> wrapper2 = texture.AsReadOnly();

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
            using ReadWriteTexture3D<T, TPixel> texture = device.Get().AllocateReadWriteTexture3D<T, TPixel>(32, 32, 2);

            _ = Assert.ThrowsExactly<InvalidOperationException>(() =>
            {
                _ = texture.AsReadOnly();
            });
        }
    }
}