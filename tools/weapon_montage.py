import sys
from PIL import Image
n=sys.argv[2:]; W=Image.new('RGB',(2000,520*len(n)))
for r,k in enumerate(n):
    for i in (0,1): W.paste(Image.open(f'tools/work/ws/{k}.{i}.png').convert('RGB'),(i*1000,r*520))
W.save(sys.argv[1])
