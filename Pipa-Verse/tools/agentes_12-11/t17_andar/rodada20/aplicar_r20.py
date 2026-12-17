# t17 rodada20 (16/11/2026) — edição mínima em 2 arquivos (provas da rodada 19, 08:20):
#  A. PesNoChaoNpc.cs (corrida): o apoio de 11,4 cm do pé E (1,95–2,00 s) — med_correr: a ponta travou em 1,9167 s com a folga já
#     ≤ 1,5 cm mas AINDA ANDANDO (−5,9 cm no quadro: o pé do clipe ainda descia e ia para a frente); o clipe seguiu 10 cm além, passou
#     do limite de 10 cm, a trava soltou e o pé pulou 10,9 cm num quadro (dX +9,8 / dZ −4,8) e travou de novo. Correção: só trava
#     quando a ponta do clipe (antes do IK) está quase parada no mundo (< 1,2 m/s; correndo a 5,85 m/s ela anda ~6 m/s no ar).
#  B. PesNoChao.cs (andar_jogador, IK relativo):
#     (a) degrau_sobe: a ponta do pé E passou 18,8 mm dentro da quina no balanço — o piso do pé no ar subia a ≤ 1,5 m/s e o raio da ponta
#         (13 cm à frente do tornozelo) não chega na ponta do tênis. Agora: no balanço também um raio a 22 cm (a ponta do tênis); se o
#         chão sob a ponta já está acima do piso do pé, o piso sobe NA HORA; senão sobe a 4 m/s (descer continua 1,5 m/s).
#     (b) 1º quadro de andar (degrau 10,8 mm; rampa 3,2–3,4 mm em t 0,08/0,23 s): na entrada parado→andando o Personagem mistura o clipe
#         parado com o andar (~0,3 s) e o IK relativo confiava na altura do pé do clipe. Agora, nos primeiros 0,35 s do IK relativo, o pé
#         apoiado nunca fica abaixo do piso absoluto (chão + sola medida, o mesmo do parado).
# Uso: python aplicar_r20.py [testar] [--raiz <pasta Scripts>]
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
args = sys.argv[1:]
raiz = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
if "--raiz" in args: i = args.index("--raiz"); raiz = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
ED = {
"Avatar/PesNoChaoNpc.cs": [
("""        bool correndoQ; readonly bool[] trava = new bool[2]; readonly Vector3[] travaP = new Vector3[2];
""", """        bool correndoQ; readonly bool[] trava = new bool[2]; readonly Vector3[] travaP = new Vector3[2];
        // 16/11/2026 (t17 rodada20): ponta do pé do clipe no quadro anterior (antes do IK), para só travar com ela quase parada
        readonly Vector3[] dedoAnt = new Vector3[2]; readonly bool[] temDedoAnt = new bool[2];
"""),
("""                if (!correndoQ || dedo == null || pe == null) { trava[k] = false; continue; }
                float fo = Folga(dedo, solaDedo, 2 + k);
                if (fo == float.MaxValue || fo > 0.015f) { trava[k] = false; continue; }
                if (!trava[k]) { trava[k] = true; travaP[k] = dedo.position; continue; }
""", """                if (!correndoQ || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }
                var pAgora = dedo.position;   // 16/11 (t17 rodada20): velocidade da ponta do clipe no mundo (antes do IK)
                float vDedo = temDedoAnt[k] ? new Vector2(pAgora.x - dedoAnt[k].x, pAgora.z - dedoAnt[k].z).magnitude / Mathf.Max(Time.deltaTime, 1e-4f) : 99f;
                dedoAnt[k] = pAgora; temDedoAnt[k] = true;
                float fo = Folga(dedo, solaDedo, 2 + k);
                if (fo == float.MaxValue || fo > 0.015f) { trava[k] = false; continue; }
                if (!trava[k]) { if (vDedo < 1.2f) { trava[k] = true; travaP[k] = pAgora; } continue; }
"""),
],
"PesNoChao.cs": [
("""        float minRelE = float.NaN, minRelD = float.NaN; bool saltoQ;
""", """        float minRelE = float.NaN, minRelD = float.NaN; bool saltoQ;
        // 16/11/2026 (t17 rodada20): tempo desde que o IK relativo começou (entrada parado→andando)
        float tRel;
"""),
("""            relQ = Relativo();
""", """            relQ = Relativo();
            tRel = relQ ? tRel + dt : 0f;
"""),
("""                pisoE += cE; pisoD += cD;
""", """                pisoE += cE; pisoD += cD;
                // 16/11/2026 (t17 rodada20): entrada parado→andando (o clipe parado ainda mistura ~0,3 s): pé apoiado nunca abaixo do piso absoluto
                if (tRel < 0.35f) { if (apoioE >= 0.5f) pisoE = Mathf.Max(pisoE, chaoE + tornozeloE); if (apoioD >= 0.5f) pisoD = Mathf.Max(pisoD, chaoD + tornozeloD); }
"""),
("""                    chao = tem ? Mathf.MoveTowards(chao, y, 1.5f * dt) : y;
""", """                    // 16/11/2026 (t17 rodada20): a PONTA do tênis (22 cm à frente do tornozelo) também; chão sob a ponta acima do piso → sobe na
                    // hora; senão sobe a 4 m/s (a ponta passava 18,8 mm dentro da quina); descer continua 1,5 m/s
                    bool pontaAcima = a2 && y2 > chao + 0.003f;
                    if (perto && PisoEm(slot + 1, pe + frente * 0.22f, baseY, out float y3, out _) && y3 > y + 0.003f) { y = y3; n = Vector3.up; if (y3 > chao + 0.003f) pontaAcima = true; }
                    chao = tem ? Mathf.MoveTowards(chao, y, (y > chao ? (pontaAcima ? float.MaxValue : 4f) : 1.5f) * dt) : y;
"""),
],
}
txt = {}; ok = True; ja = True
for arq, T in ED.items():
    s = io.open(raiz + "/" + arq, encoding="utf-8", newline="").read(); txt[arq] = s
    crlf = "\r\n" in s; n = (lambda x: x.replace("\n", "\r\n")) if crlf else (lambda x: x)
    ED[arq] = T = [(n(a), n(b)) for a, b in T]
    falta = [i for i, (a, b) in enumerate(T) if s.count(a) != 1]
    feito = "t17 rodada20" in s
    print(f"{arq}: {'JA_APLICADO' if feito else ('TEXTO_OK' if not falta else 'TEXTO_MUDOU trechos %s' % falta)}")
    ok = ok and (not falta or feito); ja = ja and feito
if modo == "testar": sys.exit(0 if ok and not ja else 3)
if ja: print("já aplicado"); sys.exit(0)
if not ok: print("TEXTO_MUDOU — nada feito"); sys.exit(3)
for arq, T in ED.items():
    s = txt[arq]
    if "t17 rodada20" in s: continue
    for a, b in T: s = s.replace(a, b)
    io.open(raiz + "/" + arq, "w", encoding="utf-8", newline="").write(s)
print("aplicado: trava do pé só com a ponta parada (PesNoChaoNpc) + quina e entrada do andar (PesNoChao)")
