# 26/11/2026 (P04 SOLA DO APOIO, v6d - PREPARADA, nao aplicada). Sobre o commit 594f18f8c (v6c). So Avatar/PesNoChaoNpc.cs.
# Uso: python -I aplicar_sola_apoio_v6d.py [--desfazer] [--arquivo <caminho>] [--so-degrau | --so-faixa]
# Duas mudancas, cada uma com a sua causa medida no Play 11 (medidas/sola_apoio_prova_*_quadros.csv):
# (1) DEGRAU - o pe do PASSO atravessa o degrau de cima. sola_apoio_prova_mal60_quadros.csv:2450 e :3080 (Morador da cidade 06 subindo a
#     Escada_1462, degraus de 18,75 cm): pe E no ar (v_pe 3,3-3,6 m/s), o chao sob o osso do pe e 3,75 / 4,6875 (o degrau em que ele esta) e
#     sob o bico do tenis 3,9214 / 4,875 (o degrau de cima); o bico esta 138 / 151 mm ABAIXO do tampo do degrau de cima = dentro dele.
#     :4072 (Empinador_Biel, -47 mm, calcanhar) e o mesmo. O clipe de andar e de chao plano: o pe nao sobe o bastante para o degrau. No
#     codigo, o raio sob a sola acha o degrau de cima mas a regra "so chao" (SOLA_SO_CHAO, 8 cm) o descarta como objeto, e ninguem levanta
#     o pe. CORRECAO: andando (corpo > 0,4 m/s), quando o ponto mais baixo de um grupo da sola esta sobre uma superficie de 8 a 30 cm
#     acima do chao do osso e abaixo dela, a perna desse pe sobe por IK de dois ossos (mesmo plano, pe com a mesma rotacao) ate a sola
#     passar 5 mm acima; a subida entra e sai a 1,5 m/s (sem estalo); joelho > 140 graus ou tornozelo fora de -35...+20 = desfaz.
#     Chave PesNoChaoNpc.LevantarNoDegrau (padrao true). Parado nao age (o vendedor ao lado do balcao nao levanta o pe).
# (2) FAIXA - Malandro da praca andando a 25-32 m: -1,2 mm no pe mais baixo em 3 de 124 quadros (p2 = -1,2), sempre no despregue, com os
#     pontos do leque 2,2 mm acima da malha (sola_apoio_prova_mal20_quadros.csv); com a faixa inteira +0,5 mm (prova_mal60). Custo medido:
#     +0,21 ms por quadro (custo_real_prova_vila.txt). CORRECAO: SOLA_PERTO_M 20 -> 60.
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

DEGRAU = [
    ("""            float menor = float.MaxValue; folgaPeMalha[0] = folgaPeMalha[1] = float.MaxValue;""",
     """            float menor = float.MaxValue; folgaPeMalha[0] = folgaPeMalha[1] = float.MaxValue; degrauPen[0] = degrauPen[1] = 0f;"""),
    ("""                float chOssoPe = ChaoDoRaio(k == 0 ? peE : peD, k), chOssoPonta = ChaoDoRaio(k == 0 ? dedoE : dedoD, 2 + k);
""",
     """                float chOssoPe = ChaoDoRaio(k == 0 ? peE : peD, k), chOssoPonta = ChaoDoRaio(k == 0 ? dedoE : dedoD, 2 + k);
                // 26/11/2026 (v6d): a sola sobre um DEGRAU de cima (8 a 30 cm acima do chão do osso) e abaixo do tampo dele = pé do passo dentro do degrau
                if (iCalc >= 0 && !float.IsNaN(chPe) && !float.IsNaN(chOssoPe) && chPe - chOssoPe > SOLA_SO_CHAO && chPe - chOssoPe <= DEGRAU_PE_MAX) degrauPen[k] = Mathf.Max(degrauPen[k], chPe - ySola[iCalc]);
                if (iPonta >= 0 && !float.IsNaN(chPonta) && !float.IsNaN(chOssoPonta) && chPonta - chOssoPonta > SOLA_SO_CHAO && chPonta - chOssoPonta <= DEGRAU_PE_MAX) degrauPen[k] = Mathf.Max(degrauPen[k], chPonta - ySola[iPonta]);
"""),
    ("""            if (pelaMalha) PlantarOutroPe();   // 25/11/2026 (P04 SOLA DO APOIO): parado, o outro pé também encosta
""",
     """            if (pelaMalha) PlantarOutroPe();   // 25/11/2026 (P04 SOLA DO APOIO): parado, o outro pé também encosta
            if (pelaMalha) LevantarPeNoDegrau();   // 26/11/2026 (P04 v6d): andando, o pé do passo sobe por cima do degrau em vez de atravessá-lo
"""),
    ("""        // ---- 25/11/2026 (P04 SOLA DO APOIO): PARADO, os DOIS pés no chão.
""",
     """        // ---- 26/11/2026 (P04 SOLA DO APOIO v6d): ANDANDO em escada, o pé do passo não atravessa o degrau de cima.
        // Medido (sola_apoio_prova_mal60_quadros.csv:2450 e :3080, Morador da cidade 06 na Escada_1462): bico do tênis 138 e 151 mm abaixo do
        // tampo do degrau de cima, com o pé no ar. O clipe de andar é de chão plano. A perna sobe por IK até a sola passar por cima.
        /// <summary>Chave: false = como antes (o pé do passo atravessa o degrau).</summary>
        public static bool LevantarNoDegrau = true;
        /// <summary>m: altura máxima do degrau acima do chão do osso; m/s mínimos do corpo; m de folga acima do tampo; m/s da subida/descida da perna.</summary>
        public static float DEGRAU_PE_MAX = 0.30f, DEGRAU_PE_V = 0.4f, DEGRAU_PE_FOLGA = 0.005f, DEGRAU_PE_VEL = 1.5f;
        /// <summary>Para o medidor (todos os NPCs): quadros em que uma perna foi levantada por causa de degrau, e a maior subida (mm).</summary>
        public static int DegrausLevantados; public static float DegrauSubidaMaxMm;
        readonly float[] degrauPen = new float[2], degrauSobe = new float[2]; int quadroDegrau = -1;

        void LevantarPeNoDegrau()
        {
            bool mesmoQuadro = Time.frameCount == quadroDegrau; quadroDegrau = Time.frameCount;   // com pose calculada o Ajustar roda 2× no quadro
            bool vale = LevantarNoDegrau && !suspenso && pesoDeitado <= 0f && vBaseQ > DEGRAU_PE_V;
            for (int k = 0; k < 2; k++)
            {
                if (!mesmoQuadro)
                {
                    float alvo = 0f;
                    if (vale && degrauPen[k] > 0f) { float pen = degrauPen[k] - ajuste; if (pen > -DEGRAU_PE_FOLGA) alvo = Mathf.Min(pen + DEGRAU_PE_FOLGA, DEGRAU_PE_MAX); }
                    degrauSobe[k] = Mathf.MoveTowards(degrauSobe[k], alvo, DEGRAU_PE_VEL * Time.deltaTime);
                }
                if (degrauSobe[k] < 0.0005f) continue;
                var pe = k == 0 ? peE : peD; var dedo = k == 0 ? dedoE : dedoD;
                var coxa = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var joelho = anim.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (pe == null || coxa == null || joelho == null) continue;
                Quaternion rc = coxa.rotation, rj = joelho.rotation, rp = pe.rotation;
                var fora = joelho.position - (coxa.position + pe.position) * 0.5f;   // o joelho continua do lado em que está (mesmo plano da perna)
                var dica = joelho.position + (fora.sqrMagnitude > 1e-6f ? fora.normalized : transform.forward) * 0.3f;
                IK.DoisOssos(coxa, joelho, pe, pe.position + Vector3.up * degrauSobe[k], dica, 1f);
                pe.rotation = rp;
                bool foraDaLei = Vector3.Angle(joelho.position - coxa.position, pe.position - joelho.position) > 140f;
                if (!foraDaLei && dedo != null && neutroTz != null && !float.IsNaN(neutroTz[k]))
                {
                    float rel = Vector3.Angle(pe.position - joelho.position, dedo.position - pe.position) - neutroTz[k];
                    foraDaLei = rel > TZ_CIMA + 1f || rel < TZ_BAIXO - 1f;
                }
                if (foraDaLei) { coxa.rotation = rc; joelho.rotation = rj; pe.rotation = rp; degrauSobe[k] = 0f; continue; }
                if (!mesmoQuadro) { DegrausLevantados++; DegrauSubidaMaxMm = Mathf.Max(DegrauSubidaMaxMm, degrauSobe[k] * 1000f); }
            }
        }

        // ---- 25/11/2026 (P04 SOLA DO APOIO): PARADO, os DOIS pés no chão.
"""),
]
FAIXA = [
    ("""public static float SOLA_PERTO_M = 20f, SOLA_FAIXA = 0.02f;""",
     """public static float SOLA_PERTO_M = 60f /* 26/11 (v6d): era 20; Malandro andando a 25-32 m -1,2 -> +0,5 mm; +0,21 ms por quadro medidos */, SOLA_FAIXA = 0.02f;"""),
]
# (3) UMA CONTA POR QUADRO (ordem do coordenador 05:50; custo medido 3,62 ms por quadro em 76 NPCs, custo_real_prova_vila.txt): o LateUpdate
#     nao chama o Ajustar quando o NPC teve pose calculada no quadro anterior (o AjustarDepoisDaPose refaz); o passo final (SubirSeEntrou) sai
#     sem refazer a conta se o quadril e os dois ossos do pe estao como o Ajustar deixou. Chave PesNoChaoNpc.UmaContaPorQuadro.
# (4) CONTORNO DO PE (Pedestre apressado no clipe 16_carrinho do PES, -36 e -47 mm: sola_apoio_v6b_pelada_quadros.csv:19766 e :21047, pontos
#     da sola 20-25 mm acima da malha): os pontos eram so da SOLA; deitado, quem toca o chao e a lateral do tenis. Entram na conta os
#     vertices extremos do pe em 26 direcoes (lateral, peito do pe, calcanhar). Chave PesNoChaoNpc.ContornoDoPe.
# (5) DESCER NO PASSO FINAL: SubirSeEntrou so subia ("float sobe = FOLGA_ALVO - f; if (sobe <= 0.0002f ...) return;"). Agora tambem desce:
#     (a) quem o Ajustar deixou no chao e alguem levantou depois (limitador de juntas, ordem 20600), sem clipe do PES tocando - Biel a 2,4 m/s
#     com o pe de apoio +8...+18 mm (sola_apoio_v6b_pelada_quadros.csv:2230, :2395, :12912); (b) parado (corpo < 0,1 m/s) com o pe mais baixo
#     mais de 8 mm no ar por 6 quadros seguidos, sem clipe de salto - Passeante 60-88 mm no ar por ~2 s (sola_apoio_v6_pelada_quadros.csv:4706
#     a :6351); entra e sai em 0,2 s. So translacao do quadril: nenhuma junta gira. Chave PesNoChaoNpc.DescerNoFinal.
# (6) Para o medidor: FolgaAposAjuste, FolgaAposLimitador (lida em 20700 antes de agir) e FolgaFinal, por NPC, no mesmo quadro.
PASSO = [
    ("""        struct PontoSola { public int i0, i1, i2, i3; public Vector3 p0, p1, p2, p3; public float w0, w1, w2, w3, s; public bool ponta; }""",
     """        struct PontoSola { public int i0, i1, i2, i3; public Vector3 p0, p1, p2, p3; public float w0, w1, w2, w3, s; public bool ponta, cont; }   // cont: ponto do CONTORNO do pé (v6d), fora da sola"""),
    ("""                    foreach (int j in todos)
                    {
                        var w = bw[ix[j]]; var v = vs[ix[j]]; var q = new PontoSola { ponta = ehPonta[w.boneIndex0] };""",
     """                    // 26/11/2026 (v6d, carrinho do PES): o CONTORNO do pé inteiro — o vértice extremo em 26 direções (lateral, peito do pé, calcanhar)
                    var soContorno = new System.Collections.Generic.HashSet<int>();
                    for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dy == 0 && dz == 0) continue; var dirC = new Vector3(dx, dy, dz).normalized; int melhorC = -1; float mvC = float.NegativeInfinity;
                        for (int j = 0; j < mo.Count; j++) { float vC = Vector3.Dot(mo[j], dirC); if (vC > mvC) { mvC = vC; melhorC = j; } }
                        if (melhorC >= 0 && todos.Add(melhorC)) soContorno.Add(melhorC);
                    }
                    foreach (int j in todos)
                    {
                        var w = bw[ix[j]]; var v = vs[ix[j]]; var q = new PontoSola { ponta = ehPonta[w.boneIndex0], cont = soContorno.Contains(j) };"""),
    ("""                    float y = 0f; Vector4 l;""",
     """                    if (ps[i].cont && !ContornoDoPe) { ySola[i] = float.MaxValue; continue; }   // v6d: contorno desligado pela chave
                    float y = 0f; Vector4 l;"""),
    ("""            var antes = quadril.localPosition;
            Ajustar();
""",
     """            var antes = quadril.localPosition;
            // 26/11/2026 (v6d, uma conta por quadro): com pose calculada no quadro anterior a pose vai ser reescrita e o AjustarDepoisDaPose refaz tudo
            if (UmaContaPorQuadro && Time.frameCount - quadroPose <= 1) { quadroPuloLate = Time.frameCount; ContasPuladas++; return; }
            Ajustar(); GuardarPose();
"""),
    ("""            LimitarTornozelos(); Ajustar(); AfastarBracosDoTronco();   // P04 FIX6
""",
     """            LimitarTornozelos(); Ajustar(); AfastarBracosDoTronco();   // P04 FIX6
            GuardarPose();   // v6d
"""),
    ("""            quadril.position += Vector3.up * (ajuste + correcaoMalha);   // P04 FIX10: + resíduo medido na malha do calçado
""",
     """            quadril.position += Vector3.up * (ajuste + correcaoMalha);   // P04 FIX10: + resíduo medido na malha do calçado
            FolgaAposAjuste = pelaMalha ? fMalha + ajuste : float.NaN; quadroAjuste = Time.frameCount;   // v6d: para o passo final e para o medidor
"""),
    ("""        public void SubirSeEntrou()
        {
            if (anim == null || quadril == null || solaPe < 0f || suspenso || pesoDeitado > 0f || !anim.gameObject.activeInHierarchy) return;
            float f = FolgaDaMalha(); if (f == float.MaxValue) return;
            float sobe = FOLGA_ALVO - f; if (sobe <= 0.0002f || sobe > SUBIR_MAX) return;
            quadril.position += Vector3.up * sobe; SubidasFinais++;
            if (quadrilDeixado.HasValue) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }   // a marca do "Animator não escreveu" acompanha
        }
""",
     """        public void SubirSeEntrou()
        {
            if (anim == null || quadril == null || solaPe < 0f || suspenso || pesoDeitado > 0f || !anim.gameObject.activeInHierarchy) return;
            // v6d: o LateUpdate pulou o Ajustar esperando a pose calculada e ela não veio neste quadro -> ajusta aqui
            if (quadroPuloLate == Time.frameCount && quadroAjuste != Time.frameCount) { Ajustar(); GuardarPose(); }
            // v6d (uma conta por quadro): ninguém escreveu a pose depois do Ajustar -> a folga é a que ele deixou
            if (UmaContaPorQuadro && temGuarda && quadroAjuste == Time.frameCount && peE != null && peD != null
                && quadril.position == guardaQuadril && quadril.rotation == guardaRotQ && peE.position == guardaPeE && peD.position == guardaPeD && peE.rotation == guardaRotE && peD.rotation == guardaRotD)
            { FolgaAposLimitador = FolgaFinal = FolgaAposAjuste; ContasPuladas++; quadrosNoAr = 0; pesoDescer = 0f; return; }
            float f = FolgaDaMalha(); if (f == float.MaxValue) return;
            FolgaAposLimitador = FolgaFinal = f;
            float sobe = FOLGA_ALVO - f;
            if (sobe > 0.0002f)
            {
                quadrosNoAr = 0; pesoDescer = 0f; if (sobe > SUBIR_MAX) return;
                quadril.position += Vector3.up * sobe; SubidasFinais++; FolgaFinal = FOLGA_ALVO;
            }
            else if (DescerNoFinal && sobe < -0.001f)
            {
                bool pes = TocandoPes(); float desce = 0f;
                // (a) o Ajustar deixou no chão e alguém levantou depois (limitador de juntas), sem clipe do PES: desce na hora
                if (!pes && !correndoQ && quadroAjuste == Time.frameCount && !float.IsNaN(FolgaAposAjuste) && FolgaAposAjuste <= FOLGA_ALVO + 0.001f) { desce = -sobe; quadrosNoAr = 0; pesoDescer = 0f; }
                else
                {
                    // (b) parado, pé mais baixo no ar há DESCER_PARADO_QUADROS quadros, sem clipe de salto: desce aos poucos (entra e sai em 0,2 s)
                    bool cond = vBaseQ < DESCER_PARADO_V && f > DESCER_PARADO_MM && !ClipeDeSalto();
                    quadrosNoAr = cond ? quadrosNoAr + 1 : 0;
                    pesoDescer = Mathf.MoveTowards(pesoDescer, cond && quadrosNoAr >= DESCER_PARADO_QUADROS ? 1f : 0f, Time.deltaTime / 0.2f);
                    desce = -sobe * pesoDescer;
                }
                if (desce > 0.0002f && desce <= DESCER_MAX) { quadril.position += Vector3.down * desce; DescidasFinais++; FolgaFinal = f - desce; }
            }
            else { quadrosNoAr = 0; pesoDescer = 0f; }
            if (quadrilDeixado.HasValue) { quadrilDeixado = quadril.localPosition; rotDeixada = quadril.localRotation; }   // a marca do "Animator não escreveu" acompanha
        }

        // ---- 26/11/2026 (P04 SOLA DO APOIO v6d): uma conta por quadro, contorno do pé, descida no passo final, alturas por etapa.
        /// <summary>Chaves (para medir antes × agora no mesmo Play): false = como antes da v6d.</summary>
        public static bool UmaContaPorQuadro = true, ContornoDoPe = true, DescerNoFinal = true;
        /// <summary>Para o medidor (todos os NPCs): contas da sola puladas, descidas do passo final.</summary>
        public static int ContasPuladas, DescidasFinais;
        /// <summary>m: descida máxima do passo final; m/s do corpo para "parado"; m no ar para contar; quadros seguidos no ar antes de descer.</summary>
        public static float DESCER_MAX = 0.10f, DESCER_PARADO_V = 0.1f, DESCER_PARADO_MM = 0.008f; public static int DESCER_PARADO_QUADROS = 6;
        /// <summary>Para o medidor, por NPC e no mesmo quadro: folga do ponto mais baixo da sola depois do Ajustar (10050 ou 20000), depois do
        /// limitador de juntas (lida em 20700 antes de agir) e no fim. NaN = sem os pontos da sola.</summary>
        public float FolgaAposAjuste { get; private set; } = float.NaN;
        public float FolgaAposLimitador { get; private set; } = float.NaN;
        public float FolgaFinal { get; private set; } = float.NaN;
        Vector3 guardaQuadril, guardaPeE, guardaPeD; Quaternion guardaRotQ, guardaRotE, guardaRotD; bool temGuarda;
        int quadroAjuste = -1, quadroPuloLate = -1, quadrosNoAr; float pesoDescer, proxBuscaToc; FutebolPES.TocadorPES tocPes;

        /// <summary>Guarda como o Ajustar deixou o quadril e os dois pés (para o passo final saber se alguém escreveu a pose depois).</summary>
        void GuardarPose()
        {
            if (quadril == null || peE == null || peD == null) { temGuarda = false; return; }
            guardaQuadril = quadril.position; guardaRotQ = quadril.rotation; guardaPeE = peE.position; guardaRotE = peE.rotation; guardaPeD = peD.position; guardaRotD = peD.rotation; temGuarda = true;
        }

        bool TocandoPes()
        {
            if (Time.time >= proxBuscaToc) { proxBuscaToc = Time.time + 1f; if (tocPes == null) tocPes = GetComponent<FutebolPES.TocadorPES>(); }
            return tocPes != null && tocPes.isActiveAndEnabled && tocPes.TocandoPES;
        }

        /// <summary>O clipe do PES que toca é de salto/cabeceio/ponte/voleio (o corpo no ar faz parte do clipe).</summary>
        bool ClipeDeSalto()
        {
            if (!TocandoPes() || tocPes.Atual == null) return false;
            var c = ((tocPes.Atual.pasta ?? "") + "/" + (tocPes.Atual.nome ?? "")).ToLowerInvariant();
            return c.Contains("salt") || c.Contains("pul") || c.Contains("cabec") || c.Contains("ponte") || c.Contains("voleio") || c.Contains("bicicleta") || c.Contains("comemor");
        }
"""),
]
TROCAS = DEGRAU if "--so-degrau" in sys.argv else FAIXA if "--so-faixa" in sys.argv else DEGRAU + FAIXA + PASSO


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
        copia = os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v6d' if desfazer else '_antes_v6d'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v6d: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
