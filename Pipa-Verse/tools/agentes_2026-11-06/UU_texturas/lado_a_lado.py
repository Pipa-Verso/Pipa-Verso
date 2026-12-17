# Agente UU (06/11/2026): junta antes/<nome>.png e depois/<nome>.png lado a lado em lado_a_lado/<nome>.jpg (mesmas câmeras do -conferir).
import os, sys
from PIL import Image, ImageDraw
base = sys.argv[1]; a, d, o = (os.path.join(base, x) for x in ("antes", "depois", "lado_a_lado"))
os.makedirs(o, exist_ok=True); n = 0
for f in sorted(os.listdir(a)):
    if not f.endswith(".png") or not os.path.exists(os.path.join(d, f)): continue
    ia, id_ = Image.open(os.path.join(a, f)).convert("RGB"), Image.open(os.path.join(d, f)).convert("RGB")
    h = min(ia.height, id_.height); ia = ia.resize((ia.width * h // ia.height, h)); id_ = id_.resize((id_.width * h // id_.height, h))
    c = Image.new("RGB", (ia.width + id_.width + 8, h + 40), "white"); c.paste(ia, (0, 40)); c.paste(id_, (ia.width + 8, 40))
    g = ImageDraw.Draw(c); g.text((10, 10), "ANTES (build 06/11h)  " + f, fill="black"); g.text((ia.width + 18, 10), "DEPOIS (texturas UU)", fill="black")
    c.save(os.path.join(o, f[:-4] + ".jpg"), quality=90); n += 1
print("lado a lado:", n, "fotos em", o)
