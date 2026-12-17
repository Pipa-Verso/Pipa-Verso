import bpy, json
arm = bpy.data.objects["Genies"]; me = bpy.data.objects["Default"]
out = {}
out["grupos"] = [g.name for g in me.vertex_groups]
out["hier"] = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones if any(k in b.name for k in ("Arm","Hand","Spine","Shoulder","Neck","Head"))}
out["constr"] = {pb.name: [(c.type, getattr(c,'subtarget',''), round(getattr(c,'influence',0),3)) for c in pb.constraints] for pb in arm.pose.bones if pb.constraints}
out["drivers"] = [d.data_path for d in (arm.animation_data.drivers if arm.animation_data else [])][:40]
out["arm_mw"] = [list(r) for r in arm.matrix_world]
out["acao"] = arm.animation_data.action.name if arm.animation_data and arm.animation_data.action else None
a = bpy.data.actions["empinar_lados_APROVADA"]; out["empinar_range"] = list(a.frame_range)
a = bpy.data.actions["recolher_pipa_APROVADA"]; out["recolher_range"] = list(a.frame_range)
out["fps"] = bpy.context.scene.render.fps
bpy.ops.import_scene.fbx(filepath=r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\modelos\novo\Resources\Pipa\Carretel_Novo.fbx")
out["fbx"] = [(o.name, o.type, [round(x,4) for x in o.dimensions], [list(map(lambda v: round(v,4), r)) for r in o.matrix_world], o.parent.name if o.parent else None) for o in bpy.context.selected_objects]
json.dump(out, open(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t04_jogabilidade\conferencia\inspecao2.json","w",encoding="utf-8"), ensure_ascii=False, indent=1)
bpy.ops.wm.quit_blender()
