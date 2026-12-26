"""The icon, on the stage shared by every Sokenzane mod: python icon.py <folder of render3d.py> out.png [samples]"""
import io
import os
import sys
from math import radians
from pathlib import Path

brand, out = sys.argv[1], Path(sys.argv[2]).resolve()
os.environ['SAMPLES'] = sys.argv[3] if len(sys.argv) > 3 else '96'
here = Path(__file__).resolve().parents[1] / 'blender'
sys.path[:0] = [brand, str(here)]
sys.argv = ['render3d.py', '/tmp/icon', 'none']  # its own icons are left alone
import render3d as stage
import view
import bpy
import cairosvg
from PIL import Image

SIZE = .64
ACCENT = (1, .32, .42)
sc = stage.reset()
stage.stage(ACCENT)
# Tipped over on its button side, in the middle of a moo.
cow = view.rig((.02, .02, stage.TOP + .02), (0, 0, radians(16)), {'Jaw': (20, 0, 0), 'LidL': (-14, 0, 0), 'LidR': (-14, 0, 0), 'PupilL': (4, 14, 0), 'PupilR': (4, 14, 0)})
cow.scale = (SIZE,) * 3
bpy.ops.object.light_add(type='AREA', location=(-2.4, -2.6, 1.3))
fill = bpy.context.object
fill.data.energy, fill.data.color, fill.data.size = 45, (1, .9, .78), 1.2
stage.look_at(fill, (0, 0, .9))
sc.render.filepath = '/tmp/icon-raw.png'
bpy.ops.render.render(write_still=True)

S = 'M9 -12 H-5 L-9 -8 V-4 L-5 0 H5 L9 4 V8 L5 12 H-9'
svg = f'''<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256"><g transform="translate(226 226)">
<circle r="25" fill="#120f15" stroke="#ff7d92" stroke-width="5"/>
<path d="{S}" fill="none" stroke="#f3e7cc" stroke-width="6.5" stroke-linejoin="miter" stroke-linecap="square"/></g></svg>'''
stamp = Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode()))).convert('RGBA')
im = Image.open('/tmp/icon-raw.png').convert('RGBA').resize((256, 256), Image.LANCZOS)
Image.alpha_composite(im, stamp).convert('RGB').save(out)
