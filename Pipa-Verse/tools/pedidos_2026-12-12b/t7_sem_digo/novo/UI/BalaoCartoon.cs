using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Balão de fala de cartoon em cima da cabeça de quem fala (09/10/2026, Eduardo: "o texto aparece em cima da cabeça do npc
    /// sempre com um balão tipo de cartoon seguindo a id visual da UI nova"). Visual Pipaverso: papel #fffaf0 com contorno de
    /// tinta #26253a, cantos redondos, sombra sólida embaixo, rabinho apontando para a cabeça, nome numa etiqueta laranja
    /// (Lilita One) e texto em tinta. Fica numa tela própria por cima do mundo (abaixo da HUD e dos menus), sempre do mesmo
    /// tamanho legível; acompanha a cabeça, entra com um "pulinho" e some suave.
    /// Dois usos: falas soltas dos moradores (<see cref="Mostrar"/>, somem sozinhas, só perto) e o diálogo da missão
    /// (<see cref="Dialogo"/>: texto letra a letra, "E continuar", clique avança).
    /// </summary>
    public class BalaoCartoon : MonoBehaviour, IPointerClickHandler
    {
        const float FOLGA = 26f, LARG_MIN = 130f, LARG_MAX = 380f, MARGEM_X = 18f, CONTORNO = 3f, RAIO = 20f, ALCANCE = 28f;

        static Canvas tela;
        static Sprite triangulo;
        static readonly Dictionary<Transform, BalaoCartoon> balaoDe = new Dictionary<Transform, BalaoCartoon>();

        Transform dono, cabeca;
        RectTransform rt;
        Text texto, nome, dica;
        RectTransform etiqueta;
        CanvasGroup grupo;
        float fim, nasceu, largura, altura;
        bool dialogo;
        System.Action aoClicar;

        /// <summary>Fala solta (morador): aparece em cima da cabeça e some depois de <paramref name="dur"/> s.</summary>
        public static BalaoCartoon Mostrar(Transform dono, string msg, float dur, string quem = null)
        {
            var b = De(dono);
            b.dialogo = false; b.aoClicar = null;
            b.Definir(quem, msg, msg);
            b.fim = Time.time + dur;
            return b;
        }

        /// <summary>Fala do diálogo da missão: fica até <see cref="Esconder"/>; o texto completo dá o tamanho do balão e
        /// <see cref="Parcial"/> mostra as letras aos poucos. Clique no balão chama <paramref name="aoClicar"/>.</summary>
        public static BalaoCartoon Dialogo(Transform dono, string quem, string textoCompleto, System.Action aoClicar)
        {
            var b = De(dono);
            b.dialogo = true; b.aoClicar = aoClicar;
            b.Definir(quem, textoCompleto, "");
            b.fim = float.MaxValue;
            return b;
        }

        /// <summary>06/11/2026 (agente VV): <paramref name="dono"/> está com balão na tela (fala solta ainda no tempo ou diálogo aberto).</summary>
        public static bool Falando(Transform dono) => dono != null && balaoDe.TryGetValue(dono, out var b) && b != null && (b.dialogo || b.fim > Time.time);

        static readonly Vector3[] cantos = new Vector3[4];

        /// <summary>
        /// 11/11/2026 (DicaControle): algum balão visível neste quadro cobre o retângulo de <paramref name="alvo"/> (um elemento de
        /// Canvas em Screen Space Overlay, como o HUD) — a dica de controle se esconde em vez de ficar por cima/por baixo da fala.
        /// </summary>
        public static bool AlgumSobre(RectTransform alvo)
        {
            if (alvo == null || balaoDe.Count == 0) return false;
            alvo.GetWorldCorners(cantos);
            var r = Rect.MinMaxRect(cantos[0].x, cantos[0].y, cantos[2].x, cantos[2].y);
            foreach (var b in balaoDe.Values)
            {
                if (b == null || !b.isActiveAndEnabled || b.grupo == null || b.grupo.alpha < 0.05f) continue;
                b.rt.GetWorldCorners(cantos);
                var rb = Rect.MinMaxRect(cantos[0].x, cantos[0].y - 28f * (tela != null ? tela.scaleFactor : 1f), cantos[2].x, cantos[2].y);   // com o rabinho
                if (rb.Overlaps(r)) return true;
            }
            return false;
        }

        public void Parcial(string t) { if (texto != null && texto.text != t) texto.text = t; }

        public void Esconder() { fim = Mathf.Min(fim, Time.time); dialogo = false; aoClicar = null; }

        public void OnPointerClick(PointerEventData e) { aoClicar?.Invoke(); }

        // ------------------------------------------------ montagem

        static Canvas Tela()
        {
            if (tela != null) return tela;
            var go = new GameObject("BaloesDeFala", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            tela = go.GetComponent<Canvas>();
            tela.renderMode = RenderMode.ScreenSpaceOverlay;
            tela.sortingOrder = 5;                                  // por cima do mundo, embaixo da HUD (10) e dos menus (30)
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.matchWidthOrHeight = 0.5f;
            return tela;
        }

        /// <summary>Triângulo com a ponta para baixo (rabinho do balão), borda antisserrilhada.</summary>
        static Sprite Triangulo()
        {
            if (triangulo != null) return triangulo;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float meia = (y + 0.5f) / N * (N * 0.5f);                    // largura cresce de baixo (ponta) para cima
                    float a = Mathf.Clamp01(meia - Mathf.Abs(x + 0.5f - N * 0.5f) + 0.5f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            triangulo = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0f), 100f);
            return triangulo;
        }

        static Image Rabo(Transform pai, string n, Color cor, Vector2 tam, float y)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(pai, false);
            var img = go.GetComponent<Image>(); img.sprite = Triangulo(); img.color = cor; img.raycastTarget = false;
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = tam; r.anchoredPosition = new Vector2(0, y);
            return img;
        }

        static BalaoCartoon De(Transform dono)
        {
            if (balaoDe.TryGetValue(dono, out var b) && b != null) { b.gameObject.SetActive(true); return b; }
            var go = new GameObject("Balao_" + dono.name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(Tela().transform, false);
            b = go.AddComponent<BalaoCartoon>();
            b.dono = dono; b.cabeca = Cabeca(dono);
            b.rt = (RectTransform)go.transform;
            b.rt.anchorMin = b.rt.anchorMax = Vector2.zero; b.rt.pivot = new Vector2(0.5f, 0f);
            b.grupo = go.GetComponent<CanvasGroup>();

            // rabinho: sombra, contorno e papel (o papel cobre a linha do contorno na junção)
            Rabo(go.transform, "rabo_sombra", Pv.Sombra, new Vector2(30, 22), -22f);
            Rabo(go.transform, "rabo_contorno", Pv.Tinta, new Vector2(30, 22), -17f);
            // corpo: sombra sólida 6 un. abaixo, contorno de tinta e papel por cima
            var s = Pv.Arredondado(go.transform, "sombra", Pv.Sombra, RAIO); UIUtil.Esticar(s.rectTransform);
            s.rectTransform.offsetMin += new Vector2(0, -6); s.rectTransform.offsetMax += new Vector2(0, -6);
            var c = Pv.Arredondado(go.transform, "contorno", Pv.Tinta, RAIO); UIUtil.Esticar(c.rectTransform);
            var p = Pv.Arredondado(go.transform, "papel", Pv.Papel, RAIO - CONTORNO); UIUtil.Esticar(p.rectTransform, CONTORNO);
            p.raycastTarget = true;                                  // clique no balão (diálogo) avança
            Rabo(go.transform, "rabo_papel", Pv.Papel, new Vector2(22, 16), -11f);

            b.texto = Pv.Texto(go.transform, "texto", "", 18, Pv.Tinta, TextAnchor.UpperLeft);
            b.texto.fontStyle = FontStyle.Normal;
            b.texto.horizontalOverflow = HorizontalWrapMode.Wrap; b.texto.verticalOverflow = VerticalWrapMode.Overflow;
            b.texto.raycastTarget = false;
            b.texto.rectTransform.anchorMin = Vector2.zero; b.texto.rectTransform.anchorMax = Vector2.one;

            var et = Pv.Arredondado(go.transform, "nome", Pv.Laranja, 13f);
            b.etiqueta = et.rectTransform;
            b.etiqueta.anchorMin = b.etiqueta.anchorMax = new Vector2(0, 1); b.etiqueta.pivot = new Vector2(0, 0.5f);
            b.etiqueta.anchoredPosition = new Vector2(16, 0);
            b.nome = Pv.Texto(b.etiqueta, "quem", "", 15, Pv.Tinta, TextAnchor.MiddleCenter, true);   // 18/11/2026: nome em tinta (7,2:1)
            UIUtil.Esticar(b.nome.rectTransform, 4); b.nome.raycastTarget = false;

            b.dica = Pv.Texto(go.transform, "dica", "E  continuar ▸", 11, Pv.Mudo, TextAnchor.LowerRight);
            b.dica.raycastTarget = false;
            var dr = b.dica.rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(1, 0); dr.pivot = new Vector2(1, 0);
            dr.anchoredPosition = new Vector2(-MARGEM_X, 9); dr.sizeDelta = new Vector2(140, 16);

            balaoDe[dono] = b;
            Ligar();
            return b;
        }

        /// <summary>Osso da cabeça (avatar Genies ou qualquer Animator humano); sem ele, o topo do desenho.</summary>
        public static Transform Cabeca(Transform dono)
        {
            var av = dono.GetComponentInChildren<Avatares.AvatarJogador>(true);
            if (av != null && av.AnimatorVisivel != null) { var h = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head); if (h != null) return h; }
            // 16/10/2026: só cabeças ATIVAS — o Digo tem um esqueleto escondido (inativo) dentro dele, e o balão ficava preso nele
            foreach (var an in dono.GetComponentsInChildren<Animator>(false))
                if (an.isHuman && an.avatar != null) { var h = an.GetBoneTransform(HumanBodyBones.Head); if (h != null && h.gameObject.activeInHierarchy) return h; }
            // esqueleto não-humanoide (o Digo é Meshy): osso chamado "Head" (com ou sem prefixo, ex. mixamorig:Head)
            foreach (var t in dono.GetComponentsInChildren<Transform>(false))
            {
                var n = t.name.ToLowerInvariant();
                if (n == "head" || n.EndsWith(":head") || n.EndsWith("_head")) return t;
            }
            return null;
        }

        void Definir(string quem, string completo, string mostrar)
        {
            if (cabeca == null) cabeca = Cabeca(dono);
            bool temNome = !string.IsNullOrEmpty(quem);
            etiqueta.gameObject.SetActive(temNome);
            if (temNome)
            {
                nome.text = quem;
                etiqueta.sizeDelta = new Vector2(Mathf.Max(64f, nome.preferredWidth + 26f), 26f);
            }
            dica.gameObject.SetActive(dialogo);

            // tamanho pelo texto COMPLETO (no diálogo as letras vão aparecendo sem o balão mudar de tamanho)
            texto.text = completo;
            float topo = temNome ? 22f : 13f, baixo = dialogo ? 28f : 13f;
            float largTexto = Mathf.Clamp(texto.preferredWidth, LARG_MIN - 2 * MARGEM_X, LARG_MAX - 2 * MARGEM_X);
            if (temNome) largTexto = Mathf.Max(largTexto, etiqueta.sizeDelta.x + 10f - 2 * MARGEM_X + 16f);
            if (dialogo) largTexto = Mathf.Max(largTexto, 150f);
            largura = largTexto + 2 * MARGEM_X;
            var cfg = texto.GetGenerationSettings(new Vector2(largTexto, 0f));
            altura = texto.cachedTextGeneratorForLayout.GetPreferredHeight(completo, cfg) / texto.pixelsPerUnit + topo + baixo;
            rt.sizeDelta = new Vector2(largura, altura);
            texto.rectTransform.offsetMin = new Vector2(MARGEM_X, baixo);
            texto.rectTransform.offsetMax = new Vector2(-MARGEM_X, -topo);
            texto.text = mostrar;

            if (!gameObject.activeSelf || grupo.alpha < 0.05f || Time.time > fim) nasceu = Time.time;   // pulinho só quando aparece
            gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (dono == null) { Destroy(gameObject); return; }
            if (fim - Time.time <= 0f) { grupo.alpha = 0f; gameObject.SetActive(false); }
        }

        // Posição calculada logo antes de desenhar a interface (depois da câmera e das animações do quadro): o balão fica
        // TRAVADO em cima de quem fala (Eduardo: "sempre deve ficar travado na posição deles") — sem empurrar para dentro da
        // tela e sem atraso de um quadro. Fora da tela ou atrás da câmera, não aparece.
        static bool ligado;
        static void Ligar() { if (ligado) return; ligado = true; Canvas.willRenderCanvases += PosicionarTodos; }
        static readonly List<BalaoCartoon> lista = new List<BalaoCartoon>();
        static void PosicionarTodos()
        {
            if (balaoDe.Count == 0) return;
            var cam = Camera.main;
            if (cam == null) return;
            lista.Clear(); lista.AddRange(balaoDe.Values);
            foreach (var b in lista) if (b != null && b.isActiveAndEnabled) b.Posicionar(cam);
        }

        void Posicionar(Camera cam)
        {
            if (dono == null) return;
            if (cabeca == null || !cabeca.gameObject.activeInHierarchy) cabeca = Cabeca(dono);   // o modelo visível pode trocar
            float resta = fim - Time.time;
            // topo do cabelo (a cabeça fica ~0,22 m abaixo do topo); o balão vai ACIMA disso, com folga (Eduardo: "pra cima da cabeça e não em cima")
            Vector3 alvo = cabeca != null ? cabeca.position + Vector3.up * 0.26f : dono.position + Vector3.up * 2.0f;
            var sp = cam.WorldToScreenPoint(alvo);
            float dist = (cam.transform.position - alvo).magnitude;
            float esc = tela.scaleFactor > 0f ? tela.scaleFactor : 1f;
            if (sp.z <= 0f || (!dialogo && dist > ALCANCE)) { grupo.alpha = 0f; grupo.blocksRaycasts = false; return; }
            float longe = dialogo ? 1f : Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(6f, ALCANCE, dist));
            rt.anchoredPosition = new Vector2(sp.x / esc, sp.y / esc + (22f + FOLGA) * longe);   // ponta do rabinho FOLGA un. acima do cabelo

            // pulinho de cartoon ao aparecer (cresce passando um pouco do tamanho e volta); longe fica menor
            float t = Mathf.Clamp01((Time.time - nasceu) / 0.22f);
            float pulo = t >= 1f ? 1f : 1f + Mathf.Sin(t * Mathf.PI) * 0.12f - (1f - t) * 0.35f;
            rt.localScale = Vector3.one * (pulo * longe);
            float some = dialogo ? 1f : Mathf.Clamp01(resta / 0.35f) * Mathf.Clamp01((ALCANCE - dist) / 4f);
            grupo.alpha = Mathf.Clamp01(t * 3f) * some;
            grupo.blocksRaycasts = dialogo;
        }

        void OnDestroy() { if (dono != null && balaoDe.TryGetValue(dono, out var b) && b == this) balaoDe.Remove(dono); }
    }
}
