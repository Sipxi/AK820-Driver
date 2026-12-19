# Sniffing the official driver (ground truth)

Goal: record what the official web driver (and `Music.exe`, if it runs) actually sends, so our
encoders can be checked byte-for-byte.

## Setup (Windows)
1. Install **Wireshark** and tick **USBPcap** in its installer. Reboot.
2. Find the right USB root hub: plug/unplug the dongle (or cable) and see which USBPcap interface
   shows traffic.
3. Start capture on that interface.
4. Display filter for the keyboard / dongle (VID 0x0C45):
   - first find the device address from the GET DESCRIPTOR packets, then
   - `usb.device_address == <N> && usb.transfer_type == 0x01` (interrupt transfers = HID reports)
   - or `usbhid.data` to see only HID payloads.
5. Outgoing reports start with `aa`, responses with `55`.

## What to record (one capture file per action, name it clearly)
- `connect.pcapng`: open https://ajazz.driveall.cn, connect the device, wait 5 s.
- `effect_<mode>.pcapng`: switch each lighting mode once.
- `brightness_1_to_6.pcapng`, `speed_1_to_6.pcapng`, `color_red.pcapng`, `color_green.pcapng`.
- `custom_led_one_key.pcapng`: paint ONE key in custom lighting and save.
- `tft_preset.pcapng`, `tft_clock_sync.pcapng`.
- `music_v1.pcapng`: with Music.exe running (if possible), play a track for ~10 s.
- Repeat key captures in **wired USB** and **2.4G** mode. They can differ (report size 32 vs 64?).

Don't record captures of key remap/macro saving unless we're in that phase. They're not dangerous to
record, just noise for now.

## Exporting for analysis
- `File → Export Packet Dissections → As JSON` or use `tshark`:
  `tshark -r music_v1.pcapng -Y usbhid.data -T fields -e frame.time_relative -e usbhid.data > music_v1.tsv`
- Put the exported files into `captures/` (git-ignored if large) and decode them with a small
  parser in `KeyPulse.Cli` (`keypulse decode captures/music_v1.tsv`) that pretty-prints packets
  using our protocol decoder. If our decoder can't explain a packet, that's a finding.
