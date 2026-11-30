# Changelog

All notable changes to Direct play advisor for Jellyfin are listed here, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), with dates written as in the TRex Design System. Each
release has two builds, one for Jellyfin 12 and one for Jellyfin 10.11.

## [Unreleased]

## [0.1.1.0] for Jellyfin 12 and [0.1.0.0] for Jellyfin 10.11 (not yet released)

### Added

- **Check direct play:** a scheduled task, every night at 03:40 for at most 30 minutes, that asks Jellyfin what would
  happen to each film and episode on each person's known devices. It reads one title at a time, titles never checked
  first, at most 500 in a check.
- **Direct play advisor page:** lists the titles that would be converted, or only repacked, by person and device, with
  the reason in plain words, and a Check now button. Devices that have told Jellyfin nothing are listed as not known.
- **Settings:** which people to check, devices to leave out, the most titles in a check, and an optional tag,
  Transcodes on some devices, that is inactive by default.
