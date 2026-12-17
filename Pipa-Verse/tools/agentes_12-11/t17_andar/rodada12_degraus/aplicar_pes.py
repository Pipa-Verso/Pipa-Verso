# t17 rodada12 (16/11/2026) — edição MÍNIMA no Scripts/PesNoChao.cs, SÓ no IK relativo do "andar_jogador" (Relativo(), rodadas 10/11).
# Prova dos degraus da rodada 11 (16/11 01:39, med_degrau_desce.txt / med_degrau_sobe.txt): no patamar PLANO (Praca_piso, antes e depois
# da quina) todo apoio do andar_jogador ficou com a sola 19–22 mm DENTRO da malha visível do chão, e parado (idle, IK absoluto) +4,6 mm.
# Tornozelo no apoio andando: base + 0,058 m; parado: base + 0,085 m (a sola do tênis medida na malha fica 0,080 m abaixo do osso).
# Causa: o IK relativo (rodada 10) só soma o desnível do chão e confia que o clipe já pisa no plano (no Blender a sola fica 0,5–1 mm);
# no avatar do jogo (humanoide) o tornozelo do clipe no apoio fica ~2,7 cm abaixo do que a sola do calçado precisa. A prova do plano
# (rodada 10) não media a sola, por isso passou.
# Correção (3 trechos + 1 linha de campo + reset no Configurar): no IK relativo o PesNoChao APRENDE a menor altura do tornozelo do clipe
# no apoio (aE.y − base; só pé apoiado ≥ 0,9, chão plano sob o pé ±1,5 cm e normal ≥ 0,999, sem salto da cápsula no quadro) e soma ao
# CORPO TODO (quadril e alvo dos dois pés) o que falta para a sola encostar como parado (tornozeloE/D, a medida da sola na malha +4 mm
# da calibração): corr = clamp(tornozelo − minRel, 0, 3,5 cm). É uma translação vertical: passada, joelhos, centros e deslize (prova 10)
# ficam iguais; no degrau/rampa o resto da rodada 11 segue igual. Outras animações: nada muda.
# Uso: python aplicar_pes.py [testar] [--arq <PesNoChao.cs>]   (testar: TEXTO_OK | JA_APLICADO | TEXTO_MUDOU)
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
arq = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs"
args = [a for a in sys.argv[1:]]
if "--arq" in args: i = args.index("--arq"); arq = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
T = [
("""        float baseAnt = float.NaN; bool relQ;
""",
"""        float baseAnt = float.NaN; bool relQ;
        // 16/11/2026 (t17 rodada12): menor altura do tornozelo do clipe no apoio (IK relativo, chão plano) e salto da cápsula no quadro
        float minRelE = float.NaN, minRelD = float.NaN; bool saltoQ;
"""),
("""            baseAnt = baseY;
""",
"""            saltoQ = !float.IsNaN(baseAnt) && Mathf.Abs(baseY - baseAnt) > 0.002f;
            baseAnt = baseY;
"""),
("""            animE = aE.y; animD = aD.y;
""",
"""            animE = aE.y; animD = aD.y;
            // 16/11/2026 (t17 rodada12): aprende no plano a altura do tornozelo do clipe no apoio (o avatar do jogo pisa 2,7 cm abaixo da sola)
            if (relQ && !saltoQ)
            {
                if (apoioE >= 0.9f && Mathf.Abs(chaoE - baseY) < 0.015f && normalE.y > 0.999f) { float h = aE.y - baseY; if (float.IsNaN(minRelE) || h < minRelE) minRelE = h; }
                if (apoioD >= 0.9f && Mathf.Abs(chaoD - baseY) < 0.015f && normalD.y > 0.999f) { float h = aD.y - baseY; if (float.IsNaN(minRelD) || h < minRelD) minRelD = h; }
            }
"""),
("""            precisa = Mathf.Clamp(precisa, -desceMax, sobeMax);
""",
"""            if (rel)
            {
                // 16/11/2026 (t17 rodada12): o corpo todo sobe o que falta para a sola do apoio encostar como parado (+4 mm); pernas como antes
                float cE = CorrRel(minRelE, tornozeloE), cD = CorrRel(minRelD, tornozeloD);
                if (apoioE + apoioD >= 0.1f) precisa += (cE * apoioE + cD * apoioD) / (apoioE + apoioD);
                pisoE += cE; pisoD += cD;
            }
            precisa = Mathf.Clamp(precisa, -desceMax, sobeMax);
"""),
("""        bool Relativo() => personagem != null && personagem.Animacao == "andar_jogador";
""",
"""        bool Relativo() => personagem != null && personagem.Animacao == "andar_jogador";

        /// <summary>16/11/2026 (t17 rodada12): quanto o IK relativo sobe o corpo para a sola do apoio encostar (0…3,5 cm; 0 até aprender).</summary>
        static float CorrRel(float minRel, float tornozelo) => float.IsNaN(minRel) ? 0f : Mathf.Clamp(tornozelo - minRel, 0f, 0.035f);
"""),
("""            offQuadril = 0f;
            peso = 0f;
            calibrado = false;
""",
"""            offQuadril = 0f;
            peso = 0f;
            minRelE = minRelD = float.NaN;
            calibrado = false;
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
