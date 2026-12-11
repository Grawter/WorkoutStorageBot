using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Core.Extensions;

namespace WorkoutStorageBot.Model.DTO.InformationSetForSend
{
    internal class FileInformationSet : IInformationSet
    {
        internal FileInformationSet(Stream stream, string fileName, string message, ParseMode parseMode = ParseMode.Html)
        {
            Stream = stream;
            FileName = fileName;
            Message = message.ThrowIfNullOrWhiteSpace();
            ParseMode = parseMode;
        }

        internal FileInformationSet(Stream stream, string fileName, string message, (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) buttonsSets, ParseMode parseMode = ParseMode.Html) 
            : this(stream, fileName, message, parseMode)
        {
            ButtonsSets = buttonsSets;
        }

        internal FileInformationSet(Stream stream,
                                    string fileName,
                                    string message,
                                    (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) buttonsSets,
                                    Dictionary<string, string> additionalParameters, ParseMode parseMode = ParseMode.Html) : this(stream, fileName, message, buttonsSets, parseMode)
        {
            AdditionalParameters = additionalParameters;
        }

        internal string Message { get; }
        internal ParseMode ParseMode { get; }
        internal (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) ButtonsSets { get; }
        internal Dictionary<string, string>? AdditionalParameters { get; }

        internal string FileName { get; }
        internal Stream Stream { get; }

        string IInformationSet.Message => Message;
        ParseMode IInformationSet.ParseMode => ParseMode;
        (ButtonsSet buttonsSet, ButtonsSet backButtonsSet) IInformationSet.ButtonsSets => ButtonsSets;
        Dictionary<string, string>? IInformationSet.AdditionalParameters => AdditionalParameters;
    }
}