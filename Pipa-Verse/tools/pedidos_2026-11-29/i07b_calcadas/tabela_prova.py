# I07b — tabela ANTES x DEPOIS por lugar para o PROVA.txt (lê ../i07_calcada/mesmo_defeito_emendas.json, novos/relatorio.json,
# conferir_b.json, conferir_remendo.json).
import json, os, sys
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.stdout.reconfigure(encoding="utf-8")
antes = {r["objeto"].replace("ReeloCityBairros/", ""): r for r in json.load(open(os.path.join(AQUI, "..", "i07_calcada", "mesmo_defeito_emendas.json"), encoding="utf-8"))}
rel = json.load(open(os.path.join(AQUI, "novos", "relatorio.json"), encoding="utf-8"))
conf = json.load(open(os.path.join(AQUI, "conferir_b.json"), encoding="utf-8"))
print("LUGAR (dono [+ membros]) | ANTES: emenda m / fresta m² / sobreposição m² / degrau cm / ladrilho m | DEPOIS: peça m², material, ladrilho, "
      "Calcadas absorvida (tri) | conferência: buraco / camada dupla / coplanar / saliente / buraco fora (células de 10 cm)")
for nome, L in rel["lugares"].items():
    d = L["dono"]; a = antes.get(d)
    ant = "emenda %s / fresta %s / sobrep. %s / degrau %s cm / ladrilho %s m" % (a["emenda_m"], a["fresta_m2"], a["sobreposicao_m2"], a["degrau_cm_max"], a["ladrilho_m"]) if a else "(sem medida antes)"
    if "area_m2" in L:
        c = conf.get(nome, {})
        dep = "peça %.0f m², %s, ladrilho %.2f m, +%d tri da Calcadas, y %s" % (L["area_m2"], L["material"], 1 / L["uv_por_m"] if L["uv_por_m"] else 0, L["calcadas_absorvida_tri"], L["y"])
        cf = "%d / %d / %d / %d / %d" % (c.get("buraco", -1), c.get("camada_dupla", -1), c.get("coplanar", -1), c.get("saliente", -1), c.get("buraco_fora", -1))
        mem = (" + " + ", ".join(m.split("/")[-1] for m in L["membros"])) if L["membros"] else ""
        print("- %s (%s%s)\n    ANTES  %s\n    DEPOIS %s\n    CONF.  %s   caixa %s" % (nome, d, mem, ant, dep, cf, L["caixa"]))
    else:
        print("- %s (%s)\n    ANTES  %s\n    DEPOIS fresta fechada %.3f m² com %s triângulos novos; tirados sob peça: %s" % (
            nome, d, ant, L.get("fresta_m2", 0), L.get("tri_novos", 0), L.get("tri_tirados_sob_peca", 0)))
r = json.load(open(os.path.join(AQUI, "conferir_remendo.json"), encoding="utf-8"))
print("\nREMENDO (Preenchimento_frestas) sobre piso visível, mapa inteiro: ANTES coplanar %.2f m² / saliente %.2f m²  →  DEPOIS %.2f / %.2f" % (
    r["antes"]["coplanar_m2"], r["antes"]["saliente_m2"], r["depois"]["coplanar_m2"], r["depois"]["saliente_m2"]))
for k in ("x60 z60", "x200 z60", "x240 z100"):
    print("  %s: antes %s  depois %s" % (k, r["antes"]["por_20m"].get(k, [0, 0]), r["depois"]["por_20m"].get(k, [0, 0])))
print("  Calcadas: saem %s triângulos; Preenchimento: saem %s, %d vértices descem 2 cm sob o piso; lascas %s; remendo de borda incorporado %s" % (
    rel["calcadas_sai"], rel["preench_sai"], rel["preench_vertices_baixados"], rel.get("lascas_incorporadas"), rel.get("remendo_borda_incorporado")))
