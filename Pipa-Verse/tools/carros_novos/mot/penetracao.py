# Lei "nada entra em nada": malha do avatar (Default, deformada) x malha do carro (sem vidro) em quadros de cada clipe.
# Vértice dentro = o ponto mais perto do carro tem a normal apontando para longe do vértice (atrás da face) a menos de 6 cm.
# Relata por parte do corpo (grupo de vértices dominante) a maior profundidade e quantos vértices entraram mais de 1 cm.
import bpy, bmesh, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
PASSO = globals().get("PASSO", 3)
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]
col = bpy.data.collections["Mot_" + CARRO]
PEC = {k: bpy.data.objects.get(f"{CARRO}_{k}") for k in ("Pedal_Acel", "Pedal_Freio", "Pedal_Embr", "Alavanca")}
fixos = [o for o in col.all_objects if o.type == "MESH" and "glass" not in o.name.lower() and o not in PEC.values() and "_Roda_" not in o.name and "Volante" not in o.name]
VOL = [o for o in col.all_objects if o.type == "MESH" and "Volante" in o.name]   # malha aberta: distância sem sinal
DONO = {}
def bvh_de(objs):
    bm = bmesh.new(); faixas = []
    for o in objs:
        t = bmesh.new(); t.from_mesh(o.data); t.transform(o.matrix_world)
        me = bpy.data.meshes.new("_tmp"); t.to_mesh(me); t.free()
        n0 = len(bm.faces); bm.from_mesh(me); bpy.data.meshes.remove(me); faixas.append((n0, len(bm.faces), o.name))
    bm.normal_update(); bv = BVHTree.FromBMesh(bm); DONO[id(bv)] = faixas
    return bv, bm
def dono(bv, idx):
    for a, b, n in DONO.get(id(bv), []):
        if a <= idx < b: return n
    return "?"
grupo_de = None
def parte(i):
    global grupo_de
    if grupo_de is None:
        nomes = {g.index: g.name for g in CORPO.vertex_groups}; grupo_de = {}
        for v in CORPO.data.vertices:
            if v.groups:
                g = max(v.groups, key=lambda x: x.weight); n = nomes[g.group]
                lado = "E " if n.startswith("Left") else "D " if n.startswith("Right") else ""
                grupo_de[v.index] = lado + ("mão" if "Hand" in n else "pé" if ("Foot" in n or "Toe" in n) else "perna" if ("Leg" in n) else
                                     "braço" if ("Arm" in n or "Shoulder" in n) else "quadril" if "Hips" in n else "tronco/cabeça")
    return grupo_de.get(i, "?")
sc = bpy.context.scene
_NLA = [t for o in [G] + [p for p in PEC.values() if p] if o.animation_data for t in o.animation_data.nla_tracks]
for t in _NLA: t.mute = True
bv_fixo, bm_fixo = bvh_de(fixos)
bv_vol, bm_vol = bvh_de(VOL)
for nome in [a.name for a in bpy.data.actions if a.name.endswith("_" + c) and not a.name.startswith(("Pedal_", "Alavanca_"))]:
    acao = bpy.data.actions[nome]; G.animation_data.action = acao
    for k, o in PEC.items():
        if o:
            pa = bpy.data.actions.get(f"{k}_{nome}")
            if pa: o.animation_data_create(); o.animation_data.action = pa
    q0, q1 = int(acao.frame_range[0]), int(acao.frame_range[1])
    pior = {}; folga_vol = {}
    for q in list(range(q0, q1 + 1, PASSO)) + [q1]:
        sc.frame_set(q); dg = bpy.context.evaluated_depsgraph_get()
        ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); M = CORPO.matrix_world
        bv_pec, bm_pec = bvh_de([p for p in PEC.values() if p])
        for v in me.vertices:
            co = M @ v.co
            for bv, alvo in ((bv_fixo, "carro"), (bv_pec, "peça")):
                loc, nor, idx, dist = bv.find_nearest(co, 0.06)
                if loc is None: continue
                prof = -(co - loc).dot(nor)
                if prof > 0.004:
                    k = (parte(v.index), alvo); p = pior.setdefault(k, [0.0, 0, None, None, None])
                    if prof > p[0]: p[0] = prof; p[2] = q; p[3] = dono(bv, idx); p[4] = co - G.matrix_world.translation
                    if prof > 0.01: p[1] += 1
            loc, nor, idx, dist = bv_vol.find_nearest(co, 0.05)
            if loc is not None:
                pt = parte(v.index); f = folga_vol.get(pt)
                if f is None or dist < f[0]: folga_vol[pt] = (dist, q)
        bm_pec.free(); ev.to_mesh_clear()
    linha = "; ".join(f"{k[0]}×{v[3][:28]} {v[0]*100:.1f} cm (q{v[2]}, {v[1]} vért >1 cm, em {tuple(round(x, 3) for x in v[4])})" for k, v in sorted(pior.items(), key=lambda x: -x[1][0])) or "nada entra"
    print(f"{nome}: {linha}")
    print("   folga ao volante (sem sinal):", "; ".join(f"{k} {v[0]*1000:.0f} mm (q{v[1]})" for k, v in sorted(folga_vol.items(), key=lambda x: x[1][0])))
bm_fixo.free()
for t in _NLA: t.mute = False
G.animation_data.action = None
for o in PEC.values():
    if o and o.animation_data: o.animation_data.action = None
