"""Créature violette (pet par défaut) : lisse le modèle d'origine, pose de vraies écailles, crocs, griffes et épines,
puis cuit peau, relief, rugosité et éclairs. blender -b --python tools/pet_creature.py -- source.glb dossier_masques sortie.glb [taille]"""
import bpy,bmesh,sys,math,random,os
import numpy as np
from mathutils import Vector,Matrix,kdtree
from mathutils.bvhtree import BVHTree
src,wd,out=sys.argv[sys.argv.index('--')+1:][:3]; SIZE=int(sys.argv[-1]) if sys.argv[-1].isdigit() else 2048
random.seed(4); rng=np.random.default_rng(4)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); sc=bpy.context.scene
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); body=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
for o in list(bpy.data.objects):
    if o.type=='MESH' and o is not body: bpy.data.objects.remove(o)
arm.data.pose_position='REST'
img={n:bpy.data.images.load(os.path.abspath(f'{wd}/{n}.png')) for n in('mask','fill')}; img['mask'].colorspace_settings.name='Non-Color'
def pixels(im): a=np.empty(im.size[0]*im.size[1]*4,np.float32); im.pixels.foreach_get(a); return a.reshape(im.size[1],im.size[0],4)
MK=pixels(img['mask'])
def sample(uv): h,w=MK.shape[:2]; return MK[int(min(max(uv[1],0),.9999)*h),int(min(max(uv[0],0),.9999)*w)]
# --- maillage : soudure, morceaux roses aplatis, lissage
bm=bmesh.new(); bm.from_mesh(body.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-4); uvl=bm.loops.layers.uv.active
bm.verts.ensure_lookup_table(); bm.normal_update()
mask=np.zeros((len(bm.verts),4)); 
for v in bm.verts: mask[v.index]=np.mean([sample(l[uvl].uv) for l in v.link_loops],0) if v.link_loops else 0
limb=lambda c: c.z<.02 and c.y>-.45 or c.z<-.35
bad={v for v in bm.verts if mask[v.index][2]>.25 and limb(v.co)}
seeds=[v.co.copy() for v in bad]
for _ in range(2): bad|={e.other_vert(v) for v in list(bad) for e in v.link_edges}
for _ in range(60):
    new={v:sum((e.other_vert(v).co for e in v.link_edges),Vector())/len(v.link_edges) for v in bad if v.link_edges}
    for v,c in new.items(): v.co=v.co.lerp(c,.6)
print('PET roses',len(seeds),'zone',len(bad))
reg=bm.verts.layers.float_color.new('zone')      # r = bouche, g = griffes, b = rose à recolorer
bm.verts.ensure_lookup_table()
for v in bm.verts:
    c=v.co; mouth=c.y<-.79 and -.02<c.z<.12 and abs(c.x)<.055 and c.y>-.96
    v[reg]=(0,0,1. if v in bad else 0,1)
bm.to_mesh(body.data); bm.free()
sub=body.modifiers.new('s','SUBSURF'); sub.levels=1; sub.render_levels=1; sub.boundary_smooth='PRESERVE_CORNERS'
bpy.context.view_layer.objects.active=body; body.select_set(True)
while body.modifiers[0]!=sub: bpy.ops.object.modifier_move_up(modifier='s')
bpy.ops.object.modifier_apply(modifier='s')
dec=body.modifiers.new('d','DECIMATE'); dec.ratio=.62; dec.use_collapse_triangulate=True
bpy.ops.object.modifier_move_to_index(modifier='d',index=0); bpy.ops.object.modifier_apply(modifier='d')
me=body.data; dg=bpy.context.evaluated_depsgraph_get()
for p in me.polygons: p.use_smooth=True
bv=BVHTree.FromPolygons([v.co for v in me.vertices],[p.vertices[:] for p in me.polygons]); kd=kdtree.KDTree(len(me.vertices))
for v in me.vertices: kd.insert(v.co,v.index)
kd.balance(); names=[g.name for g in body.vertex_groups]
def weights(p): return [(names[g.group],g.weight) for g in me.vertices[kd.find(p)[1]].groups if g.weight>.01]
# --- matières
def mat(n): m=bpy.data.materials.new(n); m.use_nodes=True; return m
class N:
    def __init__(s,m): s.t=m.node_tree; s.b=next(n for n in s.t.nodes if n.type=='BSDF_PRINCIPLED')
    def __call__(s,ty,**k):
        n=s.t.nodes.new(ty); ins=k.pop('i',{}); [setattr(n,a,v) for a,v in k.items()]
        for a,v in ins.items(): s.set(n.inputs[a],v)
        return n
    def set(s,i,v):
        if hasattr(v,'links'): s.t.links.new(v,i)
        else: i.default_value=v
    def math(s,op,a,b=0.,c=0.): return s('ShaderNodeMath',operation=op,i={0:a,1:b,2:c}).outputs[0]
    def ss(s,x,a,c,lo=0.,hi=1.): return s('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP',i={0:x,1:a,2:c,3:lo,4:hi}).outputs[0]
    def mix(s,f,a,b): n=s('ShaderNodeMix',data_type='RGBA'); s.set(n.inputs[0],f); s.set(n.inputs[6],a); s.set(n.inputs[7],b); return n.outputs[2]
    def noise(s,v,sc,d=4.,r=.55): return s('ShaderNodeTexNoise',i={'Vector':v,'Scale':sc,'Detail':d,'Roughness':r}).outputs[0]
    def vor(s,v,sc,f='DISTANCE_TO_EDGE'): return s('ShaderNodeTexVoronoi',feature=f,i={'Vector':v,'Scale':sc}).outputs['Distance']
    def bump(s,h,d,n=None):
        x=s('ShaderNodeBump',i={'Height':h,'Distance':d,'Strength':1.});
        if n: s.set(x.inputs['Normal'],n)
        return x.outputs[0]
sk=mat('peau'); n=N(sk); co=n('ShaderNodeTexCoord').outputs['Object']
warp=n('ShaderNodeVectorMath',operation='ADD',i={0:co,1:n('ShaderNodeVectorMath',operation='SCALE',i={0:n('ShaderNodeTexNoise',i={'Vector':co,'Scale':9.}).outputs[1],'Scale':.05}).outputs[0]}).outputs[0]
uv=n('ShaderNodeUVMap',uv_map=me.uv_layers[0].name).outputs[0]
T=lambda k: n('ShaderNodeTexImage',image=img[k],i={0:uv}).outputs[0]
M=n('ShaderNodeSeparateColor',i={0:T('mask')}).outputs; C=T('fill'); lum=n('ShaderNodeRGBToBW',i={0:C}).outputs[0]
Z=n('ShaderNodeSeparateColor',i={0:n('ShaderNodeVertexColor',layer_name='zone').outputs[0]}).outputs; xyz=n('ShaderNodeSeparateXYZ',i={0:co}).outputs
dG,dP=M[1],n.math('MAXIMUM',Z[2],n.math('MULTIPLY',M[2],n.ss(xyz[2],.0,.05,1,0)))
pores=n.ss(n.vor(warp,60.),0,.16); cob=n.ss(n.vor(warp,24.),0,.13); fine=n.noise(co,130.,3.)
fold=n('ShaderNodeVectorMath',operation='MULTIPLY',i={0:warp,1:(1.,.55,1.6)}).outputs[0]; wr=n.math('ABSOLUTE',n.math('SUBTRACT',n.noise(fold,16.,5.,.6),.5)); wr=n.ss(wr,0,.07)
back=n.ss(xyz[2],-.05,.18); face=n.ss(xyz[1],-.70,-.62)          # visage : pavage plus fin
cobf=n.math('MULTIPLY',back,face); H1=n('ShaderNodeMix',i={0:cobf,2:pores,3:cob}).outputs[0]
skin=n('ShaderNodeValToRGB',i={0:n.math('MULTIPLY',lum,1.)}); cr=skin.color_ramp
cr.elements[0].position=.0; cr.elements[0].color=(.014,.011,.020,1); cr.elements[1].position=.42; cr.elements[1].color=(.40,.315,.335,1)
for p,c in ((.03,(.028,.022,.040,1)),(.09,(.088,.068,.106,1)),(.20,(.200,.157,.194,1))): e=cr.elements.new(p); e.color=c
var=n.mix(n.ss(n.noise(co,5.,3.),.35,.65),(.75,.72,1.0,1),(1.18,1.05,.88,1))
col=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(col.inputs[6],skin.outputs[0]); n.set(col.inputs[7],var); col=col.outputs[2]
gr=n('ShaderNodeValToRGB',i={0:lum}); gr.color_ramp.elements[0].color=(.004,.012,.010,1); gr.color_ramp.elements[1].position=.40; gr.color_ramp.elements[1].color=(.055,.17,.115,1)
bel=n.math('MULTIPLY',n.ss(n('ShaderNodeSeparateXYZ',i={0:n('ShaderNodeNewGeometry').outputs['Normal']}).outputs[2],.25,-.45),n.ss(xyz[2],-.22,-.05)); wm=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(wm.inputs[6],col); wm.inputs[7].default_value=(1.45,1.12,.82,1); col=n.mix(n.math('MULTIPLY',bel,.85),col,wm.outputs[2])   # ventre plus chaud
col=n.mix(dG,col,gr.outputs[0]); col=n.mix(dP,col,(.060,.047,.064,1))
cav=n.math('MULTIPLY',n('ShaderNodeMapRange',i={0:H1,1:0.,2:1.,3:.70,4:1.}).outputs[0],n('ShaderNodeMapRange',i={0:wr,1:0.,2:1.,3:.86,4:1.}).outputs[0])
c2=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(c2.inputs[6],col); n.set(c2.inputs[7],n('ShaderNodeCombineColor',i={0:cav,1:cav,2:cav}).outputs[0]); col=c2.outputs[2]
# bouche, oreilles et griffes gardent leur teinte d'origine, un peu plus profonde
sep=n('ShaderNodeSeparateColor',i={0:C}).outputs; warm=n.ss(n.math('SUBTRACT',sep[0],sep[2]),.015,.07)
head=n.ss(xyz[1],-.60,-.66); low=n.ss(xyz[2],-.40,-.44); keep=n.math('MULTIPLY',warm,n.math('MAXIMUM',n.math('MULTIPLY',head,n.ss(xyz[2],.235,.215)),low)); keep=n.math('MULTIPLY',keep,n.math('SUBTRACT',1.,dP))
deep=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(deep.inputs[6],C); deep.inputs[7].default_value=(.62,.40,.36,1)
col=n.mix(keep,col,deep.outputs[2])
nz=n('ShaderNodeSeparateXYZ',i={0:n('ShaderNodeNewGeometry').outputs['Normal']}).outputs[2]; mouth=n.ss(n.math('ABSOLUTE',xyz[0]),.054,.044)   # palais, langue et fond de gueule
for q in (n.ss(xyz[2],.022,.034),n.ss(xyz[2],.138,.124),n.ss(xyz[1],-.925,-.905),n.ss(xyz[1],-.79,-.81),n.math('MAXIMUM',n.ss(nz,-.2,0),n.ss(xyz[2],.07,.09))): mouth=n.math('MULTIPLY',mouth,q)
col=n.mix(mouth,col,(.13,.022,.026,1))
# les éclairs sont tracés après cuisson, texel par texel
n.set(n.b.inputs['Base Color'],col); n.b.inputs['Emission Strength'].default_value=0.
rough=n('ShaderNodeMix',i={0:H1,2:.80,3:.58}).outputs[0]; rough=n.math('ADD',rough,n.math('MULTIPLY',n.math('SUBTRACT',fine,.5),.12)); n.set(n.b.inputs['Roughness'],n.math('SUBTRACT',rough,n.math('MULTIPLY',keep,.2)))
hc=n('ShaderNodeMapRange',i={0:cobf,3:.0015,4:.0032}).outputs[0]; b=n.bump(H1,hc); b=n.bump(wr,.0022,b); b=n.bump(lum,.016,b); b=n.bump(fine,.00035,b); n.set(n.b.inputs['Normal'],b)
def simple(name,c0,c1,rough,sc,stretch,bd=.002,emit=None,hue=False):
    m=mat(name); n=N(m); a=n('ShaderNodeVertexColor',layer_name='zone').outputs[0]; s=n('ShaderNodeSeparateColor',i={0:a}).outputs   # r = longueur, g = travers, b = hasard
    v=n('ShaderNodeCombineXYZ',i={0:n.math('MULTIPLY',s[0],stretch),1:n.math('MULTIPLY',s[1],sc),2:n.math('MULTIPLY',s[2],37.)}).outputs[0]
    f=n.noise(v,1.,4.,.6); t=n.math('ADD',n.ss(s[0],0,1),n.math('MULTIPLY',n.math('SUBTRACT',f,.5),.7)); base=n.mix(t,c0,c1)
    h=n('ShaderNodeMapRange',i={0:s[2],1:0.,2:1.,3:.72,4:1.2}).outputs[0]; mu=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(mu.inputs[6],base); n.set(mu.inputs[7],n('ShaderNodeCombineColor',i={0:h,1:h,2:h}).outputs[0])
    if hue:                                                         # chaque écaille a sa nuance, sa nervure et sa pointe claire
        a_=n.math('FRACT',n.math('MULTIPLY',s[2],7.3)); tint=n.mix(a_,(.70,.86,1.10,1),(1.35,1.18,.70,1)); m2=n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY',i={0:1.}); n.set(m2.inputs[6],mu.outputs[2]); n.set(m2.inputs[7],tint)
        rib=n.ss(n.math('ABSOLUTE',n.math('SUBTRACT',s[1],.5)),.07,.0); tip=n.ss(s[0],.72,1.); mu=n('ShaderNodeMix',data_type='RGBA'); n.set(mu.inputs[0],n.math('MULTIPLY',n.math('MAXIMUM',rib,tip),.45)); n.set(mu.inputs[6],m2.outputs[2]); mu.inputs[7].default_value=(.080,.150,.095,1)
    n.set(n.b.inputs['Base Color'],mu.outputs[2]); n.b.inputs['Roughness'].default_value=rough; n.set(n.b.inputs['Normal'],n.bump(f,bd))
    if emit: n.b.inputs['Emission Color'].default_value=emit; n.b.inputs['Emission Strength'].default_value=1.
    return m
MT={'ecaille':simple('ecaille',(.007,.022,.022,1),(.034,.092,.058,1),.62,26.,2.6,.0035,hue=True),'epine':simple('epine',(.10,.055,.10,1),(.50,.30,.50,1),.35,7.,1.5),
    'griffe':simple('griffe',(.035,.022,.018,1),(.16,.10,.07,1),.30,7.,1.5),'croc':simple('croc',(.30,.19,.10,1),(.72,.62,.46,1),.25,6.,1.5),
    'oeil':simple('oeil',(.30,.10,.85,1),(.45,.18,1.,1),.12,1.,1.,0,(.62,.30,1.,1))}
_=[None]
(_:=N(MT['oeil'])).set(_.b.inputs['Emission Color'],_.mix(_.ss(_('ShaderNodeSeparateColor',i={0:_('ShaderNodeVertexColor',layer_name='zone').outputs[0]}).outputs[0],.88,.97),_.mix(_.ss(_('ShaderNodeSeparateColor',i={0:_('ShaderNodeVertexColor',layer_name='zone').outputs[0]}).outputs[0],.25,.62),(.01,.0,.05,1),(.10,.003,.52,1)),(.72,.50,1.,1)))
parts=[]
def part(mt,V,F,Zc,p,smooth):
    m=bpy.data.meshes.new(mt); m.from_pydata(V,[],F); o=bpy.data.objects.new(mt,m); sc.collection.objects.link(o); m.materials.append(MT[mt])
    a=m.color_attributes.new('zone','FLOAT_COLOR','POINT'); [setattr(a.data[i],'color',(*z,1)) for i,z in enumerate(Zc)]
    for q in m.polygons: q.use_smooth=smooth
    for g,w in weights(p): o.vertex_groups.new(name=g).add(range(len(V)),w,'REPLACE')
    parts.append(o)
def horn(mt,p,d,l,r,bend=Vector(),n=8,k=5,flat=1.):
    """Cône courbe (croc, griffe, épine) planté en p vers d."""
    d=d.normalized(); u=d.orthogonal().normalized(); w=d.cross(u); V=[];Zc=[];F=[];h=random.random()
    for i in range(k):
        t=i/k; c=p+d*l*t+bend*t*t; rr=r*(1-t)**.8
        for j in range(n): a=2*math.pi*j/n; V.append(c+(u*math.cos(a)+w*math.sin(a)*flat)*rr); Zc.append((t,j/n,h))
    V.append(p+d*l+bend); Zc.append((1,.5,h))
    for i in range(k-1):
        for j in range(n): F.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
    F+=[((k-1)*n+j,(k-1)*n+(j+1)%n,k*n) for j in range(n)]; part(mt,V,F,Zc,p,True)
def leaf(p,nm,t,l,w,lift):
    """Écaille en feuille : arête centrale, pointe relevée, dessous fermé."""
    s=t.cross(nm).normalized(); f=(t*math.cos(lift)+nm*math.sin(lift)).normalized(); up=s.cross(f).normalized(); up=up if up.dot(nm)>0 else -up; h=random.random(); q=p-nm*w*.10-f*l*.12
    pr=[(0,.60,.08),(.22,.98,.17),(.48,.90,.19),(.75,.52,.12),(1,0,.0)]; V=[];Zc=[]
    for a,b,c in pr[:-1]:
        for x,y in ((-b,0),(0,c),(b,0)): V.append(q+f*l*a+s*w*.5*x+up*w*(y-abs(x)*.05)+nm*l*.16*a*a); Zc.append((a,.5+x*.5,h))
    V.append(q+f*l+nm*l*.16); Zc.append((1,.5,h)); V.append(q+f*l*.35-up*w*.08); Zc.append((.2,.5,h)); F=[]
    for i in range(3): a=i*3; F+=[(a,a+1,a+4,a+3),(a+1,a+2,a+5,a+4)]
    F+=[(9,10,12),(10,11,12),(0,3,13),(3,6,13),(6,9,13),(9,12,13),(12,11,13),(11,8,13),(8,5,13),(5,2,13)]; part('ecaille',V,[x[::-1] for x in F] if s.cross(f).dot(nm)<0 else F,Zc,p,False)
# --- écailles du dos : semis espacé sur la zone verte
att=me.color_attributes.get('zone'); uvd=me.uv_layers[0].data; gv=np.zeros(len(me.vertices)); cnt=np.zeros(len(me.vertices))
for l in me.loops: gv[l.vertex_index]+=sample(uvd[l.index].uv)[1]; cnt[l.vertex_index]+=1
gv/=np.maximum(cnt,1); me.calc_loop_triangles(); tri=[t for t in me.loop_triangles]; ar=np.array([t.area*max(0,np.mean([gv[i] for i in t.vertices])-.25) for t in tri]); ar/=ar.sum()
pick=rng.choice(len(tri),22000,p=ar); got=[]; 
def size(p): return .060 if p.y<-.15 else max(.024,.058-.036*min(1,(p.y+.15)/1.0))
def seat(p,nm,k=1.,lift=None):
    t=Vector((p.x*.55 if p.y<.1 else 0,1,-abs(p.x)*.5)); t=(t-nm*t.dot(nm)).normalized(); s=size(p)*k*random.uniform(.85,1.15); leaf(p,nm,t,s*1.45,s*.95,random.uniform(.14,.30) if lift is None else lift)
ridge=[]; y=-.50
while y<.84:                                                     # crête médiane, plus haute
    h=bv.ray_cast(Vector((0,y,2)),Vector((0,0,-1)))
    if h[0]: ridge.append(h[0]); s=size(h[0]); got.append((h[0],s*.55)); seat(h[0],h[1],1.2,.36)
    y+=size(Vector((0,y,0)))*.62
for i in pick:
    a=rng.dirichlet((1,1,1)); p=sum((me.vertices[k].co*float(w) for k,w in zip(tri[i].vertices,a)),Vector()); nm=tri[i].normal.copy()
    if p.y<-.56 or p.y>.86 or nm.z<-.1: continue
    r=size(p)*.46
    if any((p-q).length<max(r,rr) for q,rr in got): continue
    got.append((p,r)); seat(p,nm)
print('PET ecailles',len(got))
# --- épines des coudes et jarrets
cl=[]
for p in seeds:
    for c in cl:
        if (c[0]/c[1]-p).length<.13: c[0]+=p; c[1]+=1; break
    else: cl.append([p.copy(),1])
for s in (-1,1):
    for zone,(l,r,cnt_) in {'coude':(.17,.017,3),'jarret':(.10,.013,3)}.items():
        pts=[p for p in seeds if p.x*s>0 and ((p.y<.05 and p.z>-.3) if zone=='coude' else (p.y>.36 and -.27<p.z<-.08))]
        if not pts: print('PET manque',zone,s); continue
        c=sum(pts,Vector())/len(pts); hit=bv.find_nearest(c); print('PET',zone,s,[round(x,3) for x in c],len(pts))
        for i in range(cnt_):
            q=hit[0]+Vector((0,0,(i-1)*.034)); q,nm=bv.find_nearest(q)[:2]; d=(nm*.5+Vector((s*.12,1,.75 if zone=='coude' else .45))).normalized()
            horn('epine',q-d*.012,d,l*(1.15-.28*i if zone=='coude' else 1-.2*abs(i-1)),r,Vector((0,0,l*.12)))
# --- yeux et crocs
for s in (-1,1):
    e=Vector((s*.0755,-.89,.2165)); q,nm=bv.find_nearest(e)[:2]; R=.0195; V=[];Zc=[];F=[]; c=q-nm*R*.45; X=nm.orthogonal().normalized(); X=(Vector((0,0,1))-nm*nm.z).normalized(); Y=nm.cross(X)
    for i in range(9):
        for j in range(14): th=i/9*math.pi*.5; a=j/14*2*math.pi; V.append(c+nm*R*math.cos(th)*.75+(X*math.sin(a)*.62+Y*math.cos(a))*R*math.sin(th+.0001)); Zc.append((1-i/9,j/14,.6))
    for i in range(8):
        for j in range(14): F.append((i*14+j,i*14+(j+1)%14,(i+1)*14+(j+1)%14,(i+1)*14+j))
    part('oeil',V,F,Zc,q,True)
    U=Vector((0,0,1))
    horn('croc',Vector((s*.050,-.918,.125)),Vector((-s*.08,-.05,-1)),.062,.0115,Vector((0,.012,0))); horn('croc',Vector((s*.028,-.945,.118)),Vector((0,-.05,-1)),.026,.0065)
    horn('croc',Vector((s*.046,-.878,.030)),Vector((s*.02,-.12,1)),.055,.0110,Vector((0,.010,0))); horn('croc',Vector((s*.022,-.893,.030)),Vector((0,-.1,1)),.024,.006)
    for i in range(3):
        horn('croc',Vector((s*(.054+.003*i),-.892+.024*i,.120-.003*i)),Vector((0,0,-1)),.024-.003*i,.0068)
        if i==0: horn('croc',Vector((s*(.050+.002*i),-.856+.022*i,.032+.012*i)),Vector((0,0,1)),.022-.003*i,.0062)
feet={}
lu=pixels(img['fill']); hh,ww=lu.shape[:2]
for l in me.loops:
    v=me.vertices[l.vertex_index]
    if v.co.z>-.40: continue
    u=uvd[l.index].uv; c=lu[int(min(max(u[1],0),.9999)*hh),int(min(max(u[0],0),.9999)*ww)]
    if c[0]>.50 and c[0]-c[2]>.03 and c[0]-c[1]<.16: feet.setdefault((v.co.x>0,v.co.y<0),[]).append(v.co.copy())
for k,P in feet.items():
    cs=[]
    for p in P:
        for c in cs:
            if (c[0]/c[1]-p).length<.036: c[0]+=p; c[1]+=1; c[2].append(p); break
        else: cs.append([p.copy(),1,[p]])
    cs=sorted((c for c in cs if c[1]>3 and (c[0]/c[1]).y<(-.6 if k[1] else .36)),key=lambda c:-c[1])[:4]; print('PET griffes',k,[([round(x,3) for x in c[0]/c[1]],c[1]) for c in cs])
    for c in cs:
        m=c[0]/c[1]; back=max(c[2],key=lambda p:p.y+p.z*.6); horn('griffe',back.lerp(m,.35)+Vector((0,.012,.002)),Vector((m.x*.18*(1 if k[1] else .2),-1,-.12)),.070,.0135,Vector((0,0,-.022)),8,5)
# --- éclairs : marche irrégulière sur la peau, avec ramifications de plus en plus fines
SEG=[]
def bolt(p,d,L,r,depth=0):
    p,nm=bv.find_nearest(p)[:2]; d=(d-nm*d.dot(nm)).normalized(); d0=d; done=0.
    while done<L:
        st=random.uniform(.008,.022); a=random.gauss(0,.62); e=(d0*.62+d*.38); e=(e-nm*e.dot(nm)).normalized(); d=(e*math.cos(a)+nm.cross(e)*math.sin(a)).normalized()
        q,nm=bv.find_nearest(p+d*st)[:2]; k=1-.75*done/L; SEG.append((*p,*q,r*k*1.2)); done+=st
        if depth<2 and random.random()<(.30 if depth==0 else .16): a=random.choice((-1,1))*random.uniform(.5,1.1); bolt(q,d*math.cos(a)+nm.cross(d)*math.sin(a),(L-done)*random.uniform(.25,.6)+.012,r*k*.6,depth+1)
        p=q; d0=(d0-nm*d0.dot(nm)).normalized()
for s in (-1,1):
    for y,z,a,L,r in ((.19,.16,-88,.27,.0036),(.27,.10,-100,.12,.0022),(.34,-.17,8,.11,.0022),(-.13,.27,-80,.16,.0030),(-.05,.24,-72,.13,.0024),(-.38,.29,-86,.20,.0040),(-.33,.05,-118,.17,.0030),(-.41,-.17,-80,.11,.0022),(-.55,.31,200,.13,.0034),(-.56,.22,170,.15,.0032),(-.60,.13,20,.11,.0026),(-.47,.09,-70,.12,.0026),(-.19,.10,-60,.10,.0022),(-.76,.19,-35,.10,.0024),(.44,-.28,-85,.09,.0020)):
        h=bv.ray_cast(Vector((s*1.,y,z)),Vector((-s,0,0)))
        if h[0]: a=math.radians(a); bolt(h[0],Vector((0,math.cos(a),math.sin(a))),L,r)
    bolt(Vector((s*.034,-.93,.29)),Vector((s*.10,.75,.62)),.30,.0032); bolt(Vector((s*.085,-.88,.27)),Vector((s*.25,.9,.25)),.16,.0024)
print('PET eclairs',len(SEG))
# --- assemblage, UV neuf, cuisson
sk_i=body.data.materials; sk_i.clear(); sk_i.append(sk); old=me.uv_layers[0].name
for o in parts: o.data.uv_layers.new(name=old)
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; body.select_set(True); bpy.context.view_layer.objects.active=body; bpy.ops.object.join(); me=body.data
nu=me.uv_layers.new(name='bake'); me.uv_layers.active=nu; nu.active_render=True
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.0015,area_weight=.4); bpy.ops.uv.average_islands_scale()
bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=.0015); bpy.ops.object.mode_set(mode='OBJECT')
print('PET triangles',len(me.polygons),'sommets',len(me.vertices))
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.render.bake.margin=6
def bake(kind,name,data,samples=1,**k):
    im=bpy.data.images.new(name,SIZE,SIZE,float_buffer=False); im.colorspace_settings.name='Non-Color' if data else 'sRGB'
    for m in me.materials: t=m.node_tree; x=t.nodes.new('ShaderNodeTexImage'); x.image=im; t.nodes.active=x
    sc.cycles.samples=samples; bpy.ops.object.bake(type=kind,**k); return im
A=bake('AO','ao',True,24); D=bake('DIFFUSE','col',False,3,pass_filter={'COLOR'}); NM=bake('NORMAL','nor',True,3); R=bake('ROUGHNESS','rou',True,2); E=bake('EMIT','emi',False,3)
for m in me.materials: q=N(m); q.set(q.b.inputs['Emission Color'],q('ShaderNodeTexCoord').outputs['Object']); q.b.inputs['Emission Strength'].default_value=1.
PI=bpy.data.images.new('pos',SIZE,SIZE,float_buffer=True); PI.colorspace_settings.name='Non-Color'
for m in me.materials: x=m.node_tree.nodes.new('ShaderNodeTexImage'); x.image=PI; m.node_tree.nodes.active=x
sc.cycles.samples=1; bpy.ops.object.bake(type='EMIT'); pos=pixels(PI)[...,:3].reshape(-1,3); od=np.argsort(pos[:,1]); py=pos[od,1]; near=np.full(len(pos),9.,np.float32)   # distance au trait, en rayons
for s_ in SEG:
    a_,b_,r_=np.array(s_[:3]),np.array(s_[3:6]),s_[6]; R_=r_*7; i0,i1=np.searchsorted(py,(min(a_[1],b_[1])-R_,max(a_[1],b_[1])+R_)); ix=od[i0:i1]; P_=pos[ix]; ok=(np.abs(P_[:,0]-a_[0])<.03+R_)&(np.abs(P_[:,2]-a_[2])<.03+R_); ix=ix[ok]; P_=P_[ok]
    e_=b_-a_; t_=np.clip((P_-a_)@e_/max(1e-9,e_@e_),0,1)[:,None]; near[ix]=np.minimum(near[ix],np.linalg.norm(P_-a_-e_*t_,axis=1)/r_)
near[np.abs(pos).sum(1)<1e-6]=9.; near=near.reshape(SIZE,SIZE); em=pixels(E); core=np.clip(1.25-near,0,1)[...,None]; mid=np.exp(-(near/1.7)**2)[...,None]; halo=np.exp(-(near/4.)**2)[...,None]
em[...,:3]=np.clip(em[...,:3]+halo*(.20,.05,.42)*np.float32(.55)+mid*(.42,.16,.95)*np.float32(.75)+core*(.45,.45,.30),0,1); E.pixels.foreach_set(em.ravel())
ao=pixels(A)[...,0]; d=pixels(D); ro=pixels(R)[...,0]
d[...,:3]*=(.50+.50*np.clip(ao*1.1,0,1))[...,None]; D.pixels.foreach_set(d.ravel())        # creux assombris : l'occlusion n'est pas lue partout sur téléphone
orm=np.ones_like(d); orm[...,0]=ao; orm[...,1]=np.clip(ro,.05,1); orm[...,2]=0; O=bpy.data.images.new('orm',SIZE,SIZE); O.colorspace_settings.name='Non-Color'; O.pixels.foreach_set(orm.ravel())
tmp=os.path.dirname(os.path.abspath(out)); base=os.path.splitext(os.path.basename(out))[0]
for i,nm_ in ((D,'c'),(NM,'n'),(O,'o'),(E,'e')): i.filepath_raw=f'{tmp}/{base}-{nm_}.png'; i.file_format='PNG'; i.save()
F=mat('Creature'); n=N(F); I=lambda im: n('ShaderNodeTexImage',image=im).outputs[0]
n.set(n.b.inputs['Base Color'],I(D)); s=n('ShaderNodeSeparateColor',i={0:I(O)}).outputs; n.set(n.b.inputs['Roughness'],s[1]); n.set(n.b.inputs['Metallic'],s[2]); n.set(n.b.inputs['Normal'],n('ShaderNodeNormalMap',i={'Color':I(NM)}).outputs[0]); n.set(n.b.inputs['Emission Color'],I(E)); n.b.inputs['Emission Strength'].default_value=1.
me.materials.clear(); me.materials.append(F)
for p in me.polygons: p.material_index=0
me.uv_layers.remove(me.uv_layers[old]); 
for a in list(me.color_attributes): me.color_attributes.remove(a)
arm.data.pose_position='POSE'
# marche d'origine : les pattes avant passaient 15 cm sous le sol ; on replie la jambe (deux os) juste assez
walk=next(a for a in bpy.data.actions if 'Walk' in a.name); ad_=arm.animation_data; [setattr(t,'mute',True) for t in ad_.nla_tracks]; keep0=ad_.action; ad_.action=walk
if walk.slots: ad_.action_slot=walk.slots[0]
GI={p:[v.index for v in me.vertices if any(body.vertex_groups[x.group].name==p+'_Paw' and x.weight>.5 for x in v.groups)] for p in ('FL','FR','BL','BR')}; ground=min(v.co.z for v in me.vertices); MW=body.matrix_world; fix=[]
def deformed():
    e=body.evaluated_get(bpy.context.evaluated_depsgraph_get()); m=e.to_mesh(); c=np.empty(len(m.vertices)*3,np.float32); m.vertices.foreach_get('co',c); e.to_mesh_clear(); return c.reshape(-1,3)
f0,f1=map(int,walk.frame_range)
for f in range(f0,f1+1):
    sc.frame_set(f); c=deformed(); M={}
    for l,ix in GI.items():
        dz=ground-float(c[ix,2].min())
        if dz<=0: continue
        u,lo,pw=(arm.pose.bones[l+'_'+q] for q in ('Upper','Lower','Paw')); S0,K0,W0=u.matrix.translation.copy(),lo.matrix.translation.copy(),pw.matrix.translation.copy(); W1=W0+Vector((0,0,dz)); a,b_=(K0-S0).length,(W0-K0).length
        d=W1-S0; D_=min(d.length,(a+b_)*.999); e=d.normalized(); side=K0-S0; side=(side-e*side.dot(e)).normalized(); ca=(a*a+D_*D_-b_*b_)/(2*a*D_); K1=S0+e*a*ca+side*a*math.sqrt(max(0,1-ca*ca))
        R1=(K0-S0).rotation_difference(K1-S0).to_matrix().to_4x4(); R2=(W0-K0).rotation_difference(W1-K1).to_matrix().to_4x4(); T_=Matrix.Translation
        mu=T_(S0)@R1@T_(-S0)@u.matrix; ml=T_(K1)@R2@T_(-K0)@lo.matrix; mp=T_(W1-W0)@pw.matrix
        fix+=[(f,n_,arm.convert_space(pose_bone=q,matrix=m_,from_space='POSE',to_space='LOCAL') if False else (pm@q.parent.bone.matrix_local.inverted()@q.bone.matrix_local).inverted()@m_) for n_,q,m_,pm in ((u.name,u,mu,u.parent.matrix.copy()),(lo.name,lo,ml,mu),(pw.name,pw,mp,ml))]
for f,n_,m_ in fix:
    pb=arm.pose.bones[n_]; sc.frame_set(f); q=m_.to_quaternion(); q0=pb.rotation_quaternion.copy(); q=-q if q.dot(q0)<0 else q; pb.rotation_quaternion=q; pb.keyframe_insert('rotation_quaternion',frame=f)
print('PET pattes corrigées',len(fix)//3); ad_.action=keep0; [b_.matrix_basis.identity() for b_ in arm.pose.bones]
# respiration à l'arrêt : seuls le haut du corps, la gueule et la queue bougent, les pattes restent posées
idle=bpy.data.actions.new('Idle'); keep_=arm.animation_data.action if arm.animation_data else None; arm.animation_data_create(); [setattr(t,'mute',True) for t in arm.animation_data.nla_tracks]; arm.animation_data.action=idle
from mathutils import Quaternion
fps=sc.render.fps; NF=int(2.6*fps)
for b_,ax,amp,ph in (('Neck','X',.045,0),('Head','X',.035,.9),('Jaw','X',.05,1.4),('TailBase','Z',.12,.4),('TailTip','Z',.22,1.3)):
    pb=arm.pose.bones[b_]; pb.rotation_mode='QUATERNION'; r3=pb.bone.matrix_local.to_3x3(); axis=r3.inverted()@Vector((1,0,0) if ax=='X' else (0,0,1))
    for k_ in range(0,NF+1,3): t_=min(k_,NF)/NF*2*math.pi; pb.rotation_quaternion=Quaternion(axis,amp*math.sin(t_-ph)); pb.keyframe_insert('rotation_quaternion',frame=min(k_,NF))
for pb in arm.pose.bones: pb.matrix_basis.identity()
idle.use_fake_user=True; arm.animation_data.action=keep_
bpy.ops.export_scene.gltf(filepath=out,export_format='GLB',export_image_format='JPEG',export_jpeg_quality=88,export_animations=True,export_animation_mode='ACTIONS',export_tangents=False)
print('PET ecrit',out,os.path.getsize(out)//1024,'Ko')
