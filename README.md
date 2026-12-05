# 🧟 HOTD-Remake-AMD-TDR-Fix

[![Build](https://github.com/IPOleksenko/HOTD-Remake-AMD-TDR-Fix/actions/workflows/build.yml/badge.svg)](https://github.com/IPOleksenko/HOTD-Remake-AMD-TDR-Fix/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](./LICENSE)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.23.2-orange.svg)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.2)

A lightweight BepInEx 5 plugin for **THE HOUSE OF THE DEAD: Remake** (Steam AppID `1694600`, Unity `2020.3.6f1` HDRP) that fixes startup freezes, GPU driver timeouts (TDR), and Direct3D 11 `0x887A0005` Unity crashes on Windows.

---

## 🚨 Problems Fixed

This plugin resolves the following startup and rendering failures:

- **Freeze or Crash on Startup**: Game hangs on loading screens or crashes before/while opening the Main Menu (`UnityCrashHandler64.exe`).
- **AMD Driver Timeout Dialog**: *"AMD software detected that a driver timeout has occurred on your system"*.
- **Windows GPU Watchdog Reset (`TDR`)**: Exceeding the Windows WDDM GPU Timeout Detection and Recovery limit (`LiveKernelEvent 141` / `WATCHDOG` hardware errors).
- **Direct3D 11 Device Removal (`0x887A0005`)**: Prevents `DXGI_ERROR_DEVICE_REMOVED` resets and cascading `Player.log` errors:
  - `D3D11: Failed to create RenderTexture (..., error 0x887a0005)`
  - `WindowsVideoMedia error 0x887a0005 ... Context: Failed opening shared handle with ID3D11Device`

---

## 🔍 Root Cause

On affected Windows systems — particularly on AMD Radeon GPUs (integrated or discrete, across Windows and driver versions) — compiling an entire HDRP shader collection in one synchronous call can exceed Windows WDDM's 2-second GPU Timeout Detection and Recovery (TDR) threshold:

1. During the transition from loading into `Level_MainMenu`, the game's level loader coroutine (`MP_LevelLoader+<loadLevels>d__82.MoveNext`) calls Unity's synchronous `ShaderVariantCollection.WarmUp()` on `shaderVariants_MainMenu` (`110` HDRP shader variants).
2. Warming up all 110 HDRP shader variants in a single synchronous batch stalls the GPU driver long enough to trigger a Windows `LiveKernelEvent 141` reset and the AMD Bug Report Tool.
3. Once Windows resets the Direct3D 11 device (`0x887A0005`), Unity loses access to render targets and media playback handles, causing a freeze or fatal crash.

Common workarounds such as lowering HDRP graphics settings, switching to windowed mode, `-gfx-jobs=0`, `-force-d3d12` / `-force-vulkan` (not built into the player), or DXVK wrappers do not stop the synchronous `WarmUp()` call from stalling.

---

## 🛠️ How the Fix Works

Instead of modifying any original game files (`Assembly-CSharp.dll`, `boot.config`, or assets), `HotdShaderWarmupFix.dll` uses **BepInEx 5 + Harmony** to intercept synchronous shader pre-warming calls in memory:

| Patched Method | Action | Reason |
| --- | --- | --- |
| `UnityEngine.ShaderVariantCollection.WarmUp()` | Skipped (`return false`) | Prevents single-batch HDRP warmup (`shaderVariants_MainMenu`, 110 shaders) from exceeding the 2s Windows GPU TDR limit. |
| `UnityEngine.Shader.WarmupAllShaders()` | Skipped (`return false`) | Safety guard preventing synchronous full-shader warmup calls on any scene transition. |

With upfront warmup skipped, Unity compiles only the shader variants actually needed per frame on demand, and the GPU driver caches them automatically (for example in `%LOCALAPPDATA%\AMD\DxCache` on AMD drivers).

### ⚖️ Trade-offs & Notes
- Original game binaries and Steam depot files remain completely untouched; Steam **"Verify integrity of game files"** will not overwrite or flag the mod.
- Because shader warmup is deferred to first draw, you may notice brief micro-stutters the first time a new scene or effect renders until your GPU shader cache is populated.

---

## 📦 Requirements

- **THE HOUSE OF THE DEAD: Remake** (Steam PC / Mono x64 build, Unity `2020.3.6f1`)
- **[BepInEx 5.4.23.2 (win_x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.2)**
- Windows (64-bit) with Direct3D 11
- *(Building from source only)* Windows C# compiler (`csc.exe` from `.NET Framework 4+` or Visual Studio Build Tools — auto-detected by `build.ps1`)

---

## 🚀 Installation (Players)

1. Download **BepInEx `5.4.23.2` (`BepInEx_win_x64_5.4.23.2.zip`)** from the official GitHub releases page:
   https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.2/BepInEx_win_x64_5.4.23.2.zip
2. Extract BepInEx directly into your game root folder (`<SteamLibrary>\steamapps\common\THE HOUSE OF THE DEAD Remake\`), alongside `The House of the Dead Remake.exe`.
3. Download the latest `HOTD-Remake-AMD-TDR-Fix-windows-x64-*.zip` from **[Releases](https://github.com/IPOleksenko/HOTD-Remake-AMD-TDR-Fix/releases)** and extract `BepInEx\plugins\HotdShaderWarmupFix.dll` into the game folder *(or build it from source with `.\build.ps1 -Install`)*.
4. *(Optional)* To keep the console window hidden, verify `[Logging.Console]` has `Enabled = false` in `BepInEx\config\BepInEx.cfg` (default).
5. Launch the game normally through Steam. You can confirm the plugin is active in `BepInEx\LogOutput.log`:
   ```text
   [Info   :HOTD Remake AMD TDR Fix] Loaded HOTD Remake AMD TDR Fix (skipping synchronous shader warmup).
   [Info   :HOTD Remake AMD TDR Fix] Skipped synchronous ShaderVariantCollection.WarmUp(shaderVariants_MainMenu, shaders=110).
   ```

### 🧹 Uninstallation
Delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, and the `BepInEx\` folder from the game directory.

---

## ⚙️ Compilation Commands

### 🔨 Build Commands

#### Build DLL Only (`./build.ps1`)
Auto-detects `csc.exe` and the Steam installation directory (via Windows Registry + `libraryfolders.vdf` + `appmanifest_1694600.acf`), then compiles `src/HotdShaderWarmupFix.cs` into `build\HotdShaderWarmupFix.dll`:
```powershell
.\build.ps1
```

#### Build and Install into Steam Game Folder (`./build.ps1 -Install`)
Compiles `build\HotdShaderWarmupFix.dll` and copies it straight to `<GameDir>\BepInEx\plugins\`:
```powershell
.\build.ps1 -Install
```

#### Build without Local Game Files (`./build.ps1 -FetchDeps`)
Downloads `UnityEngine.Modules` (`2020.3.6`) and `BepInEx` (`5.4.23.2`) into `.ci-deps/` and compiles without requiring Steam or local game files (also used by GitHub Actions CI):
```powershell
.\build.ps1 -FetchDeps
```

#### Custom Game or Compiler Path
Pass `-GameDir`, `-ManagedDir`, `-BepInExCoreDir`, or `-CscPath` to override auto-detection:
```powershell
.\build.ps1 -GameDir "<PathToGame>" -CscPath "<PathToCscExe>" -Install
```

---

## 🤖 GitHub Actions CI

The workflow in [.github/workflows/build.yml](.github/workflows/build.yml) automatically builds `HotdShaderWarmupFix.dll` on `windows-latest` using `.\build.ps1 -FetchDeps` for every push/PR to `main`, uploads a packaged ZIP artifact, and publishes the latest release on pushes to `main`.

---

## 📂 Project Structure

```text
HOTD-Remake-AMD-TDR-Fix/
├── .github/
│   └── workflows/
│       └── build.yml            # GitHub Actions CI & release workflow
├── src/
│   └── HotdShaderWarmupFix.cs   # BepInEx + Harmony plugin source
├── build.ps1                    # Local & CI csc.exe build/install script
├── .gitignore
├── LICENSE
└── README.md
```

---

## 🧑‍💻 Authors

- [IPOleksenko](https://github.com/IPOleksenko) (owner) — Developer and creator of the idea.

---

# 📜 License

This project is licensed under the [MIT License][license].

[license]: ./LICENSE
