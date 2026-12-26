# Minecraft Mod Loader

A free Windows app that packs mods, resource packs, shaders and configs into one zip with an installer, so friends can set up your modpack in a few clicks.

[Download the latest version](https://github.com/arbuzykpro/Minecraft-Mod-Loader/releases) (Windows 10/11, 64-bit)

## Make a modpack

1. Pick **Legacy Launcher**, or your own launcher's installer.
2. Pick the version, for example `1.21.1 NeoForge`.
3. Tick what to include and choose the folders. This step is optional.
4. Press **Build installer** and share the zip it makes.

## Install a modpack

1. Right-click the zip and choose **Extract All**.
2. Open `MinecraftModPackInstaller.exe`. Keep `modpack.mlpack` next to it.

The installer does not install Forge, NeoForge or Fabric itself. Install that version in your launcher.

## Uninstall

- **The app:** delete `MinecraftModLoader.exe`.
- **A modpack:** delete the version folder shown at the end of the install, for example `%APPDATA%\.tlauncher\legacy\Minecraft\game\versions\NeoForge 1.21.1`. This also deletes any worlds saved in that folder. The path is also in `MinecraftModLoader_install.log` on your Desktop.

## Code signing policy

Releases are not signed yet. We plan to use SignPath Foundation. Once the project is accepted:

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [arbuzykpro](https://github.com/arbuzykpro)
- Approvers: [arbuzykpro](https://github.com/arbuzykpro)

### Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. If Legacy Launcher is missing, the installer opens its [download page](https://llaun.ch/en) in your browser. Launchers have their own privacy policies.

## Build from source

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet publish MinecraftModLoader.csproj -c Release -o publish
```

## License

The code is under the [MIT License](LICENSE). The background picture in `website/assets` is not covered by it.

Not an official Minecraft product. Not approved by or associated with Mojang or Microsoft.
