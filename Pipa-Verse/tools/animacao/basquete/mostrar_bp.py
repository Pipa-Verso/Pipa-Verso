ORDEM_BQ = [("bq_base_atacante", "BASE DE ATAQUE"), ("bq_parada_brusca", "PARADA BRUSCA")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
for o in ("Tabela", "Aro"):
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(True)
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; area.spaces.active.region_3d.view_distance = 4.6
