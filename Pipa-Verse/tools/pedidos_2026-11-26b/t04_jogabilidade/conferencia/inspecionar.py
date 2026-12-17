import bpy, json, sys
out = {"objetos": [], "acoes": [a.name for a in bpy.data.actions]}
for o in bpy.data.objects:
    d = {"nome": o.name, "tipo": o.type, "pai": o.parent.name if o.parent else None}
    if o.type == 'ARMATURE': d["ossos"] = [b.name for b in o.data.bones]
    if o.type == 'MESH':
        d["verts"] = len(o.data.vertices); d["mods"] = [(m.type, getattr(m, 'object', None) and m.object.name) for m in o.modifiers]
    out["objetos"].append(d)
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t04_jogabilidade\conferencia\inspecao.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
bpy.ops.wm.quit_blender()
