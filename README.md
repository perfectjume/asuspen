# PenRipple for ASUS Pen 3.0

[**Download PenRippleSetup.exe for Windows 11**](https://github.com/perfectjume/asuspen/raw/refs/heads/main/PenRippleSetup.exe)

Experimental tray app for tap vibration and pressure-sensitive drawing on a compatible haptic pen and display. Independent project, unaffiliated with ASUS.

## Get started

1. Download the installer, open it and confirm installation. It is unsigned, so Windows may display a warning. Verify the checksum below before running it.
2. Touch the blue pad with your pen to connect. Repeat after restarting or reconnecting the pen.
3. Set the intensity and try drawing in another app. Close the window to keep PenRipple running. Double-click the tray icon to reopen it.

- **Tap vibration** controls an extra click on lift after a stationary tap shorter than 170 ms.
- **Drawing intensity** controls moving strokes. At 100% drawing stays at full power.
- **Drawing minimum** boosts light strokes when drawing intensity is between 1% and 99%.
- **Hold vibration** controls sustained contact after 170 ms of initial stationary contact or 170 ms after movement stops.

Set tap, drawing or hold to 0% to disable that effect independently. Use Haptics to mute all three. Continuous drawing feedback starts immediately on tip contact, even at zero reported pressure. This includes the initial contact of a tap. There are no repeated light-touch clicks. Pressure updates are handled on incoming pen reports. The test pad distinguishes contact at zero pressure, very light pressure and hover. A tip contact flag or positive pressure can start feedback. If the device reports hover alone, PenRipple cannot tell whether the tip is touching the glass. Movement detection depends on pen position reports. Holding still requires ongoing pen reports. Feedback stops after 1.2 seconds without input. Background input, intensity control and vibration depend on Windows and the hardware. Physical vibration across apps has not been verified.

## Automatic updates • 1.5.4

Exit older builds from the tray and run the new installer once. PenRipple checks this repository at launch and every 12 hours. Newer signed builds install automatically and take effect the next time you launch PenRipple. The main window shows the running version beside PenRipple, the latest check result and a Check for updates button. Use Automatic updates to turn background checks on or off. These controls are also available from the tray. If offline, the app keeps working.

Updates use a separate RSA signature verified by the app. The installer itself has no Windows publisher certificate.

## Installation and removal

Setup places PenRipple.exe in your user Start menu Programs folder and enables startup at sign-in. To remove it, uncheck **Start with Windows**, exit from the tray, open **shell:programs** with Win+R and delete PenRipple.exe. Preferences remain in HKCU\Software\PenRipple.

## Build and verify

Run build.ps1 from Windows PowerShell on Windows 11 with the .NET Framework 4.x compiler and Windows metadata installed. Run PenRippleSetup.exe /test to test extraction and pressure scaling without installing.

For maintainers, increment AssemblyVersion in Updates.cs, rebuild, then run Publish.ps1 from the project directory on the original Windows signing account. Run PenRipple.exe /verify update.txt and check for exit code 0. Commit update.txt, the installer, updated checksum and source together. Losing the signing key requires a manual reinstall to trust a replacement key.

SHA-256 of the published installer

`31A05BF0D87F358BFE2E077A8902374CE4B4EF230832C3598E6C305ACA92A78E`
