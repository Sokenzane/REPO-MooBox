"""Draws the exported files the way the game assembles them: python view.py out.png"""
import gzip, struct, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import numpy as np
from moo import *
A = Path(__file__).resolve().parents[2] / 'assets'


def load():
    b = gzip.decompress((A / 'cow_atlas.bin.gz').read_bytes()); n = struct.unpack('<i', b[4:8])[0]
    rgb = np.frombuffer(b[8:], 'u1').reshape(n, n, 3) / 255.
    im = bpy.data.images.new('a', n, n); im.pixels.foreach_set(np.dstack([rgb, np.ones((n, n))]).astype('f4').ravel()); im.update()
    m = bpy.data.materials.new('a'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = im
    p = m.node_tree.nodes['Principled BSDF']; m.node_tree.links.new(t.outputs[0], p.inputs[0]); p.inputs['Roughness'].default_value = .5
    r = gzip.decompress((A / 'cow_mesh.bin.gz').read_bytes()); at = 4; out = {}
    def take(f):
        nonlocal at
        v = struct.unpack_from('<' + f, r, at); at += struct.calcsize('<' + f); return v
    for _ in range(take('i')[0]):
        L = take('i')[0]; name = r[at:at + L].decode(); at += L; piv = take('3f'); nv, ni = take('ii')
        v = np.frombuffer(r, '<f4', nv * 8, at).reshape(-1, 8); at += nv * 32; ix = np.frombuffer(r, '<i4', ni, at).reshape(-1, 3); at += ni * 4
        out[name] = (piv, v, ix, m)
    return out


def rig(at, turn, pose):
    e = root('view'); e.location = at; e.rotation_euler = turn
    for name, (piv, v, ix, m) in load().items():
        me = bpy.data.meshes.new(name); s = 1 / .0875
        me.from_pydata([(-a[0] * s, -a[2] * s, a[1] * s) for a in v.tolist()], [], [(a, c, b) for a, b, c in ix.tolist()])
        u = me.uv_layers.new()
        for l in me.loops: u.data[l.index].uv = v[l.vertex_index][6:8]
        me.normals_split_custom_set_from_vertices([(-a[3], -a[5], a[4]) for a in v.tolist()])
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); me.materials.append(m); o.parent = e
        o.location = (-piv[0] * s, -piv[2] * s, piv[1] * s); o.rotation_euler = [math.radians(a) for a in pose.get(name, (0, 0, 0))]
    return e


if __name__ == '__main__':
    reset(1500, 620, 40); stage()
    rig((-3.4, 0, 0), (0, 0, .15), {})
    rig((0, 0, 1.95), (math.pi, 0, math.pi), {'Jaw': (22, 0, 0), 'LidL': (-32, 0, 0), 'LidR': (-32, 0, 0), 'PupilL': (-38, 0, 0), 'PupilR': (-38, 0, 0)})
    rig((3.4, 0, 0), (0, 0, 2.4), {})
    light('AREA', (-4, -6, 6), (0, 0, .9), 900, (1, .87, .70), 2.5); light('AREA', (5, 3.5, 4.5), (0, 0, 1), 700, (.45, .68, 1), 2.5); light('AREA', (5, -6, 2), (1, 0, 1), 160, (.8, .9, 1), 4)
    cam((0, -10.5, 3), (0, 0, .95), 36); shot(str(Path(sys.argv[1]).resolve()))
