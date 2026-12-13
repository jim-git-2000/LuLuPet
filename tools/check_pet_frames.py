#!/usr/bin/env python3
"""检查运行时 PNG 图层。也可指定旧序列目录检查历史帧和循环接缝。"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageStat

ACTIONS = ('idle', 'walk', 'sleep', 'happy', 'eat', 'drag', 'angry', 'surprised')


OVERLAYS = {'blink': ((176, 60), (168, 131), ('idle', 'eat', 'surprised')),
            'chew': ((72, 32), (220, 244), ('eat',))}


def inspect_sprites(root):
    report, errors, masks = {}, [], {}
    names = (*ACTIONS, *OVERLAYS, *(f'lumei/{action}' for action in (*ACTIONS, *OVERLAYS)))
    for name in names:
        girl = name.startswith('lumei/')
        action = name.split('/')[-1]
        path = root / f'{name}.png'
        expected = OVERLAYS[action][0] if action in OVERLAYS else (512, 512)
        try:
            with Image.open(path) as frame:
                if frame.mode != 'RGBA' or frame.size != expected:
                    errors.append(f'{name}: 必须是 {expected[0]}x{expected[1]} RGBA')
                    continue
                alpha = frame.getchannel('A')
                masks[name] = alpha
                bounds = alpha.point(lambda a: 255 if a >= 32 else 0).getbbox()
                # Allow the green sprout and the tiny embroidered leaves inside the blouse.
                sprout = (100, 214, 180, 263) if action == 'sleep' else (200, 24, 340, 80)
                green = sum(1 for i, (r, g, b, a) in enumerate(frame.getdata())
                            if a >= 32 and g > r + 20 and g > b + 20 and not
                            (girl and ((sprout[0] <= i % 512 <= sprout[2] and sprout[1] <= i // 512 <= sprout[3])
                            or (action in ACTIONS and 235 <= i % 512 <= 278 and 303 <= i // 512 <= 335 and a == 255))))
        except (OSError, ValueError) as error:
            errors.append(f'{name}: 读取失败 {error}')
            continue
        if not bounds or alpha.getextrema()[0] != 0:
            errors.append(f'{name}: 缺少内容或透明背景')
        elif action in ACTIONS:
            top_ok = 30 <= bounds[1] <= 34 if girl else bounds[1] == 54
            if bounds[3] != 464 or (action != 'sleep' and not top_ok):
                errors.append(f'{name}: 角色顶点或脚底基线不匹配')
            if bounds[0] < 8 or bounds[2] > 504:
                errors.append(f'{name}: 角色靠近边缘')
        if green:
            errors.append(f'{name}: 仍含绿幕残留')
        report[name] = {'size': expected, 'bounds': bounds, 'bytes': path.stat().st_size,
                        'green_pixels': green}
    for name, (_, _, parents) in OVERLAYS.items():
        for parent in (*parents, *(f'lumei/{p}' for p in parents)):
            x, y = OVERLAYS[name][1]
            if parent.startswith('lumei/'):
                x, y = (169, 141) if name == 'blink' else (221, 224)
            overlay = f'lumei/{name}' if parent.startswith('lumei/') else name
            if overlay not in masks or parent not in masks:
                continue
            mask, base = masks[overlay], masks[parent]
            if any(mask.getpixel((i, j)) > 10 and base.getpixel((x+i, y+j)) < 192
                   for i in range(mask.width) for j in range(mask.height)):
                errors.append(f'{overlay}: 表情超出 {parent} 的轮廓')
    expected_files = {root / f'{name}.png' for name in names}
    if set(root.rglob('*.png')) - expected_files - {root / 'lumei' / '1797155675961_d.png'}:
        errors.append('目录中存在多余的 PNG')
    return report, errors


def inspect(root):
    if any(root.glob('*.png')):
        return inspect_sprites(root)
    return inspect_sequences(root)


def inspect_sequences(root):
    report = {}
    errors = []
    manifest_path = root / 'animations.json'
    manifest = json.loads(manifest_path.read_text(encoding='utf-8')) if manifest_path.exists() else None
    for action in ACTIONS:
        files = sorted((root / action).glob('*.png'))
        if not files:
            errors.append(f'{action}: 缺少动画帧')
            continue
        frames, records = [], []
        for number, path in enumerate(files, 1):
            with Image.open(path) as source:
                if source.size != (512, 512) or source.mode != 'RGBA':
                    errors.append(f'{path}: 必须是 512x512 RGBA')
                frame = source.convert('RGBA')
            if path.name != f'lulu_{action}_{number:04d}.png':
                errors.append(f'{path}: 帧编号不连续')
            alpha = frame.getchannel('A')
            box = alpha.point(lambda value: 255 if value >= 32 else 0).getbbox()
            if not box or min(alpha.getextrema()) != 0:
                errors.append(f'{path}: 必须包含角色和透明背景')
            elif min(box[:2]) < 8 or max(box[2:]) > 504:
                errors.append(f'{path}: 角色靠近画布边缘，可能被裁切')
            green = sum(1 for r, g, b, a in frame.getdata()
                        if a >= 32 and g > r + 20 and g > b + 20)
            # 在同一背景上比较，避免透明像素的隐藏 RGB 干扰统计。
            flattened = Image.new('RGB', frame.size, '#dad7e1')
            flattened.paste(frame, mask=alpha)
            frames.append(flattened)
            records.append({'frame': path.name, 'bounds': box, 'green_pixels': green})
        for i, current in enumerate(frames):
            difference = ImageChops.difference(current, frames[i - 1])
            records[i]['difference_from_previous'] = round(sum(ImageStat.Stat(difference).mean) / 3, 4)
        changes = sorted(row['difference_from_previous'] for row in records)
        report[action] = {'count': len(files), 'max_difference': max(changes),
                          'median_difference': changes[len(changes) // 2],
                          'loop_difference': records[0]['difference_from_previous'],
                          'green_pixels': sum(row['green_pixels'] for row in records),
                          'frames': records}
        if manifest:
            if len(files) != manifest['counts'].get(action):
                errors.append(f'{action}: 帧数与 animations.json 不一致')
            if report[action]['green_pixels']:
                errors.append(f'{action}: 修整帧仍含绿幕残留')
            # 该阈值用于此套轻动作素材，其他动作库应重新审定。
            if report[action]['max_difference'] > 1.5:
                errors.append(f'{action}: 相邻帧或循环接缝存在较大突变')
    return report, errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=Path(__file__).resolve().parents[1] / 'assets/pet')
    parser.add_argument('--report', type=Path)
    args = parser.parse_args()
    report, errors = inspect(args.root)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps({'actions': report, 'errors': errors}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    for action, entry in report.items():
        if 'bytes' in entry:
            print(f"{action}: {entry['size']}，范围 {entry['bounds']}，"
                  f"{entry['bytes']} 字节，绿边像素 {entry['green_pixels']}")
            continue
        print(f"{action}: {entry['count']} 帧，最大帧差 {entry['max_difference']:.3f}，"
              f"循环帧差 {entry['loop_difference']:.3f}，绿边像素 {entry['green_pixels']}")
    for error in errors:
        print(error)
    raise SystemExit(bool(errors))


if __name__ == '__main__':
    main()
