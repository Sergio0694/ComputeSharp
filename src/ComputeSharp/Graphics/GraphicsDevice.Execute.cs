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

        // If the fence value has been reached, complete synchronously
        if (updatedFenceValue <= this.d3D12ComputeFence.Get()->GetCompletedValue())
        {
            // Return the rented command list and command allocator so that they can be reused
            this.computeCommandListPool.Return(commandList.DetachD3D12CommandList(), commandList.DetachD3D12CommandAllocator());

            return ValueTask.CompletedTask;
        }

        // Setup the awaitable task
        return WaitForFenceAsync(
            updatedFenceValue,
            this,
            commandList.DetachD3D12CommandList(),
            commandList.DetachD3D12CommandAllocator()).AsValueTask();
    }

    /// <summary>
    /// Holds the resources needed to complete an asynchronous fence wait.
    /// </summary>
    private sealed class FenceWaitState(
        GraphicsDevice device,
        ID3D12GraphicsCommandList* commandList,
        ID3D12CommandAllocator* commandAllocator,
        WaitForFenceValueTaskSource taskSource)
    {
        public RegisteredWaitHandle? Registration;

        public FenceWaitPublication Publication;

        public void Complete()
        {
            try
            {
                try
                {
                    // The one-shot wait consumed the signal and will not rearm.
                    // Disarm it before completing the task, which permits reuse.
                    if (!this.Registration!.Unregister(null))
                    {
                        throw new InvalidOperationException("Could not unregister the compute fence wait.");
                    }
                }
                finally
                {
                    try
                    {
                        device.computeCommandListPool.Return(commandList, commandAllocator);
                    }
                    finally
                    {
                        device.GetReferenceTracker().DangerousRelease();
                    }
                }
            }
            catch (Exception e)
            {
                taskSource.Fail(e);

                return;
            }

            taskSource.Complete();
        }
    }

    /// <summary>
    /// Asynchronously waits for a target fence value to be completed.
    /// </summary>
    /// <param name="d3D12FenceValue">The target fence value to wait for.</param>
    /// <param name="device">The <see cref="GraphicsDevice"/> instance executing the operations.</param>
    /// <param name="d3D12GraphicsCommandList">The command list submitted to the compute queue.</param>
    /// <param name="d3D12CommandAllocator">The allocator backing the submitted command list.</param>
    /// <returns>The task source representing the operation to wait for.</returns>
    private static WaitForFenceValueTaskSource WaitForFenceAsync(
        ulong d3D12FenceValue,
        GraphicsDevice device,
        ID3D12GraphicsCommandList* d3D12GraphicsCommandList,
        ID3D12CommandAllocator* d3D12CommandAllocator)
    {
        WaitForFenceValueTaskSource? taskSource = null;
        FenceWaitState? state = null;
        bool referenceHeld = false;

        try
        {
            taskSource = WaitForFenceValueTaskSource.Rent();
            device.GetReferenceTracker().DangerousAddRef();
            referenceHeld = true;

            AutoResetEvent fenceEvent = taskSource.FenceEvent;
            state = new FenceWaitState(device, d3D12GraphicsCommandList, d3D12CommandAllocator, taskSource);

            // Register before arming D3D12, so a registration failure leaves no pending event signal.
            state.Registration = ThreadPool.UnsafeRegisterWaitForSingleObject(
                fenceEvent,
                static (callbackState, _) =>
                {
                    FenceWaitState wait = (FenceWaitState)callbackState!;

                    if (wait.Publication.OnSignaled())
                    {
                        wait.Complete();
                    }
                },
                state,
                Timeout.Infinite,
                executeOnlyOnce: true);

            device.d3D12ComputeFence.Get()->SetEventOnCompletion(d3D12FenceValue, (HANDLE)fenceEvent.SafeWaitHandle.DangerousGetHandle()).Assert();
        }
        catch
        {
            // The list is already submitted. Wait for the fence before returning its allocator.
            try
            {
                device.d3D12ComputeFence.Get()->SetEventOnCompletion(d3D12FenceValue, default).Assert();
                device.computeCommandListPool.Return(d3D12GraphicsCommandList, d3D12CommandAllocator);
            }
            finally
            {
                try
                {
                    _ = state?.Registration?.Unregister(null);
                }
                finally
                {
                    taskSource?.FenceEvent.Dispose();

                    if (referenceHeld)
                    {
                        device.GetReferenceTracker().DangerousRelease();
                    }
                }
            }

            throw;
        }

        // Publish after SetEventOnCompletion returns. The callback may observe a signal
        // during that call, but must keep the event and device alive until it returns.
        if (state.Publication.OnArmed())
        {
            state.Complete();
        }

        return taskSource;
    }

    /// <summary>
    /// A reusable <see cref="IValueTaskSource"/> type.
    /// </summary>
    internal sealed class WaitForFenceValueTaskSource : IValueTaskSource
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
        /// The auto-reset event consumed once per successful fence wait.
        /// </summary>
        public AutoResetEvent FenceEvent { get; } = new(initialState: false);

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
        /// Signals the current instance for completion.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Complete()
        {
            this.manualResetValueTaskSource.SetResult(null);
        }

        public void Fail(Exception error)
        {
            this.FenceEvent.Dispose();
            this.manualResetValueTaskSource.SetException(error);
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
                this.FenceEvent.Dispose();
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
    }
}
