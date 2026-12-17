import bpy, re, collections
c = collections.Counter()
for o in bpy.data.collections["Ctx_Laje"].all_objects:
    c[re.sub(r"[\d\.]+$", "", o.name.split("_")[0] + "_" + (o.name.split("_")[1] if "_" in o.name else ""))] += 1
print(sorted(c.items(), key=lambda t: -t[1])[:60])
print([cc.name for cc in bpy.data.collections["Ctx_Laje"].children_recursive])
