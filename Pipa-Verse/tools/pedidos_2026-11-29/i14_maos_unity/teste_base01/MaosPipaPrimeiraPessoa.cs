using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04): braços do avatar do jogador na PRIMEIRA PESSOA empinando (composição do vídeo "Jogabilidade da pipa": carretel
    /// grande na mão esquerda, no canto de baixo à esquerda; mão direita com a linha em pinça, levantada para o lado da pipa; céu
    /// ocupando a tela). Pose calculada nos ossos, sobre a pose aprovada do empinar (pose_empinar_lados), sem clipe novo.
    /// <para>Como a lei do CLAUDE.md manda (classe Biomecanica, limites espelhados aqui):</para>
    /// <list type="bullet">
    /// <item>Cotovelo: o antebraço só gira em volta da DOBRADIÇA do cotovelo medida na pose aprovada (eixo cotovelo do próprio
    /// clipe, no referencial do braço) — nunca torce; flexão presa em 5…140° (lei 0…145°).</item>
    /// <item>Ombro: o braço inteiro gira para levar o punho ao alvo e o cotovelo aponta para baixo/fora; a mão nunca passa de
    /// <c>elevacaoMaxMao</c> acima do ombro (com a pipa muito alta as mãos saem por baixo da tela, como no vídeo).</item>
    /// <item>Punho: parte da relação mão/antebraço da pose aprovada; o ajuste para os dedos apontarem a linha é limitado e depois o
    /// punho é medido como na Biomecanica (direção antebraço × direção da mão, decomposta em flexão/extensão e desvio
    /// radial/ulnar pelo eixo dos nós dos dedos) e preso em ±70° / ±25° (lei ±80° / ±30°). Nada de torção nova no punho.</item>
    /// <item>Nenhum membro entra no corpo: a mão fica à frente do peito a folga calculada da malha (<see cref="FolgaPeitoD"/>).</item>
    /// <item>Torção: a do punho em volta do antebraço é repartida nos ossos ForeArmTwist (nenhum passa de 36°); o que não cabe, o punho
    /// volta (<see cref="RepartirTorcao"/>).</item>
    /// </list>
    /// Não é MonoBehaviour: o <see cref="CarretelNaMao"/> chama no LateUpdate dele (depois da pose), antes de desenhar o trecho da linha.
    /// </summary>
    public class MaosPipaPrimeiraPessoa
    {
        /// <summary>Limites usados (graus): margem dentro da lei (cotovelo 0…145, punho ±80/±30).</summary>
        public const float COTOVELO_MIN = 5f, COTOVELO_MAX = 140f, PUNHO_FLEX = 70f, PUNHO_DESVIO = 25f;
        /// <summary>Torção máxima (graus) de cada osso ForeArmTwist e do punho em relação ao último Twist (lei: ≤ 36°).</summary>
        public const float TWIST_MAX = 36f;

        // ---- 26/11 (CQ): folgas CALCULADAS da malha do próprio avatar (nada de número achado por tentativa). A cada 30 quadros, os
        // vértices das malhas de pele do avatar (corpo e roupa) dominados pelos ossos da mão/antebraço/peito vão para o mundo pela
        // pele rígida do osso dominante (osso × bindpose × vértice) e:
        //   raioBraco  = max distância de um vértice da mão/antebraço à linha dos ossos cotovelo → punho → nó do dedo médio + margem
        //   frentePeito = max (vértice do peito − osso UpperChest) · frente do corpo
        //   folgaPeito = frentePeito + raioBraco                        (o braço inteiro fica à frente da superfície do peito)
        //   folgaCarretel = max a_v + margem, a_v = (v − centroPalma)·eixoX, só dos vértices com raio ao eixo ≤ raioCarretel
        //                                                               (a face do carretel fica além do vértice mais saliente da mão)
        // margem = AjustesPipaJogador.margemContato (2 mm ⇒ contato ≤ 8 mm por construção).
        /// <summary>Raio (m) do braço direito / esquerdo em volta dos ossos (calculado da malha).</summary>
        public float RaioBracoD { get; private set; } = -1f;
        public float RaioBracoE { get; private set; } = -1f;
        /// <summary>Folga (m) mínima da mão à frente do osso do peito, por braço (calculada).</summary>
        public float FolgaPeitoD { get; private set; }
        public float FolgaPeitoE { get; private set; }
        /// <summary>Do centro da palma esquerda à face de perto do carretel, no eixo dele (m, calculada).</summary>
        public float FolgaCarretel { get; private set; }
        /// <summary>Diagnóstico: torção total mão × antebraço (graus) e a de cada osso Twist, depois da repartição (D e E).</summary>
        public string TorcaoTexto => sbTorcao.ToString();
        readonly System.Text.StringBuilder sbTorcao = new System.Text.StringBuilder(160);

        /// <summary>Peso da pose calculada (entra/sai em 0,3 s).</summary>
        public float Peso { get; private set; }
        /// <summary>Centro do carretel e rotação base (eixo de giro = X local) para este quadro.</summary>
        public Vector3 CentroCarretel { get; private set; }
        public Quaternion RotCarretel { get; private set; } = Quaternion.identity;
        /// <summary>Diagnóstico: cotovelos (flexão) e punhos (flexão/desvio) medidos nos ossos agora (calculado só quando lido).</summary>
        public string Juntas => animUsado != null ? MedirJuntas(animUsado) : "";
        Animator animUsado;

        float ladoS, puxS, solS, recS, circulo;
        bool temCarretel;

        /// <summary>
        /// Um quadro. <paramref name="ativo"/> = primeira pessoa com a pipa na mão (o peso sobe/desce suave). Devolve se mexeu nos ossos.
        /// </summary>
        /// <param name="maoEsq">Medida da mão esquerda (<see cref="Mao.Medir"/>: centro da palma e eixo polegar–mindinho).</param>
        /// <param name="meiaLargura">Do centro do carretel à face dele no eixo X (m; a maior das duas).</param>
        /// <param name="raioCarretel">Raio externo do carretel (m).</param>
        public bool Aplicar(Animator an, Transform corpo, Camera cam, Vector3 pipa, AjustesPipaJogador aj, bool ativo,
                            float lado, bool puxando, bool soltando, bool recolhendo, float dt, Mao maoEsq, float meiaLargura, float raioCarretel)
        {
            Peso = Mathf.MoveTowards(Peso, ativo ? 1f : 0f, dt / 0.3f);
            if (Peso <= 0f || an == null || cam == null || aj == null || !an.isHuman) { temCarretel = false; RestaurarTorcao(); return false; }
            if (an != animUsado) { malha = null; corpoVisto = null; RestaurarTorcao(); torD = torE = null; RaioBracoD = RaioBracoE = -1f; }
            float margem = Mathf.Max(0f, aj.margemContato);
            if (RaioBracoD < 0f || Time.frameCount >= proximaMedida) { MedirMalha(an, corpo, maoEsq, raioCarretel, margem); proximaMedida = Time.frameCount + 30; }
            float k = 1f - Mathf.Exp(-Mathf.Max(0.5f, aj.respostaMaos) * dt);
            ladoS += (Mathf.Clamp(lado, -1f, 1f) - ladoS) * k;
            puxS += ((puxando ? 1f : 0f) - puxS) * k;
            solS += ((soltando ? 1f : 0f) - solS) * k;
            recS += ((recolhendo ? 1f : 0f) - recS) * k;
            circulo += dt * 2f * Mathf.PI * 1.5f * recS;   // recolhendo: 1,5 volta/s em volta do carretel

            var ct = cam.transform;
            // 29/11/2026 (i01): as mãos se compõem na ÂNCORA da primeira pessoa (o lugar da câmera antes do afastamento do
            // CameraRig) — a câmera recua para mostrar mãos e carretel inteiros e as mãos ficam exatamente onde eram
            Vector3 olho = CameraRig.AncoraMaosFP ?? ct.position, cf = ct.forward, cu = ct.up, cr = ct.right;
            // 26/11 (conferência T04): as mãos se compõem numa câmera de no máximo pitchMaosMax (braço de 0,41 m do Genies): olhando
            // mais para cima, as mãos saem por baixo da tela em vez de o braço esticar travado para o alto
            var fh = Vector3.ProjectOnPlane(cf, Vector3.up); fh = fh.sqrMagnitude > 1e-6f ? fh.normalized : -cu;
            float pitch = Mathf.Asin(Mathf.Clamp(cf.y, -1f, 1f)), pm = Mathf.Min(pitch, aj.pitchMaosMax * Mathf.Deg2Rad);
            var cfm = fh * Mathf.Cos(pm) + Vector3.up * Mathf.Sin(pm); var cum = -fh * Mathf.Sin(pm) + Vector3.up * Mathf.Cos(pm);
            Vector3 Tela(Vector3 v) => olho + cr * v.x + cum * v.y + cfm * v.z;

            var peito = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            var frenteCorpo = corpo != null ? corpo.forward : cf; frenteCorpo.y = 0f;
            frenteCorpo = frenteCorpo.sqrMagnitude > 1e-4f ? frenteCorpo.normalized : Vector3.forward;

            // ---- mão esquerda: o carretel no canto de baixo à esquerda
            var alvoE = Tela(aj.carretelTela);
            bool okE = Braco(an, false, alvoE, Vector3.zero, frenteCorpo, peito, aj, cum, cr, Peso, 1f);
            // 26/11 (conferência T04): o carretel fica PRESO NA MÃO (era no espaço da câmera: entrava 29 mm na mão). Eixo X = eixo
            // polegar–mindinho da palma, para o lado do polegar; a face do carretel a FolgaCarretel do centro da palma (calculada da
            // malha: além do vértice mais saliente da mão/antebraço dentro do raio do carretel + margem)
            var polegarE = an.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
            if (okE && maoEsq != null && maoEsq.osso != null)
            {
                var c = maoEsq.Centro; var lat = maoEsq.Lateral;
                if (polegarE != null && Vector3.Dot(lat, polegarE.position - c) < 0f) lat = -lat;
                CentroCarretel = c + lat * (meiaLargura + FolgaCarretel);
                var cima = Vector3.ProjectOnPlane(cu, lat); if (cima.sqrMagnitude < 1e-6f) cima = Vector3.ProjectOnPlane(cf, lat);
                cima.Normalize();
                RotCarretel = Quaternion.LookRotation(Vector3.Cross(lat, cima), cima);   // X local = lat, Y = cima
                temCarretel = true;
            }
            else temCarretel = false;

            // ---- mão direita: pinça da linha
            var tela = aj.maoLinhaTela + new Vector3(ladoS * aj.ladoMao, 0f, 0f);
            var alvoD = Tela(tela);
            var dk = pipa - alvoD; dk = dk.sqrMagnitude > 1e-6f ? dk.normalized : cf;
            alvoD += Vector3.ProjectOnPlane(dk, cfm) * (aj.maoSegueLinha * 0.12f);          // segue a pipa na tela
            alvoD += (-cfm * 0.55f - cum * 0.45f).normalized * (aj.puxadaMao * puxS);      // puxada: para trás e para baixo
            alvoD += dk * (aj.darLinhaMao * solS);                                          // dando linha: para frente, para a pipa
            if (recS > 0.001f && temCarretel)
            {
                // recolhendo: a mão gira junto da face de fora do carretel enrolando a linha (plano perpendicular ao eixo X)
                var eixo = RotCarretel * Vector3.right;
                var u = Vector3.Cross(eixo, cf); if (u.sqrMagnitude < 1e-4f) u = cu; u.Normalize();
                var v = Vector3.Cross(eixo, u).normalized;
                // centro do giro: além da face de fora o raio do braço (a mão inteira fica fora do carretel)
                var giro = CentroCarretel + eixo * (meiaLargura + RaioBracoD) + (u * Mathf.Cos(circulo) + v * Mathf.Sin(circulo)) * 0.06f;
                alvoD = Vector3.Lerp(alvoD, giro, recS);
            }
            // nada entra em nada: a pinça fica fora do carretel (cilindro do carretel + raio do braço calculado)
            if (temCarretel)
            {
                var ex = RotCarretel * Vector3.right;
                alvoD = ForaDoCarretel(alvoD, CentroCarretel, ex, meiaLargura, raioCarretel, RaioBracoD);
                // o antebraço também: a reta ombro → pinça (onde o braço passa) fica fora do carretel + raio do braço
                var ombroD = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (ombroD != null)
                {
                    var maior = Vector3.zero;
                    for (int i = 5; i <= 10; i++)
                    {
                        var q = Vector3.Lerp(ombroD.position, alvoD, i / 10f);
                        var dq = ForaDoCarretel(q, CentroCarretel, ex, meiaLargura, raioCarretel, RaioBracoD) - q;
                        if (dq.sqrMagnitude > maior.sqrMagnitude) maior = dq;
                    }
                    alvoD += maior;
                }
            }
            var dedosAlvo = (dk * 0.6f + cu * 0.4f).normalized;
            bool okD = Braco(an, true, alvoD, dedosAlvo, frenteCorpo, peito, aj, cum, cr, Peso, 1f);
            // conferido nos ossos já posados: antebraço e mão (cotovelo → punho → nó do dedo médio) fora do carretel + raio do braço;
            // se encostou, a pinça anda o que falta e o braço é refeito (até 2 vezes; só com a pose inteira, peso 1)
            if (okD && temCarretel && Peso >= 0.999f)
            {
                var cot = an.GetBoneTransform(HumanBodyBones.RightLowerArm); var pun = an.GetBoneTransform(HumanBodyBones.RightHand);
                var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                var ex = RotCarretel * Vector3.right;
                for (int volta = 0; volta < 2 && cot != null && pun != null && med != null; volta++)
                {
                    var maior = Vector3.zero;
                    for (int i = 0; i <= 12; i++)
                    {
                        var q = i <= 8 ? Vector3.Lerp(cot.position, pun.position, i / 8f) : Vector3.Lerp(pun.position, med.position, (i - 8) / 4f);
                        var dq = ForaDoCarretel(q, CentroCarretel, ex, meiaLargura, raioCarretel, RaioBracoD) - q;
                        if (dq.sqrMagnitude > maior.sqrMagnitude) maior = dq;
                    }
                    if (maior.sqrMagnitude < 1e-6f) break;
                    alvoD += maior * 1.2f;
                    Braco(an, true, alvoD, dedosAlvo, frenteCorpo, peito, aj, cum, cr, Peso, 1f);
                }
            }
            // torção mão × antebraço repartida nos ForeArmTwist (cada um ≤ 36°; o que não cabe, o punho volta)
            var sb = sbTorcao; sb.Length = 0;
            torcaoPosta = true;
            if (okD) RepartirTorcao(an, true, ref torD, sb);
            if (okE) RepartirTorcao(an, false, ref torE, sb);
            animUsado = an;
            // 29/11/2026 (i01): o que a câmera precisa mostrar inteiro (relativo à âncora; o CameraRig usa no quadro seguinte)
            if (okD || okE)
            {
                Ativa = this; QuadroPontos = Time.frameCount;
                var punhoD = an.GetBoneTransform(HumanBodyBones.RightHand);
                PincaRel = alvoD - olho;
                PunhoRel = (punhoD != null ? punhoD.position : alvoD) - olho;
                RaioMaoVista = Mathf.Max(0.03f, RaioBracoD);
                TemCarretelVisto = temCarretel;
                CarretelRel = CentroCarretel - olho;
                RaioCarretelVisto = Mathf.Sqrt(raioCarretel * raioCarretel + meiaLargura * meiaLargura);
            }
            return okE || okD;
        }

        // ================================================================ 02/12/2026 (lote 01/12, item 1): braços da corrida
        // Eduardo (01/12): "a visão de primeira pessoa tinha que aparecer os braços pelo menos quando corre pra ficar mais interativo".
        // Andando/correndo sem pipa em 1ª pessoa os braços do clipe aprovado (correr / andar_jogador) ficavam 45–60° abaixo do centro da
        // tela, fora do campo de visão. Aqui a pose de partida é a do CLIPE que está tocando: a cada quadro lê-se a mão já posada e, pela
        // FASE do balanço (quanto a mão está à frente do ombro, entre o mais atrás e o mais à frente vistos no ciclo), o alvo da mão vai
        // da posição do clipe (mão atrás: fica como o clipe, fora da tela por baixo) ao canto de baixo da tela (mão à frente:
        // <see cref="AjustesPipaJogador.maoCorridaTela"/>, espelhado para a esquerda). Ritmo, amplitude e alternância braço/perna
        // continuam os do clipe (e a velocidade dele já acompanha a do corpo). O braço vai ao alvo pelo mesmo <see cref="Braco"/> do
        // empinar (cotovelo só na dobradiça do clipe 5…140°, punho do clipe preso ±70/±25, torção nos ForeArmTwist ≤ 36°, folga do peito
        // calculada da malha com a mão à frente do corpo).

        /// <summary>Peso dos braços da corrida (entra/sai em 0,3 s; 0 = só o clipe).</summary>
        public float PesoCorrida { get; private set; }
        /// <summary>Fase do balanço de cada mão agora (0 = mais atrás do ciclo, 1 = mais à frente), diagnóstico.</summary>
        public float FaseD { get; private set; }
        public float FaseE { get; private set; }
        float frMaxD, frMinD, frMaxE, frMinE; bool extremosPostos;
        /// <summary>Quanto (m/s) o mais à frente/mais atrás visto no ciclo "esquece" (acompanha a troca andar ↔ correr).</summary>
        const float ESQUECER_EXTREMO = 0.1f;

        /// <summary>Com a pipa na mão (ramo do empinar) os braços da corrida saem na hora: o empinar fica idêntico ao de antes.</summary>
        public void ZerarCorrida() { PesoCorrida = 0f; extremosPostos = false; }

        /// <summary>
        /// Um quadro dos braços da corrida. <paramref name="pesoAlvo"/> = 0 desliga (3ª pessoa, parado, pulando, nadando, escada,
        /// bike/skate, pipa na mão); 1 = correndo; <see cref="AjustesPipaJogador.pesoMaosAndar"/> andando. Devolve se mexeu nos ossos.
        /// </summary>
        public bool AplicarCorrida(Animator an, Transform corpo, Camera cam, AjustesPipaJogador aj, float pesoAlvo, float dt)
        {
            PesoCorrida = Mathf.MoveTowards(PesoCorrida, Mathf.Clamp01(pesoAlvo), dt / 0.3f);
            if (PesoCorrida <= 0f || an == null || cam == null || aj == null || !an.isHuman)
            {
                extremosPostos = false; FaseD = FaseE = 0f;
                if (Peso <= 0f) RestaurarTorcao();
                return false;
            }
            if (an != animUsado) { malha = null; corpoVisto = null; RestaurarTorcao(); torD = torE = null; RaioBracoD = RaioBracoE = -1f; }
            float margem = Mathf.Max(0f, aj.margemContato);
            if (RaioBracoD < 0f || Time.frameCount >= proximaMedida) { MedirMalha(an, corpo, null, 0f, margem); proximaMedida = Time.frameCount + 30; }

            var ct = cam.transform;
            Vector3 olho = ct.position, cf = ct.forward, cu = ct.up, cr = ct.right;
            // as mãos se compõem numa câmera de no máximo ±pitchMaosCorrida: olhando mais para cima elas saem por baixo da tela (o braço
            // não sobe atrás da mira), olhando mais para baixo elas já aparecem sozinhas
            var fh = Vector3.ProjectOnPlane(cf, Vector3.up); fh = fh.sqrMagnitude > 1e-6f ? fh.normalized : -cu;
            float lim = Mathf.Max(0f, aj.pitchMaosCorrida) * Mathf.Deg2Rad;
            float pm = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(cf.y, -1f, 1f)), -lim, lim);
            var cfm = fh * Mathf.Cos(pm) + Vector3.up * Mathf.Sin(pm); var cum = -fh * Mathf.Sin(pm) + Vector3.up * Mathf.Cos(pm);

            var peito = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            var frenteCorpo = corpo != null ? corpo.forward : fh; frenteCorpo.y = 0f;
            frenteCorpo = frenteCorpo.sqrMagnitude > 1e-4f ? frenteCorpo.normalized : fh;

            bool ok = false;
            for (int b = 0; b < 2; b++)
            {
                bool direito = b == 0;
                var o = direito ? OssosD : OssosE;
                var A = an.GetBoneTransform(o[0]); var C = an.GetBoneTransform(o[2]);
                if (A == null || C == null) continue;
                // fase do balanço pela mão do CLIPE (antes de mexer): à frente do ombro, entre os extremos vistos
                float f = Vector3.Dot(C.position - A.position, frenteCorpo);
                if (!extremosPostos) { frMaxD = frMinD = frMaxE = frMinE = f; }
                float mx = direito ? frMaxD : frMaxE, mn = direito ? frMinD : frMinE;
                mx = Mathf.Max(f, mx - ESQUECER_EXTREMO * dt); mn = Mathf.Min(f, mn + ESQUECER_EXTREMO * dt);
                if (direito) { frMaxD = mx; frMinD = mn; } else { frMaxE = mx; frMinE = mn; }
                float amp = mx - mn;
                float t = amp > 0.05f ? Mathf.Clamp01((f - mn) / amp) : 0f;
                t = t * t * (3f - 2f * t);
                if (direito) FaseD = t; else FaseE = t;
                // o mais à frente do balanço vai para o canto de baixo da tela; atrás fica o clipe
                var tela = aj.maoCorridaTela; if (!direito) tela.x = -tela.x;
                var alvoTela = olho + cr * tela.x + cum * tela.y + cfm * tela.z;
                var alvo = Vector3.Lerp(C.position, alvoTela, t);
                float w = PesoCorrida * Mathf.Clamp01(t * 2f);   // mão atrás = pose do clipe intacta
                if (w > 0f) ok |= Braco(an, direito, alvo, Vector3.zero, frenteCorpo, peito, aj, cum, cr, w, t);
            }
            extremosPostos = true;
            // torção mão × antebraço repartida nos ForeArmTwist (cada um ≤ 36°), nos dois braços enquanto o modo está ligado
            var sb = sbTorcao; sb.Length = 0;
            torcaoPosta = true;
            RepartirTorcao(an, true, ref torD, sb);
            RepartirTorcao(an, false, ref torE, sb);
            animUsado = an;
            return ok;
        }

        /// <summary>
        /// Conferência (lei do CLAUDE.md, "nenhum membro entra no corpo"): a menor distância (m) de um vértice VISÍVEL do tronco/pescoço/
        /// ombros (fora os braços, a mesma lista do <see cref="AfastamentoLivre"/>) aos ossos do antebraço (cotovelo → punho) e da mão
        /// (punho → nó do dedo médio) de cada lado, menos o raio do braço medido da malha (<see cref="RaioBracoD"/>/E, conservador: o
        /// maior raio). Negativo = o tronco chegou mais perto do osso do que a superfície do braço = possível colisão.
        /// </summary>
        public string FolgaBracoTronco()
        {
            var an = animUsado;
            if (an == null) return "";
            if (corpoVisto == null || corpoDe != an) { corpoVisto = PrepararCorpo(an); corpoDe = an; }
            var dc = corpoVisto;
            var sb = new System.Text.StringBuilder();
            for (int b = 0; b < 2; b++)
            {
                var o = b == 0 ? OssosD : OssosE;
                Transform B = an.GetBoneTransform(o[1]), C = an.GetBoneTransform(o[2]), M = an.GetBoneTransform(o[3]);
                if (B == null || C == null || M == null) continue;
                float menor = float.MaxValue; string quem = "";
                for (int i = 0; i < dc.n; i++)
                {
                    var rd = dc.rend[dc.qual[i]];
                    if (rd == null || !rd.enabled || rd.forceRenderingOff || !rd.gameObject.activeInHierarchy || dc.osso[i] == null) continue;
                    var p = dc.osso[i].localToWorldMatrix.MultiplyPoint3x4(dc.local[i]);
                    float d = Mathf.Min(DistSegmento(p, B.position, C.position), DistSegmento(p, C.position, M.position));
                    if (d < menor) { menor = d; quem = rd.name + "/" + dc.osso[i].name; }
                }
                float raio = b == 0 ? RaioBracoD : RaioBracoE;
                sb.Append(b == 0 ? "D" : "E").Append($" tronco→osso {menor * 1000f:F0} mm − raio {raio * 1000f:F0} mm = {(menor - raio) * 1000f:F0} mm ({quem}); ");
            }
            return sb.ToString();
        }

        // ================================================================ 29/11/2026 (i01): câmera da primeira pessoa mais afastada
        /// <summary>As mãos da primeira pessoa em uso (a última que aplicou a pose); o <see cref="CameraRig"/> lê os pontos abaixo.</summary>
        public static MaosPipaPrimeiraPessoa Ativa { get; private set; }
        /// <summary>Quadro em que os pontos abaixo foram postos (o CameraRig ignora pontos de mais de 2 quadros).</summary>
        public int QuadroPontos { get; private set; } = -100;
        /// <summary>Pinça e punho direitos e centro do carretel, relativos à âncora das mãos (<see cref="CameraRig.AncoraMaosFP"/>).</summary>
        public Vector3 PincaRel { get; private set; }
        public Vector3 PunhoRel { get; private set; }
        public Vector3 CarretelRel { get; private set; }
        /// <summary>Raio (m) da esfera em volta da pinça/punho (raio do braço medido da malha) e do carretel (√(raio² + meia largura²)).</summary>
        public float RaioMaoVista { get; private set; }
        public float RaioCarretelVisto { get; private set; }
        public bool TemCarretelVisto { get; private set; }

        class DadosCorpo { public Renderer[] rend; public Transform[] osso; public Vector3[] local; public int[] qual; public int n; }
        DadosCorpo corpoVisto; Animator corpoDe;
        /// <summary>No máximo este tanto de vértices do corpo conferidos por quadro (amostra uniforme; vão de ~2 cm na pele do Genies).</summary>
        const int MAX_VERTICES_CORPO = 6000;
        /// <summary>Folga (m) tirada do afastamento livre (a amostra pode pular um vértice entre dois conferidos).</summary>
        const float FOLGA_CORPO = 0.01f;

        /// <summary>
        /// Vértices do tronco para cima (descendentes do osso Spine, FORA os braços: UpperArm e tudo abaixo dele) de todas as malhas de
        /// pele do avatar, no espaço do osso dominante (bindpose), mais os 8 cantos da caixa de cada malha rígida presa nesses ossos
        /// (mochila, acessórios). Pernas e quadril ficam de fora (abaixo do olhar).
        /// </summary>
        static DadosCorpo PrepararCorpo(Animator an)
        {
            var spine = an.GetBoneTransform(HumanBodyBones.Spine);
            var bD = an.GetBoneTransform(HumanBodyBones.RightUpperArm); var bE = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var dc = new DadosCorpo(); var rs = new System.Collections.Generic.List<Renderer>();
            var os = new System.Collections.Generic.List<Transform>(); var ls = new System.Collections.Generic.List<Vector3>(); var qs = new System.Collections.Generic.List<int>();
            if (spine == null) { dc.rend = new Renderer[0]; dc.osso = new Transform[0]; dc.local = new Vector3[0]; dc.qual = new int[0]; return dc; }
            bool Tronco(Transform t) => t != null && t.IsChildOf(spine) && !(bD != null && t.IsChildOf(bD)) && !(bE != null && t.IsChildOf(bE));
            var todos = new System.Collections.Generic.List<(Transform, Vector3, int)>();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = smr.sharedMesh;
                if (m == null || !m.isReadable) continue;
                var bones = smr.bones; var bp = m.bindposes; var bw = m.boneWeights; var vs = m.vertices;
                if (bw.Length != vs.Length || bp.Length != bones.Length) continue;
                var ok = new bool[bones.Length];
                for (int i = 0; i < bones.Length; i++) ok[i] = Tronco(bones[i]);
                int ir = rs.Count; bool usou = false;
                for (int v = 0; v < vs.Length; v++)
                {
                    var w = bw[v]; int b = w.boneIndex0; float pw = w.weight0;
                    if (w.weight1 > pw) { b = w.boneIndex1; pw = w.weight1; }
                    if (w.weight2 > pw) { b = w.boneIndex2; pw = w.weight2; }
                    if (w.weight3 > pw) { b = w.boneIndex3; }
                    if (b < 0 || b >= bones.Length || !ok[b]) continue;
                    todos.Add((bones[b], bp[b].MultiplyPoint3x4(vs[v]), ir)); usou = true;
                }
                if (usou) rs.Add(smr);
            }
            foreach (var mr in an.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !Tronco(mr.transform)) continue;
                var bb = mf.sharedMesh.bounds; int ir = rs.Count; rs.Add(mr);
                for (int c = 0; c < 8; c++)
                    todos.Add((mr.transform, bb.center + Vector3.Scale(bb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)), ir));
            }
            int passo = Mathf.Max(1, Mathf.CeilToInt(todos.Count / (float)MAX_VERTICES_CORPO));
            for (int i = 0; i < todos.Count; i += passo) { os.Add(todos[i].Item1); ls.Add(todos[i].Item2); qs.Add(todos[i].Item3); }
            dc.rend = rs.ToArray(); dc.osso = os.ToArray(); dc.local = ls.ToArray(); dc.qual = qs.ToArray(); dc.n = os.Count;
            return dc;
        }

        /// <summary>
        /// Maior afastamento b (0…<paramref name="teto"/>, m) da câmera para trás ao longo da mira <paramref name="f"/> a partir de
        /// <paramref name="ancora"/> sem que nenhum vértice VISÍVEL do corpo (tronco, pescoço, ombros, mochila; braços fora; peças
        /// escondidas da cabeça fora) entre na imagem. Para cada vértice q = v − âncora: z = q·f, y = q·u, x = q·r; com a câmera em
        /// âncora − f·b ele aparece quando z + b &gt; plano próximo, |y| ≤ tan(fov/2)·(z + b) e |x| ≤ tan(fovH/2)·(z + b), ou seja
        /// a partir de b_v = max(perto − z, |y|/tanV − z, |x|/tanH − z). Vértice já na imagem com b = 0 (o que já se via) não limita.
        /// Livre = min b_v − folga.
        /// </summary>
        public float AfastamentoLivre(Vector3 ancora, Vector3 f, Vector3 u, Vector3 r, float tanV, float tanH, float perto, float teto)
        {
            var an = animUsado;
            if (an == null || teto <= 0f) return 0f;
            if (corpoVisto == null || corpoDe != an) { corpoVisto = PrepararCorpo(an); corpoDe = an; }
            var dc = corpoVisto;
            float livre = teto + FOLGA_CORPO;
            int rAtual = -1; bool rVisivel = false;
            for (int i = 0; i < dc.n; i++)
            {
                int qi = dc.qual[i];
                if (qi != rAtual)
                {
                    rAtual = qi; var rd = dc.rend[qi];
                    rVisivel = rd != null && rd.enabled && !rd.forceRenderingOff && rd.gameObject.activeInHierarchy;
                    if (rd == null) corpoVisto = null;   // a roupa trocou: a lista é refeita na próxima chamada
                }
                if (!rVisivel) continue;
                var o = dc.osso[i]; if (o == null) continue;
                var q = o.localToWorldMatrix.MultiplyPoint3x4(dc.local[i]) - ancora;
                float z = Vector3.Dot(q, f), y = Mathf.Abs(Vector3.Dot(q, u)), x = Mathf.Abs(Vector3.Dot(q, r));
                float bv = Mathf.Max(perto - z, y / tanV - z, x / tanH - z);
                if (bv <= 0f) continue;          // já estava na imagem sem afastar
                if (bv < livre) livre = bv;
            }
            return Mathf.Clamp(livre - FOLGA_CORPO, 0f, teto);
        }

        /// <summary>Ponto empurrado para fora do cilindro do carretel (centro <paramref name="c"/>, eixo <paramref name="x"/>) aumentado de
        /// <paramref name="folga"/>: sai pelo lado mais perto (borda ou face).</summary>
        public static Vector3 ForaDoCarretel(Vector3 p, Vector3 c, Vector3 x, float meia, float raio, float folga)
        {
            var d = p - c; float a = Vector3.Dot(d, x); var r = d - x * a; float lr = r.magnitude;
            float A = meia + folga, R = raio + folga;
            if (Mathf.Abs(a) >= A || lr >= R) return p;
            if (R - lr <= A - Mathf.Abs(a))
            {
                var dir = lr > 1e-5f ? r / lr : Vector3.ProjectOnPlane(Vector3.up, x).normalized;
                return c + x * a + dir * R;
            }
            return c + x * (a >= 0f ? A : -A) + r;
        }

        // ================================================================ 26/11 (CQ): folgas calculadas da malha
        class DadosMalha { public Transform[] osso; public Vector3[] local; public byte[] classe; public int n; }
        DadosMalha malha;
        int proximaMedida;

        /// <summary>Classe do vértice pelo osso dominante: 1 mão E, 2 antebraço E, 3 mão D, 4 antebraço D, 5 peito, 0 resto.</summary>
        static byte Classe(string n)
        {
            if (string.IsNullOrEmpty(n)) return 0;
            if (n.Contains("LeftHand")) return 1;
            if (n.Contains("LeftForeArm")) return 2;
            if (n.Contains("RightHand")) return 3;
            if (n.Contains("RightForeArm")) return 4;
            if (n.StartsWith("Spine2") || n.StartsWith("Spine1")) return 5;
            return 0;
        }

        /// <summary>Vértices das malhas de pele visíveis do avatar (corpo e roupa) que interessam, no espaço do osso dominante (bindpose).</summary>
        static DadosMalha PrepararMalha(Animator an)
        {
            var os = new System.Collections.Generic.List<Transform>(); var ls = new System.Collections.Generic.List<Vector3>(); var cs = new System.Collections.Generic.List<byte>();
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                var m = smr.sharedMesh;
                if (!smr.enabled || m == null || !m.isReadable) continue;
                var bones = smr.bones; var bp = m.bindposes; var bw = m.boneWeights; var vs = m.vertices;
                if (bw.Length != vs.Length || bp.Length != bones.Length) continue;
                var cl = new byte[bones.Length];
                for (int i = 0; i < bones.Length; i++) cl[i] = bones[i] != null ? Classe(bones[i].name) : (byte)0;
                for (int v = 0; v < vs.Length; v++)
                {
                    var w = bw[v]; int b = w.boneIndex0; float pw = w.weight0;
                    if (w.weight1 > pw) { b = w.boneIndex1; pw = w.weight1; }
                    if (w.weight2 > pw) { b = w.boneIndex2; pw = w.weight2; }
                    if (w.weight3 > pw) { b = w.boneIndex3; }
                    if (b < 0 || b >= bones.Length || cl[b] == 0) continue;
                    os.Add(bones[b]); ls.Add(bp[b].MultiplyPoint3x4(vs[v])); cs.Add(cl[b]);
                }
            }
            return new DadosMalha { osso = os.ToArray(), local = ls.ToArray(), classe = cs.ToArray(), n = os.Count };
        }

        static float DistSegmento(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Raios dos braços, folga do peito e folga do carretel pela malha (fórmulas no começo da classe).</summary>
        void MedirMalha(Animator an, Transform corpo, Mao maoEsq, float raioCarretel, float margem)
        {
            if (malha == null) malha = PrepararMalha(an);
            Transform cD = an.GetBoneTransform(HumanBodyBones.RightLowerArm), pD = an.GetBoneTransform(HumanBodyBones.RightHand), mD = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Transform cE = an.GetBoneTransform(HumanBodyBones.LeftLowerArm), pE = an.GetBoneTransform(HumanBodyBones.LeftHand), mE = an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var peito = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            var frente = corpo != null ? corpo.forward : an.transform.forward; frente.y = 0f; frente = frente.sqrMagnitude > 1e-6f ? frente.normalized : Vector3.forward;
            Vector3 c = Vector3.zero, lat = Vector3.right; bool comMao = maoEsq != null && maoEsq.osso != null;
            if (comMao)
            {
                c = maoEsq.Centro; lat = maoEsq.Lateral;
                var pol = an.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
                if (pol != null && Vector3.Dot(lat, pol.position - c) < 0f) lat = -lat;
            }
            float rD = -1f, rE = -1f, frentePeito = 0f, amax = float.NegativeInfinity;
            for (int i = 0; i < malha.n; i++)
            {
                var o = malha.osso[i]; if (o == null) continue;
                var p = o.localToWorldMatrix.MultiplyPoint3x4(malha.local[i]);
                switch (malha.classe[i])
                {
                    case 3: case 4:
                        if (cD != null && pD != null && mD != null) rD = Mathf.Max(rD, Mathf.Min(DistSegmento(p, cD.position, pD.position), DistSegmento(p, pD.position, mD.position)));
                        break;
                    case 1: case 2:
                        if (cE != null && pE != null && mE != null) rE = Mathf.Max(rE, Mathf.Min(DistSegmento(p, cE.position, pE.position), DistSegmento(p, pE.position, mE.position)));
                        if (comMao)
                        {
                            var d = p - c; float a = Vector3.Dot(d, lat);
                            if ((d - lat * a).magnitude <= raioCarretel) amax = Mathf.Max(amax, a);
                        }
                        break;
                    case 5:
                        if (peito != null) frentePeito = Mathf.Max(frentePeito, Vector3.Dot(p - peito.position, frente));
                        break;
                }
            }
            // sem malha legível (não deveria acontecer no Genies): o raio é o da mão pela PCA da palma (Mao.largura = 2·√λ₁)
            float semMalha = comMao ? maoEsq.largura : 0.1f;
            RaioBracoD = (rD >= 0f ? rD : semMalha) + margem;
            RaioBracoE = (rE >= 0f ? rE : semMalha) + margem;
            FolgaPeitoD = frentePeito + RaioBracoD;
            FolgaPeitoE = frentePeito + RaioBracoE;
            FolgaCarretel = float.IsNegativeInfinity(amax) ? (comMao ? 0.5f * maoEsq.largura + margem : margem) : Mathf.Max(margem, amax + margem);
        }

        // ================================================================ 26/11 (CQ): torção repartida nos ForeArmTwist (lei: ≤ 36° cada)
        class Torcao { public Transform ante, mao, maoRef, ultimo; public Transform[] tw; public Quaternion[] rest; public Quaternion relRest; }
        Torcao torD, torE;

        /// <summary>
        /// Acha os ossos ForeArmTwist do lado (filhos do antebraço, do cotovelo para o punho), guarda o giro de repouso deles e a relação
        /// de REPOUSO mão × último Twist pelas bindposes da pele (o "zero" da torção é o repouso do avatar). Nulo se faltar algo.
        /// </summary>
        static Torcao PrepararTorcao(Animator an, bool direito)
        {
            var ante = an.GetBoneTransform(direito ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            var mao = an.GetBoneTransform(direito ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            if (ante == null || mao == null) return null;
            var tws = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < ante.childCount; i++) { var ch = ante.GetChild(i); if (ch.name.Contains("ForeArmTwist")) tws.Add(ch); }
            if (tws.Count == 0) return null;
            tws.Sort((x, y) => (x.position - ante.position).sqrMagnitude.CompareTo((y.position - ante.position).sqrMagnitude));
            var ultimo = tws[tws.Count - 1];
            var maoBind = Tri.Achar(mao, mao.name + "Bind");
            // repouso: rotações de bind (inversa da bindpose) do último Twist e da mão, na mesma malha
            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bones = smr.bones; var bp = smr.sharedMesh.bindposes;
                int iu = System.Array.IndexOf(bones, ultimo);
                var maoRef = maoBind != null && System.Array.IndexOf(bones, maoBind) >= 0 ? maoBind : mao;
                int im = System.Array.IndexOf(bones, maoRef);
                if (iu < 0 || im < 0 || iu >= bp.Length || im >= bp.Length) continue;
                var t = new Torcao { ante = ante, mao = mao, maoRef = maoRef, ultimo = ultimo, tw = tws.ToArray(), rest = new Quaternion[tws.Count] };
                for (int k = 0; k < tws.Count; k++) t.rest[k] = tws[k].localRotation;
                t.relRest = Quaternion.Inverse(bp[iu].inverse.rotation) * bp[im].inverse.rotation;
                return t;
            }
            return null;
        }

        /// <summary>Ângulo (graus, −180…180) da parte de giro de <paramref name="q"/> em volta de <paramref name="eixo"/> (unitário).</summary>
        static float Giro(Quaternion q, Vector3 eixo)
        {
            float a = 2f * Mathf.Atan2(q.x * eixo.x + q.y * eixo.y + q.z * eixo.z, q.w) * Mathf.Rad2Deg;
            return Mathf.Repeat(a + 180f, 360f) - 180f;
        }

        /// <summary>
        /// Torção total T da mão em relação ao antebraço (em volta do eixo cotovelo → punho, zero no repouso). Cabe no máximo 2 × 36°
        /// (último Twist ≤ 36° e punho em relação a ele ≤ 36°): o que passar, a mão volta girando em volta do antebraço (flexão e desvio do
        /// punho não mudam com esse giro). Depois: último Twist = T/2, os de antes na proporção da posição (k/N), punho × último = T/2.
        /// </summary>
        void RepartirTorcao(Animator an, bool direito, ref Torcao t, System.Text.StringBuilder sb)
        {
            if (t == null) t = PrepararTorcao(an, direito);
            if (t == null) return;
            for (int k = 0; k < t.tw.Length; k++) t.tw[k].localRotation = t.rest[k];
            var F = t.mao.position - t.ante.position; if (F.sqrMagnitude < 1e-8f) return; F.Normalize();
            var D = Quaternion.Inverse(t.ultimo.rotation) * t.maoRef.rotation * Quaternion.Inverse(t.relRest);
            float T = Giro(D, Quaternion.Inverse(t.ultimo.rotation) * F);
            float cabe = 2f * TWIST_MAX, volta = 0f;
            if (Mathf.Abs(T) > cabe) { volta = T - Mathf.Sign(T) * cabe; t.mao.rotation = Quaternion.AngleAxis(-volta, F) * t.mao.rotation; T -= volta; }
            float tUlt = Mathf.Clamp(T * 0.5f, -TWIST_MAX, TWIST_MAX);
            var eixoAnte = Quaternion.Inverse(t.ante.rotation) * F;
            int N = t.tw.Length;
            for (int k = 0; k < N; k++) t.tw[k].localRotation = Quaternion.AngleAxis(tUlt * (k + 1) / N, eixoAnte) * t.rest[k];
            sb.Append(direito ? "D" : "E").Append($" total {T + volta:F0}° → punho volta {volta:F0}°, Twist(último) {tUlt:F0}°, punho×Twist {T - tUlt:F0}°; ");
        }

        /// <summary>Saindo da primeira pessoa: os ossos Twist voltam ao repouso.</summary>
        void RestaurarTorcao()
        {
            if (!torcaoPosta) return;
            torcaoPosta = false;
            Restaurar(torD); Restaurar(torE);
        }
        static void Restaurar(Torcao t) { if (t != null) for (int k = 0; k < t.tw.Length; k++) if (t.tw[k] != null) t.tw[k].localRotation = t.rest[k]; }
        bool torcaoPosta;

        static readonly HumanBodyBones[] OssosD = { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal };
        static readonly HumanBodyBones[] OssosE = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftLittleProximal };

        /// <summary>
        /// Leva o braço (direito: a PINÇA; esquerdo: o punho) a <paramref name="alvo"/>: cotovelo por dobradiça, ombro por giro, punho
        /// limitado. <paramref name="dedos"/> ≠ 0 = para onde os dedos apontam (direita). <paramref name="peso"/> = mistura com a pose do
        /// clipe (empinar: <see cref="Peso"/>; corrida: <see cref="PesoCorrida"/> × fase); <paramref name="pesoFolga"/> = quanto da folga do
        /// peito vale (1 = toda; na corrida só com a mão à frente do corpo, atrás ela fica ao lado do quadril como no clipe).
        /// </summary>
        bool Braco(Animator an, bool direito, Vector3 alvo, Vector3 dedos, Vector3 frenteCorpo, Transform peito, AjustesPipaJogador aj, Vector3 cu, Vector3 cr, float peso, float pesoFolga)
        {
            var o = direito ? OssosD : OssosE;
            var A = an.GetBoneTransform(o[0]); var B = an.GetBoneTransform(o[1]); var C = an.GetBoneTransform(o[2]);
            var medio = an.GetBoneTransform(o[3]); var indic = an.GetBoneTransform(o[4]); var mind = an.GetBoneTransform(o[5]);
            if (A == null || B == null || C == null) return false;
            float lado = direito ? 1f : -1f;

            // pose aprovada (antes de mexer): rotações e a dobradiça do cotovelo no referencial do braço
            Quaternion rA0 = A.rotation, rC0 = C.rotation;
            var relAnte0 = Quaternion.Inverse(A.rotation) * B.rotation;   // antebraço no referencial do braço (vale com osso de torção no meio)
            var relMao = Quaternion.Inverse(B.rotation) * C.rotation;     // punho da pose (relação mão/antebraço)
            Vector3 S = A.position, E = B.position, W = C.position;
            float la = (E - S).magnitude, lb = (W - E).magnitude;
            if (la < 1e-3f || lb < 1e-3f) return false;
            var cima0 = E - S; var ante0 = W - E;
            var dob = Vector3.Cross(cima0, ante0);
            if (dob.sqrMagnitude < 1e-8f) dob = Vector3.Cross(cima0, -frenteCorpo * lado + Vector3.down * 0.01f);   // braço reto na pose: dobra para a frente
            var dobLocal = Quaternion.Inverse(A.rotation) * dob.normalized;
            float flex0 = Vector3.Angle(cima0, ante0);

            // direita: o alvo é a pinça (o punho fica atrás dela, como na pose)
            Vector3 deslocPinca = Vector3.zero;
            if (direito)
            {
                var pd = an.GetBoneTransform(HumanBodyBones.RightThumbDistal); var pi = an.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
                if (pd != null && pi != null && indic != null)
                {
                    var pinca = ((pd.position + (pd.position - pi.position) * 0.8f) + indic.position) * 0.5f;
                    deslocPinca = Quaternion.Inverse(C.rotation) * (pinca - W);   // no referencial da mão
                }
            }

            // ---- limites do alvo: acima do ombro no máximo elevacaoMax; à frente do peito no mínimo a folga calculada da malha
            var v = alvo - S;
            float lv = v.magnitude;
            if (lv > 1e-4f)
            {
                float elev = Mathf.Asin(Mathf.Clamp(v.y / lv, -1f, 1f)) * Mathf.Rad2Deg;
                if (elev > aj.elevacaoMaxMao)
                {
                    var hz = new Vector3(v.x, 0f, v.z); hz = hz.sqrMagnitude > 1e-6f ? hz.normalized : frenteCorpo;
                    float e = aj.elevacaoMaxMao * Mathf.Deg2Rad;
                    alvo = S + (hz * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * lv;
                }
            }
            if (peito != null)
            {
                float f = Vector3.Dot(alvo - peito.position, frenteCorpo);
                float fp = direito ? FolgaPeitoD : FolgaPeitoE;
                if (f < fp) alvo += frenteCorpo * ((fp - f) * pesoFolga);
            }

            // ---- mão desejada: punho da pose sobre o antebraço novo + dedos para a linha (limitado), calculada depois do braço
            // ---- cotovelo: flexão pela distância ombro → punho (lei dos cossenos), presa em COTOVELO_MIN…COTOVELO_MAX
            var alvoPunho = alvo - (direito ? rC0 * deslocPinca : Vector3.zero);
            for (int it = 0; it < 2; it++)
            {
                float d = (alvoPunho - S).magnitude;
                float cosI = Mathf.Clamp((la * la + lb * lb - d * d) / (2f * la * lb), -1f, 1f);   // ângulo interno do cotovelo
                float flex = Mathf.Clamp(180f - Mathf.Acos(cosI) * Mathf.Rad2Deg, COTOVELO_MIN, COTOVELO_MAX);
                // antebraço: só a dobradiça (eixo medido na pose, no referencial do braço)
                B.rotation = Quaternion.AngleAxis(flex - flex0, A.rotation * dobLocal) * (A.rotation * relAnte0);
                // ombro: gira o braço inteiro para o punho ir ao alvo
                var Wn = C.position;
                A.rotation = Quaternion.FromToRotation(Wn - S, alvoPunho - S) * A.rotation;
                // cotovelo para baixo/fora: giro em volta do eixo ombro → punho
                var eixo = (alvoPunho - S).normalized;
                var cot = B.position - S; var dica = (-cu * 0.8f + cr * (0.45f * lado)).normalized;
                var cP = Vector3.ProjectOnPlane(cot, eixo); var dP = Vector3.ProjectOnPlane(dica, eixo);
                if (cP.sqrMagnitude > 1e-8f && dP.sqrMagnitude > 1e-8f) A.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(cP, dP, eixo), eixo) * A.rotation;
                // mão: punho da pose no antebraço novo, dedos para a linha (até 35°)
                var mao = B.rotation * relMao;
                if (dedos != Vector3.zero && medio != null)
                {
                    var dAtual = mao * (Quaternion.Inverse(C.rotation) * (medio.position - C.position));
                    var ajuste = Quaternion.FromToRotation(dAtual, dedos);
                    ajuste.ToAngleAxis(out float ang, out var ax);
                    if (ang > 180f) ang -= 360f;
                    if (Mathf.Abs(ang) > 35f && ax.sqrMagnitude > 1e-6f) ajuste = Quaternion.AngleAxis(Mathf.Sign(ang) * 35f, ax);
                    mao = ajuste * mao;
                }
                C.rotation = mao;
                // a pinça mudou com a mão nova: o punho vai para trás dela (2ª volta acerta)
                if (direito) alvoPunho = alvo - C.rotation * deslocPinca;
            }
            LimitarPunho(B, C, medio, indic, mind);

            // ---- peso (entra/sai suave): mistura com a pose aprovada
            if (peso < 0.999f)
            {
                var rA1 = A.rotation; var relAnte1 = Quaternion.Inverse(A.rotation) * B.rotation; var relMao1 = Quaternion.Inverse(B.rotation) * C.rotation;
                A.rotation = Quaternion.Slerp(rA0, rA1, peso);
                B.rotation = A.rotation * Quaternion.Slerp(relAnte0, relAnte1, peso);   // a dobradiça mistura no referencial do braço
                C.rotation = B.rotation * Quaternion.Slerp(relMao, relMao1, peso);
                LimitarPunho(B, C, medio, indic, mind);
            }
            return true;
        }

        /// <summary>
        /// Punho como a classe Biomecanica mede: direção do antebraço F (cotovelo → punho) × direção da mão H (punho → nó do dedo médio),
        /// decomposta pelo eixo dos nós (indicador → mindinho, no plano ⟂ F) em flexão/extensão e desvio; presa em ±PUNHO_FLEX / ±PUNHO_DESVIO.
        /// </summary>
        public static void LimitarPunho(Transform ante, Transform mao, Transform medio, Transform indic, Transform mind)
        {
            if (ante == null || mao == null || medio == null || indic == null || mind == null) return;
            var F = mao.position - ante.position; if (F.sqrMagnitude < 1e-8f) return; F.Normalize();
            var H = medio.position - mao.position; if (H.sqrMagnitude < 1e-8f) return; H.Normalize();
            var K = indic.position - mind.position; if (K.sqrMagnitude < 1e-8f) return; K.Normalize();
            var R = Vector3.ProjectOnPlane(K, F); if (R.sqrMagnitude < 1e-8f) return; R.Normalize();
            var P = Vector3.Cross(F, R);
            float hF = Vector3.Dot(H, F), hR = Vector3.Dot(H, R), hP = Vector3.Dot(H, P);
            float desvio = Mathf.Atan2(hR, Mathf.Sqrt(hF * hF + hP * hP)) * Mathf.Rad2Deg;
            float flex = Mathf.Atan2(hP, hF) * Mathf.Rad2Deg;
            float d2 = Mathf.Clamp(desvio, -PUNHO_DESVIO, PUNHO_DESVIO), f2 = Mathf.Clamp(flex, -PUNHO_FLEX, PUNHO_FLEX);
            if (Mathf.Abs(d2 - desvio) < 0.01f && Mathf.Abs(f2 - flex) < 0.01f) return;
            float dr = d2 * Mathf.Deg2Rad, fr = f2 * Mathf.Deg2Rad;
            var H2 = (F * Mathf.Cos(fr) + P * Mathf.Sin(fr)) * Mathf.Cos(dr) + R * Mathf.Sin(dr);
            // eixo dos nós novo no plano F–R (o mesmo R: nenhuma torção nova), com o mesmo ângulo dedos × nós da mão (mão rígida).
            // Conferido na conta (20 mil mãos sorteadas): depois disto flexão ≤ 70,000°, desvio ≤ 25,000°, torção 0,0000°.
            var inv = Quaternion.Inverse(mao.rotation);
            var hL = inv * H; var kL = inv * K;
            float c0 = Vector3.Dot(hL, kL);
            float al = Mathf.Sin(dr), be = Mathf.Cos(dr) * Mathf.Cos(fr), m = Mathf.Sqrt(al * al + be * be);
            if (m < 1e-5f) return;
            float psi = Mathf.Atan2(be, al), acc = Mathf.Acos(Mathf.Clamp(c0 / m, -1f, 1f));
            float phi = Mathf.Cos(psi + acc) >= Mathf.Cos(psi - acc) ? psi + acc : psi - acc;
            var K2 = R * Mathf.Cos(phi) + F * Mathf.Sin(phi);
            if (Vector3.Cross(H2, K2).sqrMagnitude < 1e-8f || Vector3.Cross(hL, kL).sqrMagnitude < 1e-8f) return;
            mao.rotation = Quaternion.LookRotation(H2, K2) * Quaternion.Inverse(Quaternion.LookRotation(hL, kL));
        }

        /// <summary>Cotovelos (flexão) e punhos (flexão/desvio) medidos nos ossos agora, para o diagnóstico.</summary>
        static string MedirJuntas(Animator an)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var (o, nome) in new[] { (OssosD, "D"), (OssosE, "E") })
            {
                var A = an.GetBoneTransform(o[0]); var B = an.GetBoneTransform(o[1]); var C = an.GetBoneTransform(o[2]);
                var M = an.GetBoneTransform(o[3]); var I = an.GetBoneTransform(o[4]); var L = an.GetBoneTransform(o[5]);
                if (A == null || B == null || C == null) continue;
                sb.Append($"cotovelo{nome} {Vector3.Angle(B.position - A.position, C.position - B.position):F0} ");
                if (M == null || I == null || L == null) continue;
                var F = (C.position - B.position).normalized; var H = (M.position - C.position).normalized;
                var R = Vector3.ProjectOnPlane(I.position - L.position, F).normalized; var P = Vector3.Cross(F, R);
                float hF = Vector3.Dot(H, F), hR = Vector3.Dot(H, R), hP = Vector3.Dot(H, P);
                sb.Append($"punho{nome} {Mathf.Atan2(hP, hF) * Mathf.Rad2Deg:F0}/{Mathf.Atan2(hR, Mathf.Sqrt(hF * hF + hP * hP)) * Mathf.Rad2Deg:F0} ");
            }
            return sb.ToString();
        }
    }
}
