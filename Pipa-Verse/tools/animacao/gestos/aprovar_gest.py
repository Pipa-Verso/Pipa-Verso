NOME='gesto_gesticular'
import bpy
NOME = globals().get('NOME', 'gesto_acenar')
a = bpy.data.actions[NOME]; c = a.copy(); c.name = NOME + '_APROVADA'; c.use_fake_user = True
bpy.ops.wm.save_mainfile()
print("salvo", c.name)
