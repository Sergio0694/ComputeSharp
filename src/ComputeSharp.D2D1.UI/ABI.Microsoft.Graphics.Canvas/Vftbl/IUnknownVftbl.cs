using System;
using System.Runtime.InteropServices;
using ComputeSharp.Win32;

namespace ABI.Microsoft.Graphics.Canvas;

/// <summary>
/// The vtable for <see cref="IUnknown"/>, for managed implementations.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct IUnknownVftbl
{
    public delegate* unmanaged[MemberFunction]<void*, Guid*, void**, int> QueryInterface;
    public delegate* unmanaged[MemberFunction]<void*, uint> AddRef;
    public delegate* unmanaged[MemberFunction]<void*, uint> Release;
}
