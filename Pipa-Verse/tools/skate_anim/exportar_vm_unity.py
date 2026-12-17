# 18/10/2026 — Exporta para o Unity as 29 manobras APROVADAS (vm_<id>_APROVADA): o que o Eduardo aprovou no Blender é o que o jogo
# toca, sem recalcular nada lá.
#  • corpo → pose_skate_mn_<id>.json (exportar_pose_json_skate.py: 22 ossos + dedos + torção do antebraço E da coxa/canela);
#  • shape → skate_mn_<id>.json, por quadro, EM RELAÇÃO À ORIGEM DO CORPO DAQUELE QUADRO (o boneco anda/gira nas ações assadas):
#      pos/rot = centro do shape embaixo das rodas + giro (como o exportar_xl_unity.py, eixo do Unity);
#      apoio   = manual/nose manual/casper: o ponto da malha do shape que toca o chão; grind/slide: o ponto de cima do corrimão onde
#                o shape apoia → o Skate.cs põe a origem do corpo para esse ponto ficar no chão / no trilho;
#      trilho_dir = direção em que o corrimão corre (no espaço do corpo) → o Skate.cs vira o corpo igual ao Blender;
#      q_pop/q_pouso (aéreas), assado = 1.
# Uso: SAIDA = pasta (padrão: tools/skate_anim/unity_stage/Resources) → exec. Eixos: (x, y, z) → (−x, z, −y).
import bpy, json, os
from mathutils import Matrix, Vector
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
SAIDA = globals().get("SAIDA") or r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/unity_stage/Resources/"
os.makedirs(SAIDA, exist_ok=True)
G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]; sc = bpy.context.scene
M0 = Matrix(SK['SK_M0']); SK_C = Vector((-0.079, -0.023, 0.0)); Z_RODA = 0.011; RAIO = 0.025
MS = [o for o in SK.children_recursive if o.type == 'MESH']
AR = ["kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip", "tre_flip",
      "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin"]
CHAO_ = ["manual", "nose_manual", "casper"]
GR = ["grind_50_50", "grind_5_0", "nosegrind", "smith", "feeble", "crooked", "boardslide", "lipslide", "tailslide", "darkslide"]


def U(v): return [round(-v.x, 5), round(v.z, 5), round(-v.y, 5)]


def _qu(q):
    w, x, y, z = q.w, q.x, -q.z, q.y
    if w < 0: w, x, y, z = -w, -x, -y, -z
    return [round(x, 6), round(y, 6), round(z, 6), round(w, 6)]


def verts():
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; out += [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
    return out


for mid in AR + CHAO_ + GR:
    va = bpy.data.actions["vm_" + mid + "_APROVADA"]; vb = bpy.data.actions["vm_" + mid + "_APROVADA_skate"]
    d = exportar(va.name, G, SAIDA + f"pose_skate_mn_{mid}.json")
    antes = (G.animation_data.action, SK.animation_data.action)
    G.animation_data.action = va; SK.animation_data.action = vb
    tm = va.get('trilho')
    if tm:
        Mt = Matrix([tm[0:4], tm[4:8], tm[8:12], tm[12:16]]); o_ = Mt.translation.copy(); d_ = Mt.col[2].to_3d().normalized()
    pos, rot, apoio = [], [], []; tdir = None
    for f in range(d["quadros"]):
        sc.frame_set(f); bpy.context.view_layer.update()
        Gi = G.matrix_world.inverted(); T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized()
        c = Gi @ (T @ SK_C - R @ Vector((0, 0, Z_RODA)))
        pos += U(c); rot += _qu((Gi.to_3x3().normalized() @ R).to_quaternion())
        if mid in CHAO_:
            apoio += U(Gi @ min(verts(), key=lambda v: v.z))                 # ponto do shape que toca o chão
        elif tm:
            cw = T @ SK_C; u = (cw - o_).dot(d_); topo = o_ + d_ * u + Vector((0, 0, RAIO))   # cima do corrimão, debaixo do shape
            apoio += U(Gi @ topo)
            if tdir is None: tdir = U((Gi.to_3x3().normalized() @ d_).normalized())
    G.animation_data.action, SK.animation_data.action = antes
    j = {"acao": va.name, "fps": 30, "quadros": d["quadros"], "pos": pos, "rot": rot, "assado": 1}
    if apoio: j["apoio"] = apoio
    if tdir: j["trilho_dir"] = tdir
    if mid in AR: j.update({"q_pop": 3, "q_pouso": 14, "virado": 0, "corpo": 0})
    json.dump(j, open(SAIDA + f"skate_mn_{mid}.json", "w"), separators=(",", ":"))
    print("exportado", mid, d["quadros"], "q", "| apoio" if apoio else "", "| trilho_dir " + str(tdir) if tdir else "")
