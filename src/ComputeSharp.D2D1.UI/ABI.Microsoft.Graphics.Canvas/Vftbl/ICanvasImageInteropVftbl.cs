using System;
using System.Runtime.InteropServices;
using ComputeSharp.Win32;

namespace ABI.Microsoft.Graphics.Canvas;

/// <summary>
/// The vtable for <see cref="ICanvasImageInterop"/>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct ICanvasImageInteropVftbl
{
    public delegate* unmanaged[MemberFunction]<void*, Guid*, void**, int> QueryInterface;
    public delegate* unmanaged[MemberFunction]<void*, uint> AddRef;
    public delegate* unmanaged[MemberFunction]<void*, uint> Release;
    public delegate* unmanaged[MemberFunction]<void*, ICanvasDevice**, WIN2D_GET_DEVICE_ASSOCIATION_TYPE*, int> GetDevice;
    public delegate* unmanaged[MemberFunction]<void*, ICanvasDevice*, ID2D1DeviceContext*, WIN2D_GET_D2D_IMAGE_FLAGS, float, float*, ID2D1Image**, int> GetD2DImage;
}
