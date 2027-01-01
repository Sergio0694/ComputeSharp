using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using ComputeSharp.Core.Extensions;
using ComputeSharp.Graphics.Commands;
using ComputeSharp.Graphics.Commands.Interop;
using ComputeSharp.Win32;
using static ComputeSharp.Win32.D3D12_COMMAND_LIST_TYPE;

namespace ComputeSharp;

/// <inheritdoc/>
unsafe partial class GraphicsDevice
{
    /// <summary>
    /// Executes a given command list and waits for the operation to be completed.
    /// </summary>
    /// <param name="commandList">The input <see cref="CommandList"/> to execute.</param>
    internal void ExecuteCommandList(ref CommandList commandList)
    {
        ref readonly ID3D12CommandListPool commandListPool = ref Unsafe.NullRef<ID3D12CommandListPool>();
        ID3D12CommandQueue* d3D12CommandQueue;
        ID3D12Fence* d3D12Fence;
        ref ulong d3D12FenceValue = ref Unsafe.NullRef<ulong>();

        // Get the target command queue, fence and pool for the list type
        switch (commandList.D3D12CommandListType)
        {
            case D3D12_COMMAND_LIST_TYPE_COMPUTE:
                commandListPool = ref this.computeCommandListPool;
                d3D12CommandQueue = this.d3D12ComputeCommandQueue.Get();
                d3D12Fence = this.d3D12ComputeFence.Get();
                d3D12FenceValue = ref this.nextD3D12ComputeFenceValue;
                break;
            case D3D12_COMMAND_LIST_TYPE_COPY:
                commandListPool = ref this.copyCommandListPool;
                d3D12CommandQueue = this.d3D12CopyCommandQueue.Get();
                d3D12Fence = this.d3D12CopyFence.Get();
                d3D12FenceValue = ref this.nextD3D12CopyFenceValue;
                break;
            default: default(ArgumentException).Throw(nameof(commandList)); return;
        }

        // Execute the command list
        fixed (ID3D12CommandList** d3D12CommandList = &commandList.GetD3D12CommandListPinnableAddressOf())
        {
            d3D12CommandQueue->ExecuteCommandLists(1, d3D12CommandList);
        }

        ulong updatedFenceValue = Interlocked.Increment(ref d3D12FenceValue);

        // Signal to the target fence with the updated value. Note that incrementing the
        // target fence value to signal must be done after executing the command list.
        d3D12CommandQueue->Signal(d3D12Fence, updatedFenceValue).Assert();

        // If the fence value hasn't been reached, wait until the operation completes
        if (updatedFenceValue > d3D12Fence->GetCompletedValue())
        {
            d3D12Fence->SetEventOnCompletion(updatedFenceValue, default).Assert();
        }

        // Return the rented command list and command allocator so that they can be reused
        commandListPool.Return(commandList.DetachD3D12CommandList(), commandList.DetachD3D12CommandAllocator());
    }

    /// <summary>
    /// Executes a given command list and returns an awaitable for the operation to be completed.
    /// </summary>
    /// <param name="commandList">The input <see cref="ValueTask"/> to execute.</param>
    /// <returns>The <see cref="ValueTask"/> object representing the operation to wait for.</returns>
    /// <remarks>This method is only supported for compute operations.</remarks>
    internal ValueTask ExecuteCommandListAsync(ref CommandList commandList)
    {
        // Execute the command list
        fixed (ID3D12CommandList** d3D12CommandList = &commandList.GetD3D12CommandListPinnableAddressOf())
        {
            this.d3D12ComputeCommandQueue.Get()->ExecuteCommandLists(1, d3D12CommandList);
        }

        ulong updatedFenceValue = Interlocked.Increment(ref this.nextD3D12ComputeFenceValue);

        // Signal to the target fence with the updated value. Note that incrementing the
        // target fence value to signal must be done after executing the command list.
        this.d3D12ComputeCommandQueue.Get()->Signal(this.d3D12ComputeFence.Get(), updatedFenceValue).Assert();

        // If the fence value hasn't been reached, wait until the operation completes
        if (updatedFenceValue > this.d3D12ComputeFence.Get()->GetCompletedValue())
        {
            // The device has to be kept alive until the operation completes, so increment its reference count.
            // The completion callback will take care of decrementing it, after the command list is returned.
            if (GetReferenceTracker().TryDangerousAddRef())
            {
                return WaitForFenceAsync(
                    updatedFenceValue,
                    this,
                    commandList.DetachD3D12CommandList(),
                    commandList.DetachD3D12CommandAllocator()).AsValueTask();
            }

            // If the device has already been disposed, its lifetime can't be extended past this call (it is only still
            // alive because the caller has a lease on it). In that case, just wait synchronously for the operation.
            this.d3D12ComputeFence.Get()->SetEventOnCompletion(updatedFenceValue, default).Assert();
        }

        // Return the rented command list and command allocator so that they can be reused
        this.computeCommandListPool.Return(commandList.DetachD3D12CommandList(), commandList.DetachD3D12CommandAllocator());

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Asynchronously waits for a target fence value to be completed.
    /// </summary>
    /// <param name="d3D12FenceValue">The target fence value to wait for.</param>
    /// <param name="device">The <see cref="GraphicsDevice"/> instance executing the operations.</param>
    /// <param name="d3D12GraphicsCommandList">The <see cref="ID3D12GraphicsCommandList"/> used to queue the operations.</param>
    /// <param name="d3D12CommandAllocator">The <see cref="ID3D12GraphicsCommandList"/> object backing <paramref name="d3D12GraphicsCommandList"/>.</param>
    /// <returns>The <see cref="WaitForFenceValueTaskSource"/> object representing the operation to wait for.</returns>
    /// <remarks>
    /// This method is only supported for compute operations. Callers must have incremented the reference count
    /// for <paramref name="device"/> before invoking it, and that reference will be released upon completion.
    /// </remarks>
    private static WaitForFenceValueTaskSource WaitForFenceAsync(
        ulong d3D12FenceValue,
        GraphicsDevice device,
        ID3D12GraphicsCommandList* d3D12GraphicsCommandList,
        ID3D12CommandAllocator* d3D12CommandAllocator)
    {
        WaitForFenceValueTaskSource waitForFenceValueTaskSource = WaitForFenceValueTaskSource.Rent();

        waitForFenceValueTaskSource.SetCallbackState(device, d3D12GraphicsCommandList, d3D12CommandAllocator);

        // The callback might run before this call returns, if the target fence value is reached right away. This is fine, as
        // the caller is keeping the device alive, and the value task source can't be reused until its task has been awaited.
        HRESULT result = device.d3D12ComputeFence.Get()->SetEventOnCompletion(d3D12FenceValue, waitForFenceValueTaskSource.EventHandle);

        // If setting the event failed, the callback will never run, so the device has to be released from here
        if (Windows.FAILED(result))
        {
            waitForFenceValueTaskSource.ClearCallbackState();

            device.GetReferenceTracker().DangerousRelease();
        }

        result.Assert();

        return waitForFenceValueTaskSource;
    }

    /// <summary>
    /// A reusable <see cref="IValueTaskSource"/> type.
    /// </summary>
    /// <remarks>
    /// Each instance owns an event and a wait registration for it, which are reused across operations. Registering a new wait for
    /// each operation would be much more expensive, and unregistering a wait that is only executed once from its own callback also
    /// causes the thread pool to allocate an additional event each time, which is then only released when a GC finalizes it.
    /// </remarks>
    private sealed class WaitForFenceValueTaskSource : IValueTaskSource, IDisposable
    {
        /// <summary>
        /// The shared <see cref="ConcurrentQueue{T}"/> holding the reusable <see cref="WaitForFenceValueTaskSource"/> instances.
        /// </summary>
        private static readonly ConcurrentQueue<WaitForFenceValueTaskSource> ValueTaskSourceQueue = [];

        /// <summary>
        /// The approximate count of currently enqueued instances in <see cref="ValueTaskSourceQueue"/>.
        /// </summary>
        private static volatile int queuedValueTaskSourceCount;

        /// <summary>
        /// The wrapped <see cref="ManualResetValueTaskSourceCore{TResult}"/> instance being used.
        /// </summary>
        private ManualResetValueTaskSourceCore<object?> manualResetValueTaskSource;

        /// <summary>
        /// The state for the wait callback, holding the current instance only while there is a pending operation.
        /// </summary>
        /// <remarks>
        /// The thread pool keeps this object alive for as long as the wait is registered. This indirection allows instances
        /// to still be collected if the <see cref="ValueTask"/> for the last operation they were used for is never awaited.
        /// </remarks>
        private readonly StrongBox<WaitForFenceValueTaskSource?> callbackState;

        /// <summary>
        /// The event that is set when the target fence value is reached.
        /// </summary>
        private readonly AutoResetEvent fenceEvent;

        /// <summary>
        /// The wait handle for the callback registered for <see cref="fenceEvent"/>.
        /// </summary>
        private readonly RegisteredWaitHandle fenceEventWaitHandle;

        /// <summary>
        /// The <see cref="GraphicsDevice"/> instance in use.
        /// </summary>
        private GraphicsDevice? device;

        /// <summary>
        /// The <see cref="ID3D12GraphicsCommandList"/> used to queue the operations.
        /// </summary>
        private ID3D12GraphicsCommandList* d3D12GraphicsCommandList;

        /// <summary>
        /// The <see cref="ID3D12CommandAllocator"/> object backing <see cref="d3D12GraphicsCommandList"/>.
        /// </summary>
        private ID3D12CommandAllocator* d3D12CommandAllocator;

        /// <summary>
        /// Creates a new <see cref="WaitForFenceValueTaskSource"/> instance.
        /// </summary>
        private WaitForFenceValueTaskSource()
        {
            this.callbackState = new StrongBox<WaitForFenceValueTaskSource?>();
            this.fenceEvent = new AutoResetEvent(initialState: false);
            this.fenceEventWaitHandle = ThreadPool.UnsafeRegisterWaitForSingleObject(
                waitObject: this.fenceEvent,
                callBack: WaitCallback,
                state: this.callbackState,
                millisecondsTimeOutInterval: Timeout.Infinite,
                executeOnlyOnce: false);
        }

        /// <summary>
        /// Releases the event and the wait registration, if the current instance was never returned to the pool.
        /// </summary>
        ~WaitForFenceValueTaskSource()
        {
            Dispose();
        }

        /// <summary>
        /// Gets the handle of the event to set when the target fence value is reached.
        /// </summary>
        public HANDLE EventHandle => (HANDLE)this.fenceEvent.SafeWaitHandle.DangerousGetHandle();

        /// <summary>
        /// Rents a <see cref="WaitForFenceValueTaskSource"/> instance.
        /// </summary>
        /// <returns>A <see cref="WaitForFenceValueTaskSource"/> instance to use.</returns>
        public static WaitForFenceValueTaskSource Rent()
        {
            if (ValueTaskSourceQueue.TryDequeue(out WaitForFenceValueTaskSource? valueTaskSource))
            {
                _ = Interlocked.Decrement(ref queuedValueTaskSourceCount);
            }
            else
            {
                valueTaskSource = new WaitForFenceValueTaskSource();
            }

            return valueTaskSource;
        }

        /// <summary>
        /// Creates a new <see cref="ValueTask"/> from the current instance.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> used to wait for the underlying operation.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ValueTask AsValueTask()
        {
            return new(this, this.manualResetValueTaskSource.Version);
        }

        /// <summary>
        /// Sets the state for the wait callback. This must be called before the event is registered with the fence.
        /// </summary>
        /// <param name="device">The <see cref="GraphicsDevice"/> instance executing the operations.</param>
        /// <param name="d3D12GraphicsCommandList">The <see cref="ID3D12GraphicsCommandList"/> used to queue the operations.</param>
        /// <param name="d3D12CommandAllocator">The <see cref="ID3D12CommandAllocator"/> object backing <paramref name="d3D12GraphicsCommandList"/>.</param>
        public void SetCallbackState(
            GraphicsDevice device,
            ID3D12GraphicsCommandList* d3D12GraphicsCommandList,
            ID3D12CommandAllocator* d3D12CommandAllocator)
        {
            this.device = device;
            this.d3D12GraphicsCommandList = d3D12GraphicsCommandList;
            this.d3D12CommandAllocator = d3D12CommandAllocator;
            this.callbackState.Value = this;
        }

        /// <summary>
        /// Clears the state for the wait callback.
        /// </summary>
        public void ClearCallbackState()
        {
            this.device = null;
            this.d3D12GraphicsCommandList = null;
            this.d3D12CommandAllocator = null;
            this.callbackState.Value = null;
        }

        /// <summary>
        /// The callback to signal the completion of a compute pipeline.
        /// </summary>
        /// <param name="state">The input state.</param>
        /// <param name="timedOut">Whether the wait has timed out.</param>
        private static void WaitCallback(object? state, bool timedOut)
        {
            WaitForFenceValueTaskSource @this = Unsafe.As<StrongBox<WaitForFenceValueTaskSource?>>(state!).Value!;

            GraphicsDevice device = @this.device!;
            ID3D12GraphicsCommandList* d3D12GraphicsCommandList = @this.d3D12GraphicsCommandList;
            ID3D12CommandAllocator* d3D12CommandAllocator = @this.d3D12CommandAllocator;

            // The state has to be cleared before signaling completion, as the instance might be reused right after that
            @this.ClearCallbackState();

            device.computeCommandListPool.Return(d3D12GraphicsCommandList, d3D12CommandAllocator);

            // Decrement the reference count that was incremented when scheduling the completion callback
            device.GetReferenceTracker().DangerousRelease();

            @this.manualResetValueTaskSource.SetResult(null);
        }

        /// <inheritdoc/>
        public void GetResult(short token)
        {
            _ = this.manualResetValueTaskSource.GetResult(token);

            this.manualResetValueTaskSource.Reset();

            if (Interlocked.Increment(ref queuedValueTaskSourceCount) < 16)
            {
                ValueTaskSourceQueue.Enqueue(this);
            }
            else
            {
                _ = Interlocked.Decrement(ref queuedValueTaskSourceCount);

                Dispose();
            }
        }

        /// <inheritdoc/>
        public ValueTaskSourceStatus GetStatus(short token)
        {
            return this.manualResetValueTaskSource.GetStatus(token);
        }

        /// <inheritdoc/>
        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
        {
            this.manualResetValueTaskSource.OnCompleted(continuation, state, token, flags);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            // These can be null if this is called from the finalizer, and the constructor didn't complete successfully
            _ = this.fenceEventWaitHandle?.Unregister(null);

            this.fenceEvent?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}