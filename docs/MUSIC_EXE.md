# Music.exe (official music plugin): static triage

Date: 2026-12-19. The file was downloaded into an isolated scratch folder and **never executed**.

- URL: `https://config.driveall.cn/music/v2/Music.exe`
- Size: 7 396 984 bytes
- SHA-256: `1216aa4818f5054f16b523247117dcff6cb377254cb495781a8ed4c09b1ee0fd`

## What it is

It is **not the plugin itself but an installer**:

- PE32 (x86), sections `.itext` / `.didata` = Embarcadero Delphi, ~6.5 MB overlay after the sections.
- Manifest `JR.Inno.Setup`, strings `Inno Setup Setup Data (6.1.…)`.
- Version info: CompanyName `MusicPlug`, FileDescription `Music Setup`, ProductName `Music`.
- No `.NET` CLR header; no HID or WASAPI strings in the stub (they are inside the compressed payload).

## Next step (needs OK)

Unpack the payload **without running it** using `innoextract` (open-source, extracts Inno Setup
archives statically). Then triage the real plugin binary the same way:
.NET → ILSpy; native → Ghidra. Look for: the HTTP server on `127.0.0.1:9191`, the HID writes
(expected: `AA 35 …` V1 packets or something else), the audio capture API.

## Is it still worth it?

Less than we thought. `docs/COMPARISON_MODDER.md` §2: our board is probably a **music V2** board,
and V2 is streamed by the browser itself. For amplitude the browser uses its own
`getDisplayMedia` audio capture when active, otherwise the plugin's `GET /api/audio/amplitude`
(`driver-excerpts/music-v2-frame-builder.js`, bundle lines 155823–155835). So for V2 the plugin is
only an optional amplitude source. The V1 packet meaning is already documented by gha-projects.
Unpacking stays useful as a cross-check, but it is no longer on the critical path.
