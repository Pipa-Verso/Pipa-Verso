# t17 rodada10 — edição MÍNIMA no Scripts/PesNoChao.cs (2 trechos). Com "andar_jogador" (clipe com o contato certo no chão plano, regerado
# na rodada 9) o IK vira RELATIVO: o piso de cada pé = altura que a animação dá ao pé + (chão visual sob o pé − base). Chão plano → os dois
# pés e o quadril descem juntos o desnível base→piso (≈ 2 cm) e a perna NÃO muda (IK de dois ossos pulado quando o pé já está no alvo e o
# piso é plano). Degrau/escada/rampa/calçada: cada pé sobe/desce o desnível do chão dele, o quadril pela média (mesma regra de antes).
# Demais animações: exatamente como antes. Uso: python aplicar_pes.py [testar|desfazer-texto] (arquivo = 1º argumento opcional --arq)
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
arq = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs"
args = [a for a in sys.argv[1:]]
if "--arq" in args: i = args.index("--arq"); arq = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
T = [
("""            float pisoE = chaoE + tornozeloE, pisoD = chaoD + tornozeloD;
""",
"""            float pisoE = chaoE + tornozeloE, pisoD = chaoD + tornozeloD;
            bool rel = Relativo();   // 15/11 (t17 rodada10): o andar_jogador já pisa certo no plano: só soma o desnível do chão sob cada pé
            if (rel) { pisoE = aE.y + (chaoE - baseY); pisoD = aD.y + (chaoD - baseY); }
"""),
("""            Perna(coxaE, joelhoE, peE, alvoE, normalE, apoioE, frente);
            Perna(coxaD, joelhoD, peD, alvoD, normalD, apoioD, frente);
""",
"""            if (!rel || Mathf.Abs(alvoE - (aE.y + desloc)) > 0.0005f || normalE.y < 0.999f) Perna(coxaE, joelhoE, peE, alvoE, normalE, apoioE, frente);
            if (!rel || Mathf.Abs(alvoD - (aD.y + desloc)) > 0.0005f || normalD.y < 0.999f) Perna(coxaD, joelhoD, peD, alvoD, normalD, apoioD, frente);
"""),
("""        float FracAlcance() =>""",
"""        /// <summary>15/11/2026 (t17 rodada10): animações cujo pé já encosta no chão plano pela própria animação (sola a ≤ 1 mm no
        /// Blender): o IK só soma o desnível do chão visual sob cada pé em relação à base (degrau, rampa, calçada), sem prender o
        /// pé numa altura absoluta — prender fazia o pé do fim do balanço/rolamento escorregar 25–28 cm por apoio.</summary>
        bool Relativo() => personagem != null && personagem.Animacao == "andar_jogador";

        float FracAlcance() =>"""),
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
io.open(arq, "w", encoding="utf-8", newline="").write(s); print("PesNoChao.cs: 3 trechos aplicados")
