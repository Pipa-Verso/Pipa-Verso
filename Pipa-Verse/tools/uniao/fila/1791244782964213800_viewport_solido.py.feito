# Viewport em SOLIDO antes de trocar malhas: com EEVEE (modo material) no viewport, trocar mesh.data derruba o Blender (VelocityModule, 05/10).
import bpy
n = 0
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for s_ in a.spaces:
                if s_.type == 'VIEW_3D': s_.shading.type = 'SOLID'; n += 1
            a.tag_redraw()
print("viewports em SOLIDO:", n)
