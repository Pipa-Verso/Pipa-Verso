ORDEM_BQ = [("bq_finta_arremesso", "FINTA DE ARREMESSO"), ("bq_passe_cima", "PASSE POR CIMA"), ("bq_passe_uma_mao", "PASSE DE UMA MÃO"), ("bq_pedir_bola", "PEDIR A BOLA")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
for o in ("Tabela", "Aro"):
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(True)
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; area.spaces.active.region_3d.view_distance = 4.6
