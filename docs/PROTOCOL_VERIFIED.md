# Protocol: verified on real hardware

Only things confirmed on the physical AK820 Pro go here. Hypotheses stay in `RESEARCH_NOTES.md`.

Template for each entry:

```
## <command / fact>
- Date:
- Connection: dongle 2.4G / USB / BT
- Firmware: (from GET_DEVICE_INFO)
- Sent (hex):
- Received (hex):
- Keyboard did:
- Conclusion / matches RESEARCH_NOTES §?:
```

---

## HID enumeration (no packets sent)
- Date: 2026-12-19
- Connection: USB cable and 2.4G dongle plugged in at the same time
- Firmware: unknown (GET_DEVICE_INFO not sent yet)
- Tool: `keypulse list`

Wired `0C45:880D`, product "AK820", manufacturer "hfdic". Report lengths include the report ID byte.

| Usage | In | Out | Feature | Role |
|---|---|---|---|---|
| 0x0001/0x06 | 9 | 2 | 0 | boot keyboard |
| 0x0001/0x02, 0x0001/0x06, 0x000C/0x01, 0x0001/0x80 | | | | mouse, NKRO keyboard, consumer, system control |
| 0xFF67/0x61 | 65 | 4105 | 65 | TFT upload |
| 0xFF68/0x61 | 65 | 65 | 0 | control |
| 0xFF70/0x71 | 65 | 65 | 0 | unknown, not documented anywhere |

Dongle `0C45:FEFA`, product "2.4G Dongle": 0xFF60/0x61 (65/65), 0xFF59/0x61 (65/65), plus standard
keyboard, mouse, consumer, system control, 0x0001/0x0E and 0xFFFF/0x01 input collections.

Conclusions:
- Wired PID is **0x880D**, the ANSI entry in the web driver's configs (music v2). Layout: ANSI.
- Wired board has FF68 + FF67 and no FF13: **web protocol (profile A)**, AA/55 frames on FF68.
- Matches RESEARCH_NOTES §2 for the dongle; corrects the wired PID guesses (0x800A / 0x8049).

## GET_DEVICE_INFO (0x10) over USB
- Date: 2026-12-19
- Connection: USB cable, collection 0xFF68 of `0C45:880D`
- Firmware: 1.20
- Tool: `keypulse info --debug`, response in ~7 ms on the first attempt

Sent (64 bytes, report ID 0 not shown):
```
AA 10 30 00 00 00 01 00  00 … 00
```
Received:
```
55 10 30 00 00 00 00 00
40 00 00 0C 45 0C 06 80 20 01 00 00 01 00 46 00 00 00 02 00 00 00 84 00 FF 00 FF 00 00 00 00 01
00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 (+ trailing zeros)
```

Decoded with the RESEARCH_NOTES §5 layout (all offsets give plausible values):

| Field | Value | Note |
|---|---|---|
| romSize | 64 | |
| macroSpaceSize | not reported (flag 0) | driver then assumes 512 |
| vid / pid | 0x0C45 / **0x8006** | internal PID differs from the USB PID 0x880D |
| firmware | **1.20** (0x0120) | newer than any version in community notes |
| sensor | 0 | keyboard |
| manufacturer / product | **1 / 70** | selects `3141-65274-2.4G Dongle-1-70` (ANSI, music v2) |
| workMode | 0 | wired |
| battery / charge | 0 / 2 | |
| currentProfile / maxProfile | 0 / 0 | |
| tftMaxFrames / gifMaxFrames / ledMaxFrames | 132 / 255 / 255 | |
| tftDirection | 0 | screen present |
| frameVersion | **0** | normal 500 ms timeouts |
| lightingVersion | **1** | enables the 2.4G RGB565 music stream (0x3C) in the driver |
| externalVersion | 0x0000 | |

Conclusions:
- AA/55 framing, report ID 0, 64-byte reports and the device info layout are **verified** on this board.
- The board is the ANSI music-v2 variant. Music V2 per-key streaming is the path to pursue.
- The keyboard did nothing visible, as expected for a query.

## GET_DEVICE_INFO (0x10) over the 2.4G dongle
- Date: 2026-12-19
- Connection: 2.4G dongle `0C45:FEFA`, collection 0xFF60, cable unplugged, keyboard awake
- Firmware: 1.20
- Tool: `keypulse info --dongle --debug`, response in ~7 ms on the first attempt

Sent: the same 64-byte frame as over USB (`AA 10 30 00 00 00 01 00`, then zeros).

Received:
```
55 10 30 00 00 00 00 00
40 00 00 0C 45 0C 06 80 20 01 00 00 01 00 46 00 02 64 00 00 00 00 84 00 FF 00 FF 00 00 00 00 01
00 … 00 AA 55   (bytes 62–63 of the report are AA 55)
```

Differences from the USB answer: workMode **2** (2.4G), battery **100**, charge status 0.
Everything else is identical, including manufacturer 1 / product 70 and lightingVersion 1.

Conclusions:
- The FEFA dongle speaks the **same AA/55 web protocol** on 0xFF60 with 64-byte reports. It is
  not the old 32-byte checksummed receiver protocol (0xFDFD).
- The dongle forwards GET_DEVICE_INFO to the keyboard (battery and work mode come from the board).
- The dongle appends `AA 55` at the end of its response report; USB responses do not. Not
  needed for parsing; noted in case it matters for longer transfers.

## Read-only backup over the 2.4G dongle
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Tool: `keypulse backup --dongle --debug`, 65 GET frames, every one answered on the first attempt
- Sent: GET_DEVICE_INFO, GET_GAME_MODE (56 B), GET_LED_EFFECT (16 B), GET_CUSTOM_LED_DATA (512 B),
  GET_KEY (512 B), GET_FN_KEY (512 B), GET_DEFAULT_FN_KEY_MATRIX (512 B), GET_MACRO (index 400 B + blocks)
- Keyboard did: nothing visible

| Region | What came back | Conclusion |
|---|---|---|
| led-effect | `00 FF 4D 00 00 00 00 00 00 06 06 00 00 00 00 00` | mode 0, color FF4D00, brightness **6**, speed **6** on the wire. Range is 1–6 here, not 0–5 as ak820pro-modder says. Check bytes 14–15 read back as 0, not AA 55. |
| key-matrix | `02 00 29 00`, `02 00 3A 00`, … | slot = [pageType, param1, param2, param3]; page 2 = KEYBOARD, param2 = HID usage (0x29 Esc, 0x3A F1) |
| fn-key-matrix | starts `0D 00 00 4B` | page 13 = FUNC for Fn+Esc |
| default-fn-key-matrix | answered | supported on this board |
| custom-led-data | `[id, 0, 0, 0]` × 128 | all stored per-key colors are black |
| game-mode | `00 00 00 05 02 06 …` | sleepTime 5, keyDelay 2, reportRate 6 |
| macro-index | slot 0 at offset 400 | header `0C 00 00 00` = 6 actions (stored doubled); actions use flags 0xB0/0x30 (keyboard press/release) |

- Full 56-byte response chunks over the dongle carry data to the end. The `AA 55` trailer seen in
  the device info response only fills unused bytes.
- Backup file: `%APPDATA%\KeyPulse\backups\backup-20261219-170642-FEFA.json` (local, not committed).

## SET_LED_EFFECT (0x23): no-op write over the 2.4G dongle
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Tool: `keypulse effect restore <fresh backup> --dongle --debug` (full backup first, then one write, then one read)
- Sent: `AA 23 10 00 00 00 01 00` + `00 FF 4D 00 FF 00 00 00 00 06 06 00 00 00 AA 55` (the effect already active)
- Received: `55 23 10 00 00 00 00 00` + the same 16 bytes echoed back, answered in about 5 ms
- Read back with GET_LED_EFFECT: `00 FF 4D 00 FF 00 00 00 00 06 06 00 00 00 AA 55`
- Keyboard did: nothing visible (lighting was off: mode 0x00)

Conclusions:
- The frame layout from the driver is accepted: write length 16 at address 0, last-packet flag set.
- The response echoes the written payload.
- The firmware stores all 16 bytes as sent. Before this write, bytes 4 and 14–15 read as 0, so the
  previous effect was not written by the official driver (factory default or on-board Fn shortcut).
- Whether SET_LED_EFFECT persists to flash is not known yet. Treat it as persistent: never call it per frame.

## LED effect modes and a visible color change over the 2.4G dongle
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Lighting turned on with an on-board Fn shortcut, then read with GET_LED_EFFECT:
  `01 FF 4D 00 FF 00 00 00 00 06 06 00 00 00 AA 55`. The shortcut changed only byte 0.
- `keypulse effect set --color FF0000`: wrote `01 FF 00 00 FF 00 00 00 00 06 06 00 00 00 AA 55`,
  read back identical. Keyboard did: every key turned solid red.
- `keypulse effect restore <backup>`: wrote the orange effect back, read back identical.

| Mode byte | Seen as |
|---|---|
| 0x00 | lighting off |
| 0x01 | static, all keys one color |

## SET_MUSIC_DATA_24G_64_BYTE (0x3C): live per-key frames over the 2.4G dongle
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20, LED effect static orange (mode 0x01, FF4D00)
- Frame: 81 lit LEDs in the keyList order of config "3141-65274-2.4G Dongle-1-70", RGB565 big-endian,
  162 bytes in three chunks: `AA 3C 38 00 00 00 00 00`, `AA 3C 38 38 00 00 00 00`, `AA 3C 32 70 00 00 01 00`
  (byte 5 = level 0, byte 6 = last-packet flag on the final chunk only). Red = `F8 00` per LED.

| Test | Keyboard answered | Keyboard did |
|---|---|---|
| Chunk 0 only, waiting 200 ms for an answer (driver behaviour) | nothing | not observed |
| All three chunks back to back, then listening 300 ms | nothing | all keys flashed red, then back to orange |
| `frame --hold 5`: full frame every 50 ms (101 frames) | nothing | solid red for exactly 5 s, then back to orange |

Conclusions:
- **0x3C is the live per-key path on this board.** Frames are shown immediately and the stored
  effect comes back as soon as frames stop, so the stream lives in RAM and does not touch the saved
  effect. Safe for continuous streaming (safety rule 8).
- **The firmware never answers 0x3C.** The official driver waits 10 ms per chunk with no retries and
  drops the rest of the frame on a timeout, so it can only ever deliver the first chunk (28 LEDs).
  Possibly why music mode does not work through the official software on this board.
- 20 FPS with writes back to back is accepted without the write call blocking. Higher rates not measured yet.
- Open: is the LED order the keyList order (needs a per-key test), what does the level byte do.

## LED order of the live stream
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Tool: `keypulse chase --dongle` (one white key, all others black, 300 ms per key, 20 FPS frames),
  then `chase --keys "↑,↓,→,←" --step-ms 1500`
- Keyboard did: the light went through all 81 keys in order with no gaps or doubles; the arrow
  keys lit exactly as named.

Conclusion: the 0x3C payload order is the keyList order of config 1-70 with `disabledLight` keys
removed. `layouts/ak820pro-ansi.json` (generated from that config) is **VERIFIED**.

## Live stream frame rate
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Tool: `keypulse sweep --dongle --fps N --seconds 5` (a soft bar sliding across the columns, full
  81-LED frame each tick, chunks written back to back)

| Target | Achieved (host) | Slowest frame write | Keyboard did |
|---|---|---|---|
| 20 FPS | 20.0 FPS | 3.5 ms | smooth, no flicker |
| 30 FPS | 30.3 FPS | 4.2 ms | smooth, no flicker |
| 60 FPS | 62.5 FPS | 3.6 ms | smooth, no flicker |

Conclusions:
- The dongle takes a full frame in about 3–4 ms and does not slow down at 60 FPS.
- The keyboard shows every rate smoothly with no fallback to the stored effect between frames.
- 62.5 instead of 60: `PeriodicTimer` follows the default ~15.6 ms Windows timer. The render loop
  needs a high-resolution timer for exact rates.

## Audio-reactive lighting, first run
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Tool: `keypulse music --dongle --effect spectrum|bass --seconds 30`, 30 FPS, WASAPI loopback of the
  default output device (Steinberg UR22mkII line out)
- Result: 900 frames per 30 s run, no dropped ticks, slowest frame (analyze + render + send) 21 ms.
- Keyboard did: spectrum columns followed bass and treble separately; bass pulse flashed on the kick.
  Latency between sound and light not noticeable by eye. Sensitivity could be a little higher.

## Audio-reactive lighting, second run
- Date: 2026-12-19
- Connection: 2.4G dongle, firmware 1.20
- Tool: `keypulse music --dongle --effect ripple|vu|sparkle --sensitivity 1.5 --seconds 20`
- Result: 600 frames per run, slowest frame 20 ms.
- Keyboard did: ripple rings followed the beat; the VU meter reached the edges often at sensitivity 1.5;
  sparkle was too sparse (spark rate doubled afterwards). On a pause in the music the board faded
  to the stored orange effect and back into the music effect when it resumed.

## LED effect modes from the desktop app
- Date: 2026-12-20
- Connection: 2.4G dongle, firmware 1.20
- Tool: KeyPulse app, Lighting page (SET_LED_EFFECT with a full backup before the first write)
- Mode IDs 1–19 from the official driver's `defalutLightingModeList` were tried with color, speed,
  brightness and direction changes, then the session was undone from the backup.
- Keyboard did: every mode showed its animation and followed color, speed, brightness and
  direction, except **mode 3 ("dark on press")**, which showed no effect. It is left out of the app.
- Direction byte: 0 right, 1 left (horizontal modes), 2 up, 3 down (vertical modes), as in the driver.

## SET_CUSTOM_LED_DATA (0x24): per-key colors from the desktop app
- Date: 2026-12-20
- Connection: 2.4G dongle, firmware 1.20
- Tool: KeyPulse app, Lighting page, "Per-key colors" (full backup before the first write)
- Sent: SET_LED_EFFECT with mode 0x80, then 512 bytes of `[led index, R, G, B]` × 128 in 10 frames
  (2 s timeout per frame, as in the driver), then read back with GET_CUSTOM_LED_DATA.
- Keyboard did: painted keys lit in their colors, unpainted keys stayed dark; "fill all" and
  "clear" worked; undo restored the previous lighting from the backup.
- Conclusion: slot N holds LED index N; the layout's `ledIndex` addresses the slot directly.

## SET_TEMPORARY_COMMAND_DATA (0x34): screen clock
- Date: 2026-12-20
- Connection: 2.4G dongle, firmware 1.20 (the official driver offers its screen page only over USB)
- Tool: `ak820 clock sync --dongle --debug`, then `--time 12:34`, then the PC time again; one attempt each
- Sent: `AA 34 18 00 00 00 01 00` + `5A 01 5A yy mm dd hh mm ss weekday` (Sunday 0), zeros to 24 bytes.
- Received: `55 34 18 00 …` echoing the payload, in about 15–25 ms.
- Keyboard did: the screen clock showed 12:34, then the real time again after the third send.
- Conclusion: the clock can be set over the dongle; no cable needed. Whether it survives a power-off
  was not checked.

## SET_TFT_USER_ANIMATION (0x50): still picture over the cable
- Date: 2026-12-20
- Connection: USB cable, firmware 1.20, TFT upload collection 0xFF67 (4104-byte output reports)
- Tool: `ak820 screen test-pattern --debug`; device info read first (byte order 0, 132 frames max)
- Sent: 9 reports `AA 50 idx 00 09 00 50 06` + 4096 content bytes. Content = 256-byte header
  (`01 00`, then `FF`) + one 128x128 RGB565 frame, low byte first.
- Received: one `55 41 idx 00 09 00 50 06 …` per report, about 105 ms each; the last one took about 700 ms.
- Keyboard did: showed red top-left, green top-right, blue bottom-left, white bottom-right and a black
  arrow pointing up. Byte order, orientation and header layout are right.
- Conclusion: still pictures upload over the cable. The old picture is replaced and cannot be read back.

## SET_TFT_USER_ANIMATION (0x50): animation and frame delay unit
- Date: 2026-12-20
- Connection: USB cable, firmware 1.20
- Tool: `ak820 screen test-animation --debug`: 8 frames, digits 1 to 8 on different colors, 500 ms each
- Sent: 65 reports; header `08 FA FA FA FA FA FA FA 00`, then `FF`. Every report answered with `55 41`;
  the whole upload took about 11 s.
- Keyboard did: looped the digits 1 to 8; 1 to 8 took about 4 s by eye (7 delays of 500 ms = 3.5 s).
- Conclusion: the delay unit is 2 ms, as in the official driver (GIF hundredths × 5), not 5 ms.
  How long the last frame stays before the loop restarts was not measured.

## SET_TFT_SCREEN_PAGE (0x52): page 0
- Date: 2026-12-20
- Connection: USB cable, firmware 1.20, control collection 0xFF68
- Tool: `ak820 screen home --debug`, one attempt
- Sent: `AA 52 01 00 00 00 01 00 00`, zeros after.
- Received: `55 52 01 …` in 7 ms.
- Keyboard did: nothing visible; the uploaded test animation stayed on screen, the clock did not come back.
- Conclusion: page 0 is not "go back to the clock" on this board, or the command needs something else.
  Other page numbers are unknown and were not tried.

## SET_TFT_USER_ANIMATION (0x50): GIF upload from the desktop app
- Date: 2026-12-22
- Connection: USB cable, firmware 1.20; the app read device info on 0xFF68 (132 frames, byte order 0)
- Tool: AK820 Pro Driver, Screen page, a 37-frame pixel-art GIF, Crop
- Sent: 297 reports on 0xFF67 (256-byte header + 37 frames), every one answered with `55 41`.
- Keyboard did: showed and played the GIF.
- Conclusion: the app's upload path (Imaging → WiredScreen → ScreenUploader) works end to end.
  Still not measured: how long the last frame stays before the loop restarts.

## GET_LED_DATA (0x32): live per-key frames over the USB cable
- Date: 2026-12-22
- Connection: USB cable `0C45:880D`, control collection 0xFF68 (64-byte reports), firmware 1.20;
  device info over the cable: product 70, lighting version 1, frame version 0. Dongle also plugged in.
- Tool: `ak820 frame --color FF0000 --cable --debug`, then the same with `--hold 5` (twice each)
- Frame: 81 lit keys as `[led index, R, G, B]` in key-list order (the layout's `ledIndex`), 324 bytes in
  six chunks: `AA 32 38 00 00 00 00 00` … `AA 32 2C 18 01 00 01 00` (byte 5 = level 0, byte 6 = last-packet
  flag on the final chunk only). First data bytes `00 FF 00 00 01 FF 00 00`.

| Test | Keyboard answered | Keyboard did |
|---|---|---|
| One frame, waiting up to 200 ms per chunk, no resend | `55 32` for every chunk with its length and address; whole frame 12.3 ms | all keys flashed red, then back to the stored effect |
| `--hold 5`: full frame every 50 ms, 50 ms per chunk, no resend | 101 of 101 frames answered, 0 dropped; 12.5 ms average, 13.8 ms slowest | solid red for 5 s, then back to the stored effect |
| Cable unplugged for 3-5 s and plugged back in | - | the stored effect, no red |

Conclusions:
- **0x32 is the live per-key path over the cable.** Unlike 0x3C on the dongle, the keyboard answers
  every chunk (about 2 ms each), so frames can be paced by the answers.
- The stream lives in RAM: the stored effect comes back when frames stop and after a replug. Safe for
  continuous streaming (safety rule 8).
- About 12.5 ms per frame leaves room for 30 and 60 FPS; not measured yet.

## Desktop app over the USB cable
- Date: 2026-12-22
- Connection: USB cable `0C45:880D`, control collection 0xFF68, firmware 1.20, dongle also plugged in
- Tool: AK820 Pro Driver (prefers the cable; allowlist `DesktopAppWired`)
- What ran: connect (device info, battery 93%), screen clock `0x34`, music at 30 FPS and the live modes
  (ripples at 60 FPS, monitor at 20 FPS, ambient at 30 FPS) through `0x32`, a Lighting page change with
  the full backup read over the cable first (`backup-20261222-141638-880D.json`), and the Screen page
  taking its info from the open cable connection.
- Keyboard did: everything as over the dongle; music smooth by eye.
- Conclusion: the app works over the cable. The same opcodes and framing serve both connections.
- Cable pulled while music played: the stream failed with "device is not connected", the app dropped
  the connection and was on the dongle with music running again about 90 ms later.
- Cable plugged back in while on the dongle: the app dropped the dongle and was on the cable with music
  running about 2 s later (one search interval).
- Oddity: device info read right after plugging the cable in reported battery **0%**; the first cable
  connection of the session had reported 93%. Probably not known yet at that moment. Not investigated.

## Now Playing on the screen (SET_TFT_USER_ANIMATION 0x50, one still frame)
- Date: 2026-12-22
- Connection: USB cable, firmware 1.20
- Tool: AK820 Pro Driver, Screen page, Now Playing on; track from the Windows media session with its cover
- Sent: one 128x128 frame (cover full screen, darkened bottom, title and artist), 9 reports on 0xFF67,
  5 s after the track started.
- Keyboard did: showed the cover; title and artist readable on the real screen.
- Conclusion: works. Every update is a stored-picture write, so the app limits updates (5 s of play,
  same track never twice, at most every 30 s to 5 min).

## SET_TEMPORARY_COMMAND_DATA (0x34): screen system info (`setTftScreenInfo`)
- Date: 2026-12-22
- Connection: USB cable, firmware 1.20, control collection 0xFF68
- Tool: `ak820 screen test-info --debug`, one attempt
- Sent: `AA 34 18 00 00 00 01 00` + 24 bytes, `5A` at byte 6, then from byte 12
  `2A 37 11 30 15 19 0C 00 3F` (CPU 42 % 55°, GPU 17 % 48°, outside 21°, max 25°, min 12°, weather 0, humidity 63 %).
- Received: `55 34 …` echoing the whole payload, as for the clock.
- Keyboard did: nothing visible. The screen menu still offers only the uploaded GIF, the clock and settings;
  none of the values shows anywhere.
- Conclusion: the AK820 Pro on firmware 1.20 accepts the command but has no page that draws it. A live
  system monitor on this screen is not possible this way; and a picture per update would wear the flash.

## GET_KEY / GET_FN_KEY / GET_DEFAULT_FN_KEY_MATRIX decoded
- Date: 2026-12-22
- Connection: USB cable, firmware 1.20, control collection 0xFF68
- Tool: `ak820 keys show` (read-only allowlist)
- Received: three 512-byte tables, decoded as in RESEARCH_NOTES §13.
- What they say: every key maps to itself (page 2 with its HID usage), except `,` (slot 72) and R-Alt
  (slot 84), which are page 0 (default). The Fn layer equals the default Fn layer everywhere and matches
  the printed legends: Fn+Q/W/E Bluetooth 1–3, Fn+R 2.4G, Fn+X lighting off, Fn+↑/↓ brighter/dimmer,
  Fn+Win lock Win, Fn+PgUp PrtSc, Fn+PgDn Pause, Fn+Esc function 75 "open driver", Fn+Del function 97
  "show GIF", Fn+Home function 39 "screen off", Fn+C/V screen language, Fn+9 an unknown new-format
  function `FE FF D9 FF`. **Fn+Space is function 1, factory reset.**
- Slots outside the layout: a numpad on the Fn layer (slots 29–31, 45–47, 61–63, 77–79, 93–95, 109–110),
  slot 15 Fn → function 46 "knob mode", slot 96 Fn → Calculator.
- Not yet confirmed on the keyboard: that the decoded functions do what their names say.

## SET_KEY (0x22): key table written back unchanged
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 keys rewrite --dongle --debug` (allowlist: backup queries + SET_KEY), full backup first
  (`backup-20261222-145027-FEFA.json`)
- Sent: the 512-byte table just read, unchanged, in 10 frames `AA 22 38 00 00 00 00 00` …
  `AA 22 08 F8 01 00 01 00`.
- Received: `55 22` echoing every frame in 3–4 ms (the last one in 40 ms); the table read back afterwards
  was byte for byte the same.
- Keyboard did: nothing visible; letters, digits, Esc, arrows, modifiers, `,`, right Alt and the Fn
  combinations worked as before (checked by the user).
- The table ends in `AA 55` (slot 127 = `00 00 AA 55`). The same tail comes back over the cable and in the
  custom LED table after zeros were written there: a firmware marker at the end of a stored block, like
  bytes 14–15 of the LED effect. Writing it back is harmless.
- Conclusion: SET_KEY works over the dongle, whole table at once, as the driver does it.

## SET_KEY (0x22): one key remapped and restored
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 keys set --key Caps --to Esc --dongle --debug`, then
  `ak820 keys restore backup-20261222-145349-FEFA.json --dongle --debug`; a full backup before each write
- Sent: the whole table with only slot 48 changed from `02 00 39 00` (Caps) to `02 00 29 00` (Esc);
  then the backed-up table, which differed in that one slot.
- Received: every frame echoed; the table read back matched what was written, both times.
- Keyboard did: Caps Lock worked as Esc at once (no reconnect, no restart); after the restore it was
  Caps Lock again.
- Conclusion: remapping works by changing one slot and writing the whole table; restoring from a
  backup works the same way.

## SET_FN_KEY (0x26): Fn layer written back unchanged
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 keys rewrite --fn --dongle --debug` (allowlist: backup queries + SET_FN_KEY), full backup
  first (`backup-20261222-145943-FEFA.json`)
- Sent: the 512-byte Fn table just read, unchanged (factory reset on Fn+Space included, as it was), in
  10 frames `AA 26 …`.
- Received: `55 26` echoing every frame, about 40 ms each (SET_KEY answers in 3–4 ms; the Fn layer is
  probably written to flash per frame). The table read back was byte for byte the same.
- Keyboard did: Fn+Del showed the GIF, Fn+↑/↓ changed the brightness, Fn+PgUp put a 3840×1080 screenshot
  on the clipboard (PrtSc), plain keys unchanged (checked by the user and the clipboard).
- Conclusion: SET_FN_KEY works over the dongle, whole table at once.

## SET_KEY: page 0 means the factory action
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 keys set --key Caps --to default --dongle --debug`, then `ak820 keys restore` from
  `backup-20261222-150740-FEFA.json`
- Sent: the whole table with slot 48 changed from `02 00 39 00` to `00 00 00 00`; then the backup.
- Keyboard did: Caps Lock still worked as Caps Lock (capitals and indicator) with page 0; restored
  afterwards, verified by reading back.
- Conclusion: page 0 hands the key back to the firmware's own mapping, like `,` and right Alt already
  are. A "reset key" in the app can write page 0.

## Keys page in the desktop app
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: AK820 Pro Driver, Keys page (allowlist `DesktopApp` now includes SET_KEY and SET_FN_KEY; every
  save goes through a confirm panel and the factory-reset check)
- What ran: Caps set to Esc and saved (session backup `backup-20261222-152616-FEFA.json` first, then
  "Keys saved: 1 change"); then "Undo this session's changes" and saved again ("1 change").
- Keyboard did: Caps worked as Esc, then as Caps Lock again; `ak820 keys show` confirms Caps → Caps.
- Not checked yet: an Fn-layer change from the app, the factory Fn layer button.

## GET_MACRO (0x15) decoded
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 macros show --dongle` (read-only allowlist)
- Received: index with one entry, slot 0 at offset 400 (`90 01 00 00`); header `0C 00 00 00` (6 steps,
  stored doubled); steps `55 00 14 B0`, `38 00 1A B0`, `14 00 08 B0`, `1E 00 14 30`, `21 00 1A 30`,
  `00 00 08 30`.
- Decoded: press Q (wait 85 ms), press W (56), press E (20), release Q (30), release W (33), release E (0).
  Flags 0xB0/0x30 = keyboard press/release, as ak820pro-modder found. No key is bound to it (no slot of
  page 6 in either key table). Probably a recording test from the official driver.
- Space: device info does not report the macro space (byte 1 = 0), so the driver assumes 512 bytes for
  blocks; this macro takes 28.
- Encoding the decoded macro again gives the same bytes (unit test).

## SET_MACRO (0x25): macros written back unchanged
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 macros rewrite --dongle --debug` (allowlist: backup queries + SET_MACRO), full backup first
  (`backup-20261222-153258-FEFA.json`)
- Sent: the 400-byte index in 8 frames `AA 25 38 00 00 00 00 00` … `AA 25 08 88 01 00 00 00` (no
  last-packet flag), then the block in one frame `AA 25 1C 90 01 00 01 00` + `0C 00 00 00 55 00 14 B0 …`.
- Received: every frame echoed; index frames in 3–4 ms, the block frame in about 300 ms (the storage is
  probably committed to flash then). The macros read back encode to exactly the same bytes.
- Conclusion: SET_MACRO works over the dongle the way the driver writes it.

## Macro on a key: the three repeat modes
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: `ak820 macros add-test --slot 1` (macro 1 types "hi": press/release H, press/release I, 20 ms),
  then `ak820 keys bind-macro --key T --fn --macro 1 --mode M [--count N]` for each mode, then
  `ak820 keys restore … --fn` and `ak820 macros restore …` from `backup-20261222-155236-FEFA.json`.
  A full backup before every write.
- Key slot written: `06 01 MM NN` (page 6, macro 1, mode, count) on the Fn layer at T (slot 37).

| Mode (param 2) | Count (param 3) | Short press | Held 2–3 s |
|---|---|---|---|
| 0 | 0 | `hi` | `hi` (once) |
| 1 | 3 | `hihihi` | `hihihi` |
| 2 | 0 | repeats `hi` until Fn+T is pressed again | the same; releasing does not stop it |

- Conclusion: mode 0 = run once per press, mode 1 = run N times (count in param 3), mode 2 = toggle:
  repeat until the key is pressed again. Holding the key changes nothing in any mode.
- Afterwards: Fn+T is T again and only macro 0 ("Q W E") is stored, checked with `keys show` and `macros show`.

## Macros page and a macro on a key from the app
- Date: 2026-12-22
- Connection: 2.4G dongle, firmware 1.20
- Tool: AK820 Pro Driver, Macros page (record in the window) and Keys page (Macro category, Once)
- What ran: one macro recorded and saved ("Macros saved: 1, 52 bytes"), put on Fn+T and saved, then
  Fn+T reset and saved. The first try crashed the app: SET_MACRO was missing from the app allowlist; the
  guard refused it before anything was sent (fixed in 9a05934).
- Keyboard did: Fn+T typed the recorded word. The stored steps are physical keys (G H B D T N, the word
  "привет" typed on a Russian layout), so the text depends on the Windows layout at playback, as with
  any key.
- Afterwards: `ak820 macros show` reports exactly the 12 recorded steps; Fn+T is T again.

## Mouse steps in a macro, and writing an empty macro set
- Date: 2026-12-24
- Connection: 2.4G dongle, firmware 1.20
- Tool: AK820 Pro Driver, Macros page (step editor) and Keys page (Macro category, Once, Fn+T)
- What ran: macro 1 = left button tapped twice, steps `14 00 01 90`, `14 00 01 10` two times (20 ms waits),
  stored at offset 452 next to macro 0; the bytes are in `backup-20261224-222933-FEFA.json`.
- Keyboard did: Fn+T over a word selected it, as a double click does. Only the left button was tried.
- Afterwards: the Fn layer was restored with `ak820 keys restore … --fn` (one slot differed, read back
  equal), then both macros were deleted on the Macros page. SET_MACRO with no macros works: the keyboard
  reads back 0 macros, 0 of 512 bytes.
