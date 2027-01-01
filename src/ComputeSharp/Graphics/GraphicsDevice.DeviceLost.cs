using System;
using System.Runtime.CompilerServices;
using System.Threading;
using ComputeSharp.Core.Extensions;
using ComputeSharp.Interop;
using ComputeSharp.Win32;

namespace ComputeSharp;

/// <inheritdoc/>
unsafe partial class GraphicsDevice
{
    /// <summary>
    /// Throws an <see cref="InvalidOperationException"/> if the current device has been lost.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the current device has been lost.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ThrowIfDeviceLost()
    {
        // This method is called as a check before performing any operations. In order to minimize overhead,
        // the GetDeviceRemovedReason() method is not called here, and the local field is just used instead.
        // That field is set by the device lost callback anyway, and the extra precision of calling the API
        // explicitly is not needed since there are no thread safety guarantees in this scenario anyway.
        // That is, the check isn't meant to cover 100% of cases, as a device might be lost right after this
        // check is performed anyway. This check is only meant to catch the common scenarios to help users.
        // For the same reason, this method doesn't have to worry about raising the event either.
        if (Volatile.Read(ref Unsafe.As<HRESULT, int>(ref this.deviceRemovedReason)) != S.S_OK)
        {
            static void Throw(object self) => throw new InvalidOperationException($"""The device "{self}" has been lost and can no longer be used.""");

            Throw(this);
        }
    }

    /// <summary>
    /// Raises the <see cref="DeviceLost"/> event if needed.
    /// </summary>
    private void QueueRaiseDeviceLostEventIfNeeded()
    {
        HRESULT result;

        // The lease is only needed to access the native device, and it has to be returned before queueing the
        // event. Otherwise, a caller might dispose the device from (or after) the event while the lease is still
        // held, which would defer releasing the native device until after the call to Dispose() had returned.
        using (ReferenceTracker.Lease _0 = GetReferenceTracker().TryGetLease(out bool leaseTaken))
        {
            if (!leaseTaken)
            {
                return;
            }

            // If the current device removed reason is not S_OK, it means the event
            // has already been raised (but the device will keep reporting that reason).
            // In that case, do nothing to avoid raising it again while the device is alive.
            if (Volatile.Read(ref Unsafe.As<HRESULT, int>(ref this.deviceRemovedReason)) != S.S_OK)
            {
                return;
            }

            result = this.d3D12Device.Get()->GetDeviceRemovedReason();
        }

        // Only raise the event once, and store the device removed reason to track it
        if (result != S.S_OK &&
            Interlocked.CompareExchange(
            ref Unsafe.As<HRESULT, int>(ref this.deviceRemovedReason),
            (int)result,
            S.S_OK) == S.S_OK)
        {
            QueueRaiseDeviceLostEvent();
        }
    }

    /// <summary>
    /// Queues the <see cref="DeviceLost"/> event being raised on the thread pool.
    /// </summary>
    private void QueueRaiseDeviceLostEvent()
    {
        static void RaiseDeviceLostEvent(GraphicsDevice device)
        {
            HRESULT result = Volatile.Read(ref Unsafe.As<HRESULT, int>(ref device.deviceRemovedReason));

            DeviceLostReason reason = (int)result switch
            {
                DXGI.DXGI_ERROR_DEVICE_HUNG => DeviceLostReason.DeviceHung,
                DXGI.DXGI_ERROR_DEVICE_REMOVED => DeviceLostReason.DeviceRemoved,
                DXGI.DXGI_ERROR_DEVICE_RESET => DeviceLostReason.DeviceReset,
                DXGI.DXGI_ERROR_DRIVER_INTERNAL_ERROR => DeviceLostReason.DriverInternalError,
                DXGI.DXGI_ERROR_INVALID_CALL => DeviceLostReason.InvalidCall,
                DXGI.DXGI_ERROR_ACCESS_DENIED => DeviceLostReason.AccessDenied,
                _ => DeviceLostReason.UnspecifiedError
            };

            device.DeviceLost?.Invoke(device, new DeviceLostEventArgs(reason));
        }

        _ = ThreadPool.QueueUserWorkItem(static state => RaiseDeviceLostEvent((GraphicsDevice)state!), this);
    }

    /// <summary>
    /// Registers a callback to notify whenever the current device is lost.
    /// </summary>
    /// <param name="device">The current <see cref="GraphicsDevice"/> instance.</param>
    /// <param name="deviceRemovedEvent">The resulting device lost event for the callback.</param>
    /// <param name="deviceRemovedWaitHandle">The resulting device lost wait handle for the callback.</param>
    private static void RegisterDeviceLostCallback(
        GraphicsDevice device,
        out AutoResetEvent deviceRemovedEvent,
        out RegisteredWaitHandle deviceRemovedWaitHandle)
    {
        deviceRemovedEvent = new AutoResetEvent(initialState: false);

        // The thread pool keeps the callback state alive for as long as the wait is registered. Because of this, the
        // state must only have a weak reference to the device, or it would never be collected if it wasn't disposed.
        deviceRemovedWaitHandle = ThreadPool.UnsafeRegisterWaitForSingleObject(
            waitObject: deviceRemovedEvent,
            callBack: WaitCallbackForRegisterDeviceLostCallback,
            state: new WeakReference<GraphicsDevice>(device),
            millisecondsTimeOutInterval: Timeout.Infinite,
            executeOnlyOnce: true);

        HANDLE eventHandle = (HANDLE)deviceRemovedEvent.SafeWaitHandle.DangerousGetHandle();

        // Whenever a device is lost, for any reason, all fences are signaled to the highest value.
        // As such, a fence event with a value of ulong.MaxValue can act as a device lost callback.
        device.d3D12ComputeFence.Get()->SetEventOnCompletion(ulong.MaxValue, eventHandle).Assert();
    }

    /// <summary>
    /// Unregisters a callback setup by <see cref="RegisterDeviceLostCallback"/>.
    /// </summary>
    /// <param name="device">The current <see cref="GraphicsDevice"/> instance.</param>
    private static void UnregisterDeviceLostCallback(GraphicsDevice device)
    {
        // This must not wait for pending callbacks to complete, as the device might be getting disposed from one of them (if it
        // is the one returning the last lease). That is not needed anyway: if a callback is still pending at this point, it will
        // simply fail to get a lease for the device and do nothing. Both objects can be null if this is called from the finalizer
        // after the device failed to be created, in which case there is nothing to release.
        _ = device.deviceRemovedWaitHandle?.Unregister(null);

        device.deviceRemovedEvent?.Dispose();
    }

    /// <summary>
    /// The callback to signal a device lost event.
    /// </summary>
    /// <param name="state">The input state.</param>
    /// <param name="timedOut">Whether the wait has timed out.</param>
    private static void WaitCallbackForRegisterDeviceLostCallback(object? state, bool timedOut)
    {
        // If the device is available, then also queue the device lost event to be raised on the thread pool
        if (Unsafe.As<WeakReference<GraphicsDevice>>(state!).TryGetTarget(out GraphicsDevice? device))
        {
            device.QueueRaiseDeviceLostEventIfNeeded();
        }
    }
}