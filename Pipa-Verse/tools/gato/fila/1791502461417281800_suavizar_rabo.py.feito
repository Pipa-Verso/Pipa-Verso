# Suaviza no tempo as curvas de rotação dos ossos do rabo da ação "sentar" (média 1-2-1, 3 passadas; primeiro e último quadros fixos).
import bpy
OSSOS = globals().get("OSSOS", ["rabo"])
ac = bpy.data.actions["sentar"]; cb = ac.layers[0].strips[0].channelbag(ac.slots[0])
n = 0
for fc in cb.fcurves:
    if not (any(fc.data_path.startswith(f'pose.bones["{b}') for b in OSSOS) and "rotation_quaternion" in fc.data_path): continue
    kp = fc.keyframe_points; v = [k.co[1] for k in kp]
    for _ in range(3):
        v = [v[0]] + [(v[i - 1] + 2 * v[i] + v[i + 1]) / 4 for i in range(1, len(v) - 1)] + [v[-1]]
    for k, x in zip(kp, v): k.co[1] = x; k.handle_left[1] = x; k.handle_right[1] = x
    fc.update(); n += 1
print("curvas suavizadas", n)
bpy.ops.wm.save_mainfile()
