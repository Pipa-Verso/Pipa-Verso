# Pintura de viatura no padrão das fotos do Eduardo (PM de SP): branca, bloco vermelho na porta da frente, faixa diagonal
# preta, capô vermelho / faixa cinza com "Polícia" / preto; "Polícia" nas laterais, prefixo fictício RC-042.
# Sem brasão oficial (símbolo do Estado). A cor de cada texel sai da posição 3D da face (espaço da raiz), então o texto
# fica legível dos dois lados mesmo com as ilhas de UV em qualquer orientação.
import bpy, bmesh, numpy as np, os
from mathutils import Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\tex"
raiz = bpy.data.objects["Veiculo_Viatura"]; inv = raiz.matrix_world.inverted()
MAT = "Urban10_bodymat.001"
mat = bpy.data.materials[MAT]
no_base = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and any(l.to_socket.name == "Base Color" for l in n.outputs[0].links))
orig = bpy.data.images["Image_1.007"]
W, H = orig.size
img = np.array(orig.pixels[:], dtype=np.float32).reshape(H, W, 4)

def carrega(nome):
    im = bpy.data.images.load(os.path.join(D, nome), check_existing=True)
    a = np.array(im.pixels[:], dtype=np.float32).reshape(im.size[1], im.size[0], 4)[:, :, 0]
    return a   # linha 0 = baixo
TXT, TXTB, PREF = carrega("policia.png"), carrega("policia_borda.png"), carrega("prefixo.png")

def amostra(m, u, v):
    """u,v em [0,1] (u esquerda->direita, v baixo->cima) -> valor da máscara; fora = 0"""
    h, w = m.shape
    dentro = (u >= 0) & (u <= 1) & (v >= 0) & (v <= 1)
    x = np.clip((u * (w - 1)).astype(int), 0, w - 1); y = np.clip((v * (h - 1)).astype(int), 0, h - 1)
    return np.where(dentro, m[y, x], 0.0)

BRANCO = np.array([0.90, 0.90, 0.89]); VERM = np.array([0.62, 0.035, 0.03]); PRETO = np.array([0.025, 0.025, 0.028])
CINZA = np.array([0.50, 0.51, 0.53])

# medidas da lataria
objs = [o for o in raiz.children_recursive if o.type == "MESH" and any(m and m.name == MAT for m in o.data.materials)]
P = []
for o in objs:
    M = inv @ o.matrix_world
    P += [M @ v.co for v in o.data.vertices]
ymin = min(p.y for p in P); ymax = max(p.y for p in P); xmax = max(abs(p.x) for p in P)
zlo, zhi = 0.42, 1.08            # faixa da lateral usada pelas listras (soleira -> linha dos vidros)
print(f"lataria y[{ymin:.2f},{ymax:.2f}] meia-largura {xmax:.2f}")

def cor(pos, nor):
    x, y, z = pos[:, 0], pos[:, 1], pos[:, 2]
    nx, ny, nz = nor[:, 0], nor[:, 1], nor[:, 2]
    s = (y - ymin) / (ymax - ymin)                    # 0 traseira .. 1 frente
    h = (z - zlo) / (zhi - zlo)
    c = np.tile(BRANCO, (len(x), 1))
    lado = np.abs(nx) > 0.45
    topo = nz > 0.55
    capo = topo & (s > 0.70) & (z < 1.25) & (z > 0.88)
    tras = (ny < -0.55) & ~topo
    # laterais: diagonal (inclina para trás no alto)
    d = s + 0.10 * h
    preto_l = lado & (d > 0.36) & (d < 0.47) & (h < 1.05)
    verm_l = lado & (d > 0.50) & (d < 0.78) & (h > 0.42) & (h < 1.05)
    c[preto_l] = PRETO; c[verm_l] = VERM
    # "Polícia" na parte de baixo da porta da frente, preto; lê da esquerda p/ direita de quem olha o lado
    u = np.where(x > 0, (s - 0.49) / 0.19, (0.68 - s) / 0.19)
    v = (h - 0.08) / 0.24
    t = amostra(TXT, u, v * (TXT.shape[0] / TXT.shape[0]))
    c[lado & (t > 0.5)] = PRETO
    # prefixo fictício no alto da coluna de trás
    up = np.where(x > 0, (s - 0.12) / 0.17, (0.29 - s) / 0.17); vp = (h - 0.70) / 0.17
    tp = amostra(PREF, up, vp)
    c[lado & (tp > 0.5)] = PRETO
    # capô: q atravessa da direita do carro (x>0) para a esquerda, inclinado
    k = (s - 0.70) / 0.30                              # 0 no para-brisa .. 1 na ponta
    q = -x / xmax + 0.35 * (k - 0.5)
    c[capo & (q < -0.30)] = VERM
    c[capo & (q >= -0.30) & (q < 0.42)] = CINZA
    c[capo & (q >= 0.42)] = PRETO
    # "Polícia" no capô, branco com contorno escuro, lido por quem está na frente do carro
    uh = (-x / xmax * 0.5 + 0.5 - 0.19) / 0.62; vh = (1 - k - 0.38) / 0.25
    tb = amostra(TXTB, uh, vh); tt = amostra(TXT, (uh * TXTB.shape[1] - 14) / TXT.shape[1], (vh * TXTB.shape[0] - 14) / TXT.shape[0])
    c[capo & (tb > 0.5)] = PRETO * 0.8
    c[capo & (tt > 0.5)] = BRANCO
    # traseira: faixa preta diagonal
    rt = tras & ((x / xmax * 0.5 + 0.5 + 0.25 * (z - 0.6)) % 1.0 > 0.62) & ((x / xmax * 0.5 + 0.5 + 0.25 * (z - 0.6)) % 1.0 < 0.80)
    c[rt] = PRETO
    return c

# ---- rasteriza no espaço de UV (só faces da lataria fora do atlas de detalhes do canto superior direito)
EPS = 1.5
total = 0
for o in objs:
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:])
    uvl = bm.loops.layers.uv.active
    M = inv @ o.matrix_world; R = M.to_3x3()
    for f in bm.faces:
        if o.data.materials[f.material_index].name != MAT: continue
        uv = np.array([[l[uvl].uv.x * W, l[uvl].uv.y * H] for l in f.loops])
        if (uv[:, 0] > 0.55 * W).all() and (uv[:, 1] > 0.69 * H).all(): continue          # atlas de detalhes
        p3 = np.array([list(M @ l.vert.co) for l in f.loops]); n = np.array(list((R @ f.normal).normalized()))
        x0, y0 = np.floor(uv.min(0) - EPS).astype(int); x1, y1 = np.ceil(uv.max(0) + EPS).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W - 1), min(y1, H - 1)
        if x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        a, b, cc = uv
        den = (b[1] - cc[1]) * (a[0] - cc[0]) + (cc[0] - b[0]) * (a[1] - cc[1])
        if abs(den) < 1e-9: continue
        w1 = ((b[1] - cc[1]) * (gx - cc[0]) + (cc[0] - b[0]) * (gy - cc[1])) / den
        w2 = ((cc[1] - a[1]) * (gx - cc[0]) + (a[0] - cc[0]) * (gy - cc[1])) / den
        w3 = 1 - w1 - w2
        tol = EPS / max(np.ptp(uv[:, 0]), np.ptp(uv[:, 1]), 1.0)
        dentro = (w1 >= -tol) & (w2 >= -tol) & (w3 >= -tol)
        if not dentro.any(): continue
        ws = np.stack([w1[dentro], w2[dentro], w3[dentro]], 1)
        pos = ws @ p3
        col = cor(pos, np.tile(n, (len(pos), 1)))
        ys, xs = gy[dentro].astype(int), gx[dentro].astype(int)
        img[ys, xs, :3] = col; total += len(ys)
    bm.free()
nova = bpy.data.images.get("Viatura_Pintura") or bpy.data.images.new("Viatura_Pintura", W, H)
nova.pixels[:] = img.ravel()
nova.filepath_raw = os.path.join(D, "Viatura_Pintura.png"); nova.file_format = "PNG"; nova.save()
nova.pack()
no_base.image = nova
print("texels pintados:", total)
bpy.ops.wm.save_mainfile()
