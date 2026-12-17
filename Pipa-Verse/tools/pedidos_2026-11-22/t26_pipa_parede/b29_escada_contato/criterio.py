# -*- coding: utf-8 -*-
# T26 b29 — critério do CONTATO IMPOSTO na escada de mão, lido do log do teste (linhas "B29;...", contato.py).
#   python criterio.py <b29_log.txt> <id da escada>
# Por caso (topoA, topoB, meioA, meioB) e por fase (com caixas / sem caixas), juntando as duas caudas (L laço, F fita):
#   ENCOSTOU  = algum ponto/osso da cauda ficou a <= 50 mm da MALHA DESENHADA da escada (ou, com as caixas ligadas, de uma caixa)
#   mm        = maior penetração medida na malha desenhada da escada, ou no colisor do jogo quando o colisor batido é a escada/caixa
# Caso que não encostou SEM caixas = "SEM CONTATO" (não entra no veredito; nunca PASSA).
# Veredito:  CAIXA NÃO RESOLVE (topo|meio)  com caixas ainda entra > 0 mm em algum caso que encostou           -> código 1
#            ESCADA PROTEGE                 sem caixas entra > 0 mm e com caixas 0 mm                            -> código 0
#            SEM DEFEITO OBSERVADO          encostou e nem sem caixas entra                                      -> código 0
#            SEM PROVA / SEM CONTATO        teste incompleto, sem caixas carregadas, ou nenhum caso encostou     -> código 2
import sys, io, re

ENCOSTA_MM = 50


def ler(arq, escada):
    linhas = io.open(arq, encoding="utf-8", errors="replace").read().splitlines()
    dados = []; fim = any(l.strip().startswith("B29 FIM") for l in linhas); inc = [l.strip() for l in linhas if "B29 INCOMPLETO" in l or "TESTE NÃO INICIADO" in l]
    for l in linhas:
        l = l.strip()
        if not l.startswith("B29;"): continue
        s = l.split(";", 18)
        if len(s) < 19: continue
        try:
            d = dict(fase=s[1], id=s[2], lugar=s[3], modo=s[4], cauda=s[5], caixas=int(s[6]), dmalha=float(s[7]), dcaixa=float(s[8]), t=s[9],
                     colmax=float(s[10]), colfim=float(s[11]), vismax=float(s[12]), visfim=float(s[13]), ini=int(s[14]), pontos=int(s[15]), raiz=s[16], pmin=s[17], resto=s[18])
        except ValueError: continue
        col_hit = d["resto"].split(" | ")[0]
        d["col_escada"] = d["colmax"] if (("EscadaMao_%s" % escada) in col_hit or "T26_ColisorEscada" in col_hit) else 0.0
        d["mm"] = max(d["vismax"], d["col_escada"])
        d["perto"] = min(d["dmalha"], d["dcaixa"]) if d["fase"] == "com" else d["dmalha"]
        dados.append(d)
    return dados, fim, inc


def main():
    if len(sys.argv) < 3: print("uso: python criterio.py <b29_log.txt> <id da escada>"); return 2
    arq, escada = sys.argv[1], sys.argv[2]
    try: dados, fim, inc = ler(arq, escada)
    except IOError as e: print("CRITÉRIO b29: SEM PROVA — não li %s (%s)" % (arq, e)); return 2
    print("log %s: %d linhas B29 (pipas medidas), fim das duas fases: %s" % (arq, len(dados), "sim" if fim else "NÃO"))
    for l in inc: print("  " + l[:300])
    casos = ["topoA", "topoB", "meioA", "meioB"]; res = {}
    print("  caso    | COM caixas: encostou? perto(mm) malha/colisor(mm) | SEM caixas: encostou? perto(mm) malha/colisor(mm) | por cauda")
    for c in casos:
        linha = {}; det = []
        for fase in ("com", "sem"):
            ds = [d for d in dados if d["fase"] == fase and d["lugar"] + d["modo"] == c]
            if not ds: linha[fase] = None; continue
            perto = min(d["perto"] for d in ds); mm = max(d["mm"] for d in ds)
            # a penetração só conta da cauda que encostou (a que não chegou perto não prova nada)
            enc = [d for d in ds if d["perto"] <= ENCOSTA_MM or d["mm"] > 0]
            linha[fase] = dict(encostou=bool(enc), perto=perto, mm=mm, vis=max(d["vismax"] for d in ds), col=max(d["col_escada"] for d in ds),
                               caixas=max(d["caixas"] for d in ds), ini=sum(d["ini"] for d in ds))
            for d in ds: det.append("%s %s: perto %.0f mm (malha %.0f, caixa %.0f) malha %.0f/fim %.0f mm colisor %.0f/fim %.0f mm%s" % (
                fase, d["cauda"], d["perto"], d["dmalha"], d["dcaixa"], d["vismax"], d["visfim"], d["colmax"], d["colfim"], (" [%d pontos nasceram DENTRO de colisor]" % d["ini"]) if d["ini"] else ""))
        res[c] = linha

        def txt(x):
            if x is None: return "não medido"
            return "%s perto %4.0f  malha %3.0f / colisor %3.0f" % ("SIM" if x["encostou"] else "NÃO", x["perto"], x["vis"], x["col"])
        print("  %-7s | %s | %s" % (c, txt(linha["com"]), txt(linha["sem"])))
        for t in det: print("            " + t[:260])
    if not fim or not dados:
        print("CRITÉRIO b29: SEM PROVA — o teste não chegou ao fim das duas fases (%d pipas medidas)" % len(dados)); return 2
    if not any(x["com"] and x["com"]["caixas"] > 0 for x in res.values()):
        print("CRITÉRIO b29: SEM PROVA — nenhuma caixa T26_ColisorEscada ligada na escada %s na fase 'com' (setor sem as caixas?)" % escada); return 2
    if any(x[f] and x[f]["ini"] for x in res.values() for f in ("com", "sem")):
        print("  ATENÇÃO: há pontos de cauda que nasceram dentro de colisor (ver por cauda): a penetração desses casos pode ser da imposição, não da física")
    validos = [c for c in casos if res[c]["sem"] and res[c]["sem"]["encostou"] and res[c]["com"]]
    sem_contato = [c for c in casos if c not in validos]
    if sem_contato: print("  SEM CONTATO (não entram no veredito): " + ", ".join(sem_contato))
    if not validos:
        print("CRITÉRIO b29: SEM CONTATO — em nenhum dos 4 casos a cauda chegou a %d mm da malha da escada sem as caixas: nada provado" % ENCOSTA_MM); return 2
    falha = [c for c in validos if res[c]["com"]["mm"] > 0]
    entra_sem = [c for c in validos if res[c]["sem"]["mm"] > 0]
    quadro = "; ".join("%s com %.0f mm × sem %.0f mm" % (c, res[c]["com"]["mm"], res[c]["sem"]["mm"]) for c in validos)
    if falha:
        onde = sorted(set("topo" if c.startswith("topo") else "meio" for c in falha))
        print("CRITÉRIO b29: CAIXA NÃO RESOLVE (%s) — com as caixas ainda entra em %s | %s" % (" e ".join(onde), ", ".join("%s %.0f mm" % (c, res[c]["com"]["mm"]) for c in falha), quadro)); return 1
    if entra_sem:
        print("CRITÉRIO b29: ESCADA PROTEGE — sem caixas entra em %s e com caixas 0 mm | %s" % (", ".join("%s %.0f mm" % (c, res[c]["sem"]["mm"]) for c in entra_sem), quadro)); return 0
    print("CRITÉRIO b29: SEM DEFEITO OBSERVADO — a cauda encostou em %d caso(s) e nem sem as caixas entra | %s" % (len(validos), quadro)); return 0


if __name__ == "__main__":
    sys.exit(main())
