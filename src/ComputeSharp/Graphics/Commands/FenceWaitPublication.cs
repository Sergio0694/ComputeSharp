using System;
using System.Threading;

namespace ComputeSharp.Graphics.Commands;

// The fence may signal while SetEventOnCompletion is still running.
// Exactly one of the publisher/callback owns cleanup, after both have arrived.
internal struct FenceWaitPublication
{
    // 0: neither participant arrived; 1: setup complete; 2: callback arrived;
    // 3: cleanup claimed. The second arrival owns completion.
    private int state;

    public bool OnArmed()
    {
        return Arrive(1, 2);
    }

    public bool OnSignaled()
    {
        return Arrive(2, 1);
    }

    private bool Arrive(int own, int other)
    {
        // Interlocked publishes the preceding context writes as well as the state.
        // Cleanup can start once setup has returned and the callback has observed fence completion.
        int previous = Interlocked.CompareExchange(ref this.state, own, 0);
        if (previous == 0)
        {
            return false;
        }

        if (previous == other && Interlocked.CompareExchange(ref this.state, 3, other) == other)
        {
            return true;
        }

        throw new InvalidOperationException("Fence wait completion/publication occurred more than once.");
    }
}
