import bpy, shutil
a = bpy.data.actions["pedalar_sentado_bmx"]
old = bpy.data.actions.get("pedalar_sentado_bmx_APROVADA")
if old and old != a: bpy.data.actions.remove(old)
a.name = "pedalar_sentado_bmx_APROVADA"; a.use_fake_user = True; assert a.name == "pedalar_sentado_bmx_APROVADA"
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_sentado_bmx_aprovada_2026-10-06.blend"))
print("travado", a.name)
# materiais das BMX: o que cada um usa
for m in sorted({m for o in bpy.data.objects["BMX_Azul"].children if o.type == 'MESH' for m in o.data.materials if m}, key=lambda m: m.name):
    imgs = [n.image.name for n in (m.node_tree.nodes if m.use_nodes else []) if n.type == 'TEX_IMAGE' and n.image]
    bsdf = [n for n in (m.node_tree.nodes if m.use_nodes else []) if n.type == 'BSDF_PRINCIPLED']
    cor = tuple(round(c, 3) for c in bsdf[0].inputs["Base Color"].default_value) if bsdf else None
    print("material", m.name, "imagens", imgs, "cor", cor, "metal", round(bsdf[0].inputs["Metallic"].default_value, 2) if bsdf else None)
