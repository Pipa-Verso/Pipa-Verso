# Prepara os carros do Daniel Zhabotinsky para o jogo (16/10/2026):
#  - frente para +Y (padrão de tools/carros), chão em z=0, centro em x=y=0 dentro da raiz Veiculo_<Nome>
#  - rodas: <Nome>_Pivo_DE/DD (esterço) > <Nome>_Roda_DE/DD; <Nome>_Roda_TE/TD; origem no centro da roda; raio em rodas.json
#  - placas (material Numberplates): viram retângulo branco liso, mesmo tamanho (letras/números somem)
#  - emblemas (material Carbadges): apagados; emblema cromado da pipa na frente e atrás, no centro
import bpy, bmesh, json, os, math
from mathutils import Vector, Matrix

D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos"
MAPA = {   # coleção importada -> nome no jogo
    "Ukrainer79_fusca": "Fusca", "Fairheaven80_chevette": "Chevette", "Urban10_kia": "Kia",
    "Kiri86_voyage": "Sedan86", "Lasley67_fusca2": "Compacto67", "Shvan92_kombi": "Furgao92",
    "Urban10_viatura": "Viatura", "Lightbody90_gas": "CaminhaoGas", "Kiri94": "Sedan94", "Milano95": "Hatch95",
    "Sialia68": "Perua68", "Conquer89": "Picape89", "LCT3000": "CaminhaoBau",
}
EMB = bpy.data.objects["Emblema_Pipa"]
ALT_EMB = 0.085          # altura do emblema no carro (m), com a rabiola

branca = bpy.data.materials.get("Placa_Branca") or bpy.data.materials.new("Placa_Branca")
branca.use_nodes = True
pb = branca.node_tree.nodes["Principled BSDF"]
pb.inputs["Base Color"].default_value = (0.92, 0.92, 0.9, 1); pb.inputs["Roughness"].default_value = 0.55
pb.inputs["Metallic"].default_value = 0.0

def mats(o): return [m.name for m in o.data.materials if m] if o.type == "MESH" else []
def bbox(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == "MESH" for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))
def centro_malha(o):
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return (mn + mx) / 2, mx - mn

def ilhas_mundo(o):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); bm.verts.ensure_lookup_table()
    vistos, res = set(), []
    for v in bm.verts:
        if v.index in vistos: continue
        il, pil = [], [v]; vistos.add(v.index)
        while pil:
            a = pil.pop(); il.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vistos: vistos.add(b.index); pil.append(b)
        cs = [a.co.copy() for a in il]
        fs = {f for a in il for f in a.link_faces}
        n = sum((f.normal * f.calc_area() for f in fs), Vector())
        area = sum(f.calc_area() for f in fs)
        res.append((sum(cs, Vector()) / len(cs), n.normalized() if n.length else n, area, cs))
    bm.free()
    return res

rodas_json = json.load(open(os.path.join(D, "rodas_novos.json"))) if os.path.exists(os.path.join(D, "rodas_novos.json")) else {}
relatorio = []
xfila = 0.0
for colnome, nome in MAPA.items():
    col = bpy.data.collections.get(colnome)
    if col is None: relatorio.append(f"{colnome}: sem coleção"); continue
    if bpy.data.objects.get("Veiculo_" + nome): relatorio.append(f"{nome}: já preparado"); continue
    objs = [o for o in col.all_objects]
    malhas = [o for o in objs if o.type == "MESH"]
    # tira hierarquia do glTF (achata mantendo a posição) e apaga vazios
    for o in malhas:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for o in objs:
        if o.type != "MESH": bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    mn, mx = bbox(malhas); c = (mn + mx) / 2
    # frente = lado dos faróis
    far = [o for o in malhas if "headlight" in o.name.lower() and "glass" not in o.name.lower()] or [o for o in malhas if "headlight" in o.name.lower()]
    fc = sum((centro_malha(o)[0] for o in far), Vector()) / len(far)
    eixo_long = 0 if (mx.x - mn.x) > (mx.y - mn.y) else 1
    sinal = 1 if fc[eixo_long] > c[eixo_long] else -1
    # rotação que leva a frente para +Y
    if eixo_long == 0: ang = math.pi / 2 if sinal > 0 else -math.pi / 2      # +90° leva +X para +Y
    else: ang = 0 if sinal > 0 else math.pi
    R = Matrix.Translation(Vector((0, 0, 0))) @ Matrix.Rotation(ang, 4, "Z") @ Matrix.Translation(Vector((-c.x, -c.y, -mn.z)))
    for o in malhas: o.matrix_world = R @ o.matrix_world
    bpy.context.view_layer.update()
    # aplica transformações (escala/rotação do glTF) para as medidas ficarem em metros no objeto
    for o in malhas: o.select_set(False)
    for o in malhas: o.select_set(True)
    bpy.context.view_layer.objects.active = malhas[0]
    bpy.ops.object.make_single_user(object=True, obdata=True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in malhas: o.select_set(False)
    raiz = bpy.data.objects.new("Veiculo_" + nome, None); col.objects.link(raiz)
    raiz.empty_display_type = "ARROWS"
    # ---- placas: branco liso
    nplacas = 0
    for o in malhas:
        if any("Numberplates" in m for m in mats(o)):
            o.data.materials.clear(); o.data.materials.append(branca); o.name = f"{nome}_Placa"; nplacas += 1
    # ---- emblemas: guarda onde estavam (frente/trás no centro) e apaga
    alvos = {}
    for o in [o for o in malhas if any("Carbadges" in m for m in mats(o))]:
        for cen, n, area, cs in ilhas_mundo(o):
            if abs(cen.x) < 0.12 and abs(n.y) > 0.6:
                lado = "frente" if cen.y > 0 else "tras"
                if lado not in alvos or area > alvos[lado][2]: alvos[lado] = (cen, n, area)
        malhas.remove(o); bpy.data.objects.remove(o, do_unlink=True)
    mn, mx = bbox(malhas)
    # sem emblema central original: põe no centro da frente/traseira, na altura dos faróis, encostado na carroceria
    corpo = [o for o in malhas if "bodymat" in "".join(mats(o)).lower() or "body" in o.name.lower()]
    def ponto_superficie(lado):
        y0 = mx.y + 0.5 if lado == "frente" else mn.y - 0.5
        dirr = Vector((0, -1 if lado == "frente" else 1, 0))
        hz = [centro_malha(o)[0].z for o in malhas if ("headlight" in o.name.lower() if lado == "frente" else ("brake" in o.name.lower() or "taillight" in o.name.lower()))]
        z = sum(hz) / len(hz) if hz else (mn.z + mx.z) * 0.45
        melhor = None
        dg = bpy.context.evaluated_depsgraph_get()
        res, loc, nor, idx, ob, _ = bpy.context.scene.ray_cast(dg, Vector((0, y0, z)), dirr)
        if res: melhor = (loc, nor)
        return melhor
    for lado in ("frente", "tras"):
        if lado in alvos:
            cen, n, _ = alvos[lado]; pos = cen; nor = Vector((0, 1 if lado == "frente" else -1, 0))
        else:
            r = ponto_superficie(lado)
            if not r: relatorio.append(f"{nome}: sem ponto p/ emblema {lado}"); continue
            pos, nor = r; nor = Vector((0, 1 if lado == "frente" else -1, 0))
        e = EMB.copy(); e.data = EMB.data; col.objects.link(e); e.name = f"{nome}_Emblema_{lado}"
        s = ALT_EMB / 0.1248
        # emblema olha para -Y no próprio espaço: frente do carro (+Y) gira 180°
        e.matrix_world = Matrix.Translation(pos + nor * 0.004) @ Matrix.Rotation(math.pi if lado == "frente" else 0, 4, "Z") @ Matrix.Scale(s, 4) @ Matrix.Translation(Vector((0, 0, -0.1248 * 0.45)))
        malhas.append(e)
    # ---- rodas
    rodas = [o for o in malhas if "wheel" in o.name.lower() and "steer" not in o.name.lower()]
    for o in malhas:
        if "steer" in o.name.lower(): o.name = nome + "_Volante"
    info = {}
    for o in rodas:
        cen, tam = centro_malha(o)
        k = ("D" if cen.y > 0 else "T") + ("E" if cen.x < 0 else "D")
        # origem no centro da roda
        o.data.transform(Matrix.Translation(-cen)); o.matrix_world = Matrix.Translation(cen)
        o.name = f"{nome}_Roda_{k}"
        raio = max(tam.y, tam.z) / 2
        info["Roda_" + k] = {"raio": round(raio, 4), "centro": [round(v, 4) for v in cen]}
        if k[0] == "D":
            pv = bpy.data.objects.new(f"{nome}_Pivo_{k}", None); col.objects.link(pv)
            pv.location = cen; pv.empty_display_size = 0.3
            o.parent = pv; o.matrix_parent_inverse = Matrix.Identity(4); o.location = (0, 0, 0)   # roda no centro do pivô
            pv.parent = raiz
        else:
            o.parent = raiz
    for o in malhas:
        if o.parent is None: o.parent = raiz
    fy = sum((centro_malha(o)[0].y for o in far), 0.0) / len(far)
    assert fy > 0, f"{nome}: faróis em y={fy:.2f} (frente devia ser +Y)"
    rodas_json[nome] = info
    raiz.location.x = xfila; xfila += (mx.x - mn.x) + 2.0
    relatorio.append(f"{nome}: frente {'X' if eixo_long == 0 else 'Y'}{'+' if sinal > 0 else '-'}, {len(rodas)} rodas {sorted(info)}, placas {nplacas}, emblema {sorted(alvos)} (orig) , tam {[round(v, 2) for v in (mx - mn)]}")
json.dump(rodas_json, open(os.path.join(D, "rodas_novos.json"), "w"), indent=1)
EMB.hide_set(True)
for o in ("EP_fundo", "EP_cam"):
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(True)
print("\n".join(relatorio))
bpy.ops.wm.save_mainfile()
