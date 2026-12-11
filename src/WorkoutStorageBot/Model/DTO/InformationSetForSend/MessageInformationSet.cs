using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Core.Extensions;

namespace WorkoutStorageBot.Model.DTO.InformationSetForSend
{
    internal class MessageInformationSet : IInformationSet
    {
        internal MessageInformationSet(string message, ParseMode parseMode = ParseMode.Html)
        {
            Message = message.ThrowIfNullOrWhiteSpace();
            ParseMode = parseMode;
        }

        internal MessageInformationSet(string message, (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) buttonsSets, ParseMode parseMode = ParseMode.Html) : this(message, parseMode)
        {
            ButtonsSets = buttonsSets;
        }

        internal MessageInformationSet(string message,
                                      (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) buttonsSets,
                                      Dictionary<string, string> additionalParameters, ParseMode parseMode = ParseMode.Html) : this(message, buttonsSets, parseMode)
        {
            AdditionalParameters = additionalParameters;
        }

        internal string Message { get; }
        internal ParseMode ParseMode { get; }
        internal (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) ButtonsSets { get; }
        internal Dictionary<string, string>? AdditionalParameters { get; }

        string IInformationSet.Message => Message;
        ParseMode IInformationSet.ParseMode => ParseMode;
        (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) IInformationSet.ButtonsSets => ButtonsSets;
        Dictionary<string, string>? IInformationSet.AdditionalParameters => AdditionalParameters;
    }
}