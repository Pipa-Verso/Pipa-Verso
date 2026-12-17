# 17/10/2026 — Braços das manobras dentro da lei (biomecânica): nos clipes do Skater XL o skatista abre/joga o braço para trás
# mais do que o nosso corpo permite (50-50: ombro −110°, limite −55°; cotovelo passando do reto). Em cada quadro com ombro,
# cotovelo ou punho fora, a cadeia do braço daquele lado (Shoulder, Arm, ForeArm, Hand) é misturada com o braço do andar
# APROVADO (xl_andar_APROVADA q0) o mínimo necessário (passos de 10%); o peso é suavizado no tempo (máximo numa janela de ±4
# quadros, depois média) para o braço não pular; mede de novo biomecânica e colisão braço×corpo em todos os quadros.
# Uso: ACOES_FIX = ["mn_5050", ...] → exec
import bpy
# 17/10: antes de mexer/salvar — para o player e devolve o boneco ao lugar do arquivo (o player o desloca nos grinds)
import sys as _s
_t = _s.modules.get("_skate_player")
if _t:
    _t.acao = "parado"
    if getattr(_t, "tick", None):
        try: bpy.app.timers.unregister(_t.tick)
        except Exception: pass
from mathutils import Vector as _V
bpy.data.objects["Genies"].location = _V((4.0, 48.09960174560547, 0.0)); bpy.data.objects["Genies"].rotation_euler = (0, 0, 0)
from mathutils import Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
G = bpy.data.objects['Genies']
CADEIA = {l: [l + 'Shoulder', l + 'Arm', l + 'ForeArm', l + 'Hand'] + [b.name for b in P if b.name.startswith(l + 'ForeArmTwist') and not b.name.endswith('Bind')] for l in ('Left', 'Right')}
CHAVES = ('ombro_flex', 'ombro_abd', 'cotovelo_flex', 'cotovelo_hiperext', 'punho')
G.animation_data.action = bpy.data.actions['xl_andar_APROVADA']; sc.frame_set(0); upd()
REF = {n: P[n].rotation_quaternion.copy() for l in CADEIA for n in CADEIA[l] if n in P}


def fora_lado(l):
    return [x for x in bio.fora(bio.medir()) if x[0].startswith(l + '_') and x[0].split('_', 1)[1] in CHAVES]


def misturar(l, base, w):
    for n in CADEIA[l]:
        if n not in base: continue
        qa = base[n]; qb = REF[n]
        P[n].rotation_quaternion = qa.slerp(qb if qa.dot(qb) >= 0 else -qb, w)
    upd()


for acao in ACOES_FIX:
    act = bpy.data.actions.get(acao)
    if not act: print(acao, "não existe"); continue
    G.animation_data.action = act; n0, n1 = int(act.frame_range[0]), int(act.frame_range[1])
    pesos = {l: [] for l in CADEIA}
    for f in range(n0, n1 + 1):
        sc.frame_set(f); upd()
        for l in CADEIA:
            base = {n: P[n].rotation_quaternion.copy() for n in CADEIA[l] if n in P}; w = 0.0
            while fora_lado(l) and w < 1.0:
                w = min(1.0, w + 0.1); misturar(l, base, w)
            misturar(l, base, 0.0); pesos[l].append(w)
    N = len(pesos['Left'])
    for l in CADEIA:                                         # suavização no tempo: máximo em ±4 quadros, depois média de 5
        mx = [max(pesos[l][max(0, k - 4):k + 5]) for k in range(N)]
        pesos[l] = [sum(mx[max(0, k - 2):k + 3]) / len(mx[max(0, k - 2):k + 3]) for k in range(N)]
    mexidos = 0; resto = []; colis = 0
    for k, f in enumerate(range(n0, n1 + 1)):
        sc.frame_set(f); upd()
        for l in CADEIA:
            if pesos[l][k] <= 0.0: continue
            base = {n: P[n].rotation_quaternion.copy() for n in CADEIA[l] if n in P}
            w = pesos[l][k]
            misturar(l, base, w)
            while fora_lado(l) and w < 1.0: w = min(1.0, w + 0.1); misturar(l, base, w)
            for n in CADEIA[l]:
                if n in P: P[n].keyframe_insert('rotation_quaternion', frame=f)
            mexidos += 1
        fo = [x for x in bio.fora(bio.medir())]
        if fo: resto.append((f, fo[:3]))
        if any(pesos[l][k] > 0.0 for l in CADEIA):                       # colisão só onde o braço mudou (o resto é o clipe já conferido)
            cb = colisoes(('braco_Left', 'braco_Right'))
            if max(v[0] for v in cb.values()) > 0.003: colis += 1
    print(f"{acao}: {N} q | braços corrigidos em {mexidos} (lado×quadro) | ainda fora: {len(resto)} {resto[:3]} | braço×corpo > 3 mm: {colis} q")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
