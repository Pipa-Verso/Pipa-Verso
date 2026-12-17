// Valores do jogo que o servidor usa. Tudo que é decisão do Eduardo fica aqui, num lugar só.
// Os valores marcados "PROPOSTA" ainda esperam confirmação dele (plano online, seção 2).

const CONFIG = {
    /** Saldo de quem cria conta (igual a EstadoDemo.COINS_INICIAIS / RUBIS_INICIAIS do jogo hoje). */
    coinsIniciais: 2000,
    rubisIniciais: 300,

    /** Bíblia: a referência é 20 Coins por Rubi. Rubi vira Coin; Coin nunca vira Rubi. */
    coinsPorRubi: 20,

    /** Pacotes vendidos no site (d5). PROPOSTA nos preços, em centavos. */
    pacotesRubi: [
        { id: "rubi_100", rubis: 100, precoCentavos: 490 },
        { id: "rubi_550", rubis: 550, precoCentavos: 2490 },
        { id: "rubi_1200", rubis: 1200, precoCentavos: 4990 },
        { id: "rubi_2600", rubis: 2600, precoCentavos: 9990 },
        // produtos "Reelo Rubi" da Braip (06/12/2026), um produto por pacote
        { id: "rubi_80", rubis: 80, precoCentavos: 1090 },
        { id: "rubi_400", rubis: 400, precoCentavos: 3090 },
        { id: "rubi_800", rubis: 800, precoCentavos: 6090 },
        { id: "rubi_1700", rubis: 1700, precoCentavos: 11990 },
        { id: "rubi_4500", rubis: 4500, precoCentavos: 28990 },
        { id: "rubi_10000", rubis: 10000, precoCentavos: 55990 },
    ],

    /**
     * Doação de apoiador (Eduardo, 06/12/2026), pela soma das doações aprovadas da conta, em reais.
     * (o nome no código continua fundadorNiveis/fundador.ts para não mexer no registro já gravado)
     */
    fundadorNiveis: [
        // 06/12/2026 (Eduardo): "fundador" virou APOIADOR (fundador dava a entender direito sobre o jogo). Um nível só:
        // doou a partir de R$ 10 = selo Pipa Apoiadora + grupo no WhatsApp + entra no sorteio das chaves do beta.
        // Sem título e sem beta garantido (o beta é sorteado entre os apoiadores, chaves limitadas).
        { nivel: 1, minimoReais: 10, selo: true, titulo: false, grupo: true, beta: false },
        // R$ 200 (Eduardo, 06/12/2026): tem a chave do beta garantida, não concorre no sorteio.
        { nivel: 2, minimoReais: 200, selo: true, titulo: false, grupo: true, beta: true },
    ],

    /** Recompensa do corte válido: 10 Coins (Eduardo, 28/10/2026), igual ao jogo (JogoRecompensas.COINS_POR_CORTE). */
    coinsPorCorte: 10,
    /** Diária 1: cortes no mundo aberto por dia e o bônus ao completar. */
    cortesPorDia: 10,
    bonusCortesDia: 100,
    /** Diária 2 (Dona Cida): ciclos com nível fixo; depois, nível aleatório de 1 até este teto. */
    cidaCiclosFixos: 5,
    cidaNivelMaximo: 5,

    /** Troca entre jogadores (d6): só itens; conta precisa ter esta idade em dias; vale por este tempo. */
    trocaDiasDeConta: 3,
    trocaValidadeMinutos: 10,
    trocaMaxItensPorLado: 10,

    /** Faixas de idade das salas (d7). "min" = idade mínima da faixa. */
    faixas: [
        { id: "ate8", min: 0 },
        { id: "9a12", min: 9 },
        { id: "13a15", min: 13 },
        { id: "16a17", min: 16 },
        { id: "18mais", min: 18 },
    ],
    /** PROPOSTA: idade mínima para criar conta (com responsável). */
    idadeMinima: 6,
    /** ECA Digital: até esta idade a conta precisa estar ligada a um responsável. */
    idadeComResponsavel: 16,
    /** Abaixo desta idade o chat só aceita frases prontas. */
    idadeChatLivre: 13,

    /**
     * Salas do Modo Online (Eduardo, 01/12/2026, decisão 4): de 20 a 24 jogadores. As salas (servidor da cidade, FishNet)
     * ainda não existem; o cidade_entrar já usa o máximo: enche uma cidade até salaMaxJogadores antes de mandar para outra.
     * salaMinJogadores fica para o servidor da cidade (abrir uma sala nova só quando as outras passarem do mínimo).
     */
    salaMinJogadores: 20,
    salaMaxJogadores: 24,
    /** Jogadores por cópia da cidade (d2): era 64; desde 01/12/2026 = salaMaxJogadores. */
    jogadoresPorCidade: 24,
    /** Uma cidade que não manda sinal há mais que isso some da lista. */
    cidadeSilencioSegundos: 30,

    /**
     * Taxa (Reelo Coins) para recuperar a bike perdida: ParametrosBikeQueda.taxaRecuperar = 30 (Bike/ParametrosBikeQueda.cs:37;
     * não há asset em Resources/ParametrosBikeQueda, então vale o padrão do código), cobrada em Bike/JogoRecuperarBike.cs:77.
     * Preços e catálogos das lojas de bike, skate e manobras de pipa: dados/lojas.json.
     */
    taxaRecuperarBike: 30,

    /**
     * Cores do carretel novo da Reelo Pipas (Demo/CoresCarretel.cs, 29/11/2026, item 13): 8 cores; a de fábrica ("branco") é de
     * todo mundo, cada outra custa CoresCarretel.Preco = 100 Reelo Coins, compra uma vez e troca quando quiser.
     */
    carretelCores: ["branco", "preto", "vermelho", "azul", "amarelo", "verde", "laranja", "rosa"],
    carretelCorOriginal: "branco",
    precoCorCarretel: 100,

    /**
     * Missão de boas-vindas da Dona Cida (Eduardo, 01/12/2026, decisão 6; Bíblia: "Conquista a mochila básica em uma missão"):
     * dá a mochila básica uma vez por conta. Entre aceitar e concluir precisa passar pelo menos este tempo (ir à Reelo Wear
     * buscar a encomenda e voltar), para ninguém pegar a mochila só chamando as duas rotas seguidas.
     */
    mochilaBasica: "mochila_azul_laranja",
    boasVindasMinSegundos: 60,

    /**
     * Apelidos reservados (Eduardo, 01/12/2026, decisão 3): o Digo vai ter uma conta oficial no futuro. Comparados já
     * normalizados (online.ts, apelidoReservado): minúsculas, sem acento, números que imitam letras trocados, sem espaço/
     * ponto/underline/hífen, letras repetidas juntas ("Reelo" = "Relo"). Só uma conta marcada como oficial pelo
     * deploy/moderar.sh pode usar.
     */
    nomesReservados: ["digodorelo", "digorelo", "digo", "relo"],
    /** Contém um destes (já normalizado) = reservado, mesmo com mais coisa antes ou depois ("xDigoDoRelox"). */
    nomesReservadosDentro: ["digodorelo", "digorelo"],

    /** Fuso das diárias: São Paulo, UTC-3 (sem horário de verão desde 2019). */
    fusoMinutos: -180,
};
