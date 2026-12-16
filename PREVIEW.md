# Jam's Messenger (local preview)

Unofficial fork of [XIV Instant Messenger](https://github.com/NightmareXIV/XIVInstantMessenger) by NightmareXIV. The original source and notices are retained under the [GNU AGPLv3](LICENSE.md).

Disable stock XIM temporarily before loading JamMessenger.dll as a Dalamud development plugin. Use /jamchat to toggle the main window. To configure quiet tells, open it and go to Settings > Behavior > Quiet Room mates tells. Enter the same shared words you use in Room mates, separated by commas and without regex syntax. The exact case-sensitive word and its 0–5 brightness variants are quiet in both directions. Ordinary tells are unchanged. Quiet tells are saved under the normal history rules unless you turn on **Hide matching tells from history**. This option skips both conversations and logs for new matching tells without removing existing history. Keep XIVKit's own quiet option on to mute the game's notification as well.

This preview uses the normal Dalamud texture decoder, without animated emoji playback. BetterTTV downloads are off by default. It neither migrates stock XIM data nor modifies the JamPlugins installer feed.

Run matching checks: dotnet run --project Tests/QuietTell.Tests.csproj -c Release

### XIM settings import

Open Settings > General > **Import settings from XIM**, then confirm. Stock XIM does not need to be running. Import copies supported appearance, font, and notification preferences locally. It does not import history, drafts, engagements, proxy settings, log paths, or quiet trigger words. If a custom font is not supported, reselect it in Fonts.
