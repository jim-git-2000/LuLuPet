#!/usr/bin/env python3
"""在同一台机器上对比两版素材的字节数与 PNG 解码 CPU 时间。"""
import argparse
from io import BytesIO
import json
from pathlib import Path
from statistics import median
import subprocess
from time import process_time_ns
from zipfile import ZipFile

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]


def baseline(revision):
    data = subprocess.check_output(
        ['git', 'archive', '--format=zip', '-0', revision, 'assets/'], cwd=ROOT)
    with ZipFile(BytesIO(data)) as archive:
        return {p: archive.read(p) for p in archive.namelist() if not p.endswith('/')}


def decode(images):
    start = process_time_ns()
    for encoded in images:
        with Image.open(BytesIO(encoded)) as image:
            image.load()
    return (process_time_ns() - start) / 1e6


def measure(assets, startup, repeats):
    pngs = {p: data for p, data in assets.items() if p.startswith('assets/pet/') and p.endswith('.png')}
    samples = [pngs[p] for p in startup] if startup else list(pngs.values())
    if not samples:
        raise ValueError('未找到宠物图片')
    decode(samples)
    return {
        'asset_bytes': sum(map(len, assets.values())),
        'pet_png_bytes': sum(map(len, pngs.values())),
        'pet_png_count': len(pngs),
        'startup_png_count': len(samples),
        'median_decode_cpu_ms': round(median(decode(samples) for _ in range(repeats)), 3)
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--baseline', default='1a9fce8')
    parser.add_argument('--repeats', type=int, default=5)
    args = parser.parse_args()
    if args.repeats < 1:
        parser.error('重复次数至少为 1')
    old = baseline(args.baseline)
    new = {p.relative_to(ROOT).as_posix(): p.read_bytes() for p in (ROOT / 'assets').rglob('*') if p.is_file() and p.name != '1797155675961_d.png'}
    before = measure(old, None, args.repeats)
    after = measure(new, ['assets/pet/idle.png', 'assets/pet/blink.png'], args.repeats)
    print(json.dumps({
        'baseline': args.baseline,
        'repeats': args.repeats,
        'scope': 'Pillow 从内存解码启动所需原图，不含磁盘、缩放、WPF、GPU 或进程常驻开销',
        'old': before,
        'new': after,
        'asset_ratio': round(before['asset_bytes'] / after['asset_bytes'], 2),
        'decode_cpu_ratio': round(before['median_decode_cpu_ms'] / after['median_decode_cpu_ms'], 2)
    }, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
