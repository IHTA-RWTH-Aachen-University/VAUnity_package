# VAUnity Package

This Unity package provides **VAUnity**, the Unity integration of the [Virtual Acoustics (VA)](https://www.virtualacoustics.org) real-time auralization framework. It includes a ready-to-use VAServer and a sample scene.

VAUnity provides C# scripts that connect a Unity scene to a VA server. It is most commonly used to create a synchronized audio-visual VR environment with any combination of VA's audio rendering and reproduction modules. The basic concept:

- A VA server runs alongside Unity and is controlled through the C# binding ([VACS](https://git.rwth-aachen.de/ita/VACS)).
- You add VAUnity components (all prefixed `VAU`) to your GameObjects, mostly via drag & drop. VA then creates the corresponding entities, such as sound sources and receivers.
- Movement and rotation of these GameObjects are forwarded to VA automatically, including tracked data from VR devices.
- Unity's own audio engine is disabled; all audio is rendered by VA.


## Requirements

- Unity 6 (tested with 6000.6)
- Windows x64
- [Microsoft Visual C++ Redistributable 2015–2022 (x64)](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist), required by the native VA libraries
- VA 2024a. A VAServer is already included in the package, so you don't need to download VA separately.


## Quick start

1. Create a new Unity project.
2. Clone this package
   ```
   git clone https://git.rwth-aachen.de/ita/vaunity_package.git
   ```
3. In Unity, open **Window → Package Management → Package Manager**, click **+ → Install package from disk...** and select the package's `package.json`. (See the [Unity documentation](https://docs.unity3d.com/Manual/upm-ui-local.html).) The package now appears as **VAUnity** under *Packages* in the Project window.
4. Open the sample scene *VAUnity/Samples/BinauralFreeField/BinauralFreeField*.
5. Put on headphones and press **Play**.

The VAServer starts automatically in a separate console window. A sound source attached to a sphere moves around you. Use the mouse to look around and WASD or the arrow keys to move. Press **Play** again to stop; the VAServer is shut down automatically. In a built application, use the *Quit* button.


## Package layout

```
vaunity_package/
├── Editor/          Editor-only scripts (e.g. the build step that copies VAServer into builds)
├── Runtime/
│   ├── VACS.cs      C# binding for VA
│   └── VAUnity/     VAUnity scripts (submodule)
├── Samples/         Sample scene(s)
├── VAResources/
│   ├── VAServer_v2024a/   VAServer incl. config (conf/) and native binding DLLs (bin/)
│   ├── VAAdapter/         Default VAAdapter asset
│   └── VA_Configs/        VAStarter assets, e.g. MyBinauralFreeField
└── package.json
```

> **Note:** The resource folder is deliberately called `VAResources`, not `Resources`. Unity treats folders named `Resources` specially and would pack their audio files into every build as AudioClips, which VA cannot use.


## Setting up your own scene

This tutorial creates a scene in which the camera acts as a binaural sound receiver, with one sound source playing a WAV file.

### 1. Connect to VA

1. Create an empty GameObject named `VA` and add the `VAUnity` component.
2. Assign a **VAAdapter** asset. It defines how to connect to VA (server address, port, reset on start/stop). Use the one in *VAUnity/VAResources/VAAdapter/*, or create your own via **right-click → Create → VAUnity → VAAdapter**.
3. Optionally assign a **VAStarter** asset. It starts the VAServer automatically with a specific configuration. Use *MyBinauralFreeField* from *VAUnity/VAResources/VA_Configs/*, or create your own via **right-click → Create → VAUnity → VAStarter**.

VAStarter settings:

| Field | Meaning |
|---|---|
| Va Working Directory | Folder of the VAServer (contains `bin/` and `conf/`). Absolute, or relative to the project root. Default: `Packages/com.ihta.vaunity/VAResources/VAServer_v2024a/` |
| Va Path Config | Config file inside `conf/`, e.g. `VACore.ini` |
| Start Foreground | Show the VAServer console window (recommended for debugging) |

If no VAStarter is assigned, VAUnity creates a default one at runtime. If you prefer to start the VAServer yourself (e.g. on a different machine), set the VAAdapter's server address accordingly.

There must be exactly one `VAUnity` component per scene. It always initializes before all other VA components, so no Script Execution Order setup is needed.

### 2. HRTF

Create an empty GameObject named `HRTF` and add the `VAU Default HRIR` component.

### 3. Signal source

1. Put a WAV file where VA can find it. For anything you plan to build, use `Assets/StreamingAssets/VASounds/` (see [Sound files and search paths](#sound-files-and-search-paths)).
2. Create an empty GameObject named `AudioSignal` and add the `VAU Signal Source Audio File` component.
3. Enter the file name including its extension as **File Path**, e.g. `mysound.wav`.

### 4. Sound source

1. Create an empty GameObject named `Sound Source` and add the `VAU Sound Source Generic` component. Its position and orientation are sent to VA every frame.
2. Drag the `AudioSignal` GameObject onto the component's **Signal Source** field.
3. Enable **Play On Start**.

### 5. Listener

1. Add the `VAU Sound Receiver` component to the camera (or camera rig). Its pose is sent to VA every frame, e.g. from a VR headset.
2. For binaural rendering, drag the `HRTF` GameObject onto the receiver's **Directivity** field.

### 6. Auralization modes

Use the `VAU Auralization Mode Global` component to control which acoustic effects VA renders. Auralization modes exist for sound sources, receivers and globally. An effect is only rendered if it is enabled for all three (logical AND).


## Sound files and search paths

VA reads sound files directly from disk, so relative file paths are resolved by **VA**, not by Unity. VAUnity registers the following search paths automatically (only when the VAServer runs on the same machine):

| | Editor | Build |
|---|---|---|
| Runtime sound folder | `Assets/StreamingAssets/VASounds/` | `<Game>_Data/StreamingAssets/VASounds/` |
| Package files | the package folder | `<Game>_Data/StreamingAssets/com.ihta.vaunity/` (copied at build time) |
| Project root | the project folder | the build folder |

**Recommendation:** put your own WAV files into `Assets/StreamingAssets/VASounds/` and use just the file name (or a path relative to that folder) as File Path. This works identically in the editor and in builds. Avoid paths like `Assets/...`, which only exist in the editor.

### Adding sounds at runtime

The `VASounds` folder can be filled while the application is running, e.g. by dropping WAV files into `<Game>_Data/StreamingAssets/VASounds/` of a build. VA loads a file when a signal source is created, so any signal source created after a file has been added can use it. To list the currently available files (paths relative to `VASounds`):

```csharp
string[] sounds = VAUnity.VAUnity.GetAvailableSounds();
```

(Inside the `VAUnity` namespace, `VAUnity.GetAvailableSounds()` is enough.)

### Remote VAServer

If VA runs on another machine, local search paths are not registered. All sound files must then exist on the server machine, and file paths must be valid there.


## Building

Build as usual via **File → Build Profiles** (Windows). After each Windows build, an editor script (`Editor/VAServerBuildCopy.cs`) automatically:

- copies the VAServer into `<Game>_Data/StreamingAssets/`,
- copies the package's `VAResources` (sounds, directivities, etc.) into `<Game>_Data/StreamingAssets/com.ihta.vaunity/`,
- creates the empty runtime sound folder `<Game>_Data/StreamingAssets/VASounds/`.

The Unity Console shows a confirmation at the end of the build. Always distribute the complete build folder (the `.exe` **and** the `_Data` folder).


## Further information

- [Overview](https://www.virtualacoustics.org/VA/overview/) of VA
- [Documentation](https://www.virtualacoustics.org/VA/documentation/) of VA and its methods
- [Research](https://www.virtualacoustics.org/VA/research/) using VA, and how to cite it


## License

Copyright 2015-2026 Institute for Hearing Technology and Acoustics (IHTA), RWTH Aachen University

Licensed under the Apache License, Version 2.0 (the "License");
you may not use files of this project except in compliance with the License.
You may obtain a copy of the License at

<http://www.apache.org/licenses/LICENSE-2.0>

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.# VAUnity_package
