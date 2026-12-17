# t17 rodada19 (16/11/2026) — 2 arquivos, edição mínima:
#  A. CorredorPipa.cs: DESFAZ só o "balanço do quadril" da rodada 18 (os 3 trechos voltam ao texto de antes). Prova 08:09: o deslize
#     piorou (esq 4,3–5,9 cm, dir 7,1–8,6 cm; antes 1,6–3,5): o bodyPosition do HumanPose não fica num referencial fixo do ciclo (o
#     quadril do avatar escorregou 3→14 cm de lado em relação ao morador ao longo da corrida) — somar a diferença à média errava.
#     A pipa (perseguicao_pipa.json da rodada 18, +6,7 mm) fica.
#  B. PesNoChaoNpc.cs: PÉ TRAVADO NO APOIO só correndo (> 2,5 m/s, o mesmo critério da janela da rodada 14): quando a ponta de um pé
#     encosta no chão (folga da sola ≤ 1,5 cm) a posição dela no plano fica guardada e, enquanto continuar no chão, a perna é levada de
#     volta a ela com o IK de dois ossos (coxa–joelho–pé, joelho para a frente; o pé guarda o giro do clipe); solta quando a ponta sobe
#     ou se a diferença passar de 10 cm. É a correção direta do que a prova mede (o pé apoiado andando 1,6–3,5 cm, quase todo de lado:
#     med_correr da rodada 17: dZ +1,3 +0,7 +0,6 +0,3 +0,2 cm com a corrida em −x), sem mexer no corpo nem no caminho.
# Uso: python aplicar_r19.py [testar] [--raiz <pasta Scripts>]
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
args = sys.argv[1:]
raiz = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
if "--raiz" in args: i = args.index("--raiz"); raiz = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
# A: (texto aplicado na rodada 18 → texto de antes)
A = [
("""        AnimationClipPlayable pCorrerPipa; Quaternion gCorrerPipa = Quaternion.identity; float durCorrerPipa, passoCorridaPipa; bool temCorrerPipa;
        // 16/11/2026 (t17 rodada18): posição média do corpo no ciclo da corrida com a pipa (o balanço em volta dela volta ao corpo)
        Vector3 mediaCorpoPipa;
""", """        AnimationClipPlayable pCorrerPipa; Quaternion gCorrerPipa = Quaternion.identity; float durCorrerPipa, passoCorridaPipa; bool temCorrerPipa;
"""),
("""                saida.SetSourcePlayable(pCorrerPipa); gCorrerPipa = Guinada(pCorrerPipa, durCorrerPipa, graph, handler);
                { var hpM = new HumanPose(); mediaCorpoPipa = Vector3.zero; for (int k = 0; k < 16; k++) { pCorrerPipa.SetTime(durCorrerPipa * k / 16f); graph.Evaluate(0f); handler.GetHumanPose(ref hpM); mediaCorpoPipa += hpM.bodyPosition / 16f; } }   // t17 r18
""", """                saida.SetSourcePlayable(pCorrerPipa); gCorrerPipa = Guinada(pCorrerPipa, durCorrerPipa, graph, handler);
"""),
("""                var corpo = poseMotor.bodyPosition; corpo.y = poseClip.bodyPosition.y;   // quem anda é a raiz do morador
                // 16/11/2026 (t17 rodada18): com a pipa, o balanço do quadril do clipe em volta da média do ciclo volta (sem ele o pé apoiado
                // escorregava 1,6–3,5 cm de lado); a média é zero, o caminho continua o do motor
                if (comPipa) { var bal = poseClip.bodyPosition - mediaCorpoPipa; bal.y = 0f; corpo += gCorrerPipa * bal; }
""", """                var corpo = poseMotor.bodyPosition; corpo.y = poseClip.bodyPosition.y;   // quem anda é a raiz do morador
"""),
]
B = [
("""        readonly float[] janF = new float[96], janT = new float[96]; int janN, janI; Vector3 baseAnt; bool temBaseAnt;
""", """        readonly float[] janF = new float[96], janT = new float[96]; int janN, janI; Vector3 baseAnt; bool temBaseAnt;
        // 16/11/2026 (t17 rodada19): correndo, ponta do pé travada no plano enquanto apoiada (E, D)
        bool correndoQ; readonly bool[] trava = new bool[2]; readonly Vector3[] travaP = new Vector3[2];
"""),
("""            if (v < 2.5f || degrau) { janN = 0; return f; }
""", """            correndoQ = v >= 2.5f && !degrau;
            if (!correndoQ) { janN = 0; return f; }
"""),
("""            Residuo = f + ajuste;
""", """            Residuo = f + ajuste;
            TravarPes();   // 16/11/2026 (t17 rodada19)
"""),
("""        /// <summary>m acima da base do morador a partir dos quais um móvel (banco, mesa, lixeira) deixa de valer como chão.</summary>
""", """        /// <summary>
        /// 16/11/2026 (t17 rodada19, prova da corrida com a pipa: pé apoiado andando 1,6–3,5 cm, quase todo de lado): correndo, a ponta do
        /// pé que encosta no chão (folga ≤ 1,5 cm) fica travada no plano onde encostou; a perna volta a ela pelo IK de dois ossos (o pé guarda
        /// o giro). Solta quando a ponta sobe ou a diferença passa de 10 cm. Andando/parado: nada.
        /// </summary>
        void TravarPes()
        {
            for (int k = 0; k < 2; k++)
            {
                var dedo = k == 0 ? dedoE : dedoD; var pe = k == 0 ? peE : peD;
                if (!correndoQ || dedo == null || pe == null) { trava[k] = false; continue; }
                float fo = Folga(dedo, solaDedo, 2 + k);
                if (fo == float.MaxValue || fo > 0.015f) { trava[k] = false; continue; }
                if (!trava[k]) { trava[k] = true; travaP[k] = dedo.position; continue; }
                var d = travaP[k] - dedo.position; d.y = 0f;
                if (d.magnitude > 0.10f) { trava[k] = false; continue; }
                if (d.sqrMagnitude < 1e-6f) continue;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (coxa == null || joelho == null) continue;
                var giro = pe.rotation;
                IK.DoisOssos(coxa, joelho, pe, pe.position + d, joelho.position + transform.forward * 0.5f, 1f);
                pe.rotation = giro;
            }
        }

        /// <summary>m acima da base do morador a partir dos quais um móvel (banco, mesa, lixeira) deixa de valer como chão.</summary>
"""),
]
ED = {"Perseguicao/CorredorPipa.cs": A, "Avatar/PesNoChaoNpc.cs": B}
txt = {}; ok = True; ja = True
for arq, T in ED.items():
    s = io.open(raiz + "/" + arq, encoding="utf-8", newline="").read(); txt[arq] = s
    crlf = "\r\n" in s; n = (lambda x: x.replace("\n", "\r\n")) if crlf else (lambda x: x)
    ED[arq] = T = [(n(a), n(b)) for a, b in T]
    falta = [i for i, (a, b) in enumerate(T) if s.count(a) != 1]
    feito = all(s.count(b) >= 1 for a, b in T) and (("t17 rodada19" in s) if "PesNoChaoNpc" in arq else ("t17 rodada18" not in s))
    print(f"{arq}: {'JA_APLICADO' if feito else ('TEXTO_OK' if not falta else 'TEXTO_MUDOU trechos %s' % falta)}")
    ok = ok and (not falta or feito); ja = ja and feito
if modo == "testar": sys.exit(0 if ok and not ja else 3)
if ja: print("já aplicado"); sys.exit(0)
if not ok: print("TEXTO_MUDOU — nada feito"); sys.exit(3)
for arq, T in ED.items():
    s = txt[arq]
    if all(s.count(b) >= 1 for a, b in T) and s.count(T[0][0]) != 1: continue   # este já está
    for a, b in T: s = s.replace(a, b)
    io.open(raiz + "/" + arq, "w", encoding="utf-8", newline="").write(s)
print("aplicado: balanço da rodada 18 desfeito (CorredorPipa) + pé travado no apoio correndo (PesNoChaoNpc)")
