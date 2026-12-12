# 噜噜的图片和修饰提示词

图片由内置 ImageGen 根据项目原图做透明背景修饰。角色保留金黄色身体、橙色短裤、头顶带梗的小橘子、圆耳朵、大口鼻部和深色眼睛。主要改动是减少轮廓锯齿和边缘杂色，整理高光、柔和阴影和眼睛的反光。

## 图片来源和输出

参考图取自提交 `1a9fce8` 的 `assets/pet/<动作名>/lulu_<动作名>_0001.png`。先修整待机图，再用它作为其他动作的光影和材质参考。闭眼和咀嚼取自同一张进食表情变体。角色按原画布等比缩放、对齐脚底并保留透明边距。

以下提示词集保留待机图的原始提示词，其他动作按共同约束和差异整理，方便后续复用。输出文件都在 [assets/pet](../../assets/pet/)。

### 待机图的原始提示词

```text
Use case: identity-preserve. Image 1 is the edit target, a transparent 512x512 PNG animation sprite of LuluPet. Perform a faithful, very restrained restoration and polish of this exact sprite, not a redesign or new drawing. Preserve the same exact silhouette, full-body frontal neutral pose, proportions, expression, face, size, framing and attachment placement at the top. Preserve the tiny stem and soft orange on its head, exactly two small rounded upright ears, dark blue-black shiny eyes with white sclera and a single main glint each, extremely big smooth golden orange rounded muzzle WITHOUT nostrils, tiny thin gently smiling mouth line, little hands at the sides, yellow body and legs and simple orange shorts. Keep the exact same golden yellow / warm orange soft 3D vinyl toy shading and colors. ONLY enhance clarity: clean the rough halo and jagged edge pixels on the alpha cutout, smooth the existing gradients, refine soft ambient occlusion at contact edges, ensure crisp eye highlights and subtle satin reflections. No decorations, no added nostrils, nose, cheek marks, eyebrows, hair, eyelashes, extra fingers or toes, clothes seams, embellishments, blush, outlines or textures. No shadow on the ground. Exact square composition, matching input extents: subject centered at x=50%, left/right extents 25% to 75%, from y=10.5% to 90.6%, keep transparent padding and fully visible stem and feet. Supply ONE completely isolated character, genuine transparent alpha, no background or checkerboard, no text, no props, no watermark.
```

### 其他动作的提示词集

以对应动作首帧为编辑对象，保持这个动作的表情、姿势、比例、构图和道具。用修饰后的待机图统一色调、材质与灯光。只细化半透明边缘、圆润渐变、接触阴影和高光。保持头顶小橘子和果梗、两只圆耳、金黄色身体、大而圆的口鼻部和橙色短裤。保留原动作的眉眼与嘴型。不要增加鼻孔、腮红、毛发、饰物或服装细节。方形透明画布，角色完整，无文字、水印、背景或地面阴影。

| 输出 | 动作约束 |
|---|---|
| [idle.png](../../assets/pet/idle.png) | 正面站立，双手自然下垂，轻微微笑。 |
| [walk.png](../../assets/pet/walk.png) | 保留向右行走的视角、转头和前后摆臂方向，两脚分开。 |
| [happy.png](../../assets/pet/happy.png) | 正面举起两臂，张嘴笑，保留原有眼神。 |
| [surprised.png](../../assets/pet/surprised.png) | 略抬双手，睁大眼睛，保留小圆嘴。 |
| [drag.png](../../assets/pet/drag.png) | 保留歪头、低垂手臂和有些委屈的眉眼与嘴角。 |
| [angry.png](../../assets/pet/angry.png) | 双手叉腰，眼神收紧、嘴角下压，保留两脚站距。 |
| [sleep.png](../../assets/pet/sleep.png) | 向左侧卧，闭眼，手臂垫在头部下面。鼻泡由程序单独绘制。 |
| [eat.png](../../assets/pet/eat.png) | 双手捧着原图里的橘瓣，睁眼微笑，保留分瓣纹理。 |
| [blink.png](../../assets/pet/blink.png) 和 [chew.png](../../assets/pet/chew.png) | 以修好的进食图为底图，只把两眼改为自然闭合的弧线，嘴微张、轻轻咀嚼。保持橘瓣、手部、头部和光影固定。 |

主图均为 512 × 512 RGBA。闭眼局部图为 176 × 60，左上角坐标为 (168, 131)。咀嚼局部图为 72 × 32，左上角坐标为 (220, 244)。可在[动作预览页](index.html)中用深色与浅色背景检查边缘和衔接。
