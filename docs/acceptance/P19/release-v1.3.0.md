# LuluPet v1.3.0 发布检查记录

## 版本目标

`v1.3.0` 在 `v1.2.0` 基础上更新桌宠动画体验和发布可追溯性：8 组动画统一为 24 fps 的 432 张透明 PNG，点击新增惊讶动作分支，并让标签构建强制使用标签内的发布说明。

## 发布前检查

| 项目 | 结果 |
|---|---|
| 目标标签 | `v1.3.0`，尚未创建 |
| 基线标签 | `v1.2.0`，保持指向 `9b4f2bc`，不得移动 |
| 发布说明 | 已准备：`docs/releases/v1.3.0.md`；必须在创建标签前随发布准备内容提交 |
| 发布工作流 | 已增加缺失或空发布说明、覆盖已有 Release 的失败检查；发布包将生成 `release-metadata.json` |
| 工作区状态 | 仅包含本次发布准备文件；发布前仍须再次确认 |
| `git diff --check` | 2026-09-08 通过 |
| Core test | 2026-09-08 执行 `dotnet test tests/LuluPet.Core.Tests/LuluPet.Core.Tests.csproj --no-restore --configuration Release`，命令以 `exit 0` 完成构建；当前 Linux 输出未进入 xUnit 执行阶段，不能记为测试通过 |
| Python 动画检查 | 2026-09-08 通过：8 组帧数、尺寸、RGBA、编号、透明边缘和循环差异检查均通过；绿边像素均为 `0` |
| Python 工具测试 | 2026-09-08 通过：`python3 -m unittest discover -s tools`，5 项测试通过 |
| 标签前置步骤实跑 | 本机缺少 `pwsh`，待 Windows CI 验证；已静态确认 `v1.3.0` 发布说明存在且非空 |

## Windows CI 检查

| 项目 | 结果 |
|---|---|
| `dotnet restore` | 待 GitHub Actions 验证 |
| `dotnet test --configuration Release --no-restore` | 待 GitHub Actions 验证 |
| `dotnet publish` | 待 GitHub Actions 验证 |
| zip 包含 `LuluPet.exe`、`Assets/`、`settings.json` 与 `release-metadata.json` | 待 GitHub Actions 验证 |
| zip SHA256 文件 | 待 GitHub Actions 验证 |
| Release 正文来自 `docs/releases/v1.3.0.md` | 待 tag workflow 验证 |
| 元数据中的 tag、commit、构建时间和 `win-x64` | 待 tag workflow 验证 |

## Windows 手动验收

| 场景 | 结果 |
|---|---|
| 启动、显示、隐藏、退出和托盘菜单正常 | 待验收 |
| 8 组动画均能播放，且透明边缘无明显绿边或闪烁 | 待验收 |
| 待机、睡觉、开心、拖拽等循环无明显首尾停顿 | 待验收 |
| 左键点击可随机出现开心或惊讶动作；资源缺失时可回退 | 待验收 |
| 不同缩放和 DPI 下动画保持清晰、比例正常 | 待验收 |
| 下载包的 SHA256 与随包校验文件一致 | 待验收 |
| `release-metadata.json` 与标签、commit、运行时一致 | 待验收 |

## 发布步骤

1. 提交本次发布准备内容并等待 `main` 的 Windows CI 通过。
2. 确认工作区无未提交改动，且 `v1.3.0` 尚不存在。
3. 创建并推送 `v1.3.0` 标签。
4. 等待 tag workflow，核对 Release 正文、zip、SHA256 与 `release-metadata.json`。
5. 下载 Windows 发布包完成手动验收，并回填本记录中的待验收项。

## 回滚

- 代码回滚：`git revert <bad-commit>`，等待 Windows CI 重新通过。
- Release 回滚：将异常 Release 标记为不推荐或移除异常资产，并推荐上一稳定版本 `v1.2.0`。
- 数据回滚：关闭 LuluPet，备份或恢复 `%LOCALAPPDATA%\LuluPet\data\lulupet.db`、`clipboard-history.json` 和 `Transit/`，再运行上一稳定版本。
