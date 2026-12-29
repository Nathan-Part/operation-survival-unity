"""Matières de la map Orion Research (béton futuriste, sols mouillés, panneaux, écrans, ciel). Reprend les outils de city_textures.py sans le modifier.
python tools/orion_textures.py dossier dossier_polyhaven/tex dossier_textures_urban [noms…]"""
import sys, os, shutil
HERE = os.path.dirname(os.path.abspath(__file__)); ONLY = sys.argv[4:]; URB = sys.argv[3]
exec(open(f'{HERE}/city_textures.py', encoding='utf-8').read().split("concrete('plaster',")[0])
from PIL import Image, ImageDraw, ImageFont
want = lambda n: not ONLY or n in ONLY
F = f'{HERE}/../Assets/_Game/Art/UI/Fonts/Barlow'
def font(s, k='-SemiBold'): return ImageFont.truetype(F+k+'.ttf', s)
def panel_h(rows, cols, w=.003, shift=0.): return seams(rows, cols, w, shift)
def bolts(pts, r=.006):
    m = np.zeros((N, N))
    for x, y in pts: d = np.hypot(((X-x+.5) % 1)-.5, ((Y-y+.5) % 1)-.5); m = np.maximum(m, 1-ss(r*.7, r, d))
    return m
if want('beton'):
    s = panel_h((.0, .5), (.0, .5), .003, .25); concrete('opanel', '938d86', '4d4946', 'aba59d', s, .5, .5, .18, photo='concrete_wall_008')
    concrete('oconc', '8d8780', '4a4643', 'a7a19a', None, .45, .4, .12, photo='concrete_wall_008')
if want('sombre'):       # tôle anthracite à panneaux
    s = panel_h((.0, .62), (.0, .5), .0035, .25); f = fbm(5); b = bolts([(x+dx, y+dy) for x in (0, .25, .5, .75) for y in (0, .62) for dx in (.03, -.03) for dy in (.03, -.03)]); scr = ss(.66, .8, fbm(4, 4, 60))*ss(.5, .7, fbm(6, 3))
    c = rgb('34363b')*(.82+.36*f)[..., None]*(1+.03*np.clip(grain(.8)*2, -2, 2))[..., None]; c = mix(c, rgb('6d6b69'), scr*.35); c = mix(c, rgb('16171a'), np.clip(s+.8*gaussian_filter(s, 9, mode='wrap')*2, 0, 1)*.8); c = mix(c, rgb('5b4634'), ss(.6, .85, fbm(22, 4, 3))*.22)
    save('odark', c, -s*.13+b*.05+fbm(40, 3)*.012, .46+.2*(f-.5)+.12*(fbm(20)-.5), 6, np.full((N, N), .35))
if want('sols'):         # dalles extérieures mouillées : la rugosité fait les flaques
    def wet(name, base, dark, photo, sm, lo, hi, amt, tile=.0):
        ph = scan(photo, base, 1.2); p = ss(.36, .56, fbm(3, 5)); c = mix(ph[0], rgb(dark), p*.38); c = mix(c, rgb(dark), ss(.5, .9, fbm(6))*.4); c = mix(c, rgb('0b0c0f'), sm*.85); h = fbm(30, 4)*.05*(1-p)-sm*.14
        ph = (ph[0], ph[1]*(1-.88*p)[..., None], ph[2]); c = mix(c, rgb('62656d'), p*.75*(1-sm)); save(name, c, h, hi-(hi-lo)*p*amt+.08*(fbm(24)-.5)*(1-p)+sm*.2, 5, .75*p*(1-sm), ph=ph)      # film d'eau : F0 relevé par un peu de « métal », sinon les néons ne s'y voient que de très loin
    wet('ofloor', '54555a', '27292e', 'concrete_floor_worn_001', panel_h((.0, .5), (.0, .5), .0035, .25), .035, .36, 1.)
    wet('oroad', '47484d', '212327', 'asphalt_02', np.zeros((N, N)), .04, .44, 1.)
    s = panel_h((.0, .333, .667), (.0, .333, .667), .002); f = fbm(4); save('oint', mix(rgb('646a73')*(.84+.32*f)[..., None], rgb('17181b'), s*.9)*(1+.02*np.clip(grain(.7)*2, -2, 2))[..., None], -s*.05, .05+.10*ss(.45, .8, fbm(7))+s*.3, 5, .8*(1-s))
    s = panel_h((.0, .5), (.0, .5), .003); save('ogris', mix(rgb('63666c')*(.9+.2*fbm(4))[..., None], rgb('25272b'), s*.9), -s*.1+fbm(40, 3)*.01, .5+.15*(fbm(8)-.5), 5, np.full((N, N), .1))
if want('toits'):        # étanchéité de toiture, sèche : pas de flaques vues d'hélicoptère
    s = panel_h((.0, .5), (.0, .333, .667), .003); f = fbm(5, 5); save('oroof', mix(rgb('45474c')*(.86+.28*f)[..., None]*(1+.05*np.clip(grain(.8)*2, -2, 2))[..., None], rgb('232529'), s*.8), s*.08+fbm(60, 3)*.02, .82+.1*(f-.5), 5)
if want('caisse'):       # flanc de caisse : cadre, nervures, poignée, logo, étiquettes
    im = Image.new('L', (N, N), 128); d = ImageDraw.Draw(im); e = 70
    d.rectangle((0, 0, N, N), 190); d.rectangle((e, e, N-e, N-e), 110)
    for x in (e+110, N-e-150): d.rectangle((x, 0, x+40, N), 215)
    for y in range(3): d.rounded_rectangle((e+190, 690+y*70, N-e-190, 725+y*70), 12, 150)
    d.rounded_rectangle((380, 150, 644, 250), 20, 60); d.rounded_rectangle((410, 175, 614, 215), 16, 200); h = gaussian_filter(np.array(im)/255., 2.2)
    c = rgb('3a3c41')*(.8+.35*fbm(6))[..., None]*(.75+.5*h)[..., None]; g = gaussian_filter(np.array(im)/255., 1); ed = np.clip(abs(g-gaussian_filter(g, 7))*7, 0, 1); c = mix(c, rgb('87847f'), ed*ss(.45, .65, fbm(20))*.8); c = mix(c, rgb('121315'), ss(.02, .2, gaussian_filter(h, 14)-h)*.7)
    L = Image.new('L', (N, N), 0); d = ImageDraw.Draw(L); d.polygon([(512, 330), (632, 540), (392, 540)], 255); d.polygon([(512, 408), (572, 510), (452, 510)], 0); d.polygon([(512, 450), (542, 502), (482, 502)], 255); d.text((512, 590), 'ORION', 255, font(92), 'mm'); d.text((512, 650), 'R E S E A R C H', 255, font(34), 'mm'); l = np.array(L)/255.*(.7+.3*ss(.35, .5, fbm(16)))
    c = mix(c, rgb('d9d8d4'), l*.9); Yl = Image.new('L', (N, N), 0); d = ImageDraw.Draw(Yl)
    for x, y in ((0, 0), (N-96, 0), (0, N-96), (N-96, N-96)): d.rectangle((x, y, x+96, y+96), 255)
    d.rectangle((150, 790, 250, 850), 255); d.rectangle((800, 120, 880, 160), 255); q = np.array(Yl)/255.*(.55+.45*ss(.3, .5, fbm(18, 4))); c = mix(c, rgb('d08a1c')*(.8+.3*fbm(9))[..., None], q)
    save('ocrate', c, h*.22, .5+.14*(fbm(12)-.5), 6, .25*(1-l)*(1-q))
if want('roche'):
    a = fbm(4, 7); e = cells(26); r = 1-abs(2*fbm(5, 6)-1); h = a*.5+r*.35+ss(0, .06, e[1])*.12; st = fbm(3, 5, 12); c = mix(rgb('4f4a47'), rgb('7d746c'), ss(.35, .7, h)); c = mix(c, rgb('2a2726'), ss(.5, .2, h)*.9); c = mix(c, rgb('5c5548'), st*.4); c = mix(c, rgb('46502c'), ss(.56, .72, fbm(5, 5))*.55); save('orock', c, h*.7, np.full((N, N), .92), 7)
    w = fbm(5, 6)+.5*(1-abs(2*fbm(9, 4)-1)); save('osea', mix(rgb('0c1a26'), rgb('24425a'), ss(.7, 1.3, w)), w*.25, np.full((N, N), .16), 5)
if want('ville'):        # façades des tours lointaines : étages, nervures, fenêtres allumées par paquets
    c = rgb('2c2f3a')*(.8+.4*fbm(6))[..., None]; gy, gx = 128, 64; q = rng.random((gy, gx)); z = gaussian_filter(rng.random((gy, gx)), (5, 2.5), mode='wrap'); z = (z-z.min())/(z.max()-z.min()); floor_ = rng.random(gy) > .93
    lit = ((q > 1-.55*z**2.2)*(.3+.7*rng.random((gy, gx)))+floor_[:, None]*.55*(rng.random((gy, gx)) > .25)).clip(0, 1); big = lambda a: np.kron(a, np.ones((N//gy, N//gx)))
    y_, x_ = np.mgrid[0:N, 0:N]; m = ((y_ % 8 > 2) & (x_ % 16 > 3)).astype(float); rib = ((x_ % 128 < 9) | (y_ % 256 < 14)).astype(float); m *= 1-rib; c = mix(c, rgb('10131b'), m*.7); c = mix(c, rgb('4a4c58'), rib*.7)
    save('ocity', c, rib*.3-m*.05, .5-.3*m, 3); hue = big((rng.random((gy, gx)) > .7).astype(float)); em = mix(rgb('ffbe80'), rgb('8cc6ff'), hue)*(big(lit)*m)[..., None]; cv2.imwrite(f'{OUT}/ocity_e.jpg', np.clip(em, 0, 255).astype('u1')[..., ::-1], [1, 90])
# ---------- panneaux : planche 2048, cases de 512 (8 x 4 demi-cases en hauteur) ----------
SW = {}
def logo(d, x, y, s, col, bg): d.polygon([(x, y-s*.95), (x+s, y+s*.75), (x-s, y+s*.75)], col); d.polygon([(x, y-s*.38), (x+s*.58, y+s*.5), (x-s*.58, y+s*.5)], bg); d.polygon([(x, y-s*.02), (x+s*.3, y+s*.42), (x-s*.3, y+s*.42)], col)
def wide(im, xy, txt, f, col, k=1.22, sp=0):
    b = f.getbbox(txt); w = b[2]+sp*len(txt)+8; t = Image.new('L', (w, int(f.size*1.3)), 0); d = ImageDraw.Draw(t); x = 2
    for ch in txt: d.text((x, 0), ch, 255, f); x += f.getlength(ch)+sp
    t = t.crop((0, 0, int(x), t.height)); t = t.resize((int(t.width*k), t.height), 3); im.paste(Image.new('RGB', t.size, col), (int(xy[0]-t.width/2), int(xy[1]-t.height/2)), t)
if want('panneaux'):
    S = 2048; bg = (30, 31, 35); W_ = (232, 236, 240); im = Image.new('RGB', (S, S), bg); d = ImageDraw.Draw(im)
    def cell(x, y, w, h): d.rectangle((x+4, y+4, x+w-5, y+h-5), None, (52, 54, 60), 3); return x+w/2, y+h/2
    cx, cy = cell(0, 0, 768, 768); logo(d, cx, 250, 170, W_, bg); wide(im, (cx, 510), 'ORION', font(170), W_); wide(im, (cx, 645), 'RESEARCH', font(80), W_, 1.2, 14)
    for i, (a, b) in enumerate((('A-01', 'ADMIN'), ('A-02', 'LABS'), ('A-03', 'RESEARCH'), ('B-01', 'CONTROL'), ('B-02', 'OPERATIONS'), ('C-01', 'LOGISTICS'), ('C-02', 'STORAGE'), ('GATE', '01'))):
        x, y = 768+(i % 2)*640, (i//2)*256; cx, cy = cell(x, y, 640, 256); wide(im, (cx, cy-34), a, font(140), W_); wide(im, (cx, cy+68), b, font(66), W_, 1.15, 6)
    for i, c in enumerate(((22, 58, 140), (24, 62, 150))):     # bannières 256 x 640
        x = i*256; d.rectangle((x, 768, x+256, 1408), c); [d.rectangle((x, 768+k*8, x+256, 776+k*8), tuple(int(v*(.75+.5*abs(math.sin(k*.09)))) for v in c)) for k in range(80)] if False else None; logo(d, x+128, 1010, 80, W_, c); wide(im, (x+128, 1130), 'ORION', font(56), W_); wide(im, (x+128, 1180), 'RESEARCH', font(26), W_, 1.15, 4)
    for y in range(640): d.line((256, 768+y, 511, 768+y), tuple(int(a+(b-a)*max(0, y/640-.45)*1.6) for a, b in zip((20, 21, 26), (120, 20, 16))))      # bannière à l'emblème ailé (véhicules R-79 et HX-47)
    d.polygon([(256, 1180), (384, 1330), (512, 1180), (512, 1100), (384, 1250), (256, 1100)], (26, 24, 29)); ex, ey = 384, 1010
    for s in (-1, 1):
        for k in range(3): d.polygon([(ex+s*(14+k*3), ey-10+k*34), (ex+s*(96-k*20), ey-86+k*36), (ex+s*(88-k*20), ey-52+k*36), (ex+s*(16+k*2), ey+22+k*34)], W_)
        d.polygon([(ex+s*3, ey-20), (ex+s*11, ey-6), (ex+s*11, ey+96), (ex+s*3, ey+140)], W_)
    d.ellipse((ex-9, ey-52, ex+9, ey-34), W_)
    cx, cy = cell(512, 1024, 768, 384)                       # directions
    for k, (t, a) in enumerate((('A-02  Labs', '<'), ('B-01  Control', '>'), ('C-02  Storage', '>'), ('A-03  Research', '^'))): y = 1075+k*84; d.text((640, y), t, W_, font(58), 'lm'); d.line((1130, y, 1200, y), W_, 8); s = {'<': -1, '>': 1, '^': 1}[a]; xx = 1200 if s > 0 else 1130; d.line((xx-22*s, y-22, xx, y, xx-22*s, y+22), W_, 8)
    cx, cy = cell(1280, 1024, 768, 384); wide(im, (cx, cy-50), 'SECURE ACCESS', font(80), W_, 1.1); [d.polygon([(1360+k*100, 1360), (1410+k*100, 1360), (1450+k*100, 1290), (1400+k*100, 1290)], (214, 146, 26)) for k in range(6)]
    cx, cy = cell(0, 1408, 1024, 320); logo(d, 170, 1570, 105, W_, bg); wide(im, (600, 1535), 'ORION', font(170), W_); wide(im, (600, 1655), 'RESEARCH', font(76), W_, 1.2, 14)
    for k in range(20): d.polygon([(1024+k*104, 1728), (1076+k*104, 1728), (1128+k*104, 1600), (1076+k*104, 1600)], (222, 150, 24))
    d.rectangle((1024, 1408, 2048, 1600), bg); wide(im, (1280, 1500), 'WARNING', font(120), (222, 150, 24), 1.); wide(im, (1790, 1500), 'P-01', font(120), W_)
    d.rectangle((0, 1728, 2048, 2048), (18, 40, 96)); [logo(d, 170+k*340, 1880, 70, W_, (18, 40, 96)) for k in range(6)]
    a = np.array(im).astype(float); n = np.random.default_rng(2).random((128, 128)); n = cv2.resize(n, (S, S), interpolation=cv2.INTER_CUBIC); a *= (.9+.16*n)[..., None]; cv2.imwrite(f'{OUT}/osign_c.jpg', np.clip(a, 0, 255).astype('u1')[..., ::-1], [1, 93])
    l = a.max(2); em = a*np.clip((l-120)/70, 0, 1)[..., None]; em[768:1408, :512] = a[768:1408, :512]*.35; em[1600:1728, 1024:] *= .25; cv2.imwrite(f'{OUT}/osign_e.jpg', np.clip(em, 0, 255).astype('u1')[..., ::-1], [1, 92])
if want('marquages'):    # peinture au sol, fond transparent : 4 x 4 cases de 256
    S = 1024; im = Image.new('RGBA', (S, S), (214, 210, 200, 0)); d = ImageDraw.Draw(im); Yc, Wc = (222, 156, 30, 255), (214, 212, 206, 255)
    d.rectangle((0, 96, 1024, 160), Yc); d.rectangle((0, 352, 1024, 416), Wc)          # lignes continues (v : 0-256 jaune, 256-512 blanc)
    for k in range(-1, 5): d.polygon([(k*102.4, 768), (k*102.4+51, 768), (k*102.4+153, 512), (k*102.4+102, 512)], Yc)
    d.rectangle((512, 512, 1024, 768), (0, 0, 0, 0)); d.polygon([(640, 530), (740, 640), (672, 640), (672, 750), (608, 750), (608, 640), (540, 640)], Wc); logo(d, 896, 650, 105, Wc, (0, 0, 0, 0))
    d.ellipse((8, 776, 248, 1016), None, Yc, 14); d.rectangle((84, 836, 108, 956), Yc); d.rectangle((148, 836, 172, 956), Yc); d.rectangle((84, 884, 172, 908), Yc); d.rectangle((270, 776, 500, 1016), Wc)
    wide2 = lambda x, t: d.text((x, 896), t, Wc, font(150), 'mm'); wide2(640, 'A'); wide2(768, 'B'); wide2(896, 'C'); a = np.array(im).astype(float); w = np.array(Image.fromarray((ss(.22, .36, fbm(14, 5))*255).astype('u1')).resize((S, S)))/255.; al = a[..., 3]/255*np.clip(.2+w, 0, 1); al[768:1024, :256] = a[768:1024, :256, 3]/255
    rgbc = a[..., :3]; bgc = np.array([214, 200, 160.]); rgbc = np.where(a[..., 3:] > 0, rgbc, bgc); N0 = N; save('omark', rgbc, np.zeros((N, N)), np.full((N, N), .35), 1, alpha=al)
if want('ecrans'):       # 4 x 4 écrans de 512 x 256 utiles (planche 2048 x 1024)
    im = Image.new('RGB', (2048, 1024), (3, 8, 20)); d = ImageDraw.Draw(im); C, C2, DK = (90, 200, 255), (30, 110, 210), (10, 36, 76); g = random = __import__('random').Random(4); f1 = font(20, '-Regular'); f2 = font(26)
    LAND = [[(-165, 65), (-130, 70), (-90, 72), (-60, 55), (-80, 40), (-82, 27), (-97, 26), (-105, 20), (-90, 15), (-80, 8), (-110, 22), (-122, 35), (-125, 48), (-150, 58)], [(-80, 8), (-50, 0), (-35, -7), (-40, -22), (-58, -35), (-68, -54), (-74, -45), (-70, -18), (-81, -5)], [(-10, 36), (-9, 43), (0, 48), (5, 60), (25, 71), (60, 70), (100, 77), (140, 73), (175, 68), (160, 60), (140, 52), (125, 38), (120, 25), (108, 12), (100, 5), (95, 18), (80, 8), (72, 20), (58, 25), (45, 13), (35, 30), (28, 40), (15, 38)], [(-16, 15), (-5, 35), (10, 37), (32, 31), (43, 11), (51, 11), (40, -5), (35, -22), (20, -35), (12, -18), (9, 3), (-8, 4)], [(114, -22), (130, -12), (142, -11), (153, -27), (147, -38), (130, -32), (115, -34)], [(-50, 60), (-25, 70), (-20, 80), (-55, 80), (-60, 70)]]
    for j in range(4):
        for i in range(4):
            x, y, k = i*512, j*256, j*4+i; d.rectangle((x+6, y+6, x+505, y+249), (5, 16, 36), C2, 2); d.text((x+18, y+12), ('GLOBAL NETWORK', 'POWER GRID', 'GENOME 7-A', 'SITE PLAN', 'BIO SCAN', 'CAM 01', 'CAM 02', 'ORION', 'TELEMETRY', 'VEHICLE 04', 'CAM 03', 'INVENTORY', 'SEQUENCE', 'ACCESS', 'RADAR', 'STATUS')[k], C, f1)
            P = lambda lo, la: (x+20+(lo+180)/360*470, y+40+(82-la)/140*195)
            if k == 0:
                for q in LAND: d.polygon([P(*p) for p in q], (34, 110, 200), C)
                for _ in range(16): a, b = P(g.uniform(-120, 140), g.uniform(-30, 60)), P(g.uniform(-120, 140), g.uniform(-30, 60)); d.arc((min(a[0], b[0]), min(a[1], b[1])-20, max(a[0], b[0])+1, max(a[1], b[1])+20), 180, 360, (150, 220, 255), 1); d.ellipse((a[0]-3, a[1]-3, a[0]+3, a[1]+3), (255, 200, 120))
            elif k in (1, 8, 11): [d.rectangle((x+30+q*23, y+230-(h := g.randint(20, 170)), x+45+q*23, y+230), C if q % 4 else (160, 230, 255)) for q in range(20)]
            elif k in (2, 12):
                Pt = [(x+40+t*4, y+145+55*np.sin(t*.075), y+145-55*np.sin(t*.075)) for t in range(110)]; [d.line((p[0], p[1], p[0], p[2]), C2, 2) for p in Pt[::5]]; d.line([(p[0], p[1]) for p in Pt], C, 6); d.line([(p[0], p[2]) for p in Pt], (190, 235, 255), 6)
            elif k == 3:
                for _ in range(16): a, b, w, h = g.randint(40, 380), g.randint(50, 180), g.randint(30, 90), g.randint(20, 50); d.rectangle((x+a, y+b, x+a+w, y+b+h), DK, C, 2)
            elif k == 4: d.ellipse((x+230, y+45, x+262, y+77), None, C, 3); d.line((x+246, y+77, x+246, y+155), C, 5); d.line((x+205, y+140, x+246, y+90, x+287, y+140), C, 4); d.line((x+220, y+230, x+246, y+155, x+272, y+230), C, 4); [d.line((x+330, y+60+q*20, x+330+g.randint(40, 140), y+60+q*20), C2, 5) for q in range(8)]
            elif k in (5, 6, 10):
                d.rectangle((x+16, y+38, x+495, y+240), (58, 76, 98)); vx, vy = x+256, y+120; [d.line((vx, vy, *p), (130, 160, 190), 3) for p in ((x+16, y+38), (x+495, y+38), (x+16, y+240), (x+495, y+240))]; [d.rectangle((vx-q*46, vy-q*18, vx+q*46, vy+q*22), None, (105, 135, 165), 2) for q in range(1, 5)]; [d.rectangle((a := g.randint(x+40, x+400), y+180, a+50, y+225), (34, 44, 58)) for _ in range(3)]
            elif k == 7: d.rectangle((x+6, y+6, x+505, y+249), (6, 12, 26)); logo(d, x+256, y+85, 58, (220, 245, 255), (6, 12, 26)); wide(im, (x+256, y+170), 'ORION', font(64), (220, 245, 255)); wide(im, (x+256, y+218), 'RESEARCH', font(28), (220, 245, 255), 1.2, 6)
            elif k == 9: d.line([(x+80, y+170), (x+90, y+120), (x+170, y+110), (x+210, y+70), (x+340, y+70), (x+390, y+115), (x+430, y+125), (x+430, y+170), (x+80, y+170)], C, 4); [d.ellipse((x+c, y+150, x+c+56, y+206), DK, C, 4) for c in (120, 330)]
            elif k == 14: [d.ellipse((x+256-q*30, y+142-q*30, x+256+q*30, y+142+q*30), None, C2, 2) for q in range(1, 4)]; d.pieslice((x+166, y+52, x+346, y+232), 280, 330, (40, 150, 230)); [d.ellipse((x+a, y+b, x+a+6, y+b+6), (255, 180, 90)) for a, b in ((220, 110), (300, 170), (270, 90))]
            else: [d.line((x+30, y+50+q*18, x+30+g.randint(80, 420), y+50+q*18), C if q % 3 else (200, 240, 255), 6) for q in range(11)]
            [d.line((x+8, q, x+504, q), (4, 12, 28), 1) for q in range(y+8, y+249, 6)]
    im.save(f'{OUT}/oscreen_e.jpg', quality=93)
if want('ciel'):         # panorama : crépuscule violet, nuages éclairés par dessous ; soleil au centre de l'image (u = .5)
    H, W = 2048, 4096; v, u = np.mgrid[0:H, 0:W].astype(np.float32); el = (.5-(v+.5)/H)*np.pi; az = ((u+.5)/W-.5)*2*np.pi; se = math.radians(6) if (math := __import__('math')) else 0
    mu = np.sin(el)*np.sin(se)+np.cos(el)*np.cos(se)*np.cos(az); ang = np.arccos(np.clip(mu, -1, 1)); s = np.clip(np.sin(el), 0, 1); near = np.exp(-(az/1.15)**2)
    col = lambda *c: np.array(c, np.float32); L3 = lambda a, b, t: a+(b-a)*t[..., None]; T = np.clip(s/.62, 0, 1)**.62
    hz = L3(col(.34, .20, .28), col(1.5, .52, .17), near); md = L3(col(.15, .14, .27), col(.62, .25, .27), near); top = col(.075, .11, .21); sky = np.where((T < .45)[..., None], L3(hz, md, np.clip(T/.45, 0, 1)), L3(md, top, np.clip((T-.45)/.55, 0, 1)))
    rs = np.random.default_rng(9)
    def tilen(cx, cy, seed):
        q = np.random.default_rng(seed).random((cy+1, cx)).astype(np.float32); q = np.concatenate([q[:, -2:], q, q[:, :3]], 1); big = cv2.resize(q, None, fx=W/cx, fy=H/cy, interpolation=cv2.INTER_CUBIC); o = int(2*W/cx); return big[:H, o:o+W]
    pers = 1/np.clip(s+.10, .1, 2); px, py = np.sin(az)*np.cos(el)*pers, np.cos(az)*np.cos(el)*pers       # plafond nuageux vu en perspective
    base = np.random.default_rng(5); G = [base.random((256, 256)).astype(np.float32) for _ in range(7)]
    def fb(x, y, o0=0, o=7):
        r, a, t = 0, 1, 0
        for k in range(o): m = 2.**k; r = r+a*cv2.remap(np.pad(gaussian_filter(G[k], .6, mode='wrap'), 4, mode='wrap'), ((x*m*1.6+37*k) % 256+4).astype(np.float32), ((y*m*2.6+91*k) % 256+4).astype(np.float32), cv2.INTER_CUBIC); t += a; a *= .56
        return r/t
    n1 = fb(px, py); n2 = fb(px-.10*0, py-.16); n1 = (n1-n1.mean())/n1.std(); n2 = (n2-n2.mean())/n2.std(); cov = np.clip((n1+.35)/1.5, 0, 1); cov = cov*cov*(3-2*cov)*np.clip(s/.05, 0, 1); lit = np.clip(.55+(n1-n2)*.55, 0, 1)
    dkc = L3(col(.13, .115, .20), col(.26, .15, .23), near); ltc = L3(col(.42, .24, .34), col(1.65, .62, .34), near); cl = dkc+(ltc-dkc)*(lit*(.35+.65*np.exp(-s*2.2)))[..., None]; sky = L3(sky, cl, cov*.88)
    sky += (col(1.6, .72, .26)*(np.exp(-ang*7)*.9)[..., None])*(1-.5*cov)[..., None]; sky += col(40, 20, 8)*np.clip((math.radians(1.15)-ang)/.004, 0, 1)[..., None]*(1-.6*cov)[..., None]; sky = np.where((el < 0)[..., None], L3(np.minimum(sky, 2.), np.broadcast_to(col(.19, .112, .165), sky.shape), np.clip(-el/.03, 0, 1)), sky)      # sous l'horizon : la brume de la scène
    cv2.imwrite(f'{OUT}/orion-sky.hdr', sky[..., ::-1].astype(np.float32)); cv2.imwrite(f'{OUT}/ciel.jpg', np.clip((sky[..., ::-1]/(1+sky[..., ::-1]))**(1/2.2)*255, 0, 255)[::2, ::2].astype('u1'))
if want('urban'):        # végétation et métal déjà faits pour Urban
    for n in ('bark', 'olive', 'ivy', 'grass', 'soil', 'metal', 'concrete'):
        for f in os.listdir(URB):
            if f.startswith(n+'_') and f[len(n)+1:len(n)+2] in 'cnr' and f.count('_') == 1: shutil.copy(f'{URB}/{f}', f'{OUT}/{f}')
