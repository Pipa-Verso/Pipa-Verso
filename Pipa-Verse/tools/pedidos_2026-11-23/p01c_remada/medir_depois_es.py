NOMES = ("xl_remar_entra", "xl_remar_sai")
# P01c: mede as ações novas (v2) em todos os quadros e compara com a original (maior mudança por osso, tremor, laço). Só lê.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
PA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medidas/"
for nome in globals().get("NOMES", ("xl_remar",)):
    med = medir_acao(nome + "_v2", nome + "_v2_skate"); ant = json.load(open(PA + f"antes_{nome}.json"))
    json.dump(med, open(PA + f"depois_{nome}.json", "w"), default=str)
    print("=====", nome + "_v2", len(med), "q"); tabela(med)
    print("TREMOR depois", tremor(med)[:6]); print("TREMOR antes ", [tuple(x) for x in tremor(ant)[:6]])
    a, b = med[0]['pos'], med[-1]['pos']; print("laço: maior diferença primeiro×último (mm)", round(max((Vector(a[o]) - Vector(b[o])).length for o in a) * 1000, 2))
    mud = {o: max(((Vector(m['pos'][o]) - Vector(n['pos'][o])).length, m['q']) for m, n in zip(med, ant)) for o in OSSOS_T}
    print("maior mudança de posição por osso (mm, quadro):", {o: (round(v[0] * 1000, 1), v[1]) for o, v in mud.items()})
    for k in ("Right_quadril_abd", "Right_quadril_flex", "Right_quadril_rot", "Right_joelho_flex", "Right_joelho_rot", "Right_tornozelo", "Left_joelho_flex", "Left_tornozelo", "Left_joelho_rot"):
        va = [m['bio'][k] for m in ant]; vd = [m['bio'][k] for m in med]
        print(f"  {k}: antes {min(va)}…{max(va)}  depois {min(vd)}…{max(vd)}  maior diferença {max(abs(x - y) for x, y in zip(va, vd)):.1f}°")
    print("  torção máx antes", max(max(abs(v) for v in m['tor'].values()) for m in ant), "depois", max(max(abs(v) for v in m['tor'].values()) for m in med))
    print("  pior folga pernas depois", min(min(m['pe_pe_mm'], m['perna_perna_mm']) for m in med), "mm | antes", min(min(m['pe_pe_mm'], m['perna_perna_mm']) for m in ant))
