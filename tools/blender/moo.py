import bpy,bmesh,math,sys,os
from mathutils import Vector,Matrix
HERE=os.path.dirname(os.path.abspath(__file__))
def reset(w,h,samples):
    bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene
    s.render.engine='CYCLES';s.cycles.samples=samples;s.cycles.use_denoising=True;s.cycles.max_bounces=5
    s.render.resolution_x=w;s.render.resolution_y=h;s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast';s.render.use_persistent_data=True
    M.clear();return s
M={}
def mat(n,c=(1,1,1),r=.5,m=0,emit=0,img=None,bump=.04):
    if n in M:return M[n]
    a=bpy.data.materials.new(n);a.use_nodes=True;t=a.node_tree;p=t.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=r;p.inputs['Metallic'].default_value=m
    if emit:p.inputs['Emission Color'].default_value=(*c,1);p.inputs['Emission Strength'].default_value=emit
    if img:
        i=t.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(HERE+'/'+img);t.links.new(i.outputs[0],p.inputs['Base Color'])
    if bump:
        z=t.nodes.new('ShaderNodeTexNoise');z.inputs['Scale'].default_value=5;b=t.nodes.new('ShaderNodeBump');b.inputs['Strength'].default_value=bump*3;b.inputs['Distance'].default_value=.05
        t.links.new(z.outputs[0],b.inputs['Height']);t.links.new(b.outputs[0],p.inputs['Normal'])
        q=t.nodes.new('ShaderNodeMapRange');q.inputs[3].default_value=max(0,r-.12);q.inputs[4].default_value=min(1,r+.15);t.links.new(z.outputs[0],q.inputs[0]);t.links.new(q.outputs[0],p.inputs['Roughness'])
    M[n]=a;return a
def fin(o,mt,par,smooth=True):
    o.data.materials.clear();o.data.materials.append(mt)
    if smooth:
        for p in o.data.polygons:p.use_smooth=True
    if par:o.parent=par
    return o
def lathe(prof,mt,par,seg=96,name='lathe',v=None):
    """prof: (r,z) bottom to top. UV u=.5 faces -Y."""
    me=bpy.data.meshes.new(name);vs=[];fs=[];uv=[]
    z0=v[0] if v else prof[0][1];z1=v[1] if v else prof[-1][1]
    for r,z in prof:
        for i in range(seg+1):
            a=-1.5*math.pi+2*math.pi*i/seg;vs.append((r*math.cos(a),r*math.sin(a),z))
    n=seg+1
    for j in range(len(prof)-1):
        for i in range(seg):
            fs.append((j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i));uv.append([(i/seg,j),((i+1)/seg,j),((i+1)/seg,j+1),(i/seg,j+1)])
    me.from_pydata(vs,[],fs);L=me.uv_layers.new()
    for f,p in enumerate(me.polygons):
        for k,li in enumerate(p.loop_indices):
            u,j=uv[f][k];L.data[li].uv=(u,(prof[j][1]-z0)/((z1-z0) or 1))
    o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
    fin(o,mt,par);return o
def ball(loc,sc,mt,par,rot=(0,0,0),cut=None,name='ball',power=1):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48,ring_count=24);o=bpy.context.object;o.name=name
    if power!=1:
        for v in o.data.vertices:
            for k in range(3): v.co[k]=math.copysign(abs(v.co[k])**power,v.co[k])
    if cut is not None:
        b=bmesh.new();b.from_mesh(o.data);bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=(0,0,cut),plane_no=(0,0,-1),clear_outer=True);b.to_mesh(o.data)
        s=o.modifiers.new('s','SOLIDIFY');s.thickness=.09
    o.location=loc;o.scale=sc;o.rotation_euler=rot;return fin(o,mt,par)
def tube(pts,rad,mt,par,res=6,name='tube'):
    c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';sp=c.splines.new('NURBS');sp.points.add(len(pts)-1)
    for p,q in zip(sp.points,pts):p.co=(*q[:3],1);p.radius=q[3] if len(q)>3 else 1
    sp.use_endpoint_u=True;sp.order_u=3;c.bevel_depth=rad;c.bevel_resolution=res;c.use_fill_caps=True;c.resolution_u=16
    o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);c.materials.append(mt);o.parent=par;return o
def cyl(loc,r,h,mt,par,rot=(0,0,0),bev=.02,v=48):
    bpy.ops.mesh.primitive_cylinder_add(radius=r,depth=h,vertices=v,location=loc,rotation=rot);o=bpy.context.object
    b=o.modifiers.new('b','BEVEL');b.width=bev;b.segments=3;b.limit_method='ANGLE'
    fin(o,mt,par,False);return o
def box(loc,s,mt,par,rot=(0,0,0),bev=.04):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc,rotation=rot);o=bpy.context.object;o.scale=s
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new('b','BEVEL');b.width=bev;b.segments=4;fin(o,mt,par,False);return o
def ear(side,mt,inner,par,z=1.62,x=.98,droop=-.10):
    """leaf ear, cupped, lofted"""
    for lay,(mm,k,dy) in enumerate(((mt,1,0),(inner,.68,-.035))):
        rows=[];N=14
        for i in range(N+1):
            t=i/N;w=k*.25*math.sin(math.pi*min(1,.12+t*.88))**.75*(1-.25*t)
            rows.append((t*.78*(k if lay else 1)+(.08 if lay else 0),w,droop*2*t*t))
        vs=[];fs=[];R=10
        for l,w,d in rows:
            for j in range(R+1):
                q=j/R*2-1;vs.append((side*l,dy+.16*(q*q)*-1*min(1,l*3)+ .02,w*q+d))
        for i in range(N):
            for j in range(R):
                a=i*(R+1)+j;fs.append((a,a+1,a+R+2,a+R+1))
        me=bpy.data.meshes.new('ear');me.from_pydata(vs,[],fs);o=bpy.data.objects.new('ear',me);bpy.context.collection.objects.link(o)
        s=o.modifiers.new('s','SOLIDIFY');s.thickness=.05 if not lay else .02;s.offset=0
        b=o.modifiers.new('u','SUBSURF');b.levels=b.render_levels=1
        o.location=(side*x,-.06,z);o.rotation_euler=(0,0,side*.22);fin(o,mm,par)
def rec(par,loc,rz,on=False,k=1):
    """red record button + LED on a riveted plate, facing -Y before rz"""
    e=bpy.data.objects.new('rec',None);bpy.context.collection.objects.link(e);e.parent=par;e.location=loc;e.rotation_euler=(0,0,rz);e.scale=(k,)*3
    q=math.pi/2
    box((0,-.02,0),(.46,.10,.62),mat('dark',(.05,.05,.055),.45,.3),e)
    cyl((0,-.09,-.08),.175,.06,mat('steel',(.5,.5,.5),.3,1),e,(q,0,0))
    cyl((0,-.14,-.08),.135,.12,mat('red',(.72,.03,.02),.3),e,(q,0,0),.035)
    ball((0,-.08,.2),(.055,.045,.055),mat('ledon',(1,.05,.02),.3,emit=14) if on else mat('led',(.25,.01,.01),.2),e)
    for x in(-.17,.17):
        for z in(-.25,.25): ball((x,-.07,z),(.022,.018,.022),mat('steel'),e)
    return e
def grille(par,z,r,mt,hole):
    cyl((0,0,z),r,.05,mt,par,bev=.015,v=96)
    for ring,(rr,n) in enumerate(((0,1),(.17,6),(.34,12),(.51,18))):
        if rr>r-.12:break
        for i in range(n):
            a=2*math.pi*i/n+ring*.2;cyl((rr*math.cos(a),rr*math.sin(a),z+.022),.05,.02,hole,par,bev=.004,v=20)
def root(name):
    e=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(e);return e
TIN=[(.0,.0),(.90,.0),(.90,.05),(.97,.03),(1.02,.05),(1.03,.09),(1.01,.13),(.965,.16),(.96,.20)]
def rims(par,h,mt):
    lathe(TIN,mt,par);o=lathe([(r,h-z) for r,z in TIN][::-1][0:-2]+[(.86,h-.06)],mt,par);return o
def ribs(z0,z1,r=.965,ribz=()):
    p=[];N=60
    for i in range(N+1):
        z=z0+(z1-z0)*i/N;q=r
        for c in ribz:q+=.028*math.exp(-((z-c)/.035)**2)
        p.append((q,z))
    return p
def eyes(par,z,y,look=0,flip=0.0,sep=.36,s=.30,lidmat=None):
    W=mat('white',(.86,.84,.78),.18,bump=0);K=mat('pupil',(.01,.01,.012),.1,bump=0)
    for sd in(-1,1):
        c=Vector((sd*sep,y,z));ball(c,(s,s*.86,s*1.05),W,par)
        # loose googly pupil: a disc on the front of the eye that falls with gravity
        u=flip;side=.55*math.sin(math.pi*u);px=(.05-sd*.06)*(1-u)+.03*sd*u-side;pz=-.12*(1-u)+.62*u
        dx,dz=px*s,pz*s;dy=-math.sqrt(max(.01,1-(px)**2-(pz/1.05)**2))*s*.86
        n=Vector((dx/s**2,dy/(s*.86)**2,dz/(s*1.05)**2)).normalized()
        o=ball(c+Vector((dx,dy,dz))+n*.004,(.135,.135,.035),K,par);o.rotation_euler=n.to_track_quat('Z','Y').to_euler()
        g=ball(c+Vector((dx,dy,dz))+n*.038+Vector((-.045,0,.05)),(.03,.03,.03),mat('glint',(1,1,1),.2,emit=1.5,bump=0),par)
        ball(c+Vector((0,.01,.0)),(s*1.09,s*.97,s*1.13),lidmat[0 if sd<0 else 1],par,(math.radians(-18+32*flip),sd*.16,0),cut=.30+.32*flip)
def classic(loc=(0,0,0),on=False):
    e=root('A');h=1.9;S=mat('tin',(.55,.54,.52),.32,1)
    rims(e,h,S);lathe(ribs(.18,1.72),mat('label',img='label.png',r=.38),e,v=(.18,1.72))
    grille(e,h-.05,.86,mat('redpaint',(.62,.05,.04),.4),mat('hole',(.01,.01,.01),.9,bump=0));e.location=loc
    rec(e,(.93*math.sin(.95),-.93*math.cos(.95),.95),.95,on,.8);return e
def cowcan(loc=(0,0,0),flip=0.0,on=False,op=0.0):
    e=root('B');h=1.95;S=mat('tin',(.55,.54,.52),.32,1);H=mat('hide',img='hide.png',r=.42)
    rims(e,h,S);lathe(ribs(.18,1.77,ribz=(.30,1.65)),H,e,v=(.18,1.77))
    P=mat('pink',(.80,.36,.34),.42);C=mat('cream',(.80,.72,.56),.45);B=mat('black',(.018,.016,.017),.4);D=mat('hole',(.01,.01,.01),.9,bump=0)
    grille(e,h-.05,.86,mat('tin2',(.35,.35,.36),.38,1),D)
    # muzzle + lower jaw with open mouth
    ball((0,-1.0,.70),(.66,.44,.33),P,e,power=.86)
    ball((0,-.96,.415-.06*op),(.50,.35,.13+.10*op),mat('mouth',(.09,.012,.015),.5),e)
    ball((0,-.95,.31-.20*op),(.52-.05*op,.38,.15),mat('pinkd',(.66,.26,.25),.45),e,power=.9)
    ball((.13,-1.17,.40-.15*op),(.19,.22,.06),mat('tongue',(.85,.17,.20),.35),e,(.15,0,.1))
    for sd in(-1,1):
        o=ball((sd*.25,-1.405,.80),(.095,.05,.075),D,e,(0,sd*.5,0))
        ear(sd,B if sd>0 else C,P,e,z=1.50,x=.93)
        cyl((sd*.95,-.06,1.50),.12,.12,S,e,(0,math.pi/2,0))
        tube([(sd*.44,-.42,h-.08,1.15),(sd*.60,-.47,h+.10,1),(sd*.66,-.50,h+.24,.7),(sd*.58,-.50,h+.36,.22)],.105,mat('horn',(.72,.56,.34),.4),e)
        tube([(sd*.44+.115*math.cos(a),-.42+.115*math.sin(a),h-.01) for a in [i*math.pi/6 for i in range(13)]],.028,S,e)
    eyes(e,1.30,-.86,flip=flip,lidmat=(C,B))
    # ear tag
    box((-1.42,-.17,1.24),(.20,.035,.24),mat('tag',(.95,.62,.05),.4),e,(0,.08,-.22),.03)
    rec(e,(.955*math.sin(1.08),-.955*math.cos(1.08),.92),1.08,on,.85)
    e.location=loc;return e
def churn(loc=(0,0,0),on=False):
    e=root('C');S=mat('tin',(.55,.54,.52),.32,1);H=mat('hide',img='hide.png',r=.42)
    body=[(.0,0),(.80,0),(.86,.04),(.87,.10),(.84,.14)];lathe(body,S,e)
    pr=[(.84,.14),(.86,.4),(.87,.8),(.87,1.05)]+[(.87-.40*(1-math.cos(t*math.pi/2))-.0,1.05+.42*math.sin(t*math.pi/2)) for t in [i/12 for i in range(1,13)]]
    lathe(pr,H,e,v=(.14,1.47))
    lathe([(.47,1.45),(.53,1.47),(.53,1.52),(.48,1.55),(.48,1.72),(.56,1.80),(.62,1.82),(.64,1.86),(.62,1.90),(.5,1.92),(.45,1.96),(.0,1.99)],S,e)
    grille(e,1.965,.34,mat('tin2',(.35,.35,.36),.38,1),mat('hole',(.01,.01,.01),.9,bump=0))
    for sd in(-1,1): tube([(sd*.50,0,1.68),(sd*.80,0,1.74),(sd*.98,0,1.52),(sd*.93,0,1.22),(sd*.78,0,1.16)],.055,S,e)
    # cow bell on a strap = record button
    R=mat('strap',(.50,.05,.03),.55)
    lathe([(.50,1.555),(.525,1.56),(.525,1.67),(.50,1.675)],R,e)
    Bz=mat('brass',(.80,.50,.13),.28,1)
    b=lathe([(.0,-.30),(.24,-.30),(.255,-.27),(.235,-.22),(.18,.0),(.13,.09),(.0,.12)],Bz,e);b.location=(0,-.93,1.18);b.scale=(1,.72,1)
    tube([(0,-.52,1.62),(0,-.72,1.52),(0,-.88,1.40),(0,-.93,1.30)],.035,R,e)
    q=math.pi/2;cyl((0,-1.09,1.04),.10,.10,mat('red',(.72,.03,.02),.3),e,(q+.18,0,0),.03)
    e.location=loc;return e
def aim(o,t):o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def light(kind,loc,t,en,col,size=1,spot=50):
    bpy.ops.object.light_add(type=kind,location=loc);l=bpy.context.object;l.data.energy=en;l.data.color=col
    if kind=='AREA':l.data.size=size
    else:l.data.shadow_soft_size=size
    if kind=='SPOT':l.data.spot_size=math.radians(spot);l.data.spot_blend=.7
    aim(l,t);return l
def stage(world=.004):
    s=bpy.context.scene;w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(world*.8,world,world*1.3,1)
    bpy.ops.mesh.primitive_plane_add(size=400);fin(bpy.context.object,mat('floor',(.10,.105,.115),.62,bump=.05),None,False)
def cam(loc,t,lens):
    bpy.ops.object.camera_add(location=loc);c=bpy.context.object;c.data.lens=lens;aim(c,t);bpy.context.scene.camera=c;return c
def shot(p):bpy.context.scene.render.filepath=p;bpy.ops.render.render(write_still=True)
