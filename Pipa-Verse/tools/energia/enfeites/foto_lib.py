# fotos do viewport do Blender da rede (sem mexer na janela do Eduardo além de enquadrar)
import bpy, math, os
from mathutils import Vector, Euler
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\fotos"
def area3d():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a
def foto(nome, alvo, dist, pitch, yaw, lente=50, w_=1600, h_=900, material=True):
    win, a = area3d(); sp = a.spaces.active; r3 = sp.region_3d
    sp.shading.type = 'MATERIAL' if material else 'SOLID'
    sp.overlay.show_overlays = False; sp.lens = lente; sp.clip_end = 5000
    r3.view_perspective = 'PERSP'; r3.view_location = Vector(alvo); r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(pitch), 0, math.radians(yaw))).to_quaternion()
    sc = bpy.context.scene; sc.render.resolution_x = w_; sc.render.resolution_y = h_
    sc.render.filepath = os.path.join(PASTA, nome + ".png")
    reg = next(r for r in a.regions if r.type == 'WINDOW')
    with bpy.context.temp_override(window=win, area=a, region=reg):
        bpy.ops.render.opengl(write_still=True, view_context=True)
    return sc.render.filepath
