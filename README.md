# Razer Mouse Battery Widget

A Windows notification area icon that displays the battery level of the Razer DeathAdder V3 HyperSpeed. The fill height indicates the remaining charge. The scroll wheel switches color when the fill reaches its midpoint at 75% charge. A dash indicates an unavailable reading.

![Battery indicators at 15%, 60%, 100% and without a reading](docs/battery.png)

## Requirements and launch

The application requires the USB wireless receiver (`1532:00C5`). Bluetooth and other receiver models are unsupported. The following commands build and launch the application from the project directory with the .NET 10 SDK.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows\RazerWidget.exe
```

**First launch:** With your PC plugged in, click the **Hidden icons** arrow (^) near the clock. If the mouse icon is there, drag it onto the taskbar next to the clock. Windows normally remembers this placement after you restart the widget.

## Operation

The application reads the receiver through Windows HID every three minutes on AC power. Battery operation suspends polling and hides the icon.

The tooltip and context menu display the exact percentage. **Exit** closes the application.

![Windows context menu with a simulated charge of 72%](docs/menu.png)

## Testing

The tests and icon preview run without a connected mouse.

```powershell
./tools/verify.ps1
dotnet run --project tests -c Release -- --preview docs/battery.png
```

A direct receiver check requires AC power and a closed tray application. The command is `dotnet .\bin\Release\net10.0-windows\RazerWidget.dll --probe`.

For unattended development, see [Windows development isolation](docs/development-isolation.md). GitHub maintainers can require the `verify-windows` check on pull requests to `main` after the workflow has run successfully.

## References

[razer-taskbar](https://github.com/sanraith/razer-taskbar) provided a visual reference. [razer-battery-report](https://github.com/xzeldon/razer-battery-report) informed verification of the receiver identifier and HID protocol. This project uses an original icon and is independent of Razer.
