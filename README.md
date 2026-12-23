# Guide

A text-only, always-on-top Windows command bar. This UI prototype simulates a nine-second task. It does not capture your screen, contact a model or control other apps.

![Guide idle](idle.png) ![Guide during a simulated task](task.png)

## Try it

On 64-bit Windows with .NET Framework 4.8, run `build.cmd` and open `Guide.exe`. No additional packages are needed. Close Guide before rebuilding.

- Hold and drag the two diagonal lines at the top left to move the bar. Use **Ctrl + Alt + G** to restore it when the shortcut is available, or use the taskbar.
- Right-click and choose **Try a demo** for samples, or type a request and press **Enter**.
- Submit another request to redirect the running demo. Use pause to hold it or the square to stop it.
- With Guide focused, press **Esc** twice within 850 ms to stop. A single Esc when idle minimizes Guide.
- Right-click the pill to minimize or quit. The progress row hides two seconds after completion.

## Development

`Guide.xaml` defines the layout. `Guide.cs` handles the window, focus and shortcut. `Demo.cs` supplies simulated state changes independently of any future inference backend.

Run `Guide.exe --test` to check the task lifecycle and render idle.png and task.png. A failed check returns exit code 1 and writes test.log.
