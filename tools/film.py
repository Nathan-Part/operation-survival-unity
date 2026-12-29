"""Assemble des images en MP4 H.264 (yuv420p) avec le Blender installé, sans fenêtre.
python tools/film.py <sortie.mp4> <images/s> <dossier>=<titre> [...]   (dossier d'images 0000.jpg ... déjà prêtes, 1280 x 720)"""
import glob, os, shutil, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont
BLENDER = glob.glob('C:/Program Files/Blender Foundation/*/blender.exe')
SCRIPT = '''
import bpy, sys, glob, os
folder, out, fps, count = sys.argv[sys.argv.index('--')+1:]
s = bpy.context.scene; r = s.render
r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, 100, int(fps)
s.view_settings.view_transform = 'Standard'
e = s.sequence_editor_create(); names = sorted(os.listdir(folder)); strips = e.strips if hasattr(e, 'strips') else e.sequences
i = strips.new_image('film', os.path.join(folder, names[0]), 1, 1)
for n in names[1:]: i.elements.append(n)
s.frame_start, s.frame_end = 1, len(names)
im = r.image_settings
if hasattr(im, 'media_type'): im.media_type = 'VIDEO'
im.file_format = 'FFMPEG'; f = r.ffmpeg
f.format, f.codec, f.constant_rate_factor, f.gopsize, f.audio_codec = 'MPEG4', 'H264', 'NONE', 30, 'NONE'
f.video_bitrate, f.maxrate, f.minrate = 3200, 5000, 0
r.filepath, r.use_file_extension = out, False
bpy.ops.render.render(animation=True)
'''
def main(out, fps, parts):
    tmp = tempfile.mkdtemp(); font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 34); n = 0
    for part in parts:
        folder, title = part.split('=', 1)
        for name in sorted(glob.glob(folder+'/*.jpg')):
            im = Image.open(name).convert('RGB'); d = ImageDraw.Draw(im, 'RGBA'); w = d.textlength(title, font=font)
            d.rectangle((24, 22, 24+w+32, 78), fill=(0, 0, 0, 170)); d.text((40, 26), title, font=font, fill='white')
            im.save(f'{tmp}/{n:05d}.png', compress_level=1); n += 1
    script = tmp+'.py'; open(script, 'w', encoding='utf8').write(SCRIPT); out = os.path.abspath(out)
    p = subprocess.run([BLENDER[-1], '-b', '--factory-startup', '--python-exit-code', '3', '-P', script, '--', tmp, out, str(fps), str(n)], capture_output=True, text=True, encoding='utf8', errors='replace')
    if p.returncode: print(p.stdout[-1500:], p.stderr[-1500:])
    shutil.rmtree(tmp); os.remove(script); print(n, 'images', out, os.path.getsize(out)//1024 if os.path.exists(out) else None, 'Ko'); return p.returncode
if __name__ == '__main__': sys.exit(main(sys.argv[1], int(sys.argv[2]), sys.argv[3:]))
