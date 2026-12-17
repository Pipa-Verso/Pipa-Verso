# t17 rodada21 (16/11/2026) — PesNoChao.cs, edição mínima (2 trechos), só no IK relativo do andar_jogador. Quadro a quadro da prova da
# rodada 20 (rodada20/degraus/med_degrau_sobe.txt):
#  - degrau_sobe 18,8 mm: NÃO é a ponta na quina. É o pé E POUSANDO no alto, 20 cm depois da quina (t 1,167 s, s = +0,20 m), com a cápsula
#    acabando de subir (base 0,132 → 0,169): dentro 18,8 → 16,6 → 12,6 → 9,9 → 1,6 mm em 5 quadros — o piso do pé que pousa vinha do balanço
#    (~2 cm abaixo do piso do apoio) e o do apoio sobe suave (Lerp 18/s). Correção: no IK relativo o piso do pé APOIADO sobe na hora
#    (descer continua suave).
#  - 1º quadro (degrau_sobe pé D 10,7 mm em t 0,08 s; rampa 3,2–3,4 mm): o pé que sai do chão no 1º passo (apoio já < 0,5) ficava fora da
#    regra da rodada 20 → nos primeiros 0,35 s do IK relativo os DOIS pés nunca abaixo do piso absoluto (chão + sola medida).
# Uso: python aplicar_r21.py [testar] [--arq <PesNoChao.cs>]
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
arq = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs"
args = sys.argv[1:]
if "--arq" in args: i = args.index("--arq"); arq = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
T = [
("""                if (tRel < 0.35f) { if (apoioE >= 0.5f) pisoE = Mathf.Max(pisoE, chaoE + tornozeloE); if (apoioD >= 0.5f) pisoD = Mathf.Max(pisoD, chaoD + tornozeloD); }
""", """                if (tRel < 0.35f) { pisoE = Mathf.Max(pisoE, chaoE + tornozeloE); pisoD = Mathf.Max(pisoD, chaoD + tornozeloD); }   // r21: os dois pés
"""),
("""            float k = 1f - Mathf.Exp(-dt * 18f);
            chao = tem ? Mathf.Lerp(chao, y, k) : y;
""", """            float k = 1f - Mathf.Exp(-dt * 18f);
            // 16/11/2026 (t17 rodada21): IK relativo — o pé APOIADO sobe na hora (pousando no degrau o piso vinha do balanço ~2 cm abaixo e
            // subia a 18/s: o calcanhar entrava 18,8 → 1,6 mm nos 5 quadros do pouso); descer continua suave
            chao = tem ? (relQ && y > chao ? y : Mathf.Lerp(chao, y, k)) : y;
"""),
]
s = io.open(arq, encoding="utf-8", newline="").read()
crlf = "\r\n" in s
def n(x): return x.replace("\n", "\r\n") if crlf else x
falta = [i for i, (a, b) in enumerate(T) if s.count(n(a)) != 1]
ja = all(s.count(n(b)) == 1 for a, b in T)
if modo == "testar":
    print("JA_APLICADO" if ja else ("TEXTO_OK" if not falta else "TEXTO_MUDOU trechos %s" % falta)); sys.exit(0 if not falta and not ja else 3)
if ja: print("já aplicado"); sys.exit(0)
if falta: print("TEXTO_MUDOU trechos %s — nada feito" % falta); sys.exit(3)
for a, b in T: s = s.replace(n(a), n(b))
io.open(arq, "w", encoding="utf-8", newline="").write(s); print("PesNoChao.cs: %d trechos aplicados" % len(T))
