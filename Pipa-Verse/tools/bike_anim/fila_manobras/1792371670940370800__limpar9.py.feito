import bpy
NOVE = ["hop_tailwhip", "tailwhip_360", "footjam", "footjam_tailwhip", "whiplash", "decade", "can_can", "x_up", "toboggan"]
ap = []
for a in list(bpy.data.actions):
    n = a.name
    if n.endswith("_APROVADA"): continue
    for m in NOVE:
        b = "bmx_" + m
        if n == b or n == b + "_bike" or n.startswith(b + "_peca_") or n.startswith(b + "_guidao_"):
            ap.append(n); bpy.data.actions.remove(a); break
print("apagadas:", len(ap), ap)
sobras = [a.name for a in bpy.data.actions if a.name.startswith("bmx_") and not a.name.endswith("_APROVADA")]
print("bmx_ não aprovadas que sobraram:", sobras)
print("colecoes:", [c.name for c in bpy.data.collections])
apr = sorted(a.name for a in bpy.data.actions if a.name.startswith("bmx_") and a.name.endswith("_APROVADA") and "_bike" not in a.name and "_peca_" not in a.name and "_guidao_" not in a.name)
print("CORPO APROVADAS:", len(apr), apr)
bpy.ops.wm.save_mainfile(); print("salvo")
