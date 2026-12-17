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
                default: return Pv.Azul;
            }
        }

        /// <summary>Nomes dos bairros escritos sobre o mapa (centro de cada bairro na cena, Unity x/z).</summary>
        static readonly (string nome, Vector2 c)[] Bairros = {
            ("Vila", new Vector2(-2f, -18f)), ("Arena Reelo", new Vector2(371f, -20f)), ("Centro Reelo", new Vector2(371f, 400f)),
            ("Laje Nova", new Vector2(-10f, 330f)), ("Parque Solto", new Vector2(778f, 420f)), ("Praça do Vento", new Vector2(771f, -40f)) };

        const float MINI_SIZE = 168f;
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

        /// <summary>Mostra ou esconde o minimapa (dentro das lojas ele some).</summary>
        public void MostrarMini(bool v)
        {
            if (mini != null) mini.gameObject.SetActive(v);
            if (aro != null) aro.gameObject.SetActive(v);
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
            var maskImg = mini.GetComponent<Image>();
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
            UIUtil.Ancorar(miniNorth, new Vector2(0.5f, 0.5f), new Vector2(0, MINI_SIZE / 2 - 11), new Vector2(16, 16));
            var nt = Pv.Texto(miniNorth, "N", "N", 11, Pv.Papel, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(nt.rectTransform);

            // ------------------------------------------------ mapa completo
            fullRoot = UIUtil.Painel(root, "mapa", new Color(Pv.Tinta.r, Pv.Tinta.g, Pv.Tinta.b, 0.55f));
            UIUtil.Esticar(fullRoot);
            fullRoot.GetComponent<Image>().raycastTarget = true;
            var panel = Pv.Cartao(fullRoot, "painel", null, 28f, 8f);
            UIUtil.Esticar(panel, 40);
            var titulo = Pv.Texto(panel, "titulo", "Reelo City", 28, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0, 1), new Vector2(22, -8), new Vector2(300, 36));
            var dica = Pv.Texto(panel, "dica", "Clique para marcar um ponto · clique num ponto para removê-lo", 13, Pv.Mudo);
            UIUtil.Ancorar(dica.rectTransform, new Vector2(0, 1), new Vector2(22, -42), new Vector2(560, 20));
            var bl = Pv.Botao(panel, "limpar", "Limpar rota", Pv.Papel, Limpar, 140, 38, 16);
            UIUtil.Ancorar((RectTransform)bl.transform, new Vector2(1, 1), new Vector2(-170, -14), new Vector2(140, 38));
            var bf = Pv.Botao(panel, "fechar", "Fechar (M)", Pv.Laranja, () => Abrir(false), 140, 38, 16);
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
            var legenda = Pv.Texto(panel, "legenda", "● você   ● sua pipa   ● rival   ● rota", 13, Pv.Mudo, TextAnchor.MiddleRight);
            legenda.text = $"seta branca = você   <color=#7cf0ff>●</color> sua pipa   <color=#ff7b8a>●</color> rival   <color=#ff9d45>●</color> rota";
            UIUtil.Ancorar(legenda.rectTransform, new Vector2(1, 0), new Vector2(-22, 11), new Vector2(400, 22));
            MontarLista(panel);
            foreach (var b in Bairros)
            {
                var t = Pv.Texto(fullImg, "bairro_" + b.nome, b.nome.ToUpperInvariant(), 15, Pv.Tinta, TextAnchor.MiddleCenter, true);
                t.rectTransform.sizeDelta = new Vector2(220, 24);
                var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.9f); o.effectDistance = new Vector2(2, -2);
                nomesBairros.Add(t);
            }
            dicaPoi = Pv.PilulaTinta(fullImg, "dicaLugar", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 28), out dicaPoiTxt, 13);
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

        public void Abrir(bool v)
        {
            if (v == open) return;
            open = v;
            fullRoot.gameObject.SetActive(v);
            if (v) DesenharCompleto();
        }

        public void Alternar() => Abrir(!open);

        /// <summary>Lista dos lugares (esquerda do mapa completo): clique = rota até lá (troca a rota marcada).</summary>
        void MontarLista(Transform panel)
        {
            var caixa = Pv.Arredondado(panel, "lugares", Color.white, 18f).rectTransform;
            caixa.anchorMin = new Vector2(0, 0); caixa.anchorMax = new Vector2(0, 1); caixa.pivot = new Vector2(0, 1);
            caixa.offsetMin = new Vector2(20, 42); caixa.offsetMax = new Vector2(250, -70);
            var tit = Pv.Sobretitulo(caixa, "Lugares · clique para ir");
            UIUtil.Ancorar(tit.rectTransform, new Vector2(0, 1), new Vector2(14, -8), new Vector2(210, 18));
            var vp = UIUtil.Vazio(caixa, "rolagem");
            vp.anchorMin = Vector2.zero; vp.anchorMax = Vector2.one; vp.offsetMin = new Vector2(6, 8); vp.offsetMax = new Vector2(-6, -30);
            var fundo = vp.gameObject.AddComponent<Image>(); fundo.color = new Color(0, 0, 0, 0); fundo.raycastTarget = true;
            vp.gameObject.AddComponent<RectMask2D>();
            var conteudo = UIUtil.Vazio(vp, "conteudo");
            conteudo.anchorMin = new Vector2(0, 1); conteudo.anchorMax = new Vector2(1, 1); conteudo.pivot = new Vector2(0.5f, 1);
            var sr = vp.gameObject.AddComponent<ScrollRect>();
            sr.content = conteudo; sr.viewport = vp; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
            string[] ordem = { "bairro", "loja", "lazer", "ponto", "pessoa" };
            float y = 0f;
            foreach (var tipo in ordem)
                foreach (var poi in pois)
                {
                    if ((poi.tipo ?? "ponto") != tipo) continue;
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
                    var t = Pv.Texto(rt, "nome", poi.nome, 13, Pv.Tinta);
                    UIUtil.Ancorar(t.rectTransform, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(176, 30));
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 13;
                    y -= 36f;
                }
            conteudo.sizeDelta = new Vector2(0, -y);
        }

        /// <summary>
        /// Marcador que anda (16/10/2026: a bike do jogador aparece no mapa, Bíblia P1): cria na primeira vez e depois só move.
        /// O ícone vem de Resources/Icones/&lt;icone&gt; (branco, como os outros ícones do mapa).
        /// </summary>
        public void Marcador(string id, string nome, string tipo, Vector3 pos, string icone)
        {
            if (pois == null) return;
            var p = pois.Find(x => x.id == id);
            if (p == null)
            {
                p = new Poi { id = id, nome = nome, tipo = tipo };
                pois.Add(p);
                if (icones != null && !icones.ContainsKey(id))
                {
                    var t = Resources.Load<Texture2D>("Icones/" + icone);
                    if (t != null) icones[id] = UIUtil.SpriteDe(t);
                }
            }
            p.pos = pos;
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
            foreach (var p in pois) { float d = new Vector2(p.pos.x - x, p.pos.z - z).magnitude; if (d < md) { md = d; melhor = p; } }
            return melhor;
        }

        public void Limpar()
        {
            if (waypoints.Count == 0) return;
            waypoints.Clear();
            RotaMudou();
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
            cursor.x = Mathf.Clamp01(cursor.x + dx);
            cursor.y = Mathf.Clamp01(cursor.y + dy);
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
            if (t.HasValue && new Vector2(t.Value.x - s.player.x, t.Value.z - s.player.z).magnitude < REACH_DIST)
            {
                waypoints.RemoveAt(0);
                RotaMudou();
            }
            if (rotaSuja || (waypoints.Count > 0 && Time.unscaledTime >= proximaChecagem && ForaDaRota(s.player)))
                RecalcularRota(s.player);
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
                distRt.gameObject.SetActive(true);
                distTxt.text = falta >= 1000f ? $"{falta / 1000f:F1} km" : $"{Mathf.Max(0f, falta):F0} m";
                for (int i = 0; i < waypoints.Count; i++)
                {
                    var p = LimitarAro(Em(waypoints[i]), 9);
                    var m = Marca(miniPool, miniMarks, usados++, UIUtil.Circulo(), Pv.Laranja, i == 0 ? 10 : 8, i == 0 ? "1" : "", contra);
                    m.anchoredPosition = p;
                }
            }
            miniRotaBorda.pontos.Clear(); miniRotaBorda.pontos.AddRange(miniRota.pontos);
            miniRota.SetVerticesDirty(); miniRotaBorda.SetVerticesDirty();
            if (waypoints.Count == 0) distRt.gameObject.SetActive(false);
            foreach (var poi in pois)
            {
                var p = Em(poi.pos);
                if (p.magnitude > MINI_SIZE / 2f - 10) continue;
                var m = Marca(miniPool, miniMarks, usados++, icones.TryGetValue(poi.id, out var sp) ? sp : null, CorTipo(poi.tipo), 17, "", contra, true, poi.id);
                m.anchoredPosition = p;
            }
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
            for (int i = usados; i < miniPool.Count; i++) miniPool[i].gameObject.SetActive(false);
            miniNorth.anchoredPosition = new Vector2(-Mathf.Sin(s.yaw) * (MINI_SIZE / 2f - 11f), Mathf.Cos(s.yaw) * (MINI_SIZE / 2f - 11f));
        }

        void DesenharCompleto()
        {
            var s = estado;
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
            foreach (var poi in pois)
            {
                var m = Marca(fullPool, fullMarks, usados++, icones.TryGetValue(poi.id, out var sp) ? sp : null, CorTipo(poi.tipo), 26, "", 0, true, poi.id);
                var pp = At(poi.pos); m.anchoredPosition = pp;
                if (temMouse) { float d = Vector2.Distance(pp, mouse); if (d < mdm) { mdm = d; sobMouse = poi; } }
            }
            dicaPoi.gameObject.SetActive(sobMouse != null);
            if (sobMouse != null)
            {
                dicaPoiTxt.text = sobMouse.nome;
                dicaPoi.sizeDelta = new Vector2(Mathf.Max(90f, dicaPoiTxt.preferredWidth + 28f), 28f);
                dicaPoi.anchoredPosition = At(sobMouse.pos) + new Vector2(0, 30);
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
            {
                var m = Marca(fullPool, fullMarks, usados++, null, Color.white, 16, "", -s.yaw * Mathf.Rad2Deg, false, "seta");
                m.anchoredPosition = At(s.player);
            }
            for (int i = usados; i < fullPool.Count; i++) fullPool[i].gameObject.SetActive(false);
            cursorRt.gameObject.SetActive(cursorVisivel);
            if (cursorVisivel) cursorRt.anchoredPosition = new Vector2(cursor.x * r.width - r.width / 2f, r.height / 2f - cursor.y * r.height);
        }

        /// <summary>Marca reutilizável: círculo colorido, ícone de lugar (selo) ou seta do jogador.</summary>
        RectTransform Marca(List<RectTransform> pool, RectTransform parent, int i, Sprite sprite, Color cor, float size, string texto, float rotZ, bool selo = false, string poiId = null)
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
            img.raycastTarget = fundoImg.raycastTarget = icoImg.raycastTarget = false;
            UIUtil.Esticar(fundoImg.rectTransform);
            UIUtil.Esticar(icoImg.rectTransform, size * 0.24f);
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
                img.enabled = true;                         // aro de papel creme
                img.sprite = UIUtil.Circulo();
                img.color = Pv.Papel;
                setaRt.gameObject.SetActive(false);
                fundoImg.enabled = true;                    // círculo da cor do tipo
                fundoImg.sprite = UIUtil.Circulo();
                fundoImg.color = cor;
                UIUtil.Esticar(fundoImg.rectTransform, Mathf.Max(1.5f, size * 0.08f));
                icoImg.enabled = sprite != null;
                icoImg.sprite = sprite;
                icoImg.color = Color.white;
                txt.text = "";
            }
            else
            {
                img.enabled = true;
                img.sprite = sprite;
                img.color = cor;
                fundoImg.enabled = false;
                icoImg.enabled = false;
                setaRt.gameObject.SetActive(false);
                txt.text = texto;
                txt.fontSize = Mathf.RoundToInt(size * 0.65f);
            }
            return rt;
        }
    }

    public class CliqueMapa : MonoBehaviour, IPointerClickHandler
    {
        public GpsMapa gps;
        public void OnPointerClick(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
            var r = rt.rect;
            gps.AlternarEm((local.x - r.xMin) / r.width, 1f - (local.y - r.yMin) / r.height);
        }
    }
}
