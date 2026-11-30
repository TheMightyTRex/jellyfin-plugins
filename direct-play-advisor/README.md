# Direct play advisor for Jellyfin

Jellyfin converts (transcodes) a film while it plays when a device cannot play the file as it is. That uses the
server's processor and can lower the quality. Direct play advisor asks Jellyfin, for each person's known devices,
what would happen to each film and episode, and lists the ones that would be converted, with the reason in plain
words.

**It only reads.** It never changes, moves or deletes a file. The one thing it can write, only when you choose it, is a
tag on the titles that would be converted.

**Version 0.1.0 is a first build.** Its unit tests run Jellyfin's own stream builder for both builds. The Jellyfin 12
build was also run on a throwaway Jellyfin 12.4 with two test films: it loaded, the page and the scheduled task worked,
and the film in a format the test device cannot play was listed as converted. The Jellyfin 10.11 build has not run on a
real server yet. Read [CHANGELOG.md](CHANGELOG.md).

## What it does

- A scheduled task, **Check direct play** (Dashboard, Scheduled Tasks), runs every night at 03:40 for at most 30
  minutes. It reads one title at a time, titles never checked first, then the ones checked longest ago, at most 500 in
  a check (you can change that, from 100 to 5000).
- For each person's devices that have told Jellyfin what they play, it asks Jellyfin's own stream builder the question
  Jellyfin asks at play time, so the answer matches what would happen.
- The **Direct play advisor** page in the Dashboard lists each title that would not play as it is: who, which device,
  whether the picture is converted or only the sound or file type is repacked, and why.
- A device whose app has told Jellyfin nothing is listed as not known. It is never counted as playing. Jellyfin keeps
  what an app reports only until the app reports again, so after Jellyfin restarts some devices read as not known until
  they are next used.
- Optional: tag each title that would be converted with **Transcodes on some devices**, so any Jellyfin app can search
  for it. Inactive by default. Switching it off takes the tag away at the next check.

## What it does not do

It does not re-encode or fix files. For that, Starboard's Direct play plug-in or a tool such as Tdarr does the work.
It needs nothing from Starboard.

## Install

Add the repository `https://raw.githubusercontent.com/TheMightyTRex/jellyfin-plugins/main/manifest.json` in Jellyfin
(Dashboard, Plugins, Repositories), then install **Direct play advisor** from the catalogue and restart Jellyfin. It
is not in the repository until it is released.

## Build and test

```
JELLYFIN_TARGET=12 tools/dotnet.sh direct-play-advisor test tests/Jellyfin.Plugin.DirectPlayAdvisor.Tests
JELLYFIN_TARGET=10.11 tools/dotnet.sh direct-play-advisor test tests/Jellyfin.Plugin.DirectPlayAdvisor.Tests
```

Licence: GPLv3.
