# scene-nvenc

Windows/Linux helper that encodes a packed NV12 OpenGL texture with NVENC P2 low-latency H.264. CUDA copies the packed texture in one transfer.

The Scene package copies `novolis_scene_nvenc` next to the managed assembly. CUDA and NVENC driver libraries are loaded at runtime. If they are missing, `SceneVideo` keeps the FFmpeg NV12 path.

Rebuild on Windows:

```powershell
cmake -S D:\novolis\novolis-raylib\codegen\native\scene-nvenc -B D:\novolis\novolis-raylib\codegen\native\scene-nvenc\build
cmake --build D:\novolis\novolis-raylib\codegen\native\scene-nvenc\build --config Release
Copy-Item D:\novolis\novolis-raylib\codegen\native\scene-nvenc\out\novolis_scene_nvenc.dll D:\novolis\novolis-raylib\src\Novolis.Raylib.Scene\runtimes\win-x64\native\novolis_scene_nvenc.dll
```

`nvEncodeAPI.h` is the MIT NVIDIA Video Codec SDK header from FFmpeg nv-codec-headers.
