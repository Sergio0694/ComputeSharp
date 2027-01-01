using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ComputeSharp.Win32;

#pragma warning disable CS0649

namespace ABI.Microsoft.Graphics.Canvas;

/// <summary>
/// The <see cref="IUnknown"/> implementation for managed types.
/// </summary>
internal static unsafe class IUnknownImpl
{
    /// <summary>
    /// The <see cref="IUnknownVftbl"/> value for the managed <see cref="IUnknown"/> implementation.
    /// </summary>
    [FixedAddressValueType]
    private static readonly IUnknownVftbl Vftbl;

    /// <summary>
    /// Initializes <see cref="Vftbl"/>.
    /// </summary>
    static IUnknownImpl()
    {
        // ILC has special support for this pattern, and can still pre-initialize this type.
        // The same applies to all other implementation types that also copy this base vtable.
        ComWrappers.GetIUnknownImpl(
            fpQueryInterface: out *(nint*)&((IUnknownVftbl*)Unsafe.AsPointer(ref Vftbl))->QueryInterface,
            fpAddRef: out *(nint*)&((IUnknownVftbl*)Unsafe.AsPointer(ref Vftbl))->AddRef,
            fpRelease: out *(nint*)&((IUnknownVftbl*)Unsafe.AsPointer(ref Vftbl))->Release);
    }

    /// <summary>
    /// Gets a pointer to the managed <see cref="IUnknown"/> implementation.
    /// </summary>
    public static nint Vtable
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (nint)Unsafe.AsPointer(in Vftbl);
    }
}
