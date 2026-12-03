using System;
using System.Threading;
using System.Threading.Tasks;
using ComputeSharp.Graphics.Commands;
using Microsoft.Win32.SafeHandles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests.Internals;

[TestClass]
[DoNotParallelize]
public sealed class FenceWaitTests
{
    private static readonly TimeSpan TimeoutInterval = TimeSpan.FromSeconds(10);

    private static readonly AsyncLocal<string?> SubmitterContext = new();

    private sealed class WaitProbe(AutoResetEvent fenceEvent)
    {
        public FenceWaitPublication Publication;

        public RegisteredWaitHandle? Registration;

        public readonly TaskCompletionSource EarlyCallback = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Complete()
        {
            _ = this.Registration!.Unregister(null);
            fenceEvent.Dispose();
            this.Completion.SetResult();
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void PublicationClaimsCleanupExactlyOnce(bool callbackFirst)
    {
        FenceWaitPublication publication = default;
        bool first = callbackFirst ? publication.OnSignaled() : publication.OnArmed();
        bool second = callbackFirst ? publication.OnArmed() : publication.OnSignaled();

        Assert.IsFalse(first);
        Assert.IsTrue(second);
        _ = Assert.ThrowsExactly<InvalidOperationException>(() => publication.OnArmed());
        _ = Assert.ThrowsExactly<InvalidOperationException>(() => publication.OnSignaled());
    }

    [TestMethod]
    public void ConcurrentPublicationClaimsCleanupExactlyOnce()
    {
        _ = Parallel.For(0, 10_000, _ =>
        {
            FenceWaitPublication publication = default;
            bool published = false;
            bool signaled = false;

            Parallel.Invoke(
                () => published = publication.OnArmed(),
                () => signaled = publication.OnSignaled());

            Assert.AreNotEqual(published, signaled);
        });
    }

    [TestMethod]
    public async Task ManagedWaitLifetime()
    {
        SubmitterContext.Value = "submitter";

        try
        {
            SafeWaitHandle[] handles = new SafeWaitHandle[2_000];

            for (int i = 0; i < handles.Length; i++)
            {
                handles[i] = await ProbeWaitAsync(callbackFirst: i % 2 == 0);
            }

            // Unregister(null) can release the pool's safe-handle reference after the
            // callback returns. Check the exact event handles from all registrations.
            Assert.IsTrue(
                SpinWait.SpinUntil(() => Array.TrueForAll(handles, static handle => handle.IsClosed), TimeoutInterval),
                "At least one fence event remained open after wait completion.");
            Assert.AreEqual("submitter", SubmitterContext.Value);
        }
        finally
        {
            SubmitterContext.Value = null;
        }
    }

    private static async Task<SafeWaitHandle> ProbeWaitAsync(bool callbackFirst)
    {
        using AutoResetEvent fenceEvent = new(false);
        SafeWaitHandle handle = fenceEvent.SafeWaitHandle;
        WaitProbe probe = new(fenceEvent);

        probe.Registration = ThreadPool.UnsafeRegisterWaitForSingleObject(
            fenceEvent,
            static (state, timedOut) =>
            {
                WaitProbe wait = (WaitProbe)state!;

                if (timedOut || SubmitterContext.Value is not null)
                {
                    InvalidOperationException error = new("The wait timed out or inherited the submitter's execution context.");
                    _ = wait.EarlyCallback.TrySetException(error);
                    _ = wait.Completion.TrySetException(error);

                    return;
                }

                if (wait.Publication.OnSignaled())
                {
                    wait.Complete();
                }
                else
                {
                    wait.EarlyCallback.SetResult();
                }
            },
            probe,
            Timeout.Infinite,
            executeOnlyOnce: true);

        try
        {
            if (callbackFirst)
            {
                _ = fenceEvent.Set();

                await probe.EarlyCallback.Task.WaitAsync(TimeoutInterval);
            }

            if (probe.Publication.OnArmed())
            {
                probe.Complete();
            }
            else
            {
                _ = fenceEvent.Set();
            }

            await probe.Completion.Task.WaitAsync(TimeoutInterval);

            return handle;
        }
        catch
        {
            _ = probe.Registration.Unregister(null);

            throw;
        }
    }
}
