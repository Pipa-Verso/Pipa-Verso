# Traz um carro sem marca (carros_novos.blend) para o arquivo do motorista e calcula carros_medidas.json dele com as MESMAS
# relações medidas no aprovado de referência (medidas_antigas.json): quadril no assento/encosto, pés no acelerador/assoalho.
# Referencial do motorista: carro com a raiz na origem do avatar, girado 180° (frente do carro = -Y = frente do avatar).
import bpy, json, math, os
import numpy as np, bmesh
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette")
REF = globals().get("REF", "Chevette")              # aprovado cujas relações valem para este carro (quadril)
PES_REF = globals().get("PES_REF", REF)             # aprovado cujas relações valem para os pés (pedal pendurado = Chevette)
TIRAR = globals().get("TIRAR", [])                  # chaves do aprovado que não valem aqui
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot"
CN = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_novos.blend"
COLS = {"Chevette": "Fairheaven80_chevette", "Onibus": "Onibus_town", "Fusca": "Ukrainer79_fusca", "Kia": "Urban10_kia",
        "Sedan86": "Kiri86_voyage", "Compacto67": "Lasley67_fusca2", "Furgao92": "Shvan92_kombi", "Viatura": "Urban10_viatura",
        "CaminhaoGas": "Lightbody90_gas", "Sedan94": "Kiri94", "Hatch95": "Milano95", "Perua68": "Sialia68", "Picape89": "Conquer89", "CaminhaoBau": "LCT3000"}
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
# ---- 1) tira os carros antigos (com marca) deste arquivo de trabalho (é uma cópia; os aprovados ficam nos outros .blend)
for nome in ("Fusca", "Chevette", "Kia", "Onibus"):
    col = bpy.data.collections.get("Mot_" + nome)
    if col and not col.get("sem_marca"):
        for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
        for c in list(col.children_recursive): bpy.data.collections.remove(c)
        bpy.data.collections.remove(col)
# ---- 2) traz o carro novo
col = bpy.data.collections.get("Mot_" + CARRO)
if col is None:
    with bpy.data.libraries.load(CN, link=False) as (src, dst):
        dst.collections = [COLS[CARRO]]
    col = dst.collections[0]; col.name = "Mot_" + CARRO; col["sem_marca"] = True
    bpy.context.scene.collection.children.link(col)
raiz = bpy.data.objects["Veiculo_" + CARRO]
raiz.location = O; raiz.rotation_euler = (0, 0, math.pi)
for c in bpy.data.collections:
    if c.name.startswith("Mot_"): c.hide_viewport = (c != col)
bpy.context.view_layer.update()
# ---- 3) medidas
ANT = json.load(open(os.path.join(D, "medidas_antigas.json")))[REF]
CMED_TODOS = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))
CMED_ANT = CMED_TODOS[REF]; CMED_PES = CMED_TODOS[PES_REF]
ANT_PES = json.load(open(os.path.join(D, "medidas_antigas.json")))[PES_REF]
escond = [o for o in [G] + list(G.children_recursive) if not o.hide_get()]
for o in escond: o.hide_set(True)
for o in col.all_objects:
    if o.type == "MESH" and ("glass" in o.name.lower()): o.hide_set(True)      # vidro não é assento nem assoalho
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
def raio(p, d):
    ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, O + p, d)
    return (loc - O, ob.name) if ok else (None, None)
def W2L(p): return p - O
vol = bpy.data.objects[CARRO + "_Volante"]; Mv = vol.matrix_world
bm = bmesh.new(); bm.from_mesh(vol.data); bm.verts.ensure_lookup_table(); vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    p = [v]; vis.add(v.index); ps = []
    while p:
        a = p.pop(); ps.append(tuple(Mv @ a.co))
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vis: vis.add(b.index); p.append(b)
    if len(ps) >= 30: ilhas.append(np.array(ps))
bm.free()
melhor = None
for Pi in ilhas:
    ci = Pi.mean(axis=0); _, S, Vt = np.linalg.svd(Pi - ci); n = Vt[2]
    rp = np.linalg.norm((Pi - ci) - np.outer((Pi - ci) @ n, n), axis=1)
    if S[2] / max(S[0], 1e-6) < 0.25 and np.percentile(rp, 5) > 0.6 * rp.max() and 0.25 < 2 * rp.max() < 0.6 and (melhor is None or rp.max() > melhor[0]):
        melhor = (rp.max(), Pi)
Pa = melhor[1] if melhor else max(ilhas, key=len)
cv = W2L(Vector(Pa.mean(axis=0)))
q = cv + Vector(ANT["quadril_menos_aro"])
q.x = cv.x
# quadril no assento (mesma altura acima da almofada) e à mesma distância do encosto
ass, oa = raio(Vector((q.x, q.y, cv.z)), Vector((0, 0, -1)))
if ass is not None: q.z = ass.z + ANT["quadril_acima_assento"]
enc, oe = raio(q + Vector((0, 0, 0.15)), Vector((0, 1, 0)))
if enc is not None and 0.1 < enc.y - q.y < 0.6:
    q.y = enc.y - ANT["quadril_ate_encosto"]
    ass, oa = raio(Vector((q.x, q.y, cv.z)), Vector((0, 0, -1)))
    if ass is not None: q.z = ass.z + ANT["quadril_acima_assento"]
# pés pela sapata do acelerador e da embreagem (peças separadas), assoalho por raio
def sapata(nome):
    o = bpy.data.objects.get(f"{CARRO}_{nome}")
    if not o: return None
    vs = [W2L(o.matrix_world @ v.co) for v in o.data.vertices]
    return sum(vs, Vector()) / len(vs)
sa = sapata("Pedal_Acel"); se = sapata("Pedal_Embr")
# offsets do aprovado: bola e calcanhar do pé direito relativos ao centro da sapata do acelerador antigo
ACEL_ANT = {"Chevette": Vector((0.255, -0.876, 0.355)), "Onibus": None}[PES_REF]
pd_ant = CMED_PES["pe_dir"]; pe_ant = CMED_PES["pe_esq"]
def piso(x, y, z0):
    h, o = raio(Vector((x, y, z0 + 0.35)), Vector((0, 0, -1)))
    return h.z if h is not None else z0
med = {"volante": vol.name, "quadril": [round(x, 3) for x in q], "encosto_graus": CMED_ANT["encosto_graus"], "mao_graus": CMED_ANT.get("mao_graus", 15)}
for k in ("joelho_esq_fora", "joelho_dir_fora", "pegada", "dedos_como", "aro", "sapata_abaixo"):
    if k in CMED_ANT and k not in ["aro"] + TIRAR: med[k] = CMED_ANT[k]
if sa is not None and ACEL_ANT is not None:
    bola = sa + (Vector(pd_ant["bola"]) - ACEL_ANT)
    cal = sa + (Vector(pd_ant["calcanhar"]) - ACEL_ANT)
    cal.z = piso(cal.x, cal.y, cal.z) + (pd_ant["calcanhar"][2] - ANT_PES["pisos"]["pe_dir"][0])
    med["pe_dir"] = {"calcanhar": [round(x, 3) for x in cal], "bola": [round(x, 3) for x in bola]}
    dx = (se.x if se is not None else sa.x + 0.18) - 0.456      # 0,456 = embreagem do Chevette aprovado
    ce = Vector(pe_ant["calcanhar"]) - ACEL_ANT + Vector((0, 0, 0)); be = Vector(pe_ant["bola"]) - ACEL_ANT
    cale = Vector((pe_ant["calcanhar"][0] + dx, sa.y + ce.y, 0)); bolae = Vector((pe_ant["bola"][0] + dx, sa.y + be.y, 0))
    cale.z = piso(cale.x, cale.y, sa.z - 0.1) + (pe_ant["calcanhar"][2] - ANT_PES["pisos"]["pe_esq"][0])
    bolae.z = piso(bolae.x, bolae.y, sa.z - 0.1) + (pe_ant["bola"][2] - ANT_PES["pisos"]["pe_esq"][0])
    med["pe_esq"] = {"calcanhar": [round(x, 3) for x in cale], "bola": [round(x, 3) for x in bolae]}
for o in escond: o.hide_set(False)
for o in col.all_objects:
    if o.type == "MESH" and "glass" in o.name.lower(): o.hide_set(False)
arq = os.path.join(D, "carros_medidas.json")
todos = json.load(open(arq, encoding="utf-8")) if os.path.exists(arq) else {}
todos[CARRO] = med
json.dump(todos, open(arq, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(CARRO, "aro", tuple(round(x, 3) for x in cv), "assento", oa, "encosto", oe)
print(json.dumps(med, ensure_ascii=False))
bpy.app.driver_namespace["carro_motorista"] = CARRO
bpy.ops.wm.save_mainfile()
