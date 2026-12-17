# Casas novas v2 (17/10/2026): exporta cada modelo-base com as peças JUNTADAS por material (uma malha por material,
# em vez de centenas de pecinhas: 34 mil renderers → poucos por casa) e uma versão de longe (_LOD1, ~20% dos triângulos).
# Trabalha em CÓPIAS temporárias: o catálogo/prévia aprovados no Blender não mudam.
import bpy, os, bmesh

R = r"D:\Pipa Verse\Pipa-Verse"
DEST = os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "CasasNovas")
MODELOS = ["Vila_Casa1", "Vila_Casa2", "Vila_Casa3", "Galpao", "Loterica", "Mecanica", "Predio1", "Praca_Casa1", "Praca_Casa2"]
LOD1 = 0.2
cena = bpy.context.scene
tmp = bpy.data.collections.get("TMP_export") or bpy.data.collections.new("TMP_export")
if tmp.name not in cena.collection.children: cena.collection.children.link(tmp)


def copia_juntada(modelo):
    """Uma malha por material, já em espaço do Empty-raiz (escala real), com o pé no (0,0,0)."""
    raiz = bpy.data.objects["CASA_" + modelo]
    dg = bpy.context.evaluated_depsgraph_get()
    por_mat = {}
    for o in raiz.children_recursive:
        if o.type != 'MESH': continue
        me = o.evaluated_get(dg).to_mesh()
        mats = [s.material for s in o.material_slots]
        Mo = o.matrix_world            # o Empty-raiz está em (0,0,0) com a escala real: isto já é o espaço final
        for idx, m in enumerate(mats or [None]):
            bm = bmesh.new(); bm.from_mesh(me)
            fora = [f for f in bm.faces if f.material_index != idx]
            bmesh.ops.delete(bm, geom=fora, context='FACES')
            if not bm.faces: bm.free(); continue
            bm.transform(Mo)
            for f in bm.faces: f.material_index = 0
            chave = m.name if m else "_sem"
            dst = por_mat.setdefault(chave, (bmesh.new(), m))[0]
            tmpme = bpy.data.meshes.new("_t"); bm.to_mesh(tmpme); bm.free()
            dst.from_mesh(tmpme); bpy.data.meshes.remove(tmpme)
        o.evaluated_get(dg).to_mesh_clear()
    raizc = bpy.data.objects.new(modelo, None); tmp.objects.link(raizc)
    obs = [raizc]
    for chave, (bm, m) in por_mat.items():
        me = bpy.data.meshes.new(f"{modelo}_{chave}"); bm.to_mesh(me); bm.free()
        if m: me.materials.append(m)
        ob = bpy.data.objects.new(f"{modelo}_{chave}", me); tmp.objects.link(ob); ob.parent = raizc; obs.append(ob)
    return raizc, obs


def exportar(obs, caminho):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=caminho, use_selection=True, export_apply=True, export_format="GLB", export_yup=True,
                              export_image_format="AUTO", export_lights=False, export_cameras=False)


lcs = {lc.name: lc for lc in bpy.context.view_layer.layer_collection.children}
for m in MODELOS:
    lc = lcs["MOD_" + m]; lc.exclude = False; bpy.context.view_layer.update()
    raiz = bpy.data.objects["CASA_" + m]; loc = raiz.location.copy(); raiz.location = (0, 0, 0); bpy.context.view_layer.update()
    raizc, obs = copia_juntada(m)
    raiz.location = loc; lc.exclude = True; bpy.context.view_layer.update()
    n0 = sum(len(o.data.polygons) for o in obs if o.type == 'MESH')
    exportar(obs, os.path.join(DEST, m + ".glb"))
    # versão de longe: dizimar cada malha juntada
    for o in obs:
        if o.type != 'MESH' or len(o.data.polygons) < 200: continue
        md = o.modifiers.new("lod", 'DECIMATE'); md.ratio = LOD1
    exportar(obs, os.path.join(DEST, m + "_LOD1.glb"))
    print(m, "malhas", len(obs) - 1, "faces", n0, "->", round(os.path.getsize(os.path.join(DEST, m + ".glb")) / 1e6, 1), "MB",
          "| LOD1", round(os.path.getsize(os.path.join(DEST, m + "_LOD1.glb")) / 1e6, 1), "MB")
    bpy.data.batch_remove([o for o in obs] + [o.data for o in obs if o.type == 'MESH'])
