using PipaVerse.Demo;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// 29/10/2026 (Eduardo, item 2): instrução para quem joga pela 1ª vez, no começo do Prólogo (quarto do adulto): qual tecla ou
    /// botão segue o enredo. Cartão de papel no alto, no meio da tela, com a "tecla" laranja e o texto da plataforma:
    ///  · PC (teclado):  E — passa as falas e mexe nas coisas (Enter também passa a fala; Espaço é só pulo — 28/11/2026);
    ///  · controle:      A passa a fala, X mexe nas coisas;
    ///  · celular/toque: botão "Continuar" do cartão da fala e botão "Interagir" do HUD de toque.
    /// O texto troca sozinho se o jogador mudar de teclado para toque/controle. Some na primeira vez que ele usa a tecla
    /// (qualquer avanço de fala: <see cref="Dialogo.AoAvancar"/>) ou quando o Prólogo termina.
    /// </summary>
    public class InstrucaoEnredo : MonoBehaviour
    {
        RectTransform cartao, tecla;
        Text teclaTxt, linha1, linha2;
        Entrada entrada;
        System.Func<bool> manter;
        bool ativo;
        int modo = -1;   // 0 teclado, 1 controle, 2 toque

        /// <summary>O cartão está na tela (ainda não usou a tecla).</summary>
        public bool Ativo => ativo;

        public void Configurar(Canvas canvas, Entrada entrada)
        {
            this.entrada = entrada;
            // no alto, no meio (o rodapé é do diálogo, da missão e dos avisos; o alto à direita é do vento e do relógio)
            // 08/12/2026 (pente fino de design): −18 → −71 — a −18 o cartão cobria o Réelo Rubi do status (170×42 a −21 no alto do meio) e a
            // ponta da barra de vida (até x 371); agora começa 8 un. abaixo do Rubi
            cartao = Pv.CartaoEm(canvas.transform, "instrucao_enredo", new Vector2(0.5f, 1f), new Vector2(0f, -71f), new Vector2(560f, 104f), null, 22f, 6f);
            var sobre = Pv.Sobretitulo(cartao, "Primeira vez? É assim que se joga", Pv.Laranja);
            UIUtil.Ancorar(sobre.rectTransform, new Vector2(0f, 1f), new Vector2(150f, -12f), new Vector2(400f, 16f));
            // a "tecla": botão laranja gordinho, sem clique (só mostra o que apertar)
            var sombra = Pv.Arredondado(cartao, "tecla_sombra", new Color(Pv.Tinta.r * 0.6f + Pv.Laranja.r * 0.4f, Pv.Tinta.g * 0.6f + Pv.Laranja.g * 0.4f, Pv.Tinta.b * 0.6f + Pv.Laranja.b * 0.4f, 0.35f), 14f);
            tecla = Pv.Arredondado(cartao, "tecla", Pv.Laranja, 14f).rectTransform;
            UIUtil.Ancorar(tecla, new Vector2(0f, 0.5f), new Vector2(22f, 3f), new Vector2(110f, 62f));
            UIUtil.Ancorar(sombra.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, -2f), new Vector2(110f, 62f));
            teclaTxt = Pv.Texto(tecla, "t", "E", 34, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(teclaTxt.rectTransform, 4);
            // 08/12/2026 (pente fino de design): com o estouro vertical o melhor-encaixe não encolhia — no celular "Continuar" a 34 (~145 un.)
            // não cabe nos 102 da tecla: quebrava e saía da tecla laranja. Agora encolhe para caber (até 12); a caixa fica com 42 de altura
            // (o "E" a 34 cabe; duas linhas só cabem abaixo do tamanho em que uma linha já cabe), para "Continuar" encolher inteiro numa
            // linha (≈23) em vez de partir a palavra
            teclaTxt.rectTransform.offsetMin = new Vector2(4f, 10f); teclaTxt.rectTransform.offsetMax = new Vector2(-4f, -10f);
            Pv.Caber(teclaTxt, 12, 34);
            linha1 = Pv.Texto(cartao, "linha1", "", 21, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(linha1.rectTransform, new Vector2(0f, 1f), new Vector2(150f, -32f), new Vector2(390f, 30f));
            linha1.resizeTextForBestFit = true; linha1.resizeTextMinSize = 14; linha1.resizeTextMaxSize = 21;
            linha2 = Pv.Texto(cartao, "linha2", "", 13, Pv.Mudo, TextAnchor.UpperLeft);
            UIUtil.Ancorar(linha2.rectTransform, new Vector2(0f, 1f), new Vector2(150f, -64f), new Vector2(390f, 34f));
            linha2.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var g in cartao.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;   // não segura clique nem toque
            cartao.gameObject.SetActive(false);
        }

        /// <summary>Mostra a instrução até o jogador usar a tecla (ou <paramref name="enquanto"/> virar falso).</summary>
        public void Mostrar(System.Func<bool> enquanto = null)
        {
            if (cartao == null) return;
            manter = enquanto;
            if (!ativo) Dialogo.AoAvancar += Usou;
            ativo = true;
            modo = -1;
            Atualizar();
            cartao.gameObject.SetActive(true);
        }

        public void Esconder()
        {
            if (ativo) Dialogo.AoAvancar -= Usou;
            ativo = false;
            if (cartao != null) cartao.gameObject.SetActive(false);
        }

        void Usou() => Esconder();

        void OnDestroy() { if (ativo) Dialogo.AoAvancar -= Usou; }

        void Update()
        {
            if (!ativo) return;
            if (manter != null && !manter()) { Esconder(); return; }
            Atualizar();
        }

        int Modo()
        {
            if (entrada == null) return 0;
            if (entrada.touchMode) return 2;
            return entrada.gamepadConnected && UnityEngine.InputSystem.Gamepad.current != null ? 1 : 0;
        }

        void Atualizar()
        {
            int m = Modo();
            if (m == modo) return;
            modo = m;
            if (m == 2)
            {
                teclaTxt.text = "Continuar";
                linha1.text = "Toque em <color=#ed7e2e>Continuar</color> para seguir a história";
                linha2.text = "Para mexer nas coisas do quarto, chegue perto e toque no botão Interagir.";
            }
            else if (m == 1)
            {
                teclaTxt.text = "A";
                linha1.text = "Aperte <color=#ed7e2e>A</color> para seguir a história";
                linha2.text = "Para mexer nas coisas do quarto, chegue perto e aperte X.";
            }
            else
            {
                teclaTxt.text = "E";
                linha1.text = "Aperte <color=#ed7e2e>E</color> para seguir a história";
                linha2.text = "O E passa as falas e, perto das coisas do quarto, mexe nelas. Enter também passa a fala.";   // 28/11/2026 (Eduardo: Espaço é só pulo)
            }
        }
    }
}
