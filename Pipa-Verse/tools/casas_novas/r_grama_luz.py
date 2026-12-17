# luz de dia realista: céu HDRI (kloofendal, CC0) + sol forte com sombra; EEVEE com AO
import bpy, os, math
R = r"D:\Pipa Verse\Pipa-Verse"
cena = bpy.context.scene; w = cena.world; nt = w.node_tree; nt.nodes.clear()
env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(os.path.join(R, "Texturas gratuitas", "ceu", "kloofendal_48d_partly_cloudy_puresky.jpg"), check_existing=True)
bg = nt.nodes.new('ShaderNodeBackground'); bg.inputs[1].default_value = 0.8; out = nt.nodes.new('ShaderNodeOutputWorld')
nt.links.new(env.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], out.inputs[0])
sol = cena.objects["Sol"]; sol.data.energy = 3.5; sol.data.angle = math.radians(1.5); sol.rotation_euler = (math.radians(45), 0, math.radians(35))
sol.data.color = (1.0, 0.96, 0.9)
cena.view_settings.view_transform = 'AgX'; cena.view_settings.look = 'AgX - Base Contrast'
for o in bpy.data.objects:
    if o.type == 'LIGHT' and o.name != "Sol": print("luz extra", o.name)
