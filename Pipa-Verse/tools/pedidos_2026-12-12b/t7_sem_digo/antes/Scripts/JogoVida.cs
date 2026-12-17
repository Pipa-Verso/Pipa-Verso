using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.GTA4;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Vida do jogador (16/10/2026, regra do Eduardo — no modo história há lutas; a não violência da Bíblia fica de fora):
    /// barra de vida no HUD (em cima do minimapa) que cai quando o jogador apanha, cai da bike/skate ou é atropelado.
    /// Vida zerada: escurece e o jogador volta ao início da última missão, com a vida cheia.
    /// Depois de um tempo sem se machucar a vida volta devagar.
    /// </summary>
    public partial class Jogo
    {
        public const float VIDA_MAX = 100f;
        /// <summary>Dano por golpe recebido (12 golpes derrubam de vez).</summary>
        public const float DANO_GOLPE = 8f;
        /// <summary>Queda da bike/skate: base + por m/s que vinha (5 m/s → 20; 10 m/s → 33).</summary>
        public const float DANO_QUEDA_BASE = 8f, DANO_QUEDA_POR_MS = 2.5f;
        /// <summary>Atropelamento: base + por m/s do carro (10 m/s ≈ 36 km/h → 55).</summary>
        public const float DANO_ATROPELO_BASE = 25f, DANO_ATROPELO_POR_MS = 3f;
        /// <summary>Queda do alto (16/10/2026, Eduardo: "tira vida"): 10 por metro acima de 4 m (laje de 3 m não machuca; 14 m apaga).</summary>
        public const float QUEDA_ALTURA_MIN = 4f, DANO_QUEDA_ALTURA_POR_M = 10f;
        /// <summary>Recupera depois de tantos segundos sem se machucar, tantos pontos por segundo.</summary>
        public const float VIDA_ESPERA_RECUPERA = 20f, VIDA_RECUPERA_POR_S = 1f;

        float vida = VIDA_MAX, ultimoDanoVida = -99f, ultimoGolpeVida = -99f;
        bool morrendo;
        bool vidaPronta;
        CorpoAtivo corpoVida;
        VidaLuta vidaLutaJogador;
        float vPico, tVel;

        public float Vida => vida;
        public bool Morrendo => morrendo;

        void ConfigurarVida()
        {
            vidaPronta = true;
            hud.Vida(1f);
        }

        /// <summary>Tira vida (golpe, queda, atropelamento). Zerou: volta ao início da última missão.</summary>
        public void Machucar(float dano, string motivo)
        {
            if (morrendo || dano <= 0f || tela != TelaDemo.Jogo) return;
            vida = Mathf.Max(0f, vida - dano);
            ultimoDanoVida = Time.time;
            Debug.Log($"[Vida] -{dano:0} ({motivo}) → {vida:0}");
            if (vida <= 0f) StartCoroutine(Apagar(motivo));
        }

        /// <summary>Morador acertou o jogador (Golpes.Apanhar ou a luta GTA): um golpe só conta uma vez.</summary>
        public void LevouGolpe()
        {
            if (Time.time - ultimoGolpeVida < 0.3f) return;
            ultimoGolpeVida = Time.time;
            Machucar(DANO_GOLPE, "golpe");
        }

        void AtualizarVida()
        {
            if (!vidaPronta) return;
            if (historia != null && historia.yawJogador == null)
            {
                historia.yawJogador = () => jogador.facing;
                historia.AoReiniciarMissao += LimparInterativosCap;   // o que os eventos do capítulo deixaram no mundo
            }
            // liga nas quedas do corpo físico (bike, skate, atropelamento) e na vida da luta GTA, quando existirem
            if (corpoVida == null && jogador != null)
            {
                corpoVida = CorpoAtivo.De(jogador.gameObject, false);
                if (corpoVida != null) corpoVida.AoCair += AoCairVida;
            }
            if (vidaLutaJogador == null && jogador != null)
            {
                vidaLutaJogador = jogador.GetComponent<VidaLuta>();
                if (vidaLutaJogador != null) vidaLutaJogador.AoLevarDano += (d, quem) => LevouGolpe();
            }
            // maior velocidade do último meio segundo (a queda da bike é detectada quando ela já parou na batida)
            if (jogador != null && Time.deltaTime > 0f)
            {
                var p = jogador.transform.position; var vel = (p - posAnt) / Time.deltaTime; posAnt = p; vel.y = 0f;
                float v = vel.magnitude;
                if (v < 25f && (v >= vPico || Time.time - tVel > 0.5f)) { vPico = v; tVel = Time.time; }   // > 25 m/s = teleporte
            }

            AtualizarQuedaAlta();
            AtualizarGuardaQueda();   // 01/12/2026 (bug 8): caiu pelo chão (furo no colisor) → volta ao último chão firme
            if (!morrendo && vida < VIDA_MAX && Time.time - ultimoDanoVida > VIDA_ESPERA_RECUPERA)
                vida = Mathf.Min(VIDA_MAX, vida + VIDA_RECUPERA_POR_S * Time.deltaTime);
            hud.Vida(vida / VIDA_MAX);
            AtualizarRetrato();
        }

        // ------------------------------------------------------------ retrato do avatar (foto do rosto e ombros)
        Camera camRetrato;
        Light luzRetrato;
        RenderTexture rtRetrato;
        float proximaFoto;
        string assinaturaFoto; int fotosPendentes;
        readonly List<SkinnedMeshRenderer> malhasFoto = new List<SkinnedMeshRenderer>();

        /// <summary>
        /// Foto do avatar para o retrato do HUD: câmera própria, desligada, que só desenha a camada do jogador (fundo de céu).
        /// 04/11/2026 (Eduardo: "a foto do avatar não pode ser o jogo carregado dentro do jogo, e sim imagem"): antes renderizava a
        /// cada 2 s o tempo todo. Agora o HUD mostra uma IMAGEM parada; a foto só é tirada de novo quando o visual muda (ficha do
        /// avatar + malhas visíveis do corpo: roupa, cabelo, barbearia, mochila) — duas vezes, na hora e 1,5 s depois (texturas
        /// recém-carregadas). Conferir a assinatura a cada 2 s não desenha nada.
        /// </summary>
        void AtualizarRetrato()
        {
            if (hud.retrato == null || jogador == null || Time.time < proximaFoto) return;
            // 05/11/2026 (agente FF, ativação travada): a 1ª foto saía no quadro da ativação da cidade (252 ms no editor); espera a
            // FilaCarga da tela de carregamento terminar (a foto sai antes do controle, ainda por baixo da barra)
            if (!FilaCarga.Vazia) return;
            proximaFoto = Time.time + (fotosPendentes > 0 ? 1.5f : 2f);
            jogador.GetComponentsInChildren(false, malhasFoto);
            int visiveis = 0; foreach (var m in malhasFoto) if (m.enabled && m.sharedMesh != null) visiveis++;
            string assinatura = (avatarJogador != null && avatarJogador.Pronto ? avatarJogador.Definicao() : "") + "|" + visiveis;
            if (assinatura != assinaturaFoto) { assinaturaFoto = assinatura; fotosPendentes = 2; }
            if (fotosPendentes <= 0) return;
            Transform cabeca = null;
            foreach (var a in jogador.GetComponentsInChildren<Animator>())
                if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.Head) is Transform h && h.GetComponentInParent<Animator>() == a) { cabeca = h; break; }
            if (cabeca == null) return;
            if (camRetrato == null)
            {
                rtRetrato = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "retrato_jogador" };
                var go = new GameObject("CameraRetrato");
                go.transform.SetParent(transform, false);
                camRetrato = go.AddComponent<Camera>();
                camRetrato.enabled = false;
                camRetrato.clearFlags = CameraClearFlags.SolidColor;
                camRetrato.backgroundColor = new Color(0.56f, 0.76f, 0.94f, 1f);
                camRetrato.cullingMask = 1 << Tri.CamadaJogador;
                camRetrato.fieldOfView = 26f; camRetrato.nearClipPlane = 0.05f; camRetrato.farClipPlane = 5f;
                camRetrato.targetTexture = rtRetrato;
                hud.retrato.texture = rtRetrato;
                // luz de estúdio só para a foto (acende, fotografa, apaga): o rosto não fica na sombra do sol
                var lg = new GameObject("LuzRetrato");
                lg.transform.SetParent(go.transform, false);
                lg.transform.localRotation = Quaternion.Euler(18f, -20f, 0f);
                luzRetrato = lg.AddComponent<Light>();
                luzRetrato.type = LightType.Directional; luzRetrato.intensity = 1.1f; luzRetrato.color = new Color(1f, 0.97f, 0.92f);
                luzRetrato.cullingMask = 1 << Tri.CamadaJogador; luzRetrato.shadows = LightShadows.None; luzRetrato.enabled = false;
            }
            // de frente para o rosto, enquadrando a cabeça INTEIRA (com o cabelo) e os ombros, como na imagem (16/10/2026:
            // mirando abaixo do osso da cabeça, que fica na base do crânio, metade da cabeça saía cortada)
            float esc = Mathf.Max(0.5f, cabeca.lossyScale.y > 0.001f ? jogador.transform.lossyScale.y : 1f);
            var frente = Tri.Frente(jogador.facing);
            var alvo = cabeca.position + Vector3.up * 0.07f * esc;     // meio entre os ombros e o alto do cabelo
            camRetrato.transform.position = alvo + frente * 1.3f * esc + Vector3.up * 0.04f * esc;
            camRetrato.transform.rotation = Quaternion.LookRotation(alvo - camRetrato.transform.position, Vector3.up);
            // 20/10/2026 (T16, retrato vazio = quadrado azul): em primeira pessoa o corpo do jogador fica com os renderers
            // desligados (Jogo.Update → avatarJogador.Visivel(false)) e a foto saía só com o fundo. O corpo é mostrado SÓ durante
            // a foto (Render síncrono, a câmera do jogo não desenha no meio) e volta a ficar escondido logo depois.
            // Segurando a foto do Prólogo a cabeça está escondida (forceRenderingOff): mantém a última foto boa.
            if (CorpoNaFoto) return;
            bool genies = avatarJogador != null && avatarJogador.Pronto;
            // 03/11/2026: o avatar Genies fica visível em primeira pessoa (só a cabeça escondida): a foto mostra a cabeça de volta
            bool escondido = !genies && !(cenaLoja != null || !rig.primeiraPessoa || tela == TelaDemo.Criacao);
            bool semCabeca = genies && avatarJogador.CabecaEscondida;
            if (semCabeca) avatarJogador.EsconderCabeca(false);
            if (escondido) jogador.Visivel(true);
            luzRetrato.enabled = true;
            camRetrato.Render();
            luzRetrato.enabled = false;
            fotosPendentes--;
            if (escondido) jogador.Visivel(false);
            if (semCabeca) avatarJogador.EsconderCabeca(true);
            hud.retrato.color = Color.white;
        }

        Vector3 posAnt;

        // ------------------------------------------------------------ queda do alto (medida pelo ponto mais alto do voo)
        bool noAr; float yMaisAlto, yAnterior;

        void AtualizarQuedaAlta()
        {
            if (jogador == null) return;
            float y = jogador.transform.position.y;
            // fora da conta: bike/skate (têm a queda própria), planando com a pipa, nadando, escalando e teleporte (missão, casa)
            bool ignora = (pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo) || (planador != null && planador.Ativo)
                          || jogador.Nadando || jogador.Escalando || Mathf.Abs(y - yAnterior) > 6f || morrendo;
            yAnterior = y;
            if (ignora) { noAr = false; return; }
            if (!jogador.grounded)
            {
                if (!noAr) { noAr = true; yMaisAlto = y; }
                yMaisAlto = Mathf.Max(yMaisAlto, y);
                return;
            }
            if (!noAr) return;
            noAr = false;
            float h = yMaisAlto - y;
            if (h > QUEDA_ALTURA_MIN) Machucar(DANO_QUEDA_ALTURA_POR_M * (h - QUEDA_ALTURA_MIN), $"queda de {h:0.0} m");
        }

        // ------------------------------------------------------------ guarda de queda (01/12/2026, bug 8: caiu pelo mapa na Pracinha da Vila)
        // Não havia nada abaixo do mundo: quem atravessava um furo do colisor (triângulo de costas, malha decimada pela Web) caía para
        // sempre. Agora o jogo guarda o último CHÃO FIRME (em pé há 0,3 s, raio para baixo acha superfície virada para cima a ≤ 1,2 m,
        // sem corpo rígido embaixo) e, no ar, se o jogador desce mais de GUARDA_DESCIDA abaixo dele SEM chão nenhum embaixo (raio de
        // 200 m), ou cai livre por mais de GUARDA_QUEDA_LIVRE_S abaixo dele, ou passa de GUARDA_Y_MINIMO, volta para lá (Teleportar).
        // Queda de verdade não dispara: pular do telhado tem chão embaixo; na água vira nado; bike, skate, planador, escalada,
        // mergulho, corpo caído (cápsula desligada), cena de loja (congelado), morte e telas fora do jogo ficam de fora.
        /// <summary>m abaixo do último chão firme a partir dos quais a falta de chão embaixo conta como "caiu do mapa".</summary>
        public const float GUARDA_DESCIDA = 3f;
        /// <summary>s de queda livre (descendo a mais de 1 m/s) abaixo do último chão firme: nada na cidade é tão alto.</summary>
        public const float GUARDA_QUEDA_LIVRE_S = 4f;
        /// <summary>Altura (m) abaixo da qual não existe chão nenhum na cidade.</summary>
        public const float GUARDA_Y_MINIMO = -60f;
        Vector3 chaoFirme, pGuarda; bool temChaoFirme; float tEmPe, tCaindo;
        Mergulho mergulhoGuarda; Afundar afundarGuarda;
        /// <summary>Quantas vezes a guarda devolveu o jogador ao chão nesta sessão (log/teste).</summary>
        public int Resgates { get; private set; }

        void AtualizarGuardaQueda()
        {
            if (jogador == null || jogador.cc == null) return;
            var p = jogador.transform.position;
            float dt = Time.deltaTime;
            var d = p - pGuarda;
            float vy = dt > 0f ? d.y / dt : 0f;
            pGuarda = p;
            // teleporte (missão, casa, renascer, troca de cena): o chão guardado não vale mais — o destino passa a ser o ponto de volta
            // (queda rápida para baixo NÃO conta como teleporte: num quadro lento a queda passa de 6 m)
            if (new Vector2(d.x, d.z).sqrMagnitude > 20f * 20f || d.y > 6f) { chaoFirme = p; temChaoFirme = true; tEmPe = 0f; tCaindo = 0f; return; }
            if (mergulhoGuarda == null) mergulhoGuarda = jogador.GetComponent<Mergulho>();
            if (afundarGuarda == null) afundarGuarda = jogador.GetComponent<Afundar>();
            bool fora = morrendo || tela != TelaDemo.Jogo || !jogador.cc.enabled || jogador.congelado || jogador.Nadando || jogador.Escalando
                        || (pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo) || (planador != null && planador.Ativo)
                        || (mergulhoGuarda != null && mergulhoGuarda.Ativo) || (afundarGuarda != null && afundarGuarda.Ativo);
            if (fora) { tEmPe = 0f; tCaindo = 0f; return; }
            if (jogador.grounded)
            {
                tCaindo = 0f; tEmPe += dt;
                if (tEmPe > 0.3f && (!temChaoFirme || (p - chaoFirme).sqrMagnitude > 0.25f)
                    && Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 1.7f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    && h.normal.y > 0.6f && h.collider.attachedRigidbody == null)
                { chaoFirme = new Vector3(p.x, Mathf.Max(p.y, h.point.y) + 0.05f, p.z); temChaoFirme = true; }
                return;
            }
            tEmPe = 0f;
            tCaindo = vy < -1f ? tCaindo + dt : 0f;
            bool abaixo = p.y < GUARDA_Y_MINIMO || (temChaoFirme && p.y < chaoFirme.y - GUARDA_DESCIDA);
            if (!abaixo) return;
            bool semChao = !Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 200f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            if (!(semChao || tCaindo > GUARDA_QUEDA_LIVRE_S || p.y < GUARDA_Y_MINIMO)) return;
            // sem chão guardado (caiu antes de pisar firme): na frente de casa, como no renascer sem missão
            var volta = temChaoFirme ? chaoFirme : new Vector3(PORTAO_CASA_FORA.x, 0.16f, 57.0f);
            Debug.LogWarning($"[Vida] caiu pelo chão em {p} ({(semChao ? "sem chão embaixo" : $"{tCaindo:0.0} s caindo")}) → volta ao último chão firme {volta}");
            jogador.Teleportar(volta);
            pGuarda = volta; yAnterior = volta.y; noAr = false; tCaindo = 0f; Resgates++;
        }

        void AoCairVida(CorpoAtivo c)
        {
            switch (c.TipoQuedaAtual)
            {
                case TipoQueda.Bicicleta:
                {
                    Machucar(DANO_QUEDA_BASE + DANO_QUEDA_POR_MS * Mathf.Min(vPico, 15f), "queda da bike/skate");
                    break;
                }
                case TipoQueda.Atropelamento:
                    Machucar(DANO_ATROPELO_BASE + DANO_ATROPELO_POR_MS * Mathf.Min(VelocidadeCarroPerto(), 25f), "atropelado");
                    break;
                // golpe, nocaute e empurrão já contaram pelo golpe; a queda do alto conta pela altura (AtualizarQuedaAlta)
            }
        }

        /// <summary>Velocidade (m/s) do veículo mais perto do jogador no momento do atropelamento.</summary>
        float VelocidadeCarroPerto()
        {
            float melhor = 0f, md = 8f;
            foreach (var col in Physics.OverlapSphere(jogador.transform.position, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                var rb = col.attachedRigidbody;
                if (rb == null || rb.transform.root == jogador.transform.root) continue;
                if (rb.GetComponentInParent<CorpoAtivo>() != null) continue;
                float d = Vector3.Distance(rb.position, jogador.transform.position);
                var v = rb.isKinematic ? Vector3.zero : rb.linearVelocity;
                if (d < md) { md = d; melhor = v.magnitude; }
            }
            return melhor > 0.5f ? melhor : 10f;   // trânsito cinemático (sem velocidade no corpo rígido): conta como 36 km/h
        }

        /// <summary>Vida zerada: o jogador apaga, a tela escurece e ele volta ao início da última missão.</summary>
        IEnumerator Apagar(string motivo)
        {
            morrendo = true;
            // 03/11/2026: cartão "SE DEU MAL" na letra do título Pipa Verso (UI/CartaoSeDeuMal), por cima do escurecer;
            // trava total (queda + escurecer) limitada em CartaoSeDeuMal.travaMaxima (2,5 s)
            if (cartaoMorte == null) cartaoMorte = gameObject.AddComponent<CartaoSeDeuMal>();
            bool vaiPraCasa = !(historia != null && historia.TemMissao);
            cartaoMorte.Mostrar(vaiPraCasa);
            yield return new WaitForSeconds(cartaoMorte.EsperaQuedaLimitada);   // o corpo termina de cair
            yield return Transicao(() =>
            {
                if (corpoVida != null && corpoVida.NoChao) corpoVida.LevantarImediato();
                if (inventario.Aberto) inventario.Fechar();
                vida = VIDA_MAX;
                Vector3 volta = Vector3.zero; float yaw = 0f;
                bool temMissao = historia != null && historia.PontoDeReinicio(out volta, out yaw);
                if (temMissao) { }
                else if (emPrologo) { volta = P("porta_jogador"); yaw = Tri.YawDe(Vector3.forward); }
                else { volta = new Vector3(PORTAO_CASA_FORA.x, 0.16f, 57.0f); yaw = Tri.YawDe(Vector3.forward); }   // sem missão: na frente de casa
                jogador.Teleportar(volta);
                jogador.Virar(yaw);
                rig.yaw = yaw + Mathf.PI;   // câmera atrás do jogador (convenção do rig: atan2(x, −z) da direção olhada)
                if (temMissao) historia.ReiniciarMissao();   // depois de pôr o jogador no lugar (um passo "ir" perto não conclui sozinho)
                Debug.Log($"[Vida] apagou ({motivo}) → volta em {volta}");
            });
            morrendo = false;
            cartaoMorte.Esconder();   // a tela já clareou: o cartão sai sozinho (sem travar o jogador)
        }

        CartaoSeDeuMal cartaoMorte;

        /// <summary>Teste de Play: zera a vida e roda o fluxo inteiro da morte (cartão "SE DEU MAL" + renascimento).</summary>
        [ContextMenu("Testar: Se deu mal")]
        public void TestarSeDeuMal() => Machucar(VIDA_MAX * 2f, "teste");
    }
}
