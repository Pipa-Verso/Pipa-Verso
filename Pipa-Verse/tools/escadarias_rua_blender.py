# Escadarias de rua 1461–1466 (01/10/2026, item 2 do Eduardo): degraus com bico chanfrado e gasto, UV por face
# (piso, bico, espelho, laterais) e textura de concreto fotográfica (Texturas Drive/concreto) tingida no tom da
# cidade, com desgaste de uso: piso polido, bico claro e lascado, sujeira no canto piso/espelho e na base do espelho.
# Medidas de cada lance: PipaVerse-Unity63/Assets/PipaVerse/Resources/escadas_novas.json.
# Saída: Cenario/EscadariasRua/escadaria_<id>.bytes (vértices, normais, uv, triângulos no espaço do Unity),
#        Cenario/EscadariasRua/degrau_cor.png / degrau_normal.png e Cenario/blender_revisao/escadarias_rua.blend.
import bpy, bmesh, json, os, math, struct
import numpy as np
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
UNI = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
SAIDA = os.path.join(UNI, "Cenario", "EscadariasRua"); os.makedirs(SAIDA, exist_ok=True)
DEFS = [e for e in json.load(open(os.path.join(UNI, "Resources", "escadas_novas.json"), encoding="utf-8"))["escadas"] if 1461 <= e.get("id", 0) <= 1466]
CHANF = 0.018            # chanfro do bico
TILE = 1.5               # metros por repetição da textura na largura

def B(x, y, z): return Vector((x, z, y))          # Unity -> Blender

# ------------------------------------------------------------------ textura (atlas 1024: piso 0–0,5 | espelho 0,5–0,8 | lateral 0,8–1)
def ler(p):
    im = bpy.data.images.load(p, check_existing=True); w, h = im.size
    a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[..., :3]; bpy.data.images.remove(im); return a
foto = ler(os.path.join(RAIZ, "Texturas Drive", "convertidas", "concreto_cor.jpg"))
H0 = foto.shape[0]
faixa = foto[int(H0 * 0.36):int(H0 * 0.60)]            # painel do meio, sem as juntas do ladrilho
lum = faixa.mean(2); lum = (lum - lum.mean()) / (lum.std() + 1e-6)
N = 1024
def amostra(rows, cols, ofs):
    ys = (np.arange(rows)[:, None] * (lum.shape[0] / rows) + ofs) % lum.shape[0]
    xs = (np.arange(cols)[None, :] * (lum.shape[1] / cols)) % lum.shape[1]
    return lum[ys.astype(int), xs.astype(int)]
rng = np.random.default_rng(3)
base = np.array([0.74, 0.66, 0.54])                      # concreto/argamassa areia da cidade
tex = np.zeros((N, N, 3), np.float32); alt = np.zeros((N, N), np.float32)
def ruido(h, w, s, seed):
    r = np.random.default_rng(seed); z = r.standard_normal((h // s + 2, w // s + 2))
    from numpy import kron
    z = kron(z, np.ones((s, s)))[:h, :w]
    k = np.ones(s) / s
    for ax in (0, 1): z = np.apply_along_axis(lambda m: np.convolve(m, k, "same"), ax, z)
    return (z - z.mean()) / (z.std() + 1e-6)
# piso (linhas 0..511, v=0 no bico)
r0, r1 = 0, 512
L = amostra(r1 - r0, N, 0)
v = (np.arange(r1 - r0) / (r1 - r0))[:, None] * np.ones((1, N))
cor = base[None, None, :] * (1 + 0.10 * L[..., None])
polido = np.exp(-((v - 0.35) / 0.25) ** 2)                # faixa onde se pisa: mais lisa e clara
cor = cor * (1 + 0.06 * polido[..., None])
bico = np.clip(1 - v / 0.07, 0, 1)
lasca = (ruido(r1 - r0, N, 6, 4) > 1.1) & (v < 0.06)
cor = cor * (1 + 0.10 * bico[..., None]); cor[lasca] *= 0.78
sujo = np.clip((v - 0.80) / 0.20, 0, 1) ** 1.6 * (0.7 + 0.3 * ruido(r1 - r0, N, 10, 5).clip(-1, 1))
cor = cor * (1 - 0.40 * sujo[..., None]) + np.array([0.22, 0.18, 0.13]) * 0.40 * sujo[..., None]
manchas = np.clip(ruido(r1 - r0, N, 40, 6) - 0.8, 0, 1)
cor = cor * (1 - 0.12 * manchas[..., None])
tex[r0:r1] = cor; alt[r0:r1] = 0.4 * L * (1 - 0.6 * polido) - 0.6 * lasca
# espelho (512..819, v=0 embaixo)
r0, r1 = 512, 820
L = amostra(r1 - r0, N, 200)
v = (np.arange(r1 - r0) / (r1 - r0))[:, None] * np.ones((1, N))
cor = base[None, None, :] * 0.94 * (1 + 0.12 * L[..., None])
pe = np.clip(1 - v / 0.35, 0, 1) ** 1.5                   # sujeira de sola e água na base do espelho
cor = cor * (1 - 0.35 * pe[..., None]) + np.array([0.25, 0.20, 0.15]) * 0.35 * pe[..., None]
riscos = (ruido(r1 - r0, N, 3, 8) > 1.6) & (v < 0.5)
cor[riscos] *= 0.82
tex[r0:r1] = cor; alt[r0:r1] = 0.5 * L
# lateral (820..1023)
r0, r1 = 820, 1024
L = amostra(r1 - r0, N, 400)
tex[r0:r1] = base[None, None, :] * 0.92 * (1 + 0.12 * L[..., None]); alt[r0:r1] = 0.5 * L
gy, gx = np.gradient(alt)
nrm = np.dstack([-gx * 2.5, -gy * 2.5, np.ones_like(alt)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
def salvar(nome, rgb):
    px = np.dstack([np.clip(rgb, 0, 1), np.ones(rgb.shape[:2])])[::-1].astype(np.float32)
    im = bpy.data.images.new(nome, N, N, alpha=True); im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.join(SAIDA, nome + ".png"); im.file_format = 'PNG'; im.save(); return im
img_cor = salvar("degrau_cor", tex); img_nrm = salvar("degrau_normal", nrm * 0.5 + 0.5)

# ------------------------------------------------------------------ geometria
col = bpy.data.collections.get("EscadariasRua") or bpy.data.collections.new("EscadariasRua")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
mat = bpy.data.materials.get("degrau_concreto") or bpy.data.materials.new("degrau_concreto")
mat.use_nodes = True; nt = mat.node_tree; nt.nodes.clear()
o_ = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = img_cor
tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img_nrm; tn.image.colorspace_settings.name = 'Non-Color'
nm = nt.nodes.new("ShaderNodeNormalMap")
nt.links.new(tc.outputs["Color"], bs.inputs["Base Color"]); nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
nt.links.new(nm.outputs["Normal"], bs.inputs["Normal"]); nt.links.new(bs.outputs["BSDF"], o_.inputs["Surface"])
bs.inputs["Roughness"].default_value = 0.85

log = []
for e in DEFS:
    eid = e["id"]; ox, oz, dx, dz = e["ox"], e["oz"], e["dx"], e["dz"]
    meia, y0, sI, nd, esp, piso = e["meia"], e["baseY"], e["sIni"], e["degraus"], e["espelho"], e["piso"]
    d = np.array([dx, dz]); lat = np.array([-dz, dx])
    # perfil (s, y) da escada: serrilhado com bico chanfrado, depois a base
    perf = [(sI - 0.02, y0)]
    for k in range(1, nd + 1):
        s0 = sI + (k - 1) * piso; top = y0 + k * esp
        perf += [(s0, top - CHANF), (s0 + CHANF, top)]
        perf += [(s0 + piso if k < nd else max(e["sFim"], s0 + piso), top)]
    perf += [(perf[-1][0], y0)]
    def P(s, t, y):
        p = np.array([ox, oz]) + d * s + lat * t
        return B(p[0], y, p[1])
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new()
    esq = [bm.verts.new(P(s, -meia, y)) for s, y in perf]
    dir_ = [bm.verts.new(P(s, meia, y)) for s, y in perf]
    n = len(perf)
    for i in range(n):
        j = (i + 1) % n
        (sa, ya), (sb, yb) = perf[i], perf[j]
        f = bm.faces.new([esq[i], esq[j], dir_[j], dir_[i]])
        horiz = abs(yb - ya) < 1e-4; vert = abs(sb - sa) < 1e-4
        for lp in f.loops:
            ii = esq.index(lp.vert) if lp.vert in esq else dir_.index(lp.vert)
            t = -meia if lp.vert in esq else meia
            s, y = perf[ii]
            u = (t + meia) / TILE
            if horiz and ya > y0 + 1e-3:          # piso: v = 0 no bico, 0,5 no fundo
                k = round((ya - y0) / esp); s0 = sI + (k - 1) * piso + CHANF
                vv = 0.5 * min(1.0, max(0.0, (s - s0) / (piso - CHANF)))
            elif vert and sa > sI - 0.01 and i < n - 2:   # espelho: 0,5 embaixo, 0,8 em cima
                k = round((max(ya, yb) - y0) / esp); vv = 0.5 + 0.3 * min(1.0, max(0.0, (y - (y0 + (k - 1) * esp)) / (esp - CHANF)))
            elif not horiz and not vert:          # chanfro do bico: faixa clara do começo do piso
                vv = 0.0 if y < max(ya, yb) - 1e-4 else 0.02
            else:                                  # fundo e base
                vv = 0.82 + 0.17 * ((y - y0) % TILE) / TILE
            lp[uvl].uv = (u, vv)
    # laterais (perfil côncavo: triangula)
    for lado, vs in (("esq", esq), ("dir", dir_)):
        f = bm.faces.new(vs if lado == "dir" else list(reversed(vs)))
        for lp in f.loops:
            ii = vs.index(lp.vert); s, y = perf[ii]
            lp[uvl].uv = (s / TILE, 0.82 + 0.17 * min(1.0, (y - y0) / max(1e-3, nd * esp)))
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(f"escadaria_{eid}"); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(f"escadaria_{eid}", me); col.objects.link(ob); me.materials.append(mat)
    for p in me.polygons: p.use_smooth = False
    # grava no espaço do Unity
    me.calc_loop_triangles()
    vs, ns, uvs, tris = [], [], [], []
    uvd = me.uv_layers[0].data
    for lt in me.loop_triangles:
        b0 = len(vs)
        for li in reversed(lt.loops):
            w = me.vertices[me.loops[li].vertex_index].co; nn = lt.normal
            vs.append((w.x, w.z, w.y)); ns.append((nn.x, nn.z, nn.y)); uvs.append(tuple(uvd[li].uv))
        tris += [b0, b0 + 1, b0 + 2]
    with open(os.path.join(SAIDA, f"escadaria_{eid}.bytes"), "wb") as fh:
        fh.write(struct.pack("<ii", len(vs), len(tris)))
        for v in vs: fh.write(struct.pack("<3f", *v))
        for v in ns: fh.write(struct.pack("<3f", *v))
        for v in uvs: fh.write(struct.pack("<2f", *v))
        fh.write(struct.pack("<%di" % len(tris), *tris))
    log.append(f"{eid}: {nd} degraus, espelho {esp:.4f}, piso {piso:.3f}, largura {2*meia:.1f} m, {len(tris)//3} triângulos")
bpy.data.libraries.write(os.path.join(UNI, "Cenario", "blender_revisao", "escadarias_rua.blend"), set(col.objects) | {o.data for o in col.objects} | {mat}, fake_user=True)
print("\n".join(log))
