"""Matières de la map Utopia : pierre blanche, dalles polies, bois clair, eau, planche de plantes, écrans, bannières, ciel du matin.
python tools/utopia_textures.py dossier dossier_polyhaven/tex dossier_sprites"""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); SPR = sys.argv[3]
exec(open(f'{HERE}/city_textures.py', encoding='utf-8').read().split("concrete('plaster',")[0])
from PIL import Image, ImageDraw, ImageFont, ImageFilter
font = lambda s, k='-SemiBold': ImageFont.truetype(f'{HERE}/../Assets/_Game/Art/UI/Fonts/Barlow{k}.ttf', s)
g = lambda s=.7: 1+.018*np.clip(grain(s)*2, -2, 2)[..., None]
s = seams((.0, .5), (.0, .5), .0022, .25); f, q = fbm(4, 5), fbm(18, 4); ph = scan('plastered_wall_04', 'dcd7d0', .55)
c = mix(ph[0], rgb('f0ece6'), ss(.4, .8, f)*.6); c = mix(c, rgb('b9b1a7'), ss(.55, .9, fbm(20, 4, 3))*.22); c = mix(c, rgb('8d867e'), s*.75); save('upierre', c*g(), -s*.10+q*.01, .42+.14*(q-.5), 4, ph=(ph[0], ph[1]*.35, ph[2]))
s = seams((.0, .5), (.0, .5), .0026, .5); a, b = fbm(3, 6), fbm(9, 6); v = np.exp(-(abs(fbm(4, 6)-.5)/.012)**2)*ss(.45, .7, fbm(3)); t = rng.random((2, 2))[(Y*2).astype(int), (X*2).astype(int)]
c = mix(rgb('cfccca'), rgb('e6e3e0'), ss(.3, .7, a))*(.94+.08*t)[..., None]; c = mix(c, rgb('a9a5a4'), v*.35+ss(.6, .9, b)*.2); c = mix(c, rgb('77736f'), s*.85); save('udalle', c*g(), -s*.12, .13+.16*ss(.4, .75, b)+.4*s, 4)
def bois(n, A, Bk, bd=5):
    i = (Y*bd).astype(int); r = fbm(3, 6, 60); gr = np.stack([np.roll(r, (q*171, q*300), (0, 1)) for q in range(bd)])[i, (Y*N).astype(int), (X*N).astype(int)]; e = (Y*bd) % 1; gap = 1-ss(0, .012, np.minimum(e, 1-e)); tone = rng.random(bd)[i]
    c = mix(rgb(A), rgb(Bk), ss(.3, .75, gr))*(.92+.12*tone)[..., None]; save(n, mix(c, rgb('4a3524'), gap*.7), gr*.03-gap*.2, .36+.14*gr, 4)
bois('ubois', 'c79b6c', '9a6d43')
w = sum(np.sin(2*np.pi*(X*a+Y*b)+p+3*fbm(3))*k for a, b, p, k in ((3, 5, 0, 1), (-6, 4, 1, .7), (9, 7, 2, .45), (5, -12, 3, .35), (15, 11, 4, .25)))/3+fbm(8, 5)*1.4
save('ueau', rgb('1f6f86')*(.8+.4*fbm(4))[..., None], w*.035, np.full((N, N), .05), 5)
wv = .5+.5*np.sin(X*2*np.pi*150)*np.sin(Y*2*np.pi*150); save('utissu', rgb('e9e4dc')*(.86+.14*wv)[..., None]*(.94+.1*fbm(5))[..., None], wv*.03, np.full((N, N), .85), 4)
# planche 4 x 4 ; la couleur déborde sous la transparence pour éviter les liserés
O = ('tulipe', 'lavande', 'jaune', 'orange', 'rose', 'bleu', 'blanc', 'feuillage', 'lierre', 'buis', 'rouge', 'herbe', 'palme', 'violet'); A = np.zeros((2048, 2048, 4), 'f4')
for k, n in enumerate(O): im = np.asarray(Image.open(f'{SPR}/{n}.png').convert('RGBA'), 'f4')/255; A[k//4*512:k//4*512+512, k%4*512:k%4*512+512] = im
al = A[..., 3:]; pre = A[..., :3]*al; num, den = pre.copy(), al.copy()
for sg in (1.5, 4, 12, 40): d = np.dstack([gaussian_filter(den[..., 0], sg)])*1e-3; num += np.dstack([gaussian_filter(pre[..., i], sg) for i in range(3)])*1e-3; den += d
col = np.where(al > .98, A[..., :3], num/np.maximum(den, 1e-9)); Image.fromarray((np.clip(np.dstack([col, al]), 0, 1)*255).astype('u1')).save(f'{OUT}/uplantes_c.png')
cv2.imwrite(f'{OUT}/uplantes_n.jpg', np.full((64, 64, 3), (255, 128, 128), 'u1')); cv2.imwrite(f'{OUT}/uplantes_r.jpg', np.full((64, 64, 3), (0, 175, 0), 'u1'))
# écrans et bannières (planche 2 x 2)
im = Image.new('RGB', (1024, 1024), (4, 14, 26)); d = ImageDraw.Draw(im); CY, VI, WH = (90, 220, 245), (170, 120, 255), (225, 245, 255)
def glyph(x, y, s, k, col):
    L = dict(a=[((0, -1), (0, 1)), ((-.6, -.2), (0, -.8)), ((.6, -.2), (0, -.8)), ((-.6, .4), (0, -.2)), ((.6, .4), (0, -.2))], b=[((0, .3), (0, 1)), ((-.5, .65), (.5, .65))], c=[((-.7, -.8), (.7, .8)), ((.7, -.8), (-.7, .8)), ((0, -.9), (0, -.2))], d=[((-.6, -.5), (0, .5)), ((.6, -.5), (0, .5)), ((-.6, .1), (0, 1)), ((.6, .1), (0, 1))])[k]
    for p, q_ in L: d.line([x+p[0]*s, y+p[1]*s, x+q_[0]*s, y+q_[1]*s], col, max(3, int(s*.12)))
    if k == 'b': d.ellipse([x-s*.45, y-s*.75, x+s*.45, y+s*.2], outline=col, width=max(3, int(s*.12)))
for y in range(1024):
    t = y/1024; d.line([768, y, 1023, y], tuple(int(a*(1-t)+b*t) for a, b in zip((58, 40, 150), (150, 62, 205))))
d.rectangle([780, 8, 1011, 1015], outline=(150, 130, 255), width=4)
for i, k in enumerate('abcd'): glyph(896, 150+i*240, 78, k, (150, 215, 255))
d.text((40, 30), 'UTOPIA', WH, font(92)); d.text((44, 132), 'JARDINS  ·  ACCUEIL', CY, font(38)); d.line([44, 190, 720, 190], CY, 3)
for i, (a, b) in enumerate((('Accueil', 'RDC'), ('Salons', '1'), ('Ateliers', '2'), ('Terrasse', '3'))): d.text((48, 214+i*58), a, WH, font(40, '-Medium' if os.path.exists(f'{HERE}/../Assets/_Game/Art/UI/Fonts/Barlow-Medium.ttf') else '-SemiBold')); d.text((720, 214+i*58), b, CY, font(40), 'ra')
d.rectangle([0, 512, 767, 1023], fill=(3, 20, 24)); d.text((40, 536), 'SERRE 04', WH, font(56)); 
for i in range(6): d.rounded_rectangle([44+i*62, 960-int(60+230*rng.random()), 88+i*62, 960], 6, fill=(60, 215, 165) if i % 2 else (70, 190, 240))
P = [(440+i*30, 860-int(150*(.5+.4*np.sin(i*.9)+.1*rng.random()))) for i in range(11)]; d.line(P, (190, 240, 120), 6); [d.ellipse([x-7, y-7, x+7, y+7], fill=WH) for x, y in P]; d.arc([560, 540, 720, 700], -90, 190, CY, 14); d.text((640, 620), '78 %', WH, font(40), 'mm')
im.save(f'{OUT}/uecran_e.jpg', quality=93); im.save(f'{OUT}/uecran_c.jpg', quality=93)
# livres : tranches
im = Image.new('RGB', (1024, 256), (40, 32, 26)); d = ImageDraw.Draw(im); x = 0; pal = ('d9d2c5', '8aa39a', 'b77f5c', '4f6d7a', 'e8dfd0', '7b5e7b', 'c9b458', '9c4f45', 'efeae0', '587a5e')
while x < 1024: w_ = int(rng.integers(12, 34)); h_ = int(rng.integers(170, 240)); cc = tuple(int(pal[rng.integers(10)][i:i+2], 16) for i in (0, 2, 4)); d.rectangle([x, 256-h_, x+w_-2, 256], fill=cc); d.rectangle([x+3, 256-h_+18, x+w_-5, 256-h_+24], fill=tuple(int(v*.7) for v in cc)); x += w_
im.save(f'{OUT}/ulivres_c.jpg', quality=92); cv2.imwrite(f'{OUT}/ulivres_n.jpg', np.full((8, 8, 3), (255, 128, 128), 'u1')); cv2.imwrite(f'{OUT}/ulivres_r.jpg', np.full((8, 8, 3), (0, 170, 0), 'u1'))
# ciel : dégradé, nuages projetés sur un plafond, brume d'horizon
W, H = 4096, 2048; u, v = np.meshgrid((np.arange(W)+.5)/W*2*np.pi, (np.arange(H)+.5)/H*np.pi); y = np.cos(v); el = np.clip(y, 0, 1)
def lut(a, x_, y_): return cv2.remap(a.astype('f4'), ((x_ % 1)*N).astype('f4'), ((y_ % 1)*N).astype('f4'), cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)
k = 1/np.maximum(el+.10, .05); px, py = np.sin(v)*np.cos(u)*k*.075, np.sin(v)*np.sin(u)*k*.075; F1, F2 = fbm(5, 8), fbm(11, 7); n = .65*lut(F1, px, py)+.35*lut(F2, px*1.7+.3, py*1.7)
cl = ss(.50, .72, n)*ss(.015, .14, el); sh = lut(F1, px+.012, py+.008)*.65+.35*lut(F2, px*1.7+.32, py*1.7); lum = np.clip(1+(n-sh)*2.6, .72, 1.12)
sky = lambda h: np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], 'f4'); m3 = lambda a, b, t: a*(1-t[..., None])+b*t[..., None]
S = m3(sky('dcebf5')[None, None], sky('8fc3ee')[None, None], ss(0, .22, el)); S = m3(S, sky('3f87d2')[None, None], ss(.15, .85, el)); ca = np.clip(np.cos(v-np.radians(55))*0+np.sin(v)*np.sin(np.radians(55))*np.cos(u-np.pi)+np.cos(v)*np.cos(np.radians(55)), 0, 1); warm = (1-ss(0, .30, el))*(.35+.65*ca**3)
S = m3(S, sky('ffdcae')[None, None], warm*.62); S = m3(S, sky('fff0cf')[None, None], np.clip(.55*ca**14+.5*ca**160, 0, 1)); cl = cl*(1-.35*ca**20); lum = lum[..., None]*(np.array([1., .965, .915], 'f4')*warm[..., None]+(1-warm[..., None])); lum = lum
S = m3(S, (sky('ffffff')[None, None]*lum).clip(0, 255), cl*.88); Image.fromarray(S.clip(0, 255).astype('u1')).save(f'{OUT}/usky.jpg', quality=93); print('ciel')
# cascade : filets verticaux
a = .55*fbm(26, 4, 2)+.45*fbm(60, 3, 3); al = ss(.34, .66, a)*(.55+.45*ss(.0, .5, Y))*ss(0, .06, X)*ss(0, .06, 1-X); Image.fromarray(np.dstack([np.full((N, N, 3), 255, 'u1'), (al*235).astype('u1')])).save(f'{OUT}/uchute_c.png')
# herbe des collines, façade des tours lointaines, bannières
a, b = fbm(6, 6), fbm(90, 3, 2); c = mix(rgb('5f8a3a'), rgb('86ad4e'), ss(.3, .7, a)); c = mix(c, rgb('3f6a2c'), ss(.5, .8, b)*.7); save('uherbe', c*g(), b*.05, .85+.1*(b-.5), 4)
ly, lx = (Y*16) % 1, (X*8) % 1; fl = ss(.0, .06, ly)*(1-ss(.62, .68, ly))*ss(0, .08, lx)*(1-ss(.92, 1, lx)); c = mix(rgb('e9e6e4'), rgb('5f87a6'), fl*(.75+.25*rng.random((16, 8))[(Y*16).astype(int), (X*8).astype(int)])); save('utour', c, fl*-.02, .6-.45*fl, 2)
im = Image.new('RGB', (1024, 1024)); d = ImageDraw.Draw(im)
for q, (A_, B_, C_) in enumerate((((58, 40, 150), (150, 62, 205), (150, 215, 255)), ((120, 36, 130), (215, 70, 160), (255, 214, 240)), ((22, 62, 140), (60, 140, 215), (190, 240, 255)), ((60, 44, 120), (190, 110, 90), (255, 226, 190)))):
    for y in range(1024): t = y/1024; d.line([q*256, y, q*256+255, y], tuple(int(i*(1-t)+j*t) for i, j in zip(A_, B_)))
    d.rectangle([q*256+12, 8, q*256+243, 1015], outline=C_, width=4)
    for i in range(4): glyph(q*256+128, 150+i*240, 78, 'abcd'[(i+q) % 4], C_)
im.save(f'{OUT}/uban_c.jpg', quality=92); im.save(f'{OUT}/uban_e.jpg', quality=92)
