<p align="center">
  <img src="docs/lantern.png" width="104" alt="Lantern icon">
</p>
<h1 align="center">Lantern</h1>
<p align="center"><strong>Give one screen a film look. Leave the others alone.</strong></p>
<p align="center">Live SDR color grading, 3D LUTs and programmable shaders for Windows 11.</p>
<p align="center">
  <a href="https://github.com/Overlook-Studio/Lantern/releases/latest/download/Lantern-Windows-x64.zip"><strong>Download for Windows x64</strong></a>
  &nbsp; · &nbsp;
  <a href="https://github.com/Overlook-Studio/Lantern/releases/latest/download/Lantern-Trailer.mp4">20-second trailer with sound</a>
  &nbsp; · &nbsp;
  <a href="#make-your-own">Create a filter</a>
</p>

<p align="center">
  <a href="https://github.com/Overlook-Studio/Lantern/releases/latest/download/Lantern-Trailer.mp4">
    <img width="850" src="docs/demo.webp" alt="A scooter races along the coast, jumps over a Silver filter slider, and spins into a kaleidoscope.">
  </a>
</p>

## Start watching

1. Extract the **whole ZIP** into a folder and open **Lantern.exe**. The overlay starts off.
2. Pick your viewing monitor at the top. Select **First Year** and click **Turn on**.
3. Move a video onto that screen. Press **Ctrl + Alt + L** to compare the original with the filtered picture.

Start at **65% Strength** for footage that's already warm. Adjust **LUT mix** under Color to change just the grade. The Film tab controls the grain, glow and vignette separately.

## One frame, six looks

The same tram scene appears in every panel. Lantern's GPU renderer produced the five variations. Click a frame for a larger view.

| Original | First Year |
|:---:|:---:|
| [![Original tram scene at dusk](docs/original.jpg)](docs/original.jpg) | [![Warmer midtones and diffused streetlights](docs/first-year.jpg)](docs/first-year.jpg) |
| **Tokyo Night** | **Silver** |
| [![Deep blue sky and saturated neon](docs/tokyo-night.jpg)](docs/tokyo-night.jpg) | [![Monochrome with grain](docs/silver.jpg)](docs/silver.jpg) |
| **Risograph** | **Kaleidoscope** |
| [![Offset red and blue print dots](docs/risograph.jpg)](docs/risograph.jpg) | [![Twelve mirrored segments of the tram](docs/kaleidoscope.jpg)](docs/kaleidoscope.jpg) |

**Try the trailer effects.** Click **Reset**, then **Shaders → Load**. Pick **Heat map**, **Risograph**, **Prism bloom** or **Kaleidoscope**. The last two move over time. Mix them with a preset for a different result.

## Make your own

| Filter studio | Shader editor |
|:---:|:---:|
| [![Filter studio with a preview and grain controls](docs/filter-studio.png)](docs/filter-studio.png) | [![HLSL editor and compiled preview](docs/shader-editor.png)](docs/shader-editor.png) |

**With sliders** · Choose **New filter**. Start blank or copy your current look with its LUT and shader. Adjust the sample, hold **Compare**, name it and choose **Save & use**. Retrieve it from **My looks**. To adjust a live look directly, use the main sliders and **Save look**.

**With code** · Open **Shaders → New shader**. Start from a template or write an HLSL function. **Ctrl + Enter** compiles the preview. If compilation fails, the last working preview stays visible. **Save & use** puts the shader in **Shaders → Load**. Use **Save look** to keep a combination of sliders, LUT and shader.

```hlsl
float3 Effect(float3 c, float2 uv, float seconds)
{
    float vignette = smoothstep(0.22, 0.72, length(uv - 0.5));
    return c * (1.0 - 0.35 * vignette);
}
```

The editor passes graded RGB in `c`, normalized screen coordinates in `uv`, and elapsed time in `seconds`. Use `readScreen(uv)` for the original pixels. Explore the [seven examples](Dist/Shaders). Only run shaders from sources you trust.

**With a LUT** · Drop an SDR `.cube` on the main panel. Use display-referred RGB tables with 2–129 samples per axis and a 0–1 input domain. The included [First Year LUT](Dist/Looks/First%20Year.cube) contains the color grade. The app adds the moving grain and lens effects.

## What to expect

- Windows 11 x64, a Direct3D 11 GPU, .NET Framework 4.8 and an SDR desktop. Use extended displays for independent looks.
- Lantern captures the selected display locally and renders a click-through overlay. It affects the whole screen, including subtitles and controls. It leaves the original video and system color profiles unchanged.
- Capture and rendering add GPU work and latency. Exclusive fullscreen can bypass the overlay. Protected streams may appear black. Prefer windowed or borderless playback. Windows may show a capture border.
- Minimize while live to hide the panel in the tray. Double-click the tray icon to reopen it. Exit to remove the effect.
- Looks and custom shaders live under `%LOCALAPPDATA%\Lantern`. Saved looks reference imported files by path. Keep those files where you loaded them.
- The portable build is unsigned. The [release](https://github.com/Overlook-Studio/Lantern/releases/latest) includes a SHA-256 checksum.

## Build from source

Install Node.js, Visual Studio 2022 with C++ desktop tools, MSBuild with Roslyn, and the Windows 11 SDK including C++/WinRT. Run `build.cmd` from the repository root. It generates the LUT and icon, then builds the native renderer and WPF client under `Dist`. Run `build.cmd stage` to build separately under `build\Lantern`.

See [verification and architecture](docs/development.md) for testing details. The comparisons use a tram scene generated for Lantern. The trailer follows an original animated scooter ride, graded frame by frame with Lantern. The Video Editing Suite rendered the motion graphics and cut the film to *Promenade*, an original instrumental made in the Music Suite. The transitions and animated controls are part of the video edit.

<p align="center">Made by <a href="https://github.com/Overlook-Studio">Overlook Studio</a></p>
