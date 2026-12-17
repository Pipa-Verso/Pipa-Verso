# t17 rodada18 (16/11/2026) — CorredorPipa.cs, edição mínima (3 trechos), só na corrida COM a pipa (morador_correr_pipa).
# Prova da rodada 17 (med_correr.txt, Pedrinho a 5,73 m/s): no apoio a ponta do pé direito fica no chão (0,021 m) e anda 3,1 cm para o
# LADO (dZ +0,013 +0,007 +0,006 +0,003 +0,002 com a corrida em (−0,97; 0; −0,26)) e ~0,5 cm para trás: o deslize que sobrou (1,6–3,5 cm).
# Causa: o CorredorPipa põe o corpo do clipe EXATAMENTE na posição do motor no plano (corpo.x/z = poseMotor) — o balanço lateral do
# quadril da corrida aprovada (o quadril vai de um lado ao outro enquanto o pé fica parado no chão) some, então é o pé apoiado que
# balança de lado. Correção: soma ao corpo o balanço do clipe em volta da média do ciclo (medida uma vez no Montar, 16 amostras),
# girado pela mesma guinada (gCorrerPipa). A média é zero: o morador continua andando exatamente pelo caminho do motor.
# Uso: python aplicar_r18.py [testar] [--arq <CorredorPipa.cs>]
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
arq = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Perseguicao/CorredorPipa.cs"
args = sys.argv[1:]
if "--arq" in args: i = args.index("--arq"); arq = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
T = [
("""        AnimationClipPlayable pCorrerPipa; Quaternion gCorrerPipa = Quaternion.identity; float durCorrerPipa, passoCorridaPipa; bool temCorrerPipa;
""", """        AnimationClipPlayable pCorrerPipa; Quaternion gCorrerPipa = Quaternion.identity; float durCorrerPipa, passoCorridaPipa; bool temCorrerPipa;
        // 16/11/2026 (t17 rodada18): posição média do corpo no ciclo da corrida com a pipa (o balanço em volta dela volta ao corpo)
        Vector3 mediaCorpoPipa;
"""),
("""                saida.SetSourcePlayable(pCorrerPipa); gCorrerPipa = Guinada(pCorrerPipa, durCorrerPipa, graph, handler);
""", """                saida.SetSourcePlayable(pCorrerPipa); gCorrerPipa = Guinada(pCorrerPipa, durCorrerPipa, graph, handler);
                { var hpM = new HumanPose(); mediaCorpoPipa = Vector3.zero; for (int k = 0; k < 16; k++) { pCorrerPipa.SetTime(durCorrerPipa * k / 16f); graph.Evaluate(0f); handler.GetHumanPose(ref hpM); mediaCorpoPipa += hpM.bodyPosition / 16f; } }   // t17 r18
"""),
("""                var corpo = poseMotor.bodyPosition; corpo.y = poseClip.bodyPosition.y;   // quem anda é a raiz do morador
""", """                var corpo = poseMotor.bodyPosition; corpo.y = poseClip.bodyPosition.y;   // quem anda é a raiz do morador
                // 16/11/2026 (t17 rodada18): com a pipa, o balanço do quadril do clipe em volta da média do ciclo volta (sem ele o pé apoiado
                // escorregava 1,6–3,5 cm de lado); a média é zero, o caminho continua o do motor
                if (comPipa) { var bal = poseClip.bodyPosition - mediaCorpoPipa; bal.y = 0f; corpo += gCorrerPipa * bal; }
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
io.open(arq, "w", encoding="utf-8", newline="").write(s); print("CorredorPipa.cs: %d trechos aplicados" % len(T))
