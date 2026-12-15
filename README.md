# AutoType

Paste your text, click where it should go, and AutoType types it there. For input boxes that do not allow pasting.
Windows 10 / 11, nothing else to install.

<img src="docs/screenshot.png" alt="The AutoType window" width="360">

## Install

Download [AutoTyper-Setup.exe](AutoTyper-Setup.exe?raw=true) and run it.
The app is not code-signed, so Windows may warn you: choose **More info → Run anyway**.

## Use

1. Paste your text into the window.
2. Pin the window (top right).
3. Click in the target field, then press **输入** (Type).

- `F8` starts, `F9` stops. Switching to another window pauses; switching back resumes.
- Line breaks and indentation stay intact in code editors that auto-indent or auto-close brackets.
  Verified with CodeMirror, Ace, Monaco, plain text areas and rich text boxes.
- Tabs are typed as four spaces.
- `Ctrl` + wheel or a touchpad pinch zooms the text.
- Closing the window keeps the app in the system tray.

## Build

The C# compiler ships with Windows. The installer needs [Inno Setup 6](https://jrsoftware.org/isdl.php).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

| Path | Contents |
| --- | --- |
| `src/` | Window, typing engine, tray icon, Win32 calls |
| `installer/` | Inno Setup script |
| `assets/` | Icon |
