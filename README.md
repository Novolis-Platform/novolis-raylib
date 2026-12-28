<!-- novolis-marketing:start -->
<p align="center">
  <a href="https://github.com/Novolis-Platform">
    <img src="https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-brand-transparent.svg" width="360" alt="Novolis"/>
  </a>
</p>

<p align="center">
  <img src="https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/banners/novolis-raylib.svg" width="100%" alt="novolis-raylib"/>
</p>

<p align="center">
  <strong>Raylib 6.2 for modern .NET</strong><br/>
  Multi-package Raylib 6.2 + raygui 5.0 bindings, game API, hosting, and testing.
</p>

<p align="center">
  <a href="https://novolis-platform.github.io/.github/novolis-raylib/"><img src="https://img.shields.io/badge/docs-portfolio-0a7ea3" alt="docs"/></a>
  <a href="https://github.com/Novolis-Platform/novolis-raylib/actions"><img src="https://img.shields.io/github/actions/workflow/status/Novolis-Platform/novolis-raylib/merge.yml?branch=main&label=merge&logo=github" alt="merge"/></a>
  <a href="https://github.com/orgs/Novolis-Platform/packages?repo_name=novolis-raylib"><img src="https://img.shields.io/badge/packages-GitHub%20Packages-0a7ea3?logo=nuget" alt="packages"/></a>
  <a href="https://github.com/Novolis-Platform"><img src="https://img.shields.io/badge/org-Novolis--Platform-111827" alt="org"/></a>
</p>

<p align="center">
  <a href="https://novolis-platform.github.io/.github/novolis-raylib/">Docs</a>
  ·
  <a href="https://nuget.pkg.github.com/Novolis-Platform/index.json"><code>https://nuget.pkg.github.com/Novolis-Platform/index.json</code></a>
  ·
  <a href="https://github.com/Novolis-Platform/.github/blob/main/profile/README.md">Org landing</a>
  ·
  <a href="https://github.com/Novolis-Platform/novolis-governance">Governance</a>
</p>

---
<!-- novolis-marketing:end -->
<!-- novolis-package-index:start -->
> **GitHub Packages shows this repository README on every package page** (upstream limitation).
> Open the **package README** for install and quick start — embedded in each .nupkg and linked below.

## Published packages

| Package | Install | Package README |
|---------|---------|----------------|
| `Novolis.Raylib` | `dotnet add package Novolis.Raylib` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib/README.md) |
| `Novolis.Raylib.Abstractions` | `dotnet add package Novolis.Raylib.Abstractions` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Abstractions/README.md) |
| `Novolis.Raylib.Bindings` | `dotnet add package Novolis.Raylib.Bindings` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Bindings/README.md) |
| `Novolis.Raylib.Capture` | `dotnet add package Novolis.Raylib.Capture` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Capture/README.md) |
| `Novolis.Raylib.Game` | `dotnet add package Novolis.Raylib.Game` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Game/README.md) |
| `Novolis.Raylib.Hosting` | `dotnet add package Novolis.Raylib.Hosting` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Hosting/README.md) |
| `Novolis.Raylib.Input` | `dotnet add package Novolis.Raylib.Input` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Input/README.md) |
| `Novolis.Raylib.Loaders` | `dotnet add package Novolis.Raylib.Loaders` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Loaders/README.md) |
| `Novolis.Raylib.Manifests` | `dotnet add package Novolis.Raylib.Manifests` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/codegen/Novolis.Raylib.Manifests/README.md) |
| `Novolis.Raylib.Native` | `dotnet add package Novolis.Raylib.Native` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Native/README.md) |
| `Novolis.Raylib.Raygui` | `dotnet add package Novolis.Raylib.Raygui` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Raygui/README.md) |
| `Novolis.Raylib.Raygui.Native` | `dotnet add package Novolis.Raylib.Raygui.Native` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Raygui.Native/README.md) |
| `Novolis.Raylib.Runtime` | `dotnet add package Novolis.Raylib.Runtime` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Runtime/README.md) |
| `Novolis.Raylib.Scene` | `dotnet add package Novolis.Raylib.Scene` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Scene/README.md) |
| `Novolis.Raylib.Testing` | `dotnet add package Novolis.Raylib.Testing` | [README](https://github.com/Novolis-Platform/novolis-raylib/blob/main/src/Novolis.Raylib.Testing/README.md) |

For NuGet.org and Visual Studio, the **embedded** README.md inside each package is authoritative.

<!-- novolis-package-index:end -->
# Novolis.Raylib

Multi-package .NET bindings for [raylib](https://www.raylib.com/) 6.2 + raygui 5.0.

## Install

```bash
dotnet add package Novolis.Raylib
```

Test projects:

```bash
dotnet add package Novolis.Raylib.Testing
```

## Packages

All publishable packages live under `src/`. Install **`Novolis.Raylib`** for games and apps; it pulls the rest transitively. Do **not** reference `Novolis.Raylib.Native` or `Novolis.Raylib.Abstractions` directly unless you have a special reason.

```mermaid
flowchart TB
  meta["Novolis.Raylib<br/><i>meta — install this</i>"]
  game[Novolis.Raylib.Game]
  hosting[Novolis.Raylib.Hosting]
  runtime[Novolis.Raylib.Runtime]
  bindings[Novolis.Raylib.Bindings]
  abstractions[Novolis.Raylib.Abstractions]
  native["Novolis.Raylib.Native<br/><i>DLLs only, no C#</i>"]
  testing["Novolis.Raylib.Testing<br/><i>test projects</i>"]
  capture["Novolis.Raylib.Capture<br/><i>optional</i>"]
  scene["Novolis.Raylib.Scene<br/><i>optional GPU scenes</i>"]

  meta --> game
  meta --> hosting
  meta --> runtime
  meta --> abstractions
  meta --> native
  game --> runtime
  hosting --> runtime
  runtime --> bindings
  runtime --> abstractions
  bindings --> native
  abstractions --> native
  testing --> meta
  capture --> runtime
  scene --> runtime
```

| Package | Role | Depends on |
|---------|------|------------|
| **Novolis.Raylib** | Meta package — one install for the full stack | Game, Hosting, Runtime, Abstractions, Native |
| **Novolis.Raylib.Game** | `RayGame.Run` jam API | Runtime |
| **Novolis.Raylib.Hosting** | `IHost` + phased systems (`IRenderSystem`, …) | Runtime |
| **Novolis.Raylib.Runtime** | Generated façades (`Graphics`, `World`, `Hud`, `Gui`, …), window shell, logging, debug | Bindings, Abstractions, Native (assets) |
| **Novolis.Raylib.Bindings** | Generated P/Invoke + shared types (`Camera`, `Texture`, …) | Native (assets) |
| **Novolis.Raylib.Abstractions** | Frame/shell contracts (transitive) | Native (assets) |
| **Novolis.Raylib.Native** | `raylib`, ImGui, and trace binaries per RID (no managed code) | — |
| **Novolis.Raylib.Capture** | Per-frame framebuffer streaming (`FrameCaptureSession`) | Runtime |
| **Novolis.Raylib.Scene** | CAD-agnostic GPU meshes, lights, camera moves, stills and video | Runtime |
| **Novolis.Raylib.Testing** | Offscreen harness, golden QA, deterministic clock (tests only) | Novolis.Raylib, Capture |

**Optional capture** (not in the meta package):

```bash
dotnet add package Novolis.Raylib.Capture
```

**Optional GPU scenes** (not in the meta package):

```bash
dotnet add package Novolis.Raylib.Scene
```

**Native assets:** `Novolis.Raylib.Native` and `Novolis.Raylib.Raygui.Native` pack checked-in runtime assets. The maintainer pipeline refreshes those assets from the verified sources under `codegen/pipeline/raylib6/`; CI does not depend on ignored pipeline artifacts. That is separate from **`Novolis.Raylib.Bindings`**, which holds the C# interop.

**Not published:** Roslyn codegen under `codegen/` (see [docs/codegen.md](docs/codegen.md)).

## Getting started

See [docs/getting-started.md](docs/getting-started.md) for choosing Game vs Hosting vs Runtime, frame order, and samples.

## Quick start (Game)

```csharp
using Novolis.Raylib.Colors;
using Novolis.Raylib.Game;

RayGame.Run("Demo", 800, 600, ctx =>
{
    ctx.Clear(RaylibColors.RayWhite);
    ctx.Text("Hello", 12, 12, 20, RaylibColors.DarkGray);
});
```

## Maintainer pipeline

```bash
dotnet run --project codegen/Novolis.Raylib.Pipeline -- run maintainer
dotnet run --project codegen/Novolis.Raylib.Pipeline -- run agent-verify
dotnet build Novolis.Raylib.slnx
```

See [docs/codegen.md](docs/codegen.md), [docs/testing.md](docs/testing.md), and [agentic-tools/README.md](agentic-tools/README.md) (AI agent workflows).

