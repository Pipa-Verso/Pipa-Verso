using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Cartão "SE DEU MAL" (03/11/2026, pedido do Eduardo): quando a vida zera, a tela mostra "Se deu mal" com a MESMA letra
    /// do título "Pipa Verso" que aparece depois da primeira missão (JogoPrologo.Titulo): Lilita One (Pv.Titulo), 110, branco,
    /// contorno marrom-laranja (0.6, 0.25, 0.08, 0.9) a (4, −4), sombra (0, −4), entrada só por transparência.
    /// Fica num Canvas próprio ACIMA do escurecer das transições (ordem 61 &gt; 60), então continua visível no preto do
    /// renascimento e some depois que a tela clareia. Não pega clique (raycastTarget desligado) e não trava entrada: quem
    /// trava é o fluxo da vida (Jogo.Apagar), limitado por <see cref="travaMaxima"/>.
    /// </summary>
    public class CartaoSeDeuMal : MonoBehaviour
    {
        [Header("Tempos (s, tempo real)")]
        [Tooltip("Entrada do título (o título Pipa Verso usa 1,0 s; aqui menor para caber na trava de 2,5 s).")]
        public float entrada = 0.6f;
        [Tooltip("Saída do cartão depois que a tela clareia (não trava o jogador).")]
        public float saida = 0.45f;
        [Tooltip("Espera com o corpo caindo antes do escurecer do renascimento.")]
        public float esperaQueda = 1.6f;
        [Tooltip("Trava total máxima do jogador na morte (queda + escurecer). A espera da queda é cortada para caber.")]
        public float travaMaxima = 2.5f;
        [Tooltip("Duração aproximada do Transicao (0,28 escurece + 2 quadros + 0,32 clareia).")]
        public float duracaoTransicao = 0.65f;
        [Tooltip("Segurança: se ninguém chamar Esconder (fluxo interrompido), o cartão some sozinho depois disso.")]
        public float seguranca = 6f;

        [Header("Textos")]
        public string titulo = "Se deu mal";
        public string subtituloCasa = "Você acordou em casa";
        public string subtituloMissao = "De volta ao começo da missão";

        [Header("Fundo")]
        [Tooltip("Escurecido por trás do título enquanto o corpo cai (o preto total é o do Transicao).")]
        public float alfaFundo = 0.55f;

        GameObject raiz;
        CanvasGroup grupo;
        Image fundo;
        Text txtTitulo, txtSub;
        Coroutine anim;
        float mostradoEm = -99f;

        /// <summary>True do Mostrar até o fim da saída.</summary>
        public bool Visivel => raiz != null && raiz.activeSelf;

        /// <summary>Espera da queda já cortada para a trava total não passar de <see cref="travaMaxima"/>.</summary>
        public float EsperaQuedaLimitada => Mathf.Clamp(Mathf.Min(esperaQueda, travaMaxima - duracaoTransicao), 0f, travaMaxima);

        /// <summary>Mostra o cartão (uma vez por morte: chamar de novo com ele visível só troca o subtítulo).</summary>
        public void Mostrar(bool voltaCasa)
        {
            Montar();
            txtSub.text = voltaCasa ? subtituloCasa : subtituloMissao;
            if (Visivel && Time.unscaledTime - mostradoEm < seguranca) return;   // já está na tela desta morte
            mostradoEm = Time.unscaledTime;
            raiz.SetActive(true);
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Entrar());
        }

        /// <summary>Esconde com uma saída curta (chamar depois que o renascimento clareou a tela).</summary>
        public void Esconder()
        {
            if (!Visivel) return;
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Sair());
        }

        /// <summary>Some na hora, sem animação (troca de tela, menu).</summary>
        public void EsconderJa()
        {
            if (anim != null) { StopCoroutine(anim); anim = null; }
            if (raiz != null) raiz.SetActive(false);
        }

        IEnumerator Entrar()
        {
            float a0 = grupo.alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, entrada))
            {
                grupo.alpha = Mathf.Lerp(a0, 1f, t);
                yield return null;
            }
            grupo.alpha = 1f;
            // segurança: fluxo interrompido (corrotina parada) não deixa o cartão preso na tela
            float fim = mostradoEm + seguranca;
            while (Time.unscaledTime < fim) yield return null;
            anim = StartCoroutine(Sair());
        }

        IEnumerator Sair()
        {
            float a0 = grupo.alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, saida))
            {
                grupo.alpha = Mathf.Lerp(a0, 0f, t);
                yield return null;
            }
            grupo.alpha = 0f;
            raiz.SetActive(false);
            anim = null;
        }

        void Montar()
        {
            if (raiz != null) return;
            raiz = new GameObject("CartaoSeDeuMal", typeof(Canvas), typeof(CanvasGroup));
            raiz.transform.SetParent(transform, false);
            var c = raiz.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 61;   // acima do Escurecer (60)
            var sc = raiz.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720);
            grupo = raiz.GetComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.interactable = false; grupo.blocksRaycasts = false;

            fundo = new GameObject("fundo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fundo.transform.SetParent(raiz.transform, false);
            fundo.color = new Color(0f, 0f, 0f, alfaFundo); fundo.raycastTarget = false;
            UIUtil.Esticar(fundo.rectTransform);

            // mesma letra do título "Pipa Verso" (JogoPrologo.Titulo)
            txtTitulo = Pv.Texto(raiz.transform, "titulo", titulo, 110, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(txtTitulo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 150));
            Contorno(txtTitulo, 4f);

            txtSub = Pv.Texto(raiz.transform, "subtitulo", subtituloCasa, 34, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(txtSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(1000, 60));
            Contorno(txtSub, 2f);
            raiz.SetActive(false);
        }

        static void Contorno(Text t, float d)
        {
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.6f, 0.25f, 0.08f, 0.9f); ol.effectDistance = new Vector2(d, -d);
            t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -d);
        }

        void OnDisable() => EsconderJa();
    }
}
