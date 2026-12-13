"""素材检查器的坏素材回归用例；运行 python3 -m unittest discover -s tools。"""
import tempfile
import unittest
import json
import math
import shutil
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

from check_pet_frames import ACTIONS, OVERLAYS, inspect
from rebuild_pet_frames import sleep_bubble


class SpriteChecks(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name) / 'pet'
        shutil.copytree(Path(__file__).resolve().parents[1] / 'assets' / 'pet', self.root)

    def test_runtime_layers_match_standing_baseline_and_face_masks(self):
        report, errors = inspect(self.root)
        self.assertEqual([], errors)
        self.assertEqual(set(ACTIONS) | set(OVERLAYS) | {'lumei/' + name for name in (*ACTIONS, *OVERLAYS)}, set(report))
        self.assertTrue(all(entry['green_pixels'] == 0 for entry in report.values()))

    def test_rejects_a_shifted_sprite_a_missing_layer_and_extra_files(self):
        with Image.open(self.root / 'idle.png') as frame:
            shifted = ImageChops.offset(frame, 0, 2)
        shifted.save(self.root / 'idle.png')
        (self.root / 'chew.png').rename(self.root / 'extra.png')
        (self.root / 'drag.png').write_bytes(b'invalid png')
        _, errors = inspect(self.root)
        self.assertTrue(any('idle' in e and '基线' in e for e in errors))
        self.assertTrue(any('chew' in e and '读取失败' in e for e in errors))
        self.assertTrue(any('drag' in e and '读取失败' in e for e in errors))
        self.assertTrue(any('多余' in e for e in errors))

    def test_rejects_spill_wrong_dimensions_and_escaping_expression(self):
        with Image.open(self.root / 'eat.png') as original:
            image = original.copy()
        ImageDraw.Draw(image).rectangle((200, 140, 320, 180), fill=(0, 0, 0, 0))
        image.putpixel((256, 200), (0, 255, 0, 255))
        image.save(self.root / 'eat.png')
        Image.new('RGBA', (73, 32)).save(self.root / 'chew.png')
        _, errors = inspect(self.root)
        self.assertTrue(any('blink' in e and '超出 eat' in e for e in errors))
        self.assertTrue(any('eat' in e and '绿幕残留' in e for e in errors))
        self.assertTrue(any('chew' in e and '72x32' in e for e in errors))


class PetFrameChecks(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        self.frame = Image.new('RGBA', (512, 512))
        ImageDraw.Draw(self.frame).rectangle((180, 80, 330, 463), fill=(255, 190, 30, 255))
        for action in ACTIONS:
            directory = self.root / action
            directory.mkdir()
            self.frame.save(directory / f'lulu_{action}_0001.png')

    def test_valid_frames_and_identical_loop(self):
        report, errors = inspect(self.root)
        self.assertEqual([], errors)
        self.assertEqual(0, report['idle']['loop_difference'])

    def test_rejects_opaque_background_and_missing_frame_number(self):
        self.frame.convert('RGB').save(self.root / 'idle/lulu_idle_0003.png')
        _, errors = inspect(self.root)
        self.assertTrue(any('RGBA' in error for error in errors))
        self.assertTrue(any('透明背景' in error for error in errors))
        self.assertTrue(any('编号不连续' in error for error in errors))

    def test_includes_last_to_first_transition_and_detects_green(self):
        changed = self.frame.copy()
        ImageDraw.Draw(changed).rectangle((180, 80, 330, 120), fill=(0, 255, 0, 255))
        changed.save(self.root / 'idle/lulu_idle_0002.png')
        report, errors = inspect(self.root)
        self.assertEqual([], errors)
        self.assertGreater(report['idle']['loop_difference'], 0)
        self.assertEqual(report['idle']['loop_difference'],
                         report['idle']['frames'][1]['difference_from_previous'])
        self.assertGreater(report['idle']['green_pixels'], 0)

    def test_manifest_rejects_missing_frames_and_green_residue(self):
        manifest = {'counts': {action: 2 for action in ACTIONS}}
        (self.root / 'animations.json').write_text(json.dumps(manifest))
        ImageDraw.Draw(self.frame).rectangle((180, 80, 200, 100), fill=(0, 255, 0, 255))
        self.frame.save(self.root / 'idle/lulu_idle_0001.png')
        _, errors = inspect(self.root)
        self.assertTrue(any('帧数与' in error for error in errors))
        self.assertTrue(any('绿幕残留' in error for error in errors))

    def test_sleep_bubble_changes_size_without_moving_body_and_loops(self):
        small = sleep_bubble(self.frame, 3 * math.pi / 2)
        large = sleep_bubble(self.frame, math.pi / 2)
        small_box = ImageChops.difference(small, self.frame).getbbox()
        large_box = ImageChops.difference(large, self.frame).getbbox()
        self.assertGreater(large_box[2] - large_box[0], small_box[2] - small_box[0])
        self.assertEqual(self.frame.crop((120, 0, 512, 512)).tobytes(),
                         large.crop((120, 0, 512, 512)).tobytes())
        self.assertEqual(sleep_bubble(self.frame, 0).tobytes(),
                         sleep_bubble(self.frame, 2 * math.pi).tobytes())


if __name__ == '__main__':
    unittest.main()
