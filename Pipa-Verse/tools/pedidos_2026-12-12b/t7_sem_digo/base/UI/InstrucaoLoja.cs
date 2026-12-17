using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Dica "como comprar" na entrada das lojas (Reelo Pipas, Reelo Wear, Barbearia da Quebrada, Reelo Bikes e Reelo Skate).
    /// 11/11/2026 (tarefa 1): cartão de papel no visual Pipaverso, com os passos numerados em bolinhas laranja.
    /// 18/11/2026 (Eduardo, tarefa 3: "tinha que aparecer do lado, não assim, trancando a tela"): deixou de ser o cartão
    /// grandão no alto do meio (600 px, 5 passos longos) e virou uma DICA DE CANTO compacta na coluna da esquerda, logo abaixo
    /// do Réelo Coin (<see cref="ConfigInstrucaoLoja.margemTopo"/>), com 300 px, 3–4 passos curtos e uma barrinha de tempo no pé
    /// no lugar do "some sozinho em N s". Não segura clique nem toque, entra com um fade curto e nunca cobre o meio da tela; desce
    /// para baixo do nome da área quando ele aparece no mesmo canto e some (com o tempo parado) se um balão de fala passar por cima.
    /// As teclas saem da plataforma em uso (teclado / controle / toque) e trocam sozinhas se o jogador mudar. Só mostra; não
    /// compra nada nem mexe no estado (quem decide quando mostrar e conta as entradas é o Jogo, em JogoInstrucaoLoja.cs).
    /// Textos e números: <see cref="ConfigInstrucaoLoja"/>.
    /// </summary>
    public class InstrucaoLoja : MonoBehaviour
    {
        /// <summary>Laranja escuro para TEXTO sobre o papel (o laranja do botão, #ff9d45, dá só 2,1:1 de contraste no papel).</summary>
        static readonly Color LaranjaTexto = new Color(0.69f, 0.33f, 0.04f);   // #b0540a ≈ 5,0:1 no #fffaf0

        RectTransform cartao, conteudo, barraFill;
        CanvasGroup grupo;
        Text sobre, titulo;
        Entrada entrada;
        ConfigInstrucaoLoja cfg;
        System.Func<bool> manter, suspenso;
        readonly List<GameObject> linhas = new List<GameObject>();
        string loja;
        bool ativo, automatico;
        float restante, total, fade;
        Canvas canvasHud;
        /// <summary>Nome da área (bairro/rua, GTA4.NomeAreaHud): aparece uns segundos no mesmo canto; a dica desce para baixo dele.</summary>
        CanvasGroup nomeArea; RectTransform[] nomeAreaTextos; float proxBuscaNome;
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
            canvasHud = canvas;
            this.cfg = cfg != null ? cfg : ConfigInstrucaoLoja.Carregar();
            manter = manterAberto;
            suspenso = esconderUmInstante;
            // coluna da esquerda, embaixo do retrato/vida/Réelo Coin do HUD (o Coin termina a 99 px do topo na referência 1280x720);
            // o meio da tela fica livre para o personagem e a loja, o alto do meio é do Réelo Rubi e o alto à direita do vento/relógio
            cartao = Pv.CartaoEm(canvas.transform, "instrucao_loja", new Vector2(0f, 1f), new Vector2(this.cfg.margemEsquerda, -this.cfg.margemTopo), new Vector2(this.cfg.largura, 160f), null, 18f, 4f);
            grupo = cartao.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false; grupo.interactable = false;
            conteudo = UIUtil.Vazio(cartao, "conteudo");
            UIUtil.Esticar(conteudo);
            sobre = Pv.Sobretitulo(cartao, this.cfg.sobretitulo, LaranjaTexto);
            titulo = Pv.Texto(cartao, "titulo", "", this.cfg.fonteTitulo, Pv.Tinta, TextAnchor.MiddleLeft, true);
            titulo.horizontalOverflow = HorizontalWrapMode.Wrap;
            // barrinha do tempo que falta (substitui o "some sozinho em N s" do rodapé)
            var trilho = Pv.Arredondado(cartao, "tempo", Pv.Trilho, 2f).rectTransform;
            trilho.anchorMin = new Vector2(0f, 0f); trilho.anchorMax = new Vector2(1f, 0f); trilho.pivot = new Vector2(0.5f, 0f);
            trilho.offsetMin = new Vector2(16f, 9f); trilho.offsetMax = new Vector2(-16f, 13f);
            barraFill = Pv.Arredondado(trilho, "resta", Pv.Laranja, 2f).rectTransform;
            barraFill.anchorMin = Vector2.zero; barraFill.anchorMax = Vector2.one; barraFill.pivot = new Vector2(0f, 0.5f);
            barraFill.offsetMin = barraFill.offsetMax = Vector2.zero;
            NaoSegura();
            cartao.gameObject.SetActive(false);
        }

        /// <summary>Mostra o cartão da loja. <paramref name="sozinho"/> = aberto pela entrada (some no tempo da config).</summary>
        public void Mostrar(string id, bool sozinho)
        {
            if (cartao == null || cfg.De(id) == null) return;
            loja = id;
            automatico = sozinho;
            total = restante = Mathf.Max(1f, cfg.segundosNaTela);
            ativo = true;
            modo = -1;
            fade = 0f;
            cartao.anchoredPosition = new Vector2(cfg.margemEsquerda, -cfg.margemTopo);
            Montar();
            Barra();
            cartao.SetAsLastSibling();
            cartao.gameObject.SetActive(true);
            grupo.alpha = cfg.segundosFade > 0f ? 0f : 1f;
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
            // pausa/fala/cena, ou um balão de fala (vendedor, morador) por cima da dica: ela some e o tempo para, como a DicaControle
            bool parado = (suspenso != null && suspenso()) || BalaoCartoon.AlgumSobre(cartao);
            if (cartao.gameObject.activeSelf == parado) cartao.gameObject.SetActive(!parado);
            if (parado) return;
            float dt = Time.unscaledDeltaTime;
            restante -= dt;
            if (restante <= 0f) { Esconder(); return; }
            // entra e sai com um fade curto (os últimos segundosFade antes de sumir)
            fade += dt;
            float f = cfg.segundosFade > 0f ? Mathf.Clamp01(Mathf.Min(fade, restante) / cfg.segundosFade) : 1f;
            grupo.alpha = f;
            Barra();
            DesviarNomeArea(dt);
            if (Modo() != modo) Montar();
        }

        /// <summary>
        /// O nome da área (bairro/rua) entra no canto de cima à esquerda por uns segundos, na mesma coluna da dica: enquanto ele
        /// está visível a dica desce para logo abaixo dele (e volta depois), para um não ficar por cima do outro.
        /// </summary>
        void DesviarNomeArea(float dt)
        {
            if (nomeArea == null && Time.unscaledTime >= proxBuscaNome)
            {
                proxBuscaNome = Time.unscaledTime + 2f;
                var go = GameObject.Find("NomeArea");
                if (go != null)
                {
                    nomeArea = go.GetComponent<CanvasGroup>();
                    var ts = go.GetComponentsInChildren<Text>(true);
                    nomeAreaTextos = new RectTransform[ts.Length];
                    for (int i = 0; i < ts.Length; i++) nomeAreaTextos[i] = ts[i].rectTransform;
                }
            }
            float topo = cfg.margemTopo;
            if (nomeArea != null && nomeArea.alpha > 0.01f && canvasHud != null && nomeAreaTextos != null)
            {
                float esc = canvasHud.scaleFactor > 0f ? canvasHud.scaleFactor : 1f, baixo = float.PositiveInfinity;
                var c = new Vector3[4];
                foreach (var r in nomeAreaTextos) { if (r == null || !r.gameObject.activeInHierarchy) continue; r.GetWorldCorners(c); baixo = Mathf.Min(baixo, c[0].y); }
                if (!float.IsInfinity(baixo)) topo = Mathf.Max(topo, (Screen.height - baixo) / esc + 8f);
            }
            var p = cartao.anchoredPosition;
            float alvo = -topo;
            if (!Mathf.Approximately(p.y, alvo)) cartao.anchoredPosition = new Vector2(cfg.margemEsquerda, Mathf.MoveTowards(p.y, alvo, 900f * dt));
        }

        void Barra()
        {
            if (barraFill == null) return;
            barraFill.anchorMax = new Vector2(total > 0f ? Mathf.Clamp01(restante / total) : 0f, 1f);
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
            const float MARGEM = 16f, BOLA = 20f, VAO = 8f;
            float w = cfg.largura;
            float textoX = MARGEM + BOLA + VAO, textoW = w - textoX - MARGEM;
            float y = -12f;
            sobre.text = Espacado(string.IsNullOrEmpty(l.sobretitulo) ? cfg.sobretitulo : l.sobretitulo);   // caixa alta espaçada, como o Pv.Sobretitulo (a config pode ter mudado)
            UIUtil.Ancorar(sobre.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(w - 2f * MARGEM, 14f));
            y -= 16f;
            titulo.text = Fichas(l.titulo, modo);
            float ht = Altura(titulo, w - 2f * MARGEM);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(w - 2f * MARGEM, ht));
            y -= ht + 6f;
            for (int i = 0; i < l.passos.Length; i++)
            {
                var bola = Pv.Arredondado(conteudo, "bola_" + (i + 1), Pv.Laranja, BOLA * 0.5f);
                UIUtil.Ancorar(bola.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(BOLA, BOLA));
                // número em tinta no laranja (branco no #ff9d45 dava 2,1:1; tinta dá 7,9:1)
                var n = Pv.Texto(bola.rectTransform, "n", (i + 1).ToString(), 13, Pv.Tinta, TextAnchor.MiddleCenter, true);
                UIUtil.Esticar(n.rectTransform);
                var t = Pv.Texto(conteudo, "passo_" + (i + 1), Fichas(l.passos[i], modo), cfg.fontePasso, Pv.Tinta, TextAnchor.UpperLeft);
                t.fontStyle = FontStyle.Normal;
                t.lineSpacing = 0.95f;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                float h = Mathf.Max(BOLA, Altura(t, textoW));
                // primeira linha do texto na altura do meio da bolinha
                UIUtil.Ancorar(t.rectTransform, new Vector2(0f, 1f), new Vector2(textoX, y - 1f), new Vector2(textoW, h));
                linhas.Add(bola.gameObject);
                linhas.Add(t.gameObject);
                y -= h + 5f;
            }
            string rodape = modo == 2 ? cfg.rodapeToque : modo == 1 ? cfg.rodapeControle : cfg.rodapeTeclado;
            if (!string.IsNullOrEmpty(rodape))
            {
                y -= 1f;
                var r = Pv.Texto(conteudo, "rodape", Fichas(rodape.Replace("{abre}", string.IsNullOrEmpty(l.oQueAbre) ? "a compra" : l.oQueAbre), modo), cfg.fonteRodape, Pv.Mudo, TextAnchor.UpperLeft);
                r.fontStyle = FontStyle.Normal;
                r.horizontalOverflow = HorizontalWrapMode.Wrap;
                r.verticalOverflow = VerticalWrapMode.Overflow;
                float hr = Altura(r, w - 2f * MARGEM);
                UIUtil.Ancorar(r.rectTransform, new Vector2(0f, 1f), new Vector2(MARGEM, y), new Vector2(w - 2f * MARGEM, hr));
                linhas.Add(r.gameObject);
                y -= hr;
            }
            y -= 4f + 4f + 9f;   // respiro + barrinha do tempo (4) + margem de baixo (9)
            cartao.sizeDelta = new Vector2(w, -y);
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
