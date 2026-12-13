# 噜噜和噜妹的图片与修饰提示词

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
| [drag.png](../../assets/pet/drag.png) | 去掉眉毛，保留歪头、低垂手臂和委屈的波浪嘴。 |
| [angry.png](../../assets/pet/angry.png) | 双手叉腰，眼神收紧、嘴角下压，保留两脚站距。 |
| [sleep.png](../../assets/pet/sleep.png) | 向左侧卧，闭眼，手臂垫在头部下面。鼻泡由程序单独绘制。 |
| [eat.png](../../assets/pet/eat.png) | 双手捧着原图里的橘瓣，睁眼微笑，保留分瓣纹理。 |
| [blink.png](../../assets/pet/blink.png) 和 [chew.png](../../assets/pet/chew.png) | 以修好的进食图为底图，只把两眼改为自然闭合的弧线，嘴微张、轻轻咀嚼。保持橘瓣、手部、头部和光影固定。 |

主图均为 512 × 512 RGBA。噜噜的闭眼局部图为 176 × 60，左上角坐标为 (168, 131)。咀嚼局部图为 72 × 32，左上角坐标为 (220, 244)。可在[动作预览页](index.html)中用深色与浅色背景检查边缘和衔接。

## 噜妹与新版拖拽动作

噜妹参考[野餐照片右侧的角色](../../assets/pet/lumei/1797155675961_d.png)。这张参考图只用于设计，发布包和单文件预览只包含运行时贴图。内置 ImageGen 先生成正面站姿，再以站姿为参考绘制各个姿态。保留亮黑圆眼、白色荷叶帽、橘子小芽、绣花上衣、奶白蓬蓬裤和雏菊凉鞋。开心动作采用短圆手和小笑嘴。

[噜妹目录](../../assets/pet/lumei/)包含八张主图及独立的眨眼、咀嚼贴图。站姿按 430 像素高导出，鞋底对齐画布第 464 行。闭眼图的左上角为 (169, 141)，嘴部为 (221, 224)，腿部从裤脚附近的第 397 行开始摆动。睡姿按 420 像素宽导出。

### 站姿提示词

```text
Extract and faithfully recreate ONLY the little yellow character on the RIGHT in this picnic reference as a single high quality transparent desktop pet sprite. Rotate her upright standing straight, front facing orthographic view, arms slightly out to sides, tiny feet apart, same short baby proportions. Match the right character's silhouette, gentle picnic pastel colors and soft warm matte flocked collectible toy finish. Oversized round golden butter yellow head wider than body, two tiny round ears, large sweet round glossy nearly black eyes with tiny white glints and very narrow white rim, NO blue irises, no eyebrows. Large softly rounded smooth warm apricot muzzle blends into cheeks, tiny delicate curved closed smile, no nostrils. Ivory ruffled scallop bonnet around face, orange with white ring and green two leaves on top. Tiny pale blush pink top with white round collar, tiny pink bow and embroidered peach flowers, fine ruffled hem, fluffy cream bloomer shorts with lace elastic frills and tiny yellow feet in pastel pink and ivory sandals with tiny daisy. Hands empty. Keep her plump little toddler body and short arms just as pictured. Head including sprout is 58% height. Cozy soft diffused studio light, polished 3D, crisp edges. Full body centered on transparent square with margin. No scene, no blanket, no shadow, no other character, no fruit in hands, no words.
```

### 动作提示词

开心图在初稿和站姿的基础上缩短了手臂，缩小了嘴型。其他动作沿用相同的角色描述，按动作切换姿态和道具。以下为开心图、行走图和局部表情原图的提示词。

```text
Edit image 1 for a joyful hug pose. Replace BOTH long thin outstretched arms with the exact same short chubby rounded mitten-like paws as image 2, raised and angled up in a happy little V, reaching out past the sides of the head a little. Cute tiny round paddle paws, NO individual human fingers. Smile open mouth with a tiny pink tongue, a little smaller smile. Keep all other design, eye positions, outfit, framing, body, face, texture and shape identical. Full body complete with sandals and sprout. No ground or shadow. Transparent.

Edit this exact transparent desktop pet sprite. Walking toward viewer, feet parallel flat level and apart, one little arm swung forward and other back, head slightly turned toward screen right, sweet closed smile. Preserve precise character identity, proportions, size, all details of this pink floral top and ivory shorts and sandals, bonnet, sprout orange, texture, soft light, perfectly smooth golden muzzle without nostrils. Full body including shoes and sprout with clear transparent margins, nothing clipped, one isolated sprite, no background, no ground shadow, no text.

Edit this exact transparent desktop pet sprite. Exactly same upright idle pose and position, only close both eyes into two curved thin brown lines, tiny open smiling mouth showing a little pink tongue. No hands near face. Preserve precise character identity, proportions, size, all details of this pink floral top and ivory shorts and sandals, bonnet, sprout orange, texture, soft light, perfectly smooth golden muzzle without nostrils. Full body including shoes and sprout with clear transparent margins, nothing clipped, one isolated sprite, no background, no ground shadow, no text.
```

噜噜拖拽图的修改提示词如下。

```text
Precise minimal restoration. Erase ONLY the two tiny brown eyebrow lines above the eyes and fill those pixels with smooth matching golden forehead skin. NO eyebrows left. Preserve every other pixel as closely as possible including the tilted head, wiggly mouth, ears, eyes, hanging arms, body and feet, orange, orange shorts, soft shading, exact framing, transparent background. One full body sprite. No ground or shadow.
```
