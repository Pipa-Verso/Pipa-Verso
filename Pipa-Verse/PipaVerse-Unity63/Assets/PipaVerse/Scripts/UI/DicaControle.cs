using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>Texto de uma dica para uma forma de jogar (teclado, controle ou toque).</summary>
    [System.Serializable]
    public class TextoDicaControle
    {
        /// <summary>O que vai escrito na "tecla" laranja (ex.: "Shift", "LB").</summary>
        public string tecla = "";
        /// <summary>Frase principal (aceita rich text, ex.: &lt;color=#ed7e2e&gt;Shift&lt;/color&gt;).</summary>
        public string linha1 = "";
        /// <summary>Complemento menor, em cinza.</summary>
        public string linha2 = "";
    }

    /// <summary>Uma dica de controle do arquivo Resources/Hud/dicas_controle.json.</summary>
    [System.Serializable]
    public class DefDicaControle
    {
        public string id = "";
        public string sobretitulo = "Dica de controle";
        /// <summary>Quanto tempo a dica fica na tela (só conta o tempo visível; escondida por diálogo/balão o relógio para).</summary>
        public float segundosNaTela = 8f;
        /// <summary>Quantas vezes, no máximo, aparece numa sessão de jogo (0 = sem limite).</summary>
        public int vezesPorSessao = 3;
        /// <summary>Espera mínima entre uma aparição e a próxima da mesma dica.</summary>
        public float segundosEntreRepeticoes = 60f;
        public TextoDicaControle teclado = new TextoDicaControle(), controle = new TextoDicaControle(), toque = new TextoDicaControle();
    }

    /// <summary>Raiz do arquivo de configuração das dicas.</summary>
    [System.Serializable]
    public class ConfigDicasControle
    {
        /// <summary>Respiro entre uma dica que sai e a próxima da fila.</summary>
        public float segundosEntreDicas = 1.5f;
        /// <summary>Duração do aparecer/sumir (0 = sem animação).</summary>
        public float segundosFade = 0.2f;
        public List<DefDicaControle> dicas = new List<DefDicaControle>();
    }

    /// <summary>
    /// 11/11/2026 (Eduardo: o jogador anda pela cidade sem saber como correr) — sistema GENÉRICO de dica de controle no visual
    /// Pipaverso: cartão de papel com a "tecla" laranja (igual ao <see cref="InstrucaoEnredo"/>) e a frase da plataforma em uso
    /// (teclado, controle ou toque; troca sozinha se o jogador mudar). Regras:
    ///  · UMA dica por vez; pedidos enquanto outra está na tela entram numa fila (sem repetir o mesmo id);
    ///  · o cartão "dica_controle" é filho direto do Canvas do HUD e entra na pilha do rodapé do <see cref="HudUI"/> — nunca fica
    ///    por cima da fala, do aviso de tecla, da dica nem do cartão da missão;
    ///  · some (e o relógio para) enquanto <see cref="bloqueio"/> for verdadeiro (diálogo, cutscene, menus…) ou enquanto algum
    ///    balão de fala (<see cref="BalaoCartoon"/>) estiver em cima dele;
    ///  · <see cref="Aprendeu"/> grava pelo <see cref="marcarAprendida"/> (o Jogo guarda no save) e a dica nunca mais aparece;
    ///  · sem aprender, aparece no máximo <see cref="DefDicaControle.vezesPorSessao"/> vezes por sessão, com espera entre elas.
    /// Textos e tempos em Resources/Hud/dicas_controle.json. Uso: <c>dicas.Pedir("correr")</c>, <c>dicas.Aprendeu("correr")</c>.
    /// </summary>
    public class DicaControle : MonoBehaviour
    {
        const string ARQUIVO = "Hud/dicas_controle";
        /// <summary>Nome do cartão (é por este nome que o HudUI empilha no rodapé).</summary>
        public const string NOME_CARTAO = "dica_controle";
        const float ALTURA = 72f, LARG_MIN = 420f, LARG_MAX = 620f, TECLA_MIN = 64f, TECLA_MAX = 150f;

        /// <summary>Verdadeiro = nenhuma dica pode estar na tela agora (o Jogo liga: diálogo, cutscene, mapa, bag, transição…).</summary>
        public System.Func<bool> bloqueio;
        /// <summary>A dica já foi aprendida (lido do save). Nulo = nunca aprendida.</summary>
        public System.Func<string, bool> jaAprendida;
        /// <summary>Grava no save que o jogador aprendeu a dica.</summary>
        public System.Action<string> marcarAprendida;

        ConfigDicasControle config = new ConfigDicasControle();
        Entrada entrada;
        RectTransform cartao, tecla, teclaSombra;
        CanvasGroup grupo;
        Text sobre, teclaTxt, linha1, linha2;

        class Pedido { public DefDicaControle def; public System.Func<bool> enquanto; }
        readonly List<Pedido> fila = new List<Pedido>();
        Pedido atual;
        float resta, respiro, alfa;
        int modo = -1;   // 0 teclado, 1 controle, 2 toque
        readonly Dictionary<string, int> vezes = new Dictionary<string, int>();
        readonly Dictionary<string, float> ultimaVez = new Dictionary<string, float>();
        readonly HashSet<string> aprendidasSessao = new HashSet<string>();

        /// <summary>Configuração lida do arquivo (para quem precisa dos tempos).</summary>
        public ConfigDicasControle Config => config;
        /// <summary>Id da dica na tela (ou esperando desbloquear); "" = nenhuma.</summary>
        public string Atual => atual != null ? atual.def.id : "";
        /// <summary>A dica <paramref name="id"/> está na vez (na tela ou só escondida por um bloqueio).</summary>
        public bool Mostrando(string id) => atual != null && atual.def.id == id;
        /// <summary>A dica está visível neste quadro.</summary>
        public string TextoToque { get; private set; }
        public bool Visivel => cartao != null && cartao.gameObject.activeSelf && alfa > 0.01f;

        public void Configurar(Canvas canvas, Entrada entrada)
        {
            this.entrada = entrada;
            var ta = Resources.Load<TextAsset>(ARQUIVO);
            if (ta != null)
            {
                try { config = JsonUtility.FromJson<ConfigDicasControle>(ta.text) ?? new ConfigDicasControle(); }
                catch (System.Exception e) { Debug.LogWarning($"[DicaControle] {ARQUIVO}.json ilegível: {e.Message}"); }
            }
            else Debug.LogWarning($"[DicaControle] falta Resources/{ARQUIVO}.json");
            config.dicas ??= new List<DefDicaControle>();

            cartao = Pv.CartaoEm(canvas.transform, NOME_CARTAO, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(LARG_MIN, ALTURA), null, 20f, 5f);
            grupo = cartao.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false; grupo.interactable = false;
            var corSombra = new Color(Pv.Tinta.r * 0.6f + Pv.Laranja.r * 0.4f, Pv.Tinta.g * 0.6f + Pv.Laranja.g * 0.4f, Pv.Tinta.b * 0.6f + Pv.Laranja.b * 0.4f, 0.35f);
            teclaSombra = Pv.Arredondado(cartao, "tecla_sombra", corSombra, 12f).rectTransform;
            tecla = Pv.Arredondado(cartao, "tecla", Pv.Laranja, 12f).rectTransform;
            teclaTxt = Pv.Texto(tecla, "t", "", 24, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(teclaTxt.rectTransform, 4);
            teclaTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            sobre = Pv.Sobretitulo(cartao, "Dica de controle", Pv.Laranja);
            linha1 = Pv.Texto(cartao, "linha1", "", 19, Pv.Tinta, TextAnchor.MiddleLeft, true);
            linha1.resizeTextForBestFit = true; linha1.resizeTextMinSize = 13; linha1.resizeTextMaxSize = 19;
            linha2 = Pv.Texto(cartao, "linha2", "", 12, Pv.Mudo, TextAnchor.MiddleLeft);
            linha2.horizontalOverflow = HorizontalWrapMode.Wrap;
            // 08/12/2026: a linha2 fica em 12 (descia até 10, abaixo do mínimo) e quebra em quantas linhas precisar; o cartão cresce (AtualizarTexto)
            linha2.resizeTextForBestFit = false;
            foreach (var g in cartao.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;   // não segura clique nem toque
            cartao.gameObject.SetActive(false);
        }

        /// <summary>Definição da dica <paramref name="id"/> no arquivo (null se não existe).</summary>
        public DefDicaControle Def(string id)
        {
            foreach (var d in config.dicas) if (d != null && d.id == id) return d;
            return null;
        }

        /// <summary>Já aprendida (no save ou nesta sessão).</summary>
        public bool Aprendida(string id) => aprendidasSessao.Contains(id) || (jaAprendida != null && jaAprendida(id));

        /// <summary>
        /// Pede para mostrar a dica <paramref name="id"/>. Volta falso (e não faz nada) se ela já foi aprendida, já está na tela ou
        /// na fila, passou do limite da sessão ou ainda está na espera entre repetições. <paramref name="enquanto"/> (opcional):
        /// enquanto for verdadeiro a dica vale; virou falso, ela sai (sem contar como aprendida).
        /// </summary>
        public bool Pedir(string id, System.Func<bool> enquanto = null)
        {
            var d = Def(id);
            if (d == null || cartao == null || Aprendida(id)) return false;
            if (Mostrando(id)) return false;
            foreach (var p in fila) if (p.def.id == id) return false;
            if (!PodeRepetir(d)) return false;
            fila.Add(new Pedido { def = d, enquanto = enquanto });
            return true;
        }

        /// <summary>Pode aparecer de novo agora (limite por sessão e espera entre repetições).</summary>
        public bool PodeRepetir(DefDicaControle d)
        {
            vezes.TryGetValue(d.id, out int n);
            if (d.vezesPorSessao > 0 && n >= d.vezesPorSessao) return false;
            return !ultimaVez.TryGetValue(d.id, out float t) || Time.unscaledTime - t >= d.segundosEntreRepeticoes;
        }

        /// <summary>O jogador fez o que a dica ensina: some na hora, grava no save e não aparece mais.</summary>
        public void Aprendeu(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            fila.RemoveAll(p => p.def.id == id);
            if (Mostrando(id)) Encerrar();
            if (aprendidasSessao.Add(id) && !(jaAprendida != null && jaAprendida(id))) marcarAprendida?.Invoke(id);
        }

        /// <summary>Tira a dica da tela/da fila sem marcar como aprendida.</summary>
        public void Cancelar(string id)
        {
            fila.RemoveAll(p => p.def.id == id);
            if (Mostrando(id)) Encerrar();
        }

        void Encerrar()
        {
            if (atual != null) ultimaVez[atual.def.id] = Time.unscaledTime;
            atual = null;
            respiro = config.segundosEntreDicas;
            alfa = 0f;
            if (cartao != null) cartao.gameObject.SetActive(false);
        }

        void Update()
        {
            if (cartao == null) return;
            float dt = Time.unscaledDeltaTime;
            if (atual != null && atual.enquanto != null && !atual.enquanto()) { Cancelar(atual.def.id); return; }
            if (atual == null)
            {
                if (respiro > 0f) { respiro -= dt; return; }
                if (fila.Count == 0) return;
                atual = fila[0]; fila.RemoveAt(0);
                if (Aprendida(atual.def.id)) { atual = null; return; }
                resta = Mathf.Max(0.5f, atual.def.segundosNaTela);
                vezes.TryGetValue(atual.def.id, out int n); vezes[atual.def.id] = n + 1;
                modo = -1;
            }

            bool escondida = (bloqueio != null && bloqueio()) || BalaoCartoon.AlgumSobre(cartao);
            if (!escondida) resta -= dt;   // o relógio só anda com a dica visível
            if (resta <= 0f) { Encerrar(); return; }
            AtualizarTexto();
            float fade = config.segundosFade;
            float alvo = escondida || resta < fade ? 0f : 1f;
            alfa = fade <= 0f ? alvo : Mathf.MoveTowards(alfa, alvo, dt / fade);
            grupo.alpha = entrada.touchMode ? 0f : alfa;
            // fica ativo (para o rodapé reservar o lugar) só enquanto aparece; escondida sai da pilha
            bool ativo = !escondida || alfa > 0.01f;
            if (cartao.gameObject.activeSelf != ativo) cartao.gameObject.SetActive(ativo);
        }

        int Modo()
        {
            if (entrada == null) return 0;
            if (entrada.touchMode) return 2;
            return entrada.gamepadConnected && UnityEngine.InputSystem.Gamepad.current != null ? 1 : 0;
        }

        void AtualizarTexto()
        {
            int m = Modo();
            if (m == modo) return;
            modo = m;
            var d = atual.def;
            var t = m == 2 ? d.toque : m == 1 ? d.controle : d.teclado;
            t ??= d.teclado ?? new TextoDicaControle();
            if (entrada.touchMode)
            {
                TextoToque = (t.linha1 + " " + t.linha2).Trim().Replace("<color=#ed7e2e>", "").Replace("</color>", "");
                return;
            }
            sobre.text = d.sobretitulo;
            teclaTxt.text = t.tecla;
            linha1.text = t.linha1;
            linha2.text = t.linha2;
            // a tecla cresce com o texto ("Shift", "Analógico"); o cartão cresce com a frase
            float wTecla = Mathf.Clamp(teclaTxt.preferredWidth + 28f, TECLA_MIN, TECLA_MAX);
            float x0 = 18f + wTecla + 16f;
            linha1.resizeTextForBestFit = false;
            float wTexto = Mathf.Max(linha1.preferredWidth, linha2.preferredWidth);   // 08/12/2026: sem o × 0,95 (a linha2 não encolhe mais)
            linha1.resizeTextForBestFit = true;
            float w = Mathf.Clamp(x0 + wTexto + 22f, LARG_MIN, LARG_MAX);
            float wCol = w - x0 - 18f;
            // 08/12/2026 (pente fino de design, visto no Play: "A pipa vai para o lado do mouse e baixa o bico: é assim que se corta outra
            // linha." tinha a última linha ABAIXO da borda do cartão): a linha2 longa (460 un. numa coluna de 418; a do Q, 588 em 504)
            // quebrava em 2 linhas numa caixa de 1 (16 un.) num
            // cartão de altura fixa; agora a caixa da linha2 tem a altura das linhas dela e o cartão cresce junto, com a mesma margem de
            // baixo do cartão de 1 linha (6 un. abaixo da caixa)
            var cfg2 = linha2.GetGenerationSettings(new Vector2(wCol, 0f));
            float h2 = Mathf.Max(16f, Mathf.Ceil(linha2.cachedTextGeneratorForLayout.GetPreferredHeight(linha2.text, cfg2) / linha2.pixelsPerUnit));
            cartao.sizeDelta = new Vector2(w, Mathf.Max(ALTURA, 50f + h2 + 6f));
            UIUtil.Ancorar(tecla, new Vector2(0f, 0.5f), new Vector2(18f, 3f), new Vector2(wTecla, 46f));
            UIUtil.Ancorar(teclaSombra, new Vector2(0f, 0.5f), new Vector2(18f, -2f), new Vector2(wTecla, 46f));
            UIUtil.Ancorar(sobre.rectTransform, new Vector2(0f, 1f), new Vector2(x0, -9f), new Vector2(wCol, 15f));
            UIUtil.Ancorar(linha1.rectTransform, new Vector2(0f, 1f), new Vector2(x0, -25f), new Vector2(wCol, 24f));
            UIUtil.Ancorar(linha2.rectTransform, new Vector2(0f, 1f), new Vector2(x0, -50f), new Vector2(wCol, h2));
        }
    }
}
