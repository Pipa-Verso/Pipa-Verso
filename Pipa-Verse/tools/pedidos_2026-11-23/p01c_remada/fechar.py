# P01c: fecha o Blender aberto por esta tarefa (arquivo já salvo), sem diálogo.
import bpy
def _sair():
    bpy.ops.wm.quit_blender()
    return None
bpy.app.timers.register(_sair, first_interval=1.0)
print("fechando")
