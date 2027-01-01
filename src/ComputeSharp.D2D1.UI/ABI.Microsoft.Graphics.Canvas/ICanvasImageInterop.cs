using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ComputeSharp.Win32;
using WinRT;

#pragma warning disable CS0649, IDE0055, IDE1006

namespace ABI.Microsoft.Graphics.Canvas
{
    /// <summary>
    /// An interop Win2D interface for all images and effects that can be drawn.
    /// </summary>
    [NativeTypeName("class ICanvasImageInterop : IUnknown")]
    [NativeInheritance("IUnknown")]
    internal unsafe struct ICanvasImageInterop : IComObject
    {
        /// <inheritdoc/>
        public static Guid* IID
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                ReadOnlySpan<byte> data =
                [
                    0xF7, 0xD1, 0x42, 0xE0,
                    0xAD, 0xF9,
                    0x79, 0x44,
                    0xA7, 0x13,
                    0x67,
                    0x62,
                    0x7E,
                    0xA3,
                    0x18,
                    0x63
                ];

                return (Guid*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(data));
            }
        }

        public void** lpVtbl;

        /// <summary>
        /// Gets the device that the effect is currently realized on, if any.
        /// </summary>
        /// <param name="device">The resulting device, if available (as a marshalled <see cref="global::Microsoft.Graphics.Canvas.CanvasDevice"/>).</param>
        /// <param name="type">The <see cref="WIN2D_GET_DEVICE_ASSOCIATION_TYPE"/> value describing the returned instance.</param>
        /// <returns>The <see cref="HRESULT"/> for the operation.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [VtblIndex(3)]
        public HRESULT GetDevice(ICanvasDevice** device, WIN2D_GET_DEVICE_ASSOCIATION_TYPE* type)
        {
            return ((delegate* unmanaged[MemberFunction]<ICanvasImageInterop*, ICanvasDevice**, WIN2D_GET_DEVICE_ASSOCIATION_TYPE*, int>)this.lpVtbl[3])((ICanvasImageInterop*)Unsafe.AsPointer(ref this), device, type);
        }

        /// <summary>
        /// Gets an <see cref="ID2D1Image"/> from an <see cref="ICanvasImageInterop"/> instance.
        /// </summary>
        /// <param name="device">The input canvas device (as a marshalled <see cref="global::Microsoft.Graphics.Canvas.CanvasDevice"/>).</param>
        /// <param name="deviceContext">
        /// The device context in use. This value is is optional (but recommended), except when the
        /// <see cref="WIN2D_GET_D2D_IMAGE_FLAGS.WIN2D_GET_D2D_IMAGE_FLAGS_READ_DPI_FROM_DEVICE_CONTEXT"/> flag is specified. This is because
        /// not all callers of <see cref="GetD2DImage"/> have easy access to a context. It is always
        /// possible to get a resource creation context from the device, but the context is only
        /// actually necessary if a new effect realization needs to be created, so it is more efficient
        /// to have the implementation do this lookup only if/when it turns out to be needed.
        /// </param>
        /// <param name="flags">The flags to use to get the image.</param>
        /// <param name="targetDpi">
        /// The DPI of the target device context. This is used to determine when a <c>D2D1DpiCompensation</c>
        /// effect needs to be inserted. Behavior of this parameter can be overridden by the flag values
        /// <see cref="WIN2D_GET_D2D_IMAGE_FLAGS.WIN2D_GET_D2D_IMAGE_FLAGS_READ_DPI_FROM_DEVICE_CONTEXT"/>,
        /// <see cref="WIN2D_GET_D2D_IMAGE_FLAGS.WIN2D_GET_D2D_IMAGE_FLAGS_ALWAYS_INSERT_DPI_COMPENSATION"/>
        /// or <see cref="WIN2D_GET_D2D_IMAGE_FLAGS.WIN2D_GET_D2D_IMAGE_FLAGS_NEVER_INSERT_DPI_COMPENSATION"/>
        /// </param>
        /// <param name="realizeDpi">
        /// The DPI of a source bitmap, or zero if the image does not have a fixed DPI. A <c>D2D1DpiCompensation</c> effect
        /// will be inserted if <paramref name="targetDpi"/> and <paramref name="realizeDpi"/> are different (flags permitting).
        /// </param>
        /// <param name="ppImage">The resulting <see cref="ID2D1Image"/> for the effect.</param>
        /// <returns>The <see cref="HRESULT"/> for the operation.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        [VtblIndex(4)]
        public HRESULT GetD2DImage(
            ICanvasDevice* device,
            ID2D1DeviceContext* deviceContext,
            WIN2D_GET_D2D_IMAGE_FLAGS flags,
            float targetDpi,
            float* realizeDpi,
            ID2D1Image** ppImage)
        {
            return ((delegate* unmanaged[MemberFunction]<ICanvasImageInterop*, ICanvasDevice*, ID2D1DeviceContext*, WIN2D_GET_D2D_IMAGE_FLAGS, float, float*, ID2D1Image**, int>)this.lpVtbl[4])(
                (ICanvasImageInterop*)Unsafe.AsPointer(ref this),
                device,
                deviceContext,
                flags,
                targetDpi,
                realizeDpi,
                ppImage);
        }
    }

    /// <summary>
    /// The ABI methods for <see cref="ICanvasImageInterop"/>.
    /// </summary>
    /// <remarks>
    /// This type has public accessibility to allow the AOT generator in CsWinRT to reference
    /// the <see cref="IID"/> and <see cref="AbiToProjectionVftablePtr"/> properties to make
    /// marshalling of CCW types AOT-safe. It is not meant to be used directly by developers.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static unsafe class ICanvasImageInteropMethods
    {
        /// <inheritdoc cref="ICanvasImageInterop.IID"/>
        public static Guid IID => *ICanvasImageInterop.IID;

        /// <inheritdoc cref="ICanvasImageInteropImpl.Vtable"/>
        public static IntPtr AbiToProjectionVftablePtr => ICanvasImageInteropImpl.Vtable;
    }

    /// <summary>
    /// The managed implementation of the <see cref="ICanvasImageInterop"/> vtable.
    /// </summary>
    internal static unsafe class ICanvasImageInteropImpl
    {
        /// <summary>
        /// The <see cref="ICanvasImageInteropVftbl"/> value for the managed <see cref="ICanvasImageInterop"/> implementation.
        /// </summary>
        [FixedAddressValueType]
        private static readonly ICanvasImageInteropVftbl Vftbl;

        /// <summary>
        /// Initializes <see cref="Vftbl"/>.
        /// </summary>
        static ICanvasImageInteropImpl()
        {
            *(IUnknownVftbl*)Unsafe.AsPointer(ref Vftbl) = *(IUnknownVftbl*)IUnknownImpl.Vtable;

            Vftbl.GetDevice = &GetDevice;
            Vftbl.GetD2DImage = &GetD2DImage;
        }

        /// <summary>
        /// Gets a pointer to the managed <see cref="ICanvasImageInterop"/> implementation.
        /// </summary>
        public static IntPtr Vtable
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Unsafe.AsPointer(in Vftbl);
        }

        /// <inheritdoc cref="ICanvasImageInterop.GetDevice"/>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvMemberFunction)])]
        [return: NativeTypeName("HRESULT")]
        private static int GetDevice(void* thisPtr, ICanvasDevice** device, WIN2D_GET_DEVICE_ASSOCIATION_TYPE* type)
        {
            try
            {
                return ComWrappersSupport.FindObject<global::Microsoft.Graphics.Canvas.ICanvasImageInterop>((IntPtr)thisPtr).GetDevice(device, type);
            }
            catch (Exception e)
            {
                ExceptionHelpers.SetErrorInfo(e);

                return ExceptionHelpers.GetHRForException(e);
            }
        }

        /// <inheritdoc cref="ICanvasImageInterop.GetD2DImage"/>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvMemberFunction)])]
        [return: NativeTypeName("HRESULT")]
        private static int GetD2DImage(
            void* thisPtr,
            ICanvasDevice* device,
            ID2D1DeviceContext* deviceContext,
            WIN2D_GET_D2D_IMAGE_FLAGS flags,
            float targetDpi,
            float* realizeDpi,
            ID2D1Image** ppImage)
        {
            try
            {
                return ComWrappersSupport.FindObject<global::Microsoft.Graphics.Canvas.ICanvasImageInterop>((IntPtr)thisPtr).GetD2DImage(device, deviceContext, flags, targetDpi, realizeDpi, ppImage);
            }
            catch (Exception e)
            {
                ExceptionHelpers.SetErrorInfo(e);

                return ExceptionHelpers.GetHRForException(e);
            }
        }
    }
}

namespace Microsoft.Graphics.Canvas
{
    using ABI.Microsoft.Graphics.Canvas;

    /// <summary>
    /// The managed implementation of <see cref="ABI.Microsoft.Graphics.Canvas.ICanvasImageInterop"/>.
    /// </summary>
    [Guid("E042D1F7-F9AD-4479-A713-67627EA31863")]
    [WindowsRuntimeType]
    [WindowsRuntimeHelperType(typeof(ICanvasImageInterop))]
    internal unsafe interface ICanvasImageInterop
    {
        /// <inheritdoc cref="ABI.Microsoft.Graphics.Canvas.ICanvasImageInterop.GetDevice"/>
        [return: NativeTypeName("HRESULT")]
        int GetDevice(ICanvasDevice** device, WIN2D_GET_DEVICE_ASSOCIATION_TYPE* type);

        /// <inheritdoc cref="ABI.Microsoft.Graphics.Canvas.ICanvasImageInterop.GetD2DImage"/>
        [return: NativeTypeName("HRESULT")]
        int GetD2DImage(
            ICanvasDevice* device,
            ID2D1DeviceContext* deviceContext,
            WIN2D_GET_D2D_IMAGE_FLAGS flags,
            float targetDpi,
            float* realizeDpi,
            ID2D1Image** ppImage);

        /// <summary>
        /// The vtable provider for <see cref="ICanvasImageInterop"/>, as expected by CsWinRT.
        /// </summary>
        public static class Vftbl
        {
            /// <summary>
            /// Allows CsWinRT to retrieve a pointer to the projection vtable (the name is hardcoded by convention).
            /// </summary>
            public static readonly IntPtr AbiToProjectionVftablePtr = ICanvasImageInteropImpl.Vtable;
        }
    }
}