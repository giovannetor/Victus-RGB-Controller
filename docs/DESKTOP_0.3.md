# 0.3 desktop and manual acceptance

Build Victus.sln for Release x64 as described in the README. Run Desktop\bin\Release\Victus.Desktop.exe from its output folder with Victus.Core.dll, Victus.Hp.dll and Victus.Windows.dll alongside it. The static HP backend requires the reviewed locally installed Light Studio package. The LampArray test does not load the HP SDK.

## Screen-only checks

- The initial HP check reads device information. An SDK access failure leaves the HP action disabled. Preview and the Windows tab remain usable.
- Pick a swatch or drag the red, green and blue sliders. Check the static hex value and the illustrated single-zone keyboard. Its keys are illustrative and cannot be individually controlled.
- Choose Rainbow, Breathing, Pulse or Fade and click Play preview. Stop or Esc restores the static preview. One cycle lasts six seconds. Fade ends at violet before returning to the static selection. No preview frame has a physical output path.
- Changing the backend, connecting, checking, moving sliders, or opening the confirmation must not issue a color request. Cancel or leave the window to discard a pending confirmation.

## Manual LampArray test on Windows 11

1. Note the original color and how to restore it with OMEN. Ensure keyboard lighting is on. Do not start a competing color test. Use a normal desktop session.
2. Select a clearly distinguishable static color such as cyan (#00CAFF). Stop any preview. Select **LampArray · Test** and click **Connect**. Opening the endpoint can temporarily affect Windows arbitration even before a write.
3. Keep the window active. Check for **Available** and **OMEN 0461:0001**. The app requires one enabled interface, VHF and OMENLighting ancestry, the reviewed vendor and product, Scene kind and exactly four logical lamps.
4. If unavailable, check Windows Settings > Personalization > Dynamic Lighting, both globally and for OMEN Lighting. Check foreground priority. A manual disconnect and reconnect while focused can refresh the session. Stop if unavailable or ambiguous. Do not disable services or force a write.
5. Click **Test once**. Verify the proposed hex color. To cancel, press Esc or Cancel. To perform the single physical trial, type **YES** in this window and click **Send once**. Switching apps clears confirmation. Avoid black, which Windows treats as off.
6. Observe the actual keys while the window remains active. Record the displayed result, requested color, physical response, and whether focus loss or disconnect restores the prior appearance. A returned call only means the API returned without throwing. Do not interpret that as visual confirmation.
7. Click **Disconnect**. Windows may resume another controller. Restore the original color manually in OMEN if necessary. Stop on failure or unexpected behavior. Do not repeat as an animation.

## HP SDK

Select **HP SDK**, then **Check device**. Require Ready and lighting on. For a separately intended static change, choose **Apply once**, verify the color, type **YES** and click **Send once**. No fallback between backends occurs. For permissions issues see the [CLI guide](../README.md). The app never self-elevates.

## Safety and implementation

The desktop and CLI use the same physical controller mutex and per-user attempt record. Attempts use a five-second minimum spacing and a 30-second duplicate guard for the last color. A cancelled or failed attempt may still consume the cooldown. These are software safeguards only. The controller does not retry. Monitor updates sample availability approximately every 400 ms while active. Device removal, denied access or deactivation blocks confirmation. A short change between samples may be missed. The adapter checks readiness again before the single [SetColor](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.setcolor) call. Cancellation cannot recall a call already dispatched.

Connection starts the asynchronous WinRT request on the active dispatcher. Enumeration, waiting, status sampling, HP SDK work and physical calls run outside the UI thread. Disconnect stops monitoring and drops the app's reference. Release timing and lighting ownership remain under Windows control. No explicit color restoration or background provider registration is performed.

## Evidence and limits

Both x64 builds passed 83 automated tests and the WPF offline smoke check locally. The smoke check constructs and lays out the window without starting hardware discovery, exercises preview start and stop, and verifies that switching to the Windows panel alone cannot enable a write. Synthetic tests exercise target filtering, confirmation-independent cancellation, shared cooldown, RGB conversion and refusal after access loss.

Interactive WPF testing showed a working Rainbow preview, HP query access error in the test context, and an identified but unavailable Windows array. A repeat with the earlier temporary GUI probe also returned false for all 24 active and 16 hidden samples, unlike the [earlier run](OMEN_PRIORITY_STUDY.md). Foreground focus alone does not guarantee availability. No settings or services were changed. No physical color change was attempted with 0.3. Subsequent owner test confirmed physical HP SDK static color as administrator. LampArray stayed unavailable both normally and as administrator. See the [0.3.1 follow-up](CONTROLLER_0.3.1.md). The [live effect gate](ANIMATION_SAFETY.md) remains closed.
