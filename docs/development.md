# Development

The client is WPF on .NET Framework 4.8. The native renderer uses C++/WinRT, D3D11 and DirectComposition. Windows Graphics Capture supplies BGRA textures. The output window excludes itself from capture and passes clicks through. The UI timer polls for frames while grain and time-based shaders continue to move over a paused picture. Preview mode renders an embedded sample in an independent offscreen target.

The shader applies spatial sampling, trilinear LUT lookup, tone controls, an optional HLSL function, film texture, and the final mix against the original frame. The HLSL input is program code. Test only trusted shaders. Expensive operations can stall the GPU.

## Local checks

Build with `build.cmd stage` from the project root, then run the following in PowerShell.

```powershell
Start-Process .\build\Lantern\Lantern.exe -ArgumentList '--verify panel' -Wait
Get-Content panel
```

The check renders the main tabs and both editors, tests filter slider persistence, checks rejection of invalid code and saves a combined look in a temporary test directory. Inspect the PNGs and any error logs. Use a fresh output prefix for each test run.

For a visible GPU test, first close all running Lantern sessions. This test briefly overlays a gray square and filter on each live monitor, compares the output pixel with the expected patch, and restores the display. Run it only on an available desktop.

```powershell
Start-Process .\build\Lantern\Lantern.exe -ArgumentList '--test gpu.txt' -Wait
Get-Content gpu.txt
```

Test on ordinary SDR displays. The center patch assumes a neutral desktop color pipeline. The check does not cover protected content or exclusive fullscreen. The application itself does not require an online service.
