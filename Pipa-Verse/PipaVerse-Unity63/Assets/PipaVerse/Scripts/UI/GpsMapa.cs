using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// GPS do jogador (GpsMap.ts): minimapa circular (gira com a câmera) e
    /// mapa completo com marcação de pontos para montar uma rota.
    /// 08/10/2026 (Eduardo: "coloque os ícones de todos os lugares que podemos ir no mapa, e quero que o mapa exiba a rota dos
    /// lugares marcados"): ícones de todos os lugares (cor pelo tipo), lista de lugares clicável (clique = rota até lá), nome do
    /// bairro sobre o mapa, nome do lugar sob o mouse, e a rota de verdade pelas ruas (<see cref="RotaRuas"/>) até cada ponto
    /// marcado — no mapa e no minimapa, com a distância que falta.
    /// </summary>
    public class GpsMapa : MonoBehaviour
    {
        public struct Estado
        {
            public Vector3 player;
            public float yaw;
            public Vector3? kite, rival;
        }

        public class Poi
        {
            public string id, nome;
            /// <summary>bairro, loja, lazer, ponto ou pessoa (define a cor do selo).</summary>
            public string tipo;
            public Vector3 pos;
        }

        /// <summary>Cor do selo pelo tipo do lugar.</summary>
        static Color CorTipo(string tipo)
        {
            switch (tipo)
            {
                case "bairro": return Pv.Roxo;
                case "loja": return Pv.Laranja;
                case "lazer": return Pv.Verde;
                case "pessoa": return Pv.Rosa;
                case "historia": return COR_HISTORIA;     // 18/10/2026: marcadores de missão estilo GTA (letra no círculo)
                case "secundaria": return Pv.Azul;
                default: return Pv.Azul;
            }
        }

        static readonly Color COR_HISTORIA = new Color(1f, 0.55f, 0.08f);
        /// <summary>Letra no círculo dos marcadores de missão (id do marcador → letra), como no GTA.</summary>
        readonly Dictionary<string, string> letras = new Dictionary<string, string>();
        /// <summary>Linhas só de texto no topo da lista (ex.: "Cortes no mundo aberto — 3/10").</summary>
        public readonly List<string> linhasMissoes = new List<string>();
        Transform painelLista;

        /// <summary>Nomes dos bairros escritos sobre o mapa (centro de cada bairro na cena, Unity x/z).</summary>
        static readonly (string nome, Vector2 c)[] Bairros = {
            ("Vila", new Vector2(-2f, -18f)), ("Arena Reelo", new Vector2(371f, -20f)), ("Centro Reelo", new Vector2(371f, 400f)),
            ("Laje Nova", new Vector2(-10f, 330f)), ("Parque Solto", new Vector2(778f, 420f)), ("Praça do Vento", new Vector2(771f, -40f)) };

        const float MINI_SIZE = 168f;
        /// <summary>
        /// 08/12/2026 (pente fino de design): centro do "N" a 14 un. da borda do minimapa (era 11: o disco de 16 ficava a ~1 un. do
        /// aro creme, que começa a ~82 un. do centro); agora sobra um vão de ~4 un.
        /// </summary>
        const float NORTE_DENTRO = 14f;
        const float MINI_PX_PER_M = 2.1f;
        const float REACH_DIST = 3.5f;
        /// <summary>Saiu mais que isso da rota: recalcula (m).</summary>
        const float FORA_DA_ROTA = 18f;

        public readonly List<Vector3> waypoints = new List<Vector3>();
        public bool open;
        public System.Action aoMudarRota;

        FotoAerea foto;
        List<Poi> pois;
        System.Func<float, float, float> alturaChao;
        Dictionary<string, Sprite> icones;
        Canvas canvas;

        RectTransform mini, miniRot, fullRoot, fullImg, fullMarks;
        Image aro;
        /// <summary>08/12/2026: canvas do mapa grande, acima do relógio e da placa de rua (ordem 11) e abaixo dos menus (30+).</summary>
        Canvas mapaCanvas;
        Image discoMini;
        Text dicaMapa, fecharMapa;
        bool toqueMapa;
        readonly Vector3[] cantos = new Vector3[4];

        // Pixels de tela, origem inferior esquerda. Inclui a distância mesmo sem rota,
        // para os comandos não mudarem de lugar quando surgir uma marcação.
        public Rect ReservaToque()
        {
            if (mini == null || aro == null || distRt == null) return default;
            var camera = CameraDoCanvas();
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            Incluir(mini);
            Incluir(aro.rectTransform);
            Incluir(distRt);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);

            void Incluir(RectTransform rt)
            {
                rt.GetWorldCorners(cantos);
                foreach (var canto in cantos)
                {
                    var p = RectTransformUtility.WorldToScreenPoint(camera, canto);
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
            }
        }

        const int ORDEM_MAPA = 13;   // 08/12/2026: 13 — a ajuda (H) do HudUI usa 12; com os dois abertos o mapa fica por cima, sem depender da hierarquia

        // 08/12/2026 (pente fino de design): desligar o Canvas do HUD (menus, criação) não esconde o Canvas aninhado do mapa
        void LateUpdate()
        {
            if (canvas == null) return;
            if (discoMini != null) discoMini.raycastTarget = canvas.enabled && Entrada.ModoToque;
            if (mapaCanvas != null && mapaCanvas.enabled != canvas.enabled)
            {
                mapaCanvas.enabled = canvas.enabled;
                mapaCanvas.GetComponent<GraphicRaycaster>().enabled = canvas.enabled;
            }
            if (open && toqueMapa != Entrada.ModoToque) AtualizarDicasMapa();
        }

        /// <summary>Mostra ou esconde o minimapa (dentro das lojas ele some).</summary>
        public void MostrarMini(bool v)
        {
            if (mini != null) mini.gameObject.SetActive(v);
            if (aro != null) aro.gameObject.SetActive(v);
            // 08/12/2026 (pente fino de design): a pílula da distância ("36 m") ficava sozinha no ar, sem o minimapa, por cima da
            // loja/do quarto; volta junto com ele (DesenharMini)
            if (!v && distRt != null) distRt.gameObject.SetActive(false);
        }
        RawImage miniImg, fullRaw;
        RectTransform miniMarks, miniPlayer, miniNorth;
        LinhaUI miniRota, fullRota, miniLinhaPipa, fullLinhaPipa;
        Text rotaInfo;
        // rota pelas ruas
        RotaRuas ruas;
        readonly List<Vector2> caminho = new List<Vector2>();
        bool rotaSuja;
        float proximaChecagem;
        int baseRota;
        LinhaUI miniRotaBorda, fullRotaBorda;
        RectTransform distRt, dicaPoi;
        Text distTxt, dicaPoiTxt;
        readonly List<Text> nomesBairros = new List<Text>();
        readonly List<RectTransform> miniPool = new List<RectTransform>();
        readonly List<RectTransform> fullPool = new List<RectTransform>();
        RectTransform cursorRt;
        Vector2 cursor = new Vector2(0.5f, 0.5f);
        bool cursorVisivel;
        Estado estado;
        int quadro;

        // ------------------------------------------------ zoom do mapa grande (21/10/2026, Eduardo: "Não tem como dar zoom no
        // mapa e eu preciso que dê pra dar zoom no mapa"). A foto (fullImg) cresce dentro da moldura (máscara) e anda com o
        // arrasto; ícones, nomes e rota são filhos dela com tamanho fixo em pixels, então só as POSIÇÕES escalam e os ícones
        // ficam do mesmo tamanho legível. Roda do mouse (centrada no cursor), teclas + e −, botões + e − no mapa, gatilhos
        // RT/LT do controle (centrados no cursor do controle) e analógico direito para mover.
        /// <summary>Zoom máximo: a foto tem 4096 px; a ~1060 px de largura na tela, 5× ainda fica perto da resolução dela.</summary>
        public const float ZOOM_MAX = 5f;
        public const float PASSO_RODA = 1.25f;   // cada clique da roda
        /// <summary>Mapa grande aberto (a luta não lê gatilhos/cliques enquanto isso: LT/RT aqui são zoom).</summary>
        public static bool MapaAberto { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarMapaAberto() => MapaAberto = false;   // Play sem recarregar domínio não herda o mapa aberto

        /// <summary>scrollDelta do evento de UI → cliques da roda (1 por clique), usando a escala do módulo de entrada.</summary>
        public static float CliquesDaRoda(float scrollY, BaseInputModule modulo)
        {
            if (modulo != null) return modulo.ConvertPointerEventScrollDeltaToTicks(new Vector2(0f, scrollY)).y;
            return Mathf.Abs(scrollY) >= 20f ? scrollY / 120f : scrollY;   // sem módulo: escala crua do Windows (120/clique)
        }
        const float VEL_ZOOM = 1.6f;             // tecla/gatilho segurado: e^(1,6·t) → ~5× por segundo
        float zoom = 1f;
        Vector2 desloc;                          // centro da foto em relação ao centro da moldura (unidades do canvas)
        RectTransform molduraRt;
        /// <summary>Zoom atual do mapa grande (1 = mapa inteiro).</summary>
        public float Zoom => zoom;

        public Vector3? Alvo => waypoints.Count > 0 ? waypoints[0] : (Vector3?)null;

        public void Configurar(Canvas canvas, FotoAerea foto, List<Poi> pois, System.Func<float, float, float> alturaChao, Dictionary<string, Sprite> icones)
        {
            this.canvas = canvas;
            this.foto = foto;
            this.pois = pois;
            this.alturaChao = alturaChao;
            this.icones = icones;
            // ícones dos lugares novos (08/10): Resources/IconesMapa/<id>.png (glifo branco), além dos da Vila que vêm do Jogo
            foreach (var t in Resources.LoadAll<Texture2D>("IconesMapa"))
                if (!icones.ContainsKey(t.name)) icones[t.name] = UIUtil.SpriteDe(t);
            var root = canvas.transform;

            // ------------------------------------------------ minimapa
            mini = UIUtil.Painel(root, "minimapa", Pv.Trilho);
            UIUtil.Ancorar(mini, new Vector2(1f, 0f), new Vector2(-16, 16), new Vector2(MINI_SIZE, MINI_SIZE));
            var maskImg = discoMini = mini.GetComponent<Image>();
            maskImg.raycastTarget = Entrada.ModoToque;
            mini.gameObject.AddComponent<CliqueMinimapa>().gps = this;
            maskImg.sprite = UIUtil.Circulo();
            mini.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            miniRot = UIUtil.Vazio(mini, "giro");
            UIUtil.Ancorar(miniRot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MINI_SIZE, MINI_SIZE));
            var mi = new GameObject("foto", typeof(RectTransform), typeof(RawImage));
            mi.transform.SetParent(miniRot, false);
            miniImg = mi.GetComponent<RawImage>();
            miniImg.texture = foto.textura;
            miniImg.color = Color.white;
            miniImg.raycastTarget = false;
            float k = MINI_PX_PER_M / foto.escala;
            miniImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            miniImg.rectTransform.sizeDelta = new Vector2(foto.largura * k, foto.altura * k);
            miniRotaBorda = NovaLinha(miniRot, "rotaBorda", Pv.Tinta, 6f, 0f);
            miniRota = NovaLinha(miniRot, "rota", Pv.Laranja, 3.5f, 0f);
            miniLinhaPipa = NovaLinha(miniRot, "linhaPipa", new Color(UIUtil.KiteColor.r, UIUtil.KiteColor.g, UIUtil.KiteColor.b, 0.6f), 1f, 0f);
            miniMarks = UIUtil.Vazio(miniRot, "marcas");
            UIUtil.Ancorar(miniMarks, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var setaGo = new GameObject("jogador", typeof(RectTransform), typeof(CanvasRenderer));
            setaGo.transform.SetParent(mini, false);
            miniPlayer = (RectTransform)setaGo.transform;
            UIUtil.Ancorar(miniPlayer, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
            var seta = setaGo.AddComponent<Seta>();
            seta.color = Color.white;
            seta.raycastTarget = false;
            // aro liso por cima da borda do recorte (a máscara de stencil é serrilhada por natureza)
            // (fora da hierarquia mascarada, logo depois dela, com a mesma âncora)
            // visual Pipaverso (08/10): aro de papel creme, mais grosso, como a borda dos cartões
            aro = UIUtil.Imagem(mini.parent, "minimapa_aro", UIUtil.Anel(), Pv.Papel);
            UIUtil.Ancorar(aro.rectTransform, new Vector2(1f, 0f), new Vector2(-16 + 5, 16 - 5), new Vector2(MINI_SIZE + 10, MINI_SIZE + 10));
            aro.transform.SetSiblingIndex(mini.GetSiblingIndex() + 1);
            aro.raycastTarget = false;
            var n = UIUtil.Imagem(mini, "norte", UIUtil.Circulo(), Pv.Tinta);
            miniNorth = n.rectTransform;
            UIUtil.Ancorar(miniNorth, new Vector2(0.5f, 0.5f), new Vector2(0, MINI_SIZE / 2 - NORTE_DENTRO), new Vector2(16, 16));
            var nt = Pv.Texto(miniNorth, "N", "N", 11, Pv.Papel, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(nt.rectTransform);

            // ------------------------------------------------ mapa completo
            fullRoot = UIUtil.Painel(root, "mapa", new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.55f));
            UIUtil.Esticar(fullRoot);
            fullRoot.GetComponent<Image>().raycastTarget = true;
            // 08/12/2026 (pente fino de design): o relógio (CicloDiaNoite) e a placa de rua (PlacaRua) são canvas próprios na ordem 11,
            // acima do HUD (10): o cartão do relógio ficava POR CIMA do botão "Fechar (M)" do mapa aberto. O mapa ganha um canvas
            // filho na ordem 12 (os menus, 30+, continuam por cima) com o próprio GraphicRaycaster para os cliques
            mapaCanvas = fullRoot.gameObject.AddComponent<Canvas>();
            mapaCanvas.overrideSorting = true; mapaCanvas.sortingOrder = ORDEM_MAPA;
            fullRoot.gameObject.AddComponent<GraphicRaycaster>();
            var panel = Pv.Cartao(fullRoot, "painel", null, 28f, 8f);
            UIUtil.Esticar(panel, 40);
            var titulo = Pv.Texto(panel, "titulo", "Reelo City", 28, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0, 1), new Vector2(22, -8), new Vector2(300, 36));
            toqueMapa = Entrada.ModoToque;
            var dica = dicaMapa = Pv.Texto(panel, "dica", DicaMapa(), 13, Pv.Mudo);
            UIUtil.Ancorar(dica.rectTransform, new Vector2(0, 1), new Vector2(22, -42), new Vector2(700, 20));
            // 08/12/2026 (pente fino de design): vãos entre os botões eram 6 / 12 / 10 (− + | Limpar | Fechar); agora 8 no par − + e 12 entre os grupos
            var bMenos = Pv.Botao(panel, "zoomMenos", "−", Pv.Papel, () => ZoomNoCentro(1f / PASSO_RODA), 44, 38, 22);
            UIUtil.Ancorar((RectTransform)bMenos.transform, new Vector2(1, 1), new Vector2(-376, -14), new Vector2(44, 38));
            var bMais = Pv.Botao(panel, "zoomMais", "+", Pv.Papel, () => ZoomNoCentro(PASSO_RODA), 44, 38, 22);
            UIUtil.Ancorar((RectTransform)bMais.transform, new Vector2(1, 1), new Vector2(-324, -14), new Vector2(44, 38));
            var bl = Pv.Botao(panel, "limpar", "Limpar rota", Pv.Papel, Limpar, 140, 38, 16);
            UIUtil.Ancorar((RectTransform)bl.transform, new Vector2(1, 1), new Vector2(-172, -14), new Vector2(140, 38));
            var bf = Pv.Botao(panel, "fechar", toqueMapa ? "Fechar" : "Fechar (M)", Pv.Laranja, () => Abrir(false), 140, 38, 16);
            fecharMapa = bf.GetComponentInChildren<Text>();
            UIUtil.Ancorar((RectTransform)bf.transform, new Vector2(1, 1), new Vector2(-20, -14), new Vector2(140, 38));
            var wrap = UIUtil.Vazio(panel, "wrap");
            wrap.anchorMin = new Vector2(0, 0);
            wrap.anchorMax = new Vector2(1, 1);
            wrap.offsetMin = new Vector2(262, 42);
            wrap.offsetMax = new Vector2(-20, -70);
            // moldura de cantos redondos (máscara) com a proporção da foto; a foto e as marcas ficam dentro dela
            var moldura = Pv.Arredondado(wrap, "moldura", Color.white, 18f);
            moldura.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var arf = moldura.gameObject.AddComponent<AspectRatioFitter>();
            UIUtil.Esticar(moldura.rectTransform);
            molduraRt = moldura.rectTransform;
            var fi = new GameObject("foto", typeof(RectTransform), typeof(RawImage));
            fi.transform.SetParent(moldura.rectTransform, false);
            fullRaw = fi.GetComponent<RawImage>();
            fullRaw.texture = foto.textura;
            fullRaw.color = Color.white;
            fullImg = fullRaw.rectTransform;
            UIUtil.Esticar(fullImg);
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = (float)foto.largura / foto.altura;
            var clique = fi.AddComponent<CliqueMapa>();
            clique.gps = this;
            fullRotaBorda = NovaLinha(fullImg, "rotaBorda", Pv.Tinta, 7f, 0f);
            fullRota = NovaLinha(fullImg, "rota", Pv.Laranja, 4f, 0f);
            fullLinhaPipa = NovaLinha(fullImg, "linhaPipa", new Color(UIUtil.KiteColor.r, UIUtil.KiteColor.g, UIUtil.KiteColor.b, 0.7f), 1f, 0f);
            fullMarks = UIUtil.Vazio(fullImg, "marcas");
            UIUtil.Esticar(fullMarks);
            cursorRt = UIUtil.Imagem(fullImg, "cursor", UIUtil.Circulo(), new Color(1, 1, 1, 0.9f)).rectTransform;
            cursorRt.sizeDelta = new Vector2(10, 10);
            cursorRt.gameObject.SetActive(false);
            rotaInfo = Pv.Texto(panel, "rota", "Nenhum ponto marcado", 13, Pv.Tinta);
            UIUtil.Ancorar(rotaInfo.rectTransform, new Vector2(0, 0), new Vector2(22, 11), new Vector2(360, 22));
            // 08/12/2026 (pente fino de design): "Rota até Missão de boas-vindas · leve a encomenda…: 1,2 km · 2 pontos" (≈ 590 un.)
            // quebrava em 2 linhas nos 360 e subia para cima do mapa; agora vai até a legenda (que reserva 400 + 16 de vão) e, se
            // ainda faltar, a letra desce até 11 em até 2 linhas, no mesmo centro da legenda
            var ri = rotaInfo.rectTransform; ri.anchorMax = new Vector2(1, 0);
            ri.offsetMin = new Vector2(22, 7); ri.offsetMax = new Vector2(-(22 + 400 + 16), 37);
            Pv.Caber(rotaInfo, 11);
            var legenda = Pv.Texto(panel, "legenda", "● você   ● sua pipa   ● rival   ● rota", 13, Pv.Mudo, TextAnchor.MiddleRight);
            legenda.text = $"seta branca = você   <color=#7cf0ff>●</color> sua pipa   <color=#ff7b8a>●</color> rival   <color=#ff9d45>●</color> rota";
            UIUtil.Ancorar(legenda.rectTransform, new Vector2(1, 0), new Vector2(-22, 11), new Vector2(400, 22));
            painelLista = panel;
            MontarLista(panel);
            foreach (var b in Bairros)
            {
                var t = Pv.Texto(fullImg, "bairro_" + b.nome, b.nome.ToUpperInvariant(), 15, Pv.Tinta, TextAnchor.MiddleCenter, true);
                t.rectTransform.sizeDelta = new Vector2(220, 24);
                var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.9f); o.effectDistance = new Vector2(2, -2);
                nomesBairros.Add(t);
            }            dicaPoi = Pv.PilulaTinta(fullImg, "dicaLugar", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 28), out dicaPoiTxt, 13);
            dicaPoi.gameObject.SetActive(false);
            fullRoot.gameObject.SetActive(false);

            // distância até o próximo ponto, logo acima do minimapa
            distRt = Pv.PilulaTinta(root, "distanciaRota", new Vector2(1f, 0f), new Vector2(-16 - (MINI_SIZE - 150f) / 2f, 16 + MINI_SIZE + 12), new Vector2(150, 28), out distTxt, 14);
            distRt.gameObject.SetActive(false);
            ruas = new RotaRuas();
        }

        static LinhaUI NovaLinha(Transform parent, string nome, Color cor, float esp, float tracejado)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer));   // sem CanvasRenderer a linha não aparecia (Unity 6)
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LinhaUI>();
            l.color = cor;
            l.espessura = esp;
            l.tracejado = tracejado;
            l.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            return l;
        }

        string DicaMapa() => toqueMapa
            ? "Toque para marcar ou remover · arraste para mover · + / − para ampliar ou reduzir"
            : "Clique marca um ponto · clique no ponto remove · roda do mouse ou + / − = zoom · arraste para mover";

        void AtualizarDicasMapa()
        {
            toqueMapa = Entrada.ModoToque;
            dicaMapa.text = DicaMapa();
            fecharMapa.text = toqueMapa ? "Fechar" : "Fechar (M)";
            RefazerLista();
        }

        public void Abrir(bool v)
        {
            if (v == open) return;
            if (v && toqueMapa != Entrada.ModoToque) AtualizarDicasMapa();
            open = v;
            MapaAberto = v;
            fullRoot.gameObject.SetActive(v);
            if (v && mapaCanvas != null) { mapaCanvas.overrideSorting = true; mapaCanvas.sortingOrder = ORDEM_MAPA; }   // 08/12/2026: reaplica ao ligar
            // 08/12/2026 (pente fino de design): a pílula da distância nasce depois do mapa no HUD e ficava por cima dele, saindo pela
            // borda direita do painel (com o canvas do mapa, sobraria a ponta dela sob o véu); com o mapa aberto ela some — o
            // DesenharMini liga de novo quando o mapa fecha
            if (v && distRt != null) distRt.gameObject.SetActive(false);
            if (v && zoom > 1.001f) CentrarEm(estado.player);   // com zoom, abre olhando para o jogador
            if (v) DesenharCompleto();
        }

        // ------------------------------------------------------------ zoom
        /// <summary>Tamanho da moldura (mapa inteiro no zoom 1), em unidades do canvas.</summary>
        Vector2 Base => molduraRt != null ? molduraRt.rect.size : Vector2.zero;

        /// <summary>
        /// Zoom multiplicado por <paramref name="fator"/> mantendo parado o ponto <paramref name="p"/> (local à moldura, a partir
        /// do centro dela): o que está sob o cursor continua sob o cursor.
        /// </summary>
        public void ZoomNoPonto(float fator, Vector2 p)
        {
            float novo = Mathf.Clamp(zoom * fator, 1f, ZOOM_MAX);
            if (Mathf.Approximately(novo, zoom)) return;
            var u = (p - desloc) / zoom;          // ponto da foto sob p, na escala do zoom 1
            desloc = p - u * novo;
            zoom = novo;
            AplicarZoom();
        }

        /// <summary>Zoom no meio da área visível (botões + e −).</summary>
        public void ZoomNoCentro(float fator) => ZoomNoPonto(fator, Vector2.zero);

        /// <summary>Zoom contínuo (tecla + / − ou gatilho segurado): sentido +1 aproxima, −1 afasta, durante dt segundos.</summary>
        public void ZoomContinuo(float sentido, float dt)
        {
            if (sentido == 0f || dt <= 0f) return;
            ZoomNoPonto(Mathf.Exp(sentido * VEL_ZOOM * dt), PontoDoZoom());
        }

        /// <summary>Move a foto (arrasto/analógico), em unidades do canvas.</summary>
        public void Arrastar(Vector2 delta)
        {
            if (delta == Vector2.zero) return;
            desloc += delta;
            AplicarZoom();
        }

        /// <summary>Centraliza a vista num ponto do mundo (respeitando os limites).</summary>
        public void CentrarEm(Vector3 mundo)
        {
            if (foto == null) return;
            var b = Base; var px = foto.ParaPixel(mundo);
            var u = new Vector2((px.x / foto.largura - 0.5f) * b.x, (0.5f - px.y / foto.altura) * b.y);
            desloc = -u * zoom;
            AplicarZoom();
        }

        /// <summary>Ponto (local à moldura, a partir do centro) onde o zoom contínuo se apoia: mouse sobre o mapa, cursor do controle ou o meio.</summary>
        Vector2 PontoDoZoom()
        {
            if (molduraRt == null) return Vector2.zero;
            var r = molduraRt.rect;
            if (cursorVisivel)
            {
                var b = Base;
                var c = new Vector2((cursor.x - 0.5f) * b.x, (0.5f - cursor.y) * b.y) * zoom + desloc;
                if (Mathf.Abs(c.x) <= r.width / 2f && Mathf.Abs(c.y) <= r.height / 2f) return c;
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(molduraRt, mouse.position.ReadValue(), CameraDoCanvas(), out var lp))
            {
                lp -= r.center;
                if (Mathf.Abs(lp.x) <= r.width / 2f && Mathf.Abs(lp.y) <= r.height / 2f) return lp;
            }
            return Vector2.zero;
        }

        /// <summary>Câmera para converter ponto da tela em ponto da UI (null no HUD de sobreposição).</summary>
        public Camera CameraDoCanvas() => canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        /// <summary>Ponto da tela → ponto local à moldura (a partir do centro). Falso se não deu para converter.</summary>
        public bool TelaParaMoldura(Vector2 tela, out Vector2 p)
        {
            p = Vector2.zero;
            if (molduraRt == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(molduraRt, tela, CameraDoCanvas(), out p)) return false;
            p -= molduraRt.rect.center;
            return true;
        }

        /// <summary>Aplica zoom e deslocamento à foto, com limite: a foto sempre cobre a moldura inteira (nunca sai do mapa).</summary>
        void AplicarZoom()
        {
            if (fullImg == null) return;
            var b = Base;
            zoom = Mathf.Clamp(zoom, 1f, ZOOM_MAX);
            float lx = b.x * (zoom - 1f) / 2f, ly = b.y * (zoom - 1f) / 2f;
            desloc = new Vector2(Mathf.Clamp(desloc.x, -lx, lx), Mathf.Clamp(desloc.y, -ly, ly));
            // fullImg continua esticada na moldura: sizeDelta = o que passa do tamanho dela
            fullImg.sizeDelta = b * (zoom - 1f);
            fullImg.anchoredPosition = desloc;
        }

        /// <summary>Teclado (+ / −) e controle (RT/LT = zoom, analógico direito = mover) com o mapa aberto.</summary>
        void EntradaZoom()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float sentido = 0f;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed) sentido += 1f;
                if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed) sentido -= 1f;
            }
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                sentido += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                var rs = pad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.04f) Arrastar(-rs * 700f * dt);
            }
            if (Mathf.Abs(sentido) > 0.05f) ZoomContinuo(Mathf.Clamp(sentido, -1f, 1f), dt);
        }

        public void Alternar() => Abrir(!open);

        /// <summary>Lista dos lugares (esquerda do mapa completo): clique = rota até lá (troca a rota marcada).</summary>
        void MontarLista(Transform panel)
        {
            var caixa = Pv.Arredondado(panel, "lugares", Color.white, 18f).rectTransform;
            caixa.anchorMin = new Vector2(0, 0); caixa.anchorMax = new Vector2(0, 1); caixa.pivot = new Vector2(0, 1);
            caixa.offsetMin = new Vector2(20, 42); caixa.offsetMax = new Vector2(250, -70);
            // 08/12/2026 (pente fino de design): Pv.Mudo (o Rotulo claro sobre o branco ficava apagado); alinhado à borda dos selos da
            // lista (12 un.); numa linha só — o texto espaçado (≈ 212 un.) não cabia nos 210 e o "R" de "IR" caía para a linha de baixo
            var tit = Pv.Sobretitulo(caixa, toqueMapa ? "Lugares · toque para ir" : "Lugares · clique para ir", Pv.Mudo);
            UIUtil.Ancorar(tit.rectTransform, new Vector2(0, 1), new Vector2(12, -8), new Vector2(212, 18));
            tit.horizontalOverflow = HorizontalWrapMode.Overflow;
            var vp = UIUtil.Vazio(caixa, "rolagem");
            vp.anchorMin = Vector2.zero; vp.anchorMax = Vector2.one; vp.offsetMin = new Vector2(6, 8); vp.offsetMax = new Vector2(-6, -30);
            var fundo = vp.gameObject.AddComponent<Image>(); fundo.color = new Color(0, 0, 0, 0); fundo.raycastTarget = true;
            vp.gameObject.AddComponent<RectMask2D>();
            var conteudo = UIUtil.Vazio(vp, "conteudo");
            conteudo.anchorMin = new Vector2(0, 1); conteudo.anchorMax = new Vector2(1, 1); conteudo.pivot = new Vector2(0.5f, 1);
            var sr = vp.gameObject.AddComponent<ScrollRect>();
            sr.content = conteudo; sr.viewport = vp; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
            string[] ordem = { "historia", "secundaria", "bairro", "loja", "lazer", "ponto", "pessoa" };
            float y = 0f;
            foreach (var linhaTxt in linhasMissoes)   // objetivo sem lugar (10 cortes do dia): só texto
            {
                var lt = Pv.Texto(conteudo, "missao_texto", linhaTxt, 13, Pv.Tinta);
                var lr = lt.rectTransform; lr.anchorMin = new Vector2(0, 1); lr.anchorMax = new Vector2(1, 1); lr.pivot = new Vector2(0.5f, 1);
                // 08/12/2026 (pente fino de design): linha longa ("Missão de boas-vindas — leve a encomenda para a Dona Cida", "Ajuda à
                // Dona Cida — 3/7 · …") quebrava em 3 linhas numa caixa de 2 e passava por cima da de baixo (o melhor-encaixe não
                // olha a altura): a linha cresce com o texto. Começa em 6, a mesma borda dos selos e do título (era 10)
                float hl = Mathf.Max(30f, AlturaTexto(lt, 208f));   // largura 218 − 6 − 4
                lr.offsetMin = new Vector2(6, y - hl); lr.offsetMax = new Vector2(-4, y);
                y -= hl + 2f;
            }
            foreach (var tipo in ordem)
                foreach (var poi in pois)
                {
                    if ((poi.tipo ?? "ponto") != tipo || ocultos.Contains(poi.id)) continue;   // 03/11/2026: escondido não entra na lista
                    var alvo = poi;
                    var linha = Pv.Arredondado(conteudo, "lugar_" + poi.id, new Color(1, 1, 1, 0), 10f);
                    linha.raycastTarget = true;
                    var rt = linha.rectTransform; rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
                    rt.offsetMin = new Vector2(0, y - 34); rt.offsetMax = new Vector2(0, y);
                    var b = linha.gameObject.AddComponent<Button>();
                    b.targetGraphic = linha;
                    var cores = b.colors; cores.normalColor = new Color(1, 1, 1, 0); cores.highlightedColor = new Color(Pv.Creme.r, Pv.Creme.g, Pv.Creme.b, 1f);
                    cores.pressedColor = Pv.Amarelo; cores.selectedColor = new Color(1, 1, 1, 0); b.colors = cores;
                    b.onClick.AddListener(() => IrPara(alvo));
                    var bola = UIUtil.Imagem(rt, "selo", UIUtil.Circulo(), CorTipo(poi.tipo));
                    UIUtil.Ancorar(bola.rectTransform, new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(26, 26));
                    if (icones.TryGetValue(poi.id, out var sp))
                    {
                        var ic = UIUtil.Imagem(bola.rectTransform, "icone", sp, Color.white);
                        UIUtil.Esticar(ic.rectTransform, 5);
                    }
                    else if (letras.TryGetValue(poi.id, out var le))
                    {
                        var lt2 = Pv.Texto(bola.rectTransform, "letra", le, 14, Color.white, TextAnchor.MiddleCenter, true);
                        UIUtil.Esticar(lt2.rectTransform);
                    }
                    var t = Pv.Texto(rt, "nome", poi.nome, 13, Pv.Tinta);
                    // 08/12/2026 (pente fino de design): nome de 3 linhas ("Missão de boas-vindas · leve a encomenda para a Dona Cida",
                    // "Ajuda à Dona Cida · <tarefa>") vazava da linha de 34 e cobria o lugar de baixo: a linha cresce com o nome
                    // (1 ou 2 linhas continuam com 34 de altura e 36 de passo)
                    float hn = Mathf.Max(30f, AlturaTexto(t, 176f));
                    UIUtil.Ancorar(t.rectTransform, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(176, hn));
                    rt.offsetMin = new Vector2(0, y - (hn + 4f)); rt.offsetMax = new Vector2(0, y);
                    y -= hn + 6f;
                }
            conteudo.sizeDelta = new Vector2(0, -y);
        }

        /// <summary>08/12/2026 (pente fino de design): altura (un. do canvas) que o texto ocupa quebrado na largura dada.</summary>
        static float AlturaTexto(Text t, float largura)
        {
            var cfg = t.GetGenerationSettings(new Vector2(largura, 0f));
            return Mathf.Ceil(t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, cfg) / Mathf.Max(0.0001f, t.pixelsPerUnit));
        }

        /// <summary>
        /// Marcador que anda (16/10/2026: a bike do jogador aparece no mapa, Bíblia P1): cria na primeira vez e depois só move.
        /// O ícone vem de Resources/Icones/&lt;icone&gt; (branco, como os outros ícones do mapa).
        /// </summary>
        /// <param name="fixoNoAro">03/11/2026 (Eduardo: "como eu faço pra ir pra casa se não tem marca"): longe, o ícone fica preso
        /// na borda do minimapa apontando para o lugar, em vez de sumir.</param>
        /// <param name="ancorado">03/11/2026 (Eduardo: "a casa fica fugindo"): o ícone nunca é empurrado pelo Espalhar (nem pelos
        /// ícones vizinhos nem pela seta do jogador) — fica sempre no ponto exato; os outros ícones é que se afastam dele.</param>
        public void Marcador(string id, string nome, string tipo, Vector3 pos, string icone, bool fixoNoAro = false, bool ancorado = false)
        {
            if (pois == null) return;
            var p = pois.Find(x => x.id == id);
            if (p == null)
            {
                p = new Poi { id = id, nome = nome, tipo = tipo };
                pois.Add(p);
                if (fixoNoAro) sempreNoAro.Add(id);
                if (ancorado) ancorados.Add(id);
                RefazerLista();
                if (icones != null && !icones.ContainsKey(id))
                {
                    var t = Resources.Load<Texture2D>("Icones/" + icone);
                    if (t != null) icones[id] = UIUtil.SpriteDe(t);
                }
            }
            p.pos = pos;
        }

        /// <summary>Marcadores que nunca somem do minimapa (presos na borda quando longe).</summary>
        readonly HashSet<string> sempreNoAro = new HashSet<string>();
        /// <summary>03/11/2026: marcadores que o Espalhar nunca desloca (a casa do jogador).</summary>
        readonly HashSet<string> ancorados = new HashSet<string>();
        /// <summary>03/11/2026: marcadores que existem mas estão escondidos (bike montada/guardada, skate na mão): fora do minimapa, do mapa e da lista.</summary>
        readonly HashSet<string> ocultos = new HashSet<string>();

        /// <summary>
        /// 03/11/2026 (Eduardo: "não existe essas bicicletas aqui"): mostra/esconde um marcador sem apagá-lo. Escondido, ele some do
        /// minimapa, do mapa grande, da lista de lugares e do clique no mapa. Barato para chamar todo quadro (só refaz a lista se mudou).
        /// </summary>
        public void MostrarMarcador(string id, bool visivel)
        {
            bool mudou = visivel ? ocultos.Remove(id) : ocultos.Add(id);
            if (mudou) RefazerLista();
        }

        /// <summary>03/11/2026: liga/desliga o "preso no aro" de um marcador já criado (ex.: a bike largada longe, item 14b).</summary>
        public void FixarNoAro(string id, bool fixo)
        {
            if (fixo) sempreNoAro.Add(id); else sempreNoAro.Remove(id);
        }

        /// <summary>
        /// 03/11/2026: troca o ícone de um marcador (o "Meu skate" nascia com o ícone da bike e parecia uma segunda bike no mapa).
        /// Procura Resources/Icones/&lt;icone&gt;; se não houver, usa um ícone já carregado com esse nome (Resources/IconesMapa).
        /// </summary>
        public void TrocarIcone(string id, string icone)
        {
            if (icones == null || string.IsNullOrEmpty(icone)) return;
            if (icones.TryGetValue(id, out var atual) && atual != null && atual.texture != null && atual.texture.name == icone) return;
            var t = Resources.Load<Texture2D>("Icones/" + icone);
            if (t != null) { icones[id] = UIUtil.SpriteDe(t); return; }
            if (icones.TryGetValue(icone, out var sp) && sp != null) icones[id] = sp;
        }

        /// <summary>
        /// 18/10/2026: marcador de missão (estilo GTA): círculo da cor do tipo ("historia" laranja, "secundaria" azul) com uma letra.
        /// Entra na lista do mapa (seção de missões, no topo). Chamar de novo só move/renomeia.
        /// </summary>
        public void MarcadorMissao(string id, string nome, string tipo, Vector3 pos, string letra)
        {
            if (pois == null) return;
            var p = pois.Find(x => x.id == id);
            bool novo = p == null;
            if (novo) { p = new Poi { id = id, nome = nome, tipo = tipo }; pois.Add(p); }
            bool mudou = novo || p.nome != nome || !letras.TryGetValue(id, out var l0) || l0 != letra;
            p.nome = nome; p.tipo = tipo; p.pos = pos; letras[id] = letra;
            if (mudou) RefazerLista();
        }

        /// <summary>Tira um marcador (missão feita); se a rota apontava para ele, a rota some.</summary>
        public void RemoverMarcador(string id)
        {
            if (pois == null) return;
            int n = pois.RemoveAll(x => x.id == id);
            letras.Remove(id);
            if (n > 0) RefazerLista();
        }

        /// <summary>Monta de novo a lista do mapa (marcadores entraram/saíram ou as linhas de missão mudaram).</summary>
        public void RefazerLista()
        {
            if (painelLista == null) return;
            var velha = painelLista.Find("lugares"); if (velha != null) DestroyImmediate(velha.gameObject);
            MontarLista(painelLista);
        }

        /// <summary>Rota até um lugar da lista (substitui os pontos marcados).</summary>
        public void IrPara(Poi poi)
        {
            waypoints.Clear();
            waypoints.Add(new Vector3(poi.pos.x, alturaChao(poi.pos.x, poi.pos.z), poi.pos.z));
            RotaMudou();
        }

        Poi PoiPerto(float x, float z, float raio)
        {
            Poi melhor = null; float md = raio;
            foreach (var p in pois) { if (ocultos.Contains(p.id)) continue; float d = new Vector2(p.pos.x - x, p.pos.z - z).magnitude; if (d < md) { md = d; melhor = p; } }
            return melhor;
        }

        public void Limpar()
        {
            seguindo = false;   // item 4 (29/10/2026)
            if (waypoints.Count == 0) return;
            waypoints.Clear();
            RotaMudou();
        }

        /// <summary>
        /// 21/10/2026 (bug do mandado: o feixe ia sozinho para cima dos telhados): marca UM ponto exato, com a altura dada, como
        /// destino único. O AlternarMundo põe o ponto na altura do raio de cima para baixo (AlturaChao = o PRIMEIRO colisor: telhado,
        /// laje, marquise, copa), então o feixe que seguia a pipa/o cão numa viela coberta subia para o telhado. Para alvo que se
        /// move (pipa caindo, cão correndo) use este.
        /// </summary>
        public void MarcarMundo(Vector3 p)
        {
            waypoints.Clear();
            waypoints.Add(p);
            RotaMudou();
        }

        // ---------------------------------------------------- alvo que anda (item 4 (29/10/2026): o cachorro do mandado)
        // Eduardo: "O cachorro pegou o mandado! Vai atrás dele!" — o jogador não sabia para onde ir. O alvo que anda aparece com
        // ícone próprio no minimapa (preso na borda do aro quando está longe, apontando a direção) e no mapa grande, a rota e o
        // feixe/rótulo do mundo apontam para ele ("Cachorro" + distância), e tudo some quando a perseguição termina.
        bool seguindo; string seguirNome, seguirIconeNome; Sprite seguirIcone; Vector3 seguirPos; float seguirEm, seguirRotaEm = -1f;
        /// <summary>Seguindo um alvo que anda (atualizado há menos de 1,5 s: corrotina parada por fora não deixa o ícone preso).</summary>
        bool SeguindoAgora => seguindo && Time.time - seguirEm < 1.5f;
        /// <summary>Texto do rótulo do mundo sobre o destino ("Rota", ou o nome do alvo que anda).</summary>
        public string RotuloDoAlvo => SeguindoAgora ? seguirNome : "Rota";

        /// <summary>
        /// Marca um alvo que anda (chamar todo quadro com a posição atual). O ícone (Resources/Icones/&lt;icone&gt;, colorido de
        /// IconesMapaCor/&lt;icone&gt;__historia) acompanha a posição exata; a rota pelas ruas e o feixe são refeitos a cada 0,2 s.
        /// </summary>
        public void Seguir(string nome, string icone, Vector3 pos)
        {
            if (seguirIconeNome != icone)
            {
                seguirIconeNome = icone;
                var t = Resources.Load<Texture2D>("Icones/" + icone);
                seguirIcone = t != null ? UIUtil.SpriteDe(t) : null;
            }
            bool novo = !seguindo || seguirNome != nome;
            seguindo = true; seguirNome = nome; seguirPos = pos; seguirEm = Time.time;
            if (novo || Time.time >= seguirRotaEm) { seguirRotaEm = Time.time + 0.2f; MarcarMundo(pos); }
        }

        /// <summary>Fim da perseguição: o ícone, a rota e o feixe somem.</summary>
        public void PararDeSeguir()
        {
            if (!seguindo) return;
            Limpar();
            if (alvoMini != null) alvoMini.gameObject.SetActive(false);
            if (alvoFull != null) alvoFull.gameObject.SetActive(false);
        }

        RectTransform alvoMini, alvoFull;

        /// <summary>Ícone do alvo que anda (cor da história) com anel pulsando; sempre o último filho = por cima de tudo.</summary>
        RectTransform AlvoMovel(ref RectTransform rt, Transform pai, float tam)
        {
            if (rt == null)
            {
                rt = UIUtil.Vazio(pai, "alvo_movel");
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                var anel = UIUtil.Imagem(rt, "anel", UIUtil.Anel(), COR_HISTORIA);
                UIUtil.Esticar(anel.rectTransform);
                var ico = UIUtil.Imagem(rt, "icone", null, Color.white);
                ico.preserveAspect = true;
                UIUtil.Esticar(ico.rectTransform);
            }
            rt.gameObject.SetActive(true);
            rt.SetAsLastSibling();
            rt.sizeDelta = new Vector2(tam, tam);
            var icone = rt.GetChild(1).GetComponent<Image>();
            var pronto = IconeColorido(seguirIcone, "historia");
            icone.sprite = pronto != null ? pronto : (seguirIcone != null ? seguirIcone : UIUtil.Circulo());
            icone.color = pronto != null ? Color.white : COR_HISTORIA;
            // anel abrindo e sumindo (0,9 Hz), como o anel do feixe no mundo
            float f = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f);
            rt.GetChild(0).localScale = Vector3.one * (1.15f + f * 0.9f);
            var c = COR_HISTORIA; c.a = 0.95f * (1f - f);
            rt.GetChild(0).GetComponent<Image>().color = c;
            return rt;
        }

        public void AlternarMundo(float x, float z)
        {
            int near = waypoints.FindIndex(w => new Vector2(w.x - x, w.z - z).magnitude < 5f);
            if (near >= 0) waypoints.RemoveAt(near);
            else waypoints.Add(new Vector3(x, alturaChao(x, z), z));
            RotaMudou();
        }

        /// <summary>Clique no mapa completo em frações 0..1 (origem no canto superior esquerdo).</summary>
        public void AlternarEm(float fx, float fy)
        {
            var w = foto.ParaMundo(fx * foto.largura, fy * foto.altura);
            // clicou em cima de um ícone (≈ 14 px): marca o lugar exato
            var perto = PoiPerto(w.x, w.y, 14f / foto.escala * foto.largura / Mathf.Max(1f, fullImg.rect.width));
            if (perto != null) { AlternarMundo(perto.pos.x, perto.pos.z); return; }
            AlternarMundo(w.x, w.y);
        }

        public void MoverCursor(float dx, float dy)
        {
            if (dx == 0f && dy == 0f) return;
            cursorVisivel = true;
            // com zoom o cursor anda a mesma velocidade na tela, e a vista acompanha quando ele chega na borda
            cursor.x = Mathf.Clamp01(cursor.x + dx / zoom);
            cursor.y = Mathf.Clamp01(cursor.y + dy / zoom);
            if (zoom > 1.001f && molduraRt != null)
            {
                var b = Base; var r = molduraRt.rect;
                var c = new Vector2((cursor.x - 0.5f) * b.x, (0.5f - cursor.y) * b.y) * zoom + desloc;
                float mx = r.width / 2f - 30f, my = r.height / 2f - 30f;
                var ajuste = new Vector2(c.x > mx ? mx - c.x : (c.x < -mx ? -mx - c.x : 0f), c.y > my ? my - c.y : (c.y < -my ? -my - c.y : 0f));
                Arrastar(ajuste);
            }
        }

        public void CursorConfirmar()
        {
            cursorVisivel = true;
            AlternarEm(cursor.x, cursor.y);
        }

        public void Atualizar(Estado s)
        {
            estado = s;
            var t = Alvo;
            if (t.HasValue && !SeguindoAgora && new Vector2(t.Value.x - s.player.x, t.Value.z - s.player.z).magnitude < REACH_DIST)   // item 4 (29/10/2026): alvo que anda não some ao chegar perto
            {
                waypoints.RemoveAt(0);
                RotaMudou();
            }
            if (rotaSuja || (waypoints.Count > 0 && Time.unscaledTime >= proximaChecagem && ForaDaRota(s.player)))
                RecalcularRota(s.player);
            if (open) EntradaZoom();
            if (!foto.pronta) return;
            quadro++;
            if (open) DesenharCompleto();
            else if (quadro % 2 == 0) DesenharMini();
        }

        void RotaMudou()
        {
            rotaSuja = true;
            if (waypoints.Count == 0) { caminho.Clear(); rotaInfo.text = "Nenhum ponto marcado"; distRt.gameObject.SetActive(false); }
            aoMudarRota?.Invoke();
        }

        /// <summary>Refaz o caminho pelas ruas: jogador → ponto 1 → ponto 2 …</summary>
        void RecalcularRota(Vector3 jogador)
        {
            rotaSuja = false;
            proximaChecagem = Time.unscaledTime + 0.6f;
            caminho.Clear();
            baseRota = 0;
            if (waypoints.Count == 0) return;
            var de = jogador;
            foreach (var w in waypoints) { ruas.Caminho(de, w, caminho); de = w; }
        }

        bool ForaDaRota(Vector3 jogador)
        {
            proximaChecagem = Time.unscaledTime + 0.6f;
            if (caminho.Count < 2) return true;
            var p = new Vector2(jogador.x, jogador.z);
            int fim = Mathf.Min(caminho.Count - 1, baseRota + 60);
            for (int i = baseRota; i < fim; i++) if (RotaRuas.DistSeg(p, caminho[i], caminho[i + 1]) < FORA_DA_ROTA) return false;
            return true;
        }

        /// <summary>
        /// Pedaço da rota que ainda falta: do ponto da rota mais perto do jogador até o fim (o que ficou para trás some).
        /// Devolve a distância que falta até o PRÓXIMO ponto marcado (m).
        /// </summary>
        float Restante(Vector3 jogador, List<Vector2> saida)
        {
            saida.Clear();
            if (caminho.Count < 2) return 0f;
            var p = new Vector2(jogador.x, jogador.z);
            // procura só para a frente do último trecho (rota longa: o jogador nunca "volta" para um trecho já passado)
            int mi = baseRota; float md = float.MaxValue;
            int lim = Mathf.Min(caminho.Count - 1, baseRota + 80);
            for (int i = baseRota; i < lim; i++) { float d = RotaRuas.DistSeg(p, caminho[i], caminho[i + 1]); if (d < md) { md = d; mi = i; } }
            baseRota = mi;
            saida.Add(p);
            for (int i = mi + 1; i < caminho.Count; i++) saida.Add(caminho[i]);
            // distância até o 1º ponto marcado: anda pela rota até o vértice mais perto dele
            var alvo = new Vector2(waypoints[0].x, waypoints[0].z);
            float dist = 0f;
            for (int i = 1; i < saida.Count; i++)
            {
                dist += Vector2.Distance(saida[i - 1], saida[i]);
                if ((saida[i] - alvo).sqrMagnitude < 1f) break;
            }
            return dist;
        }

        readonly List<Vector2> resto = new List<Vector2>();

        string NomeDoAlvo()
        {
            if (waypoints.Count == 0) return "";
            if (SeguindoAgora) return seguirNome;   // item 4 (29/10/2026)
            var p = PoiPerto(waypoints[0].x, waypoints[0].z, 2f);
            return p != null ? p.nome : "ponto marcado";
        }

        // ------------------------------------------------------------ desenho
        /// <summary>Deslocamento no minimapa (px, y para cima) de um ponto do mundo em relação ao jogador.</summary>
        Vector2 Em(Vector3 p)
        {
            var s = estado;
            // Three: (x − px, z − pz); x do Three = −x da Unity; no canvas y cresce para baixo
            return new Vector2((-(p.x) - (-(s.player.x))) * MINI_PX_PER_M, -(p.z - s.player.z) * MINI_PX_PER_M);
        }

        static Vector2 LimitarAro(Vector2 p, float margem)
        {
            float d = p.magnitude;
            float m = MINI_SIZE / 2f - margem;
            return d > m ? p / d * m : p;
        }

        void DesenharMini()
        {
            var s = estado;
            float k = MINI_PX_PER_M / foto.escala;
            var px = foto.ParaPixel(s.player);
            // a foto desloca para o jogador ficar no centro (pixel → UI: y invertido)
            miniImg.rectTransform.anchoredPosition = new Vector2(-(px.x - foto.largura / 2f) * k, (px.y - foto.altura / 2f) * k);
            // gira com a câmera (canvas: rotate(yaw) horário; UI: z positivo anti-horário)
            miniRot.localEulerAngles = new Vector3(0, 0, -s.yaw * Mathf.Rad2Deg);
            float contra = s.yaw * Mathf.Rad2Deg;

            int usados = 0;
            miniRota.pontos.Clear();
            if (waypoints.Count > 0)
            {
                float falta = Restante(s.player, resto);
                foreach (var q in resto) miniRota.pontos.Add(Em(new Vector3(q.x, 0f, q.y)));
                distRt.gameObject.SetActive(mini.gameObject.activeSelf);   // 08/12/2026: sem minimapa (loja, quarto), sem a distância
                distTxt.text = falta >= 1000f ? $"{falta / 1000f:F1} km" : $"{Mathf.Max(0f, falta):F0} m";
                for (int i = 0; i < waypoints.Count; i++)
                {
                    if (i == 0 && SeguindoAgora) continue;   // item 4 (29/10/2026): no lugar do círculo "1", o ícone do alvo
                    var p = LimitarAro(Em(waypoints[i]), 9);
                    // 08/12/2026 (pente fino de design): o 1º ponto passa de 10 para 14 un. para o "1" (agora com 11) caber no círculo
                    var m = Marca(miniPool, miniMarks, usados++, UIUtil.Circulo(), Pv.Laranja, i == 0 ? 14 : 8, i == 0 ? "1" : "", contra);
                    m.anchoredPosition = p;
                }
            }
            miniRotaBorda.pontos.Clear(); miniRotaBorda.pontos.AddRange(miniRota.pontos);
            miniRota.SetVerticesDirty(); miniRotaBorda.SetVerticesDirty();
            if (waypoints.Count == 0) distRt.gameObject.SetActive(false);
            int iniPois = usados;
            ancoraTmp.Clear();
            foreach (var poi in pois)
            {
                if (ocultos.Contains(poi.id)) continue;   // 03/11/2026: bike montada/guardada etc.
                var p = Em(poi.pos);
                bool fixo = sempreNoAro.Contains(poi.id);
                if (!fixo && p.magnitude > MINI_SIZE / 2f - 10) continue;
                if (fixo) p = LimitarAro(p, 10);
                var m = Marca(miniPool, miniMarks, usados++, icones.TryGetValue(poi.id, out var sp) ? sp : null, CorTipo(poi.tipo), 17, "", contra, true, poi.id, poi.tipo);
                m.anchoredPosition = p;
                ancoraTmp.Add(ancorados.Contains(poi.id));
            }
            // sem círculo, ícones encostados viravam mancha: separa (19 px entre centros) sem sair do aro do minimapa
            // (a seta do jogador, no centro, também é obstáculo: nenhum ícone fica embaixo dela)
            rotulosTmp.Clear(); rotulosTmp.Add(new Rect(-7f, -7f, 14f, 14f));
            Espalhar(miniPool, iniPois, usados, 19f, 22f, 8.5f, rotulosTmp, MINI_SIZE / 2f - 10f, ancoraTmp);

            if (s.rival.HasValue)
            {
                var m = Marca(miniPool, miniMarks, usados++, UIUtil.Circulo(), UIUtil.RivalColor, 8, "", contra);
                m.anchoredPosition = LimitarAro(Em(s.rival.Value), 8);
            }
            miniLinhaPipa.pontos.Clear();
            if (s.kite.HasValue)
            {
                var p = LimitarAro(Em(s.kite.Value), 8);
                miniLinhaPipa.pontos.Add(Vector2.zero);
                miniLinhaPipa.pontos.Add(p);
                var m = Marca(miniPool, miniMarks, usados++, UIUtil.Circulo(), UIUtil.KiteColor, 8, "", contra);
                m.anchoredPosition = p;
            }
            miniLinhaPipa.SetVerticesDirty();
            if (SeguindoAgora)
            {
                // item 4 (29/10/2026): o alvo que anda por cima de tudo, na posição exata; longe = preso na borda do aro (direção)
                var m = AlvoMovel(ref alvoMini, miniRot, 22f);
                m.anchoredPosition = LimitarAro(Em(seguirPos), 13);
                m.localEulerAngles = new Vector3(0, 0, contra);
            }
            else if (alvoMini != null) alvoMini.gameObject.SetActive(false);
            for (int i = usados; i < miniPool.Count; i++) miniPool[i].gameObject.SetActive(false);
            miniNorth.anchoredPosition = new Vector2(-Mathf.Sin(s.yaw) * (MINI_SIZE / 2f - NORTE_DENTRO), Mathf.Cos(s.yaw) * (MINI_SIZE / 2f - NORTE_DENTRO));
        }

        void DesenharCompleto()
        {
            var s = estado;
            AplicarZoom();                       // moldura pode ter mudado de tamanho (resolução): refaz tamanho e limites
            var r = fullImg.rect;
            float kx = r.width / foto.largura, ky = r.height / foto.altura;
            Vector2 At(Vector3 p) { var px = foto.ParaPixel(p); return new Vector2(px.x * kx - r.width / 2f, r.height / 2f - px.y * ky); }
            int usados = 0;
            for (int i = 0; i < Bairros.Length && i < nomesBairros.Count; i++)
                nomesBairros[i].rectTransform.anchoredPosition = At(new Vector3(Bairros[i].c.x, 0f, Bairros[i].c.y));
            fullRota.pontos.Clear();
            if (waypoints.Count > 0)
            {
                float falta = Restante(s.player, resto);
                foreach (var q in resto) fullRota.pontos.Add(At(new Vector3(q.x, 0f, q.y)));
                rotaInfo.text = $"Rota até <color=#ed7e2e>{NomeDoAlvo()}</color>: {(falta >= 1000f ? (falta / 1000f).ToString("F1") + " km" : falta.ToString("F0") + " m")}" + (waypoints.Count > 1 ? $"  ·  {waypoints.Count} pontos" : "");
                for (int i = 0; i < waypoints.Count; i++)
                {
                    if (i == 0 && SeguindoAgora) continue;   // item 4 (29/10/2026)
                    var m = Marca(fullPool, fullMarks, usados++, UIUtil.Circulo(), Pv.Laranja, 16, (i + 1).ToString(), 0);
                    m.anchoredPosition = At(waypoints[i]);
                }
            }
            fullRotaBorda.pontos.Clear(); fullRotaBorda.pontos.AddRange(fullRota.pontos);
            fullRota.SetVerticesDirty(); fullRotaBorda.SetVerticesDirty();
            // ícones dos lugares por cima da rota
            Poi sobMouse = null; float mdm = 16f;
            Vector2 mouse = Vector2.zero; bool temMouse = UnityEngine.InputSystem.Mouse.current != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(fullImg, UnityEngine.InputSystem.Mouse.current.position.ReadValue(), null, out mouse);
            int iniPois = usados;
            ancoraTmp.Clear(); visiveisTmp.Clear();
            foreach (var poi in pois)
            {
                if (ocultos.Contains(poi.id)) continue;   // 03/11/2026
                var m = Marca(fullPool, fullMarks, usados++, icones.TryGetValue(poi.id, out var sp) ? sp : null, CorTipo(poi.tipo), 26, "", 0, true, poi.id, poi.tipo);
                m.anchoredPosition = At(poi.pos);
                ancoraTmp.Add(ancorados.Contains(poi.id)); visiveisTmp.Add(poi);
            }
            // 21/10/2026: sem o círculo, ícones encostados (Vila, Centro) viravam mancha: afasta o necessário para nenhum encostar
            // no outro (28 px entre centros, ícone de 26) nem ficar embaixo do nome de um bairro
            rotulosTmp.Clear();
            foreach (var nb in nomesBairros)
                rotulosTmp.Add(new Rect(nb.rectTransform.anchoredPosition - new Vector2(nb.preferredWidth / 2f + 3f, 10f), new Vector2(nb.preferredWidth + 6f, 20f)));
            rotulosTmp.Add(new Rect(At(s.player) - new Vector2(8f, 8f), new Vector2(16f, 16f)));   // seta do jogador (16 px)
            Espalhar(fullPool, iniPois, usados, 28f, 60f, 13f, rotulosTmp, 0f, ancoraTmp);
            int iSob = -1;
            for (int i = 0; i < visiveisTmp.Count && temMouse; i++)
            {
                var pp = fullPool[iniPois + i].anchoredPosition;
                float d = Vector2.Distance(pp, mouse); if (d < mdm) { mdm = d; sobMouse = visiveisTmp[i]; iSob = i; }
            }
            dicaPoi.gameObject.SetActive(sobMouse != null);
            if (sobMouse != null)
            {
                dicaPoiTxt.text = sobMouse.nome;
                dicaPoi.sizeDelta = new Vector2(Mathf.Max(90f, dicaPoiTxt.preferredWidth + 28f), 28f);
                // 08/12/2026 (pente fino de design): perto da borda do mapa a pílula do nome era cortada pela moldura (máscara), ex.
                // "Missão de boas-vindas · leve a encomenda…" (≈ 390 un.) num ícone da borda; agora fica inteira na área visível
                // (em cima do ícone; sem espaço em cima, embaixo dele)
                var jan = Base; var tamDica = dicaPoi.sizeDelta; var icone = fullPool[iniPois + iSob].anchoredPosition;
                float xa = -jan.x / 2f - desloc.x + tamDica.x / 2f + 6f, xb = jan.x / 2f - desloc.x - tamDica.x / 2f - 6f;
                float ya = -jan.y / 2f - desloc.y + tamDica.y / 2f + 6f, yb = jan.y / 2f - desloc.y - tamDica.y / 2f - 6f;
                float yDica = icone.y + 30f; if (yDica > yb) yDica = icone.y - 30f;
                dicaPoi.anchoredPosition = new Vector2(Mathf.Clamp(icone.x, xa, Mathf.Max(xa, xb)), Mathf.Clamp(yDica, ya, Mathf.Max(ya, yb)));
                dicaPoi.SetAsLastSibling();
            }
            if (s.rival.HasValue)
            {
                var m = Marca(fullPool, fullMarks, usados++, UIUtil.Circulo(), UIUtil.RivalColor, 10, "", 0);
                m.anchoredPosition = At(s.rival.Value);
            }
            fullLinhaPipa.pontos.Clear();
            if (s.kite.HasValue)
            {
                fullLinhaPipa.pontos.Add(At(s.player));
                fullLinhaPipa.pontos.Add(At(s.kite.Value));
                var m = Marca(fullPool, fullMarks, usados++, UIUtil.Circulo(), UIUtil.KiteColor, 10, "", 0);
                m.anchoredPosition = At(s.kite.Value);
            }
            fullLinhaPipa.SetVerticesDirty();
            if (SeguindoAgora)
            {
                var m = AlvoMovel(ref alvoFull, fullImg, 34f);   // item 4 (29/10/2026): por cima dos nomes dos bairros e dos ícones
                m.anchoredPosition = At(seguirPos);
            }
            else if (alvoFull != null) alvoFull.gameObject.SetActive(false);
            {
                var m = Marca(fullPool, fullMarks, usados++, null, Color.white, 16, "", -s.yaw * Mathf.Rad2Deg, false, "seta");
                m.anchoredPosition = At(s.player);
            }
            for (int i = usados; i < fullPool.Count; i++) fullPool[i].gameObject.SetActive(false);
            cursorRt.gameObject.SetActive(cursorVisivel);
            if (cursorVisivel) cursorRt.anchoredPosition = new Vector2(cursor.x * r.width - r.width / 2f, r.height / 2f - cursor.y * r.height);
        }

        /// <summary>Marca reutilizável: círculo colorido, ícone de lugar (selo) ou seta do jogador.</summary>
        RectTransform Marca(List<RectTransform> pool, RectTransform parent, int i, Sprite sprite, Color cor, float size, string texto, float rotZ, bool selo = false, string poiId = null, string tipo = null)
        {
            RectTransform rt;
            if (i < pool.Count) rt = pool[i];
            else
            {
                var go = new GameObject("marca", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                var fundo = new GameObject("fundo", typeof(RectTransform), typeof(Image));
                fundo.transform.SetParent(rt, false);
                var ico = new GameObject("icone", typeof(RectTransform), typeof(Image));
                ico.transform.SetParent(rt, false);
                var seta = new GameObject("seta", typeof(RectTransform), typeof(CanvasRenderer));
                seta.transform.SetParent(rt, false);
                seta.AddComponent<Seta>().raycastTarget = false;
                var t = UIUtil.Texto(rt, "t", "", 10, new Color(0.1f, 0.1f, 0.1f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIUtil.Esticar(t.rectTransform);
                ContornoLetra(t.gameObject);
                pool.Add(rt);
            }
            rt.gameObject.SetActive(true);
            rt.sizeDelta = new Vector2(size, size);
            rt.localEulerAngles = new Vector3(0, 0, rotZ);
            var img = rt.GetComponent<Image>();
            var fundoImg = rt.GetChild(0).GetComponent<Image>();
            var icoImg = rt.GetChild(1).GetComponent<Image>();
            var setaRt = (RectTransform)rt.GetChild(2);
            var txt = rt.GetChild(3).GetComponent<Text>();
            LigarContorno(txt.gameObject, selo && poiId != "seta");
            img.raycastTarget = fundoImg.raycastTarget = icoImg.raycastTarget = false;
            UIUtil.Esticar(fundoImg.rectTransform);
            UIUtil.Esticar(icoImg.rectTransform, selo ? 0f : size * 0.24f);
            UIUtil.Esticar(setaRt);
            if (poiId == "seta")
            {
                img.enabled = false; fundoImg.enabled = false; icoImg.enabled = false;
                setaRt.gameObject.SetActive(true);
                setaRt.GetComponent<Seta>().color = cor;
                txt.text = "";
            }
            else if (selo)
            {
                // 21/10/2026 (Eduardo: "quero somente os ícones nas cores, não quero círculo colorido com ícone branco"):
                // sem aro creme e sem círculo: só o ícone, na cor do tipo. 3ª entrega: o ícone já vem PRONTO (colorido, recortado,
                // contorno escuro fino) de Resources/IconesMapaCor, gerado antes do jogo (tools/agentes_21-10/T11_icones_mapa/
                // gerar_icones_cor.py) — nada de RenderTexture/Blit/ReadPixels/GetPixels em tempo de jogo.
                img.enabled = false;
                setaRt.gameObject.SetActive(false);
                fundoImg.enabled = false;
                var pronto = IconeColorido(sprite, tipo);
                icoImg.enabled = sprite != null;
                icoImg.sprite = pronto != null ? pronto : sprite;
                icoImg.preserveAspect = true;
                icoImg.color = pronto != null ? Color.white : cor;
                // marcador de missão: a letra no lugar do ícone (na cor do tipo)
                if (sprite == null && poiId != null && letras.TryGetValue(poiId, out var le))
                {
                    txt.text = le; txt.color = cor; txt.fontSize = Mathf.RoundToInt(size * 0.85f);
                }
                else { txt.text = ""; txt.color = new Color(0.1f, 0.1f, 0.1f); }
            }
            else
            {
                img.enabled = true;
                img.sprite = sprite;
                img.color = cor;
                fundoImg.enabled = false;
                icoImg.enabled = false;
                setaRt.gameObject.SetActive(false);
                txt.text = texto; txt.color = new Color(0.1f, 0.1f, 0.1f);   // a marca reaproveitada pode ter sido uma letra branca
                txt.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * 0.65f));   // 08/12/2026 (pente fino de design): o número do ponto saía com 6 (minimapa) e 10 (mapa): mínimo 11
            }
            return rt;
        }

        /// <summary>
        /// 21/10/2026 (3ª entrega): contorno escuro fino só na LETRA dos marcadores de missão (sem creme, sem fundo). Os ícones
        /// não usam Outline: o contorno fino deles já vem desenhado no PNG de Resources/IconesMapaCor.
        /// </summary>
        static void ContornoLetra(GameObject go)
        {
            var escuro = go.AddComponent<Outline>();
            escuro.effectColor = new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.85f);
            escuro.effectDistance = new Vector2(1f, -1f);
            escuro.useGraphicAlpha = true; escuro.enabled = false;
        }

        static readonly List<Outline> outlinesTmp = new List<Outline>();
        static void LigarContorno(GameObject go, bool v)
        {
            go.GetComponents(outlinesTmp);
            foreach (var o in outlinesTmp) if (o.enabled != v) o.enabled = v;
        }

        readonly List<Rect> rotulosTmp = new List<Rect>();
        /// <summary>03/11/2026: para cada ícone passado ao Espalhar, se ele é ancorado (não se mexe).</summary>
        readonly List<bool> ancoraTmp = new List<bool>();
        /// <summary>03/11/2026: lugares desenhados no mapa grande, na ordem do pool (os ocultos ficam de fora).</summary>
        readonly List<Poi> visiveisTmp = new List<Poi>();

        /// <summary>
        /// 21/10/2026: separa ícones de lugares que se sobrepõem na tela (pool[de..ate)): centros a pelo menos
        /// <paramref name="minDist"/> px, ícone (meio lado <paramref name="meio"/>) fora dos retângulos dos nomes dos bairros, no
        /// máximo <paramref name="maxDesvio"/> px do lugar certo e, se <paramref name="raio"/> &gt; 0, dentro desse raio (aro do
        /// minimapa). Determinístico (parte sempre da posição real), então não treme de um quadro para o outro.
        /// 03/11/2026 (Eduardo: "a casa fica fugindo"): <paramref name="ancorados"/>[i] = true deixa o ícone i parado no ponto exato
        /// (a casa): ele não é empurrado por vizinhos nem pela seta do jogador; o vizinho se afasta a distância inteira.
        /// </summary>
        static void Espalhar(List<RectTransform> pool, int de, int ate, float minDist, float maxDesvio, float meio, List<Rect> obstaculos, float raio, List<bool> ancorados = null)
        {
            int n = ate - de; if (n < 1) return;
            if (espOrig.Length < n) { espOrig = new Vector2[n * 2]; espPos = new Vector2[n * 2]; espFixo = new bool[n * 2]; }
            for (int i = 0; i < n; i++)
            {
                espOrig[i] = espPos[i] = pool[de + i].anchoredPosition;
                espFixo[i] = ancorados != null && i < ancorados.Count && ancorados[i];
            }
            for (int it = 0; it < 60; it++)
            {
                bool mexeu = false;
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                    {
                        // 29/10/2026: separação em QUADRADO (o ícone é um quadrado de lado "size"): na diagonal, 28 px entre
                        // centros ainda deixava os cantos de dois ícones de 26 px um sobre o outro
                        var d = espPos[j] - espPos[i]; float m = d.magnitude;
                        float cheb = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
                        if (cheb >= minDist - 0.05f) continue;
                        var dir = m > 0.01f ? d / m : new Vector2(Mathf.Cos(j * 2.39996f), Mathf.Sin(j * 2.39996f));   // mesmo lugar: ângulo áureo
                        float falta = cheb > 0.01f ? m * (minDist / cheb - 1f) : minDist;
                        if (espFixo[i] && espFixo[j]) continue;   // dois ancorados: ficam onde estão
                        float parteI = espFixo[i] ? 0f : espFixo[j] ? 1f : 0.5f;   // o ancorado não anda; o outro anda tudo
                        espPos[i] -= dir * (falta * parteI); espPos[j] += dir * (falta * (1f - parteI)); mexeu = true;
                    }
                for (int i = 0; i < n; i++)
                {
                    if (espFixo[i]) { espPos[i] = espOrig[i]; continue; }   // 03/11/2026: a casa fica no portão
                    var o = espPos[i] - espOrig[i];
                    if (o.sqrMagnitude > maxDesvio * maxDesvio) espPos[i] = espOrig[i] + o.normalized * maxDesvio;
                    if (raio > 0f && espPos[i].sqrMagnitude > raio * raio) espPos[i] = espPos[i].normalized * raio;
                    // por último os obstáculos (nomes dos bairros, seta do jogador): o ícone sai pela borda livre mais perto,
                    // sem cair dentro de outro obstáculo
                    if (obstaculos != null && DentroDeObstaculo(espPos[i], obstaculos, meio))
                    {
                        var p = espPos[i]; var melhor = p; float md = float.MaxValue;
                        foreach (var r in obstaculos)
                        {
                            float hx = r.width / 2f + meio, hy = r.height / 2f + meio;
                            for (int k = 0; k < 4; k++)
                            {
                                var q = k == 0 ? new Vector2(p.x, r.center.y + hy) : k == 1 ? new Vector2(p.x, r.center.y - hy)
                                      : k == 2 ? new Vector2(r.center.x + hx, p.y) : new Vector2(r.center.x - hx, p.y);
                                if (DentroDeObstaculo(q, obstaculos, meio)) continue;
                                float dq = (q - p).sqrMagnitude; if (dq < md) { md = dq; melhor = q; }
                            }
                        }
                        espPos[i] = melhor; mexeu = true;
                    }
                }
                if (!mexeu) break;
            }
            for (int i = 0; i < n; i++) pool[de + i].anchoredPosition = espPos[i];
        }
        static Vector2[] espOrig = new Vector2[0], espPos = new Vector2[0];
        static bool[] espFixo = new bool[0];

        static bool DentroDeObstaculo(Vector2 p, List<Rect> obstaculos, float meio)
        {
            foreach (var r in obstaculos)
                if (Mathf.Abs(p.x - r.center.x) < r.width / 2f + meio - 0.05f && Mathf.Abs(p.y - r.center.y) < r.height / 2f + meio - 0.05f) return true;
            return false;
        }

        static readonly Dictionary<string, Sprite> coloridos = new Dictionary<string, Sprite>();

        /// <summary>
        /// 21/10/2026 (3ª entrega): ícone do mapa já pronto — glifo recortado, na cor do tipo, com contorno escuro fino — gerado
        /// ANTES do jogo em Resources/IconesMapaCor/&lt;textura&gt;__&lt;tipo&gt;.png (UI: sem compressão, sem streaming de mip).
        /// Só carrega o PNG (uma vez por ícone); nada é desenhado nem lido da GPU/CPU em tempo de jogo. Null se não houver.
        /// </summary>
        static Sprite IconeColorido(Sprite s, string tipo)
        {
            if (s == null || s.texture == null || string.IsNullOrEmpty(tipo)) return null;
            string chave = s.texture.name + "__" + tipo;
            if (coloridos.TryGetValue(chave, out var r)) return r;
            var t = Resources.Load<Texture2D>("IconesMapaCor/" + chave);
            r = t != null ? UIUtil.SpriteDe(t) : null;
            coloridos[chave] = r;
            return r;
        }
    }

    public class CliqueMinimapa : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler
    {
        public GpsMapa gps;

        // Um arraste que começou no disco não abre o mapa nem vira gesto de câmera.
        public void OnBeginDrag(PointerEventData e) => e.eligibleForClick = false;
        public void OnDrag(PointerEventData e) { }

        public void OnPointerClick(PointerEventData e)
        {
            if (Entrada.ModoToque && e.eligibleForClick && e.button == PointerEventData.InputButton.Left && !gps.open)
                gps.Abrir(true);
        }
    }

    public class CliqueMapa : MonoBehaviour, IPointerClickHandler, IScrollHandler, IBeginDragHandler, IDragHandler
    {
        public GpsMapa gps;

        /// <summary>Roda do mouse sobre o mapa: zoom centrado no cursor (21/10/2026).</summary>
        public void OnScroll(PointerEventData e)
        {
            // scrollDelta chega na escala do módulo de UI (InputSystemUIInputModule: 6 por clique da roda, m_ScrollDeltaPerTick);
            // converte para cliques antes do Pow, senão 1 clique vira 1,25^3 (correção 21/10/2026, T10 2ª tentativa)
            float d = GpsMapa.CliquesDaRoda(e.scrollDelta.y, EventSystem.current != null ? EventSystem.current.currentInputModule : null);
            if (Mathf.Abs(d) < 0.01f || !gps.TelaParaMoldura(e.position, out var p)) return;
            gps.ZoomNoPonto(Mathf.Pow(GpsMapa.PASSO_RODA, Mathf.Clamp(d, -3f, 3f)), p);
        }

        // O gesto pertence ao ponteiro. Outro dedo não deve reativar o clique após arrastar.
        public void OnBeginDrag(PointerEventData e) => e.eligibleForClick = false;

        /// <summary>Arrastar move o mapa (com zoom); soltar depois de arrastar não marca ponto.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (gps.TelaParaMoldura(e.position, out var agora) && gps.TelaParaMoldura(e.position - e.delta, out var antes))
                gps.Arrastar(agora - antes);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!gps.open || !e.eligibleForClick) return;
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
            var r = rt.rect;
            gps.AlternarEm((local.x - r.xMin) / r.width, 1f - (local.y - r.yMin) / r.height);
        }
    }
}
