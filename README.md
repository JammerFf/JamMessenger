# Jam's Messenger

An unofficial fork of [XIV Instant Messenger](https://github.com/NightmareXIV/XIVInstantMessenger) by NightmareXIV for FINAL FANTASY XIV. Jam's Messenger adds optional quiet handling for shared [XIVKit Room mates](https://github.com/JammerFf/JamPlugins) tells.

## What it do?

- Open or close the main window with `/jamchat`.
- **Settings → Behavior → Quiet Room mates tells** skips the messenger popup, sound and unread badge for matching tells you send or receive. Outgoing trigger tells also leave keyboard focus alone.
- **Hide matching tells from history** also keeps new matching tells out of messenger history and logs. Existing history is not changed.
- Enter the same shared words used in Room mates, without regex syntax. The exact word and its 1–5 brightness variants match. Normal tells are unaffected.


## Switching from XIV Instant Messenger

In Jam's Messenger, go to **Settings > General > Import settings from XIM** and confirm. This copies supported appearance, font, and notification preferences. It leaves stock XIM, quiet trigger words, and both chat histories untouched. If a custom font could not be copied, choose it again in Fonts.

To copy old direct messages separately, open **History > Import chat history from XIM** and confirm. Messages are copied locally into a separate archive and shown alongside Jam's Messenger history. Re-running the import skips duplicates. XIM's original files and Jam's Messenger's existing logs are not changed. If XIM uses per-character logs, import from each character you want to migrate. Reload Jam's Messenger to refresh any conversations that were already loaded.


## Credit and license

Based on XIV Instant Messenger by NightmareXIV. Original authorship is retained in the Git history. Distributed under the [GNU Affero General Public License v3](LICENSE.md).
