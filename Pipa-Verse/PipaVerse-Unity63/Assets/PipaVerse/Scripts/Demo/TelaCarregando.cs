using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Tela de carregamento (Pipaverso, 07/10): a ilustração da Reelo City, o logo e um cartão de papel com a barra de
    /// progresso, o que está carregando agora e uma dica de jogo. Quem chama informa o progresso real (0..1) e o texto;
    /// a barra anda suave e nunca volta. <see cref="Concluir"/> enche até 100 % e some.
    /// </summary>
    public class TelaCarregando : MonoBehaviour
    {
        RectTransform raiz, logo;
        CanvasGroup grupo;
        BarraPv barra;
        Text etapa, porcento, dica;
        float alvo, mostrado, tDica, sumindo = -1f;
        int iDica;
        System.Action aoTerminar;

        /// <summary>Dicas (conferidas com os controles atuais: mouse na pipa, WASD na câmera empinando).</summary>
        static readonly string[] Dicas =
        {
            "Empinando, a pipa se segura sozinha no céu; segure o clique esquerdo e mova o mouse para levá-la para o lado; o direito dá linha.",
            "Linha esticada a pipa obedece; linha frouxa ela gira. Puxe quando o bico apontar para onde você quer ir.",
            "Para cortar: dê linha, cruze a sua linha na do outro e segure o clique esquerdo para serrar.",
            "Pipa cortada a gente busca: siga o marcador e aperte F perto dela para pegar.",
            "Pulo duplo (Espaço duas vezes) ou cair do alto abre a pipa e você plana. W A S D guiam o voo.",
            "Nadando, clique esquerdo mergulha; W nada para onde a câmera olha e Espaço sobe. Fôlego: 30 s.",
            "Perto de uma BMX, aperte E para montar. W pedala, S freia, Shift acelera.",
            "Escadas de escalar: ande contra a escada para agarrar e segure W para subir.",
            "M abre o mapa. H mostra todos os controles.",
        };

        public bool Aberta => raiz != null && raiz.gameObject.activeSelf;
        /// <summary>Quanto a barra mostra agora (0..1; ela anda suave até o alvo).</summary>
        public float Mostrado => mostrado;

        static Sprite Carregar(string caminho)
        {
            var tex = Resources.Load<Texture2D>(caminho);
            // 06/11/2026 (agente JJ): FullRect — a Image da UI desenha o retângulo do sprite; o contorno "Tight" (TraceShape) só custava tempo
            return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, FilaCarga.EntradaComoAntes ? SpriteMeshType.Tight : SpriteMeshType.FullRect) : null;
        }

        public void Configurar(Canvas canvas)
        {
            raiz = UIUtil.Vazio(canvas.transform, "carregando"); UIUtil.Esticar(raiz);
            grupo = raiz.gameObject.AddComponent<CanvasGroup>();
            var bg = UIUtil.Painel(raiz, "fundo_cor", new Color(0.57f, 0.85f, 1f)); UIUtil.Esticar(bg); bg.GetComponent<Image>().raycastTarget = true;
            var sp = Carregar("TelaInicial/fundo");
            if (sp != null)
            {
                var img = UIUtil.Imagem(raiz, "ilustracao", sp, Color.white);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                var fit = img.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = sp.rect.width / sp.rect.height;
            }
            var li = UIUtil.Imagem(raiz, "logo", Carregar("TelaInicial/logo"), Color.white);
            li.preserveAspect = true; logo = li.rectTransform;
            UIUtil.Ancorar(logo, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(600, 400));   // 07/12: logo maior (pedido do Eduardo)

            var c = Pv.Cartao(raiz, "cartao", null, 26f);
            UIUtil.Ancorar(c, new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(620, 176));
            var p = c.Find("papel");
            var so = Pv.Sobretitulo(p, "Carregando Reelo City"); UIUtil.Ancorar(so.rectTransform, new Vector2(0, 1), new Vector2(26, -16), new Vector2(400, 18));
            etapa = Pv.Texto(p, "etapa", "", 24, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(etapa.rectTransform, new Vector2(0, 1), new Vector2(24, -34), new Vector2(460, 32));
            porcento = Pv.Texto(p, "porcento", "0%", 26, Pv.Laranja, TextAnchor.MiddleRight, true);
            UIUtil.Ancorar(porcento.rectTransform, new Vector2(1, 1), new Vector2(-26, -34), new Vector2(110, 32));
            barra = Pv.Barra(p, "barra", 568, 24);
            UIUtil.Ancorar((RectTransform)barra.transform, new Vector2(0.5f, 1f), new Vector2(0, -78), new Vector2(568, 24));
            dica = Pv.Texto(p, "dica", "", 14, Pv.Mudo, TextAnchor.UpperLeft);
            // 08/12/2026 (pente fino de design): o Pv.Texto deixa tudo em negrito, então o "<b>Dica:</b>" não se destacava do resto;
            // o corpo da dica em peso normal (como a descrição da criação de personagem) e só o "Dica:" em negrito
            dica.fontStyle = FontStyle.Normal;
            UIUtil.Ancorar(dica.rectTransform, new Vector2(0, 1), new Vector2(26, -116), new Vector2(568, 44));
            raiz.gameObject.SetActive(false);
        }

        /// <summary>Abre a tela; <paramref name="inicio"/> = de onde a barra começa (04/11/2026: continua a barra do menu leve, TelaAbertura).</summary>
        public void Mostrar(float inicio = 0f)
        {
            alvo = mostrado = Mathf.Clamp01(inicio); sumindo = -1f; aoTerminar = null;
            grupo.alpha = 1f;
            raiz.gameObject.SetActive(true); raiz.SetAsLastSibling();
            iDica = Random.Range(0, Dicas.Length); tDica = 0f;
            dica.text = "<b>Dica:</b> " + Dicas[iDica];
            Progresso(alvo, "Preparando a cidade...");
        }

        /// <summary>Progresso real (0..1) e o que está carregando agora. A barra só anda para a frente.</summary>
        public void Progresso(float valor, string texto)
        {
            alvo = Mathf.Max(alvo, Mathf.Clamp01(valor));
            if (!string.IsNullOrEmpty(texto)) etapa.text = texto;
        }

        /// <summary>Enche até 100 %, mostra "Pronto!" e some em 0,4 s; depois chama <paramref name="fim"/>.</summary>
        public void Concluir(System.Action fim)
        {
            alvo = 1f; etapa.text = "Pronto! Bora soltar pipa."; aoTerminar = fim; sumindo = 0f;
        }

        void Update()
        {
            if (!Aberta) return;
            float dt = Time.unscaledDeltaTime;
            // anda suave até o alvo (mais depressa no fim, para não ficar parada perto de 100 %)
            mostrado = Mathf.MoveTowards(mostrado, alvo, dt * (sumindo >= 0f ? 1.6f : 0.55f));
            barra.Valor = mostrado;
            porcento.text = Mathf.RoundToInt(mostrado * 100f) + "%";
            tDica += dt;
            if (tDica > 6f) { tDica = 0f; iDica = (iDica + 1) % Dicas.Length; dica.text = "<b>Dica:</b> " + Dicas[iDica]; }
            if (logo != null)
            {
                float t = Time.unscaledTime;
                logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.9f) * 1.6f);
                logo.anchoredPosition = new Vector2(0, -20 + Mathf.Sin(t * 1.3f) * 4f);
            }
            if (sumindo >= 0f && mostrado >= 0.999f)
            {
                sumindo += dt;
                grupo.alpha = 1f - Mathf.Clamp01((sumindo - 0.35f) / 0.4f);
                if (sumindo >= 0.75f)
                {
                    raiz.gameObject.SetActive(false);
                    var f = aoTerminar; aoTerminar = null; sumindo = -1f;
                    f?.Invoke();
                }
            }
        }
    }
}
