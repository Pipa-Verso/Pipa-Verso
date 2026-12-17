# Biblioteca da BICICLETARIA (Reelo Bikes) e da LOJA DE SKATE (Reelo Skate) — 17/10/2026.
# Mesmo método da Reelo Pipas aprovada (tools/fachadas/fachadas_lib.py): placa 3D com moldura/painel/letras extrudadas e
# contorno escuro, fachada com marquise em ACM, vitrine de vidro e a loja de verdade por dentro.
# Diferença (lei de 17/10, proibido low poly): as peças à venda são os MODELOS DELE — BMX do jogo (Elementos Cenario/Bikes,
# mesma escala 0,2857 do Unity), skate do pacote SkateBoard (11 estampas) e móveis de Elementos Lojas — copiados por
# instância de malha (sem duplicar memória). Coordenadas locais de cada loja: x = largura (−5..5), y = rua (+y) / fundo (−y),
# z = cima; parede da frente em y = 0, loja por dentro de y −3,8 a 0, pé-direito 3,0.
import bpy, bmesh, math, os, sys, importlib
from mathutils import Vector, Matrix, Euler
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)

TEX = r"D:\Pipa Verse\Pipa-Verse\tools\fachadas\texturas"
ESC_BMX = 0.2857                       # escala da BMX no jogo (Objetos/BMX)

# ------------------------------------------------ materiais com tipo de acabamento (regra das lojas aprovadas)
# reboco = só parede; aluminio = caixilho; madeira/concreto/piso_loja = móveis e piso por dentro (lei 17/10: PBR real);
# acm = placa, letras, marquise, molduras, móveis pintados (liso brilhoso); None = vidro, luz, neon, tela.
def mat(nome, hexcor, rug=0.7, metal=0.0, tipo="acm"):
    m = L.mat(nome, hexcor, rug, metal); m["tipo"] = tipo or ""
    return m

def mw(o):
    """Matriz no mundo calculada de loc/rot/escala (as fontes ficam em coleção excluída do view layer: depois de reabrir o
    arquivo o Blender não recalcula o matrix_world delas, que volta identidade — 17/10/2026)."""
    return (mw(o.parent) @ o.matrix_parent_inverse @ o.matrix_basis) if o.parent else o.matrix_basis.copy()

def bounds(objs):
    pts = [mw(o) @ Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])

def copia(src, nome, col, pai, M):
    """Cópia que reaproveita a malha da fonte (instância): matriz final = M @ matriz da fonte no mundo."""
    o = bpy.data.objects.new(nome, src.data); col.objects.link(o); o.parent = pai
    o.matrix_basis = M @ mw(src)
    return o

def M_alvo(loc=(0, 0, 0), rot=(0, 0, 0), esc=1.0, pivo=(0, 0, 0)):
    """Leva o ponto 'pivo' da fonte para 'loc', girando (graus XYZ) e escalando em volta dele."""
    return (Matrix.Translation(Vector(loc)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
            @ Matrix.Scale(esc, 4) @ Matrix.Translation(-Vector(pivo)))

# ------------------------------------------------ BMX do jogo (4 cores do asset; frente = −Y, plano da bike = Y-Z)
CORES_BMX = {"Vermelha": "Red Bike", "Lilas": "Lilac Bike", "Azul": "Blue Bike", "Preta": "Black Bike"}

def partes_bmx(cor):
    c = bpy.data.collections[CORES_BMX[cor]]
    return [o for o in c.all_objects if o.type == 'MESH']

def parte(cor, prefixo, k=0):
    ps = sorted([o for o in partes_bmx(cor) if o.name.split(".")[0] == prefixo], key=lambda o: o.name)
    return ps[k] if k < len(ps) else None

def base_bmx(cor):
    """Pivô da bike: no chão, no meio entre os eixos das rodas."""
    f = parte(cor, "Front Wheel"); t = parte(cor, "Back Wheel")
    (a0, a1), (b0, b1) = bounds([f]), bounds([t])
    cf, ct = (a0 + a1) / 2, (b0 + b1) / 2
    return Vector(((cf.x + ct.x) / 2, (cf.y + ct.y) / 2, min(a0.z, b0.z)))

def bmx(nome, col, pai, cor, loc, rot=(0, 0, 0), pivo_extra=(0, 0, 0)):
    """BMX inteira (todas as peças) com o pivô no chão entre as rodas; rot em graus (z = direção)."""
    g = L.vazio(nome, col, pai)
    p = base_bmx(cor) + Vector(pivo_extra) / ESC_BMX
    M = M_alvo(loc, rot, ESC_BMX, p)
    for o in partes_bmx(cor):
        if cor == "Preta" and o.name.startswith("Hear hub"):    # cubo da Preta vem fora do lugar no asset: usa o da Azul
            o = parte("Azul", "Hear hub"); M2 = M_alvo(loc, rot, ESC_BMX, base_bmx("Azul") + Vector(pivo_extra) / ESC_BMX)
            copia(o, f"{nome}_{o.name.split('.')[0]}", col, g, M2); continue
        copia(o, f"{nome}_{o.name.split('.')[0].replace(' ', '_')}", col, g, M)
    return g

def peca_bmx(nome, col, pai, cor, prefixo, loc, rot=(0, 0, 0), k=0, esc=1.0):
    """Uma peça solta da BMX (roda, guidão, selim, pedal, coroa...) com o pivô no centro da caixa dela."""
    o = parte(cor, prefixo, k)
    a, b = bounds([o])
    return copia(o, nome, col, pai, M_alvo(loc, rot, ESC_BMX * esc, (a + b) / 2))

def tamanho_peca(cor, prefixo, k=0):
    a, b = bounds([parte(cor, prefixo, k)]); return (b - a) * ESC_BMX

# ------------------------------------------------ skate do pacote (SK_Deck/SK_Trucks/SK_Rodas/SK_Roda; nose em +Y,
# comprimento 0,81 m, pivô no chão sob o centro; 11 estampas MAT_Skate_Estampa_0..10)
def skate(nome, col, pai, loc, rot=(0, 0, 0), estampa=1, deck=True, trucks=True, rodas=True):
    g = L.vazio(nome, col, pai)
    M = M_alvo(loc, rot)
    for n, ok in (("SK_Deck", deck), ("SK_Trucks", trucks), ("SK_Rodas", rodas)):
        if not ok: continue
        o = bpy.data.objects.new(f"{nome}_{n[3:]}", bpy.data.objects[n].data); col.objects.link(o); o.parent = g
        o.matrix_basis = M
        o.material_slots[0].link = 'OBJECT'; o.material_slots[0].material = bpy.data.materials[f"MAT_Skate_Estampa_{estampa}"]
    return g

def roda_skate(nome, col, pai, loc, rot=(0, 0, 0), estampa=1, esc=1.0):
    o = bpy.data.objects.new(nome, bpy.data.objects["SK_Roda"].data); col.objects.link(o); o.parent = pai
    o.matrix_basis = M_alvo(loc, rot, esc)
    o.material_slots[0].link = 'OBJECT'; o.material_slots[0].material = bpy.data.materials[f"MAT_Skate_Estampa_{estampa}"]
    return o

# ------------------------------------------------ móveis/objetos de Elementos Lojas (raízes SRC_<arquivo> em _Fonte_Props)
def prop(nome, col, pai, fonte, loc, rot=(0, 0, 0), tam=None, eixo=0, base="chao"):
    """Copia o objeto de Elementos Lojas inteiro. tam = medida alvo no 'eixo' (0 x, 1 y, 2 z) em metros;
    base 'chao' põe o fundo da caixa em loc.z, 'centro' põe o centro."""
    raiz = bpy.data.objects["SRC_" + fonte]
    objs = [o for o in raiz.children_recursive if o.type == 'MESH']
    a, b = bounds(objs); esc = 1.0 if tam is None else tam / (b - a)[eixo]
    piv = Vector(((a.x + b.x) / 2, (a.y + b.y) / 2, a.z if base == "chao" else (a.z + b.z) / 2))
    g = L.vazio(nome, col, pai)
    M = M_alvo(loc, rot, esc, piv)
    for o in objs: copia(o, f"{nome}_{o.name[:20]}", col, g, M)
    return g

# ------------------------------------------------ peças modeladas com detalhe (chanfro, espessura, curvas suaves)
def tubo(nome, col, pai, pts, r, m, res=10):
    return L.curva_tubo(nome, col, pai, [Vector(p) for p in pts], r, m, res=res)

def gancho_parede(nome, col, pai, loc, normal, comp=0.22, m=None):
    """Gancho de aço de parede (base redonda + haste que sai da parede e sobe na ponta)."""
    n = Vector(normal); p = Vector(loc)
    L.cilindro(nome + "_Base", col, pai, 0.03, 0.012, p + n * 0.006, m, rot=n.to_track_quat('Z', 'Y').to_euler(), seg=16, bevel=0.003)
    return tubo(nome, col, pai, [p, p + n * comp * 0.85, p + n * comp + Vector((0, 0, 0.05))], 0.006, m, res=6)

def chave_boca(nome, col, pai, loc, rot, comp, m):
    """Chave de boca (cartoon com volume): cabo chanfrado e duas bocas abertas."""
    g = L.vazio(nome, col, pai, loc); g.rotation_euler = [math.radians(a) for a in rot]
    L.caixa_bevel(nome + "_Cabo", col, g, (comp * 0.62, 0.05, comp * 0.11), (0, 0, 0), m, bevel=0.012)
    for s in (-1, 1):
        r = comp * 0.15; cx = s * comp * 0.38
        pts = []
        for k in range(21):
            a = math.radians(-150 + 300 * k / 20) + (0 if s > 0 else math.pi)
            pts.append((cx + r * math.cos(a), r * math.sin(a)))
        a0 = math.radians(150) + (0 if s > 0 else math.pi)
        inner = [(cx + s * r * 0.35 + r * 0.45 * math.cos(math.radians(a)) * s, r * 0.45 * math.sin(math.radians(a))) for a in range(150, -151, -30)]
        L.poligono(f"{nome}_Boca_{s}", col, g, pts + inner, 0.05, (0, 0.025, 0), m, bevel=0.008)
    return g

# ------------------------------------------------ acabamento PBR (mesma conta do URP: imagem neutra × cor da marca)
ESCALA = {"pintura": 1.5, "reboco": 1.5, "metal_pintado": 1.5, "madeira": 1.2, "concreto": 2.0, "piso_loja": 1.0, "aluminio": 0.6}
NORMAL = {"pintura": 0.15, "reboco": 0.9, "metal_pintado": 0.6, "madeira": 1.0, "concreto": 0.7, "piso_loja": 0.6, "aluminio": 0.4}

def _img(nome, nc):
    im = bpy.data.images.get(nome) or bpy.data.images.load(os.path.join(TEX, nome), check_existing=True)
    im.colorspace_settings.name = "Non-Color" if nc else "sRGB"; return im

def variante_acm(m):
    nome = f"{m.name}_acm"; v = bpy.data.materials.get(nome)
    if v is None: v = m.copy(); v.name = nome
    b = v.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value
    b.inputs["Roughness"].default_value = 0.16; b.inputs["Metallic"].default_value = 0.25
    try: b.inputs["Coat Weight"].default_value = 0.6; b.inputs["Coat Roughness"].default_value = 0.05
    except Exception: pass
    v["tipo_textura"] = "acm"; v["material_base"] = m.name; return v

def variante(m, tipo):
    nome = f"{m.name}_{tipo}"; v = bpy.data.materials.get(nome)
    if v is None: v = m.copy(); v.name = nome
    nt = v.node_tree; b = nt.nodes.get("Principled BSDF")
    cor = tuple(m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value)
    for n in [n for n in nt.nodes if n.name.startswith("TX_")]: nt.nodes.remove(n)
    tc = nt.nodes.new("ShaderNodeTexCoord"); tc.name = "TX_coord"
    def img(n, arq, nc):
        t = nt.nodes.new("ShaderNodeTexImage"); t.name = "TX_" + n; t.image = _img(arq, nc)
        nt.links.new(tc.outputs["UV"], t.inputs["Vector"]); return t
    tcor = img("cor", f"{tipo}_cor.png", False)
    mix = nt.nodes.new("ShaderNodeMix"); mix.name = "TX_mult"; mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
    mix.inputs["Factor"].default_value = 1.0; mix.inputs[7].default_value = cor
    nt.links.new(tcor.outputs["Color"], mix.inputs[6]); nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    nt.links.new(img("rug", f"{tipo}_rug.png", True).outputs["Color"], b.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.name = "TX_normalmap"; nm.inputs["Strength"].default_value = NORMAL[tipo]
    nt.links.new(img("normal", f"{tipo}_normal.png", True).outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    v["tipo_textura"] = tipo; v["cor_marca"] = list(cor); v["material_base"] = m.name; return v

def uv_caixa(o, escala):
    me = o.data; bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    mw = o.matrix_world; rot = mw.to_3x3()
    for f in bm.faces:
        n = rot @ f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co
            u, v = ((p.y, p.z) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y))
            l[uv].uv = (u / escala, v / escala)
    bm.to_mesh(me); bm.free()

def acabamento(raiz):
    """Troca o material de cada peça modelada pela variante do seu tipo (cópias de assets ficam com o material deles)."""
    cols = {c for o in [raiz] + list(raiz.children_recursive) for c in o.users_collection}
    for c in cols: L.para_malha(c)
    cont = {}
    for o in list(raiz.children_recursive):
        if o.type != 'MESH' or o.name.startswith("Collider") or not o.material_slots: continue
        tipos = []
        for s in o.material_slots:
            m = s.material
            if m is None: continue
            base = bpy.data.materials.get(m.get("material_base", m.name)) or m
            if "tipo" not in base: continue              # material de asset: fica como veio
            t = base["tipo"] or None
            if t is None: continue
            if o.data.users > 1 and t != "acm": o.data = o.data.copy()
            s.material = variante_acm(base) if t == "acm" else variante(base, t)
            tipos.append(t); cont[t] = cont.get(t, 0) + 1
        t0 = next((t for t in tipos if t != "acm"), None)
        if t0: uv_caixa(o, ESCALA[t0])
    return cont

# ------------------------------------------------ fotos do viewport (Material Preview), sem roubar o foco
def fotos(pref, vistas, pasta=r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas\fotos"):
    """vistas = {nome: (alvo, (rx, ry, rz) graus, distância)}"""
    os.makedirs(pasta, exist_ok=True)
    area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
    win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
    reg = next(r for r in area.regions if r.type == 'WINDOW'); sp = area.spaces[0]; r3 = sp.region_3d
    sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; sp.lens = 35
    sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = 1400, 800
    saida = []
    for nome, (alvo, rot, dist) in vistas.items():
        r3.view_location = Vector(alvo); r3.view_rotation = Euler([math.radians(v) for v in rot]).to_quaternion(); r3.view_distance = dist; r3.view_perspective = 'PERSP'
        sc.render.filepath = os.path.join(pasta, f"{pref}_{nome}.png")
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
        saida.append(sc.render.filepath)
    sp.overlay.show_overlays = True
    return saida

def mostrar(alvo, rot=(78, 0, 200), dist=14):
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; r3 = sp.region_3d
                r3.view_location = Vector(alvo); r3.view_rotation = Euler([math.radians(v) for v in rot]).to_quaternion(); r3.view_distance = dist; r3.view_perspective = 'PERSP'
