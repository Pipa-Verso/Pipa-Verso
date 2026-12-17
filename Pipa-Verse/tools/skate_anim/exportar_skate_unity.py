# Exporta para o Unity as ações do skate APROVADAS (só rodar depois do "aprovado" do Eduardo, lei de 05/10):
# corpo → Resources/pose_<acao>.json (exportar_pose_json.py, com dedos) e o movimento do shape → Resources/<acao>_skate.json
# (altura do centro, pitch (+ nose sobe) e roll (+ lado dos dedos desce) por quadro, medidos no MUNDO: eixos das rodas no quadro f
# menos no repouso — nunca (M_f·M0⁻¹)@local, que misturava a translação e deu 17 m no bunny hop em 14/10).
# Uso: ACOES = ["sk_deslizar", ...] antes do exec; sem ACOES exporta todas as *_APROVADA que existirem.
import bpy, sys, json, math
from mathutils import Vector, Matrix
UN = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
assert src.count(a) == 1
src = src.replace(a, a + ' + ' + repr(DEDOS))
G = bpy.data.objects["Genies"]; SK = bpy.data.objects["Skate"]; sc = bpy.context.scene
ACOES = globals().get("ACOES") or sorted(n[:-9] for n in bpy.data.actions.keys() if n.endswith("_APROVADA") and n.startswith("sk_") and not n.endswith("_skate_APROVADA"))
antes = G.animation_data.action; antes_s = SK.animation_data.action if SK.animation_data else None
# geometria do shape (setup_skate2.py): centro e eixos das rodas no espaço da medição (raiz em M0)
M0 = Matrix(SK['SK_M0']) if 'SK_M0' in SK else SK.matrix_world.copy()
C = Vector((-0.079, -0.023, 0.0)); RT = Vector((-0.079, 0.214, 0.011)); RF = Vector((-0.079, -0.230, 0.011)); LAT = Vector((0.009, -0.023, 0.011))
for acao in ACOES:
    corpo = bpy.data.actions.get(acao + "_APROVADA") or bpy.data.actions.get(acao)
    skate = bpy.data.actions.get(acao + "_skate_APROVADA") or bpy.data.actions.get(acao + "_skate")
    if corpo is None: print("sem ação", acao); continue
    sys.argv = ["blender", "--", UN + f"pose_{acao}.json", corpo.name]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
    if skate is not None:
        if SK.animation_data is None: SK.animation_data_create()
        SK.animation_data.action = skate; n = int(skate.frame_range[1]) + 1
        sc.frame_set(0); Mb = SK.matrix_world.copy()
        def pts(M): T = M @ M0.inverted(); return T @ C, T @ RT, T @ RF, T @ LAT
        c0, rt0, rf0, lat0 = pts(Mb)
        alt, pitch, roll = [], [], []
        for f in range(n):
            sc.frame_set(f); c, rt, rf, lat = pts(SK.matrix_world)
            alt.append(round(c.z - c0.z, 4))
            pitch.append(round(math.degrees(math.atan2((rf.z - rt.z) - (rf0.z - rt0.z), (rf - rt).length)), 3))
            roll.append(round(math.degrees(math.atan2((lat.z - c.z) - (lat0.z - c0.z), (lat - c).length)), 3))
        json.dump({"quadros": n, "fps": 30, "altura": alt, "pitch_graus": pitch, "roll_graus": roll,
                   "nota": "centro do shape acima do repouso (m); pitch + = nose sobe (em volta do contato da roda de trás); roll + = lado dos dedos desce"},
                  open(UN + f"{acao}_skate.json", "w"), indent=0)
        print(acao, "skate:", n, "q | altura máx", max(alt), "| pitch", min(pitch), max(pitch), "| roll", min(roll), max(roll))
    print("exportado", acao)
G.animation_data.action = antes
if SK.animation_data: SK.animation_data.action = antes_s
sc.frame_set(0)
