# Texturas realistas nas três lojas (roda no Blender depois dos geradores; idempotente se os geradores rodarem antes).
# 1) textos/curvas viram malha (para_malha); 2) UV em caixa na escala do MUNDO (textura contínua de uma peça para a outra);
# 3) cada objeto recebe a variante "<material>_<tipo>" do seu material: a imagem neutra (cinza) × a cor da marca na Base
#    Color, rugosidade e normal da mesma família. Mesma conta do URP (_BaseColor × _BaseMap), então o Unity sai igual.
import bpy, bmesh, os, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector

TEX = r"D:\Pipa Verse\Pipa-Verse\tools\fachadas\texturas"
ESCALA = {"pintura": 1.0, "reboco": 1.5, "metal_pintado": 1.5, "madeira": 1.2, "concreto": 1.0, "piso_loja": 1.0, "lona": 0.3, "tecido": 0.15, "aluminio": 0.6}
NORMAL = {"pintura": 0.15, "reboco": 0.9, "metal_pintado": 0.6, "madeira": 1.0, "concreto": 0.7, "piso_loja": 0.6, "lona": 0.8, "tecido": 0.6, "aluminio": 0.4}
RAIZES = ["SIGN_ReeloPipas", "FACADE_ReeloPipas", "SIGN_ReeloWear", "FACADE_ReeloWear", "SIGN_BarbeariaDaQuebrada", "FACADE_BarbeariaDaQuebrada"]
ROUPA = ("Camiseta", "Moletom", "Dobrada", "Bone_", "Roupa")

def ancestrais(o):
    n = []
    while o.parent: o = o.parent; n.append(o.name)
    return n

def tipo_de(o, m):
    """Regra do Eduardo (07/10): só PAREDE é áspera (reboco); caixilho = alumínio; vidro/espelho/luz/neon sem textura;
    todo o resto (placas, letras, ícones, marquises, toldo, roupas, móveis, produtos, pisos) = ACM brilhoso."""
    mn = m.name; on = o.name; anc = ancestrais(o)
    if any(k in mn for k in ("Vidro", "Luz", "Espelho", "Neon")): return None
    parede = (any(x.startswith(("Pintura_Parede", "Pintura_Laje")) for x in anc)
              or on.startswith(("Pilar_", "Rodape_", "Escorrido_", "Laje_", "Parede_", "Faixa_", "Salao_Parede_", "Loja_Parede_"))
              or on.endswith(("_Fundo", "_Teto")) and any(x.startswith("Vitrine_Vidro") for x in anc))
    if parede: return "reboco"
    if "Aluminio" in mn: return "aluminio"
    return "acm"

def imagem(nome, nao_cor):
    caminho = os.path.join(TEX, nome)
    im = bpy.data.images.get(nome) or bpy.data.images.load(caminho, check_existing=True)
    im.reload()
    im.colorspace_settings.name = "Non-Color" if nao_cor else "sRGB"
    return im

def variante_acm(m):
    """ACM (chapa de alumínio composto pintada): cor lisa, verniz brilhante, sem ruído nenhum."""
    nome = f"{m.name}_acm"; v = bpy.data.materials.get(nome)
    if v is None: v = m.copy(); v.name = nome
    nt = v.node_tree
    for n in [n for n in nt.nodes if n.name.startswith("TX_")]: nt.nodes.remove(n)
    b = nt.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value
    b.inputs["Roughness"].default_value = 0.16; b.inputs["Metallic"].default_value = 0.25
    try: b.inputs["Coat Weight"].default_value = 0.6; b.inputs["Coat Roughness"].default_value = 0.05
    except Exception: pass
    v["tipo_textura"] = "acm"; v["material_base"] = m.name
    return v

def variante(m, tipo):
    nome = f"{m.name}_{tipo}"
    v = bpy.data.materials.get(nome)
    if v is None:
        v = m.copy(); v.name = nome
    nt = v.node_tree; b = nt.nodes.get("Principled BSDF")
    cor = tuple(m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value)
    for n in [n for n in nt.nodes if n.name.startswith("TX_")]: nt.nodes.remove(n)
    tc = nt.nodes.new("ShaderNodeTexCoord"); tc.name = "TX_coord"; tc.location = (-1100, 0)
    def img(n, arq, nc, y):
        t = nt.nodes.new("ShaderNodeTexImage"); t.name = "TX_" + n; t.image = imagem(arq, nc); t.location = (-800, y)
        nt.links.new(tc.outputs["UV"], t.inputs["Vector"]); return t
    tcor = img("cor", f"{tipo}_cor.png", False, 300)
    mix = nt.nodes.new("ShaderNodeMix"); mix.name = "TX_mult"; mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.location = (-450, 300)
    mix.inputs["Factor"].default_value = 1.0; mix.inputs[7].default_value = cor
    nt.links.new(tcor.outputs["Color"], mix.inputs[6]); nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    trug = img("rug", f"{tipo}_rug.png", True, 0); nt.links.new(trug.outputs["Color"], b.inputs["Roughness"])
    tn = img("normal", f"{tipo}_normal.png", True, -300)
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.name = "TX_normalmap"; nm.location = (-450, -300); nm.inputs["Strength"].default_value = NORMAL[tipo]
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    v["tipo_textura"] = tipo; v["cor_marca"] = list(cor); v["material_base"] = m.name
    return v

def uv_caixa(o, escala):
    """UV por projeção em caixa nas coordenadas do mundo (1 repetição a cada 'escala' metros)."""
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    mw = o.matrix_world; rot = mw.to_3x3()
    for f in bm.faces:
        n = (rot @ f.normal); ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co
            u, v = ((p.y, p.z) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y))
            l[uv].uv = (u / escala, v / escala)
    bm.to_mesh(me); bm.free()

cont = {}
for r in RAIZES:
    raiz = bpy.data.objects.get(r)
    if raiz is None: print("falta", r); continue
    cols = {c for o in [raiz] + list(raiz.children_recursive) for c in o.users_collection}
    for c in cols: L.para_malha(c)
    raiz = bpy.data.objects.get(r)
    for o in [raiz] + list(raiz.children_recursive):
        if o.type != 'MESH' or o.name.startswith("Collider") or not o.material_slots: continue
        if o.data.users > 1: o.data = o.data.copy()
        tipos = []
        for s in o.material_slots:
            if s.material is None: continue
            base = bpy.data.materials.get(s.material.get("material_base", s.material.name)) or s.material
            t = tipo_de(o, base); tipos.append(t)
            s.material = (variante_acm(base) if t == "acm" else variante(base, t)) if t else base
            cont[t] = cont.get(t, 0) + 1
        t0 = next((t for t in tipos if t and t != "acm"), None)
        if t0: uv_caixa(o, ESCALA[t0])
bpy.context.view_layer.update()
print("texturizado:", cont)
