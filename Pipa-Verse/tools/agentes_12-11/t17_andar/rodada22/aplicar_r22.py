# t17 rodada22 (16/11/2026) — PesNoChao.cs:
#  1. DESFAZ os 2 trechos da rodada 21 (o "pé apoiado sobe na hora" piorou o degrau_sobe 18,8 → 36,8 mm; o "2 pés" não mudou o 1º quadro).
#  2. Chave de prova (padrão = como hoje, nada muda no jogo): PesNoChao.T17CompensaSalto (static, true). O quadro a quadro da rodada 21
#     mostra o pé E que pousa no alto do meio-fio com o tornozelo descendo 3,8 cm abaixo da altura de apoio JUSTO nos 6 quadros em que a
#     cápsula sobe o degrau (base 0,04 → 0,17) e voltando a ~0,8 cm/quadro (o ritmo do offQuadril) — suspeita: a compensação do salto
#     da cápsula da rodada 11 (offQuadril −= db). A prova da rodada 22 roda o degrau COM e SEM ela no mesmo Play (reflexão, nada gravado).
# Uso: python aplicar_r22.py [testar] [--arq <PesNoChao.cs>]
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
arq = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs"
args = sys.argv[1:]
if "--arq" in args: i = args.index("--arq"); arq = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
T = [  # (texto de hoje, texto novo)
("""                if (tRel < 0.35f) { pisoE = Mathf.Max(pisoE, chaoE + tornozeloE); pisoD = Mathf.Max(pisoD, chaoD + tornozeloD); }   // r21: os dois pés
""", """                if (tRel < 0.35f) { if (apoioE >= 0.5f) pisoE = Mathf.Max(pisoE, chaoE + tornozeloE); if (apoioD >= 0.5f) pisoD = Mathf.Max(pisoD, chaoD + tornozeloD); }
"""),
("""            float k = 1f - Mathf.Exp(-dt * 18f);
            // 16/11/2026 (t17 rodada21): IK relativo — o pé APOIADO sobe na hora (pousando no degrau o piso vinha do balanço ~2 cm abaixo e
            // subia a 18/s: o calcanhar entrava 18,8 → 1,6 mm nos 5 quadros do pouso); descer continua suave
            chao = tem ? (relQ && y > chao ? y : Mathf.Lerp(chao, y, k)) : y;
""", """            float k = 1f - Mathf.Exp(-dt * 18f);
            chao = tem ? Mathf.Lerp(chao, y, k) : y;
"""),
("""            if (relQ && !float.IsNaN(baseAnt)) { float db = baseY - baseAnt; if (Mathf.Abs(db) > 0.01f && Mathf.Abs(db) < 0.35f) offQuadril -= db; }
""", """            if (T17CompensaSalto && relQ && !float.IsNaN(baseAnt)) { float db = baseY - baseAnt; if (Mathf.Abs(db) > 0.01f && Mathf.Abs(db) < 0.35f) offQuadril -= db; }
"""),
("""        bool Relativo() => personagem != null && personagem.Animacao == "andar_jogador";
""", """        bool Relativo() => personagem != null && personagem.Animacao == "andar_jogador";

        /// <summary>16/11/2026 (t17 rodada22): chave de PROVA da compensação do salto da cápsula no degrau (rodada 11). true = como sempre.</summary>
        public static bool T17CompensaSalto = true;
"""),
]
s = io.open(arq, encoding="utf-8", newline="").read()
crlf = "\r\n" in s
def n(x): return x.replace("\n", "\r\n") if crlf else x
falta = [i for i, (a, b) in enumerate(T) if s.count(n(a)) != 1]
ja = "T17CompensaSalto" in s and "t17 rodada21" not in s
if modo == "testar":
    print("JA_APLICADO" if ja else ("TEXTO_OK" if not falta else "TEXTO_MUDOU trechos %s" % falta)); sys.exit(0 if not falta and not ja else 3)
if ja: print("já aplicado"); sys.exit(0)
if falta: print("TEXTO_MUDOU trechos %s — nada feito" % falta); sys.exit(3)
for a, b in T: s = s.replace(n(a), n(b))
io.open(arq, "w", encoding="utf-8", newline="").write(s); print("PesNoChao.cs: rodada 21 desfeita + chave T17CompensaSalto")
