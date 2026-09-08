#!/usr/bin/env python3
"""导出修整前后动画及可离线打开的逐帧对照页。"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw
from check_pet_frames import ACTIONS, inspect

OLD_FPS = dict(zip(ACTIONS, (8, 12, 8, 10, 10, 12, 10, 10)))
NAMES = dict(zip(ACTIONS, ('待机','行走','睡觉','开心','进食','拖拽','生气','惊讶')))


def export(root, destination, label, fps_by_action, actions=ACTIONS):
    result = {}
    for action in actions:
        frames = []
        for file in sorted((root/action).glob('*.png')):
            with Image.open(file) as frame:
                frames.append(frame.convert('RGBA').resize((300,300), Image.Resampling.LANCZOS))
        fps = fps_by_action[action]
        durations = [round((i+1)*1000/fps)-round(i*1000/fps) for i in range(len(frames))]
        frames[0].save(destination/f'{action}-{label}.webp', save_all=True, append_images=frames[1:],
                       duration=durations, loop=0, quality=85, method=4)
        # 所有帧用同一坐标和大小，目视检查时不再次居中或缩放包围盒。
        sheet = Image.new('RGB',(8*128, ((len(frames)+7)//8)*146),'#e3dfeb')
        draw = ImageDraw.Draw(sheet)
        for i, frame in enumerate(frames):
            small = frame.resize((128,128), Image.Resampling.LANCZOS)
            x, y = i%8*128, i//8*146
            sheet.paste(small,(x,y),small)
            draw.text((x+5,y+129),f'{i+1:04}',fill='#4b405c')
        sheet.save(destination/f'{action}-{label}.jpg',quality=90)
        result[action] = {'count':len(frames),'fps':fps}
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--before',type=Path,required=True)
    parser.add_argument('--after',type=Path,required=True)
    parser.add_argument('--output',type=Path,required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True,exist_ok=True)
    manifest=json.loads((args.after/'animations.json').read_text(encoding='utf-8'))
    before=export(args.before,args.output,'before',OLD_FPS)
    after=export(args.after,args.output,'after',{a:manifest['fps'] for a in ACTIONS})
    report={}
    for label,root in [('before',args.before),('after',args.after)]:
        actions,errors=inspect(root)
        report[label]={'actions':actions,'errors':errors}
    (args.output/'quality-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    cards=''.join(f'''<section><h2>{NAMES[a]} <small>{a}</small></h2><div class="pair">
    <figure><div class="stage"><img src="{a}-before.webp" alt="{NAMES[a]}修整前"></div><figcaption>修整前 · {before[a]['count']} 帧 / {before[a]['fps']} fps</figcaption></figure>
    <figure><div class="stage"><img src="{a}-after.webp" alt="{NAMES[a]}修整后"></div><figcaption>修整后 · {after[a]['count']} 帧 / {after[a]['fps']} fps</figcaption></figure></div>
    <p><a href="{a}-before.jpg">原始帧总览</a> · <a href="{a}-after.jpg">全部修整帧</a></p></section>''' for a in ACTIONS)
    page='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>噜噜动画修整对照</title><style>
:root{font-family:system-ui,sans-serif;color:#382b4a;background:#f7f5fa}body{max-width:1040px;margin:auto;padding:32px 20px}h1{margin-bottom:8px}p{line-height:1.7}small{font-size:15px;color:#857890}section{border:1px solid #e4dfea;border-radius:18px;background:white;padding:20px;margin:20px 0}h2{font-size:20px;margin:0 0 14px}.pair{display:flex;gap:20px;justify-content:space-evenly;flex-wrap:wrap}figure{margin:0}figcaption{text-align:center;margin:12px;color:#71647f}.stage{width:300px;height:300px;border-radius:12px;background:var(--stage,#e3dfeb);position:relative}.stage:after{content:'';position:absolute;left:0;right:0;top:271.875px;border-top:1px dashed #96839a;pointer-events:none}.stage img{width:300px;height:300px}button{border:1px solid #cfc4dc;border-radius:8px;padding:8px 15px;background:white;color:inherit;cursor:pointer}a{color:#7048a0}
</style><h1>噜噜动画修整对照</h1><p>左侧为原素材，右侧为修整后的运行时序列。虚线是统一脚底基线；轻跳和悬挂摆动允许离开基线。点击帧总览可检查每一帧。此页可直接离线打开。预览压缩为 300 像素 WebP，原始运行时帧为 512 像素 PNG。</p>
<p>背景：<button onclick="document.body.style.setProperty('--stage','#e3dfeb')">浅灰</button> <button onclick="document.body.style.setProperty('--stage','#24212c')">深色</button> <button onclick="document.body.style.setProperty('--stage','#ffffff')">白色</button></p>'''+cards+'''<p>图片质量报告：<a href="quality-report.json">逐帧指标</a>。浏览器动画仅用于素材对照，实际 WPF 播放、状态切换及多档缩放仍需在 Windows 上验收。</p></html>'''
    (args.output/'index.html').write_text(page,encoding='utf-8')
    print(args.output/'index.html')


if __name__=='__main__':
    main()
