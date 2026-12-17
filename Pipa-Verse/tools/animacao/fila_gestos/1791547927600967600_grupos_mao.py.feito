import bpy
corpo = bpy.data.objects['Default']; arm = bpy.data.objects['Genies']
g = [vg.name for vg in corpo.vertex_groups if 'RightHand' in vg.name]
print("grupos mão direita:", g)
cont = {n: 0 for n in g}; idx = {vg.index: vg.name for vg in corpo.vertex_groups}
for v in corpo.data.vertices:
    for e in v.groups:
        n = idx.get(e.group)
        if n in cont and e.weight > 0.5: cont[n] += 1
print({k: v for k, v in cont.items() if v})
b = arm.data.bones
for n in ('RightHandIndex1', 'RightHandIndex1Bind', 'RightHandIndex2Bind', 'RightHand', 'RightHandBind'):
    if n in b: print(n, "pai", b[n].parent.name if b[n].parent else None, "deform", b[n].use_deform, "comprimento", round(b[n].length, 4))
pb = arm.pose.bones
print("restrições nos dedos:", [(p.name, [c.type for c in p.constraints]) for p in pb if 'RightHand' in p.name and p.constraints][:10])
print("drivers:", len(arm.animation_data.drivers) if arm.animation_data else 0)
