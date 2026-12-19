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
