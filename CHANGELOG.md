# Changelog

## 1.4.0

- **Windows: open folders in a tab of the File Explorer window that is already open** (Windows 11 22H2 or newer,
  detected automatically). On an older Windows with an Explorer tab add-on, turn on *Settings → Opening folders →
  my File Explorer has tabs*.

## 1.3.0

- **Starts about 12× faster and uses less memory.** OCnM is now compiled ahead of time to a native program
  (.NET NativeAOT) instead of a single file that carries the .NET runtime. Measured on Linux (Niri, Ryzen 5 5600):
  from launch to the donut on screen goes from about 990 ms to about 80 ms, `ocnm --toggle` (what your keyboard
  shortcut runs) from about 90 ms to about 8 ms, and memory while hidden from about 116 MB to about 49 MB.
- The download is smaller (Linux: 42 MB → 16 MB) but is now a few files: the program plus the Skia and HarfBuzz
  libraries it draws with. Keep them together. The installer puts them in `~/.local/lib/ocnm` and links
  `~/.local/bin/ocnm` to the program; on Windows, extract the whole zip into one folder as before.

## 1.2.1

- **Niri: the first donut after login opens on the workspace you're on.** Before, when OCnM was started hidden at
  login (`spawn-at-startup "ocnm" "--hide"`), the first `--toggle` could open the donut on the workspace that was
  active at login and switch the view there. The donut window is now created the first time it is shown.
- **New, smoother open/close animation.** Opening: the hub fades in, then the ring is wiped in clockwise from the top
  like a clock hand. Closing: the donut fades out inside two counter-rotating arcs that spin away. Frames now follow the display's refresh rate (before: a 60 Hz
  timer, which stuttered on high-refresh monitors), and the slow frames while the window appears no longer make the
  animation skip.

## 1.2.0

- **Folders open in a tab instead of a new window** when a file manager window is already open:
  - **Linux + Dolphin:** the folder opens as a new tab in the Dolphin window you used last (or switches to its tab
    if it's already open), and that window is brought to the front (on Niri through Niri's IPC).
  - **Windows 11:** folders are opened through the shell, so File Explorer's *"Open desktop folders and external
    folder links in new tab"* option applies. Windows 10 has no tabs and still opens a window.
  - Other file managers, macOS, or no open window: a new window opens as before.
  - Turn it off in *Settings → Window and startup → Opening folders*.

## 1.1.0

- **Custom slice colors.** A color picker with a hex box and Hue / Saturation / Brightness sliders, next to the
  existing palette. Available in Settings and as *Change color → Custom color…* in the donut's right-click menu.
- **Smoother reordering in Settings.** The dragged row lifts (shadow, accent outline) and the other rows slide into
  place; the up/down buttons animate the same way. *Reduce animations* turns this off.
- **No more gray flash** when moving the mouse over the slice rows in Settings.
- **Save keeps Settings open**, so you can save several changes in a row. The *Cancel* button is now *Close*.
- Settings is wider at its minimum size (900 px), so the Folder column and its Browse button no longer overlap.

## 1.0.0

First release as **OCnM: Open, Copy 'n' Move** (formerly Slotty).
