import sys
from PIL import Image
obj, qs = sys.argv[1], [int(x) for x in sys.argv[2].split(",")]
vs = ("rente_E", "rente_D", "baixo", "tras", "coxa", "frente_pata", "rosto", "rosto34", "pescoco")
s = Image.new('RGB', (len(vs) * 220, len(qs) * 160), (60, 60, 60))
for j, q in enumerate(qs):
    for i, v in enumerate(vs): s.paste(Image.open(f'fotos/cl_{obj}_{v}_{q:02d}.png').resize((220, 160)), (i * 220, j * 160))
s.save(f'fotos/cl_{obj}.png')
