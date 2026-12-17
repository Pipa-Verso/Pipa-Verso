using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04, jogabilidade nova da pipa — PDF "PipaVerse-Analise-e-Prompt-Jogabilidade" e vídeo "Jogabilidade da pipa"):
    /// todos os números de ajuste da pipa DO JOGADOR num lugar só, no inspector (o Jogo põe este componente no próprio objeto se a cena
    /// não tiver um; para guardar valores, adicione-o ao objeto do Jogo na cena). As pipas dos NPCs não leem nada daqui.
    /// Câmera em primeira pessoa, voo (entrada/recuperação da curva, inclinação), linha (catenária, largura na tela), mãos e carretel
    /// na primeira pessoa e a rabiola de fitas (malha do Blender por referência ou de Resources).
    /// </summary>
    public class AjustesPipaJogador : MonoBehaviour
    {
        /// <summary>Os ajustes em uso (o Jogo preenche no primeiro quadro; nulo = jogabilidade antiga).</summary>
        public static AjustesPipaJogador Atual;

        [Header("Liga/desliga a jogabilidade nova (voo, linha, mãos)")]
        public bool vooNovo = true;

        [Header("Câmera em primeira pessoa (V alterna; toque: botão Câmera; controle: Y)")]
        [Tooltip("Ao soltar a pipa (F) a câmera vai para os olhos do personagem; ao guardar volta para a câmera de antes.")]
        public bool primeiraPessoaAoSoltar = true;
        [Tooltip("Onde a pipa fica na tela, em fração do meio-campo vertical acima do centro (0 = no centro, 0,5 = a 3/4 da altura). Abaixo dela ficam as mãos e a linha.")]
        [Range(0f, 0.9f)] public float alturaPipaNaTela = 0.6f;   // 26/11 conferência: 0,35 levava o olhar alto demais para as mãos de braço curto (0,41 m)
        [Tooltip("Rapidez (1/s) com que o olhar acompanha a pipa (menor = mais suave).")]
        public float taxaCamera = 3.5f;
        [Tooltip("Olhar mínimo (rad) com a pipa baixa: o olhar fica no horizonte, sem apontar para o chão.")]
        public float pitchMinimo = -0.08f;
        [Tooltip("Olho recua (m) com a pipa no ar, para o antebraço não encher a tela.")]
        public float recuoOlho = 0.07f;

        [Header("Voo")]
        [Tooltip("Entrada da curva (s): tempo para o giro do bico chegar ao pedido. A curva começa macia.")]
        public float entradaCurva = 0.18f;
        [Tooltip("Recuperação da curva (s): tempo para o giro do bico morrer quando o comando volta.")]
        public float recuperacaoCurva = 0.32f;
        [Tooltip("Resposta da curva com a linha frouxa (fração da resposta com a linha esticada): sem tensão a mão quase não conduz o bico.")]
        [Range(0f, 1f)] public float respostaFrouxa = 0.4f;
        [Tooltip("Entrada da puxada (s): a força da puxada (clique esquerdo) cresce neste tempo.")]
        public float entradaPuxada = 0.12f;
        [Tooltip("Tranco da puxada (0 = sem): no começo da puxada a força passa um pouco do normal e volta (a 'dibicada').")]
        [Range(0f, 1.5f)] public float trancoPuxada = 0.6f;
        [Tooltip("Inclinação máxima (graus) da pipa de lado nas curvas.")]
        public float inclinacaoMax = 38f;
        [Tooltip("Graus de inclinação por rad/s de giro do bico.")]
        public float inclinacaoPorGiro = 14f;
        [Tooltip("Graus que a pipa empina (cara para o vento) na puxada.")]
        public float empinarNaPuxada = 12f;
        [Tooltip("Rapidez (1/s) da inclinação visual.")]
        public float respostaInclinacao = 6f;

        [Header("Linha")]
        [Tooltip("Largura mínima da linha na tela (px do render interno). f = 788 px: 0,8 mm a 45 cm do olho já dá 1,4 px; longe fica neste mínimo.")]
        public float linhaPx = 1f;
        [Tooltip("Fração mínima da cor da linha longe (não some no céu).")]
        [Range(0.1f, 1f)] public float alfaMinLinha = 0.7f;
        [Tooltip("Peso da linha (N/m) para a barriga da linha esticada: h = w·s²/(8·T). Linha 0,8 mm com cerol ≈ 0,007.")]
        public float pesoLinha = 0.007f;
        [Tooltip("Rapidez (1/s) com que a barriga da linha segue a conta (sem tremer).")]
        public float suavizarBarriga = 5f;
        [Tooltip("Quanto o vento empurra a barriga da linha para o lado dele (fração da barriga).")]
        [Range(0f, 1f)] public float ventoNaLinha = 0.3f;
        [Tooltip("Com folga, a curva se concentra perto da pipa (0 = simétrica).")]
        [Range(0f, 0.6f)] public float curvaPertoDaPipa = 0.3f;
        [Tooltip("Folga (m) do trecho carretel → mão dando linha (puxando fica esticado).")]
        public float folgaTrechoMao = 0.035f;

        [Header("Mãos na primeira pessoa (posições no espaço da câmera: x direita, y cima, z frente; m)")]
        [Tooltip("Pinça da mão direita (onde a linha passa) na tela.")]
        public Vector3 maoLinhaTela = new Vector3(0.13f, -0.12f, 0.27f);   // 26/11 conferência: 0,42 m à frente esticava o braço (cotovelo 0°)
        [Tooltip("Mão esquerda (segura o carretel) na tela: canto de baixo à esquerda, como no vídeo.")]
        public Vector3 carretelTela = new Vector3(-0.16f, -0.22f, 0.26f);
        [Tooltip("Puxada: quanto a mão da linha vem para trás/baixo (m).")]
        public float puxadaMao = 0.09f;
        [Tooltip("Dando linha: quanto a mão da linha vai para frente (m).")]
        public float darLinhaMao = 0.05f;
        [Tooltip("Curva: quanto a mão da linha vai para o lado (m) com o comando cheio.")]
        public float ladoMao = 0.10f;
        [Tooltip("Quanto a mão da linha acompanha a direção da pipa na tela (0 = fixa, 1 = toda).")]
        [Range(0f, 1f)] public float maoSegueLinha = 0.35f;
        [Tooltip("As mãos se compõem numa câmera de no máximo este olhar para cima (graus): olhando mais alto, as mãos saem por baixo da tela (braço curto do Genies, 0,41 m).")]
        public float pitchMaosMax = 30f;
        [Tooltip("Rapidez (1/s) das mãos (suavização, sem tremor).")]
        public float respostaMaos = 10f;
        [Tooltip("Elevação máxima (graus) da mão acima do ombro: com a pipa muito alta as mãos saem por baixo da tela em vez de o braço passar da cabeça.")]
        public float elevacaoMaxMao = 55f;

        [Header("Carretel")]
        [Tooltip("Modelo do carretel novo (vazio = Resources/Pipa/Carretel_Novo; sem ele, o carretel atual do nível).")]
        public GameObject carretelNovo;
        [Tooltip("Raio (m) da linha enrolada no carretel novo (0 = medido da malha: 80% do maior raio em volta do eixo X).")]
        public float raioCarretel = 0f;
        [Tooltip("Escala do carretel novo.")]
        public float escalaCarretel = 1f;
        [Tooltip("Primeira pessoa: o carretel fica preso na mão esquerda, eixo X = eixo polegar–mindinho da palma, do lado do polegar; a face dele fica a (meia largura + isto) do centro da palma. 0,049 m = medido no esqueleto Genies nos 25 extremos (0 vértice dentro; 47 mm já bastam, +2 mm de margem).")]
        public float folgaCarretelMao = 0.049f;
        [Tooltip("Recolhendo: a mão direita gira a esta distância (m) além da face de fora do carretel.")]
        public float giroMaoForaDaFace = 0.07f;
        [Tooltip("A pinça da mão direita nunca entra no cilindro do carretel aumentado disto (m: o tamanho da mão).")]
        public float folgaMaoCarretel = 0.12f;
        [Tooltip("A reta ombro → pinça (onde o antebraço passa) fica fora do cilindro do carretel aumentado disto (m: raio do antebraço + folga).")]
        public float folgaAntebracoCarretel = 0.07f;
        [Tooltip("Giro máximo do carretel (voltas/s) — acima disso a roda pareceria parada (estroboscópio).")]
        public float giroMaxVoltas = 8f;

        [Header("Rabiola de fitas (malha do Blender)")]
        [Tooltip("Modelo da rabiola de fitas (vazio = Resources/Pipa/Rabiola_Fitas; sem ele, os laços de sempre). A malha precisa de Read/Write ligado no import.")]
        public GameObject prefabFitas;
        [Tooltip("Ou a malha direto (vale mais que o prefab).")]
        public Mesh malhaFitas;
        [Tooltip("Material das fitas (vazio = o do prefab).")]
        public Material materialFitas;
        [Tooltip("Tinge as fitas com as cores da rabiola equipada (alternadas).")]
        public bool tingirFitas = true;   // 26/11: rabiola do jogador na cor equipada (pedido do Eduardo: só a cor varia)
        [Tooltip("Malha menor que esta fração da corrente = uma fita só, repetida ao longo da corrente.")]
        [Range(0.1f, 1f)] public float fracaoFitaInteira = 0.5f;
        [Tooltip("Distância (m) entre as fitas repetidas na corrente.")]
        public float espacamentoFitas = 0.3f;
        [Tooltip("Tremor das fitas no vento (m na ponta).")]
        public float tremorFitas = 0.035f;
        [Tooltip("Giro das fitas no vento (graus na ponta).")]
        public float giroFitas = 25f;
        [Tooltip("A ponta presa da malha é a de maior coordenada no eixo comprido (Y para cima no Unity).")]
        public bool pontaPresaNoMaximo = true;
        [Tooltip("Limite de vértices das fitas (Android/web).")]
        public int maxVerticesFitas = 8000;

        void OnEnable() { if (Atual == null) Atual = this; }
        void OnDisable() { if (Atual == this) Atual = null; }
    }
}
