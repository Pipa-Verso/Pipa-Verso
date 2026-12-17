# [19/10/2026] Blender (fila_predios): foto de cada prédio limpo (cenarios/Casas/Predios/limpos) em vista 3/4, com um boneco
# de 1,80 m (cilindro laranja) ao pé, para conferir escala e se sobrou só o prédio. EEVEE 480 px. Saída: fotos_limpos/<nome>.png.
import bpy, os, glob, math
from mathutils import Vector
L = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios\reais"
F = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro\fotos_reais"; os.makedirs(F, exist_ok=True)
PROG = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro\progresso_fotos.txt"
open(PROG, "w").write("")
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"; sc.render.resolution_x = sc.render.resolution_y = 480; sc.render.film_transparent = False
sc.render.image_settings.file_format = "PNG"
import sys
SO = globals().get("SO_UM")
for a in sorted(glob.glob(os.path.join(L, "*.glb"))):
    if SO and SO not in a: continue
    nome = os.path.splitext(os.path.basename(a))[0]
    bpy.data.batch_remove(list(bpy.data.objects)); bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.ops.import_scene.gltf(filepath=a); bpy.context.view_layer.update()
    ms = [o for o in bpy.data.objects if o.type == "MESH"]
    cs = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
    tam = mx - mn; r = max(tam.length, 2.5)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.25, depth=1.8, location=(mn.x - 1.0, mn.y - 1.0, mn.z + 0.9))
    bon = bpy.context.object; mat = bpy.data.materials.new("boneco"); mat.diffuse_color = (1, 0.4, 0, 1); bon.data.materials.append(mat)
    c = (mn + mx) / 2
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 35
    d = Vector((-0.55, -1.0, 0.35)).normalized() * r * 1.05
    cam.location = c + d; cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.clip_end = r * 10
    sol = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN")); sol.data.energy = 4; sol.rotation_euler = (0.8, 0.2, 0.6); sc.collection.objects.link(sol)
    if sc.world is None: sc.world = bpy.data.worlds.new("w")
    sc.world.color = (0.6, 0.65, 0.7)
    win = bpy.context.window_manager.windows[0]; area = next(a for a in win.screen.areas if a.type == "VIEW_3D")
    reg = next(r for r in area.regions if r.type == "WINDOW"); sp = area.spaces.active
    sp.region_3d.view_perspective = "CAMERA"; sp.shading.type = "SOLID"; sp.shading.color_type = "TEXTURE"; sp.shading.light = "STUDIO"; sp.overlay.show_overlays = False; sp.clip_end = r * 10
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=False, view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(F, nome + ".png"))
    open(PROG, "a").write(f"{nome} {tam.x:.1f}x{tam.y:.1f}x{tam.z:.1f}\n")
open(PROG, "a").write("FIM\n")
