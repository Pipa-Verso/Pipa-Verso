# Portas-janela das sacadas (vãos envidraçados > 1,7 m de altura, <= 2,5 m de largura) -> Elementos Cenario/Portas/glass_door_372.glb
# (modelo AbGLB_porta_sacada já importado). Remove caixilho/grade do vão, mantém moldura de pedra e vidro escuro; frente da porta
# a 2 cm da parede. Roda via tools/bl.sh.
import bpy, json, os, math, time, collections, numpy as np
from mathutils import Vector, Matrix
T0 = time.time(); RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
AB = json.load(open(os.path.join(T, "aberturas.json"), encoding="utf-8")); MOD = json.load(open(os.path.join(T, "aberturas_modelos.json"), encoding="utf-8"))
m = MOD["porta_sacada"]; MESH = bpy.data.objects["Modelo_porta_sacada"].data
src = open(os.path.join(T, "aberturas_trocar_blender.py"), encoding="utf-8").read()
exec(src[src.index("def dados(me):"):src.index("por_casa = collections.defaultdict(list)")])
sac = [a for a in AB if a["tipo"] == "janela" and a["altura"] > 1.7 and a["largura"] <= 2.5]
por_casa = collections.defaultdict(list)
for a in sac: por_casa[a["casa"]].append(a)
n = 0; nf_rem = 0
for casa, abs_ in por_casa.items():
    col = bpy.data.collections.get(casa); e = next((o for o in col.objects if o.type == 'EMPTY'), None) if col else None
    if not col or not e: continue
    for o in [o for o in col.objects if "_PortaSacada_" in o.name]: bpy.data.objects.remove(o)
    cache = {}
    for ob in col.objects:
        if ob.type != 'MESH' or ob.data.name.startswith(("AbGLB_", "CaixaGLB", "PlantaGLB")) or "Escada" in ob.name or ob.name.startswith("Toldo_"): continue
        mats = [mm.name if mm else "" for mm in ob.data.materials]
        if not any(any(k in mm for k in ("vidro", "madeira", "liso", "metal_pintado", "tri_pedra_ffffff")) for mm in mats): continue
        lv, ls, lt, mi, co, uv = dados(ob.data); nf = len(ob.data.polygons)
        if nf == 0: continue
        M = np.array(ob.matrix_world); cow = co @ M[:3, :3].T + M[:3, 3]
        fl = np.repeat(np.arange(nf), lt); P = cow[lv]; mn = np.full((nf, 3), 9e9); mx = np.full((nf, 3), -9e9)
        for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
        fica = np.array([("tri_pedra_ffffff" in mats[k]) or ("vidro" in mats[k]) for k in mi]); cache[ob.name] = (mn, mx, (mn + mx) / 2, fica)
    retirar = collections.defaultdict(set)
    for i, a in enumerate(abs_):
        c = np.array([a["cx"], a["cy"], a["cz"]]); fino = 0 if a["eixo"] == "x" else 1; largo = 1 - fino; fora = a["fora"]
        lo = c.copy(); hi = c.copy(); lo[largo] -= a["largura"] / 2 + 0.12; hi[largo] += a["largura"] / 2 + 0.12; lo[2] -= a["altura"] / 2 + 0.12; hi[2] += a["altura"] / 2 + 0.12; lo[fino] -= 0.3; hi[fino] += 0.3
        parede = None
        for nome, (mn, mx, ce, fica) in cache.items():
            dentro = (ce >= lo).all(1) & (ce <= hi).all(1)
            if not dentro.any(): continue
            idx = np.nonzero(dentro & ~fica)[0]
            if len(idx): retirar[nome].update(idx.tolist())
            ip = np.nonzero(dentro & fica & ~np.array(["vidro" in (bpy.data.objects[nome].data.materials[0].name if bpy.data.objects[nome].data.materials else "") for _ in range(len(ce))]))[0]
            if len(ip):
                v = (mn[ip, fino] if fora > 0 else mx[ip, fino]); cand = v.min() if fora > 0 else v.max()
                parede = cand if parede is None else (min(parede, cand) if fora > 0 else max(parede, cand))
        if parede is None: parede = c[fino] + fora * 0.04
        sx = (a["largura"] + 0.06) / m["largura"]; sz = (a["altura"] + 0.04) / m["altura"]; sy = min(sx, sz); z0 = a["cz"] - a["altura"] / 2
        rot = (0.0 if fora * -1 > 0 else math.pi) if fino == 1 else (math.pi / 2 if fora * -1 > 0 else -math.pi / 2)
        pos = c.copy(); pos[2] = z0; pos[fino] = parede + fora * 0.02 + fora * m["y_frente"] * sy
        ob = bpy.data.objects.new(f"{casa}_PortaSacada_{i + 1:02d}", MESH); col.objects.link(ob); ob.parent = e
        ob.matrix_world = Matrix.Translation(Vector(pos)) @ Matrix.Rotation(rot, 4, 'Z') @ Matrix.Diagonal((sx, sy, sz, 1.0)); n += 1
    for nome, fs in retirar.items():
        ob = bpy.data.objects[nome]; nf_rem += len(fs); manter_faces(ob, set(range(len(ob.data.polygons))) - fs)
        if len(ob.data.polygons) == 0: bpy.data.objects.remove(ob)
bpy.context.view_layer.update()
print(f"portas de sacada colocadas: {n} de {len(sac)}; faces antigas removidas: {nf_rem} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
