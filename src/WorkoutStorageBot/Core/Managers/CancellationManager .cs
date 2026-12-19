namespace WorkoutStorageBot.Core.Managers
{
    internal class CancellationManager : IDisposable
    {
        private readonly CancellationTokenSource _cts = new();

        internal CancellationToken CancellationToken => _cts.Token;

        internal void Cancel() 
            => _cts.Cancel();

        internal void Dispose()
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

        void IDisposable.Dispose() 
            => Dispose();
    }
}