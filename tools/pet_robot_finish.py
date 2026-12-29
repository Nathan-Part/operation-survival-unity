# Suite de pet_robot.py : matières, cuisson, animations, export.
class N:
    def __init__(s,m): s.t=m.node_tree; s.b=next(n for n in s.t.nodes if n.type=='BSDF_PRINCIPLED')
    def __call__(s,ty,**k):
        n=s.t.nodes.new(ty); ins=k.pop('i',{}); [setattr(n,a,v) for a,v in k.items()]
        for a,v in ins.items(): s.set(n.inputs[a],v)
        return n
    def set(s,i,v):
        if hasattr(v,'links'): s.t.links.new(v,i)
        else: i.default_value=v
METAL={}
for name,(m,c,metal,rough,emit,kind) in COL.items():
    n=N(m); co=n('ShaderNodeTexCoord').outputs['Object']; b=n.b.inputs; METAL[name]=metal; b['Metallic'].default_value=0. # cuit à part
    big=n('ShaderNodeTexNoise',i={'Vector':co,'Scale':6.,'Detail':3.}).outputs[0]; fin=n('ShaderNodeTexNoise',i={'Vector':co,'Scale':220.,'Detail':2.}).outputs[0]
    v=n('ShaderNodeMapRange',i={0:big,1:.3,2:.7,3:.95 if kind else 1.,4:1.05 if kind else 1.}).outputs[0]; mx=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); mx.inputs[6].default_value=(*c,1); n.set(mx.inputs[7],n('ShaderNodeCombineColor',i={0:v,1:v,2:v}).outputs[0]); col=mx.outputs[2]
    rg=n('ShaderNodeMapRange',i={0:big,1:.3,2:.7,3:rough-.02,4:rough+.03}).outputs[0]; bv=n('ShaderNodeBevel',samples=6,i={'Radius':.0022}).outputs[0]
    if kind==1:                                                     # arêtes satinées : le biseau accroche la lumière, sans éclat ni rayure
        g=n('ShaderNodeNewGeometry').outputs['Normal']; dt=n('ShaderNodeVectorMath',operation='DOT_PRODUCT',i={0:n('ShaderNodeBevel',samples=6,i={'Radius':.0045}).outputs[0],1:g}).outputs['Value']; ed=n('ShaderNodeMapRange',i={0:dt,1:.995,2:.90}).outputs[0]
        e=n('ShaderNodeMix',data_type='RGBA'); n.set(e.inputs[0],ed); n.set(e.inputs[6],col); e.inputs[7].default_value=(*[x*2.3 for x in c],1); col=e.outputs[2]
    if kind==3:                                                     # gaine tressée
        w=n('ShaderNodeTexWave',bands_direction='Z',i={'Vector':co,'Scale':60.}).outputs[1]; bp=n('ShaderNodeBump',i={'Height':w,'Distance':.0007}); n.set(bp.inputs['Normal'],bv); bv=bp.outputs[0]
    elif kind==1: bp=n('ShaderNodeBump',i={'Height':fin,'Distance':.00012}); n.set(bp.inputs['Normal'],bv); bv=bp.outputs[0]
    if kind in(5,8):                                                # corne : base claire vers pointe sombre ; crête : pointe rouge
        tp=n('ShaderNodeAttribute',attribute_name='tip').outputs['Fac']; st=n('ShaderNodeTexNoise',i={'Vector':n('ShaderNodeMapping',i={'Vector':co,'Scale':(60.,8.,60.)}).outputs[0],'Scale':1.,'Detail':3.}).outputs[0]
        e=n('ShaderNodeMix',data_type='RGBA'); n.set(e.inputs[0],n('ShaderNodeMapRange',i={0:tp,1:.50 if kind==8 else .05,2:.78 if kind==8 else .75}).outputs[0]); n.set(e.inputs[6],col); e.inputs[7].default_value=(.42,.016,.014,1) if kind==8 else (*[x*(1.45 if name=='dent' else .55) for x in c],1); col=e.outputs[2]
        bp=n('ShaderNodeBump',i={'Height':st,'Distance':.0012}); n.set(bp.inputs['Normal'],bv); bv=bp.outputs[0]
    elif kind==6:                                                   # peau de reptile : écailles bombées, plis sombres, ventre plus clair
        wp=n('ShaderNodeTexNoise',i={'Vector':co,'Scale':9.,'Detail':2.}).outputs['Color']; q=n('ShaderNodeVectorMath',operation='MULTIPLY_ADD',i={0:wp,1:(.035,.035,.035),2:co}).outputs[0]
        ed=n('ShaderNodeTexVoronoi',feature='DISTANCE_TO_EDGE',i={'Vector':q,'Scale':52.}).outputs[0]; ce=n('ShaderNodeSeparateColor',i={0:n('ShaderNodeTexVoronoi',i={'Vector':q,'Scale':52.}).outputs['Color']}).outputs[0]
        h=n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP',i={0:ed,1:0.,2:.22}).outputs[0]; k_=n('ShaderNodeMath',operation='MULTIPLY',i={0:n('ShaderNodeMapRange',i={0:h,3:.50,4:1.}).outputs[0],1:n('ShaderNodeMapRange',i={0:ce,3:.80,4:1.18}).outputs[0]}).outputs[0]
        nz=n('ShaderNodeSeparateXYZ',i={0:n('ShaderNodeNewGeometry').outputs['Normal']}).outputs[2]; be=n('ShaderNodeMapRange',i={0:nz,1:.7,2:-.8,3:.78,4:1.25}).outputs[0]; k_=n('ShaderNodeMath',operation='MULTIPLY',i={0:k_,1:be}).outputs[0]
        e=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(e.inputs[6],col); n.set(e.inputs[7],n('ShaderNodeCombineColor',i={0:k_,1:k_,2:k_}).outputs[0]); col=e.outputs[2]
        bp=n('ShaderNodeBump',i={'Height':h,'Distance':.0035}); n.set(bp.inputs['Normal'],bv); bv=bp.outputs[0]; rg=n('ShaderNodeMapRange',i={0:h,3:.78,4:rough}).outputs[0]
    elif kind==7:                                                   # cuir : grain fin
        ed=n('ShaderNodeTexVoronoi',feature='DISTANCE_TO_EDGE',i={'Vector':co,'Scale':210.}).outputs[0]; bp=n('ShaderNodeBump',i={'Height':n('ShaderNodeMapRange',i={0:ed,1:0.,2:.25}).outputs[0],'Distance':.0008}); n.set(bp.inputs['Normal'],bv); bv=bp.outputs[0]
    n.set(b['Base Color'],col); n.set(b['Roughness'],rg); n.set(b['Normal'],bv)
    b['Emission Strength'].default_value=1. if emit else 0.; b['Emission Color'].default_value=(*(emit or (0,0,0)),1)
if SIZE:
    body.select_set(True); bpy.context.view_layer.objects.active=body; me.uv_layers.new(name='bake')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(50),island_margin=.0010); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    hd={body.vertex_groups[g].index for g in ('Head','Jaw')}; hv={v.index for v in me.vertices if any(g.group in hd for g in v.groups)}; uv_=me.uv_layers.active.data   # tête deux fois plus détaillée
    for p in me.polygons:
        if p.vertices[0] in hv:
            for l in p.loop_indices: uv_[l].uv*=1.9
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=.0010); bpy.ops.object.mode_set(mode='OBJECT')
    sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.render.bake.margin=5; T=[]
    def pixels(im): a=np.empty(SIZE*SIZE*4,np.float32); im.pixels.foreach_get(a); return a.reshape(SIZE,SIZE,4)
    def bake(kind,nm,data,samples,**k):
        im=bpy.data.images.new(nm,SIZE,SIZE); im.colorspace_settings.name='Non-Color' if data else 'sRGB'
        for m in me.materials: x=m.node_tree.nodes.new('ShaderNodeTexImage'); x.image=im; m.node_tree.nodes.active=x
        sc.cycles.samples=samples; bpy.ops.object.bake(type=kind,**k); return im
    A=bake('AO','ao',True,64); D=bake('DIFFUSE','col',False,3,pass_filter={'COLOR'}); R=bake('ROUGHNESS','rou',True,2); E=bake('EMIT','emi',False,1); NM=bake('NORMAL','nor',True,4)
    for m in me.materials: q=N(m); q.b.inputs['Emission Color'].default_value=(METAL[m.name],)*3+(1,); q.b.inputs['Emission Strength'].default_value=1.
    MM=bake('EMIT','met',True,1); ao=pixels(A)[...,0]; d=pixels(D); d[...,:3]*=(.30+.70*np.clip(ao*1.15,0,1))[...,None]; D.pixels.foreach_set(d.ravel())
    orm=np.ones_like(d); orm[...,0]=ao; orm[...,1]=pixels(R)[...,0]; orm[...,2]=pixels(MM)[...,0]; O=bpy.data.images.new('orm',SIZE,SIZE); O.colorspace_settings.name='Non-Color'; O.pixels.foreach_set(orm.ravel()); base=os.path.splitext(os.path.abspath(out))[0]
    for i,k in ((D,'c'),(NM,'n'),(O,'o'),(E,'e')): i.filepath_raw=f'{base}-{k}.png'; i.file_format='PNG'; i.save()
    F=bpy.data.materials.new(body.name); F.use_nodes=True; n=N(F); I=lambda im: n('ShaderNodeTexImage',image=im).outputs[0]; s=n('ShaderNodeSeparateColor',i={0:I(O)}).outputs; b=n.b.inputs
    n.set(b['Base Color'],I(D)); n.set(b['Roughness'],s[1]); n.set(b['Metallic'],s[2]); n.set(b['Normal'],n('ShaderNodeNormalMap',i={'Color':I(NM)}).outputs[0]); n.set(b['Emission Color'],I(E)); b['Emission Strength'].default_value=1.
    me.materials.clear(); me.materials.append(F)
    for p in me.polygons: p.material_index=0
else:
    for name,(m,*_) in COL.items(): next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs['Metallic'].default_value=METAL[name]
md=body.modifiers.new('Armature','ARMATURE'); md.object=arm; body.parent=arm
# ================================================================ animations (trot, garde, coup de patte)
FPS=60; sc.render.fps=FPS; rest={b.name:b.matrix_local.copy() for b in ad.bones}; head={b.name:b.head_local.copy() for b in ad.bones}; order=[b.name for b in ad.bones]; par={b.name:b.parent.name if b.parent else None for b in ad.bones}
def rx(a): return Matrix.Rotation(a,4,'X')
def pose(k,body_=(0,0,0),pitch=0.,spine=0.,neck=0.,headr=0.,jaw=0.,tail=0.,sway=0.,feet=None):
    """Pose complète : corps d'abord, puis chaque patte résolue par angle vers son appui."""
    W={}; dl=Vector(body_)*S; h=head['Hips']; W['Hips']=Matrix.Translation(h+dl)@rx(pitch)@Matrix.Translation(-h)
    def child(n,a,z=0.): p=W[par[n]]; q=head[n]; W[n]=p@Matrix.Translation(q)@Matrix.Rotation(z,4,'Z')@rx(a)@Matrix.Translation(-q)
    child('Spine',spine); child('Neck',neck); child('Head',headr); child('Jaw',jaw); child('Sole',0)
    for i in range(6): child(f'Tail{i+1}',tail*(1+.15*i),sway*(.4+.2*i))
    for L,(dy,dz,fa) in (feet or {}).items():
        up,lo=L+'_Upper',L+'_Lower'; en=L+('_Paw' if L[0]=='F' else '_Foot'); root=W[par[up]]@head[up]; pw=L+'_Paw'
        A=(head[lo]-head[up]).length; B=(head[en]-head[lo]).length
        piv=P(590 if L[0]=='F' else 1136,793,LX if L[1]=='L' else -LX)*S                # la patte roule sur ses doigts : ni glisse ni passage sous le sol
        ank=piv+rx(fa)@(head[pw]-piv)+Vector((0,dy,dz))*S; tg=ank if L[0]=='F' else ank+rx(fa*.9)@(head[en]-head[pw])
        v=tg-root; v.x=0; D_=min(v.length,(A+B)*.9995); base=math.atan2(v.z,v.y); c=math.acos(max(-1,min(1,(A*A+D_*D_-B*B)/(2*A*D_)))); sg=1 if L[0]=='F' else -1
        a1=base+c*sg if L[0]=='F' else base+c*sg; r0=head[lo]-head[up]; kn=root+Vector((0,math.cos(a1),math.sin(a1)))*A; kn.x=head[lo].x
        th=a1-math.atan2(r0.z,r0.y); W[up]=Matrix.Translation(root)@rx(th)@Matrix.Translation(-head[up]); q0=head[en]-head[lo]; e=root+Vector((0,math.cos(base),math.sin(base)))*D_-kn; W[lo]=Matrix.Translation(kn)@rx(math.atan2(e.z,e.y)-math.atan2(q0.z,q0.y))@Matrix.Translation(-head[lo])
        wp=W[lo]@head[en]
        if L[0]=='F': W[pw]=Matrix.Translation(wp)@rx(fa)@Matrix.Translation(-head[pw])
        else: r0=head[pw]-head[en]; W[en]=Matrix.Translation(wp)@rx(fa*.9)@Matrix.Translation(-head[en]); wa=W[en]@head[pw]; W[pw]=Matrix.Translation(wa)@rx(fa)@Matrix.Translation(-head[pw])
    for n in order:
        M=W[n]@rest[n]; loc=rest[n].inverted()@M if not par[n] else (W[par[n]]@rest[n]).inverted()@M
        pb=arm.pose.bones[n]; pb.rotation_mode='QUATERNION'; pb.matrix_basis=loc; q=pb.rotation_quaternion.copy(); l=LAST.get(n)
        if l and l.dot(q)<0: pb.rotation_quaternion=-q
        LAST[n]=pb.rotation_quaternion.copy(); pb.keyframe_insert('rotation_quaternion',frame=k); 
        if not par[n]: pb.keyframe_insert('location',frame=k)
LEGS=('FL','FR','BL','BR'); ACT=[]
def clip(name,frames,fn,step=1):
    global LAST; LAST={}; a=bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action=a
    for k in range(0,frames+1,step): fn(k,k/frames)
    for ly in a.layers:
        for st in ly.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for p in fc.keyframe_points: p.interpolation='LINEAR'
    a.use_fake_user=True; ACT.append(a); return a
tau=2*math.pi; ST=3.2; DUTY=.42                                      # trot : foulée d'appui de 5 unités, diagonales en phase
def trot(k,t):
    F={}
    for L in LEGS:
        u=(t+(0 if L in('FL','BR') else .5))%1; st=ST
        if u<DUTY: q=u/DUTY; F[L]=(st*(q-.5),0,0. if q<.55 else ((q-.55)/.45)**2*.55)
        else: q=(u-DUTY)/(1-DUTY); e=q*q*(3-2*q); F[L]=(st*(.5-e),(.80 if L[0]=='F' else .50)*math.sin(math.pi*q),.55*(1-e)+(.55 if L[0]=='F' else .15)*math.sin(math.pi*q))
    pose(k,(0,0,-.62+.09*math.cos(2*tau*t)),.02*math.sin(2*tau*t),.02*math.sin(2*tau*t+1),.10+.03*math.sin(2*tau*t),-.08-.03*math.sin(2*tau*t+.6),0,.10+.05*math.sin(2*tau*t),.10*math.sin(tau*t),F)
def guard(k,t): b=math.sin(tau*t); pose(k,(0,0,-.10+.035*b),0,.008*b,.03*math.sin(tau*t-.5),.02*math.sin(tau*2*t),.0,.05+.03*b,.16*math.sin(tau*t),{L:(0,0,0) for L in LEGS})
def ez(t,a,b): x=max(0,min(1,(t-a)/(b-a))); return x*x*(3-2*x)
def strike(k,t):
    w=ez(t,0,.28)-ez(t,.40,.52); h=ez(t,.36,.50)-ez(t,.62,1.); F={L:(0,0,0) for L in LEGS}; up=w+h*.55
    F['FR']=(.55*w-2.1*h,1.9*w+1.55*h,.9*w-.55*h); lift=.10*w+.03*h
    pose(k,(0,.45*w-.55*h,-.30*w-.12*h),-lift,-.10*w-.02*h,-.16*w+.20*h,.10*w-.10*h,.34*(ez(t,.22,.42)-ez(t,.60,.9)),-.20*up,0,F)
clip('Walk',22,trot); clip('Idle',150,guard,3); clip('Attack',55,strike)
arm.animation_data.action=None
for pb in arm.pose.bones: pb.matrix_basis=Matrix()
sc.render.fps=FPS
bpy.ops.export_scene.gltf(filepath=os.path.abspath(out),export_format='GLB',export_image_format='JPEG',export_jpeg_quality=88,export_animations=True,export_animation_mode='ACTIONS',export_optimize_animation_size=True)
print('PET ecrit',out,os.path.getsize(out)//1024,'Ko')
