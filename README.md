# HPToyWin-Mod (for E1DA PowerDAC V2.1)

An enhanced Windows desktop controller for **E1DA PowerDAC V2.1**, featuring AutoEQ / Squiglink preset import, shelf filters, real-time frequency response preview, and safer A/B comparison.

## What's New in v1.1.0
- **Safer A/B Comparison (Auto-Mute)**: Briefly mutes the hardware volume during `PEQ Bypass`, individual band toggles, filter type changes, and EQ imports to minimize digital pop noise as much as possible.
- **Independent PEQ Bypass Master Switch**: Toggling `PEQ Bypass` preserves your individual band `Enabled` states so you can cleanly A/B test your full EQ curve without losing per-band settings.
- **Low Shelf (LSC) & High Shelf (HSC) Support**: Added 2nd-order IIR shelf filters (96 kHz) with Android-compatible `.tpr` preset saving (`BIQUAD_USER` + `SubType`).
- **AutoEQ / Squiglink Text Import**: Added an **Import EQ** button in the Filters tab to paste (`Ctrl+V`) or load `.txt` Equalizer APO filter presets (up to 7 bands).
- **Real-Time Frequency Response Preview**: Displays the combined 20 Hz–20 kHz curve directly below the filter controls, with a **Scale: ±15dB / Auto** toggle button for fixed comparison or automatic zoom.
- **Minor Connection Improvements**: Slight improvements to initial BLE connection stability and cancellation handling.

## Recommended Workflow with AutoEQ / Squiglink (7-Band 96 kHz Optimization)
PowerDAC V2.1's hardware DSP operates internally at **96 kHz** and supports up to **7 PEQ bands**. To match the DSP math 1:1 and avoid wasting bands on 10 kHz+ coupler resonance artifacts:
1. Open **AutoEQ** (`autoeq.app`) or **Squiglink**, select your headphone/IEM, and choose **Custom Parametric Eq** (or set **Filters = 7** in Squiglink).
2. Configure **7 filter slots** (e.g., `Low-Shelf` for Filter 1, `Peaking` for Filters 2–6, and `High-Shelf` for Filter 7).
3. Set **Max frequency (Hz) = `10000`** and **Sampling rate (Hz) = `96000`**.
4. Download or copy the generated Equalizer APO `.txt` output.
5. In `HPToyWin-Mod`, go to the **Filters** tab, click **Import EQ**, paste (`Ctrl+V`) or load the `.txt` file, and click **Apply**.
6. *Note*: `Preamp` values are shown as a reference on import without overwriting your Master Volume—lower Master Volume slightly if digital clipping occurs.
