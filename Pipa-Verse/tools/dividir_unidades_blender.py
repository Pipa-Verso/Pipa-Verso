# Divide unidades que o organizador fundiu por "empilhamento" mas que na verdade são DOIS prédios em patamares diferentes
# (parte com base num patamar e parte com base no patamar de cima, cada uma dentro do seu patamar em XY). Cada parte vira
# uma Casa_* própria (Empty no centro da planta/piso, planta/blocos gravados), e as peças (malhas) vão para a parte cujo
# volume de blocos contém o centro delas. Depois disso, recuar_bordas_v2 recua a parte de cima. Roda via tools/bl.sh.
import bpy, json, os, time, collections, math
from mathutils import Vector, Matrix
T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
PAT = {13.0: (-40, 40, -110, -79.4), 9.0: (-85, 85, -79.5, -46), 6.0: (-85, 85, -46, 8), 3.0: (-85, 85, -14, 43), 0.0: (-85, 85, 43, 58)}
vl = bpy.context.view_layer; vl.update(); cid = bpy.data.objects["Cidade_original"]; col_casas = bpy.data.collections["Casas"]
def patamar_de(b):
    base = b["y"] - b["sy"] / 2
    for L, (X0, X1, Y0, Y1) in PAT.items():
        if abs(base - L) < 0.35 and X0 - 0.3 <= b["x"] <= X1 + 0.3 and Y0 - 0.3 <= b["z"] <= Y1 + 0.3: return L
    return None
def dentro_bloco(b, x, y, z, m=0.5):
    if z < b["y"] - b["sy"] / 2 - m or z > b["y"] + b["sy"] / 2 + m: return False
    a = math.radians(b["yaw"]); dx, dz = x - b["x"], y - b["z"]; lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
    return abs(lx) <= b["sx"] / 2 + m and abs(lz) <= b["sz"] / 2 + m
divididas = []
for p in predios():
    grupos = collections.defaultdict(list); resto = []
    for b in p["blocos"]:
        L = patamar_de(b)
        (grupos[L] if L is not None else resto).append(b)
    if len(grupos) < 2: continue
    # blocos "resto" (andares de cima) vão para o grupo cujo bloco térreo os sustenta (sobreposição XY, maior)
    def grupo_de(b):
        melhor = None
        for L, bl in grupos.items():
            for g in bl:
                ov = max(0, min(b["x"] + b["sx"] / 2, g["x"] + g["sx"] / 2) - max(b["x"] - b["sx"] / 2, g["x"] - g["sx"] / 2)) * max(0, min(b["z"] + b["sz"] / 2, g["z"] + g["sz"] / 2) - max(b["z"] - b["sz"] / 2, g["z"] - g["sz"] / 2))
                if ov > 0 and (melhor is None or ov > melhor[0]): melhor = (ov, L)
        return melhor[1] if melhor else min(grupos)
    pend = list(resto)
    for _ in range(6):
        novos = []
        for b in pend:
            L = grupo_de(b); grupos[L].append(b)
        pend = novos
    niveis = sorted(grupos); base_L = niveis[0]; e0 = p["e"]; col0 = p["col"]
    # cada nível acima do mais baixo vira uma casa nova
    for k, L in enumerate(niveis[1:]):
        bl = grupos[L]; nome = f"{p['nome']}{'bcd'[k]}"
        col = bpy.data.collections.new(nome); col_casas.children.link(col)
        x0 = min(b["x"] - b["sx"] / 2 for b in bl); x1 = max(b["x"] + b["sx"] / 2 for b in bl); y0 = min(b["z"] - b["sz"] / 2 for b in bl); y1 = max(b["z"] + b["sz"] / 2 for b in bl)
        piso = min(b["y"] - b["sy"] / 2 for b in bl); topo = max(b["y"] + b["sy"] / 2 for b in bl)
        e = bpy.data.objects.new(nome, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 1.0; col.objects.link(e); e.parent = cid
        e.matrix_world = Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, piso)); vl.update()
        e["planta_x0"], e["planta_x1"], e["planta_y0"], e["planta_y1"], e["piso"], e["topo"] = float(x0), float(x1), float(y0), float(y1), float(piso), float(topo)
        e["blocos"] = ",".join(b["n"] for b in bl); e["blocos_json"] = json.dumps(bl)
        n = 0
        for c in list(e0.children):
            if c.type == 'EMPTY' and c.name.startswith("Vaso_"): continue
            ms = [c] if c.type == 'MESH' else [m for m in c.children_recursive if m.type == 'MESH']
            pts = [m.matrix_world @ Vector(v) for m in ms for v in m.bound_box]
            if not pts: continue
            cx = sum(q.x for q in pts) / len(pts); cy = sum(q.y for q in pts) / len(pts); cz = sum(q.z for q in pts) / len(pts)
            if any(dentro_bloco(b, cx, cy, cz) for b in bl) and not any(dentro_bloco(b, cx, cy, cz, 0.0) for b in grupos[base_L]):
                mw = c.matrix_world.copy()
                for cc in list(c.users_collection): cc.objects.unlink(c)
                col.objects.link(c); c.parent = e; c.matrix_world = mw
                for m in c.children_recursive:
                    for cc in list(m.users_collection): cc.objects.unlink(m)
                    col.objects.link(m)
                c.name = c.name.replace(p["nome"] + "_", nome + "_", 1); n += 1
        divididas.append((p["nome"], nome, L, n))
    # atualiza a casa original com só os blocos do nível de baixo
    bl = grupos[base_L]
    x0 = min(b["x"] - b["sx"] / 2 for b in bl); x1 = max(b["x"] + b["sx"] / 2 for b in bl); y0 = min(b["z"] - b["sz"] / 2 for b in bl); y1 = max(b["z"] + b["sz"] / 2 for b in bl)
    e0["planta_x0"], e0["planta_x1"], e0["planta_y0"], e0["planta_y1"], e0["topo"] = float(x0), float(x1), float(y0), float(y1), float(max(b["y"] + b["sy"] / 2 for b in bl))
    e0["blocos"] = ",".join(b["n"] for b in bl); e0["blocos_json"] = json.dumps(bl)
vl.update()
print(f"unidades divididas: {len(divididas)}")
for d in divididas: print(f"  {d[0]} -> {d[1]} (patamar {d[2]}, {d[3]} peças)")
print("prédios agora:", len(predios()), f"({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
