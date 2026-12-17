# 17/10/2026: troca as pipas lisas da Reelo Pipas (expositor da calçada, painel da parede, pipa-logo do fundo, pipas do teto e o
# ícone da placa) pela pipa REALISTA aprovada (cenarios/pipa_realista/export/*.glb), para o Eduardo aprovar no Blender.
# As antigas ficam escondidas na coleção PIPAS_ANTIGAS (não apaga). Rodar de novo refaz. Grava também a lista de lugares em
# tools/fachadas/unity/pipas_loja_realista.json (o Unity põe as mesmas pipas pelo componente PipaDecorativa).
import bpy, math, json, os, re
from mathutils import Vector, Matrix

EXP = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/export"
SAIDA_JSON = "D:/Pipa Verse/Pipa-Verse/tools/fachadas/unity/pipas_loja_realista.json"
ALT_MODELO, BASE, MEIO = 0.608, 0.006, 0.31   # altura entre as pontas da linha, ponta de baixo e meio do losango (modelo)
ARCO = 0.0475                                    # quanto as pontas da horizontal vão para trás (modelo)

def col(nome, pai=None):
    c = bpy.data.collections.get(nome) or bpy.data.collections.new(nome)
    p = pai or bpy.context.scene.collection
    if c.name not in [x.name for x in p.children]: p.children.link(c)
    return c

# ---- limpa o que uma rodada anterior criou
novas = bpy.data.collections.get("PIPAS_REALISTAS")
if novas:
    for o in list(novas.all_objects): bpy.data.objects.remove(o, do_unlink=True)
modelos = bpy.data.collections.get("PIPA_MODELOS")
if modelos:
    for o in list(modelos.all_objects): bpy.data.objects.remove(o, do_unlink=True)
for m in [m for m in bpy.data.materials if m.name.startswith("PR_")]: bpy.data.materials.remove(m)
novas = col("PIPAS_REALISTAS"); modelos = col("PIPA_MODELOS"); antigas = col("PIPAS_ANTIGAS")

# ---- modelos (LOD0 para a pipa grande e a placa, LOD1 para as pequenas): importados uma vez, escondidos
def importar(lod):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f"{EXP}/Pipa_LOD{lod}.glb")
    objs = [o for o in bpy.data.objects if o not in antes]
    for o in objs:
        for c in list(o.users_collection): c.objects.unlink(o)
        modelos.objects.link(o); o.name = f"MOD{lod}_{o.name}"
        o.hide_set(True); o.hide_render = True
    return {o.name.split("_", 1)[1].split(".")[0]: o for o in objs if o.type == 'MESH'}
MOD = {0: importar(0), 1: importar(1)}
modelos.hide_viewport = False

# ---- materiais tingidos: textura neutra × cor
def tingido(base, cor, nome):
    k = f"PR_{nome}_{''.join('%02x' % int(c * 255) for c in cor)}"
    if k in bpy.data.materials: return bpy.data.materials[k]
    m = base.copy(); m.name = k
    nt = m.node_tree; bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    ent = bsdf.inputs["Base Color"]
    if ent.is_linked:
        img_out = ent.links[0].from_socket
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs["Factor"].default_value = 1.0
        mix.inputs[7].default_value = (*cor, 1)
        nt.links.new(img_out, mix.inputs[6]); nt.links.new(mix.outputs[2], ent)
    else: ent.default_value = (*cor, 1)
    # seda e sacola translúcidas: um brilho leve na cor (igual ao jogo)
    if "Emission Color" in bsdf.inputs: bsdf.inputs["Emission Color"].default_value = (*cor, 1); bsdf.inputs["Emission Strength"].default_value = 0.2
    return m

def cor_mat(m):
    if m is None: return (1, 1, 1)
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.use_nodes else None
    c = b.inputs["Base Color"].default_value if b else m.diffuse_color
    return (c[0], c[1], c[2])

def bbox(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx

lugares = []
def pipa(nome, velhos, frente, altura, cima, baixo, lod=1, rabiola=None, cores_rab=None, na_parede=False, centro=None):
    """frente = para onde a frente (lado do cabresto) olha; altura = do losango; rabiola = comprimento (m) ou None."""
    mn, mx = bbox([o for o in velhos if o.type == 'MESH'])
    c = centro if centro is not None else (mn + mx) / 2
    s = altura / ALT_MODELO
    f = Vector(frente).normalized()
    if na_parede: c = c + f * (ARCO * s + 0.01)                  # as pontas arqueadas não entram na parede
    # modelo: frente −Y, cima +Z, origem na ponta de baixo; o meio do losango vai no centro da pipa antiga
    giro = math.atan2(-f.x, f.y) + math.pi                        # −Y do modelo → f
    rot = Matrix.Rotation(giro, 4, 'Z')
    origem = c - Vector((0, 0, MEIO * s))
    vazio = bpy.data.objects.new("PR_" + nome, None); novas.objects.link(vazio)
    vazio.matrix_world = Matrix.Translation(origem) @ rot @ Matrix.Scale(s, 4)
    for parte in ("Papel", "Armacao") + (("Rabiola",) if rabiola else ()):
        m = MOD[lod][parte]
        o = bpy.data.objects.new(f"PR_{nome}_{parte}", m.data); novas.objects.link(o); o.parent = vazio
        if parte == "Rabiola":
            # rabiola encolhida ao comprimento da antiga, presa na ponta de baixo
            f_rab = min(1.0, rabiola / (2.0 * s)); o.scale = (f_rab,) * 3; o.location = (0, 0, BASE * (1 - f_rab))
        for i, ms in enumerate(m.data.materials):
            o.material_slots[i].link = 'OBJECT'
            n = ms.name if ms else ""
            if n.startswith("Pipa_seda_cima"): o.material_slots[i].material = tingido(ms, cima, "seda")
            elif n.startswith("Pipa_seda_baixo"): o.material_slots[i].material = tingido(ms, baixo, "seda")
            elif n.startswith("Pipa_rabiola"): o.material_slots[i].material = tingido(ms, (cores_rab or [cima, (0.95, 0.95, 0.95)])[int(n[-1]) % len(cores_rab or [1, 2])], "sacola")
            else: o.material_slots[i].material = ms
    for v in velhos:
        for cc in list(v.users_collection): cc.objects.unlink(v)
        antigas.objects.link(v); v.hide_set(True); v.hide_render = True
    lugares.append(dict(nome=nome, pos=[c.x, c.y, c.z], frente=[f.x, f.y, f.z], altura=altura, cima=list(cima), baixo=list(baixo),
                        rabiola=rabiola or 0.0, cores_rabiola=[list(x) for x in (cores_rab or [])]))
    print(f"{nome}: altura {altura:.2f} m, centro {tuple(round(x, 2) for x in c)}, frente {tuple(round(x, 2) for x in f)}")

O = bpy.data.objects
def filhos(prefixo): return [o for o in O if re.match(prefixo, o.name)]
def duas_cores(objs):
    cs = [cor_mat(o.data.materials[0]) for o in objs if o.type == 'MESH' and o.data.materials]
    a = cs[0]; b = next((x for x in cs if x != a), a)
    return a, b

# 1) expositor na calçada: 3 pipas (frente para a rua, +Y)
for i in range(3):
    v = filhos(rf"^Expositor_Pipa_{i}_\d$")
    if not v: continue
    mn, mx = bbox(v); a, b = duas_cores(v)
    pipa(f"Expositor_{i}", v, (0, 1, 0), (mx.z - mn.z), a, b, lod=1, na_parede=False)
# 2) painel da parede: 3 fileiras × 5 (frente para dentro da loja, −X)
for r in range(3):
    for k in range(5):
        v = filhos(rf"^Loja_Pipa_Parede_{r}_{k}_\d$")
        if not v: continue
        mn, mx = bbox(v); a, b = duas_cores(v)
        pipa(f"Painel_{r}_{k}", v, (-1, 0, 0), (mx.z - mn.z), a, b, lod=1, na_parede=True)
# 3) pipa-logo do fundo (grande, com rabiola), frente para a porta (+Y)
v = filhos(r"^Loja_Pipa_Logo_\d$"); rab = filhos(r"^Loja_Pipa_Logo_Rabiola$")
if v:
    mn, mx = bbox(v); a, b = duas_cores(v); rmn, rmx = bbox(rab) if rab else (mn, mn)
    pipa("Logo_fundo", v + rab, (0, 1, 0), (mx.z - mn.z), a, b, lod=0, rabiola=(rmx.z - rmn.z) if rab else None,
         cores_rab=[a, (0.95, 0.95, 0.95), b], na_parede=True, centro=(mn + mx) / 2)
# 4) pipas penduradas no teto (com rabiola; o fio fica), frente para a porta (+Y)
for k in range(5):
    v = filhos(rf"^Loja_Pipa_Teto_{k}_\d$"); rab = filhos(rf"^Loja_Pipa_Teto_{k}_Rabiola$")
    if not v: continue
    mn, mx = bbox(v); a, b = duas_cores(v); rmn, rmx = bbox(rab) if rab else (mn, mn)
    pipa(f"Teto_{k}", v + rab, (0, 1, 0), (mx.z - mn.z), a, b, lod=1, rabiola=(rmx.z - rmn.z) if rab else None,
         cores_rab=[a, (0.95, 0.95, 0.95), b], centro=(mn + mx) / 2)
# 5) ícone da placa (pipa grande inclinada na placa): vira uma pipa realista presa na placa, frente para a rua
v = [o for o in O if o.parent and o.parent.name == "Icon_Left" and o.name.startswith("Pipa_")]
if v:
    mn, mx = bbox(v)
    pipa("Placa_icone", v, (0, 1, 0), (mx.z - mn.z) * 0.92, cor_mat(O["Pipa_Vela_SupDir"].data.materials[0]),
         cor_mat(O["Pipa_Vela_InfDir"].data.materials[0]), lod=0, na_parede=True)

os.makedirs(os.path.dirname(SAIDA_JSON), exist_ok=True)
json.dump(lugares, open(SAIDA_JSON, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("pipas realistas:", len(lugares))
