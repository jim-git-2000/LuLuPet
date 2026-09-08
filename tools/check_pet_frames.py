#!/usr/bin/env python3
"""检查运行时 PNG 帧，输出含循环接缝的逐帧质量报告；仅需 Pillow。"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageStat

ACTIONS = ('idle', 'walk', 'sleep', 'happy', 'eat', 'drag', 'angry', 'surprised')


def inspect(root):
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
        print(f"{action}: {entry['count']} 帧，最大帧差 {entry['max_difference']:.3f}，"
              f"循环帧差 {entry['loop_difference']:.3f}，绿边像素 {entry['green_pixels']}")
    for error in errors:
        print(error)
    raise SystemExit(bool(errors))


if __name__ == '__main__':
    main()
