"""Chien robot (second pet), modélisé d'après games/pets/chien2/chien2.png : pièces rigides, une par os.
Les cotes sont lues sur le profil de la photo, en pixels. blender -b --python tools/pet_robot.py -- sortie.glb [taille|0 = sans cuisson]"""
import bpy,bmesh,sys,math,os
import numpy as np
from mathutils import Vector,Matrix
out=sys.argv[sys.argv.index('--')+1]; SIZE=int(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def P(px,py,x=0.): return Vector((x,(px-800)/100,(793-py)/100))      # profil de la photo -> modèle (avant = -Y)
parts=[]; COL={}
def mat(n,c,metal,rough,emit=None,kind=0):
    m=bpy.data.materials.new(n); m.use_nodes=True; COL[n]=(m,c,metal,rough,emit,kind); return m
for a in (('acier',(.150,.150,.156),1,.38,None,1),('sombre',(.022,.023,.027),.8,.50,None,1),('chrome',(.62,.60,.56),1,.20,None,2),('bronze',(.36,.25,.16),1,.32,None,2),
          ('cable',(.020,.021,.024),0,.55,None,3),('bleu',(.012,.055,.24),0,.42,None,3),('caoutchouc',(.012,.012,.014),0,.75,None,0),('lumiere',(.02,.10,.4),0,.2,(.06,.38,1.),0),('oeil',(.01,.05,.25),0,.1,(.004,.075,.62),0),('coeur',(.3,.6,1.),0,.1,(.42,.80,1.),0)): mat(*a)
def emitpart(bm,mt,bone,smooth=None):
    """smooth : angle en degrés au-delà duquel l'arête reste vive (None = facettes)."""
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    for f in bm.faces: f.smooth=smooth is not None
    if smooth is not None:
        for e in bm.edges: e.smooth=len(e.link_faces)==2 and e.calc_face_angle(0)<math.radians(smooth)
    m=bpy.data.meshes.new(mt); bm.to_mesh(m); bm.free(); m.materials.append(COL[mt][0]); o=bpy.data.objects.new(mt,m); sc.collection.objects.link(o); o['bone']=bone; parts.append(o); return o
def bev(bm,w,seg=1,ang=25):
    if w<=0: return
    bm.normal_update(); E=[e for e in bm.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>math.radians(ang)]
    bmesh.ops.bevel(bm,geom=E,offset=w,segments=seg,affect='EDGES',profile=.6,clamp_overlap=True)
def prism(mt,bone,pts,x0,x1,b=.03,inner=1.,outer=1.,panel=0.,shift=(0,0)):
    """Plaque : contour de profil (pixels) extrudé de x0 à x1 ; `outer` < 1 resserre la face externe en pan coupé."""
    bm=bmesh.new(); Q=[P(*p) for p in pts]; c=sum(Q,Vector())/len(Q); R=[]
    for x,k in ((x0,inner),(x1,outer)): R.append([bm.verts.new(Vector((x,c.y+(q.y-c.y)*k,c.z+(q.z-c.z)*k))) for q in Q])
    n=len(Q); f0=bm.faces.new(R[0]); f1=bm.faces.new(R[1]); [bm.faces.new((R[0][i],R[0][(i+1)%n],R[1][(i+1)%n],R[1][i])) for i in range(n)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    if panel:                                                                       # panneau en creux sur la face externe
        f=f1 if abs(x1)>abs(x0) else f0; bmesh.ops.inset_region(bm,faces=[f],thickness=panel,depth=0); bmesh.ops.inset_region(bm,faces=[f],thickness=.022,depth=-.022); bmesh.ops.inset_region(bm,faces=[f],thickness=.022,depth=.022)
    bev(bm,b,1); return emitpart(bm,mt,bone,18)
def loft(mt,bone,secs,b=.03,inset=.0,depth=.02,cap=True):
    """Sections (y, [(x,z)...] côté droit de haut en bas) mises en miroir puis reliées."""
    bm=bmesh.new(); R=[]
    for y,h in secs: L=[(x,z) for x,z in h]+[(-x,z) for x,z in reversed(h) if x>1e-4]; R.append([bm.verts.new((x,y,z)) for x,z in L])
    n=len(R[0]); F=[]
    for a,c in zip(R,R[1:]): F+=[bm.faces.new((a[i],a[(i+1)%n],c[(i+1)%n],c[i])) for i in range(n)]
    if cap: bm.faces.new(R[0]); bm.faces.new(R[-1])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    if inset: bmesh.ops.inset_individual(bm,faces=[f for f in F if f.calc_area()>.05],thickness=inset,depth=depth)
    bev(bm,b,1,18); return emitpart(bm,mt,bone,16)
def frame(a,b): d=(b-a).normalized(); u=d.cross(Vector((1,0,0))); u=u.normalized() if u.length>.05 else Vector((0,1,0)); return u,d.cross(u),d
def lathe(mt,bone,a,b,prof,n=20,smooth=40):
    """Révolution : (t le long de a->b, rayon)."""
    a,b=Vector(a),Vector(b); u,w,d=frame(a,b); L=(b-a).length; bm=bmesh.new(); R=[[bm.verts.new(a+d*t*L+(u*math.cos(i*2*math.pi/n)+w*math.sin(i*2*math.pi/n))*r) for i in range(n)] for t,r in prof]
    for p,q in zip(R,R[1:]): [bm.faces.new((p[i],p[(i+1)%n],q[(i+1)%n],q[i])) for i in range(n)]
    bm.faces.new(R[0]); bm.faces.new(R[-1]); return emitpart(bm,mt,bone,smooth)
def cyl(mt,bone,a,b,r,n=16,c=.02): L=(Vector(b)-Vector(a)).length; e=min(.45,c/max(L,1e-3)); return lathe(mt,bone,a,b,[(0,r-c),(e,r),(1-e,r),(1,r-c)],n)
def joint(bone,px,py,x,r,w):
    """Articulation : disque à étages des deux côtés de la patte."""
    w*=1.14; c=P(px,py,x); X=Vector((1,0,0)); o=1 if x>=0 else -1; a=c-X*w*o; b=c+X*w*o
    lathe('sombre',bone,a,b,[(0,r*.80),(.04,r*.90),(.20,r*.90),(.22,r*.78),(.76,r*.78),(.78,r*.95),(1,r*.95)],18)
    lathe('acier',bone,c+X*o*w*.80,c+X*o*(w+.05),[(0,r),(.6,r),(1,r*.93),(1.0,r*.72),(.62,r*.68)],22)
    lathe('chrome',bone,c+X*o*w*.9,c+X*o*(w+.035),[(.3,r*.62),(1,r*.60),(1,r*.48),(.7,r*.46)],20)
    lathe('acier',bone,c+X*o*w*.9,c+X*o*(w+.06),[(.4,r*.40),(.9,r*.40),(1,r*.35)],18)
def piston(bone,a,b,r=.10,mt='chrome'):
    a,b=Vector(a),Vector(b); cyl('sombre',bone,a,a.lerp(b,.20),r*1.18,12); lathe(mt,bone,a.lerp(b,.16),a.lerp(b,.72),[(0,r),(1,r)],12); cyl('bronze',bone,a.lerp(b,.17),a.lerp(b,.24),r*1.14,12,.012); cyl('bronze',bone,a.lerp(b,.66),a.lerp(b,.74),r*1.14,12,.012)
    cyl('acier',bone,a.lerp(b,.72),b,r*.62,8); lathe('sombre',bone,b-Vector((r*1.2,0,0)),b+Vector((r*1.2,0,0)),[(0,r),(1,r)],10)
def cable(mt,bone,Q,r=.045,n=6,seg=4):
    Q=[Vector(q) for q in Q]; C=[]; E=[2*Q[0]-Q[1]]+Q+[2*Q[-1]-Q[-2]]
    for i in range(1,len(E)-2):
        for k in range(seg):
            t=k/seg; a,b,c,d=E[i-1:i+3]; C.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    C.append(Q[-1]); bm=bmesh.new(); R=[]
    for i,p in enumerate(C):
        d=(C[min(i+1,len(C)-1)]-C[max(i-1,0)]).normalized(); u=d.cross(Vector((.31,.2,.93))).normalized(); w=d.cross(u); R.append([bm.verts.new(p+(u*math.cos(j*2*math.pi/n)+w*math.sin(j*2*math.pi/n))*r) for j in range(n)])
    for p,q in zip(R,R[1:]): [bm.faces.new((p[j],p[(j+1)%n],q[(j+1)%n],q[j])) for j in range(n)]
    bm.faces.new(R[0]); bm.faces.new(R[-1]); emitpart(bm,mt,bone,70)
def screw(bone,px,py,x,r=.035):
    o=1 if x>0 else -1; c=P(px,py,x); lathe('sombre',bone,c-Vector((.03*o,0,0)),c+Vector((.018*o,0,0)),[(.3,r),(1,r*.8),(1,r*.4),(.7,r*.3)],8)
def box(mt,bone,c,s,b=.03,rot=0.):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bmesh.ops.transform(bm,matrix=Matrix.Translation(Vector(c))@Matrix.Rotation(rot,4,'X')@Matrix.Diagonal((*s,1)),verts=bm.verts); bev(bm,b,1); return emitpart(bm,mt,bone,18)
# ---------------------------------------------------------------- tête
loft('acier','Head',[(-3.56,[(.0,6.14),(.11,6.12),(.21,6.02),(.16,5.90),(0,5.88)]),(-3.25,[(0,6.27),(.15,6.25),(.30,6.10),(.25,5.90),(0,5.87)]),(-2.98,[(0,6.42),(.20,6.40),(.40,6.18),(.34,5.90),(0,5.86)]),
  (-2.74,[(0,6.66),(.24,6.63),(.47,6.36),(.40,5.96),(0,5.88)]),(-2.40,[(0,6.92),(.30,6.90),(.655,6.46),(.52,5.98),(0,5.9)]),(-2.02,[(0,6.97),(.32,6.94),(.66,6.46),(.52,6.02),(0,5.95)]),(-1.78,[(0,6.84),(.26,6.80),(.54,6.42),(.42,6.10),(0,6.05)])],.018,.022,.022)
loft('sombre','Head',[(-3.655,[(0,6.10),(.09,6.09),(.15,6.02),(.09,5.93),(0,5.92)]),(-3.50,[(0,6.17),(.12,6.155),(.22,6.03),(.16,5.90),(0,5.89)])],.025)     # truffe
loft('acier','Jaw',[(-3.38,[(0,5.90),(.14,5.90),(.17,5.78),(.10,5.67),(0,5.66)]),(-3.0,[(0,5.90),(.25,5.90),(.28,5.74),(.16,5.61),(0,5.60)]),(-2.55,[(0,5.95),(.34,5.95),(.36,5.76),(.20,5.64),(0,5.62)]),(-2.12,[(0,6.0),(.40,6.0),(.42,5.86),(.24,5.76),(0,5.74)])],.02,.02,.014)
for s in (-1,1):
    lathe('sombre','Head',(s*.26,-2.76,6.40),(s*.422,-2.935,6.425),[(0,.145),(.75,.145),(1,.115),(1,.088),(.8,.085)],20); lathe('oeil','Head',(s*.32,-2.82,6.41),(s*.434,-2.945,6.426),[(0,.085),(.72,.08),(1,.040)],16); lathe('coeur','Head',(s*.40,-2.908,6.421),(s*.442,-2.954,6.427),[(0,.046),(.7,.043),(1,.020)],14)
    # arcade, joue, tempe : plaques posées sur la coque
    for mt,pts,x0,x1,o in (('acier',[(500,128),(530,103),(577,97),(582,118),(545,133),(512,148),(498,146)],.34,.56,.86),('acier',[(536,150),(575,138),(612,150),(606,186),(575,205),(545,200),(528,178)],.46,.69,.80),('acier',[(585,100),(616,108),(622,140),(598,140),(583,122)],.42,.66,.84)):
        prism(mt,'Head',pts,s*x0,s*x1,.022,1.,o,.05 if mt=='acier' and x1>.7 else 0)
    screw('Head',590,176,s*.69,.026); screw('Head',553,165,s*.69,.026)
    # oreille : coque facettée, creux sombre tourné vers l'avant
    bm=bmesh.new(); A=[(.36,-2.06,6.86),(.74,-1.98,6.80),(.86,-1.92,7.20),(.735,-2.10,7.84),(.50,-2.10,7.36)]; Bk=[(.42,-1.72,6.80),(.70,-1.70,6.78),(.78,-1.72,7.20),(.725,-2.00,7.78),(.55,-1.78,7.30)]
    a=[bm.verts.new((s*x,y,z)) for x,y,z in A]; b=[bm.verts.new((s*x,y,z)) for x,y,z in Bk]; f=bm.faces.new(a); g=bm.faces.new(b); [bm.faces.new((a[i],a[(i+1)%5],b[(i+1)%5],b[i])) for i in range(5)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    bmesh.ops.inset_region(bm,faces=[f],thickness=.055,depth=0); bmesh.ops.inset_region(bm,faces=[f],thickness=.02,depth=-.10); bmesh.ops.inset_region(bm,faces=[g],thickness=.05,depth=.02); bev(bm,.016,1); emitpart(bm,'acier','Head',30)
    for k in range(4):                                                # nervures, vérins et vis dans le creux de l'oreille
        t=k/3; z=6.95+.52*t; x=.62+.075*t; w=.25-.12*t; box('acier' if k%2 else 'sombre','Head',(s*x,-2.0-.035*t,z),(w,.10,.05),.012,.10)
    cyl('bronze','Head',(s*.56,-2.03,6.92),(s*.70,-2.09,7.56),.022,8,.006); cyl('chrome','Head',(s*.68,-2.01,6.92),(s*.725,-2.09,7.52),.020,8,.006)
    for x,y,z in ((.45,-2.085,6.95),(.78,-1.985,6.93)): lathe('sombre','Head',(s*x,y+.03,z),(s*x,y-.025,z),[(0,.040),(.9,.036),(1,.02)],8)
    bm=bmesh.new(); C=[(.47,-1.70,6.90),(.70,-1.67,6.90),(.75,-1.70,7.20),(.71,-1.88,7.55),(.58,-1.74,7.24)]; a=[bm.verts.new((s*x,y,z)) for x,y,z in C]; b=[bm.verts.new((s*x,y+.075,z)) for x,y,z in C]; bm.faces.new(a); g=bm.faces.new(b); [bm.faces.new((a[i],a[(i+1)%5],b[(i+1)%5],b[i])) for i in range(5)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bev(bm,.018,1); emitpart(bm,'acier','Head',30)
    lathe('sombre','Head',(s*.60,-1.98,6.78),(s*.88,-1.98,6.80),[(0,.17),(.85,.17),(1,.14),(1,.09),(.85,.08),(.85,.01)],20); lathe('chrome','Head',(s*.80,-1.98,6.79),(s*.895,-1.98,6.80),[(0,.07),(1,.055),(1,.01)],14)
box('acier','Head',(0,-2.25,6.98),(.22,.62,.09),.03,-.04); box('sombre','Head',(0,-1.72,6.52),(.72,.2,.42),.05)
# ---------------------------------------------------------------- cou
cyl('sombre','Neck',P(640,175),P(700,345),.30,18,.04)
for i in range(6): t=i/5; a=P(645,190).lerp(P(698,335),t); d=(P(700,345)-P(640,175)).normalized(); cyl('caoutchouc','Neck',a-d*.06,a+d*.06,.345+.05*t,16,.02)
for i,(pts,w) in enumerate((([(628,103),(662,122),(672,140),(640,140),(622,122)],.36),([(636,128),(690,146),(720,186),(712,200),(676,178),(640,152)],.42),([(668,176),(716,196),(744,232),(728,244),(694,216)],.47))): prism('acier','Neck',pts,-w,w,.03); prism('acier','Neck',[(x-4,y-7) for x,y in pts],-w*.55,w*.55,.025)
for s in (-1,1):
    piston('Neck',P(628,190,s*.46),P(600,316,s*.40),.085); piston('Neck',P(640,222,s*.50),P(668,280,s*.55),.07); joint('Neck',627,185,s*.44,.125,.10)
    for i,(mt,q) in enumerate((('cable',[(605,190,.30),(585,240,.34),(582,300,.32),(590,350,.28)]),('bleu',[(640,200,.36),(632,250,.46),(622,300,.42),(630,350,.36)]),('cable',[(655,190,.36),(672,240,.50),(690,280,.52),(690,330,.40)]),('bleu',[(668,185,.36),(700,225,.46),(722,250,.46),(735,280,.40)]),('cable',[(612,185,.22),(603,250,.26),(604,300,.24),(612,350,.2)]),('cable',[(650,185,.42),(655,240,.54),(662,300,.50),(668,340,.4)]))): cable(mt,'Neck',[P(x,y,s*w) for x,y,w in q],.05)
box('acier','Neck',P(578,262),(.34,.16,.34),.04,.25); cyl('sombre','Neck',P(590,215),P(580,300),.10,12)
# ---------------------------------------------------------------- thorax
loft('acier','Spine',[(-2.42,[(0,4.32),(.30,4.30),(.40,4.02),(.26,3.42),(0,3.32)]),(-2.12,[(0,4.70),(.44,4.62),(.62,4.12),(.38,3.10),(0,3.02)]),(-1.62,[(0,5.00),(.58,4.88),(.76,4.20),(.46,3.00),(0,2.94)]),(-1.00,[(0,5.28),(.60,5.16),(.80,4.40),(.50,3.06),(0,3.0)])],.03,.03,.03)
loft('sombre','Spine',[(-1.05,[(0,5.20),(.55,5.05),(.72,4.3),(.46,3.16),(0,3.1)]),(.3,[(0,5.24),(.52,5.12),(.66,4.4),(.42,3.34),(0,3.28)]),(1.7,[(0,5.06),(.40,4.96),(.46,4.45),(.30,3.88),(0,3.84)])],.04)
box('sombre','Spine',(0,-2.40,3.70),(.20,.12,.62),.03,-.12); box('acier','Spine',(0,-2.44,3.70),(.10,.10,.5),.02,-.12)
box('sombre','Spine',(0,-2.43,4.16),(.52,.12,.17),.03,-.45); box('lumiere','Spine',(0,-2.475,4.165),(.40,.08,.07),.015,-.45)
prism('acier','Spine',[(715,238),(755,226),(800,232),(822,262),(800,290),(740,280),(712,262)],-.52,.52,.04,1,1); prism('acier','Spine',[(728,226),(762,216),(796,224),(806,240),(745,244)],-.30,.30,.03)
prism('acier','Spine',[(822,252),(880,258),(898,268),(892,280),(830,274)],-.36,.36,.03); prism('acier','Spine',[(904,270),(966,268),(974,280),(960,294),(900,290)],-.32,.32,.03)
for s in (-1,1):
    # grande plaque d'épaule à trois ouïes, plaque de flanc
    prism('acier','Spine',[(588,322),(640,282),(716,256),(792,256),(832,290),(856,306),(850,372),(806,424),(786,416),(752,372),(738,322),(700,306),(660,318),(636,352),(618,400),(600,440),(578,402),(572,352)],s*.62,s*.90,.035,1.,.94)
    prism('acier','Spine',[(748,300),(790,278),(826,300),(842,316),(838,362),(804,404),(790,396),(762,360)],s*.86,s*.955,.02,1.,.93)
    for i in range(3): x=784+17*i; prism('sombre','Spine',[(x+8,290+3*i),(x+15,294+3*i),(x-2,326+3*i),(x-9,321+3*i)],s*.90,s*.972,.008); prism('caoutchouc','Spine',[(x+7,294+3*i),(x+12,297+3*i),(x-2,322+3*i),(x-6,319+3*i)],s*.95,s*.976,0)
    prism('acier','Spine',[(862,306),(902,296),(968,292),(952,330),(934,372),(860,388),(854,372)],s*.58,s*.80,.03,1.,.92,.05); prism('acier','Spine',[(826,408),(858,392),(866,440),(838,480),(800,486),(790,470),(812,448)],s*.30,s*.62,.03,1.,.9); prism('acier','Spine',[(872,392),(892,390),(890,448),(872,452)],s*.30,s*.58,.02); prism('sombre','Spine',[(640,440),(700,470),(780,478),(800,486),(760,488),(680,484),(640,466)],s*.02,s*.42,.03)
    for px,py in ((798,268),(846,384),(608,404),(650,296)): screw('Spine',px,py,s*.905)
    for px,py in ((874,318),(930,360)): screw('Spine',px,py,s*.80,.028)
    piston('Spine',P(894,400,s*.44),P(988,380,s*.46),.095)
    for mt,q in (('bleu',[(742,452,.50),(785,466,.60),(830,446,.62),(880,420,.60),(935,414,.46)]),('cable',[(724,410,.60),(745,440,.66),(780,452,.66),(815,440,.62)]),('cable',[(716,400,.62),(735,446,.60),(780,472,.58),(815,466,.55)]),('bleu',[(938,366,.50),(970,350,.56),(990,320,.56),(1018,304,.48)]),('cable',[(930,376,.46),(972,362,.54),(1000,330,.52),(1022,318,.46)]),('bleu',[(850,286,.46),(880,292,.50),(905,290,.42)]),('cable',[(900,430,.34),(960,410,.38),(1010,392,.40),(1040,380,.4)])): cable(mt,'Spine',[P(x,y,s*w) for x,y,w in q],.048)
# ---------------------------------------------------------------- bassin
loft('sombre','Hips',[(1.62,[(0,5.0),(.36,4.9),(.42,4.45),(.28,3.96),(0,3.92)]),(2.6,[(0,5.20),(.50,5.06),(.58,4.5),(.36,3.86),(0,3.8)]),(3.74,[(0,5.0),(.38,4.88),(.44,4.4),(.24,4.0),(0,3.95)])],.04)
prism('acier','Hips',[(976,268),(1046,258),(1054,274),(1030,290),(970,286)],-.40,.40,.03); prism('acier','Hips',[(1062,262),(1130,258),(1176,276),(1182,296),(1150,306),(1070,286)],-.46,.46,.04); prism('acier','Hips',[(1072,254),(1126,250),(1160,266),(1120,272)],-.25,.25,.025)
for s in (-1,1):
    prism('acier','Hips',[(1024,298),(1050,280),(1120,280),(1172,294),(1180,308),(1160,316),(1120,306),(1060,304),(1034,322),(1010,356),(1002,340)],s*.46,s*.80,.03,1.,.92); joint('Hips',988,380,s*.44,.13,.13)
    prism('sombre','Hips',[(960,400),(1010,372),(1050,380),(1040,420),(990,420)],s*.04,s*.40,.03); screw('Hips',1060,292,s*.80); screw('Hips',1150,300,s*.79)
    # ------------------------------------------------------------ patte avant
    f,b=('FL','BL') if s>0 else ('FR','BR'); X=.98*s
    U,Lw,Pw=f+'_Upper',f+'_Lower',f+'_Paw'; w=lambda d: X+s*d*1.32
    joint(U,702,367,X,.40,.27); prism('acier',U,[(652,346),(634,392),(634,430),(660,464),(690,470),(690,430),(668,400),(664,360)],w(-.20),w(.24),.03,1.,.90); prism('acier',U,[(700,408),(730,402),(736,470),(720,480),(702,470)],w(-.12),w(.16),.025,1.,.92,.03)
    piston(U,P(664,432,w(.04)),P(692,506,w(.04)),.105); prism('sombre',U,[(706,440),(742,430),(748,500),(716,512)],w(-.16),w(.08),.03); cable('cable',U,[P(742,392,w(.0)),P(758,430,w(.04)),P(750,480,w(.02)),P(735,505,w(0))],.045); cable('bleu',U,[P(650,440,w(-.10)),P(668,490,w(-.12)),P(700,520,w(-.1))],.04)
    joint(Lw,728,510,X,.255,.23); prism('acier',Lw,[(664,520),(690,508),(708,530),(738,540),(732,560),(704,574),(668,568),(658,542)],w(-.20),w(.22),.03,1.,.90,.035); prism('acier',Lw,[(738,536),(754,536),(752,566),(732,604),(722,600),(730,566)],w(-.14),w(.16),.02,1.,.92)
    piston(Lw,P(712,560,w(.09)),P(692,652,w(.09)),.10); piston(Lw,P(676,560,w(.02)),P(662,640,w(.02)),.055); piston(Lw,P(700,560,w(-.12)),P(678,650,w(-.12)),.075); cable('bleu',Lw,[P(690,560,w(-.02)),P(684,600,w(-.04)),P(672,650,w(-.02))],.035); prism('sombre',Lw,[(660,636),(700,646),(704,670),(664,668)],w(-.16),w(.14),.025)
    joint(Pw,684,684,X,.195,.21); prism('acier',Pw,[(646,664),(668,658),(672,692),(666,712),(642,706)],w(-.17),w(.18),.025,1.,.9); piston(Pw,P(672,690,w(.07)),P(652,728,w(.07)),.07); prism('sombre',Pw,[(652,700),(690,704),(676,742),(646,738)],w(-.13),w(.11),.025); joint(Pw,664,741,X,.155,.17); prism('acier',Pw,[(630,714),(652,712),(652,742),(628,740)],w(-.18),w(.18),.02,1.,.9)
    def paw(bone,x0,q):
        prism('acier',bone,[(x0+34,740),(x0+66,736),(x0+92,752),(x0+106,762),(x0+104,790),(x0+52,792),(x0+30,776)],X-.33,X+.33,.04)
        for i in range(4):
            x=X+(i-1.5)*.185; h=.075; dx=0 if i in(1,2) else 9
            prism('acier',bone,[(x0+8+dx,764),(x0+22+dx,747),(x0+46+dx,744),(x0+58+dx,770),(x0+54+dx,791),(x0+12+dx,792),(x0+2+dx,782)],x-h,x+h,.026); prism('sombre',bone,[(x0-3+dx,780),(x0+8+dx,772),(x0+14+dx,784),(x0+12+dx,792),(x0+dx,792)],x-h*.55,x+h*.55,.012); prism('caoutchouc',bone,[(x0+14+dx,788),(x0+50+dx,788),(x0+48+dx,793),(x0+16+dx,793)],x-h*.8,x+h*.8,.0)
        screw(bone,x0+88,770,X+s*.33,.03)
    paw(Pw,568,0)
    # ------------------------------------------------------------ patte arrière
    U,Lw,Ft,Pw=b+'_Upper',b+'_Lower',b+'_Foot',b+'_Paw'
    joint(U,1115,353,X,.37,.27); prism('acier',U,[(1078,330),(1046,360),(1026,410),(1022,470),(1034,514),(1056,524),(1072,494),(1092,450),(1110,404),(1096,376)],w(-.20),w(.28),.035,1.,.88,.06); prism('acier',U,[(1000,418),(1022,412),(1020,480),(1036,530),(1060,556),(1040,552),(1008,508),(996,460)],w(-.16),w(.14),.025); prism('acier',U,[(1144,344),(1168,350),(1176,386),(1158,424),(1144,418),(1150,384)],w(-.18),w(.20),.025,1.,.9)
    piston(U,P(1132,404,w(.08)),P(1126,506,w(.08)),.10); cable('bleu',U,[P(1112,410,w(0)),P(1104,450,w(.02)),P(1106,490,w(.0))],.042); cable('cable',U,[P(1120,410,w(-.1)),P(1116,450,w(-.1)),P(1112,500,w(-.1))],.042); prism('sombre',U,[(1060,400),(1130,390),(1140,440),(1130,500),(1070,510),(1050,470)],w(-.17),w(-.02),.03)
    joint(Lw,1080,507,X,.205,.22); joint(Lw,1125,510,X,.12,.17); prism('acier',Lw,[(1062,526),(1090,528),(1122,552),(1118,574),(1086,560),(1060,544)],w(-.18),w(.22),.025,1.,.9); prism('acier',Lw,[(1132,506),(1160,520),(1184,554),(1190,578),(1172,574),(1140,540)],w(-.14),w(.18),.025,1.,.92); piston(Lw,P(1108,552,w(.09)),P(1186,598,w(.09)),.095); piston(Lw,P(1096,560,w(-.1)),P(1176,606,w(-.1)),.065); cable('bleu',Lw,[P(1128,530,w(.0)),P(1160,556,w(.03)),P(1190,584,w(0))],.038); prism('sombre',Lw,[(1090,530),(1130,530),(1196,586),(1190,612),(1160,600),(1090,556)],w(-.12),w(.02),.02)
    joint(Ft,1205,606,X,.24,.22); piston(Ft,P(1200,634,w(.08)),P(1200,706,w(.08)),.095); piston(Ft,P(1182,622,w(-.08)),P(1184,700,w(-.08)),.07); prism('sombre',Ft,[(1212,626),(1222,630),(1224,700),(1208,706)],w(-.12),w(.12),.02); prism('acier',Ft,[(1172,692),(1200,690),(1206,716),(1176,718)],w(-.16),w(.17),.025,1.,.9); cable('cable',Ft,[P(1214,626,w(.13)),P(1222,664,w(.13)),P(1216,712,w(.12))],.03)
    joint(Pw,1213,728,X,.165,.18); prism('acier',Pw,[(1172,722),(1196,720),(1204,748),(1180,752),(1168,742)],w(-.17),w(.17),.02,1.,.9); paw(Pw,1114,0)
# ---------------------------------------------------------------- queue
TP=[(1168,296),(1206,328),(1236,368),(1256,412),(1272,456),(1296,496),(1354,542)]; TW=[.21,.19,.17,.155,.14,.12]
for i in range(6):
    a,c=P(*TP[i]),P(*TP[i+1]); d=(c-a).normalized(); n=Vector((0,-d.z,d.y)); w=TW[i]; h=w*.95; bm=bmesh.new(); L=[a+d*.05,a.lerp(c,.45),c-d*.03]; K=[(.82,.85),(1.,1.),(.70,.72)] if i<5 else [(.85,.9),(.8,.75),(.12,.12)]
    R=[[bm.verts.new(p+Vector((x*w*k[0],0,0))+n*z*h*k[1]) for x,z in ((-1,-.45),(-.55,-1),(.55,-1),(1,-.45),(1,.35),(.5,1),(-.5,1),(-1,.35))] for p,k in zip(L,K)]
    for p,q in zip(R,R[1:]): [bm.faces.new((p[j],p[(j+1)%8],q[(j+1)%8],q[j])) for j in range(8)]
    bm.faces.new(R[0]); bm.faces.new(R[-1]); bev(bm,.018,1); emitpart(bm,'acier',f'Tail{i+1}',30); cyl('sombre',f'Tail{i+1}',a-Vector((w*.8,0,0)),a+Vector((w*.8,0,0)),w*.55,14)
# ================================================================ carrure : poitrail élargi, pattes écartées et épaissies
LX=1.14
for o in parts:
    b=o['bone']; leg=b[:2] in('FL','FR','BL','BR')
    for v in o.data.vertices:
        c=v.co
        if leg: s_=1 if b[1]=='L' else -1; c.x=s_*(LX+(s_*c.x-.98)*(1.34 if 'Paw' in b else 1.42))
        elif b=='Spine': c.x*=1.20-.10*max(0,min(1,(c.y+.2)/1.8))
        elif b=='Hips': c.x*=1.13
        elif b=='Neck': c.x*=1.14
# ================================================================ squelette
J={'Hips':(None,P(1080,330),P(960,330)),'Spine':('Hips',P(900,320),P(720,320)),'Neck':('Spine',P(690,320),P(630,190)),'Head':('Neck',P(628,170),P(500,170)),'Jaw':('Head',P(596,196),P(480,215))}
for i in range(6): J[f'Tail{i+1}']=('Hips' if i==0 else f'Tail{i}',P(*TP[i]),P(*TP[i+1]))
for s,f,b in ((1,'FL','BL'),(-1,'FR','BR')):
    x=LX*s; J[f+'_Upper']=('Spine',P(702,367,x),P(728,510,x)); J[f+'_Lower']=(f+'_Upper',P(728,510,x),P(684,684,x)); J[f+'_Paw']=(f+'_Lower',P(684,684,x),P(620,780,x))
    J[b+'_Upper']=('Hips',P(1115,353,x),P(1080,507,x)); J[b+'_Lower']=(b+'_Upper',P(1080,507,x),P(1205,606,x)); J[b+'_Foot']=(b+'_Lower',P(1205,606,x),P(1213,728,x)); J[b+'_Paw']=(b+'_Foot',P(1213,728,x),P(1150,780,x))
J['Sole']=('Hips',P(900,793),P(880,793))                       # repère du sol pour la mise à l'échelle dans le jeu
for o in parts:                                                # pattes plus épaisses de profil, autour de l'axe de l'os
    b=o['bone']
    if b[:2] in('FL','FR','BL','BR') and 'Paw' not in b:
        _,h,t=J[b]; d=Vector((0,t.y-h.y,t.z-h.z)).normalized()
        for v in o.data.vertices: q=Vector((0,v.co.y-h.y,v.co.z-h.z)); e=q-d*q.dot(d); v.co+=e*.20
S=.10; ad=bpy.data.armatures.new('RobotDogRig'); arm=bpy.data.objects.new('RobotDogRig',ad); sc.collection.objects.link(arm); bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT')
for n,(p,h,t) in J.items():
    e=ad.edit_bones.new(n); e.head=h*S; e.tail=t*S; e.roll=0
    if p: e.parent=ad.edit_bones[p]
bpy.ops.object.mode_set(mode='OBJECT')
for o in parts:
    o.data.transform(Matrix.Scale(S,4)); o.vertex_groups.new(name=o['bone']).add(range(len(o.data.vertices)),1.,'REPLACE')
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); body=parts[0]; body.name='RobotDog'; me=body.data; me.name='RobotDog'
tr=body.modifiers.new('t','TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); print('PET triangles',len(me.polygons))
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'pet_robot_finish.py'),encoding='utf-8').read())
