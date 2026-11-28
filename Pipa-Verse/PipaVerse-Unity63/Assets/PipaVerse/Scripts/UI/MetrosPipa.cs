using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// 22/11/2026 (T25, Eduardo: "em cima de cada pipa tem que ter a quantos metros ela tá de linha"): rótulo pequeno "48 m" (metros
    /// de linha soltos, <see cref="Pipa.lineLength"/>) em cima de CADA pipa no céu — a do jogador, a dos rivais e a dos empinadores.
    /// <para>
    /// Feito para o PC fraco: um só Canvas aninhado no HUD (isola a reconstrução da malha da UI do resto do HUD), um punhado fixo de
    /// pílulas reaproveitadas (no máximo <see cref="AjustesCorteLinha.rotuloMax"/>, as pipas mais perto da câmera), textos guardados
    /// por número (o texto só muda quando o metro muda) e nenhuma alocação por quadro. Fora da tela, atrás da câmera ou além de
    /// <see cref="AjustesCorteLinha.rotuloDistMax"/> m o rótulo some (esmaece nos últimos <see cref="AjustesCorteLinha.rotuloEsmaecer"/> m).
    /// Visual Pipaverso: pílula de papel com a tinta na Lilita One; a da pipa do jogador é laranja com letra branca.
    /// </para>
    /// </summary>
    public class MetrosPipa : MonoBehaviour
    {
        class Rotulo
        {
            public RectTransform el;
            public Image fundo;
            public Text texto;
            public CanvasGroup grupo;
            public int metros = -1;
            public bool doJogador, ligado;
        }

        const float ALTURA = 22f, MARGEM = 12f, ACIMA_M = 0.9f, ACIMA_PX = 6f;
        Canvas canvas;
        RectTransform raiz;
        Rotulo[] rotulos = new Rotulo[0];
        Pipa[] escolhidas = new Pipa[0];
        float[] distEscolhidas = new float[0];
        static readonly string[] textos = new string[1001];

        /// <summary>Monta a camada dos rótulos dentro do Canvas do HUD (atrás do resto do HUD).</summary>
        public void Configurar(Canvas hud)
        {
            canvas = hud;
            var go = new GameObject("metros_pipa", typeof(RectTransform));
            go.transform.SetParent(hud.transform, false);
            raiz = (RectTransform)go.transform;
            UIUtil.Esticar(raiz);
            raiz.SetAsFirstSibling();
            go.AddComponent<Canvas>();   // Canvas aninhado: mexer nos rótulos não reconstrói o HUD inteiro
        }

        static string Texto(int m)
        {
            if (m < 0) m = 0;
            if (m >= textos.Length) return m + " m";
            return textos[m] ??= m + " m";
        }

        Rotulo Criar(int i)
        {
            var img = Pv.Arredondado(raiz, "metros" + i, new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.94f), ALTURA * 0.5f);
            var el = img.rectTransform;
            el.anchorMin = el.anchorMax = Vector2.zero;
            el.pivot = new Vector2(0.5f, 0f);
            el.sizeDelta = new Vector2(48f, ALTURA);
            var t = Pv.Texto(el, "t", "", 15, Pv.Tinta, TextAnchor.MiddleCenter, true);
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIUtil.Esticar(t.rectTransform);
            var g = el.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false; g.interactable = false;
            el.gameObject.SetActive(false);
            return new Rotulo { el = el, fundo = img, texto = t, grupo = g };
        }

        void Garantir(int n)
        {
            if (rotulos.Length >= n) return;
            int n0 = rotulos.Length;
            System.Array.Resize(ref rotulos, n); System.Array.Resize(ref escolhidas, n); System.Array.Resize(ref distEscolhidas, n);
            for (int i = n0; i < n; i++) rotulos[i] = Criar(i);
        }

        static bool NoCeu(Pipa p) => p != null && (p.state == EstadoPipa.Voando || p.state == EstadoPipa.Recolhendo)
                                     && p.Linha != null && p.Linha.enabled;

        /// <summary>
        /// Cada quadro: escolhe as pipas no céu mais perto da câmera (até o máximo da config), projeta e escreve os metros.
        /// <paramref name="doJogador"/> = a pipa do jogador (pílula laranja); <paramref name="mostrar"/> = falso esconde todos.
        /// </summary>
        public void Atualizar(Camera cam, Pipa doJogador, bool mostrar)
        {
            if (raiz == null) return;
            var aj = AjustesCorteLinha.Atual;
            int max = Mathf.Clamp(aj.rotuloMax, 0, 64);
            Garantir(max);
            int n = 0;
            if (mostrar && aj.rotuloMetros && cam != null && max > 0 && !PipaVerse.Demo.Dialogo.EmConversa)
            {
                var camPos = cam.transform.position;
                float dMax = Mathf.Max(1f, aj.rotuloDistMax), dMax2 = dMax * dMax;
                var todas = Pipa.Todas;
                for (int i = 0; i < todas.Count; i++)
                {
                    var p = todas[i];
                    if (!NoCeu(p)) continue;
                    float d2 = (p.position - camPos).sqrMagnitude;
                    if (d2 > dMax2) continue;
                    // as mais perto ficam (inserção numa lista curta e fixa: sem alocar)
                    int k = n;
                    if (n < max) n++;
                    else if (d2 >= distEscolhidas[max - 1]) continue;
                    else k = max - 1;
                    while (k > 0 && distEscolhidas[k - 1] > d2) { escolhidas[k] = escolhidas[k - 1]; distEscolhidas[k] = distEscolhidas[k - 1]; k--; }
                    escolhidas[k] = p; distEscolhidas[k] = d2;
                }
            }
            float W = Screen.width, H = Screen.height, sf = Mathf.Max(0.01f, canvas.scaleFactor);
            int usados = 0;
            for (int i = 0; i < n; i++)
            {
                var p = escolhidas[i];
                var sp = cam.WorldToScreenPoint(p.position + Vector3.up * ACIMA_M);
                if (sp.z < 0.5f || sp.x < MARGEM || sp.x > W - MARGEM || sp.y < MARGEM || sp.y > H - MARGEM - ALTURA * sf) continue;
                var r = rotulos[usados++];
                bool meu = p == doJogador;
                if (meu != r.doJogador || !r.ligado)
                {
                    r.doJogador = meu;
                    r.fundo.color = meu ? Pv.Laranja : new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.94f);
                    r.texto.color = meu ? Color.white : Pv.Tinta;
                }
                int m = Mathf.RoundToInt(p.lineLength);
                if (m != r.metros)
                {
                    r.metros = m;
                    r.texto.text = Texto(m);
                    r.el.sizeDelta = new Vector2(m >= 100 ? 58f : m >= 10 ? 50f : 42f, ALTURA);
                }
                float d = Mathf.Sqrt(distEscolhidas[i]);
                float fade = Mathf.Max(0.01f, aj.rotuloEsmaecer);
                float a = Mathf.Clamp01((aj.rotuloDistMax - d) / fade);
                if (!Mathf.Approximately(r.grupo.alpha, a)) r.grupo.alpha = a;
                r.el.anchoredPosition = new Vector2(sp.x / sf, sp.y / sf + ACIMA_PX);
                if (!r.ligado) { r.ligado = true; r.el.gameObject.SetActive(true); }
            }
            for (int i = usados; i < rotulos.Length; i++)
            {
                var r = rotulos[i];
                if (r.ligado) { r.ligado = false; r.el.gameObject.SetActive(false); }
            }
            for (int i = 0; i < n; i++) escolhidas[i] = null;   // nada segura uma pipa destruída
        }

        /// <summary>Teste/diagnóstico: quantos rótulos estão à mostra agora e o texto do i-ésimo.</summary>
        public int Visiveis { get { int c = 0; foreach (var r in rotulos) if (r.ligado) c++; return c; } }
        public string TextoDe(int i) => i >= 0 && i < rotulos.Length && rotulos[i].ligado ? rotulos[i].texto.text : null;
    }
}
