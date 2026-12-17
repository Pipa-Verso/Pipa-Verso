exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
print([a.name for a in bpy.data.actions if a.name.startswith('xl_') and 'APROVADA' in a.name and not a.name.endswith('_skate')])
print("twist keyed?", [b for b in P.keys() if 'Twist' in b][:30])
for nome in ('xl_andar_APROVADA',):
    if nome not in bpy.data.actions: print('sem', nome); continue
    med = medir_acao(nome, nome + '_skate'); print(nome, len(med)); tabela(med[:3] + med[-2:])
    json.dump(med, open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medidas/ref_xl_andar.json", "w"), default=str)
