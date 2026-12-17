using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): cores, fontes, ícones e peças de interface do lobby, pelo guia técnico do documento
    /// (vidro #37436B 91% → #131932 93%, contorno branco 2 px 53%, raio 23; laranja #FFDA00 → #FF9C00 → #FF6800 com borda #FFF9AC;
    /// Nunito 900/700 — OFL, grátis). Medidas no canvas de referência 1672 × 941, origem no topo esquerdo (<see cref="Pos"/>).
    /// </summary>
    public static class EstiloLobby
    {
        public static Color H(string hex, float a = -1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            if (a >= 0f) c.a = a;
            return c;
        }

        public static readonly Color Ouro = H("#FFDA38"), Ciano = H("#71F6FF"), VerdeOnline = H("#4AF147"), VerdeTexto = H("#9FFFB8"),
            CorTexto = H("#E7EDFF"), Link = H("#8ADFFF"), CorMissao = H("#FFD455"), SombraTexto = H("#040928", 0.68f), CorTick = H("#FF9400");
        public static readonly Color VidroTopo = H("#37436B", 0.91f), VidroMeio = H("#131932", 0.93f), VidroFim = H("#252340", 0.92f);
        public static readonly Color ContornoVidro = new Color(1f, 1f, 1f, 0.53f);

        // ------------------------------------------------------------ fontes
        static Font black, bold, extra;
        public static Font Black => black != null ? black : (black = Resources.Load<Font>("Fontes/Nunito-Black") ?? ExtraBold);
        public static Font ExtraBold => extra != null ? extra : (extra = Resources.Load<Font>("Fontes/Nunito-ExtraBold") ?? PipaVerse.UI.UIUtil.Fonte);
        public static Font Bold => bold != null ? bold : (bold = Resources.Load<Font>("Fontes/Nunito-Bold") ?? PipaVerse.UI.UIUtil.Fonte);

        // ------------------------------------------------------------ ícones e artes (Resources/Lobby, UI sem compressão)
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static Sprite Arte(string caminho)
        {
            if (sprites.TryGetValue(caminho, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>(caminho);
            if (tex == null) { Debug.LogWarning("[Lobby] falta Resources/" + caminho); return null; }
            s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.name = caminho;
            sprites[caminho] = s;
            return s;
        }
        public static Sprite Icone(string nome) => Arte("Lobby/Icones/" + nome);

        /// <summary>Solta as artes do lobby (ao entrar no mundo).</summary>
        public static void Soltar() { sprites.Clear(); black = bold = extra = null; }

        // ------------------------------------------------------------ preferências do lobby (Configurações)
        const string CHAVE_VOLUME = "pipaverse.lobby.somBotoes", CHAVE_REDUZIR = "pipaverse.lobby.reduzirMovimento";
        public static int VolumeBotoes { get => PlayerPrefs.GetInt(CHAVE_VOLUME, 40); set { PlayerPrefs.SetInt(CHAVE_VOLUME, Mathf.Clamp(value, 0, 100)); PlayerPrefs.Save(); } }
        public static bool ReduzirMovimento { get => PlayerPrefs.GetInt(CHAVE_REDUZIR, 0) == 1; set { PlayerPrefs.SetInt(CHAVE_REDUZIR, value ? 1 : 0); PlayerPrefs.Save(); } }

        static AudioClip clique; static AudioSource fonte;
        /// <summary>Som curto dos botões (560 Hz, 70 ms, como o protótipo), no volume escolhido.</summary>
        public static void Clique()
        {
            int vol = VolumeBotoes;
            if (vol <= 0) return;
            if (clique == null)
            {
                const int taxa = 44100; int n = taxa * 70 / 1000;
                var d = new float[n];
                for (int i = 0; i < n; i++) d[i] = Mathf.Sin(2f * Mathf.PI * 560f * i / taxa) * Mathf.Exp(-6.6f * i / n);
                clique = AudioClip.Create("lobby_clique", n, 1, taxa, false);
                clique.SetData(d, 0);
            }
            if (fonte == null)
            {
                var go = new GameObject("LobbySomBotoes");
                Object.DontDestroyOnLoad(go);
                fonte = go.AddComponent<AudioSource>();
                fonte.playOnAwake = false; fonte.spatialBlend = 0f;
            }
            fonte.PlayOneShot(clique, 0.35f * vol / 100f);
        }

        // ------------------------------------------------------------ montagem
        /// <summary>Posição pelo mapa do protótipo: X/Y do topo esquerdo do quadro 1672 × 941, largura e altura.</summary>
        public static RectTransform Pos(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Vazio(Transform pai, string nome)
        {
            var go = new GameObject(nome, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(pai, false);
            return (RectTransform)go.transform;
        }

        public static void Esticar(RectTransform rt, float margem = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(margem, margem); rt.offsetMax = new Vector2(-margem, -margem);
        }

        public static FormaLobby Forma(Transform pai, string nome, Color cor, float raio, float suave = 1f)
        {
            var rt = Vazio(pai, nome);
            var f = rt.gameObject.AddComponent<FormaLobby>();
            f.color = cor; f.raio = raio; f.suave = suave; f.raycastTarget = false;
            return f;
        }

        /// <summary>Vidro dos painéis: sombra Y10/24/44%, degradê, contorno branco 2 px 53%, luz interna no alto.</summary>
        public static FormaLobby Vidro(Transform pai, string nome, float raio = 23f, float inclinacao = 0f, bool sombra = true)
        {
            var rt = Vazio(pai, nome);
            if (sombra)
            {
                var s = Forma(rt, "sombra", H("#080F30", 0.44f), raio, 24f);
                s.inclinacao = inclinacao;
                Esticar(s.rectTransform); s.rectTransform.anchoredPosition = new Vector2(0f, -10f);
                s.rectTransform.offsetMin += new Vector2(6f, 6f); s.rectTransform.offsetMax -= new Vector2(6f, 6f);
            }
            var f = Forma(rt, "vidro", Color.white, raio, 1f);
            f.inclinacao = inclinacao;
            f.borda = 2f; f.corBorda = ContornoVidro;
            f.Degrade(new FormaLobby.Parada(0f, VidroTopo), new FormaLobby.Parada(0.6f, VidroMeio), new FormaLobby.Parada(1f, VidroFim));
            Esticar(f.rectTransform);
            // luz interna (inset 0 3px 8px #ffffff29): faixa clara logo abaixo do contorno de cima
            var luz = Forma(f.transform, "luz", Color.white, Mathf.Max(0f, raio - 2f), 0f);
            luz.inclinacao = inclinacao;
            luz.Degrade(new FormaLobby.Parada(0f, new Color(1f, 1f, 1f, 0.16f)), new FormaLobby.Parada(0.09f, new Color(1f, 1f, 1f, 0f)), new FormaLobby.Parada(1f, new Color(1f, 1f, 1f, 0f)));
            Esticar(luz.rectTransform, 2f);
            return f;
        }

        /// <summary>Laranja da ação principal e do item atual do menu (com halo 12/25 px e borda #FFF9AC).</summary>
        public static FormaLobby Laranja(Transform pai, string nome, float raio, float inclinacao, bool halo = true)
        {
            var rt = Vazio(pai, nome);
            if (halo)
            {
                var h2 = Forma(rt, "halo25", H("#FF5500", 0.55f), raio, 25f); h2.inclinacao = inclinacao; Esticar(h2.rectTransform);
                h2.rectTransform.anchoredPosition = new Vector2(0f, -5f);
                var h1 = Forma(rt, "halo12", H("#FF9B00", 0.85f), raio, 12f); h1.inclinacao = inclinacao; Esticar(h1.rectTransform);
            }
            var f = Forma(rt, "laranja", Color.white, raio, 1f);
            f.inclinacao = inclinacao; f.borda = 2f; f.corBorda = H("#FFF9AC");
            f.Degrade(new FormaLobby.Parada(0f, H("#FFDA00")), new FormaLobby.Parada(0.4f, H("#FF9C00")), new FormaLobby.Parada(0.78f, H("#FF6800")), new FormaLobby.Parada(1f, H("#FFAE00")));
            Esticar(f.rectTransform);
            var luz = Forma(f.transform, "luz", Color.white, Mathf.Max(0f, raio - 2f), 0f);
            luz.inclinacao = inclinacao;
            luz.Degrade(new FormaLobby.Parada(0f, new Color(1f, 1f, 1f, 0.5f)), new FormaLobby.Parada(0.1f, new Color(1f, 1f, 1f, 0f)), new FormaLobby.Parada(1f, new Color(1f, 1f, 1f, 0f)));
            Esticar(luz.rectTransform, 2f);
            return f;
        }

        public static Text Texto(Transform pai, string nome, string texto, Font fonte, int tamanho, Color cor, TextAnchor ancora = TextAnchor.MiddleLeft, bool sombra = true)
        {
            var rt = Vazio(pai, nome);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = fonte; t.fontSize = tamanho; t.color = cor; t.alignment = ancora; t.text = texto;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true; t.lineSpacing = 0.95f;
            if (sombra) { var s = rt.gameObject.AddComponent<Shadow>(); s.effectColor = SombraTexto; s.effectDistance = new Vector2(0f, -2f); }
            return t;
        }

        public static Image Imagem(Transform pai, string nome, Sprite sp, Color cor)
        {
            var rt = Vazio(pai, nome);
            var i = rt.gameObject.AddComponent<Image>();
            i.sprite = sp; i.color = cor; i.raycastTarget = false; i.preserveAspect = true;
            return i;
        }

        /// <summary>Ícone de traço (Lucide, branco) com a sombra dos ícones do protótipo.</summary>
        public static Image IconeEm(Transform pai, string icone, float x, float y, float tam, Color? cor = null)
        {
            var i = Imagem(pai, "ic_" + icone, Icone(icone), cor ?? Color.white);
            Pos(i.rectTransform, x, y, tam, tam);
            var s = i.gameObject.AddComponent<Shadow>(); s.effectColor = H("#061735", 0.33f); s.effectDistance = new Vector2(0f, -2f);
            return i;
        }

        /// <summary>
        /// Botão do lobby: alvo do clique = o retângulo (reto); dentro, "conteudo" (o que sobe/brilha) e o anel de foco ciano.
        /// Navegação por teclado automática (Selectable).
        /// </summary>
        public static Button Botao(Transform pai, string nome, System.Action aoClicar, float inclinacaoFoco = 0f, float raioFoco = 16f)
        {
            var rt = Vazio(pai, nome);
            var alvo = rt.gameObject.AddComponent<Image>();
            alvo.color = new Color(0f, 0f, 0f, 0f);
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = alvo;
            if (aoClicar != null) b.onClick.AddListener(() => aoClicar());
            var conteudo = Vazio(rt, "conteudo"); Esticar(conteudo);
            var foco = Forma(rt, "foco", Color.white, raioFoco + 7f, 1f);
            foco.vazado = true; foco.borda = 4f; foco.corBorda = Ciano; foco.inclinacao = inclinacaoFoco;
            Esticar(foco.rectTransform, -7f);
            var bl = rt.gameObject.AddComponent<BotaoLobby>();
            bl.conteudo = conteudo; bl.foco = foco.gameObject;
            foco.gameObject.SetActive(false);
            return b;
        }

        public static RectTransform Conteudo(Button b) => (RectTransform)b.transform.Find("conteudo");
    }
}
