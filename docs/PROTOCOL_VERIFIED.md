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
