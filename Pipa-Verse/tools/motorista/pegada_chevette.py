# Mede a pegada aprovada do Chevette: posição/rotação de cada mão no referencial do aro (radial, tangente, normal) no ponto
# do aro mais perto do nó do dedo médio. Grava pegada_chevette.json para reaproveitar no ônibus.
import bpy, json
from mathutils import Matrix, Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\motorista"
ant = bpy.app.driver_namespace.get("carro_motorista")
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
src = open(D + r"\dirigir.py", encoding="utf-8").read(); src = src[:src.index("acao = bpy.data.actions.get(NOME)")]
g = {"__name__": "__lib__", "bpy": bpy}; exec(compile(src, "dirigir.py", "exec"), g)
bpy.app.driver_namespace["carro_motorista"] = ant
G = g["G"]; CV, NV, RC = g["CV"], g["NV"], g["RC"]; sc = bpy.context.scene
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = bpy.data.actions["dirigir_chevette"]; sc.frame_set(0); bpy.context.view_layer.update()
def quadro_aro(p):
    v = p - CV; pl = v - NV * v.dot(NV); r = pl.normalized(); t = NV.cross(r).normalized()
    M = Matrix((r, t, NV)).transposed().to_4x4(); M.translation = CV + r * RC; return M
out = {}
for l in ("Left", "Right"):
    Mh = G.matrix_world @ G.pose.bones[l + "Hand"].matrix
    Fa = quadro_aro(G.matrix_world @ G.pose.bones[l + "HandMiddle1"].head)
    rel = Fa.inverted() @ Mh
    out[l] = [list(r) for r in rel]
    print(l, "mão no referencial do aro: pos", tuple(round(x, 3) for x in rel.translation))
json.dump(out, open(D + r"\pegada_chevette.json", "w"), indent=1)
G.animation_data.action = None
for t in G.animation_data.nla_tracks: t.mute = False
