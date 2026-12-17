# Conferência da referência PES no Genies (15/10/2026): retarget × ref.json (ângulos), Biomecanica em TODOS os quadros
# (separando o que já vem do PES = herdado), chão (pé mais baixo da malha). Roda no avatar original "Genies".
# Uso: PASTAS = [...] (None = todas) ; exec(open(este).read())   → imprime e grava conferencia_<pasta>.json em fotos_pes\
import bpy, json, os, re
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
RAIZ = r"C:\tools\pes\referencia_animacoes"; SAI = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\fotos_pes"
os.makedirs(SAI, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]
PASTAS = globals().get("PASTAS")
todas = sorted([d for d in os.listdir(RAIZ) if re.match(r"^\d\d[a-z]?_", d)], key=lambda d: (int(d[:2]), d[2] if d[2] != "_" else ""))
pedir0 = todas if PASTAS is None else [p for p in todas if p in PASTAS]
VARIANTES = globals().get("VARIANTES", True)
pedir = []
for p0 in pedir0:
    pedir.append((p0, os.path.join(RAIZ, p0)))
    vd = os.path.join(RAIZ, p0, "variantes")
    if VARIANTES and os.path.isdir(vd):
        pedir += [(p0 + "__" + v, os.path.join(vd, v)) for v in sorted(os.listdir(vd)) if os.path.isfile(os.path.join(vd, v, "ref.json"))]
from mathutils import Matrix, Quaternion
A = G.data; H = {b.name: b.head_local.copy() for b in A.bones}
def _base(d, a):
    d = d.normalized(); a = (a - d * a.dot(d)).normalized(); return Matrix((d, a, d.cross(a))).transposed()
CMAT = {}
for l in ("Left", "Right"):
    atr = H[l + "HandIndex1"] - H[l + "HandPinky1"]
    dirs = {l + "Arm": H[l + "ForeArm"] - H[l + "Arm"], l + "ForeArm": H[l + "Hand"] - H[l + "ForeArm"], l + "Hand": H[l + "HandMiddle1"] - H[l + "Hand"]}
    for j in (1, 2, 3): dirs[l + "ForeArmTwist%dBind" % j] = dirs[l + "ForeArm"]
    for n, d in dirs.items(): CMAT[n] = _base(d, atr) @ _base(Vector((0, 0, -1)), Vector((0, -1, 0))).transposed()
COMP = ["joelho_flex", "quadril_flex", "tornozelo", "coluna_flex", "cotovelo_flex", "ombro_flex", "quadril_abd", "ombro_abd", "pescoco_flex", "coluna_rot"]
def chave_bio(k):  # ref 'joelho_flex_D' -> 'Right_joelho_flex'
    if k.endswith("_D"): return "Right_" + k[:-2]
    if k.endswith("_E"): return "Left_" + k[:-2]
    return k
def chave_ref(k):
    if k.startswith("Right_"): return k[6:] + "_D"
    if k.startswith("Left_"): return k[5:] + "_E"
    return k
if G.animation_data is None: G.animation_data_create()
G.animation_data.action = None
for pb in G.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
bpy.context.view_layer.update()
bio = Biomecanica(G)
# referencial: no repouso do Genies a Biomecanica já lê quadril_flex −4,8° e ombro_flex −7,2°/abd 60° (eixo 'up' = Hips→Neck inclinado,
# braços em A) e desconta 5,5° do cotovelo; o ref.json do PES parte da canônica (0). Para comparar, desconta-se esse deslocamento constante.
OFS = {k: v for k, v in bio.medir().items() if k.split('_', 1)[-1] in ('quadril_flex', 'ombro_flex')}
def corrigido(m, b):
    c = dict(m)
    for k, v in OFS.items(): c[k] = m[k] - v
    for l in ('Right_', 'Left_'): c[l + 'cotovelo_flex'] = b[l + 'cotovelo_flex']
    return c
for p, dj in pedir:
    ref = json.load(open(os.path.join(dj, "ref.json"), encoding="utf-8")); cols = ref["colunas_angulos"]
    rg = json.load(open(os.path.join(dj, "rot_genies.json"), encoding="utf-8")); rot_max = 0.0
    act = bpy.data.actions.get("PES_" + p + "_APROVADA") or bpy.data.actions["PES_" + p]; G.animation_data.action = act; G.animation_data.action_slot = act.slots[0]
    n = int(act.frame_range[1]) + 1
    contato = ref["contatos"][0]["quadro"] if ref.get("contatos") else n // 2
    q3 = sorted({0, min(contato, n - 1), n - 1})
    herd = {(e["quadro"], e["junta"]) for e in ref.get("biomecanica_fora_do_limite", [])}
    dif_max = {}; dif3 = {}; fora_herd = {}; fora_conv = {}; fora_ref = {}; chao = []
    for f in range(n):
        sc.frame_set(f); bpy.context.view_layer.update(); m = bio.medir(); mc = corrigido(m, bio._bruto())
        ang = dict(zip(cols, ref["quadros"][f]["ang"]))
        for k, v in mc.items():
            base = k.split("_", 1)[1] if k.startswith(("Right_", "Left_")) else k
            kr = chave_ref(k)
            if base in COMP and kr in ang:
                d = abs(v - ang[kr]); d = min(d, abs(360 - d))
                if d > dif_max.get(k, (0, 0))[0]: dif_max[k] = (round(d, 1), f)
                if f in q3: dif3.setdefault(k, []).append(round(v - ang[kr], 1))
        for f_, k, v, lim in [(f,) + x for x in bio.fora(m)]:
            base = k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k; lo, hi = LIMITES[base]
            if (f, chave_ref(k)) in herd: alvo = fora_herd
            elif lo - 0.5 <= mc[k] <= hi + 0.5: alvo = fora_ref
            else: alvo = fora_conv
            alvo.setdefault(k, []).append((f, v))
        for bn, qs in rg["global"].items():
            pb = G.pose.bones[bn]; D = pb.matrix.to_3x3() @ A.bones[bn].matrix_local.to_3x3().inverted()
            if bn in CMAT: D = D @ CMAT[bn]
            x = qs[f]; rot_max = max(rot_max, math.degrees(D.to_quaternion().rotation_difference(Quaternion((x[3], x[0], x[1], x[2]))).angle))
        dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh()
        chao.append(min((CORPO.matrix_world @ v.co).z for v in me.vertices) - G.matrix_world.translation.z); ev.to_mesh_clear()
    piores = sorted(dif_max.items(), key=lambda x: -x[1][0])[:6]
    res = {"pasta": p, "quadros_comparados": q3, "dif_max_todos_quadros": dif_max, "dif_nos_3_quadros": dif3,
           "fora_herdado_pes": {k: (min(x[0] for x in v), max(x[0] for x in v), min(y for _, y in v), max(y for _, y in v)) for k, v in fora_herd.items()},
           "fora_conversao": {k: (min(x[0] for x in v), max(x[0] for x in v), min(y for _, y in v), max(y for _, y in v), len(v)) for k, v in fora_conv.items()},
           "fora_so_pelo_referencial_do_repouso": {k: (min(x[0] for x in v), max(x[0] for x in v), min(y for _, y in v), max(y for _, y in v)) for k, v in fora_ref.items()},
           "rotacao_aplicada_vs_json_max_graus": round(rot_max, 3), "chao_min_m": round(min(chao), 3), "chao_max_m": round(max(chao), 3)}
    json.dump(res, open(os.path.join(SAI, f"conferencia_{p}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    d3 = max((abs(x) for v in dif3.values() for x in v), default=0)
    print(f"{p}: rot×JSON {rot_max:.2f}° | q{q3} dif3max {d3:.1f}° | piores(todos q) {[(k, v) for k, v in piores]} | herdado {list(res['fora_herdado_pes'])} | CONVERSÃO {res['fora_conversao']} | só referencial {res['fora_so_pelo_referencial_do_repouso']} | chão {res['chao_min_m']}..{res['chao_max_m']}")
G.animation_data.action = None
