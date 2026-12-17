# Texturas realistas do Parque Solto no padrão do mapa (PipaVerse-Unity63/Assets/PipaVerse/Texturas: cor + normal + rugosidade).
# Material: UV em caixa (metros reais / `metros` por repetição, igual ao _Metros do shader Triplanar do Unity)
# -> imagem _cor x tinta (Mix MULTIPLY, formato que tools/exportar_unity_blender.py lê) ; _rugosidade ; _normal.
# Roda dentro do Blender aberto (fila tools/parque/fila). Pode rodar de novo a qualquer momento (idempotente).
import bpy, os, numpy as np
from mathutils import Vector

TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Texturas"
TEX_PARQUE = r"D:\Pipa Verse\Pipa-Verse\tools\parque\texturas"

# nome do material -> (textura, tinta sRGB, metros por repetição, rugosidade base, metálico, força da normal)
SPEC = {
    "Grama_parque": ("grama", "#e8f0c0", 3.0, 0.95, 0, 0.8, 1.35),
    "Grama_campo": ("grama", "#f4ffc0", 3.0, 0.95, 0, 0.8, 1.6),
    "Piso_pedra_creme": ("ladrilho_bege", "#fff2dc", 3.0, 0.85, 0, 1.0, 1.15),
    "Piso_pedra_laranja": ("ladrilho_claro", "#f0a066", 3.0, 0.85, 0, 1.0),
    "Piso_pedra_cinza": ("ladrilho_claro", "#c9c3b8", 3.0, 0.85, 0, 1.0),
    "Piso_borda_terracota": ("tijolo", "#e0a58a", 1.6, 0.9, 0, 1.0),
    "Asfalto": ("asfalto_limpo", "#ffffff", 6.0, 0.92, 0, 1.0),
    "Faixa_branca": ("concreto", "#f4f4f0", 1.0, 0.7, 0, 0.5),
    "Calcada": ("ladrilho_claro", "#e8dccb", 2.4, 0.9, 0, 1.0),
    "Meio_fio": ("concreto", "#d8d3ca", 1.5, 0.9, 0, 1.0),
    "Madeira_deck": ("madeira", "#ffd09a", 2.0, 0.75, 0, 1.0, 1.4),
    "Madeira_clara": ("madeira", "#f3d3a6", 1.5, 0.7, 0, 1.0),
    "Metal_preto": ("metal_pintado", "#3a3b3e", 1.0, 0.45, 0.6, 0.6),
    "Pedra_bege": ("pedra", "#f6e5c2", 1.6, 0.85, 0, 1.0),
    "Concreto_claro": ("concreto", "#efe9dc", 2.0, 0.9, 0, 1.0),
    "Lona_branca": ("reboco_pintado", "#ffffff", 1.5, 0.8, 0, 0.4),
    "Tronco": ("madeira", "#8d6a4c", 0.8, 0.9, 0, 1.2),
    "Rocha": ("concreto", "#bfb4a3", 1.2, 0.95, 0, 1.4),
    "Terra_canteiro": ("terra", "#ffffff", 2.0, 0.95, 0, 1.0),
    "Fundo_lago": ("terra", "#c8b48c", 2.0, 0.9, 0, 1.0, 1.3),
    "Pavilhao_parede": ("reboco", "#f1e3c8", 3.0, 0.9, 0, 1.3),
    "Pavilhao_laje": ("laje", "#cfc8ba", 2.0, 0.9, 0, 1.0),
    "Porta_amarela": ("metal_pintado", "#f0bd45", 1.0, 0.5, 0.3, 0.5),
    "Porta_cinza": ("metal_pintado", "#7c8086", 1.0, 0.5, 0.3, 0.5),
    "Pilar_cerca": ("reboco", "#f2ddb3", 1.6, 0.9, 0, 1.0),
    "Vidro": ("vidro", "#8fa6b8", 1.2, 0.08, 0.35, 0.3),
    "tri_metal_pintado_2a2d31_1_1_n": ("metal_pintado", "#2a2d31", 1.0, 0.5, 0.6, 0.6),
}
ESPECIAIS = {"Agua_lago", "Vidro", "Lampada"}
SEM_UV_LIB = ("LIB_Arvore", "LIB_Arbusto", "LIB_Poste_rua")
COLECOES = ["Chao", "Campo", "Caminhos", "Alameda", "Palco", "Bosque", "Lago", "Pavilhao", "Perimetro", "Cidade_borda", "Biblioteca_assets"]

def srgb(h):
    h = h.lstrip("#"); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]

_MEDIA = {}
def imagem(base, suf, nao_cor=False):
    for pasta in (TEX_PARQUE, TEX):
        for ext in (".jpg", ".png"):
            cam = os.path.join(pasta, f"{base}_{suf}{ext}")
            if os.path.exists(cam):
                img = bpy.data.images.load(cam, check_existing=True)
                if nao_cor: img.colorspace_settings.name = "Non-Color"
                return img
    return None

def media(img):
    if img.name not in _MEDIA:
        c = img.copy(); c.scale(32, 32)
        px = np.empty(32 * 32 * 4, np.float32); c.pixels.foreach_get(px)
        _MEDIA[img.name] = px.reshape(-1, 4)[:, :3].mean(0); bpy.data.images.remove(c)
    return _MEDIA[img.name]

def montar(m, base, tinta, metros, rug, met, fn, brilho=1.0):
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (600, 0)
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); bs.location = (300, 0)
    nt.links.new(bs.outputs[0], out.inputs[0])
    uv = nt.nodes.new("ShaderNodeUVMap"); uv.uv_map = "UVCaixa"; uv.location = (-700, 0)
    cor = imagem(base, "cor"); t = [x * brilho for x in srgb(tinta)]
    if cor:
        ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = cor; ti.location = (-450, 200)
        nt.links.new(uv.outputs[0], ti.inputs[0])
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.location = (-100, 200)
        mx.inputs[0].default_value = 1.0; mx.inputs[7].default_value = (*t, 1)
        nt.links.new(ti.outputs[0], mx.inputs[6]); nt.links.new(mx.outputs[2], bs.inputs["Base Color"])
        avg = media(cor); m.diffuse_color = (*(avg * np.array(t)), 1)
    else:
        bs.inputs["Base Color"].default_value = (*t, 1); m.diffuse_color = (*t, 1)
    rg = imagem(base, "rugosidade", True)
    if rg:
        tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = rg; tr.location = (-450, -80)
        nt.links.new(uv.outputs[0], tr.inputs[0])
        mr = nt.nodes.new("ShaderNodeMath"); mr.operation = 'MULTIPLY'; mr.inputs[1].default_value = rug / 0.8; mr.use_clamp = True; mr.location = (-100, -80)
        nt.links.new(tr.outputs[0], mr.inputs[0]); nt.links.new(mr.outputs[0], bs.inputs["Roughness"])
    else:
        bs.inputs["Roughness"].default_value = rug
    nm = imagem(base, "normal", True)
    if nm:
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nm; tn.location = (-450, -360)
        nt.links.new(uv.outputs[0], tn.inputs[0])
        nn = nt.nodes.new("ShaderNodeNormalMap"); nn.inputs[0].default_value = fn; nn.location = (-100, -360)
        nt.links.new(tn.outputs[0], nn.inputs[1]); nt.links.new(nn.outputs[0], bs.inputs["Normal"])
    bs.inputs["Metallic"].default_value = met
    m.roughness = rug; m.metallic = met
    m["metros"] = metros; m["textura"] = base; m["tinta"] = tinta

def agua(m):
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bs.outputs[0], out.inputs[0])
    bs.inputs["Base Color"].default_value = (0.03, 0.16, 0.17, 1); bs.inputs["Roughness"].default_value = 0.04
    bs.inputs["IOR"].default_value = 1.33; bs.inputs["Alpha"].default_value = 0.82
    tx = nt.nodes.new("ShaderNodeTexNoise"); tx.inputs["Scale"].default_value = 3.0; tx.inputs["Detail"].default_value = 6
    bp = nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = 0.08
    nt.links.new(tx.outputs[0], bp.inputs["Height"]); nt.links.new(bp.outputs[0], bs.inputs["Normal"])
    m.diffuse_color = (0.08, 0.3, 0.32, 0.85); m.roughness = 0.05; m["metros"] = 4.0
    if hasattr(m, "surface_render_method"): m.surface_render_method = 'BLENDED'

def vidro(m):
    m.use_nodes = True; bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (0.05, 0.09, 0.12, 1); bs.inputs["Roughness"].default_value = 0.05
    bs.inputs["Metallic"].default_value = 0.5; bs.inputs["Specular IOR Level"].default_value = 0.8
    m.diffuse_color = (0.12, 0.18, 0.24, 1); m["metros"] = 1.0

def materiais():
    feitos = 0
    for m in bpy.data.materials:
        n = m.name
        if n in SPEC:
            montar(m, *SPEC[n]); feitos += 1
        elif n.startswith("Predio_") and len(n) == 13:
            montar(m, "reboco", "#" + n[7:], 3.0, 0.9, 0, 1.3); feitos += 1
        elif n.startswith("Lona_") and n != "Lona_branca":
            bs = m.node_tree.nodes.get("Principled BSDF") if m.use_nodes else None
            cor = m.get("tinta")
            if cor is None:
                c = m.diffuse_color[:3]
                cor = "#%02x%02x%02x" % tuple(int(round(255 * (x * 12.92 if x <= 0.0031308 else 1.055 * x ** (1 / 2.4) - 0.055))) for x in c)
            montar(m, "reboco_pintado", cor, 1.5, 0.8, 0, 0.4); feitos += 1
        elif n == "Agua_lago":
            if not m.get("agua"): agua(m)   # a água realista é montada por lago_agua.py
            feitos += 1
    return feitos

def uv_caixa(me, mw, mats_metros):
    """UV planar por face no eixo dominante da normal, em metros reais (mw = matriz para coordenadas de mundo)."""
    if "UVCaixa" not in me.uv_layers:
        me.uv_layers.new(name="UVCaixa")
    ul = me.uv_layers["UVCaixa"]; me.uv_layers.active = ul
    nv = len(me.vertices); co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    M3 = np.array(mw.to_3x3(), np.float32); T = np.array(mw.translation, np.float32)
    w = co @ M3.T + T
    np_ = len(me.polygons)
    nrm = np.empty(np_ * 3, np.float32); me.polygons.foreach_get("normal", nrm); nrm = (nrm.reshape(-1, 3) @ M3.T)
    ls = np.empty(np_, np.int32); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(np_, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(np_, np.int32); me.polygons.foreach_get("material_index", mi)
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    eixo = np.abs(nrm).argmax(1)
    esc = np.array([mats_metros[i] if i < len(mats_metros) else 2.0 for i in mi], np.float32)
    face_do_loop = np.repeat(np.arange(np_), lt)
    e = eixo[face_do_loop]; p = w[lv]; s = esc[face_do_loop]
    u = np.where(e == 0, p[:, 1], p[:, 0]); v = np.where(e == 2, p[:, 1], p[:, 2])
    uv = np.stack([u / s, v / s], 1).astype(np.float32).ravel()
    ul.data.foreach_set("uv", uv)

def uvs():
    vistos = set(); n = 0
    for cn in COLECOES:
        c = bpy.data.collections.get(cn)
        if not c: continue
        for o in c.all_objects:
            if o.type != 'MESH' or o.name.startswith(SEM_UV_LIB): continue
            me = o.data
            if me.name in vistos: continue
            vistos.add(me.name)
            if me.name.startswith(SEM_UV_LIB) or ("UVMap" in me.uv_layers and o.name.startswith("LIB_")): continue
            compartilhada = me.users > 1
            mw = o.matrix_world.copy() if not compartilhada else __import__("mathutils").Matrix.Identity(4)
            metros = [float(m.get("metros", 2.0)) if m else 2.0 for m in me.materials]
            uv_caixa(me, mw, metros); n += 1
    return n

def rodar():
    bpy.context.view_layer.update()
    f = materiais(); u = uvs()
    try:
        import lago_agua; lago_agua.mat_fundo()      # fundo do lago escurece com a profundidade
    except Exception as ex:
        print("fundo do lago:", ex)
    print("materiais texturizados", f, "malhas com UV", u)

if __name__ in ("__main__", "__fila__"):
    rodar()
