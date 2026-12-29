"""Raptor monture, modélisé d'après tools/work/pets/ref/raptor-monture.png : corps souple à écailles, plaques, selle, sacoches.
Cotes en pixels de la photo (jambes redressées en appui). blender -b --python tools/raptor_mount.py -- sortie.glb [taille|0 = sans cuisson]"""
import os,random
_d=os.path.dirname(os.path.abspath(__file__)); _s=open(os.path.join(_d,'pet_robot.py'),encoding='utf-8').read()
exec(_s.split('# ---------------------------------------------------------------- tête')[0])      # outils communs : plaques, câbles, vis…
random.seed(7); COL.clear(); [bpy.data.materials.remove(m) for m in list(bpy.data.materials)]
def P(px,py,x=0.): return Vector((x,(800-px)/100,(1000-py)/100))     # profil de la photo -> modèle (avant = -Y)
for a in (('peau',(.200,.172,.150),0,.62,None,6),('armure',(.050,.052,.060),.75,.42,None,1),('acier',(.135,.140,.155),.85,.38,None,1),('rouge',(.300,.014,.014),.35,.40,None,1),('chrome',(.30,.30,.31),.95,.30,None,2),('sombre',(.016,.016,.019),.4,.60,None,1),
          ('bronze',(.300,.245,.180),.95,.36,None,2),('cuir',(.075,.034,.022),0,.62,None,7),('selle',(.022,.022,.025),0,.55,None,7),('blanc',(.78,.78,.76),0,.5,None,0),('corne',(.024,.021,.022),0,.30,None,5),('crete',(.045,.046,.052),.3,.40,None,8),
          ('dent',(.66,.53,.36),0,.30,None,5),('gueule',(.20,.030,.034),0,.45,None,0),('langue',(.42,.12,.12),0,.38,None,0),('lumiere',(.35,.02,.01),0,.3,(1.,.035,.015),0),('oeil',(.4,.03,.01),0,.2,(1.,.05,.015),0),('coeur',(1.,.6,.4),0,.2,(1.,.55,.28),0)): mat(*a)
# ================================================================ corps : anneaux le long de l'échine
BODY=[(10,445,.045,.045,'Tail5'),(95,378,.15,.16,'Tail5'),(200,328,.28,.29,'Tail4'),(310,303,.42,.44,'Tail3'),(425,303,.57,.61,'Tail2'),(535,322,.74,.80,'Tail1'),(640,350,.96,1.05,'Hips'),(745,368,1.12,1.22,'Hips'),(860,378,1.14,1.26,'Spine'),
      (970,382,1.12,1.26,'Spine'),(1070,366,1.02,1.18,'Chest'),(1145,318,.80,.95,'Chest'),(1196,254,.60,.74,'Neck1'),(1236,190,.52,.63,'Neck2'),(1272,138,.50,.56,'Head')]
NB=len(BODY)
def cat(i,t,k):
    g=lambda j: BODY[max(0,min(NB-1,j))][k]; a,b,c,d=g(i-1),g(i),g(i+1),g(i+2); return .5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)
def ring(t):
    i=min(NB-2,int(t)); f=t-i; c=P(cat(i,f,0),cat(i,f,1)); e=.02; j=min(NB-2,int(max(0,t-e))); h=min(NB-2,int(min(NB-1,t+e))); u0=max(0,t-e); u1=min(NB-1,t+e)
    d=(P(cat(h,u1-h,0),cat(h,u1-h,1))-P(cat(j,u0-j,0),cat(j,u0-j,1))).normalized(); return c,d,Vector((0,d.z,-d.y))*(1 if d.y<0 else -1),max(.03,cat(i,f,2)),max(.03,cat(i,f,3))
def B(t,a,off=0.):
    """Point de la peau : t le long du corps, a = angle depuis le dos (degrés, + = côté gauche)."""
    c,d,u,rx,rz=ring(t); a=math.radians(a); return c+Vector((1,0,0))*(rx+off)*math.sin(a)+u*(rz+off)*math.cos(a)
def tOf(px):
    lo,hi=0.,NB-1.
    for _ in range(40):
        m=(lo+hi)/2
        if 800-ring(m)[0].y*100-0*0<0: pass
        if 800-100*ring(m)[0].y<px: lo=m
        else: hi=m
    return (lo+hi)/2
def prj(px,py,s,off):
    """Point (px,py) de la photo plaqué sur le flanc du côté s."""
    t=tOf(px); best=min((abs(B(t,a,off).z-P(px,py).z),a) for a in range(4,177,2))[1]; return B(t,s*best,off)
def bonesAt(t):
    i=int(min(NB-1.001,t)); f=t-i; f=f*f*(3-2*f); w={BODY[i][4]:1-f}; w[BODY[i+1][4]]=w.get(BODY[i+1][4],0)+f; return w
def boneOf(t): w=bonesAt(t); return max(w,key=w.get)
def skin(mt,R,W,smooth=80,cap=True):
    """Tube à poids mélangés : R = anneaux de points, W = poids par anneau."""
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in R]; n=len(R[0])
    for p,q in zip(V,V[1:]): [bm.faces.new((p[j],p[(j+1)%n],q[(j+1)%n],q[j])) for j in range(n)]
    if cap: bm.faces.new(V[0]); bm.faces.new(V[-1])
    o=emitpart(bm,mt,'*',smooth); o['w']=str([W[i] for i in range(len(R)) for _ in range(n)]); return o
def bodytube():
    T=[i/5 for i in range((NB-1)*5+1)]; skin('peau',[[B(t,a*15) for a in range(24)] for t in T],[bonesAt(t) for t in T])
bodytube()
def shell(mt,t0,t1,a0,a1,off=.06,th=.07,nt=3,na=5,taper=0.,point=0.,b=.018,bone=None,lift=0.):
    """Plaque qui épouse le corps entre t0 et t1, angles a0 à a1 ; taper resserre l'arrière (queue), lift relève le bord arrière."""
    bm=bmesh.new(); G=[]
    for k in (0,1):
        for i in range(nt+1):
            u=i/nt; mid=(a0+a1)/2; w=1-taper*(1-u); row=[]
            for j in range(na+1):
                v=j/na; a=mid+(a1-a0)*(v-.5)*w; tt=t0+(t1-t0)*u; tt=tt-point*(1-abs(v-.5)*2)*(1-u); row.append(bm.verts.new(B(max(0,min(NB-1,tt)),a,off+lift*(1-u)+(th if k else 0)-(0 if k else .05))))
            G.append(row)
    N=nt+1
    for i in range(nt):
        for j in range(na): bm.faces.new((G[N+i][j],G[N+i][j+1],G[N+i+1][j+1],G[N+i+1][j])); bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1]))
    for i in range(nt): bm.faces.new((G[i][0],G[N+i][0],G[N+i+1][0],G[i+1][0])); bm.faces.new((G[i][na],G[i+1][na],G[N+i+1][na],G[N+i][na]))
    for j in range(na): bm.faces.new((G[0][j],G[0][j+1],G[N][j+1],G[N][j])); bm.faces.new((G[nt][j],G[N+nt][j],G[N+nt][j+1],G[nt][j+1]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bev(bm,b,1,40); return emitpart(bm,mt,bone or boneOf((t0+t1)/2),30)
def horn(mt,bone,p,d,l,r,bend=Vector(),n=9,k=6,flat=1.,pw=.8):
    d=d.normalized(); u=d.cross(Vector((1,0,0))); u=u.normalized() if u.length>.05 else Vector((0,1,0)); w=d.cross(u); bm=bmesh.new(); ly=bm.verts.layers.float.new('tip'); R=[]
    for i in range(k):
        t=i/k; c=p+d*l*t+bend*t*t; rr=r*(1-t)**pw; row=[bm.verts.new(c+(u*math.cos(2*math.pi*j/n)+w*math.sin(2*math.pi*j/n)*flat)*rr) for j in range(n)]
        for v in row: v[ly]=t
        R.append(row)
    e=bm.verts.new(p+d*l+bend); e[ly]=1.
    for a,b in zip(R,R[1:]): [bm.faces.new((a[j],a[(j+1)%n],b[(j+1)%n],b[j])) for j in range(n)]
    [bm.faces.new((R[-1][j],R[-1][(j+1)%n],e)) for j in range(n)]; bm.faces.new(R[0]); return emitpart(bm,mt,bone,60)
# ---------------------------------------------------------------- queue et dos
Tq=[.55,1.15,1.75,2.35,2.95,3.55,4.15,4.75,5.35,5.95]
for i,(a,b) in enumerate(zip(Tq,Tq[1:])):
    k=i/9; shell('armure',a-.10,b,-58,58,.05,.05+.05*k,3,6,.10,.16,.016,lift=.06+.05*k); shell('rouge' if i in(1,4,7) else 'acier',a+.02,b-.14,-24,24,.12+.05*k,.05+.03*k,2,4,.25,.14,.014,lift=.05+.04*k)
    for s in (-1,1):
        shell('armure',a,b-.03,s*60,s*112,.04,.05+.05*k,2,3,.12,.0,.014,lift=.03+.03*k)
        if i>0: shell('lumiere',a+.14,b-.16,s*82,s*(94-3*k),.075+.05*k,.035,2,1,0,0,.006)
        shell('sombre',a+.05,b-.10,s*114,s*150,.02,.035,2,2,.1,0,.010)
for s in (-1,1):                                                    # flancs, bassin, poitrail
    shell('armure',5.9,6.9,s*28,s*80,.06,.11,4,4,.15,.10,.02); shell('armure',6.2,7.3,s*84,s*118,.05,.09,3,3,.2,0,.018); shell('acier',6.15,6.6,s*46,s*66,.17,.05,2,2,.1,0,.012); shell('lumiere',6.72,6.80,s*40,s*70,.165,.045,1,3,0,0,.006)
    shell('armure',9.05,9.95,s*30,s*70,.06,.11,3,3,0,.0,.02); shell('armure',9.35,10.35,s*74,s*118,.06,.10,3,3,0,0,.02); shell('armure',10.05,10.85,s*20,s*62,.06,.10,3,3,.05,.1,.02); shell('armure',10.45,11.1,s*68,s*112,.05,.10,2,3,0,0,.02); shell('lumiere',10.62,10.98,s*92,s*99,.145,.035,2,1,0,0,.006)
    shell('armure',7.5,8.6,s*122,s*152,.04,.07,3,2,.1,0,.016); shell('armure',8.7,9.6,s*122,s*152,.04,.07,3,2,.1,0,.016); shell('sombre',10.3,10.9,s*118,s*150,.04,.08,2,2,0,0,.016)
shell('armure',9.0,9.7,-28,28,.07,.12,3,4,0,.12,.02); shell('acier',9.75,10.5,-26,26,.07,.12,3,4,.05,.14,.02); shell('armure',10.55,11.05,-150,-210,.05,.12,2,3,0,0,.02)
for s in (-1,1): shell('lumiere',10.30,10.46,180-s*2,180-s*12,.13,.05,2,2,0,0,.004); shell('lumiere',10.42,10.62,180-s*9,180-s*17,.13,.05,2,2,0,0,.004)
# ---------------------------------------------------------------- cou : écailles d'armure couchées vers l'arrière
for i in range(6):
    t=11.05+i*.42
    for s in (-1,1):
        for a,l,r in ((16,1.05,.20),(46,.92,.20),(76,.70,.17)):
            p=B(t+.05*(a>40),s*a,.0); c,d,u,_,_=ring(t); out_=(p-c).normalized(); q=-d*.80+out_*.60+Vector((0,.15,0)); w=B(t,s*a,0)
            horn('crete' if a<60 else 'armure',boneOf(t),w-q.normalized()*.10,q,l*(1.05-.07*i)*random.uniform(.92,1.08),r,out_*-.06,7,5,.42,.7)
        if i%2==1: shell('lumiere',t-.12,t+.12,s*88,s*93,.09,.04,1,1,0,0,.004)
# ---------------------------------------------------------------- tête
def sec(y,h): return (P(y,0).y,[(x,(1000-py)/100) for x,py in h])
def hloft(mt,bone,S,smooth=60,b=0.,inset=0.,depth=.02):
    bm=bmesh.new(); R=[]
    for px,h in S: L=h+[(-x,py) for x,py in reversed(h) if x>1e-4]; R.append([bm.verts.new(P(px,py,x)) for x,py in L])
    n=len(R[0])
    for a,c in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%n],c[(i+1)%n],c[i])) for i in range(n)]
    bm.faces.new(R[0]); bm.faces.new(R[-1]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    if smooth>50:
        for _ in range(1): bmesh.ops.subdivide_edges(bm,edges=bm.edges,cuts=1,use_grid_fill=True,smooth=.6)
    bev(bm,b,1,20); return emitpart(bm,mt,bone,smooth)
hloft('peau','Head',[(1255,[(0,92),(.30,98),(.52,130),(.50,175),(.30,205),(0,212)]),(1310,[(0,74),(.36,80),(.62,112),(.62,160),(.42,190),(0,196)]),(1370,[(0,70),(.34,76),(.56,104),(.58,146),(.42,168),(0,172)]),(1430,[(0,86),(.27,92),(.42,114),(.46,148),(.36,162),(0,164)]),
  (1485,[(0,100),(.22,104),(.33,122),(.37,150),(.29,163),(0,165)]),(1518,[(0,116),(.14,119),(.23,134),(.25,154),(.19,166),(0,168)]),(1528,[(0,130),(.07,132),(.12,142),(.13,154),(.09,162),(0,163)])])
hloft('peau','Jaw',[(1285,[(0,165),(.40,168),(.54,192),(.40,222),(0,228)]),(1335,[(0,192),(.36,192),(.50,208),(.36,240),(0,248)]),(1390,[(0,220),(.31,220),(.41,234),(.28,264),(0,272)]),(1440,[(0,246),(.24,246),(.32,258),(.22,284),(0,291)]),(1470,[(0,262),(.13,262),(.19,272),(.13,290),(0,295)])])
hloft('gueule','Head',[(1300,[(0,150),(.40,152),(.46,175),(0,190)]),(1400,[(0,150),(.36,150),(.42,166),(0,169)]),(1490,[(0,150),(.24,150),(.28,163),(0,167.5)])],40); hloft('gueule','Jaw',[(1290,[(0,160),(.36,162),(.40,190),(0,200)]),(1380,[(0,206),(.30,212),(.32,228),(0,232)]),(1455,[(0,246),(.16,250),(.18,264),(0,268)])],40)
hloft('langue','Jaw',[(1310,[(0,172),(.16,174),(.20,186),(0,194)]),(1370,[(0,196),(.19,199),(.22,210),(0,216)]),(1425,[(0,226),(.14,229),(.15,238),(0,243)]),(1446,[(0,243),(.05,244),(.05,248),(0,250)])],60)
for s in (-1,1):
    for i in range(12):                                              # dents du haut, dents du bas
        u=i/11; px=1385+138*u; x=(.45-.30*u**1.6)*s; l=(.13+.09*math.sin(i*2.1)**2)*(1.15 if i in(5,9) else 1); horn('dent','Head',P(px,161+3*u,x*.93),Vector((s*.05,.10,-1)),l+.05,.040,Vector((0,.03,0)),6,4)
    for i in range(10):
        u=i/9; px=1372+92*u; py=218+42*u; x=(.37-.22*u**1.5)*s; horn('dent','Jaw',P(px,py+3,x*.92),Vector((s*.05,-.25,1)),.13+.08*math.sin(i*1.7)**2,.036,Vector((0,.03,0)),6,4)
    # oeil enfoncé sous l'arcade, joue, tempe, mâchoire
    e=P(1385,104,s*.555); lathe('sombre','Head',e-Vector((s*.16,0,0)),e+Vector((s*.015,0,0)),[(0,.17),(.9,.17),(1,.13)],14)
    prism('oeil','Head',[(1352,92),(1378,92),(1420,106),(1404,114),(1376,112),(1360,104)],s*.50,s*.600,.012,1.,.86); prism('coeur','Head',[(1366,98),(1384,97),(1406,106),(1388,109),(1374,106)],s*.55,s*.618,.008,1.,.8)
    prism('armure','Head',[(1284,48),(1330,40),(1388,58),(1436,92),(1428,102),(1384,84),(1344,80),(1300,86),(1276,70)],s*.30,s*.70,.022,.96,.86,.03); prism('rouge','Head',[(1330,54),(1378,66),(1414,86),(1382,78),(1342,70)],s*.60,s*.725,.010,1.,.9)
    prism('armure','Head',[(1292,104),(1336,98),(1352,112),(1390,122),(1424,116),(1410,132),(1366,142),(1340,164),(1304,158),(1282,130)],s*.44,s*.70,.022,1.,.86,.03); prism('acier','Head',[(1300,112),(1330,108),(1338,124),(1316,146),(1296,134)],s*.64,s*.745,.012,1.,.88); prism('lumiere','Head',[(1240,154),(1276,136),(1280,142),(1246,162)],s*.52,s*.645,.006)
    prism('armure','Head',[(1230,96),(1284,90),(1284,132),(1296,160),(1256,176),(1226,150)],s*.34,s*.62,.02,1.,.86); prism('armure','Head',[(1412,82),(1470,92),(1508,112),(1500,122),(1456,112),(1424,106)],s*.10,s*.375,.016,1.,.80); prism('sombre','Head',[(1494,122),(1508,124),(1506,132),(1494,130)],s*.18,s*.300,.006)
    prism('sombre','Jaw',[(1300,196),(1330,204),(1368,236),(1360,252),(1322,240),(1294,218)],s*.36,s*.545,.018,1.,.86); screw('Head',1318,150,s*.70,.028); screw('Head',1262,104,s*.60,.028)
    for p,l,r,a in (((1262,60),2.05,.26,.42),((1246,92),1.75,.24,.52),((1236,128),1.55,.22,.60),((1240,160),1.15,.19,.62),((1300,46),1.35,.20,.24)):     # longues crêtes à pointe rouge
        horn('crete','Head',P(p[0]+22,p[1],s*a),Vector((s*.16,1,.10-.004*(p[1]-60))),l,r,Vector((0,.12,-.38)),8,7,.42,.75)
prism('armure','Head',[(1276,44),(1330,28),(1392,44),(1440,74),(1500,100),(1492,110),(1420,92),(1370,78),(1290,76)],-.25,.25,.03,1,1); prism('acier','Head',[(1310,26),(1356,24),(1398,42),(1370,46),(1322,42)],-.14,.14,.02)
horn('crete','Head',P(1318,38),Vector((0,1,.10)),1.35,.20,Vector((0,.1,-.22)),8,7,.6,.75); horn('crete','Head',P(1284,56),Vector((0,1,.08)),1.75,.22,Vector((0,.1,-.34)),8,7,.6,.75)
# ---------------------------------------------------------------- selle, tapis à emblème, sangles, sacoches
def SP(px,py,v,o=0.):
    '''Point de la selle : drapée sur le corps aux bords (|v|=1), relevée au milieu jusqu'au profil de la photo.'''
    t=tOf(px); q=B(t,v*66,.235+o); top=B(t,0,.235).z; c=P(px,py); return Vector((q.x*(1.-.10*(1-abs(v))),c.y,q.z+max(.02,c.z-top)*(1-abs(v)**2.4)))
def saddle():
    U=[(742,228),(760,196),(792,192),(818,232),(860,262),(905,270),(950,262),(990,232),(1022,208),(1052,214),(1068,240)]; HW=[.60,.66,.66,.62,.66,.70,.68,.62,.58,.54,.46]; bm=bmesh.new(); G=[]; na=8
    for k in (0,1):
        for (px,py),hw in zip(U,HW):
            t=tOf(px); row=[]
            for j in range(na+1):
                v=j/na*2-1; row.append(bm.verts.new(SP(px,py,v,0. if k else -.10)))
            G.append(row)
    N=len(U)
    for i in range(N-1):
        for j in range(na): bm.faces.new((G[N+i][j],G[N+i][j+1],G[N+i+1][j+1],G[N+i+1][j])); bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1]))
        bm.faces.new((G[i][0],G[N+i][0],G[N+i+1][0],G[i+1][0])); bm.faces.new((G[i][na],G[i+1][na],G[N+i+1][na],G[N+i][na]))
    for j in range(na): bm.faces.new((G[0][j],G[0][j+1],G[N][j+1],G[N][j])); bm.faces.new((G[N-1][j],G[2*N-1][j],G[2*N-1][j+1],G[N-1][j+1]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); emitpart(bm,'selle','Spine',50)
    for s in (-1,1):                                                 # jonc métallique
        Q=[]
        for px,py in U: Q.append(SP(px,py,s*1.0,-.02))
        cable('bronze','Spine',Q,.050,6,3)
    for px,py in ((744,222),(1066,232)): cable('bronze','Spine',[SP(px,py,x,-.03) for x in (-1,-.8,-.55,-.25,0,.25,.55,.8,1)],.055,6,3)
saddle()
def patch(mt,bone,s,pts,off,th,b=.012,div=4):
    """Contour de la photo plaqué sur le flanc : découpé en grille fine pour suivre la courbure."""
    import mathutils.geometry as g
    E=[]; 
    for a,c in zip(pts,pts[1:]+pts[:1]): E+=[(a[0]+(c[0]-a[0])*i/div,a[1]+(c[1]-a[1])*i/div) for i in range(div)]
    cx=sum(p[0] for p in E)/len(E); cy=sum(p[1] for p in E)/len(E); rings=[[(cx+(x-cx)*k,cy+(y-cy)*k) for x,y in E] for k in (1.,.66,.33)]; bm=bmesh.new(); V=[[[bm.verts.new(prj(x,y,s,o)) for x,y in r] for r in rings]+[[bm.verts.new(prj(cx,cy,s,o))]] for o in (off-.04,off+th)]; n=len(E)
    for L in V:
        for a,c in zip(L[:2],L[1:3]): [bm.faces.new((a[i],a[(i+1)%n],c[(i+1)%n],c[i])) for i in range(n)]
        [bm.faces.new((L[2][i],L[2][(i+1)%n],L[3][0])) for i in range(n)]
    [bm.faces.new((V[0][0][i],V[0][0][(i+1)%n],V[1][0][(i+1)%n],V[1][0][i])) for i in range(n)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bev(bm,b,1,50); return emitpart(bm,mt,bone,35)
FLAP=[(826,298),(1000,296),(972,330),(950,396),(926,424),(868,420),(846,372),(838,330)]
for s in (-1,1):
    patch('selle','Spine',s,FLAP,.17,.05); cable('bronze','Spine',[prj(x,y,s,.235) for x,y in FLAP+FLAP[:1]],.045,6,3)
    for pts in ([(886,322),(893,330),(893,366),(888,382),(881,366),(881,330)],[(877,334),(877,346),(866,340),(858,330),(850,322),(868,326)],[(877,352),(877,362),(868,356),(861,345)],[(897,334),(897,346),(908,340),(916,330),(924,322),(906,326)],[(897,352),(897,362),(906,356),(913,345)]): patch('blanc','Spine',s,pts,.225,.018,.0,2)
    def band(pts,w,off=.27,mt='cuir'):                              # sangle plate le long du flanc
        C=[]; 
        for a,c in zip(pts,pts[1:]): C+=[(a[0]+(c[0]-a[0])*i/4,a[1]+(c[1]-a[1])*i/4) for i in range(4)]
        C.append(pts[-1]); bm=bmesh.new(); L=[]
        for i,(x,y) in enumerate(C):
            q=C[min(i+1,len(C)-1)]; p=C[max(i-1,0)]; dx,dy=q[0]-p[0],q[1]-p[1]; l=math.hypot(dx,dy); nx,ny=-dy/l*w,dx/l*w; L.append([bm.verts.new(prj(x+k*nx,y+k*ny,s,o)) for k,o in ((-1,off-.09),(-1,off),(1,off),(1,off-.09))])
        for a,c in zip(L,L[1:]): [bm.faces.new((a[j],a[(j+1)%4],c[(j+1)%4],c[j])) for j in range(4)]
        bm.faces.new(L[0]); bm.faces.new(L[-1]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); emitpart(bm,mt,boneOf(tOf(C[len(C)//2][0])),35)
    def buckle(x,y,w,h,bone='Spine',off=.30):
        Q=[prj(x+a*w,y+b*h,s,off) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1),(-1,-1))]; cable('bronze',bone,Q,.032,6,2); cable('bronze',bone,[prj(x,y-h,s,off),prj(x,y+h*.2,s,off+.03)],.020,6,2)
    band([(1000,262),(972,320),(955,400),(945,480),(945,505)],14); buckle(968,336,20,16); buckle(948,452,19,16)
    band([(1066,268),(1110,312),(1146,356),(1166,400)],13,.24); buckle(1126,332,18,15,'Chest',.27)
    if s>0: a=prj(1166,400,1,.22); b=prj(1166,400,-1,.22); cyl('bronze','Chest',a,b,.075,10); lathe('cuir','Chest',a.lerp(b,.12),a.lerp(b,.88),[(0,.11),(1,.11)],10)
    # sacoche
    def bag(mt,y0,y1,z0,z1,x0,x1,b): box(mt,'Hips',((x0+x1)/2*s,(P(y0,0).y+P(y1,0).y)/2,(P(0,z0).z+P(0,z1).z)/2),(abs(x1-x0),abs(y1-y0)/100,abs(z1-z0)/100),b,.22)
    bag('cuir',596,704,296,420,.86,1.42,.07); bag('selle',590,712,282,340,.84,1.50,.06); bag('cuir',636,662,300,366,1.40,1.55,.02); bag('bronze',634,664,340,356,1.44,1.58,.015); bag('selle',604,696,372,410,1.36,1.47,.03); bag('lumiere',616,656,388,402,1.44,1.50,.01)
    band([(700,290),(724,312),(752,330)],11,.20,'cuir')
# ---------------------------------------------------------------- pattes arrière
LEG={'h':(792,432),'k':(890,628),'a':(700,772),'t':(768,944)}; LX=1.34
def seg(a,b,s,x):
    """Repère le long d'un os : (u de 0 à 1, v vers l'avant en pixels) -> pixels de la photo."""
    d=Vector((b[0]-a[0],b[1]-a[1])); l=d.length; n=Vector((d.y,-d.x))/l; n=n if n.x>0 else -n; return lambda u,v: (a[0]+d.x*u+n.x*v,a[1]+d.y*u+n.y*v)
def limb(pts,W,s,n=16,sub=4):
    """Tube souple : pts (px,py,x,demi-largeur,demi-profondeur)."""
    g=lambda j,k: pts[max(0,min(len(pts)-1,j))][k]; R=[];Q=[]
    def at(i,t): return [.5*((2*g(i,k))+(g(i+1,k)-g(i-1,k))*t+(2*g(i-1,k)-5*g(i,k)+4*g(i+1,k)-g(i+2,k))*t*t+(3*g(i,k)-g(i-1,k)-3*g(i+1,k)+g(i+2,k))*t**3) for k in range(5)]
    S=[(i,j/sub) for i in range(len(pts)-1) for j in range(sub)]+[(len(pts)-2,1.)]; C=[at(*q) for q in S]
    for i,c in enumerate(C):
        p=P(c[0],c[1],c[2]*s); a=C[max(0,i-1)]; b=C[min(len(C)-1,i+1)]; d=(P(b[0],b[1],b[2]*s)-P(a[0],a[1],a[2]*s)).normalized(); x=(Vector((1,0,0))-d*d.x).normalized(); u=d.cross(x); R.append([p+x*math.cos(2*math.pi*j/n)*c[3]+u*math.sin(2*math.pi*j/n)*c[4] for j in range(n)])
        k,t=S[i]; f=t*t*(3-2*t); w={}; 
        for q,m in ((W[k],1-f),(W[min(k+1,len(W)-1)],f)):
            for b_,v in q.items(): w[b_]=w.get(b_,0)+v*m
        Q.append(w)
    skin('peau',R,Q)
def claw(bone,p,d,l,r): horn('corne',bone,p,d,l,r,Vector((0,-.10*l,-.42*l)),9,8,.8,.72)
for s in (-1,1):
    k='L' if s>0 else 'R'; T,S_,F,Z='Thigh_'+k,'Shin_'+k,'Foot_'+k,'Toe_'+k; h,kn,an,to=LEG['h'],LEG['k'],LEG['a'],LEG['t']; X=LX*s; w=lambda d: X+s*d
    limb([(*seg(h,kn,s,X)(-.10,0),1.05,.50,.90),(*seg(h,kn,s,X)(.30,0),1.28,.56,.84),(*seg(h,kn,s,X)(.72,-4),1.32,.44,.56),(*kn,1.34,.36,.42),(*seg(kn,an,s,X)(.30,-6),1.34,.33,.42),(*seg(kn,an,s,X)(.75,0),1.34,.24,.27),(*an,1.34,.23,.26),(*seg(an,to,s,X)(.45,0),1.34,.20,.20),(*to,1.34,.27,.22)],
         [{'Hips':.5,T:.5},{T:1},{T:1},{T:.5,S_:.5},{S_:1},{S_:1},{S_:.5,F:.5},{F:1},{F:.4,Z:.6}],s)
    q=seg(h,kn,s,X); f=lambda L: [q(*p) for p in L]                    # cuisse : trois grands pans et une lumière
    prism('armure',T,f([(-.22,-60),(-.30,10),(-.14,78),(.22,92),(.60,66),(.74,20),(.66,-34),(.30,-74),(0,-86)]),w(.30),w(.66),.035,1.06,.84,.05); prism('acier',T,f([(-.10,30),(.20,56),(.55,40),(.62,14),(.30,4),(0,-4)]),w(.58),w(.76),.025,1.,.88)
    prism('lumiere',T,f([(.02,44),(.10,52),(.50,30),(.44,20)]),w(.70),w(.80),.010); prism('rouge',T,f([(-.12,-46),(-.18,-8),(.16,-26),(.42,-46),(.24,-62)]),w(.60),w(.735),.02,1.,.86); prism('armure',T,f([(-.05,96),(.25,112),(.62,84),(.80,34),(.70,30),(.56,62),(.22,84)]),w(-.30),w(.36),.03,1.,.92); prism('armure',T,f([(.10,-92),(.45,-72),(.72,-42),(.64,-30),(.36,-56),(.06,-74)]),w(-.26),w(.36),.025,1.,.92)
    for u,v in ((-.12,64),(.62,6),(.04,-64)): x,y=q(u,v); screw(T,x,y,w(.68),.035)
    joint(S_,*kn,X,.30,.40); q=seg(kn,an,s,X); f=lambda L: [q(*p) for p in L]
    prism('armure',S_,f([(-.16,24),(.02,54),(.30,50),(.46,24),(.30,8),(.06,2)]),w(-.36),w(.42),.03,1.,.88,.04); prism('lumiere',S_,f([(.02,40),(.12,46),(.24,30),(.14,22)]),w(.36),w(.455),.008); prism('armure',S_,f([(.14,-50),(.44,-46),(.86,-22),(.92,-6),(.70,4),(.30,-8)]),w(-.32),w(.38),.028,1.,.88,.035); prism('acier',S_,f([(.46,20),(.80,12),(.94,18),(.88,28),(.56,38)]),w(-.24),w(.30),.02,1.,.9); prism('rouge',S_,f([(.30,-38),(.62,-30),(.60,-20),(.32,-24)]),w(.30),w(.415),.01,1.,.9)
    joint(F,*an,X,.23,.30); q=seg(an,to,s,X); f=lambda L: [q(*p) for p in L]
    prism('armure',F,f([(-.22,-20),(-.10,-38),(.30,-34),(.62,-26),(.60,-6),(.10,-2)]),w(-.27),w(.31),.026,1.,.88,.03); prism('armure',F,f([(.04,14),(.36,14),(.66,18),(.72,34),(.36,36),(.08,30)]),w(-.25),w(.29),.024,1.,.88); prism('lumiere',F,f([(.10,-26),(.46,-24),(.44,-17),(.12,-18)]),w(.26),w(.345),.008); prism('acier',F,f([(.68,-28),(.90,-26),(.96,30),(.74,30)]),w(-.30),w(.33),.022,1.,.9)
    # trois doigts à écailles, griffes courbes, ergot relevé vers l'intérieur
    for dx,ln,cl in ((-.30,.96,.86),(.02,1.16,1.0),(.34,.96,.86)):
        p0=P(to[0]+2,to[1]+6,X+s*dx*.55); Q=[p0,p0+Vector((s*dx*.35,-.42*ln,-.06)),p0+Vector((s*dx*.75,-.86*ln,-.20)),p0+Vector((s*dx*.95,-1.12*ln,-.27))]
        for i in range(3): r=(.205,.185,.165)[i]; a,b=Q[i],Q[i+1]; lathe('peau',Z,a-(b-a)*.12,b+(b-a)*.10,[(0,r*.70),(.15,r),(.5,r*.92),(.85,r*1.04),(1,r*.62)],10,70)
        lathe('peau',Z,Q[0]+Vector((0,.05,-.10)),Q[2]+Vector((0,0,-.06)),[(0,.10),(.3,.20),(.8,.19),(1,.08)],10,70); box('armure',Z,Q[1]+Vector((0,.05,.17)),(.26,.44,.08),.025,.16); claw(Z,Q[3]+Vector((0,.06,.02)),Vector((s*dx*.12,-1,.42)),cl,.200)
    p0=P(to[0]-4,to[1]-18,X-s*.30); lathe('peau',Z,p0,p0+Vector((-s*.10,-.34,.16)),[(0,.12),(.3,.17),(.8,.16),(1,.09)],10,70); horn('corne',Z,p0+Vector((-s*.10,-.28,.14)),Vector((-s*.03,-.85,.75)),1.10,.19,Vector((0,-.25,-.80)),9,9,.75,.7)
    p0=P(to[0]-14,to[1]+10,X); lathe('peau',Z,p0,p0+Vector((0,.26,-.16)),[(0,.15),(.6,.15),(1,.08)],10,70); claw(Z,p0+Vector((0,.20,-.12)),Vector((0,1,-.25)),.30,.085)
    # ------------------------------------------------------------ bras
    U,A,H='Arm_'+k,'Fore_'+k,'Hand_'+k; sh,el,wr=(1082,404),(1020,528),(1140,580); ax=1.12; Y=ax*s; w=lambda d: Y+s*d
    limb([(1088,384,.92,.34,.40),(*seg(sh,el,s,Y)(.35,0),1.08,.30,.34),(*el,1.14,.22,.25),(*seg(el,wr,s,Y)(.45,0),1.14,.20,.21),(*wr,1.12,.15,.16)],[{'Chest':.5,U:.5},{U:1},{U:.5,A:.5},{A:1},{A:.4,H:.6}],s,12)
    joint(U,*sh,Y*1.0,.36,.30); prism('armure',U,[(1040,330),(1086,316),(1130,346),(1134,404),(1104,440),(1060,428),(1034,380)],w(.02),w(.44),.035,1.1,.80,.045); prism('lumiere',U,[(1066,352),(1106,376),(1102,388),(1062,364)],w(.38),w(.475),.010); prism('rouge',U,[(1112,352),(1126,364),(1126,398),(1114,404)],w(.26),w(.40),.012,1.,.9)
    q=seg(sh,el,s,Y); prism('acier',U,[q(*p) for p in ((.42,-30),(.86,-26),(.92,16),(.60,30),(.44,24))],w(-.24),w(.32),.025,1.,.88); joint(A,*el,Y,.21,.26); q=seg(el,wr,s,Y)
    prism('armure',A,[q(*p) for p in ((-.14,-26),(.10,-34),(.60,-28),(.92,-16),(.90,8),(.50,14),(.02,18),(-.18,2))],w(-.24),w(.32),.028,1.,.86,.035); prism('acier',A,[q(*p) for p in ((.10,-14),(.60,-12),(.78,-4),(.50,4),(.10,6))],w(.28),w(.36),.014,1.,.9)
    for j,(dx,ln) in enumerate(((-.20,.92),(.02,1.10),(.22,.92))):
        p0=P(wr[0]-2,wr[1],Y+s*dx*.6); Q=[p0,p0+Vector((s*dx*.5,-.34,-.20))*ln,p0+Vector((s*dx*.8,-.50,-.62))*ln]; Q[1].x=p0.x+s*dx*.4; Q[2].x=p0.x+s*dx*.6
        Q[1]=Vector((Q[1].x,p0.y-.34*ln,p0.z-.18*ln)); Q[2]=Vector((Q[2].x,p0.y-.50*ln,p0.z-.60*ln))
        for i in range(2): r=(.115,.10)[i]; a,b=Q[i],Q[i+1]; lathe('peau',H,a-(b-a)*.12,b+(b-a)*.08,[(0,r*.7),(.15,r),(.5,r*.9),(.85,r*1.05),(1,r*.6)],8,70)
        horn('corne',H,Q[2]+Vector((0,0,.04)),Vector((0,-.25,-1)),.74*ln,.110,Vector((0,.34*ln,-.02)),8,7,.8,.72)
    lathe('peau',H,P(*wr,Y)+Vector((0,.10,.02)),P(*wr,Y)+Vector((0,-.26,-.12)),[(0,.12),(.4,.24),(.8,.22),(1,.10)],10,70)
# ================================================================ squelette
J={'Hips':(None,P(770,372),P(830,372)),'Spine':('Hips',P(830,376),P(960,380)),'Chest':('Spine',P(1010,378),P(1120,330)),'Neck1':('Chest',P(1160,300),P(1205,240)),'Neck2':('Neck1',P(1212,230),P(1245,170)),'Head':('Neck2',P(1262,150),P(1400,120)),'Jaw':('Head',P(1300,176),P(1440,266)),
   'Tail1':('Hips',P(610,340),P(490,312)),'Tail2':('Tail1',P(485,310),P(375,302)),'Tail3':('Tail2',P(370,302),P(260,314)),'Tail4':('Tail3',P(255,315),P(150,350)),'Tail5':('Tail4',P(148,350),P(12,445)),'Seat':('Spine',P(900,258),P(930,258)),'Sole':('Hips',P(800,1000),P(820,1000))}
for s,k in ((1,'L'),(-1,'R')):
    X=LX*s; Y=1.12*s; h,kn,an,to=(LEG[q] for q in 'hkat'); J['Thigh_'+k]=('Hips',P(*h,X),P(*kn,X)); J['Shin_'+k]=('Thigh_'+k,P(*kn,X),P(*an,X)); J['Foot_'+k]=('Shin_'+k,P(*an,X),P(*to,X)); J['Toe_'+k]=('Foot_'+k,P(*to,X),P(870,985,X))
    J['Arm_'+k]=('Chest',P(1082,404,Y),P(1020,528,Y)); J['Fore_'+k]=('Arm_'+k,P(1020,528,Y),P(1140,580,Y)); J['Hand_'+k]=('Fore_'+k,P(1140,580,Y),P(1180,640,Y))
S=.19; ad=bpy.data.armatures.new('RaptorRig'); arm=bpy.data.objects.new('RaptorRig',ad); sc.collection.objects.link(arm); bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT')
for n,(p,h,t) in J.items():
    e=ad.edit_bones.new(n); e.head=h*S; e.tail=t*S; e.roll=0
    if p: e.parent=ad.edit_bones[p]
bpy.ops.object.mode_set(mode='OBJECT')
for o in parts:
    o.data.transform(Matrix.Scale(S,4))
    if o['bone']=='*':
        for i,w in enumerate(eval(o['w'])):
            for b,v in w.items():
                if v>.01: (o.vertex_groups.get(b) or o.vertex_groups.new(name=b)).add([i],v,'REPLACE')
    else: o.vertex_groups.new(name=o['bone']).add(range(len(o.data.vertices)),1.,'REPLACE')
    if 'tip' not in o.data.attributes: o.data.attributes.new('tip','FLOAT','POINT')
low=min(v.co.z for o in parts for v in o.data.vertices); print('PET plus bas',round(low,4))
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); body=parts[0]; body.name='Raptor'; me=body.data; me.name='Raptor'
tr=body.modifiers.new('t','TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); print('PET triangles',len(me.polygons))
_f=open(os.path.join(_d,'pet_robot_finish.py'),encoding='utf-8').read(); exec(_f.split('# ================================================================ animations')[0])      # matières et cuisson communes
exec(open(os.path.join(_d,'raptor_mount_anim.py'),encoding='utf-8').read())
