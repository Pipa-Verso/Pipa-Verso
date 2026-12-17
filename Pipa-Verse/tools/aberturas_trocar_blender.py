# Troca janelas e portas (03/10/2026) conforme tools/aberturas.json e os modelos AbGLB_* (aberturas_modelos_blender.py).
# casa: window.glb + door_wood | predio: janela 4 folhas + door_with_lock | loja: janela 4 folhas + wooden_door.
# Remove do vão: vidro, caixilho (madeira/liso), grade (metal) e folha da porta; MANTÉM a moldura de pedra (Pedras).
# Vitrines (> 2,5 m) e vãos envidraçados de porta (altura > 1,7 m) ficam como estão. Frente do modelo para fora da parede
# (FRENTE_Y = lado -Y do modelo normalizado; ajustar por modelo se a foto mostrar o verso). Roda via tools/bl.sh.
import bpy, json, os, math, time, collections
import numpy as np
from mathutils import Vector, Matrix

T0 = time.time(); RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
AB = json.load(open(os.path.join(T, "aberturas.json"), encoding="utf-8"))
MOD = json.load(open(os.path.join(T, "aberturas_modelos.json"), encoding="utf-8"))
MODELO = {("casa", "janela"): "janela_casa", ("predio", "janela"): "janela_predio", ("loja", "janela"): "janela_predio",
          ("casa", "porta"): "porta_casa", ("predio", "porta"): "porta_predio", ("loja", "porta"): "porta_loja"}
FRENTE_Y = {"janela_casa": -1, "janela_predio": -1, "porta_casa": -1, "porta_predio": -1, "porta_loja": -1}   # -1: frente olha para -Y
MESH = {k: bpy.data.objects["Modelo_" + k].data for k in MOD}
vl = bpy.context.view_layer


def dados(me):
    nf = len(me.polygons)
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    ls = np.empty(nf, np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(nf, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(nf, np.int32); me.polygons.foreach_get("material_index", mi)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = None
    if me.uv_layers:
        uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    return lv, ls, lt, mi, co, uv


def manter_faces(ob, manter):
    lv, ls, lt, mi, co, uv = dados(ob.data); me = ob.data
    manter = np.array(sorted(manter), dtype=np.int64)
    loops = np.concatenate([np.arange(s, s + t) for s, t in zip(ls[manter], lt[manter])]) if len(manter) else np.zeros(0, np.int32)
    vids = lv[loops]; uniq, inv = np.unique(vids, return_inverse=True)
    novo = bpy.data.meshes.new(me.name + "_s")
    novo.vertices.add(len(uniq)); novo.vertices.foreach_set("co", co[uniq].ravel())
    novo.loops.add(len(loops)); novo.loops.foreach_set("vertex_index", inv.astype(np.int32))
    novo.polygons.add(len(manter))
    if len(manter):
        novo.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lt[manter])[:-1]]).astype(np.int32))
        novo.polygons.foreach_set("material_index", mi[manter])
    if uv is not None:
        l = novo.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[loops].ravel())
    for m in me.materials: novo.materials.append(m)
    novo.update(); novo.validate(); ob.data = novo
    if me.users == 0: bpy.data.meshes.remove(me)


por_casa = collections.defaultdict(list)
for a in AB:
    if a["tipo"] == "janela" and (a["largura"] > 2.5 or a["altura"] > 1.7): continue
    por_casa[a["casa"]].append(a)
n_ok = 0; n_faces = 0; pulos = collections.Counter(); cont = collections.Counter()
for nome_casa, abs_ in por_casa.items():
    col = bpy.data.collections.get(nome_casa)
    e = next((o for o in col.objects if o.type == 'EMPTY'), None) if col else None
    if not col or not e: pulos["sem casa"] += len(abs_); continue
    for o in [o for o in col.objects if o.name.split("_")[-1].startswith(("Janela", "Porta")) and o.type == 'MESH' and o.data.name.startswith("AbGLB_")]:
        bpy.data.objects.remove(o)
    # caches de faces dos objetos da casa que podem conter peças de abertura
    cache = {}
    for ob in col.objects:
        if ob.type != 'MESH' or ob.data.name.startswith(("AbGLB_", "CaixaGLB", "PlantaGLB")) or "Escada" in ob.name or ob.name.startswith("Toldo_"): continue
        mats = [m.name if m else "" for m in ob.data.materials]
        if not any(any(k in m for k in ("vidro", "madeira", "liso", "metal_pintado", "tri_pedra_ffffff")) for m in mats): continue
        lv, ls, lt, mi, co, uv = dados(ob.data); nf = len(ob.data.polygons)
        if nf == 0: continue
        M = np.array(ob.matrix_world); cow = co @ M[:3, :3].T + M[:3, 3]
        fl = np.repeat(np.arange(nf), lt); P = cow[lv]; mn = np.full((nf, 3), 9e9); mx = np.full((nf, 3), -9e9)
        for k in range(3): np.minimum.at(mn[:, k], fl, P[:, k]); np.maximum.at(mx[:, k], fl, P[:, k])
        pedra = np.array([("tri_pedra_ffffff" in mats[k]) or ("vidro" in mats[k]) for k in mi]); cache[ob.name] = (mn, mx, (mn + mx) / 2, pedra)   # pedra e vidro ficam
    retirar = collections.defaultdict(set)
    for i, a in enumerate(abs_):
        c = np.array([a["cx"], a["cy"], a["cz"]]); fino = 0 if a["eixo"] == "x" else 1; largo = 1 - fino; fora = a["fora"]
        meia_l = a["largura"] / 2 + 0.12; meia_h = a["altura"] / 2 + 0.12; meia_f = 0.3
        lo = c.copy(); hi = c.copy(); lo[largo] -= meia_l; hi[largo] += meia_l; lo[2] -= meia_h; hi[2] += meia_h; lo[fino] -= meia_f; hi[fino] += meia_f
        parede = None
        for nome, (mn, mx, ce, pedra) in cache.items():
            dentro = (ce >= lo).all(1) & (ce <= hi).all(1)
            if not dentro.any(): continue
            idx = np.nonzero(dentro & ~pedra)[0]
            if len(idx): retirar[nome].update(idx.tolist())
            ip = np.nonzero(dentro & pedra)[0]
            if len(ip):   # moldura: face da parede = extremo da moldura para DENTRO
                v = (mn[ip, fino] if fora > 0 else mx[ip, fino]); cand = v.min() if fora > 0 else v.max()
                parede = cand if parede is None else (min(parede, cand) if fora > 0 else max(parede, cand))
        if parede is None: parede = c[fino] + fora * 0.04
        k = MODELO[(a["classe"], a["tipo"])]; m = MOD[k]
        if a["tipo"] == "janela": sx = (a["largura"] + 0.10) / m["largura"]; sz = (a["altura"] + 0.10) / m["altura"]; z0 = a["cz"] - a["altura"] / 2 - 0.05
        else: sx = min(a["largura"] + 0.06, 1.4) / m["largura"]; sz = (a["altura"] + 0.04) / m["altura"]; z0 = a["cz"] - a["altura"] / 2
        sy = min(sx, sz)
        # frente do modelo (-Y local) para "fora": rotação em Z
        if fino == 1: rot = 0.0 if fora * FRENTE_Y[k] > 0 else math.pi
        else: rot = math.pi / 2 if fora * FRENTE_Y[k] > 0 else -math.pi / 2
        pos = c.copy(); pos[2] = z0
        pos[fino] = parede + fora * 0.02 + fora * m["y_frente"] * sy        # frente da folha (y_frente, negativo) a 2 cm fora da parede
        ob = bpy.data.objects.new(f"{nome_casa}_{'Janela' if a['tipo'] == 'janela' else 'Porta'}_{i + 1:02d}", MESH[k]); col.objects.link(ob); ob.parent = e
        ob.matrix_world = Matrix.Translation(Vector(pos)) @ Matrix.Rotation(rot, 4, 'Z') @ Matrix.Diagonal((sx, sy, sz, 1.0))
        n_ok += 1; cont[k] += 1
    for nome, fs in retirar.items():
        ob = bpy.data.objects[nome]; n_faces += len(fs); manter_faces(ob, set(range(len(ob.data.polygons))) - fs)
        if len(ob.data.polygons) == 0: bpy.data.objects.remove(ob)
vl.update()
print(f"aberturas trocadas: {n_ok} {dict(cont)}; faces antigas removidas: {n_faces}; puladas: {dict(pulos)}; vitrines/vãos altos mantidos: {sum(1 for a in AB if a['tipo'] == 'janela' and (a['largura'] > 2.5 or a['altura'] > 1.7))} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
