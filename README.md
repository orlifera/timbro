<div align="center">

<img src="docs/images/icon.png" width="112" alt="">

# Timbro

[![Tests](https://raw.githubusercontent.com/orlifera/timbro/badges/tests.svg)](https://github.com/orlifera/timbro/actions/workflows/tests.yml) [![Core coverage](https://raw.githubusercontent.com/orlifera/timbro/badges/coverage.svg)](#tests) [![Version](https://raw.githubusercontent.com/orlifera/timbro/badges/version.svg)](https://github.com/orlifera/timbro/releases/latest)

**Folder and app icons in the colours of your wallpaper.**

Native Swift, for macOS 26 and later on Apple silicon. There is a [version for Windows 11](docs/windows.md) too, in beta.

<img src="docs/images/app-great-wave.webp" width="720" alt="The window with folders and apps in the colours of The Great Wave">

</div>

*Timbro* is Italian for *stamp*. Drop folders and apps on the window, look at their new icons, and click *Stamp* when you like them. *Restore* brings the old ones back.

- **Folders** get one of 24 symbols. Familiar names such as Downloads and Music get theirs by themselves.
- **Apps** keep their own drawing, in new colours.
- **Your own icons are safe.** If a folder already had a custom icon, Timbro saves it first.
- **It keeps up.** Switch on *Keep up with the colours* to stamp again when the wallpaper changes.
- **One theme.** If you use [Tavolozza](https://github.com/orlifera/tavolozza), Timbro takes its colours from there.

<img src="docs/images/app-red-fuji.webp" width="720" alt="The same folders in the colours of Red Fuji">

## Good to know

- Apps that come with macOS can't be changed. For other apps, macOS may ask you to allow Timbro under Privacy & Security > App Management.
- An update of an app brings its own icon back. Stamp it again.
- Restore your icons before you delete Timbro. Afterwards you can still do it by hand: select the icon in Finder's Get Info window and press Delete.

## Install

    brew install xcodegen
    ./scripts/install.sh         # build, sign with your own certificate if you have one, install

For Windows, see [Timbro for Windows](docs/windows.md).

## Privacy

No network, no account. The list and the saved icons are in `~/Library/Application Support/Timbro`.

## Work on it

    ./scripts/test.sh
    xcodegen && open Timbro.xcodeproj

Set `TIMBRO_DATA=/some/folder` to run with other settings than your own. That copy can only change icons inside that folder.

`Sources/Core` draws, stamps and restores, and is covered by `Tests`. `Ink`, `Extractor` and `Theme` are copies of Tavolozza's. The reasons behind it all are in [docs/design.md](docs/design.md).

Push a tag like `v1.0.0` and GitHub builds a release. `scripts/deploy-site.sh` then publishes `site/` with it. A build from `install.sh` contains the name on your certificate, so don't share it.

## Tests

GitHub runs the tests on every push. Core coverage is the share of lines in `Sources/Core`, the app's logic, that they run. Windows and calls to macOS are left out of that number. The run fails if it drops below 100%.

GitHub also draws the main screens with invented data and compares them, pixel by pixel, with the pictures in `Tests/Screens`. After a change you want, let GitHub draw the new ones, take them with `swift -O scripts/screens.swift accept`, look at them and commit them.

## License

[MIT](LICENSE).
