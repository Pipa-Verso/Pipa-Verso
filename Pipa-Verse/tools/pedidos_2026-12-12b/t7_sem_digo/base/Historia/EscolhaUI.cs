using PipaVerse.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Escolha da campanha com 2 a 5 respostas (o Dialogo só tem 2; o capítulo 7 da Bíblia tem 5). Cartão de papel
    /// embaixo, nome de quem pergunta na etiqueta laranja e um botão por resposta (clique ou teclas 1–5).
    /// </summary>
    public class EscolhaUI : MonoBehaviour
    {
        const int Max = 5;
        // 08/12/2026 (pente fino de design): medidas do cartão num lugar só (largura, margem lateral do texto e dos botões, topo até
        // a pergunta, vão pergunta→botões, base, altura e passo dos botões)
        const float LARG = 720f, MARGEM = 22f, TOPO = 24f, VAO = 14f, BASE = 14f, ALT_BOTAO = 38f, PASSO = 46f;
        RectTransform painel, tagNome;
        Text quemEl, perguntaEl;
        readonly Button[] botoes = new Button[Max];
        System.Action<int> aoEscolher;
        int n, quadroAberto;
        Entrada entrada;

        public bool Ativa => painel != null && painel.gameObject.activeSelf;

        /// <summary>12/11/2026 (Play da tarefa 2: a dica "Segure Shift para correr" saiu por cima da pergunta do Digo): alguma
        /// pergunta da campanha está na tela. As dicas de controle e o cartão das lojas esperam ela ser respondida.</summary>
        public static bool AlgumaAtiva { get { foreach (var e in todas) if (e != null && e.Ativa) return true; return false; } }
        static readonly System.Collections.Generic.List<EscolhaUI> todas = new System.Collections.Generic.List<EscolhaUI>();
        void OnEnable() { if (!todas.Contains(this)) todas.Add(this); }
        void OnDisable() { todas.Remove(this); }

        /// <summary>Fecha a pergunta sem responder (missão reiniciada).</summary>
        public void Cancelar() { aoEscolher = null; if (painel != null) painel.gameObject.SetActive(false); }

        public void Configurar(Canvas canvas, Entrada entrada)
        {
            this.entrada = entrada;
            painel = Pv.CartaoEm(canvas.transform, "escolha_historia", new Vector2(0.5f, 0f), new Vector2(0, 74), new Vector2(720, 140), null, 22f, 6f);
            tagNome = Pv.Arredondado(painel, "nome", Pv.Laranja, 14f).rectTransform;
            UIUtil.Ancorar(tagNome, new Vector2(0, 1), new Vector2(20, 14), new Vector2(150, 30));
            quemEl = Pv.Texto(tagNome, "quem", "", 17, Pv.Tinta, TextAnchor.MiddleCenter, true);   // 18/11/2026: nome em tinta (7,2:1; branco dava 2,1:1)
            UIUtil.Esticar(quemEl.rectTransform, 6);
            perguntaEl = Pv.Texto(painel, "pergunta", "", 18, Pv.Tinta, TextAnchor.UpperLeft);
            perguntaEl.fontStyle = FontStyle.Normal;
            for (int i = 0; i < Max; i++)
            {
                int k = i;
                botoes[i] = Pv.Botao(painel, "opcao" + i, "", i == 0 ? Pv.Laranja : Pv.Tinta, () => Escolher(k), LARG - 2f * MARGEM, ALT_BOTAO, 16);
            }
            painel.gameObject.SetActive(false);
        }

        /// <summary>Mostra a pergunta; ao escolher chama <paramref name="ao"/> com o índice (0..n-1).</summary>
        public void Perguntar(string quem, string pergunta, string[] respostas, System.Action<int> ao)
        {
            n = Mathf.Clamp(respostas.Length, 1, Max);
            aoEscolher = ao;
            quemEl.text = quem;
            tagNome.gameObject.SetActive(!string.IsNullOrEmpty(quem));
            tagNome.sizeDelta = new Vector2(Mathf.Max(90f, quemEl.preferredWidth + 34f), 30f);
            perguntaEl.text = pergunta;
            // 08/12/2026 (pente fino de design): a faixa da pergunta era fixa (40 un.) e a 2ª linha encostava no 1º botão; agora tem a
            // altura do texto (mínimo 26 = a mesma altura de cartão de antes com 1 linha) e o cartão cresce junto
            var cfg = perguntaEl.GetGenerationSettings(new Vector2(LARG - 2f * MARGEM, 0f));
            float altPergunta = Mathf.Max(26f, Mathf.Ceil(perguntaEl.cachedTextGeneratorForLayout.GetPreferredHeight(pergunta ?? "", cfg) / perguntaEl.pixelsPerUnit));
            float alt = TOPO + altPergunta + VAO + (n - 1) * PASSO + ALT_BOTAO + BASE;
            UIUtil.Ancorar(painel, new Vector2(0.5f, 0f), new Vector2(0, 74), new Vector2(LARG, alt));
            perguntaEl.rectTransform.anchorMin = new Vector2(0, 1); perguntaEl.rectTransform.anchorMax = new Vector2(1, 1);
            perguntaEl.rectTransform.offsetMin = new Vector2(MARGEM, -(TOPO + altPergunta)); perguntaEl.rectTransform.offsetMax = new Vector2(-MARGEM, -TOPO);
            for (int i = 0; i < Max; i++)
            {
                botoes[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                botoes[i].GetComponentInChildren<Text>().text = $"{i + 1}  {respostas[i]}";
                // 08/12/2026 (pente fino de design): botões com a largura do texto (676 = 720 − 2×22): a borda esquerda alinha com a
                // pergunta e a etiqueta do nome (antes 660, recuados 8 un.)
                UIUtil.Ancorar((RectTransform)botoes[i].transform, new Vector2(0.5f, 0f), new Vector2(0, BASE + (n - 1 - i) * PASSO), new Vector2(LARG - 2f * MARGEM, ALT_BOTAO));
            }
            quadroAberto = Time.frameCount;
            painel.gameObject.SetActive(true);
            entrada?.SoltarMouse();
        }

        void Escolher(int i)
        {
            if (!Ativa || i >= n) return;
            painel.gameObject.SetActive(false);
            var cb = aoEscolher; aoEscolher = null;
            if (entrada != null && !entrada.touchMode) entrada.TravarMouse();
            cb?.Invoke(i);
        }

        void Update()
        {
            if (!Ativa || entrada == null || Time.frameCount == quadroAberto) return;
            Key[] teclas = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
            Key[] num = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5 };
            for (int i = 0; i < n; i++)
                if (entrada.TeclaPressionada(teclas[i]) || entrada.TeclaPressionada(num[i])) { Escolher(i); return; }
        }
    }
}
