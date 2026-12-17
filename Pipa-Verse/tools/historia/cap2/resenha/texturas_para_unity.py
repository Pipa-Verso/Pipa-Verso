# 18/10/2026: o glTF não leva ruído procedural (rampa de cor/relevo de Noise Texture) — no Unity o engradado, o saco e os pães
# chegaram brancos. Aqui o mesmo ruído vira IMAGEM: cor (mistura das duas cores da rampa aprovada) e mapa de normal (relevo), em
# 1024², gravadas em texturas/ e ligadas por UV (projeção de caixa pela posição do objeto, na escala do ruído aprovado).
# A aparência aprovada não muda: mesmas cores, mesmas posições da rampa, mesma escala de ruído.
import bpy, bmesh, os
import numpy as np

AQUI = r"D:\Pipa Verse\Pipa-Verse\tools\historia\cap2\resenha"
TEX = os.path.join(AQUI, "texturas"); os.makedirs(TEX, exist_ok=True)
N = 1024
rng = np.random.default_rng(18)

def ruido(oitavas=5):
    """Ruído de valor fractal, periódico (sem emenda), 0..1."""
    tot = np.zeros((N, N)); amp = 1.0; soma = 0.0
    for o in range(oitavas):
        g = 16 * 2 ** o
        base = rng.random((g, g))
        # interpolação bicúbica suave e periódica da grade g×g para N×N
        x = np.arange(N) * g / N; i0 = np.floor(x).astype(int); t = x - i0; t = t * t * (3 - 2 * t)
        i1 = (i0 + 1) % g; i0 = i0 % g
        a = base[np.ix_(i0, i0)] * (1 - t)[None, :] + base[np.ix_(i0, i1)] * t[None, :]
        b = base[np.ix_(i1, i0)] * (1 - t)[None, :] + base[np.ix_(i1, i1)] * t[None, :]
        tot += amp * (a * (1 - t)[:, None] + b * t[:, None]); soma += amp; amp *= 0.5
    return tot / soma

def gravar(nome, rgb):
    img = bpy.data.images.get(nome) or bpy.data.images.new(nome, N, N, alpha=False)
    if img.size[0] != N: img.scale(N, N)
    px = np.ones((N, N, 4), dtype=np.float32); px[..., :3] = rgb
    img.pixels.foreach_set(px.ravel()); img.filepath_raw = os.path.join(TEX, nome + ".png"); img.file_format = "PNG"; img.save()
    return img

def converter(mat, escala_uv):
    nt = mat.node_tree; b = nt.nodes["Principled BSDF"]
    rampa = next((n for n in nt.nodes if n.type == "VALTORGB"), None)
    bump = next((n for n in nt.nodes if n.type == "BUMP"), None)
    h = ruido()
    if rampa is not None:
        e0, e1 = rampa.color_ramp.elements[0], rampa.color_ramp.elements[1]
        f = np.clip((h - e0.position) / max(1e-4, e1.position - e0.position), 0, 1)[..., None]
        c0 = np.array(e0.color[:3]); c1 = np.array(e1.color[:3])
        cor = c0 * (1 - f) + c1 * f
    else:
        cor = np.broadcast_to(np.array(b.inputs["Base Color"].default_value[:3]), (N, N, 3)).copy()
    # a imagem é sRGB: as cores da rampa são lineares e precisam ser codificadas (senão escurecem)
    srgb = np.where(cor <= 0.0031308, cor * 12.92, 1.055 * np.power(np.clip(cor, 0, None), 1 / 2.4) - 0.055)
    img_c = gravar(mat.name + "_cor", srgb.astype(np.float32))
    img_c.colorspace_settings.name = "sRGB"
    forca = bump.inputs["Strength"].default_value if bump else 0.1
    gy, gx = np.gradient(h); k = 0.8 * forca   # relevo fino como o Bump aprovado (forte demais vira quadriculado)
    nrm = np.dstack((-gx * k * N / 64, -gy * k * N / 64, np.ones_like(h))); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    img_n = gravar(mat.name + "_normal", (nrm * 0.5 + 0.5).astype(np.float32))
    img_n.colorspace_settings.name = "Non-Color"
    # nós: imagem de cor e mapa de normal no lugar do ruído
    for n in [n for n in nt.nodes if n.type in ("VALTORGB", "BUMP", "TEX_NOISE", "TEX_COORD", "MIX")]: nt.nodes.remove(n)
    uv = nt.nodes.new("ShaderNodeUVMap")
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = img_c; nt.links.new(uv.outputs["UV"], tc.inputs["Vector"]); nt.links.new(tc.outputs["Color"], b.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img_n; nt.links.new(uv.outputs["UV"], tn.inputs["Vector"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return escala_uv

# escala do UV: 1 repetição da imagem a cada (escala do ruído aprovado / 4) metros, para o grão ficar igual ao aprovado
MATS = {"Engradado_Plastico": 900, "Papel_Kraft": 260, "Pao_Frances_Casca": 110, "Pao_Frances_Pestana": 180, "Tampa_Plastico_Verde": 1500}
feitos = {}
for nome, esc in MATS.items():
    m = bpy.data.materials.get(nome)
    if m is None or not any(n.type == "TEX_NOISE" for n in m.node_tree.nodes): print("já convertido/sem ruído:", nome); continue
    feitos[nome] = converter(m, esc)
print("convertidos:", list(feitos))

# UV de caixa (pela posição do vértice no objeto) em quem usa esses materiais e ainda não tem UV
for o in bpy.data.objects:
    if o.type != "MESH" or o.name.startswith("_"): continue
    usa = [s.material.name for s in o.material_slots if s.material and s.material.name in MATS]
    if not usa or o.data.uv_layers: continue
    rep = 16.0 / MATS[usa[0]]   # metros por repetição (16 grãos do ruído aprovado por imagem)
    bm = bmesh.new(); bm.from_mesh(o.data); uvl = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = l.vert.co; u, v = [(p.y, p.z), (p.x, p.z), (p.x, p.y)][ax]
            l[uvl].uv = (u / rep, v / rep)
    bm.to_mesh(o.data); bm.free()
    print("UV:", o.name, usa)
bpy.ops.wm.save_mainfile()
print("salvo")
