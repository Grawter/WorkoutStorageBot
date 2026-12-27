namespace WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper
{
    internal interface ILimitsKeeper
    {
        Task<bool> GetIsNeedLimits(CancellationToken cancellationToken);
        Task SetIsNeedLimits(bool value, CancellationToken cancellationToken);
        Task<bool> IsUserTimeLimitsDisabled(long userId, CancellationToken cancellationToken);
        Task SetUserTimeLimitsDisabled(long userId, bool isDisabled, CancellationToken cancellationToken);
        Task<bool> HasSomeTimeLimitsByUser(long userId, CancellationToken cancellationToken);
        Task<bool> HasBlockByTimeLimit(long userId, string limitName, CancellationToken cancellationToken);
        Task<DateTime?> GetUserTimeLimit(long userId, string limitName, CancellationToken cancellationToken);
        Task SetUserTimeLimit(long userId, string limitName, TimeSpan duration, CancellationToken cancellationToken);
        Task RemoveAllUserLimits(long userId, CancellationToken cancellationToken);
    }
}