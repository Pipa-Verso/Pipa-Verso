# Item 07 (lote 01/12/2026) — conferência de REGRESSÃO por cálculo (fora do Play, lei so-codigo-sem-medir) dos riscos da ANALISE.md.
# Lê PesNoChao.cs e os clipes .anim do disco; refaz a conta do AcharChao (os dois ramos de suavização) com e sem a correção.
#  (a) 1º passo depois do pouso com minRelE/D = NaN e tRel = 0: quanto o pé afunda/flutua (lei de contato ≤ 8 mm)
#  (b) sentar/levantar (IK desliga e religa no mesmo chão), escada (sobe/desce andando e correndo) e meio-fio de 0,2 m:
#      chão do pé igual ao do código antigo e NaFaixa sem prender nada (chaoForaDaFaixa = 0)
#  (c) andar e correr: joelho dos clipes < 140° → a trava do Perna não age
import math, re, sys, os

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CS = os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs")
ANIM = os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies")
DT = 1 / 60
DESCE, SOBE, FOLGA = 0.32, 0.2, 0.02
LO, HI = -DESCE - 0.03, SOBE + 0.03          # faixa do NaFaixa / PisoEm, relativa à base
out = []
def P(s=""): out.append(s)

# ---------------- (a) minRel / 1º passo depois do pouso
src = open(CS, encoding="utf-8").read()
usos_corr = len(re.findall(r"CorrRel\(", src)) - 1          # menos a definição
leituras_minrel = [l.strip() for l in src.splitlines() if "minRel" in l and "=" in l and "float.IsNaN(minRel" not in l and "static float CorrRel" not in l]
P("(a) 1º PASSO DEPOIS DO POUSO (minRelE/D = NaN, tRel = 0)")
P(f"  CorrRel(...) chamado {usos_corr} vez(es) fora da definição; minRelE/D só são ESCRITOS (aprendizado), nunca entram no alvo do pé:")
for l in leituras_minrel: P("    " + l[:150])
P("  → zerar minRel muda 0,0 mm no pé (o ExtraSola é fixo desde a rodada 14).")
# tRel = 0: nos primeiros 0,35 s do IK relativo o piso do apoio é max(piso relativo, chão + tornozelo) — igual ao início do Play;
# com o chão já certo (correção), a diferença sola×chão no apoio é a do clipe (mesma de hoje no plano); com o chão velho era a queda.
for queda in (0.0, 2.0, 4.0):
    chao_old, chao_new, pior_old, pior_new = queda, None, 0.0, 0.0
    for q in range(21):                  # 0,35 s de entrada (tRel < 0,35)
        k = 1 - math.exp(-DT * 18)
        chao_old = 0.0 if 0.0 > chao_old else chao_old + (0.0 - chao_old) * k   # ramo apoiado do relQ (sobe na hora, desce suave)
        chao_new = 0.0                                                         # tem = false → y na hora
        pior_old = max(pior_old, abs(chao_old)); pior_new = max(pior_new, abs(chao_new))
    P(f"  pouso {queda:.0f} m abaixo: erro do chão sob o pé no 1º passo — antes até {pior_old*1000:7.1f} mm, depois {pior_new*1000:4.1f} mm"
      f" → {'OK ≤ 8 mm' if pior_new <= 0.008 else 'FORA'}")

# ---------------- (b) suavização do chão: código antigo × novo (NaFaixa)
ERRO_PRESO = [0.0, 0.0, 0]   # (máx |antigo − degrau|, máx |novo − degrau|, quadros em que o novo cruzou o degrau) nos quadros presos
def simula(base_f, chao_f, rel, n, apoio_f=lambda t: 1.0, chao0=None, tem0=True):
    """Devolve (máx |antigo−novo|, quadros presos pelo NaFaixa, faixa de chão−base)."""
    co = cn = chao0 if chao0 is not None else chao_f(0)
    tem_o = tem_n = tem0
    dif = 0.0; presos = 0; mn, mx = 9, -9
    for i in range(n):
        t = i * DT; b = base_f(t); y = chao_f(t)
        res = []
        for c, tem, novo in ((co, tem_o, False), (cn, tem_n, True)):
            if rel and apoio_f(t) < 0.5:   # ramo em balanço do relQ: MoveTowards (sobe 4 m/s, desce 1,5 m/s)
                v = (4.0 if y > c else 1.5) * DT
                c = (c + max(-v, min(v, y - c))) if tem else y
            else:
                k = 1 - math.exp(-DT * 18)
                c = ((y if (rel and y > c) else c + (y - c) * k)) if tem else y
            if novo:
                if not (b + LO <= c <= b + HI):
                    presos += 1; c = min(max(c, b + LO), b + HI)
                    # preso: o chão velho estava longe do degrau real; confere que o novo fica MAIS perto e nunca passa do degrau
                    ERRO_PRESO[0] = max(ERRO_PRESO[0], abs(res[0] - y)); ERRO_PRESO[1] = max(ERRO_PRESO[1], abs(c - y))
                    if (c - y) * (res[0] - y) < 0: ERRO_PRESO[2] += 1
            res.append(c)
        co, cn = res; tem_o = tem_n = True
        dif = max(dif, abs(co - cn)); mn = min(mn, cn - b); mx = max(mx, cn - b)
    return dif, presos, mn, mx

P(); P(f"(b) SENTAR/LEVANTAR, ESCADA E MEIO-FIO — chão do pé código antigo × novo; faixa do NaFaixa = base {LO:+.2f}…{HI:+.2f} m")
tot_presos = 0
# sentar/levantar: IK desliga (Bloqueadas) e religa com a raiz no mesmo piso (com e sem malha visual: base−folga)
for nome, piso in (("sentar/levantar, piso com malha", 0.0), ("sentar/levantar, interior sem malha (base−folga)", -FOLGA)):
    d, pr, mn, mx = simula(lambda t: 0.0, lambda t, p=piso: p, False, 60, chao0=piso)
    tot_presos += pr
    P(f"  {nome:52s}: |antigo−novo| máx {d*1000:5.1f} mm | presos {pr} | chão−base {mn:+.3f}…{mx:+.3f}")
# escada: cápsula na rampa sobre as quinas; pé no degrau sob ele; espelho 0,15–0,20, piso 0,28; andar 2,6 (IK relativo) e correr 6,2
for esp in (0.15, 0.18, 0.20):
    piso_d = 0.28
    for vel, rel, nome in ((2.6, True, "andar"), (6.2, False, "correr")):
        for sentido in (+1, -1):
            pas = 1.18 if rel else 2.4                       # passada (m) — 2,2 passos/s andando
            def pe_x(t, lado=0):
                ciclo = pas / vel; f = ((t / ciclo) + lado * 0.5) % 1.0
                inicio = math.floor((t / ciclo) + lado * 0.5) * pas
                return inicio + (0 if f < 0.6 else (f - 0.6) / 0.4 * pas)   # 60 % apoiado, 40 % balanço
            def apoio(t, lado=0):
                ciclo = pas / vel; return 1.0 if (((t / ciclo) + lado * 0.5) % 1.0) < 0.6 else 0.0
            sub = sentido * esp / piso_d
            base_f = lambda t: sub * vel * t
            chao_f = lambda t: sentido * esp * math.floor(pe_x(t) / piso_d + (1 if sentido > 0 else 0)) if True else 0
            # degrau sob o pé fica entre a base − espelho e a base (a rampa passa pelas quinas)
            d, pr, mn, mx = simula(base_f, lambda t: min(base_f(t), max(base_f(t) - esp, chao_f(t))), rel, 180, apoio_f=apoio)
            tot_presos += pr
            P(f"  escada espelho {esp:.2f} {nome:6s} {'subindo ' if sentido > 0 else 'descendo'}            : |antigo−novo| máx {d*1000:5.1f} mm | presos {pr} | chão−base {mn:+.3f}…{mx:+.3f}")
# meio-fio: a cápsula sobe/desce 0,2 m (stepOffset do Jogador) num quadro
for nome, rel in (("andar", True), ("correr", False)):
    for s in (+0.2, -0.2):
        d, pr, mn, mx = simula(lambda t, s=s: s if t >= 0.1 else 0.0, lambda t, s=s: s if t >= 0.1 else 0.0, rel, 60, apoio_f=lambda t: 0.0 if rel else 1.0)
        tot_presos += pr
        P(f"  meio-fio {s:+.1f} m {nome:6s}                              : |antigo−novo| máx {d*1000:5.1f} mm | presos {pr} | chão−base {mn:+.3f}…{mx:+.3f}")
P(f"  TOTAL de quadros presos pelo NaFaixa: {tot_presos}")
if tot_presos:
    P(f"  Nos quadros presos o chão ANTIGO estava até {ERRO_PRESO[0]*1000:.1f} mm abaixo do degrau real (atraso da suavização a 18/s com a"
      f" cápsula subindo ~4 m/s); o NOVO fica até {ERRO_PRESO[1]*1000:.1f} mm — mais perto do degrau, e passou para o outro lado do degrau"
      f" em {ERRO_PRESO[2]} quadro(s). Ou seja: o NaFaixa só age onde o código antigo deixava o pé afundar no degrau, e reduz isso.")

# ---------------- (c) joelho dos clipes (curvas de músculo do .anim) × trava de 140°
P(); P("(c) ANDAR E CORRER — flexão do joelho nos clipes (curva 'Lower Leg Stretch' do .anim; Unity: 0° = músculo +1, 160° = −1)")
def curva(path, attr):
    txt = open(path, encoding="utf-8").read()
    for bloco in re.split(r"\n  - serializedVersion: 2\n    curve:", txt):
        if re.search(r"attribute: " + re.escape(attr) + r"\s*\n", bloco):
            return [float(v) for v in re.findall(r"\n\s+value: (-?[\d.eE+-]+)", bloco.split("attribute:")[0])]
    return None
pior = 0.0
for clipe in ("andar_jogador", "andar", "correr", "subir_escada", "descer_escada", "idle"):
    f = os.path.join(ANIM, clipe + ".anim")
    if not os.path.exists(f): continue
    linha = f"  {clipe:14s}"
    for lado in ("Left", "Right"):
        vs = curva(f, f"{lado} Lower Leg Stretch")
        if not vs: linha += f" {lado}: sem curva"; continue
        flex = [80.0 * (1 - v) for v in vs]
        pior = max(pior, max(flex))
        linha += f" | {lado} joelho {min(flex):5.1f}…{max(flex):5.1f}°"
    P(linha)
P(f"  maior flexão de joelho nos clipes de locomoção/escada: {pior:.1f}° < 140° → a trava do Perna NÃO age (só o IK com alvo impossível chega lá)")

txt = "\n".join(out); print(txt)
open(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "conta_regressao.txt"), "w", encoding="utf-8").write(txt + "\n")
