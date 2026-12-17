using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse.UI
{
    /// <summary>
    /// 11/11/2026 (Eduardo, tarefa 1): textos e números do cartão "como comprar" que aparece logo na entrada das lojas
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
            [Tooltip("Id da loja no jogo: pipas, roupas, bicicletaria, skate (barbearia/casa ficam de fora).")]
            public string id;
            public string titulo;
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

        [Header("Cartão")]
        public float largura = 600f;
        public int fonteTitulo = 22, fontePasso = 14, fonteRodape = 12;
        public string sobretitulo = "Primeira vez aqui? É assim que se compra";
        [TextArea(1, 3)] public string rodapeTeclado = "Some sozinho em {segundos} s ou quando a loja abre · <b>{ajuda}</b> mostra de novo · <b>{fechar}</b> fecha a loja";
        [TextArea(1, 3)] public string rodapeControle = "Some sozinho em {segundos} s ou quando a loja abre · <b>{fechar}</b> fecha a loja";
        [TextArea(1, 3)] public string rodapeToque = "Some sozinho em {segundos} s ou quando a loja abre · <b>{fechar}</b> fecha a loja";

        [Header("Lojas")]
        public Loja[] lojas =
        {
            new Loja
            {
                id = "pipas", titulo = "Reelo Pipas · pipas, linhas e carretéis",
                passos = new[]
                {
                    "Vá até o balcão do vendedor. Quando aparecer <b>{interagir} comprar no balcão</b>, aperte <b>{interagir}</b> e a loja abre.",
                    "Aba <b>Pipas e peças</b>: linha, carretel, armação, vela, cabresto, rabiola e reforços (níveis 1 a 4), skins e baús. Aba <b>Manobras</b>: manobras de pipa.",
                    "{clique} num cartão para ver o item de perto e o preço.",
                    "Pague no botão <b>laranja</b> com Reelo Coin (RC) ou no <b>azul</b> com Reelo Rubi (peça paga com Rubi vem protegida contra captura). Skin é só com Coin; baú, só com Rubi.",
                    "Tudo vai para a sua <b>bag</b> ({bag}). Lá, <b>Equipar</b> põe o carretel ou a pipa em uso e <b>Instalar no carretel</b> coloca a linha nova (o carretel vem sem linha). Skin já entra na pipa equipada; manobra comprada: <b>Equipar</b> põe numa tecla ({vagas}).",
                },
            },
            new Loja
            {
                id = "roupas", titulo = "Reelo Wear · roupas, bonés e bags",
                passos = new[]
                {
                    "Vá até o balcão. Quando aparecer <b>{interagir} ver as roupas no balcão</b>, aperte <b>{interagir}</b>: a loja abre e você vai para o provador.",
                    "Abas <b>Masculino</b> e <b>Feminino</b>. {clique} num cartão e a peça aparece em você para provar.",
                    "Pague no botão laranja <b>Comprar por … RC</b> (Reelo Coin). A peça comprada já sai vestida.",
                    "Tudo fica na sua <b>bag</b> ({bag}): lá você troca de roupa, boné ou bag quando quiser.",
                },
            },
            new Loja
            {
                id = "bicicletaria", titulo = "Reelo Bikes · manobras, peças e visual",
                passos = new[]
                {
                    "Vá até o caixa. Quando aparecer <b>{interagir} comprar na Reelo Bikes</b>, aperte <b>{interagir}</b> e a loja abre. As bikes expostas também abrem a loja (<b>{interagir} ver esta bike</b>).",
                    "Abas <b>Manobras</b>, <b>Peças</b>, <b>Visual</b> e <b>Serviços</b> (retirar a bike largada na cidade). {clique} num cartão para ver o preço.",
                    "Botão <b>laranja</b> paga com Reelo Coin (RC); <b>azul</b>, com Reelo Rubi.",
                    "Peça comprada já vai para a sua bike; o visual se paga em <b>Confirmar</b>. Manobra comprada: <b>Equipar</b> põe numa tecla ({vagas}).",
                },
            },
            new Loja
            {
                id = "skate", titulo = "Reelo Skate · manobras, peças e visual",
                passos = new[]
                {
                    "Vá até o caixa. Quando aparecer <b>{interagir} comprar na Reelo Skate</b>, aperte <b>{interagir}</b> e a loja abre.",
                    "Abas <b>Manobras</b>, <b>Peças</b>, <b>Visual</b> e <b>Serviços</b>. {clique} num cartão para ver o preço.",
                    "Botão <b>laranja</b> paga com Reelo Coin (RC); <b>azul</b>, com Reelo Rubi.",
                    "Peça comprada já vai para o seu skate; o visual se paga em <b>Confirmar</b>. Manobra comprada: <b>Equipar</b> põe numa tecla ({vagas}).",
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
