import bpy, sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova")
from ln_base import srgb
m = bpy.data.materials["LN_Laje_telhado"]; c = srgb("9d9382")
m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*c, 1); m.diffuse_color = (*c, 1)
