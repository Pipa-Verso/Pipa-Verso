PLANO_ARQ = "plano_quadras_praca_cheia.json"
# Casas novas (16/10/2026): monta no Blender aberto a prévia das quadras novas com as casas baixadas.
# - Chão de referência: Asfalto/Calçadas/Canteiros reais de tools/malha/unity/malha_viaria.bin (X = x, Y = z do Unity).
# - Variantes de cor: só a parede pintada de cada modelo é repintada (mantém luz/sujeira da textura);
#   imagens gravadas em cenarios/Casas/variantes (o Unity vai usar as mesmas).
# - Uma instância (Empty próprio) por casa, na posição/giro de plano_quadras.json.
import bpy, json, os, struct
import numpy as np
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
T = os.path.join(RAIZ, "tools", "casas_novas")
VAR_DIR = os.path.join(RAIZ, "cenarios", "Casas", "variantes")
os.makedirs(VAR_DIR, exist_ok=True)
PLANO = json.load(open(os.path.join(T, globals().get("PLANO_ARQ", "plano_quadras.json")), encoding="utf-8"))
MV = json.load(open(os.path.join(RAIZ, "tools", "malha", "unity", "malha_viaria.json"), encoding="utf-8"))
BIN = os.path.join(RAIZ, "tools", "malha", "unity", "malha_viaria.bin")

# paleta = cores das casas da Praça do Vento (tools/praca_vento/gerar_praca.py CORES_CASA); variante 0 = original
CORES = [None, "#e8836b", "#f2c14e", "#9cc9e6", "#b8d08d", "#e9a3a0"]
# material de parede por modelo e região da textura a repintar (fração da altura da imagem; None = imagem toda)
PAREDES = {"Vila_Casa1": [("Materiais.002", None)], "Vila_Casa2": [("Materiais.017", None)],
           "Vila_Casa3": [("parede_fachada", (0.5, 1.0))], "Praca_Casa1": [("Concrete", None)]}


def hex_rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32) ** 2.2


def textura_de(mat):
    for n in mat.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            for l in n.inputs['Base Color'].links:
                nd = l.from_node
                if nd.type == 'TEX_IMAGE': return n, nd
            return n, None
    return None, None


def repintar(img, cor, faixa, nome):
    w, h = img.size
    px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)
    r0, r1 = (0, h) if faixa is None else (int(h * faixa[0]), int(h * faixa[1]))
    reg = px[r0:r1, :, :3]
    lum = reg @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    m = max(float(lum.mean()), 1e-4)
    alvo = hex_rgb(cor)
    alvo_lum = float(alvo @ np.array([0.2126, 0.7152, 0.0722], np.float32))
    # mantém a variação de luz da textura em torno da luminância da cor nova
    px[r0:r1, :, :3] = np.clip(alvo[None, None, :] * (lum[..., None] / m) * min(1.0, 0.9 / max(alvo_lum, 1e-3)) * alvo_lum / max(alvo_lum, 1e-3), 0, 1)
    nova = bpy.data.images.get(nome) or bpy.data.images.new(nome, w, h, alpha=True)
    if tuple(nova.size) != (w, h): nova.scale(w, h)
    nova.pixels.foreach_set(px.ravel())
    nova.filepath_raw = os.path.join(VAR_DIR, nome + ".png"); nova.file_format = 'PNG'; nova.save()
    return nova


def variantes():
    bib = bpy.data.collections.get("BIB_variantes") or bpy.data.collections.new("BIB_variantes")
    if bib.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(bib)
    out = {}
    for modelo, paredes in PAREDES.items():
        mod = bpy.data.collections["MOD_" + modelo]; raiz = bpy.data.objects["CASA_" + modelo]
        mod.instance_offset = raiz.location.copy()
        out[(modelo, 0)] = mod
        for k in range(1, len(CORES)):
            nome = f"VAR_{modelo}_{k}"
            old = bpy.data.collections.get(nome)
            if old: bpy.data.batch_remove(list(old.objects) + [old])
            col = bpy.data.collections.new(nome); bib.children.link(col)
            col.instance_offset = raiz.location.copy()
            mapa = {}
            for o in [raiz] + list(raiz.children_recursive):
                c = o.copy(); col.objects.link(c); mapa[o] = c
            for o, c in mapa.items():
                if o.parent in mapa:
                    c.parent = mapa[o.parent]; c.matrix_parent_inverse = o.matrix_parent_inverse.copy()
            for mat_nome, faixa in paredes:
                base = bpy.data.materials[mat_nome]
                vm = bpy.data.materials.get(f"{mat_nome}_{modelo}_v{k}") or base.copy()
                vm.name = f"{mat_nome}_{modelo}_v{k}"
                bsdf, tex = textura_de(vm)
                if tex and tex.image:
                    orig = textura_de(base)[1].image
                    tex.image = repintar(orig, CORES[k], faixa, f"{modelo}_{mat_nome}_v{k}")
                elif bsdf:
                    bsdf.inputs['Base Color'].default_value = (*hex_rgb(CORES[k]), 1)
                for c in mapa.values():
                    if c.type != 'MESH': continue
                    for s in c.material_slots:
                        if s.material == base or (s.material and s.material.name == base.name):
                            s.link = 'OBJECT'; s.material = vm
            out[(modelo, k)] = col
        print(modelo, "variantes", len(CORES))
    return out


def chao():
    for n in ("Ref_Asfalto", "Ref_Calcadas", "Ref_Canteiros_centrais"):
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o)
    col = bpy.data.collections.get("Quadras_Ruas") or bpy.data.collections.new("Quadras_Ruas")
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    cores = {"Asfalto": (0.06, 0.06, 0.065, 1), "Calcadas": (0.55, 0.53, 0.5, 1), "Canteiros_centrais": (0.25, 0.4, 0.2, 1)}
    with open(BIN, "rb") as fh:
        for nome, cor in cores.items():
            info = MV["malhas"].get(nome)
            if not info: continue
            fh.seek(info["pos"]); nv, nt, npar = struct.unpack("<iii", fh.read(12))
            U = np.frombuffer(fh.read(nv * 12), np.float32).reshape(-1, 3, 3)[:nt]   # só o topo
            V = np.stack([U[..., 0], U[..., 2], U[..., 1]], -1)[:, ::-1, :]          # Unity -> Blender, desfaz o winding
            me = bpy.data.meshes.new("Ref_" + nome)
            me.from_pydata(V.reshape(-1, 3).tolist(), [], np.arange(len(V) * 3).reshape(-1, 3).tolist())
            me.validate(); bpy.ops.object.select_all(action='DESELECT')
            ob = bpy.data.objects.new("Ref_" + nome, me); col.objects.link(ob)
            m = bpy.data.materials.get("Ref_" + nome) or bpy.data.materials.new("Ref_" + nome)
            m.diffuse_color = cor; m.use_nodes = True
            m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = cor
            me.materials.append(m)
            print("chão", nome, len(V), "triângulos")


def lotes_e_casas(var):
    for n in ("Quadras_Casas_Novas", "Quadras_Lotes"):
        old = bpy.data.collections.get(n)
        if old: bpy.data.batch_remove(list(old.all_objects) + list(old.children_recursive) + [old])
    col = bpy.data.collections.new("Quadras_Casas_Novas"); bpy.context.scene.collection.children.link(col)
    # lotes: quintal (grama) onde não sobrou casa; os outros ficam como piso claro do lote
    colL = bpy.data.collections.new("Quadras_Lotes"); bpy.context.scene.collection.children.link(colL)
    vaz = set(PLANO["lotes_vazios"])
    for tipo, cor in (("usado", (0.7, 0.68, 0.62, 1)), ("vazio", (0.33, 0.5, 0.25, 1))):
        vs, fs = [], []
        for l in PLANO["lotes"]:
            if (l["i"] in vaz) != (tipo == "vazio"): continue
            (bx, by), f, w, d = l["c"], l["f"], l["w"], l["d"]; t = (-f[1], f[0]); b = len(vs)
            for a, s in ((1, 1), (1, -1), (-1, -1), (-1, 1)):
                vs.append((bx + f[0] * a * d / 2 + t[0] * s * w / 2, by + f[1] * a * d / 2 + t[1] * s * w / 2, 0.03))
            fs.append((b, b + 1, b + 2, b + 3))
        me = bpy.data.meshes.new("Lotes_" + tipo); me.from_pydata(vs, [], fs)
        m = bpy.data.materials.get("Lote_" + tipo) or bpy.data.materials.new("Lote_" + tipo)
        m.diffuse_color = cor; m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = cor
        me.materials.append(m); colL.objects.link(bpy.data.objects.new("Lotes_" + tipo, me))
    import math
    for j, c in enumerate(PLANO["casas"]):
        e = bpy.data.objects.new(f"QN_{j:03d}_{c['modelo']}_c{c['cor']}", None)
        e.instance_type = 'COLLECTION'
        e.instance_collection = var.get((c["modelo"], c["cor"])) or bpy.data.collections["MOD_" + c["modelo"]]
        e.location = (c["x"], c["y"], 0.03); e.rotation_euler = (0, 0, math.radians(c["yaw"]))
        e["lotes"] = c["lotes"]; e["grupo"] = c["grupo"]
        col.objects.link(e)
    print("casas", len(PLANO["casas"]))


def main():
    for m in ("Galpao", "Mecanica", "Loterica", "Predio1", "Praca_Casa2"):
        bpy.data.collections["MOD_" + m].instance_offset = bpy.data.objects["CASA_" + m].location.copy()
    var = variantes()
    chao()
    lotes_e_casas(var)
    # o catálogo e a biblioteca saem da tela (as instâncias continuam aparecendo)
    vl = bpy.context.view_layer.layer_collection
    for lc in vl.children:
        if lc.name.startswith("MOD_") or lc.name == "BIB_variantes": lc.exclude = True
    for o in [o for o in bpy.data.objects if o.name.startswith("REF_")]: o.hide_set(True); o.hide_render = True


main()
