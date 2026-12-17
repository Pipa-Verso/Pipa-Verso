# 26/11/2026 (P04, ordem do coordenador 03:40): TRAVA DO PE DE APOIO ANDANDO - PREPARADA, nao aplicada. So Avatar/PesNoChaoNpc.cs (NPCs).
# Uso: python -I aplicar_trava_andando.py [--desfazer] [--arquivo <caminho>]   (so com a trava; editor FECHADO ou play=False conferido)
# Independe da v6b (trechos diferentes do arquivo): pode entrar antes ou depois dela.
# MEDIDO pelo agente do andar: com o ritmo certo, o pe de apoio do andar_jogador ainda anda 0,130 m/s nos NPCs (residuo do clipe).
# O QUE FAZ:
#  - chaves estaticas publicas PesNoChaoNpc.TravarAndando (padrao false) e PesNoChaoNpc.TravarCorrendo (padrao true; a trava da corrida,
#    TravarPes, passa a obedecer a ela);
#  - com TravarAndando ligada, clipe andar_jogador e corpo acima de 0,15 m/s: quando a sola de um pe encosta (folga <= 1 cm pela malha), o
#    TORNOZELO desse pe fica preso no XZ onde estava (o pe inteiro: calcanhar e ponta; o pe guarda a rotacao do clipe e rola no lugar); a
#    perna vai ate ele por IK de dois ossos no mesmo plano. Solta quando a sola sobe (> 1,5 cm), quando a correcao passa de 6 cm ou quando
#    deixa de andar - e volta ao clipe em 0,08 s, sem estalo. Se com a trava o joelho passar de 140 graus ou o tornozelo sair de -35...+20,
#    a perna volta como estava e a trava solta na hora. A altura nao muda (o alvo do IK fica na mesma altura) e o SolaDepoisDeTudo continua
#    por ultimo;
#  - por NPC, para o medidor: TravaQuadros (quadros travado), TravaCorrecaoMaxMm (maior correcao), TravadoE/TravadoD (agora) e o estatico
#    TravaSoltasPelaLei (quantas vezes soltou pela Biomecanica).
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

TROCAS = [
    ("""                if (!correndoQ || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }""",
     """                if (!correndoQ || !TravarCorrendo || dedo == null || pe == null) { trava[k] = false; temDedoAnt[k] = false; continue; }   // 26/11: chave TravarCorrendo"""),
    ("""            TravarPes();   // 16/11/2026 (t17 rodada19)
""",
     """            TravarPes();   // 16/11/2026 (t17 rodada19)
            TravarPesAndando(pelaMalha);   // 26/11/2026 (P04): pé de apoio preso no lugar também ANDANDO (chave TravarAndando)
"""),
    ("""        /// <summary>
        /// 16/11/2026 (t17 rodada19, prova da corrida com a pipa: pé apoiado andando 1,6–3,5 cm, quase todo de lado): correndo, a ponta do
""",
     """        // ---- 26/11/2026 (P04, ordem do coordenador; LEI "ninguém desliza, por código"): TRAVA DO PÉ DE APOIO ANDANDO.
        // Medido pelo agente do andar: com o ritmo certo o pé de apoio do andar_jogador ainda anda 0,130 m/s nos NPCs (resíduo do clipe).
        /// <summary>Chave: true = andando (clipe andar_jogador, corpo acima de TRAVA_ANDAR_V), o pé que encosta fica preso no XZ do contato.</summary>
        public static bool TravarAndando = false;
        /// <summary>Chave da trava que já existia para a corrida (<see cref="TravarPes"/>): false = desligada (para medir ligada × desligada).</summary>
        public static bool TravarCorrendo = true;
        /// <summary>m/s mínimos do corpo; m de folga da sola para prender e para soltar; m de correção máxima; s da volta ao clipe ao soltar.</summary>
        public static float TRAVA_ANDAR_V = 0.15f, TRAVA_ANDAR_CONTATO = 0.010f, TRAVA_ANDAR_SOLTA = 0.015f, TRAVA_ANDAR_LIMITE = 0.10f, TRAVA_ANDAR_MISTURA_S = 0.08f;
        /// <summary>Para o medidor, por NPC: quadros em que algum pé ficou travado andando (soma dos dois pés) e a maior correção aplicada (mm).</summary>
        public int TravaQuadros { get; private set; }
        public float TravaCorrecaoMaxMm { get; private set; }
        /// <summary>Para o medidor: o pé esquerdo / direito está travado agora.</summary>
        public bool TravadoE => travaA[0];
        public bool TravadoD => travaA[1];
        /// <summary>Para o medidor (todos os NPCs): quantas vezes a trava soltou porque o joelho ou o tornozelo sairiam da Biomecânica.</summary>
        public static int TravaSoltasPelaLei;
        readonly bool[] travaA = new bool[2]; readonly Vector3[] travaAP = new Vector3[2], travaAD = new Vector3[2], soltaAD = new Vector3[2]; readonly float[] soltaAT = new float[2];
        int quadroTravaA = -1; Personagem personagemTrava; bool buscouPersonagemTrava;

        void TravarPesAndando(bool pelaMalha)
        {
            bool mesmoQuadro = Time.frameCount == quadroTravaA; quadroTravaA = Time.frameCount;   // com pose calculada o Ajustar roda 2× no quadro: a 2ª só reaplica
            if (!buscouPersonagemTrava) { buscouPersonagemTrava = true; personagemTrava = GetComponent<Personagem>(); }
            bool vale = TravarAndando && pelaMalha && !correndoQ && !suspenso && pesoDeitado <= 0f && vBaseQ > TRAVA_ANDAR_V
                        && personagemTrava != null && personagemTrava.ClipeReal == Personagem.ANDAR_NOVO_NPC;
            for (int k = 0; k < 2; k++)
            {
                var pe = k == 0 ? peE : peD; if (pe == null) continue;
                if (!mesmoQuadro)
                {
                    float sobra = folgaPeMalha[k] == float.MaxValue ? float.MaxValue : folgaPeMalha[k] + ajuste - FOLGA_ALVO;   // folga da sola depois do ajuste de altura
                    Vector3 d = Vector3.zero;
                    if (travaA[k])
                    {
                        d = travaAP[k] - pe.position; d.y = 0f;
                        if (!vale || sobra > TRAVA_ANDAR_SOLTA || d.magnitude > TRAVA_ANDAR_LIMITE)
                        { travaA[k] = false; soltaAD[k] = Vector3.ClampMagnitude(d, TRAVA_ANDAR_LIMITE); soltaAT[k] = TRAVA_ANDAR_MISTURA_S; }   // despregue: volta ao clipe aos poucos
                    }
                    else if (vale && sobra <= TRAVA_ANDAR_CONTATO && soltaAT[k] <= 0f) { travaA[k] = true; travaAP[k] = pe.position; }
                    if (travaA[k]) { d = travaAP[k] - pe.position; d.y = 0f; TravaQuadros++; TravaCorrecaoMaxMm = Mathf.Max(TravaCorrecaoMaxMm, d.magnitude * 1000f); }
                    else if (soltaAT[k] > 0f) { soltaAT[k] = Mathf.Max(0f, soltaAT[k] - Time.deltaTime); d = soltaAD[k] * (soltaAT[k] / Mathf.Max(0.001f, TRAVA_ANDAR_MISTURA_S)); }
                    else d = Vector3.zero;
                    travaAD[k] = d;
                }
                var dd = travaAD[k]; if (dd.sqrMagnitude < 1e-8f) continue;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var dedo = k == 0 ? dedoE : dedoD; if (coxa == null || joelho == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, rp = pe.rotation;
                var fora = joelho.position - (coxa.position + pe.position) * 0.5f;   // o joelho continua do lado em que está (mesmo plano da perna)
                var dica = joelho.position + (fora.sqrMagnitude > 1e-6f ? fora.normalized : transform.forward) * 0.3f;
                IK.DoisOssos(coxa, joelho, pe, pe.position + dd, dica, 1f);   // alvo na MESMA altura: a sola não sobe nem desce
                pe.rotation = rp;
                // Biomecânica: joelho 0…140°, tornozelo −35…+20° — fora disso a perna volta e a trava solta na hora
                bool foraDaLei = Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position) > 140f;
                if (!foraDaLei && dedo != null && neutroTz != null && !float.IsNaN(neutroTz[k]))
                {
                    float rel = Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTz[k];
                    foraDaLei = rel > TZ_CIMA + 1f || rel < TZ_BAIXO - 1f;
                }
                if (foraDaLei)
                {
                    coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp;
                    if (travaA[k] || soltaAT[k] > 0f) TravaSoltasPelaLei++;
                    travaA[k] = false; soltaAT[k] = 0f; travaAD[k] = Vector3.zero;
                }
            }
        }

        /// <summary>
        /// 16/11/2026 (t17 rodada19, prova da corrida com a pipa: pé apoiado andando 1,6–3,5 cm, quase todo de lado): correndo, a ponta do
"""),
]


def main():
    desfazer = "--desfazer" in sys.argv
    with open(ALVO, encoding="utf-8", newline="") as f:
        s = f.read()
    crlf = "\r\n" in s
    t = s.replace("\r\n", "\n")
    for antes, depois in TROCAS:
        a, d = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}")
            return 1
        t = t.replace(a, d)
    if os.path.normcase(os.path.abspath(ALVO)) == os.path.normcase(os.path.abspath(REAL)):   # ensaio em copia nao gera copia datada
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_trava_andando' if desfazer else '_antes_trava_andando'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} trava andando: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
