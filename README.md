# LocalSubtitle 1.0.5 · 本地自动字幕

个人 AI slop 项目，满足作者自己的本地字幕需求，不接受 PR；源码供参考和自行修改。此为 1.0.5 历史版本对应源码。当前最新版本请见 [仓库主页](https://github.com/nyamori/local-subtitle) 与 [Releases](https://github.com/nyamori/local-subtitle/releases)。

Windows x64 原生 GUI，使用本地 Nemotron 3.5 ASR 与 FFmpeg。基础 CPU 识别，可选 NVIDIA Vulkan；支持视频/音频拖到文件列表，选择识别语言，生成 SRT。1.0.5 增加默认开启的自动时间偏移估计，亦可手工调整。未包含后续版本的整窗拖放、组件管理或音乐检测，背景歌声分离不受支持。

下载并解压 Release ZIP，退出旧版，双击安装器选择专用目录。依赖从上游下载，音视频处理在本机完成，不向云端上传。本历史版本安装器对 FFmpeg 的校验不如 1.1.0 完善，建议新用户优先使用最新版本。

构建见 [BUILD.md](BUILD.md)，第三方许可见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。项目本身 MIT 许可。
