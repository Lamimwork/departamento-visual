# Screensaver (Windows)

The panorama as a screensaver: the scene moves on its own from system to system, stops at a planet, shows its task list on a card, sometimes dives into a task that is waiting on someone, and moves on. Now and then it shows what one person has, everything that is waiting on someone, or the coming dates. Any key, click or mouse movement ends it.

It is the same tour the page does with the **P** key.

## What you need

- Windows 10 or 11.
- Microsoft's WebView2 Runtime (the Edge engine). It comes with Windows 11 and almost every Windows 10.

There is nothing to install to compile it: the script uses the C# compiler that comes with Windows and downloads the official `Microsoft.Web.WebView2` package from NuGet, at a fixed version. Before using the three DLLs in the package, it checks that the digital signature is valid and Microsoft's.

The repository does not ship the screensaver ready-made, only the source code. An unsigned `.scr` downloaded from the internet makes Windows suspicious, and rightly so. Compiled on your machine, from code you can read, that does not happen.

## Build

In PowerShell, inside this folder:

```powershell
# with the example data
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1

# with your data (see ../adapt/guide.txt to make the file)
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Data C:\path\my-data.json
```

The result goes to `%LOCALAPPDATA%\PanoramaScreensaver`: `Panorama.scr`, three DLLs and a `config.txt`.

| Option | What it is for |
| --- | --- |
| `-Data <file.json>` | Your data instead of the example. |
| `-Page <file.html>` | Another page instead of `panorama/index.html`. |
| `-Screens all` | Shows the panorama on every monitor. The default is `primary`: only the main one, with the others blank. |
| `-Output <folder>` | Another destination folder. |
| `-Install` | When done, opens the Windows screen saver settings with Panorama selected. |

## Turn it on

Right-click `Panorama.scr` and choose **Install**, or run the script with `-Install`. Either way Windows opens the screen saver settings: set the wait time and confirm.

To just see how it looks, double-click `Panorama.scr`.

## The data

`config.txt` keeps the path of the page (`page=`), the path of the data file (`data=`) and the monitors (`screens=`). It keeps paths, not copies. The screensaver reads both files every time it starts:

- you updated `my-data.json`: the screensaver already shows the new one;
- you moved the repository or the file: run `build.ps1` again.

If the data file has a problem, the screensaver shows the example and says so in the corner of the screen. To find out what the problem is, drag the file onto the panorama page or run `node adapt/check.mjs my-data.json`.

**Careful:** a screensaver shows up on a computer with nobody in front of it. What is in your file (tasks, names, what is stuck) is visible to anyone walking by.

## Remove

Choose another screensaver in the Windows settings and delete the folder `%LOCALAPPDATA%\PanoramaScreensaver`.

## For those who change the code

- `Screensaver.cs` is the program: one borderless window per monitor and a WebView2 with the page. It tells the page it is a screensaver (`window.PANORAMA_PROTETOR = true`) and hands it the data file in `window.PANORAMA_DADOS_B64`. The page can only open its own address; any other navigation is cancelled.
- The compiler that comes with Windows only accepts C# 5.
- `build.ps1` runs on Windows PowerShell 5.1 and has to be saved as UTF-8 with BOM.
- There are two test modes, without full screen: `/window [seconds]` opens in an ordinary window, and `/shot <file.png> [seconds]` takes a picture of the page and exits. A `.scr` called by name in a terminal is opened by Windows full screen and loses its arguments. To pass arguments, start the process directly:

```powershell
$p = New-Object Diagnostics.ProcessStartInfo
$p.FileName = "$env:LOCALAPPDATA\PanoramaScreensaver\Panorama.scr"
$p.Arguments = '/window 20'
$p.UseShellExecute = $false
[Diagnostics.Process]::Start($p)
```

Tested on Windows 11, with one monitor, in the test modes. Full screen on more than one monitor has not been checked yet.
