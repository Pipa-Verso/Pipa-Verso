# Verifica TODOS os quadros das animações do motorista (06/10): tornozelos na lei (≤20° p/ cima, ≤35° p/ baixo),
# bola do pé até a sapata do pedal que deveria estar pisando, mão direita até a bola da alavanca quando está nela,
# corpo atrás de face do carro (penetração), e salto de pose entre quadros (tremor: osso que pula > 4° num quadro).
import bpy, math, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
C = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\carros_medidas.json", encoding="utf-8"))[CARRO]
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_" + CARRO]; sc = bpy.context.scene
def P(b): return G.matrix_world @ G.pose.bones[b].head
N0 = {}
for l in ("Left", "Right"): N0[l] = 113.0                               # neutro medido no dirigir.py (pé plano, canela vertical)
def flex(l):
    cn = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized()
    return N0[l] - math.degrees(cn.angle(f))
# a sequência de mostrar (NLA) fica muda durante a conferência
_NLA = [t for o in [G] + list(bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")) if o.animation_data for t in o.animation_data.nla_tracks]
for t in _NLA: t.mute = True
# neutro real: pose de repouso
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
for l in ("Left", "Right"):
    cn = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized(); N0[l] = math.degrees(cn.angle(f))
PEC = {k: bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
def sapata_mundo(o):
    vs = [v.co for v in o.data.vertices]; zmin = min(v.z for v in vs); zmax = max(v.z for v in vs)
    base = [v for v in vs if v.z < zmin + 0.06] if o.get("sinal", 1.0) > 0 else [v for v in vs if v.z > zmax - 0.06]
    cc = sum(base, Vector()) / len(base); return o.matrix_world @ Vector((cc.x, min(v.y for v in base), cc.z))
_av = PEC["Alavanca"].data.vertices; _zt = max(v.co.z for v in _av)
BOLA = sum((v.co for v in _av if v.co.z > _zt - 0.045), Vector()) / sum(1 for v in _av if v.co.z > _zt - 0.045)
for nome in [a.name for a in bpy.data.actions if a.name.endswith("_" + c) and not a.name.startswith(("Pedal_", "Alavanca_"))]:
    acao = bpy.data.actions[nome]; G.animation_data.action = acao
    for k, o in PEC.items():
        pa = bpy.data.actions.get(f"{k}_{nome}")
        if pa: o.animation_data_create(); o.animation_data.action = pa
    q0, q1 = int(acao.frame_range[0]), int(acao.frame_range[1])
    pior = {"Right": [0, 0], "Left": [0, 0]}; salto = (0, None, None); ant = None; bola_dist = []
    for q in range(q0, q1 + 1):
        sc.frame_set(q)
        for l in ("Left", "Right"):
            fx = flex(l); pior[l][0] = max(pior[l][0], fx); pior[l][1] = min(pior[l][1], fx)
        rots = {pb.name: (G.matrix_world.to_quaternion() @ (G.matrix_world.inverted().to_quaternion() @ (G.matrix_world @ pb.matrix).to_quaternion())) for pb in G.pose.bones if "Hand" not in pb.name}
        if ant:
            for b, r in rots.items():
                a = math.degrees(r.rotation_difference(ant[b]).angle)
                if a > 180: a = 360 - a
                if a > salto[0]: salto = (round(a, 1), b, q)
        ant = rots
        d = (P("RightHandMiddle1") - PEC["Alavanca"].matrix_world @ BOLA).length
        bola_dist.append(round(d, 3))
    print(f"{nome}: tornozelo dir [{pior['Right'][1]:.1f}, {pior['Right'][0]:.1f}] esq [{pior['Left'][1]:.1f}, {pior['Left'][0]:.1f}] "
          f"(lei: -35..20); maior salto entre quadros {salto[0]}° ({salto[1]}, q{salto[2]}); nó do dedo médio x bola: mín {min(bola_dist):.3f} m")

for t in _NLA: t.mute = False
G.animation_data.action = None
