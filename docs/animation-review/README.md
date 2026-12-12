# 动画修整说明

> 本页记录提交 `1a9fce8` 使用的序列帧方案。旧工具需配合该版本的素材目录使用。当前分层动画见[动作预览](../animation-preview/index.html)和[项目说明](../../README.md)。

本轮将 8 组、174 张旧帧重建为 432 张透明 PNG，运行时统一为 24 fps。原造型、配色和软胶质感来自现有原画，生成过程使用 Python 和 Pillow，不依赖运行时图像处理。

## 修整内容

- 清理绿幕色溢出和孤立边缘噪点，使用预乘 Alpha 重采样，减少透明边缘的杂色。
- 母版统一等比缩放、居中和脚底基线，不根据每个运动姿势的包围盒反复改变角色尺寸。
- 待机采用固定母版，局部处理眨眼和呼吸；睡觉保持原侧卧造型，身体轻微起伏，鼻泡随同一呼吸相位变大、缩小。
- 开心采用举手姿势轻跳；拖拽绕头顶附近摆动；生气采用叉腰晃动；惊讶采用张嘴姿势轻微抬身。各动作保持固定脸型。
- 进食只替换嘴部和眼部局部表情，固定手、食物和身体的位置。
- 行走从双脚着地的清晰姿势生成连续左右步态，固定头部造型，不使用两张脚部图像的透明叠加。
- 周期函数在完整循环上均匀采样，末帧不重复首帧，避免循环时多停一拍。
- WPF 继续等比显示，缩放采样改为 `HighQuality`。缓存按宠物显示大小和当前 DPI 解码，上限为素材原始 512 像素；缩放或 DPI 改变时，访问到的缓存帧会按新尺寸重建。

统一画布为 `512×512`，参考脚底坐标为 `(256, 464)`。呼吸时脚底固定；轻跳、抬身和悬挂摆动允许有意离开基线。不是所有动作、所有像素都被强制锁在同一位置。

睡觉鼻泡采用半透明淡蓝紫泡体、浅色边缘和白色高光，半径在 13–31 像素之间连续变化。泡体向脸外扩展，接触点跟随口鼻处的呼吸位移；保持原有 72 帧、24 fps、3 秒周期，不使用随机位置或闪现效果。

## 检查与预览

- [离线对照页](index.html)：修整前后动画、深浅背景切换、全部帧总览。
- [逐帧质量报告](quality-report.json)：包括从最后一帧到第一帧的差异。
- `assets/pet/animations.json`：生成帧数、帧率、基线和所用母版的 SHA-256。该文件记录生成契约；WPF 帧率由 `MainWindow.InitializeAnimation` 设置。

预览使用 300 像素 WebP，帧总览使用 JPEG；运行时素材是无损 PNG。质量指标来自 PNG，未从压缩预览计算。

```bash
python3 tools/check_pet_frames.py
python3 -m unittest discover -s tools
git diff --check
```

检查器验证每帧的大小、RGBA、透明背景、连续编号、裁切边距，并在存在生成清单时检查帧数、绿边和最大相邻帧差。帧差是在固定背景上计算的全画布 RGB 平均绝对差，量纲为 0–255；当前轻动作素材阈值为 1.5。阈值包含循环接缝。

更高帧率和动作幅度调整都会降低相邻帧差；这个指标不能单独证明动画自然，也不能用于宣称主观流畅度提高了某个百分比。

新增 `PetAnimationAssetTests` 供 Windows CI 检查全部 PNG 的文件名、帧数、尺寸和 RGBA 文件头。本地 `dotnet test --no-restore` 未执行测试；显式构建返回 `NETSDK1004`，缺少 `project.assets.json`，不能将测试命令的空构建成功视为测试通过。未安装依赖或执行还原。

仍需 Windows 验收：实际帧率、动作切换、不同宠物缩放和 DPI、启动耗时及内存占用。默认 300 像素显示大小、100% DPI 时，432 张解码帧约占 148 MiB 像素内存；全部按 512 像素解码时约为 432 MiB。尚未测量 Windows 实际进程工作集。

## 重建

修整前素材在 Git 提交 `ffce64111fed68e0035d57874e9af3aa34f8720a`。不能把已修整的帧再次当作原画输入，否则会累积重采样损耗。

以下命令只写入临时目录，需要已有 Pillow 环境：

```bash
mkdir -p /tmp/lulupet-original
git archive ffce64111fed68e0035d57874e9af3aa34f8720a assets/pet | tar -x -C /tmp/lulupet-original
python3 tools/rebuild_pet_frames.py --source /tmp/lulupet-original/assets/pet --output /tmp/lulupet-rebuilt
python3 tools/check_pet_frames.py --root /tmp/lulupet-rebuilt
python3 tools/preview_pet_frames.py --before /tmp/lulupet-original/assets/pet --after /tmp/lulupet-rebuilt --output /tmp/lulupet-preview
```

输出目录必须没有旧 PNG；检查通过后再替换 `assets/pet/`。调整帧数或帧率时，同时更新生成清单、WPF 播放配置、README 和对照页。
