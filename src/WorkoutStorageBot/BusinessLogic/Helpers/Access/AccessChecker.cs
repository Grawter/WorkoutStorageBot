using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Helpers.Access
{
    internal class AccessChecker
    {
        private readonly ConfigurationManager configurationManager;

        internal bool WhiteListIsEnable
        {
            get => configurationManager.WhiteListIsEnable;
            set => configurationManager.WhiteListIsEnable = value;
        }

        public AccessChecker(ConfigurationManager configurationManager) 
        {
            this.configurationManager = configurationManager;
        }

        internal bool UserHasAccess(DTOUserInformation user)
            => UserHasAccess(user.UserId, user.BlackList, user.WhiteList);

        internal bool UserHasAccess(UserInformation user)
            => UserHasAccess(user.UserId, user.BlackList, user.WhiteList);

        private bool UserHasAccess(long userId, bool userBlackList, bool userWhiteList)
        {
            if (UserIsOwner(userId))
                return true;

            if (userBlackList)
                return false;

            if (configurationManager.WhiteListIsEnable && !userWhiteList)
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