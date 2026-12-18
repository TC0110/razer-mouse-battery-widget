---
name: verify-razer
description: Verify the Windows Razer widget build and synthetic protocol, icon, event and cancellation tests.
---

Run `./tools/verify.ps1` from PowerShell with the .NET 10 SDK installed. It builds the test executable and its application reference in Release, then runs the four test groups.

For focused diagnosis inspect `tests/Program.cs` and the corresponding application code. The tests inject fake receiver and power functions. Avoid `--probe` during automated verification because it accesses the USB receiver.

Report build and test results. Hardware behavior needs a separate manual check with the receiver.
