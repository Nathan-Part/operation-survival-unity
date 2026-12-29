# Suite de raptor_mount.py : pose par angles et appuis (IK), clips, export.
FPS=60; sc.render.fps=FPS; rest={b.name:b.matrix_local.copy() for b in ad.bones}; head={b.name:b.head_local.copy() for b in ad.bones}; order=[b.name for b in ad.bones]; par={b.name:b.parent.name if b.parent else None for b in ad.bones}
def rx(a): return Matrix.Rotation(a,4,'X')
CLOSED=-.34                                                          # la gueule est modélisée ouverte, comme sur la photo
def pose(k,body_=(0,0,0),pitch=0.,spine=0.,chest=0.,neck=0.,neck2=0.,headr=0.,jaw=0.,tail=0.,sway=0.,turn=0.,arms=(0.,0.,0.),feet=None):
    """jaw : 0 = fermée, 1 = grande ouverte. feet[côté] = (recul, hauteur, pied, doigts)."""
    W={}; h=head['Hips']; W['Hips']=Matrix.Translation(h+Vector(body_)*S)@rx(pitch)@Matrix.Translation(-h)
    def child(n,a,z=0.): p=W[par[n]]; q=head[n]; W[n]=p@Matrix.Translation(q)@Matrix.Rotation(z,4,'Z')@rx(a)@Matrix.Translation(-q)
    for n,a,z in (('Spine',spine,0),('Chest',chest,turn*.3),('Neck1',neck,turn*.4),('Neck2',neck2,turn*.4),('Head',headr,turn*.3),('Jaw',CLOSED*(1-jaw),0),('Seat',0,0)): child(n,a,z)
    W['Sole']=Matrix.Identity(4)
    for i in range(5): child(f'Tail{i+1}',tail*(1+.12*i),sway*(.35+.22*i))
    for i,L in enumerate('LR'):
        a=arms[0]+arms[2]*(1 if i else -1); child('Arm_'+L,a); child('Fore_'+L,arms[1]); child('Hand_'+L,arms[1]*.5)
        dy,dz,fa,ta=(feet or {}).get(L,(0,0,0,0)); up,lo,en,tz=('Thigh_'+L,'Shin_'+L,'Foot_'+L,'Toe_'+L); root=W['Hips']@head[up]; tp=head[tz]+Vector((0,dy,dz))*S; tp.x=root.x; tg=tp+rx(fa)@(head[en]-head[tz])
        A=(head[lo]-head[up]).length; Bb=(head[en]-head[lo]).length; v=tg-root; D_=min(v.length,(A+Bb)*.998); bs=math.atan2(v.z,v.y); c=math.acos(max(-1,min(1,(A*A+D_*D_-Bb*Bb)/(2*A*D_))))
        a1=min((bs+c,bs-c),key=lambda q:math.cos(q)); kn=root+Vector((0,math.cos(a1),math.sin(a1)))*A; an=root+Vector((0,math.cos(bs),math.sin(bs)))*D_; ang=lambda q: math.atan2(q.z,q.y)
        W[up]=Matrix.Translation(root)@rx(a1-ang(head[lo]-head[up]))@Matrix.Translation(-head[up]); W[lo]=Matrix.Translation(kn)@rx(ang(an-kn)-ang(head[en]-head[lo]))@Matrix.Translation(-head[lo])
        W[en]=Matrix.Translation(an)@rx(fa)@Matrix.Translation(-head[en]); W[tz]=Matrix.Translation(an+rx(fa)@(head[tz]-head[en]))@rx(ta)@Matrix.Translation(-head[tz])
    for n in order:
        M=W[n]@rest[n]; loc=rest[n].inverted()@M if not par[n] else (W[par[n]]@rest[n]).inverted()@M
        pb=arm.pose.bones[n]; pb.rotation_mode='QUATERNION'; pb.matrix_basis=loc; q=pb.rotation_quaternion.copy(); l=LAST.get(n)
        if l and l.dot(q)<0: pb.rotation_quaternion=-q
        LAST[n]=pb.rotation_quaternion.copy(); pb.keyframe_insert('rotation_quaternion',frame=k)
        if n in('Hips','Sole'): pb.keyframe_insert('location',frame=k)
def clip(name,frames,fn,step=1):
    global LAST; LAST={}; a=bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action=a
    for k in range(0,frames+1,step): fn(k,k/frames)
    for ly in a.layers:
        for st in ly.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for p in fc.keyframe_points: p.interpolation='LINEAR'
    a.use_fake_user=True
tau=2*math.pi; sin,cos=math.sin,math.cos
def ez(t,a,b): x=max(0,min(1,(t-a)/(b-a))); return x*x*(3-2*x)
STAND={'L':(-.55,0,0,0),'R':(.45,0,0,0)}
def gait(duty,st,off,lift,roll,low,bob,frames,amp,jaw):
    def fn(k,t):
        F={}
        for L in 'LR':
            u=(t+(0 if L=='L' else .5))%1
            if u<duty: q=u/duty; F[L]=(st*(q-.5)+off,0,roll*ez(q,.45,1.),0.)
            else: q=(u-duty)/(1-duty); e=q*q*(3-2*q); F[L]=(st*(.5-e)+off,lift*sin(math.pi*q)**1.1,roll*(1-ez(q,.25,.95)),.75*sin(math.pi*min(1,q*1.25)) if q<.8 else 0.)
        ph=2*tau*t; pose(k,(0,0,low+bob*cos(ph-.7)),.02*sin(ph)*amp,.015*sin(ph+.6)*amp,.02*sin(ph+1.)*amp,.05*sin(ph+.4)*amp,-.04*sin(ph)*amp,-.03*sin(ph+.5)*amp,jaw,.04*sin(ph)*amp,.10*sin(tau*t),.05*sin(tau*t)*amp,(.10*sin(ph)*amp,.12*sin(ph+.8)*amp,.10*sin(tau*t)*amp),F)
    print('PET foulée',round(st*S*FPS/(duty*frames),2),'m/s'); return fn
def idle(k,t):
    b=sin(tau*t); pose(k,(0,0,-.28+.05*b),0,.008*b,.012*sin(tau*t-.4),.03*sin(tau*t-.8),-.02*b,.03*sin(tau*2*t),.10+.08*b,.04+.03*b,.16*sin(tau*t+.5),.10*sin(tau*t-1.),(.04*b,.06*sin(tau*2*t),0),STAND)
def jump(k,t):                                                       # appel, vol jambes repliées, réception
    c=ez(t,0,.12)-ez(t,.12,.24); a=ez(t,.16,.36)-ez(t,.66,.86); r=ez(t,.80,.90)-ez(t,.90,1.); F={L:(q[0]*(1-a)+(-.6 if L=='L' else 1.1)*a,1.7*a,.55*a,.6*a) for L,q in STAND.items()}
    pose(k,(0,0,-.28-.75*c+.25*a-.60*r),-.10*a+.05*r,0,-.03*a,-.06*a+.08*r,.03*a,.08*a,.35*a,.10*a,0,0,(-.35*a,.35*a,0),F)
def bite(k,t):                                                       # recul, détente du cou, mâchoires qui claquent
    w=ez(t,0,.28)-ez(t,.30,.46); h=ez(t,.30,.46)-ez(t,.62,1.); o=ez(t,.05,.30)-ez(t,.42,.50)
    pose(k,(0,.35*w-.55*h,-.28-.10*w-.25*h),-.05*w+.10*h,0,-.06*w+.12*h,-.26*w+.42*h,-.10*w+.10*h,.18*w-.42*h,o,-.10*h,0,.10*sin(math.pi*t)*h,(.10*w-.35*h,.30*w,0),STAND)
def arrive(k,t):                                                     # retombée puis rugissement
    d=1-ez(t,0,.16); r=ez(t,.14,.24)-ez(t,.24,.40); y=ez(t,.34,.52)-ez(t,.78,1.); sh=y*sin(tau*9*t)
    pose(k,(0,0,-.28+3.2*d*d-.75*r+.15*y),-.10*y+.05*r,-.02*y,-.05*y,-.12*y+.10*r,-.10*y,-.10*y+.02*sh,y*(.92+.08*sh),.10*r-.06*y,.05*sh,.03*sh,(-.30*y-.3*d,.25*y,0),{L:(q[0],q[1]+3.2*d*d,.4*d,.5*d) for L,q in STAND.items()})
def leave(k,t):                                                      # accroupi puis bond pour quitter le terrain
    c=ez(t,0,.28)-ez(t,.30,.42); a=ez(t,.32,.62); pose(k,(0,0,-.28-1.0*c+3.0*a*a),.08*c-.18*a,0,-.05*a,.10*c-.10*a,0,.10*a,.5*a,.12*a,0,0,(-.45*a,.4*a,0),{L:(q[0]*(1-a)+(.9 if L=='L' else 1.6)*a,3.0*a*a+.2*a,.75*a,.8*a) for L,q in STAND.items()})
clip('Idle',150,idle,3); clip('Walk',40,gait(.60,4.2,-.35,.85,.62,-.42,.10,40,1.,.08)); clip('Run',26,gait(.36,5.0,-.55,1.75,.85,-.70,.26,26,1.7,.22)); clip('Jump',48,jump); clip('Bite',34,bite); clip('Arrive',72,arrive); clip('Leave',50,leave)
arm.animation_data.action=None
for pb in arm.pose.bones: pb.matrix_basis=Matrix()
bpy.ops.export_scene.gltf(filepath=os.path.abspath(out),export_format='GLB',export_image_format='JPEG',export_jpeg_quality=88,export_animations=True,export_animation_mode='ACTIONS',export_optimize_animation_size=True)
print('PET ecrit',out,os.path.getsize(out)//1024,'Ko')
