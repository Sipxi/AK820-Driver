# Research comparison: our notes vs ak820pro-modder and friends

Written 2026-12-19 (Phase 0). Sources read:
- `wsclx/ak820pro-modder` @ main (pushed 2026-10-24, MIT): `docs/PROTOCOL.md`, `PER-KEY-RGB.md`,
  `COMPATIBILITY.md`, `MACOS-800A.md`, `research/2026-10-25-board-scan.md` (German).
- `gha-projects/ak820-mac` @ `abd46c4` (MIT): `docs/PROTOCOL.md`, `docs/receptor-24g.md`.
- Official web driver bundle `layout-classic-DRD28tSm.js` (see `driver-excerpts/README.md`).

Nothing here is verified on *our* board yet. Tags as in RESEARCH_NOTES.

---

## 1. There are at least THREE protocol profiles, not one

| Profile | How to recognise it (HID collections) | Framing | Seen on |
|---|---|---|---|
| **A: web protocol** | control `0xFF68` (64 B out), TFT `0xFF67` (4104 B out) | `AA cmd len addrLo addrHi x x x` + payload, reply `55 …` (our RESEARCH_NOTES §3) | 0x8009 fw 1.07, 0x800A fw 1.16 |
| **B: legacy feature reports** | control `0xFF13` (64 B feature), TFT `0xFF68` (4096 B out), no `0xFF67` | `04 cmd sub …`, sessions `04 18 → … → 04 02 (SAVE) → 04 F0` | 0x800A fw 1.10/0x0111, some 0x8009 |
| **Old receiver 0xFDFD** | `0xFF60`, **32-byte** output reports | `[cmd][len][chunk][≤28 data][sum@31]`, no AA magic | AK820 Pro with receiver fw 1.38 |

**Our board:** dongle `0xFEFA`, collections `0xFF60` and `0xFF59`, **64-byte** reports. That
matches none of the three rows exactly. It is not the 32-byte `0xFDFD` receiver. The web driver
treats `0xFEFA` as a profile-A device (AA framing on the first collection it opens).

Rule everyone converged on (high confidence): **choose the protocol by HID collections, never by
PID alone.** PIDs are shared between families and with unrelated Sonix devices (webcams, AULA boards).
→ Matches our `KnownDevices.IsControlCollectionCandidate` (PID + usage). We must extend it into a
"profile detector" once we see the wired collections.

## 2. Our board is probably a NEWER revision with music V2 (big finding)

The web driver picks a config for dongles by **`<vid>-<pid>-<name>-<manufacturer>-<product>`**, where
manufacturer/product come from `GET_DEVICE_INFO` bytes 12–15 (see `driver-excerpts/README.md`).

AK820 configs under `0xFEFA` (all have a TFT config):

| Config file | Image | Keys | Music |
|---|---|---|---|
| `3141-65274-2.4G Dongle-1-70` | AK820_0d.png | 81 (ANSI) | **v2** |
| `…-1-98` | AK820_en.png | 82 (ISO) | **v2** |
| `…-1-99` | AK820_de.png | 82 (ISO-DE) | **v2** |
| `…-1-100` / `…-1-101` | fr / es | 82 | **v2** |

The matching wired PIDs `0x880D` (AK820_0d, ANSI) … `0x8812` are also **music v2**, and dongle
product 70 has exactly the same keyList as wired `0x880D`. The old wired PIDs (`0x8009`, `0x800A`,
`0x8049`, `0x8099`), which the modder projects own, are **music v1**.

So RESEARCH_NOTES §7.1 ("the AK820 Pro uses `musicV1`") is **probably WRONG for our board**. If it is
a v2 board, the official driver streams **per-key RGB from the host**: on 2.4G through `0x3C`
(RGB565 BE, only when `reportCount == 64 && lightingVersion == 1`), on USB through `0x32`. That is the
best case for AK820 Pro Driver. First `GET_DEVICE_INFO` (Phase 1) settles it: we need `manufacturer`,
`product`, `lightingVersion`, `frameVersion`.

Raw layouts are in `layouts/raw-driver-configs/` ([JS]).

**Update 2026-12-19 [OBS]:** the test board enumerates as wired `0x880D` (ANSI) with `0xFF68` +
`0xFF67` and no `0xFF13`, so it is a web-protocol board from the music-v2 group. See `PROTOCOL_VERIFIED.md`.

## 3. Where the sources agree with RESEARCH_NOTES

- AA/55 frame layout, chunking, last-packet flag in byte 6, report ID 0. (modder PROTOCOL.md = §3) ✅
- Opcode values for GET/SET key, LED effect, custom LED, macro, TFT (35 = SET_LED_EFFECT etc.). ✅
- SET_LED_EFFECT 16-byte payload incl. `0xFF` at [4] and `AA 55` at [14..15]. ✅
  Modder says brightness/speed range is **0–5** on the wire; our config shows min 1 / max 6 in UI
  units. Likely UI value − 1. **Verify.**
- `setMusicDataV1` packet: `AA 35 00 p1 p2 p3` + 21 bands + checksum at byte 31. ✅ (bundle re-read)
- Music V2 send paths (USB 0x32, 2.4G 0x3C, other wireless custom header `AA 35 idx level`). ✅

## 4. New facts that fill our open questions

- **V1 params p0..p2** (open question 4): on the old receiver the same packet is `[mode, background,
  background brightness]` + 21 bar heights **0–6 (rows lit per column)**, firmware draws the bars.
  Modes: 1 green/yellow/red, 2 rainbow, 3 reverse rainbow, 4 gradient, 5 spectrum cycle, 6 white,
  7 red, 8 orange, 9 yellow, 0x0A blue, 0x0B green, 0x64 "ambilight". [EXT, gha-projects]
- **Live per-key exists on family B** (`04 20`, 512 B `[idx,r,g,b]`, no SAVE, ~23 fps, keyboard falls
  back to the saved effect when frames stop). Nobody has power-cycled to prove "no flash write". [EXT]
- **Command 52 `SET_TEMPORARY_COMMAND_DATA` is the TFT clock setter** (`5A 01 5A yy mm dd hh mm ss wd`).
  It is not a generic live-LED channel. Lower priority as a per-key candidate. [EXT]
- **TFT only works over the cable**, on every profile and in the official driver. [EXT]
- Battery over the old receiver always returns 0. Over the cable on family B it is not readable. [EXT]
- Modder's own audio mode streams through `SET_CUSTOM_LED_DATA` (36): flickers at ~15 fps and
  **may wear flash**. This confirms our safety rule 8. Don't copy that approach. [EXT]
- The web driver's music V2 loop: 50 ms timer (~20 fps), **latest-frame-wins** coalescing (if a send
  is in flight, keep only the newest frame). On 2.4G: 0 retries, 10 ms timeout, and a timeout
  **aborts the rest of that frame's chunks**. Good design to copy. [JS]
- Firmware-numbers don't sort by family (1.07 A, 1.10 B, 1.16 A). bcdDevice ≠ firmware version. [EXT]

## 5. Conflicts / things to watch

| Topic | Ours | Theirs | Resolution |
|---|---|---|---|
| Wired PID of AK820 Pro | 0x800A / 0x8049 | 0x8009 / 0x800A | Both exist. Ours is likely 0x880D–0x8812 (see §2). `ak820 list` with cable decides. |
| 0xFEFE | — | Bluetooth (modder) vs "2.4G Dongle" (web driver) | Unresolved; irrelevant until BT. |
| "Factory reset" | opcode 15 | family B has no reset opcode; driver re-sends defaults | Keep 15 forbidden. |
| Brightness range | 1–6 | 0–5 on wire | Verify with GET_LED_EFFECT in Phase 1. |
| TFT IMAGE_CFG `04 72` | — | wipes the stored image on fw 1.16 profile-A boards | Never send profile-B commands to a profile-A board. |

## 6. Consequences for the plan

1. Phase 1 `GET_DEVICE_INFO` is the single most important experiment. Allowlist = queries only.
2. Add a **profile detector** (collections → A / B / old-receiver / new-dongle) before any write.
3. Phase 2 live-frame test on 2.4G: `0x3C` (if lightingVersion == 1). On cable: `0x32`. One frame,
   all keys one colour, then power-cycle to check nothing persisted.
4. Music V1 (`0x35`, firmware-drawn 21 bars) is the fallback if the board turns out to be v1.
