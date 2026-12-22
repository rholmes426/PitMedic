namespace PitMedic.Services;

// Issue a control request to the registered service and let it settle before
// observing cancellation. Never run a batch file from a writable Steam library.
internal static class IRacingServiceRecovery
{
    internal static async Task Run(bool startIfStopped, Func<bool?> running, Action<bool> change,
        Func<CancellationToken, Task> whileStopped, CancellationToken token, int timeoutMs = 15000)
    {
        token.ThrowIfCancellationRequested();
        var wasRunning = running() ?? throw new IOException("Wait for the iRacing Helper Service to finish changing state.");
        async Task Wait(bool expected)
        {
            var until = Environment.TickCount64 + timeoutMs;
            while (running() != expected)
            {
                if (Environment.TickCount64 >= until) throw new TimeoutException("iRacing Helper Service did not reach the expected state.");
                await Task.Delay(150, CancellationToken.None);
            }
        }
        async Task Start()
        {
            if (running() != true) change(true);
            await Wait(true);
        }
        if (!wasRunning)
        {
            if (startIfStopped) await Start();
            else await whileStopped(token);
            return;
        }
        try
        {
            change(false);
            await Wait(false);
            token.ThrowIfCancellationRequested();
            await whileStopped(token);
        }
        finally
        {
            try
            {
                if (running() is null) await Wait(false);
                await Start();
            }
            catch (Exception ex)
            {
                throw new IOException("Check the iRacing Helper Service now. PitMedic could not confirm it restarted. " + ex.Message, ex);
            }
        }
        token.ThrowIfCancellationRequested();
    }
}
