# WindowsTiled
Hyprland-style tiling for Windows 10/11.

## Get the exe
Upload this folder's contents (including `.github`) to a GitHub repo on `main`. Open Actions, then the finished build, and download `WindowsTiled`. Push a tag like `v1.0` to create a release.

## Controls
Win = Super. Q terminal, C close, E files, V float, R or Alt+Space apps, J split, F fullscreen, M exit, arrows focus (+Shift swap), 1-0 or numpad workspaces (+Shift send), S scratchpad (+Shift send), scroll workspaces, left/right drag move/resize.

Extras: I canvas, W wallpapers (+Shift next), comma settings, B browser, G game mode, Shift+Q force quit.

Canvas: drag to pan, wheel to zoom, drag a card to arrange, click to jump in, Space to fit, Esc to leave.

## Credits and license
Look and feature ideas ported from gentoolarp-shell (https://gitlab.com/gentoolarp-dev/gentoolarp-shell). Its canvas is by sarodscommits. WindowsTiled is released under GPL-2.0, see LICENSE.

## Shell screens
`shell/qml` holds AppLauncher, ThemeCarousel, Calendar, CalendarStore, EmojiPicker, Theme and Spring unmodified from gentoolarp-shell (GPL-2.0), with a small Windows layer in `shell/qml/Quickshell` and `shell/host.py`. The icon font is Nerd Fonts Symbols (see its LICENSE in `shell/qml/fonts`). Keep the `shell` folder next to the exe.
