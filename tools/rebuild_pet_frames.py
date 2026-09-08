#!/usr/bin/env python3
"""从原画重建稳定循环；仅需 Pillow，仅离线生成时使用。"""
import argparse
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

FPS = 24
COUNTS = {'idle': 84, 'walk': 24, 'sleep': 72, 'happy': 48,
          'eat': 60, 'drag': 48, 'angry': 48, 'surprised': 48}


def clean(frame):
    alpha = frame.getchannel('A')
    # 开运算移除孤立的抠图噪点，再收缩不足一个像素，保留抗锯齿。
    opened = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    inner = opened.filter(ImageFilter.MinFilter(3))
    alpha = ImageChops.blend(opened, inner, .8).filter(ImageFilter.GaussianBlur(.45))
    nearby = frame.convert('RGBa').filter(ImageFilter.GaussianBlur(2)).convert('RGBA')
    pixels = []
    for (r, g, b, _), (nr, ng, nb, _), a, inside in zip(frame.getdata(), nearby.getdata(), alpha.getdata(), inner.getdata()):
        if a < 8:
            pixels.append((0, 0, 0, 0))
            continue
        if inside < 200:
            weight = (200 - inside) / 200
            r, g, b = (round(old * (1 - weight) + new * weight)
                       for old, new in zip((r, g, b), (nr, ng, nb)))
        if g > r - 4 and g > b + 24:
            g = min(g, round(r * .86))
        pixels.append((r, g, b, a))
    result = Image.new('RGBA', frame.size)
    result.putdata(pixels)
    return result


def normalize(frame, action):
    frame = clean(frame)
    left, top, right, bottom = frame.getchannel('A').point(lambda a: 255 if a >= 32 else 0).getbbox()
    # 单一等比缩放保留头身比例；脚底锚点统一为 464。
    scale = 420 / (right - left) if action == 'sleep' else 410 / (bottom - top)
    if action == 'walk':
        scale = 410 / 420  # 整组保持相同尺度，不让步态的包围盒改变角色大小。
    center = (left + right) / 2
    return frame.convert('RGBa').transform(
        (512, 512), Image.Transform.AFFINE,
        (1 / scale, 0, center - 256 / scale, 0, 1 / scale, bottom - 464 / scale),
        Image.Resampling.BICUBIC).convert('RGBA')


def patch(base, expression, box, amount):
    if amount <= 0:
        return base
    mask = Image.new('L', base.size)
    ImageDraw.Draw(mask).rounded_rectangle(box, radius=8, fill=round(255 * min(1, amount)))
    mask = mask.filter(ImageFilter.GaussianBlur(3))
    return Image.composite(expression, base, mask)


def pulse(t, center, width):
    distance = abs(t - center)
    return .5 + .5 * math.cos(math.pi * distance / width) if distance < width else 0


def breathe(frame, dy=0, dx=0, split=300, fixed=380):
    # 头部只平移，胸部承接呼吸，裤腿和脚底保持固定。
    mesh = [((0, 0, 512, split), (-dx, -dy, -dx, split-dy, 512-dx, split-dy, 512-dx, -dy)),
            ((0, split, 512, fixed), (-dx, split-dy, 0, fixed, 512, fixed, 512-dx, split-dy)),
            ((0, fixed, 512, 512), (0, fixed, 0, 512, 512, 512, 512, fixed))]
    return frame.convert('RGBa').transform(frame.size, Image.Transform.MESH, mesh, Image.Resampling.BICUBIC).convert('RGBA')


def rigid(frame, angle=0, dx=0, dy=0, pivot=(256, 300)):
    radians = math.radians(angle)
    c, s = math.cos(radians), math.sin(radians)
    px, py = pivot
    return frame.convert('RGBa').transform(frame.size, Image.Transform.AFFINE,
        (c, s, px-c*(px+dx)-s*(py+dy), -s, c, py+s*(px+dx)-c*(py+dy)),
        Image.Resampling.BICUBIC).convert('RGBA')


def finish(frame):
    # 双三次采样在低 Alpha 边缘可能产生微小色值过冲，最后再清一次绿边。
    red, green, blue, alpha = frame.split()
    spill = ImageChops.multiply(
        ImageChops.subtract(green, red).point(lambda v: 255 if v > 20 else 0),
        ImageChops.subtract(green, blue).point(lambda v: 255 if v > 20 else 0))
    return Image.merge('RGBA', (red, Image.composite(red, green, spill), blue, alpha))


def sleep_bubble(frame, phase):
    # 鼻泡与身体共用呼吸相位；固定接触点，膨胀时向脸外扩展。
    breath = math.sin(phase)
    radius = 13 + 9 * (1 + breath)
    anchor_x = 80
    anchor_y = 382 + 1.5 * breath * (452 - 382) / (452 - 345)
    cx, cy = anchor_x - .72 * radius, anchor_y - .70 * radius
    left, top = math.floor(cx - radius - 4), math.floor(cy - radius - 4)
    size = math.ceil(2 * radius + 9)
    scale = 4
    bubble = Image.new('RGBA', (size * scale, size * scale))
    draw = ImageDraw.Draw(bubble)

    def box(x0, y0, x1, y1):
        return tuple(round(value * scale) for value in
                     (x0 - left, y0 - top, x1 - left, y1 - top))

    bounds = box(cx-radius, cy-radius, cx+radius, cy+radius)
    draw.ellipse(bounds, fill=(220, 225, 255, 48), outline=(213, 222, 251, 180), width=5)
    # 半透明玻璃质感：下缘淡紫反光，左上柔白高光。
    inset = 1.8
    draw.arc(box(cx-radius+inset, cy-radius+inset, cx+radius-inset, cy+radius-inset),
             15, 100, fill=(172, 177, 222, 150), width=4)
    inset = radius * .19
    draw.arc(box(cx-radius+inset, cy-radius+inset, cx+radius-inset, cy+radius-inset),
             200, 268, fill=(255, 255, 255, 230), width=8)
    draw.ellipse(box(cx-radius*.39, cy-radius*.52, cx-radius*.20, cy-radius*.39),
                 fill=(255, 255, 255, 205))
    bubble = bubble.convert('RGBa').resize((size, size), Image.Resampling.LANCZOS).convert('RGBA')
    result = frame.copy()
    result.alpha_composite(bubble, (left, top))
    return result


def walk_frames(load, count):
    # 从双脚着地的清晰姿势建立连续步态，避免补间产生半透明重叠的脚。
    base = load('walk', 4)
    for i in range(count):
        phase = 2*math.pi*i/count
        stride = math.sin(phase)
        def point(x, y):
            blend = max(0, min(1, (x-250)/35))
            blend = blend*blend*(3-2*blend)
            leg = max(0, min(1, (y-382)/60))
            leg = leg*leg*(3-2*leg)
            dx = 8*stride*(1-2*blend)*leg
            lift = 9*(max(0,stride)*(1-blend)+max(0,-stride)*blend)*leg
            bob = 1.2*(1-math.cos(2*phase))*max(0,min(1,(400-y)/95))
            return x-dx, y+lift+bob
        mesh=[]
        for y in range(0,512,8):
            for x in range(0,512,8):
                quad=sum((point(xx,yy) for xx,yy in ((x,y),(x,y+8),(x+8,y+8),(x+8,y))),())
                mesh.append(((x,y,x+8,y+8),quad))
        yield base.convert('RGBa').transform(base.size, Image.Transform.MESH, mesh,
                                            Image.Resampling.BICUBIC).convert('RGBA')


def build(source, destination):
    cache = {}
    sources = {}
    def load(action, number=1):
        key = f'{action}/lulu_{action}_{number:04d}.png'
        if key not in cache:
            path = source / key
            sources[key] = hashlib.sha256(path.read_bytes()).hexdigest()
            with Image.open(path) as frame:
                cache[key] = normalize(frame.convert('RGBA'), action)
        return cache[key]
    for action, count in COUNTS.items():
        folder = destination / action
        folder.mkdir(parents=True, exist_ok=True)
        # 输出目录必须为空，避免旧帧残留或重复修整造成画质损耗。
        if list(folder.glob('*.png')):
            raise ValueError(f'输出目录已有 PNG：{folder}')
        if action == 'walk':
            frames = walk_frames(load, count)
        else:
            base = load(action, {'happy': 5, 'surprised': 8}.get(action, 1))
            frames = []
            for i in range(count):
                t = i/count
                phase = 2*math.pi*t
                frame = base
                if action == 'idle':
                    blink = max(pulse(t,.29,.045), pulse(t,.79,.045))
                    frame = patch(frame, load('idle',9), (170,134,338,183), blink)
                    frame = breathe(frame, dy=1.3*math.sin(phase))
                elif action == 'sleep':
                    frame = breathe(frame, dy=1.5*math.sin(phase), split=345, fixed=452)
                    frame = sleep_bubble(frame, phase)
                elif action == 'happy':
                    frame = rigid(frame, angle=.65*math.sin(phase),
                                  dy=-7*math.sin(phase)**2, pivot=(256,430))
                elif action == 'eat':
                    chew=.5-.5*math.cos(phase*5)
                    frame = patch(frame, load('eat',5), (223,248,289,282), chew)
                    frame = patch(frame, load('eat',12), (173,137,337,182), pulse(t,.65,.15))
                    frame = breathe(frame, dy=.8*math.sin(phase))
                elif action == 'drag':
                    frame = rigid(frame, angle=2.4*math.sin(phase), pivot=(256,94))
                elif action == 'angry':
                    frame = breathe(frame, dx=1.5*math.sin(phase*3), dy=.7*math.sin(phase))
                elif action == 'surprised':
                    frame = rigid(frame, dy=-2*(1-math.cos(phase)))
                frames.append(frame)
        for i, frame in enumerate(frames, 1):
            finish(frame).save(folder / f'lulu_{action}_{i:04d}.png')
        print(f'{action}: {count} frames at {FPS} fps', flush=True)
    manifest = {'fps': FPS, 'canvas': [512,512], 'ground_anchor': [256,464],
                'counts': COUNTS, 'source_sha256': sources,
                'notes': '统一关键帧造型；呼吸固定脚底；开心轻跳、拖拽摆动、惊讶抬身保留有意位移。'}
    (destination / 'animations.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, required=True, help='修整前 assets/pet 的副本')
    parser.add_argument('--output', type=Path, required=True, help='空的输出目录')
    args = parser.parse_args()
    if args.source.resolve() == args.output.resolve():
        parser.error('输入和输出目录必须不同')
    build(args.source, args.output)


if __name__ == '__main__':
    main()
