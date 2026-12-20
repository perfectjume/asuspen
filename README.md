# PenRipple for ASUS Pen 3.0

[**Download PenRippleSetup.exe for Windows 11**](https://github.com/perfectjume/asuspen/raw/refs/heads/main/PenRippleSetup.exe)

Experimental tray app for tap vibration and pressure-sensitive drawing on a compatible haptic pen and display. Independent project, unaffiliated with ASUS.

## Get started

1. Download the installer, open it and confirm installation. It is unsigned, so Windows may display a warning. Verify the checksum below before running it.
2. Touch the blue pad with your pen to connect. Repeat after restarting or reconnecting the pen.
3. Set the intensity and try drawing in another app. Close the window to keep PenRipple running. Double-click the tray icon to reopen it.

0% is off. From 1% to 99%, taps use the selected level and sustained contact responds to pressure. Signals below 30% get a boost, so a 5% tap requests 15% power. At 100%, taps, drawing and holds request maximum Windows intensity regardless of pressure. Actual motor output depends on the driver and hardware. Holding still requires ongoing pen reports. Feedback stops after 1.2 seconds without input. Background input, intensity control and vibration depend on Windows and the hardware. Physical vibration across apps has not been verified.

## Installation and removal

Setup places PenRipple.exe in your user Start menu Programs folder and enables startup at sign-in. To remove it, uncheck **Start with Windows**, exit from the tray, open **shell:programs** with Win+R and delete PenRipple.exe. Preferences remain in HKCU\Software\PenRipple.

## Build and verify

Run build.ps1 from Windows PowerShell on Windows 11 with the .NET Framework 4.x compiler and Windows metadata installed. Run PenRippleSetup.exe /test to test extraction and pressure scaling without installing.

SHA-256 of the published installer

`ECC1460E2F030A379D5E0CC2879AB7FDF5A27296ED89D8D7B163A42EF9AC1D7E`
