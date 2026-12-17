ORDEM_BQ = [("bq_rebote", "REBOTE"), ("bq_roubo", "ROUBO DE BOLA")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
for o in ("Tabela", "Aro"):
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(True)      # defesa: o aro fica atrás do defensor, fora da cena
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; rv = area.spaces.active.region_3d
rv.view_distance = 5.0
