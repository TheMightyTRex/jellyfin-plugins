# Changelog

All notable changes to Playback ending actions for Jellyfin are listed here, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), with dates written as in the TRex Design System. Each
release has two builds, one for Jellyfin 12 and one for Jellyfin 10.11.

## [Unreleased]

## [0.1.1.0] for Jellyfin 12 and [0.1.0.0] for Jellyfin 10.11 (not yet released)

### Added

- **Find finished series:** a scheduled task, every night at 04:10, that lists the series every chosen person has
  watched to the end. Reads only.
- **Playback ending actions page:** lists them with Keep, Move to holding folder and Put back, plain messages, and a
  Check now button.
- **Practice mode:** active by default, so a move only says what it would do.
- **Safe moves:** a move only renames the folder on the same disk, never copies or deletes, and refuses a holding folder
  inside a library, a whole library, a folder outside every library and a series someone is watching.
