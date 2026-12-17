# Exporta para o Unity (ordem do Eduardo 13/10: "BMX aprovada"): bmx_bunnyhop_APROVADA (corpo, com dedos) e o movimento da bike
# (inclinação para a frente e altura da traseira por quadro) em Resources/bmx_bunnyhop_bike.json. Não muda ações.
import bpy, sys, json, math
from mathutils import Vector
UN = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; antes = G.animation_data.action
sys.argv = ["blender", "--", UN + "pose_bmx_bunnyhop.json", "bmx_bunnyhop_APROVADA"]
exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
G.animation_data.action = antes
# bike: a ação bmx_bunnyhop_bike_APROVADA move o Empty BMX_Azul (gira em volta do contato da roda de trás e sobe)
BR = bpy.data.objects["BMX_Azul"]; antes_b = BR.animation_data.action; BR.animation_data.action = bpy.data.actions["bmx_bunnyhop_bike_APROVADA"]
sc = bpy.context.scene; n = int(bpy.data.actions["bmx_bunnyhop_bike_APROVADA"].frame_range[1]) + 1
sc.frame_set(0); M0 = BR.matrix_world.copy()
pitch, alt_tras, alt_dianteira = [], [], []
tras = Vector((0, 0.399, 0)); fr = Vector((0, -0.486, 0))         # eixos das rodas no referencial da bike (y+ = trás), raio 0,254
for f in range(n):
    sc.frame_set(f); M = BR.matrix_world
    pt = M @ tras; pf = M @ fr; pt0 = M0 @ tras; pf0 = M0 @ fr          # eixos NO MUNDO, no quadro f e no repouso (q0)
    pitch.append(round(math.degrees(math.atan2((pf.z - pt.z) - (pf0.z - pt0.z), 0.885)), 3))
    alt_tras.append(round(pt.z - pt0.z, 4)); alt_dianteira.append(round(pf.z - pf0.z, 4))   # 14/10: antes (M_f·M0⁻¹)@local misturava a translação do Empty → 17 m
BR.animation_data.action = antes_b; sc.frame_set(0)
json.dump({"quadros": n, "fps": 30, "pitch_graus": pitch, "altura_tras": alt_tras, "altura_frente": alt_dianteira,
           "nota": "pitch + = frente para cima; alturas = eixo da roda acima do repouso (m); gira em volta do contato da roda de trás"},
          open(UN + "bmx_bunnyhop_bike.json", "w"), indent=0)
print("pose_bmx_bunnyhop.json", n, "q | pitch máx", max(pitch), "| traseira máx", max(alt_tras), "| frente máx", max(alt_dianteira))
