namespace WorkoutStorageBot.Core.Managers
{
    internal class CancellationManager : IDisposable
    {
        private readonly CancellationTokenSource _cts = new();

        public CancellationToken CancellationToken => _cts.Token;

        public void Cancel() => _cts.Cancel();

        public void Dispose()
        {
            try 
            { 
                _cts.Cancel(); 
            } 
            catch (ObjectDisposedException) 
            { 
            }

            _cts.Dispose();
        } 
    }
}