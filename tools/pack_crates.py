# Caisses des packs mystère : modèles, matières cuites en 1K, vignettes. Couvercle séparé (« Lid »), charnière à l'arrière.
# blender -b -t 4 --factory-startup -P tools/pack_crates.py -- <dossier de travail> [recrue commando elite legende credits] [--vite]
import bpy,bmesh,math,sys,os,numpy as np
from mathutils import Vector,Matrix
A=sys.argv[sys.argv.index('--')+1:]; FAST='--vite' in A; A=[a for a in A if a!='--vite']; OUT=A[0]; WHICH=A[1:] or ['recrue','commando','elite','legende','credits']
os.makedirs(OUT,exist_ok=True); SIZE=1024; W,D,H=1.25,.78,.50                                                     # largeur, profondeur, hauteur du bas
class N:
    def __init__(s,m): s.t=m.node_tree; s.b=next(n for n in s.t.nodes if n.type=='BSDF_PRINCIPLED')
    def __call__(s,ty,**k):
        n=s.t.nodes.new(ty); ins=k.pop('i',{}); [setattr(n,a,v) for a,v in k.items()]
        for a,v in ins.items(): s.set(n.inputs[a],v)
        return n
    def set(s,i,v):
        if hasattr(v,'links'): s.t.links.new(v,i)
        else: i.default_value=v
# couleur, métal, rugosité, sorte (paint : peinture mate usée aux arêtes ; metal : brossé ; rubber ; cloth ; glow), couleur sous la peinture ou de la lumière
KHAKI,OLIVE=(.105,.098,.045),(.050,.052,.026)
MATS=dict(
 khaki=(KHAKI,0,.80,'paint',(.12,.075,.045)), olive=(OLIVE,0,.84,'paint',(.12,.075,.045)), steel=((.22,.22,.22),1,.46,'metal',None), rust=((.13,.085,.06),.75,.62,'metal',None),
 grey=((.13,.145,.165),0,.58,'paint',(.50,.52,.55)), blue=((.012,.085,.33),0,.50,'paint',(.50,.52,.55)), alu=((.46,.49,.53),1,.34,'metal',None),
 black=((.014,.014,.018),0,.62,'paint',(.20,.20,.22)), violet=((.115,.022,.33),0,.42,'paint',(.5,.45,.6)), gun=((.075,.075,.09),1,.36,'metal',None),
 gold=((.78,.46,.10),1,.27,'metal',None), goldd=((.40,.22,.045),1,.42,'metal',None), onyx=((.010,.010,.012),0,.40,'paint',(.40,.25,.06)),
 rubber=((.012,.012,.012),0,.93,'rubber',None), strap=((.085,.070,.036),0,.92,'cloth',None), foam=((.020,.020,.022),0,.95,'rubber',None), white=((.55,.54,.48),0,.85,'paint',(.10,.095,.05)),
 gblue=((.02,.05,.1),0,.4,'glow',(.10,.45,1.)), gviolet=((.05,.02,.1),0,.4,'glow',(.55,.16,1.)), ggold=((.1,.06,.02),0,.4,'glow',(1.,.55,.10)))
def material(name):
    c,metal,rough,kind,under=MATS[name]; m=bpy.data.materials.new(name); m.use_nodes=True; n=N(m); b=n.b.inputs
    co=n('ShaderNodeTexCoord').outputs['Object']; big=n('ShaderNodeTexNoise',i={'Vector':co,'Scale':4.5,'Detail':5.}).outputs[0]; fin=n('ShaderNodeTexNoise',i={'Vector':co,'Scale':150.,'Detail':3.}).outputs[0]
    mul=lambda x,y,op='MULTIPLY': n('ShaderNodeMath',operation=op,i={0:x,1:y}).outputs[0]
    ramp=lambda v,a,z,x=0.,y=1.: n('ShaderNodeMapRange',i={0:v,1:a,2:z,3:x,4:y}).outputs[0]
    def mix(f,x,y):
        e=n('ShaderNodeMix',data_type='RGBA'); n.set(e.inputs[0],f)
        for k,v in((6,x),(7,y)): n.set(e.inputs[k],(*v,1) if isinstance(v,tuple) else v)
        return e.outputs[2]
    col=mix(ramp(big,.3,.7),tuple(x*.72 for x in c),tuple(min(1,x*1.22) for x in c)); met=metal; rg=ramp(big,.3,.7,rough-.07,rough+.08)
    bevel=n('ShaderNodeBevel',samples=6,i={'Radius':.004}).outputs[0]; bump=n('ShaderNodeBump',i={'Height':fin,'Distance':.0008 if kind=='paint' else .0004}); n.set(bump.inputs['Normal'],bevel)
    if kind=='paint':                                                                                               # éclats sur les arêtes, rayures fines, poussière en bas
        g=n('ShaderNodeNewGeometry').outputs['Normal']; dt=n('ShaderNodeVectorMath',operation='DOT_PRODUCT',i={0:n('ShaderNodeBevel',samples=8,i={'Radius':.013}).outputs[0],1:g}).outputs['Value']
        old=1.6 if name in('khaki','olive','white') else 1.
        edge=ramp(dt,.995,.90); chip=ramp(n('ShaderNodeTexNoise',i={'Vector':co,'Scale':26.,'Detail':6.,'Roughness':.7}).outputs[0],.50-.04*old,.60)
        st=n('ShaderNodeTexNoise',i={'Vector':n('ShaderNodeMapping',i={'Vector':co,'Rotation':(.3,.5,.6),'Scale':(4.,90.,60.)}).outputs[0],'Scale':1.6,'Detail':2.}).outputs[0]
        scr=mul(ramp(st,.69-.02*old,.74),ramp(big,.5,.62)); wear=mul(mul(edge,chip),mul(scr,.55 if old>1 else .25),'MAXIMUM')
        col=mix(wear,col,under); met=mul(wear,.85 if old==1 else .35); rg=mul(mul(rg,mul(1.,wear,'SUBTRACT')),mul(wear,.42),'ADD')
        if old>1:
            z=n('ShaderNodeSeparateXYZ',i={0:co}).outputs[2]; dust=mul(ramp(z,.28,.0),ramp(big,.35,.65)); col=mix(mul(dust,.55),col,(.16,.125,.075))
    elif kind=='metal':
        br=n('ShaderNodeTexNoise',i={'Vector':n('ShaderNodeMapping',i={'Vector':co,'Scale':(3.,140.,140.)}).outputs[0],'Scale':1.,'Detail':2.}).outputs[0]; rg=mul(rg,ramp(br,.3,.7,-.06,.06),'ADD')
        col=mix(ramp(big,.55,.75,0.,.55),col,tuple(x*.45 for x in c))
    elif kind=='cloth':
        wv=n('ShaderNodeTexWave',i={'Vector':co,'Scale':70.}).outputs[1]; n.set(bump.inputs['Height'],wv); bump.inputs['Distance'].default_value=.0016
    n.set(b['Base Color'],col); n.set(b['Roughness'],rg); n.set(b['Normal'],bump.outputs[0]); b['Metallic'].default_value=0.
    mv=n('ShaderNodeValue'); mv.name='MET'                                                                          # métal cuit à part, dans l'émission
    if hasattr(met,'links'): e=n('ShaderNodeCombineColor',i={0:met,1:met,2:met}); e.name='METC'
    else: mv.outputs[0].default_value=met
    b['Emission Color'].default_value=(*(under if kind=='glow' else (0,0,0)),1); b['Emission Strength'].default_value=1. if kind=='glow' else 0.
    return m
class Build:
    def __init__(s): s.bm=bmesh.new(); s.lid=s.bm.faces.layers.int.new('lid'); s.names=[]; s.on=0
    def mi(s,m):
        if m not in s.names: s.names.append(m)
        return s.names.index(m)
    def finish(s,vs,m,bevel,M):
        vs=list(vs)
        if M is not None: bmesh.ops.transform(s.bm,matrix=M,verts=vs)
        for f in {f for v in vs for f in v.link_faces}: f.material_index=s.mi(m); f[s.lid]=s.on                       # avant le biseau, qui en hérite
        if bevel>0: bmesh.ops.bevel(s.bm,geom=list({e for v in vs for e in v.link_edges})+vs,offset=bevel,segments=1,affect='EDGES',profile=.5,material=-1)
    def box(s,c,d,m,bevel=.006,rot=None,taper=None):                                                                 # taper : largeur et profondeur du dessus
        vs=bmesh.ops.create_cube(s.bm,size=1.)['verts']
        for v in vs:
            t=taper if taper and v.co.z>0 else (1,1); v.co=Vector((v.co.x*d[0]*t[0],v.co.y*d[1]*t[1],v.co.z*d[2]))
        s.finish(vs,m,min(bevel,min(d)*.4),Matrix.Translation(c)@(rot.to_4x4() if rot else Matrix.Identity(4)))
    def cyl(s,c,r,h,m,axis='Z',seg=16,bevel=.004):
        vs=bmesh.ops.create_cone(s.bm,cap_ends=True,segments=seg,radius1=r,radius2=r,depth=h)['verts']; R={'Z':Matrix.Identity(4),'Y':Matrix.Rotation(math.pi/2,4,'X'),'X':Matrix.Rotation(math.pi/2,4,'Y')}[axis]
        s.finish(vs,m,bevel,Matrix.Translation(c)@R)
    def plate(s,pts,c,h,m,face='front',bevel=.003):                                                                 # découpe épaisse posée sur la face avant ou le dessus
        vs=[s.bm.verts.new((x,y,0)) for x,y in pts]; f=s.bm.faces.new(vs); e=bmesh.ops.extrude_face_region(s.bm,geom=[f]); top=[v for v in e['geom'] if isinstance(v,bmesh.types.BMVert)]
        for v in top: v.co.z=h
        al=vs+top; bmesh.ops.recalc_face_normals(s.bm,faces=list({g for v in al for g in v.link_faces}))
        s.finish(al,m,bevel,Matrix.Translation(c)@(Matrix.Rotation(math.pi/2,4,'X') if face=='front' else Matrix.Identity(4)))
star=lambda r,k=.42: [((r if i%2==0 else r*k)*math.sin(i*math.pi/5),(r if i%2==0 else r*k)*math.cos(i*math.pi/5)) for i in range(10)]
diamond=lambda r: [(0,r),(r*.72,0),(0,-r),(-r*.72,0)]
def chevron(w,h,t): return [(-w,-h),(0,0),(w,-h),(w,-h+t),(0,t),(-w,-h+t)]
def shell(b,main,rim,lining,lh,taper=None):                                                                         # bas creux + couvercle
    t=.045; z0=.05; b.on=0; b.box((0,0,z0+t/2),(W-.02,D-.02,t-.004),main)
    for y in(-1,1): b.box((0,y*(D-t)/2,z0+H/2),(W,t,H),main,.012)
    for x in(-1,1): b.box((x*(W-t)/2,0,z0+H/2),(t,D-2*t,H),main,.008)
    b.box((0,0,z0+.10),(W-2*t,D-2*t,.12),lining,.02); top=z0+H
    for y in(-1,1): b.box((0,y*(D/2-.012),top-.02),(W+.03,.05,.04),rim,.006)
    for x in(-1,1): b.box((x*(W/2-.012),0,top-.02),(.05,D-.05,.04),rim,.006)
    b.on=1; zl=top+.002
    for y in(-1,1): b.box((0,y*(D/2-.012),zl+.022),(W+.03,.05,.04),rim,.006)
    for x in(-1,1): b.box((x*(W/2-.012),0,zl+.022),(.05,D-.05,.04),rim,.006)
    b.box((0,0,zl+.04+lh/2),(W,D,lh),main,.016,taper=taper); b.box((0,0,zl+.035),(W-.10,D-.10,.03),lining,.006)
    return top,zl+.04+lh
def common(b,top,cap,bolt,foot,latch,handle):
    b.on=0
    for x in(-1,1):
        for y in(-1,1):
            b.box((x*(W/2-.06),y*(D/2-.06),.025),(.13,.13,.05),foot,.012)
            b.box((x*(W/2-.04),y*(D/2+.004),.11),(.115,.022,.13),cap,.006); b.box((x*(W/2+.004),y*(D/2-.04),.11),(.022,.115,.13),cap,.006)
            for dz in(.09,.14): b.cyl((x*(W/2-.04),y*(D/2+.018),dz),.011,.012,bolt,'Y',8,.002)
    for x in(-1,1):                                                                                                 # poignées des côtés
        for y in(-1,1): b.box((x*(W/2+.012),y*.13,.05+H*.62),(.03,.05,.075),cap,.005); b.box((x*(W/2+.028),y*.13,.05+H*.60),(.045,.028,.03),cap,.004)
        b.cyl((x*(W/2+.045),0,.05+H*.60),.016,.26,handle,'Y',12,.003)
    for x in(-1,1):                                                                                                 # fermetures : base en bas, crochet sur le couvercle
        b.on=0; b.box((x*W*.27,-(D/2+.018),top-.115),(.085,.032,.10),latch,.006); b.cyl((x*W*.27,-(D/2+.036),top-.09),.013,.10,bolt,'X',10,.002)
        b.on=1; b.box((x*W*.27,-(D/2+.024),top+.012),(.060,.020,.11),latch,.005); b.box((x*W*.27,-(D/2+.040),top-.028),(.070,.018,.026),latch,.005)
        b.on=0; b.cyl((x*W*.30,D/2+.018,top+.002),.017,.20,bolt,'X',12,.003)                                        # charnières
def recrue(b):
    top,z=shell(b,'khaki','olive','foam',.10); common(b,top,'rust','steel','rubber','rust','strap'); b.on=0
    for x in(-.44,-.15,.15,.44):
        for y in(-1,1): b.box((x,y*(D/2+.010),.05+H*.47),(.055,.026,H*.80),'olive',.008)
    for x in(-1,1):
        for y in(-1,1): b.box((x*(W/2+.008),y*.27,.05+H*.45),(.024,.05,H*.76),'olive',.008)
    b.box((0,-(D/2+.012),.30),(.22,.014,.16),'olive',.004); b.plate(star(.062),(0,-(D/2+.019),.30),.004,'white',bevel=0)
    for y in(-1,1): b.box((0,y*(D/2+.008),.105),(W-.24,.02,.05),'olive',.006)
    b.on=1
    for x in(-.44,-.15,.15,.44): b.box((x,0,z+.008),(.055,D-.04,.024),'olive',.007)
    for k in(-1,1):                                                                                                 # sangles de toile
        b.box((k*.295,0,z+.012),(.085,D+.016,.012),'strap',.003); b.box((k*.295,-(D/2+.006),z-.055),(.085,.012,.13),'strap',.003); b.box((k*.295,-(D/2+.016),z-.075),(.105,.014,.05),'steel',.004)
    b.plate(star(.105),(0,0,z+.001),.005,'white','top',0)
def commando(b):
    top,z=shell(b,'grey','alu','foam',.13,(.93,.86)); common(b,top,'alu','steel','rubber','alu','rubber'); b.on=0
    for x in(-1,1):
        b.box((x*.445,-(D/2+.008),.05+H*.50),(.20,.022,H*.46),'blue',.010)
        for k in range(4): b.box((x*.445,-(D/2+.021),.05+H*(.36+.09*k)),(.14,.010,.018),'grey',.003)
        b.box((x*.445,D/2+.008,.05+H*.5),(.20,.022,H*.46),'blue',.010)
    b.box((0,-(D/2+.008),.05+H*.50),(.52,.024,H*.62),'alu',.010); b.box((0,-(D/2+.018),.05+H*.50),(.46,.014,H*.50),'grey',.006)
    for k in range(3): b.plate(chevron(.115,.062,.030),(0,-(D/2+.025),.262+.052*k),.008,'blue',bevel=.002)
    for x in(-1,1):
        for zz in(.05+H*.23,.05+H*.77): b.cyl((x*.235,-(D/2+.022),zz),.012,.012,'steel','Y',8,.002)
    b.box((0,-(D/2+.014),top-.052),(.36,.014,.014),'gblue',.003)
    b.on=1; b.box((0,0,z+.006),(.74,.44,.026),'blue',.010)
    for x in(-1,1):
        b.box((x*.47,0,z+.004),(.075,D*.80,.030),'alu',.010); b.box((x*.42,0,z+.004),(.012,.40,.016),'gblue',.002)
        for y in(-1,1): b.cyl((x*.47,y*.25,z+.020),.013,.012,'steel','Z',8,.002)
    for k in range(3): b.plate(chevron(.13,.07,.034),(0,-.075+.062*k,z+.018),.007,'alu','top',.002)
def elite(b):
    top,z=shell(b,'black','gun','foam',.17,(.80,.66)); common(b,top,'gun','gun','rubber','violet','rubber'); b.on=0
    for x in(-1,1):
        R=Matrix.Rotation(x*math.radians(24),3,'Y')
        b.box((x*.385,-(D/2+.010),.05+H*.36),(.085,.028,H*.50),'gun',.008,R); b.box((x*.320,-(D/2+.012),.05+H*.36),(.016,.022,H*.46),'gviolet',.003,R)
        b.box((x*.53,-(D/2+.006),.05+H*.52),(.10,.018,H*.42),'violet',.006)
        for k in range(5): b.box((x*(W/2+.008),0,.12+.035*k),(.020,.17,.014),'gun',.003)
        for y in(-1,1): b.box((x*(W/2+.010),y*.255,.05+H*.52),(.020,.014,H*.60),'gviolet',.002)
    b.plate([(math.sin(i*math.pi/3)*.150,math.cos(i*math.pi/3)*.150) for i in range(6)],(0,-(D/2-.002),.05+H*.50),.024,'gun',bevel=.006); b.plate(diamond(.092),(0,-(D/2+.021),.05+H*.50),.016,'violet',bevel=.006); b.plate(diamond(.040),(0,-(D/2+.036),.05+H*.50),.006,'gviolet',bevel=.002)
    b.box((0,D/2+.006,.05+H*.5),(.8,.018,H*.5),'gun',.006)
    b.on=1; b.box((0,0,z+.008),(.62,.30,.026),'gun',.010); b.plate(diamond(.120),(0,0,z+.020),.014,'violet','top',.006)
    for x in(-1,1): b.box((x*.23,0,z+.018),(.014,.26,.014),'gviolet',.002); b.box((x*.42,0,z-.004),(.05,.42,.03),'gun',.008)
def legende(b):
    top,z=shell(b,'onyx','gold','foam',.15,(.88,.76)); common(b,top,'gold','goldd','goldd','gold','goldd'); b.on=0
    for y in(-1,1):
        b.box((0,y*(D/2+.010),.085),(W-.21,.024,.040),'gold',.006)
        for x in(-.40,.40): b.box((x,y*(D/2+.010),.05+H*.51),(.040,.026,H*.74),'gold',.007)
        for x in(-.505,.505): b.box((x,y*(D/2+.004),.05+H*.52),(.115,.014,H*.40),'goldd',.004)
    for x in(-1,1):
        for y in(-1,1): b.box((x*(W/2+.008),y*.27,.05+H*.5),(.022,.035,H*.74),'gold',.006)
    ray=[]                                                                                                          # rayons derrière l'étoile
    for i in range(32): r=.178 if i%2==0 else .135; ray.append((r*math.sin(i*math.pi/16),r*math.cos(i*math.pi/16)))
    b.plate(ray,(0,-(D/2-.002),.05+H*.50),.018,'goldd',bevel=.002); b.cyl((0,-(D/2+.018),.05+H*.50),.122,.014,'onyx','Y',28,.003); b.plate(star(.108,.45),(0,-(D/2+.022),.05+H*.50),.020,'gold',bevel=.007)
    for x in(-1,1): b.box((x*.285,-(D/2+.008),.05+H*.50),(.014,.020,H*.60),'ggold',.003)
    b.on=1
    for x in(-1,1): b.box((x*.34,0,z-.002),(.060,D*.74,.034),'gold',.010); b.box((x*.295,0,z+.004),(.012,D*.66,.018),'ggold',.002)
    for y in(-1,1): b.box((0,y*.255,z-.002),(.62,.040,.028),'gold',.008)
    b.cyl((0,0,z+.006),.165,.022,'goldd','Z',28,.004); b.plate(star(.140,.45),(0,0,z+.014),.022,'gold','top',.008)
def credits(b):
    import random; random.seed(4)
    for(x,y,n) in((-.20,.03,5),(.17,.10,8),(.05,-.20,3)):
        for k in range(n): b.cyl((x+random.uniform(-.012,.012),y+random.uniform(-.012,.012),.024+.050*k),.165,.046,'gold','Z',18,.008)
        b.cyl((x,y,.05*n+.001),.120,.008,'goldd','Z',18,.002); b.plate(star(.085,.45),(x,y,.05*n+.004),.007,'gold','top',.002)
def make(name):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; b=Build(); globals()[name](b)
    me=bpy.data.meshes.new(name); bmesh.ops.recalc_face_normals(b.bm,faces=b.bm.faces); b.bm.verts.index_update(); lids={v.index for f in b.bm.faces if f[b.lid] for v in f.verts}
    b.bm.to_mesh(me); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob)
    for m in b.names: me.materials.append(material(m))
    tris=sum(len(p.vertices)-2 for p in me.polygons)
    ob.select_set(True); bpy.context.view_layer.objects.active=ob; me.uv_layers.new(name='UVMap')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.0015); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.0015); bpy.ops.object.mode_set(mode='OBJECT')
    def lift(d):
        for i in lids: me.vertices[i].co.z+=d
        me.update()
    sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.render.threads_mode='FIXED'; sc.render.threads=4; sc.render.bake.margin=6; w=bpy.data.worlds.new('w'); sc.world=w
    def pixels(im): a=np.empty(SIZE*SIZE*4,np.float32); im.pixels.foreach_get(a); return a.reshape(SIZE,SIZE,4)
    def bake(kind,nm,data,samples,**k):
        im=bpy.data.images.new(nm,SIZE,SIZE); im.colorspace_settings.name='Non-Color' if data else 'sRGB'
        for m in me.materials: x=m.node_tree.nodes.new('ShaderNodeTexImage'); x.image=im; m.node_tree.nodes.active=x
        sc.cycles.samples=samples; bpy.ops.object.bake(type=kind,**k); return im
    q=1 if FAST else 4
    lift(4.); AO=bake('AO','ao',True,16*q); lift(-4.)                                                               # caisse ouverte : l'intérieur n'est pas noir
    C=bake('DIFFUSE','col',False,2*q,pass_filter={'COLOR'}); R=bake('ROUGHNESS','rou',True,q); E=bake('EMIT','emi',False,1); NM=bake('NORMAL','nor',True,2*q)
    for m in me.materials:
        n=N(m); mc=m.node_tree.nodes.get('METC')
        if mc: n.set(n.b.inputs['Emission Color'],mc.outputs[0])
        else: v=m.node_tree.nodes['MET'].outputs[0].default_value; n.b.inputs['Emission Color'].default_value=(v,v,v,1)
        n.b.inputs['Emission Strength'].default_value=1.
    MM=bake('EMIT','met',True,q); ao=pixels(AO)[...,0]; c=pixels(C); c[...,:3]*=(.35+.65*np.clip(ao*1.1,0,1))[...,None]; C.pixels.foreach_set(c.ravel())
    orm=np.ones_like(c); orm[...,0]=ao; orm[...,1]=np.clip(pixels(R)[...,0],.05,1); orm[...,2]=np.clip(pixels(MM)[...,0],0,1); O=bpy.data.images.new('orm',SIZE,SIZE); O.colorspace_settings.name='Non-Color'; O.pixels.foreach_set(orm.ravel())
    for i,k in((C,'c'),(NM,'n'),(O,'o'),(E,'e')): i.filepath_raw=f'{OUT}/{name}-{k}.png'; i.file_format='PNG'; i.save()
    F=bpy.data.materials.new('pack-'+name); F.use_nodes=True; n=N(F); I=lambda im: n('ShaderNodeTexImage',image=im).outputs[0]; s=n('ShaderNodeSeparateColor',i={0:I(O)}).outputs; p=n.b.inputs
    n.set(p['Base Color'],I(C)); n.set(p['Roughness'],s[1]); n.set(p['Metallic'],s[2]); n.set(p['Normal'],n('ShaderNodeNormalMap',i={'Color':I(NM)}).outputs[0])
    if any(MATS[m][3]=='glow' for m in b.names): n.set(p['Emission Color'],I(E)); p['Emission Strength'].default_value=1.
    me.materials.clear(); me.materials.append(F)
    for f in me.polygons: f.material_index=0
    objs=[ob]
    if lids:                                                                                                        # couvercle à part, origine sur la charnière
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
        for f in me.polygons: f.select=all(v in lids for v in f.vertices)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='SELECTED'); bpy.ops.object.mode_set(mode='OBJECT')
        lid=next(o for o in sc.objects if o is not ob); lid.name=lid.data.name='Lid'; ob.name=me.name='Body'; hinge=Vector((0,D/2+.018,.05+H+.002)); lid.data.transform(Matrix.Translation(-hinge)); lid.location=hinge; objs.append(lid)
    for o in objs:
        if 'lid' in o.data.attributes: o.data.attributes.remove(o.data.attributes['lid'])
        o.select_set(True)
    glb=f'{OUT}/{name}.glb'; bpy.ops.export_scene.gltf(filepath=glb,export_format='GLB',use_selection=True,export_image_format='JPEG'); print('GLB',name,tris,'triangles',os.path.getsize(glb)//1024,'Ko')
    # vignette transparente et vues de contrôle
    w.use_nodes=True; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[0].default_value=(.75,.8,.9,1); bg.inputs[1].default_value=.55
    for loc,e,sz,col in(((-2.4,-3.2,3.4),260,1.6,(1,.96,.9)),((3.2,-1.4,1.6),110,1.2,(.8,.88,1)),((.5,3.,2.6),190,1.2,(1,1,1))):
        l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=sz; l.color=col; o=bpy.data.objects.new('l',l); o.location=loc; o.rotation_euler=(Vector((0,0,.35))-Vector(loc)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
    cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; sc.cycles.samples=24 if FAST else 64; sc.cycles.use_denoising=True
    def shot(f,at,lens,res,target):
        cam.location=at; cam.rotation_euler=(Vector(target)-Vector(at)).to_track_quat('-Z','Y').to_euler(); cam.data.lens=lens; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=f; bpy.ops.render.render(write_still=True)
    sc.render.film_transparent=True; shot(f'{OUT}/icon-{name}.png',(1.9,-3.3,1.7),82 if lids else 150,(256,256),(0,0,.34) if lids else (0,0,.18))
    sc.render.film_transparent=False; shot(f'{OUT}/vue-{name}-1.png',(1.9,-3.3,1.7),62,(800,600),(0,0,.34))
    if lids: objs[1].rotation_euler.x=math.radians(-105); shot(f'{OUT}/vue-{name}-2.png',(-1.7,-3.2,2.1),52,(800,600),(0,.1,.5))
for name in WHICH: make(name)
