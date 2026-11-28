# Pega da pipa pela borda (tarefa 8): mede, no quadro 0 da segurar_pipa, quanto a malha da mão invade o papel.
# Regra: todo ponto da mão cuja projeção cai DENTRO do losango da pipa tem que estar ≥2 mm atrás do papel (lado do
# corpo), exceto o polegar (Thumb2/Thumb3), que tem que estar ≥2 mm na frente. A borda entra no vão polegar-indicador.
# Busca a posição do punho (no referencial da pipa) e o giro do polegar que zeram as violações; grava em pega_pipa.json.
import bpy, math, json, itertools
from mathutils import Vector, Matrix, Quaternion
g = {"__name__": "__main__", "SO_DEFINIR": True}
f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/segurar_pipa.py"
try: exec(compile(open(f, encoding="utf-8").read(), f, "exec"), g)
except RuntimeError as e:
    if str(e) != "SO_DEFINIR": raise
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; ik2 = g["ik2"]; upd = g["upd"]; quadro_mao = g["quadro_mao"]
F, L, U = g["F"], g["L"], g["U"]; S = g["S"]
MESH = bpy.data.objects["Default"]
GRP = {gg.index: gg.name for gg in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
SAIL = [Vector((0, .55)), Vector((.42, .08)), Vector((0, -.45)), Vector((-.42, .08))]
def dentro_losango(x, y):
    # losango convexo: dentro se do mesmo lado de todas as arestas
    s = None
    for a, b in zip(SAIL, SAIL[1:] + SAIL[:1]):
        c = (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)
        if s is None: s = c > 0
        elif (c > 0) != s: return False
    return True
def avaliar(l, Mp):
    """pior violação (m) da mão l contra o papel no quadro atual"""
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world
    inv = Mp.inverted(); pior = 0.0; n = 0
    for i, v in enumerate(me.vertices):
        d = DONO[i]
        if not d.startswith(l + "Hand"): continue
        q = inv @ (W @ v.co)                                  # coordenadas da malha da pipa (escala S)
        if not dentro_losango(q.x, q.y): continue
        z = q.z * S                                          # metros; +z = frente (longe do avatar)
        polegar = d.startswith((l + "HandThumb2", l + "HandThumb3"))
        viol = (0.002 - z) if polegar else (z + 0.002)
        if viol > 0: n += 1; pior = max(pior, viol)
    MESH.evaluated_get(dg).to_mesh_clear()
    return pior, n

def zs(l, Mp):
    """(maior z dos pontos sobre o papel que têm de ficar ATRÁS, menor z do polegar 2/3 sobre o papel, nº pontos sobre o papel)"""
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world; inv = Mp.inverted()
    zt, zp, n = -9.0, 9.0, 0
    for i, v in enumerate(me.vertices):
        d = DONO[i]
        if not d.startswith(l + "Hand"): continue
        q = inv @ (W @ v.co)
        if not dentro_losango(q.x, q.y): continue
        n += 1; z = q.z * S
        if d.startswith((l + "HandThumb2", l + "HandThumb3")): zp = min(zp, z)
        else: zt = max(zt, z)
    MESH.evaluated_get(dg).to_mesh_clear()
    return zt, zp, n
pose = g["pose"]; pipa_matriz = g["pipa_matriz"]; colocar_mao = g["colocar_mao"]
G.animation_data.action = None
pose(0); Mp = pipa_matriz(0)
melhor = {}
for l in ("Left", "Right"):
    cand = []
    for u in (-0.01, 0.01, 0.03):
        for v in (-0.03, 0.0, 0.03):
            for ang in (0, 30, 60):
                for tilt in (-30, -15, 0, 15):
                    prm = dict(u=u, v=v, w=0.0, ang=ang, tilt=tilt, tx=0, tz=0, dz=0.0)
                    colocar_mao(l, Mp, prm); zt, zp, n = zs(l, Mp)
                    if n < 40: continue                             # mão quase fora do papel: não segura
                    prm["dz"] = -(zt + 0.003)                         # encosta: o ponto mais à frente fica 3 mm atrás do papel
                    for tx in (-40, -15, 10, 35):
                        for tz in (-60, -30, 0, 30):
                            prm2 = dict(prm, tx=tx, tz=tz)
                            colocar_mao(l, Mp, prm2); zt2, zp2, n2 = zs(l, Mp)
                            viol = max(0.0, zt2 + 0.002) + (max(0.0, 0.002 - zp2) if zp2 < 9 else 0.05)
                            cand.append((round(viol * 1000, 1), n2, prm2))
    cand.sort(key=lambda c: (c[0], -c[1]))
    print(l, "melhores (violação mm, pontos sobre o papel):", [(c[0], c[1], {k: (round(x, 3) if isinstance(x, float) else x) for k, x in c[2].items()}) for c in cand[:4]])
    melhor[l] = cand[0][2]
json.dump(melhor, open("D:/Pipa Verse/Pipa-Verse/tools/animacao/pega_pipa.json", "w"))
