# -*- coding: utf-8 -*-
# T26 b31 — leitura da rodada b28 (25/11 07:33–07:37, NÃO PASSOU). SÓ LEITURA; grava DIAGNOSTICO_b28_numeros.txt aqui.
#   python diagnostico_b28.py [caminho do b28_log.txt]
# Responde: (1) a medida da pele rodou? (2) os ALTOS por motivo (raio usado x pele real) — é o quadro da b25? (3) refaz, com os campos
# gravados por osso, as portas do MedirPele (CaudaFisica com o patch) e diz quantos ossos passariam com a vez (orçamento) funcionando.
import re, sys, io, os
from collections import Counter
AQUI = os.path.dirname(os.path.abspath(__file__))
LOG = sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "..", "..", "rodada_b28_resultados", "b28_log.txt")
R = re.compile(r"^\s*(?P<caso>\S+) b28 ALTO (?P<osso>c\d+_\d+) p=\((?P<p>[^)]*)\) pele a (?P<pele>-?\d+) mm; osso a (?P<osso_mm>-?\d+) mm do apoio \(n y (?P<ny>-?[\d.]+)\); "
               r"raio usado (?P<uso>-?\d+) medido (?P<med>-?\d+) largo (?P<largo>-?\d+) fino (?P<fino>-?\d+); (?P<raio>\w+)/(?P<ori>[^;]+); cabe=(?P<cabe>\w) levanta=(?P<lev>\w) bloq=(?P<bloq>-?[\d.]+)s semApoio=(?P<sem>-?[\d.]+)s")
SAI = []


def L(s=""):
    SAI.append(s); print(s)


def dist(v):
    v = sorted(v)
    if not v: return "sem valor"
    q = lambda f: v[min(len(v) - 1, int(f * len(v)))]
    return "n=%d mín %.0f / p25 %.0f / mediana %.0f / p75 %.0f / máx %.0f" % (len(v), v[0], q(.25), q(.5), q(.75), v[-1])


A = []; nao = 0; pouso = []; resumo = []
for ln in io.open(LOG, encoding="utf-8", errors="replace"):
    ln = ln.rstrip("\r\n")
    if ln.startswith("RESUMO") or ln.startswith("VEREDITO"): resumo.append(ln)
    m = re.match(r"^\s*(\S+) b28 pouso: (\d+) ossos com apoio .*?, (\d+) deles .*?, (\d+) altos; (\d+) pendurados", ln)
    if m: pouso.append((m.group(1), int(m.group(2)), int(m.group(3)), int(m.group(4)), int(m.group(5))))
    if " b28 ALTO " not in ln: continue
    m = R.match(ln)
    if not m: nao += 1; continue
    d = m.groupdict()
    for k in ("pele", "osso_mm", "ny", "uso", "med", "largo", "fino", "bloq"): d[k] = float(d[k])
    d["real"] = d["osso_mm"] - d["pele"]            # quanto a pele do osso desce abaixo dele (mm), medida no pouso
    d["parede"] = d["ny"] <= 0.5                    # o apoio achado é parede (raio contra a normal em que o osso deita), não chão
    d["passa"] = d["cabe"] == "s" and d["lev"] == "n" and d["ori"].startswith("deit")
    A.append(d)
L("T26 b31 — leitura da rodada b28 (%s)" % os.path.normpath(LOG))
for r in resumo: L("  " + r[:400])
tA = sum(p[1] for p in pouso); tOk = sum(p[2] for p in pouso); tAlto = sum(p[3] for p in pouso); tPend = sum(p[4] for p in pouso)
L("casos com linha de pouso: %d; ossos com apoio %d, a <= 8 mm %d, altos %d, pendurados %d; linhas ALTO lidas %d (não casaram: %d)" % (len(pouso), tA, tOk, tAlto, tPend, len(A), nao))
L("")
L("1. A MEDIDA DA PELE RODOU?")
L("   'medido' nas %d linhas ALTO: %s  -> raio medido = 0 em TODOS: MedirPele nunca gravou um raio." % (len(A), dict(Counter(int(d["med"]) for d in A))))
L("   Portas do MedirPele (CaudaFisica_com_b28_como_rodou.cs:478–480) refeitas com os campos gravados por osso:")
L("     porta 1  apOk (campo 'cabe')         : passam %d de %d" % (sum(1 for d in A if d["cabe"] == "s"), len(A)))
L("     porta 2  não avisando levantar        : passam %d" % sum(1 for d in A if d["lev"] == "n"))
L("     porta 3  orientação deitada aplicada  : passam %d" % sum(1 for d in A if d["ori"].startswith("deit")))
L("     as três juntas                        : %d de %d ALTOS  (os outros %d: %s)" % (sum(1 for d in A if d["passa"]), len(A), sum(1 for d in A if not d["passa"]),
      dict(Counter("%s/%s cabe=%s levanta=%s" % (d["raio"], d["ori"], d["cabe"], d["lev"]) for d in A if not d["passa"]))))
L("     porta 4  mesmo plano (nAplic·apN > 0,97): não gravada; nAplic é a normal do apoio do quadro anterior, parado é a mesma")
L("     porta 5  osso com vértices            : todo osso listado tem folga medida = tem vértices")
L("     porta 6  'parado já medido'           : só vale com raio medido > 0 — nunca foi")
L("     porta 7  vez no quadro (orçamento > 0): NUNCA — linha 580: a atribuição 'orcamento = MED_POR_QUADRO;' ficou DEPOIS do '//' do")
L("              comentário da mesma linha; o campo (linha 149) fica 0 para sempre e a linha 482 ('if (orcamento <= 0) continue;') pula todos.")
L("   => com a porta 7 consertada, %d dos %d ALTOS passam todas as portas que o log permite conferir." % (sum(1 for d in A if d["passa"]), len(A)))
L("")
L("2. OS ALTOS POR MOTIVO (raio usado x pele real do osso)")
for nome, g in (("FINO fixo (deitado, raio fino do b19)", [d for d in A if d["raio"] == "FINO"]), ("LARGO com orientação deitada", [d for d in A if d["raio"] == "LARGO" and d["ori"].startswith("deit")]),
                ("LARGO de pé (sem lugar: quina/pé de parede)", [d for d in A if d["raio"] == "LARGO" and not d["ori"].startswith("deit")])):
    L("  %s: %d ossos" % (nome, len(g)))
    if not g: continue
    L("     raio usado ........ %s" % dist([d["uso"] for d in g])); L("     pele real do osso . %s" % dist([d["real"] for d in g]))
    L("     osso ao apoio ..... %s" % dist([d["osso_mm"] for d in g])); L("     pele ao cenário ... %s" % dist([d["pele"] for d in g]))
    L("     osso − raio usado . %s" % dist([d["osso_mm"] - d["uso"] for d in g]))
    L("     cabe %s | levanta %s | bloq > 0: %d | apoio é PAREDE (n y <= 0,5): %d" % (dict(Counter(d["cabe"] for d in g)), dict(Counter(d["lev"] for d in g)), sum(1 for d in g if d["bloq"] > 0), sum(1 for d in g if d["parede"])))
L("  comparação com a b25 (b28_fita/DIAGNOSTICO_numeros.txt): lá LARGO SOBRE PLANO rUso mediana 172 e DEITADO ALTO rUso mediana 61 x pele real 25.")
L("  raio usado == largo em %d; == fino fixo em %d; outro valor em %d de %d  -> nenhum raio saiu da medida da pele." % (
  sum(1 for d in A if abs(d["uso"] - d["largo"]) <= 1), sum(1 for d in A if abs(d["uso"] - d["fino"]) <= 1 and abs(d["uso"] - d["largo"]) > 1),
  sum(1 for d in A if abs(d["uso"] - d["fino"]) > 1 and abs(d["uso"] - d["largo"]) > 1), len(A)))
o = [d for d in A if abs(d["uso"] - d["fino"]) > 1 and abs(d["uso"] - d["largo"]) > 1]
if o: L("     'outro valor' = raio fino rígido (finoR, o do 1º osso ou sem vizinho): osso %s; raio %s" % (dict(Counter(d["osso"] for d in o).most_common(4)), dist([d["uso"] for d in o])))
L("")
L("3. O QUE A MEDIDA DARIA (conta com os campos do log; aproximação: usa a pele dos vértices em que o osso pesa MAIS, o jogo usa > 1%)")
P = [d for d in A if d["passa"]]
prev = [min(d["largo"], max(5.0, d["real"] + 4.0)) for d in P]
L("   ossos que passam as portas: %d; raio de hoje %s" % (len(P), dist([d["uso"] for d in P])))
L("   raio medido previsto (pele real + 4 mm): %s" % dist(prev))
L("   descida prevista do osso (osso ao apoio − raio previsto): %s" % dist([d["osso_mm"] - r for d, r in zip(P, prev)]))
ch = [d for d in P if not d["parede"]]; pa = [d for d in P if d["parede"]]
L("   deles, apoio no CHÃO: %d; apoio em PAREDE (fita pendurada encostada, n y <= 0,5): %d" % (len(ch), len(pa)))
L("   previsão do critério (se todo osso que passa as portas assentar a <= 8 mm): %d + %d = %d de %d com apoio = %.1f%% (pede 95%%)" % (tOk, len(P), tOk + len(P), tA, 100.0 * (tOk + len(P)) / max(1, tA)))
L("   ficam altos de qualquer jeito: %d ossos sem lugar/avisando levantar (raio do b19) = %.1f%% dos com apoio" % (len(A) - len(P), 100.0 * (len(A) - len(P)) / max(1, tA)))
L("   por caso (altos que passam as portas / altos): %s" % " ".join("%s %d/%d" % (c, sum(1 for d in A if d["caso"] == c and d["passa"]), n) for c, n in Counter(d["caso"] for d in A).items()))
L("")
L("4. OS %d OSSOS QUE NÃO PASSAM AS PORTAS, OSSO A OSSO (motivo físico pelos campos do log e a regra do b31 para cada um)" % (len(A) - len(P)))
ALC = 203.0   # alcance do raio de apoio do jogo: largo (173) + 20 + 10 mm (CaudaFisica com o patch, consulta 1 do Chao)
grupos = Counter(); G = {}
for d in A:
    if d["passa"]: continue
    if d["parede"]: g = "PAREDE"; mot = "apoio só em parede (n y %.2f), pendurado: fora da conta A" % d["ny"]; regra = "conta B: só assenta se a fita encostar na parede"
    elif d["osso_mm"] > ALC: g = "NO AR"; mot = "osso a %.0f mm do piso, ALÉM do alcance do raio de apoio (%.0f): sem apoio há %ss; raio largo; a corrente o segura/joga para cima" % (d["osso_mm"], ALC, d["sem"]); regra = "sem o salto de 13 cm (medida não cai mais com aviso do vizinho) o osso cai até o alcance e vira osso com apoio"
    elif d["raio"] == "LARGO" and abs(d["uso"] - d["largo"]) <= 1: g = "SEM LUGAR (largo)"; mot = "osso a %.0f mm do piso = raio largo; a caixa de 'cabe' do b19 (altura = 2 x fino rígido) não coube" % d["osso_mm"]; regra = "caixa rente ao apoio (48 mm de altura); se ainda não couber: face ao lado por 4 raios, deita e mede pele x piso e x face"
    else: g = "SEM LUGAR (acabou de perder o fino)"; mot = "osso a %.0f mm no raio fino fixo %.0f, bloqueio de 0,5 s recém-armado (caixa não coube)" % (d["osso_mm"], d["uso"]); regra = "idem: caixa rente; raio medido %.0f mm (pele real %.0f + 4)" % (max(5.0, d["real"] + 4), d["real"])
    d["grupo"] = g; grupos[g] += 1
    L("   %-9s %s p=(%s) pele a %3.0f mm | %s -> b31: %s" % (d["caso"], d["osso"], d["p"], d["pele"], mot, regra))
L("   grupos: %s" % dict(grupos))
L("   O que o log NÃO diz: qual obstáculo fez a caixa do b19 não caber nos 'SEM LUGAR' (o teste não grava o colisor da caixa).")
L("")
L("5. PREVISÃO DO CRITÉRIO COM A REGRA DO b31 — as duas contas lado a lado")
nPar = sum(1 for d in A if d["parede"]); nAr = grupos["NO AR"]; nSL = grupos["SEM LUGAR (largo)"] + grupos["SEM LUGAR (acabou de perder o fino)"]
L("   base: %d ossos com apoio na conta da b28; %d a <= 8 mm; %d altos = %d que passam as portas (%d chão + %d parede) + %d no ar + %d sem lugar + %d parede sem porta" % (
  tA, tOk, len(A), len(P), len(ch), len(pa), nAr, nSL, nPar - len(pa)))
L("   conta A (a do VEREDITO, superfície EMBAIXO): tira os %d de parede -> %d ossos (supondo que nenhum dos %d já assentados é de parede: o log não lista os assentados)" % (nPar, tA - nPar, tOk))
L("   conta B (a da b28, com os de parede): %d ossos" % tA)
L("   %-66s %-22s %s" % ("cenário", "conta A", "conta B"))
def lin(nome, okA, okB):
    tAa = tA - nPar
    L("   %-66s %3d/%d = %5.1f%% %-5s %3d/%d = %5.1f%% %s" % (nome, okA, tAa, 100.0 * okA / tAa, "PASSA" if okA >= 0.95 * tAa else "não", okB, tA, 100.0 * okB / tA, "PASSA" if okB >= 0.95 * tA else "não"))
lin("1. só a vez consertada (b31 de 07:45): portas que passam assentam", tOk + len(ch), tOk + len(P))
lin("2. + sem lugar resolvidos (caixa rente / face ao lado)", tOk + len(ch) + nSL, tOk + len(P) + nSL)
lin("3. + ossos no ar descem (sem o salto) = regra completa do b31", tOk + len(ch) + nSL + nAr, tOk + len(P) + nSL + nAr)
lin("4. regra completa, mas os de parede NÃO encostam", tOk + len(ch) + nSL + nAr, tOk + len(ch) + nSL + nAr)
lin("5. regra completa, mas os no ar continuam no ar", tOk + len(ch) + nSL, tOk + len(P) + nSL)
L("   Leitura: a conta A só passa (>= 95%%) se os %d ossos NO AR descerem (cenário 3: 100%%; cenário 5: %.1f%%). Eles estão a 208–296 mm do piso," % (nAr, 100.0 * (tOk + len(ch) + nSL) / (tA - nPar)))
L("   acima do raio largo (173): não é apoio, é a corrente pulando. No b28 cada volta fino->largo (aviso de vizinho, bloqueio de 0,5 s) joga o osso")
L("   13 cm para cima em 1 quadro; o b31 tira as duas causas (a medida não cai com o aviso; sem lugar não volta ao largo). A conta B só passa se,")
L("   além disso, os %d ossos pendurados encostados em parede assentarem nela (cenário 3 x 4): por isso o veredito usa a conta A." % nPar)
L("   NADA disto foi simulado: é a conta com os campos gravados; o que cada osso faz depois de descer só o Unity mostra.")
L("")
L("6. OS 3–4 mm DENTRO (c00_05 de w3_Mdesc e w1_M-45) COM A REGRA DO b31")
PELE = 4.0
for caso in ("w3_Mdesc", "w1_M-45"):
    pen = None; dist_v = None; fo = None
    for ln in io.open(LOG, encoding="utf-8", errors="replace"):
        m = re.match(r"^\s*%s: cauda na MALHA DESENHADA (\d+) mm: \S+ vértice \(([^)]*)\) a ([\d,\.]+) m do osso (c\d+_\d+)" % re.escape(caso), ln)
        if m: dist_v = (m.group(2), m.group(3), m.group(4), float(m.group(1)))
        m = re.match(r"^\s*%s: .*fim corpo \d+ / cauda (\d+) / linha.*corpo \d+ / cauda (\d+) mm" % re.escape(caso), ln)
        if m: pen = (float(m.group(1)), float(m.group(2)))
        m = re.match(r"^\s*%s: folga no pouso por trecho \(mm\): (.*)$" % re.escape(caso), ln)
        if m: fo = m.group(1).split()
    if not pen or not dist_v: L("   %s: linhas não achadas no log" % caso); continue
    pior = max(pen) + 0.5   # o log arredonda para mm inteiro: + 0,5 mm (o RESUMO dá 4,3 / 3,3 mm no pior caso)
    L("   %s: vértice (%s) a %s m do osso %s; dentro %g mm no colisor / %g mm na malha; trecho 5 com folga %s mm (assentado, tem apoio embaixo)" % (caso, dist_v[0], dist_v[1], dist_v[2], pen[0], pen[1], fo[5] if fo else "?"))
    L("      conta do MedirPele: altura do vértice sobre o plano do apoio = −%.1f mm (pior, com o arredondamento) -> falta %.1f + %.0f (pele) = %.1f mm" % (pior, pior, PELE, pior + PELE))
    L("      a) todos os ossos que pesam nesse vértice medidos no mesmo quadro (cada um sobe %.1f mm): vértice a −%.1f + %.1f = +%.1f mm em 1 medida" % (pior + PELE, pior, pior + PELE, PELE))
    for p_ in (0.5, 0.25):
        h = -pior; n_ = 0; passos = []
        while h < 0 and n_ < 20: h += p_ * (PELE - h); n_ += 1; passos.append("%+.1f" % h)
        L("      b) só o %s sobe, com peso %.2f no vértice (o dono do vértice entre até 4 ossos pesa >= 0,25): %s mm -> fora (>= 0) em %d medida(s); tende a +%.0f" % (dist_v[2], p_, " -> ".join(passos), n_, PELE))
L("   Vale com ou sem lugar: no b31 todo osso com apoio ao alcance confere a pele; sem as condições do raio medido ele não desce, mas é")
L("   EMPURRADO para fora pelo que falta (porta 'só conferido/empurrado'). O vértice entra na medida do c00_05: o teste o atribui a esse osso")
L("   pelos pesos ('pesos sim'), logo o peso é > 1%. Limite: 1 quadro de atraso e no máximo 6 ossos medidos por quadro por cauda.")
io.open(os.path.join(AQUI, "DIAGNOSTICO_b28_numeros.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(SAI) + "\n")
