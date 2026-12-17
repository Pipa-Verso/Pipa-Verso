using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Cenas das lojas enquanto o painel de compra está aberto:
    /// barbearia — o jogador senta na cadeira do barbeiro;
    /// roupas — fica dentro do provador; a cortina fecha na troca e abre com ele mostrando a roupa;
    /// pipas — fica em pé segurando a pipa escolhida, trocada a cada item visto no painel.
    /// A câmera enquadra o jogador na metade esquerda (o painel fica à direita).
    /// </summary>
    public partial class Jogo
    {
        string cenaLoja;
        Transform cenaPonto;
        GameObject objetoNaMao;
        string objetoNaMaoId;
        Cortina cortina;
        bool trocandoRoupa, trocaPendente;
        bool camCenaPronta;
        // posição suavizada da câmera da cena (própria: a câmera normal reescreve a da câmera todo quadro)
        Vector3 camCenaPos;
        Quaternion camCenaRot;
        float fovForaDaCena;
        Coroutine rotinaCena;

        /// <summary>Começa a cena da loja (chamado ao abrir o painel dentro da sala).</summary>
        void IniciarCenaLoja(string loja)
        {
            if (cenaLoja != null || !DentroDeLoja || !salas.TryGetValue(loja, out var sala)) return;
            var ponto = sala.Find("cena");
            if (ponto == null) return;
            cenaLoja = loja;
            cenaPonto = ponto;
            jogador.emote = null;
            // 29/10/2026: na barbearia o jogador fica onde apertou E enquanto a cadeira gira vazia para ele (SentarCalculado);
            // antes ele era posto no ponto "cena", que fica dentro da cadeira
            if (loja != "barbearia" || !GeniesComPose)
            {
                jogador.Teleportar(ponto.position);
                jogador.facing = Tri.YawDe(ponto.forward);
                jogador.transform.rotation = Tri.Rot(jogador.facing);
            }
            var luzEstudio = FindFirstObjectByType<PipaVerse.GTA4.LuzEstudio>() ?? new GameObject("LuzEstudio").AddComponent<PipaVerse.GTA4.LuzEstudio>();
            luzEstudio.Ligar(jogador.transform);   // GTA4 MUN-12
            jogador.congelado = true;
            camCenaPronta = false;
            fovForaDaCena = rig.camera.fieldOfView;
            if (rotinaCena != null) StopCoroutine(rotinaCena);
            rotinaCena = null;
            switch (loja)
            {
                case "barbearia":
                    rotinaCena = StartCoroutine(Sentar());
                    break;
                case "roupas":
                    cortina = sala.GetComponentInChildren<Cortina>(true);
                    if (cortina != null) cortina.Abrir(true);
                    jogador.poseFixa = "idle";
                    break;
                case "pipas":
                    // segura a pipa escolhida com as duas mãos pela borda (segurar_pipa_APROVADA, 05/10/2026)
                    jogador.poseFixa = "idle";
                    rotinaCena = StartCoroutine(SegurarPipa());
                    break;
            }
        }

        /// <summary>Fim da cena (painel fechado): levanta da cadeira, sai do provador, guarda a pipa.</summary>
        void EncerrarCenaLoja()
        {
            if (cenaLoja == null) return;
            if (rotinaCena != null) StopCoroutine(rotinaCena);
            rotinaCena = null;
            GuardarObjetoNaMao();
            rig.camera.fieldOfView = fovForaDaCena;
            // a câmera normal volta para trás do jogador, olhando para onde ele olha
            rig.yaw = Mathf.Atan2(cenaPonto.forward.x, -cenaPonto.forward.z);
            if (cenaLoja == "barbearia")
            {
                // 29/10/2026: painel fechado antes de sentar (a cadeira ainda girando vazia): solta o jogador e a cadeira volta
                if (GeniesComPose && !jogador.PoseCenaAtiva) { jogador.poseFixa = null; jogador.congelado = false; if (AcharCadeira()) { if (rotinaVolta != null) StopCoroutine(rotinaVolta); rotinaVolta = StartCoroutine(VoltarCadeiraQuandoSair()); } }
                else rotinaCena = StartCoroutine(jogador.PoseCenaAtiva ? LevantarCalculado() : Levantar(cenaPonto.position + cenaPonto.forward * 0.7f));
            }
            else
            {
                if (cenaLoja == "pipas") { jogador.FimPoseCena(); jogador.PesoCena = 1f; }
                if (cenaLoja == "roupas")
                {
                    if (cortina != null) cortina.Abrir(true);
                    jogador.Teleportar(cenaPonto.position + cenaPonto.forward * 1.3f);
                }
                jogador.poseFixa = null;
                jogador.congelado = false;
            }
            trocandoRoupa = trocaPendente = false;
            cenaLoja = null;
            var luzEstudioFim = FindFirstObjectByType<PipaVerse.GTA4.LuzEstudio>(); if (luzEstudioFim != null) luzEstudioFim.Desligar();   // GTA4 MUN-12
            LimparPrevia();                                     // saiu do provador: volta ao que está equipado
        }

        Vector3 sentadoPos, sentadoFrente;
        float bordaAssento, alturaBordaAssento;
        GameObject capaBarbeiro;
        PipaVerse.Demo.CapaBarbeiroGravada capaGravada;
        /// <summary>Quadro atual do laço sentado (para a capa e para sair dele sem salto).</summary>
        float quadroSentado;

        /// <summary>Liga/desliga as pernas por cima da borda do assento no corpo que aparece.</summary>
        void PernasNaCadeira(bool ligar)
        {
            bool genies = avatarJogador != null && avatarJogador.Pronto && avatarJogador.AnimatorVisivel != null && avatarJogador.AnimatorVisivel.isHuman;
            var raiz = genies ? avatarJogador.Raiz : jogador.transform;
            var p = raiz.GetComponent<PernasSentadas>();
            if (!ligar) { if (p != null) p.ativo = false; return; }
            if (p == null) p = raiz.gameObject.AddComponent<PernasSentadas>();
            if (genies)
            {
                var a = avatarJogador.AnimatorVisivel;
                p.coxaE = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); p.joelhoE = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); p.peE = a.GetBoneTransform(HumanBodyBones.LeftFoot);
                p.coxaD = a.GetBoneTransform(HumanBodyBones.RightUpperLeg); p.joelhoD = a.GetBoneTransform(HumanBodyBones.RightLowerLeg); p.peD = a.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            else
            {
                p.coxaE = Tri.Achar(raiz, "LeftUpLeg"); p.joelhoE = Tri.Achar(raiz, "LeftLeg"); p.peE = Tri.Achar(raiz, "LeftFoot");
                p.coxaD = Tri.Achar(raiz, "RightUpLeg"); p.joelhoD = Tri.Achar(raiz, "RightLeg"); p.peD = Tri.Achar(raiz, "RightFoot");
            }
            p.frente = sentadoFrente;
            p.borda = bordaAssento;
            p.alturaBorda = alturaBordaAssento;
            p.chao = cenaPonto != null ? cenaPonto.position.y : raiz.position.y;
            p.ativo = true;
        }

        /// <summary>Borda da frente do assento, para a perna passar por cima da cadeira.</summary>
        void MedirBordaDaCadeira(Vector3 f)
        {
            sentadoFrente = f;
            var sala = cenaPonto != null ? cenaPonto.parent : null;
            var assento = sala != null ? sala.Find("assento") : null;
            if (assento == null)
            {
                bordaAssento = Vector3.Dot(cenaPonto.position, f) + 0.22f;
                alturaBordaAssento = cenaPonto.position.y + 0.48f;
                return;
            }
            float assentoY = assento.position.y + 0.5f;
            var topo = new Vector3(assento.position.x, assento.position.y + 1.6f, assento.position.z);
            if (Physics.Raycast(topo, Vector3.down, out var h1, 2f, 1 << Tri.CamadaSoCamera, QueryTriggerInteraction.Ignore))
                assentoY = h1.point.y;
            bordaAssento = Vector3.Dot(assento.position, f) + 0.2f;
            alturaBordaAssento = assentoY;
            for (float d = 0f; d < 0.8f; d += 0.02f)
            {
                var p0 = new Vector3(assento.position.x, assentoY + 0.25f, assento.position.z) + f * d;
                if (Physics.Raycast(p0, Vector3.down, out var hb, 0.45f, 1 << Tri.CamadaSoCamera, QueryTriggerInteraction.Ignore) && hb.point.y > assentoY - 0.06f)
                {
                    bordaAssento = Vector3.Dot(hb.point, f);
                    alturaBordaAssento = hb.point.y;
                }
                else if (d > 0.06f) break;
            }
        }

        /// <summary>
        /// Senta de verdade na cadeira do barbeiro: mede o corpo visível na pose sentada (ponto mais
        /// baixo do quadril e costas, pela malha) e a cadeira (assento e encosto, por raio na colisão
        /// dela) e põe o corpo com o quadril no assento e as costas no encosto, para qualquer modelo.
        /// Chega em pé na frente da cadeira e desce até o assento durante a animação de sentar.
        /// </summary>
        // ---- cadeira do barbeiro com animação calculada no Blender sobre a malha real da cadeira
        // (referencial do ponto "cena": frente = para onde a criança olha sentada; ela começa em pé a 0,62 m
        // à frente, sobe apoiando as mãos na borda do assento e fica com as pernas penduradas)
        const float FRENTE_CADEIRA = 0.62f, QUADROS_SENTAR = 54f, QUADROS_SENTADO = 120f, QUADROS_LEVANTAR = 54f;
        /// <summary>Tempo do fim do sentar ao sentado aprovado; a capa é vestida nesse instante (quadro 12 do laço).</summary>
        const float TRANSICAO_SENTADO = 0.4f;
        bool GeniesComPose => avatarJogador != null && avatarJogador.Pronto && avatarJogador.Raiz != null
                              && avatarJogador.Raiz.GetComponent<PoseCalculadaGenies>() != null;

        // 29/10/2026 (Eduardo, print 132513: o encosto da cadeira tampava o corpo no quadro do avatar - "quando o jogador for sentar
        // na cadeira ela tem que virar"): a cadeira APROVADA (T22, modelo não muda) fica virada para o espelho; ao sentar ela gira
        // no próprio eixo, vazia, até ficar de lado para o salão (45° da frente), o jogador senta nela com a animação aprovada e
        // os dois giram juntos os 45° restantes até ficar de frente para a câmera do quadro (= referencial do ponto "cena", onde a
        // pose e a capa foram calculadas). Ao levantar: gira de volta os 45° sentado, levanta para o salão e, quando o jogador se
        // afasta (1 m do eixo), a cadeira volta vazia para o espelho. Giro rígido em volta do eixo da coluna: o corpo, os pés no
        // apoio e a capa ficam exatamente como no referencial aprovado, só girados.
        const float GIRO_LADO = 45f, T_GIRO_VAZIA = 0.9f, T_GIRO_SENTADO = 1.0f;
        Transform cadeiraGiro; Quaternion cadeiraRotRepouso; float cadeiraYaw = 180f; Coroutine rotinaVolta;

        /// <summary>Cadeira do barbeiro da sala da cena (gira em volta da própria origem, o eixo da coluna).</summary>
        bool AcharCadeira()
        {
            if (cadeiraGiro == null && cenaPonto != null && cenaPonto.parent != null)
            {
                cadeiraGiro = cenaPonto.parent.Find("cadeira_barbeiro");
                if (cadeiraGiro != null) { cadeiraRotRepouso = cadeiraGiro.rotation; cadeiraYaw = 180f; }
            }
            return cadeiraGiro != null;
        }

        /// <summary>Gira a cadeira para "yaw" (0 = de frente para a câmera do quadro, como o ponto "cena"; 180 = repouso, virada para o espelho).</summary>
        void PorCadeira(float yaw)
        {
            if (!AcharCadeira()) return;
            cadeiraYaw = yaw;
            cadeiraGiro.rotation = Quaternion.Euler(0f, yaw - 180f, 0f) * cadeiraRotRepouso;
            GirarModeloCadeira();
        }

        // 18/11/2026 (T14): com a cidade em setores o modelo da cadeira (T22_Cadeira_Modelo) não é mais filho da cadeira_barbeiro:
        // fica solto na cena perto (PecasDaSala liga junto com a sala). Ele gira junto, na mesma pose relativa à cadeira em repouso.
        Transform cadeiraModelo; Vector3 modeloPosRel; Quaternion modeloRotRel;
        void GirarModeloCadeira()
        {
            if (cadeiraGiro == null || cadeiraModelo != null && cadeiraModelo.IsChildOf(cadeiraGiro)) return;
            if (cadeiraModelo == null)
            {
                var m = PipaVerse.Mundo.PecasDaSala.Achar(PipaVerse.Mundo.PecasDaSala.Ligadas(cadeiraGiro.parent), "T22_Cadeira_Modelo");
                if (m == null) return;
                cadeiraModelo = m;   // chegou na pose gravada, a da cadeira em repouso
                modeloPosRel = Quaternion.Inverse(cadeiraRotRepouso) * (m.position - cadeiraGiro.position);
                modeloRotRel = Quaternion.Inverse(cadeiraRotRepouso) * m.rotation;
            }
            cadeiraModelo.SetPositionAndRotation(cadeiraGiro.position + cadeiraGiro.rotation * modeloPosRel, cadeiraGiro.rotation * modeloRotRel);
        }

        /// <summary>Referencial da pose (origem e rotação do ponto "cena") girado junto com a cadeira, em volta do eixo dela.</summary>
        void RefCadeira(float yaw, out Vector3 o, out Quaternion rot)
        {
            var f = cenaPonto.forward; f.y = 0f; f.Normalize();
            var r = Quaternion.Euler(0f, yaw, 0f);
            var eixo = cadeiraGiro != null ? cadeiraGiro.position : cenaPonto.position; eixo.y = cenaPonto.position.y;
            o = eixo + r * (cenaPonto.position - eixo);
            rot = r * Quaternion.LookRotation(f, Vector3.up);
        }

        IEnumerator GirarCadeiraVazia(float para, float dur)
        {
            if (!AcharCadeira()) yield break;
            float de = cadeiraYaw, delta = Mathf.DeltaAngle(de, para);
            if (Mathf.Abs(delta) < 0.01f) { PorCadeira(para); yield break; }
            for (float t = 0f; t < dur; t += Time.deltaTime) { PorCadeira(de + delta * Mathf.SmoothStep(0f, 1f, t / dur)); yield return null; }
            PorCadeira(para);
        }

        IEnumerator VoltarCadeiraQuandoSair()
        {
            while (cadeiraGiro != null && jogador != null)
            {
                var d = jogador.Posicao - cadeiraGiro.position; d.y = 0f;
                if (d.magnitude > 1f) break;
                yield return null;
            }
            yield return GirarCadeiraVazia(180f, T_GIRO_VAZIA);
            rotinaVolta = null;
        }

        /// <summary>O corpo do jogador (cápsula, câmera do quadro) acompanha o giro: fica no lugar de onde a animação aprovada começa, girado com a cadeira.</summary>
        void JogadorNoRef(Vector3 o, Quaternion rot)
        {
            var f = rot * Vector3.forward;
            jogador.facing = Tri.YawDe(f);
            jogador.transform.SetPositionAndRotation(o + f * FRENTE_CADEIRA, Tri.Rot(jogador.facing));
        }

        IEnumerator SentarCalculado()
        {
            if (rotinaVolta != null) { StopCoroutine(rotinaVolta); rotinaVolta = null; }
            bool gira = AcharCadeira();
            float lado = gira ? GIRO_LADO : 0f;
            jogador.poseFixa = "idle";
            // 1) a cadeira gira vazia até ficar de lado para o salão (o jogador ainda está onde apertou E)
            if (gira) yield return GirarCadeiraVazia(lado, Mathf.Max(0.3f, T_GIRO_VAZIA * Mathf.Abs(Mathf.DeltaAngle(cadeiraYaw, lado)) / 135f));
            RefCadeira(lado, out var o, out var rot);
            var f = rot * Vector3.forward;
            jogador.Teleportar(o + f * FRENTE_CADEIRA);
            jogador.facing = Tri.YawDe(f); jogador.transform.rotation = Tri.Rot(jogador.facing);
            if (bagObj != null) bagObj.SetActive(false);
            for (float t = 0f; t * 30f < QUADROS_SENTAR; t += Time.deltaTime)
            {
                jogador.PoseCena("pose_cadeira_sentar", Mathf.Min(QUADROS_SENTAR, t * 30f), o, rot);
                yield return null;
            }
            // 06/10/2026 — sentado APROVADO no Blender (barbearia_sentado_APROVADA: mãos nas coxas, pés balançando) com a
            // capa gravada do Blender tocando junto. As pernas vêm só da animação (o pêndulo PernasSentadas não é ligado:
            // ele mexeria as pernas fora de sincronia com o pano). Entra a partir do fim do sentar em 0,4 s.
            // 29/10/2026: sentado, gira junto com a cadeira os 45° até ficar de frente para a câmera do quadro; a capa entra no fim do giro
            const float TRANSICAO = TRANSICAO_SENTADO;
            float laco = 0f, tGiro = gira ? T_GIRO_SENTADO : 0f;
            bool mediu = false;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (gira && t <= tGiro + 0.1f)
                {
                    float y = Mathf.Lerp(lado, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / tGiro)));
                    PorCadeira(y); RefCadeira(y, out o, out rot); JogadorNoRef(o, rot);
                }
                quadroSentado = laco % QUADROS_SENTADO;
                float pesoAnterior = 1f - Mathf.SmoothStep(0f, 1f, t / TRANSICAO);
                jogador.PoseCenaTransicao("pose_cadeira_sentado", quadroSentado, o, rot, "pose_cadeira_sentar", QUADROS_SENTAR, pesoAnterior);
                if (!mediu && t > tGiro + 0.1f) { MedirBordaDaCadeira(rot * Vector3.forward); mediu = true; }
                if (capaBarbeiro == null && t > Mathf.Max(TRANSICAO, tGiro + 0.1f)) CriarCapaBarbeiro(o, rot);
                if (capaGravada != null) capaGravada.Quadro = quadroSentado;
                yield return null;
                // 21/10/2026 (3ª, capa sem piscar e sem sair do corpo desde o primeiro quadro): a capa aparece no quadro em que é
                // vestida, já ajustada; se o ajuste dos 120 quadros ainda não terminou (só na 1ª vez com esta roupa), o laço fica
                // parado nesse quadro (sentado quieto) até terminar — a capa nunca fica fora da pose nem some.
                if (capaGravada == null || capaGravada.PodeAndar) laco += Time.deltaTime * 30f;
            }
        }

        IEnumerator LevantarCalculado()
        {
            PernasNaCadeira(false);
            // o barbeiro tira a capa antes de a criança levantar (a capa gravada só existe sentada)
            RemoverCapaBarbeiro();
            bool gira = AcharCadeira();
            float lado = gira ? GIRO_LADO : 0f;
            RefCadeira(gira ? cadeiraYaw : 0f, out var o, out var rot);
            float deSentado = quadroSentado;
            // 29/10/2026: gira de volta sentado (parado no quadro em que estava) até ficar de lado para o salão
            if (gira)
            {
                float de = cadeiraYaw;
                for (float t = 0f; t < T_GIRO_SENTADO; t += Time.deltaTime)
                {
                    float y = Mathf.Lerp(de, lado, Mathf.SmoothStep(0f, 1f, t / T_GIRO_SENTADO));
                    PorCadeira(y); RefCadeira(y, out o, out rot); JogadorNoRef(o, rot);
                    jogador.PoseCena("pose_cadeira_sentado", deSentado, o, rot);
                    yield return null;
                }
                PorCadeira(lado); RefCadeira(lado, out o, out rot); JogadorNoRef(o, rot);
            }
            var f = rot * Vector3.forward;
            for (float t = 0f; t * 30f < QUADROS_LEVANTAR; t += Time.deltaTime)
            {
                // sai do sentado aprovado (no quadro em que estava) para o levantar em 0,4 s
                float pesoAnterior = 1f - Mathf.SmoothStep(0f, 1f, t / 0.4f);
                jogador.PoseCenaTransicao("pose_cadeira_levantar", Mathf.Min(QUADROS_LEVANTAR, t * 30f), o, rot, "pose_cadeira_sentado", deSentado, pesoAnterior);
                yield return null;
            }
            jogador.Teleportar(o + f * FRENTE_CADEIRA);
            jogador.FimPoseCena();
            RemoverCapaBarbeiro();
            if (bagObj != null) bagObj.SetActive(true);
            jogador.poseFixa = null;
            jogador.congelado = false;
            rotinaCena = null;
            // a cadeira volta vazia para o espelho quando o jogador se afasta dela
            if (gira) rotinaVolta = StartCoroutine(VoltarCadeiraQuandoSair());
        }

        /// <summary>
        /// Capa de barbeiro APROVADA no Blender (06/10/2026): pano e gola gravados quadro a quadro, tocados em sincronia
        /// com pose_cadeira_sentado no referencial da cadeira (<see cref="PipaVerse.Demo.CapaBarbeiroGravada"/>).
        /// </summary>
        void CriarCapaBarbeiro(Vector3 o, Quaternion rot)
        {
            RemoverCapaBarbeiro();
            var a = avatarJogador != null ? avatarJogador.AnimatorVisivel : null;
            var pescoco = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Neck) : null;
            if (pescoco == null)
            {
                Debug.LogError("Barbearia: não foi possível localizar o pescoço do avatar para vestir a capa.");
                return;
            }
            var pano = Pipa.MaterialLit(new Color(0.025f, 0.025f, 0.03f), 0.45f);
            pano.SetFloat("_Cull", 0f);   // tecido de uma camada: as duas faces aparecem
            var neoprene = Pipa.MaterialLit(new Color(0.012f, 0.012f, 0.014f), 0.2f);
            neoprene.SetFloat("_Cull", 0f);
            int layer = avatarJogador.Raiz != null ? avatarJogador.Raiz.gameObject.layer : pescoco.root.gameObject.layer;
            // 20/10/2026 (Eduardo): antes da capa o avatar tira a peça de cima (do catálogo e a da loja); volta em RemoverCapaBarbeiro
            avatarJogador.Montado?.TirarCima(true);
            if (roupaCimaObj != null) roupaCimaObj.SetActive(false);
            capaBarbeiro = new GameObject("CapaBarbeiro");
            capaGravada = capaBarbeiro.AddComponent<PipaVerse.Demo.CapaBarbeiroGravada>();
            capaGravada.Quadro = quadroSentado;
            if (!capaGravada.Configurar(o, rot, pescoco, pano, neoprene, layer)) RemoverCapaBarbeiro();
        }

        /// <summary>
        /// 21/10/2026 (Eduardo: "a toalha fica piscando e saindo do avatar toda hora"): na ENTRADA da barbearia (tela preta da
        /// transição) a capa já começa a ser ajustada ao corpo sem a peça de cima — tira e devolve a peça no mesmo quadro, nada
        /// aparece. Quando o jogador senta, a capa acha os 120 quadros prontos e é vestida de uma vez, sem sumir e voltar.
        /// </summary>
        void PrepararCapaBarbeiro(Transform sala)
        {
            if (!GeniesComPose || sala == null) return;
            var ponto = sala.Find("cena");
            var a = avatarJogador.AnimatorVisivel;
            var pescoco = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Neck) : null;
            if (ponto == null || pescoco == null) return;
            var f = ponto.forward; f.y = 0f; f.Normalize();
            bool cimaLoja = roupaCimaObj != null && roupaCimaObj.activeSelf;
            avatarJogador.Montado?.TirarCima(true);
            if (cimaLoja) roupaCimaObj.SetActive(false);
            // começa pelo quadro em que a capa é vestida ao sentar (fim da transição, ~11,9–12) e segue na ordem do laço
            try { PipaVerse.Demo.CapaBarbeiroGravada.Preparar(ponto.position, Quaternion.LookRotation(f, Vector3.up), pescoco, Mathf.FloorToInt(TRANSICAO_SENTADO * 30f) - 1); }
            finally
            {
                avatarJogador.Montado?.TirarCima(false);
                if (cimaLoja) roupaCimaObj.SetActive(true);
            }
        }

        void RemoverCapaBarbeiro()
        {
            capaGravada = null;
            if (capaBarbeiro == null) return;
            avatarJogador?.Montado?.TirarCima(false);
            if (roupaCimaObj != null) roupaCimaObj.SetActive(true);
            Destroy(capaBarbeiro);
            capaBarbeiro = null;
        }

        IEnumerator Sentar()
        {
            if (GeniesComPose) { yield return SentarCalculado(); yield break; }
            var m = jogador.personagem;
            var sala = cenaPonto.parent;
            var assento = sala.Find("assento");
            var f = cenaPonto.forward;
            var frente = cenaPonto.position + f * 0.55f;
            jogador.Teleportar(frente);
            if (bagObj != null) bagObj.SetActive(false); // sem mochila na cadeira (atravessaria o encosto)

            // 1) medir o corpo na pose sentada (escondido por 2 quadros, sem piscar a pose)
            var visuais = CorpoVisivelRenderers();
            foreach (var r in visuais) r.enabled = false;
            jogador.poseFixa = "sentado";
            if (m != null && m.Tem("sentado")) m.TocarAgora("sentado");
            yield return null;
            yield return null;
            var medida = MedirSentado(f, visuais);
            foreach (var r in visuais) if (r != null) r.enabled = true;

            // 2) medir a cadeira e calcular onde o corpo fica
            sentadoFrente = f;
            sentadoPos = cenaPonto.position;
            if (medida.ok && assento != null)
            {
                var direita = Vector3.Cross(Vector3.up, f);
                float assentoY = assento.position.y + 0.5f;
                var topo = new Vector3(assento.position.x, assento.position.y + 1.6f, assento.position.z);
                if (Physics.Raycast(topo, Vector3.down, out var h1, 2f, 1 << Tri.CamadaSoCamera, QueryTriggerInteraction.Ignore))
                    assentoY = h1.point.y;
                float encosto = Vector3.Dot(assento.position, f) - 0.2f;
                var meio = new Vector3(assento.position.x, assentoY + 0.28f, assento.position.z) + f * 0.3f;
                if (Physics.Raycast(meio, -f, out var h2, 1.2f, 1 << Tri.CamadaSoCamera, QueryTriggerInteraction.Ignore))
                    encosto = Vector3.Dot(h2.point, f);
                // quadril: fundo no assento (+5 mm), costas no encosto (+1 cm), centrado na cadeira
                var delta = Vector3.up * (assentoY + 0.005f - medida.fundo)
                          + f * (encosto + 0.01f - medida.costas)
                          + direita * Vector3.Dot(assento.position - medida.quadril, direita);
                sentadoPos = jogador.transform.position + delta;
                // borda da frente do assento: raios descendo, avançando do centro para a frente
                bordaAssento = Vector3.Dot(assento.position, f) + 0.2f;
                alturaBordaAssento = assentoY;
                for (float d = 0f; d < 0.8f; d += 0.02f)
                {
                    var p0 = new Vector3(assento.position.x, assentoY + 0.25f, assento.position.z) + f * d;
                    if (Physics.Raycast(p0, Vector3.down, out var hb, 0.45f, 1 << Tri.CamadaSoCamera, QueryTriggerInteraction.Ignore) && hb.point.y > assentoY - 0.06f)
                    {
                        bordaAssento = Vector3.Dot(hb.point, f);
                        alturaBordaAssento = hb.point.y;
                    }
                    else if (d > 0.06f) break;
                }
            }

            // 3) em pé na frente → desce até o assento durante "sentar"
            float dur = m != null && m.Tem("sentar") ? m.Duracao("sentar") : 0.6f;
            jogador.poseFixa = "sentar";
            if (m != null && m.Tem("sentar")) m.TocarAgora("sentar");
            var ini = jogador.transform.position;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                jogador.transform.position = Vector3.Lerp(ini, sentadoPos, k);
                yield return null;
            }
            jogador.transform.position = sentadoPos;
            jogador.poseFixa = "sentado";
            PernasNaCadeira(true);
            rotinaCena = null;
        }

        IEnumerator Levantar(Vector3 destino)
        {
            var m = jogador.personagem;
            PernasNaCadeira(false);
            float dur = m != null && m.Tem("levantar") ? m.Duracao("levantar") * 0.9f : 0.5f;
            jogador.poseFixa = "levantar";
            if (m != null && m.Tem("levantar")) m.TocarAgora("levantar");
            var ini = jogador.transform.position;
            var fim = new Vector3(destino.x, cenaPonto != null ? cenaPonto.position.y : destino.y, destino.z);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                if (DentroDeLoja) jogador.transform.position = Vector3.Lerp(ini, fim, k);
                yield return null;
            }
            if (DentroDeLoja) jogador.Teleportar(fim);
            if (bagObj != null) bagObj.SetActive(true);
            jogador.poseFixa = null;
            jogador.congelado = false;
            rotinaCena = null;
        }

        /// <summary>Renderers do corpo que aparece (avatar Genies ou modelo do jogador), sem acessórios.</summary>
        System.Collections.Generic.List<Renderer> CorpoVisivelRenderers()
        {
            var raiz = avatarJogador != null && avatarJogador.Pronto ? avatarJogador.Raiz : jogador.transform;
            var l = new System.Collections.Generic.List<Renderer>();
            foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled) l.Add(r);
            return l;
        }

        struct MedidaSentado { public bool ok; public float fundo, costas; public Vector3 quadril; }

        /// <summary>
        /// Na pose sentada: altura do ponto mais baixo do corpo sob o quadril (onde ele apoia no
        /// assento) e a posição das costas ao longo de <paramref name="f"/> (o mais para trás entre o
        /// quadril e a altura do peito). Pela malha deformada, então vale para qualquer proporção.
        /// </summary>
        MedidaSentado MedirSentado(Vector3 f, System.Collections.Generic.List<Renderer> corpo)
        {
            var r = new MedidaSentado();
            bool genies = avatarJogador != null && avatarJogador.Pronto && avatarJogador.AnimatorVisivel != null;
            var quadril = genies ? avatarJogador.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips) : Tri.Achar(jogador.transform, "Hips");
            if (quadril == null) return r;
            var q = quadril.position;
            var direita = Vector3.Cross(Vector3.up, f);
            float fundo = float.MaxValue, costas = float.MaxValue;
            var malha = new Mesh();
            foreach (var rr in corpo)
            {
                if (!(rr is SkinnedMeshRenderer smr)) continue;
                smr.BakeMesh(malha, true);
                var mtx = smr.transform.localToWorldMatrix;
                foreach (var v0 in malha.vertices)
                {
                    var v = mtx.MultiplyPoint3x4(v0);
                    var d = v - q;
                    float lat = Vector3.Dot(d, direita), fr = Vector3.Dot(d, f);
                    // fundo: sob o quadril (nádegas e parte de trás das coxas), não os pés
                    if (Mathf.Abs(lat) < 0.2f && fr > -0.2f && fr < 0.25f && d.y < 0.05f && d.y > -0.3f && v.y < fundo) fundo = v.y;
                    // costas: do quadril até a altura do peito, no meio do corpo
                    if (Mathf.Abs(lat) < 0.15f && d.y > 0.02f && d.y < 0.45f && fr < costas) costas = fr;
                }
            }
            Destroy(malha);
            if (fundo == float.MaxValue || costas == float.MaxValue) return r;
            r.ok = true;
            r.fundo = fundo;
            r.costas = Vector3.Dot(q, f) + costas;
            r.quadril = q;
            return r;
        }

        // ------------------------------------------------------------ provador
        /// <summary>
        /// Equipamento mudou no painel. No provador a troca acontece com a cortina fechada:
        /// fecha, o tecido balança, troca, abre e o jogador comemora a roupa nova.
        /// </summary>
        void AoMudarEquipamentoNaLoja()
        {
            if (cenaLoja != "roupas" || cortina == null) { AplicarEquipamento(); return; }
            if (trocandoRoupa) { trocaPendente = true; return; }
            StartCoroutine(TrocarNoProvador());
        }

        IEnumerator TrocarNoProvador()
        {
            trocandoRoupa = true;
            // 20/10/2026 (bug "cliquei na mochila/boné e o personagem não trocou"): o clique feito DURANTE a comemoração
            // marcava trocaPendente, mas o laço da cortina já tinha acabado e ninguém aplicava a troca — um item sim, outro
            // não (Player.log do build: azul, kawaii e bat vestiram; montblank, converse e liderpapel nunca). E como
            // PreverNoProvador ignora o mesmo id, clicar de novo no cartão também não fazia nada. Agora a comemoração
            // é interrompida pelo clique novo e a cortina fecha outra vez com a peça escolhida.
            while (true)
            {
                do
                {
                    trocaPendente = false;
                    cortina.Abrir(false);
                    yield return new WaitForSeconds(0.5f);
                    cortina.Balancar(1.1f);
                    yield return new WaitForSeconds(0.55f);
                    AplicarEquipamento();
                    yield return new WaitForSeconds(0.55f);
                } while (trocaPendente && cenaLoja == "roupas");
                if (cenaLoja != "roupas") { trocandoRoupa = false; yield break; }
                cortina.Abrir(true);
                var m = jogador.personagem;
                if (m != null && m.Tem("comemorar"))
                {
                    jogador.poseFixa = "comemorar";
                    // 20/10/2026: espera a comemoração, mas sai na hora se chegou outra peça (antes: WaitForSeconds inteiro)
                    float dur = m.Duracao("comemorar");
                    for (float t = 0f; t < dur && !trocaPendente && cenaLoja == "roupas"; t += Time.deltaTime) yield return null;
                }
                if (cenaLoja == "roupas") jogador.poseFixa = "idle";
                if (!trocaPendente || cenaLoja != "roupas") break;   // 20/10/2026: clique pendente → troca de novo
            }
            trocandoRoupa = false;
        }

        // ------------------------------------------------------------ prévia no provador (tarefa 7, 05/10/2026)
        // Roupa, boné ou mochila escolhidos no painel aparecem no avatar ANTES de comprar (sem salvar nada).
        // null = sem prévia naquele lugar (vale o equipado); "" = prévia sem a peça.
        string previaCima, previaBaixo, previaBone, previaBag, previaItemId;
        string RoupaCimaVista => previaCima ?? estado.roupaCima;
        string RoupaBaixoVista => previaBaixo ?? estado.roupaBaixo;
        string BoneVisto => previaBone ?? estado.bone;
        string BagVista => previaBag ?? estado.bag;

        void PreverNoProvador(Catalogo.Item it)
        {
            if (it == null || (it.tipo != "roupa" && it.tipo != "bone" && it.tipo != "bag" && it.tipo != "peca")) return;
            if (it.id == previaItemId) return;                  // o mesmo item (painel redesenhado depois de comprar): não refaz
            previaItemId = it.id;
            previaCima = previaBaixo = previaBone = previaBag = null;
            if (it.tipo != "peca") DesfazerPreviaPeca();
            switch (it.tipo)
            {
                case "peca": PreverPeca(it.id); break;
                case "bone": previaBone = it.id; break;
                case "bag": previaBag = it.id; break;
                case "roupa":
                    string parte = Catalogo.De(it.id)?.parte ?? "cima";
                    if (parte == "baixo")
                    {
                        previaBaixo = it.id;
                        if (Catalogo.De(estado.roupaCima)?.parte == "inteira") previaCima = "";
                    }
                    else
                    {
                        previaCima = it.id;
                        if (parte == "inteira") previaBaixo = "";
                    }
                    break;
            }
            AoMudarEquipamentoNaLoja();
        }

        /// <summary>Comprou/equipou no painel: vale o que foi salvo (a prévia some, sem refazer o mesmo item).</summary>
        void AoMudarEquipamentoComPrevia()
        {
            previaCima = previaBaixo = previaBone = previaBag = null;
            DesfazerPreviaPeca();
            AoMudarEquipamentoNaLoja();
        }

        void LimparPrevia()
        {
            bool tinha = previaCima != null || previaBaixo != null || previaBone != null || previaBag != null;
            previaCima = previaBaixo = previaBone = previaBag = previaItemId = null;
            DesfazerPreviaPeca();
            if (tinha) AplicarEquipamento();
        }

        // ------------------------------------------------------------ roupas do catálogo do avatar (Reelo Wear, 30/10/2026)
        // A coleção Quebrada/Jotaz são peças do catálogo próprio (malha presa ao esqueleto, versão do menino, recorte da pele):
        // vestir muda a FICHA do avatar. No provador a peça é vestida só para ver; a lista de peças de antes volta ao sair dela.
        List<string> pecasAntesPrevia;

        PipaVerse.AvatarProprio.AvatarMontado MontadoJogador => avatarJogador != null ? avatarJogador.Montado : null;

        /// <summary>A peça está na ficha salva (a prévia do provador não conta).</summary>
        bool PecaVestida(string id)
        {
            var m = MontadoJogador;
            if (m == null) return false;
            return pecasAntesPrevia != null ? pecasAntesPrevia.Contains(id) : m.Vestida(id);
        }

        /// <summary>Veste (ou tira) a peça de verdade e guarda a ficha; tira a roupa antiga da loja que ocupava o mesmo lugar.</summary>
        void VestirPeca(string id)
        {
            var m = MontadoJogador;
            if (m == null) return;
            DesfazerPreviaPeca(false);
            if (m.Vestida(id)) m.Tirar(id);
            else
            {
                m.Vestir(id);
                LiberarVagaDaPeca(id, false);
            }
            estado.avatarGenies = avatarJogador.Definicao();
        }

        void PreverPeca(string id)
        {
            var m = MontadoJogador;
            if (m == null) return;
            if (pecasAntesPrevia == null) pecasAntesPrevia = new List<string>(m.pecas);
            else { m.pecas.Clear(); m.pecas.AddRange(pecasAntesPrevia); }
            m.Vestir(id);
            LiberarVagaDaPeca(id, true);
        }

        /// <summary>A roupa/boné antigos da loja (RoupasGenies, acessório) na mesma vaga saem: de verdade ou só na prévia.</summary>
        void LiberarVagaDaPeca(string id, bool previa)
        {
            var e = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia?.Entrada(id);
            if (e == null) return;
            string vaga = PipaVerse.AvatarProprio.AvatarMontado.Vaga(e.categoria);
            bool cima = vaga == "cima" || vaga == "inteira" || (vaga == "baixo" && Catalogo.De(estado.roupaCima)?.parte == "inteira");
            bool baixo = vaga == "baixo" || vaga == "inteira";
            if (previa)
            {
                if (cima) previaCima = "";
                if (baixo) previaBaixo = "";
                if (e.categoria == "Hat") previaBone = "";
            }
            else
            {
                if (cima) estado.roupaCima = "";
                if (baixo) estado.roupaBaixo = "";
                if (e.categoria == "Hat") estado.bone = "";
            }
        }

        /// <summary>Volta a ficha de antes da prévia de uma peça do catálogo (se houver).</summary>
        void DesfazerPreviaPeca(bool remontar = true)
        {
            if (pecasAntesPrevia == null) return;
            var m = MontadoJogador;
            if (m != null)
            {
                m.pecas.Clear(); m.pecas.AddRange(pecasAntesPrevia);
                if (remontar) m.Remontar();
            }
            pecasAntesPrevia = null;
        }

        // ------------------------------------------------------------ pipa na mão
        /// <summary>Item visto no painel: na loja de pipas, é o que o jogador segura; no provador, a peça vestida.</summary>
        void AoSelecionarNaLoja(Catalogo.Item it)
        {
            if (cenaLoja == "roupas") { PreverNoProvador(it); return; }
            if (cenaLoja != "pipas") return;
            string id = it != null ? it.id : null;
            if (id == objetoNaMaoId && objetoNaMao != null) return;
            GuardarObjetoNaMao();
            objetoNaMaoId = id;
            pipaModeloNaMao = null;
            soNaPrevia = SoNaPrevia(it);
            if (it == null) return;
            // 26/11/2026 (t06, coordenador: "a pegada com os punhos apertando a peça não serve"): rolinho de linha e carretel novo sem
            // pose de mão aprovada = o avatar fica parado de mãos livres e a peça aparece só na prévia (Inventario mostra a caixa)
            if (soNaPrevia) return;
            // 20/10/2026: cada item com a sua pose aprovada no Blender (tools/loja/poses): baú, carretel, amarração (cabresto), rabiola;
            // pipa e as outras peças continuam com segurar_pipa
            string seg = SegurarDe(it);
            if (seg != null && PrepararSegurar(seg, it)) return;
            GameObject g;
            float altura = 0.34f;
            // 18/11/2026 (T5): sem a pose aprovada, o carretel caseiro do nível (o carretel antigo foi apagado)
            var gc = it.tipo == "linha" ? CarreteisQuebrada.Criar(it.eqTipo == "carretel" ? Mathf.Min(it.nivel, 3) : 1, true) : null;
            bool carretel = gc != null;
            if (carretel) { g = gc; altura = 0.2f; }
            else
            {
                // rabiola: mostra a pipa equipada (a rabiola vai presa nela)
                var cor = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" ? it.cor : CorPipaEquipada();
                bool daSkin = it.tipo == "pipa" || it.tipo == "skin";   // 18/10: pipa de plástico/tecido na mão com o material dela
                g = Pipa.ConstruirMalha(cor, baixo: daSkin ? it.CorBaixo : cor, material: daSkin ? it.material : MaterialPipa.Papel, vitrine: true,
                                        modeloRef: daSkin ? it.modeloRef : null);   // 28/10: pipas-modelo
                pipaModeloNaMao = daSkin && !string.IsNullOrEmpty(it.modeloRef) ? it.modeloRef : null;   // 03/11: pegada adaptada (PegadaNaMao)
                // 21/10/2026 (T19, Eduardo: "as armações ainda estão mostrando a pipa inteira"): armação = só as varetas e a linha que as fecha
                if (it.tipo == "componente" && it.eqTipo == "armacao") VitrinePrevia.SoArmacao(g, it);
            }
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaJogador;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (carretel) g.AddComponent<SeguirMao>().Configurar(MaoQueSegura, () => jogador.transform.forward, altura, carretel);
            else g.transform.localScale = Vector3.one * PIPA_NA_MAO_ESCALA;   // pipa de 60 cm; posição vem de SegurarPipa (nas mãos)
            objetoNaMao = g;
            pipaNasMaos = !carretel;
            // 27/11/2026 (t06, Eduardo aprovou as 45 poses: "cada modelo precisa de uma pose diferente"): pipa na mão com a pose DO
            // MODELO (Resources/pose_segurar_pipa_<modelo>.json + segurar_pipa_<modelo>_na_mao.json, quadro da raiz "Corpo"); a
            // pipa padrão (e as peças que mostram a pipa) usam a da quadrada; sem os dados, fica a pose de sempre (segurar_pipa)
            if (!carretel)
            {
                bool daSkin2 = it.tipo == "pipa" || it.tipo == "skin";
                string idPipa = daSkin2 && !string.IsNullOrEmpty(it.modeloRef) ? it.modeloRef : "quadrada";
                if (it.tipo == "componente" && it.eqTipo == "armacao") idPipa = null;   // a armação sozinha não é a pipa inteira
                if (idPipa != null && PoseDaPipa(idPipa, out var dp))
                {
                    segurarAtual = "pipa_" + idPipa; segurarDados = dp;
                    pipaNasMaos = false; pipaModeloNaMao = null;   // a pose já é a do modelo: sem a pegada adaptada
                }
            }
        }

        /// <summary>27/11/2026 (t06): dados da pose aprovada de segurar a pipa <paramref name="id"/> (null/false se faltam).</summary>
        bool PoseDaPipa(string id, out DadosPipaNaMao d)
        {
            d = null;
            string seg = "pipa_" + id;
            if (PoseCalculadaGenies.Quadros("pose_segurar_" + seg) == 0) return false;
            if (!segurarCache.TryGetValue(seg, out d))
            {
                var ta = Resources.Load<TextAsset>("segurar_" + seg + "_na_mao");
                d = ta != null ? JsonUtility.FromJson<DadosPipaNaMao>(ta.text) : null;
                segurarCache[seg] = d;
            }
            return d != null && d.q != null && d.quadros > 0;
        }

        // ------------------------------------------------------------ pipa nas mãos (pose calculada no Blender)
        const string CLIPE_SEGURAR = "pose_segurar_pipa";
        const float PIPA_NA_MAO_ESCALA = 0.6f;
        bool pipaNasMaos;
        /// <summary>03/11/2026: pipa-modelo na mão (null = a pipa aprovada): a <see cref="PegadaNaMao"/> adapta a pegada à armação dela.</summary>
        string pipaModeloNaMao;
        float[] pipaQuadros; int pipaN;
        [System.Serializable] class DadosPipaNaMao { public int quadros; public float escala; public float[] q; }

        /// <summary>
        /// Loop da pose segurar_pipa (60 quadros, 2 s) no ponto da cena; a pipa vai junto, no lugar medido no Blender
        /// (origem e eixos da malha por quadro, no referencial do avatar: x direita, y cima, z frente).
        /// </summary>
        IEnumerator SegurarPipa()
        {
            if (pipaQuadros == null)
            {
                var ta = Resources.Load<TextAsset>("pipa_na_mao");
                if (ta != null) { var d = JsonUtility.FromJson<DadosPipaNaMao>(ta.text); pipaQuadros = d.q; pipaN = d.quadros; }
            }
            int nq = PoseCalculadaGenies.Quadros(CLIPE_SEGURAR);
            if (nq == 0 || pipaQuadros == null) { jogador.poseFixa = "segurar_alto"; yield break; }
            var frente = cenaPonto.forward; frente.y = 0f;
            var rot = Quaternion.LookRotation(frente.normalized, Vector3.up);
            float t = 0f;
            string clipeAntes = null; float quadroAntes = 0f, mistura = 0f;   // troca de item: 0,3 s de mistura entre as poses
            string clipeAgora = CLIPE_SEGURAR; float qAgora = 0f;
            while (cenaLoja == "pipas")
            {
                if (soNaPrevia && objetoNaMao == null)
                {
                    // 26/11/2026 (t06): peça só na prévia — sem pose de segurar (poseFixa "idle", como no provador da Reelo Wear)
                    jogador.FimPoseCena();
                    clipeAntes = null; mistura = 0f;
                    yield return null;
                    continue;
                }
                t += Time.deltaTime;
                string clipe = segurarAtual != null ? "pose_segurar_" + segurarAtual : CLIPE_SEGURAR;
                if (clipe != clipeAgora) { clipeAntes = clipeAgora; quadroAntes = qAgora; mistura = 1f; clipeAgora = clipe; }
                int n = clipe == CLIPE_SEGURAR ? nq : PoseCalculadaGenies.Quadros(clipe);
                if (n <= 0) { n = nq; clipe = clipeAgora = CLIPE_SEGURAR; }
                float q = (t * 30f) % n; qAgora = q;
                mistura = Mathf.Max(0f, mistura - Time.deltaTime / 0.3f);
                var origem = jogador.transform.position;
                jogador.PesoCena = 1f;
                jogador.PoseCenaTransicao(clipe, q, origem, rot, mistura > 0f ? clipeAntes : null, quadroAntes, Mathf.SmoothStep(0f, 1f, mistura));
                float[] qs = null; int qn = 0;
                if (objetoNaMao != null && segurarAtual != null && segurarDados != null) { qs = segurarDados.q; qn = segurarDados.quadros; }
                else if (objetoNaMao != null && pipaNasMaos) { qs = pipaQuadros; qn = pipaN; }
                if (qs != null && qn > 0)
                {
                    int a = Mathf.FloorToInt(q) % qn, b = (a + 1) % qn; float w = q - Mathf.Floor(q);
                    Vector3 V(int f, int k) => new Vector3(qs[9 * f + k], qs[9 * f + k + 1], qs[9 * f + k + 2]);
                    var o = Vector3.Lerp(V(a, 0), V(b, 0), w); var y = Vector3.Lerp(V(a, 3), V(b, 3), w); var z = Vector3.Lerp(V(a, 6), V(b, 6), w);
                    objetoNaMao.transform.SetPositionAndRotation(origem + rot * o, Quaternion.LookRotation(rot * z, rot * y));
                    objetoNaMao.transform.localScale = Vector3.one * (segurarAtual != null ? segurarDados.escala : PIPA_NA_MAO_ESCALA);
                    // 03/11/2026 (Eduardo: "a rabiola fica fora da mão direita"; "as mãos atravessam a pipa"): o lugar acima é o do
                    // esqueleto padrão; depois da pose, a PegadaNaMao leva o objeto às mãos reais (FormaCorpo) e adapta a pipa-modelo
                    var pg = PegadaDoAvatar();
                    pg?.Marcar(objetoNaMao.transform, segurarAtual ?? "pipa", segurarAtual == null ? pipaModeloNaMao : null);
                    // 26/11/2026 (t06): rolinho / carretel novo — cada mão anda ao longo do eixo da peça até encostar (FOLGA_MAO)
                    if (pg != null && pecaEixo != null && segurarAtual == "carretel")
                    {
                        var ex = pecaEixo.TransformVector(Vector3.right);   // +X do eixo = lado da mão esquerda (mundo, com a escala)
                        pg.Afastar(ex * andarE, -ex * andarD, GIRO_PUNHO_PECA);
                    }
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------ baú, carretel, amarração e rabiola nas mãos (20/10/2026)
        // Poses aprovadas pelo Eduardo no Blender (tools/loja/poses/*_PARA_APROVAR.blend), exportadas por
        // tools/loja/poses/unity/exportar_loja_unity.py: Resources/pose_segurar_<nome>.json (corpo + dedos + ForeArmTwist) e
        // Resources/segurar_<nome>_na_mao.json (o objeto por quadro no referencial do avatar: origem, eixo y, eixo z; + escala).
        // O objeto: baú = o da loja (Lojas/Bau_Loja, a 55%); os outros = a malha do próprio Blender (Lojas/segurar_<nome>_na_mao.glb).
        string segurarAtual;
        DadosPipaNaMao segurarDados;
        readonly Dictionary<string, DadosPipaNaMao> segurarCache = new Dictionary<string, DadosPipaNaMao>();

        static string SegurarDe(Catalogo.Item it)
        {
            if (it.oferta == "bau") return "bau";
            if (it.tipo == "rabiola") return "rabiola";
            { var nova = PegadaNova(it); if (nova != null && PoseNovaPronta(nova)) return nova; }   // 26/11 (t06): pose nova aprovada (carretel novo)
            if (it.tipo == "linha") return "carretel";
            if (it.tipo == "componente" && it.eqTipo == "cabresto") return "amarracao";
            // 21/10/2026 (T19): a armação (só as varetas) segurada pela vareta de atravessado, nas duas mãos (pose_segurar_armacao)
            if (it.tipo == "componente" && it.eqTipo == "armacao") return "armacao";
            return null;
        }

        /// <summary>
        /// 21/10/2026 (T19, Eduardo: "não está mudando o carretel conforme o carretel selecionado ... a mesma coisa para as rabiolas"):
        /// o objeto da pose aprovada vira o item escolhido no painel. Carretel: "Carretel nível N" sem linha sai com o miolo do
        /// Carretel_Vazio aprovado; com linha instalada (cartão "Vender: Carretel" com <see cref="Catalogo.Item.linhaNivel"/>), sai com a
        /// linha na cor do nível dela; a madeira no acabamento do nível do carretel. "Linha nível N" fica com a linha na cor do nível (como o cartão).
        /// Rabiola: os laços alternam as duas cores da rabiola escolhida (nível 1 branco/vermelho, nível 2+ amarelo/azul, as do jogo).
        /// </summary>
        public static void ItemNaMao(GameObject g, string seg, Catalogo.Item it)
        {
            if (g == null || it == null) return;
            if (seg == "carretel") CarretelDoItem(g, it);
            else if (seg == "rabiola") RabiolaDoItem(g, it);
        }

        static void Apagar(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// <summary>
        /// Acabamento do nível (<see cref="Acabamentos"/>, aprovado em 19/10: 1 grafite, 2 cromado, 3 dourado) na madeira do carretel, em
        /// todas as submalhas (sub = -1) ou numa só; vale para o material do glTF (baseColorFactor/metallicFactor/roughnessFactor) e o do URP.
        /// Cromado e dourado são metal liso: a textura da madeira sai (senão o dourado vira cobre sobre o marrom).
        /// </summary>
        public static void AcabarCarretel(Renderer r, int nivel, MaterialPropertyBlock bloco, int sub = -1)
        {
            if (r == null || nivel <= 0 || nivel >= Acabamentos.Length) return;
            var a = Acabamentos[nivel];
            bool metal = a.metal >= 0.99f;
            int n = Mathf.Max(1, r.sharedMaterials.Length);
            for (int s = 0; s < n; s++)
            {
                if (sub >= 0 && s != sub) continue;
                r.GetPropertyBlock(bloco, s);
                if (metal) { bloco.SetTexture("_BaseMap", Texture2D.whiteTexture); bloco.SetTexture("baseColorTexture", Texture2D.whiteTexture); }
                bloco.SetColor("_BaseColor", a.cor); bloco.SetColor("baseColorFactor", a.cor);
                bloco.SetFloat("_Metallic", a.metal); bloco.SetFloat("metallicFactor", a.metal);
                bloco.SetFloat("_Smoothness", a.liso); bloco.SetFloat("roughnessFactor", 1f - a.liso);
                r.SetPropertyBlock(bloco, s);
            }
        }

        /// <summary>Linha do carretel na cor do nível dela (nível 1 = branca de fábrica).</summary>
        static void TingirLinha(Renderer linha, int nivelLinha, MaterialPropertyBlock bloco)
        {
            int n = Mathf.Clamp(nivelLinha - 1, 0, Acabamentos.Length - 1);
            if (linha == null || n <= 0) return;
            var a = Acabamentos[n];
            linha.GetPropertyBlock(bloco, 0);
            bloco.SetColor("baseColorFactor", a.cor); bloco.SetColor("_BaseColor", a.cor);
            linha.SetPropertyBlock(bloco, 0);
        }

        static void CarretelDoItem(GameObject g, Catalogo.Item it)
        {
            Renderer corpo = null, linha = null;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (r.name.StartsWith("carretel_manivela_1")) linha = r; else if (corpo == null) corpo = r; }
            if (corpo == null) return;
            // 26/11/2026 (t06): rolinho e carretel novo NÃO entram na pose "carretel" (punhos apertando a peça: reprovado) — ver SoNaPrevia
            // 18/11/2026 (T5): níveis 1–3 = latinha, garrafa PET, lata de leite no mesmo cabo e manivela (mesmo referencial da malha):
            // o recipiente entra no lugar do tambor e a pose aprovada continua a mesma. A linha à venda aparece na latinha.
            int nivelCar = it.eqTipo == "carretel" ? it.nivel : 1;
            var caseiro = Demo.CarreteisQuebrada.Criar(nivelCar, it.eqTipo != "carretel" || it.linhaNivel > 0);
            if (caseiro != null)
            {
                // a malha do segurar_carretel_na_mao está no referencial da pose do Blender (eixo do carretel em Y, escala 1/0,879,
                // tambor em y = 0,049); o carretel caseiro vem no referencial do carretel_manivela (eixo em X): medido em
                // tools/ue/rs/t5_referencial.cs (caixas iguais nos 3 eixos: 0,110 × 0,225 × 0,110)
                caseiro.transform.SetParent(corpo.transform, false);
                caseiro.transform.localRotation = new Quaternion(-0.5f, 0.5f, -0.5f, 0.5f);
                caseiro.transform.localPosition = new Vector3(0f, 0.049f, 0f);
                caseiro.transform.localScale = Vector3.one * (1f / 0.879f);
                corpo.enabled = false;
                if (linha != null) linha.enabled = false;
                Demo.CarreteisQuebrada.TingirLinha(caseiro, it.eqTipo == "carretel" ? it.linhaNivel : it.nivel);
                return;
            }
            int n = Mathf.Clamp(it.nivel - 1, 0, Acabamentos.Length - 1);
            var bloco = new MaterialPropertyBlock();
            if (it.eqTipo == "carretel" && it.linhaNivel > 0)
            {
                // carretel com linha instalada (o do jogador, à venda): com a linha, na cor do nível dela
                TingirLinha(linha, it.linhaNivel, bloco);
                AcabarCarretel(corpo, n, bloco);
            }
            else if (it.eqTipo == "carretel")
            {
                if (linha != null) { linha.enabled = false; Apagar(linha.gameObject); }
                // o miolo torneado e o furo do carretel vazio aprovado (mesmo referencial da malha do corpo: medido, topo y = 0,159 nos dois)
                var p = Resources.Load<GameObject>("Lojas/Carretel_Vazio");
                if (p != null)
                    foreach (Transform f in p.transform)
                    {
                        var c = Instantiate(f.gameObject, corpo.transform, false);
                        c.name = f.name;
                        var rc = c.GetComponent<Renderer>();
                        if (rc != null && !f.name.StartsWith("Carretel_furo")) AcabarCarretel(rc, n, bloco);
                    }
                AcabarCarretel(corpo, n, bloco);
            }
            else TingirLinha(linha, it.nivel, bloco);
        }

        // ------------------------------------------------------------ 26/11/2026 (t06): rolinho de linha e carretel novo na mão
        // Pose aprovada "carretel" (tools/loja/poses/carretel/segurar_carretel.py): centro do tambor C, eixo atravessado (esquerda ↔
        // direita do avatar); mão esquerda fechada na ponta de eixo, mão direita no puxador 29,9 mm acima do eixo; centro do tambor
        // e o eixo atravessado (+X do referencial do carretel_manivela = lado da mão esquerda, +Y = cima). A peça nova fica no MESMO
        // eixo e cada mão anda ao longo dele até a malha da mão ficar a 3 mm da malha da peça. MEDIDO no Blender em 26/11 na cópia
        // tools/pedidos_2026-11-26b/t06_rolinhos/blender (t06_busca.py + t06_conferir.py, malhas do Genies e dos FBX aprovados):
        //   face de dentro da mão na pose aprovada: E 50,0 mm, D 45,9 mm do centro (todos os quadros);
        //   rolinho (meia largura 46,3 mm, 15 mm acima do eixo): E −2,9 mm, D −3,0 mm (para dentro);
        //   carretel novo (meia largura 79,9 mm): E +32,1 mm, D +36,2 mm (para fora; vale com o X do FBX para os dois lados).
        // Conferido com este IK: Biomecanica OK em todos os quadros, mão×peça 3,0–3,6 mm, 0 vértices dentro, nada no tronco.
        /// <summary>
        /// 26/11/2026 (t06, coordenador): a pegada pela pose "carretel" (punhos fechados apertando a peça pelas laterais) foi
        /// REPROVADA. Poses novas no Blender (tools/pedidos_2026-11-26b/t06_rolinhos/blender/APROVAR_segurar_carretel_rolinho_2026-11-26.blend).
        /// Carretel novo: APROVADO pelo Eduardo em 26/11 → Resources/pose_segurar_carretel_novo.json + segurar_carretel_novo_na_mao.json.
        /// Rolinho: APROVADO pelo Eduardo em 26/11 (palma para cima) → Resources/pose_segurar_rolinho.json + segurar_rolinho_na_mao.json.
        /// </summary>
        public const bool POSE_CARRETEL_NOVO_APROVADA = true;
        public const bool POSE_ROLINHO_APROVADA = true;
        bool soNaPrevia;

        /// <summary>Rolinho de linha ou carretel novo (carretilha, nível 4+)? As carretilhas caseiras com cabo (1–3) seguem a pose antiga.</summary>
        public static bool PecaNova(Catalogo.Item it) =>
            it != null && (Demo.RolinhosLinha.EhRolinho(it) || (it.tipo == "linha" && it.eqTipo == "carretel" && Demo.CarreteisQuebrada.EhCarretilha(it.nivel)));

        /// <summary>Nome da pegada nova da peça ("rolinho" / "carretel_novo"); null se não é peça nova.</summary>
        static string PegadaNova(Catalogo.Item it) => !PecaNova(it) ? null : Demo.RolinhosLinha.EhRolinho(it) ? "rolinho" : "carretel_novo";

        /// <summary>A pose nova da peça está aprovada e os dados dela estão no projeto?</summary>
        static bool PoseNovaPronta(string seg)
        {
            bool aprovada = seg == "rolinho" ? POSE_ROLINHO_APROVADA : seg == "carretel_novo" && POSE_CARRETEL_NOVO_APROVADA;
            return aprovada && PoseCalculadaGenies.Quadros("pose_segurar_" + seg) > 0 && Resources.Load<TextAsset>("segurar_" + seg + "_na_mao") != null;
        }

        /// <summary>Peça nova sem pose de mão aprovada: o avatar não a segura; a loja mostra a prévia (Inventario.PreencherDetalhe).</summary>
        public static bool SoNaPrevia(Catalogo.Item it)
        {
            string seg = PegadaNova(it);
            return seg != null && !PoseNovaPronta(seg);
        }

        const float ANDAR_ROLINHO_E = -0.0029f, ANDAR_ROLINHO_D = -0.0030f, MEIA_ROLINHO = 0.0463f;
        const float ANDAR_CARRETEL_E = 0.0321f, ANDAR_CARRETEL_D = 0.0362f, MEIA_CARRETEL = 0.0799f;
        /// <summary>Sem as medidas (peça de outro tamanho): face de dentro medida da mão na pose aprovada e folga de 3 mm.</summary>
        const float PLANO_MAO_D = 0.0459f, PLANO_MAO_E = 0.0500f, FOLGA_MAO = 0.003f;
        /// <summary>Rolinho 15 mm acima do eixo: o punho direito (puxador a 29,9 mm, nós até ~75 mm) cobre a ponta do tubo (raio 12,5 mm).</summary>
        const float ROLINHO_ACIMA = 0.015f;
        /// <summary>Limite do punho para a peça nova (graus; pose aprovada: punho −28,6°/lateral 16,6°; LEI ±80°/±30° ⇒ ≤ 12° a mais).</summary>
        const float GIRO_PUNHO_PECA = 12f;
        static Transform ultimaPecaEixo; static float ultimoAndarE, ultimoAndarD;
        Transform pecaEixo; float andarE, andarD;

        /// <summary>
        /// Rolinho do nível ("Linha nível N") ou carretel novo (carretilha, nível 4+) no lugar do carretel aprovado: a peça no eixo do
        /// tambor (filho "peca_eixo" do corpo, no referencial do carretel_manivela, escala de mundo 1 — medido em t5_referencial.cs), o
        /// corpo antigo some. Guarda quanto cada mão anda (m, unidades do eixo) para o <see cref="PegadaNaMao.Afastar"/>.
        /// </summary>
        // (26/11, reprovado pelo coordenador: não é mais chamado; fica só como registro da conta medida no Blender)
        static bool PecaNovaNaMao(Renderer corpo, Renderer linha, Catalogo.Item it)
        {
            ultimaPecaEixo = null;
            GameObject peca = null; float acima = 0f;
            if (Demo.RolinhosLinha.EhRolinho(it)) { peca = Demo.RolinhosLinha.Criar(it.nivel); acima = ROLINHO_ACIMA; }
            else if (it.eqTipo == "carretel" && Demo.CarreteisQuebrada.EhCarretilha(it.nivel)) peca = Demo.RolinhosLinha.CriarCarretelNovo(it.linhaNivel, it.linhaNivel > 0);
            if (peca == null) return false;
            var eixo = new GameObject("peca_eixo").transform;
            eixo.SetParent(corpo.transform, false);
            eixo.localRotation = new Quaternion(-0.5f, 0.5f, -0.5f, 0.5f);
            eixo.localPosition = new Vector3(0f, 0.049f, 0f);
            eixo.localScale = Vector3.one * (1f / 0.879f);
            peca.transform.SetParent(eixo, false);
            peca.transform.localPosition = new Vector3(0f, acima, 0f);
            // meia largura da peça ao longo do eixo (cantos das caixas das malhas, no referencial do eixo)
            float meia = 0f;
            foreach (var mf in peca.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, ((k >> 1) & 1) * 2 - 1, ((k >> 2) & 1) * 2 - 1));
                    meia = Mathf.Max(meia, Mathf.Abs(eixo.InverseTransformPoint(mf.transform.TransformPoint(c)).x));
                }
            }
            corpo.enabled = false;
            if (linha != null) linha.enabled = false;
            ultimaPecaEixo = eixo;
            bool rol = acima > 0f; float esperado = rol ? MEIA_ROLINHO : MEIA_CARRETEL;
            if (Mathf.Abs(meia - esperado) <= 0.002f) { ultimoAndarE = rol ? ANDAR_ROLINHO_E : ANDAR_CARRETEL_E; ultimoAndarD = rol ? ANDAR_ROLINHO_D : ANDAR_CARRETEL_D; }
            else
            {
                Debug.LogWarning($"[t06] {peca.name}: meia largura {meia * 1000f:0.0} mm (medida no Blender: {esperado * 1000f:0.0}); mãos pela face (aproximado)");
                ultimoAndarE = meia + FOLGA_MAO - PLANO_MAO_E;
                ultimoAndarD = meia + FOLGA_MAO - PLANO_MAO_D;
            }
            return true;
        }

        /// <summary>Materiais dos laços da rabiola na mão (um par por esquema de cor, feito uma vez: trocar de cartão não cria material novo).</summary>
        static readonly Dictionary<bool, Material[]> matsRabiola = new Dictionary<bool, Material[]>();

        static void RabiolaDoItem(GameObject g, Catalogo.Item it)
        {
            bool colorida = it.id == "rabiola_colorida" || it.nivel > 1;
            if (!matsRabiola.TryGetValue(colorida, out var mats) || mats[0] == null || mats[1] == null)
                matsRabiola[colorida] = mats = new[]
                {
                    Rabiola.MaterialLaco(colorida ? new Color(1f, 0.82f, 0.25f) : new Color(0.96f, 0.95f, 0.92f)),
                    Rabiola.MaterialLaco(colorida ? new Color(0.2f, 0.55f, 0.95f) : new Color(0.9f, 0.22f, 0.27f)),
                };
            var matA = mats[0]; var matB = mats[1];
            // cada laço é uma ilha da malha; ordem ao longo da linha = do mais alto, sempre o laço mais perto ainda não visitado
            var lacos = new List<(MeshFilter mf, List<int> tris, Vector3 centro)>();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.Contains("sacola") || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var m = mf.sharedMesh; var vs = m.vertices; var tr = m.triangles;
                var pai = new int[vs.Length]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
                int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
                for (int t = 0; t < tr.Length; t += 3) { int a = Raiz(tr[t]), b = Raiz(tr[t + 1]), c = Raiz(tr[t + 2]); pai[b] = a; pai[Raiz(c)] = a; }
                var ilhas = new Dictionary<int, List<int>>();
                for (int t = 0; t < tr.Length; t += 3) { int k = Raiz(tr[t]); if (!ilhas.TryGetValue(k, out var l)) ilhas[k] = l = new List<int>(); l.Add(tr[t]); l.Add(tr[t + 1]); l.Add(tr[t + 2]); }
                foreach (var l in ilhas.Values)
                {
                    var s = Vector3.zero; foreach (var i in l) s += vs[i];
                    lacos.Add((mf, l, mf.transform.TransformPoint(s / l.Count)));
                }
            }
            if (lacos.Count == 0) return;
            var cima = g.transform.up; var feito = new bool[lacos.Count]; var cor = new int[lacos.Count];
            int atual = 0; for (int i = 1; i < lacos.Count; i++) if (Vector3.Dot(lacos[i].centro, cima) > Vector3.Dot(lacos[atual].centro, cima)) atual = i;
            var ordem = new List<int>();   // 26/11 (T05): a ordem dos laços ao longo da linha (o caminho da rabiola de fitas)
            for (int k = 0; k < lacos.Count; k++)
            {
                feito[atual] = true; cor[atual] = k % 2; ordem.Add(atual);
                int prox = -1; float melhor = float.MaxValue;
                for (int i = 0; i < lacos.Count; i++) if (!feito[i]) { float d = (lacos[i].centro - lacos[atual].centro).sqrMagnitude; if (d < melhor) { melhor = d; prox = i; } }
                if (prox < 0) break; atual = prox;
            }
            // 26/11/2026 (T05, Eduardo: "nas lojas [...] o que vai variar nas rabiolas das lojas são as cores"): a rabiola na mão vira a
            // de FITAS no mesmo caminho da aprovada (pelos laços, na ordem da linha), nas duas cores do item; a linha e os laços saem
            var cA = colorida ? new Color(1f, 0.82f, 0.25f) : new Color(0.96f, 0.95f, 0.92f);
            var cB = colorida ? new Color(0.2f, 0.55f, 0.95f) : new Color(0.9f, 0.22f, 0.27f);
            if (ordem.Count >= 2)
            {
                var antiga = g.transform.Find("Cauda_RabiolaFitas");
                if (antiga != null) Apagar(antiga.gameObject);
                var caminho = new List<Vector3>();
                float comp = 0f;
                foreach (int i in ordem)
                {
                    var p = g.transform.InverseTransformPoint(lacos[i].centro);
                    if (caminho.Count > 0) comp += Vector3.Distance(g.transform.TransformPoint(caminho[caminho.Count - 1]), lacos[i].centro);
                    caminho.Add(p);
                }
                var rf = RabiolaFitas.Criar(g.transform, cA, comp + 0.5f);
                if (rf != null)
                {
                    rf.gameObject.name = "Cauda_RabiolaFitas";
                    foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                        if (mf.name.Contains("sacola") || mf.name.Contains("linha")) { var r = mf.GetComponent<Renderer>(); if (r != null) r.enabled = false; }
                    rf.gameObject.layer = g.layer;
                    rf.Cores(cA, cB);
                    rf.Fixar(caminho);
                    return;
                }
            }
            // uma malha por renderer com duas submalhas (cor A, cor B)
            var porMalha = new Dictionary<MeshFilter, (List<int> a, List<int> b)>();
            for (int i = 0; i < lacos.Count; i++)
            {
                if (!porMalha.TryGetValue(lacos[i].mf, out var ab)) porMalha[lacos[i].mf] = ab = (new List<int>(), new List<int>());
                (cor[i] == 0 ? ab.a : ab.b).AddRange(lacos[i].tris);
            }
            foreach (var kv in porMalha)
            {
                var m = Instantiate(kv.Key.sharedMesh); m.name = kv.Key.sharedMesh.name + "_cores";
                m.subMeshCount = 2; m.SetTriangles(kv.Value.a, 0); m.SetTriangles(kv.Value.b, 1);
                kv.Key.sharedMesh = m;
                var mr = kv.Key.GetComponent<MeshRenderer>(); if (mr != null) mr.sharedMaterials = new[] { matA, matB };
            }
        }

        bool PrepararSegurar(string seg, Catalogo.Item it = null)
        {
            if (PoseCalculadaGenies.Quadros("pose_segurar_" + seg) == 0) return false;
            if (!segurarCache.TryGetValue(seg, out var d))
            {
                var ta = Resources.Load<TextAsset>("segurar_" + seg + "_na_mao");
                d = ta != null ? JsonUtility.FromJson<DadosPipaNaMao>(ta.text) : null;
                segurarCache[seg] = d;
            }
            if (d == null || d.q == null || d.quadros <= 0) return false;
            GameObject g;
            if (seg == "rolinho" || seg == "carretel_novo")
            {
                // 26/11/2026 (t06): pose nova do Blender. O quadro gravado (segurar_<seg>_na_mao.json) é o da peça no referencial dela
                // (eixo do tubo/carretel = X, centro na origem, +Y cima), o mesmo de RolinhosLinha
                if (it == null) return false;
                var peca = seg == "rolinho" ? Demo.RolinhosLinha.Criar(it.nivel)
                                            : Demo.RolinhosLinha.NoEixoX(Demo.RolinhosLinha.CriarCarretelNovo(it.linhaNivel, it.linhaNivel > 0), false);
                if (peca == null) return false;
                if (seg == "carretel_novo" && !string.IsNullOrEmpty(it.corCarretel)) Demo.CoresCarretel.Pintar(peca, it.corCarretel);   // 29/11/2026 (item 13)
                g = new GameObject("segurar_" + seg);
                peca.transform.SetParent(g.transform, false);
                peca.transform.localPosition = Vector3.zero;
                g.transform.localScale = Vector3.one * d.escala;
                foreach (var tr in g.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Tri.CamadaJogador;
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                objetoNaMao = g; pipaNasMaos = false; pecaEixo = null;
                segurarAtual = seg; segurarDados = d;
                return true;
            }
            if (seg == "armacao")
            {
                // 21/10/2026 (T19): a pipa realista só com as varetas e a linha da armação, no acabamento do nível (igual ao cartão)
                if (it == null) return false;
                g = Pipa.ConstruirMalha(it.cor, baixo: it.cor, material: MaterialPipa.Papel, vitrine: true);
                VitrinePrevia.SoArmacao(g, it);
            }
            else
            {
                var p = Resources.Load<GameObject>(seg == "bau" ? "Lojas/Bau_Loja" : "Lojas/segurar_" + seg + "_na_mao");
                if (p == null) return false;
                // glb de um objeto só: o glTFast põe o transform do nó na raiz; um pai vazio guarda esse transform (é o referencial do Blender)
                if (seg == "bau") g = Instantiate(p);
                else { g = new GameObject("segurar_" + seg); Instantiate(p, g.transform, false); }
            }
            ultimaPecaEixo = null;
            ItemNaMao(g, seg, it);   // 21/10/2026 (T19): o carretel/rabiola escolhido, não o modelo fixo
            pecaEixo = ultimaPecaEixo; andarE = ultimoAndarE; andarD = ultimoAndarD;   // 26/11/2026 (t06)
            ultimaPecaEixo = null;
            g.transform.localScale = Vector3.one * d.escala;
            foreach (var tr in g.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Tri.CamadaJogador;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            objetoNaMao = g; pipaNasMaos = false;
            segurarAtual = seg; segurarDados = d;
            return true;
        }

        /// <summary>
        /// 03/11/2026: a <see cref="PegadaNaMao"/> do avatar Genies visível (criada na 1ª vez; null sem avatar humanoide pronto).
        /// </summary>
        PegadaNaMao PegadaDoAvatar()
        {
            if (avatarJogador == null || !avatarJogador.Pronto || avatarJogador.Raiz == null || avatarJogador.AnimatorVisivel == null
                || !avatarJogador.AnimatorVisivel.isHuman) return null;
            var g = avatarJogador.Raiz.gameObject;
            var pg = g.GetComponent<PegadaNaMao>();
            if (pg == null) pg = g.AddComponent<PegadaNaMao>();
            pg.Configurar(avatarJogador.AnimatorVisivel);
            return pg;
        }

        void GuardarObjetoNaMao()
        {
            segurarAtual = null; segurarDados = null;
            pecaEixo = null;   // 26/11/2026 (t06)
            if (objetoNaMao != null)
                foreach (var mf in objetoNaMao.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && (mf.sharedMesh.name.EndsWith("_cores") || mf.sharedMesh.name.EndsWith("_armacao"))) Destroy(mf.sharedMesh);   // malhas criadas pelo T19 (rabiola recolorida, armação)
            if (objetoNaMao != null) Destroy(objetoNaMao);
            objetoNaMao = null;
            objetoNaMaoId = null;
        }

        /// <summary>
        /// Mão que segura a pipa no corpo que aparece (avatar Genies ou modelo do jogador): a
        /// esquerda, que é a que sobe dobrada à frente do peito na pose "segurar_alto".
        /// </summary>
        Transform MaoQueSegura()
        {
            if (avatarJogador != null && avatarJogador.Pronto && avatarJogador.AnimatorVisivel != null && avatarJogador.AnimatorVisivel.isHuman)
            {
                var h = avatarJogador.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftHand);
                if (h != null) return h;
            }
            return Tri.Achar(jogador.transform, "LeftHand");
        }

        // ------------------------------------------------------------ câmera
        /// <summary>
        /// Enquadra o jogador de frente, um pouco de lado, na metade esquerda da tela
        /// (o painel ocupa a direita). Roda depois da câmera normal e a substitui.
        /// </summary>
        void CameraCena(float dt)
        {
            if (CameraNaFoto()) return;   // Prólogo: segurando a foto, a câmera fica nos olhos (16/10/2026)
            if (cenaLoja == null || cenaPonto == null) return;
            var cam = rig.camera;
            var f = cenaPonto.forward;
            float dist, altAlvo, altCam, giro;
            switch (cenaLoja)
            {
                case "barbearia": dist = 2.1f; altAlvo = 0.95f; altCam = 1.25f; giro = 28f; break;
                case "roupas": dist = 3.6f; altAlvo = 1.0f; altCam = 1.4f; giro = 12f; break;
                default: dist = 3.1f; altAlvo = 1.05f; altCam = 1.4f; giro = -22f; break;
            }
            cam.fieldOfView = 50f;
            var alvo = cenaPonto.position + Vector3.up * altAlvo;
            var dir = Quaternion.Euler(0f, giro, 0f) * f;
            var pos = cenaPonto.position + dir * dist + Vector3.up * altCam;
            // loja pequena no mapa: a câmera para antes da parede/vidro (nunca atrás deles)
            if (Physics.Linecast(alvo, pos, out var bate, ~0, QueryTriggerInteraction.Ignore))
                pos = bate.point + (alvo - pos).normalized * 0.2f;
            // o jogador fica a ~27% da largura da tela: a câmera mira à direita dele
            float meiaLarg = dist * Mathf.Tan(Camera.VerticalToHorizontalFieldOfView(cam.fieldOfView, cam.aspect) * 0.5f * Mathf.Deg2Rad);
            var frenteCam = (alvo - pos).normalized;
            var direitaCam = Vector3.Cross(Vector3.up, frenteCam).normalized;
            var mira = alvo + direitaCam * meiaLarg * 0.46f;
            var rot = Quaternion.LookRotation(mira - pos);
            if (!camCenaPronta) { camCenaPos = pos; camCenaRot = rot; camCenaPronta = true; }
            float k = 1f - Mathf.Exp(-dt * 5f);
            camCenaPos = Vector3.Lerp(camCenaPos, pos, k);
            camCenaRot = Quaternion.Slerp(camCenaRot, rot, k);
            cam.transform.SetPositionAndRotation(camCenaPos, camCenaRot);
        }
    }
}
