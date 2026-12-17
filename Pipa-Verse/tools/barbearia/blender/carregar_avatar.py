# 20/10/2026 — põe no Blender (ao vivo) o avatar ATUAL do jogador (catálogo próprio + moletom/calça/bota exportados do Unity)
# na pose sentada aprovada, quadro a quadro (Mesh Cache .pc2), no referencial da cadeira. Esconde o avatar Genies antigo.
# Linha do tempo nova: quadros 0..239 = 2 ciclos da pose (ação 0..119).
import bpy, sys, os, struct, importlib, numpy as np
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity; importlib.reload(avatar_unity)
from mathutils import Matrix
PASTA = os.path.join(avatar_unity.DADOS, "pc2"); os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene
G = bpy.data.objects["Genies"]
av = avatar_unity.Avatar()
N = av.pq
poses = [av.pele(q) for q in range(N)]
col = bpy.data.collections.get("JogadorAtual") or bpy.data.collections.new("JogadorAtual")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
ref = bpy.data.objects.get("cena_ref") or bpy.data.objects.new("cena_ref", None)
if ref.name not in col.objects: col.objects.link(ref)
ref.matrix_world = G.matrix_world.copy()
CORES = {"pele": (0.55, 0.36, 0.25), "cabelo": (0.05, 0.04, 0.03), "roupa": (0.5, 0.5, 0.5)}
for i, m in enumerate(av.malhas):
    V0 = avatar_unity.u2b(poses[0][i])
    me = bpy.data.meshes.new("JA_" + m["nome"])
    T = m["T"][:, ::-1]                                          # Unity (mão esquerda) -> Blender: inverte a ordem
    me.from_pydata(V0.tolist(), [], T.tolist())
    for p in me.polygons: p.use_smooth = True
    if m["UV"] is not None:
        uv = me.uv_layers.new(name="UV"); lo = np.array([l.vertex_index for l in me.loops])
        uv.data.foreach_set("uv", m["UV"][lo].ravel())
    ob = bpy.data.objects.new("JA_%02d_%s_%s" % (i, m["papel"], m["nome"][-12:]), me)
    col.objects.link(ob); ob.parent = ref
    mat = bpy.data.materials.new("JA_" + m["mat"][:40]); mat.use_nodes = True
    c = m["cor"]; c = CORES.get(m["papel"], c) if m["papel"] in ("pele", "cabelo") else c
    if m["papel"] == "roupa" and min(c) > 0.9: c = (0.25, 0.25, 0.28)
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (c[0], c[1], c[2], 1)
    mat.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
    me.materials.append(mat)
    # cache de pontos: 2 ciclos (0..239)
    arq = os.path.join(PASTA, "JA_%02d.pc2" % i)
    with open(arq, "wb") as f:
        f.write(b"POINTCACHE2\0"); f.write(struct.pack("<iiffi", 1, len(V0), 0.0, 1.0, 2 * N))
        for k in range(2 * N): f.write(avatar_unity.u2b(poses[k % N][i]).astype("<f4").tobytes())
    mc = ob.modifiers.new("pose", 'MESH_CACHE'); mc.cache_format = 'PC2'; mc.filepath = arq
    mc.frame_start = 0; mc.play_mode = 'SCENE'; mc.forward_axis = 'POS_Y'; mc.up_axis = 'POS_Z'
# esconde o avatar antigo (Genies) e a capa antiga
for o in bpy.data.objects:
    if o.type == 'MESH' and o.parent == G or o.name.startswith("Toalha"): o.hide_set(True); o.hide_render = True
for t in G.animation_data.nla_tracks: t.mute = True
sc.frame_start, sc.frame_end = 0, 2 * N - 1
sc.frame_set(0)
print("avatar atual:", len(av.malhas), "malhas;", sum(len(m["V"]) for m in av.malhas), "vértices;", [m["papel"] for m in av.malhas])
