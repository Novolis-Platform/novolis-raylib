<!-- novolis-pkg-brand:start -->
[![Novolis](https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-icon.png)](https://novolis-platform.github.io/.github/novolis-raylib/)

[Novolis](https://github.com/Novolis-Platform) · [Docs](https://novolis-platform.github.io/.github/novolis-raylib/) · [Source](https://github.com/Novolis-Platform/novolis-raylib)
<!-- novolis-pkg-brand:end -->

# Novolis.Raylib.Scene

CAD-agnostic GPU scene renderer for general Raylib work: indexed meshes, metallic-roughness finishes, area lamps, offscreen stills, and FFmpeg video. Not included in the meta package.

Raylib owns the hidden window and context. This package issues OpenGL in that context. It does not reference CAD, Simulation, Silk.NET, or Avalonia.

## Install

```bash
dotnet add package Novolis.Raylib.Scene
```

## Quick start

```csharp
using System.Numerics;
using Novolis.Raylib.Scene;

var scene = new SceneDocument
{
    Parts =
    [
        ScenePrimitives.Ground(8),
        ScenePrimitives.Box(new Vector3(1.2f, 0.8f, 2.4f), new Vector3(0.75f, 0.22f, 0.16f)),
    ],
    Lights = [new SceneLight(new Vector3(3, 4, 2), Vector3.Zero, 80)],
};

SceneStills.Render(
    "out/scene",
    scene,
    [new SceneCamera("hero", new Vector3(4, 2.4f, 5), new Vector3(0, 0.4f, 0))],
    1280,
    720,
    scale: 2);

SceneVideo.Record(scene, "textures", "orbit.mp4", 1280, 720,
    SceneMoves.Orbit(Vector3.Zero, radius: 6, height: 2.2f, seconds: 8));

SceneVideo.Record(scene, "textures", "captain.mp4", 1280, 720,
    VirtualEyes.Stand(new Vector3(0, 1.2f, -1.4f))
        .LookAt(new Vector3(0, 1.1f, 2.2f))
        .LookAt(new Vector3(-1.4f, 1.3f, 0.4f))
        .LookAt(new Vector3(1.5f, 1.2f, 0.2f)));
```

Use one `GpuSceneRenderer` on a dedicated thread in a standalone process. Rebuild after geometry or lighting changes. `scale` is `1` or `2`. Images through 1920 px wide can use `2`, then the capture downsamples to the requested size.

## Scene inputs

| Type | Role |
| --- | --- |
| `ScenePart` | Indexed triangles, albedo in 0..1, `SceneMaterial` |
| `SceneMaterial` | Metalness, roughness, coat, sheen, grain, relief, transmission, IOR, alpha, anisotropy, emission, optional texture and UVs |
| `SceneLight` | Area lamp eye, target, watts, tint |
| `AmbientVolume` | Up to 16 interior bounce boxes |
| `SceneCamera` | Named view; `LensMm` uses the 18 mm film-back convention, or `FromFovY` |

Look atlases should set `UvSpace.Image` and `Mipmaps = false`. Screen textures keep `UvSpace.Bottom`.

`SurfaceKind.Decal` composites texture alpha over the base colour. `SurfaceKind.AntiGlareDisplay` keeps emitted graphics readable.

## Capture

`GpuSceneRenderer.Draw` writes bottom-up RGBA. `SceneStills.Render` writes named PNGs. `SceneVideo.Encode` converts each frame to packed top-down NV12 on the GPU. When NVIDIA NVENC is available, it copies that texture through CUDA into NVENC and muxes the H.264 packets with FFmpeg. Otherwise it overlaps pixel-buffer readback and FFmpeg writes with the next draw. Hardware encoders (`h264_nvenc`, `h264_qsv`, `h264_amf`, `h264_mf`) are probed once and cached; `libx264` is the fallback. `SceneVideo.Record` takes an `ISceneMove`. Capture uses a private framebuffer, so output size does not depend on the desktop. Video width and height must be even.

## Camera moves

| Call | Result |
| --- | --- |
| `SceneMoves.Orbit(target, radius, height)` | Circle around a point; `height` is camera world Y |
| `SceneMoves.Flyby(from, to, lookAt)` | Straight flight looking at a point |
| `SceneMoves.Walk(path)` | Eye-height walk with gait, looking along the path |
| `SceneMoves.Hold(camera, seconds)` | Static shot |
| `VirtualEyes.Stand(eye).LookAt(...)` | Seated or standing head swivel, such as a captain scanning the bridge |
| `VirtualEyes.Walk(path).LookAt(...)` | Walk and turn the head toward panels or people |

Walk path points are feet positions. Eyes sit 1.65 m above them, with a small step bob and sway. `LookAt` turns the head over 0.7 s and holds 1.2 s unless you pass other times.

Windows and Linux x64. One renderer per process.

## Related

| Package | When to use |
| --- | --- |
| `Novolis.Raylib` | Window, immediate-mode `World` draw, hosting |
| `Novolis.Raylib.Loaders` | OBJ to `TriangleMesh` before building `ScenePart` |
| `Novolis.Raylib.Capture` | Stream the live window framebuffer |
