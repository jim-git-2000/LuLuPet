# LuluPet 桌面宠物

LuluPet 是面向 Windows x64 的桌面宠物。噜噜和噜妹会呼吸、眨眼、散步、睡觉，也会提醒你专注、喝水和起身活动。透明置顶窗口支持拖动和点击穿透，托盘菜单提供设置、教程、开机启动和显示控制。还可以用快捷键打开剪切板历史和文件中转站。

当前源码新增了噜妹、轻互动和角色对白。下方 v1.4.0 下载包仍是上一版。

## [下载 LuluPet v1.4.0](https://github.com/jim-git-2000/LuLuPet/releases/tag/v1.4.0)

两个版本功能相同，均适用于 Windows x64，任选一个即可。

- [普通版（推荐）](https://github.com/jim-git-2000/LuLuPet/releases/download/v1.4.0/LuluPet-win-x64-v1.4.0.zip) 自带运行时，不确定电脑环境时选这个。
- [Lite 精简版](https://github.com/jim-git-2000/LuLuPet/releases/download/v1.4.0/LuluPet-win-x64-v1.4.0-lite.zip) 复用已安装的 .NET 8 Desktop Runtime x64，下载和解压体积更小。

升级时先从托盘退出旧版，将新包完整解压到新目录。需要沿用设置时，用旧版的 `settings.json` 替换新目录中的默认文件。两个版本共用本地历史和陪伴记录，建议一次只运行一个版本。详见[版本说明](docs/releases/v1.4.0.md)。

## 动作预览

下载仓库后，在浏览器中打开[动作预览页](docs/animation-preview/index.html)。选择噜噜或噜妹，可以直接在画面上互动，也可以切换 18 个动作，慢放、暂停、单步、镜像或更换背景。页面从本地加载图片、对白和动作数据。[图片来源和修饰提示词](docs/animation-preview/artwork.md)记录了角色设计和图层用途。

| 噜噜 | 噜妹（野餐造型） |
|---|---|
| ![噜噜](assets/pet/idle.png) | ![噜妹](assets/pet/lumei/idle.png) |

| 待机 | 行走 | 开心 | 进食 |
|---|---|---|---|
| ![待机](assets/pet/idle.png) | ![行走](assets/pet/walk.png) | ![开心](assets/pet/happy.png) | ![进食](assets/pet/eat.png) |
| ![噜妹待机](assets/pet/lumei/idle.png) | ![噜妹行走](assets/pet/lumei/walk.png) | ![噜妹开心](assets/pet/lumei/happy.png) | ![噜妹进食](assets/pet/lumei/eat.png) |

| 生气 | 拖拽 | 睡觉 | 惊讶 |
|---|---|---|---|
| ![生气](assets/pet/angry.png) | ![拖拽](assets/pet/drag.png) | ![睡觉](assets/pet/sleep.png) | ![惊讶](assets/pet/surprised.png) |
| ![噜妹生气](assets/pet/lumei/angry.png) | ![噜妹拖拽](assets/pet/lumei/drag.png) | ![噜妹睡觉](assets/pet/lumei/sleep.png) | ![噜妹惊讶](assets/pet/lumei/surprised.png) |

## 宠物操作逻辑

右键托盘图标，选择 **切换角色 → 噜噜 / 噜妹**。一次显示一只，重启后记住选择。切换保留位置、缩放和透明度，两只共用提醒、剪切板历史、文件中转站和陪伴时长。

| 操作 | 反应 |
|---|---|
| 单击头顶或眼睛附近 | 闭眼蹭蹭 |
| 单击肚子 | 受惊轻晃 |
| 单击其他位置 | 随机开心或惊讶 |
| 左键按住 0.8 秒 | 张手抱抱 |
| 按住后移动至少 4 个设备无关像素 | 歪头跟随，松开后弹两下，再恢复原状态 |
| 双击 | 生气跺脚 |
| 右键单击 | 喂一瓣橘子，进食 2.5 秒 |

待机期间每隔 45 到 120 秒随机尝试伸懒腰、打哈欠、左顾右盼、挥手、蹦跳或打盹。连续两次动作不同。隐藏、睡眠、散步、绕屏提醒、打开工具面板或正在互动时会跳过。噜噜憨憨嘴硬，噜妹温柔俏皮，各有 125 句对白，偶尔提起对方。闲聊按时段选句，互动按动作选句，优先避开最近五句。普通气泡约 4 秒后淡出。

- 自动状态：宠物会在 `Idle`、`Sleep` 之间切换；开启散步模式后还会自动进入 `Walk`。
- Walk 状态：进入 Walk 时随机一次行走方向，行走期间显示角色专属巡逻对白，到达当前屏幕边界或散步时间结束后回到待机。
- 快捷键：`I` 强制 Idle，`W` 手动散步一次（关闭自动散步时也可用），`S` 强制 Sleep。
- 主窗口激活时按 `F`：在桌宠右侧打开提醒面板，再按 `F` 可关闭。
- 主窗口激活时按 `C`：打开剪切板历史面板。
- 主窗口激活时按 `D`：打开文件中转站面板。

点击穿透开启后，`F` / `C` / `D` 面板快捷键不会生效；关闭点击穿透后恢复。

## 提醒和陪伴

按 `F` 打开的提醒面板提供：

- 番茄钟滑动开关
- 番茄钟专注时长设置
- 番茄钟休息时长设置
- 喝水提醒开关和间隔设置
- 起立休息提醒开关和间隔设置

番茄钟开启后会在“专注 -> 休息 -> 下一轮专注”之间循环。番茄钟结束、休息结束、喝水提醒、起立休息提醒触发时，桌宠会显示对应气泡，并走到当前所在屏幕的最近边缘绕屏幕一周。同时到期的提醒合并在一个气泡里，各自保留记录。绕屏过程中气泡保持显示，点击或拖动会停止本次绕屏。

托盘图标悬停文本会显示：

```text
噜噜今天已经陪伴：xxh xxmin
```

今日陪伴时长按本地日期统计，跨午夜的时间分摊到对应日期。程序隐藏到托盘后仍继续累计，重启后会从 SQLite 恢复当天累计时长。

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
- 同名文件会自动追加序号。后台复制完成后才显示文件，并发拖入同名文件会分别保留。通过托盘退出时会等候正在进行的复制完成。
- 中转站文件夹可在设置面板里自定义。

默认中转站位置：

```text
%LOCALAPPDATA%\LuluPet\data\Transit
```

## 托盘和设置

托盘菜单提供：

- `显示` / `隐藏`
- `切换角色` 可选噜噜或噜妹
- `设置`
- `教程`
- `点击穿透`
- `散步模式`
- `开机启动`
- `退出`

`设置` 和 `教程` 都会以桌宠右侧的气泡面板显示。设置立即生效，连续拖动滑块时合并写盘，停止操作约 250 毫秒后保存到 `settings.json`。

- `appearance.character` 保存 `lulu` 或 `lumei`，旧配置默认使用噜噜
- `appearance.scale`：宠物缩放，范围 `0.3` 到 `1.5`
- `appearance.opacity`：透明度，范围 `0.35` 到 `1.0`
- `audio.volume`：预留音量设置，当前没有音频播放逻辑
- `interaction.clickThrough`：点击穿透开关
- `interaction.walkMode`：是否自动散步，不影响手动散步或提醒绕屏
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
  LuluPet.App/           WPF 窗口、输入、提醒、面板、托盘与存储协调
    Controls/            PetSprite、气泡和按需创建的工具面板
    Services/            图片缓存、移动、剪切板、中转站、屏幕边界
  LuluPet.Core/          动作曲线、状态机、配置、提醒、文件与 SQLite 持久化
  LuluPet.Win32/         Windows 窗口样式、剪切板消息和开机启动
    Composition/         DirectComposition 原生渲染与 C# 调用
assets/
  pet/                   每个角色各有八张主图和两张局部表情图
  ui/                    气泡和按钮图片
  icons/                 exe 和托盘图标
  dialogues/             随机对白
tests/LuluPet.Core.Tests/  Core 层回归测试
tools/                   图片检查、预览、Windows 冒烟测试、测量和打包脚本
docs/
  animation-preview/     当前动作预览与图片说明
  animation-review/      上一版序列帧的历史对照
  PLAN*.md               已实施阶段的历史计划
  acceptance/            各阶段静态验收和发布检查记录
  releases/              各版本发布说明
```

### 动画与窗口移动

`PetStateMachine` 管理待机、散步和睡眠。交互由 `MainWindow.Behavior.cs` 临时播放，按实际动作时长结束。`PetMotion` 按时间计算身体、腿部、眨眼、咀嚼和睡眠鼻泡的变换。眨眼时上下眼睑先遮住眼珠，再露出闭眼弧线。行走时双腿交替抬起，支撑脚保持在基线上。睡觉时鼻泡的接触点跟随口鼻部。

| 动作 | 周期 | 每周期采样数 |
|---|---:|---:|
| 待机 | 3.5 秒 | 210 |
| 行走 | 1 秒 | 60 |
| 睡觉 | 3 秒 | 180 |
| 进食、挥手 | 2.5 秒 | 150 |
| 落地 | 1.5 秒 | 90 |
| 摸头、戳肚子、抱抱、伸懒腰、哈欠、左顾右盼、蹦跳、打盹 | 各 2 秒 | 各 120 |
| 开心、拖拽、生气、惊讶 | 各 2 秒 | 各 120 |

- `PetSprite` 优先使用 [DirectComposition 窗口目标](https://learn.microsoft.com/en-us/windows/win32/api/dcomp/nf-dcomp-idcompositiondevice-createtargetforhwnd)，把每秒 60 个采样点构成的[循环动画](https://learn.microsoft.com/en-us/windows/win32/api/dcompanimation/nf-dcompanimation-idcompositionanimation-addrepeat)交给系统合成器。实际显示帧率取决于设备和刷新率。
- 优先使用硬件设备，创建失败后尝试 WARP 软件设备。收到重绘消息时[检查设备状态](https://learn.microsoft.com/en-us/windows/win32/api/dcomp/nf-dcomp-idcompositiondevice-checkdevicestate)。原生组件缺失、设备丢失或渲染失败时，自动切换到 WPF，按经过时间取样。设置环境变量 `LULUPET_RENDERER=wpf` 可单独验证兼容路径。
- `PetTextureStore` 按需加载当前和上一动作，切换角色时丢弃上一只的主图。隐藏时清理上一动作，释放合成场景，暂停动画和窗口移动。局部表情图损坏时仍显示主体动作。
- `PetMovementController` 仅在散步和绕屏时逐帧推进窗口位置。切换显示器或 DPI 后重新计算边界。拖动可以跨屏，并保留左侧、上方副屏的负坐标。提醒时从当前屏幕最近的边缘起步，转角保留剩余步长。
- 行为和提醒分别按下一次到期时间唤醒。默认关闭自动散步时，待机 45 秒后才首次尝试入睡。打开提醒面板时才每秒更新倒计时。
- 剪切板优先监听系统事件，注册失败时才轮询。中转站在后台扫描和复制文件。设置和剪切板历史各自合并待写的快照，SQLite 事件按顺序在后台写入，退出前等待队列完成。

### 资源与性能

基准为提交 `1a9fce8`，按打包的运行资源字节计数，排除噜妹的野餐参考图。像素量按每像素 4 字节估算。旧版按默认缩放和 100% DPI 下的 432 张 300 × 300 图片计算，新版按缓存中两组最大的动作原图和眼睑蒙版计算。

| 指标 | 原版 | 当前代码 |
|---|---:|---:|
| `assets/` 中的运行资源 | 50,105,131 字节 | 2,239,881 字节 |
| 角色 PNG | 432 张，49,887,138 字节 | 20 张，2,013,443 字节 |
| 待机启动要解码的角色 PNG | 432 张 | 2 张 |
| 缓存像素数据估算 | 148.32 MiB | 最多约 2.16 MiB |

像素估算不含 WPF、运行时、格式转换、上传缓冲或显存。运行资源体积与完整安装体积、解码 CPU 时间与整进程 CPU 占用分别测量。用已有 Pillow 环境从仓库根目录执行以下命令，可检查透明度、轮廓、基线、绿边和表情位置，并对比相同机器上从内存解码原图的 CPU 时间中位数。对比命令需要本地存在基准提交。

```bash
python3 tools/check_pet_frames.py --report /tmp/lulupet-frames.json
python3 -m unittest discover -s tools
python3 tools/measure_pet_assets.py --repeats 7
```

在 Windows 上手动运行 `build-windows` 工作流并勾选 `compare_performance`，会在同一台托管运行器上依次启动基准版、新版独立包和精简包。每次预热 4 秒，保持默认待机 20 秒，记录单核归一化 CPU、私有字节和工作集的中位数、峰值工作集、解压后文件字节数。结果按实际渲染路径标记，写入运行摘要及构建产物 `idle-metrics.json`。硬件合成和 WPF 兼容路径需要在对应的 Windows 环境分别核对。

只读采样当前 Windows 上已运行的 LuluPet 时，可将下例中的进程号换成实际值。要在本地报告中包含渲染路径，可在启动应用前设置环境变量 `LULUPET_DIAGNOSTICS=1`。

```powershell
./tools/measure-windows.ps1 -ProcessId 1234 -Seconds 30
```

## 下载和运行

下载 Windows x64 构建后，完整解压再运行 `LuluPet.exe`，保留同目录的 `Assets/`、`settings.json` 和 `LuluPet.Composition.dll`。首次启动后，桌面会显示噜噜，托盘区域会出现 LuluPet 图标。

| 新构建的发布包 | 适用环境 |
|---|---|
| `LuluPet-win-x64-v版本号.zip` | 自带 .NET 运行时 |
| `LuluPet-win-x64-v版本号-lite.zip` | 复用已安装的 .NET 8 Desktop Runtime x64，节省安装空间 |

Actions 构建产物名为 `LuluPet-win-x64-ci-<run-number>`。已发布的旧版本以其 Release 附件为准。

## 开发和构建

应用使用 C#、.NET 8、WPF、Win32 和 SQLite，Windows 发布流程见 [build-windows.yml](.github/workflows/build-windows.yml)。原生渲染组件使用 Visual Studio 的 x64 C++ 工具和 Windows SDK，普通 WPF 开发可省略该组件。Windows 构建和渲染自检命令如下。

```powershell
./tools/build-composition.cmd
dotnet restore
dotnet test --configuration Release --no-restore
dotnet run --project tools/LuluPet.WindowsCheck -c Release
dotnet publish src/LuluPet.App/LuluPet.App.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true -o publish/standalone
```

`LuluPet.WindowsCheck` 先检查原生组件导出，再用 WPF 和 WARP 测试两只角色各 18 个动作、缩放、镜像、隐藏与恢复，同时检查 WPF 绘制结果是否含角色和透明区域。无桌面合成目标时会标明跳过 WARP。正式打包检查两种压缩包中的文件，资源目录和精简版解压后文件总量均限制在 5,010,513 字节以内。实际播放、点击、跨屏拖动和托盘行为仍需在 Windows 上验收。

修改动作后从仓库根目录运行以下命令，更新预览数据并生成可独立打开的 `publish/LuluPet-preview.html`。预览工具只依赖 .NET 8 基础库。

```bash
dotnet run --project tools/LuluPet.MotionPreview
```

已有依赖还原产物时，本地优先执行以下检查。

```bash
dotnet test tests/LuluPet.Core.Tests/LuluPet.Core.Tests.csproj --no-restore
git diff --check
```

测试验证须看到实际执行的测试数量和结果。缺少 `obj/project.assets.json` 时，某些 SDK 的 `dotnet test --no-restore` 可能空跑并返回成功。Ubuntu 缺少 Windows Desktop 构建目标时，完整 WPF 构建交给 Windows CI。不要为本地验证安装或升级 SDK、workload 或依赖。

## 发布和回滚

`main` push、PR、手动触发都会运行 Windows build workflow。推送新的 `v*` 标签时，工作流会创建 GitHub Release 并上传两个包及其校验文件。

- `LuluPet-win-x64-v版本号.zip`
- `LuluPet-win-x64-v版本号.zip.sha256.txt`
- `LuluPet-win-x64-v版本号-lite.zip`
- `LuluPet-win-x64-v版本号-lite.zip.sha256.txt`

GitHub Release 页面还会自动提供该 tag 对应的 Source code zip/tar.gz。

标签构建会要求该标签内已经包含非空的 `docs/releases/<tag>.md`；缺失时会在构建早期失败，不会使用通用正文。已存在的 GitHub Release 也会使标签构建失败，避免覆盖已发布版本。发布包根目录还会包含 `release-metadata.json`，记录 tag、完整 commit SHA、构建时间和目标运行时，便于把 Release、校验文件与构建源码一一对应。

发布前先完成代码、测试、README、`docs/releases/<tag>.md` 和 `docs/acceptance/` 中的验收记录，并确认 `main` 的 Windows CI 通过、工作区无未提交改动。再将下例中的版本号替换为尚未存在的新版本号：

```bash
git tag vX.Y.Z
git push origin vX.Y.Z
```

远端已存在的标签不要重复创建或移动。历次更新见[发布说明](docs/releases/)。

回滚策略：

- 代码回滚：`git revert <bad-commit>`，重新等待 CI 通过。
- Release 回滚：标注或移除异常 Release，并把上一个稳定版本作为推荐下载。
- 数据回滚：关闭 LuluPet，备份或恢复 `%LOCALAPPDATA%\LuluPet\data\lulupet.db`，再运行上一个稳定 exe。
