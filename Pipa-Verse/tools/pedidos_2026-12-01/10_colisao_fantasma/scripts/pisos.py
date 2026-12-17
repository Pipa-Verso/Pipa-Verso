import sys, base; base.carregar(sys.argv[1]); from base import *
for gid, g in GO.items():
    if g["nome"] in ("Preenchimento_frestas","Calcadas","Asfalto","Calcada_externa","Calcada_interna","Calcada_externa.001","Calcada_interna.001","Piso_quarteiroes") or g["nome"].startswith("Calcada_saida"):
        tid = GO2TR.get(gid); cols=[c for c in COL if c["go"]==gid]
        print(g["nome"], "| ativo", g["ativo"], "| caminho", caminho(tid))
        print("   MF:", nome_malha(MF.get(gid)), "| MR en", MR.get(gid))
        for c in cols: print("   COL", c["cls"], "en", c["en"], "mesh", nome_malha(c.get("mesh")))
