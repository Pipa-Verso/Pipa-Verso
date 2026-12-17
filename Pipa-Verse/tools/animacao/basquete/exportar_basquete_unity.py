# 16/10/2026 — Exporta as 49 animações APROVADAS do basquete para o Unity (só para a pasta de espera; o Unity recebe com aplicar fora do Play).
# Corpo → pose_bq_<nome>.json (formato do PoseCalculadaGenies). Bola → bola_bq_<nome>.json: centro da bola por quadro no espaço da
# origem do Genies, eixo do Unity ((x,y,z) → (−x, z, −y)). indice_basquete.json: quadros, laço, aro (alto ou baixo) no espaço da origem.
import bpy, json, re, os
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/skate_anim/exportar_pose_json_skate.py", encoding="utf-8").read())
SAI = "C:/re_skate/unity_stage/basquete/"; os.makedirs(SAI, exist_ok=True)
_tm = __import__("sys").modules.get("_bq_player")
if _tm: _tm.acao = None
for h in list(bpy.app.handlers.frame_change_post):
    if getattr(h, "__name__", "") == "_aro_da_acao": bpy.app.handlers.frame_change_post.remove(h)
G = bpy.data.objects["Genies"]; BO = bpy.data.objects["BolaBasquete"]; sc = bpy.context.scene; Gi = G.matrix_world.inverted()
src = open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/basquete/basquete_enterradas_APROVADA_fonte.py", encoding="utf-8").read()
LACO = {m.group(1): m.group(2) == "True" for m in re.finditer(r"'(bq_\w+)': \(\d+, (True|False),", src)}
un = lambda v: [round(-v.x, 5), round(v.z, 5), round(-v.y, 5)]
ARO_ALTO = un(Gi @ bpy.data.objects["Aro"].matrix_world.translation)
ARO_BAIXO = {"bq_enterrada_1mao": (3.842, 47.749, 1.64), "bq_enterrada_2maos": (3.941, 47.742, 1.64)}
from mathutils import Vector
ind = {}
for a in sorted(x.name for x in bpy.data.actions if x.name.startswith("bq_") and x.name.endswith("_APROVADA")):
    nome = a[3:-9]; d = exportar(a, G, SAI + f"pose_bq_{nome}.json")
    ba = bpy.data.actions.get("bola_" + a); pos = []
    if ba:
        antes = BO.animation_data.action; BO.animation_data.action = ba
        if BO.animation_data.action_slot is None and len(ba.slots): BO.animation_data.action_slot = ba.slots[0]
        for f in range(d["quadros"]):
            sc.frame_set(f); bpy.context.view_layer.update(); pos += un(Gi @ BO.matrix_world.translation)
        BO.animation_data.action = antes
        json.dump({"acao": "bola_" + a, "fps": 30, "quadros": d["quadros"], "pos": pos}, open(SAI + f"bola_bq_{nome}.json", "w"), separators=(",", ":"))
    aro = un(Gi @ Vector(ARO_BAIXO[a[:-9]])) if a[:-9] in ARO_BAIXO else ARO_ALTO
    ind[nome] = {"quadros": d["quadros"], "laco": LACO.get(a[:-9], False), "bola": bool(ba), "aro": aro, "aro_baixo": a[:-9] in ARO_BAIXO}
json.dump({"fps": 30, "raio_bola": round(BO.dimensions.x / 2, 4), "acoes": ind}, open(SAI + "indice_basquete.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("exportadas", len(ind), "| com bola", sum(v["bola"] for v in ind.values()), "| laço", sum(v["laco"] for v in ind.values()), "| aro alto", ARO_ALTO)
