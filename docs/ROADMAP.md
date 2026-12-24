# Roadmap — AK820 Pro Driver

Each phase ends with: working code, tests green, a short demo, a commit, and notes in
`docs/PROTOCOL_VERIFIED.md`.

---

## Phase 0: Research & skeleton (no writes to the keyboard)
- [x] Read `docs/RESEARCH_NOTES.md` and ak820pro-modder's `docs/PROTOCOL.md`, `PER-KEY-RGB.md`,
      `COMPATIBILITY.md`. Write a short comparison: where they agree, where they conflict.
- [x] Download the official driver bundle, pretty-print it, and index the relevant code in
      `docs/driver-excerpts/` (music V1/V2, device info, transport, config selection). Key layouts
      extracted to `layouts/raw-driver-configs/`. LED effect, TFT, key/macro encoders: later phases.
- [x] Download `Music.exe` and figure out what it is: an Inno Setup installer (`docs/MUSIC_EXE.md`).
- [ ] Unpack the installer with innoextract and analyse the plugin binary (optional, low priority).
- [x] Create the solution skeleton (projects listed in the README), CI-free local build, xUnit set up.
- [x] `Ak820Driver.Cli list`: enumerate HID devices with VID 0x0C45, print collections and the
      detected protocol profile.

## Phase 1: Safe talking (read-only)
- [x] Transport over HidSharp: open the control collection (0xFF60 dongle, 0xFF68 USB), write report, read with timeout,
      match responses by `0x55` + cmd, retries, hex debug log.
- [x] Opcode safety in the transport: per-session allowlist plus a hard denylist (OTA, flash
      download, factory reset, calibration).
- [x] `GET_DEVICE_INFO` → print all fields. Test on dongle AND wired USB.
- [x] Read-only dumps: game mode, LED effect, custom LED data, key matrix, Fn matrix, default Fn
      matrix, macros → JSON backups in `%APPDATA%/AK820ProDriver/backups/`. All-lights RGB left out: its
      request carries LED data and its side effects are unknown.
- [x] Decide the firmware family / music version from real data: web protocol, music v2,
      lightingVersion 1, firmware 1.20.

## Phase 2: Lighting basics (first writes, reversible)
- [x] `SET_LED_EFFECT`: modes, colors, brightness, speed, direction. All mode IDs mapped
      (0 off, 1–19 from the driver, 128 per-key); mode 3 does nothing on firmware 1.20.
- [x] Restore-from-backup command for the LED effect (`effect restore`); keys and macros later.
- [x] Find the live, RAM-only per-key path (see open question 3). One test frame first,
      all keys red, then a moving column, then measure FPS.
      Found: 2.4G `0x3C` RGB565. LED order verified, smooth at 20/30/60 FPS. USB `0x32` verified 2026-12-22: answers every chunk, RAM only, about 12.5 ms per frame.
- [x] Layout file for the board (`layouts/ak820pro-ansi.json`, LED order verified; x/y positions still to add): key name ↔ LED index ↔ row/col
      ↔ physical position (x, y in key units) for nice spatial effects.

## Phase 3: Music rhythm (the main goal)
- [x] `Ak820Driver.Audio`: WASAPI loopback capture of the default output device, follow device changes
      (headphones ↔ speakers) automatically.
- [x] Analyzer: FFT (2048, Hann window), log-spaced bands (configurable, e.g. 16 / 21 / 32),
      per-band attack/decay smoothing, adaptive gain, noise gate, silence detection.
- [x] Beat / onset detection (spectral flux on low band + adaptive threshold). BPM estimate still open.
- [ ] Frame sinks for every delivery path we confirmed: V1 21-band packet (`0x35`),
      per-key stream (USB `0x32` / 2.4G `0x3C` RGB565), whatever Phase 2 found.
- [ ] Music effects (each one is its own `IFrameEffect` class):
  - [x] **Spectrum columns**: bars across the keyboard columns, gradient by height.
  - [x] **Bass pulse**: whole board breathes with the kick, color drifts with mids/highs.
  - [x] **Beat ripple**: on each beat a ring expands from the spacebar (or random key).
  - [x] **Center VU**: level meter growing from the middle outwards.
  - [x] **Rain / sparkle**: random keys flash on high-frequency transients.
  - **Frequency → hue mapping**: dominant frequency decides color, loudness decides brightness.
  - **Port of the official V1 modes** once we know what they are.
- [ ] Settings: sensitivity, smoothing, color palettes, FPS cap, which output device to listen to.
- [ ] Latency check: audio → light under ~50 ms total. Measure and document the numbers.

## Phase 4: The app
- [x] Avalonia UI: device status (connection, battery), music page with live spectrum preview,
      on-screen keyboard showing the current frame. Lighting page still open (Phase 5).
- [x] Tray icon: on/off, quick mode switch, quit. Start minimized / autostart option.
- [x] Settings persistence (JSON in `%APPDATA%/AK820ProDriver/`).
- [x] Global hotkeys: music on/off, next effect, palette, brightness; configurable on the Settings page.
- [x] Auto-reconnect when the dongle sleeps / keyboard wakes (polling; the notify opcodes are not used yet) (`GET_24G_DISCONNECT_NOTIFY`,
      `GET_DEVICE_NOTIFY`).
- [x] UI vibe: cozy lofi / coffee-pastel palette, rounded, calm. Dark roast by default, latte light theme.

## Phase 5: Parity with the official driver
- [x] Per-key custom lighting editor (click keys, paint colors, save to board). Lighting page in the app.
- [ ] Side light / light box if the board has them.
- [ ] TFT screen: built-in presets, upload image/GIF (≤ frame limit from device info; still image and animation verified over the cable via the CLI;
      Screen page in the app verified with a GIF on 2026-12-22), clock sync (done: on connect and by button, over 2.4G),
      screen page switch.
- [x] **Full USB cable support in the app**: everything the dongle does (live stream over `0x32`, lighting,
      clock) also over the cable, so plugging it in no longer pauses the app. Done and verified 2026-12-22,
      including switching on the fly: to the dongle when the cable is pulled (about 90 ms), back when it is
      plugged in (about 2 s). Open: battery reads 0% right after plugging in.
- [ ] Bluetooth support (later, after USB).
- [ ] Profiles (`SET_PROFILE`).
- [ ] Game mode. Layout read from the official driver (RESEARCH_NOTES §14); nothing written yet.
- [x] Key remap + Fn layer (backup + explicit confirmation). Keys page verified 2026-12-22 (key table; Fn layer written by the CLI, not yet from the page).
- [x] Macros (backup + explicit confirmation). Macros page and Macro keys verified 2026-12-22; step editor with mouse buttons built 2026-12-24, left button verified on the keyboard.
- [x] Battery level display (Keyboard page).
- Not planned: firmware update / OTA, factory reset button (unless explicitly needed), calibration.

## Phase 6: New features (beyond the official driver)
- [x] **Lo-fi palette** for music effects, with a background glow (warm tones, darker over brighter backgrounds).
- [x] **Per-app profiles**: switch lighting when the focused app changes (IDE, game, browser). Built on 2026-12-24:
      Profiles page, music / live / stored lighting per program, never writes to flash. Verified on the
      keyboard over 2.4G the same day. Open: Store apps (they all report as
      ApplicationFrameHost), own brightness per profile.
- [x] **Key ripples** from real keypresses (hook only while the mode is on, nothing logged). A software
      dark-on-press was built and removed: not worth it. A heatmap is still open.
- [x] **TFT Now Playing**: track + cover from the Windows media session, cover full screen, rare updates to spare the flash. Verified 2026-12-22.
- [x] **System monitors on keys**: CPU on the F-row, memory on the digits, GPU on Q to P.
- [x] **Pomodoro / timer** on the F-row. Showing it on the TFT is still open.
- [ ] **Notifications flash** (optional): pulse a key on new notification.
- [x] **Screen ambient**: keys follow the main monitor. Other monitors and exclusive fullscreen games are still open.
- [ ] **CLI** for scripting: `ak820 effect set ...`, `ak820 music on`, etc.
- [ ] **OpenRGB SDK server** compatibility (expose the board so other RGB apps can drive it).
- [ ] Effect presets import/export (share JSON).

## Phase 7: Polish
- [x] Single-file publish: `scripts/publish.ps1` (every release since 0.1.0 is one self-contained exe). No installer.
- [x] README with screenshots/GIFs, MIT license, credits (AJAZZ driver research, ak820pro-modder).
- [x] Crash-safe: the keyboard goes back to its stored lighting by itself when frames stop (streams are RAM only,
      verified for `0x3C` and `0x32`), so an exit or crash needs no restore code.

## Maybe later
- [ ] Dim LED color calibration: on dim keys yellow looks greenish, purple bluish and turquoise greenish.
      First look at 15% brightness: only a slight red lift seemed needed (gamma about 0.93-1.0); lower
      brightness and blue were not judged. RGB565 packing also drops the low bits (5 for red and blue,
      6 for green), which tints very dim colors, so try rounding first. The test command and the
      correction class are in git history: commits 187a397, 92e1376 and 6e8f5ba.
