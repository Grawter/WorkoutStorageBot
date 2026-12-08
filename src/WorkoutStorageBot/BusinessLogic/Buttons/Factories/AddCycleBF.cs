using WorkoutStorageBot.BusinessLogic.Buttons.Abstraction;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.Consts;

namespace WorkoutStorageBot.BusinessLogic.Buttons.Factories
{
    internal class AddCycleBF : ButtonsFactory
    {
        internal AddCycleBF(UserContext userContext) : base(userContext)
        {
        }

        protected override void AddBusinessButtons(Dictionary<string, string>? additionalParameters = null)
        {
            AddInlineButton("Добавить цикл", $"2|Add|{CommonConsts.DomainsAndEntities.Cycle}");
        }
    }
}