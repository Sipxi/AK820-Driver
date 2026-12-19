# Official web driver: reference points

Where the relevant code lives in the AJAZZ web driver, for anyone reproducing the research.
The vendor's code is not redistributed here. Download the bundle and pretty-print it as described
in RESEARCH_NOTES §1; the line numbers below then match.

- Bundle: `https://ajazz.driveall.cn/assets/layout-classic-DRD28tSm.js`, fetched 2026-12-19
- SHA-256: `d3510cc57c663bd1a83e88f21788a084513762e5396b6e74061be983795e457a`
- Pretty-printed with `jsbeautifier` (indent 2)
- Minifier names change with each deploy. Search by the string literals given below.

| Lines | Minified name | What | Search for |
|---|---|---|---|
| 133510–133664 | `tj`, `nj`, `DCe`, `rj` | Send with retries, AA frame builder, 0x55 response parser, response wait | `数据包头错误` |
| 133845–133882 | `dj` | `GET_DEVICE_INFO` request and 48-byte decode | `tftColorByteOrder` |
| 134599–134690 | `ZCe` | `setMusicData` (V2): USB 0x32, 2.4G 0x3C RGB565, other wireless custom header | `SET_MUSIC_DATA_24G_64_BYTE` |
| 134691–134708 | `QCe` | `setMusicDataV1`: 21 bands + checksum at byte 31 | `setMusicDataV1` |
| 51050 | `OT`, `kT` | RGB565 packing, big-endian byte pair | `& 248) << 8` |
| 155823–155835 | `DH`, `OH`, `TH` | Browser audio capture (`getDisplayMedia`) and loudness | `getDisplayMedia` |
| 156020–156120 | (music V2 UI) | Frame `[ledIndex, r, g, b]` from keyList + keyOffset, 50 ms loop, latest-frame-wins | `发送音乐律动数据失败` |
| 128574–128629 | `I` | Config selection; dongles use manufacturer/product from device info | `configFileName` |
| 128107–128122 | (registry) | Config files `3141-65274-2.4G Dongle-<manufacturer>-<product>.ts` | `2.4G Dongle-1-70` |

Key layouts extracted from the driver configs (key tables only) are in `layouts/raw-driver-configs/`.
