# HPToyWin-Mod (for E1DA PowerDAC V2.1)

Unofficial enhanced Windows desktop controller for **E1DA PowerDAC V2.1** (fork of [aoneb/HPToyWin](https://github.com/aoneb/HPToyWin)).  
E1DA PowerDAC V2.1 向けの非公式・機能強化版 Windows コントローラーです。BLE 接続の安定化、PC側を正とする自動プリセット同期、AutoEQ / Squiglink インポート、リアルタイム周波数特性プレビューなどを追加しています。

---

## Screenshot / スクリーンショット

<img width="1595" height="861" alt="HPToyWin-Mod AutoEQ Import & Live FR Preview" src="https://github.com/user-attachments/assets/47bdf7f2-b166-4b12-a52a-532240fa7805" />

*Left: `HPToyWin-Mod` (`Filters` tab, `Import EQ` dialog, `Write completed`) / Top-right: `AutoEQ` (`KZ PRX`) / Bottom-right: `KZ PRX ParametricEq.txt`*

---

## Key Features & Improvements / 主な機能と改善点

* **BLE Connection & Auto Sync（接続の安定化と自動同期）**:
  * Fixed Windows 11 BLE errors (`E_INVALIDARG`), GATT resource leaks, and reconnection timeouts; connection logs are translated into English.
  * **Automatic Preset Sync on Connect**: Treats the PC app as the single source of truth and automatically pushes the active preset and master volume to the device upon connection (mismatch prompt removed in v1.1.1).
* **Safer A/B Comparison（ポップノイズ抑制）**:
  * **Auto-Mute**: Briefly mutes volume during bypass, band toggles, filter edits, and EQ imports to reduce digital pops.
  * **Independent PEQ Bypass**: Keeps per-band enabled states intact while toggling the master bypass.
* **EQ & Preset Enhancements（EQ・プリセット拡張）**:
  * **Low/High Shelf (LSC/HSC)**: Supports 96 kHz 2nd-order IIR shelf filters with Android-compatible `.tpr` (`BIQUAD_USER` + `SubType`) export.
  * **AutoEQ / Squiglink Import**: Paste (`Ctrl+V`) or load `.txt` Equalizer APO presets (up to 7 bands) via **Import EQ** in the **Filters** tab.
  * **Live Frequency Response Preview**: Real-time 20 Hz–20 kHz composite curve with **±15 dB** and **Auto** scale modes.
* **Usability Fixes（操作性・不具合修正）**:
  * **Shift + 1 dB Volume Step**: Hold `Shift` while dragging the volume slider or pressing arrow keys to adjust Master Volume in exact 1.0 dB increments.
  * Minor UI Fixes
---

## Recommended AutoEQ / Squiglink Workflow / 推奨ワークフロー

PowerDAC V2.1 runs internal DSP at **96 kHz** with up to **7 PEQ bands**.

1. Open [AutoEQ](https://autoeq.app) or **Squiglink** and select your headphone/IEM.
2. Choose **Custom Parametric Eq** (**Filters = 7** on Squiglink) and assign slots (e.g., Shelf + Peaking).
3. Set **Max frequency = `10000` Hz** (range `20–10000 Hz`) and **Sampling rate = `96000` Hz**.
4. Export or copy the Equalizer APO `.txt` output.
5. In **HPToyWin-Mod** → **Filters** → **Import EQ**, paste (`Ctrl+V`) or load the file and click **Apply**.

> **Note**: Preamp values are shown for reference only and do not overwrite Master Volume; lower Master Volume if digital clipping occurs.

---

## Installation & Build / 導入とビルド

1. Download the standalone executable **`HPToy.exe`** from [Releases](https://github.com/MM7743131/HPToyWin-Mod/releases) (no separate .NET runtime installation required).
2. Enable Windows Bluetooth, connect **E1DA PowerDAC V2.1**, and run `HPToy.exe`.
3. **Build from source**: Requires .NET SDK on Windows; run `编译并运行.bat` or build via Visual Studio / `dotnet publish`.

---

## Changelog Highlights / 更新履歴の要点

* **v1.1.1**: Replaced the connection mismatch prompt with automatic preset & master volume sync (PC app as single source of truth); instant graph updates and minor UI fixes.
* **v1.1.0**: Added Auto-Mute, independent PEQ Bypass, Low/High Shelf (LSC/HSC) filters, AutoEQ/Squiglink import, live FR preview, and initial BLE discovery improvements.
* **v1.0.0**: Fixed Windows 11 BLE stability (`E_INVALIDARG` / GATT leaks / timeouts), `.tpr` volume restore overflow (`sbyte.Parse`), PEQ Bypass state sync, `NaN` guards, `Shift` + 1 dB volume step, and English connection logs.

---

## Disclaimer / 免責事項

- This is an unofficial, community-developed modification of [aoneb/HPToyWin](https://github.com) and is not affiliated with or endorsed by E1DA. Use at your own risk.
- 本ソフトウェアは [aoneb/HPToyWin](https://github.com) をベースとした非公式の改造版であり、E1DA 公式とは一切関係ありません。ご使用は自己責任でお願いいたします。

---
  
## Credits / クレジット

* Original Project: [aoneb/HPToyWin](https://github.com/aoneb/HPToyWin)
* Hardware: E1DA PowerDAC V2.1
