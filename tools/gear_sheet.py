"""tools/.venv/Scripts/python tools/gear_sheet.py : planches des personnages, des tenues et de la boutique (tools/work/cap/tenues -> tools/work/cap)."""
from PIL import Image,ImageDraw,ImageFont
D='tools/work/cap/tenues/';O='tools/work/cap/';F=lambda n:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',n)
def grille(vues,lignes,l,h,sortie,titre_h=54):
    W=Image.new('RGB',(l*len(lignes[0][1]),(h+titre_h)*len(lignes)),(24,28,38));d=ImageDraw.Draw(W)
    for y,(t,fs) in enumerate(lignes):
        d.text((14,y*(h+titre_h)+10),t,font=F(32),fill='white')
        for x,f in enumerate(fs):W.paste(Image.open(D+f+'.png').resize((l,h)),(x*l,y*(h+titre_h)+titre_h))
    W.save(O+sortie,quality=88)
V=('visage','course','dos')
def un(n,t):return t,[f'{n}-{v}' for v in V]
def deux(a,b):return f'{a[1]}   |   {b[1]}',[f'{n}-{v}' for n,_ in(a,b) for v in V]
grille(V,[un('blue-soldier_none_none','Lone Soldier'),un('robot_none_none','Cyborg'),un('titane_none_none','Titane'),un('croa_none_none','Commando Croâ')],450,600,'persos-en-jeu.jpg')
E=[('blue-soldier_skull-ram_bone','Bélier'),('robot_akemi_akemi','Akemi'),('titane_lion_lion','Lion d\'Or (Titane)'),('croa_requin_requin','Requin (Croâ)'),('blue-soldier_tele_tele','Télé Rétro'),('robot_chevalier_chevalier','Chevalier'),('titane_none_camo','Camo Urbain (Titane)'),('croa_abysse_abysse','Abysses (Croâ)'),('blue-soldier_garde_garde','Soleil'),('robot_sentinel_sentinel','Sentinel'),('robot_insect_insect','Insecte'),('blue-soldier_skull-soldier_skull-soldier','Squelette'),('robot_dino_dino','Dino'),('titane_orbita_orbita','Orbita (Titane)')]
M=[('croa_garde_none','Croâ + masque Soleil seul'),('titane_skull-ram_camo','Titane + Bélier + Camo'),('croa_none_camo','Croâ + Camo'),('blue-soldier_none_chevalier','Lone Soldier + armure Acier'),('titane_lion_none','Titane + masque Lion seul'),('croa_none_orbita','Croâ + combinaison Orbita')]
grille(V,[deux(E[i],E[i+1]) for i in range(0,len(E),2)],330,440,'tenues-en-jeu.jpg');grille(V,[deux(M[i],M[i+1]) for i in range(0,len(M),2)],330,440,'tenues-melanges.jpg')
P=['boutique-masque','boutique-ensemble','boutique-camo','boutique-perso']
W=Image.new('RGB',(1600,720*4))
for i,p in enumerate(P):W.paste(Image.open(D+p+'.png').resize((1600,720)),(0,i*720))
W.save(O+'boutique-tenues.jpg',quality=88)
