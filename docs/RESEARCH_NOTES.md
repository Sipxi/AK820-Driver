# Research notes — AJAZZ AK820 Pro protocol (pre-verification)

Collected on **2026-12-19** by reading the minified JS of the official web driver at
`https://ajazz.driveall.cn` and inspecting the WebHID device list in Chrome.
Variable names like `ZCe`, `tj`, `nj` are minifier names from that build and **will change**
when the vendor redeploys. Use the string literals (command names, error messages, URLs) to find
things again.

Status legend: **[JS]** = read from driver code, not yet tested · **[OBS]** = observed live ·
**[EXT]** = from external project/forum · **[HYP]** = hypothesis.

---

## 1. The official web driver

- Vue 3 + Naive UI single page app, built with Vite/rolldown. **[JS]**
- Talks to the keyboard with **WebHID** (`navigator.hid`), `sendReport(0, bytes)` and `inputreport` events. **[JS]**
- Main code bundle: `https://ajazz.driveall.cn/assets/layout-classic-<hash>.js` (~3.9 MB minified).
  Other chunks: `main-<hash>.js`, `vendor-<hash>.js`, `lighting-<hash>.js`, `en-<hash>.js`.
  Hash names change. Get current names from the page's `index.html` / network tab. **[OBS]**
- Also loads `https://ajazz.driveall.cn/langs/en.json` and `https://ajazz.driveall.cn/update.json`. **[OBS]**
- The bundle contains **several protocol modules**. The main one (used for AK820 family) has the
  opcode table in section 4. A second table exists with different opcodes
  (`GET_DEVICE_INFO: 160`, `SET_KEY: 178`, ...), probably another product line. Ignore it unless
  the keyboard ignores the main table. **[JS]**

### How to grab and read the bundle
1. `curl https://ajazz.driveall.cn/` and find the `assets/*.js` names, or copy them from DevTools.
2. Download `layout-classic-*.js`, pretty-print it (`npx prettier` or `js-beautify`).
3. Search by stable strings: `setMusicData`, `SET_MUSIC_DATA`, `COMMUNICATION_START`,
   `GET_DEVICE_INFO`, `musicV1`, `127.0.0.1:9191`, `820PRO`, `getDisplayMedia`.
4. Save useful excerpts into `docs/driver-excerpts/` (not the whole bundle) and keep notes.

---

## 2. The test device (what Chrome sees)

Live `navigator.hid.getDevices()` on 2026-12-19, keyboard on the 2.4G dongle: **[OBS]**

| Product name | VID | PID | Collection usagePage / usage | Reports |
|---|---|---|---|---|
| 2.4G Dongle | 0x0C45 | 0xFEFA | **0xFF60 / 0x61** (opened by driver) | out 0:64, in 0:64 |
| 2.4G Dongle | 0x0C45 | 0xFEFA | 0xFF59 / 0x61 | out 0:64, in 0:64 |
| 2.4G Dongle | 0x0C45 | 0xFEFA | 0x0C / 0x01 (consumer), 0x01/0x0E, 0xFFFF/0x01 | input only |

- VID `0x0C45` = Sonix/Microdia. Fits with SignalRGB handling AJAZZ boards through a "Sonix" plugin. **[EXT]**
- The driver opened the **0xFF60** collection. Start there.
- In wired USB mode the PID will differ. Candidates seen in the bundle for AK820-family configs:
  `0x800A` (32778, named `820PRO`), `0x8049` (32841, also `820PRO`), plus `0x2729`, `0x8006`,
  `0x8009`, `0x800C`, `0x800D` on other AK820 / AK820MAX entries. **[JS]**

### `820PRO` keyboard config from the bundle (pid 0x800A) **[JS]**
```
vendorId: 3141 (0x0C45), productId: 32778 (0x800A), name: "820PRO", connectType: "USB"
routesName: [customKeys, lighting, macro, tft, settings]
lightingConfig: { minBrightness: 1, maxBrightness: 6, minSpeed: 1, maxSpeed: 6 }
musicConfig:    { version: 1, maxColOffset: 0,
                  keyOffset: [ {name:"Y", value:65, offsetX:1},
                               {name:"Spacebar", value:83, offsetX:2},
                               {name:"AltGr", value:84, offsetX:2} ] }
tftConfig:      { name: "AK820", width: 128, height: 128 }
keyboardLang:   "deText"   <- this entry looks like the ISO-DE variant
keyList: 6 rows of { value: <LED/key index>, name, keyCode (HID usage), key (JS code) }
         Row 0 starts: Esc=0, F1=1, F2=2 ... F12=12, ...
```
A second `820PRO` entry has pid `0x8049` and is also `deText`. The ANSI variant may sit under a
different name in the bundle. **Find the entry that matches the board's real PID** and extract its
full `keyList` (key name → LED index) into a JSON layout file in the repo.

`keyOffset` = how the music matrix shifts some keys to the right so the columns line up visually.

---

## 3. Packet format (main protocol module) **[JS]**

Output report: report ID `0`, length = `reportCount` from the HID descriptor
(fallback 32; **the test dongle reports 64**).

```
byte 0      0xAA                    request magic
byte 1      cmd                     opcode (section 4)
byte 2      len                     payload bytes in THIS packet
byte 3..4   addr (little-endian)    offset of this chunk inside the whole transfer
byte 5..7   extra header            "otherHeader" (up to 3 bytes), command-specific
            - if no extra header (or < 2 bytes): byte 6 = 1 on the LAST packet of a transfer, else 0
byte 8..    payload                 max (reportCount - 8) bytes: 24 for 32-byte reports, 56 for 64-byte
```

- Big transfers (`contentSize` > chunk) are split; chunk `i` has `addr = addrStart + i*chunk`.
- Some commands replace the 8-byte header with a **custom header** (e.g. 4 bytes), payload right after it.
- Response = input report:
  ```
  byte 0 0x55, byte 1 cmd, byte 2 len/type, byte 3..4 addr LE, byte 8.. data
  ```
- Driver waits for a response per packet: default timeout 500 ms (2000 ms when
  `deviceInfo.frameVersion == 1`), up to 3 retries. Streaming commands use 10–50 ms and 0 retries.
- `COMMUNICATION_START (1)` / `COMMUNICATION_END (2)` exist in the table, but I did **not** see the
  main module use them. Check sniffed traffic for whether they wrap writes.

---

## 4. Opcode table (main module, `lj` object) **[JS]**

| Dec | Hex | Name | Notes |
|---|---|---|---|
| 1 | 0x01 | COMMUNICATION_START | |
| 2 | 0x02 | COMMUNICATION_END | |
| 15 | 0x0F | SET_FACTORY_RESET | forbidden unless explicitly requested |
| 16 | 0x10 | GET_DEVICE_INFO | contentSize 48, see §5 |
| 17 | 0x11 | GET_GAME_MODE | contentSize 56 |
| 18 | 0x12 | GET_KEY | |
| 19 | 0x13 | GET_LED_EFFECT | |
| 20 | 0x14 | GET_CUSTOM_LED_DATA | 512 B = 128 × [ledId, r, g, b] |
| 21 | 0x15 | GET_MACRO | |
| 22 | 0x16 | GET_FN_KEY | |
| 23 | 0x17 | GET_MAGNETIC_AXIS_RT | (Hall-effect boards; not AK820 Pro) |
| 24 | 0x18 | GET_MAGNETIC_AXIS_DKS_DATA | (HE) |
| 27 | 0x1B | GET_LIGHT_BOX | |
| 28 | 0x1C | GET_DEFAULT_FN_KEY_MATRIX | |
| 29 | 0x1D | GET_SIDE_LIGHT | |
| 30 | 0x1E | GET_TRIGGER_KEY | |
| 31 | 0x1F | GET_DEFAULT_KEY_MATRIX | |
| 33 | 0x21 | SET_GAME_MODE | |
| 34 | 0x22 | SET_KEY | needs explicit confirmation + backup |
| 35 | 0x23 | SET_LED_EFFECT | 16 B, see §6 |
| 36 | 0x24 | SET_CUSTOM_LED_DATA | 512 B = 128 × [ledId, r, g, b] (probably persistent!) |
| 37 | 0x25 | SET_MACRO | |
| 38 | 0x26 | SET_FN_KEY | |
| 39 | 0x27 | SET_MAGNETIC_AXIS_RT | (HE) |
| 40 | 0x28 | SET_MAGNETIC_AXIS_DKS_DATA | (HE) |
| 42 | 0x2A | SET_DOT_MATRIX_MODE | |
| 43 | 0x2B | SET_LIGHT_BOX | |
| 45 | 0x2D | SET_SIDE_LIGHT | |
| 46 | 0x2E | SET_TRIGGER_KEY | |
| 48 | 0x30 | SET_KEYBOARD_CUSTOM_FUNCTION_ON | |
| 49 | 0x31 | SET_KEYBOARD_CUSTOM_FUNCTION_OFF | |
| 50 | 0x32 | GET_LED_DATA | **used by music V2 over USB to STREAM per-key RGB**, see §7 |
| 51 | 0x33 | GET_ALL_LIGHTS_RGB | send 512 B of [ledId,0,0,0] ×128, get current colors back |
| 52 | 0x34 | SET_TEMPORARY_COMMAND_DATA | name suggests RAM-only. Worth testing for live frames |
| 53 | 0x35 | SET_MUSIC_DATA | music V1 packet / generic wireless music, see §7 |
| 54 | 0x36 | CLEAR_LED_DATA | |
| 55 | 0x37 | GET_ALL_LIGHTS_RGB_24G | |
| 59 | 0x3B | GET_ALL_LIGHTS_RGB_24G_64_BYTE | |
| 60 | 0x3C | SET_MUSIC_DATA_24G_64_BYTE | 2.4G 64-byte RGB565 stream, see §7 |
| 61 | 0x3D | GET_DOT_MATRIX_CONFIG | |
| 64 | 0x40 | GET_MATERIAL_LIST | TFT |
| 65 | 0x41 | SET_LED_USER_ANIMATION | |
| 66 | 0x42 | SET_LED_DATA | |
| 67 | 0x43 | GET_MATERIAL_INFO | TFT |
| 77 | 0x4D | SET_TFT_MATERIAL | TFT |
| 79 | 0x4F | SET_FLASH_DOWNLOAD | forbidden |
| 80 | 0x50 | SET_TFT_USER_ANIMATION | TFT GIF upload |
| 81 | 0x51 | SET_TFT_BUILT_IN_INDEX | TFT preset |
| 82 | 0x52 | SET_TFT_SCREEN_PAGE | TFT |
| 96 | 0x60 | GET_MAGNETIC_AXIS_KEY_STATUS | (HE) |
| 100–106 | 0x64–0x6A | calibration / simulation test | forbidden |
| 128–136 | 0x80–0x88 | OTA_* (system info, verify fw, enter boot, send fw, get SN, switch partition, set SN, select target) | **FORBIDDEN** |
| 144 | 0x90 | SET_PROFILE | |
| 250 | 0xFA | GET_DEVICE_NOTIFY | async notifications from device |
| 251 | 0xFB | GET_MAGNETIC_AXIS_CALIBRATION_DATA | (HE) |
| 252 | 0xFC | GET_24G_DISCONNECT_NOTIFY | dongle lost keyboard |

The driver API also exposes functions without their own opcode row above (they probably reuse
codes or custom headers): `setLedDateTime`, `setTftDateTime`, `setTftScreenInfo`, `setGifLighting`,
`setLedSyncAnimation`, `getMaterialList`, `start24GSleep...`, `start24GDisconnectListener`.
Read their bodies in the bundle when you get to those features.

---

## 5. GET_DEVICE_INFO (0x10) response, 48 bytes of payload **[JS]**

| Offset | Field |
|---|---|
| 0 | romSize |
| 1 | flag: macro space size valid |
| 2–3 | macroSpaceSize (LE) |
| 4–5 | vid (LE) |
| 6–7 | pid (LE) |
| 8–9 | firmware version (LE, formatted by helper `aj`) |
| 10–11 | sensor |
| 12–13 | manufacturer |
| 14–15 | product |
| 16 | workMode (connection mode?) |
| 17 | batteryLevel |
| 18 | chargeStatus |
| 19 | currentProfile |
| 20–21 | axisInfo |
| 22–23 | tftMaxFrames |
| 24–25 | gifMaxFrames |
| 26–27 | ledMaxFrames |
| 28 | tftDirection |
| 29 | rtPrecision |
| 30 | **frameVersion** |
| 31 | **lightingVersion** |
| 32 | firmwareStatus |
| 33 | maxProfile |
| 35 | tftColorByteOrder |
| 36–37 | externalVersion (0xFFFF = none) |
| 38 | materialCount |

This is the first command to implement and test (read-only, safe). It tells us the real PID
behind the dongle, the firmware version, battery, and `frameVersion` / `lightingVersion`, which pick
the music code path.

---

## 6. SET_LED_EFFECT (0x23), 16-byte payload **[JS]**

```
[0] mode           [1] red    [2] green   [3] blue    [4] 0xFF
[5] secondaryRed   [6] secondaryGreen     [7] secondaryBlue
[8] colorMode      [9] brightness (1..6)  [10] speed (1..6)  [11] direction
[12] effectModeType  [13] 0  [14] 0xAA  [15] 0x55
```
Mode IDs and their names are in the lighting component and the `en.json` strings. Map them
by reading the bundle or sniffing while clicking through modes in the web driver.

Custom LED data (0x14 get / 0x24 set): 512 bytes = 128 records of `[ledId, r, g, b]`.

---

## 7. Music rhythm: how the official stuff does it

### 7.1 Which path the AK820 Pro uses
The driver picks the music UI by `keyboardConfig.musicConfig.version`. **[JS]**
- `version == 1` → component `musicV1`. **The AK820 Pro (`820PRO`) config is version 1.**
- `version == 2` → newer component that streams per-key colors from the browser.
- There is also "Music DIY" and "AI lighting" only for version-2 boards.

### 7.2 Music V1 = the `Music.exe` plugin drives the keyboard itself **[JS]**
The `musicV1` UI sends no HID music packets. It only configures the plugin over local HTTP:

Base URL: `http://127.0.0.1:9191` (2 s timeout)
| Endpoint | Purpose |
|---|---|
| `GET /api/keyboard/layout/base64?data=<b64>` | sends keyboard description: base64(UTF-8 JSON `{name, vendorId, productId, deviceMode: 0=USB/1=wireless, layouts:{rows, cols, keys:[{row,col,code,index,name}]}}`) |
| `GET /api/keyboard/musiceffect?param=<"mode a b c 1">` | sets music mode + params (space separated) |
| `GET /api/keyboard/musiceffect/` | state poll (~100 ms) |
| `GET /api/keyboard/musiceffect/close/` | stop |
| `GET /api/audio/amplitude` | returns `{amplitude: 0..1000}` |
| `GET /api/hardware/info` | plugin/hardware info |

Plugin download: `https://config.driveall.cn/music/v2/Music.exe`. So **Music.exe's HID traffic is
the ground truth for the AK820 Pro music mode.** Ways to get it:
1. Run Music.exe + web driver and sniff with USBPcap (if Music.exe can be made to run).
2. Decompile Music.exe (check first whether it's .NET → ILSpy, else Ghidra) and find the HID writes.
3. Test the hypothesis in 7.3 directly (safe-ish: it's a display command, not a flash write. Still confirm first).

Possible reason the plugin "doesn't work" on the test machine **[HYP]**: Chrome's local-network-access
permission blocking https→127.0.0.1, or the plugin only handling wired USB and not the 2.4G dongle.

### 7.3 `setMusicDataV1` (exists in the protocol module) **[JS] + [HYP that Music.exe uses it]**
One 32-byte packet, firmware renders the effect itself from 21 band levels:
```
[0] 0xAA  [1] 0x35 (SET_MUSIC_DATA)  [2] 0x00
[3] p0    [4] p1    [5] p2            (3 params, 0..255, meaning unknown: mode? color? gain?)
[6..26]   21 band levels, 0..255 each
[27..30]  0
[31]      checksum = (sum of bytes 0..30) & 0xFF
```
Sent with `sendReport(0, ...)` and no wait for a response. On the 64-byte dongle interface
the packet is probably padded to 64 with the checksum still at byte 31. **Verify**.

### 7.4 Music V2 per-key streaming (newer boards, maybe also ours) **[JS]**
The browser computes an RGB color for every key and sends a frame:

**USB (wired):**
- cmd `0x32`, payload = N × `[ledIndex, r, g, b]` (only keys with LEDs).
- chunk = reportCount − 8; `addr` = byte offset of chunk; `len` = chunk length.
- extra header: last packet → `[level]`, other packets → `[level, 0]`;
  `level` = how many "columns" are lit, derived from amplitude: `ceil(amplitude * maxDim / 1000)`
  where `maxDim = max(rows, cols)`.
- Timeout 50 ms (2000 ms when frameVersion == 1).

**2.4G, 64-byte reports, `lightingVersion == 1`:**
- cmd `0x3C` (SET_MUSIC_DATA_24G_64_BYTE), payload = **RGB565 big-endian**, 2 bytes per LED,
  in the same LED order as the `[ledIndex,...]` list. Chunk 56 bytes, 0 retries, 10 ms timeout,
  last-packet flag set on the final chunk, extra header `[level]`.

**Other wireless:**
- Custom 4-byte header `[0xAA, 0x35, packetIndex, level]`, then RGB565 BE payload,
  chunk = reportCount − 4, 0 retries, 10 ms timeout.

RGB565: `((r & 0xF8) << 8) | ((g & 0xFC) << 3) | (b >> 3)`, sent as `[hi, lo]`.

Whether the AK820 Pro firmware accepts the V2 commands is **unknown**. Test carefully (one frame,
all keys one color) once Phase 1 works.

### 7.5 The driver's own audio analysis (good reference for ours) **[JS]**
The bundle also has a browser capture path (`getDisplayMedia({video:{displaySurface:"monitor"}, audio:{echoCancellation:false, noiseSuppression:false, autoGainControl:false}})`):
- `AnalyserNode` fftSize 2048, smoothingTimeConstant 0.75.
- Loudness = `0.6 * peak + 0.4 * rms` of the time-domain signal.
- Adaptive normalization: `ref = x > ref ? ref*0.7 + x*0.3 : ref*0.992 + x*0.008`, floor 0.01;
  output = `min(1000, round(x / ref * 1000))`, values < 5 → 0.
- Bands: low 20–250 Hz, mid 250–4000 Hz, high 4000–20000 Hz (RMS of FFT bins), each with
  its own adaptive normalization.
Ours should do better: log-spaced bands, attack/decay smoothing per band, beat/onset detection
(spectral flux), optional BPM estimate.

---

## 8. Prior art

### ak820pro-modder (https://github.com/wsclx/ak820pro-modder) **[EXT]**
- MIT licensed, v0.7.0-beta, Tauri 2 (Rust backend + React/TS), CLI `ak820`.
- Docs: `docs/PROTOCOL.md` (main reference), `docs/PER-KEY-RGB.md`, `docs/COMPATIBILITY.md`,
  `docs/ARCHITECTURE.md`, `docs/MACOS-800A.md` (family-B flash behaviour), `docs/HANDOFF.md`.
- Detects **two firmware families by HID interfaces**. On **family B, changes go to flash only
  on Apply, no live preview**. PID 0x800A seems to be family B → per-frame streaming
  on that family may be impossible or flash-wearing. **Must check which family the test board is.**
- Their audio-reactive mode is alpha: 3 color zones (bass/mid/high), flickers on busy music,
  family A only.
- TFT: 128×128, GC9107 controller, presets, PNG/JPEG/GIF upload (GIF ≤ 30 frames), Now Playing,
  clock sync.
- **Phase 0: read their PROTOCOL.md, PER-KEY-RGB.md, COMPATIBILITY.md and compare with this file.**

### SignalRGB **[EXT]**
Supports AK820 / AK820 MAX, but the **Pro is not in their plugin**. Users report all keys show one
color (different LED mapping). Not a solution, but confirms per-key protocols differ between variants.

---

## 9. Open questions (answer these in Phase 0/1)

1. Real PID of the test keyboard behind the dongle and over USB. ANSI or ISO?
2. Firmware family A or B (ak820pro-modder definition)? `frameVersion` / `lightingVersion` values?
3. Does any command give **live, RAM-only** per-key color (`0x32` stream, `0x34` temporary,
   `0x42` SET_LED_DATA, `0x3C` on 2.4G)? Or only the V1 21-band packet (`0x35`)?
4. What do V1 params p0..p2 mean? (Sniff Music.exe or decompile it.)
5. Max sustainable frame rate on USB vs 2.4G vs BT before the board lags or drops packets.
6. Are `COMMUNICATION_START/END` needed around writes?
7. Does the dongle forward everything, or are some commands wired-only?

---

## 10. Phase 0 addendum (2026-12-19), see `COMPARISON_MODDER.md` for details

- §7.1 "AK820 Pro uses musicV1": **PROBABLY WRONG for this board.** All AK820 configs under dongle
  `0xFEFA` (`…-2.4G Dongle-1-70/98/99/100/101`) and the newer wired PIDs `0x880D–0x8812` are
  `musicConfig.version: 2`. Only the old wired PIDs (0x8009/0x800A/0x8049/0x8099) are v1. **[JS]**
- Dongle config is picked by `GET_DEVICE_INFO` manufacturer (bytes 12–13) + product (14–15):
  `3141-65274-2.4G Dongle-<manufacturer>-<product>`. Product 70 = ANSI 81 keys, same keyList as wired 0x880D. **[JS]**
- §7.3 V1 params: p1..p3 = `[mode, background, background brightness]`, bands = bar heights 0–6. **[EXT]**
- §4 `0x34 SET_TEMPORARY_COMMAND_DATA` is used for the TFT clock (`5A 01 5A yy mm dd hh mm ss wd`). **[EXT]**
- §8 family detection: by HID collections. A = `0xFF68`+`0xFF67`, B = `0xFF13` (no `0xFF67`),
  old receiver `0xFDFD` = `0xFF60` with 32-byte reports. Our `0xFEFA` (`0xFF60`/`0xFF59`, 64 B) fits none exactly. **[EXT]+[OBS]**
- §7.4 2.4G V2 path: a timeout on any chunk aborts the rest of that frame (0 retries). **[JS]**
- Music.exe is an Inno Setup 6.1 installer, not the plugin itself (`MUSIC_EXE.md`). **[OBS]**
- §3 framing and §5 GET_DEVICE_INFO layout: **VERIFIED** over USB, firmware 1.20 (`PROTOCOL_VERIFIED.md`).
  Device info reports internal PID 0x8006, manufacturer 1, product 70, frameVersion 0, lightingVersion 1.
- §7 open question 7 (partly): the 0xFEFA dongle forwards GET_DEVICE_INFO with the same AA/55 framing
  on 0xFF60 (64-byte reports). workMode 2, battery 100 over 2.4G. **VERIFIED**.
- §6 SET_LED_EFFECT: GET_LED_EFFECT reads brightness 6 / speed 6, so the wire range on this board is
  1–6 like the UI config. Read-back check bytes are 0. **[OBS]**

---

## 11. USB live stream `0x32`, details from the driver (2026-12-22) **[JS]**

Read from `ZCe` / `tj` / `nj` in the bundle (docs/driver-excerpts/README.md, lines 133510–133664 and 134599–134690):
- Payload: one `[value, r, g, b]` per lit key in keyList order, `value` being the key's `value` in the
  config. For the ANSI board this is exactly our layout's `ledIndex` (checked: same 81 values in the same
  order, wired 0x880D and dongle product 70 share the keyList). 81 keys = 324 bytes.
- Report length 64 on 0xFF68, so 56-byte chunks: 6 per frame. Each chunk is its own transfer:
  `AA 32 len addrLo addrHi level 00 00` + data, zero padded; the last one is `AA 32 len addrLo addrHi level 01 00`
  (otherHeader `[level, 0]` on the others keeps byte 6 at 0; `[level]` on the last lets the
  last-packet flag through). Same framing as our 0x3C frames.
- The driver **waits for an answer with opcode 0x32 after every chunk**: 50 ms timeout (2000 ms when
  frameVersion is 1; ours is 0), 3 retries. After the retries it forgets the device, so the firmware
  must answer 0x32 on USB; unlike 0x3C on the dongle, which never answers.
- The music page calls it every 50 ms (20 FPS), latest frame wins. Nothing is sent before streaming
  (no mode switch), and nothing after.
- RAM or flash: not stated anywhere. Hints for RAM: streamed at 20 FPS by the vendor, named GET_LED_DATA,
  same scheme as 0x3C, which is verified RAM-only. **Verify like 0x3C**: hold a color for a few
  seconds, stop, the stored effect must come back, and stay after a replug.
- **VERIFIED 2026-12-22** (PROTOCOL_VERIFIED.md, "GET_LED_DATA (0x32)"): framing as above, every chunk
  answered with `55 32`, RAM only.

## 12. Live data for the screen: `setTftScreenInfo` (2026-12-22) **[JS]**

The driver has a second use of `0x34 SET_TEMPORARY_COMMAND_DATA` besides the clock (`Jj`, bundle ~135470;
caller ~126440): 24 bytes, all zero except
`[6] = 0x5A`, `[12]` CPU usage 0–100, `[13]` CPU temp (signed), `[14]` GPU usage 0–100, `[15]` GPU temp,
`[16]` current outdoor temp, `[17]` max temp, `[18]` min temp (all signed), `[19]` weather code 0–23,
`[20]` humidity 0–100. Sent every 8 s with 0 retries and a 500 ms timeout (frameVersion 0); the data comes
from Music.exe's hardware API and an online weather lookup. So the firmware can draw a system-info page
from values in RAM, no picture upload. **Unknown** whether the AK820 Pro on firmware 1.20 has that page;
its screen menu shows the GIF, the clock and settings. Test with one packet before building on it.
- Pixel streaming has no such path: the only pixel commands are `0x50` (user animation) and `0x4D`
  (`SET_TFT_MATERIAL`, numbered assets with x/y/w/h, also stored). Both persist.
- **WRONG for this board (2026-12-22):** firmware 1.20 echoes the packet but shows the values nowhere
  (PROTOCOL_VERIFIED.md, "screen system info"). Other boards with that page may exist.

## 13. Key remap, Fn layer and macros, details from the driver (2026-12-22) **[JS]**

Bundle lines ~133120–133330 (`LA`, `RA` encode, `zA` decode), ~134130–134470 (`GET_KEY`/`SET_KEY`,
`GET_FN_KEY`/`SET_FN_KEY`, default Fn matrix), ~134900–135030 (macros), key name tables `OA`/`kA`/`AA`
at ~130010/130519/130793.
- **Tables:** `GET_KEY` (0x12), `GET_FN_KEY` (0x16), `GET_DEFAULT_FN_KEY_MATRIX`: 512 bytes = 128 slots of
  `[pageType, p1, p2, p3]`; slot N belongs to the key whose `value` is N (= our layout `ledIndex`).
  `SET_KEY` (0x22) and `SET_FN_KEY` (0x26) always write the **whole 512-byte table** (1000 / 500 ms
  timeout); slots the driver has no assignment for are written as zero. Single-slot reads exist
  (custom header `AA 12 04 addr…`), single-slot writes do not.
- **Page types:** 0 default (firmware decides), 1 mouse (`p1` 1 = button bits in `p2`: 1 left,
  2 right, 4 middle, 8 back, 16 forward; `p1` 3 = wheel, `p2` 1 up / 255 down), 2 keyboard (`p1` modifier
  bits: 1 LCtrl, 2 LShift, 4 LAlt, 8 LWin, 16 RCtrl, 32 RShift, 64 RAlt, 128 RWin; `p2` HID usage),
  3 consumer (16-bit usage, `p1` low, `p2` high), 6 macro (`p1..p3` macro params), 13 firmware function
  (24-bit number, `p1` high … `p3` low), ≥ 0x80 newer function format; 4, 5, 7–12, 14–16 for other
  boards (magnetic switches, gamepad).
- **Function 1 is factory reset.** It can be put on any key. Never write it, never offer it.
- **Macros:** `GET_MACRO`/`SET_MACRO` (0x15/0x25): a 400-byte index of 100 little-endian offsets
  (0 = empty), blocks from offset 400: `[count×2 (LE16), 0, 0]` then per action `[delay LE16, keyCode,
  flags]`, flags 0xB0/0x30 keyboard press/release, 0x90/0x10 for action types 1 and 2 (mouse). The index
  is written without the last-packet flag, then all blocks in one transfer with it.
- **Mouse steps (2026-12-24, search `mouse_text7`):** the driver's macro editor adds them as action type 1 with
  the button bit as key code: 1 left, 2 right, 4 middle, 8 back, 16 forward. It offers no wheel steps. It inserts a
  press and a release with 10 ms each and keeps delays between 5 and 60000 ms.

**Read over the cable (2026-12-22, `ak820 keys show`):** see PROTOCOL_VERIFIED.md. The factory Fn layer
puts **function 1 (factory reset) on Fn+Space**. Unused slots hold a hidden numpad layer on Fn.
- **VERIFIED 2026-12-22:** macro key slot `[6, macro id, mode, count]`: mode 0 once, mode 1 count times,
  mode 2 toggle (repeat until pressed again). See PROTOCOL_VERIFIED.md.

## 14. Game mode block (2026-12-24, from the driver, not verified by writing)

- GET_GAME_MODE 0x11 / SET_GAME_MODE 0x21, 56 bytes; the driver always writes the whole block (search `isDisableWinKey`).
- Byte 1: bit 0 lock Win, bit 1 lock Alt+Tab, bit 2 lock Alt+F4. 2 fnSwitch, 3 sleep in minutes (the page offers
  1-30, 0 = off), 4 key delay (1-5, unit not checked), 5 report rate (3 = 1000, 4 = 2000, 5 = 4000, 6 = 8000 Hz),
  6 system mode, 7 TFT time format, 15 single key wake-up, 17 NKRO, 18-19 wireless report rate, 20 power mode.
- This board holds `00 00 00 05 02 06`, then zeros.
- For the AK820 Pro (cable 34829 and dongle 1-70) the settings page shows only the key delay, and sleep on the
  dongle. The three locks and the report rate are hidden, so the firmware may not support them.
- The factory Fn layer has function 22 "Lock Win key" on Fn+Win (slot 81). Whether it changes byte 1 is not known.
