using System;
using ComputeSharp.Tests.Extensions;

namespace ComputeSharp.Tests.Helpers;

/// <summary>
/// A generic test using an unmanaged type argument.
/// </summary>
public interface IUnmanagedTypeTest
{
    /// <summary>
    /// Runs the test.
    /// </summary>
    /// <typeparam name="T">The type to run the test for.</typeparam>
    /// <param name="device">The device to use.</param>
    static abstract void Run<T>(Device device)
        where T : unmanaged;
}

/// <summary>
/// A generic test using a pixel type argument.
/// </summary>
public interface IPixelTypeTest
{
    /// <summary>
    /// Runs the test.
    /// </summary>
    /// <typeparam name="T">The pixel type to run the test for.</typeparam>
    /// <typeparam name="TPixel">The type of normalized values for <typeparamref name="T"/>.</typeparam>
    /// <param name="device">The device to use.</param>
    /// <param name="resourceType">The type of resource to run the test for, if the test is parameterized on it.</param>
    static abstract void Run<T, TPixel>(Device device, Type? resourceType)
        where T : unmanaged, IPixel<T, TPixel>
        where TPixel : unmanaged;
}

/// <summary>
/// A helper class for test methods.
/// </summary>
/// <remarks>
/// The type arguments are dispatched explicitly, without reflection, so that tests also work with NativeAOT.
/// </remarks>
public static class TestHelper
{
    /// <summary>
    /// Runs a generic test with the specified type argument.
    /// </summary>
    /// <typeparam name="TTest">The type of test to run.</typeparam>
    /// <param name="type">The type argument to run the test with.</param>
    /// <param name="device">The device to use.</param>
    public static void Run<TTest>(Type type, Device device)
        where TTest : IUnmanagedTypeTest
    {
        Action<Device> test = type switch
        {
            _ when type == typeof(int) => TTest.Run<int>,
            _ when type == typeof(Int2) => TTest.Run<Int2>,
            _ when type == typeof(Int3) => TTest.Run<Int3>,
            _ when type == typeof(Int4) => TTest.Run<Int4>,
            _ when type == typeof(uint) => TTest.Run<uint>,
            _ when type == typeof(UInt2) => TTest.Run<UInt2>,
            _ when type == typeof(UInt3) => TTest.Run<UInt3>,
            _ when type == typeof(UInt4) => TTest.Run<UInt4>,
            _ when type == typeof(float) => TTest.Run<float>,
            _ when type == typeof(Float2) => TTest.Run<Float2>,
            _ when type == typeof(Float3) => TTest.Run<Float3>,
            _ when type == typeof(Float4) => TTest.Run<Float4>,
            _ when type == typeof(Bgra32) => TTest.Run<Bgra32>,
            _ when type == typeof(Rgba32) => TTest.Run<Rgba32>,
            _ when type == typeof(Rgba64) => TTest.Run<Rgba64>,
            _ when type == typeof(R8) => TTest.Run<R8>,
            _ when type == typeof(R16) => TTest.Run<R16>,
            _ when type == typeof(Rg16) => TTest.Run<Rg16>,
            _ when type == typeof(Rg32) => TTest.Run<Rg32>,
            _ => throw new ArgumentException($"Invalid type: {type}", nameof(type))
        };

        test(device);
    }

    /// <summary>
    /// Runs a generic test with the specified pixel type arguments.
    /// </summary>
    /// <typeparam name="TTest">The type of test to run.</typeparam>
    /// <param name="type">The pixel type argument to run the test with.</param>
    /// <param name="pixelType">The type of normalized values for <paramref name="type"/>.</param>
    /// <param name="device">The device to use.</param>
    /// <param name="resourceType">The type of resource to run the test for, if the test is parameterized on it.</param>
    public static void Run<TTest>(Type type, Type pixelType, Device device, Type? resourceType = null)
        where TTest : IPixelTypeTest
    {
        Action<Device, Type?> test = (type, pixelType) switch
        {
            _ when type == typeof(Bgra32) && pixelType == typeof(Float4) => TTest.Run<Bgra32, Float4>,
            _ when type == typeof(Rgba32) && pixelType == typeof(Float4) => TTest.Run<Rgba32, Float4>,
            _ when type == typeof(Rgba64) && pixelType == typeof(Float4) => TTest.Run<Rgba64, Float4>,
            _ when type == typeof(R8) && pixelType == typeof(float) => TTest.Run<R8, float>,
            _ when type == typeof(R16) && pixelType == typeof(float) => TTest.Run<R16, float>,
            _ when type == typeof(Rg16) && pixelType == typeof(Float2) => TTest.Run<Rg16, Float2>,
            _ when type == typeof(Rg32) && pixelType == typeof(Float2) => TTest.Run<Rg32, Float2>,
            _ => throw new ArgumentException($"Invalid pixel types: {type}, {pixelType}", nameof(type))
        };

        test(device, resourceType);
    }
}