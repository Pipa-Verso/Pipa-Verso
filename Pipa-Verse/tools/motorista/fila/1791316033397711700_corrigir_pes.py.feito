# Correção SÓ dos pés nas animações aprovadas do Chevette (06/10, Eduardo: "só tem esses dois detalhes dos pés entrando
# dentro do pedal... arrume isso apenas e não mexa no resto"). Em cada quadro, mede pela malha do pé quanto ela passa da
# face da sapata de cada pedal (do lado do motorista para dentro); se passar, recua o tornozelo na direção da normal da
# sapata (para o motorista) por essa medida + 3 mm e refaz SÓ a perna (coxa e canela por IK; o pé mantém a rotação).
# Grava só UpLeg/Leg/Foot daquele lado naquele quadro. Quadril, tronco, braços, mãos, câmbio e pedais: intocados.
import bpy, math
from mathutils import Vector, Matrix
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; sc = bpy.context.scene
PECA = {k: bpy.data.objects[f"{CARRO}_{k}"] for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
def caixa(o):
    vs = [v.co for v in o.data.vertices]; zmin = min(v.z for v in vs); zmax = max(v.z for v in vs)
    base = [v for v in vs if v.z < zmin + 0.06] if o.get("sinal", 1.0) > 0 else [v for v in vs if v.z > zmax - 0.06]
    return (min(v.x for v in base), max(v.x for v in base), min(v.y for v in base), max(v.y for v in base), min(v.z for v in base), max(v.z for v in base))
CX = {k: caixa(PECA[k]) for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr")}
def upd(): bpy.context.view_layer.update()
def Wm(b): return G.matrix_world @ G.pose.bones[b].matrix
def P(b): return Wm(b).translation.copy()
def setW(b, M): G.pose.bones[b].matrix = G.matrix_world.inverted() @ M; upd()
def rotW(b, q):
    M = Wm(b); p = M.translation.copy(); setW(b, Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-p) @ M)
def folga_pedal(l):
    """menor distância (m) da malha do pé até a face da sapata, com o pé na frente dela (na área da sapata)"""
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    pts = [M @ me.vertices[i].co for i in VPE[l]]; ev.to_mesh_clear()
    melhor = (9.0, None)
    for k, (x0, x1, y0, y1, z0, z1) in CX.items():
        o = PECA[k]; inv = o.matrix_world.inverted()
        for p in pts:
            q = inv @ p
            if x0 - 0.005 <= q.x <= x1 + 0.005 and z0 - 0.005 <= q.z <= z1 + 0.005 and y0 - 0.04 <= q.y < y0 - 0.002:
                d = (y0 - 0.002) - q.y
                if d < melhor[0]: melhor = (d, (o.matrix_world.to_3x3() @ Vector((0, -1, 0))).normalized())
    return melhor
def penetracao(l):
    dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
    pts = [M @ me.vertices[i].co for i in VPE[l]]; ev.to_mesh_clear()
    pior = (0.0, None)
    for k, (x0, x1, y0, y1, z0, z1) in CX.items():
        o = PECA[k]; inv = o.matrix_world.inverted()
        for p in pts:
            q = inv @ p
            # dentro da sapata ou atrás dela (passou da face do motorista), na área da sapata
            if x0 - 0.005 <= q.x <= x1 + 0.005 and z0 - 0.005 <= q.z <= z1 + 0.005 and y0 - 0.002 <= q.y <= y1 + 0.03:
                d = q.y - (y0 - 0.002)
                if d > pior[0]: pior = (d, (o.matrix_world.to_3x3() @ Vector((0, -1, 0))).normalized())
    return pior
def perna_para(l, tornozelo, Rpe):
    """IK de 2 ossos (coxa/canela) com o joelho no mesmo plano em que está (polo = joelho atual), pé com a rotação dada"""
    A, B, C = P(l + "UpLeg"), P(l + "Leg"), P(l + "Foot"); la = (B - A).length; lb = (C - B).length
    d = tornozelo - A; dist = min(d.length, (la + lb) * 0.999); n = d.normalized()
    ca = max(-1, min(1, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = B - A; pp = (pp - n * pp.dot(n)).normalized()
    rotW(l + "UpLeg", (B - A).rotation_difference(n * la * ca + pp * la * sa)); B, C = P(l + "Leg"), P(l + "Foot")
    rotW(l + "Leg", (C - B).rotation_difference(A + n * dist - B))
    Mf = Wm(l + "Foot"); Rn = Rpe.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
_NLA = [t for o in [G] + list(PECA.values()) if o.animation_data for t in o.animation_data.nla_tracks]
for t in _NLA: t.mute = True
FILA = []
for base in ("dirigir", "frear", "pe_acel_freio", "marcha_1_2", "marcha_2_3", "marcha_3_4"):
    a = bpy.data.actions[f"{base}_{c}"]
    for q in range(int(a.frame_range[0]), int(a.frame_range[1]) + 1): FILA.append((base, q))
EST = {"i": 0, "corrigidos": 0, "maior": 0.0, "atual": None}
def _passo():
    if EST["i"] >= len(FILA):
        for t in _NLA: t.mute = False
        G.animation_data.action = None
        for o in PECA.values(): o.animation_data.action = None
        print(f"PÉS CORRIGIDOS: {EST['corrigidos']} pés-quadro recuados; maior recuo {EST['maior'] * 1000:.1f} mm")
        bpy.ops.wm.save_mainfile(); return None
    base, q = FILA[EST["i"]]; nome = f"{base}_{c}"
    if EST["atual"] != nome:
        G.animation_data.action = bpy.data.actions[nome]
        for k, o in PECA.items(): o.animation_data.action = bpy.data.actions.get(f"{k}_{nome}")
        EST["atual"] = nome
    sc.frame_set(q)
    for l in ("Left", "Right"):
        d, n = penetracao(l)
        if d <= 0.0:
            # pé flutuando na frente do pedal (até 3,5 cm): encosta a 3 mm
            f, nf = folga_pedal(l)
            if 0.004 < f < 0.035:
                Rpe = Wm(l + "Foot").to_3x3().normalized()
                perna_para(l, P(l + "Foot") - nf * (f - 0.003), Rpe)
                for b in (l + "UpLeg", l + "Leg", l + "Foot"): G.pose.bones[b].keyframe_insert("rotation_quaternion", frame=q)
                EST["corrigidos"] += 1
            continue
        Rpe = Wm(l + "Foot").to_3x3().normalized(); tot = 0.0
        for _ in range(4):
            tot += d + 0.003
            perna_para(l, P(l + "Foot") + n * (d + 0.003), Rpe)
            d, n2 = penetracao(l)
            if d <= 0.0: break
            n = n2 or n
        for b in (l + "UpLeg", l + "Leg", l + "Foot"):
            pb = G.pose.bones[b]; pb.keyframe_insert("rotation_quaternion", frame=q)
        EST["corrigidos"] += 1; EST["maior"] = max(EST["maior"], tot)
    EST["i"] += 1
    return 0.01
bpy.app.timers.register(_passo, first_interval=0.1)
print("corrigindo os pés em", len(FILA), "quadros")
