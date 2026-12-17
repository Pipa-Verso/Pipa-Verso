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
        [Tooltip("29/11 (i01): teto (m) do afastamento da câmera para trás ao longo da mira, calculado a cada quadro para a mão com a linha e o carretel caberem inteiros na tela (nunca deixando o próprio corpo entrar na imagem). 0 = sem afastar.")]
        public float afastamentoMax = 0.35f;
        [Tooltip("29/11 (i01): fração do meio-campo de visão em que mãos e carretel têm de caber (folga na borda da tela).")]
        [Range(0.5f, 1f)] public float margemTelaMaos = 0.92f;

        // 06/12/2026 (correções 20:05, item 1 — Eduardo: em 3ª pessoa a pipa alta saía do quadro): a câmera de 3ª pessoa calcula a cada
        // quadro o olhar (pitch) que deixa a pipa dentro da tela, medido da posição REAL da câmera (que muda com o pitch). Ver CameraRig.
        [Header("Câmera em terceira pessoa com a pipa no ar")]
        [Tooltip("Até onde a pipa pode subir na tela, em fração do meio-campo vertical acima do centro (0,8 = a 90% da altura da tela). Também vale para baixo (−).")]
        [Range(0.3f, 0.95f)] public float margemPipaTela3P = 0.65f;   // 06/12 prova CQ: 0,8 punha a pipa sob o painel do Rubi (HUD de cima vai até 0,83)
        [Tooltip("Olhar máximo para cima (rad) para manter a pipa no quadro (1,2 rad ≈ 69°).")]
        public float pitchMaxPipa3P = 1.2f;
        [Tooltip("Rapidez (1/s) com que a câmera traz a pipa de volta para dentro do quadro (suave, sem tranco).")]
        public float taxaQuadroPipa3P = 4f;

        [Header("Recolher (F)")]
        // A velocidade do recolher (3 m/s, decisão do Eduardo 06/12) fica em Pipa.cs (Passo), com o agente da disputa.
        [Tooltip("Quando a pipa chega (some a 2 m da mão), a pose de girar o carretel some em direção à animação normal neste tempo (s), em vez da chegada de 1,5 s com a mão vazia levantada. 0 = corte na hora.")]
        public float saidaRecolher = 0.3f;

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
        // 04/12/2026 (ep. 6): o trecho virou catenária de comprimento fixo — isto agora é o COMPRIMENTO a mais (m) dando linha; 0,023 m em
        // ~0,4 m dá flecha ≈ 6 cm (teto da LEI, CarretelNaMao.FLECHA_MAX_TRECHO). Com o dedo prendendo o comprimento fica fixo.
        [Tooltip("Comprimento a mais (m) do trecho carretel → mão dando linha (catenária; flecha limitada a 6 cm). Com o dedo prendendo, o comprimento fica fixo e a barriga muda com as mãos.")]
        public float folgaTrechoMao = 0.023f;

        // 03/12/2026 (Eduardo: "a linha parece uma vareta, não tá maleável"): linha SIMULADA (corda de 33 pontos, Verlet) no lugar da
        // parábola calculada: pesa, o vento (com as rajadas miúdas) arrasta cada trecho, a ponta da pipa puxa e a onda corre pela linha.
        [Header("Linha simulada (corda)")]
        [Tooltip("Liga a linha simulada (corda). Desligado = a barriga calculada de antes.")]
        public bool linhaSimulada = true;
        // 04/12/2026: a gravidade (4,5) e o arrasto linear (2,2/s) inventados foram APAGADOS: a corda usa g = 9,81, o peso por metro
        // (pesoLinha) e o arrasto quadrático do fio de verdade, a = 0,5·ρ·Cd·d·|v⊥|·v⊥/μ (μ = pesoLinha/g). Ver PipaJogabilidade.cs.
        [Tooltip("Diâmetro da linha (m) para o arrasto do vento: linha 0,8 mm com cerol.")]
        public float diametroLinha = 0.0008f;
        [Tooltip("Coeficiente de arrasto do fio de lado (cilindro, Re ≈ 300: ≈ 1,2).")]
        public float cdLinha = 1.2f;
        [Tooltip("Folga máxima desenhada (fração da distância mão→pipa): com muita linha solta a corda não despenca até o chão.")]
        // 04/12/2026 (ep. 6, linha frouxa): 18% → 5%. Com 18% o fundo da barriga frouxa já tinha 3,7° entre trechos vizinhos e a linha
        // deitava no chão junto da mão (canto de 38°); com 5% ela só desce abaixo da mão com a corda a < 29° do horizontal (1,96°).
        [Range(0f, 0.5f)] public float folgaMaxLinha = 0.05f;
        // 04/12/2026: 0,6% ⇒ barriga mínima h = √(3·s·0,006·s/8) = 4,74% da distância: 1,42 m em 30 m, 2,37 m em 50 m, 3,79 m em
        // 80 m — a linha esticada não vira vareta. É a catenária h = q·s²/(8T) (q ≈ 19 mN/m) de uma tensão T = q·s/0,379: 1,5 N em
        // 30 m, 4,1 N em 80 m; acima disso (a pipa do jogo puxa 10–20 N) a conta pela tensão daria menos e vale este mínimo.
        // 04/12/2026 (ep. 6, cotovelo perto da pipa) — MEDIDO NO PLAY em 1ª pessoa (ep6_linha_conta + quadros gravados): com o piso de
        // 0,6% (barriga 1,58 m em 33 m) e mesmo com 0,3% (1,11 m) a linha sai da pipa caindo quase na vertical da tela e dobra (curva
        // total na tela 37° de mediana, até 63°); com 0,02% (= FOLGA_MIN_NUMERICA, barriga 0,29 m) ela sai da pipa apontando para a mão
        // com curva suave (18° de mediana, 3D ≤ 0,8° a cada 10%). A pipa puxa 24–30 N: a barriga física é 0,11 m, então 0,29 m ainda é
        // mais curva que a física (não vareta). Com a pipa puxando pouco, vale a catenária pela tensão até folgaCatTetoLinha.
        [Tooltip("Folga mínima (fração da distância) com a linha esticada: 0,02% = barriga ≈ 0,9% da distância (0,29 m em 33 m). Acima de ~0,3% a linha vista da mão dobra perto da pipa.")]
        [Range(0f, 0.05f)] public float folgaMinLinha = 0.0002f;
        // 04/12/2026 (avaliador da linha): com a linha esticada a barriga pela tensão (catenária q²s³/24T²) pode passar do piso até este
        // teto (pipa puxando pouco = linha mais curva, física); com a pipa puxando forte vale o piso.
        [Tooltip("Linha esticada: até quanto (fração da distância) a barriga pela tensão pode passar da linha reta.")]
        [Range(0f, 0.02f)] public float folgaCatTetoLinha = 0.003f;
        [Tooltip("Voltas de Newton da restrição por passo (a corda é inextensível; 3 = erro < 0,1 mm).")]
        [Range(1, 8)] public int iteracoesLinha = 3;

        // 02/12/2026 (lote 29/11, item 14): os ajustes do empinar calculado da 1ª pessoa (mão da linha/carretel na tela, puxada,
        // dar linha, lado, seguir a linha, olhar máximo, rapidez) foram APAGADOS: os braços são as animações aprovadas (pose_i14_*).
        [Header("Mãos na primeira pessoa")]
        [Tooltip("Elevação máxima (graus) da mão acima do ombro: com a pipa muito alta as mãos saem por baixo da tela em vez de o braço passar da cabeça.")]
        public float elevacaoMaxMao = 55f;

        // 02/12/2026 (lote 01/12, item 1 — Eduardo: "a visão de primeira pessoa tinha que aparecer os braços pelo menos quando corre"):
        // primeira pessoa SEM pipa. O corpo vira com a câmera; os braços do clipe (correr/andar_jogador) sobem para a parte de baixo da
        // tela no ponto mais à frente do balanço (MaosPipaPrimeiraPessoa.AplicarCorrida); balanço fraco da câmera tirado do corpo.
        [Header("Primeira pessoa sem pipa: braços da corrida e balanço da câmera")]
        [Tooltip("Onde fica a mão no ponto MAIS À FRENTE do balanço da corrida (espaço da câmera, m: x direita, y cima, z frente; a esquerda espelha x). Atrás do corpo a mão fica no clipe.")]
        public Vector3 maoCorridaTela = new Vector3(0.13f, -0.065f, 0.15f);   // conta: tools/pedidos_2026-12-01/01_primeira_pessoa/conta_bracos_corrida.py (ombro 16 cm atrás do olho; cotovelo 43–79°, mão 23° abaixo do centro)
        [Tooltip("Peso dos braços da corrida ANDANDO (0 = andar só com o clipe, como era; 1 = igual à corrida). Correndo é sempre 1.")]
        [Range(0f, 1f)] public float pesoMaosAndar = 0f;
        [Tooltip("As mãos da corrida se compõem numa câmera de no máximo este olhar para cima/baixo (graus).")]
        public float pitchMaosCorrida = 15f;
        [Tooltip("Liga o balanço da câmera na primeira pessoa sem pipa (inclinação do tronco, FOV de corrida, afundar no pouso). Desligado = câmera parada como era.")]
        public bool balancoCamera = true;
        [Tooltip("Fração da inclinação lateral do tronco do clipe que a câmera acompanha.")]
        [Range(0f, 1f)] public float fracaoRolagem = 0.3f;
        [Tooltip("Inclinação máxima da câmera (graus) — fraca para não enjoar.")]
        public float rolagemMax = 2f;
        [Tooltip("Graus a mais no campo de visão correndo (entra/sai suave).")]
        public float fovCorrida = 5f;
        [Tooltip("Quanto (m) o olho afunda no pouso de pulo/queda (volta em 0,25 s).")]
        public float pousoCamera = 0.03f;

        [Header("Carretel")]
        [Tooltip("Modelo do carretel novo (vazio = Resources/Pipa/Carretel_Novo; sem ele, o carretel atual do nível).")]
        public GameObject carretelNovo;
        [Tooltip("Raio (m) da linha enrolada no carretel novo (0 = medido da malha: 80% do maior raio em volta do eixo X).")]
        public float raioCarretel = 0f;
        [Tooltip("Escala do carretel novo.")]
        public float escalaCarretel = 1f;
        [Tooltip("Margem de contato (m) somada às folgas que o código CALCULA da malha do avatar (raio do braço em volta dos ossos, frente do peito, saliência da mão na direção do carretel). Contato ≤ 8 mm pela lei ⇒ margem < 8 mm; 2 mm cobre a pele rígida por osso dominante.")]
        public float margemContato = 0.002f;
        [Tooltip("Giro máximo do carretel (voltas/s) — acima disso a roda pareceria parada (estroboscópio). 06/12: também limita o avanço da pose de girar (1 volta da pose = 1 volta do carretel).")]
        public float giroMaxVoltas = 8f;

        [Header("Rabiola de fitas (malha do Blender)")]
        [Tooltip("Modelo da rabiola de fitas (vazio = Resources/Pipa/Rabiola_Fitas; 03/12/2026: os laços antigos foram apagados). A malha precisa de Read/Write ligado no import.")]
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
