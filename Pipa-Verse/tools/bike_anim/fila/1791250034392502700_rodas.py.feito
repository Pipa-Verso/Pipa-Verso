import bpy, math
# rodas: giram junto com o pedivela, 2 voltas por volta do pedivela (forceRatio do pacote); laço de 36 quadros emenda
RODAS = {"Rear_Wheel": (0.0, 0.399, 0.221), "Front_Wheel": (0.0, -0.486, 0.221)}
RELACAO = 2.0
def rodas(th, fr):
    for n, loc in RODAS.items():
        o = bpy.data.objects[n]
        if fr == 0 and o.animation_data: o.animation_data_clear()
        o.rotation_mode = 'XYZ'; o.location = loc; o.rotation_euler = (math.pi / 2 + RELACAO * th, 0.0, 0.0)
        o.keyframe_insert("rotation_euler", frame=fr)
        if o.animation_data and o.animation_data.action: o.animation_data.action.name = "roda_" + n; o.animation_data.action.use_fake_user = True

for i in range(37):
    rodas(2 * math.pi * i / 36, i)
bpy.context.scene.frame_set(0)
print('rodas ok')
