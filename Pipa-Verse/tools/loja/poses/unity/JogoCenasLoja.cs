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
            jogador.Teleportar(ponto.position);
            jogador.facing = Tri.YawDe(ponto.forward);
            jogador.transform.rotation = Tri.Rot(jogador.facing);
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
                rotinaCena = StartCoroutine(jogador.PoseCenaAtiva ? LevantarCalculado() : Levantar(cenaPonto.position + cenaPonto.forward * 0.7f));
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
        bool GeniesComPose => avatarJogador != null && avatarJogador.Pronto && avatarJogador.Raiz != null
                              && avatarJogador.Raiz.GetComponent<PoseCalculadaGenies>() != null;

        IEnumerator SentarCalculado()
        {
            var f = cenaPonto.forward; f.y = 0f; f.Normalize();
            var o = cenaPonto.position; var rot = Quaternion.LookRotation(f, Vector3.up);
            jogador.Teleportar(o + f * FRENTE_CADEIRA);
            jogador.facing = Tri.YawDe(f); jogador.transform.rotation = Tri.Rot(jogador.facing);
            jogador.poseFixa = "idle";
            if (bagObj != null) bagObj.SetActive(false);
            for (float t = 0f; t * 30f < QUADROS_SENTAR; t += Time.deltaTime)
            {
                jogador.PoseCena("pose_cadeira_sentar", Mathf.Min(QUADROS_SENTAR, t * 30f), o, rot);
                yield return null;
            }
            MedirBordaDaCadeira(f);
            // 06/10/2026 — sentado APROVADO no Blender (barbearia_sentado_APROVADA: mãos nas coxas, pés balançando) com a
            // capa gravada do Blender tocando junto. As pernas vêm só da animação (o pêndulo PernasSentadas não é ligado:
            // ele mexeria as pernas fora de sincronia com o pano). Entra a partir do fim do sentar em 0,4 s.
            const float TRANSICAO = 0.4f;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                quadroSentado = (t * 30f) % QUADROS_SENTADO;
                float pesoAnterior = 1f - Mathf.SmoothStep(0f, 1f, t / TRANSICAO);
                jogador.PoseCenaTransicao("pose_cadeira_sentado", quadroSentado, o, rot, "pose_cadeira_sentar", QUADROS_SENTAR, pesoAnterior);
                if (capaBarbeiro == null && t >= TRANSICAO) CriarCapaBarbeiro(o, rot);
                if (capaGravada != null) capaGravada.Quadro = quadroSentado;
                yield return null;
            }
        }

        IEnumerator LevantarCalculado()
        {
            PernasNaCadeira(false);
            // o barbeiro tira a capa antes de a criança levantar (a capa gravada só existe sentada)
            RemoverCapaBarbeiro();
            var f = cenaPonto.forward; f.y = 0f; f.Normalize();
            var o = cenaPonto.position; var rot = Quaternion.LookRotation(f, Vector3.up);
            float deSentado = quadroSentado;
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
            if (it == null || (it.tipo != "roupa" && it.tipo != "bone" && it.tipo != "bag")) return;
            if (it.id == previaItemId) return;                  // o mesmo item (painel redesenhado depois de comprar): não refaz
            previaItemId = it.id;
            previaCima = previaBaixo = previaBone = previaBag = null;
            switch (it.tipo)
            {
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
            AoMudarEquipamentoNaLoja();
        }

        void LimparPrevia()
        {
            bool tinha = previaCima != null || previaBaixo != null || previaBone != null || previaBag != null;
            previaCima = previaBaixo = previaBone = previaBag = previaItemId = null;
            if (tinha) AplicarEquipamento();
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
            if (it == null) return;
            // 20/10/2026: cada item com a sua pose aprovada no Blender (tools/loja/poses): baú, carretel, amarração (cabresto), rabiola;
            // pipa e as outras peças continuam com segurar_pipa
            string seg = SegurarDe(it);
            if (seg != null && PrepararSegurar(seg)) return;
            GameObject g;
            float altura = 0.34f;
            bool carretel = it.tipo == "linha" && prefabCarretel != null;
            if (carretel) { g = Instantiate(prefabCarretel); altura = 0.2f; }
            else
            {
                // rabiola: mostra a pipa equipada (a rabiola vai presa nela)
                var cor = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" ? it.cor : CorPipaEquipada();
                bool daSkin = it.tipo == "pipa" || it.tipo == "skin";   // 18/10: pipa de plástico/tecido na mão com o material dela
                g = Pipa.ConstruirMalha(cor, baixo: daSkin ? it.CorBaixo : cor, material: daSkin ? it.material : MaterialPipa.Papel, vitrine: true);
            }
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaJogador;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (carretel) g.AddComponent<SeguirMao>().Configurar(MaoQueSegura, () => jogador.transform.forward, altura, carretel);
            else g.transform.localScale = Vector3.one * PIPA_NA_MAO_ESCALA;   // pipa de 60 cm; posição vem de SegurarPipa (nas mãos)
            objetoNaMao = g;
            pipaNasMaos = !carretel;
        }

        // ------------------------------------------------------------ pipa nas mãos (pose calculada no Blender)
        const string CLIPE_SEGURAR = "pose_segurar_pipa";
        const float PIPA_NA_MAO_ESCALA = 0.6f;
        bool pipaNasMaos;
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
            if (it.tipo == "linha") return "carretel";
            if (it.tipo == "componente" && it.eqTipo == "cabresto") return "amarracao";
            return null;
        }

        bool PrepararSegurar(string seg)
        {
            if (PoseCalculadaGenies.Quadros("pose_segurar_" + seg) == 0) return false;
            if (!segurarCache.TryGetValue(seg, out var d))
            {
                var ta = Resources.Load<TextAsset>("segurar_" + seg + "_na_mao");
                d = ta != null ? JsonUtility.FromJson<DadosPipaNaMao>(ta.text) : null;
                segurarCache[seg] = d;
            }
            if (d == null || d.q == null || d.quadros <= 0) return false;
            var p = Resources.Load<GameObject>(seg == "bau" ? "Lojas/Bau_Loja" : "Lojas/segurar_" + seg + "_na_mao");
            if (p == null) return false;
            // glb de um objeto só: o glTFast põe o transform do nó na raiz; um pai vazio guarda esse transform (é o referencial do Blender)
            GameObject g;
            if (seg == "bau") g = Instantiate(p);
            else { g = new GameObject("segurar_" + seg); Instantiate(p, g.transform, false); }
            g.transform.localScale = Vector3.one * d.escala;
            foreach (var tr in g.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Tri.CamadaJogador;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            objetoNaMao = g; pipaNasMaos = false;
            segurarAtual = seg; segurarDados = d;
            return true;
        }

        void GuardarObjetoNaMao()
        {
            segurarAtual = null; segurarDados = null;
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
