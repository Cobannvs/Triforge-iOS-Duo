# Triforge iOS – Duo Edition

[![AI-Assisted Development · OpenAI Codex](https://img.shields.io/badge/AI--Assisted_Development-OpenAI_Codex-16765B)](#credits-and-license)

**Experimental · Source release · Based on Triforge 1.0.6**

This fork adapts Triforge's iOS launcher, game window and touch controls to iPhone Duo. The app can change size when the phone opens or closes, even if it never rotates. The launcher responds to the available width, and the game updates its picture and input coordinates together.

[Build from Windows with GitHub Actions](docs/dev/ios.md) · [iOS workflow](.github/workflows/ios.yml) · [Original Triforge guide](README.upstream.md)

You need your own copy of the game. This repository contains no ROM or extracted game data. This unofficial project is unaffiliated with Nintendo.

## Device testing

These are observations from one physical iPhone Duo running the original build 12. More testing is welcome.

| Display | Portrait | Landscape |
| --- | --- | --- |
| Inner | Working in testing | Working in testing |
| Cover | Bottom layout issue | Working in testing |

**Known issue** — On the cover display in portrait, the bottom of the layout can appear incorrect. Rotate to landscape or open the phone.

For an existing profile, open **Video** and select **Auto** for both **Screen orientation** and **Aspect ratio**. Turn on **Fill screen** for proportional scaling. Profiles with a fixed aspect ratio may still show margins.

## What changed

- The launcher and game windows share one UIKit scene. The page measures the usable area around the camera and home indicator.
- Navigation can switch between bottom tabs and a side rail. The profile header and lists each change layout when they have enough room.
- The game follows the live drawable size after a fold, resize or rotation. Touch targets stay within the safe area.
- The build uses Xcode 27.2 and runs a WebKit resize test before checking the unsigned arm64 app.

The [build guide](docs/dev/ios.md) covers automated builds, local compilation, signing considerations and a manual test plan. This release provides source code. Keep Apple credentials, signing files, ROMs, saves and extracted assets off GitHub.

## Credits and license

OpenAI Codex wrote the Duo-specific layout changes, updated the build workflow, and drafted the resize tests, documentation, and release notes. The fork maintainer tested the initial build on a physical iPhone Duo and reported the cover display issue.

- [Lejiww/Triforge](https://github.com/Lejiww/Triforge) created the C# port, launcher and modding tools.
- [nerdfirestudio/Triforge](https://github.com/nerdfirestudio/Triforge/tree/87ba3f8cbc644f9af70ab142e9dbc06e279c41ff) provided the iOS port on the `iphone-build` branch.
- [snesrev/zelda3](https://github.com/snesrev/zelda3) is the project on which Triforge is based.

The Duo changes use the same [MIT license](LICENSE) as Triforge. See [third-party notices](THIRD-PARTY-NOTICES.txt) and the [contribution guidelines](CONTRIBUTING.md). Game content remains the property of its respective owners.
