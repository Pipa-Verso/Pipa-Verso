# 1C (11/11/2026): confere o export novo (24 pipas-modelo + quadrada A/C) contra o do 1B e o relatorio de antes das correções.
import json, sys
R = "D:/Pipa Verse/Pipa-Verse"; C = R + "/tools/pipas_3varetas/1C"
novo = json.load(open(C + "/glb_modelos_ref_1C.json", encoding="utf-8")); v1b = json.load(open(C + "/antes/glb_modelos_ref_1B.json", encoding="utf-8"))
rel = json.load(open(R + "/cenarios/pipa_realista/modelos_ref/export/relatorio.json", encoding="utf-8"))
antes = json.load(open(R + "/tools/pipas_3varetas/1B/relatorio_antes.json", encoding="utf-8"))
Q24 = "Raia_estrela_laranja Raia_raios_rosa Raia_faixas_azul Raia_chevron Raia_cruz_azul Raia_estrela_roxa Plastico_rosa_preto Plastico_azul Plastico_amarelo_preto Plastico_verde_preto Plastico_rosa Plastico_amarelo Plastico_laranja Plastico_preto_laranja Plastico_azul_escuro Plastico_azul_laranja Andorinha Andorinha_arco_iris Cobra Libelula Passaro Patang Peixe_delta Sereia".split()
prob = 0
print(f"{'pipa':24s} {'partes':34s} {'LOD0':>7s} {'LOD1':>7s} {'LOD2':>6s} ossos cad | antes(LOD0, partes)        | =1B")
for n in Q24:
    p = rel[n]["partes"]; linha = []; ig = True
    for k in range(3):
        g = novo[f"{n}_LOD{k}.glb"]; esp = set(p) - ({"Linha"} if k == 2 else set())
        if set(g["malhas"]) != esp: print("  !! malhas", n, k, sorted(g["malhas"]), sorted(esp)); prob += 1
        if g["tri"] != rel[n]["tris"][f"LOD{k}"]: print("  !! tri x relatorio", n, k, g["tri"], rel[n]["tris"][f"LOD{k}"]); prob += 1
        if "Cauda" not in g["malhas"] or not g["raiz"] or g["cadeias"] < 1 or g["ossos"] < 3: print("  !! cauda/ossos", n, k, g["ossos"], g["cadeias"]); prob += 1
        o = v1b.get(f"{n}_LOD{k}.glb"); ig &= o is not None and o["malhas"] == g["malhas"] and o["ossos"] == g["ossos"]
    g0 = novo[f"{n}_LOD0.glb"]; a = antes.get(n, {})
    print(f"{n:24s} {','.join(sorted(p)):34s} {g0['tri']:7d} {novo[n+'_LOD1.glb']['tri']:7d} {novo[n+'_LOD2.glb']['tri']:6d} {g0['ossos']:5d} {g0['cadeias']:3d} | {a.get('tris',{}).get('LOD0','-'):>7} {','.join(sorted(a.get('partes',[]))):18s} | {'sim' if ig else 'NÃO'}")
print("problemas:", prob, "| pipas no relatorio:", len(rel))
q = json.load(open(C + "/glb_export_quadrada_1C.json", encoding="utf-8")); q1 = json.load(open(C + "/antes/glb_export_quadrada_1B.json", encoding="utf-8"))
for f, g in q.items():
    o = q1.get(f, {}); print(f"{f:34s} {g['tri']:7d} tri  {sorted(g['malhas'])}  mats={len(g['mats'])}  =1B: {'sim' if o.get('malhas') == g['malhas'] else 'NÃO'}")
