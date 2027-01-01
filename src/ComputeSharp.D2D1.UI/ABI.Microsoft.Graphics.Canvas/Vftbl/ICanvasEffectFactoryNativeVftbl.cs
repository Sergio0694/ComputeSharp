using System;
using System.Runtime.InteropServices;
using ComputeSharp.Win32;
using IInspectable = ComputeSharp.Win32.IInspectable;

namespace ABI.Microsoft.Graphics.Canvas;

/// <summary>
/// The vtable for <see cref="ICanvasEffectFactoryNative"/>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct ICanvasEffectFactoryNativeVftbl
{
    public delegate* unmanaged[MemberFunction]<void*, Guid*, void**, int> QueryInterface;
    public delegate* unmanaged[MemberFunction]<void*, uint> AddRef;
    public delegate* unmanaged[MemberFunction]<void*, uint> Release;
    public delegate* unmanaged[MemberFunction]<void*, ICanvasDevice*, ID2D1Effect*, float, IInspectable**, int> CreateWrapper;
}
