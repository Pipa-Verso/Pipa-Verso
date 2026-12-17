import bpy
d = bpy.path.abspath("//") + "fauna_brasileira_antes_boca_sim_2026-10-11.blend"
o = bpy.data.objects["Object_308"]
with bpy.data.libraries.load(d, link=False) as (src, dst):
    dst.meshes = [o.data.name]
mb = dst.meshes[0]; print("malha backup", mb.name, len(mb.vertices), len(o.data.vertices))
# grupos do backup estão na malha? não — ficam no objeto. carrega o objeto também
with bpy.data.libraries.load(d, link=False) as (src, dst2):
    dst2.objects = ["Object_308"]
ob = dst2.objects[0]; print("obj backup", ob.name, len(ob.vertex_groups))
nomes = [g.name for g in ob.vertex_groups]
for g in o.vertex_groups: g.remove(list(range(len(o.data.vertices))))
dif = 0
for v in ob.data.vertices:
    for g in v.groups:
        o.vertex_groups[nomes[g.group]].add([v.index], g.weight, 'REPLACE')
# confere
for v, vb in zip(o.data.vertices, ob.data.vertices):
    a = sorted((o.vertex_groups[g.group].name, round(g.weight, 5)) for g in v.groups if g.weight > 0)
    b = sorted((nomes[g.group], round(g.weight, 5)) for g in vb.groups if g.weight > 0)
    if a != b: dif += 1
print("vertices diferentes do backup:", dif)
me2 = ob.data; bpy.data.objects.remove(ob); bpy.data.meshes.remove(me2)
if mb.users == 0: bpy.data.meshes.remove(mb)
