using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PipaVerse.AvatarProprio;
using PipaVerse.Demo;
using PipaVerse.Online;
using UnityEngine;
using UnityEngine.UI;
using static PipaVerse.Lobby.EstiloLobby;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// Lobby acessado pelo botão Modo Online. Canvas 1672 × 941 ("Scale With Screen Size" + "Expand"),
    /// posições do mapa do guia; o avatar da conta no centro (<see cref="LobbyPalco"/>), perfil só com retrato + apelido + Online (sem
    /// nível/XP em lugar nenhum), carteira com o saldo REAL da conta (os 250/380 do protótipo não existem aqui; o lobby nunca muda
    /// saldo), amigos online com "+", grupo até 4 (convite vence em 60 s, servidor lobby.ts), cartões Casual / Sala privada / Treino
    /// solo, O espelho (o editor do jogo) com as regras de posse, Família reservada, placar "Em breve", missões da vila liberadas,
    /// evento de exemplo, atalhos F/R/Esc. Ver os amigos dentro da mesma instância da cidade depende do servidor da cidade (FishNet),
    /// que ainda não existe — o lobby garante o MESMO id de sala para o grupo no servidor.
    /// </summary>
    public class LobbyOnline : MonoBehaviour
    {
        public const float QW = 1672f, QH = 941f;

        /// <summary>Entrar no mundo depois da sala reservada (TelaAbertura: o mesmo caminho do online de hoje → Quarto → porta → cidade).</summary>
        public Action aoEntrarNoMundo;
        /// <summary>Configurações do jogo (o cartão do menu de hoje: sensibilidade, qualidade, dia e noite, tela cheia).</summary>
        public Action aoMaisOpcoes, aoMenuInicial;

        static LobbyOnline atual;
        /// <summary>O lobby está na tela esperando o jogador (percurso de teste).</summary>
        public static bool Aberto => atual != null && atual.isActiveAndEnabled && !atual.saindo;
        public static LobbyOnline Atual => atual;

        Canvas canvas, canvasFundo;
        RectTransform quadro, quadroFundo, camadaJanela, camadaToast;
        LobbyPalco palco;
        RetratoLobby retratos;
        EspelhoLobby espelho;

        // ---- estado da conta (servidor)
        JToken conta;
        string meuId = "", meuApelido = "", minhaFicha = "";
        readonly HashSet<string> minhaBag = new HashSet<string>();
        JObject grupo;
        JArray amigos = new JArray(), pedidosRecebidos = new JArray();
        bool conectado, carregandoAvatar, saindo, entrando;
        int modo;   // 0 Casual, 1 Sala privada, 2 Treino solo
        readonly HashSet<string> silenciados = new HashSet<string>();
        readonly Dictionary<string, long> venceConvite = new Dictionary<string, long>();
        readonly HashSet<string> convitesVistos = new HashSet<string>();
        readonly HashSet<string> notificacoesLidas = new HashSet<string>();
        HashSet<string> membrosAntes = new HashSet<string>();
        HashSet<string> pendentesAntes = new HashSet<string>();
        /// <summary>13/12/2026 (CQ T3): convite mostrado na janela "Convite enviado" (null = janela fechada ou trocada).</summary>
        string conviteNaJanela, apelidoNaJanela;
        RectTransform janelaDoConvite;
        float proximaConsulta, proximaPresenca, proximosAmigos;
        bool consultando;

        // ---- peças que mudam
        Text txtApelidoPerfil, txtIdent, txtCoin, txtRubi, txtSino, txtCta, txtSocialTitulo, txtMeuPersonagem;
        RawImage retratoPerfil;
        GameObject sinoBolinha, vaga, silhueta, statusCartao, identificacao;
        Text txtVaga; Image icVaga;
        Text txtStatus; Button btStatus;
        RectTransform socialLista, missoesLista, placas;
        Button btSocialRodape; Text txtSocialRodape;
        readonly Button[] cartoes = new Button[3];
        readonly List<(RawImage img, Rect r)> desfoques = new List<(RawImage, Rect)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { atual = null; }

        // ================================================================== montagem

        /// <summary>Monta o lobby na cena atual (Abertura) e começa a conectar a conta.</summary>
        public static LobbyOnline Criar()
        {
            var go = new GameObject("LobbyOnline");
            var l = go.AddComponent<LobbyOnline>();
            l.Montar();
            return l;
        }

        void Montar()
        {
            atual = this;
            palco = gameObject.AddComponent<LobbyPalco>();
            palco.Configurar();
            retratos = gameObject.AddComponent<RetratoLobby>();

            // fundo (rua e céu, sombra de contato, silhueta): canvas na câmera do palco, ATRÁS dos avatares
            canvasFundo = NovoCanvas("LobbyFundo", 0);
            canvasFundo.renderMode = RenderMode.ScreenSpaceCamera;
            canvasFundo.worldCamera = palco.Camera;
            canvasFundo.planeDistance = 40f;
            canvasFundo.GetComponent<GraphicRaycaster>().enabled = false;
            var raizF = (RectTransform)canvasFundo.transform;
            var tex = Resources.Load<Texture2D>("Lobby/fundo");
            var fundo = Vazio(raizF, "fundo").gameObject.AddComponent<RawImage>();
            fundo.texture = tex; fundo.raycastTarget = false;
            fundo.rectTransform.anchorMin = fundo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var fit = fundo.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = QW / QH;
            // os dois véus do protótipo: lados mais escuros e a base escurecida
            var veuLados = Forma(raizF, "veu_lados", Color.white, 0f, 0f); veuLados.horizontal = true; Esticar(veuLados.rectTransform);
            veuLados.Degrade(new FormaLobby.Parada(0f, H("#0A1536", 0.447f)), new FormaLobby.Parada(0.31f, H("#0A1536", 0f)),
                new FormaLobby.Parada(0.67f, H("#091439", 0f)), new FormaLobby.Parada(1f, H("#091439", 0.32f)));
            var veuBase = Forma(raizF, "veu_base", Color.white, 0f, 0f); Esticar(veuBase.rectTransform);
            veuBase.Degrade(new FormaLobby.Parada(0f, H("#0B1536", 0f)), new FormaLobby.Parada(0.56f, H("#0B1536", 0f)), new FormaLobby.Parada(1f, H("#0B1536", 0.46f)));
            quadroFundo = Quadro(raizF);
            // sombra de contato do avatar local (os amigos ganham a deles em AtualizarPalco)
            SombraContato(quadroFundo, "sombra_local", QW * 0.5f, LobbyPalco.PE_LOCAL, 300f);
            silhueta = Silhueta(quadroFundo).gameObject;

            // painéis
            canvas = NovoCanvas("Lobby", 34);
            quadro = Quadro((RectTransform)canvas.transform);
            placas = Vazio(quadro, "placas"); Esticar(placas);
            MontarCliqueAvatar();
            MontarMarca();
            MontarNav();
            MontarSocial();
            MontarIdentificacao();
            MontarVaga();
            MontarPerfil();
            MontarCarteira();
            MontarEvento();
            MontarMissoes();
            MontarMeuPersonagem();
            MontarAtalhos();
            MontarCta();
            MontarCartoes();
            MontarStatus();
            camadaToast = Vazio(quadro, "toast"); Esticar(camadaToast);
            camadaJanela = Vazio((RectTransform)canvas.transform, "janela"); Esticar(camadaJanela);
            camadaJanela.gameObject.SetActive(false);

            espelho = gameObject.AddComponent<EspelhoLobby>();
            espelho.Configurar(palco);
            AtualizarDesfoques();
            Selecionar(0);
            Saldo();
            Debug.Log("[Lobby] lobby online montado (Abertura, sem a cidade)");
        }

        Canvas NovoCanvas(string nome, int ordem)
        {
            var go = new GameObject(nome, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = ordem;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(QW, QH);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // o guia: escala uniforme pelo menor valor, bordas preenchidas pelo cenário
            return c;
        }

        /// <summary>O quadro 1672 × 941 no centro (tela mais larga/alta: o cenário preenche as bordas; os painéis ficam no quadro).</summary>
        static RectTransform Quadro(RectTransform pai)
        {
            var q = Vazio(pai, "quadro");
            q.anchorMin = q.anchorMax = q.pivot = new Vector2(0.5f, 0.5f);
            q.sizeDelta = new Vector2(QW, QH);
            return q;
        }

        static void SombraContato(RectTransform pai, string nome, float cx, float pe, float largura)
        {
            var s = Forma(pai, nome, H("#090D29", 0.57f), 20f, 22f);
            Pos(s.rectTransform, cx - largura * 0.44f, pe - 18f, largura * 0.88f, 30f);
        }

        static RectTransform Silhueta(RectTransform pai)
        {
            var s = Vazio(pai, "silhueta");
            Pos(s, 648f, 42f, 369f, 553f);
            var cor = H("#0B1536", 0.55f);
            var cabeca = Forma(s, "cabeca", cor, 62f, 2f); Pos(cabeca.rectTransform, 122f, 40f, 124f, 124f);
            var corpo = Forma(s, "corpo", cor, 60f, 2f); Pos(corpo.rectTransform, 70f, 178f, 228f, 360f);
            return s;
        }

        // ------------------------------------------------------------------ peças

        /// <summary>Painel de vidro no mapa (com o cenário desfocado por trás, como o backdrop-filter do protótipo).</summary>
        RectTransform Painel(Transform pai, string nome, float x, float y, float w, float h, float raio = 23f, float incl = 0f)
        {
            var rt = Vazio(pai, nome);
            Pos(rt, x, y, w, h);
            var v = Vidro(rt, "vidro", raio, incl);
            Esticar((RectTransform)v.transform.parent);
            Desfoque(v.transform.parent, raio, incl, new Rect(x, y, w, h));
            return rt;
        }

        void Desfoque(Transform vidroRaiz, float raio, float incl, Rect r)
        {
            var mascara = Forma(vidroRaiz, "desfoque", Color.white, raio, 0f);
            mascara.inclinacao = incl;
            Esticar(mascara.rectTransform);
            mascara.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mascara.transform.SetSiblingIndex(Mathf.Min(1, vidroRaiz.childCount - 1));
            var img = Vazio(mascara.transform, "cenario").gameObject.AddComponent<RawImage>();
            img.texture = Resources.Load<Texture2D>("Lobby/fundo_vidro"); img.raycastTarget = false;
            Esticar(img.rectTransform, -20f);   // folga para a inclinação
            desfoques.Add((img, new Rect(r.x - 20f, r.y - 20f, r.width + 40f, r.height + 40f)));
        }

        int desfW, desfH;
        /// <summary>O pedaço do cenário desfocado atrás de cada painel (o cenário cobre a tela inteira, envelope 1672:941).</summary>
        void AtualizarDesfoques()
        {
            desfW = Screen.width; desfH = Screen.height;
            float esc = Mathf.Min(Screen.width / QW, Screen.height / QH);   // Canvas Scaler "Expand"
            var c = new Vector2(Screen.width, Screen.height) / Mathf.Max(0.0001f, esc);
            float sw = Mathf.Max(c.x, c.y * QW / QH), sh = sw * QH / QW;
            foreach (var (img, r) in desfoques)
            {
                if (img == null) continue;
                float cx = r.x - QW * 0.5f, cy = QH * 0.5f - (r.y + r.height);
                img.uvRect = new Rect((cx + sw * 0.5f) / sw, (cy + sh * 0.5f) / sh, r.width / sw, r.height / sh);
            }
        }

        Text Rotulo(Transform pai, string nome, string t, Font f, int tam, Color cor, float x, float y, float w, float h, TextAnchor a = TextAnchor.MiddleLeft)
        {
            var tx = Texto(pai, nome, t, f, tam, cor, a);
            Pos(tx.rectTransform, x, y, w, h);
            return tx;
        }

        /// <summary>Botão pequeno de vidro (.mini do protótipo: raio 12, contorno 1 px).</summary>
        Button Mini(Transform pai, string nome, float x, float y, float w, float h, Action clicar, bool laranja = false)
        {
            var b = Botao(pai, nome, clicar, 0f, 12f);
            Pos((RectTransform)b.transform, x, y, w, h);
            var c = Conteudo(b);
            if (laranja) { var f = EstiloLobby.Laranja(c, "fundo", 12f, 0f, false); Esticar((RectTransform)f.transform.parent); }
            else
            {
                var v = Vidro(c, "fundo", 12f, 0f, false);
                v.borda = 1f;
                Esticar((RectTransform)v.transform.parent);
            }
            return b;
        }

        static RectTransform Filho(Button b) => Conteudo(b);

        // ------------------------------------------------------------------ marca e menu

        void MontarMarca()
        {
            var m = Vazio(quadro, "marca"); Pos(m, 13f, 10f, 523f, 147f);
            var logo = Imagem(m, "logo", Arte("TelaInicial/logo"), Color.white);
            Pos(logo.rectTransform, 0f, 0f, 208f, 147f);
            var faixa = Forma(m, "faixa", Color.white, 0f, 0f); faixa.horizontal = true;
            faixa.Degrade(new FormaLobby.Parada(0f, H("#091427", 0.65f)), new FormaLobby.Parada(1f, H("#091427", 0f)));
            Pos(faixa.rectTransform, 214f, 30f, 300f, 92f);
            var linha = Forma(m, "linha", new Color(1f, 1f, 1f, 0.6f), 0f, 0f); Pos(linha.rectTransform, 214f, 30f, 2f, 92f);
            var t = Rotulo(m, "titulo", "Lobby online", Black, 37, Color.white, 236f, 34f, 300f, 44f);
            t.gameObject.AddComponent<InclinarGrafico>().graus = 9f;
            Rotulo(m, "subtitulo", "Chame a galera e solte pipa!", Bold, 19, Color.white, 236f, 80f, 300f, 28f);
        }

        void MontarNav()
        {
            var itens = new (string t, string ic, Action a)[]
            {
                ("Lobby online", "house", () => FecharJanela()),
                ("Convidar amigos", "user-plus", AbrirAmigos),
                ("Família", "shield", AbrirFamilia),
                ("Placar online", "trophy", AbrirPlacar),
                ("Personalização", "shirt", AbrirPersonalizacao),
                ("Configurações", "settings", AbrirConfiguracoes),
            };
            for (int i = 0; i < itens.Length; i++)
            {
                var (t, ic, a) = itens[i];
                float y = 174f + 64f * i;
                var b = Botao(quadro, "nav_" + i, a, 13f, 16f);
                Pos((RectTransform)b.transform, 49f, y, 314f, 53f);
                var c = Filho(b);
                if (i == 0) Esticar((RectTransform)EstiloLobby.Laranja(c, "fundo", 16f, 13f).transform.parent);
                else { var v = Vidro(c, "fundo", 16f, 13f); v.borda = 1.6f; Esticar((RectTransform)v.transform.parent); Desfoque(v.transform.parent, 16f, 13f, new Rect(49f, y, 314f, 53f)); }
                IconeEm(c, ic, 25f, 12.5f, 28f);
                var tx = Rotulo(c, "texto", t, Black, 23, Color.white, 71f, 0f, 240f, 53f);
                if (i == 0) tx.GetComponent<Shadow>().effectColor = H("#AD3700");
                if (i == 3)
                {
                    tx.rectTransform.sizeDelta = new Vector2(150f, 53f);
                    var eb = Rotulo(c, "em_breve", "EM BREVE", Black, 11, Ouro, 226f, 0f, 70f, 53f);
                    eb.GetComponent<Shadow>().enabled = false;
                }
            }
        }

        // ------------------------------------------------------------------ amigos / grupo

        void MontarSocial()
        {
            var p = Painel(quadro, "social", 30f, 573f, 354f, 337f);
            IconeEm(p, "users", 15f, 16f, 28f);
            txtSocialTitulo = Rotulo(p, "titulo", "Amigos online", Black, 24, Color.white, 52f, 12f, 230f, 36f);
            var add = Mini(p, "gerenciar", 293f, 15f, 44f, 34f, AbrirAmigos);
            IconeEm(Filho(add), "user-plus", 10f, 5f, 24f);
            socialLista = Vazio(p, "lista"); Pos(socialLista, 15f, 57f, 324f, 219f);
            btSocialRodape = Mini(p, "rodape", 15f, 277f, 324f, 44f, AbrirAmigos);
            txtSocialRodape = Rotulo(Filho(btSocialRodape), "texto", "+  Convidar amigos", Black, 18, Color.white, 0f, 0f, 324f, 44f, TextAnchor.MiddleCenter);
            AtualizarSocial();
        }

        bool EmGrupo => grupo != null && (grupo["membros"] as JArray)?.Count > 1;
        bool SouDono => grupo == null || (string)grupo["dono"] == meuId;
        List<JObject> Membros => (grupo?["membros"] as JArray)?.OfType<JObject>().ToList() ?? new List<JObject>();
        List<JObject> OutrosMembros => Membros.Where(m => (string)m["id"] != meuId).ToList();
        List<JObject> Pendentes => (grupo?["pendentes"] as JArray)?.OfType<JObject>().ToList() ?? new List<JObject>();
        int Limite => (int?)grupo?["limite"] ?? 4;
        bool Pendente(string id) => Pendentes.Any(p => (string)p["id"] == id);
        bool NoGrupo(string id) => Membros.Any(m => (string)m["id"] == id);
        List<JObject> AmigosOnline => amigos.OfType<JObject>().Where(a => (bool?)a["online"] == true).ToList();

        void AtualizarSocial()
        {
            if (socialLista == null) return;
            for (int i = socialLista.childCount - 1; i >= 0; i--) Destroy(socialLista.GetChild(i).gameObject);
            var outros = OutrosMembros;
            if (outros.Count > 0)
            {
                txtSocialTitulo.text = $"Seu grupo ({outros.Count + 1}/{Limite})";
                for (int i = 0; i < outros.Count && i < 3; i++) LinhaPessoa(socialLista, i, (string)outros[i]["id"], (string)outros[i]["apelido"], (string)outros[i]["ficha"], true, 324f);
                txtSocialRodape.text = outros.Count >= Limite - 1 ? "Gerenciar grupo" : "+  Convidar amigos";
            }
            else
            {
                txtSocialTitulo.text = "Amigos online";
                var on = AmigosOnline;
                if (on.Count == 0)
                {
                    var t = Rotulo(socialLista, "vazio", conectado ? "Nenhum amigo online agora. A entrada pública continua aberta: entre no mundo e solte pipa com a galera."
                        : "Seus amigos aparecem aqui quando a conta conectar.", Bold, 17, CorTexto, 2f, 10f, 320f, 120f, TextAnchor.UpperLeft);
                    t.GetComponent<Shadow>().enabled = false;
                }
                for (int i = 0; i < on.Count && i < 3; i++) LinhaPessoa(socialLista, i, (string)on[i]["id"], (string)on[i]["apelido"], (string)on[i]["ficha"], true, 324f);
                txtSocialRodape.text = "+  Convidar amigos";
            }
        }

        /// <summary>Linha de pessoa (.person do protótipo): retrato, apelido, situação e o botão da ação.</summary>
        RectTransform LinhaPessoa(RectTransform pai, int i, string id, string apelido, string ficha, bool acao, float largura, float altura = 73f, bool layout = false)
        {
            bool membro = NoGrupo(id) && id != meuId, pendente = Pendente(id);
            bool online = membro || amigos.OfType<JObject>().Any(a => (string)a["id"] == id && (bool?)a["online"] == true);
            var linha = Vazio(pai, "pessoa_" + id);
            if (layout) linha.gameObject.AddComponent<LayoutElement>().preferredHeight = altura;
            else Pos(linha, 0f, i * altura, largura, altura);
            var sep = Forma(linha, "linha", new Color(1f, 1f, 1f, 0.21f), 0f, 0f);
            sep.rectTransform.anchorMin = new Vector2(0f, 1f); sep.rectTransform.anchorMax = new Vector2(1f, 1f); sep.rectTransform.pivot = new Vector2(0.5f, 1f);
            sep.rectTransform.sizeDelta = new Vector2(0f, 1f); sep.rectTransform.anchoredPosition = Vector2.zero;
            Button b = acao ? Botao(linha, "clique", () => { if (membro) AbrirMembro(id, apelido); else Convidar(id, apelido, ficha); }) : null;
            if (b != null) Esticar((RectTransform)b.transform);
            var c = b != null ? Filho(b) : linha;
            Rosto(c, 2f, (altura - 51f) * 0.5f, 51f, id, ficha);
            Rotulo(c, "apelido", apelido, Black, 20, Color.white, 66f, altura * 0.5f - 24f, largura - 130f, 26f);
            string situacao = membro ? (silenciados.Contains(id) ? "Silenciado" : "No grupo") : pendente ? "Convite enviado" : online ? "Online" : "Offline";
            var s = Rotulo(c, "situacao", situacao, Black, 15, pendente ? Ouro : online ? VerdeTexto : new Color(1f, 1f, 1f, 0.55f), 66f, altura * 0.5f + 1f, largura - 130f, 20f);
            s.GetComponent<Shadow>().enabled = false;
            if (acao)
            {
                bool laranja = !membro && !pendente && online;
                var m = Vazio(c, "acao"); Pos(m, largura - 46f, altura * 0.5f - 22f, 44f, 44f);
                if (laranja) Esticar((RectTransform)EstiloLobby.Laranja(m, "fundo", 12f, 0f, false).transform.parent);
                else { var v = Vidro(m, "fundo", 12f, 0f, false); v.borda = 1f; Esticar((RectTransform)v.transform.parent); }
                string ic = membro ? (silenciados.Contains(id) ? "volume-x" : "volume-2") : pendente ? "check" : "plus";
                IconeEm(m, ic, 10f, 10f, 24f);
                if (!membro && (!online || !SouDono)) b.interactable = pendente || online;
            }
            return linha;
        }

        /// <summary>Retrato redondo (borda #FFC32B), a mesma foto do perfil/grupo/cidade.</summary>
        RawImage Rosto(Transform pai, float x, float y, float tam, string id, string ficha)
        {
            var aro = Forma(pai, "rosto", H("#FFC32B"), tam * 0.5f, 1f); Pos(aro.rectTransform, x, y, tam, tam);
            var masc = Forma(aro.transform, "mascara", Color.white, tam * 0.5f - 2f, 0f); Esticar(masc.rectTransform, 2f);
            masc.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var fundoR = Forma(masc.transform, "ceu", H("#4BCAFF"), 0f, 0f); Esticar(fundoR.rectTransform);
            var img = Vazio(masc.transform, "foto").gameObject.AddComponent<RawImage>();
            img.raycastTarget = false; Esticar(img.rectTransform);
            img.texture = FotoDe(id, ficha);
            img.enabled = img.texture != null;
            return img;
        }

        readonly HashSet<string> fotoDoPalco = new HashSet<string>();

        Texture FotoDe(string id, string ficha)
        {
            if (string.IsNullOrEmpty(ficha)) return null;
            if (id == meuId && palco.PrincipalPronto) return retratos.Foto(id, ficha) ?? retratos.Fotografar(id, ficha, palco.Principal.AnimatorVisivel);
            var a = palco.AnimatorDoAmigo(id);
            if (a != null)
            {
                // amigo no palco: a foto sai do avatar montado (a da ficha avulsa é trocada por esta)
                if (fotoDoPalco.Add(id)) retratos.Esquecer(id);
                return retratos.Foto(id, ficha) ?? retratos.Fotografar(id, ficha, a);
            }
            return retratos.FotografarFicha(id, ficha);
        }

        // ------------------------------------------------------------------ centro

        void MontarCliqueAvatar()
        {
            var b = Botao(quadro, "clique_avatar", AbrirPersonalizacao);
            Pos((RectTransform)b.transform, 648f, 42f, 369f, 510f);
            b.transform.Find("foco").GetComponent<FormaLobby>().raio = 30f;
        }

        void MontarIdentificacao()
        {
            var b = Botao(quadro, "identificacao", AbrirPerfil);
            identificacao = b.gameObject;
            Pos((RectTransform)b.transform, 712f, 561f, 248f, 45f);
            var c = Filho(b);
            var v = Vidro(c, "fundo", 16f, 0f); v.corBorda = H("#FFD700"); Esticar((RectTransform)v.transform.parent);
            var dot = Forma(c, "online", VerdeOnline, 7f, 1f); dot.borda = 2f; dot.corBorda = Color.white; Pos(dot.rectTransform, 22f, 15.5f, 14f, 14f);
            txtIdent = Rotulo(c, "apelido", "", Black, 20, Color.white, 46f, 0f, 196f, 45f);
            txtIdent.supportRichText = true;
        }

        void MontarVaga()
        {
            var b = Botao(quadro, "vaga", AbrirAmigos, 0f, 23f);
            vaga = b.gameObject;
            Pos((RectTransform)b.transform, 1072f, 293f, 127f, 168f);
            var c = Filho(b);
            var f = Forma(c, "fundo", H("#121A3A", 0.53f), 23f, 1f); Esticar(f.rectTransform);
            var tr = Forma(c, "tracejado", Color.white, 23f, 1f); tr.vazado = true; tr.borda = 3f; tr.corBorda = new Color(1f, 1f, 1f, 0.6f); tr.tracejado = 9f;
            Esticar(tr.rectTransform);
            icVaga = IconeEm(c, "circle-plus", 38.5f, 30f, 50f);
            txtVaga = Rotulo(c, "texto", "Convidar\namigos", Black, 19, Color.white, 0f, 86f, 127f, 56f, TextAnchor.UpperCenter);
        }

        // ------------------------------------------------------------------ direita

        void MontarPerfil()
        {
            var b = Botao(quadro, "perfil", AbrirPerfil, 4f, 23f);
            Pos((RectTransform)b.transform, 1252f, 25f, 390f, 87f);
            var c = Filho(b);
            var v = Vidro(c, "fundo", 23f, 4f); Esticar((RectTransform)v.transform.parent);
            Desfoque(v.transform.parent, 23f, 4f, new Rect(1252f, 25f, 390f, 87f));
            retratoPerfil = Rosto(c, 18f, 11f, 65f, "eu", "");
            txtApelidoPerfil = Rotulo(c, "apelido", "", Black, 25, Color.white, 96f, 12f, 250f, 34f);
            var dot = Forma(c, "online", VerdeOnline, 6f, 1f); dot.borda = 2f; dot.corBorda = Color.white; Pos(dot.rectTransform, 97f, 54f, 12f, 12f);
            var on = Rotulo(c, "presenca", "Online", Bold, 17, H("#B6FFC9"), 117f, 46f, 120f, 28f);
            on.GetComponent<Shadow>().enabled = false;
            IconeEm(c, "chevron-right", 342f, 29.5f, 28f, H("#D9E8FF"));
        }

        Image coinIcone, rubiIcone;
        void MontarCarteira()
        {
            var w = Vazio(quadro, "carteira"); Pos(w, 1225f, 126f, 417f, 46f);
            // ícones: as MESMAS pipas amarela e vermelha do HUD da cidade (Resources/Hud), o círculo do começo da pílula
            var coin = Mini(w, "coin", -40f, 2f, 183f, 42f, AbrirCarteira);
            coinIcone = Imagem(Filho(coin), "pipa", SpriteHud("Hud/hud_coin", 160), Color.white); Pos(coinIcone.rectTransform, 4f, -1f, 44f, 44f);
            Rotulo(Filho(coin), "rotulo", "Réelo Coin", Black, 15, Color.white, 50f, 0f, 90f, 42f);
            txtCoin = Rotulo(Filho(coin), "valor", "—", Black, 20, Color.white, 126f, 0f, 54f, 42f, TextAnchor.MiddleRight);
            var rubi = Mini(w, "rubi", 155f, 2f, 187f, 42f, AbrirCarteira);
            rubiIcone = Imagem(Filho(rubi), "pipa", SpriteHud("Hud/hud_rubi", 168), Color.white); Pos(rubiIcone.rectTransform, 4f, -1f, 44f, 44f);
            Rotulo(Filho(rubi), "rotulo", "Réelo Rubi", Black, 15, Color.white, 50f, 0f, 90f, 42f);
            txtRubi = Rotulo(Filho(rubi), "valor", "—", Black, 20, Color.white, 128f, 0f, 54f, 42f, TextAnchor.MiddleRight);
            var sino = Mini(w, "sino", 351f, 2f, 66f, 42f, AbrirNotificacoes);
            IconeEm(Filho(sino), "bell", 10f, 9f, 24f);
            txtSino = Rotulo(Filho(sino), "conta", "", Black, 20, Ouro, 38f, 0f, 24f, 42f);
            sinoBolinha = txtSino.gameObject;
        }

        static readonly Dictionary<string, Sprite> recortes = new Dictionary<string, Sprite>();
        /// <summary>A pipa do HUD: o círculo do começo da pílula (o mesmo sprite/textura da carteira da cidade).</summary>
        static Sprite SpriteHud(string caminho, int lado)
        {
            if (recortes.TryGetValue(caminho, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>(caminho);
            if (tex == null) return null;
            int l = Mathf.Min(lado, tex.height, tex.width);
            s = UnityEngine.Sprite.Create(tex, new Rect(0, tex.height - l, l, l), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            recortes[caminho] = s;
            return s;
        }

        void MontarEvento()
        {
            var b = Botao(quadro, "evento", AbrirFestival, 0f, 23f);
            var rt = (RectTransform)b.transform;
            Pos(rt, 1258f, 211f, 384f, 184f);
            rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition += new Vector2(192f, -92f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 1f);   // rotate(-1deg) do CSS (y para baixo) = +1° aqui
            var c = Filho(b);
            var sombra = Forma(c, "sombra", H("#080F30", 0.44f), 23f, 24f); Esticar(sombra.rectTransform, 6f); sombra.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            var masc = Forma(c, "mascara", Color.white, 23f, 0f); Esticar(masc.rectTransform);
            masc.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var arte = Vazio(masc.transform, "arte").gameObject.AddComponent<RawImage>();
            arte.texture = Resources.Load<Texture2D>("Lobby/evento"); arte.raycastTarget = false; Esticar(arte.rectTransform);
            var borda = Forma(c, "borda", Color.white, 23f, 1f); borda.vazado = true; borda.borda = 2f; borda.corBorda = H("#FFDE4A"); Esticar(borda.rectTransform);
            Rotulo(c, "texto", "Suba a pipa e aproveite o festival com seus amigos!", Black, 19, Color.white, 20f, 104f, 344f, 70f, TextAnchor.UpperLeft);
            // selo "Evento da temporada"
            var selo = Vazio(c, "selo"); Pos(selo, 15f, -18f, 272f, 34f);
            var sf = Forma(selo, "fundo", Color.white, 11f, 1f); sf.inclinacao = 8f; sf.borda = 1f; sf.corBorda = H("#FFF3A6");
            sf.Degrade(new FormaLobby.Parada(0f, H("#FFDC36")), new FormaLobby.Parada(1f, H("#FF9500"))); Esticar(sf.rectTransform);
            IconeEm(selo, "calendar-days", 14f, 8f, 18f, H("#361B07")).GetComponent<Shadow>().enabled = false;
            var st = Rotulo(selo, "texto", "EVENTO DA TEMPORADA", Black, 15, H("#361B07"), 38f, 0f, 230f, 34f);
            st.GetComponent<Shadow>().enabled = false;
        }

        void MontarMissoes()
        {
            var p = Painel(quadro, "missoes", 1258f, 420f, 384f, 270f);
            IconeEm(p, "compass", 18f, 19f, 28f, H("#FFD928"));
            Rotulo(p, "titulo", "Missões da vila", Black, 24, Color.white, 55f, 15f, 300f, 34f);
            missoesLista = Vazio(p, "lista"); Pos(missoesLista, 18f, 60f, 348f, 160f);
            var ver = Botao(p, "ver_todas", AbrirMissoes);
            Pos((RectTransform)ver.transform, 18f, 220f, 230f, 32f);
            var vt = Rotulo(Filho(ver), "texto", "Ver todas as missões　→", Black, 18, Link, 0f, 0f, 230f, 32f);
            AtualizarMissoes();
        }

        /// <summary>Missões liberadas pelo progresso da conta (A roda da Vila, servidor): nada é iniciado nem concluído aqui.</summary>
        List<int> MissoesLiberadas()
        {
            var rv = conta?["rodaVila"] as JObject;
            int etapa = (int?)rv?["etapa"] ?? 0;
            var l = new List<int>();
            for (int m = 1; m <= MISSOES_VILA && m <= etapa; m++) l.Add(m);
            return l;
        }

        // as 6 missões da Vila com o Otávio (arco do online, servidor missoes.ts; não é capítulo da história) — nomes aqui para o
        // lobby não depender de nada da pasta Historia (T7 apaga a história)
        const int MISSOES_VILA = 6;
        static readonly string[] TitulosVila = { "", "Relô de cinco", "Onde bate o vento", "Pipa da Vila", "Espalha a notícia", "Cada um no seu canto", "Céu da Vila" };
        static string TituloVila(int m) => m >= 1 && m <= MISSOES_VILA ? TitulosVila[m] : "";

        static int MissaoAcompanhada { get => PlayerPrefs.GetInt("pipaverse.lobby.missaoAcompanhada", 0); set { PlayerPrefs.SetInt("pipaverse.lobby.missaoAcompanhada", value); PlayerPrefs.Save(); } }

        void AtualizarMissoes()
        {
            if (missoesLista == null) return;
            for (int i = missoesLista.childCount - 1; i >= 0; i--) Destroy(missoesLista.GetChild(i).gameObject);
            var lib = MissoesLiberadas();
            if (lib.Count == 0)
            {
                var t = Rotulo(missoesLista, "vazio", conectado ? "Nenhuma missão liberada ainda. Fale com o Otávio na Vila." : "As missões aparecem quando a conta conectar.",
                    Bold, 17, CorTexto, 0f, 10f, 348f, 80f, TextAnchor.UpperLeft);
                t.GetComponent<Shadow>().enabled = false;
                return;
            }
            for (int i = 0; i < lib.Count && i < 3; i++)
            {
                int m = lib[i];
                var b = Botao(missoesLista, "missao_" + m, () => AbrirMissao(m));
                Pos((RectTransform)b.transform, 0f, i * 53f, 348f, 53f);
                var c = Filho(b);
                var sep = Forma(c, "linha", new Color(1f, 1f, 1f, 0.2f), 0f, 0f); Pos(sep.rectTransform, 0f, 0f, 348f, 1f);
                var n = Rotulo(c, "num", "0" + m, Black, 17, CorMissao, 0f, 0f, 34f, 53f);
                Rotulo(c, "titulo", TituloVila(m), Black, 20, Color.white, 33f, 0f, 280f, 53f);
                IconeEm(c, MissaoAcompanhada == m ? "check" : "chevron-right", 326f, 16f, 22f);
            }
        }

        void MontarMeuPersonagem()
        {
            var b = Botao(quadro, "meu_personagem", AbrirPersonalizacao, 0f, 23f);
            Pos((RectTransform)b.transform, 1258f, 735f, 384f, 123f);
            var c = Filho(b);
            var v = Vidro(c, "fundo"); Esticar((RectTransform)v.transform.parent);
            Desfoque(v.transform.parent, 23f, 0f, new Rect(1258f, 735f, 384f, 123f));
            IconeEm(c, "shirt", 16f, 38f, 47f, Ouro);
            Rotulo(c, "titulo", "Meu personagem", Black, 24, Color.white, 78f, 20f, 250f, 34f);
            txtMeuPersonagem = Rotulo(c, "sub", "Visual da conta • Equipado", Bold, 18, CorTexto, 78f, 56f, 230f, 50f, TextAnchor.UpperLeft);
            IconeEm(c, "chevron-right", 322f, 38f, 47f, Ouro);
        }

        void MontarAtalhos()
        {
            var a = Vazio(quadro, "atalhos"); Pos(a, 1315f, 877f, 327f, 43f);
            var f = Mini(a, "f_amigos", 0f, 0f, 120f, 43f, AbrirAmigos);
            Rotulo(Filho(f), "t", "F　Amigos", Black, 17, Color.white, 0f, 0f, 120f, 43f, TextAnchor.MiddleCenter);
            var r = Mini(a, "r_emotes", 130f, 0f, 121f, 43f, AbrirEmotes);
            Rotulo(Filho(r), "t", "R　Emotes", Black, 17, Color.white, 0f, 0f, 121f, 43f, TextAnchor.MiddleCenter);
            var g = Mini(a, "opcoes", 261f, 0f, 66f, 43f, AbrirConfiguracoes);
            IconeEm(Filho(g), "settings", 21f, 9.5f, 24f);
        }

        void MontarCta()
        {
            var b = Botao(quadro, "entrar", Entrar, 18f, 25f);
            Pos((RectTransform)b.transform, 488f, 626f, 696f, 79f);
            var c = Filho(b);
            Esticar((RectTransform)EstiloLobby.Laranja(c, "fundo", 25f, 18f).transform.parent);
            var ic = IconeEm(c, "play", 46f, 20f, 39f);
            txtCta = Rotulo(c, "texto", "Entrar no mundo do PIPA VERSO", Black, 38, Color.white, 99f, 0f, 580f, 79f);
            txtCta.GetComponent<Shadow>().effectColor = H("#AD3700");
            txtCta.GetComponent<Shadow>().effectDistance = new Vector2(0f, -3f);
            txtCta.gameObject.AddComponent<InclinarGrafico>().graus = 12f;
        }

        static readonly (string nome, string desc, string ic, string borda, string arte)[] Modos =
        {
            ("Casual", "Solte pipa com a galera.", "users", "#FFA637", "Lobby/cartao_casual"),
            ("Sala privada", "Só com seus convidados.", "lock-keyhole", "#45CAFF", "Lobby/cartao_privada"),
            ("Treino solo", "Pratique no seu ritmo.", "target", "#96F366", "Lobby/cartao_treino"),
        };

        void MontarCartoes()
        {
            for (int i = 0; i < 3; i++)
            {
                int j = i;
                var (nome, desc, ic, borda, arte) = Modos[i];
                var b = Botao(quadro, "cartao_" + i, () => Selecionar(j), 0f, 23f);
                cartoes[i] = b;
                Pos((RectTransform)b.transform, 415f + 286f * i, 736f, 269f, 174f);
                var c = Filho(b);
                var brilho = Forma(c, "brilho", H("#FF8C00", 0.9f), 23f, 21f); Esticar(brilho.rectTransform);
                var sombra = Forma(c, "sombra", H("#080F30", 0.44f), 23f, 24f); Esticar(sombra.rectTransform, 6f); sombra.rectTransform.anchoredPosition = new Vector2(0f, -10f);
                var masc = Forma(c, "mascara", Color.white, 23f, 0f); Esticar(masc.rectTransform);
                masc.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var img = Vazio(masc.transform, "arte").gameObject.AddComponent<RawImage>();
                img.texture = Resources.Load<Texture2D>(arte); img.raycastTarget = false; Esticar(img.rectTransform);
                var bf = Forma(c, "borda", Color.white, 23f, 1f); bf.vazado = true; bf.borda = 2f; bf.corBorda = H(borda); Esticar(bf.rectTransform);
                var tick = Vazio(c, "tick"); Pos(tick, 269f - 44f, 0f, 44f, 36f);
                var tf = Forma(tick, "fundo", CorTick, 15f, 0f); Esticar(tf.rectTransform);
                tf.rectTransform.offsetMax += new Vector2(15f, 15f);   // canto de baixo-esquerdo redondo, os outros cortados pela máscara
                var tm = tick.gameObject.AddComponent<RectMask2D>();
                IconeEm(tick, "check", 11f, 6f, 24f);
                IconeEm(c, ic, 18f, 75f, 30f);
                Rotulo(c, "nome", nome, Black, 26, Color.white, 56f, 68f, 210f, 40f);
                Rotulo(c, "desc", desc, Bold, 18, CorTexto, 18f, 112f, 245f, 44f, TextAnchor.UpperLeft);
            }
        }

        void Selecionar(int i)
        {
            modo = i;
            for (int k = 0; k < 3; k++)
            {
                var b = cartoes[k]; if (b == null) continue;
                var c = Filho(b);
                bool sel = k == i;
                var bf = c.Find("borda").GetComponent<FormaLobby>();
                bf.borda = sel ? 4f : 2f; bf.corBorda = sel ? H("#FFF39A") : H(Modos[k].borda); bf.SetVerticesDirty();
                c.Find("brilho").gameObject.SetActive(sel);
                c.Find("tick").gameObject.SetActive(sel);
                b.GetComponent<BotaoLobby>().Recolher();
            }
            if (txtCta != null)
            {
                txtCta.text = new[] { "Entrar no mundo do PIPA VERSO", "Abrir sala privada", "Entrar no treino solo" }[i];
                // uma linha só (como o protótipo): a letra desce só o necessário para caber na largura do botão
                txtCta.horizontalOverflow = HorizontalWrapMode.Overflow;
                txtCta.fontSize = 38;
                float larg = txtCta.preferredWidth, cabe = txtCta.rectTransform.sizeDelta.x;
                if (larg > cabe) txtCta.fontSize = Mathf.FloorToInt(38f * cabe / larg);
            }
        }

        // ------------------------------------------------------------------ status (conectando, falha, nova tentativa)

        void MontarStatus()
        {
            var s = Vazio(quadro, "status"); Pos(s, 626f, 300f, 420f, 170f);
            statusCartao = s.gameObject;
            var v = Vidro(s, "fundo"); Esticar((RectTransform)v.transform.parent);
            txtStatus = Rotulo(s, "texto", "Entrando na sua conta...", Black, 20, Color.white, 24f, 16f, 372f, 80f, TextAnchor.MiddleCenter);
            btStatus = Mini(s, "tentar", 110f, 104f, 200f, 46f, Conectar, true);
            Rotulo(Filho(btStatus), "t", "Tentar de novo", Black, 19, Color.white, 0f, 0f, 200f, 46f, TextAnchor.MiddleCenter);
        }

        void Status(string msg, bool tentar)
        {
            statusCartao.SetActive(msg != null);
            if (msg == null) return;
            txtStatus.text = msg;
            btStatus.gameObject.SetActive(tentar);
        }

        // ================================================================== conta

        bool autenticando;

        InputField CampoConta(RectTransform pai, string dica, bool secreto)
        {
            var linha = Vazio(pai, secreto ? "senha" : "email");
            linha.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            var fundo = Forma(linha, "entrada", H("#0B1430", 0.9f), 12f, 1f);
            Esticar(fundo.rectTransform);
            fundo.raycastTarget = true;
            var campo = fundo.gameObject.AddComponent<InputField>();
            var texto = Rotulo(fundo.transform, "valor", "", Bold, 22, Color.white, 14f, 0f, 428f, 60f, TextAnchor.MiddleLeft);
            texto.supportRichText = false;
            campo.textComponent = texto;
            campo.placeholder = Rotulo(fundo.transform, "dica", dica, Bold, 22, CorTexto, 14f, 0f, 428f, 60f, TextAnchor.MiddleLeft);
            campo.targetGraphic = fundo;
            campo.contentType = secreto ? InputField.ContentType.Password : InputField.ContentType.Standard;
            if (!secreto) campo.keyboardType = TouchScreenKeyboardType.EmailAddress;
            return campo;
        }

        void Login()
        {
            Status("Entre com a sua conta do Pipa Verso.", true);
            Janela("Modo Online", c =>
            {
                var email = CampoConta(c, "E-mail", false);
                var senha = CampoConta(c, "Senha", true);
                var aviso = ParagrafoJ(c, "", H("#FFB4C0"));
                aviso.supportRichText = false;
                aviso.gameObject.SetActive(false);
                BotaoJ(c, "Entrar", async () =>
                {
                    if (autenticando || entrando) return;
                    autenticando = true;
                    aviso.gameObject.SetActive(true);
                    aviso.text = "Entrando...";
                    var cancelar = destroyCancellationToken;
                    try
                    {
                        var pedido = EntradaOnline.EntrarComEmail(email.text.Trim(), senha.text, cancelar);
                        senha.text = "";
                        await pedido;
                        if (this == null) return;
                        autenticando = false;
                        FecharJanela();
                        Conectar();
                    }
                    catch (Exception ex)
                    {
                        if (aviso != null) aviso.text = ex is ErroOnline erro ? erro.MensagemJogador : "Falha ao conectar. Tente novamente.";
                    }
                    finally { autenticando = false; }
                }, true, 56f);
                BotaoJ(c, "Menu principal", VoltarAosModos);
            });
        }

        void VoltarAosModos()
        {
            if (autenticando || entrando || saindo || aoMenuInicial == null) return;
            saindo = true;
            aoMenuInicial();
        }

        /// <summary>Entra na conta (bilhete do launcher ou a sessão retomada depois de voltar da cidade) e baixa o estado.</summary>
        public void Conectar()
        {
            if (carregandoAvatar || autenticando || saindo) return;
            if (conectado) { if (!palco.PrincipalPronto && !string.IsNullOrEmpty(minhaFicha)) CarregarMeuAvatar().Forget(); return; }
            if (!EntradaOnline.PodeEntrar) { Login(); return; }
            Status("Entrando na sua conta...", false);
            EntradaOnline.Conectar(estado =>
            {
                if (this == null) return;
                ModoJogo.Atual = ModoJogo.Tipo.Online;
                conta = estado;
                var s = OnlineJogo.Conta.Cliente.Sessao;
                meuId = s?.userId ?? ""; meuApelido = s?.apelido ?? "";
                conectado = true;
                LerBag();
                Saldo();
                AtualizarMissoes();
                AtualizarSocial();
                AposConectar().Forget();
            }, msg => { if (this == null) return; if (msg == EntradaOnline.MsgLauncher) Login(); else Status(msg, true); });
        }

        void LerBag()
        {
            minhaBag.Clear();
            if (conta?["itens"] is JArray it) foreach (var x in it) if (x.Type == JTokenType.String) minhaBag.Add((string)x);
        }

        void Saldo()
        {
            if (txtCoin == null) return;
            var s = conta?["saldo"];
            // saldo REAL da conta (servidor); antes de conectar fica "—" (nunca um número de exemplo)
            txtCoin.text = s != null ? Formatar((long?)s["coins"] ?? 0) : "—";
            txtRubi.text = s != null ? Formatar((long?)s["rubis"] ?? 0) : "—";
            int n = Notificacoes().Count(x => !notificacoesLidas.Contains(x.id));
            txtSino.text = n > 0 ? n.ToString() : "";
        }

        static string Formatar(long v) => v.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));

        async UniTaskVoid AposConectar()
        {
            string fichaServidor = (string)(conta?["avatar"] as JObject)?["ficha"] ?? "";
            // CarregarOnline pode importar nome/avatar do save de História. Essa ficha não prova posse da conta online.
            var saveOnline = EstadoDemo.Carregar();
            var local = EstadoDemo.CarregarOnline();
            // 13/12/2026 (CQ T3): o personagem deste PC só sobe para a conta se o save for comprovadamente DESTA conta (mesmo id gravado)
            // (ou save antigo e esta foi a última conta do PC); peça paga fora da posse troca pela grátis; sem prova, vai para a criação
            if (string.IsNullOrEmpty(fichaServidor) && LocalDaConta(local, saveOnline))
            {
                // o personagem que esta conta já tinha neste PC (save do online) volta para a conta, uma vez; peça paga fora da bag
                // (ex.: comprada no offline) vira a grátis do mesmo tipo, o resto (corpo, rosto, cabelo, cores) fica igual
                // Usa a ficha do snapshot online, nunca a ficha possivelmente importada da História por CarregarOnline.
                string fichaLocal = TrocarPagasSemPosse(saveOnline.avatarGenies, out int trocadas);
                if (trocadas > 0) Debug.Log($"[Lobby] personagem do save: {trocadas} peça(s) paga(s) sem posse trocada(s) pela grátis do mesmo tipo");
                var r = await GrupoOnline.SalvarAvatar(fichaLocal);
                if (this == null) return;
                // recusa do servidor: não usa a ficha local (vai para a criação); aceito: a ficha da conta
                fichaServidor = r.Ok ? (string)(r.dados?["avatar"] as JObject)?["ficha"] ?? fichaLocal : "";
            }
            if (string.IsNullOrEmpty(fichaServidor))
            {
                // sem personagem: primeira criação no espelho (catálogo inicial inteiro), salva uma vez e segue ao lobby
                Status(null, false);
                silhueta.SetActive(false);
                await espelho.AbrirPrimeira(Posse, ficha => SalvarPrimeira(ficha).Forget());   // 13/12/2026: grátis + bag (o servidor confere)
                return;
            }
            minhaFicha = fichaServidor;
            GuardarNoSave(minhaFicha, local, meuId);
            await CarregarMeuAvatar();
        }

        /// <summary>13/12/2026 (CQ T3): o save do online é desta conta (id gravado nele, ou save antigo + última conta deste PC) e tem personagem?</summary>
        bool LocalDaConta(EstadoDemo e, EstadoDemo saveOnline) =>
            e != null && saveOnline != null && !string.IsNullOrEmpty(saveOnline.avatarGenies)
            && !string.IsNullOrEmpty(meuId) && !string.IsNullOrEmpty(e.avatarGenies) && !string.IsNullOrEmpty(e.nome)
            // save antigo (sem o id gravado): vale se a última conta que entrou neste PC (sessão guardada) é esta
            && (e.contaOnline == meuId || (string.IsNullOrEmpty(e.contaOnline) && EntradaOnline.ContaAnterior == meuId));

        /// <summary>
        /// 13/12/2026 (CQ T3, coordenador): a ficha com cada peça paga fora da bag da conta trocada pela peça grátis do mesmo tipo
        /// (mesma categoria; mesmo público se houver) do catálogo; sem grátis no tipo, a peça sai. Corpo, rosto, cabelo e cores ficam.
        /// </summary>
        string TrocarPagasSemPosse(string ficha, out int trocadas)
        {
            trocadas = 0;
            var cat = CatalogoAvatar.Instancia;
            JObject j;
            try { j = JObject.Parse(ficha); } catch (Exception) { return ficha; }
            if (cat == null || !(j["equippedAssetIds"] is JArray ids)) return ficha;
            var novas = new List<string>();
            foreach (var x in ids)
            {
                string id = (string)x;
                var e = cat.Entrada(id);
                if (e == null || e.precoLoja <= 0 || minhaBag.Contains(e.id)) { if (!novas.Contains(id)) novas.Add(id); continue; }
                trocadas++;
                var gratis = cat.entradas.Where(g => g != null && g.noCatalogo && g.precoLoja <= 0 && g.categoria == e.categoria && !novas.Contains(g.id))
                    .OrderBy(g => g.publico == e.publico ? 0 : g.publico == PublicoPeca.Unissex ? 1 : 2).FirstOrDefault();
                if (gratis != null) novas.Add(gratis.id);
            }
            if (trocadas == 0) return ficha;
            j["equippedAssetIds"] = new JArray(novas);
            return j.ToString(Newtonsoft.Json.Formatting.None);
        }

        async UniTaskVoid SalvarPrimeira(string ficha)
        {
            Status("Salvando o seu personagem...", false);
            var r = await GrupoOnline.SalvarAvatar(ficha);
            if (this == null) return;
            if (!r.Ok)
            {
                Status(r.erro, false);
                btStatus.gameObject.SetActive(true);
                btStatus.onClick.RemoveAllListeners();
                btStatus.onClick.AddListener(() => { btStatus.onClick.RemoveAllListeners(); btStatus.onClick.AddListener(Conectar); SalvarPrimeira(ficha).Forget(); });
                return;
            }
            minhaFicha = (string)(r.dados?["avatar"] as JObject)?["ficha"] ?? ficha;
            Debug.Log("[Lobby] primeira criação salva na conta (1 vez)");
            // o save do online fica como depois da criação da cidade (JogoDemo.ConfirmarCriacaoGenies): o mundo abre no quarto
            var e = EstadoDemo.CarregarOnline();
            e.Resetar();
            // (T7 13/12: sem capítulos; o ModoJogo.PrepararEstadoOnline de antes não existe mais)
            e.nome = string.IsNullOrEmpty(meuApelido) ? "Pipeiro" : meuApelido;
            e.modelo = 0;
            e.avatarGenies = minhaFicha;
            e.contaOnline = meuId ?? "";   // 13/12/2026 (CQ T3): o save fica marcado como desta conta
            e.itens.Add("visual_0");
            e.bag = "mochila_azul_laranja";
            e.itens.Add(e.bag);
            EntradaOnline.AplicarNoEstado(e);   // a conta do servidor manda (saldo, itens; sem mochila até a missão)
            e.Salvar();
            await CarregarMeuAvatar();
        }

        /// <summary>A ficha da conta também no save do online (o quarto e a cidade montam o avatar por ele).</summary>
        static void GuardarNoSave(string ficha, EstadoDemo e, string conta)
        {
            if (string.IsNullOrEmpty(ficha) || e == null || string.IsNullOrEmpty(e.nome) || (e.avatarGenies == ficha && e.contaOnline == conta)) return;
            e.avatarGenies = ficha;
            e.contaOnline = conta ?? "";
            e.fisicoEscolhido = true;
            e.Salvar();
        }

        async UniTask CarregarMeuAvatar()
        {
            carregandoAvatar = true;
            Status(null, false);
            silhueta.SetActive(true);
            bool ok = await palco.CarregarPrincipal(minhaFicha);
            if (this == null) return;
            carregandoAvatar = false;
            if (!ok)
            {
                // a silhueta fica; nada é apagado e não vira primeira criação (o perfil existe, só não carregou)
                Status("Não deu para carregar o seu personagem.", true);
                return;
            }
            silhueta.SetActive(false);
            AtualizarEu();
            proximaConsulta = 0f; proximaPresenca = 0f; proximosAmigos = 0f;
        }

        void AtualizarEu()
        {
            txtApelidoPerfil.text = meuApelido;
            txtIdent.text = $"{meuApelido}  <color=#FFDA38><size=17>Você</size></color>";
            if (palco.PrincipalPronto)
            {
                retratos.Esquecer(meuId);
                StartCoroutine(FotoDepois());
            }
        }

        IEnumerator FotoDepois()
        {
            // a pose parada já aplicada (dois quadros) antes da foto
            yield return null; yield return null;
            if (!palco.PrincipalPronto) yield break;
            retratoPerfil.texture = retratos.Fotografar(meuId, minhaFicha, palco.Principal.AnimatorVisivel);
            retratoPerfil.enabled = retratoPerfil.texture != null;
            AtualizarSocial();
        }

        // ================================================================== consultas (só HTTP: a cada 3 s com o lobby aberto)

        void Update()
        {
            if (Screen.width != desfW || Screen.height != desfH) AtualizarDesfoques();
            Teclas();
            if (!conectado || saindo) return;
            float t = Time.unscaledTime;
            if (t >= proximaPresenca) { proximaPresenca = t + 30f; _ = GrupoOnline.Presenca("lobby"); }
            if (!consultando && t >= proximaConsulta) { proximaConsulta = t + 3f; Consultar(t >= proximosAmigos).Forget(); if (t >= proximosAmigos) proximosAmigos = t + 9f; }
        }

        async UniTaskVoid Consultar(bool comAmigos)
        {
            consultando = true;
            try
            {
                var g = await GrupoOnline.Estado();
                if (this == null) return;
                if (g.Ok && g.dados is JObject go) AplicarGrupo(go);
                if (comAmigos)
                {
                    var a = await GrupoOnline.Amigos();
                    if (this == null) return;
                    if (a.Ok)
                    {
                        amigos = a.dados["amigos"] as JArray ?? new JArray();
                        pedidosRecebidos = a.dados["recebidos"] as JArray ?? new JArray();
                        AtualizarSocial();
                        Saldo();
                    }
                }
            }
            finally { consultando = false; }
        }

        void AplicarGrupo(JObject g)
        {
            grupo = g;
            // o apelido da conta (o da sessão é o nome interno do Nakama): vem com o grupo, que sempre traz o próprio jogador
            var eu = Membros.FirstOrDefault(m => (string)m["id"] == meuId);
            string ap = (string)eu?["apelido"];
            if (!string.IsNullOrEmpty(ap) && ap != meuApelido) { meuApelido = ap; txtApelidoPerfil.text = ap; txtIdent.text = $"{ap}  <color=#FFDA38><size=17>Você</size></color>"; }
            var membros = new HashSet<string>(Membros.Select(m => (string)m["id"]));
            var pend = new HashSet<string>(Pendentes.Select(p => (string)p["id"]));
            long agora = (long?)g["agora"] ?? 0;
            // quem eu convidei e entrou: "X entrou no grupo"; convite que sumiu sem entrar: recusado (ou vencido pelos 60 s)
            foreach (var m in OutrosMembros)
                if (!membrosAntes.Contains((string)m["id"]) && pendentesAntes.Contains((string)m["id"]))
                    Toast($"{m["apelido"]} entrou no grupo");
            bool conviteNaJanelaVenceu = conviteNaJanela != null
                && venceConvite.TryGetValue(conviteNaJanela, out long validadeConvite)
                && agora > 0 && agora >= validadeConvite;
            foreach (var id in pendentesAntes)
                if (!pend.Contains(id) && !membros.Contains(id))
                {
                    bool venceu = venceConvite.TryGetValue(id, out long v) && agora > 0 && agora >= v;
                    Toast(venceu ? "Convite vencido" : "Convite recusado");
                }
            venceConvite.Clear();
            foreach (var p in Pendentes) venceConvite[(string)p["id"]] = (long?)p["vence"] ?? 0;
            membrosAntes = membros; pendentesAntes = pend;
            // 13/12/2026 (CQ T3): a janela "Convite enviado" aberta muda para o resultado quando o amigo responde (ou o convite vence)
            if (conviteNaJanela != null)
            {
                if (janela == null || janela != janelaDoConvite || !camadaJanela.gameObject.activeSelf) conviteNaJanela = null;
                else if (!pend.Contains(conviteNaJanela))
                {
                    string quem = apelidoNaJanela; bool entrou = membros.Contains(conviteNaJanela);
                    bool venceu = conviteNaJanelaVenceu;
                    conviteNaJanela = null;
                    if (entrou) Janela("Convite aceito", c => ParagrafoJ(c, $"{quem} entrou no grupo."), AbrirAmigos);
                    else if (venceu) Janela("Convite vencido", c => ParagrafoJ(c, $"{quem} não respondeu em 60 segundos. O convite venceu."), AbrirAmigos);
                    else Janela("Convite recusado", c => ParagrafoJ(c, $"{quem} recusou o convite."), AbrirAmigos);
                }
            }
            AtualizarSocial();
            AtualizarPalco();
            Saldo();
            // convite recebido: pergunta uma vez por convite
            foreach (var r in (g["recebidos"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
            {
                string chave = (string)r["dono"] + ":" + (long?)r["vence"];
                if (convitesVistos.Contains(chave) || camadaJanela.gameObject.activeSelf || espelho.Aberto) continue;
                convitesVistos.Add(chave);
                AbrirConviteRecebido((string)r["dono"], (string)r["apelido"]);
                break;
            }
        }

        readonly List<GameObject> extrasPalco = new List<GameObject>();
        void AtualizarPalco()
        {
            var outros = OutrosMembros;
            palco.DefinirAmigos(outros.Select(m => ((string)m["id"], (string)m["ficha"] ?? "")).ToList());
            foreach (var x in extrasPalco) if (x != null) Destroy(x);
            extrasPalco.Clear();
            var xs = LobbyPalco.CentrosAmigos(outros.Count, out float alt);
            for (int i = 0; i < outros.Count && i < 3; i++)
            {
                float x = xs[Mathf.Min(i, xs.Length - 1)];
                string id = (string)outros[i]["id"], ap = (string)outros[i]["apelido"];
                // sombra de contato (no fundo) e a placa com o nome (clique = silenciar/remover)
                var sc = Forma(quadroFundo, "sombra_" + id, H("#090D29", 0.5f), 16f, 18f);
                Pos(sc.rectTransform, x - alt * 0.28f, LobbyPalco.PE_AMIGOS - 14f, alt * 0.56f, 24f);
                extrasPalco.Add(sc.gameObject);
                var b = Mini(placas, "placa_" + id, x - 50f, LobbyPalco.PE_AMIGOS - 39f, 100f, 34f, () => AbrirMembro(id, ap));
                var t = Rotulo(Filho(b), "t", ap, Black, 18, Color.white, 0f, 0f, 100f, 34f, TextAnchor.MiddleCenter);
                float w = Mathf.Max(80f, t.preferredWidth + 24f);
                Pos((RectTransform)b.transform, x - w * 0.5f, LobbyPalco.PE_AMIGOS - 39f, w, 34f);
                t.rectTransform.sizeDelta = new Vector2(w, 34f);
                extrasPalco.Add(b.gameObject);
            }
            // a vaga: some com dois amigos ou mais; com o grupo cheio vira "Grupo cheio"
            bool cheio = Membros.Count + Pendentes.Count >= Limite;
            vaga.SetActive(outros.Count <= 1);
            txtVaga.text = cheio ? "Grupo\ncheio" : "Convidar\namigos";
            icVaga.sprite = Icone(cheio ? "users" : "circle-plus");
            vaga.GetComponent<BotaoLobby>().Recolher();
        }

        // ================================================================== janelas (diálogos do protótipo)

        RectTransform janela, janelaConteudo;
        Action voltarJanela;
        RenderTexture desfoqueA, desfoqueB;

        /// <summary>Abre uma janela: fundo escurecido e desfocado por cima de tudo, título, conteúdo e fechar (X / Esc).</summary>
        void Janela(string titulo, Action<RectTransform> conteudo, Action voltar = null)
        {
            if (espelho.Aberto) return;
            voltarJanela = voltar;
            bool jaAberta = camadaJanela.gameObject.activeSelf;
            for (int i = camadaJanela.childCount - 1; i >= 0; i--)
                if (camadaJanela.GetChild(i).name != "veu") Destroy(camadaJanela.GetChild(i).gameObject);
            if (!jaAberta) StartCoroutine(Veu());
            camadaJanela.gameObject.SetActive(true);
            var q = Quadro(camadaJanela); q.name = "quadro_janela";
            janela = Vazio(q, "dialogo");
            janela.anchorMin = janela.anchorMax = janela.pivot = new Vector2(0.5f, 0.5f);
            janela.sizeDelta = new Vector2(510f, 200f);
            var f = Forma(janela, "sombra", H("#080F30", 0.5f), 23f, 24f); Esticar(f.rectTransform, 4f); f.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            var v = Forma(janela, "fundo", Color.white, 23f, 1f); v.borda = 2f; v.corBorda = ContornoVidro;
            v.Degrade(new FormaLobby.Parada(0f, H("#34466C")), new FormaLobby.Parada(0.55f, H("#131932")), new FormaLobby.Parada(1f, H("#211E40")));
            Esticar(v.rectTransform);
            v.raycastTarget = true;
            var lay = janela.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(24, 24, 22, 24); lay.spacing = 9f;
            lay.childControlHeight = lay.childControlWidth = true; lay.childForceExpandHeight = false; lay.childForceExpandWidth = true;
            janela.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            v.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var sm = TextoJ(janela, "PIPA VERSO", Black, 15, Ouro); sm.GetComponent<Shadow>().enabled = false;
            TextoJ(janela, titulo, Black, 31, Color.white);
            janelaConteudo = janela;
            conteudo?.Invoke(janela);
            if (voltar != null) BotaoJ(janela, "← Voltar", () => voltarJanela?.Invoke());
            // fechar (X)
            var x = Mini(janela, "fechar", 0f, 0f, 44f, 44f, FecharJanela);
            var xr = (RectTransform)x.transform;
            xr.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            xr.anchorMin = xr.anchorMax = xr.pivot = new Vector2(1f, 1f); xr.anchoredPosition = new Vector2(-22f, -20f);
            IconeEm(Filho(x), "x", 10f, 10f, 24f);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(x.gameObject);
        }

        Text TextoJ(RectTransform pai, string t, Font f, int tam, Color cor, TextAnchor a = TextAnchor.UpperLeft)
        {
            var tx = Texto(pai, "texto", t, f, tam, cor, a);
            return tx;
        }

        Text ParagrafoJ(RectTransform pai, string t, Color? cor = null)
        {
            var tx = Texto(pai, "paragrafo", t, Bold, 18, cor ?? CorTexto, TextAnchor.UpperLeft, false);
            return tx;
        }

        Button BotaoJ(RectTransform pai, string t, Action a, bool laranja = false, float h = 48f)
        {
            var b = Mini(pai, "botao", 0f, 0f, 462f, h, a, laranja);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = h;
            Rotulo(Filho(b), "t", t, Black, 19, Color.white, 0f, 0f, 462f, h, TextAnchor.MiddleCenter).rectTransform.anchorMax = Vector2.one;
            var tr = (RectTransform)Filho(b).Find("t"); Esticar(tr);
            if (laranja) Filho(b).Find("t").GetComponent<Shadow>().effectColor = H("#AD3700");
            return b;
        }

        public void FecharJanela()
        {
            if (autenticando) return;
            if (!camadaJanela.gameObject.activeSelf) return;
            for (int i = camadaJanela.childCount - 1; i >= 0; i--) Destroy(camadaJanela.GetChild(i).gameObject);
            camadaJanela.gameObject.SetActive(false);
            voltarJanela = null;
            SoltarDesfoque();
        }

        /// <summary>Fundo da janela: a tela de agora reduzida (desfoque) e escurecida (#06132B 60%) — sem câmera nova.</summary>
        IEnumerator Veu()
        {
            var veu = Vazio(camadaJanela, "veu"); Esticar(veu); veu.SetAsFirstSibling();
            var escuro = Forma(veu, "escuro", H("#06132B", 0.6f), 0f, 0f); Esticar(escuro.rectTransform); escuro.raycastTarget = true;
            yield return new WaitForEndOfFrame();
            if (veu == null) yield break;
            Texture2D tela = null;
            try
            {
                veu.gameObject.SetActive(false);
                tela = ScreenCapture.CaptureScreenshotAsTexture();
            }
            catch (Exception e) { Debug.LogWarning("[Lobby] desfoque: " + e.Message); }
            if (veu == null) { if (tela != null) Destroy(tela); yield break; }
            veu.gameObject.SetActive(true);
            if (tela == null) yield break;
            SoltarDesfoque();
            desfoqueA = RenderTexture.GetTemporary(Mathf.Max(8, tela.width / 6), Mathf.Max(8, tela.height / 6), 0);
            desfoqueB = RenderTexture.GetTemporary(Mathf.Max(4, tela.width / 24), Mathf.Max(4, tela.height / 24), 0);
            desfoqueA.filterMode = desfoqueB.filterMode = FilterMode.Bilinear;
            Graphics.Blit(tela, desfoqueA);
            Graphics.Blit(desfoqueA, desfoqueB);
            Destroy(tela);
            var img = Vazio(veu, "tela").gameObject.AddComponent<RawImage>();
            img.texture = desfoqueB; img.raycastTarget = false; Esticar(img.rectTransform);
            img.transform.SetAsFirstSibling();
        }

        void SoltarDesfoque()
        {
            if (desfoqueA != null) { RenderTexture.ReleaseTemporary(desfoqueA); desfoqueA = null; }
            if (desfoqueB != null) { RenderTexture.ReleaseTemporary(desfoqueB); desfoqueB = null; }
        }

        // ------------------------------------------------------------------ amigos e grupo

        void AbrirAmigos()
        {
            Janela("Convidar amigos", c =>
            {
                var outros = OutrosMembros;
                ParagrafoJ(c, outros.Count > 0 ? $"Seu grupo • {outros.Count + 1}/{Limite}, contando você." : "Quem aceitar entra na mesma sala que você.");
                foreach (var m in outros) LinhaPessoa(c, 0, (string)m["id"], (string)m["apelido"], (string)m["ficha"], true, 462f, 64f, true);
                var lista = amigos.OfType<JObject>().Where(a => !NoGrupo((string)a["id"])).ToList();
                foreach (var a in lista) LinhaPessoa(c, 0, (string)a["id"], (string)a["apelido"], (string)a["ficha"], true, 462f, 64f, true);
                if (!conectado) ParagrafoJ(c, "A lista aparece quando a conta conectar.");
                else if (lista.Count == 0 && outros.Count == 0) ParagrafoJ(c, "Nenhum amigo ainda. Adicione pelo apelido da conta.");
                // pedidos de amizade recebidos
                foreach (var p in pedidosRecebidos.OfType<JObject>())
                {
                    string id = (string)p["id"], ap = (string)p["apelido"];
                    ParagrafoJ(c, $"<b><color=#FFDA38>{ap}</color></b> quer ser seu amigo.");
                    BotaoJ(c, "Aceitar amizade", () => ResponderAmizade(id, true), true);
                    BotaoJ(c, "Recusar", () => ResponderAmizade(id, false));
                }
                // adicionar pelo apelido (decisão 3 do coordenador)
                CampoComBotao(c, "Apelido do amigo", 24, "Adicionar", (txt, erro) => PedirAmizade(txt, erro));
                if (outros.Count > 0) BotaoJ(c, SouDono ? "Desfazer grupo" : "Sair do grupo", ConfirmarSairGrupo);
                BotaoJ(c, "Concluir", FecharJanela, true);
            });
        }

        void CampoComBotao(RectTransform c, string dica, int max, string rotulo, Action<string, Text> acao)
        {
            var linha = Vazio(c, "campo");
            linha.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            var fundoCampo = Forma(linha, "fundo", H("#0B1430", 0.8f), 12f, 1f); fundoCampo.borda = 1f; fundoCampo.corBorda = new Color(1f, 1f, 1f, 0.5f);
            Pos(fundoCampo.rectTransform, 0f, 0f, 300f, 46f);
            var campo = fundoCampo.gameObject.AddComponent<InputField>();
            var txt = Rotulo(fundoCampo.transform, "texto", "", Bold, 18, Color.white, 12f, 0f, 276f, 46f);
            txt.supportRichText = false; txt.GetComponent<Shadow>().enabled = false;
            var ph = Rotulo(fundoCampo.transform, "dica", dica, Bold, 18, new Color(1f, 1f, 1f, 0.55f), 12f, 0f, 276f, 46f);
            ph.GetComponent<Shadow>().enabled = false;
            campo.textComponent = txt; campo.placeholder = ph; campo.characterLimit = max; campo.targetGraphic = fundoCampo;
            fundoCampo.raycastTarget = true;
            var erro = ParagrafoJ(c, "", H("#FF8FA3"));
            erro.gameObject.SetActive(false);
            var b = Mini(linha, "ok", 312f, 4f, 110f, 38f, () => { erro.gameObject.SetActive(false); acao(campo.text.Trim(), erro); });
            Rotulo(Filho(b), "t", rotulo, Black, 18, Color.white, 0f, 0f, 110f, 38f, TextAnchor.MiddleCenter);
            campo.onSubmit.AddListener(_ => b.onClick.Invoke());
        }

        static void Erro(Text erro, string msg) { if (erro == null) return; erro.text = msg; erro.gameObject.SetActive(true); }

        async void PedirAmizade(string apelido, Text erro)
        {
            if (string.IsNullOrEmpty(apelido)) { Erro(erro, "Digite o apelido da conta do amigo."); return; }
            var r = await GrupoOnline.PedirAmizade(apelido);
            if (this == null) return;
            if (!r.Ok) { Erro(erro, r.erro); return; }
            Toast($"Pedido de amizade enviado para {(string)r.dados["apelido"] ?? apelido}");
            proximosAmigos = 0f; proximaConsulta = 0f;
        }

        async void ResponderAmizade(string id, bool aceitar)
        {
            var r = await GrupoOnline.ResponderAmizade(id, aceitar);
            if (this == null) return;
            if (!r.Ok) { Toast(r.erro); return; }
            proximosAmigos = 0f; proximaConsulta = 0f;
            var a = await GrupoOnline.Amigos();
            if (this == null) return;
            if (a.Ok) { amigos = a.dados["amigos"] as JArray ?? new JArray(); pedidosRecebidos = a.dados["recebidos"] as JArray ?? new JArray(); }
            AtualizarSocial(); Saldo();
            AbrirAmigos();
        }

        async void Convidar(string id, string apelido, string ficha)
        {
            if (Pendente(id)) { ConviteEnviado(id, apelido, ficha); return; }
            // grupo cheio: membros + convites pendentes já somam o limite
            if (Membros.Count + Pendentes.Count >= Limite)
            {
                Janela("Grupo cheio", c => ParagrafoJ(c, "Libere uma vaga antes de fazer outro convite."), AbrirAmigos);
                return;
            }
            var r = await GrupoOnline.Convidar(id);
            if (this == null) return;
            if (!r.Ok)
            {
                if (r.erro.IndexOf("cheio", StringComparison.OrdinalIgnoreCase) >= 0) Janela("Grupo cheio", c => ParagrafoJ(c, "Libere uma vaga antes de fazer outro convite."), AbrirAmigos);
                else Janela("Convite", c => ParagrafoJ(c, r.erro), AbrirAmigos);
                return;
            }
            if (r.dados is JObject g) AplicarGrupo(g);
            ConviteEnviado(id, apelido, ficha);
        }

        void ConviteEnviado(string id, string apelido, string ficha)
        {
            Janela("Convite enviado", c =>
            {
                LinhaPessoa(c, 0, id, apelido, ficha, false, 462f, 64f, true);
                ParagrafoJ(c, $"Aguardando resposta de {apelido}. O convite só adiciona o amigo depois do aceite e vence em 60 segundos.");
                BotaoJ(c, "Cancelar convite", async () =>
                {
                    conviteNaJanela = null;   // quem cancelou foi o jogador: a janela não vira "recusado"
                    var r = await GrupoOnline.CancelarConvite(id);
                    if (this == null) return;
                    if (r.Ok && r.dados is JObject g) { pendentesAntes.Remove(id); AplicarGrupo(g); }
                    AbrirAmigos();
                });
            }, AbrirAmigos);
            conviteNaJanela = id; apelidoNaJanela = apelido; janelaDoConvite = janela;
        }

        void AbrirConviteRecebido(string dono, string apelido)
        {
            Janela("Convite para o grupo", c =>
            {
                ParagrafoJ(c, $"<b><color=#FFDA38>{apelido}</color></b> chamou você para o grupo. Quem está no grupo entra na mesma sala.");
                BotaoJ(c, "Aceitar", async () =>
                {
                    var r = await GrupoOnline.ResponderConvite(dono, true);
                    if (this == null) return;
                    FecharJanela();
                    if (!r.Ok) { Toast(r.erro); return; }
                    if (r.dados is JObject g) AplicarGrupo(g);
                    Toast("Você entrou no grupo");
                }, true);
                BotaoJ(c, "Recusar", async () =>
                {
                    var r = await GrupoOnline.ResponderConvite(dono, false);
                    if (this == null) return;
                    FecharJanela();
                    if (r.Ok && r.dados is JObject g) AplicarGrupo(g);
                });
            });
        }

        void AbrirMembro(string id, string apelido)
        {
            Janela(apelido, c =>
            {
                bool mudo = silenciados.Contains(id);
                ParagrafoJ(c, "No seu grupo • " + (mudo ? "Silenciado" : "Áudio ativo"));
                BotaoJ(c, mudo ? "Ativar áudio" : "Silenciar", () =>
                {
                    if (!silenciados.Remove(id)) silenciados.Add(id);
                    AtualizarSocial();
                    AbrirMembro(id, apelido);
                });
                if (SouDono) BotaoJ(c, "Remover do grupo", async () =>
                {
                    var r = await GrupoOnline.Remover(id);
                    if (this == null) return;
                    FecharJanela();
                    if (!r.Ok) { Toast(r.erro); return; }
                    if (r.dados is JObject g) AplicarGrupo(g);
                });
            }, AbrirAmigos);
        }

        void ConfirmarSairGrupo()
        {
            Janela(SouDono ? "Desfazer grupo?" : "Sair do grupo?", c =>
            {
                BotaoJ(c, "Confirmar", async () =>
                {
                    var r = await GrupoOnline.Sair();
                    if (this == null) return;
                    FecharJanela();
                    if (!r.Ok) { Toast(r.erro); return; }
                    if (r.dados is JObject g) AplicarGrupo(g);
                }, true);
            }, AbrirAmigos);
        }

        // ------------------------------------------------------------------ entrada no mundo (salas)

        string pedidoAtual, modoPedido, codigoPedido;

        string IdEntrada(string modo, string codigo)
        {
            if (pedidoAtual == null || modo != modoPedido || codigo != codigoPedido)
            {
                modoPedido = modo;
                codigoPedido = codigo;
                pedidoAtual = Guid.NewGuid().ToString("N");
            }
            return pedidoAtual;
        }
        void Entrar()
        {
            if (entrando || saindo) return;   // duplo clique: uma entrada só
            if (!conectado || !palco.PrincipalPronto) { Toast(conectado ? "Espere o seu personagem carregar." : "Entre na sua conta primeiro."); return; }
            if (modo == 1) { AbrirSalaPrivada(); return; }
            EntrarSala(modo == 0 ? "casual" : "treino", null, null);
        }

        void AbrirSalaPrivada()
        {
            Janela("Sala privada", c =>
            {
                ParagrafoJ(c, "Só o seu grupo entra nesta sala. Convide os amigos antes de criar ou entre com o código de uma sala.");
                var nomes = new List<string> { meuApelido };
                nomes.AddRange(OutrosMembros.Select(m => (string)m["apelido"]));
                var b = TextoJ(c, string.Join(" • ", nomes), Black, 18, Ouro); b.GetComponent<Shadow>().enabled = false;
                BotaoJ(c, "Criar e entrar", () => EntrarSala("privada", null, null), true);
                BotaoJ(c, "Convidar amigos", AbrirAmigos);
                CampoComBotao(c, "Código da sala", 6, "Entrar", (codigo, erro) =>
                {
                    codigo = (codigo ?? "").ToUpperInvariant();
                    if (codigo.Length != 6) { Erro(erro, "O código tem 6 caracteres (ex.: PV1234)."); return; }
                    EntrarSala("privada", codigo, erro);
                });
            });
        }

        async void EntrarSala(string tipo, string codigo, Text erro)
        {
            if (entrando) return;
            entrando = true;
            // o MESMO id em caso de nova tentativa (rede caiu): o servidor devolve a mesma resposta, nunca duas entradas
            await GrupoOnline.VoltarAoLobby();
            if (this == null || saindo) return;
            var r = await GrupoOnline.EntrarSala(tipo, codigo, IdEntrada(tipo, codigo));
            if (this == null) return;
            var sala = (r.dados as JObject)?["sala"] as JObject;
            if (r.Ok && !GrupoOnline.ConfirmarSala(sala, tipo, meuId))
                r.erro = "Não foi possível confirmar a sala desta conta.";
            if (!r.Ok)
            {
                entrando = false;
                if (!r.transitorio) pedidoAtual = null;
                if (erro != null) { Erro(erro, r.erro); return; }   // código inválido/vencido/cheia: todos continuam no lobby
                Janela("Não deu para entrar", c =>
                {
                    ParagrafoJ(c, r.erro);
                    BotaoJ(c, "Tentar de novo", () => { FecharJanela(); EntrarSala(tipo, codigo, null); }, true);
                });
                return;
            }
            pedidoAtual = null;
            var membros = (r.dados["membros"] as JArray)?.Select(x => (string)x).ToList() ?? new List<string> { meuApelido };
            Debug.Log($"[Lobby] sala {(string)sala?["id"]} ({tipo}): {string.Join(", ", membros)}");
            Janela(tipo == "treino" ? "Treino solo" : "Na mesma sala", c =>
            {
                var t = TextoJ(c, (string)sala?["nome"] ?? "", Black, 22, Ouro); t.GetComponent<Shadow>().enabled = false;
                if (tipo == "treino") ParagrafoJ(c, $"{meuApelido} (você). Apenas você. Seu grupo fica no lobby.");
                else
                {
                    ParagrafoJ(c, string.Join("\n", membros.Select(m => m == meuApelido ? m + " (você)" : m)));
                    ParagrafoJ(c, tipo == "privada" ? $"Acesso por convite ou pelo código {(string)sala?["codigo"]}." : "Mundo aberto com outros jogadores.");
                }
                ParagrafoJ(c, "Abrindo o mundo...", new Color(1f, 1f, 1f, 0.7f));
            });
            await UniTask.Delay(1600);
            if (this == null) return;
            saindo = true;
            FecharJanela();
            aoEntrarNoMundo?.Invoke();
        }

        // ------------------------------------------------------------------ perfil, personalização, menus

        void AbrirPerfil()
        {
            Janela("Meu personagem", c =>
            {
                var linha = Vazio(c, "perfil"); linha.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
                var img = Rosto(linha, 0f, 2f, 56f, meuId, minhaFicha);
                Rotulo(linha, "apelido", meuApelido, Black, 24, Color.white, 70f, 0f, 380f, 60f);
                ParagrafoJ(c, "O lobby mostra o personagem criado na sua conta, com os itens gratuitos e adquiridos disponíveis na bag.");
                BotaoJ(c, "Personalização", AbrirPersonalizacao, true);
            });
        }

        void AbrirPersonalizacao()
        {
            FecharJanela();
            if (!palco.PrincipalPronto) { Toast(conectado ? "Espere o seu personagem carregar." : "Entre na sua conta primeiro."); return; }
            espelho.AbrirEdicao(Posse, ficha => SalvarEdicao(ficha).Forget(), null);
        }

        /// <summary>Posse: grátis, ou paga e na bag, ou já no avatar salvo da conta (o servidor confere de novo ao salvar).</summary>
        bool Posse(EntradaCatalogo e)
        {
            if (e == null) return false;
            if (e.precoLoja <= 0) return true;
            return minhaBag.Contains(e.id) || (!string.IsNullOrEmpty(minhaFicha) && minhaFicha.Contains("\"" + e.id + "\""));
        }

        async UniTaskVoid SalvarEdicao(string ficha)
        {
            Toast("Salvando...");
            var r = await GrupoOnline.SalvarAvatar(ficha);
            if (this == null) return;
            if (!r.Ok)
            {
                // o último estado confirmado continua (o avatar volta ao de antes)
                await espelho.Desfazer();
                Toast(r.erro);
                return;
            }
            minhaFicha = (string)(r.dados?["avatar"] as JObject)?["ficha"] ?? ficha;
            GuardarNoSave(minhaFicha, EstadoDemo.CarregarOnline(), meuId);
            AtualizarEu();
            Toast("Personagem atualizado");
        }

        void AbrirFamilia() => Janela("Família", c =>
        {
            ParagrafoJ(c, "Espaço reservado para as famílias. As regras de criação e participação ainda precisam ser definidas.");
            BotaoJ(c, "Convidar amigos para o grupo", AbrirAmigos, true);
        });

        void AbrirPlacar() => Janela("Placar online", c =>
        {
            var b = TextoJ(c, "Em breve", Black, 20, Ouro); b.GetComponent<Shadow>().enabled = false;
            ParagrafoJ(c, "Os critérios do placar ainda estão em definição.");
            BotaoJ(c, "Voltar ao lobby", FecharJanela);
        });

        void AbrirCarteira() => Janela("Carteira", c =>
        {
            var l1 = Vazio(c, "coin"); l1.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            Pos(Imagem(l1, "pipa", coinIcone.sprite, Color.white).rectTransform, 0f, 0f, 44f, 44f);
            Rotulo(l1, "t", $"Réelo Coin  <color=#FFDA38>{txtCoin.text}</color>", Black, 20, Color.white, 54f, 0f, 400f, 44f);
            var l2 = Vazio(c, "rubi"); l2.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            Pos(Imagem(l2, "pipa", rubiIcone.sprite, Color.white).rectTransform, 0f, 0f, 44f, 44f);
            Rotulo(l2, "t", $"Réelo Rubi  <color=#FFDA38>{txtRubi.text}</color>", Black, 20, Color.white, 54f, 0f, 400f, 44f);
            ParagrafoJ(c, "Saldo da sua conta. As compras acontecem nas lojas da cidade.");
        });

        List<(string id, string texto, Action abrir)> Notificacoes()
        {
            var l = new List<(string, string, Action)>();
            foreach (var p in pedidosRecebidos.OfType<JObject>()) l.Add(("amizade:" + (string)p["id"], $"{(string)p["apelido"]} quer ser seu amigo.", AbrirAmigos));
            foreach (var r in (grupo?["recebidos"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
            {
                string dono = (string)r["dono"], ap = (string)r["apelido"];
                l.Add(("grupo:" + dono + ":" + (long?)r["vence"], $"{ap} chamou você para o grupo.", () => AbrirConviteRecebido(dono, ap)));
            }
            var lib = MissoesLiberadas();
            if (lib.Count > 0) l.Add(("missoes:" + lib.Count, "Confira as missões da vila com Otávio.", AbrirMissoes));
            return l;
        }

        void AbrirNotificacoes()
        {
            var lista = Notificacoes();
            foreach (var n in lista) notificacoesLidas.Add(n.id);   // a leitura remove o aviso
            Saldo();
            Janela("Notificações", c =>
            {
                if (lista.Count == 0) ParagrafoJ(c, "Nenhum aviso novo.");
                foreach (var n in lista)
                {
                    ParagrafoJ(c, n.texto);
                    var a = n.abrir;
                    BotaoJ(c, "Ver", () => a(), true);
                }
            });
        }

        void AbrirFestival() => Janela("Festival de Pipas", c =>
        {
            ParagrafoJ(c, "As atividades e as datas do festival ainda vão ser anunciadas.");
            BotaoJ(c, "Convidar amigos", AbrirAmigos);
        });

        static readonly string[] DescricaoMissao =
        {
            "", "Encontre Otávio e participe do desafio de relô.", "Observe as fitas, escolha um espaço e faça um voo de teste.",
            "Escolha o visual da pipa da vila com Otávio.", "Encontre as duas turmas e convide o pessoal para a roda.",
            "Ajude três participantes a escolher os pontos de largada.", "Mantenha sua pipa no ar ao lado da pipa do Otávio.",
        };

        void AbrirMissoes() => Janela("Missões da vila", c =>
        {
            ParagrafoJ(c, "Objetivos opcionais com Otávio. Escolha um para acompanhar a orientação dentro do mundo.");
            var lib = MissoesLiberadas();
            if (lib.Count == 0) ParagrafoJ(c, "Nenhuma missão liberada ainda.");
            foreach (var m in lib)
            {
                int mm = m;
                BotaoJ(c, $"0{m}　{TituloVila(m)}" + (MissaoAcompanhada == m ? " ✓" : ""), () => AbrirMissao(mm), MissaoAcompanhada == m);
            }
        });

        void AbrirMissao(int m) => Janela(TituloVila(m), c =>
        {
            var t = TextoJ(c, "Otávio • Objetivo opcional", Black, 18, Ouro); t.GetComponent<Shadow>().enabled = false;
            ParagrafoJ(c, DescricaoMissao[Mathf.Clamp(m, 0, DescricaoMissao.Length - 1)]);
            bool seguindo = MissaoAcompanhada == m;
            // só a escolha de acompanhar: a missão não é iniciada nem concluída por aqui
            BotaoJ(c, seguindo ? "Parar de acompanhar" : "Acompanhar no mundo", () => { MissaoAcompanhada = seguindo ? 0 : m; FecharJanela(); AtualizarMissoes(); }, true);
        }, AbrirMissoes);

        static readonly string[] Emotes = { "Bora soltar pipa!", "Boa!", "Salve, galera!" };
        void AbrirEmotes() => Janela("Emotes", c =>
        {
            foreach (var e in Emotes) { var ee = e; BotaoJ(c, e, () => { FecharJanela(); Balao(ee); }); }
        });

        void AbrirConfiguracoes() => Janela("Configurações", c =>
        {
            var linha = Vazio(c, "volume"); linha.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            Rotulo(linha, "t", "Som dos botões", Black, 19, Color.white, 0f, 0f, 200f, 40f);
            var vol = Deslizante(linha, 210f, 10f, 252f, VolumeBotoes);
            var linha2 = Vazio(c, "reduzir"); linha2.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            Rotulo(linha2, "t", "Reduzir movimento", Black, 19, Color.white, 0f, 0f, 260f, 40f);
            var tg = Caixa(linha2, 422f, 4f, ReduzirMovimento);
            BotaoJ(c, "Aplicar", () => { VolumeBotoes = Mathf.RoundToInt(vol.value); ReduzirMovimento = tg.isOn; FecharJanela(); Toast("Configurações aplicadas"); }, true);
            BotaoJ(c, "Mais opções do jogo", () => { FecharJanela(); aoMaisOpcoes?.Invoke(); });
            BotaoJ(c, "Menu principal", VoltarAosModos);
            BotaoJ(c, "Sair do jogo", SairDoJogo);
        });

        Slider Deslizante(RectTransform pai, float x, float y, float w, float valor)
        {
            var rt = Vazio(pai, "deslizante"); Pos(rt, x, y, w, 20f);
            var trilho = Forma(rt, "trilho", new Color(1f, 1f, 1f, 0.25f), 4f, 1f); Pos(trilho.rectTransform, 0f, 7f, w, 6f);
            var area = Vazio(rt, "area"); Esticar(area);
            var cheio = Forma(area, "cheio", H("#FF9C00"), 4f, 1f);
            var s = rt.gameObject.AddComponent<Slider>();
            cheio.rectTransform.anchorMin = new Vector2(0f, 0.35f); cheio.rectTransform.anchorMax = new Vector2(0f, 0.65f); cheio.rectTransform.sizeDelta = Vector2.zero;
            var pega = Forma(area, "pega", Color.white, 10f, 1f); pega.rectTransform.sizeDelta = new Vector2(20f, 20f); pega.raycastTarget = true;
            s.fillRect = cheio.rectTransform; s.handleRect = pega.rectTransform; s.targetGraphic = pega;
            s.minValue = 0; s.maxValue = 100; s.wholeNumbers = true; s.value = valor;
            return s;
        }

        Toggle Caixa(RectTransform pai, float x, float y, bool valor)
        {
            var rt = Vazio(pai, "caixa"); Pos(rt, x, y, 32f, 32f);
            var f = Forma(rt, "fundo", H("#0B1430", 0.8f), 8f, 1f); f.borda = 2f; f.corBorda = Color.white; Esticar(f.rectTransform); f.raycastTarget = true;
            var marca = IconeEm(rt, "check", 4f, 4f, 24f, H("#FFDA38"));
            var t = rt.gameObject.AddComponent<Toggle>();
            t.targetGraphic = f; t.graphic = marca; t.isOn = valor;
            return t;
        }

        void SairDoJogo()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ avisos curtos

        GameObject toastAtual;
        void Toast(string t)
        {
            if (toastAtual != null) Destroy(toastAtual);
            if (string.IsNullOrEmpty(t)) return;
            var b = Vazio(camadaToast, "aviso");
            var v = Vidro(b, "fundo", 16f, 0f, false); v.corBorda = H("#FFD700"); Esticar((RectTransform)v.transform.parent);
            var tx = Rotulo(b, "t", t, Black, 17, Color.white, 0f, 0f, 600f, 40f, TextAnchor.MiddleCenter);
            float w = Mathf.Min(620f, tx.preferredWidth + 40f);
            Pos(b, QW * 0.5f - w * 0.5f, 87f, w, 40f);
            tx.rectTransform.sizeDelta = new Vector2(w, 40f);
            toastAtual = b.gameObject;
            Destroy(toastAtual, 2.1f);
        }

        void Balao(string t)
        {
            var b = Vazio(camadaToast, "balao");
            var v = Forma(b, "fundo", Color.white, 18f, 1f); Esticar(v.rectTransform);
            var tx = Rotulo(b, "t", t, Black, 20, H("#131932"), 0f, 0f, 400f, 44f, TextAnchor.MiddleCenter);
            tx.GetComponent<Shadow>().enabled = false;
            float w = tx.preferredWidth + 40f;
            Pos(b, QW * 0.5f + 40f, 60f, w, 44f);
            tx.rectTransform.sizeDelta = new Vector2(w, 44f);
            Destroy(b.gameObject, 2.2f);
        }

        // ------------------------------------------------------------------ teclas (F amigos, R emotes, Esc volta)

        void Teclas()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            // 13/12/2026 (CQ T3): com O espelho aberto, Esc = o botão "Voltar (Esc)" (mesmo descarte; na primeira criação não há voltar)
            if (kb != null && espelho != null && espelho.Aberto) { if (kb.escapeKey.wasPressedThisFrame) espelho.Voltar(); return; }
            if (kb == null || espelho == null || saindo) return;
            var sel = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (sel != null && sel.GetComponent<InputField>() is InputField f && f.isFocused) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (camadaJanela.gameObject.activeSelf) { if (voltarJanela != null) voltarJanela(); else FecharJanela(); }
                return;
            }
            if (camadaJanela.gameObject.activeSelf) return;
            if (kb.fKey.wasPressedThisFrame) AbrirAmigos();
            else if (kb.rKey.wasPressedThisFrame) AbrirEmotes();
        }

        void OnDestroy()
        {
            SoltarDesfoque();
            if (atual == this) atual = null;
        }
    }
}
