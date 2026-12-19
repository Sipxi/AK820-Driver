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
