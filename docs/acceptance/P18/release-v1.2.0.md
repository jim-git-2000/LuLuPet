# LuluPet v1.2.0 发布检查记录

> 2026-08-13 知识收尾复核：远端 `v1.2.0` 标签已存在并指向功能提交 `9b4f2bc`；`main` 为 `915363f`，后一个提交只补充 README、本文件和 `docs/releases/v1.2.0.md`。因此标签源码包含 v1.2.0 功能，但不包含这两份 v1.2.0 发布文档。

## 版本目标

`v1.2.0` 是 `v1.1.1` 之后的交互增强发布，主要包含：

- 新增托盘菜单 `散步模式`，位于 `点击穿透` 和 `开机启动` 之间。
- 设置面板新增 `散步模式` 开关，并持久化为 `interaction.walkMode`。
- 关闭散步模式时，噜噜不再随机 walk，会保持在当前位置。
- 提醒触发的绕屏逻辑不受散步模式影响，仍按原规则绕当前屏幕一周。
- 提醒绕屏过程中，左键点击、左键拖动或右键点击噜噜会停止本次绕屏并恢复 `Idle`。
- 剪切板历史监听在启动后持续生效，不依赖打开剪切板面板；Win32 通知失败时有低频轮询兜底。

## 本地检查

| 项目 | 结果 |
|---|---|
| `git diff --check` | 通过 |
| 本地与远端 `v1.2.0` 标签 | 已验证，均指向 `9b4f2bc` |
| Linux WPF build | 本轮未运行；完整发布以 Windows CI 为准 |
| Core test | 2026-08-13 运行 `dotnet test tests/LuluPet.Core.Tests/LuluPet.Core.Tests.csproj --no-restore --configuration Release -m:1 /nodeReuse:false`，返回 `exit:0` |

## Windows CI 检查

| 项目 | 结果 |
|---|---|
| `dotnet restore` | 待 GitHub Actions 验证 |
| `dotnet test --configuration Release --no-restore` | 待 GitHub Actions 验证 |
| `dotnet publish ... -o publish/win-x64` | 待 GitHub Actions 验证 |
| artifact zip 包含 `LuluPet.exe`、`Assets/`、`settings.json` | 待 GitHub Actions 验证 |
| Release asset `LuluPet-win-x64-v1.2.0.zip` | 待验证；匿名 GitHub API 无权访问，本机没有 `gh` |
| Release asset SHA256 | 待验证；同上 |
| GitHub Release 正文 | 待验证；标签不含 `docs/releases/v1.2.0.md`，若 tag workflow 已运行，应使用工作流内置的通用正文 |

## Windows 手动验收

| 场景 | 结果 |
|---|---|
| 启动后宠物可见，托盘菜单状态正常 | 待验收 |
| 托盘菜单显示 `点击穿透`、`散步模式`、`开机启动` 的顺序 | 待验收 |
| 默认关闭散步模式时，噜噜不会随机 walk | 待验收 |
| 开启散步模式后，噜噜会按原逻辑随机 walk | 待验收 |
| 关闭散步模式时，提醒仍会触发绕当前屏幕一周 | 待验收 |
| 提醒绕屏过程中左键点击噜噜，会停止绕屏并恢复 `Idle` | 待验收 |
| 提醒绕屏过程中左键拖动噜噜，会停止绕屏并进入拖动交互 | 待验收 |
| 提醒绕屏过程中右键点击噜噜，会停止绕屏并执行喂食交互 | 待验收 |
| 未打开剪切板面板时复制文本，再打开 `C` 面板能看到历史 | 待验收 |
| 重启后 `interaction.walkMode` 设置按 `settings.json` 恢复 | 待验收 |

## 标签状态

`v1.2.0` 已存在，不应重复创建或移动。该标签触发的工作流按配置应创建：

- `LuluPet-win-x64-v1.2.0.zip`
- `LuluPet-win-x64-v1.2.0.zip.sha256.txt`

## 回滚

- 代码回滚：`git revert <bad-commit>`，等待 CI 重新通过。
- Release 回滚：标记 `v1.2.0` 为异常或移除异常资产，并推荐上一稳定版本 `v1.1.1`。
- 数据回滚：关闭 LuluPet，备份或恢复 `%LOCALAPPDATA%\LuluPet\data\lulupet.db`、`clipboard-history.json` 和 `Transit/` 后再运行上一稳定版本。
