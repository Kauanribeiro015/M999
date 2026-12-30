# M999 Ultra for Linux

[Português](../README.md) · [User guide (PT-BR)](../GUIA.md) · [Portable release](https://github.com/Kauanribeiro015/M999/releases/latest)

A native Linux app for the **Redragon King Ultra M999**. Configure DPI, polling rate, buttons, macros and dock lighting over USB or the 2.4 GHz receiver. Switch profiles and check the battery from the KDE system tray.

<p align="center">
  <img src="../Previews/3.0-Macros.png" width="620" alt="The M999 Ultra 3.0 macro editor">
</p>

## Installation

Requires x86-64 Linux with systemd and udev, Git, Make and the .NET 10 SDK. Tested on CachyOS with KDE Plasma and Wayland. Bluetooth is currently unsupported.

The portable package does not install the automatic USB access rule. If you used `./instalar.sh`, see the [migration guide (PT-BR)](../GUIA.md#trocar-a-instalação-pessoal-pela-do-sistema) first.

```sh
git clone https://github.com/Kauanribeiro015/M999.git
cd M999
sudo make install
```

Open **M999 Ultra 3.0.2** from the application menu or run `m999` without sudo. The installer sets up [USB access](../GUIA.md#acesso-usb-automático) for the active local session. If access is denied, reconnect the cable or receiver.

To [save future edits to the mouse](../GUIA.md#gravação-automática-e-memória-do-mouse), press **F8**, select **Auto-save to mouse**, check the device and click **Confirm and enable**. The app reads the current settings first. To read the profile without enabling auto-save, select **Read mouse**.

## Uninstall

Quit the app from the system tray and run the following command in the repository directory.

```sh
sudo make uninstall
```

Reconnect the USB device to clear permissions for the current connection. Your profiles and macros stay on your computer.

[Build and test](../GUIA.md#compilar-e-testar) · [Hardware tests](VALIDACAO-3.0.md#versão-302) · [Report a bug](https://github.com/Kauanribeiro015/M999/issues/new)

## License

The original M999 source code is licensed under the [GNU GPL version 3](../LICENSE) (`GPL-3.0-only`). [Dependencies](../Licencas/) retain their own licenses.

This project is independent of Redragon. The code license does not cover third-party trademarks or artwork.
