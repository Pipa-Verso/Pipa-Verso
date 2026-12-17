# penetração pé x sapata dos pedais, medida pela malha, em todos os quadros (passo 2) das animações gravadas
import bpy
from mathutils import Vector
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
# desliga o NLA de mostrar e usa as ações direto
salvo = {}
for o in [G] + list(PECA.values()):
    ad = o.animation_data; salvo[o.name] = [t.mute for t in ad.nla_tracks]
    for t in ad.nla_tracks: t.mute = True
res = {}
for nome in ("dirigir", "frear", "pe_acel_freio", "marcha_1_2", "marcha_2_3", "marcha_3_4"):
    a = bpy.data.actions[f"{nome}_{c}"]; G.animation_data.action = a
    for k, o in PECA.items(): o.animation_data.action = bpy.data.actions.get(f"{k}_{nome}_{c}")
    pior = (0, None, None, None); folga = {}
    for q in range(int(a.frame_range[0]), int(a.frame_range[1]) + 1, 2):
        sc.frame_set(q); dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
        for l in ("Left", "Right"):
            pts = [M @ me.vertices[i].co for i in VPE[l]]
            for k, (x0, x1, y0, y1, z0, z1) in CX.items():
                inv = PECA[k].matrix_world.inverted()
                for p in pts:
                    qv = inv @ p
                    if x0 - 0.005 <= qv.x <= x1 + 0.005 and z0 - 0.005 <= qv.z <= z1 + 0.005 and y0 - 0.06 <= qv.y < y0 - 0.002:
                        folga[(l, k)] = min(folga.get((l, k), 9), (y0 - 0.002) - qv.y)
                    if x0 - 0.005 <= qv.x <= x1 + 0.005 and z0 - 0.005 <= qv.z <= z1 + 0.005 and y0 - 0.002 <= qv.y <= y1 + 0.03:
                        d = qv.y - (y0 - 0.002)
                        if d > pior[0]: pior = (d, q, l, k)
        ev.to_mesh_clear()
    res[nome] = pior; print(nome, "pé dentro do pedal: %.1f mm" % (pior[0] * 1000), "| menor folga pé-pedal (mm):", {f"{a[0]}/{a[1][6:]}": round(v * 1000, 1) for a, v in folga.items()})
for o in [G] + list(PECA.values()):
    for t, m in zip(o.animation_data.nla_tracks, salvo[o.name]): t.mute = m
    o.animation_data.action = None
