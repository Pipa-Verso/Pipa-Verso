import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\praca_vento")
import praca_lib; importlib.reload(praca_lib)
veg = bpy.data.collections["Vegetacao"]
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.collection == veg: lc.hide_viewport = True
veg.hide_render = True
sc = bpy.context.scene; sc.render.resolution_x = 1200; sc.render.resolution_y = 800
print(praca_lib.foto("8_zoom_canteiro", (-95, -45, 200), (-95, -45, 0), orto=60.0))
veg.hide_render = False
for lc in bpy.context.view_layer.layer_collection.children:
    if lc.collection == veg: lc.hide_viewport = False
