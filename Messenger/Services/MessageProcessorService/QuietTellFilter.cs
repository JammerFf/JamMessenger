using System;

namespace Messenger.Services.MessageProcessorService;

internal static class QuietTellFilter
{
    internal enum Handling { Normal, Quiet, Hidden }

    internal static Handling Classify(bool enabled, bool hideFromHistory, bool incoming, string configuredWords, string message)
    {
        if(!Matches(enabled, incoming, configuredWords, message)) return Handling.Normal;
        return hideFromHistory ? Handling.Hidden : Handling.Quiet;
    }

    internal static bool Matches(bool enabled, bool incoming, string configuredWords, string message)
    {
        if(!enabled || !incoming || string.IsNullOrEmpty(configuredWords) || string.IsNullOrEmpty(message))
            return false;

        foreach(var word in configuredWords.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if(!IsSharedWord(word)) continue;
            if(string.Equals(message, word, StringComparison.Ordinal)) return true;
            if(message.Length == word.Length + 1 && message[^1] is >= '1' and <= '5'
                && message.StartsWith(word, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    private static bool IsSharedWord(string word)
    {
        if(word.Length is < 1 or > 48 || !IsLetter(word[0]) || !IsLetter(word[^1])) return false;
        foreach(var c in word)
            if(!IsLetter(c) && c is not (>= '0' and <= '9' or '-' or '_')) return false;
        return true;
    }

    private static bool IsLetter(char c) => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
}
