# Build / 构建

The source is a self-contained Windows Forms C# app and installer. Build on Windows x64 with the .NET Framework 4.x C# compiler from the Windows installation. PowerShell 5.1 or later:

    powershell -ExecutionPolicy Bypass -File .\build.ps1

The resulting installer is written to `dist/LocalSubtitle-Setup.exe`. The version is defined by `Program.VersionTag` and used for the assembly product/file version. This repository excludes native binaries, models, extracted media, logs and subtitles. Dependencies download at install time from fixed upstream links with integrity checks as implemented in the tagged source. Version 1.0.5 is a historical release; the newer release adds FFmpeg hash verification.

测试：如需在 Windows 运行自检，可从命令行运行 `dist\LocalSubtitle-Setup.exe --self-test`。实际转录依赖和 GPU 测试需要完整安装及合法可用的本地媒体。测试数据应自行生成或使用明确可公开的样本，禁止提交私人音视频和字幕。

The release ZIP contains the installer, usage notes, and notices. The original versioned binaries may differ from a local rebuild because compiler/build metadata is not fully reproducible.
