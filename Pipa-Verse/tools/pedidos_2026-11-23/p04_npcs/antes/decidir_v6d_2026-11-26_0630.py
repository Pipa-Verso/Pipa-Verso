# 26/11/2026 (P04 SOLA DO APOIO v6d): a v6d FICA ou SAI, depois do Play 12 (editor FECHADO, trava na mao, antes de soltar).
# Uso: python -I decidir_v6d.py <tag>     Sai com 0 = fica; 1 = nao fica (a fila desfaz o aplicador sozinha).
# Regra do coordenador (26/11 05:50): fica so se (1) nenhum NPC que estava DENTRO da regua com a v6d desligada ficar FORA com ela ligada, na
# Vila e no Campao; (2) o custo por quadro do ajuste dos pes (ProfilerRecorder: ligado - desligado) nao subir (tolerancia 0,05 ms);
# (3) os csv das duas condicoes existirem. Escreve o motivo, com nomes e numeros.
import sys, os, re, csv

AQUI = os.path.dirname(os.path.abspath(__file__)); M = os.path.join(AQUI, "..", "medidas"); TAG = sys.argv[1]


def le(nome):
    p = os.path.join(M, f"sola_apoio_{TAG}_{nome}.csv")
    if not os.path.exists(p):
        return None
    return {r["nome"]: r for r in csv.DictReader(open(p, encoding="utf-8"), delimiter=";")}


def custo(rot):
    p = os.path.join(M, f"custo_real_{TAG}_{rot}.txt")
    if not os.path.exists(p):
        return None
    m = re.search(r"A−C (-?[0-9]+[.,][0-9]+) ms", open(p, encoding="utf-8").read())
    return float(m.group(1).replace(",", ".")) if m else None


motivos, linhas = [], []
for lugar in ("vila", "campao"):
    a, d = le(lugar + "antes"), le(lugar + "agora")
    if a is None or d is None:
        motivos.append(f"falta o csv de {lugar} (antes ou agora)")
        continue
    piorou = [f"{n} ({a[n]['apoio_min_mm']}..{a[n]['apoio_max_mm']} -> {d[n]['apoio_min_mm']}..{d[n]['apoio_max_mm']} mm)" for n in a if n in d and a[n]["veredito"] == "dentro" and d[n]["veredito"] == "FORA"]
    melhorou = [n for n in a if n in d and a[n]["veredito"] == "FORA" and d[n]["veredito"] == "dentro"]
    da = sum(1 for r in a.values() if r["veredito"] == "dentro"); dd = sum(1 for r in d.values() if r["veredito"] == "dentro")
    linhas.append(f"{lugar}: dentro {da} de {len(a)} -> {dd} de {len(d)}; entraram na regua: {', '.join(melhorou) or 'ninguem'}; sairam: {'; '.join(piorou) or 'ninguem'}")
    if piorou:
        motivos.append(f"{lugar}: saiu da regua com a v6d ligada: " + "; ".join(piorou))
ca, cd = custo("antes"), custo("agora")
linhas.append(f"custo do ajuste dos pes por quadro (ligado - desligado): antes {ca} ms, agora {cd} ms")
if ca is None or cd is None:
    motivos.append("falta a medida do custo (antes ou agora)")
elif cd > ca + 0.05:
    motivos.append(f"o custo subiu: {ca} -> {cd} ms por quadro")
print(f"DECISAO v6d ({TAG}): " + " | ".join(linhas))
if motivos:
    print("  NAO FICA: " + " || ".join(motivos))
    sys.exit(1)
print("  FICA: ninguem saiu da regua e o custo nao subiu.")
