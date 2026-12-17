using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Interface do jogo (Hud.ts), no visual Pipaverso (08/10): tela inicial, dica, painel da pipa (linha,
    /// tensão, altura, desgaste), aviso grande ("Cortou!"), seta do vento,
    /// ajuda de controles e os controles de toque.
    /// </summary>
    public class HudUI : MonoBehaviour
    {
        const float TENSAO_MAX = 40f;

        public struct Estado
        {
            public bool showStart;
            public bool empinando;
            public Pipa kite;
            public bool pickupNear;
            public bool pipaLiberada;
            /// <summary>Aviso da bike (montar/descer); vazio = nada.</summary>
            public string dicaBike;
            public bool contact;
            public float windScreenAngle;
            public float windSpeed;
        }

        public Canvas canvas;
        /// <summary>08/12/2026 (pente fino de design): Canvas aninhado da ajuda (H), acima do relógio; liga/desliga junto com o do HUD.</summary>
        Canvas cvAjuda;
        Entrada entrada;
        RectTransform start, hint, kitePanel, help, toast;
        Text hintText, lineText, tensionText, heightText, wearText, statusText, windText, toastText;
        RectTransform lineFill, tensionFill, wearFill, windArrow;
        float toastTimer;
        RectTransform touchRoot, stickBase, stickKnob;
        RectTransform objetivoRt, dicaRt, promptRt;
        Text objetivoTxt, dicaTxt, promptTxt;
        // 16/10/2026 — status do jogador igual à imagem do Eduardo: retrato do avatar, barra de vida ao lado,
        // Réelo Coin embaixo dela (alto à esquerda) e Réelo Rubi no alto do meio
        RectTransform statusRt, vidaCheio, rubiRt;
        Text coinRotulo, coinValor, rubiRotulo, rubiValor;
        /// <summary>Retrato do avatar (o Jogo põe a foto do personagem aqui).</summary>
        public RawImage retrato;
        const float VIDA_X0 = 40f, VIDA_X1 = 250f;
        readonly System.Collections.Generic.List<GameObject> kiteButtons = new System.Collections.Generic.List<GameObject>();
        bool flyingUI;

        public void Configurar(Entrada entrada)
        {
            this.entrada = entrada;
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<EscalaResponsiva>();
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            var root = canvas.transform;

            // ---------------------------------------------------- tela inicial
            // visual Pipaverso (07/10): véu leve e cartão de papel, como a tela inicial
            start = UIUtil.Painel(root, "start", new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.25f));
            UIUtil.Esticar(start);
            var card = Pv.Cartao(start, "card", null, 24f);
            UIUtil.Ancorar(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 150));
            var papelStart = card.Find("papel");
            var titulo = Pv.Sobretitulo(papelStart, "Reelo City", Pv.Mudo);   // 08/12/2026 (pente fino de design): Mudo — o Rotulo a 11 sobre o papel ficava com contraste fraco (≈4:1)
            titulo.alignment = TextAnchor.MiddleCenter;
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(340, 18));
            var sub = Pv.Texto(papelStart, "sub", "Clique para <color=#ed7e2e>jogar</color>", 32, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(340, 44));
            var small = Pv.Texto(papelStart, "small", "Esc solta o mouse · H mostra os controles", 13, Pv.Mudo, TextAnchor.MiddleCenter);
            UIUtil.Ancorar(small.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(340, 24));
            // 11/11/2026 (item 7): o cartão só avisa — não pode segurar o clique (o papel no centro barrava o "Clique para jogar":
            // IsPointerOverGameObject = true e o Jogo não travava o mouse ao voltar para a janela)
            foreach (var g in start.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) g.raycastTarget = false;

            // ---------------------------------------------------- visual Pipaverso (08/10): papel creme, tinta, Lilita One
            // dica (embaixo)
            hint = Pv.CartaoEm(root, "hint", new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(440, 38), null, 19f, 4f);
            hintText = Pv.Texto(hint, "t", "", 15, Pv.Tinta, TextAnchor.MiddleCenter);
            UIUtil.Esticar(hintText.rectTransform, 8);
            // 08/12/2026 (pente fino de design): "A pipa caiu! Clique esq. ou Z puxa para relançar · segure Espaço para recolher" (562 un.)
            // não cabia nos 424 e quebrava em 2 linhas (35) no cartão de 38, encostando nas bordas: o cartão acompanha o texto (até 620,
            // depois quebra e cresce na altura)
            Pv.AcompanharTexto(hint, hintText, 8f, 2f, 440f, 620f, 38f);

            // painel da pipa (alto à esquerda, abaixo do retrato e das barras do status)
            // 08/12/2026 (pente fino de design): o painel é desenhado a 244 e encolhido para 168 (×0,69), então as letras 11/13/15 viravam
            // 7,6/9/10,3 un. na tela (abaixo do mínimo de 11): agora 16 (= 11 na tela); e a altura 214 → 200 deixa a margem de baixo
            // igual à de cima (10; sobravam 24 vazios embaixo do status)
            kitePanel = Pv.CartaoEm(root, "kite", new Vector2(1f, 0f), new Vector2(-16, 16 + 168 + 48), new Vector2(244, 200), null, 18f, 5f);
            kitePanel.localScale = Vector3.one * (168f / 244f);   // 16/10/2026: mesma largura do minimapa, em cima dele
            var kt = Pv.Sobretitulo(kitePanel, "Sua pipa", Pv.Mudo);   // 08/12/2026: Mudo (o Rotulo pequeno sobre o papel tinha contraste fraco)
            kt.fontSize = LETRA_PIPA;
            UIUtil.Ancorar(kt.rectTransform, new Vector2(0, 1), new Vector2(14, -10), new Vector2(200, 20));
            float y = -30;
            Linha(kitePanel, "Linha", ref y, out lineText, out lineFill, Pv.Laranja);
            Linha(kitePanel, "Tensão", ref y, out tensionText, out tensionFill, Pv.Azul);
            var hRow = Pv.Texto(kitePanel, "altura", "Altura", LETRA_PIPA, Pv.Mudo);
            UIUtil.Ancorar(hRow.rectTransform, new Vector2(0, 1), new Vector2(14, y), new Vector2(100, 20));
            heightText = Pv.Texto(kitePanel, "alturaV", "", LETRA_PIPA, Pv.Tinta, TextAnchor.MiddleRight);
            UIUtil.Ancorar(heightText.rectTransform, new Vector2(1, 1), new Vector2(-14, y), new Vector2(120, 20));
            y -= 24;
            Linha(kitePanel, "Linha (desgaste)", ref y, out wearText, out wearFill, Pv.Vermelho);
            statusText = Pv.Texto(kitePanel, "status", "", LETRA_PIPA, Pv.VerdeTexto, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(statusText.rectTransform, new Vector2(0, 1), new Vector2(14, y), new Vector2(216, 22));

            // vento (alto à direita)
            var wind = Pv.CartaoEm(root, "wind", new Vector2(1f, 1f), new Vector2(-16, -16), new Vector2(156, 38), null, 19f, 4f);
            windArrow = UIUtil.Vazio(wind, "seta");
            UIUtil.Ancorar(windArrow, new Vector2(0f, 0.5f), new Vector2(20, 0), new Vector2(18, 18));
            windArrow.pivot = new Vector2(0.5f, 0.5f);
            var setaGo = new GameObject("img", typeof(RectTransform), typeof(CanvasRenderer));   // sem CanvasRenderer a seta não aparecia
            setaGo.transform.SetParent(windArrow, false);
            UIUtil.Esticar((RectTransform)setaGo.transform);
            var tri = setaGo.AddComponent<Seta>();
            tri.color = Pv.Azul;
            tri.raycastTarget = false;
            windText = Pv.Texto(wind, "t", "Vento", 14, Pv.Tinta, TextAnchor.MiddleLeft);
            UIUtil.Ancorar(windText.rectTransform, new Vector2(0f, 0.5f), new Vector2(38, 0), new Vector2(112, 26));

            // aviso grande ("Cortou!")
            toast = Pv.CartaoEm(root, "toast", new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(380, 56), null, 22f, 6f);
            toastText = Pv.Texto(toast, "t", "", 24, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(toastText.rectTransform, 8);
            toast.gameObject.SetActive(false);

            // ajuda (H): no alto, abaixo das moedas/vento (embaixo à direita ficava atrás do minimapa)
            help = Pv.CartaoEm(root, "help", new Vector2(1f, 1f), new Vector2(-16, -64), new Vector2(436, 470), null, 22f, 6f);
            var ht = Pv.Texto(help, "t",
                "<b>Controles</b> (H mostra/esconde)\n\n" +
                "<b>Explorar</b>\nW A S D andar · Shift correr · Espaço pular · C rolar\nE interagir / subir na bike ou no skate · F descer deles · " + Entrada.NomeTeclaInventario + " bag · clique esq. socos (jab, direto, gancho, uppercut) · clique dir. chutes (circular, teep, joelhada) · G soco · B chute\nF soltar a pipa · V 1ª/3ª pessoa · roda zoom\nM mapa: clique para marcar pontos e montar uma rota\nSegundo pulo ou queda do alto: plana com a pipa (W A S D guiam)\nNadando: clique esq. mergulha · W nada para onde a câmera olha · Espaço sobe\nEscada de agarrar: W sobe · Shift sobe rápido · Bike: Shift sprint\n1–9 gestos: acenar, conversar, comemorar, frustrado, olhar em volta, dar de ombros, cumprimentar, espreguiçar, indicar\n\n" +
                "<b>Empinando</b>\nA pipa se segura sozinha no céu · segure o clique esq. e mova o mouse para o lado: ela vai para lá (e baixa para cortar) · clique dir. dá linha · Z recolhe linha\nW A S D (ou setas) giram a câmera · segure Espaço para recolher (soltou, para) · toques rápidos no Espaço puxam a linha com as mãos (corte)\nLinha frouxa: a pipa gira. Puxe quando o bico apontar para onde você quer ir.\n\n" +
                "<b>Manobras</b> (de bike, de skate ou empinando)\n" + Entrada.LetrasVagas() + " fazem a manobra da vaga (círculos em volta do minimapa) · vaga vazia: a tecla abre a lista para pôr uma · trocar: abra o inventário (" + Entrada.NomeTeclaInventario + ") · com \"E  ação\" na tela, o E faz a ação\n\n" +   // 20/10/2026: eram 1–4 e o Tab; 22/11/2026: Q E R T (eram J I K L)
               
                "<b>Controle</b>\nAnalógico esq. anda · dir. gira a câmera · A pular · X pipa · Y câmera · RT puxar · LT dar linha · analógico esq. vira o bico · View mapa",
                13, Pv.Tinta, TextAnchor.UpperLeft);
            ht.fontStyle = FontStyle.Normal;
            UIUtil.Esticar(ht.rectTransform, 14);
            // 08/12/2026 (pente fino de design): 34 linhas a 13 (≈508 un.) numa caixa de 442 — o fim ("Controle") vazava por baixo do
            // cartão, em cima do minimapa: a letra desce até 11 para caber; e o cartão (H) fica por cima do relógio e da placa da rua
            // (Canvas próprios de ordem 11, que cobriam o canto de cima à direita da ajuda e o começo das linhas de "Explorar")
            Pv.Caber(ht, 11, 13);
            cvAjuda = help.gameObject.AddComponent<Canvas>();
            cvAjuda.overrideSorting = true; cvAjuda.sortingOrder = 12;
            help.gameObject.SetActive(false); // H mostra (a tela começa limpa)

            // missão atual (alto, no meio): sobretítulo laranja + texto na Lilita
            // 16/10/2026 (Eduardo): a missão aparece embaixo, por 5 s, quando começa (logo acima da caixa de diálogo, que vai até 208)
            objetivoRt = Pv.CartaoEm(root, "objetivo", new Vector2(0.5f, 0f), new Vector2(0, 216), new Vector2(560, 62), null, 20f, 5f);
            var ot = Pv.Sobretitulo(objetivoRt, "Missão atual", Pv.Laranja);
            ot.alignment = TextAnchor.MiddleCenter;
            UIUtil.Ancorar(ot.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -7), new Vector2(520, 16));
            objetivoTxt = Pv.Texto(objetivoRt, "t", "", 19, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(objetivoTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 6), new Vector2(536, 32));
            objetivoTxt.resizeTextForBestFit = true; objetivoTxt.resizeTextMinSize = 12; objetivoTxt.resizeTextMaxSize = 19;
            objetivoRt.gameObject.SetActive(false);
            // dica da missão: faixa creme logo abaixo
            dicaRt = Pv.CartaoEm(root, "dica", new Vector2(0.5f, 0f), new Vector2(0, 116), new Vector2(580, 34), Pv.Creme, 17f, 3f);   // embaixo (16/10/2026)
            dicaTxt = Pv.Texto(dicaRt, "t", "", 13, Pv.Tinta, TextAnchor.MiddleCenter);
            UIUtil.Esticar(dicaTxt.rectTransform, 8);
            dicaRt.gameObject.SetActive(false);
            // aviso de tecla ("E entrar..."): pílula escura embaixo
            promptRt = Pv.PilulaTinta(root, "prompt", new Vector2(0.5f, 0f), new Vector2(0, 72), new Vector2(340, 34), out promptTxt, 15);
            promptRt.gameObject.SetActive(false);
            ConstruirStatus(root);
            ConfigurarToque(root);
        }

        /// <summary>Segundos que o cartão da missão fica na tela quando aparece (16/10/2026: 5 s, só no começo da missão).</summary>
        public const float OBJETIVO_S = 5f;
        float objetivoTimer;
        /// <summary>Objetivo atual (continua valendo mesmo com o cartão escondido).</summary>
        public string ObjetivoAtual => objetivoTxt.text;

        /// <summary>
        /// Objetivo da missão. Texto novo com <paramref name="mostrar"/> aparece embaixo por 5 s e some; "" esconde.
        /// O motor da campanha só mostra o primeiro objetivo de cada missão (o começo dela).
        /// </summary>
        public void Objetivo(string texto, bool mostrar = true)
        {
            bool novo = texto != objetivoTxt.text;
            objetivoTxt.text = texto;
            if (string.IsNullOrEmpty(texto)) { objetivoRt.gameObject.SetActive(false); objetivoTimer = 0f; return; }
            if (novo && mostrar) { objetivoRt.gameObject.SetActive(true); objetivoTimer = OBJETIVO_S; }
        }

        public void Dica(string texto)
        {
            dicaTxt.text = texto;
            dicaRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }

        public void Prompt(string texto)
        {
            // 29/10/2026 (item 2): no celular não há tecla E — o aviso aponta o botão Interagir do HUD de toque
            if (entrada != null && entrada.touchMode && texto != null && texto.StartsWith("E  ")) texto = "Interagir  " + texto.Substring(3);
            if (promptTxt.text != texto)
            {
                promptTxt.text = texto;
                // 16/10/2026: o texto não sai mais do cartão — largura pelo texto (máx. 620) e altura pelas linhas
                promptTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                float w = Mathf.Min(promptTxt.preferredWidth + 40f, 620f);
                promptTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                promptRt.sizeDelta = new Vector2(w, 34f);
                var g = promptTxt.cachedTextGeneratorForLayout;
                var cfg = promptTxt.GetGenerationSettings(new Vector2(w - 24f, 0f));
                float h = g.GetPreferredHeight(texto, cfg) / promptTxt.pixelsPerUnit;
                promptRt.sizeDelta = new Vector2(w, Mathf.Max(34f, h + 22f));   // folga em cima e embaixo
            }
            promptRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }

        /// <summary>Bordas do 9-slice das pílulas de moeda (px da imagem 4×): ícone à esquerda, ponta arredondada à direita.</summary>
        static readonly Vector4 BORDA_PILULA = new Vector4(175f, 0f, 80f, 0f);
        RectTransform coinRt;

        public void Moedas(int coins, int rubis)
        {
            coinValor.text = coins.ToString();
            rubiValor.text = rubis.ToString();
            // o número vem logo depois do rótulo, como na imagem; a pílula cresce junto (nunca menor que o desenho original)
            float xc = 42f + coinRotulo.preferredWidth + 16f;   // o mesmo respiro rótulo–número das duas pílulas
            var r = coinValor.rectTransform; r.anchoredPosition = new Vector2(xc, r.anchoredPosition.y);
            r.sizeDelta = new Vector2(coinValor.preferredWidth + 4f, r.sizeDelta.y);
            if (coinRt != null) coinRt.sizeDelta = new Vector2(Mathf.Max(176f, xc + coinValor.preferredWidth + 20f), coinRt.sizeDelta.y);
            float xr = 45f + rubiRotulo.preferredWidth + 22f;
            var q = rubiValor.rectTransform; q.anchoredPosition = new Vector2(xr, q.anchoredPosition.y);
            q.sizeDelta = new Vector2(rubiValor.preferredWidth + 4f, q.sizeDelta.y);
            if (rubiRt != null) rubiRt.sizeDelta = new Vector2(Mathf.Max(170f, xr + rubiValor.preferredWidth + 20f), rubiRt.sizeDelta.y);
        }

        /// <summary>Barra de vida (0..1): o verde encolhe da direita para a esquerda.</summary>
        public void Vida(float v)
        {
            float w = Mathf.Lerp(18f, VIDA_X1 - VIDA_X0, Mathf.Clamp01(v));
            vidaCheio.sizeDelta = new Vector2(w, vidaCheio.sizeDelta.y);
            vidaCheio.gameObject.SetActive(v > 0.001f);
        }

        /// <summary>Mostra/esconde o status (retrato, vida, Coin e Rubi).</summary>
        public void MostrarStatus(bool v) { if (statusRt.gameObject.activeSelf != v) statusRt.gameObject.SetActive(v); }

        static Font nunito700, nunito800;
        static Sprite SpriteHud(string nome, Vector4 borda = default)
        {
            var t = Resources.Load<Texture2D>("Hud/" + nome);
            if (t == null) { Debug.LogWarning($"[HUD] falta Resources/Hud/{nome}"); return null; }
            // desenhadas 4× maiores: 4 px por unidade do HUD × 100 (pixels por unidade de referência do Canvas) — senão a borda do
            // fatiado (barra de vida) fica 100× maior e o verde vira uma elipse
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 400f, 0, SpriteMeshType.FullRect, borda);
        }

        static Image ImagemHud(Transform pai, string nome, Sprite s, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(pai, false);
            var im = go.GetComponent<Image>(); im.sprite = s; im.raycastTarget = false;
            UIUtil.Ancorar(im.rectTransform, new Vector2(0f, 1f), pos, tam);
            return im;
        }

        static Text TextoHud(Transform pai, string nome, string texto, Font f, int tam, Vector2 pos, Vector2 caixa)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(pai, false);
            var t = go.GetComponent<Text>(); t.text = texto; t.font = f != null ? f : UIUtil.Fonte; t.fontSize = tam; t.color = Color.white;
            t.alignment = TextAnchor.MiddleLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
            UIUtil.Ancorar(t.rectTransform, new Vector2(0f, 1f), pos, caixa);
            return t;
        }

        /// <summary>
        /// Medidas da imagem do Eduardo (1600×900) × 0,8 = referência do HUD (1280×720): retrato 84×84 a 20/16 do canto;
        /// vida 260×36 ao lado; Réelo Coin 176×40 embaixo; Réelo Rubi 170×42 centrado no alto.
        /// </summary>
        void ConstruirStatus(Transform root)
        {
            nunito700 ??= Resources.Load<Font>("Fontes/Nunito-Bold");
            nunito800 ??= Resources.Load<Font>("Fontes/Nunito-ExtraBold");
            statusRt = UIUtil.Vazio(root, "status");
            UIUtil.Esticar(statusRt);
            // retrato: foto do avatar no miolo arredondado + moldura azul-marinho
            var mascara = ImagemHud(statusRt, "retrato", SpriteHud("hud_retrato_mascara"), new Vector2(25f, -21f), new Vector2(74f, 74f));
            mascara.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mascara.color = new Color(0.56f, 0.76f, 0.94f);   // céu atrás do avatar enquanto a foto não chega
            var rgo = new GameObject("foto", typeof(RectTransform), typeof(RawImage));
            rgo.transform.SetParent(mascara.transform, false);
            retrato = rgo.GetComponent<RawImage>(); retrato.raycastTarget = false; retrato.color = new Color(1, 1, 1, 0);
            UIUtil.Esticar(retrato.rectTransform);
            ImagemHud(statusRt, "moldura", SpriteHud("hud_retrato_moldura"), new Vector2(20f, -16f), new Vector2(84f, 84f));
            // vida
            var vida = ImagemHud(statusRt, "vida", SpriteHud("hud_vida"), new Vector2(111f, -21f), new Vector2(260f, 36f));
            var cheio = ImagemHud(vida.transform, "cheio", SpriteHud("hud_vida_cheio", new Vector4(36f, 0f, 36f, 0f)), new Vector2(VIDA_X0, -9f), new Vector2(VIDA_X1 - VIDA_X0, 18f));
            cheio.type = Image.Type.Sliced;
            vidaCheio = cheio.rectTransform;
            // Réelo Coin
            // fatiada: ícone (175 px) e ponta (80 px) intactos, só o miolo estica quando o número cresce (Moedas)
            var coin = ImagemHud(statusRt, "coin", SpriteHud("hud_coin", BORDA_PILULA), new Vector2(111f, -59f), new Vector2(176f, 40f));
            coin.type = Image.Type.Sliced; coinRt = coin.rectTransform;
            coinRotulo = TextoHud(coin.transform, "rotulo", "Réelo Coin", nunito700, 14, new Vector2(42f, -2f), new Vector2(90f, 40f));
            coinValor = TextoHud(coin.transform, "valor", "0", nunito800, 20, new Vector2(120f, -1f), new Vector2(60f, 40f));
            // Réelo Rubi (alto, no meio)
            var rubi = ImagemHud(statusRt, "rubi", SpriteHud("hud_rubi", BORDA_PILULA), Vector2.zero, new Vector2(170f, 42f));
            rubi.type = Image.Type.Sliced;
            UIUtil.Ancorar(rubi.rectTransform, new Vector2(0.5f, 1f), new Vector2(3f, -21f), new Vector2(170f, 42f));
            rubiRt = rubi.rectTransform;
            rubiRotulo = TextoHud(rubi.transform, "rotulo", "Réelo Rubi", nunito700, 14, new Vector2(45f, -2f), new Vector2(90f, 42f));
            rubiValor = TextoHud(rubi.transform, "valor", "0", nunito800, 20, new Vector2(140f, -1f), new Vector2(30f, 42f));
            Vida(1f);
        }



        /// <summary>08/12/2026 (pente fino de design): letra do painel "Sua pipa" (desenhado a 244 e mostrado a 168: 16 → 11 na tela).</summary>
        const int LETRA_PIPA = 16;

        void Linha(RectTransform painel, string rotulo, ref float y, out Text valor, out RectTransform fill, Color cor)
        {
            var r = Pv.Texto(painel, rotulo, rotulo, LETRA_PIPA, Pv.Mudo);
            UIUtil.Ancorar(r.rectTransform, new Vector2(0, 1), new Vector2(14, y), new Vector2(140, 20));
            valor = Pv.Texto(painel, rotulo + "V", "", LETRA_PIPA, Pv.Tinta, TextAnchor.MiddleRight);
            UIUtil.Ancorar(valor.rectTransform, new Vector2(1, 1), new Vector2(-14, y), new Vector2(120, 20));
            // 08/12/2026: com a letra 16 o "g" de "desgaste" ia a 2 un. da barra: a barra desce 2 (e o vão até o próximo rótulo sobe 2)
            y -= 24;
            var bar = Pv.Arredondado(painel, rotulo + "Bar", Pv.Trilho, 4f).rectTransform;
            UIUtil.Ancorar(bar, new Vector2(0, 1), new Vector2(14, y), new Vector2(216, 8));
            fill = Pv.Arredondado(bar, "fill", cor, 4f).rectTransform;
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(0, 1);
            fill.pivot = new Vector2(0, 0.5f);
            fill.anchoredPosition = Vector2.zero;
            fill.sizeDelta = new Vector2(0, 0);
            y -= 14;
        }

        public void AlternarAjuda() => help.gameObject.SetActive(!help.gameObject.activeSelf);

        public void Toast(string text, string kind = "neutro", float s = 2.2f)
        {
            toastText.text = text;
            // 16/10/2026: o cartão cresce com o texto (quebra em linhas até 640 de largura) — o texto nunca sai do retângulo
            toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = Mathf.Min(toastText.preferredWidth + 48f, 640f);
            toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var cfg = toastText.GetGenerationSettings(new Vector2(w - 32f, 0f));
            float h = toastText.cachedTextGeneratorForLayout.GetPreferredHeight(text, cfg) / toastText.pixelsPerUnit;
            toast.sizeDelta = new Vector2(w, Mathf.Max(56f, h + 24f));
            toastText.color = kind == "bom" ? Pv.VerdeTexto : kind == "ruim" ? Pv.Vermelho : Pv.Tinta;
            toast.gameObject.SetActive(true);
            toastTimer = s;
        }

        // ---------------- rodapé (16/10/2026, Eduardo): diálogo, perguntas, avisos, missão atual e títulos ficam embaixo, com a
        // base alinhada à parte de baixo do GPS (16 un. da borda), empilhados de baixo para cima — nada voando no meio da tela.
        // 11/11/2026: "dica_controle" (DicaControle: qual tecla corre etc.) entra na pilha logo acima da dica da pipa (hint)
        // 18/11/2026 (T12, Eduardo: "Essa legenda ai tem que ficar em baixo centralizado na horizontal com o gps e na vertical com
        // toda a tela"): a fala do Digo/personagens da história ("fala_canto", que ficava no alto à direita) também vai para o
        // rodapé, e o cartão de fala que abre a pilha (dialogo, fala_canto ou escolha_historia) fica com o CENTRO na altura do centro
        // do GPS (minimapa 168 a 16 da borda → 100) e no meio da largura da tela; o resto da pilha sobe por cima dele.
        static readonly string[] OrdemRodape = { "dialogo", "fala_canto", "escolha_historia", "prompt", "hint", DicaControle.NOME_CARTAO, "dica", "objetivo", "toast" };
        const int FALAS_RODAPE = 3;   // os três primeiros da ordem são cartões de fala
        readonly RectTransform[] rodape = new RectTransform[OrdemRodape.Length];
        const float BASE_RODAPE = 16f, VAO_RODAPE = 8f;
        /// <summary>Altura (unidades do Canvas, de baixo) do centro do GPS: minimapa de 168 a 16 da borda (GpsMapa.MINI_SIZE).</summary>
        public const float CENTRO_GPS_Y = 16f + 168f / 2f;

        /// <summary>Base do cartão de fala de altura <paramref name="altura"/> com o centro na altura do centro do GPS.</summary>
        public static float BaseFalaNoGps(float altura) => Mathf.Max(BASE_RODAPE, CENTRO_GPS_Y - altura * 0.5f);

        void LateUpdate()
        {
            // 08/12/2026 (pente fino de design): desligar o Canvas do HUD (menus, criação) não esconde o Canvas aninhado da ajuda
            if (cvAjuda != null && canvas != null && cvAjuda.enabled != canvas.enabled) cvAjuda.enabled = canvas.enabled;
            float y = BASE_RODAPE;
            for (int i = 0; i < OrdemRodape.Length; i++)
            {
                if (rodape[i] == null)
                {
                    GameObject go = null;   // só filhos diretos de um Canvas (outros objetos podem ter o mesmo nome)
                    foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (c.transform.Find(OrdemRodape[i]) is Transform t) { go = t.gameObject; break; }
                    if (go == null) continue;
                    rodape[i] = (RectTransform)go.transform;
                }
                var rt = rodape[i];
                if (!rt.gameObject.activeInHierarchy) continue;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
                if (i < FALAS_RODAPE && y == BASE_RODAPE) y = BaseFalaNoGps(rt.sizeDelta.y);   // fala: centro na linha do centro do GPS
                rt.anchoredPosition = new Vector2(0f, y);
                y += rt.sizeDelta.y + VAO_RODAPE;
            }
        }

        void Update()
        {
            if (objetivoTimer > 0f)
            {
                objetivoTimer -= Time.deltaTime;
                if (objetivoTimer <= 0f) objetivoRt.gameObject.SetActive(false);
            }
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f) toast.gameObject.SetActive(false);
            }
        }

        /// <summary>Esconde o cartão "Clique para jogar" (diálogo ou bag abertos).</summary>
        public bool EsconderInicio;

        public void Atualizar(Estado e)
        {
            start.gameObject.SetActive(e.showStart && !EsconderInicio);
            windArrow.localEulerAngles = new Vector3(0, 0, -e.windScreenAngle * Mathf.Rad2Deg);
            windText.text = $"Vento {e.windSpeed:F1} m/s";
            var k = e.kite;
            kitePanel.gameObject.SetActive(k.Active);
            if (k.Active)
            {
                lineText.text = $"{k.lineLength:F1} / {k.maxLine:F0} m";
                Largura(lineFill, k.lineLength / k.maxLine);
                tensionText.text = $"{k.tension:F1} N";
                Largura(tensionFill, Mathf.Min(k.tension, TENSAO_MAX) / TENSAO_MAX);
                heightText.text = $"{Mathf.Max(0f, k.AlturaAcimaDaMao()):F1} m";
                float wear = Mathf.Min(1f, k.lineWear);
                wearText.text = $"{Mathf.RoundToInt(wear * 100)}%";
                Largura(wearFill, wear);
                statusText.text = e.contact ? "Linhas cruzadas!" : Status(k);
                statusText.color = e.contact || k.state == EstadoPipa.Caida ? Pv.Vermelho : k.slack ? Pv.Laranja : Pv.VerdeTexto;
            }
            string hintS = "";
            // 11/11/2026 (Eduardo aprovou): a instrução "F  soltar a pipa" saiu daqui — agora é a dica "pipa_subir" do DicaControle,
            // ao olhar para o céu (JogoDicaPipaCeu.cs). Os avisos abaixo (bike, cortada, perdida, caída) continuam.
            if (!string.IsNullOrEmpty(e.dicaBike)) hintS = e.dicaBike;
            if (k.state == EstadoPipa.Cortada) hintS = "Sua pipa foi cortada! Veja onde ela cai…";
            if (k.state == EstadoPipa.Perdida) hintS = e.pickupNear ? "F  pegar a pipa" : "Sua pipa caiu por aí. Vá buscar!";
            if (k.state == EstadoPipa.Caida) hintS = "A pipa caiu! Clique esq. ou Z puxa para relançar · segure Espaço para recolher";
            hintText.text = hintS;
            hint.gameObject.SetActive(hintS != "");
            SetFlying(e.empinando);
        }

        static void Largura(RectTransform fill, float frac)
        {
            var pai = (RectTransform)fill.parent;
            fill.sizeDelta = new Vector2(Mathf.Clamp01(frac) * pai.rect.width, 0);
        }

        static string Status(Pipa k)
        {
            switch (k.state)
            {
                case EstadoPipa.Caida: return "Caída";
                case EstadoPipa.Recolhendo: return "Recolhendo…";
                default: return k.slack ? "Linha frouxa · girando" : "Linha esticada";
            }
        }

        // ------------------------------------------------------------ toque
        void ConfigurarToque(Transform root)
        {
            touchRoot = UIUtil.Vazio(root, "toque");
            UIUtil.Esticar(touchRoot);
            var area = touchRoot.gameObject.AddComponent<AreaToque>();
            area.hud = this;
            var img = touchRoot.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = true;

            stickBase = UIUtil.Imagem(touchRoot, "stick", UIUtil.Circulo(), new Color(1, 1, 1, 0.12f)).rectTransform;
            stickBase.sizeDelta = new Vector2(120, 120);
            stickBase.gameObject.SetActive(false);
            stickKnob = UIUtil.Imagem(stickBase, "knob", UIUtil.Circulo(), new Color(1, 1, 1, 0.5f)).rectTransform;
            stickKnob.sizeDelta = new Vector2(48, 48);

            var botoes = UIUtil.Vazio(touchRoot, "botoes");
            UIUtil.Ancorar(botoes, new Vector2(1f, 0f), new Vector2(-16, 16), new Vector2(200, 200));
            string[][] defs = { new[] { "pular", "Pular" }, new[] { "pipa", "Pipa" }, new[] { "interagir", "Interagir" }, new[] { "mapa", "Mapa" }, new[] { "camera", "Câmera" }, new[] { "inventario", "Bag" }, new[] { "puxar", "Puxar" }, new[] { "soltar", "Dar linha" } };
            for (int i = 0; i < defs.Length; i++)
            {
                var b = Pv.Botao(botoes, defs[i][0], defs[i][1], i >= 6 ? Pv.Laranja : Pv.Papel, () => { }, 88, 44, 16);
                var rt = (RectTransform)b.transform;
                UIUtil.Ancorar(rt, new Vector2(1, 0), new Vector2(-(i % 2) * 96, (i / 2) * 52), new Vector2(88, 44));
                rt.pivot = new Vector2(1, 0);
                var bt = b.gameObject.AddComponent<BotaoToque>();
                bt.nome = defs[i][0];
                bt.entrada = entrada;
                if (i >= 6) { kiteButtons.Add(b.gameObject); b.gameObject.SetActive(false); }
            }
            // 29/10/2026 (item 11): no celular não havia como abrir a pausa/Configurações (Esc é só teclado). Botão "Menu" em cima,
            // à esquerda do cartão do vento; o JogoDemo trata o toque "menu" como o Esc.
            var bm = Pv.Botao(touchRoot, "menu", "Menu", Pv.Papel, () => { }, 76, 38, 16);
            UIUtil.Ancorar((RectTransform)bm.transform, new Vector2(1, 1), new Vector2(-182, -16), new Vector2(76, 38));
            var btm = bm.gameObject.AddComponent<BotaoToque>(); btm.nome = "menu"; btm.entrada = entrada;
            touchRoot.gameObject.SetActive(entrada.touchMode);
        }

        public void SetFlying(bool flying)
        {
            if (flying == flyingUI) return;
            flyingUI = flying;
            foreach (var b in kiteButtons) b.SetActive(flying);
        }

        public void MostrarToque()
        {
            entrada.touchMode = true;
            entrada.SoltarMouse();
            touchRoot.gameObject.SetActive(true);
        }

        // arrasto do joystick / câmera
        int stickId = -1, lookId = -1;
        Vector2 stickOrigin, lookLast;

        public void ToqueInicio(PointerEventData e)
        {
            MostrarToque();
            if (e.position.x < Screen.width / 2f && stickId < 0)
            {
                stickId = e.pointerId;
                stickOrigin = e.position;
                stickBase.gameObject.SetActive(true);
                stickBase.position = e.position;
                stickKnob.anchoredPosition = Vector2.zero;
            }
            else if (lookId < 0)
            {
                lookId = e.pointerId;
                lookLast = e.position;
            }
        }

        public void ToqueMove(PointerEventData e)
        {
            if (e.pointerId == stickId)
            {
                const float R = 60f;
                var d = e.position - stickOrigin;
                float s = canvas.scaleFactor;
                d /= s;
                if (d.magnitude > R) d = d.normalized * R;
                entrada.toqueStick = new Vector2(d.x / R, d.y / R);
                stickKnob.anchoredPosition = d;
            }
            else if (e.pointerId == lookId)
            {
                var d = e.position - lookLast;
                entrada.toqueOlhar += new Vector2(d.x, -d.y);
                lookLast = e.position;
            }
        }

        public void ToqueFim(PointerEventData e)
        {
            if (e.pointerId == stickId)
            {
                stickId = -1;
                entrada.toqueStick = Vector2.zero;
                stickBase.gameObject.SetActive(false);
            }
            else if (e.pointerId == lookId) lookId = -1;
        }
    }

    /// <summary>Área livre da tela: metade esquerda = joystick, direita = câmera.</summary>
    public class AreaToque : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public HudUI hud;
        public void OnPointerDown(PointerEventData e) { if (e.pointerId >= 0 || Application.isMobilePlatform) hud.ToqueInicio(e); }
        public void OnDrag(PointerEventData e) { if (e.pointerId >= 0 || Application.isMobilePlatform) hud.ToqueMove(e); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId >= 0 || Application.isMobilePlatform) hud.ToqueFim(e); }
    }

    public class BotaoToque : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public string nome;
        public Entrada entrada;
        public void OnPointerDown(PointerEventData e) { entrada.toqueSegurando.Add(nome); entrada.toquePressionado.Add(nome); }
        public void OnPointerUp(PointerEventData e) { entrada.toqueSegurando.Remove(nome); }
    }

    /// <summary>Seta (triângulo) desenhada na interface.</summary>
    public class Seta : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float w = r.width, h = r.height;
            var c = r.center;
            vh.AddVert(new Vector3(c.x, c.y + h * 0.5f), color, Vector2.zero);
            vh.AddVert(new Vector3(c.x + w * 0.38f, c.y - h * 0.45f), color, Vector2.zero);
            vh.AddVert(new Vector3(c.x, c.y - h * 0.2f), color, Vector2.zero);
            vh.AddVert(new Vector3(c.x - w * 0.38f, c.y - h * 0.45f), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
