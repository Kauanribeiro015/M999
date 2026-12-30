<h1 align="center">M999 Ultra for Linux</h1>

<p align="center">
  Configure the <strong>Redragon King Ultra M999</strong> over USB or the 2.4 GHz receiver.<br>
  Switch profiles in one click and check the battery from the KDE system tray.
</p>

<p align="center">
  <a href="https://github.com/Kauanribeiro015/M999/releases/tag/v3.0.0"><img src="badges/release.svg" alt="Release 3.0.0"></a>
  <a href="#device-support"><img src="badges/linux.svg" alt="Linux x86-64"></a>
  <a href="#build-and-test"><img src="badges/avalonia.svg" alt="Avalonia and .NET 10"></a>
</p>

<p align="center">
  <strong><a href="#installation">Installation</a></strong> ·
  <a href="https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz">Download portable version</a> ·
  <a href="https://github.com/Kauanribeiro015/M999/issues">Support</a> ·
  <a href="../README.md">Português</a>
</p>

<p align="center">
  <a href="../Previews/3.0-Macros.png"><img src="../Previews/3.0-Macros.png" width="740" alt="M999 macro editor with six keyboard and mouse events"></a>
  <br><sub>Version 3.0 macro editor with a test sequence containing K, a left click and M.</sub>
</p>

M999 Ultra is an independent Linux application written in C# with Avalonia. It communicates directly with the mouse. The Windows software and Wine are not required.

## Features

- Set five DPI levels and choose a USB report rate of 125, 250, 500 or 1,000 Hz.
- Assign mouse buttons, keyboard shortcuts and macros. Record keystrokes and clicks within the app and edit the delay after each action.
- Switch between local profiles. With automatic saving enabled, selecting a profile applies supported settings and previously authorized macros for that session.
- Adjust click debounce, sleep timers and charging dock lighting.
- Check battery level and charging status in the KDE tray. Periodic polling stops when the wireless mouse rests off the dock.

## Device support

Tested on **CachyOS x86-64 with KDE Plasma and Wayland**. Connect one interface at a time.

| Connection | USB ID | Support |
| --- | --- | --- |
| 2.4 GHz receiver in the dock or PC | `320f:226f` · Telink 0104 | Battery, profiles, buttons and macros |
| USB data cable directly to the mouse | `320f:22a4` · EVISION 0104 | Battery, profiles, buttons and macros |
| Direct Bluetooth | — | Unsupported |

Other models may share these USB IDs. Confirm the model before granting access. Pairing and firmware updates are outside the scope of this release.

## Installation

Use Linux x86-64 with systemd and udev, Git, Make and the **.NET 10 SDK**. Check for version 10 with `dotnet --list-sdks`. The first build downloads dependencies. Minimal systems also need Bash, sudo, coreutils, findutils, grep, sed, util-linux (`runuser`), `getent` and `udevadm`.

If you previously ran `./instalar.sh`, quit the app from the tray and run `~/.local/opt/m999-preview3/remover.sh` as a regular user before switching. This preserves your profiles and macros. Review the KDE startup option after installing.

```bash
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
sudo make install
```

Open **M999 Ultra 3.0** from the application menu or run `m999` as a regular user. If access is denied, reconnect the receiver or USB cable.

The build runs under your account. The installer places the app under `/usr/local` and grants apps in the active local session access to USB interface 01 on matching receivers and wired mice on any port. Automatic saving and macro writes still require your approval.

To uninstall, disable automatic startup if enabled, quit the app from the tray and run the following in the same repository directory.

```bash
sudo make uninstall
```

This removes the system installation and its USB rule. **Unplug and reconnect the USB device** to clear the access granted to the current connection. Your profiles, macros, manual port bindings and any per-user installations remain intact.

### Portable release

The 3.0.0 archive runs without a compiler. It ships without the Makefile or automatic USB permission setup.

Download the [Linux package](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz) and its [SHA-256 checksum](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/M999-3.0-Linux-x64.tar.gz.sha256) to the same directory. The package includes the .NET runtime.

```bash
sha256sum -c M999-3.0-Linux-x64.tar.gz.sha256
```

After the check returns `OK`, extract the archive and start the application as a regular user.

```bash
tar -xzf M999-3.0-Linux-x64.tar.gz
cd M999-3.0-Linux-x64
./M999 --real
```

To install a personal copy with a desktop launcher, run `./instalar.sh` from the extracted directory as a regular user. For upgrades, see the [reinstallation instructions in Portuguese](../LEIA-ME.txt). Both methods use the same profiles in `~/.config/M999-Preview3` by default.

### First connection

1. Connect the receiver or data cable and move the mouse. Press **F8** to show Linux-specific controls.
2. Confirm the device and use **Read mouse** to inspect the current profile. Press **F7** to query the battery.
3. If access is denied with the portable release, review the [USB permission helper](../Linux/permitir-receptor.sh). From the extracted directory, run `./permitir-receptor.sh` for a receiver or `./permitir-receptor.sh --cabo` for a wired mouse. The helper grants processes running as your user access to the configuration interface until disconnection. Never run the app as root.
4. Select **Auto-save to mouse** to apply subsequent edits to the mouse. Press **F8** again to hide the controls. See the [KDE startup guide in Portuguese](../GUIA.md#reconhecer-o-mouse-ao-entrar-no-kde) for persistent access.

> [!IMPORTANT]
> Macro writes require separate approval and can overwrite inactive macros. The device exposes button assignments but cannot return the original events. Keep local copies of your sequences.

## Build and test

Use Git and the **.NET 10 SDK**. The automated suite runs without a physical mouse.

```bash
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
dotnet restore Tests/Tests.csproj
dotnet build Tests/Tests.csproj --no-restore
dotnet run --no-build --project Tests/Tests.csproj -- ./Capturas
```

To try the interface with temporary preferences and no hardware access, run the following in Bash.

```bash
env XDG_CONFIG_HOME="$(mktemp -d)" dotnet run --no-build --project M999.csproj -- --simulador
```

To use the device, exit any other instance in the tray and run `dotnet run --project M999.csproj -- --real`. Use `bash Linux/publicar.sh` to build a self-contained Linux package.

[Release validation](VALIDACAO-3.0.md) covers 1,090 automated checks and a physical receiver test. The [interactive comparison](https://github.com/Kauanribeiro015/M999/releases/download/v3.0.0/Comparacao-M999-3.0.html) used the manufacturer's app in Wine with recorded responses from the physical receiver.

## Support

[Open an issue](https://github.com/Kauanribeiro015/M999/issues/new) with your app version, distribution, desktop environment, connection type and steps to reproduce. Remove personal information from screenshots and diagnostics.

An independent project by [Kauanribeiro015](https://github.com/Kauanribeiro015), unaffiliated with Redragon. Trademarks and artwork belong to their respective owners. See the [technical references](../GUIA.md#referências-técnicas) and [third-party notices](../Licencas/).
