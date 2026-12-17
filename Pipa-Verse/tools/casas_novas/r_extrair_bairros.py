# Lê (sem abrir os arquivos) as casas genéricas da Praça do Vento (Casa_###) e os prédios da Laje Nova
# (Predio_*) dos .blend dos bairros e grava a planta de cada uma já na posição do jogo (X = x, Y = z do Unity):
#   Praça: Unity = (X + 771, Y + 40)  [união (736,151) + malha viária (+35, −111)]
#   Laje Nova: Unity = (X − 10, Y + 323), altura + 0,25  [união (−10,290,0,25) + malha viária (+33 z)]
# Saída: tools/casas_novas/bairros_predios.json
import bpy, json, re
from mathutils import Vector

R = r"D:\Pipa Verse\Pipa-Verse"
ARQ = {"Praca": (R + r"\cenarios\Mapa Relo City\Praça do vento\Praca_do_Vento.blend", r"^Casa_\d+(_paredes)?$", (771.0, 40.0, 0.0)),
       "Laje": (R + r"\cenarios\Mapa Relo City\Laje nova\Laje_Nova.blend", r"^Predio_[A-Za-z0-9_]+$", (-10.0, 323.0, 0.25))}
out = []
for bairro, (arq, padrao, (dx, dy, dz)) in ARQ.items():
    with bpy.data.libraries.load(arq, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if re.match(padrao, n)]
    obs = [o for o in dst.objects if o]
    nomes = {o.name for o in obs}
    for o in obs:
        if o.type != 'EMPTY': continue
        filhos = [c for c in obs if c.parent == o and c.type == 'MESH']
        if bairro == "Praca":
            par = [c for c in filhos if c.name.endswith("_paredes")]
            if not par: continue
            # matrix_world gravado não vale fora da cena: monta pela hierarquia (Empty sem pai)
            ps = [o.matrix_basis @ c.matrix_parent_inverse @ c.matrix_basis @ Vector(v) for c in par for v in c.bound_box]
            x0, x1 = min(p.x for p in ps), max(p.x for p in ps); y0, y1 = min(p.y for p in ps), max(p.y for p in ps)
            z0 = min(p.z for p in ps); h = max(p.z for p in ps) - z0
            cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
            # frente: lado voltado para a praça (as casas do contorno olham para a rua entre elas e a praça)
            if abs(cx) / max(abs(x0 - x1), 1) * 0 + (abs(cy) > abs(cx) * 0.6):
                f = (0, -1) if cy > 0 else (0, 1)
            else:
                f = (-1, 0) if cx > 0 else (1, 0)
            out.append(dict(bairro=bairro, nome=o.name, x0=x0 + dx, x1=x1 + dx, y0=y0 + dy, y1=y1 + dy, z=z0 + dz, h=round(h, 2), f=f, manter=False))
        else:
            if "planta_m" not in o: continue
            X0, Y0, X1, Y1 = o["planta_m"]; zb = o.get("cota_base", 0.0)
            porta = o.get("porta")
            cx, cy = (X0 + X1) / 2, (Y0 + Y1) / 2
            if porta:
                vx, vy = porta[0] - cx, porta[1] - cy
                f = ((1 if vx > 0 else -1), 0) if abs(vx) / (X1 - X0) > abs(vy) / (Y1 - Y0) else (0, (1 if vy > 0 else -1))
            else:
                f = (0, -1)
            out.append(dict(bairro=bairro, nome=o.name, x0=X0 + dx, x1=X1 + dx, y0=Y0 + dy, y1=Y1 + dy, z=zb + dz,
                            andares=o.get("andares"), f=f, acesso=o.get("acesso_telhado"), uso=o.get("uso"), manter=o.get("acesso_telhado") == "publico"))
    bpy.data.batch_remove(obs)
    print(bairro, sum(1 for c in out if c["bairro"] == bairro))
json.dump(out, open(R + r"\tools\casas_novas\bairros_predios.json", "w", encoding="utf-8"), indent=0)
