using Microsoft.IO;

namespace WorkoutStorageBot.Core.Helpers.Stream
{
    internal static class StreamHelper
    {
        internal static RecyclableMemoryStreamManager RecyclableMSManager { get; } = new RecyclableMemoryStreamManager();
    }
}