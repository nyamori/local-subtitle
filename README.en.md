# LocalSubtitle

[中文](README.md) · [Windows releases](https://github.com/nyamori/local-subtitle/releases)

A small Windows x64 desktop application for generating SRT subtitles from local audio and video files. Drop media into the window, choose the language and output location, then start transcription on your own computer.

> **Personal AI slop project.** AI-assisted code built to meet the author's own needs. No promise of general compatibility, professional subtitle accuracy, or ongoing maintenance. Source code is shared for reference, forks and personal modifications. **Pull requests are not accepted.**

## Quick start

1. Download and extract the Windows ZIP from Releases. Close any older running copy, then open the setup executable.
2. Choose a dedicated installation directory. Initial dependencies total roughly 1.7 GB; allow about 4 GB free storage.
3. Optionally install NVIDIA Vulkan acceleration and FireRed music detection. Both can also be installed or removed via Component Manager afterwards. CPU transcription does not require either optional component.
4. Drag audio or video anywhere in the main window; choose the recognition language and output location. A blank output location means the media's directory.
5. Generate SRT. Cancelling retains completed partial subtitles; existing output is not overwritten. An audio file with no detected conversation may result in an empty SRT.

## Capabilities and limitations

The app uses local Nemotron 3.5 ASR, FFmpeg decoding, native SRT segmentation, configurable timing offset, optional heuristic global timing estimation (off by default), and a conservative music/singing suppression filter. No NVIDIA GPU is required; the app can fall back to CPU. A queue reuses the loaded model and releases model resources when the job ends.

Music detection does not distinguish a streamer singing from a song playing in the background. Disable it if you want sung words transcribed. It does not guarantee separation of music, singing, overlapping speakers or recovery of missed speech. Automatic alignment is a global heuristic, not guaranteed word-level forced alignment. Experimental forced alignment and separation did not meet release requirements and are not shipped.

Windows 10/11 x64 with .NET Framework 4.x; 8 GB of RAM or more recommended. Model weights and engines are downloaded from pinned upstream links, not bundled with this repository. Network access is needed for dependency installation, but media transcription runs offline. Original media is not modified and user audio/video/subtitles are not uploaded by the application.

To uninstall, exit the app and remove only its dedicated installation directory and Start menu shortcut. Optional components can be removed from Component Manager; if a driver DLL is still mapped, restart the app and retry.

See [BUILD.md](BUILD.md) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). The original app and installer source are MIT-licensed; third-party dependencies retain their respective licenses.
