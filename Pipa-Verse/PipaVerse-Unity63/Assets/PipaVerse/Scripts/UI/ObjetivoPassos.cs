using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// LEGENDA DE PASSOS (03/11/2026, Eduardo: "na primeira missão dentro do quarto tem que ter uma legenda falando cada passo
    /// que o jogador tem que fazer, porque está muito vago e o jogador não sabe que tem que ir no caderno, ou no guarda-roupa,
    /// ou sair do quarto"). Cartão de papel no alto, no meio (o mesmo lugar e estilo do InstrucaoEnredo): sobretítulo laranja
    /// "PASSO 2 DE 4" e a linha do passo atual na Lilita One. Ao concluir um passo, o passo feito fica verde com o visto por um
    /// instante e o próximo entra com um fade. Uma seta laranja pulando fica em cima do objeto do passo (fora da tela, ela gruda
    /// na borda apontando para ele). Quem usa (JogoPrologo) diz o passo por <see cref="Definir"/> e quando o cartão pode
    /// aparecer (<c>podeMostrar</c>): diálogo, cutscene, criação e transições escondem; depois ele volta sozinho.
    /// </summary>
    public class ObjetivoPassos : MonoBehaviour
    {
        // ---------------- medidas (unidades do HUD 1280×720)
        // 08/12/2026 (pente fino de design): TOPO −18 → −71 — a −18 o cartão cobria inteiro o Réelo Rubi do status (170×42 a −21 no alto
        // do meio, sempre na tela); agora começa 8 un. abaixo dele (o mesmo lugar do InstrucaoEnredo)
        const float LARGURA = 540f, ALTURA = 70f, TOPO = -71f;
        const float FEITO_S = 0.8f, FADE_S = 0.22f, APARECER_S = 0.25f;
        const float SETA_TAM = 30f, SETA_PULO = 9f, SETA_HZ = 2.2f, SETA_BORDA = 40f;

        RectTransform raiz, cartao, visto, seta;
        CanvasGroup grupo;
        Text sobre, linha;
        Entrada entrada;
        System.Func<bool> podeMostrar;
        System.Func<Camera> obterCamera;
        int passo, total;
        string texto = "";
        Vector3? alvo;
        bool ativo, trocando;
        float alfa;

        /// <summary>A legenda está valendo (entre <see cref="Definir"/> e <see cref="Encerrar"/>), mesmo escondida por um diálogo.</summary>
        public bool Ativo => ativo;
        /// <summary>Passo mostrado agora (1..total); 0 = nenhum. Para teste por script.</summary>
        public int Passo => passo;
        /// <summary>Texto do passo mostrado agora (já com a tecla do aparelho). Para teste por script.</summary>
        public string Texto => linha != null ? linha.text : "";
        /// <summary>O cartão está na tela agora (não escondido por diálogo/cutscene/criação).</summary>
        public bool NaTela => ativo && alfa > 0.5f;

        public void Configurar(Canvas canvas, Entrada entrada, System.Func<Camera> camera, System.Func<bool> podeMostrar)
        {
            this.entrada = entrada; obterCamera = camera; this.podeMostrar = podeMostrar;
            raiz = UIUtil.Vazio(canvas.transform, "objetivo_passos");
            UIUtil.Esticar(raiz);
            grupo = raiz.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = 0f; grupo.blocksRaycasts = false; grupo.interactable = false;

            cartao = Pv.CartaoEm(raiz, "cartao", new Vector2(0.5f, 1f), new Vector2(0f, TOPO), new Vector2(LARGURA, ALTURA), null, 20f, 5f);
            sobre = Pv.Sobretitulo(cartao, "Passo", Pv.Laranja);
            sobre.alignment = TextAnchor.MiddleCenter;
            UIUtil.Ancorar(sobre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(LARGURA - 40f, 16f));
            linha = Pv.Texto(cartao, "t", "", 20, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(linha.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(LARGURA - 90f, 34f));
            // 08/12/2026 (pente fino de design): "Olhe no espelho e monte o seu visual e a sua roupa (E)" (454 un. a 20; 522 com "(Interagir)") não cabe nos 450 e,
            // com o estouro vertical, o melhor-encaixe não encolhia — quebrava em 2 linhas (46) na caixa de 34, por cima do "PASSO 1 DE 4";
            // agora encolhe (até 12) e cabe
            Pv.Caber(linha, 12, 20);
            // visto do passo concluído: bolinha verde com o ✓ desenhado (a Lilita One não tem o caractere)
            var bola = UIUtil.Imagem(cartao, "visto", UIUtil.Circulo(), Pv.Verde);
            visto = bola.rectTransform;
            UIUtil.Ancorar(visto, new Vector2(0f, 0.5f), new Vector2(18f, -4f), new Vector2(30f, 30f));
            var marca = new GameObject("marca", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<Visto>();
            marca.transform.SetParent(visto, false);
            UIUtil.Esticar(marca.rectTransform, 7f);
            marca.color = Color.white;
            visto.gameObject.SetActive(false);

            // seta em cima do objeto do passo (a Seta do HUD aponta para cima; girada 180° aponta para baixo)
            seta = UIUtil.Vazio(raiz, "seta_passo");
            seta.anchorMin = seta.anchorMax = new Vector2(0.5f, 0.5f);
            seta.pivot = new Vector2(0.5f, 0.5f);
            seta.sizeDelta = new Vector2(SETA_TAM, SETA_TAM);
            var sombra = new GameObject("sombra", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<Seta>();
            sombra.transform.SetParent(seta, false);
            UIUtil.Esticar(sombra.rectTransform); sombra.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            sombra.color = Pv.Sombra;
            var corpo = new GameObject("img", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<Seta>();
            corpo.transform.SetParent(seta, false);
            UIUtil.Esticar(corpo.rectTransform);
            corpo.color = Pv.Laranja;
            seta.gameObject.SetActive(false);

            foreach (var g in raiz.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;   // não segura clique nem toque
            raiz.gameObject.SetActive(false);
        }

        /// <summary>
        /// Passo atual <paramref name="n"/> de <paramref name="de"/> com o texto e o ponto do mundo onde a seta fica (null = sem
        /// seta). Passo maior que o mostrado faz o "feito" verde antes de trocar (esperando o cartão voltar, se estiver escondido);
        /// o mesmo passo só atualiza a seta.
        /// </summary>
        public void Definir(int n, int de, string legenda, Vector3? alvoNoMundo)
        {
            if (raiz == null) return;
            legenda = Tecla(legenda ?? "");
            alvo = alvoNoMundo;
            proxN = n; proxDe = de; proxTexto = legenda;   // o Trocar em andamento aplica sempre o mais novo
            if (trocando) return;
            bool avancou = ativo && n > passo && passo > 0;
            bool igual = ativo && n == passo && legenda == texto && de == total;
            ativo = true;
            raiz.gameObject.SetActive(true);
            if (igual) return;
            // o passo costuma acabar com a criação/diálogo na frente (cartão escondido): o "feito" espera o cartão voltar
            if (avancou) { StartCoroutine(Trocar()); return; }
            Aplicar(n, de, legenda);
        }
        int proxN, proxDe; string proxTexto = "";

        /// <summary>Fim da legenda (saiu do quarto / fim da missão): some e não volta até um novo <see cref="Definir"/>.</summary>
        public void Encerrar()
        {
            ativo = false; passo = 0; texto = ""; alvo = null;
            StopAllCoroutines(); trocando = false;
            if (raiz == null) return;
            alfa = 0f; grupo.alpha = 0f;
            seta.gameObject.SetActive(false);
            raiz.gameObject.SetActive(false);
        }

        void Aplicar(int n, int de, string legenda)
        {
            passo = n; total = de; texto = legenda;
            sobre.text = Espacado($"PASSO {n} DE {de}");
            linha.text = legenda;
            linha.color = Pv.Tinta;
            visto.gameObject.SetActive(false);
            cartao.localScale = Vector3.one;
        }

        /// <summary>O passo feito fica verde com o visto, o cartão some rápido e volta com o passo novo.</summary>
        IEnumerator Trocar()
        {
            trocando = true;
            sobre.text = Espacado("FEITO!");
            linha.color = Pv.VerdeTexto;
            visto.gameObject.SetActive(true);
            visto.localScale = Vector3.one * 0.3f;
            while (alfa < 0.99f) { grupo.alpha = alfa; yield return null; }   // escondido (criação, diálogo): espera voltar para mostrar o feito
            for (float t = 0f; t < FEITO_S; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / 0.18f);
                grupo.alpha = alfa;
                visto.localScale = Vector3.one * (k < 1f ? Mathf.Lerp(0.3f, 1.15f, k) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.18f) / 0.12f)));
                yield return null;
            }
            for (float t = 0f; t < FADE_S; t += Time.unscaledDeltaTime) { cartao.localScale = Vector3.one * (1f - 0.04f * t / FADE_S); grupo.alpha = alfa * (1f - t / FADE_S); yield return null; }
            Aplicar(proxN, proxDe, proxTexto);
            for (float t = 0f; t < APARECER_S; t += Time.unscaledDeltaTime) { grupo.alpha = alfa * (t / APARECER_S); yield return null; }
            grupo.alpha = alfa;
            trocando = false;
        }

        void LateUpdate()
        {
            if (!ativo || raiz == null) return;
            bool pode = podeMostrar == null || podeMostrar();
            // aparece/some suave (tempo real: o diálogo pode pausar o jogo)
            alfa = Mathf.MoveTowards(alfa, pode ? 1f : 0f, Time.unscaledDeltaTime / APARECER_S);
            if (!trocando) grupo.alpha = alfa;
            AtualizarSeta(pode && !trocando);
        }

        void AtualizarSeta(bool pode)
        {
            var cam = obterCamera != null ? obterCamera() : null;
            if (!pode || alvo == null || cam == null) { seta.gameObject.SetActive(false); return; }
            float pulo = Mathf.Sin(Time.unscaledTime * SETA_HZ * Mathf.PI * 2f) * 0.5f + 0.5f;
            Vector3 sp = cam.WorldToScreenPoint(alvo.Value);
            bool atras = sp.z < 0f;
            if (atras) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }   // atrás da câmera: espelha para a borda certa
            float m = SETA_BORDA * (raiz.lossyScale.x > 0f ? raiz.lossyScale.x : 1f);
            var dentro = new Vector2(Mathf.Clamp(sp.x, m, Screen.width - m), Mathf.Clamp(sp.y, m, Screen.height - m));
            bool naBorda = atras || (dentro - (Vector2)sp).sqrMagnitude > 1f;
            float ang = 180f;   // em cima do objeto: aponta para baixo
            if (naBorda)
            {   // fora da tela: gruda na borda e aponta para o objeto
                var d = (Vector2)sp - dentro;
                if (atras || d.sqrMagnitude < 1f) d = (Vector2)sp - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(raiz, dentro, null, out var local)) { seta.gameObject.SetActive(false); return; }
            var dir = Quaternion.Euler(0f, 0f, ang) * Vector3.up;
            seta.localPosition = (Vector3)(local - (Vector2)(dir * (pulo * SETA_PULO)));   // ponto local do raiz (origem no pivô)   // pula na direção para onde aponta
            seta.localEulerAngles = new Vector3(0f, 0f, ang);
            seta.gameObject.SetActive(true);
        }

        /// <summary>No celular não há tecla E: "(E)" vira "(Interagir)", como o aviso de tecla do HUD.</summary>
        string Tecla(string s) => entrada != null && entrada.touchMode ? s.Replace("(E)", "(Interagir)") : s;

        static string Espacado(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in s) { sb.Append(c); if (c != ' ') sb.Append(' '); }
            return sb.ToString();
        }
    }

    /// <summary>Visto (✓) desenhado em dois traços grossos — a fonte do HUD não tem o caractere.</summary>
    public class Visto : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float e = Mathf.Max(2f, r.height * 0.18f);   // espessura do traço
            var a = new Vector2(r.xMin, r.center.y);
            var b = new Vector2(r.xMin + r.width * 0.38f, r.yMin + r.height * 0.12f);
            var c = new Vector2(r.xMax, r.yMax - r.height * 0.05f);
            Traco(vh, a, b, e); Traco(vh, b, c, e);
        }

        void Traco(VertexHelper vh, Vector2 p, Vector2 q, float e)
        {
            var n = new Vector2(-(q - p).y, (q - p).x).normalized * (e * 0.5f);
            var d = (q - p).normalized * (e * 0.5f);   // ponta um pouco além, para os dois traços se emendarem
            int i = vh.currentVertCount;
            vh.AddVert(p - d + n, color, Vector2.zero); vh.AddVert(q + d + n, color, Vector2.zero);
            vh.AddVert(q + d - n, color, Vector2.zero); vh.AddVert(p - d - n, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
