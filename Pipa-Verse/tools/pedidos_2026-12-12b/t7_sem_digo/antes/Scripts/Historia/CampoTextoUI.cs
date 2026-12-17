using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Cartão de papel com uma pergunta e um campo de texto (nome no caderno, apelido da rua). Enter ou o botão confirmam;
    /// vazio usa o texto padrão.
    /// </summary>
    public class CampoTextoUI : MonoBehaviour
    {
        RectTransform painel;
        Text perguntaEl;
        InputField campo;
        Text placeholder;
        System.Action<string> aoConfirmar;
        string padrao;
        Entrada entrada;

        public bool Ativo => painel != null && painel.gameObject.activeSelf;
        /// <summary>Algum cartão de texto aberto: o teclado é do texto, mesmo que o campo tenha perdido o cursor (clique fora).</summary>
        public static bool AlgumAberto;
        bool voltouCursor;

        public void Configurar(Canvas canvas, Entrada entrada)
        {
            this.entrada = entrada;
            painel = Pv.CartaoEm(canvas.transform, "campo_texto_historia", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(560, 240), null, 22f, 6f);
            // 08/12/2026 (pente fino de design): o conteúdo estava empurrado para baixo (38 un. em cima, 20 embaixo); agora
            // 28 · pergunta · 30 · campo (no meio do cartão) · 28 · botão · 24. A pergunta quebra e encolhe se vier longa.
            perguntaEl = Pv.Texto(painel, "pergunta", "", 22, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(perguntaEl.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(520, 40));
            Pv.Caber(perguntaEl, 16);
            var fundo = Pv.Arredondado(painel, "campo", Color.white, 14f);
            fundo.raycastTarget = true;
            UIUtil.Ancorar(fundo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(440, 44));
            campo = fundo.gameObject.AddComponent<InputField>();
            var t = Pv.Texto(fundo.rectTransform, "t", "", 20, Pv.Tinta);
            UIUtil.Esticar(t.rectTransform, 12);
            t.supportRichText = false;
            placeholder = Pv.Texto(fundo.rectTransform, "ph", "", 20, Pv.Rotulo);
            UIUtil.Esticar(placeholder.rectTransform, 12);
            campo.textComponent = t;
            campo.placeholder = placeholder;
            campo.characterLimit = 16;
            var ok = Pv.Botao(painel, "ok", "Pronto", Pv.Laranja, Confirmar, 180, 46, 20);
            UIUtil.Ancorar((RectTransform)ok.transform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(180, 46));   // 08/12/2026: base 20 → 24 (ver acima)
            painel.gameObject.SetActive(false);
        }

        public void Perguntar(string pergunta, string dica, string textoPadrao, System.Action<string> ao)
        {
            perguntaEl.text = pergunta;
            placeholder.text = dica;
            padrao = textoPadrao;
            campo.text = "";
            aoConfirmar = ao;
            painel.gameObject.SetActive(true);
            AlgumAberto = true;
            entrada?.SoltarMouse();
            campo.ActivateInputField();
        }

        void Confirmar()
        {
            if (!Ativo) return;
            var v = string.IsNullOrWhiteSpace(campo.text) ? padrao : campo.text.Trim();
            painel.gameObject.SetActive(false);
            AlgumAberto = false;
            if (entrada != null && !entrada.touchMode) entrada.TravarMouse();
            var cb = aoConfirmar; aoConfirmar = null;
            cb?.Invoke(v);
        }

        void OnDisable() => AlgumAberto = false;

        void Update()
        {
            // clicou fora e o campo perdeu o cursor: volta para ele (as letras nunca viram comando do jogo)
            // (o InputField seleciona tudo ao ganhar o cursor: no quadro seguinte o cursor vai para o fim, sem apagar o que já foi digitado)
            if (Ativo && !campo.isFocused) { campo.ActivateInputField(); voltouCursor = true; }
            else if (voltouCursor && campo.isFocused) { voltouCursor = false; campo.MoveTextEnd(false); }
            if (Ativo && UnityEngine.InputSystem.Keyboard.current != null &&
                (UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                Confirmar();
        }
    }
}
