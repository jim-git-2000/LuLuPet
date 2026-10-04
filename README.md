# LuluPet 桌面宠物

LuluPet 是一个 Windows 桌面宠物应用。它使用 WPF 做透明置顶窗口，通过 PNG 序列帧播放宠物动作，并用托盘菜单管理显示、隐藏、设置、教程、点击穿透和开机启动。除桌宠交互外，当前版本还提供剪切板历史、文件中转站和专注提醒面板。

## 资源预览

| Idle | Walk | Happy | Eat |
|---|---|---|---|
| ![Idle](assets/pet/idle/lulu_idle_0001.png) | ![Walk](assets/pet/walk/lulu_walk_0001.png) | ![Happy](assets/pet/happy/lulu_happy_0001.png) | ![Eat](assets/pet/eat/lulu_eat_0001.png) |

| Angry | Drag | Sleep | 气泡 |
|---|---|---|---|
| ![Angry](assets/pet/angry/lulu_angry_0001.png) | ![Drag](assets/pet/drag/lulu_drag_0001.png) | ![Sleep](assets/pet/sleep/lulu_sleep_0001.png) | ![Bubble](assets/ui/bubble_default.png) |

| App Icon | Feed Button | Hug Button |
|---|---|---|
| ![App Icon](assets/ui/mood_happy.png) | ![Feed](assets/ui/btn_feed.png) | ![Hug](assets/ui/btn_hug.png) |

## 宠物操作逻辑

- 左键单击宠物：随机播放 `Happy` 或 `Surprised` 动作（资源缺失时自动回退），并显示随机气泡文本。
- 左键双击宠物：播放 `Angry` 动作，并显示 `人，再敲打你哦！`。
- 右键单击宠物：播放 `Eat` 动作，并显示 `开饭啦！`。
- 左键拖拽宠物：窗口跟随鼠标移动，并播放 `Drag` 动作；向左拖动时宠物会镜像。
- 自动状态：宠物会在 `Idle`、`Sleep` 之间切换；开启散步模式后还会自动进入 `Walk`。
- Walk 状态：进入 Walk 时随机一次行走方向，单次 Walk 不会中途拐弯；到达屏幕边界后回到 Idle，并显示 `（桌面巡逻中）`。
- 快捷键：`I` 强制 Idle，`W` 强制 Walk，`S` 强制 Sleep。
- 主窗口激活时按 `F`：在噜噜右侧打开提醒面板，再按 `F` 可关闭。
- 主窗口激活时按 `C`：打开剪切板历史面板。
- 主窗口激活时按 `D`：打开文件中转站面板。

点击穿透开启后，`F` / `C` / `D` 面板快捷键不会生效；关闭点击穿透后恢复。

气泡文本中，`人，再敲打你哦！`、`开饭啦！`、`（桌面巡逻中）` 是行为专属文案，不会作为普通随机对白出现。

## 提醒和陪伴

按 `F` 打开的提醒面板提供：

- 番茄钟滑动开关
- 番茄钟专注时长设置
- 番茄钟休息时长设置
- 喝水提醒开关和间隔设置
- 起立休息提醒开关和间隔设置

番茄钟开启后会在“专注 -> 休息 -> 下一轮专注”之间循环。番茄钟结束、休息结束、喝水提醒、起立休息提醒触发时，噜噜会显示对应气泡，并走到当前所在屏幕的最近边缘绕屏幕一周。绕屏过程中气泡会保持显示；点击或拖动噜噜会停止本次绕屏并恢复 idle。

托盘图标悬停文本会显示：

```text
噜噜今天已经陪伴：xxh xxmin
```

今日陪伴时长按本地日期统计，程序隐藏到托盘后仍继续累计，重启后会从 SQLite 恢复当天累计时长。

## 剪切板历史

按 `C` 打开的剪切板面板提供最近 100 条文本历史：

- 复制文本后会自动记录到历史中。
- 点击某条历史会立即把该文本写回系统剪切板。
- 重复文本会移动到最上方，不会重复占用列表。
- 保留文本原有的缩进、首尾空格和换行；纯空白文本不记录。内容与首条历史相同时不重复刷新时间或写盘。
- 历史会保存到本地，重启后恢复最近 100 条。
- 读取历史时忽略空记录、空文本和重复项；无法解析的历史文件按空历史处理，不阻止启动。

剪切板历史文件位置：

```text
%LOCALAPPDATA%\LuluPet\data\clipboard-history.json
```

## 文件中转站

按 `D` 打开的文件中转站用于临时暂存文件：

- 拖入文件：复制到中转站文件夹，不移动原文件。
- 在 D 面板中按 `Ctrl+V`：如果剪切板是文件，会复制文件到中转站；如果剪切板是未保存的图片，会保存为 PNG。
- 双击文件：用系统默认程序打开。
- 右键文件：复制该文件，可到资源管理器或其他位置粘贴。
- 同名文件会自动追加序号。
- 中转站文件夹可在设置面板里自定义。

默认中转站位置：

```text
%LOCALAPPDATA%\LuluPet\data\Transit
```

## 托盘和设置

托盘菜单提供：

- `显示` / `隐藏`
- `设置`
- `教程`
- `点击穿透`
- `散步模式`
- `开机启动`
- `退出`

`设置` 和 `教程` 都会以噜噜右侧的气泡面板显示。设置项会立即生效并持久化到 `settings.json`：

- `appearance.scale`：宠物缩放，范围 `0.3` 到 `1.5`
- `appearance.opacity`：透明度，范围 `0.35` 到 `1.0`
- `audio.volume`：预留音量设置，当前没有音频播放逻辑
- `interaction.clickThrough`：点击穿透开关
- `interaction.walkMode`：散步模式开关；关闭时噜噜保持在当前位置，开启后才会随机 walk
- `startup.autoStart`：当前用户 Windows `Run` 注册表开机启动
- `reminders.pomodoroEnabled`：番茄钟开关
- `reminders.pomodoroMinutes`：番茄钟专注时长，范围 `1` 到 `240` 分钟
- `reminders.pomodoroRestMinutes`：番茄钟休息时长，范围 `1` 到 `120` 分钟
- `reminders.waterReminderEnabled`：喝水提醒开关
- `reminders.waterReminderMinutes`：喝水提醒间隔，范围 `1` 到 `240` 分钟
- `reminders.standReminderEnabled`：起立休息提醒开关
- `reminders.standReminderMinutes`：起立休息提醒间隔，范围 `1` 到 `240` 分钟

教程面板会说明：

- `F` / `C` / `D` 面板快捷键
- `W` / `I` / `S` 状态快捷键
- 剪切板历史点击复制逻辑
- 文件中转站拖入、`Ctrl+V`、双击打开、右键复制逻辑

运行时数据位置：

```text
%LOCALAPPDATA%\LuluPet\data\lulupet.db
```

本地数据当前包括：

- `pet_profile`：宠物基础资料和交互计数
- `pet_status`：当前状态和窗口位置
- `interaction_log`：点击、喂食、提醒等交互日志
- `companion_day_stats`：按本地日期累计的今日陪伴时长
- `clipboard-history.json`：最近 100 条剪切板文本历史
- `Transit/`：文件中转站默认文件夹

异常日志位置：

```text
%LOCALAPPDATA%\LuluPet\crash.log
```

`settings.json` 和 `clipboard-history.json` 保存时先写入同目录临时文件，写入成功后再替换正式文件，减少写入失败导致原文件被截断的风险。

## 项目架构

```text
src/
  LuluPet.App/      WPF 桌面应用、主窗口、气泡面板、托盘、交互逻辑
    Services/       系统剪切板读写与监听、文件中转、WPF 屏幕边界适配
  LuluPet.Core/     动画播放器、状态机、配置、剪切板、文件中转、对白、SQLite 持久化
  LuluPet.Win32/    Windows API 封装：窗口样式、点击穿透、开机启动
assets/
  pet/              宠物 PNG 序列帧
  ui/               气泡和按钮图片
  icons/            exe 和托盘图标
tests/
  LuluPet.Core.Tests/
docs/
  PLAN.md/PLAN2.md/PLAN3.md  已实施阶段的历史计划
  acceptance/       各阶段静态验收和发布检查记录
  releases/         各版本发布说明
```

宠物动画使用 432 张 `512×512` 透明 PNG，统一以 24 fps 播放，使用等比缩放和高质量采样。各动作采用固定角色造型，分别处理呼吸、眨眼、咀嚼、轻跳和步态，减少脸型漂移、帧间错位及绿幕边缘残留。站立基线统一；轻跳与拖拽保留动作需要的位移。

| 动作 | 帧数 | 循环时长 |
|---|---:|---:|
| 待机 | 84 | 3.5 秒 |
| 行走 | 24 | 1 秒 |
| 睡觉 | 72 | 3 秒 |
| 进食 | 60 | 2.5 秒 |
| 开心、拖拽、生气、惊讶 | 各 48 | 各 2 秒 |

睡觉动作带半透明鼻泡，随呼吸同步变大、缩小，保持 3 秒无缝循环。

[动画对照页](docs/animation-review/index.html) 可下载后离线打开，包含修整前后循环预览、深浅背景切换和全部帧总览。[修帧说明](docs/animation-review/README.md) 保存原素材基线、重建方法和验证限制。

素材检查工具 `tools/check_pet_frames.py` 可检查 8 组动画的尺寸、RGBA 透明通道、连续编号、裁切边距，并统计绿边残留、相邻帧差异及循环首尾差异（需要已有 Pillow 环境）。存在生成清单时还会检查帧数、绿边和突变阈值：

```bash
python3 tools/check_pet_frames.py --report /tmp/lulupet-frames.json
python3 -m unittest discover -s tools
```

帧差统计用于定位突变，不能代替动画目视检查；Windows 上的实际播放效果仍需人工验收。

核心数据流：

```text
PetStateMachine
  -> MainWindow.OnPetStateChanged
  -> FrameAnimationPlayer.Play(action)
  -> FrameAnimationPlayer.FrameChanged
  -> MainWindow.SetPetFrame
  -> PetImage.Source
```

`MainWindow` 协调面板和交互，`ClipboardService` 集中处理系统剪切板文本、文件和图片的读写、格式回退及有限重试；`ClipboardHistory` 负责原文去重和容量限制，两个 JSON 存储共用 `AtomicJsonFile` 写入逻辑。动画播放器按累计时间计算当前帧，一次更新最多通知一帧，避免系统休眠或界面卡顿后集中补播过期帧。

交互动作不会进入核心状态机枚举，而是由 `MainWindow` 作为临时动作播放：

- click -> `Happy` / `Surprised`（随机选择并自动回退）
- double click -> `Angry`
- right click -> `Eat`
- drag -> `Drag`

状态机负责长期状态：

- `Idle`
- `Walk`
- `Sleep`

窗口行为：

- 拖拽允许跨多屏移动。
- 拖拽和 Walk 严格按每个物理屏幕的真实边界约束；多屏上下错位时不会进入虚拟桌面的空白区域。
- Walk 允许跨屏移动，到达当前所在物理屏幕边界后回到 Idle。
- 提醒触发后的绕屏只绕噜噜当前所在的屏幕，不绕整个虚拟桌面。
- 副屏位于主屏左侧或上方时，负坐标位置可以保存和恢复。

## 下载和运行

推荐从 GitHub Actions 或 Release 下载 Windows x64 构建：

- Actions artifact：`LuluPet-win-x64-ci-<run-number>`
- Release asset：`LuluPet-win-x64-v版本号.zip`，例如 `LuluPet-win-x64-v1.2.0.zip`

下载 zip 后先解压，再双击解压目录里的 `LuluPet.exe` 运行。不要只单独复制 exe；运行目录需要同时保留 `Assets/`、`settings.json` 等资源文件。首次启动后会显示透明桌面宠物，同时右下角托盘区域会出现 LuluPet 图标。

## 开发和构建

WPF 应用目标框架是 `net8.0-windows`。Windows 发布构建由 GitHub Actions 的 Windows runner 完成；Ubuntu 环境主要用于静态检查和 Core 层测试。

Windows 本机可使用：

```powershell
dotnet restore
dotnet test --configuration Release --no-restore
dotnet publish src/LuluPet.App/LuluPet.App.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:EnableWindowsTargeting=true -o publish/win-x64
```

Ubuntu 本机如果缺少 `Microsoft.NET.Sdk.WindowsDesktop`，完整 WPF 构建会失败，这是预期限制。最终发布以 GitHub Actions Windows 构建为准。

已有依赖还原产物时，本地优先执行：

```bash
dotnet test tests/LuluPet.Core.Tests/LuluPet.Core.Tests.csproj --no-restore
git diff --check
```

测试验证须看到实际执行的测试数量和结果；缺少 `obj/project.assets.json` 时，某些 SDK 的 `dotnet test --no-restore` 可能空跑并返回成功，不能据此判断测试通过。不要为本地验证安装或升级 SDK、workload 或依赖；完整还原、测试和 WPF 发布交给 Windows CI。

## 发布和回滚

`main` push、PR、手动触发都会运行 Windows build workflow。推送 `v*` 标签会创建或更新 GitHub Release，并上传：

- `LuluPet-win-x64-v版本号.zip`
- `LuluPet-win-x64-v版本号.zip.sha256.txt`

GitHub Release 页面还会自动提供该 tag 对应的 Source code zip/tar.gz。

标签构建会要求该标签内已经包含非空的 `docs/releases/<tag>.md`；缺失时会在构建早期失败，不会使用通用正文。已存在的 GitHub Release 也会使标签构建失败，避免覆盖已发布版本。发布包根目录还会包含 `release-metadata.json`，记录 tag、完整 commit SHA、构建时间和目标运行时，便于把 Release、校验文件与构建源码一一对应。

发布前先完成代码、测试、README、`docs/releases/<tag>.md` 和 `docs/acceptance/` 中的验收记录，并确认 `main` 的 Windows CI 通过、工作区无未提交改动。再将下例中的版本号替换为尚未存在的新版本号：

```bash
git tag vX.Y.Z
git push origin vX.Y.Z
```

远端已存在的标签不要重复创建或移动。当前 `v1.2.0` 标签指向功能提交 `9b4f2bc`；其后的 `915363f` 仅补充 README、发布说明和验收记录。

回滚策略：

- 代码回滚：`git revert <bad-commit>`，重新等待 CI 通过。
- Release 回滚：标注或移除异常 Release，并把上一个稳定版本作为推荐下载。
- 数据回滚：关闭 LuluPet，备份或恢复 `%LOCALAPPDATA%\LuluPet\data\lulupet.db`，再运行上一个稳定 exe。
