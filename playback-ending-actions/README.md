# Playback ending actions for Jellyfin

When the people you choose have watched every episode of a series, this plug-in lists it on a page in the Dashboard.
For each series you choose **Keep**, or **Move to holding folder**. A move puts the series folder in a holding folder
outside your libraries, and **Put back** returns it.

**Nothing is ever deleted.** A move only renames the folder on the same disk: it never copies and never removes a file.
It refuses a holding folder inside a library, a whole library, a folder outside every library, and a series someone is
watching now. **Practice mode is active by default**: a move only says what it would do until you clear it and save.

**Version 0.1.0 is a first build.** Read [CHANGELOG.md](CHANGELOG.md).

## What it does

- **Whose watching counts:** a series is finished when every person you tick has watched every episode. Specials do not
  count. Until you tick someone, nothing is found.
- **Find finished series:** a scheduled task, every night at 04:10, and a Check now button. It only reads.
- **Keep:** the series is not offered again unless new episodes arrive.
- **Move to holding folder:** the series folder is renamed into the holding folder, then Jellyfin scans the library so
  the series leaves it. If the name is taken, a number is added. **Put back** moves it home again, unless something is
  there now.
- It needs nothing from Starboard. Starboard's Recently finished list and its library cleanup can use the same holding
  folder by design, but nothing here depends on them.

## Install

Add `https://raw.githubusercontent.com/TheMightyTRex/jellyfin-plugins/main/manifest.json` in Jellyfin (Dashboard,
Plugins, Repositories), then install **Playback ending actions** and restart Jellyfin. It is not in the repository
until it is released.

## Build and test

```
JELLYFIN_TARGET=12 tools/dotnet.sh playback-ending-actions test tests/Jellyfin.Plugin.PlaybackEndingActions.Tests
JELLYFIN_TARGET=10.11 tools/dotnet.sh playback-ending-actions test tests/Jellyfin.Plugin.PlaybackEndingActions.Tests
```

Licence: GPLv3.
