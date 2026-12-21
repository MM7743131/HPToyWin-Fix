# HPToyWin-Fix

Windows 10/11 bug-fix release for **E1DA PowerDAC V2.1**, forked from `aoneb/HPToyWin`.
E1DA PowerDAC V2.1 用 Windows アプリの不具合修正・操作性改善版です。

## Download / ダウンロード
Download standalone `HPToy.Win.exe` (no separate .NET runtime needed) from [Releases](https://github.com/MM7743131/HPToyWin-Fix/releases).

## Main Fixes / 主な修正点
- **Windows 11 BLE Stability**: Fixed connection errors, GATT resource leaks, and reconnection timeouts.
- **Preset Save & Load Fix**: Fixed byte parsing overflow so user presets (`.tpr`) load properly and keep their saved master volume.
- **PEQ Bypass & Filter UI**: Fixed bypass sync, initial band selection, and `NaN` slider errors.
- **Shift + 1 dB Volume Step**: Hold `Shift` while dragging or pressing arrow keys to adjust volume in `1.0 dB` steps.
- **English Status Messages**: Translated device scan and connection logs into English.

## Presets & Usage Notes / プリセット仕様とご注意
- **Official Presets (`Presets` folder)**: Place `.tpr` files in a `Presets` folder next to `HPToy.Win.exe` to load them as read-only official presets.
- **User Presets (`%AppData%`)**: Saved and editable user presets (`.tpr`) are stored in `%AppData%\HPToy\PresetList\`.
- **First-Time Sync**: If the device retains legacy DSP settings on first connection, select `No processing` once to reset and sync the state.
