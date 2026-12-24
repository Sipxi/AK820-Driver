# AK820 Pro Driver

An unofficial, open-source Windows driver replacement for the **AJAZZ AK820 Pro** keyboard, built around
high-quality, audio-reactive lighting.

![Spectrum effect in Lo-fi colors, moving with the music](docs/images/spectrum-lofi.gif)

> **Status: early development.** Audio-reactive lighting and the keyboard's own lighting work over
> the USB cable and the 2.4 GHz dongle on the ANSI AK820 Pro (firmware 1.20). Pictures and GIFs go to the TFT screen
> over the USB cable. Keys, the Fn layer and macros can be edited.
> See [`docs/ROADMAP.md`](docs/ROADMAP.md) for what is planned.

## Features

- **Music mode**: per-key lighting driven by whatever the PC plays (WASAPI loopback), streamed
  live at 30 or 60 FPS. Five effects: spectrum columns, bass pulse, beat ripple, center VU meter
  and sparkle. Sensitivity, smoothness and brightness can be changed while music plays.
- **Palettes**: Classic rainbow colors, or Lo-fi warm amber tones with an adjustable background glow.
- **Smooth hand-off**: when the music stops, the board fades back to its own stored lighting.
- **Keyboard lighting**: every built-in mode with color wheel, brightness, speed and direction, and a
  per-key color editor painted on an on-screen copy of the board. A full backup is taken before the
  first change of a session and can be restored with one click.
- **Desktop app**: live on-screen preview of the board, dark and light themes, tray menu,
  start with Windows, settings remembered between runs, automatic reconnect, battery level,
  screen clock set to the PC time on connect.
- **Live modes**: keys follow the screen colors, show CPU, memory and GPU load, count down a focus
  timer, or send ripples out from every key press.
- **Per-app profiles**: pick a music effect, a live mode or the keyboard's own lighting for a program. It
  switches when the program comes to the front, and your usual lighting returns afterwards.
- **Key remapping**: make any key, alone or with Fn, send another key (with modifiers), a media or
  mouse action, or one of the keyboard's own functions. Changes are listed and confirmed before they are
  written, with a full backup first; factory reset and connection switching are never offered.
- **Macros**: record key sequences with their timing, edit the pauses and put them on any key, to run
  once, several times or until pressed again. The keyboard plays them by itself.
- **Screen pictures**: put any PNG, JPG, BMP, WebP or GIF on the keyboard screen. Crop or fit to
  128×128, a preview in the screen's own colors and timing, and long GIFs thinned to the keyboard's
  132-frame limit without changing their speed. Uploading needs the USB cable.
- **Music hotkeys**: music on or off, next effect, Lo-fi colors and brightness from any program.
- **Diagnostics CLI**: device listing, device info, full read-only backup, LED effect changes
  with automatic backup, and test patterns for the live stream.

## Screenshots

The clips are recorded from the app's live preview, which shows the same frames that are streamed to
the keyboard, while music was playing.

| Spectrum | Bass pulse |
|---|---|
| ![Spectrum effect](docs/images/spectrum.gif) | ![Bass pulse effect](docs/images/bass-pulse.gif) |
| **Beat ripple** | **Center VU** |
| ![Beat ripple effect](docs/images/beat-ripple.gif) | ![Center VU effect](docs/images/center-vu.gif) |
| **Sparkle** | |
| ![Sparkle effect](docs/images/sparkle.gif) | |

| Music, dark theme | Music, light theme |
|---|---|
| ![Music page in the dark theme](docs/images/music-page.png) | ![Music page in the light theme](docs/images/music-page-light.png) |

The Lighting page changes the keyboard's own stored lighting:

![Lighting page with the mode list and the color wheel](docs/images/lighting-page.png)

## Why

The official AJAZZ software is a web driver (WebHID) plus a separate Windows plugin for music
mode, and in practice it is unreliable: the web driver sometimes behaves erratically, and the
music plugin may not start at all. On the AK820 Pro its 2.4 GHz music stream also waits for
acknowledgements the firmware never sends, so it gives up after the first packet of every frame
(details in [`docs/PROTOCOL_VERIFIED.md`](docs/PROTOCOL_VERIFIED.md)).

AK820 Pro Driver aims to be a single native desktop app that:

- drives **per-key, audio-reactive lighting** from the system audio output (WASAPI loopback),
  with proper spectrum analysis, smoothing and beat detection;
- covers what the official driver does: lighting modes, per-key RGB, TFT screen, key remapping,
  macros, profiles;
- adds features the official driver lacks: per-app profiles, typing effects, system monitors on
  keys, Now Playing on the TFT, a scripting CLI and more.

## Hardware

| | |
|---|---|
| Keyboard | AJAZZ AK820 Pro (75 %, 81/82 keys, 128×128 TFT) |
| Connection | 2.4 GHz dongle `0C45:FEFA`, USB cable (Bluetooth not planned yet) |
| OS | Windows 10 / 11 (x64) |

The AK820 name covers several board revisions with **incompatible HID protocols**. The app
selects the protocol from the device's HID collections, never from the product ID alone.
Background: [`docs/COMPARISON_MODDER.md`](docs/COMPARISON_MODDER.md).

## Safety

The keyboard is real hardware, and a bad packet can brick it or wipe its configuration. The app
enforces this in code, not only in documentation:

- Every outgoing report passes an **opcode safety policy** in the transport layer: an explicit
  allowlist per feature, plus a hard denylist (firmware/OTA, flash download, factory reset,
  calibration) that no configuration can override. Unknown opcodes are refused.
- Persistent settings are read and **backed up to JSON** before the first write.
- Live lighting is streamed only through commands verified to be RAM-only, so the keyboard's
  flash memory doesn't wear out.

The app never updates firmware. Use it at your own risk; see the license.

## Installing

Download `AK820ProDriver.exe` from the [releases page](https://github.com/Sipxi/AK820-Driver/releases)
(or build it, see below) and put it anywhere,
for example `%LOCALAPPDATA%\Programs\AK820ProDriver`. It is a single self-contained executable; no
.NET installation is needed. Settings, logs and backups live in `%APPDATA%\AK820ProDriver`.

Version 0.1.0 was called KeyPulse (`KeyPulse.exe`). On first start the app copies its settings and backups from
`%APPDATA%\KeyPulse`; the old folder is left in place and can be deleted afterwards.

Close the official web driver before using the app, so the two do not talk to the keyboard at
the same time.

## Music hotkeys

| Action | Default |
|---|---|
| Music on or off | `Ctrl+Alt+Shift+M` |
| Next music effect | `Ctrl+Alt+Shift+E` |
| Lo-fi colors on or off | `Ctrl+Alt+Shift+P` |
| Music brighter / darker | `Ctrl+Alt+Shift+Up` / `Ctrl+Alt+Shift+Down` |

These global hotkeys control music mode from any program, also while the app is in the tray. They can be
changed or turned off on the Settings page. The app registers the combinations with Windows
(`RegisterHotKey`), so the hotkeys do not let it see anything else you type.

## Live modes

| Mode | What the keyboard shows |
|---|---|
| Screen colors | Each key takes the color of its part of the main monitor |
| System monitor | CPU on the F-row, memory on the digits, GPU on Q to P |
| Timer | Focus time and breaks counting down on the F-row, with a soft pulse at the end |
| Key ripples | A ring spreading from every key you press |

Only one thing can stream at a time, so a live mode turns music mode off and the other way round. Like
music, live modes are streamed to RAM and never written to the keyboard's flash. They keep the keyboard
lit the whole time they are on, so they use more battery than its own lighting.

**Privacy.** Screen colors reads the screen in memory, shrinks it to a few pixels and never saves it. Key
ripples has to see which keys you press: a keyboard hook is installed while that mode is on and removed
when it is turned off. A key press is only turned into a position on the board; nothing is saved, logged
or sent anywhere.

## Building

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet build
dotnet test

# Single self-contained executable in artifacts\publish\win-x64
./scripts/publish.ps1
```

## Command-line tools

```powershell
# List HID collections of the keyboard / dongle (sends nothing)
dotnet run --project src/Ak820Driver.Cli -- list [--all]

# Read device info: firmware, model, lighting version (one read-only query)
dotnet run --project src/Ak820Driver.Cli -- info [--dongle] [--debug]

# Back up every stored setting to %APPDATA%\AK820ProDriver\backups (read-only)
dotnet run --project src/Ak820Driver.Cli -- backup [--dongle] [--debug]

# Change or restore the keyboard's own LED effect (backs up first, then verifies)
dotnet run --project src/Ak820Driver.Cli -- effect set --color FF4D00 [--brightness 1-6] [--speed 1-6] [--dongle]
dotnet run --project src/Ak820Driver.Cli -- effect restore <backup.json> [--dongle]

# Music mode without the app
dotnet run --project src/Ak820Driver.Cli -- music --dongle [--effect spectrum|bass|ripple|vu|sparkle] [--sensitivity 0.25-4]
```

`--debug` logs every packet to `%APPDATA%\AK820ProDriver\logs\packets.log`. Run the CLI without
arguments for the full list, including live stream test patterns.

## Project structure

```
src/
  Ak820Driver.Core/       domain types: devices, colors, layouts, frames
  Ak820Driver.Protocol/   pure packet encoding/decoding and the opcode safety policy (no I/O)
  Ak820Driver.Device/     HID transport (HidSharp), device discovery, backups, live stream
  Ak820Driver.Audio/      loopback capture and spectrum analysis
  Ak820Driver.Effects/    music effects, render loop and music session
  Ak820Driver.App/        Avalonia desktop app and tray
  Ak820Driver.Cli/        diagnostics CLI
tests/                 xUnit tests
docs/                  protocol research, roadmap, verified findings
layouts/               key layouts extracted from the official driver configs
scripts/               build helpers
```

The protocol layer is pure and fully unit-tested without hardware. The HID transport sits behind
an interface, so tests and dry runs can use a fake or recording transport.

## Documentation

- [`docs/RESEARCH_NOTES.md`](docs/RESEARCH_NOTES.md): protocol hypotheses from the official driver
- [`docs/COMPARISON_MODDER.md`](docs/COMPARISON_MODDER.md): comparison with community research
- [`docs/PROTOCOL_VERIFIED.md`](docs/PROTOCOL_VERIFIED.md): facts confirmed on real hardware
- [`docs/SNIFFING.md`](docs/SNIFFING.md): capturing USB traffic as ground truth
- [`docs/ROADMAP.md`](docs/ROADMAP.md): phases and feature list

## Acknowledgements

Protocol research builds on the work of these MIT-licensed community projects:

- [wsclx/ak820pro-modder](https://github.com/wsclx/ak820pro-modder)
- [gha-projects/ak820-mac](https://github.com/gha-projects/ak820-mac)

## Disclaimer

AK820 Pro Driver is an unofficial, independent project. It is not affiliated with, endorsed by or supported by AJAZZ.
"AJAZZ" and "AK820" are trademarks of their respective owners.

## License

[MIT](LICENSE) © Sipxi
