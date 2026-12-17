using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse.UI
{
    /// <summary>
    /// 11/11/2026 (Eduardo, tarefa 1): textos e números do dica "como comprar" que aparece logo na entrada das lojas (18/11/2026: dica de canto à esquerda, textos curtos)
    /// (<see cref="InstrucaoLoja"/>). O asset fica em Resources/UI/ConfigInstrucaoLoja; sem o asset valem os padrões daqui.
    /// Fichas (tokens) trocadas pela tecla real de cada plataforma: {interagir} {bag} {clique} {fechar} {ajuda} {vagas} {segundos}.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/UI/Instrução das lojas", fileName = "ConfigInstrucaoLoja")]
    public class ConfigInstrucaoLoja : ScriptableObject
    {
        /// <summary>Texto de uma loja: título e passos (um por linha numerada).</summary>
        [System.Serializable]
        public class Loja
        {
            [Tooltip("Id da loja no jogo: pipas, roupas, barbearia, bicicletaria, skate (a casa fica de fora).")]
            public string id;
            public string titulo;
            [Tooltip("Sobretítulo só desta loja (vazio = o geral).")]
            public string sobretitulo = "";
            [Tooltip("O que abre, no rodapé ({abre}); vazio = \"a compra\".")]
            public string oQueAbre = "";
            [TextArea(2, 4)] public string[] passos;
        }

        [Header("Quando aparece")]
        [Tooltip("Segundos na tela antes de sumir sozinho (o tempo para com o jogo pausado ou em fala).")]
        public float segundosNaTela = 18f;
        [Tooltip("Quantas entradas em cada loja mostram o cartão sozinho (depois só com a tecla de ajuda).")]
        public int vezesPorLoja = 3;
        [Tooltip("Espera depois do escurecimento da porta antes de mostrar (s).")]
        public float atrasoAoEntrar = 0.4f;
        [Tooltip("Tecla que mostra/esconde o cartão dentro da loja (fora da loja o H continua sendo a ajuda de controles).")]
        public Key teclaAjuda = Key.H;

        [Header("Cartão (dica de canto, 18/11/2026)")]
        [Tooltip("Largura da dica (referência 1280x720). 18/11: 600 → 300, coluna da esquerda.")]
        public float largura = 300f;
        /// <summary>Distância (px) do topo da tela até a dica: abaixo do Réelo Coin do HUD (que termina a 99 px).</summary>
        public float margemTopo = 112f;
        /// <summary>Distância (px) da borda esquerda da tela até a dica (a mesma do retrato do HUD).</summary>
        public float margemEsquerda = 16f;
        [Tooltip("Duração do aparecer/sumir (s); 0 = sem fade.")]
        public float segundosFade = 0.25f;
        public int fonteTitulo = 18, fontePasso = 15, fonteRodape = 12;
        public string sobretitulo = "Como comprar";
        // 18/11/2026: o "some sozinho em N s" virou a barrinha do tempo no pé da dica; no controle e no toque não há tecla de ajuda
        [TextArea(1, 3)] public string rodapeTeclado = "<b>{ajuda}</b> mostra esta dica de novo";
        [TextArea(1, 3)] public string rodapeControle = "";
        [TextArea(1, 3)] public string rodapeToque = "";

        [Header("Lojas")]
        // 18/11/2026 (Eduardo, tarefa 3; skill ux-copy): passos curtos (≤ ~10 palavras), sem nome de aba (as abas da loja mudam)
        public Loja[] lojas =
        {
            new Loja
            {
                id = "pipas", titulo = "Reelo Pipas",
                passos = new[]
                {
                    "Vá ao balcão e aperte <b>{interagir}</b>.",
                    "{clique} num item: <b>laranja</b> paga em Coin, <b>azul</b> em Rubi.",
                    "Na <b>bag</b> ({bag}): <b>Equipar</b> usa o item.",
                    "Linha nova? <b>Instalar no carretel</b>.",
                },
            },
            new Loja
            {
                id = "roupas", titulo = "Reelo Wear",
                passos = new[]
                {
                    "Vá ao balcão e aperte <b>{interagir}</b>.",
                    "{clique} numa peça para provar.",
                    "<b>Comprar</b> já veste. Troque depois na <b>bag</b> ({bag}).",
                },
            },
            new Loja
            {
                // 11/11/2026 (aprovado pelo Eduardo): E na cadeira (JogoInteriores) abre a CriacaoGenies em modo barbearia; não cobra
                // nada; "Salvar e voltar para a rua" guarda, "Sair"/Esc desfaz (CriacaoGenies.Voltar)
                id = "barbearia", titulo = "Barbearia da Quebrada",
                sobretitulo = "Como funciona · é de graça", oQueAbre = "a barbearia",   // é de graça: não "compra"
                passos = new[]
                {
                    "Sente na cadeira: aperte <b>{interagir}</b>.",
                    "{clique} em cabelo, barba ou rosto.",
                    "<b>Salvar e voltar para a rua</b> guarda; <b>Sair</b> desfaz.",
                },
            },
            new Loja
            {
                id = "bicicletaria", titulo = "Reelo Bikes",
                passos = new[]
                {
                    "Vá ao caixa e aperte <b>{interagir}</b>.",
                    "{clique} num item: <b>laranja</b> paga em Coin, <b>azul</b> em Rubi.",
                    "Manobra comprada: <b>Equipar</b> põe numa tecla ({vagas}).",
                },
            },
            new Loja
            {
                id = "skate", titulo = "Reelo Skate",
                passos = new[]
                {
                    "Vá ao caixa e aperte <b>{interagir}</b>.",
                    "{clique} num item: <b>laranja</b> paga em Coin, <b>azul</b> em Rubi.",
                    "Manobra comprada: <b>Equipar</b> põe numa tecla ({vagas}).",
                },
            },
        };

        /// <summary>Texto da loja (null = essa loja não mostra cartão).</summary>
        public Loja De(string id)
        {
            if (string.IsNullOrEmpty(id) || lojas == null) return null;
            foreach (var l in lojas) if (l != null && l.id == id && l.passos != null && l.passos.Length > 0) return l;
            return null;
        }

        static ConfigInstrucaoLoja padrao;

        /// <summary>Asset de Resources/UI/ConfigInstrucaoLoja ou, sem ele, os padrões desta classe.</summary>
        public static ConfigInstrucaoLoja Carregar()
        {
            var c = Resources.Load<ConfigInstrucaoLoja>("UI/ConfigInstrucaoLoja");
            if (c != null) return c;
            if (padrao == null) { padrao = CreateInstance<ConfigInstrucaoLoja>(); padrao.name = "ConfigInstrucaoLoja_padrao"; }
            return padrao;
        }
    }
}
