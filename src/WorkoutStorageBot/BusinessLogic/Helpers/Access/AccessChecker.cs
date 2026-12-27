using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Helpers.Access
{
    internal class AccessChecker
    {
        private readonly ConfigurationManager configurationManager;

        internal Task<bool> GetWhiteListIsEnable(CancellationToken cancellationToken)
            => configurationManager.GetWhiteListIsEnable(cancellationToken);

        public AccessChecker(ConfigurationManager configurationManager) 
        {
            this.configurationManager = configurationManager;
        }

        internal Task<bool> UserHasAccess(DTOUserInformation user, CancellationToken cancellationToken)
            => UserHasAccess(user.UserId, user.BlackList, user.WhiteList, cancellationToken);

        internal Task<bool> UserHasAccess(UserInformation user, CancellationToken cancellationToken)
            => UserHasAccess(user.UserId, user.BlackList, user.WhiteList, cancellationToken);

        private async Task<bool> UserHasAccess(long userId, bool userBlackList, bool userWhiteList, CancellationToken cancellationToken)
        {
            if (UserIsOwner(userId))
                return true;

            if (userBlackList)
                return false;

            if (await configurationManager.GetWhiteListIsEnable(cancellationToken) && !userWhiteList)
                return false;

            return true;
        }

        internal Roles GetUserRoles(UserInformation currentUser)
        {
            Roles currentRoles = UserIsOwner(currentUser.UserId)
                    ? Roles.Admin
                    : Roles.User;

            return currentRoles;
        }

        internal bool UserIsOwner(long userID)
            => configurationManager.OwnersChatIDs.Contains(userID.ToString());
    }
}