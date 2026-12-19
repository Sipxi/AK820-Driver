# AK820-Driver

An open-source Windows driver replacement for the **AJAZZ AK820 Pro** keyboard, built around
high-quality, audio-reactive lighting.

> **Status: early development (Phase 1: read-only communication).** The app does not change any
> keyboard setting yet. The current build lists HID devices and reads device information.
> See [`docs/ROADMAP.md`](docs/ROADMAP.md) for what is planned.

## Why

The official AJAZZ software is a web driver (WebHID) plus a separate Windows plugin for music
mode. AK820-Driver aims to be a single native desktop app that:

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

## Building

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet build
dotnet test
```

## Usage

```powershell
# List HID collections of the keyboard / dongle (read-only)
dotnet run --project src/KeyPulse.Cli -- list

# List HID collections of every vendor (read-only)
dotnet run --project src/KeyPulse.Cli -- list --all

# Read device info: firmware, model, lighting version (sends one read-only query)
dotnet run --project src/KeyPulse.Cli -- info            # USB cable
dotnet run --project src/KeyPulse.Cli -- info --dongle   # 2.4 GHz dongle
dotnet run --project src/KeyPulse.Cli -- info --debug    # also log packets to %APPDATA%\KeyPulse\logs

# Back up every stored setting to %APPDATA%\KeyPulse\backups (read-only)
dotnet run --project src/KeyPulse.Cli -- backup [--dongle] [--debug]
```

## Project structure

The code uses the internal name **KeyPulse** for its assemblies and namespaces.

```
src/
  KeyPulse.Core/       domain types: devices, colors, layouts, frames
  KeyPulse.Protocol/   pure packet encoding/decoding and the opcode safety policy (no I/O)
  KeyPulse.Device/     HID transport (HidSharp) and device discovery
  KeyPulse.Audio/      loopback capture and spectrum analysis
  KeyPulse.Effects/    lighting effect engine
  KeyPulse.Cli/        diagnostics CLI
tests/                 xUnit tests
docs/                  protocol research, roadmap, verified findings
layouts/               key layouts extracted from the official driver configs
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

AK820-Driver is an independent project. It is not affiliated with, endorsed by or supported by AJAZZ.
"AJAZZ" and "AK820" are trademarks of their respective owners.

## License

[MIT](LICENSE) © Sipxi
