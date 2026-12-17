using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Câmera em terceira pessoa (sobre o ombro) e primeira pessoa (CameraRig.ts).
    /// yaw = 0 olha para o norte (−Z); pitch > 0 olha para cima.
    /// </summary>
    public class CameraRig
    {
        const float ALTURA_OLHO = 1.62f;
        const float ALTURA_PIVO = 1.55f;

        public float sensibilidade = 0.0025f;
        public float distancia = 5.5f;
        float distAtual = 5.5f;
        // 20/10/2026: dentro de interior (CameraInterior), distância cabeça→câmera depois de presa no cômodo; volta suave
        float distInterior = -1f;
        public float atrasoAssistencia = 1.2f;
        /// <summary>
        /// 03/11/2026 (Eduardo: "a câmera precisa se mexer automaticamente seguindo a pipa"): rapidez (1/s) com que a câmera vira
        /// para a pipa no ar (guinada e pitch limitado por pitchMinAssist/pitchMaxAssist). Empinando, WASD anda e não mexe a
        /// câmera; só as setas/analógico direito reiniciam o atraso (atrasoAssistencia).
        /// </summary>
        public float taxaAssistencia = 2.5f;
        public bool primeiraPessoa;
        public float yaw;
        public float pitch = 0.12f;
        /// <summary>
        /// 03/11/2026 (Eduardo: "com a pipa no ar a câmera joga pra baixo, travada"): a assistência que vira a câmera para a pipa
        /// levava o pitch até 0,75 da elevação dela (pipa alta: elev = -0,22, câmera ~1,2 m abaixo do pivô, batendo no chão).
        /// Agora o pitch da assistência fica entre estes limites (rad) e olhar mais para cima é com o mouse/analógico.
        /// </summary>
        public float pitchMinAssist = -0.2f, pitchMaxAssist = 0.35f;
        /// <summary>Com uma pipa em foco a câmera nunca desce abaixo desta elevação (rad) sobre o pivô do ombro.</summary>
        public float elevMinPipa = 0.12f;
        /// <summary>
        /// 03/11/2026 (primeira pessoa com braços): olho do avatar no mundo, posto pelo Jogo a cada quadro (null = ALTURA_OLHO
        /// acima dos pés). O plano próximo vai para nearPrimeiraPessoa: perto o bastante para não cortar antebraço e mão
        /// (≥ 25 cm do olho) e longe o bastante para não mostrar a gola por dentro (0,02 mostrava, Prólogo 22/10).
        /// </summary>
        [System.NonSerialized] public Vector3? olhoPrimeiraPessoa;
        public float nearPrimeiraPessoa = 0.08f;
        float nearTerceira = -1f;
        /// <summary>
        /// 22/11/2026 (T27, Eduardo: "na câmera da primeira pessoa empinando pipa tem que ter como ver a pipa... não dá nem pra ver
        /// a pipa"): em primeira pessoa com a pipa no ar a câmera olha PARA A PIPA (guinada e elevação inteiras, do olho do avatar),
        /// como quem empina olhando para cima. A assistência da terceira pessoa (03/11) segurava o pitch em pitchMaxAssist (20°)
        /// e o mouse só guia a pipa, então a pipa alta ficava acima da tela, atrás da mão. Rapidez (1/s) com que a câmera acompanha.
        /// </summary>
        public float taxaPrimeiraPessoa = 8f;
        /// <summary>
        /// Olhar ao redor empinando em primeira pessoa (setas/analógico): desvio máximo da mira, em fração do meio-campo de visão,
        /// para a pipa nunca sair da tela; sem mexer (atrasoAssistencia) a mira volta para a pipa.
        /// </summary>
        public float folgaPrimeiraPessoa = 0.6f;
        /// <summary>26/11/2026 (T04): onde a pipa fica na tela em primeira pessoa (fração do meio-campo vertical acima do centro; 0 = no
        /// centro, como era). O Jogo põe o valor do <see cref="AjustesPipaJogador"/>.</summary>
        public float alturaPipaNaTelaFP = 0f;
        /// <summary>26/11/2026 (T04): olhar mínimo (rad) seguindo a pipa em primeira pessoa (pipa baixa = olhar no horizonte).</summary>
        public float pitchMinPipaFP = -1.4f;
        float yawPipaFP, pitchPipaFP; bool seguindoPipaFP;
        /// <summary>
        /// 23/11/2026 (T27): empinando em primeira pessoa a mão da linha fica a 11–14 cm à frente do olho e o antebraço passa ao
        /// lado dele (medido no Play); com a pipa baixa/de lado a manga enchia a tela esticada pela perspectiva. Com a pipa no ar o
        /// olho recua estes metros (na horizontal, para trás da mira), entrando/saindo suave; andando sem pipa fica como era.
        /// </summary>
        public float recuoOlhoPipa = 0.07f;
        float recuoAtual;
        /// <summary>
        /// 29/11/2026 (i01, Eduardo: "na visão de primeira pessoa... tinha que deixar a câmera mais afastada um pouco porque não dá pra
        /// ver a mão direito"): com a pipa no ar em primeira pessoa a câmera RECUA AO LONGO DA PRÓPRIA MIRA (para trás da âncora das
        /// mãos, <see cref="AncoraMaosFP"/>) o necessário para a pinça, o punho e o carretel caberem inteiros na tela, calculado a cada
        /// quadro (<see cref="AfastamentoFP"/>); as mãos continuam compostas na âncora (o ponto de antes), então só a câmera muda.
        /// Nunca passa do ponto em que um vértice do próprio corpo (pescoço, ombros, mochila — fora os braços) entraria na imagem
        /// (<see cref="MaosPipaPrimeiraPessoa.AfastamentoLivre"/>), nem deste teto (m). 0 = como era.
        /// </summary>
        public float afastamentoMaxFP = 0.35f;
        /// <summary>29/11 (i01): fração do meio-campo de visão (vertical e horizontal) em que mãos e carretel têm de caber (folga na borda).</summary>
        public float margemTelaFP = 0.92f;
        /// <summary>29/11 (i01): rapidez (m/s) com que o afastamento cresce; diminuir (corpo entrando na imagem) é na hora.</summary>
        public float rapidezAfastamentoFP = 0.6f;
        float afastAtual;
        /// <summary>29/11 (i01): quanto a câmera está afastada agora (m, ao longo da mira) — diagnóstico.</summary>
        public float AfastamentoAtualFP => afastAtual;
        /// <summary>
        /// 29/11 (i01): onde as mãos da primeira pessoa se compõem neste quadro (o lugar da câmera ANTES do afastamento: olho − recuo);
        /// nulo fora da primeira pessoa. Lido por <see cref="MaosPipaPrimeiraPessoa"/>.
        /// </summary>
        public static Vector3? AncoraMaosFP;

        // ---- 02/12/2026 (lote 01/12, item 1 — Eduardo: "não um negócio estranho que fica andando no mapa sem física"): primeira
        // pessoa SEM pipa. Balanço fraco tirado do PRÓPRIO CORPO (nada de seno inventado): a câmera inclina uma fração da inclinação
        // lateral do tronco do clipe (quadril → pescoço), o campo de visão abre uns graus correndo e o olho afunda um pouco no pouso.
        // Com a pipa no ar (seguindoPipaFP) nada disto vale: a 1ª pessoa de empinar fica idêntica. O Jogo põe os valores a cada quadro
        // (AjustesPipaJogador, inspector).
        /// <summary>Liga o balanço (falso = câmera parada como era).</summary>
        [System.NonSerialized] public bool balancoFP;
        /// <summary>Inclinação lateral do tronco agora (graus, em volta da frente do corpo; o Jogo mede no esqueleto).</summary>
        [System.NonSerialized] public float rolagemCorpoFP;
        /// <summary>Fração da inclinação do tronco que a câmera acompanha e o máximo (graus).</summary>
        [System.NonSerialized] public float fracaoRolagemFP = 0.3f, rolagemMaxFP = 2f;
        /// <summary>Correndo agora (FOV abre <see cref="fovCorridaFP"/> graus).</summary>
        [System.NonSerialized] public bool correndoFP;
        [System.NonSerialized] public float fovCorridaFP = 5f;
        float rolAtual, fovAplicado, pousoAtual;
        /// <summary>Pouso de pulo/queda: o olho afunda <paramref name="m"/> metros e volta em 0,25 s.</summary>
        public void Pousar(float m) { if (primeiraPessoa && balancoFP && !seguindoPipaFP) pousoAtual = -Mathf.Abs(m); }
        /// <summary>Diagnóstico: inclinação (graus), FOV a mais (graus) e afundamento (m) aplicados agora.</summary>
        public string BalancoTexto => $"rol {rolAtual:F2}° fov+{fovAplicado:F2}° pouso {pousoAtual * 1000f:F0} mm";

        public readonly Camera camera;
        float idleTime;
        // 19/11/2026 (T17, Eduardo: "quando eu tô andando com o skate... pra pular ou fazer uma manobra ele dá zoom no cara. Não precisa
        // mudar a câmera, mantém a câmera"): o enquadramento de corpo inteiro nas manobras (19/10) foi APAGADO; no skate a câmera é a
        // mesma de seguir, sem mudar pivô, distância, altura nem mira ao pular.

        public CameraRig(Camera camera)
        {
            this.camera = camera;
        }

        public void AplicarMouse(float dx, float dy)
        {
            if (dx == 0f && dy == 0f) return;
            idleTime = 0f;
            yaw -= dx * sensibilidade;
            pitch -= dy * sensibilidade;
            LimitarPitch();
        }

        public void Zoom(float steps)
        {
            distancia = Mathf.Clamp(distancia + steps * 0.6f, 2.5f, 10f);
        }

        public void AlternarModo()
        {
            primeiraPessoa = !primeiraPessoa;
            LimitarPitch();
        }

        /// <summary>Direção horizontal "para frente" da câmera (Three: (−sin, 0, −cos) → X espelhado).</summary>
        public Vector3 Frente() => new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        public Vector3 Direita() => new Vector3(-Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));

        /// <summary>
        /// 10/11/2026 (agente QQ; coordenador: o Eduardo aprova o tingir em 512 vendo o avatar de FRENTE): retrato da conferência por
        /// fotos (PercursoTeste "rosto"). Com valor, a câmera fica em <c>alvo + frente × distância</c> mirando o <c>alvo</c> (o rosto ou o
        /// meio do corpo, centralizado), sem ombro, sem assistência nem colisão. Null = câmera normal. Só o -conferir usa.
        /// </summary>
        public (Vector3 alvo, Vector3 frente, float dist)? retrato;

        public void Update(float dt, Vector3 feet, Vector3? focus)
        {
            if (retrato.HasValue)
            {
                var r = retrato.Value;
                var f = new Vector3(r.frente.x, 0f, r.frente.z); f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
                camera.transform.position = r.alvo + f * r.dist;
                camera.transform.rotation = Quaternion.LookRotation(-f, Vector3.up);
                AncoraMaosFP = null; afastAtual = 0f;   // 29/11 (i01)
                return;
            }
            idleTime += dt;
            if (primeiraPessoa && focus.HasValue) SeguirPipaPrimeiraPessoa(dt, feet, focus.Value);
            else seguindoPipaFP = false;
            // 09/12/2026 (foto do recolher a 74°: encostada nas casas a câmera não recua, e a pipa ficava sob o painel do Rubi com o
            // personagem na borda de baixo): quando pipa e personagem não cabem juntos na distância que a câmera TEM, o campo de visão abre
            // (até fovExtraMaxPipa3P, 400°/s, quase na hora: a pipa sobe 20° em meio segundo no recolher) e fecha devagar (10°/s) quando voltam a caber.
            AplicarFovPipa(!primeiraPessoa && focus.HasValue ? FovExtraPipa3P(feet, focus.Value) : 0f, dt);
            if (!primeiraPessoa && focus.HasValue)
            {
                bool assiste = idleTime > atrasoAssistencia;
                float eyeY = feet.y + ALTURA_OLHO;
                float dx = focus.Value.x - feet.x;
                float dz = focus.Value.z - feet.z;
                float elevation = Mathf.Atan2(focus.Value.y - eyeY, Mathf.Sqrt(dx * dx + dz * dz));
                if (assiste)
                {
                    float targetYaw = Mathf.Atan2(dx, -dz);
                    yaw += Tri.Wrap(targetYaw - yaw) * (1f - Mathf.Exp(-taxaAssistencia * dt));
                }
                // 06/12/2026 (item 1): faixa de pitch em que a pipa fica dentro do quadro, calculada da posição real da câmera (que desce
                // quando o pitch sobe, ver "elev" abaixo). Vale SEMPRE com a pipa em foco (também mexendo nas setas): a pipa nunca sai.
                FaixaPitchPipa(feet, focus.Value, margemPipaTela3P, out float pCima, out float pBaixo);
                AlvoPitch3P = pitch;
                if (assiste)
                {
                    // a assistência de antes (03/11) continua sendo o olhar preferido; a faixa só a corrige quando a pipa sairia
                    float alvo = Mathf.Clamp(Mathf.Clamp(elevation * 0.75f, pitchMinAssist, pitchMaxAssist), pCima, Mathf.Max(pCima, pBaixo));
                    float rapidez = alvo > pitchMaxAssist || alvo < pitchMinAssist ? Mathf.Max(taxaAssistencia, taxaQuadroPipa3P) : taxaAssistencia;
                    AlvoPitch3P = alvo;
                    pitch += (alvo - pitch) * (1f - Mathf.Exp(-rapidez * dt));
                }
                else if (pitch < pCima || pitch > Mathf.Max(pCima, pBaixo))
                {
                    float alvo = pitch < pCima ? pCima : Mathf.Max(pCima, pBaixo);
                    AlvoPitch3P = alvo;
                    pitch += (alvo - pitch) * (1f - Mathf.Exp(-taxaQuadroPipa3P * dt));
                }
                // 06/12/2026 (prova CQ, pipa subindo rápido): a suavização acima (taxa 4/s) atrasa — com a pipa indo de 5° a 55° em
                // menos de 1 s ela passava da borda de cima (medido: telaY 1,21 e 1,25). Trava dura depois da suavização: a pipa fica
                // a no máximo margemDuraPipa3P do meio-campo (mesma bissecção da faixa), sem esperar o pitch alcançar.
                FaixaPitchPipa(feet, focus.Value, margemDuraPipa3P, out float pCimaD, out float pBaixoD);
                pitch = Mathf.Clamp(pitch, pCimaD, Mathf.Max(pCimaD, pBaixoD));
                LimitarPitch();
                // 08/12/2026 (Eduardo, vídeo 09.52.06: "estou na câmera de terceira pessoa, não está mostrando o meu personagem"): com a pipa
                // alta a faixa acima levava o olhar para cima e o personagem saía por baixo. Agora o personagem (pés) fica SEMPRE no quadro
                // (pitch ≤ PitchMaxJogador3P); quando pipa e personagem não cabem juntos, a câmera recua (até distMaxPipa3P) até caberem.
                float alvoDist = distancia;
                // 09/12/2026: o recuo é a 1ª saída — a conta dele usa o campo de visão normal (sem a abertura extra, que só entra quando
                // a parede não deixa recuar)
                float fovSalvo = fovPipaAplicado; camera.fieldOfView -= fovSalvo; fovPipaAplicado = 0f;
                for (float dd = distancia; dd <= distMaxPipa3P + 0.01f; dd += 1f)
                {
                    alvoDist = dd;
                    if (CabemJuntos3P(feet, focus.Value, dd)) break;
                }
                camera.fieldOfView += fovSalvo; fovPipaAplicado = fovSalvo;
                float d0p = distPipa3P < distancia ? distancia : distPipa3P;
                distPipa3P = Mathf.MoveTowards(d0p, alvoDist, dt * (alvoDist > d0p ? 30f : 6f));   // recua rápido (recolher traz a pipa para cima da cabeça), volta devagar
                float pJog = PitchMaxJogador3P(feet, Mathf.Max(distAtual, 0.05f));
                if (pitch > pJog) pitch = pJog;
                PitchJogador3P = pJog;
            }

            float cp = Mathf.Cos(pitch);
            var look = new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(pitch), -Mathf.Cos(yaw) * cp);

            if (primeiraPessoa)
            {
                if (nearTerceira < 0f) nearTerceira = camera.nearClipPlane;
                camera.nearClipPlane = nearPrimeiraPessoa;
                recuoAtual = Mathf.MoveTowards(recuoAtual, seguindoPipaFP ? recuoOlhoPipa : 0f, dt * 0.25f);
                var ancora = (olhoPrimeiraPessoa ?? feet + Vector3.up * ALTURA_OLHO) - Frente() * recuoAtual;
                // 02/12 (item 1): balanço do corpo, só sem pipa
                bool bal = balancoFP && !seguindoPipaFP;
                if (!bal) { rolAtual = 0f; pousoAtual = 0f; }
                else
                {
                    rolAtual += (Mathf.Clamp(rolagemCorpoFP * fracaoRolagemFP, -rolagemMaxFP, rolagemMaxFP) - rolAtual) * (1f - Mathf.Exp(-10f * dt));
                    pousoAtual = Mathf.MoveTowards(pousoAtual, 0f, dt * 0.12f);
                }
                AplicarFov(bal && correndoFP ? fovCorridaFP : 0f, dt);
                ancora += Vector3.up * pousoAtual;
                camera.transform.rotation = Quaternion.LookRotation(look, rolAtual != 0f ? Quaternion.AngleAxis(rolAtual, Frente()) * Vector3.up : Vector3.up);
                // 29/11 (i01): afastamento ao longo da mira; o corpo entrando na imagem corta na hora, crescer é suave
                float alvoAf = 0f, livre = 0f;
                if (seguindoPipaFP) alvoAf = AfastamentoFP(ancora, out livre);
                if (afastAtual > livre) afastAtual = livre;
                afastAtual = Mathf.MoveTowards(afastAtual, alvoAf, dt * rapidezAfastamentoFP);
                AncoraMaosFP = ancora;
                camera.transform.position = ancora - camera.transform.forward * afastAtual;
                return;
            }
            AncoraMaosFP = null; afastAtual = 0f;
            rolAtual = 0f; pousoAtual = 0f; AplicarFov(0f, 0f);   // 02/12 (item 1): fora da 1ª pessoa o FOV volta na hora
            if (nearTerceira > 0f) { camera.nearClipPlane = nearTerceira; nearTerceira = -1f; }

            // pivô sobre o ombro: o deslocamento lateral encurta se houver parede ao lado
            var cabeca = new Vector3(feet.x, feet.y + ALTURA_PIVO, feet.z);
            var lado = Direita();
            float ombro = 0.55f;
            if (PipaVerse.GTA4.ColisaoCamera.SphereCast(cabeca, 0.22f, lado, out var hl, ombro, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                ombro = Mathf.Max(0f, hl.distance - 0.04f);
            var pivot = cabeca + lado * ombro;
            ombroUltimo = ombro;   // 06/12 (item 1): a conta da faixa de pitch do próximo quadro usa o mesmo pivô
            float elev =Mathf.Clamp(-pitch * 0.9f + 0.2f, focus.HasValue ? elevMinPipa : -0.22f, 1.1f);   // pipa no ar: sempre acima do ombro
            if (!focus.HasValue || primeiraPessoa) distPipa3P = distancia;   // 08/12/2026: sem pipa no ar volta à distância de sempre
            float dist = Mathf.Max(distancia, distPipa3P);
            float back = Mathf.Cos(elev) * dist;
            var desired = new Vector3(pivot.x - Mathf.Sin(yaw) * back, pivot.y + Mathf.Sin(elev) * dist, pivot.z + Mathf.Cos(yaw) * back);

            var dir = desired - pivot;
            float len = dir.magnitude;
            // 04/12/2026: distância 0 dividia por zero (câmera NaN e jogador travado); a câmera fica no pivô em vez de quebrar
            if (len < 1e-4f) { dir = -Frente(); len = 1e-4f; }
            else dir /= len;
            float d = len;
            // a câmera nunca atravessa parede: esfera do tamanho do plano próximo, sem distância mínima
            if (PipaVerse.GTA4.ColisaoCamera.SphereCast(pivot, 0.22f, dir, out var hit, len, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                d = Mathf.Max(0.02f, hit.distance - 0.04f);
            d = ForaDasCopas(pivot, dir, d);   // i10 29/11/2026: nunca dentro da copa de árvore/palmeira (vídeo das rampas, 46 s)
            // suaviza só a volta (aproximar é imediato, afastar é gradual)
            if (d > distAtual) d = Mathf.Lerp(distAtual, d, 1f - Mathf.Exp(-6f * dt));
            distAtual = d;
            var pos = pivot + dir * d;
            // o jogador sempre visível: se uma quina fica entre a cabeça e a câmera, a câmera chega mais perto
            var vis = pos - cabeca;
            float lv = vis.magnitude;
            if (lv > 0.05f && PipaVerse.GTA4.ColisaoCamera.SphereCast(cabeca, 0.12f, vis / lv, out var hv, lv, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                pos = cabeca + vis / lv * Mathf.Max(0.02f, hv.distance - 0.04f);
            // 20/10/2026 (Eduardo: "dentro dos lugares não pode aparecer a parte de fora"): num interior a câmera nunca passa da
            // parede/teto/chão do cômodo (vidro e vasos também seguram) nem sai da caixa da sala; aproximar é na hora, afastar é suave
            if (CameraInterior.Ativo)
            {
                var presa = CameraInterior.Prender(cabeca, pos);
                var vp = presa - cabeca;
                float dp = vp.magnitude;
                if (distInterior < 0f || dp < distInterior) distInterior = dp;
                else distInterior = Mathf.Lerp(distInterior, dp, 1f - Mathf.Exp(-6f * dt));
                pos = dp > 1e-4f ? cabeca + vp / dp * distInterior : presa;
            }
            else distInterior = -1f;
            // 18/10/2026: mergulhando, a câmera fica embaixo d'água (antes subia para fora ao olhar para baixo)
            pos = EmbaixoDagua.LimitarCamera(pivot, pos);
            camera.transform.position = pos;
            camera.transform.rotation = Quaternion.LookRotation((pivot + look * 10f) - camera.transform.position, Vector3.up);
        }

        // ---- 06/12/2026 (correções 20:05, item 1 — Eduardo: em 3ª pessoa a pipa no ar saía do quadro): a assistência de 03/11 levava o
        // pitch a no máximo pitchMaxAssist (0,35 rad = 20°) e a borda de cima da tela ficava a ~40°; pipa acima de ~45–52° de elevação
        // saía. Agora há uma FAIXA de pitch [pCima, pBaixo] em que a pipa fica a no máximo margemPipaTela3P do meio-campo vertical (em
        // cima e embaixo), medida da câmera onde ela vai estar com aquele pitch: elev = clamp(−0,9·pitch + 0,2, …) muda a altura dela, e
        // ela mira pivô + olhar·10 (não o próprio olhar). Teto pitchMaxPipa3P (≤ 1,2 rad, o limite do LimitarPitch da 3ª pessoa).
        /// <summary>06/12 (item 1): fração do meio-campo vertical até onde a pipa pode ir na tela (o Jogo põe o do AjustesPipaJogador).</summary>
        public float margemPipaTela3P = 0.65f;
        /// <summary>06/12 (item 1): olhar máximo (rad) para manter a pipa no quadro; nunca passa de 1,2 (LimitarPitch da 3ª pessoa).</summary>
        public float pitchMaxPipa3P = 1.2f;
        /// <summary>06/12 (item 1): rapidez (1/s) com que o pitch volta para dentro da faixa (exponencial: suave, sem tranco).</summary>
        public float taxaQuadroPipa3P = 4f;
        /// <summary>06/12 (prova CQ): limite DURO (fração do meio-campo) que a pipa nunca passa, mesmo subindo mais rápido que a suavização.</summary>
        public float margemDuraPipa3P = 0.72f;   // 09/12: 0,78→0,72, a etiqueta de metros (0,03 acima da pipa) também fica abaixo do HUD de cima (painel do Rubi termina em 0,83 do meio-campo; foto i1_3p_10m)
        /// <summary>06/12 (item 1): pitch alvo deste quadro (diagnóstico do log [CAM3P]).</summary>
        public float AlvoPitch3P { get; private set; }
        float ombroUltimo = 0.55f;
        /// <summary>08/12/2026 (item 3a): fração do meio-campo vertical até onde os pés do personagem podem descer na tela (abaixo disso
        /// a câmera não sobe mais o olhar).</summary>
        public float margemJogador3P = 0.85f;
        /// <summary>08/12/2026 (item 3a): distância máxima (m) que a câmera recua para a pipa alta e o personagem caberem juntos.</summary>
        public float distMaxPipa3P = 26f;
        float distPipa3P;
        /// <summary>08/12/2026 (item 3a): maior pitch com os pés do personagem dentro do quadro neste quadro (diagnóstico).</summary>
        public float PitchJogador3P { get; private set; }
        /// <summary>Distância que a câmera está usando com a pipa no ar (diagnóstico).</summary>
        public float DistPipa3P => Mathf.Max(distancia, distPipa3P);

        /// <summary>
        /// 08/12/2026 (item 3a): maior pitch da 3ª pessoa com os pés do personagem a no mínimo −<see cref="margemJogador3P"/> do
        /// meio-campo (dentro do quadro), com a câmera a <paramref name="distUsar"/> m. Subir o olhar desce o personagem na tela
        /// (bissecção, 16 passos, como a faixa da pipa).
        /// </summary>
        float PitchMaxJogador3P(Vector3 feet, float distUsar)
        {
            var pivot = new Vector3(feet.x, feet.y + ALTURA_PIVO, feet.z) + Direita() * ombroUltimo;
            var pes = feet + Vector3.up * 0.1f;
            float m = Mathf.Clamp(margemJogador3P, 0.1f, 0.98f);
            float lo = -0.75f, hi = Mathf.Clamp(pitchMaxPipa3P, lo, 1.2f);
            if (PipaNaTela3P(hi, pivot, pes, true, distUsar).y >= -m) return hi;
            if (PipaNaTela3P(lo, pivot, pes, true, distUsar).y < -m) return lo;
            float a = lo, b = hi;
            for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pes, true, distUsar).y >= -m) a = c; else b = c; }
            return a;
        }

        /// <summary>
        /// 06/12 (item 1): onde a pipa <paramref name="pipa"/> aparece na tela (x, y em fração do meio-campo: ±1 = borda) se a câmera de
        /// 3ª pessoa tiver o pitch <paramref name="p"/> e a guinada atual — mesma conta do Update: câmera em pivô + dir(elev)·distância
        /// (a distância que ela tem agora, já encurtada por paredes), mirando pivô + olhar(p)·10. y = 9 se a pipa fica atrás da câmera.
        /// </summary>
        Vector2 PipaNaTela3P(float p, Vector3 pivot, Vector3 pipa, bool comPipa, float distUsar = -1f)
        {
            float elev = Mathf.Clamp(-p * 0.9f + 0.2f, comPipa ? elevMinPipa : -0.22f, 1.1f);
            float ce = Mathf.Cos(elev), cp = Mathf.Cos(p);
            var dir = new Vector3(-Mathf.Sin(yaw) * ce, Mathf.Sin(elev), Mathf.Cos(yaw) * ce);
            var C = pivot + dir * Mathf.Max(0.05f, distUsar > 0f ? distUsar : distAtual);
            var look = new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(p), -Mathf.Cos(yaw) * cp);
            var f = pivot + look * 10f - C;
            if (f.sqrMagnitude < 1e-8f) f = look;
            f.Normalize();
            var r = Vector3.Cross(Vector3.up, f);                       // eixos da LookRotation(f, up)
            if (r.sqrMagnitude < 1e-8f) r = Direita();
            r.Normalize();
            var u = Vector3.Cross(f, r);
            var v = pipa - C;
            float z = Vector3.Dot(v, f);
            if (z < 0.01f) return new Vector2(0f, 9f);
            float tv = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector2(Vector3.Dot(v, r) / (z * tv * Mathf.Max(0.1f, camera.aspect)), Vector3.Dot(v, u) / (z * tv));
        }

        /// <summary>
        /// 06/12 (item 1): faixa de pitch com a pipa dentro do quadro. <paramref name="pCima"/> = menor pitch com a pipa a no máximo
        /// +margem do meio-campo (pipa alta); <paramref name="pBaixo"/> = maior pitch com ela a no mínimo −margem (pipa baixa). A altura
        /// da pipa na tela cai quando o pitch sobe (a câmera desce e vira para cima), então cada limite sai por bissecção (16 passos,
        /// < 0,0001 rad) entre o pitch mínimo da 3ª pessoa (−0,75) e pitchMaxPipa3P. Sem como caber (pipa quase a pino), fica no teto.
        /// </summary>
        void FaixaPitchPipa(Vector3 feet, Vector3 pipa, float margem, out float pCima, out float pBaixo, float distUsar = -1f)
        {
            var pivot = new Vector3(feet.x, feet.y + ALTURA_PIVO, feet.z) + Direita() * ombroUltimo;
            float m = Mathf.Clamp(margem, 0.1f, 0.98f);
            float lo = -0.75f, hi = Mathf.Clamp(pitchMaxPipa3P, lo, 1.2f);
            // pCima: y(p) ≤ m
            float du = distUsar;
            if (PipaNaTela3P(lo, pivot, pipa, true, du).y <= m) pCima = lo;
            else if (PipaNaTela3P(hi, pivot, pipa, true, du).y > m) pCima = hi;
            else
            {
                float a = lo, b = hi;
                for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pipa, true, du).y <= m) b = c; else a = c; }
                pCima = b;
            }
            // pBaixo: y(p) ≥ −m
            if (PipaNaTela3P(hi, pivot, pipa, true, du).y >= -m) pBaixo = hi;
            else if (PipaNaTela3P(lo, pivot, pipa, true, du).y < -m) pBaixo = lo;
            else
            {
                float a = lo, b = hi;
                for (int i = 0; i < 16; i++) { float c = 0.5f * (a + b); if (PipaNaTela3P(c, pivot, pipa, true, du).y >= -m) a = c; else b = c; }
                pBaixo = a;
            }
        }

        /// <summary>
        /// 22/11/2026 (T27): primeira pessoa com a pipa no ar. A mira base acompanha a pipa vista do olho (sem o limite de 20° da
        /// terceira pessoa); as setas desviam no máximo folgaPrimeiraPessoa do meio-campo de visão e o desvio volta a zero parado.
        /// </summary>
        void SeguirPipaPrimeiraPessoa(float dt, Vector3 feet, Vector3 pipa)
        {
            var olho = olhoPrimeiraPessoa ?? feet + Vector3.up * ALTURA_OLHO;
            var d = pipa - olho;
            float h = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            float alvoYaw = Mathf.Atan2(d.x, -d.z);
            // 26/11/2026 (T04, vídeo "Jogabilidade da pipa"): a pipa fica na parte de cima da tela (alturaPipaNaTelaFP do meio-campo
            // vertical acima do centro) e embaixo ficam as mãos, o carretel e a linha; com a pipa baixa o olhar fica no horizonte
            float meioV0 = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float alvoPitch = Mathf.Clamp(Mathf.Atan2(d.y, Mathf.Max(h, 0.01f)) - alturaPipaNaTelaFP * meioV0, Mathf.Max(-1.4f, pitchMinPipaFP), 1.45f);
            if (!seguindoPipaFP) { yawPipaFP = yaw; pitchPipaFP = pitch; seguindoPipaFP = true; }   // entra deslizando até a pipa
            float k = 1f - Mathf.Exp(-taxaPrimeiraPessoa * dt);
            yawPipaFP += Tri.Wrap(alvoYaw - yawPipaFP) * k;
            pitchPipaFP += (alvoPitch - pitchPipaFP) * k;
            float meioV = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float meioH = Mathf.Atan(Mathf.Tan(meioV) * camera.aspect);
            float desvYaw = Mathf.Clamp(Tri.Wrap(yaw - yawPipaFP), -meioH * folgaPrimeiraPessoa, meioH * folgaPrimeiraPessoa);
            float desvPitch = Mathf.Clamp(pitch - pitchPipaFP, -meioV * folgaPrimeiraPessoa, meioV * folgaPrimeiraPessoa);
            if (idleTime > atrasoAssistencia)
            {
                float kv = 1f - Mathf.Exp(-taxaAssistencia * dt);
                desvYaw -= desvYaw * kv;
                desvPitch -= desvPitch * kv;
            }
            yaw = yawPipaFP + desvYaw;
            pitch = pitchPipaFP + desvPitch;
            // 06/12/2026 (item 2, medido no Play: no fim do recolher a pipa chega por cima da cabeça, a elevação sobe ~38°/s e a
            // suavização ficava até 33° atrás — mais que os 30° do meio-campo vertical, a pipa saía pelo topo): depois da suavização,
            // a pipa fica no máximo margemPipaTela3P do meio-campo (vertical exato pela perspectiva: tan(elev − pitch) ≤ m·tan(meioV);
            // na horizontal pelo mesmo ângulo, conservador com a câmera inclinada)
            float m = Mathf.Clamp(margemPipaTela3P, 0.1f, 0.98f);
            float limV = Mathf.Atan(m * Mathf.Tan(meioV)), limH = Mathf.Atan(m * Mathf.Tan(meioH));
            float elev = Mathf.Atan2(d.y, Mathf.Max(h, 0.01f));
            pitch = Mathf.Clamp(pitch, elev - limV, elev + limV);
            if (h > 0.3f) yaw = alvoYaw + Mathf.Clamp(Tri.Wrap(yaw - alvoYaw), -limH, limH);
            LimitarPitch();
        }

        /// <summary>
        /// 29/11/2026 (i01): afastamento b (m) da câmera, para trás ao longo da mira f, a partir da <paramref name="ancora"/> das mãos.
        /// <para>Conta (camera em C = âncora − f·b; para um ponto q = P − âncora: z = q·f + b, y = q·u, x = q·r): uma esfera de raio ρ
        /// fica inteira dentro do campo de meio-ângulo α (vertical α_v = margemTelaFP·fov/2; horizontal α_h idem pelo aspecto) quando a
        /// distância do centro ao plano da borda é ≥ ρ: z·sen α − |y|·cos α ≥ ρ ⇒ b ≥ ρ/sen α + |y|/tan α − q·f (o mesmo com |x| e α_h)
        /// e z ≥ plano próximo + ρ. Esferas (das mãos do quadro anterior, <see cref="MaosPipaPrimeiraPessoa"/>): pinça e punho direito com
        /// o raio do braço medido da malha (RaioBracoD) e o carretel com √(raio² + meia largura²) do objeto medido.</para>
        /// <para>Limite: <paramref name="livre"/> = o maior b em que nenhum vértice visível do corpo (fora os braços) entra na imagem
        /// (<see cref="MaosPipaPrimeiraPessoa.AfastamentoLivre"/>), e o teto <see cref="afastamentoMaxFP"/>. Devolve min(preciso, livre).</para>
        /// </summary>
        float AfastamentoFP(Vector3 ancora, out float livre)
        {
            livre = 0f;
            var m = MaosPipaPrimeiraPessoa.Ativa;
            if (afastamentoMaxFP <= 0f || m == null || Time.frameCount - m.QuadroPontos > 2) return 0f;
            var t = camera.transform; Vector3 f = t.forward, u = t.up, r = t.right;
            float meioV = camera.fieldOfView * 0.5f * Mathf.Deg2Rad, meioH = Mathf.Atan(Mathf.Tan(meioV) * camera.aspect);
            float k = Mathf.Clamp(margemTelaFP, 0.5f, 1f), av = meioV * k, ah = meioH * k;
            float sv = Mathf.Sin(av), tv = Mathf.Tan(av), sh = Mathf.Sin(ah), th = Mathf.Tan(ah), perto = camera.nearClipPlane;
            float b = 0f;
            void Precisa(Vector3 q, float rho)
            {
                float z = Vector3.Dot(q, f), y = Mathf.Abs(Vector3.Dot(q, u)), x = Mathf.Abs(Vector3.Dot(q, r));
                b = Mathf.Max(b, rho / sv + y / tv - z, rho / sh + x / th - z, perto + rho - z);
            }
            Precisa(m.PincaRel, m.RaioMaoVista);
            Precisa(m.PunhoRel, m.RaioMaoVista);
            if (m.TemCarretelVisto) Precisa(m.CarretelRel, m.RaioCarretelVisto);
            livre = m.AfastamentoLivre(ancora, f, u, r, Mathf.Tan(meioV), Mathf.Tan(meioH), perto, afastamentoMaxFP);
            return Mathf.Clamp(b, 0f, livre);
        }

        // ---------------------------------------------------------------- i10 29/11/2026: copas das árvores
        // Vídeo "bugs nas rampas" (46 s): a câmera entrou numa árvore da Praça do Vento. As árvores e palmeiras só têm colisor no
        // TRONCO (CapsuleCollider; a copa não tem colisor) e esse tronco ainda é "atravessável pela câmera" (CAM-04, nome com
        // "arvore"/"palm"): nada segurava a câmera na copa. A copa = elipsoide dentro da caixa do MeshRenderer da própria árvore,
        // da fração COPA_BASE da altura até o topo, raios COPA_RAIO × meia-largura. A câmera para COPA_FOLGA antes de entrar nela
        // (aproximar é na hora, afastar é suave, como nas paredes). Com a cabeça já dentro da copa (debaixo da árvore) não mexe.
        const float COPA_BUSCA = 6f, COPA_BASE = 0.4f, COPA_RAIO = 0.9f, COPA_FOLGA = 0.3f, COPA_MIN = 0.5f;
        static readonly Collider[] copasBuf = new Collider[128];
        static readonly System.Collections.Generic.Dictionary<int, Renderer> copas = new System.Collections.Generic.Dictionary<int, Renderer>();

        /// <summary>Renderer da árvore/palmeira dona deste colisor de tronco (null = não é árvore). Guardado por colisor.</summary>
        static Renderer CopaDe(Collider c)
        {
            int id = c.GetInstanceID();
            if (copas.TryGetValue(id, out var r)) return r;
            r = null;
            if (c is CapsuleCollider)
            {
                string nome = c.name.ToLowerInvariant() + "/" + (c.transform.parent != null ? c.transform.parent.name.ToLowerInvariant() : "");
                if (nome.Contains("arvore") || nome.Contains("árvore") || nome.Contains("palmeira") || nome.Contains("tree") || nome.Contains("palm"))
                { r = c.GetComponent<Renderer>(); if (r == null) r = c.GetComponentInParent<Renderer>(); }
            }
            copas[id] = r;
            return r;
        }

        /// <summary>Distância (≤ <paramref name="d"/>) até onde a câmera pode ir de <paramref name="a"/> na direção <paramref name="dir"/>
        /// sem entrar em copa de árvore.</summary>
        static float ForaDasCopas(Vector3 a, Vector3 dir, float d)
        {
            if (d <= COPA_MIN) return d;
            int n = Physics.OverlapCapsuleNonAlloc(a, a + dir * d, COPA_BUSCA, copasBuf, Tri.MascaraCamera, QueryTriggerInteraction.Ignore);
            float lim = d;
            for (int i = 0; i < n; i++)
            {
                var c = copasBuf[i]; if (c == null) continue;
                var r = CopaDe(c); if (r == null) continue;
                var b = r.bounds; if (b.size.y < 1f) continue;
                float y0 = b.min.y + b.size.y * COPA_BASE;
                var raio = new Vector3(Mathf.Max(0.3f, b.extents.x * COPA_RAIO), Mathf.Max(0.3f, (b.max.y - y0) * 0.5f), Mathf.Max(0.3f, b.extents.z * COPA_RAIO));
                var centro = new Vector3(b.center.x, 0.5f * (y0 + b.max.y), b.center.z);
                // segmento no espaço da esfera unitária: |o + s·k|² = 1
                var o = new Vector3((a.x - centro.x) / raio.x, (a.y - centro.y) / raio.y, (a.z - centro.z) / raio.z);
                var k = new Vector3(dir.x / raio.x, dir.y / raio.y, dir.z / raio.z);
                float C = Vector3.Dot(o, o) - 1f; if (C <= 0f) continue;                      // cabeça dentro da copa: não há como sair dela
                float A = Vector3.Dot(k, k), B = 2f * Vector3.Dot(o, k), disc = B * B - 4f * A * C;
                if (disc < 0f || A < 1e-8f) continue;
                float s = (-B - Mathf.Sqrt(disc)) / (2f * A);                                     // entrada na copa (m ao longo de dir)
                if (s > 0f && s < lim) lim = s;
            }
            return lim < d ? Mathf.Max(COPA_MIN, lim - COPA_FOLGA) : d;
        }

        /// <summary>
        /// 02/12 (item 1): FOV de corrida como DIFERENÇA sobre o FOV que a câmera tem (outros sistemas — loja, cinema, veículo — põem o
        /// valor deles; aqui só se soma/tira o que este rig pôs). Abre/fecha a 12°/s; <paramref name="dt"/> = 0 tira na hora.
        /// </summary>
        /// <summary>09/12/2026: abertura extra do campo de visão (graus) que esta câmera somou para caber pipa e personagem juntos.</summary>
        float fovPipaAplicado;
        /// <summary>09/12/2026: maior abertura extra (graus) para caber pipa e personagem juntos na 3ª pessoa.</summary>
        public float fovExtraMaxPipa3P = 50f;

        /// <summary>
        /// 09/12/2026: menor abertura extra (passos de 2°) com a pipa a no máximo <see cref="margemDuraPipa3P"/> do meio-campo e os pés
        /// dentro de <see cref="margemJogador3P"/>, na distância real da câmera (encurtada por parede). Mexe no FOV só para a conta e devolve.
        /// </summary>
        float FovExtraPipa3P(Vector3 feet, Vector3 pipa)
        {
            float d = Mathf.Max(distAtual, 0.05f), f0 = fovPipaAplicado, res = fovExtraMaxPipa3P;
            for (float e = 0f; e <= fovExtraMaxPipa3P + 0.01f; e += 2f)
            {
                camera.fieldOfView += e - fovPipaAplicado; fovPipaAplicado = e;
                if (CabemJuntos3P(feet, pipa, d)) { res = e; break; }
            }
            camera.fieldOfView += f0 - fovPipaAplicado; fovPipaAplicado = f0;
            return res;
        }

        /// <summary>09/12/2026: folga (fração do meio-campo) da conta de "cabem juntos": com pipa e pés colados nas duas bordas as travas
        /// brigavam e passavam 1 centésimo (Play: pipa y 0,90 sob o painel, pés 0,05).</summary>
        public float folgaQuadro3P = 0.05f;

        /// <summary>09/12/2026: pipa a no máximo margemDuraPipa3P − folga do meio-campo e pés dentro de margemJogador3P − folga, com a
        /// câmera a <paramref name="d"/> m e o campo de visão que ela tem agora.</summary>
        bool CabemJuntos3P(Vector3 feet, Vector3 pipa, float d)
        {
            FaixaPitchPipa(feet, pipa, margemDuraPipa3P - folgaQuadro3P, out float pc, out _, d);
            float mj = margemJogador3P; margemJogador3P = mj - folgaQuadro3P;
            float pj = PitchMaxJogador3P(feet, d);
            margemJogador3P = mj;
            return pc <= pj;
        }

        void AplicarFovPipa(float alvo, float dt)
        {
            float novo = Mathf.MoveTowards(fovPipaAplicado, alvo, dt * (alvo > fovPipaAplicado ? 400f : 10f));
            if (Mathf.Approximately(novo, fovPipaAplicado)) return;
            camera.fieldOfView += novo - fovPipaAplicado;
            fovPipaAplicado = novo;
        }

        void AplicarFov(float alvo, float dt)
        {
            float novo = dt > 0f ? Mathf.MoveTowards(fovAplicado, alvo, dt * 12f) : alvo;
            if (Mathf.Approximately(novo, fovAplicado)) return;
            camera.fieldOfView += novo - fovAplicado;
            fovAplicado = novo;
        }

        void LimitarPitch()
        {
            float min = primeiraPessoa ? -1.4f : -0.75f;
            float max = primeiraPessoa ? 1.45f : 1.2f;
            pitch = Mathf.Clamp(pitch, min, max);
        }
    }
}
