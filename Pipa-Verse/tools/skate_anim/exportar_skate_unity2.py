# 15/10/2026 — Exporta para o Unity as ações do skate vindas do Skater XL (só as APROVADAS pelo Eduardo).
# Corpo → Resources/pose_skate_<nome>.json (formato do PoseCalculadaGenies, exportar_pose_json_pes.py).
# Shape → Resources/skate_<nome>.json: por quadro, o centro do shape NO CHÃO (embaixo das rodas) e a rotação do shape, no espaço
# da origem do Genies e no eixo do Unity ((x,y,z) → (−x, z, −y); quatérnion (w,x,y,z) → (x, −z, y, w)). Identidade = shape plano
# com o nose para a frente do corpo de referência. O Skate.cs usa isto para pôr a origem do corpo de modo que o shape fique onde o
# jogo o deixa (e, no ollie, para mover o shape como no clipe).
# Uso: ACOES = {"xl_remar": "remar", ...} antes do exec.
import bpy, json
from mathutils import Matrix, Vector
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
UN = globals().get("DESTINO", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/")
G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]; sc = bpy.context.scene
M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0)); Z_RODA = 0.011
Gi = G.matrix_world.inverted()


def _qu(q):
    w, x, y, z = q.w, q.x, -q.z, q.y
    if w < 0: w, x, y, z = -w, -x, -y, -z
    return [round(x, 6), round(y, 6), round(z, 6), round(w, 6)]


for acao, nome in globals().get("ACOES", {}).items():
    corpo = acao + "_APROVADA" if bpy.data.actions.get(acao + "_APROVADA") else acao
    d = exportar(corpo, G, UN + f"pose_skate_{nome}.json")
    sk_act = bpy.data.actions.get(acao + "_APROVADA_skate") or bpy.data.actions[acao + "_skate"]
    antes = SK.animation_data.action; SK.animation_data.action = sk_act
    pos, rot = [], []
    for f in range(d["quadros"]):
        sc.frame_set(f); bpy.context.view_layer.update()
        T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized()
        c = Gi @ (T @ SK_C - R @ Vector((0, 0, Z_RODA)))
        pos += [round(-c.x, 5), round(c.z, 5), round(-c.y, 5)]; rot += _qu(R.to_quaternion())
    SK.animation_data.action = antes
    json.dump({"acao": corpo, "fps": 30, "quadros": d["quadros"], "pos": pos, "rot": rot}, open(UN + f"skate_{nome}.json", "w"), separators=(",", ":"))
    print("exportado", nome, d["quadros"], "q | shape q0", pos[:3])
