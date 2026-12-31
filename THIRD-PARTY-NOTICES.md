# Third-party notices / 第三方许可

This repository contains the original Windows GUI and installer source, not third-party binaries or model weights. The installer downloads dependencies from upstream fixed release or model revision links and each retains its own terms. The MIT license for this repository does not change any third-party terms.

| Component | Upstream / license |
| --- | --- |
| parakeet.cpp v0.6.1 CPU and Vulkan | [mudler/parakeet.cpp](https://github.com/mudler/parakeet.cpp) · MIT |
| Nemotron 3.5 ASR streaming 0.6B | [NVIDIA model card](https://huggingface.co/nvidia/nemotron-3.5-asr-streaming-0.6b) · OpenMDW 1.1. [GGUF conversion](https://huggingface.co/mudler/parakeet-cpp-gguf), revision 07a08a3a405d20c5434b9a1442f6e6cf571f57ad |
| Silero VAD | [snakers4/silero-vad](https://github.com/snakers4/silero-vad) · MIT; same pinned GGUF conversion repository |
| FireRedVAD Rust CLI v1.1.0 (optional since 1.1.0) | [eclipse005/FireRedVad](https://github.com/eclipse005/FireRedVad) · Apache-2.0, including upstream [FireRedVAD](https://github.com/FireRedTeam/FireRedVAD) models |
| FFmpeg 9.1 GyanD essentials ZIP | [GyanD release](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) · GPL v3 or later for this build (`--enable-gpl --enable-version3`). [FFmpeg source](https://ffmpeg.org/download.html), [license details](https://ffmpeg.org/legal.html). Used as a separate executable downloaded from upstream, not linked into the GUI. |

Source URLs and hashes are pinned in the versioned C# source. Release archives distributed here contain only the standalone app installer and documentation. Do not redistribute third-party files without following the relevant license and notices.
