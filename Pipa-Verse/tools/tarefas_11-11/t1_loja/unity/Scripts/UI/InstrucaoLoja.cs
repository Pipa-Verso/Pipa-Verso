using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// 11/11/2026 (Eduardo, tarefa 1): cartão "como comprar" logo na entrada das lojas (Reelo Pipas, Reelo Wear, Reelo Bikes e
    /// Reelo Skate). Cartão de papel no alto, no meio da tela, no visual Pipaverso (igual ao <see cref="InstrucaoEnredo"/>):
    /// sobretítulo laranja, nome da loja na Lilita e os passos numerados em bolinhas laranja. As teclas saem da plataforma
    /// em uso (teclado / controle / toque) e trocam sozinhas se o jogador mudar. Só mostra; não compra nada nem mexe no estado
    /// (quem decide quando mostrar e conta as entradas é o Jogo, em JogoInstrucaoLoja.cs). Textos e números: <see cref="ConfigInstrucaoLoja"/>.
    /// </summary>
    public class InstrucaoLoja : MonoBehaviour
    {
        RectTransform cartao, conteudo;
        Text sobre, titulo;
        Entrada entrada;
        ConfigInstrucaoLoja cfg;
        System.Func<bool> manter, suspenso;
        readonly List<GameObject> linhas = new List<GameObject>();
        string loja;
        bool ativo, automatico;
        float restante;
        int modo = -1;   // 0 teclado, 1 controle, 2 toque

        /// <summary>Plataforma forçada (fotos de conferência fora do Play): -1 = a da entrada.</summary>
        public int modoForcado = -1;

        /// <summary>O cartão está valendo (pode estar escondido um instante por pausa/fala).</summary>
        public bool Ativo => ativo;
        /// <summary>Loja cujo texto está no cartão.</summary>
        public string Loja => loja;
        /// <summary>O cartão em si (para fotos de conferência).</summary>
        public RectTransform Cartao => cartao;

        /// <param name="manterAberto">Falso = some de vez (saiu da loja, abriu a compra).</param>
        /// <param name="esconderUmInstante">Verdadeiro = fica escondido e o tempo para (pausa, fala, cena).</param>
        public void Configurar(Canvas canvas, Entrada entrada, ConfigInstrucaoLoja cfg, System.Func<bool> manterAberto = null, System.Func<bool> esconderUmInstante = null)
        {
            this.entrada = entrada;
            this.cfg = cfg != null ? cfg : ConfigInstrucaoLoja.Carregar();
            manter = manterAberto;
            suspenso = esconderUmInstante;
            // no alto, no meio (o rodapé é do aviso "E comprar", do nome da loja e da missão; o alto à direita, das moedas)
            cartao = Pv.CartaoEm(canvas.transform, "instrucao_loja", new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(this.cfg.largura, 200f), null, 22f, 6f);
            conteudo = UIUtil.Vazio(cartao, "conteudo");
            UIUtil.Esticar(conteudo);
            sobre = Pv.Sobretitulo(cartao, this.cfg.sobretitulo, Pv.Laranja);
            titulo = Pv.Texto(cartao, "titulo", "", this.cfg.fonteTitulo, Pv.Tinta, TextAnchor.MiddleLeft, true);
            titulo.horizontalOverflow = HorizontalWrapMode.Wrap;
            NaoSegura();
            cartao.gameObject.SetActive(false);
        }

        /// <summary>Mostra o cartão da loja. <paramref name="sozinho"/> = aberto pela entrada (some no tempo da config).</summary>
        public void Mostrar(string id, bool sozinho)
        {
            if (cartao == null || cfg.De(id) == null) return;
            loja = id;
            automatico = sozinho;
            restante = Mathf.Max(1f, cfg.segundosNaTela);
            ativo = true;
            modo = -1;
            Montar();
            cartao.SetAsLastSibling();
            cartao.gameObject.SetActive(true);
        }

        /// <summary>Tecla de ajuda: mostra (pelo mesmo tempo) ou esconde.</summary>
        public void Alternar(string id)
        {
            if (ativo && loja == id) Esconder();
            else Mostrar(id, false);
        }

        public void Esconder()
        {
            ativo = false;
            if (cartao != null) cartao.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!ativo) return;
            if (manter != null && !manter()) { Esconder(); return; }
            bool parado = suspenso != null && suspenso();
            if (cartao.gameObject.activeSelf == parado) cartao.gameObject.SetActive(!parado);
            if (parado) return;
            restante -= Time.unscaledDeltaTime;
            if (restante <= 0f) { Esconder(); return; }
            if (Modo() != modo) Montar();
        }

        int Modo()
        {
            if (modoForcado >= 0) return modoForcado;
            if (entrada == null) return 0;
            if (entrada.touchMode) return 2;
            return entrada.gamepadConnected && UnityEngine.InputSystem.Gamepad.current != null ? 1 : 0;
        }

        /// <summary>Troca as fichas pelas teclas reais da plataforma.</summary>
        string Fichas(string s, int m)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string interagir = m == 2 ? "Interagir" : m == 1 ? "X" : "E";
            string bag = m == 2 ? "botão Bag" : m == 1 ? "Start" : Entrada.NomeTeclaInventario;
            string clique = m == 2 ? "Toque" : "Clique";
            string fechar = m == 2 ? "Fechar" : m == 1 ? "Start" : "Esc";
            return s.Replace("{interagir}", interagir).Replace("{bag}", bag).Replace("{clique}", clique).Replace("{fechar}", fechar)
                .Replace("{ajuda}", Entrada.NomeTecla(cfg.teclaAjuda)).Replace("{vagas}", Entrada.LetrasVagas())
                .Replace("{segundos}", Mathf.RoundToInt(cfg.segundosNaTela).ToString());
        }

        /// <summary>Monta os passos e ajusta a altura do cartão ao texto (nada sai do papel).</summary>
        void Montar()
        {
            modo = Modo();
            var l = cfg.De(loja);
            if (l == null) return;
            foreach (var g in linhas) if (g != null) Destroy(g);
            linhas.Clear();
            const float MARGEM = 20f, BOLA = 24f, VAO = 10f;
            float w = cfg.largura;
            float textoX = MARGEM + BOLA + VAO, textoW = w - textoX - MARGEM;
            float y = -14f;
            sobre.text = Espacado(string.IsNullOrEmpty(l.sobretitulo) ? cfg.sobretitulo : l.sobretitulo);   // caixa alta espaçada, como o Pv.Sobretitulo (a config pode ter mudado)
            UIUtil.Ancorar(sobre.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(w - 2f * MARGEM, 16f));
            y -= 20f;
            titulo.text = Fichas(l.titulo, modo);
            float ht = Altura(titulo, w - 2f * MARGEM);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(w - 2f * MARGEM, ht));
            y -= ht + 8f;
            for (int i = 0; i < l.passos.Length; i++)
            {
                var bola = Pv.Arredondado(conteudo, "bola_" + (i + 1), Pv.Laranja, BOLA * 0.5f);
                UIUtil.Ancorar(bola.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(BOLA, BOLA));
                var n = Pv.Texto(bola.rectTransform, "n", (i + 1).ToString(), 15, Color.white, TextAnchor.MiddleCenter, true);
                UIUtil.Esticar(n.rectTransform);
                var t = Pv.Texto(conteudo, "passo_" + (i + 1), Fichas(l.passos[i], modo), cfg.fontePasso, Pv.Tinta, TextAnchor.UpperLeft);
                t.fontStyle = FontStyle.Normal;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                float h = Mathf.Max(BOLA, Altura(t, textoW));
                // primeira linha do texto na altura do meio da bolinha
                UIUtil.Ancorar(t.rectTransform, new Vector2(0f, 1f), new Vector2(textoX, y - 3f), new Vector2(textoW, h));
                linhas.Add(bola.gameObject);
                linhas.Add(t.gameObject);
                y -= h + 7f;
            }
            string rodape = modo == 2 ? cfg.rodapeToque : modo == 1 ? cfg.rodapeControle : cfg.rodapeTeclado;
            if (!string.IsNullOrEmpty(rodape))
            {
                y -= 3f;
                var r = Pv.Texto(conteudo, "rodape", Fichas(rodape.Replace("{abre}", string.IsNullOrEmpty(l.oQueAbre) ? "a compra" : l.oQueAbre), modo), cfg.fonteRodape, Pv.Mudo, TextAnchor.UpperLeft);
                r.fontStyle = FontStyle.Normal;
                r.horizontalOverflow = HorizontalWrapMode.Wrap;
                r.verticalOverflow = VerticalWrapMode.Overflow;
                float hr = Altura(r, w - 2f * MARGEM);
                UIUtil.Ancorar(r.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(w - 2f * MARGEM, hr));
                linhas.Add(r.gameObject);
                y -= hr;
            }
            cartao.sizeDelta = new Vector2(w, -y + 16f);
            NaoSegura();
        }

        static string Espacado(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in s.ToUpperInvariant()) { sb.Append(c); if (c != ' ') sb.Append(' '); }
            return sb.ToString();
        }

        /// <summary>Altura que o texto ocupa nesta largura (o mesmo cálculo do aviso do HUD).</summary>
        static float Altura(Text t, float largura)
        {
            var g = t.GetGenerationSettings(new Vector2(largura, 0f));
            float ppu = t.pixelsPerUnit > 0f ? t.pixelsPerUnit : 1f;
            return Mathf.Ceil(t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, g) / ppu) + 2f;
        }

        /// <summary>O cartão não segura clique nem toque (o jogador anda e clica atrás dele).</summary>
        void NaoSegura()
        {
            foreach (var g in cartao.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        }
    }
}
