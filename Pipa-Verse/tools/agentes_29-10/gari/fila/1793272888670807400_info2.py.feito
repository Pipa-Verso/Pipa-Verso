import bpy
v=bpy.data.objects['vassoura']; g=bpy.data.objects['Genies']
print("vassoura constraints",[(c.type,c.name,getattr(c,'target',None) and c.target.name,getattr(c,'subtarget',None),c.influence) for c in v.constraints])
print("vassoura dims",tuple(v.dimensions), "verts",len(v.data.vertices), "bbox", [tuple(round(x,3) for x in b) for b in v.bound_box][:8:7])
a=bpy.data.actions['vassouraAction.010']; print("fcurves", [f.data_path for f in a.fcurves][:12] if hasattr(a,'fcurves') else 'layered')
print("ossos mao", [b.name for b in g.data.bones if 'Hand' in b.name][:60])
print("ossos raiz", [b.name for b in g.data.bones if b.parent is None])
print("Genies constraints", [(pb.name,[c.type for c in pb.constraints]) for pb in g.pose.bones if pb.constraints][:20])
for n in ('varrer_ida','andar_vassoura','vassouraAction.010'):
    a=bpy.data.actions[n]; print(n, "slots",[s.identifier for s in a.slots])
