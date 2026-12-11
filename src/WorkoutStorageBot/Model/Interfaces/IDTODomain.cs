namespace WorkoutStorageBot.Model.Interfaces
{
    internal interface IDTODomain : IDTOByEntity
    {
        string Name { get; set; }
        bool IsArchive { get; set; }
    }
}