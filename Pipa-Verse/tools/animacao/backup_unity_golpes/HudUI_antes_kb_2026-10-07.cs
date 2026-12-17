using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Interface do jogo (Hud.ts): tela inicial, dica, painel da pipa (linha,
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
        Entrada entrada;
        RectTransform start, hint, kitePanel, help, toast;
        Text hintText, lineText, tensionText, heightText, wearText, statusText, windText, toastText;
        RectTransform lineFill, tensionFill, wearFill, windArrow;
        float toastTimer;
        RectTransform touchRoot, stickBase, stickKnob;
        RectTransform objetivoRt, dicaRt, promptRt, moedasRt;
        Text objetivoTxt, dicaTxt, promptTxt, moedasTxt;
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
            start = UIUtil.Painel(root, "start", new Color(0, 0, 0, 0.35f));
            UIUtil.Esticar(start);
            var card = UIUtil.Painel(start, "card", UIUtil.GlassStrong);
            UIUtil.Ancorar(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 150));
            var titulo = UIUtil.Texto(card, "titulo", "Pipa Verse · protótipo", 22, UIUtil.Fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(340, 34));
            var sub = UIUtil.Texto(card, "sub", "Clique para jogar", 16, UIUtil.Fg, TextAnchor.MiddleCenter);
            UIUtil.Ancorar(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(340, 30));
            var small = UIUtil.Texto(card, "small", "Esc solta o mouse · H mostra os controles", 12, UIUtil.Muted, TextAnchor.MiddleCenter);
            UIUtil.Ancorar(small.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(340, 24));

            // ---------------------------------------------------- dica
            hint = UIUtil.Painel(root, "hint", UIUtil.Glass);
            UIUtil.Ancorar(hint, new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(420, 34));
            hintText = UIUtil.Texto(hint, "t", "", 14, UIUtil.Fg, TextAnchor.MiddleCenter);
            UIUtil.Esticar(hintText.rectTransform, 6);

            // ---------------------------------------------------- painel da pipa
            kitePanel = UIUtil.Painel(root, "kite", UIUtil.Glass);
            UIUtil.Ancorar(kitePanel, new Vector2(0f, 1f), new Vector2(16, -16), new Vector2(230, 190));
            float y = -10;
            Linha(kitePanel, "Linha", ref y, out lineText, out lineFill, UIUtil.Accent);
            Linha(kitePanel, "Tensão", ref y, out tensionText, out tensionFill, UIUtil.KiteColor);
            var hRow = UIUtil.Texto(kitePanel, "altura", "Altura", 13, UIUtil.Muted);
            UIUtil.Ancorar(hRow.rectTransform, new Vector2(0, 1), new Vector2(12, y), new Vector2(100, 20));
            heightText = UIUtil.Texto(kitePanel, "alturaV", "", 13, UIUtil.Fg, TextAnchor.MiddleRight);
            UIUtil.Ancorar(heightText.rectTransform, new Vector2(1, 1), new Vector2(-12, y), new Vector2(120, 20));
            y -= 24;
            Linha(kitePanel, "Linha (desgaste)", ref y, out wearText, out wearFill, UIUtil.Bad);
            statusText = UIUtil.Texto(kitePanel, "status", "", 13, UIUtil.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIUtil.Ancorar(statusText.rectTransform, new Vector2(0, 1), new Vector2(12, y), new Vector2(210, 20));

            // ---------------------------------------------------- vento
            var wind = UIUtil.Painel(root, "wind", UIUtil.Glass);
            UIUtil.Ancorar(wind, new Vector2(1f, 1f), new Vector2(-16, -16), new Vector2(150, 34));
            windArrow = UIUtil.Vazio(wind, "seta");
            UIUtil.Ancorar(windArrow, new Vector2(0f, 0.5f), new Vector2(18, 0), new Vector2(18, 18));
            windArrow.pivot = new Vector2(0.5f, 0.5f);
            var setaGo = new GameObject("img", typeof(RectTransform));
            setaGo.transform.SetParent(windArrow, false);
            UIUtil.Esticar((RectTransform)setaGo.transform);
            var tri = setaGo.AddComponent<Seta>();
            tri.color = UIUtil.Accent;
            tri.raycastTarget = false;
            windText = UIUtil.Texto(wind, "t", "Vento", 13, UIUtil.Fg, TextAnchor.MiddleLeft);
            UIUtil.Ancorar(windText.rectTransform, new Vector2(0f, 0.5f), new Vector2(34, 0), new Vector2(110, 24));

            // ---------------------------------------------------- aviso
            toast = UIUtil.Painel(root, "toast", UIUtil.GlassStrong);
            UIUtil.Ancorar(toast, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(320, 56));
            toastText = UIUtil.Texto(toast, "t", "", 26, UIUtil.Fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIUtil.Esticar(toastText.rectTransform);
            toast.gameObject.SetActive(false);

            // ---------------------------------------------------- ajuda
            help = UIUtil.Painel(root, "help", UIUtil.Glass);
            // no alto, abaixo das moedas/vento: embaixo à direita ficava atrás do minimapa
            UIUtil.Ancorar(help, new Vector2(1f, 1f), new Vector2(-16, -60), new Vector2(420, 400));
            var ht = UIUtil.Texto(help, "t",
                "<b>Controles</b> (H mostra/esconde)\n\n" +
                "<b>Explorar</b>\nW A S D andar · Shift correr · Espaço pular · C rolar\nE interagir / montar na bike · I bag · clique esq. bater (soco, soco, chute) · G soco · B chute\nF soltar a pipa · V 1ª/3ª pessoa · roda zoom\nM mapa: clique para marcar pontos e montar uma rota\nSegundo pulo ou queda do alto: plana com a pipa (W A S D guiam)\nNadando: clique esq. mergulha · W nada para onde a câmera olha · Espaço sobe\n1–9 gestos: acenar, conversar, comemorar, frustrado, olhar em volta, dar de ombros, cumprimentar, espreguiçar, indicar\n\n" +
                "<b>Empinando</b>\nMouse para os lados vira o bico · clique esq. puxa a linha · clique dir. dá linha\nW A S D (ou setas) giram a câmera · F recolhe\nLinha frouxa: a pipa gira. Puxe quando o bico apontar para onde você quer ir.\n\n" +
                "<b>Teste</b>\nR voltar à entrada · T ir à Praça do Vento\n\n" +
                "<b>Controle</b>\nAnalógico esq. anda · dir. gira a câmera · A pular · X pipa · Y câmera · RT puxar · LT dar linha · analógico esq. vira o bico · View mapa",
                12, UIUtil.Fg, TextAnchor.UpperLeft);
            ht.supportRichText = true;
            UIUtil.Esticar(ht.rectTransform, 12);
            help.gameObject.SetActive(false); // H mostra (a tela começa limpa)

            // ---------------------------------------------------- objetivo, dica, prompt, moedas (demo)
            objetivoRt = UIUtil.Painel(root, "objetivo", UIUtil.Glass);
            UIUtil.Ancorar(objetivoRt, new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(520, 32));
            objetivoTxt = UIUtil.Texto(objetivoRt, "t", "", 14, UIUtil.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIUtil.Esticar(objetivoTxt.rectTransform, 6);
            objetivoRt.gameObject.SetActive(false);
            dicaRt = UIUtil.Painel(root, "dica", UIUtil.Glass);
            UIUtil.Ancorar(dicaRt, new Vector2(0.5f, 1f), new Vector2(0, -54), new Vector2(560, 30));
            dicaTxt = UIUtil.Texto(dicaRt, "t", "", 13, UIUtil.Fg, TextAnchor.MiddleCenter);
            UIUtil.Esticar(dicaTxt.rectTransform, 6);
            dicaRt.gameObject.SetActive(false);
            promptRt = UIUtil.Painel(root, "prompt", UIUtil.GlassStrong);
            UIUtil.Ancorar(promptRt, new Vector2(0.5f, 0f), new Vector2(0, 66), new Vector2(300, 30));
            promptTxt = UIUtil.Texto(promptRt, "t", "", 14, UIUtil.Fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIUtil.Esticar(promptTxt.rectTransform, 6);
            promptRt.gameObject.SetActive(false);
            moedasRt = UIUtil.Painel(root, "moedas", UIUtil.Glass);
            UIUtil.Ancorar(moedasRt, new Vector2(1f, 1f), new Vector2(-172, -16), new Vector2(230, 34));
            moedasTxt = UIUtil.Texto(moedasRt, "t", "", 13, UIUtil.Fg, TextAnchor.MiddleCenter);
            moedasTxt.supportRichText = true;
            UIUtil.Esticar(moedasTxt.rectTransform, 6);
            ConfigurarToque(root);
        }

        public void Objetivo(string texto)
        {
            objetivoTxt.text = texto;
            objetivoRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }

        public void Dica(string texto)
        {
            dicaTxt.text = texto;
            dicaRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }

        public void Prompt(string texto)
        {
            if (promptTxt.text != texto) promptTxt.text = texto;
            promptRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }

        public void Moedas(int reloCoin, int reloSafira)
        {
            moedasTxt.text = $"<color=#ffd166>●</color> {reloCoin} Relo Coin   <color=#7cf0ff>◆</color> {reloSafira} Safira";
        }



        void Linha(RectTransform painel, string rotulo, ref float y, out Text valor, out RectTransform fill, Color cor)
        {
            var r = UIUtil.Texto(painel, rotulo, rotulo, 13, UIUtil.Muted);
            UIUtil.Ancorar(r.rectTransform, new Vector2(0, 1), new Vector2(12, y), new Vector2(140, 20));
            valor = UIUtil.Texto(painel, rotulo + "V", "", 13, UIUtil.Fg, TextAnchor.MiddleRight);
            UIUtil.Ancorar(valor.rectTransform, new Vector2(1, 1), new Vector2(-12, y), new Vector2(120, 20));
            y -= 22;
            var bar = UIUtil.Painel(painel, rotulo + "Bar", new Color(1, 1, 1, 0.08f));
            UIUtil.Ancorar(bar, new Vector2(0, 1), new Vector2(12, y), new Vector2(206, 5));
            fill = UIUtil.Painel(bar, "fill", cor);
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
            toastText.color = kind == "bom" ? UIUtil.Good : kind == "ruim" ? UIUtil.Bad : UIUtil.Fg;
            toast.gameObject.SetActive(true);
            toastTimer = s;
        }

        void Update()
        {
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
                statusText.color = e.contact || k.state == EstadoPipa.Caida ? UIUtil.Bad : k.slack ? UIUtil.Accent : UIUtil.Good;
            }
            string hintS = "";
            if (!e.empinando && !k.InWorld && e.pipaLiberada) hintS = "F  soltar a pipa";
            if (!string.IsNullOrEmpty(e.dicaBike)) hintS = e.dicaBike;
            if (k.state == EstadoPipa.Cortada) hintS = "Sua pipa foi cortada! Veja onde ela cai…";
            if (k.state == EstadoPipa.Perdida) hintS = e.pickupNear ? "F  pegar a pipa" : "Sua pipa caiu por aí. Vá buscar!";
            if (k.state == EstadoPipa.Caida) hintS = "A pipa caiu! Clique esq. puxa para relançar · F recolhe";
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
                var b = UIUtil.Botao(botoes, defs[i][0], defs[i][1], () => { }, 88, 44);
                var rt = (RectTransform)b.transform;
                UIUtil.Ancorar(rt, new Vector2(1, 0), new Vector2(-(i % 2) * 96, (i / 2) * 52), new Vector2(88, 44));
                rt.pivot = new Vector2(1, 0);
                var bt = b.gameObject.AddComponent<BotaoToque>();
                bt.nome = defs[i][0];
                bt.entrada = entrada;
                if (i >= 6) { kiteButtons.Add(b.gameObject); b.gameObject.SetActive(false); }
            }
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
