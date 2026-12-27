namespace WorkoutStorageBot.Core.Managers
{
    internal class CancellationManager : IDisposable
    {
        private readonly CancellationTokenSource cts = new();

        private bool isDisposed;

        internal CancellationToken CancellationToken => cts.Token;

        internal void Cancel() 
            => cts.Cancel();

        void IDisposable.Dispose()
        {
            if (Interlocked.Exchange(ref isDisposed, true))
                return;

            cts.Cancel();
            cts.Dispose();
        }
    }
}