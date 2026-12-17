ORDEM_BQ = [("bq_passe_peito", "PASSE DE PEITO (corrigido)"), ("bq_passe_quicado", "PASSE QUICADO"), ("bq_receber", "RECEBER A BOLA"), ("bq_pegar_do_chao", "PEGAR DO CHÃO")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\mostrar_todas_bq.py", encoding="utf-8").read())
for o in ("Tabela", "Aro"):
    if bpy.data.objects.get(o): bpy.data.objects[o].hide_set(True)
w = bpy.context.window_manager.windows[0]; area = [ar for ar in w.screen.areas if ar.type == 'VIEW_3D'][0]; area.spaces.active.region_3d.view_distance = 5.0
