# Timbro: design

**Goal:** folders and apps with icons in the colours of the desktop, and an easy way back.

**Constraints:** macOS 26 or later, Swift only, no network, no change before the person has seen the result.

**Approaches considered:** ready-made icon packs (never match the wallpaper), replacing files inside apps (breaks their signature), custom icons through `NSWorkspace` as Finder's Get Info does (chosen).

**Decisions**
- The theme comes from [Tavolozza's palette file](https://github.com/orlifera/tavolozza/blob/main/docs/palette-file.md) if it is there, and from the wallpaper otherwise, with the same code.
- Folders are drawn from scratch. Apps keep their drawing: its light and dark parts are mapped to the theme.
- A custom icon that was there before is saved before the first stamp. Timbro's own icon never counts as one.
- A custom icon adds a hidden file to an app. Its signature stays valid for opening it, but `codesign --verify --strict` complains until the icon is restored.
- With `TIMBRO_DATA` set, the app refuses to touch anything outside that folder.
