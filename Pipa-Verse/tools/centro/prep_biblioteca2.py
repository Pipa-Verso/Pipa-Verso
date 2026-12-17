# Biblioteca 2: árvores dos assets (Elementos Cenario/Arvores) e móveis (Elementos Lojas) viram malhas únicas
# (transformações aplicadas, base em z=0, centradas em XY) dentro da coleção Biblioteca_ref (excluída da vista).
import bpy, os, bmesh
from mathutils import Vector, Matrix

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
bib = bpy.data.collections["Biblioteca_ref"]
w = bpy.context.window_manager.windows[0]
area = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]

def corrige_alfa(m):
    if not m or not m.use_nodes: return
    nt = m.node_tree; bs = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']
    if not bs: return
    bs = bs[0]
    tex = [n for n in nt.nodes if n.type == 'TEX_IMAGE' and n.image and any(l.to_socket.name == 'Base Color' for l in n.outputs['Color'].links)]
    if not tex or not bs.inputs['Alpha'].is_linked: return
    tex = tex[0]
    for l in list(bs.inputs['Alpha'].links): nt.links.remove(l)
    tex.image.alpha_mode = 'STRAIGHT'; nt.links.new(tex.outputs['Alpha'], bs.inputs['Alpha'])
    m.surface_render_method = 'DITHERED'; m.use_backface_culling = False

def importa_unico(caminho, nome, altura=None, centro_por=None):
    """Importa um GLB e funde tudo numa malha única com base em z=0. altura: escala para essa altura (m)."""
    if bpy.data.meshes.get(nome): return bpy.data.meshes[nome]
    antes = set(bpy.data.objects)
    with bpy.context.temp_override(window=w, area=area):
        bpy.ops.import_scene.gltf(filepath=caminho)
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    ms = [o for o in novos if o.type == 'MESH']
    bm = bmesh.new(); mats = []
    for o in ms:
        me = o.data.copy(); me.transform(o.matrix_world)
        # mapeia materiais para a lista comum
        idx = []
        for m in o.data.materials:
            corrige_alfa(m)
            if m not in mats: mats.append(m)
            idx.append(mats.index(m))
        for p in me.polygons:
            p.material_index = idx[p.material_index] if idx else 0
        bm.from_mesh(me); bpy.data.meshes.remove(me)
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    novo = bpy.data.meshes.new(nome); bm.to_mesh(novo); bm.free()
    for m in mats: novo.materials.append(m)
    vs = [v.co for v in novo.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    h = mx.z - mn.z
    s = (altura / h) if altura else 1.0
    if centro_por is not None:          # centro XY por material (ex.: tronco da árvore)
        pts = [v for v in vs if v.z < mn.z + 0.04 * h]          # pé do tronco
        c = Vector((sum(v.x for v in pts) / len(pts), sum(v.y for v in pts) / len(pts), mn.z))
    else:
        c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    novo.transform(Matrix.Scale(s, 4) @ Matrix.Translation(-c))
    novo.update()
    ob = bpy.data.objects.new("Ref_" + nome, novo); bib.objects.link(ob)
    d = (mx - mn) * s
    print(f"{nome:34s} tam {d.x:6.2f} {d.y:6.2f} {d.z:6.2f}  (h orig {h:.3f}, esc {s:.4f})  faces {len(novo.polygons)}  mats {[m.name for m in mats][:3]}")
    return novo

# ---- árvores (alturas: folhas 7 m, palmeira 9 m, copa 6,5 m)
A = os.path.join(RAIZ, "Elementos Cenario", "Arvores")
importa_unico(os.path.join(A, "arvore_tree1.glb"), "ArvGLB_folhas", 7.0, centro_por=1)
importa_unico(os.path.join(A, "palm_tree_png_realistic.glb"), "ArvGLB_palmeira", 9.0, centro_por=1)
importa_unico(os.path.join(A, "teste_arvore_2.glb"), "ArvGLB_copa", 6.5, centro_por=0)

# ---- móveis (altura real alvo em m; None = mantém se a escala já for de metros)
L = os.path.join(RAIZ, "Elementos Lojas")
MOVEIS = {
    "balcao": ("Loja de pipas/balcao da caixa registradora.glb", 1.05),
    "caixa_registradora": ("Loja de pipas/caixa registradora.glb", 0.32),
    "cesto_quadrado": ("Loja de pipas/cesto quadrado.glb", 0.45),
    "cesto_redondo": ("Loja de pipas/cesto redondo.glb", 0.5),
    "painel_perfurado": ("Loja de pipas/Painel perfurado de parede.glb", 1.4),
    "lampada": ("Loja de pipas/lampada 1.glb", 0.45),
    "lampada2": ("Loja de roupas/lampada 2.glb", 0.45),
    "radio": ("Loja de pipas/radio.glb", 0.22),
    "relogio": ("Loja de pipas/relogio.glb", 0.35),
    "ventilador": ("Loja de pipas/ventilador.glb", 1.3),
    "tesoura_grande": ("Loja de pipas/tesoura grande.glb", 0.05),
    "arara1": ("Loja de roupas/arara 1.glb", 1.6),
    "arara2": ("Loja de roupas/arara 2.glb", 1.6),
    "arara3": ("Loja de roupas/arara 3.glb", 1.6),
    "cabideiro_parede": ("Loja de roupas/Cabideiro de parede.glb", 0.5),
    "espelho": ("Loja de roupas/Espelho.glb", 1.8),
    "manequim": ("Loja de roupas/Manequim.glb", 1.8),
    "pilhas_roupas": ("Loja de roupas/Pilhas de roupas dobradas.glb", 0.35),
    "provador": ("Criados/provador.glb", 2.1),
    "expositor_chinelos": ("Criados/expositor_chinelos.glb", 1.6),
    "papel_seda": ("Criados/papel_seda.glb", 0.3),
    "varetas_bambu": ("Criados/varetas_bambu.glb", 1.2),
    "cones_linha": ("Criados/cones_linha.glb", 0.18),
    "banco_madeira1": ("banco de madeira 1.glb", 0.45),
    "banco_madeira2": ("banco de madeira 2.glb", 0.45),
    "engradado_madeira": ("engradado de madeira.glb", 0.3),
    "engradado_plastico": ("engradado de plastico.glb", 0.3),
    "filtro_barro": ("filtro de barro.glb", 0.55),
    "quadro_avisos": ("quadro de avisos.glb", 0.9),
    "quadro_negro": ("quadro negro.glb", 1.1),
}
for k, (f, h) in MOVEIS.items():
    try:
        importa_unico(os.path.join(L, f), "Movel_" + k, h)
    except Exception as ex:
        print("FALHOU", k, ex)
lc = bpy.context.view_layer.layer_collection.children.get("Biblioteca_ref")
if lc: lc.exclude = True
t = bpy.data.collections.get("Teste_arvores")
if t:
    for o in list(t.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(t)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)

# folhas/tronco da arvore_tree1 vinham como emissão (brilhavam): vira Principled
me = bpy.data.meshes["ArvGLB_folhas"]
for m in me.materials:
    nt = m.node_tree
    print(m.name, [(n.bl_idname) for n in nt.nodes])
    tex = [n for n in nt.nodes if n.bl_idname == "ShaderNodeTexImage"][0]
    img = tex.image
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
    nt.links.new(t.outputs[0], bs.inputs["Base Color"]); nt.links.new(bs.outputs[0], out.inputs[0])
    bs.inputs["Roughness"].default_value = 0.75
    if "Folhas" in m.name:
        bs.inputs["Subsurface Weight"].default_value = 0.0
    m.use_backface_culling = False
    print("  ->", m.name, img.name)
