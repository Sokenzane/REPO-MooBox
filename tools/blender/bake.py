"""The box for the game: python bake.py [atlas size] [samples]
Low-poly parts, one atlas (paint + contact shading), then assets/cow_mesh.bin.gz (MBM1) and assets/cow_atlas.bin.gz (MBA1).
Blender: 1 unit = K metres, front -Y. Unity: metres, front +Z, y = 0 under the can."""
import gzip, math, struct, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import numpy as np
from moo import *
import moo

ROOT = Path(__file__).resolve().parents[2]
K = .0875
EYE, EYE_Z, EYE_Y, SEP = .30, 1.30, -.86, .36
Q = math.pi / 2
# node: pivot in Blender units
NODES = {
    'Body': (0, 0, 0), 'Tin': (0, 0, 0), 'Jaw': (0, -.62, .40),
    'LidL': (-SEP, EYE_Y, EYE_Z), 'LidR': (SEP, EYE_Y, EYE_Z), 'PupilL': (-SEP, EYE_Y, EYE_Z), 'PupilR': (SEP, EYE_Y, EYE_Z),
    'EarL': (-.93, -.06, 1.50), 'EarR': (.93, -.06, 1.50), 'Button': (0, 0, 0), 'Led': (0, 0, 0),
}
RA, RP = 1.08, Vector((.955 * math.sin(1.08), -.955 * math.cos(1.08), .92))
node = 'Body'
known = set()


def tag(n):
    """Everything made since the last call belongs to this node."""
    for o in bpy.context.scene.objects:
        if o.name not in known and o.type in ('MESH', 'CURVE'):
            o['node'] = n
        known.add(o.name)


def ball(loc, sc, mt, par, rot=(0, 0, 0), cut=None, name='ball', power=1, seg=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=max(6, seg // 2))
    o = bpy.context.object
    for v in o.data.vertices:
        for k in range(3):
            v.co[k] = math.copysign(abs(v.co[k]) ** power, v.co[k])
    if cut is not None:
        b = bmesh.new(); b.from_mesh(o.data)
        bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(0, 0, cut), plane_no=(0, 0, -1), clear_outer=True)
        b.to_mesh(o.data)
        o.modifiers.new('s', 'SOLIDIFY').thickness = .09
    o.location, o.scale, o.rotation_euler = loc, sc, rot
    return fin(o, mt, par)


def cyl(loc, r, h, mt, par, rot=(0, 0, 0), bev=.02, v=18):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, vertices=v, location=loc, rotation=rot)
    o = bpy.context.object
    if bev:
        b = o.modifiers.new('b', 'BEVEL'); b.width, b.segments, b.limit_method = bev, 2, 'ANGLE'
    return fin(o, mt, par, False)


def cow():
    h = 1.95
    S, H = mat('tin'), mat('hide')
    P, C, B, D = mat('pink'), mat('cream'), mat('black'), mat('hole')
    lathe([(r, z) for r, z in ribs(.18, 1.77, ribz=(.30, 1.65))][::3] + [(.965, 1.77)], H, None, seg=48, v=(.18, 1.77))
    ball((0, -1.0, .70), (.66, .44, .33), P, None, power=.86, seg=32)
    ball((0, -.93, .40), (.50, .33, .20), mat('mouth'), None)
    W = mat('white')
    for sd in (-1, 1):
        ball((sd * .25, -1.405, .80), (.095, .05, .075), D, None, (0, sd * .5, 0), seg=14)
        ball((sd * SEP, EYE_Y, EYE_Z), (EYE,) * 3, W, None)
        tube([(sd * .44, -.42, h - .08, 1.15), (sd * .60, -.47, h + .10, 1), (sd * .66, -.50, h + .24, .7), (sd * .58, -.50, h + .36, .22)], .105, mat('horn'), None, res=2)
    q = bpy.data.objects.new('rec', None); bpy.context.collection.objects.link(q)
    q.location, q.rotation_euler, q.scale = RP, (0, 0, RA), (.85,) * 3
    box((0, -.02, 0), (.46, .10, .62), mat('dark'), q)
    tag('Body')
    lathe(TIN[2:], S, None, seg=48)
    lathe([(0, 0), (.90, 0), (.90, .05), (.97, .03), (1.02, .05)], S, None, seg=48)
    lathe([(r, h - z) for r, z in TIN][::-1][0:-2] + [(.86, h - .06)], S, None, seg=48)
    lathe([(.88, h - .045), (.86, h - .025), (0, h - .025)], mat('tin2'), None, seg=40)
    for ring, (rr, n) in enumerate(((0, 1), (.17, 6), (.34, 12), (.51, 18))):
        for i in range(n):
            a = 2 * math.pi * i / n + ring * .2
            bpy.ops.mesh.primitive_circle_add(vertices=10, radius=.05, fill_type='NGON', location=(rr * math.cos(a), rr * math.sin(a), h - .008))
            fin(bpy.context.object, D, None, False)
    cyl((0, -.09, -.08), .175, .06, S, q, (Q, 0, 0))
    for x in (-.17, .17):
        for z in (-.25, .25):
            ball((x, -.07, z), (.022, .018, .022), S, q, seg=8)
    for sd in (-1, 1):
        cyl((sd * .95, -.06, 1.50), .12, .12, S, None, (0, Q, 0))
    tag('Tin')
    ball((0, -.95, .31), (.52, .38, .15), mat('pinkd'), None, power=.9)
    ball((.13, -1.17, .40), (.19, .22, .06), mat('tongue'), None, (.15, 0, .1), seg=16)
    tag('Jaw')
    K_, G = mat('pupil'), mat('glint')
    for sd, side in ((-1, 'L'), (1, 'R')):
        c = Vector((sd * SEP, EYE_Y, EYE_Z))
        ball(c + Vector((0, .01, 0)), (EYE * 1.09, EYE * 1.05, EYE * 1.11), (C, B)[sd > 0], None, (0, sd * .16, 0), cut=.30)
        tag('Lid' + side)
        ball(c + Vector((0, -EYE * 1.0, 0)), (.135, .035, .135), K_, None, seg=18)
        ball(c + Vector((-.045, -EYE * 1.0 - .034, .05)), (.03, .012, .03), G, None, seg=10)
        tag('Pupil' + side)
        ear(sd, (C, B)[sd > 0], P, None, z=1.50, x=.93)
        for o in bpy.context.scene.objects:
            if o.name.startswith('ear') and o.modifiers.get('u'): o.modifiers.remove(o.modifiers['u'])
        if sd < 0:
            box((-1.42, -.17, 1.24), (.20, .035, .24), mat('tag'), None, (0, .08, -.22), .03)
        tag('Ear' + side)
    cyl((0, -.14, -.08), .135, .12, mat('red'), q, (Q, 0, 0), .035, 24)
    tag('Button')
    ball((0, -.08, .2), (.055, .045, .055), mat('led'), q, seg=12)
    tag('Led')


def emission(image):
    """Every material becomes a flat light: its paint, scuffs, and the shade in the corners."""
    flat = {'pupil', 'glint', 'led', 'white', 'hole'}
    for name, m in list(moo.M.items()):
        t = m.node_tree; L = t.links.new; N = t.nodes.new
        p = t.nodes['Principled BSDF']; s = p.inputs['Base Color']
        col = s.links[0].from_socket if s.links else None
        def mix(f, a, b, mode='MIX'):
            n = N('ShaderNodeMix'); n.data_type, n.blend_type, n.clamp_factor = 'RGBA', mode, True
            for i, v in ((0, f), (6, a), (7, b)):
                if hasattr(v, 'links'): L(v, n.inputs[i])
                else: n.inputs[i].default_value = v if i == 0 else (*v[:3], 1)
            return n.outputs[2]
        def mad(a, b, c):
            n = N('ShaderNodeMath'); n.operation, n.use_clamp = 'MULTIPLY_ADD', True
            L(a, n.inputs[0]); n.inputs[1].default_value, n.inputs[2].default_value = b, c
            return n.outputs[0]
        base = col if col else tuple(s.default_value)
        if name not in flat:
            z = N('ShaderNodeTexNoise'); z.inputs['Scale'].default_value = 7; z.inputs['Detail'].default_value = 6
            g = N('ShaderNodeNewGeometry'); L(g.outputs['Position'], z.inputs['Vector'])
            base = mix(mad(z.outputs[0], 1.4, -.35), mix(1., base, (.80, .78, .76), 'MULTIPLY'), base)
            if name in ('tin', 'tin2', 'dark', 'red', 'tag', 'cream', 'black'):
                base = mix(mad(z.outputs[0], 14, -9.6), base, (.10, .06, .035))
            ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 12; ao.inputs['Distance'].default_value = .5
            base = mix(1., base, mix(mad(ao.outputs['AO'], 1.05, .05), (.13, .11, .14), (1, 1, 1)), 'MULTIPLY')
        elif name == 'white':
            ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 12; ao.inputs['Distance'].default_value = .2
            base = mix(1., base, mix(mad(ao.outputs['AO'], .7, .4), (.4, .38, .42), (1, 1, 1)), 'MULTIPLY')
        e = N('ShaderNodeEmission')
        if hasattr(base, 'links'): L(base, e.inputs[0])
        else: e.inputs[0].default_value = (*base[:3], 1)
        o = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); L(e.outputs[0], o.inputs[0])
        for i in [n for n in t.nodes if n.type == 'TEX_IMAGE']:
            u = N('ShaderNodeUVMap'); u.uv_map = 'paint'; L(u.outputs[0], i.inputs[0])
        a = N('ShaderNodeTexImage'); a.image = image; t.nodes.active = a


def paints():
    """The colours of moo.py, made here once so that every part can ask for them by name."""
    mat('tin', (.55, .54, .52), .32, 1); mat('hide', img='hide.png', r=.42); mat('pink', (.80, .36, .34)); mat('cream', (.80, .72, .56))
    mat('black', (.018, .016, .017)); mat('hole', (.01, .01, .01)); mat('white', (.86, .84, .78)); mat('mouth', (.09, .012, .015)); mat('horn', (.72, .56, .34))
    mat('dark', (.05, .05, .055)); mat('tin2', (.35, .35, .36)); mat('pinkd', (.66, .26, .25)); mat('tongue', (.85, .17, .20)); mat('pupil', (.01, .01, .012))
    mat('glint', (1, 1, 1)); mat('tag', (.95, .62, .05)); mat('red', (.72, .03, .02)); mat('led', (.30, .01, .01))


def main(size=1024, samples=24):
    sc = reset(64, 64, samples)
    paints(); cow()
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    names, made = list(NODES), []
    for o in [o for o in sc.objects if 'node' in o]:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        uv = me.uv_layers[0] if me.uv_layers else me.uv_layers.new()
        uv.name = 'paint'
        for l in list(me.uv_layers)[1:]: me.uv_layers.remove(l)
        me.attributes.new('node', 'INT', 'FACE').data.foreach_set('value', [names.index(o['node'])] * len(me.polygons))
        made.append(bpy.data.objects.new('part', me))
    for o in list(sc.objects): bpy.data.objects.remove(o)
    for o in made: sc.collection.objects.link(o); o.select_set(True)
    bpy.context.view_layer.objects.active = made[0]; bpy.ops.object.join()
    o = bpy.context.object; me = o.data
    m = o.modifiers.new('t', 'TRIANGULATE'); m.keep_custom_normals = True; bpy.ops.object.modifier_apply(modifier='t')
    # keep the painted UV, unwrap a second set for the atlas
    me = o.data; new = me.uv_layers.new(name='atlas'); me.uv_layers.active = new; new.active_render = True
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.004, area_weight=.2)
    bpy.ops.object.mode_set(mode='OBJECT')
    # the hide gets one clean strip at the top of the atlas, everything else goes below
    hide = [i for i, x in enumerate(me.materials) if x.name.startswith('hide')]; a, b = me.uv_layers['atlas'].data, me.uv_layers['paint'].data
    for p in me.polygons:
        strip = p.material_index in hide
        for l in p.loop_indices:
            u, v = b[l].uv if strip else a[l].uv
            a[l].uv = (.004 + u * .992, .705 + v * .29) if strip else (u, v * .695)
    image = bpy.data.images.new('atlas', size, size, alpha=False); emission(image)
    sc.render.bake.margin = 6; bpy.ops.object.bake(type='EMIT')
    px = np.empty(size * size * 4, 'f4'); image.pixels.foreach_get(px)
    rgb = (px.reshape(size, size, 4)[:, :, :3].clip(0, 1) * 255 + .5).astype('u1')
    which = np.empty(len(me.polygons), 'i4'); me.attributes['node'].data.foreach_get('value', which)
    uv = np.empty(len(me.loops) * 2, 'f4'); me.uv_layers['atlas'].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    blob = bytearray(b'MBM1' + struct.pack('<i', len(names))); total = 0
    for i, n in enumerate(names):
        pivot = Vector(NODES[n])
        if n in ('Button', 'Led'):
            pivot = RP + Matrix.Rotation(RA, 3, 'Z') @ (Vector((0, -.14, -.08) if n == 'Button' else (0, -.08, .2)) * .85)
        idx, verts, look = [], [], {}
        for p in me.polygons:
            if which[p.index] != i: continue
            ids = []
            for l in p.loop_indices:
                v = (me.vertices[me.loops[l].vertex_index].co - pivot) * K; nn = me.corner_normals[l].vector
                d = struct.pack('<8f', -v.x, v.z, -v.y, -nn.x, nn.z, -nn.y, uv[l, 0], uv[l, 1])
                if d not in look: look[d] = len(verts); verts.append(d)
                ids.append(look[d])
            if len(set(ids)) == 3: idx += [ids[0], ids[2], ids[1]]
        total += len(idx) // 3; print(n, len(idx) // 3)
        blob += struct.pack('<i', len(n)) + n.encode() + struct.pack('<3f', -pivot.x * K, pivot.z * K, -pivot.y * K)
        blob += struct.pack('<ii', len(verts), len(idx)) + b''.join(verts) + np.asarray(idx, '<i4').tobytes()
    print('TOTAL', total)
    out = ROOT / 'assets'; out.mkdir(exist_ok=True)
    (out / 'cow_mesh.bin.gz').write_bytes(gzip.compress(bytes(blob), mtime=0))
    (out / 'cow_atlas.bin.gz').write_bytes(gzip.compress(b'MBA1' + struct.pack('<i', size) + rgb.tobytes(), mtime=0))


if __name__ == '__main__':
    main(*(int(a) for a in sys.argv[1:]))
