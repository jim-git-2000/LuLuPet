# LuluPet v1.4.0 发布检查记录

## 发布准备

- 上一版本为 `v1.3.0`。本次发布包含 `1a9fce8` 的数据持久化修复和 `3d47d5a` 的分层动画、图片精修及双版本打包。
- [Windows 构建 #62](https://github.com/jim-git-2000/LuLuPet/actions/runs/49003118350) 对应功能提交 `3d47d5a`，工作流成功。该流程包括正式测试、预览比对、渲染自检、普通版和 Lite 版打包与清单检查。无可用合成目标时自检允许跳过 WARP。
- Linux 本地图片检查通过，10 张 PNG 均符合尺寸和透明度要求。Python 工具测试 8 项通过。正式 xUnit 结果以 Windows 构建为准。
- 运行资源共 1,095,721 字节。整进程 CPU、内存的十倍目标尚未通过同机对照实测。

## 发布核对

发布说明见 [v1.4.0.md](../../releases/v1.4.0.md)。标签推送后独立核对 [Windows 工作流](https://github.com/jim-git-2000/LuLuPet/actions/workflows/build-windows.yml) 和 [GitHub Release](https://github.com/jim-git-2000/LuLuPet/releases/tag/v1.4.0)，检查普通版、Lite 版两个 ZIP 及各自的 SHA256 校验文件。

## Windows 人工验收

待在 Windows 桌面验证不同 DPI 下的动画、跨屏拖动、隐藏与恢复、提醒绕屏、剪切板和中转站。另需在装有 .NET 8 Desktop Runtime x64 的机器上启动 Lite 版，并在无预装运行时的机器上启动普通版。
