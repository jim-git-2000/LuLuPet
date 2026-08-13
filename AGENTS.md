# LuluPet 项目规则

## 项目定位

LuluPet 是面向 Windows x64 的 WPF 桌面宠物，包含桌宠动画、提醒、剪切板历史和文件中转站。

## 开发与验证

- 技术栈：C#、.NET 8、WPF、Win32、SQLite、xUnit。
- 主要入口：`src/LuluPet.App/MainWindow.xaml.cs`；跨平台逻辑放在 `src/LuluPet.Core`，Windows API 封装放在 `src/LuluPet.Win32`。
- 优先运行 `dotnet test tests/LuluPet.Core.Tests/LuluPet.Core.Tests.csproj --no-restore` 和 `git diff --check`。
- 不为本地验证安装或升级 SDK、workload 或依赖；Linux 无法完成 WPF 发布时，明确保留为待 Windows CI 验证。
- 正式 restore、test、publish 和打包以 `.github/workflows/build-windows.yml` 的 Windows runner 为准。

## 目录与文档约定

- `README.md` 是现役功能、使用方式、架构和发布流程的权威入口。
- `docs/PLAN.md`、`docs/PLAN2.md`、`docs/PLAN3.md` 是已实施阶段的历史计划，不作为当前实现依据。
- `docs/acceptance/` 保存阶段验收记录；`docs/releases/` 保存标签发布说明。
- 运行资源放在 `assets/`；发布包必须包含 `LuluPet.exe`、`Assets/` 和 `settings.json`。
- 面向用户的文档使用中文；代码、命令、配置键和变量名使用英文。

## 当前状态与下一步

- 当前 `main` 已实现 `v1.2.0` 功能；远端 `v1.2.0` 标签指向功能提交 `9b4f2bc`，其后的 `915363f` 只补充发布文档和 README。
- GitHub Release、Windows CI 和 Windows 人工验收必须分别核对，不能由标签存在或本地测试推断。
- 新功能或修复应同步更新 README、相关测试；准备新版本时再新增对应 release note 和验收记录。
