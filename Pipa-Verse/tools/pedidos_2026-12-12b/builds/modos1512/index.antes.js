"use strict";
var __assign = (this && this.__assign) || function () {
    __assign = Object.assign || function(t) {
        for (var s, i = 1, n = arguments.length; i < n; i++) {
            s = arguments[i];
            for (var p in s) if (Object.prototype.hasOwnProperty.call(s, p))
                t[p] = s[p];
        }
        return t;
    };
    return __assign.apply(this, arguments);
};
// Valores do jogo que o servidor usa. Tudo que é decisão do Eduardo fica aqui, num lugar só.
// Os valores marcados "PROPOSTA" ainda esperam confirmação dele (plano online, seção 2).
var CONFIG = {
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
// Ajudantes comuns a todas as regras.
/** Erro devolvido ao jogo (vira o código gRPC/HTTP certo no cliente). */
function erro(mensagem, codigo) {
    return { message: mensagem, code: codigo };
}
var ERR_ARG = 3; // INVALID_ARGUMENT
var ERR_NAO_ACHOU = 5; // NOT_FOUND
var ERR_JA_EXISTE = 6; // ALREADY_EXISTS
var ERR_PROIBIDO = 7; // PERMISSION_DENIED
var ERR_CONDICAO = 9; // FAILED_PRECONDITION
var ERR_INTERNO = 13; // INTERNAL
var ERR_SEM_LOGIN = 16; // UNAUTHENTICATED
/** Lê o JSON do pedido; pedido vazio vira {}. */
function lerPedido(payload) {
    if (!payload)
        return {};
    try {
        var v = JSON.parse(payload);
        if (v === null || typeof v !== "object" || Array.isArray(v))
            throw 0;
        return v;
    }
    catch (e) {
        throw erro("pedido não é um JSON de objeto", ERR_ARG);
    }
}
/**
 * O Nakama congela as variáveis do módulo depois do InitModule e roda cada pedido numa cópia separada.
 * Dados lidos de arquivo (catálogo, capítulos, chat) ficam no cache de memória do Nakama, que todas as cópias veem.
 */
function emCache(nk, chave, carregar) {
    // o cache só guarda texto, número ou booleano: o objeto vai como JSON
    var guardado = nk.localcacheGet(chave);
    if (typeof guardado === "string")
        return JSON.parse(guardado);
    var v = carregar();
    nk.localcachePut(chave, JSON.stringify(v), 0);
    return v;
}
/**
 * Exige jogador logado E liberado para jogar (não serve para chamadas servidor-servidor).
 * É a TRAVA GERAL do beta: toda rota do jogo (e o chat) passa por aqui, então conta sem e-mail confirmado,
 * sem código do beta, revogada ou com o beta fechado não usa nada do jogo (beta.ts, travaBeta).
 */
function exigirJogador(ctx, nk) {
    var userId = exigirLogin(ctx);
    travaBeta(ctx, nk, userId);
    return userId;
}
/** Só exige a sessão, sem a trava do beta (rotas do launcher/site: situação da conta, ativar código, download). */
function exigirLogin(ctx) {
    if (!ctx.userId)
        throw erro("precisa estar logado", ERR_SEM_LOGIN);
    return ctx.userId;
}
/**
 * Exige chamada servidor-servidor (com a http_key do Nakama, sem sessão de jogador) e o segredo
 * daquele chamador, que vem do ambiente (env do config.yml): o servidor da cidade e o site têm segredos diferentes.
 */
function exigirServidor(ctx, nk, pedido, nomeSegredo) {
    if (ctx.userId)
        throw erro("só o servidor pode chamar", ERR_PROIBIDO);
    var esperado = ctx.env[nomeSegredo];
    if (!esperado || esperado.length < 24)
        throw erro("segredo " + nomeSegredo + " não configurado", ERR_INTERNO);
    if (typeof pedido.segredo !== "string" || !igualSeguro(pedido.segredo, esperado))
        throw erro("segredo inválido", ERR_PROIBIDO);
}
/** Compara sem parar no primeiro caractere diferente (não vaza o segredo pelo tempo de resposta). */
function igualSeguro(a, b) {
    if (a.length !== b.length)
        return false;
    var d = 0;
    for (var i = 0; i < a.length; i++)
        d |= a.charCodeAt(i) ^ b.charCodeAt(i);
    return d === 0;
}
function texto(v, nome, max) {
    if (typeof v !== "string" || v.length === 0 || v.length > max)
        throw erro(nome + " inválido", ERR_ARG);
    return v;
}
function inteiro(v, nome, min, max) {
    if (typeof v !== "number" || Math.floor(v) !== v || v < min || v > max)
        throw erro(nome + " inválido", ERR_ARG);
    return v;
}
/** Chave de armazenamento: o Nakama aceita até 128 caracteres; ids longos viram hash. */
function chaveSegura(nk, id) {
    var limpo = id.replace(/[^A-Za-z0-9_.:\-]/g, "_");
    return limpo.length <= 120 ? limpo : "h:" + nk.sha256Hash(id);
}
/** Dia corrido no fuso de São Paulo (número que muda à meia-noite de lá). */
function diaDeHoje() {
    return Math.floor((Date.now() + CONFIG.fusoMinutos * 60000) / 86400000);
}
/** Idade em anos completos a partir de "AAAA-MM-DD", na data de hoje (São Paulo). */
function idadeDe(nascimento) {
    var m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(nascimento);
    if (!m)
        throw erro("data de nascimento deve ser AAAA-MM-DD", ERR_ARG);
    var a = +m[1], mes = +m[2], d = +m[3];
    var agora = new Date(Date.now() + CONFIG.fusoMinutos * 60000);
    var ha = agora.getUTCFullYear(), hm = agora.getUTCMonth() + 1, hd = agora.getUTCDate();
    if (mes < 1 || mes > 12 || d < 1 || d > 31 || a < 1900 || a > ha)
        throw erro("data de nascimento inválida", ERR_ARG);
    var idade = ha - a;
    if (hm < mes || (hm === mes && hd < d))
        idade--;
    if (idade < 0)
        throw erro("data de nascimento no futuro", ERR_ARG);
    return idade;
}
function faixaDe(idade) {
    var id = CONFIG.faixas[0].id;
    for (var _i = 0, _a = CONFIG.faixas; _i < _a.length; _i++) {
        var f = _a[_i];
        if (idade >= f.min)
            id = f.id;
    }
    return id;
}
/**
 * Cópia comum (JavaScript puro) de um valor lido do banco. O que o Nakama devolve do armazenamento e da conta não é
 * objeto comum: colocar um item novo numa lista dele e alterar o item depois perde a alteração (22/10: a pipa semanal
 * saía sem as peças montadas). Toda leitura que vai ser alterada passa por aqui.
 */
function copia(v) {
    return v === null || v === undefined ? v : JSON.parse(JSON.stringify(v));
}
function ok(dados) {
    return JSON.stringify(dados || { ok: true });
}
// Carteira de Reelo Coin e Reelo Rubi. Só o servidor mexe nela; o jogo só pede.
// Cada movimento tem um id: o mesmo id nunca é aplicado duas vezes (mesma regra do Carteira.Aplicar do jogo).
// A trava do id, o saldo e o que mais mudar (inventário, progresso) vão juntos num multiUpdate: ou tudo acontece, ou nada.
var COL_TRANSACOES = "transacoes";
var MOEDA_COIN = "coins";
var MOEDA_RUBI = "rubis";
/** Já foi aplicado? */
function movimentoExiste(nk, userId, id) {
    return nk.storageRead([{ collection: COL_TRANSACOES, key: chaveSegura(nk, id), userId: userId }]).length > 0;
}
/**
 * Aplica o movimento uma única vez. Devolve false se o id já foi usado.
 * Erro se faltar saldo (o Nakama recusa carteira negativa) ou se outra gravação conflitar.
 */
function movimentar(nk, logger, m) {
    if (movimentoExiste(nk, m.userId, m.id))
        return false;
    var saldo = saldoDe(nk, m.userId);
    if (saldo.coins + m.coins < 0)
        throw erro("Reelo Coins insuficientes", ERR_CONDICAO);
    if (saldo.rubis + m.rubis < 0)
        throw erro("Reelo Rubis insuficientes", ERR_CONDICAO);
    var registro = { id: m.id, coins: m.coins, rubis: m.rubis, motivo: m.motivo, quando: Date.now() };
    if (m.extra) {
        if (typeof m.extra.pacote === "number")
            registro.pacote = m.extra.pacote;
        if (typeof m.extra.abatido === "number")
            registro.abatido = m.extra.abatido;
    }
    var trava = {
        collection: COL_TRANSACOES, key: chaveSegura(nk, m.id), userId: m.userId,
        value: registro,
        version: "*", // só cria: se outro pedido igual chegou antes, este falha inteiro
        permissionRead: 1, permissionWrite: 0,
    };
    var carteira = [];
    if (m.coins !== 0 || m.rubis !== 0) {
        var mudanca = {};
        if (m.coins !== 0)
            mudanca[MOEDA_COIN] = m.coins;
        if (m.rubis !== 0)
            mudanca[MOEDA_RUBI] = m.rubis;
        carteira.push({ userId: m.userId, changeset: mudanca, metadata: { id: m.id, motivo: m.motivo } });
    }
    try {
        var contas = m.perfil ? [{ userId: m.userId, metadata: m.perfil }] : null;
        nk.multiUpdate(contas, [trava].concat(m.gravar || []), m.apagar || null, carteira, true);
    }
    catch (e) {
        if (movimentoExiste(nk, m.userId, m.id))
            return false; // corrida com o mesmo id: o outro venceu
        logger.warn("movimento %s de %s recusado: %s", m.id, m.userId, String(e.message || e));
        throw erro("não foi possível concluir, tente de novo", 10); // ABORTED
    }
    return true;
}
function saldoDe(nk, userId) {
    var w = nk.accountGetId(userId).wallet || {};
    return { coins: w[MOEDA_COIN] || 0, rubis: w[MOEDA_RUBI] || 0 };
}
// Equipamento da pipa (porte do Historia/Equipamento.cs do jogo, mesma forma de dados do EstadoEquipamento).
// O servidor é quem cria peças: compra na loja, diárias, prêmios. Cada peça tem uid próprio.
var EQ_COMPONENTES = ["armacao", "vela", "cabresto", "rabiola", "reforcos"];
var EQ_TIPOS_LOJA = ["armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel"];
// Bíblia P1 "Tabela de preços por componente e capacidades de carretel" (índice = nível; 0 não existe)
var EQ_PRECO_COINS = [0, 50, 100, 200, 300, 500, 800, 1200, 1800, 2600, 0];
var EQ_PRECO_RUBIS = [0, 3, 5, 10, 15, 25, 40, 60, 90, 130, 200];
var EQ_CAPACIDADE = [0, 50, 60, 80, 100, 125, 150, 180, 220, 260, 300];
function eqNomeTipo(tipo) {
    var n = { pipa: "Pipa", armacao: "Armação", vela: "Vela", cabresto: "Cabresto", rabiola: "Rabiola", reforcos: "Reforços", linha: "Linha", carretel: "Carretel" };
    return n[tipo] || tipo;
}
/** 11/12/2026 (item 17b, Equip.Cheio do jogo): metros da linha cheia = soma dos rolinhos que foram para ela (nunca o teto do nível). */
function eqLinhaCheia(l) {
    var base = l.metrosCheio && l.metrosCheio > 0 ? l.metrosCheio : EQ_CAPACIDADE[eqLimitar(l.nivel)];
    return Math.max(base, l.metros);
}
function eqLimitar(nivel) { return Math.max(1, Math.min(10, Math.floor(nivel))); }
function eqNovo(e, tipo, nivel, origem, local) {
    var nv = eqLimitar(nivel);
    var it = {
        uid: "eq" + e.proxUid++, tipo: tipo, nivel: nv, metros: 0, origem: origem, dentro: "", local: local || "bag",
        nome: eqNomeTipo(tipo) + " nível " + nv,
        // P2: compra direta com Rubis e nível 10 protegem; item comum de baú abaixo do 10 não
        protegido: origem === "loja_rubis" || origem === "torneio_campeao" || origem === "torneio" || nv >= 10,
    };
    if (tipo === "linha")
        it.metros = it.metrosCheio = EQ_CAPACIDADE[nv];
    e.itens.push(it);
    return it;
}
/** Pipa completa: os cinco componentes no mesmo nível, montados nela. */
function eqCriarPipa(e, nivel, origem, nome, local) {
    var p = eqNovo(e, "pipa", nivel, origem, local);
    p.nome = nome || "Pipa nível " + p.nivel;
    for (var _i = 0, EQ_COMPONENTES_1 = EQ_COMPONENTES; _i < EQ_COMPONENTES_1.length; _i++) {
        var c = EQ_COMPONENTES_1[_i];
        eqNovo(e, c, nivel, origem, local).dentro = p.uid;
    }
    return p;
}
function eqCriarCarretelComLinha(e, nivel, origem) {
    var c = eqNovo(e, "carretel", nivel, origem);
    eqNovo(e, "linha", nivel, origem).dentro = c.uid;
    return c;
}
/** Jogador novo (P1): pipa branca básica + carretel nível 1 com linha de 50 m. */
function eqInicial() {
    var e = { itens: [], pipa: "", carretel: "", maiorNivel: 1, nivelBau: 1, proxUid: 1, skins: [], coresCarretel: [], corCarretel: "" };
    e.pipa = eqCriarPipa(e, 1, "inicial", "Pipa branca").uid;
    e.carretel = eqCriarCarretelComLinha(e, 1, "inicial").uid;
    return e;
}
/** Compra de peça avulsa na loja: preço da tabela do nível. Nível 10 só por Rubis. */
var rpcLojaComprarEquip = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var tipo = texto(p.tipo, "tipo", 16);
    if (EQ_TIPOS_LOJA.indexOf(tipo) < 0)
        throw erro("tipo de peça inválido", ERR_ARG);
    var nivel = inteiro(p.nivel, "nivel", 1, 10);
    var moeda = p.moeda === "rubis" ? "rubis" : "coins";
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var preco = moeda === "rubis" ? EQ_PRECO_RUBIS[nivel] : EQ_PRECO_COINS[nivel];
    if (preco <= 0)
        throw erro("nível " + nivel + " não se compra com " + moeda, ERR_CONDICAO);
    if (moeda === "rubis" && !podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    // 02/12/2026 (item 4, igual ao Inventario.cs Comprar): o que não cabe na bag vai para o baú do quarto (sem limite)
    var it = eqNovo(inv.equip, tipo, nivel, moeda === "rubis" ? "loja_rubis" : "loja_coins", eqLocalParaNovo(inv.equip, tipo));
    if (gastarDoInicial(perfil, moeda === "coins" ? preco : 0, moeda === "rubis" ? preco : 0))
        it.semTroca = true;
    if (tipo === "rabiola")
        eqPorRabiolaNaPipa(inv.equip, it); // 11/12/2026 (item 3): vai para a pipa equipada (Equip.PorRabiolaNaPipa)
    var feito = movimentar(nk, logger, {
        userId: userId, id: "loja:" + pedidoId, coins: moeda === "coins" ? -preco : 0, rubis: moeda === "rubis" ? -preco : 0,
        motivo: "compra " + tipo + " nv" + nivel, gravar: [gravacaoInventario(userId, inv, versao)], perfil: perfil,
    });
    return ok({ comprado: feito, peca: feito ? it : null, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
// ------------------------------------------------------------ bag e baú do quarto (porte do Equip, 02/12/2026)
// Eduardo (02/12/2026): bag "mantém como está" (uma pipa além da equipada) e baú "inventário completo" = SEM LIMITE (os níveis
// 19/26/33/47 deixaram de limitar e foram apagados; o campo nivelBau fica no inventário gravado só por compatibilidade).
var EQ_PIPAS_EXTRAS_NA_BAG_MAX = 1;
var EQ_MSG_MOCHILA_CHEIA = "Mochila cheia: o item foi para o baú do seu quarto.";
/** A bag leva uma pipa além da equipada (EQ_PIPAS_EXTRAS_NA_BAG_MAX); o resto não tem limite. */
function eqCabeNaBag(e, tipo, quantos) {
    if (tipo !== "pipa")
        return true;
    var extras = 0;
    for (var _i = 0, _a = e.itens; _i < _a.length; _i++) {
        var it = _a[_i];
        if (it.tipo === "pipa" && it.local === "bag" && !it.dentro && it.uid !== e.pipa)
            extras++;
    }
    return extras + (quantos || 1) <= EQ_PIPAS_EXTRAS_NA_BAG_MAX;
}
/** Equip.LocalParaNovo: item novo vai para a bag se couber; senão para o baú do quarto (sem limite). */
function eqLocalParaNovo(e, tipo) { return eqCabeNaBag(e, tipo) ? "bag" : "bau"; }
/** Move um item solto (com o que estiver montado nele) entre a bag e o baú da casa, com as mesmas regras do jogo. */
var rpcEquipMover = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var uid = texto(p.uid, "uid", 32);
    var destino = p.destino === "bau" ? "bau" : p.destino === "bag" ? "bag" : "";
    if (!destino)
        throw erro("destino deve ser bag ou bau", ERR_ARG);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var it = null;
    for (var _i = 0, _b = e.itens; _i < _b.length; _i++) {
        var x = _b[_i];
        if (x.uid === uid)
            it = x;
    }
    if (!it || it.dentro)
        throw erro("Escolha um item solto.", ERR_CONDICAO);
    if (it.local === destino)
        return ok({ equip: e });
    if (it.uid === e.pipa || it.uid === e.carretel)
        throw erro("Item equipado não vai para o baú.", ERR_CONDICAO);
    if (destino === "bag" && !eqCabeNaBag(e, it.tipo))
        throw erro("A bag só leva uma pipa além da equipada.", ERR_CONDICAO);
    var alvo = it;
    alvo.local = destino;
    for (var _c = 0, _d = e.itens; _c < _d.length; _c++) {
        var d = _d[_c];
        if (d.dentro === alvo.uid)
            d.local = destino;
    }
    try {
        nk.storageWrite([gravacaoInventario(userId, inv, versao)]);
    }
    catch (er) {
        throw erro("o inventário mudou em outro lugar, tente de novo", 10);
    }
    return ok({ equip: e });
};
// Inventário e o que o jogador está usando. Gravado só pelo servidor (permissionWrite 0); o dono pode ler.
var COL_JOGADOR = "jogador";
var CHAVE_INVENTARIO = "inventario";
var CHAVE_VISUAL = "visual";
var CAMPOS_VISUAL = ["pipaModelo", "linha", "rabiola", "bone", "bag", "roupaCima", "roupaBaixo"];
/** 01/12/2026 (decisão 6): mochila (campo "bag") só depois da mochila básica da missão de boas-vindas. */
var MSG_SEM_MOCHILA = "Conquiste a mochila na missão de boas-vindas da Dona Cida primeiro.";
/**
 * Itens de graça que toda conta tem (os "gratis" do catálogo: pipa branca e linha 50). Desde 01/12/2026 (decisão 6) a mochila
 * básica não é mais "gratis": a conta nova começa sem mochila e ganha a básica na missão de boas-vindas (online.ts).
 */
function itensIniciais(nk) {
    var lista = [];
    var cat = catalogo(nk);
    for (var id in cat)
        if (cat[id].gratis)
            lista.push(id);
    return lista;
}
function visualInicial() {
    // 01/12/2026 (decisão 6): sem mochila até a missão de boas-vindas (era bag: "mochila_azul_laranja")
    return { pipaModelo: "pipa_branca", linha: "linha_50", rabiola: "", bone: "", bag: "", roupaCima: "", roupaBaixo: "" };
}
function lerInventario(nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId }]);
    if (r.length === 0)
        return { inv: { itens: itensIniciais(nk), equip: eqInicial() }, versao: "*" };
    var inv = copia(r[0].value);
    if (!inv.equip)
        inv.equip = eqInicial();
    // item de graça que entrou no catálogo depois que a conta foi criada
    for (var _i = 0, _a = itensIniciais(nk); _i < _a.length; _i++) {
        var id = _a[_i];
        if (inv.itens.indexOf(id) < 0)
            inv.itens.push(id);
    }
    return { inv: inv, versao: r[0].version };
}
/** Pedido de gravação do inventário, com a versão lida (se outro pedido mudou antes, este falha). */
function gravacaoInventario(userId, inv, versao) {
    return { collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId, value: inv, version: versao, permissionRead: 1, permissionWrite: 0 };
}
function lerVisual(nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId }]);
    return r.length ? copia(r[0].value) : visualInicial();
}
function temItem(inv, id) {
    return inv.itens.indexOf(id) >= 0;
}
/** Jogador escolhe o que usar. Só aceita item que ele tem (vazio = tirar). */
var rpcEquipar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var inv = lerInventario(nk, userId).inv;
    var vis = lerVisual(nk, userId);
    for (var _i = 0, CAMPOS_VISUAL_1 = CAMPOS_VISUAL; _i < CAMPOS_VISUAL_1.length; _i++) {
        var campo = CAMPOS_VISUAL_1[_i];
        if (!(campo in p))
            continue;
        var v = p[campo];
        if (v === "" && campo !== "pipaModelo" && campo !== "linha") {
            vis[campo] = "";
            continue;
        }
        if (typeof v !== "string" || !temItem(inv, v))
            throw erro("você não tem o item " + String(v), ERR_PROIBIDO);
        if (campo === "bag" && !temMochila(inv))
            throw erro(MSG_SEM_MOCHILA, ERR_CONDICAO);
        var item = catalogo(nk)[v];
        if (!item || item.campo !== campo)
            throw erro("o item " + v + " não vai em " + campo, ERR_ARG);
        vis[campo] = v;
    }
    nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: vis, permissionRead: 2, permissionWrite: 0 }]);
    return ok({ visual: vis });
};
// Conta: criação, idade/faixa, responsável (ECA Digital) e o estado que o jogo baixa ao entrar.
// Dados de idade e controles ficam no metadata da conta: o jogador lê, mas só o servidor grava.
var COL_CONVITES = "convites_responsavel";
var SISTEMA = "00000000-0000-0000-0000-000000000000";
/**
 * Desconta um gasto do saldo inicial restante (o saldo de graça é gasto primeiro).
 * Devolve true se alguma parte do preço saiu dele: aí o item comprado fica sem troca.
 */
function gastarDoInicial(p, coins, rubis) {
    var c = Math.min(coins, p.inicialCoins || 0), r = Math.min(rubis, p.inicialRubis || 0);
    p.inicialCoins = (p.inicialCoins || 0) - c;
    p.inicialRubis = (p.inicialRubis || 0) - r;
    return c > 0 || r > 0;
}
function lerPerfil(nk, userId) {
    return copia(nk.accountGetId(userId).user.metadata || {});
}
function gravarPerfil(nk, userId, p) {
    nk.accountUpdateId(userId, null, null, null, null, null, null, p);
}
/** Primeira vez que a conta entra: saldo inicial e itens de graça. Seguro chamar várias vezes. */
function garantirConta(nk, logger, userId) {
    var perfil = lerPerfil(nk, userId);
    if (perfil.iniciada)
        return perfil;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    movimentar(nk, logger, {
        userId: userId, id: "conta:inicial", coins: CONFIG.coinsIniciais, rubis: CONFIG.rubisIniciais, motivo: "saldo inicial",
        gravar: versao === "*" ? [gravacaoInventario(userId, inv, "*")] : [],
    });
    perfil.iniciada = true;
    perfil.criadaEm = perfil.criadaEm || Date.now();
    perfil.inicialCoins = CONFIG.coinsIniciais;
    perfil.inicialRubis = CONFIG.rubisIniciais;
    gravarPerfil(nk, userId, perfil);
    return perfil;
}
function idadeAtual(p) {
    return p.nascimento ? idadeDe(p.nascimento) : -1;
}
/** O que o chat deste jogador pode usar agora (idade + controles do responsável + verificação). */
function modoChat(p) {
    var idade = idadeAtual(p);
    if (idade < 0)
        return "desligado";
    var modo = idade < CONFIG.idadeChatLivre ? "frases" : idade < 18 ? "filtrado" : (p.idadeVerificada ? "livre" : "filtrado");
    var ordem = ["desligado", "frases", "filtrado", "livre"];
    if (p.chat && ordem.indexOf(p.chat) >= 0 && ordem.indexOf(p.chat) < ordem.indexOf(modo))
        modo = p.chat;
    return modo;
}
/** Pode jogar online agora? Devolve o motivo se não puder. */
function bloqueioDeEntrada(p) {
    if (!p.nascimento)
        return "informe a data de nascimento";
    var idade = idadeAtual(p);
    if (idade < CONFIG.idadeMinima)
        return "idade mínima: " + CONFIG.idadeMinima + " anos";
    if (idade <= CONFIG.idadeComResponsavel && !p.responsavelId)
        return "conta precisa estar ligada a um responsável";
    return "";
}
function podeGastarRubis(p) {
    return idadeAtual(p) >= 18 || p.gastarRubis === true;
}
/** Tudo que o jogo precisa ao entrar: saldo, itens, visual, progresso, idade e situação da conta. */
var rpcContaEstado = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var perfil = garantirConta(nk, logger, userId);
    return ok({
        saldo: saldoDe(nk, userId),
        itens: lerInventario(nk, userId).inv.itens,
        equip: lerInventario(nk, userId).inv.equip,
        visual: lerVisual(nk, userId),
        /** Reelo Bikes, Reelo Skate e manobras de pipa (lojas.ts): { bike, skate, pipa }. */
        lojas: estadoLojas(nk, userId),
        taxaRecuperarBike: CONFIG.taxaRecuperarBike,
        faixa: perfil.faixa || "",
        nascimentoInformado: !!perfil.nascimento,
        chat: modoChat(perfil),
        gastarRubis: podeGastarRubis(perfil),
        bloqueio: bloqueioDeEntrada(perfil),
        pacotesRubi: CONFIG.pacotesRubi,
        coinsPorRubi: CONFIG.coinsPorRubi,
        /** 01/12/2026 (decisão 6): mochila básica e a missão de boas-vindas da Dona Cida (online.ts). */
        temMochila: temMochila(lerInventario(nk, userId).inv),
        boasVindas: resumoBoasVindas(ctx, nk, userId),
        /** 01/12/2026 (decisão 7): avisos não lidos e prazos de silêncio/suspensão (moderacao.ts). */
        moderacao: resumoModeracao(ctx, nk, userId),
        precoCorCarretel: CONFIG.precoCorCarretel,
        /** 09/12/2026: progresso das missões "A roda da Vila" (missoes.ts). */
        rodaVila: resumoRodaVila(lerRodaVila(nk, userId).r),
        /** 12/12/2026: avatar da conta (lobby V4, lobby.ts): {ficha, em} ou null (conta ainda sem personagem). */
        avatar: lerAvatar(nk, userId),
    });
};
/** Data de nascimento: informada uma vez só (mudar depois é pelo suporte). */
var rpcContaNascimento = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var perfil = garantirConta(nk, logger, userId);
    var nasc = texto(p.nascimento, "nascimento", 10);
    // a data vem do cadastro no site (beta.ts); a mesma data de novo só confirma, outra data é recusada
    if (perfil.nascimento === nasc)
        return ok({ faixa: perfil.faixa, chat: modoChat(perfil), bloqueio: bloqueioDeEntrada(perfil) });
    if (perfil.nascimento)
        throw erro("a data de nascimento já foi informada; fale com o suporte para corrigir", ERR_JA_EXISTE);
    var idade = idadeDe(nasc);
    perfil.nascimento = nasc;
    perfil.faixa = faixaDe(idade);
    gravarPerfil(nk, userId, perfil);
    return ok({ faixa: perfil.faixa, chat: modoChat(perfil), bloqueio: bloqueioDeEntrada(perfil) });
};
/** Menor gera um código para o responsável digitar na conta dele (vale 24 h). */
var rpcResponsavelCodigo = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var perfil = garantirConta(nk, logger, userId);
    if (!perfil.nascimento)
        throw erro("informe a data de nascimento antes", ERR_CONDICAO);
    if (perfil.responsavelId)
        throw erro("a conta já tem responsável", ERR_JA_EXISTE);
    var letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    var codigo = "";
    var bruto = nk.uuidv4().replace(/-/g, "");
    for (var i = 0; i < 8; i++)
        codigo += letras.charAt(parseInt(bruto.substr(i * 2, 2), 16) % letras.length);
    nk.storageWrite([{
            collection: COL_CONVITES, key: codigo, userId: SISTEMA,
            value: { menorId: userId, expira: Date.now() + 86400000 }, permissionRead: 0, permissionWrite: 0,
        }]);
    return ok({ codigo: codigo, validoHoras: 24 });
};
/** Responsável (adulto) digita o código do menor e passa a ser o responsável pela conta. */
var rpcResponsavelAceitar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var codigo = texto(p.codigo, "codigo", 16).toUpperCase();
    var resp = garantirConta(nk, logger, userId);
    if (idadeAtual(resp) < 18)
        throw erro("o responsável precisa ter 18 anos ou mais", ERR_PROIBIDO);
    if (!resp.idadeVerificada)
        throw erro("o responsável precisa ter a idade verificada pelo site", ERR_PROIBIDO);
    var r = nk.storageRead([{ collection: COL_CONVITES, key: codigo, userId: SISTEMA }]);
    if (r.length === 0 || r[0].value.expira < Date.now())
        throw erro("código inválido ou vencido", ERR_NAO_ACHOU);
    var menorId = r[0].value.menorId;
    if (menorId === userId)
        throw erro("código inválido", ERR_ARG);
    var menor = lerPerfil(nk, menorId);
    if (menor.responsavelId)
        throw erro("a conta já tem responsável", ERR_JA_EXISTE);
    menor.responsavelId = userId;
    if (menor.gastarRubis === undefined)
        menor.gastarRubis = false;
    gravarPerfil(nk, menorId, menor);
    resp.menores = (resp.menores || []).concat([menorId]);
    gravarPerfil(nk, userId, resp);
    nk.storageDelete([{ collection: COL_CONVITES, key: codigo, userId: SISTEMA }]);
    return ok({ menorId: menorId });
};
/** Responsável muda os controles de um menor dele: chat e permissão de gastar Rubis. */
var rpcResponsavelControles = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var menorId = texto(p.menorId, "menorId", 64);
    var menor = lerPerfil(nk, menorId);
    if (menor.responsavelId !== userId)
        throw erro("você não é o responsável por esta conta", ERR_PROIBIDO);
    if ("chat" in p) {
        if (["livre", "filtrado", "frases", "desligado"].indexOf(p.chat) < 0)
            throw erro("chat inválido", ERR_ARG);
        menor.chat = p.chat;
    }
    if ("gastarRubis" in p)
        menor.gastarRubis = p.gastarRubis === true;
    gravarPerfil(nk, menorId, menor);
    return ok({ chat: modoChat(menor), gastarRubis: podeGastarRubis(menor) });
};
/**
 * Login por Discord e Steam: o site faz o OAuth e devolve ao jogo um id assinado.
 * Sem esta conferência qualquer um poderia entrar com o id de outra pessoa.
 * id "discord:<n>" ou "steam:<n>"; vars.exp (segundos) e vars.assinatura = hex(HMAC-SHA256(id|exp, SEGREDO_SITE)).
 * id "pv:<id da conta>": só o próprio servidor assina, na troca do bilhete do launcher pela sessão (beta.ts).
 */
function conferirIdDoSite(ctx, nk, conta) {
    var id = conta.id || "";
    if (!/^(discord|steam):\d{1,24}$/.test(id) && !/^pv:[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(id))
        throw erro("login inválido", ERR_PROIBIDO);
    var vars = conta.vars || {};
    var exp = parseInt(vars.exp || "0", 10);
    var agora = Math.floor(Date.now() / 1000);
    if (!(exp > agora && exp < agora + 600))
        throw erro("login vencido, entre de novo pelo site", ERR_PROIBIDO);
    var segredo = ctx.env["SEGREDO_SITE"];
    if (!segredo)
        throw erro("login por site não configurado", ERR_INTERNO);
    var esperado = nk.base16Encode(nk.hmacSha256Hash(id + "|" + exp, segredo));
    if (!igualSeguro(String(vars.assinatura || "").toLowerCase(), esperado.toLowerCase()))
        throw erro("login inválido", ERR_PROIBIDO);
}
var antesLoginCustom = function (ctx, logger, nk, dados) {
    conferirIdDoSite(ctx, nk, dados.account || {});
    if (dados.account && /^pv:/.test(dados.account.id || "")) {
        // bilhete do launcher: a conta já existe (nunca cria) e a assinatura não vai parar dentro da sessão
        dados.create = false;
        dados.account.vars = {};
    }
    return dados;
};
/** Ligar Discord/Steam a uma conta que já existe: a mesma conferência do login. */
var antesLigarCustom = function (ctx, logger, nk, dados) {
    conferirIdDoSite(ctx, nk, dados);
    return dados;
};
/**
 * O que o jogo do jogador NÃO pode fazer direto no Nakama: gravar ou apagar armazenamento (forjaria inventário,
 * progresso, trocas) e entrar por formas de login que o Pipa Verse não usa (conta anônima por aparelho facilitaria
 * criar contas em massa para pegar o saldo inicial). Só e-mail, Google e Discord/Steam pelo site.
 */
var proibidoParaJogador = function (ctx, logger, nk, dados) {
    throw erro("não permitido", ERR_PROIBIDO);
};
/** Formato do apelido (também conferido no cadastro do site, beta.ts). */
function apelidoNoFormato(n) {
    return /^[A-Za-zÀ-ÿ0-9 _.\-]{3,20}$/.test(n);
}
/** Apelido visível para os outros: 3 a 20 letras/números, sem palavra bloqueada. */
var antesAtualizarConta = function (ctx, logger, nk, dados) {
    var nomes = [dados.displayName, dados.username];
    for (var _i = 0, nomes_1 = nomes; _i < nomes_1.length; _i++) {
        var n = nomes_1[_i];
        if (n === undefined || n === null || n === "")
            continue;
        if (typeof n !== "string" || !apelidoNoFormato(n))
            throw erro("apelido: 3 a 20 letras ou números", ERR_ARG);
        if (filtrar(nk, n) !== n)
            throw erro("apelido não permitido", ERR_ARG);
        // 01/12/2026 (decisão 3): nome do Digo reservado (só a conta oficial usa)
        if (apelidoProibidoPara(nk, ctx.userId || "", n))
            throw erro("Esse apelido é reservado. Escolha outro.", ERR_ARG);
    }
    var apelido = dados.displayName;
    if (typeof apelido === "string" && apelido && !reservarApelidoParaConta(nk, apelido, ctx.userId || "", logger))
        throw erro("Esse apelido já está em uso. Escolha outro.", ERR_ARG);
    return dados;
};
// Lojas do jogo: o preço vem do catálogo do servidor, nunca do jogo.
// dados/catalogo.json é exportado do Catalogo do Unity (ferramenta ExportarCatalogoServidor).
function lerCatalogoDoArquivo(nk) {
    var bruto = JSON.parse(nk.fileRead("dados/catalogo.json"));
    var novo = {};
    for (var _i = 0, _a = bruto.itens; _i < _a.length; _i++) {
        var it = _a[_i];
        if (!it.id || novo[it.id])
            throw new Error("catálogo: id vazio ou repetido: " + it.id);
        if (it.coins < 0 || it.rubis < 0)
            throw new Error("catálogo: preço negativo em " + it.id);
        novo[it.id] = it;
    }
    return novo;
}
function catalogo(nk) {
    return emCache(nk, "catalogo", function () { return lerCatalogoDoArquivo(nk); });
}
function carregarCatalogo(nk, logger) {
    logger.info("catálogo: %d itens", Object.keys(lerCatalogoDoArquivo(nk)).length);
}
/**
 * Compra um item. pedidoId (gerado pelo jogo) faz o mesmo clique repetido valer uma vez só.
 * 01/12/2026 (Modo Online, decisões 6 e 8): item "pegar" (preço 0) sai de graça, como o "Pegar" da loja do jogo; mochila (campo
 * "bag") só depois da mochila básica; equipar: true já veste (igual ao Clicar do Inventario.cs: "comprado! Já está equipado").
 * Pedido: { item, moeda, pedidoId, equipar? }. Resposta: { comprado, saldo, itens, visual }.
 */
var rpcLojaComprar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var id = texto(p.item, "item", 80);
    var moeda = p.moeda === "rubis" ? "rubis" : "coins";
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var item = catalogo(nk)[id];
    if (!item)
        throw erro("item não existe: " + id, ERR_NAO_ACHOU);
    var pegar = item.pegar === true && item.coins === 0 && item.rubis === 0;
    var preco = pegar ? 0 : moeda === "rubis" ? item.rubis : item.coins;
    if (!pegar && preco <= 0)
        throw erro("este item não se compra com " + moeda, ERR_CONDICAO);
    if (moeda === "rubis" && !pegar && !podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    // o mesmo clique chegando de novo (reconexão): responde o que já aconteceu, sem cobrar
    if (movimentoExiste(nk, userId, "loja:" + pedidoId))
        return ok({ comprado: false, saldo: saldoDe(nk, userId), itens: inv.itens, visual: lerVisual(nk, userId) });
    if (temItem(inv, id))
        throw erro("você já tem este item", ERR_JA_EXISTE);
    if (item.campo === "bag" && !temMochila(inv))
        throw erro(MSG_SEM_MOCHILA, ERR_CONDICAO);
    inv.itens.push(id);
    if (!pegar && gastarDoInicial(perfil, moeda === "coins" ? preco : 0, moeda === "rubis" ? preco : 0))
        inv.semTroca = (inv.semTroca || []).concat([id]);
    var gravar = [gravacaoInventario(userId, inv, versao)];
    if (p.equipar === true && item.campo && CAMPOS_VISUAL.indexOf(item.campo) >= 0) {
        var vis = lerVisual(nk, userId);
        vis[item.campo] = id;
        // vestido ocupa cima e baixo (Inventario.VestirRoupa)
        if (item.campo === "roupaCima" && item.parte === "inteira")
            vis.roupaBaixo = "";
        if (item.campo === "roupaBaixo") {
            var cima = catalogo(nk)[vis.roupaCima];
            if (cima && cima.parte === "inteira")
                vis.roupaCima = "";
        }
        gravar.push({ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: vis, permissionRead: 2, permissionWrite: 0 });
    }
    var feito = movimentar(nk, logger, {
        userId: userId, id: "loja:" + pedidoId,
        coins: moeda === "coins" ? -preco : 0, rubis: moeda === "rubis" ? -preco : 0,
        motivo: (pegar ? "pegou " : "compra ") + id, gravar: gravar, perfil: pegar ? undefined : perfil,
    });
    return ok({ comprado: feito, saldo: saldoDe(nk, userId), itens: lerInventario(nk, userId).inv.itens, visual: lerVisual(nk, userId) });
};
/** Converte Rubis em Coins (só neste sentido). */
var rpcRubiParaCoin = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var rubis = inteiro(p.rubis, "rubis", 1, 100000);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    if (!podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar o uso de Rubis", ERR_PROIBIDO);
    var antes = perfil.inicialRubis || 0;
    gastarDoInicial(perfil, 0, rubis);
    perfil.inicialCoins = (perfil.inicialCoins || 0) + (antes - (perfil.inicialRubis || 0)) * CONFIG.coinsPorRubi;
    var feito = movimentar(nk, logger, {
        userId: userId, id: "conversao:" + pedidoId, coins: rubis * CONFIG.coinsPorRubi, rubis: -rubis, motivo: "rubi para coin", perfil: perfil,
    });
    return ok({ convertido: feito, saldo: saldoDe(nk, userId) });
};
// Baús de equipamento (porte do Equip.GerarOfertas/PrecoBau/AbrirBau do jogo, Bíblia P1 + P2 §13).
// Mostram as peças exatas e o preço antes de comprar (sem sorteio depois de pagar: decisão d8).
// As três ofertas são geradas pelo servidor e ficam guardadas até a compra ou a virada do dia,
// para ninguém pedir ofertas novas sem parar até sair uma boa.
var CHAVE_BAU = "bau_ofertas";
var BAU_TIPOS = ["armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel"];
/** Comum: 3 peças níveis 1–4 · Avançado: 4 peças 5–7 · Lendário: 5 peças 8–10. */
function bauFaixa(categoria) {
    return categoria === "lendario" ? { pecas: 5, min: 8, max: 10 } : categoria === "avancado" ? { pecas: 4, min: 5, max: 7 } : { pecas: 3, min: 1, max: 4 };
}
/** P2 §13: soma dos preços em Rubis das peças, −15%, arredondado para cima (conta em inteiros, igual ao jogo). */
function bauPreco(o) {
    var soma = 0;
    for (var _i = 0, _a = o.niveis; _i < _a.length; _i++) {
        var nv = _a[_i];
        soma += EQ_PRECO_RUBIS[nv];
    }
    return Math.floor((soma * 85 + 99) / 100);
}
/** Números aleatórios a partir de um uuid novo (o Nakama não tem Math.random confiável entre cópias). */
function bauSorteador(nk) {
    var bytes = "";
    return function (n) {
        if (bytes.length < 8)
            bytes += nk.uuidv4().replace(/-/g, "");
        var v = parseInt(bytes.substr(0, 8), 16);
        bytes = bytes.substr(8);
        return v % n;
    };
}
function bauGerarOfertas(nk, categoria) {
    var f = bauFaixa(categoria);
    var r = bauSorteador(nk);
    var lista = [];
    for (var k = 0; k < 3; k++) {
        var o = { categoria: categoria, tipos: [], niveis: [], precoRubis: 0 };
        var base = f.min + r(f.max - f.min + 1);
        // um só sentido: no máximo 1 nível de diferença entre as peças (compatibilidade)
        var lado = base === f.max ? -1 : base === f.min ? 1 : (r(2) === 0 ? -1 : 1);
        var tipos = BAU_TIPOS.slice();
        for (var i = tipos.length - 1; i > 0; i--) {
            var j = r(i + 1);
            var x = tipos[i];
            tipos[i] = tipos[j];
            tipos[j] = x;
        }
        for (var _i = 0, _a = tipos.slice(0, f.pecas); _i < _a.length; _i++) {
            var t = _a[_i];
            o.tipos.push(t);
            o.niveis.push(Math.max(f.min, Math.min(f.max, base + (r(3) === 0 ? lado : 0))));
        }
        o.precoRubis = bauPreco(o);
        lista.push(o);
    }
    return lista;
}
function bauCategoria(v) {
    if (["comum", "avancado", "lendario"].indexOf(v) < 0)
        throw erro("categoria de baú inválida", ERR_ARG);
    return v;
}
function lerOfertas(nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_BAU, userId: userId }]);
    return r.length ? { o: copia(r[0].value), versao: r[0].version } : { o: {}, versao: "*" };
}
/** As ofertas do dia para a categoria. Comprar zera a lista; lista vazia no mesmo dia não sorteia outra. */
var rpcBauOfertas = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var cat = bauCategoria(lerPedido(payload).categoria);
    var _a = lerOfertas(nk, userId), o = _a.o, versao = _a.versao;
    var hoje = diaDeHoje();
    // dia já gravado, mesmo com a lista vazia: a compra encerrou o conjunto e não sorteia outro até a meia-noite
    if (!o[cat] || o[cat].dia !== hoje) {
        o[cat] = { dia: hoje, ofertas: bauGerarOfertas(nk, cat) };
        nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_BAU, userId: userId, value: o, version: versao, permissionRead: 1, permissionWrite: 0 }]);
    }
    return ok({ categoria: cat, ofertas: o[cat].ofertas });
};
/** Compra uma das três ofertas pelo preço mostrado. As peças entram no equipamento; as ofertas do dia acabam. */
var rpcBauComprar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var cat = bauCategoria(p.categoria);
    var indice = inteiro(p.oferta, "oferta", 0, 2);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    if (movimentoExiste(nk, userId, "bau:" + pedidoId))
        return ok({ comprado: false, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
    if (!podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    var _a = lerOfertas(nk, userId), o = _a.o, versao = _a.versao;
    var grupo = o[cat];
    if (!grupo || grupo.dia !== diaDeHoje() || !grupo.ofertas[indice])
        throw erro("oferta vencida: abra o baú de novo", ERR_CONDICAO);
    var oferta = grupo.ofertas[indice];
    if (oferta.precoRubis !== bauPreco(oferta))
        throw erro("preço da oferta inválido", ERR_INTERNO);
    var _b = lerInventario(nk, userId), inv = _b.inv, vInv = _b.versao;
    var pecas = [];
    for (var i = 0; i < oferta.tipos.length; i++)
        pecas.push(eqNovo(inv.equip, oferta.tipos[i], oferta.niveis[i], "bau_equip"));
    if (gastarDoInicial(perfil, 0, oferta.precoRubis))
        for (var _i = 0, pecas_1 = pecas; _i < pecas_1.length; _i++) {
            var pc = pecas_1[_i];
            pc.semTroca = true;
        }
    grupo.ofertas = [];
    var feito = movimentar(nk, logger, {
        userId: userId, id: "bau:" + pedidoId, coins: 0, rubis: -oferta.precoRubis, motivo: "baú " + cat, perfil: perfil,
        gravar: [gravacaoInventario(userId, inv, vInv),
            { collection: COL_JOGADOR, key: CHAVE_BAU, userId: userId, value: o, version: versao, permissionRead: 1, permissionWrite: 0 }],
    });
    return ok({ comprado: feito, pecas: feito ? pecas : [], saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
// Lojas de rodas e de manobras: Reelo Bikes, Reelo Skate e a aba Manobras da Reelo Pipas.
// Porte das regras do jogo (Historia/Bicicletaria.cs, Historia/LojaSkate.cs, Historia/ManobrasPipa.cs) e das compras feitas nas
// telas Demo/InventarioRodas.cs e Demo/InventarioManobrasPipa.cs, mais a taxa de Bike/JogoRecuperarBike.cs.
// Preços e catálogos ficam em dados/lojas.json (com a origem de cada tabela no C#); o jogo é a fonte da verdade.
//
// Cada loja guarda o estado do jogador numa chave própria da coleção "jogador" (loja_bike, loja_skate, loja_pipa_manobras),
// no mesmo formato do EstadoBike/EstadoSkate/EstadoPipaManobras do jogo (só os campos de compra: a posição da bike/skate
// continua no jogo). Toda compra grava esse estado junto com a carteira no mesmo movimentar(), com a versão lida:
// se dois pedidos chegarem juntos, o segundo falha inteiro (ABORTED) e o jogo pede de novo.
var LOJAS_MANOBRAS = ["bike", "skate", "pipa"];
var LOJAS_RODAS = ["bike", "skate"];
var CATEGORIAS_MANOBRA = ["gratuita", "basica", "avancada", "lendaria"];
function lerLojasDoArquivo(nk) {
    var bruto = JSON.parse(nk.fileRead("dados/lojas.json"));
    var lojas = {};
    for (var _i = 0, LOJAS_MANOBRAS_1 = LOJAS_MANOBRAS; _i < LOJAS_MANOBRAS_1.length; _i++) {
        var nome = LOJAS_MANOBRAS_1[_i];
        var d = bruto[nome];
        if (!d || !d.chave || !d.manobras)
            throw new Error("lojas.json: falta a loja " + nome);
        if (d.manobras[d.gratuita] !== "gratuita")
            throw new Error("lojas.json: " + nome + ": a manobra gratuita não está no catálogo");
        var basicas = 0;
        for (var id in d.manobras) {
            if (CATEGORIAS_MANOBRA.indexOf(d.manobras[id]) < 0)
                throw new Error("lojas.json: " + nome + ": categoria inválida em " + id);
            if (d.manobras[id] === "basica")
                basicas++;
        }
        if (d.basicasParaLiberar < 1 || d.basicasParaLiberar > basicas)
            throw new Error("lojas.json: " + nome + ": basicasParaLiberar fora do catálogo");
        if (!(d.vagas >= 1) || !(d.precoBasica > 0) || !(d.precoAvancada > 0) || !(d.lendariaPrimeira > 0) || !(d.lendariaPasso >= 0))
            throw new Error("lojas.json: " + nome + ": vagas ou preço inválido");
        if (d.pecas && (!d.precoPeca || d.precoPeca.length !== 4 || !d.nivelPecaEmRubis))
            throw new Error("lojas.json: " + nome + ": precoPeca deve ter 4 posições (0..3)");
        for (var _a = 0, _b = d.dePegs || []; _a < _b.length; _a++) {
            var id = _b[_a];
            if (!d.manobras[id])
                throw new Error("lojas.json: " + nome + ": dePegs com manobra que não existe: " + id);
        }
        if (d.dePegs && (!d.pecas || d.pecas.indexOf("pegs") < 0))
            throw new Error("lojas.json: " + nome + ": dePegs sem a peça pegs");
        for (var t in d.visual || {}) {
            var v = d.visual[t];
            if (!v.campo || !(v.preco > 0) || !v.valores || v.valores.length === 0)
                throw new Error("lojas.json: " + nome + ": visual " + t + " inválido");
        }
        lojas[nome] = d;
    }
    return lojas;
}
function dadosLojas(nk) {
    return emCache(nk, "lojas", function () { return lerLojasDoArquivo(nk); });
}
function carregarLojas(nk, logger) {
    var l = lerLojasDoArquivo(nk);
    logger.info("lojas: bike %d manobras, skate %d, pipa %d", Object.keys(l.bike.manobras).length, Object.keys(l.skate.manobras).length, Object.keys(l.pipa.manobras).length);
}
function nomeLoja(v, lista) {
    if (typeof v !== "string" || lista.indexOf(v) < 0)
        throw erro("loja deve ser " + lista.join(" ou "), ERR_ARG);
    return v;
}
/** Estado de quem nunca comprou nada: só a manobra gratuita, já na vaga 1 (igual aos construtores do jogo). */
function lojaInicial(d) {
    var e = { colecao: [d.gratuita], equipadas: [d.gratuita], lendariasCompradas: 0 };
    lojaNormalizar(d, e);
    return e;
}
/** Igual ao Normalizar do jogo: listas no tamanho certo, campos novos com o padrão, manobras tiradas do catálogo saem. */
function lojaNormalizar(d, e) {
    e.colecao = (e.colecao || [d.gratuita]).filter(function (id) { return !!d.manobras[id]; });
    if (e.colecao.indexOf(d.gratuita) < 0)
        e.colecao.unshift(d.gratuita);
    e.equipadas = e.equipadas || [];
    for (var i = 0; i < e.equipadas.length; i++)
        if (e.equipadas[i] && !d.manobras[e.equipadas[i]])
            e.equipadas[i] = "";
    while (e.equipadas.length < d.vagas)
        e.equipadas.push("");
    e.lendariasCompradas = e.lendariasCompradas || 0;
    if (d.pecas) {
        e.pecas = e.pecas || [];
        while (e.pecas.length < d.pecas.length)
            e.pecas.push(0);
    }
    for (var t in d.visual || {}) {
        var v = d.visual[t];
        if (e[v.campo] === undefined || e[v.campo] === null)
            e[v.campo] = v.padrao;
    }
}
function lerLoja(nk, userId, nome) {
    var d = dadosLojas(nk)[nome];
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: d.chave, userId: userId }]);
    if (r.length === 0)
        return { e: lojaInicial(d), versao: "*" };
    var e = copia(r[0].value);
    lojaNormalizar(d, e);
    return { e: e, versao: r[0].version };
}
function gravacaoLoja(nk, userId, nome, e, versao) {
    return { collection: COL_JOGADOR, key: dadosLojas(nk)[nome].chave, userId: userId, value: e, version: versao, permissionRead: 1, permissionWrite: 0 };
}
/** Estado das três lojas, como vai no conta_estado e no lojas_estado. */
function estadoLojas(nk, userId) {
    var s = {};
    for (var _i = 0, LOJAS_MANOBRAS_2 = LOJAS_MANOBRAS; _i < LOJAS_MANOBRAS_2.length; _i++) {
        var nome = LOJAS_MANOBRAS_2[_i];
        s[nome] = lerLoja(nk, userId, nome).e;
    }
    return s;
}
function lojaBasicas(d, e) {
    var n = 0;
    for (var _i = 0, _a = e.colecao; _i < _a.length; _i++) {
        var id = _a[_i];
        if (d.manobras[id] === "basica")
            n++;
    }
    return n;
}
/** Bike.Preco / SkateLoja.Preco / PipaManobras.Preco: básica 300, avançada 600 (Coins), lendária 100 + 20 por lendária já comprada (Rubis). */
function lojaPrecoManobra(d, e, categoria) {
    if (categoria === "basica")
        return { preco: d.precoBasica, rubis: false };
    if (categoria === "avancada")
        return { preco: d.precoAvancada, rubis: false };
    if (categoria === "lendaria")
        return { preco: d.lendariaPrimeira + d.lendariaPasso * e.lendariasCompradas, rubis: true };
    return { preco: 0, rubis: false };
}
function lojaNivelPeca(d, e, peca) {
    var i = d.pecas ? d.pecas.indexOf(peca) : -1;
    return i < 0 || !e.pecas ? 0 : e.pecas[i];
}
function lojaTemPegs(d, e) {
    return lojaNivelPeca(d, e, "pegs") > 0;
}
function lojaPrecisaPegs(d, id) {
    return (d.dePegs || []).indexOf(id) >= 0;
}
/** Mesma conferência de saldo do jogo ("Faltam N ..."), antes de mexer em qualquer coisa. */
function lojaConferirSaldo(nk, userId, preco, rubis) {
    var s = saldoDe(nk, userId);
    var tem = rubis ? s.rubis : s.coins;
    if (tem < preco)
        throw erro((rubis ? "Reelo Rubis insuficientes: faltam " : "Reelo Coins insuficientes: faltam ") + (preco - tem) + ".", ERR_CONDICAO);
}
/**
 * Cobra e grava a loja junto. O gasto sai primeiro do saldo inicial da conta (gastarDoInicial), como em toda compra:
 * manobras, peças e visual não vão para a troca, mas sem isto o saldo inicial "sobraria" e marcaria como sem troca
 * um item comprado depois com moedas ganhas jogando.
 */
function lojaCobrar(nk, logger, userId, perfil, idMov, preco, rubis, motivo, gravar) {
    gastarDoInicial(perfil, rubis ? 0 : preco, rubis ? preco : 0);
    return movimentar(nk, logger, {
        userId: userId, id: idMov, coins: rubis ? 0 : -preco, rubis: rubis ? -preco : 0, motivo: motivo, gravar: gravar, perfil: perfil,
    });
}
function lojaGravarSemCobrar(nk, userId, nome, e, versao) {
    try {
        nk.storageWrite([gravacaoLoja(nk, userId, nome, e, versao)]);
    }
    catch (er) {
        throw erro("a loja mudou em outro lugar, tente de novo", 10);
    } // ABORTED
}
/** Equipa numa vaga (Bike.Equipar / SkateLoja.Equipar / PipaManobras.Equipar). Erro com a mensagem do jogo. */
function lojaEquipar(d, e, id, vaga) {
    if (e.colecao.indexOf(id) < 0)
        throw erro("Compre a manobra antes de equipar.", ERR_CONDICAO);
    if (vaga < 0 || vaga >= d.vagas)
        throw erro("Vaga inválida.", ERR_ARG);
    if (lojaPrecisaPegs(d, id) && !lojaTemPegs(d, e))
        throw erro("Essa manobra precisa de pegs: compre na aba Peças.", ERR_CONDICAO);
    var ja = e.equipadas.indexOf(id);
    if (ja >= 0)
        e.equipadas[ja] = "";
    e.equipadas[vaga] = id;
}
// ------------------------------------------------------------ rotas
/** Estado das três lojas e o saldo (o mesmo campo "lojas" vem no conta_estado). */
var rpcLojasEstado = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    return ok({ saldo: saldoDe(nk, userId), lojas: estadoLojas(nk, userId), taxaRecuperarBike: CONFIG.taxaRecuperarBike });
};
/**
 * Compra uma manobra (Bike.Comprar / SkateLoja.Comprar / PipaManobras.Comprar). Pedido: { loja, manobra, pedidoId }.
 * A manobra entra na coleção e vai para a primeira vaga livre (na bike, manobra de pegs sem pegs fica só na coleção).
 */
var rpcManobraComprar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var nome = nomeLoja(p.loja, LOJAS_MANOBRAS);
    var id = texto(p.manobra, "manobra", 40);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var d = dadosLojas(nk)[nome];
    var idMov = "manobra_" + nome + ":" + pedidoId;
    var _a = lerLoja(nk, userId, nome), e = _a.e, versao = _a.versao;
    // o mesmo clique chegando de novo: responde o que já aconteceu, sem cobrar
    if (movimentoExiste(nk, userId, idMov))
        return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), estado: e });
    var cat = d.manobras[id];
    if (!cat)
        throw erro("manobra não existe: " + id, ERR_NAO_ACHOU);
    if (cat === "gratuita")
        throw erro("Esta manobra já é sua, de graça.", ERR_CONDICAO);
    if (e.colecao.indexOf(id) >= 0)
        throw erro("Já está na sua coleção.", ERR_JA_EXISTE);
    if (cat !== "basica" && lojaBasicas(d, e) < d.basicasParaLiberar)
        throw erro("Libera depois das " + d.basicasParaLiberar + " básicas (" + lojaBasicas(d, e) + "/" + d.basicasParaLiberar + ").", ERR_CONDICAO);
    var _b = lojaPrecoManobra(d, e, cat), preco = _b.preco, rubis = _b.rubis;
    if (rubis && !podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    lojaConferirSaldo(nk, userId, preco, rubis);
    if (rubis)
        e.lendariasCompradas++;
    e.colecao.push(id);
    var vaga = lojaPrecisaPegs(d, id) && !lojaTemPegs(d, e) ? -1 : e.equipadas.indexOf("");
    if (vaga >= 0)
        e.equipadas[vaga] = id;
    var feito = lojaCobrar(nk, logger, userId, perfil, idMov, preco, rubis, "manobra " + nome + " " + id, [gravacaoLoja(nk, userId, nome, e, versao)]);
    return ok({ comprado: feito, preco: preco, moeda: rubis ? "rubis" : "coins", vaga: feito ? vaga : -1,
        saldo: saldoDe(nk, userId), estado: lerLoja(nk, userId, nome).e });
};
/** Põe uma manobra da coleção numa vaga (0–3), trocando a que estava lá. Grátis. Pedido: { loja, manobra, vaga }. */
var rpcManobraEquipar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var nome = nomeLoja(p.loja, LOJAS_MANOBRAS);
    var id = texto(p.manobra, "manobra", 40);
    var d = dadosLojas(nk)[nome];
    var vaga = inteiro(p.vaga, "vaga", 0, d.vagas - 1);
    var _a = lerLoja(nk, userId, nome), e = _a.e, versao = _a.versao;
    lojaEquipar(d, e, id, vaga);
    lojaGravarSemCobrar(nk, userId, nome, e, versao);
    return ok({ estado: e });
};
/** Tira a manobra da vaga (continua na coleção). Grátis. Pedido: { loja, manobra }. */
var rpcManobraDesequipar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var nome = nomeLoja(p.loja, LOJAS_MANOBRAS);
    var id = texto(p.manobra, "manobra", 40);
    var _a = lerLoja(nk, userId, nome), e = _a.e, versao = _a.versao;
    var i = e.equipadas.indexOf(id);
    if (i < 0)
        throw erro("Não está equipada.", ERR_CONDICAO);
    e.equipadas[i] = "";
    lojaGravarSemCobrar(nk, userId, nome, e, versao);
    return ok({ estado: e });
};
/**
 * Compra e instala uma peça (Bike.ComprarPeca / SkateLoja.ComprarPeca): nível 1 = 300 Coins, 2 = 600 Coins, 3 = 100 Rubis;
 * só para cima (pode pular nível). Pedido: { loja: "bike"|"skate", peca, nivel, pedidoId, equipar?: { manobra, vaga } }.
 * Primeiro par de pegs na bike: as manobras de pegs da coleção vão para as vagas livres. "equipar" é o botão
 * "Pegs (...) e equipar" da bicicletaria (InventarioRodas.cs): instala e já equipa a manobra, na mesma gravação.
 */
var rpcRodasPecaComprar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var nome = nomeLoja(p.loja, LOJAS_RODAS);
    var peca = texto(p.peca, "peca", 24);
    var nivel = inteiro(p.nivel, "nivel", 1, 3);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var d = dadosLojas(nk)[nome];
    var idMov = "peca_" + nome + ":" + pedidoId;
    var _a = lerLoja(nk, userId, nome), e = _a.e, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), estado: e });
    var indice = d.pecas.indexOf(peca);
    if (indice < 0)
        throw erro("peça não existe: " + peca, ERR_NAO_ACHOU);
    var atual = e.pecas[indice];
    if (nivel <= atual)
        throw erro(nivel === atual ? "É a peça que já está instalada." : "Já tem uma peça melhor instalada.", ERR_JA_EXISTE);
    var equipar = null;
    if (p.equipar !== undefined && p.equipar !== null) {
        if (peca !== "pegs" || !d.dePegs)
            throw erro("equipar junto só vale na compra dos pegs", ERR_ARG);
        equipar = { manobra: texto(p.equipar.manobra, "equipar.manobra", 40), vaga: inteiro(p.equipar.vaga, "equipar.vaga", 0, d.vagas - 1) };
        if (e.colecao.indexOf(equipar.manobra) < 0)
            throw erro("Compre a manobra antes de equipar.", ERR_CONDICAO);
    }
    var preco = d.precoPeca[nivel];
    var rubis = nivel === d.nivelPecaEmRubis;
    if (rubis && !podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    lojaConferirSaldo(nk, userId, preco, rubis);
    e.pecas[indice] = nivel;
    var foram = [];
    if (peca === "pegs" && atual === 0 && d.dePegs) {
        // Bicicletaria.cs ComprarPeca (03/11/2026): no primeiro par de pegs, as manobras de pegs da coleção vão para as vagas livres
        for (var _i = 0, _b = e.colecao; _i < _b.length; _i++) {
            var m = _b[_i];
            if (!lojaPrecisaPegs(d, m) || e.equipadas.indexOf(m) >= 0)
                continue;
            var vaga = e.equipadas.indexOf("");
            if (vaga < 0)
                break;
            e.equipadas[vaga] = m;
            foram.push(m);
        }
    }
    if (equipar && e.equipadas.indexOf(equipar.manobra) < 0)
        lojaEquipar(d, e, equipar.manobra, equipar.vaga);
    var feito = lojaCobrar(nk, logger, userId, perfil, idMov, preco, rubis, "peça " + nome + " " + peca + " nv" + nivel, [gravacaoLoja(nk, userId, nome, e, versao)]);
    return ok({ comprado: feito, preco: preco, moeda: rubis ? "rubis" : "coins", foramParaAsVagas: feito ? foram : [],
        saldo: saldoDe(nk, userId), estado: lerLoja(nk, userId, nome).e });
};
/**
 * Serviço visual (Bike.Servico / SkateLoja.Servico): cada troca confirmada é cobrada em Coins, mesmo voltando a uma cor
 * de antes; confirmar o que já está não é troca. Pedido: { loja, tipo, valor, pedidoId }.
 * Bike: quadro · pneu · guidao · selim · manoplas (50). Skate: estampa "0".."10" (100) · rodas · trucks · lixa (50).
 */
var rpcRodasVisual = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var nome = nomeLoja(p.loja, LOJAS_RODAS);
    var tipo = texto(p.tipo, "tipo", 16);
    var valor = typeof p.valor === "number" ? String(p.valor) : texto(p.valor, "valor", 24);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var d = dadosLojas(nk)[nome];
    var idMov = "visual_" + nome + ":" + pedidoId;
    var _a = lerLoja(nk, userId, nome), e = _a.e, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), estado: e });
    var v = (d.visual || {})[tipo];
    if (!v)
        throw erro("tipo de visual inválido: " + tipo, ERR_ARG);
    if (v.valores.indexOf(valor) < 0)
        throw erro("opção inválida para " + tipo + ": " + valor, ERR_ARG);
    if (String(e[v.campo]) === valor)
        throw erro("Já está assim.", ERR_JA_EXISTE);
    lojaConferirSaldo(nk, userId, v.preco, false);
    e[v.campo] = v.inteiro ? parseInt(valor, 10) : valor;
    var feito = lojaCobrar(nk, logger, userId, perfil, idMov, v.preco, false, "visual " + nome + " " + tipo + " " + valor, [gravacaoLoja(nk, userId, nome, e, versao)]);
    return ok({ comprado: feito, preco: v.preco, saldo: saldoDe(nk, userId), estado: lerLoja(nk, userId, nome).e });
};
/**
 * Taxa de recuperar a bike perdida (Bike/JogoRecuperarBike.cs RecuperarBikePaga). Pedido: { pedidoId }.
 * Só cobra: se a bike está mesmo perdida (longe do jogador, ninguém em cima) e para onde ela vai é decisão do jogo/da
 * cidade, que conhece as posições; o jogo só move a bike depois de "pago": true.
 */
var rpcBikeRecuperar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "bike_recuperar:" + pedidoId;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ pago: false, repetido: true, taxa: CONFIG.taxaRecuperarBike, saldo: saldoDe(nk, userId) });
    var taxa = Math.max(0, CONFIG.taxaRecuperarBike);
    lojaConferirSaldo(nk, userId, taxa, false);
    var feito = lojaCobrar(nk, logger, userId, perfil, idMov, taxa, false, "recuperar bike", []);
    return ok({ pago: feito, taxa: taxa, saldo: saldoDe(nk, userId) });
};
// Serviços da Reelo Pipas sobre o equipamento: skins, recuperar pipa, completar linha, vender peça e restaurar pipa rasgada.
// Porte de Demo/Inventario.cs (DetalheEq, :736-866) com as regras e preços de Historia/Equipamento.cs (Equip).
// Tudo grava o inventário junto com a carteira no mesmo movimentar(), com a versão lida, e cada pedido tem pedidoId.
//
// Pipa na loja, linha gasta e pipa rasgada nascem de eventos do jogo (pipa não recolhida, fim de batalha, pipa enroscada
// no poste). Esses eventos são do servidor da cidade, que vê a partida: rota servidor_equip_evento (segredo da cidade).
var MATERIAIS_PIPA = ["Papel", "Plastico", "Tecido"];
/** Equip.PrecoRecuperacao (Equipamento.cs:110): faixa do maior nível já alcançado. */
function eqPrecoRecuperacao(maiorNivel) {
    return maiorNivel >= 8 ? 500 : maiorNivel >= 5 ? 350 : 250;
}
/** Equip.PrecoCompletarCoins (Equipamento.cs:107): 40% da linha nova em Coins, níveis 1–9 (todos dão número inteiro). */
function eqPrecoCompletarCoins(nivel) {
    return nivel >= 10 ? 0 : Math.round(EQ_PRECO_COINS[nivel] * 0.4);
}
/** Equip.PrecoCompletarRubisNivel10 (Equipamento.cs:108). */
var EQ_COMPLETAR_RUBIS_NIVEL10 = 3;
/** Equip.RestaurarPorcento / RestaurarMinimo (Equipamento.cs:114, :116). */
var EQ_RESTAURAR_PORCENTO = 60;
var EQ_RESTAURAR_MINIMO = 25;
/** Equip.PodeVender (Equipamento.cs:468): 35% do preço em Coins do nível, arredondado para baixo. */
var EQ_VENDA_PORCENTO = 35;
function eqDe(e, uid) {
    if (!uid)
        return null;
    for (var _i = 0, _a = e.itens; _i < _a.length; _i++) {
        var it = _a[_i];
        if (it.uid === uid)
            return it;
    }
    return null;
}
function eqComponentesDe(e, pipa) {
    var l = [];
    for (var _i = 0, _a = e.itens; _i < _a.length; _i++) {
        var it = _a[_i];
        if (it.dentro === pipa.uid && it.tipo !== "linha")
            l.push(it);
    }
    return l;
}
function eqLinhaNoCarretel(e, carretel) {
    if (!carretel)
        return null;
    for (var _i = 0, _a = e.itens; _i < _a.length; _i++) {
        var it = _a[_i];
        if (it.tipo === "linha" && it.dentro === carretel.uid)
            return it;
    }
    return null;
}
/** Equip.NivelPipa: o menor nível entre os componentes. */
function eqNivelPipa(e, pipa) {
    var c = eqComponentesDe(e, pipa);
    if (c.length === 0)
        return pipa.nivel || 1;
    var m = c[0].nivel;
    for (var _i = 0, c_1 = c; _i < c_1.length; _i++) {
        var x = c_1[_i];
        if (x.nivel < m)
            m = x.nivel;
    }
    return m;
}
/** Equip.PrecoRestaurar (Equipamento.cs:118-119): 60% do preço de um componente do nível da pipa (o 10 usa o 9), mínimo 25. */
function eqPrecoRestaurar(e, pipa) {
    var nv = Math.max(1, Math.min(9, eqNivelPipa(e, pipa)));
    return Math.max(EQ_RESTAURAR_MINIMO, Math.floor(EQ_PRECO_COINS[nv] * EQ_RESTAURAR_PORCENTO / 100));
}
/** Equip.PodeVender (Equipamento.cs:457-470). Devolve o valor ou lança o motivo do jogo. */
function eqValorVenda(e, it) {
    if (!it || it.local !== "bag" || it.dentro)
        throw erro("Só itens soltos da bag.", ERR_CONDICAO);
    if (it.uid === e.pipa || it.uid === e.carretel)
        throw erro("Tire do equipamento antes de vender.", ERR_CONDICAO);
    if (it.origem === "torneio" || it.origem === "torneio_campeao")
        throw erro("Prêmios de torneio não são vendidos à loja (só troca direta ou consignado).", ERR_CONDICAO);
    if (it.origem === "campanha")
        throw erro("A primeira pipa da campanha não pode ser perdida.", ERR_CONDICAO);
    if (it.tipo === "pipa")
        throw erro("Desmonte a pipa para vender as peças (a recompra de conjuntos ainda vai ser definida).", ERR_CONDICAO);
    if (it.nivel >= 10)
        throw erro("Itens nível 10 ainda não têm valor de recompra definido.", ERR_CONDICAO);
    if (it.tipo === "linha" && it.metros < eqLinhaCheia(it) - 0.01)
        throw erro("Linha gasta: complete antes de vender (a recompra com desgaste ainda vai ser definida).", ERR_CONDICAO);
    if (it.tipo === "carretel" && eqLinhaNoCarretel(e, it))
        throw erro("Tire a linha do carretel antes de vender.", ERR_CONDICAO);
    return Math.floor(EQ_PRECO_COINS[it.nivel] * EQ_VENDA_PORCENTO / 100);
}
/** Move a pipa e o que está montado nela. */
function eqMoverPipa(e, pipa, local) {
    pipa.local = local;
    for (var _i = 0, _a = e.itens; _i < _a.length; _i++) {
        var d = _a[_i];
        if (d.dentro === pipa.uid)
            d.local = local;
    }
}
// ------------------------------------------------------------ skins
/** Skins à venda: id -> { coins, material }. Básicas do catalogo.json (+ material de dados/skins_pipa.json) e as pipas-modelo do jogo. */
function lerSkinsDoArquivo(nk) {
    var tab = JSON.parse(nk.fileRead("dados/skins_pipa.json"));
    var modelos = JSON.parse(nk.fileRead("dados/pipas_modelos.json"));
    var cat = lerCatalogoDoArquivo(nk);
    var s = {};
    for (var id in tab.materiais) {
        var it = cat[id];
        if (!it || it.campo !== "pipaModelo" || it.coins <= 0)
            throw new Error("skins_pipa.json: " + id + " não é skin à venda no catálogo");
        s[id] = { coins: it.coins, material: tab.materiais[id] };
    }
    for (var _i = 0, _a = modelos.pipas; _i < _a.length; _i++) {
        var p = _a[_i];
        if (!p.id || s[p.id])
            throw new Error("pipas_modelos.json: id vazio ou repetido: " + p.id);
        s[p.id] = { coins: p.preco, material: MATERIAIS_PIPA.indexOf(p.material) >= 0 ? p.material : "Papel" };
    }
    for (var id in s) {
        if (MATERIAIS_PIPA.indexOf(s[id].material) < 0)
            throw new Error("skins: material inválido em " + id);
        // preço mínimo de dados/skins_pipa.json (era 1.000 = Equip.PrecoSkinBasica; 18/11/2026 a loja do jogo baixou as pipas-modelo para 260–950)
        if (!(s[id].coins >= tab.precoMinimo))
            throw new Error("skins: " + id + " abaixo do preço mínimo de " + tab.precoMinimo);
    }
    return s;
}
function skinsPipa(nk) {
    return emCache(nk, "skins_pipa", function () { return lerSkinsDoArquivo(nk); });
}
function carregarSkinsPipa(nk, logger) {
    logger.info("skins de pipa: %d", Object.keys(lerSkinsDoArquivo(nk)).length);
}
/** Tem a skin: na coleção de skins do equipamento ou comprada antes pelo loja_comprar (itens do catálogo). */
function temSkin(inv, id) {
    return (inv.equip.skins || []).indexOf(id) >= 0 || temItem(inv, id);
}
/**
 * Compra uma skin de pipa (Inventario.cs:740-750): só Coins; entra na coleção (equip.skins) e já vai para a pipa equipada,
 * com o material da vela. Pedido: { skin, pedidoId }. Resposta: { comprado, preco, aplicada, saldo, equip }.
 */
var rpcPipaSkinComprar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var id = texto(p.skin, "skin", 80);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "skin:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    var skin = skinsPipa(nk)[id];
    if (!skin)
        throw erro("skin não existe: " + id, ERR_NAO_ACHOU);
    if (temSkin(inv, id))
        throw erro("Você já tem esta skin.", ERR_JA_EXISTE);
    lojaConferirSaldo(nk, userId, skin.coins, false);
    var e = inv.equip;
    e.skins = (e.skins || []).concat([id]);
    var pipa = eqDe(e, e.pipa);
    if (pipa) {
        pipa.skin = id;
        pipa.material = skin.material;
    } // 18/10: papel · plástico · tecido
    gastarDoInicial(perfil, skin.coins, 0);
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -skin.coins, rubis: 0, motivo: "skin " + id, perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ comprado: feito, preco: skin.coins, aplicada: feito && !!pipa, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
/**
 * Aplica uma skin que o jogador tem na pipa equipada, ou tira (skin "") — Inventario.cs:753-761. Grátis.
 * Pedido: { skin }. Resposta: { equip }.
 */
var rpcPipaSkinAplicar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var id = typeof p.skin === "string" ? p.skin : "";
    if (id.length > 80)
        throw erro("skin inválido", ERR_ARG);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var pipa = eqDe(e, e.pipa);
    if (!pipa)
        throw erro("Equipe uma pipa antes.", ERR_CONDICAO);
    if (id === "") {
        pipa.skin = "";
        pipa.material = "Papel";
    }
    else {
        var skin = skinsPipa(nk)[id] || estampaRodaVila(id); // 09/12/2026: a estampa da roda (M03, missoes.ts) também
        if (!skin || !temSkin(inv, id))
            throw erro("você não tem a skin " + id, ERR_PROIBIDO);
        pipa.skin = id;
        pipa.material = skin.material;
    }
    try {
        nk.storageWrite([gravacaoInventario(userId, inv, versao)]);
    }
    catch (er) {
        throw erro("o inventário mudou em outro lugar, tente de novo", 10);
    }
    return ok({ equip: e });
};
// ------------------------------------------------------------ serviços pagos
/**
 * Recupera na loja a pipa que não foi recolhida (Inventario.cs:766-777, Equip.Recuperar :435-444).
 * Preço pela faixa do maior nível: 250 (1–4) · 350 (5–7) · 500 (8+). Sem pipa equipada, ela volta equipada.
 * Pedido: { uid, pedidoId }. Resposta: { recuperada, preco, saldo, equip }.
 */
var rpcEquipRecuperar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var uid = texto(p.uid, "uid", 32);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "recuperar_pipa:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ recuperada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    var e = inv.equip;
    var pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa" || pipa.local !== "loja")
        throw erro("Essa pipa não está na loja.", ERR_CONDICAO);
    var preco = eqPrecoRecuperacao(e.maiorNivel);
    lojaConferirSaldo(nk, userId, preco, false);
    var semPipa = eqDe(e, e.pipa) === null;
    // 02/12/2026 (item 4, igual ao Equip.Recuperar): com a bag cheia a pipa recuperada vai para o baú do quarto
    eqMoverPipa(e, pipa, semPipa ? "bag" : eqLocalParaNovo(e, "pipa"));
    if (semPipa)
        e.pipa = pipa.uid;
    gastarDoInicial(perfil, preco, 0);
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -preco, rubis: 0, motivo: "recuperar " + uid, perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ recuperada: feito, preco: preco, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
/**
 * 11/12/2026 (item 3, Inventario.cs "aumentar_rabiola"): sobe um tamanho a rabiola da pipa equipada (curta → média → longa) por
 * Equip.PrecoAumentarRabiola (o preço da rabiola nível 1 em Coins). Pedido: { pedidoId, uid }. Resposta: { aumentada, rabiola, saldo, equip }.
 */
var rpcEquipAumentarRabiola = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "aumentar_rabiola:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ aumentada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    var e = inv.equip;
    var pipa = eqDe(e, typeof p.uid === "string" && p.uid ? p.uid : e.pipa);
    if (!pipa || pipa.tipo !== "pipa" || pipa.uid !== e.pipa)
        throw erro("Equipe a pipa antes de aumentar a rabiola.", ERR_CONDICAO);
    var atual = pipa.rabiola || "";
    var maior = atual === "curta" ? "media" : atual === "longa" ? null : "longa";
    if (!maior)
        throw erro("A rabiola já está no tamanho máximo.", ERR_JA_EXISTE);
    var preco = EQ_PRECO_COINS[1];
    lojaConferirSaldo(nk, userId, preco, false);
    pipa.rabiola = maior;
    gastarDoInicial(perfil, preco, 0);
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -preco, rubis: 0, motivo: "aumentar rabiola",
        perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ aumentada: feito, rabiola: maior, preco: preco, moeda: "coins", saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
/**
 * Completa a linha do carretel equipado (Inventario.cs:779-794, Equip.CompletarLinha :379): preço fixo, não por metro —
 * 40% da linha nova em Coins (níveis 1–9) ou 3 Rubis (nível 10). Só com a linha abaixo da capacidade (a loja só oferece assim, :312).
 * Pedido: { pedidoId }. Resposta: { completada, preco, moeda, metros, saldo, equip }.
 */
var rpcEquipCompletarLinha = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "completar_linha:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ completada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    var e = inv.equip;
    var linha = eqLinhaNoCarretel(e, eqDe(e, e.carretel));
    if (!linha)
        throw erro("Seu carretel está sem linha.", ERR_CONDICAO);
    var capacidade = eqLinhaCheia(linha); // 11/12/2026 (item 17b): a soma dos rolinhos, sem teto por nível
    if (linha.metros >= capacidade)
        throw erro("A linha já está completa.", ERR_JA_EXISTE);
    var rubis = linha.nivel >= 10;
    var preco = rubis ? EQ_COMPLETAR_RUBIS_NIVEL10 : eqPrecoCompletarCoins(linha.nivel);
    if (rubis && !podeGastarRubis(perfil))
        throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    lojaConferirSaldo(nk, userId, preco, rubis);
    linha.metros = linha.metrosCheio = capacidade;
    gastarDoInicial(perfil, rubis ? 0 : preco, rubis ? preco : 0);
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: rubis ? 0 : -preco, rubis: rubis ? -preco : 0, motivo: "completar linha nv" + linha.nivel,
        perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ completada: feito, preco: preco, moeda: rubis ? "rubis" : "coins", metros: capacidade, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
/**
 * Vende à loja um item solto da bag (Inventario.cs:812-823, Equip.Vender :472-477): 35% do preço em Coins do nível.
 * Item comprado com o saldo inicial (semTroca): o valor volta para o saldo inicial, para a venda não virar um jeito de
 * passar o saldo de graça para itens trocáveis.
 * Pedido: { uid, pedidoId }. Resposta: { vendido, valor, saldo, equip }.
 */
var rpcEquipVender = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var uid = texto(p.uid, "uid", 32);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "vender:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ vendido: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    var e = inv.equip;
    var it = eqDe(e, uid);
    var valor = eqValorVenda(e, it);
    e.itens = e.itens.filter(function (x) { return x.uid !== uid; });
    if (it.semTroca)
        perfil.inicialCoins = (perfil.inicialCoins || 0) + valor;
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: valor, rubis: 0, motivo: "venda " + it.tipo + " nv" + it.nivel,
        perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ vendido: feito, valor: valor, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
/**
 * Restaura a pipa rasgada (Inventario.cs:854-866, Equip.Restaurar :426-433): 60% do preço de um componente do nível da pipa
 * (o 10 usa o 9), mínimo 25 Coins. A pipa precisa estar na bag ou no baú. Pedido: { uid, pedidoId }.
 * Resposta: { restaurada, preco, saldo, equip }.
 */
var rpcEquipRestaurar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var uid = texto(p.uid, "uid", 32);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "restaurar:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ restaurada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    var e = inv.equip;
    var pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa" || !pipa.rasgada)
        throw erro("Essa pipa não está rasgada.", ERR_CONDICAO);
    if (pipa.local !== "bag" && pipa.local !== "bau")
        throw erro("A pipa precisa estar na bag ou no baú.", ERR_CONDICAO);
    var preco = eqPrecoRestaurar(e, pipa);
    lojaConferirSaldo(nk, userId, preco, false);
    pipa.rasgada = false;
    gastarDoInicial(perfil, preco, 0);
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -preco, rubis: 0, motivo: "restaurar " + uid, perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ restaurada: feito, preco: preco, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
// ------------------------------------------------------------ eventos da partida (só o servidor da cidade)
/**
 * O que acontece com o equipamento durante o jogo e cria os serviços acima. Só o servidor da cidade (segredo da cidade).
 * Pedido: { segredo, userId, id, evento, uid?, x?, y?, z? } — id único do evento (o mesmo id não se aplica duas vezes).
 *   pipa_para_loja   Equip.MandarParaLoja (JogoEquipamento.cs:301, :316): a pipa (uid, ou a equipada) vai para a loja.
 *   pipa_no_poste    Equip.MandarParaPoste (JogoAparar.cs:59): enroscou; x, y, z = pé do poste.
 *   resgatar_poste   Equip.ResgatarDoPoste (JogoAparar.cs:93): volta rasgada, para a bag (ou baú se a bag não couber).
 *   desgaste_linha   Equip.DesgastarLinhaFimBatalha (JogoEquipamento.cs:282): linha equipada perde 10% dos metros.
 * Resposta: { aplicado, destino?, equip }.
 */
var rpcServidorEquipEvento = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var userId = texto(p.userId, "userId", 64);
    var id = texto(p.id, "id", 100);
    var evento = texto(p.evento, "evento", 24);
    var idMov = "cidade_equip:" + id;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ aplicado: false, repetido: true, equip: inv.equip });
    var e = inv.equip;
    var destino = "";
    if (evento === "pipa_para_loja" || evento === "pipa_no_poste") {
        var pipa = eqDe(e, typeof p.uid === "string" && p.uid ? p.uid : e.pipa);
        if (!pipa || pipa.tipo !== "pipa" || (pipa.local !== "bag" && pipa.local !== "bau"))
            throw erro("pipa não encontrada na bag", ERR_CONDICAO);
        eqMoverPipa(e, pipa, evento === "pipa_para_loja" ? "loja" : "poste");
        if (evento === "pipa_no_poste") {
            if (typeof p.x !== "number" || typeof p.y !== "number" || typeof p.z !== "number")
                throw erro("x, y e z do poste são obrigatórios", ERR_ARG);
            pipa.posteX = p.x;
            pipa.posteY = p.y;
            pipa.posteZ = p.z;
            // 11/12/2026 (item 4): o nó no cabo (opcional): o jogo pendura a pipa de novo nele e o resgate é jogando o réu
            if (typeof p.nx === "number" && typeof p.ny === "number" && typeof p.nz === "number") {
                pipa.noX = p.nx;
                pipa.noY = p.ny;
                pipa.noZ = p.nz;
            }
        }
        if (e.pipa === pipa.uid)
            e.pipa = "";
        destino = pipa.local;
    }
    else if (evento === "resgatar_poste") {
        var pipa = eqDe(e, texto(p.uid, "uid", 32));
        if (!pipa || pipa.local !== "poste")
            throw erro("Essa pipa não está no poste.", ERR_CONDICAO);
        var semPipa = eqDe(e, e.pipa) === null;
        destino = semPipa ? "bag" : eqLocalParaNovo(e, "pipa"); // 02/12/2026 (item 4): baú do quarto sem limite
        eqMoverPipa(e, pipa, destino);
        pipa.rasgada = true;
        if (semPipa && destino === "bag")
            e.pipa = pipa.uid;
    }
    else if (evento === "desgaste_linha") {
        var linha = eqLinhaNoCarretel(e, eqDe(e, e.carretel));
        if (linha)
            linha.metros = Math.round(linha.metros * 0.9 * 10) / 10;
    }
    else
        throw erro("evento inválido: " + evento, ERR_ARG);
    var feito = movimentar(nk, logger, { userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "equip " + evento, gravar: [gravacaoInventario(userId, inv, versao)] });
    return ok({ aplicado: feito, destino: destino, equip: lerInventario(nk, userId).inv.equip });
};
// Ações grátis da bag sobre o equipamento: montar e desmontar pipa, equipar pipa e carretel, instalar linha.
// Porte de Historia/Equipamento.cs (Equip.Compativel :234-251, RegistrarNivel :267-274, EquiparPipa :277-286,
// EquiparCarretel :288-297, InstalarLinha :303-321, Montar :324-338, Desmontar :341-356) e do MontarCom de
// Demo/Inventario.cs:915-928. Nenhuma mexe em moeda: gravam só o inventário, com a versão lida (pedido ao mesmo tempo
// em outro lugar falha com ABORTED e o jogo tenta de novo).
/**
 * Equip.Compativel: diferença máxima de um nível entre todos os itens do conjunto (componentes da pipa, carretel e
 * a linha dele, pelo nível original) e sem pular níveis (no máximo um acima do maior nível já alcançado).
 * A pipa exclusiva do campeão não entra na conta. Lança o motivo do jogo.
 */
function eqConferirCompativel(e, pipa, carretel) {
    var niveis = [];
    if (pipa && pipa.origem !== "torneio_campeao")
        for (var _i = 0, _a = eqComponentesDe(e, pipa); _i < _a.length; _i++) {
            var c = _a[_i];
            niveis.push(c.nivel);
        }
    if (carretel) {
        niveis.push(carretel.nivel);
        var l = eqLinhaNoCarretel(e, carretel);
        if (l)
            niveis.push(l.nivel);
    }
    if (niveis.length === 0)
        return;
    var min = Math.min.apply(null, niveis), max = Math.max.apply(null, niveis);
    if (max - min > 1)
        throw erro("Conjunto incompatível: nível " + min + " com nível " + max + " (a diferença máxima é de um nível).", ERR_CONDICAO);
    if (max > e.maiorNivel + 1)
        throw erro("Não dá para pular níveis: você chegou no nível " + e.maiorNivel + "; o próximo é o " + (e.maiorNivel + 1) + ".", ERR_CONDICAO);
}
/**
 * 11/12/2026 (item 3, Equip.PorRabiolaNaPipa do jogo): a rabiola comprada entra na pipa equipada no lugar da que estava (que volta
 * solta para a bag/baú); a pipa continua a mesma (uid, skin, tamanho). Não entra (fica na bag) se o conjunto passar de um nível de
 * diferença ou ficar incompatível com o carretel. Devolve se entrou.
 */
function eqPorRabiolaNaPipa(e, nova) {
    var pipa = eqDe(e, e.pipa);
    if (!pipa || nova.tipo !== "rabiola" || pipa.local !== "bag")
        return false;
    var comps = eqComponentesDe(e, pipa);
    var velha = null;
    for (var _i = 0, comps_1 = comps; _i < comps_1.length; _i++) {
        var c = comps_1[_i];
        if (c.tipo === "rabiola")
            velha = c;
    }
    if (pipa.origem !== "torneio_campeao") {
        var niveis = [nova.nivel];
        for (var _a = 0, comps_2 = comps; _a < comps_2.length; _a++) {
            var c = comps_2[_a];
            if (c !== velha)
                niveis.push(c.nivel);
        }
        if (Math.max.apply(null, niveis) - Math.min.apply(null, niveis) > 1)
            return false;
    }
    var localAntes = nova.local;
    nova.dentro = pipa.uid;
    nova.local = pipa.local;
    if (velha) {
        velha.dentro = "";
        velha.local = eqLocalParaNovo(e, "rabiola");
    }
    try {
        eqConferirCompativel(e, pipa, eqDe(e, e.carretel));
    }
    catch (er) {
        nova.dentro = "";
        nova.local = localAntes;
        if (velha) {
            velha.dentro = pipa.uid;
            velha.local = pipa.local;
        }
        return false;
    }
    eqRegistrarNivel(e);
    return true;
}
/** Equip.RegistrarNivel: o maior nível usado fica gravado para sempre (nunca diminui; teto 10). */
function eqRegistrarNivel(e) {
    var p = eqDe(e, e.pipa), c = eqDe(e, e.carretel);
    var max = e.maiorNivel;
    if (p && p.origem !== "torneio_campeao")
        for (var _i = 0, _a = eqComponentesDe(e, p); _i < _a.length; _i++) {
            var k = _a[_i];
            max = Math.max(max, k.nivel);
        }
    if (c) {
        max = Math.max(max, c.nivel);
        var l = eqLinhaNoCarretel(e, c);
        if (l)
            max = Math.max(max, l.nivel);
    }
    e.maiorNivel = Math.min(10, max);
}
function eqGravar(nk, userId, inv, versao) {
    try {
        nk.storageWrite([gravacaoInventario(userId, inv, versao)]);
    }
    catch (er) {
        throw erro("o inventário mudou em outro lugar, tente de novo", 10);
    } // ABORTED
}
/** Equipa uma pipa montada da bag (pode estar rasgada: equipa, mas só sobe depois de restaurada). Pedido: { uid }. Resposta: { equip }. */
var rpcEquipEquiparPipa = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var uid = texto(lerPedido(payload).uid, "uid", 32);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa")
        throw erro("Isso não é uma pipa.", ERR_CONDICAO);
    if (pipa.local !== "bag")
        throw erro("Leve a pipa para a bag antes de equipar.", ERR_CONDICAO);
    eqConferirCompativel(e, pipa, eqDe(e, e.carretel));
    e.pipa = pipa.uid;
    eqRegistrarNivel(e);
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};
/** Equipa um carretel da bag (com a linha que estiver nele). Pedido: { uid }. Resposta: { equip }. */
var rpcEquipEquiparCarretel = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var uid = texto(lerPedido(payload).uid, "uid", 32);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var car = eqDe(e, uid);
    if (!car || car.tipo !== "carretel")
        throw erro("Isso não é um carretel.", ERR_CONDICAO);
    if (car.local !== "bag")
        throw erro("Leve o carretel para a bag antes de equipar.", ERR_CONDICAO);
    eqConferirCompativel(e, eqDe(e, e.pipa), car);
    e.carretel = car.uid;
    eqRegistrarNivel(e);
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};
/**
 * Instala uma linha no carretel (o equipado, se não disser outro); a linha que estava nele volta solta para a bag com os
 * metros que tinha. 11/12/2026 (item 17b): sem teto por nível; com linha já instalada, os metros SOMAM (o rolinho é gasto) e o
 * nível dela não muda. No carretel equipado o conjunto continua sujeito à
 * compatibilidade. Pedido: { linha, carretel? }. Resposta: { equip }.
 */
var rpcEquipInstalarLinha = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var uidLinha = texto(p.linha, "linha", 32);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var linha = eqDe(e, uidLinha);
    var car = eqDe(e, p.carretel === undefined || p.carretel === null || p.carretel === "" ? e.carretel : texto(p.carretel, "carretel", 32));
    if (!linha || linha.tipo !== "linha" || !car || car.tipo !== "carretel")
        throw erro("Escolha uma linha e um carretel.", ERR_CONDICAO);
    if (linha.local !== "bag" || car.local !== "bag")
        throw erro("A linha e o carretel precisam estar na bag.", ERR_CONDICAO);
    var antiga = eqLinhaNoCarretel(e, car);
    if (antiga && antiga.uid !== linha.uid) {
        // 11/12/2026 (Eduardo, item 17b: "se ele comprar 3 e quiser pôr tudo no carretel, pode, e a distância soma sem limite")
        var cheio = eqLinhaCheia(antiga) + eqLinhaCheia(linha);
        antiga.metros = Math.round((antiga.metros + Math.max(0, linha.metros)) * 10) / 10;
        antiga.metrosCheio = Math.round(cheio * 10) / 10;
        e.itens = e.itens.filter(function (i) { return i.uid !== linha.uid; });
        if (car.uid === e.carretel)
            eqRegistrarNivel(e);
        eqGravar(nk, userId, inv, versao);
        return ok({ equip: e });
    }
    linha.dentro = car.uid;
    if (antiga && antiga.uid !== linha.uid)
        antiga.dentro = "";
    // no carretel equipado o conjunto novo precisa ser compatível (se não for, nada muda: o pedido falha sem gravar)
    if (car.uid === e.carretel) {
        eqConferirCompativel(e, eqDe(e, e.pipa), car);
        eqRegistrarNivel(e);
    }
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};
/**
 * Monta uma pipa com um componente de cada tipo, soltos no mesmo lugar, com no máximo um nível de diferença.
 * Pedido: { pecas: [5 uids] } (Equip.Montar) ou { base: uid } (botão "Montar pipa": MontarCom escolhe, para cada outro
 * tipo, a peça solta do mesmo lugar com nível mais perto da base). Resposta: { pipa, equip }.
 */
var rpcEquipMontar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var pecas = [];
    if (p.base !== undefined) {
        var base = eqDe(e, texto(p.base, "base", 32));
        if (!base || EQ_COMPONENTES.indexOf(base.tipo) < 0)
            throw erro("Escolha uma peça de pipa.", ERR_CONDICAO);
        pecas.push(base);
        for (var _i = 0, EQ_COMPONENTES_2 = EQ_COMPONENTES; _i < EQ_COMPONENTES_2.length; _i++) {
            var t = EQ_COMPONENTES_2[_i];
            if (t === base.tipo)
                continue;
            var melhor = null;
            for (var _b = 0, _c = e.itens; _b < _c.length; _b++) {
                var c = _c[_b];
                if (c.local === base.local && !c.dentro && c.tipo === t && (!melhor || Math.abs(c.nivel - base.nivel) < Math.abs(melhor.nivel - base.nivel)))
                    melhor = c;
            }
            if (!melhor)
                throw erro("Falta " + eqNomeTipo(t).toLowerCase() + " para montar a pipa.", ERR_CONDICAO);
            pecas.push(melhor);
        }
    }
    else {
        if (!Array.isArray(p.pecas) || p.pecas.length > 10)
            throw erro("pecas inválido", ERR_ARG);
        for (var _d = 0, _e = p.pecas; _d < _e.length; _d++) {
            var u = _e[_d];
            var it = eqDe(e, texto(u, "peca", 32));
            if (!it)
                throw erro("peça não encontrada: " + u, ERR_NAO_ACHOU);
            if (pecas.indexOf(it) < 0)
                pecas.push(it);
        }
    }
    // Equip.Montar
    var umDeCada = pecas.length === EQ_COMPONENTES.length;
    var _loop_1 = function (t) {
        if (pecas.filter(function (x) { return x.tipo === t; }).length !== 1)
            umDeCada = false;
    };
    for (var _f = 0, EQ_COMPONENTES_3 = EQ_COMPONENTES; _f < EQ_COMPONENTES_3.length; _f++) {
        var t = EQ_COMPONENTES_3[_f];
        _loop_1(t);
    }
    if (!umDeCada)
        throw erro("Para montar precisa de uma armação, uma vela, um cabresto, uma rabiola e reforços.", ERR_CONDICAO);
    var local = pecas[0].local;
    for (var _g = 0, pecas_2 = pecas; _g < pecas_2.length; _g++) {
        var x = pecas_2[_g];
        if (x.local !== local || x.dentro)
            throw erro("As peças precisam estar soltas no mesmo lugar.", ERR_CONDICAO);
    }
    if (local !== "bag" && local !== "bau")
        throw erro("As peças precisam estar soltas no mesmo lugar.", ERR_CONDICAO);
    var min = pecas[0].nivel, max = pecas[0].nivel;
    for (var _h = 0, pecas_3 = pecas; _h < pecas_3.length; _h++) {
        var x = pecas_3[_h];
        min = Math.min(min, x.nivel);
        max = Math.max(max, x.nivel);
    }
    if (max - min > 1)
        throw erro("Peças de nível " + min + " e " + max + " não combinam (diferença máxima de um nível).", ERR_CONDICAO);
    if (local === "bag" && !eqCabeNaBag(e, "pipa"))
        throw erro("A bag só leva uma pipa além da equipada. Guarde uma no baú do seu quarto.", ERR_CONDICAO);
    // a pipa montada ocupa 1 espaço no baú no lugar das 5 peças: no baú sempre cabe
    var pipa = {
        uid: "eq" + e.proxUid++, tipo: "pipa", nivel: min, metros: 0, origem: "montada", protegido: false, dentro: "", local: local,
        nome: "Pipa nível " + min,
    };
    e.itens.push(pipa);
    for (var _j = 0, pecas_4 = pecas; _j < pecas_4.length; _j++) {
        var x = pecas_4[_j];
        x.dentro = pipa.uid;
    }
    eqGravar(nk, userId, inv, versao);
    return ok({ pipa: pipa, equip: e });
};
/** Desmonta uma pipa (cada peça mantém sua origem e proteção). Pedido: { uid }. Resposta: { equip }. */
var rpcEquipDesmontar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var uid = texto(lerPedido(payload).uid, "uid", 32);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    var pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa")
        throw erro("Isso não é uma pipa.", ERR_CONDICAO);
    if (pipa.origem === "torneio_campeao" || pipa.origem === "torneio")
        throw erro("Pipa exclusiva de torneio não pode ser desmontada.", ERR_CONDICAO);
    if (pipa.uid === e.pipa || pipa.uid === e.carretel)
        throw erro("Equipe outra pipa antes de desmontar esta.", ERR_CONDICAO);
    if (pipa.local === "loja")
        throw erro("Recupere a pipa na loja primeiro.", ERR_CONDICAO);
    if (pipa.local === "poste")
        throw erro("Resgate a pipa do poste primeiro.", ERR_CONDICAO);
    if (pipa.rasgada)
        throw erro("Restaure a pipa antes de desmontar.", ERR_CONDICAO);
    var pecas = eqComponentesDe(e, pipa);
    for (var _i = 0, pecas_5 = pecas; _i < pecas_5.length; _i++) {
        var x = pecas_5[_i];
        x.dentro = "";
    }
    e.itens = e.itens.filter(function (x) { return x.uid !== pipa.uid; });
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};
// Missões diárias no online (decisão de 21/10), pela Bíblia Mestra Parte 2 (que substitui a Parte 1 e o documento de 14/10
// no calendário, na qualificação semanal, no recebimento, na expiração e na progressão dos prêmios).
//
// Diária 1: 10 cortes válidos no mundo aberto por dia; cada corte paga 10 Coins e o 10º dá +100 uma vez no dia.
//           Cortes de salas e torneios pagam, mas não contam. Virada à meia-noite de Brasília.
// Diária 2: ajuda à Dona Cida em SEMANA FIXA de segunda a domingo, uma tarefa por dia da semana:
//   seg roupa → armação · ter gato → vela · qua recado → cabresto · qui cachorro → rabiola · sex bicicleta → reforços
//   sáb filho → linha · dom chave → carretel (+ pipa extra surpresa SÓ se as 7 tarefas da mesma semana foram feitas).
//   - A tarefa pertence ao dia: não feita até a meia-noite, expira; dia perdido não se compensa.
//   - Prévia: antes de aceitar, mostra a peça do dia e o nível. A pipa de domingo é surpresa (não aparece na prévia).
//   - Estágio: componentes e pipa no nível do estágio (1 a 5). Só sobe quando o jogador RECEBE a pipa semanal.
//     Depois de receber a pipa do estágio 5: nível sorteado, 20% para cada nível de 1 a 5, cada prêmio separado.
//     O prêmio sorteado fica fixo (sair do jogo ou falar de novo com o NPC não muda).
//   - Entrega: o pacote inteiro (no domingo, carretel + pipa) sai sempre; 02/12/2026 (Eduardo, item 4): sem espaço na bag a pipa
//     vai para o baú do quarto ("Mochila cheia: o item foi para o baú do seu quarto."), que não tem limite.
// Quem vê o jogador pegar o pacote, trazer o gato etc. é o servidor da cidade: ele avisa o Nakama (rotas servidor_*).
var CHAVE_DIARIAS = "diarias";
/** Uma tarefa por dia da semana, de segunda (0) a domingo (6). */
var CIDA_TAREFAS = [
    { id: "roupa", dia: "segunda", titulo: "A roupa reservada", objetivo: "Busque a roupa da Dona Cida na loja de roupas", peca: "armacao" },
    { id: "gato", dia: "terça", titulo: "O gato que fugiu", objetivo: "Encontre o gato nas vielas e traga de volta", peca: "vela" },
    { id: "recado", dia: "quarta", titulo: "Um recado no Centro Reelo", objetivo: "Leve o recado ao Seu Antônio no Centro Reelo", peca: "cabresto" },
    { id: "cachorro", dia: "quinta", titulo: "O cachorro na Praça do Vento", objetivo: "Encontre o cachorro na Praça do Vento", peca: "rabiola" },
    { id: "bicicleta", dia: "sexta", titulo: "A bicicleta que ficou pronta", objetivo: "Busque a bicicleta na bicicletaria", peca: "reforcos" },
    { id: "filho", dia: "sábado", titulo: "Chamar o filho na praça", objetivo: "Chame o Lucas na Praça do Vento", peca: "linha" },
    { id: "chave", dia: "domingo", titulo: "A chave perdida", objetivo: "Procure a chave perto da casa da Dona Cida", peca: "carretel" },
];
/** Dia corrido de Brasília (ou o relógio de teste, só no teste local). */
function diaDiarias(ctx, nk) {
    if (ctx.env["TESTE_RELOGIO"] === "1") {
        var r = nk.storageRead([{ collection: "teste", key: "relogio", userId: SISTEMA }]);
        if (r.length)
            return r[0].value.dia;
    }
    return diaDeHoje();
}
/** 0 = segunda ... 6 = domingo. O dia 0 (01/01/1970) foi quinta-feira. */
function diaDaSemana(dia) { return ((dia + 3) % 7 + 7) % 7; }
function semanaDe(dia) { return Math.floor((dia + 3) / 7); }
function estadoNovo(dia) {
    return { dia: dia, cortes: 0, bonusPago: false, semana: semanaDe(dia), feitasSemana: [false, false, false, false, false, false, false],
        estagio: 1, aceita: false, feita: false, entregue: false };
}
/** Lê o estado e aplica a virada: à meia-noite expiram a tarefa, o presente não recebido e a contagem de cortes. */
function lerDiarias(ctx, nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_DIARIAS, userId: userId }]);
    var hoje = diaDiarias(ctx, nk);
    var d = r.length ? copia(r[0].value) : estadoNovo(hoje);
    var expirou = false;
    if (d.dia !== hoje) {
        expirou = d.aceita && !d.entregue; // tarefa aceita e não concluída no dia dela
        d.dia = hoje;
        d.cortes = 0;
        d.bonusPago = false;
        d.aceita = false;
        d.feita = false;
        d.entregue = false;
    }
    if (d.semana !== semanaDe(hoje)) {
        d.semana = semanaDe(hoje);
        d.feitasSemana = [false, false, false, false, false, false, false];
    }
    return { d: d, versao: r.length ? r[0].version : "*", expirou: expirou };
}
function gravacaoDiarias(userId, d, versao) {
    return { collection: COL_JOGADOR, key: CHAVE_DIARIAS, userId: userId, value: d, version: versao, permissionRead: 1, permissionWrite: 0 };
}
/** Sorteio fixo: 20% para cada nível de 1 a 5, sempre o mesmo para aquele jogador, dia e prêmio. */
function nivelSorteado(nk, userId, chave) {
    var h = nk.sha256Hash("diaria|" + userId + "|" + chave);
    return 1 + (parseInt(h.substr(0, 8), 16) % CONFIG.cidaNivelMaximo);
}
function nivelDaPeca(nk, userId, d) {
    return d.estagio <= CONFIG.cidaCiclosFixos ? d.estagio : nivelSorteado(nk, userId, "peca|" + d.dia);
}
function nivelDaPipa(nk, userId, d) {
    return d.estagio <= CONFIG.cidaCiclosFixos ? d.estagio : nivelSorteado(nk, userId, "pipa|" + d.semana);
}
/** Domingo dá a pipa extra só se segunda a sábado desta mesma semana foram entregues. */
function ganhaPipaSemanal(d) {
    if (diaDaSemana(d.dia) !== 6)
        return false;
    for (var i = 0; i < 6; i++)
        if (!d.feitasSemana[i])
            return false;
    return true;
}
function resumoDiarias(nk, userId, d) {
    var i = diaDaSemana(d.dia);
    var t = CIDA_TAREFAS[i];
    return {
        dia: d.dia,
        cortes: Math.min(d.cortes, CONFIG.cortesPorDia), cortesMeta: CONFIG.cortesPorDia, bonusPago: d.bonusPago, bonus: CONFIG.bonusCortesDia,
        cida: {
            diaDaSemana: t.dia, tarefa: t.id, titulo: t.titulo, objetivo: t.objetivo,
            // prévia: a peça do dia e o nível. A pipa de domingo não aparece (surpresa).
            previa: { peca: t.peca, nivel: nivelDaPeca(nk, userId, d) },
            aceita: d.aceita, acaoFeita: d.feita, entregue: d.entregue,
            semana: d.feitasSemana.map(function (x, k) { return { dia: CIDA_TAREFAS[k].dia, feita: x }; }),
            estagio: d.estagio <= CONFIG.cidaCiclosFixos ? d.estagio : "sorteado",
        },
    };
}
var rpcDiariasEstado = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var _a = lerDiarias(ctx, nk, userId), d = _a.d, expirou = _a.expirou;
    var r = resumoDiarias(nk, userId, d);
    r.tarefaAnteriorExpirou = expirou;
    return ok(r);
};
/** Jogador conversa com a Dona Cida e aceita a tarefa de hoje (uma por dia). */
var rpcCidaAceitar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var _a = lerDiarias(ctx, nk, userId), d = _a.d, versao = _a.versao;
    if (d.entregue)
        throw erro("a próxima ajuda fica disponível amanhã", ERR_CONDICAO);
    if (!d.aceita) {
        d.aceita = true;
        d.feita = false;
        nk.storageWrite([gravacaoDiarias(userId, d, versao)]);
    }
    return ok(resumoDiarias(nk, userId, d));
};
/**
 * Cidade confirmou um corte válido. Paga o corte normal (uma vez por corteId) e, se for no mundo aberto,
 * conta para a diária; o 10º do dia paga o bônus de 100 uma única vez. Cortes de sala e torneio não contam.
 */
var rpcServidorCorte = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var userId = texto(p.userId, "userId", 64);
    var corteId = texto(p.corteId, "corteId", 100);
    var mundoAberto = p.mundoAberto === true;
    var _a = lerDiarias(ctx, nk, userId), d = _a.d, versao = _a.versao;
    var bonus = 0;
    if (mundoAberto) {
        d.cortes++;
        if (d.cortes >= CONFIG.cortesPorDia && !d.bonusPago) {
            d.bonusPago = true;
            bonus = CONFIG.bonusCortesDia;
        }
    }
    var pago = movimentar(nk, logger, {
        userId: userId, id: "corte:" + corteId, coins: CONFIG.coinsPorCorte + bonus, rubis: 0,
        motivo: bonus ? "corte + objetivo diário" : "corte", gravar: mundoAberto ? [gravacaoDiarias(userId, d, versao)] : [],
    });
    return ok({ pago: pago, bonus: pago ? bonus : 0, diarias: resumoDiarias(nk, userId, pago ? d : lerDiarias(ctx, nk, userId).d) });
};
/**
 * Cidade confirmou uma etapa da tarefa de hoje:
 *  etapa "feita"    = a ação principal (pegou a roupa, alcançou o gato, deu o recado...);
 *  etapa "entregue" = voltou e falou com a Dona Cida (com o gato/cachorro/filho/bicicleta presentes).
 * A entrega dá a peça do dia e, no domingo de uma semana completa, também a pipa extra, tudo de uma vez.
 * Sem espaço na bag não entrega nada: responde a fala aprovada e o presente espera até a meia-noite.
 */
var rpcServidorCida = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var userId = texto(p.userId, "userId", 64);
    var tarefa = texto(p.tarefa, "tarefa", 16);
    var etapa = texto(p.etapa, "etapa", 16);
    var _a = lerDiarias(ctx, nk, userId), d = _a.d, versao = _a.versao;
    var hoje = diaDaSemana(d.dia);
    var t = CIDA_TAREFAS[hoje];
    if (t.id !== tarefa)
        throw erro("a tarefa de hoje (" + t.dia + ") é " + t.id, ERR_CONDICAO);
    if (!d.aceita)
        throw erro("a tarefa não foi aceita", ERR_CONDICAO);
    if (d.entregue)
        return ok({ pago: false, recebidos: [], diarias: resumoDiarias(nk, userId, d) });
    if (etapa === "feita") {
        if (!d.feita) {
            d.feita = true;
            nk.storageWrite([gravacaoDiarias(userId, d, versao)]);
        }
        return ok(resumoDiarias(nk, userId, d));
    }
    if (etapa !== "entregue")
        throw erro("etapa inválida", ERR_ARG);
    if (!d.feita)
        throw erro("a tarefa ainda não foi feita", ERR_CONDICAO);
    var _b = lerInventario(nk, userId), inv = _b.inv, vInv = _b.versao;
    var comPipa = ganhaPipaSemanal(d);
    // 02/12/2026 (item 4, igual ao RegrasDiarias.Entregar): sem espaço na bag a pipa semanal vai para o baú do quarto (antes não entregava)
    var localPipa = comPipa ? eqLocalParaNovo(inv.equip, "pipa") : "bag";
    var recebidos = [];
    recebidos.push(eqNovo(inv.equip, t.peca, nivelDaPeca(nk, userId, d), "diaria"));
    if (comPipa)
        recebidos.push(eqCriarPipa(inv.equip, nivelDaPipa(nk, userId, d), "diaria", "Pipa da Dona Cida", localPipa));
    d.entregue = true;
    d.feitasSemana[hoje] = true;
    if (comPipa && d.estagio <= CONFIG.cidaCiclosFixos)
        d.estagio++; // só sobe ao RECEBER a pipa semanal
    var pago = movimentar(nk, logger, {
        userId: userId, id: "cida:" + d.dia, coins: 0, rubis: 0, motivo: "ajuda Dona Cida " + t.id + (comPipa ? " + pipa semanal" : ""),
        gravar: [gravacaoInventario(userId, inv, vInv), gravacaoDiarias(userId, d, versao)],
    });
    return ok({ pago: pago, recebidos: pago ? recebidos : [], pipaSemanal: pago && comPipa, noBau: pago && localPipa === "bau",
        mensagem: pago && localPipa === "bau" ? EQ_MSG_MOCHILA_CHEIA : "", diarias: resumoDiarias(nk, userId, pago ? d : lerDiarias(ctx, nk, userId).d) });
};
/** Só no teste local (TESTE_RELOGIO=1 no config): muda o dia do relógio das diárias. Em produção a rota recusa. */
var rpcTesteRelogio = function (ctx, logger, nk, payload) {
    if (ctx.env["TESTE_RELOGIO"] !== "1")
        throw erro("não permitido", ERR_PROIBIDO);
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var dia = inteiro(p.dia, "dia", 1, 1000000);
    nk.storageWrite([{ collection: "teste", key: "relogio", userId: SISTEMA, value: { dia: dia }, permissionRead: 0, permissionWrite: 0 }]);
    return ok({ dia: dia, diaDaSemana: CIDA_TAREFAS[diaDaSemana(dia)].dia });
};
// Troca entre jogadores (d6): só itens do jogo, nunca Reelo Coin nem Reelo Rubi.
// A proposta fica no servidor; só vale quando o outro aceita, e os dois inventários mudam juntos.
var COL_TROCAS = "trocas";
function lerTroca(nk, id) {
    var r = nk.storageRead([{ collection: COL_TROCAS, key: id, userId: SISTEMA }]);
    if (r.length === 0)
        throw erro("troca não existe", ERR_NAO_ACHOU);
    return { t: copia(r[0].value), versao: r[0].version };
}
function gravacaoTroca(t, versao) {
    return { collection: COL_TROCAS, key: t.id, userId: SISTEMA, value: t, version: versao, permissionRead: 0, permissionWrite: 0 };
}
function listaItens(nk, v, nome) {
    if (!Array.isArray(v) || v.length > CONFIG.trocaMaxItensPorLado)
        throw erro(nome + " inválido", ERR_ARG);
    var vistos = {};
    for (var _i = 0, v_1 = v; _i < v_1.length; _i++) {
        var id = v_1[_i];
        if (typeof id !== "string" || vistos[id])
            throw erro(nome + " inválido", ERR_ARG);
        var it = catalogo(nk)[id];
        if (!it)
            throw erro("item não existe: " + id, ERR_NAO_ACHOU);
        if (!it.trocavel || it.gratis)
            throw erro("este item não pode ser trocado: " + id, ERR_PROIBIDO);
        vistos[id] = true;
    }
    return v;
}
/** Item comprado com o saldo inicial da conta não vai para outra conta (decisão de 22/10). */
function conferirSemTroca(inv, itens, quem) {
    for (var _i = 0, itens_1 = itens; _i < itens_1.length; _i++) {
        var id = itens_1[_i];
        if ((inv.semTroca || []).indexOf(id) >= 0)
            throw erro(quem + " " + id + " com o saldo inicial: não pode ser trocado", ERR_PROIBIDO);
    }
}
/** As duas contas podem trocar? Mesma faixa de idade, conta com dias suficientes, menor com responsável. */
function conferirTrocador(ctx, nk, logger, userId) {
    // TESTE_TROCA_DIAS só existe no teste local (contas recém-criadas); em produção vale o CONFIG
    var dias = ctx.env["TESTE_TROCA_DIAS"] !== undefined ? +ctx.env["TESTE_TROCA_DIAS"] : CONFIG.trocaDiasDeConta;
    var p = garantirConta(nk, logger, userId);
    var b = bloqueioDeEntrada(p);
    if (b)
        throw erro(b, ERR_CONDICAO);
    if (Date.now() - (p.criadaEm || 0) < dias * 86400000)
        throw erro("a troca libera com " + dias + " dias de conta", ERR_CONDICAO);
    return p;
}
var rpcTrocaPropor = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var para = texto(p.para, "para", 64);
    if (para === userId)
        throw erro("não dá para trocar consigo mesmo", ERR_ARG);
    var meus = listaItens(nk, p.meus || [], "meus");
    var seus = listaItens(nk, p.seus || [], "seus");
    if (meus.length + seus.length === 0)
        throw erro("troca vazia", ERR_ARG);
    var eu = conferirTrocador(ctx, nk, logger, userId);
    var ele = conferirTrocador(ctx, nk, logger, para);
    if (eu.faixa !== ele.faixa)
        throw erro("troca só entre jogadores da mesma faixa de idade", ERR_PROIBIDO);
    var meuInv = lerInventario(nk, userId).inv, seuInv = lerInventario(nk, para).inv;
    for (var _i = 0, meus_1 = meus; _i < meus_1.length; _i++) {
        var id = meus_1[_i];
        if (!temItem(meuInv, id))
            throw erro("você não tem " + id, ERR_CONDICAO);
    }
    for (var _a = 0, seus_1 = seus; _a < seus_1.length; _a++) {
        var id = seus_1[_a];
        if (!temItem(seuInv, id))
            throw erro("o outro jogador não tem " + id, ERR_CONDICAO);
    }
    conferirSemTroca(meuInv, meus, "você comprou");
    conferirSemTroca(seuInv, seus, "o outro jogador comprou");
    var t = {
        id: nk.uuidv4(), de: userId, para: para, deItens: meus, paraItens: seus,
        criada: Date.now(), expira: Date.now() + CONFIG.trocaValidadeMinutos * 60000, situacao: "aberta",
    };
    nk.storageWrite([gravacaoTroca(t, "*")]);
    nk.notificationSend(para, "Proposta de troca", { troca: t }, 101, userId, false);
    return ok({ troca: t });
};
/** Quem recebeu aceita. Confere tudo de novo e troca os itens de uma vez. */
var rpcTrocaAceitar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var _a = lerTroca(nk, texto(p.troca, "troca", 64)), t = _a.t, versao = _a.versao;
    if (t.para !== userId)
        throw erro("esta troca não é para você", ERR_PROIBIDO);
    if (t.situacao !== "aberta")
        throw erro("esta troca já foi " + t.situacao, ERR_CONDICAO);
    if (t.expira < Date.now())
        throw erro("a proposta venceu", ERR_CONDICAO);
    conferirTrocador(ctx, nk, logger, t.de);
    conferirTrocador(ctx, nk, logger, t.para);
    var a = lerInventario(nk, t.de), b = lerInventario(nk, t.para);
    for (var _i = 0, _b = t.deItens; _i < _b.length; _i++) {
        var id = _b[_i];
        if (!temItem(a.inv, id))
            throw erro("o outro jogador não tem mais " + id, ERR_CONDICAO);
    }
    for (var _c = 0, _d = t.paraItens; _c < _d.length; _c++) {
        var id = _d[_c];
        if (!temItem(b.inv, id))
            throw erro("você não tem mais " + id, ERR_CONDICAO);
    }
    for (var _e = 0, _f = t.paraItens; _e < _f.length; _e++) {
        var id = _f[_e];
        if (temItem(a.inv, id))
            throw erro("o outro jogador já tem " + id, ERR_CONDICAO);
    }
    for (var _g = 0, _h = t.deItens; _g < _h.length; _g++) {
        var id = _h[_g];
        if (temItem(b.inv, id))
            throw erro("você já tem " + id, ERR_CONDICAO);
    }
    conferirSemTroca(a.inv, t.deItens, "o outro jogador comprou");
    conferirSemTroca(b.inv, t.paraItens, "você comprou");
    a.inv.itens = a.inv.itens.filter(function (x) { return t.deItens.indexOf(x) < 0; }).concat(t.paraItens);
    b.inv.itens = b.inv.itens.filter(function (x) { return t.paraItens.indexOf(x) < 0; }).concat(t.deItens);
    t.situacao = "feita";
    try {
        nk.multiUpdate(null, [gravacaoInventario(t.de, a.inv, a.versao), gravacaoInventario(t.para, b.inv, b.versao), gravacaoTroca(t, versao)], null, null, false);
    }
    catch (e) {
        throw erro("os itens mudaram durante a troca, tente de novo", 10);
    }
    nk.notificationSend(t.de, "Troca feita", { troca: t }, 102, userId, false);
    return ok({ troca: t, itens: b.inv.itens });
};
/** Quem recebeu recusa, ou quem propôs cancela. */
var rpcTrocaFechar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var _a = lerTroca(nk, texto(p.troca, "troca", 64)), t = _a.t, versao = _a.versao;
    if (t.situacao !== "aberta")
        throw erro("esta troca já foi " + t.situacao, ERR_CONDICAO);
    if (userId === t.para)
        t.situacao = "recusada";
    else if (userId === t.de)
        t.situacao = "cancelada";
    else
        throw erro("esta troca não é sua", ERR_PROIBIDO);
    nk.storageWrite([gravacaoTroca(t, versao)]);
    nk.notificationSend(userId === t.de ? t.para : t.de, "Troca " + t.situacao, { troca: t }, 103, userId, false);
    return ok({ troca: t });
};
// Conversa entre os servidores: a cidade (FishNet) e o site (loja de Rubis, login Discord/Steam, verificação de idade).
// As rotas servidor_* exigem a http_key do Nakama e o segredo do chamador.
var COL_CIDADES = "cidades";
var COL_INSTANCIAS = "cidades_por_sala";
function cidadeAtiva(c) {
    return Date.now() - c.visto <= CONFIG.cidadeSilencioSegundos * 1000;
}
function instancias(nk, ids) {
    var mapa = {};
    for (var _i = 0, _a = nk.storageRead(ids.map(function (id) {
        return { collection: COL_INSTANCIAS, key: id, userId: SISTEMA };
    })); _i < _a.length; _i++) {
        var r = _a[_i];
        mapa[r.key] = r.value;
    }
    return mapa;
}
/** Cidade avisa que está viva, a cada poucos segundos. */
var rpcServidorCidadeStatus = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var c = {
        id: texto(p.cidade, "cidade", 64), faixa: texto(p.faixa, "faixa", 16),
        endereco: texto(p.endereco, "endereco", 255), porta: inteiro(p.porta, "porta", 1, 65535),
        jogadores: inteiro(p.jogadores, "jogadores", 0, 1000), visto: Date.now(),
    };
    if (CONFIG.faixas.map(function (f) { return f.id; }).indexOf(c.faixa) < 0)
        throw erro("faixa inválida", ERR_ARG);
    // O bilhete assina o id da cidade. Nunca reutilizar esse id para outra sala.
    if (p.salaId !== undefined) {
        c.salaId = texto(p.salaId, "salaId", 80);
        var numero = Number(c.salaId.slice("publica:".length));
        var publica = numero >= 1 && numero <= LOBBY.salasPublicas && Math.floor(numero) === numero && c.salaId === idPublica(numero);
        if (!publica && !/^privada:PV\d{4}$/.test(c.salaId)
            && !/^treino:[a-zA-Z0-9_-]+$/.test(c.salaId))
            throw erro("sala inválida", ERR_ARG);
    }
    var anterior = nk.storageRead([{ collection: COL_CIDADES, key: c.id, userId: SISTEMA }])[0];
    if (anterior && anterior.value.salaId !== c.salaId)
        throw erro("cidade já vinculada a outro destino", ERR_CONDICAO);
    var gravar = [{ collection: COL_CIDADES, key: c.id, userId: SISTEMA,
            value: c, version: anterior ? anterior.version : "*", permissionRead: 0, permissionWrite: 0 }];
    if (c.salaId) {
        var atual = nk.storageRead([{ collection: COL_INSTANCIAS, key: c.salaId, userId: SISTEMA }])[0];
        if (atual && (atual.value.id !== c.id || atual.value.faixa !== c.faixa))
            throw erro("sala já vinculada a outra instância ou faixa", ERR_CONDICAO);
        // Os dois índices são gravados juntos, inclusive na primeira batida concorrente.
        gravar.push({ collection: COL_INSTANCIAS, key: c.salaId, userId: SISTEMA, value: c,
            version: atual ? atual.version : "*", permissionRead: 0, permissionWrite: 0 });
    }
    nk.storageWrite(gravar);
    return ok();
};
/**
 * Após sala_entrar, o cliente envia {salaId: sala.id} para detectar uma troca de reserva.
 * O destino vem sempre da reserva do jogador. A cidade confere o próprio id no bilhete.
 */
var rpcCidadeEntrar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var perfil = garantirConta(nk, logger, userId);
    var b = bloqueioDeEntrada(perfil);
    if (b)
        throw erro(b, ERR_CONDICAO);
    var minha = lerMinhaSala(nk, userId);
    var pedido = lerPedido(payload);
    if (pedido.salaId !== undefined && (!minha || pedido.salaId !== minha.id))
        throw erro("a reserva mudou, volte ao lobby", ERR_CONDICAO);
    var melhor = null;
    if (minha) {
        var s = lerSala(nk, minha.id).s;
        if (!s || s.modo !== minha.modo || !(s.reservas[userId] > agora()) ||
            (s.vence && s.vence <= agora()) || (s.modo === "treino" && s.dono !== userId))
            throw erro("reserva inválida ou vencida, volte ao lobby", ERR_CONDICAO);
        var c = instancias(nk, [s.id])[s.id];
        if (c && c.salaId === s.id && c.faixa === perfil.faixa && cidadeAtiva(c)
            && c.jogadores < (s.modo === "treino" ? 1 : CONFIG.jogadoresPorCidade))
            melhor = c;
    }
    else {
        // Clientes anteriores ao lobby só podem receber cidades sem vínculo.
        var cursor = void 0;
        do {
            var pagina = nk.storageList(SISTEMA, COL_CIDADES, 100, cursor);
            for (var _i = 0, _a = pagina.objects || []; _i < _a.length; _i++) {
                var o = _a[_i];
                var c = o.value;
                if (c.salaId || c.faixa !== perfil.faixa || !cidadeAtiva(c) || c.jogadores >= CONFIG.jogadoresPorCidade)
                    continue;
                if (!melhor || c.jogadores > melhor.jogadores)
                    melhor = c;
            }
            cursor = pagina.cursor;
        } while (cursor);
    }
    if (!melhor)
        throw erro("nenhuma cidade com vaga agora, tente em instantes", 14); // UNAVAILABLE
    var exp = Math.floor(Date.now() / 1000) + 60;
    var corpo = userId + "|" + melhor.id + "|" + perfil.faixa + "|" + exp;
    var assinatura = nk.base16Encode(nk.hmacSha256Hash(corpo, ctx.env["SEGREDO_CIDADE"]));
    return ok({ endereco: melhor.endereco, porta: melhor.porta, bilhete: corpo + "|" + assinatura });
};
// T4. A cidade decide contatos e física. Cada vooId é único, inclusive entre salas.
// A revisão é a esperada ANTES do evento. Ordem é o contador crescente da simulação.
var COL_FATEAR = "fatear";
function idFatear(v, nome) {
    var id = texto(v, nome, 64);
    if (!/^[A-Za-z0-9_-]+$/.test(id))
        throw erro(nome + " inválido", ERR_ARG);
    return id;
}
function validarInstanciaFatear(nk, cidade, salaId, ids) {
    var c = instancias(nk, [salaId])[salaId];
    if (!c || c.id !== cidade || c.salaId !== salaId || !cidadeAtiva(c))
        throw erro("cidade ausente ou sem vínculo ativo", ERR_CONDICAO);
    var s = lerSala(nk, salaId).s;
    if (!s || s.id !== salaId || (s.vence && s.vence <= agora()))
        throw erro("sala indisponível", ERR_CONDICAO);
    // Primeiro a reserva da sala. Só consultar contas de quem consta nela.
    for (var _i = 0, ids_1 = ids; _i < ids_1.length; _i++) {
        var id = ids_1[_i];
        if (!(s.reservas[id] > agora()) || (s.modo === "treino" && s.dono !== id))
            throw erro("participante sem reserva nesta instância", ERR_PROIBIDO);
    }
    var reservas = nk.storageRead(ids.map(function (userId) {
        return { collection: COL_LOBBY, key: "minha_sala", userId: userId };
    }));
    if (reservas.length !== ids.length || reservas.some(function (r) {
        return r.value.id !== salaId || r.value.modo !== s.modo;
    }))
        throw erro("participante fora da sala", ERR_PROIBIDO);
    var contas = nk.accountsGetId(ids);
    if (contas.length !== ids.length || contas.some(function (a) {
        return !a.user.metadata || a.user.metadata.faixa !== c.faixa;
    }))
        throw erro("participante fora da faixa da cidade", ERR_PROIBIDO);
}
var rpcFatearEstado = function (ctx, logger, nk, payload) {
    var id = exigirJogador(ctx, nk);
    var vooId = idFatear(lerPedido(payload).vooId, "vooId");
    var r = nk.storageRead([{ collection: COL_FATEAR, key: "voo:" + vooId, userId: SISTEMA }])[0];
    var e = r && r.value;
    if (!e || e.participantes.indexOf(id) < 0)
        throw erro("voo indisponível", ERR_NAO_ACHOU);
    validarInstanciaFatear(nk, e.cidade, e.salaId, [id]);
    return ok(e);
};
function aplicarFatear(e, tipo, ator, linha, rabiola) {
    var invalido = erro("transição de fatear inválida", ERR_CONDICAO);
    if (e.fase === "coletada")
        throw invalido;
    if (tipo !== "rabiola" && rabiola !== e.rabiolaMm)
        throw invalido;
    if (tipo !== "corte" && tipo !== "fatear" && linha !== e.linhaMm)
        throw invalido;
    switch (tipo) {
        case "corte":
            if (e.fase !== "controlada" || linha > e.linhaMm)
                throw invalido;
            e.fase = "solta";
            break;
        case "fatear":
            if (e.fase !== "solta" || linha >= e.linhaMm)
                throw invalido;
            break;
        case "rabiola":
            if (rabiola >= e.rabiolaMm)
                throw invalido;
            break;
        case "enrosco":
            if (e.fase !== "solta" || !linha)
                throw invalido;
            e.fase = "enroscada";
            e.enroscadaPor = ator;
            break;
        case "ruptura":
            if (e.fase !== "enroscada" || e.enroscadaPor !== ator)
                throw invalido;
            e.fase = "solta";
            e.enroscadaPor = "";
            break;
        case "coleta":
            if (e.fase !== "solta" && e.enroscadaPor !== ator)
                throw invalido;
            e.fase = "coletada";
            e.enroscadaPor = "";
            e.coletadaPor = ator;
            break;
        default: throw erro("evento desconhecido", ERR_ARG);
    }
}
var rpcServidorFatearEvento = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var cidade = texto(p.cidade, "cidade", 64), salaId = texto(p.salaId, "salaId", 80);
    var vooId = idFatear(p.vooId, "vooId"), eventoId = idFatear(p.eventoId, "eventoId");
    var tipo = texto(p.tipo, "tipo", 16), ator = idFatear(p.ator, "ator");
    var revisao = inteiro(p.revisao, "revisao", 0, 2147483646);
    var ordem = inteiro(p.ordem, "ordem", 1, 2147483647);
    var linha = inteiro(p.linhaMm, "linhaMm", 0, 2147483647);
    var rabiola = inteiro(p.rabiolaMm, "rabiolaMm", 0, 2147483647);
    var voo = { collection: COL_FATEAR, key: "voo:" + vooId, userId: SISTEMA };
    var evento = { collection: COL_FATEAR, key: "evento:" + nk.sha256Hash(vooId + ":" + eventoId), userId: SISTEMA };
    var anterior = nk.storageRead([voo])[0];
    var atual = anterior && anterior.value;
    if (atual && (atual.cidade !== cidade || atual.salaId !== salaId))
        throw erro("outra instância", ERR_PROIBIDO);
    var participantes;
    if (tipo === "inicio") {
        if (!Array.isArray(p.participantes) || !p.participantes.length || p.participantes.length > CONFIG.salaMaxJogadores)
            throw erro("participantes inválidos", ERR_ARG);
        participantes = [];
        for (var _i = 0, _a = p.participantes; _i < _a.length; _i++) {
            var v = _a[_i];
            var id = idFatear(v, "participante");
            if (participantes.indexOf(id) >= 0)
                throw erro("participante repetido", ERR_ARG);
            participantes.push(id);
        }
        participantes.sort();
        if (revisao !== 0 || !linha)
            throw erro("início inválido", ERR_ARG);
    }
    else {
        if (!atual)
            throw erro("voo inexistente", ERR_NAO_ACHOU);
        if (p.participantes !== undefined)
            throw erro("participantes fixados no início", ERR_ARG);
        participantes = atual.participantes;
    }
    // Mesmo no reenvio de início, a lista recebida não pode autorizar um novo ator.
    if (participantes.indexOf(ator) < 0 || (atual && atual.participantes.indexOf(ator) < 0))
        throw erro("ator fora do voo", ERR_PROIBIDO);
    // Só a criação exige todos presentes. Antes de consultar recibos, revalidar ator e instância.
    validarInstanciaFatear(nk, cidade, salaId, atual ? [ator] : participantes);
    // Só os campos do contrato entram no recibo. Nunca persistir o payload de autenticação.
    var assinatura = nk.sha256Hash(JSON.stringify([cidade, salaId, vooId, eventoId, tipo, ator, revisao, ordem, linha, rabiola, participantes]));
    function repeticao() {
        var r = nk.storageRead([evento])[0];
        if (!r)
            return null;
        if (r.value.assinatura !== assinatura)
            throw erro("eventoId reutilizado", ERR_JA_EXISTE);
        return ok(r.value.estado);
    }
    var repetido = repeticao();
    if (repetido)
        return repetido;
    if (atual && (tipo === "inicio" || revisao !== atual.revisao || ordem <= atual.ordem))
        throw erro("revisão ou ordem inválida", ERR_CONDICAO);
    var e = atual || {
        vooId: vooId,
        cidade: cidade,
        salaId: salaId,
        participantes: participantes,
        dono: ator, fase: "controlada", enroscadaPor: "", coletadaPor: "",
        tipo: tipo,
        ator: ator,
        eventoId: eventoId,
        revisao: 0,
        ordem: ordem,
        linhaMm: linha, rabiolaMm: rabiola,
    };
    if (atual)
        aplicarFatear(e, tipo, ator, linha, rabiola);
    e.revisao = revisao + 1;
    e.ordem = ordem;
    e.tipo = tipo;
    e.ator = ator;
    e.eventoId = eventoId;
    e.linhaMm = linha;
    e.rabiolaMm = rabiola;
    try {
        // Um lote condicional: duas coletas da mesma revisão não podem vencer.
        nk.storageWrite([
            { collection: COL_FATEAR, key: voo.key, userId: SISTEMA, value: e,
                version: anterior ? anterior.version : "*", permissionRead: 0, permissionWrite: 0 },
            { collection: COL_FATEAR, key: evento.key, userId: SISTEMA, value: { assinatura: assinatura, estado: e },
                version: "*", permissionRead: 0, permissionWrite: 0 },
        ]);
    }
    catch (err) {
        var resposta = repeticao();
        if (resposta)
            return resposta;
        var ultimo = nk.storageRead([voo])[0];
        if (ultimo && (!anterior || ultimo.version !== anterior.version))
            throw erro("voo alterado, releia o estado", ERR_CONDICAO);
        throw err;
    }
    return ok(e);
};
/** A cidade pergunta como mostrar e tratar um jogador que acabou de entrar. */
var rpcServidorJogador = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var userId = texto(p.userId, "userId", 64);
    var perfil = lerPerfil(nk, userId);
    var conta = nk.accountGetId(userId);
    return ok({
        apelido: conta.user.displayName || conta.user.username, faixa: perfil.faixa || "", chat: modoChat(perfil),
        visual: lerVisual(nk, userId), // 12/12/2026: sem capítulos, ninguém está "em missão da história" (emMissao/missao saíram)
        avatar: lerAvatar(nk, userId), // 12/12/2026: o mesmo avatar do lobby (lobby.ts)
    });
};
/** Recompensa que só a cidade pode confirmar (corte de pipa, disputa). Só Coins; Rubi não sai daqui. */
var rpcServidorRecompensa = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var userId = texto(p.userId, "userId", 64);
    var id = texto(p.id, "id", 100);
    var motivo = texto(p.motivo, "motivo", 64);
    var coins = inteiro(p.coins, "coins", 1, 5000);
    var pago = movimentar(nk, logger, { userId: userId, id: "cidade:" + id, coins: coins, rubis: 0, motivo: motivo });
    return ok({ pago: pago });
};
/** Site: pagamento confirmado pelo Pix/cartão. pagamentoId é o id do pagamento no Mercado Pago/Stripe. */
var rpcSiteRubisCreditar = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    return ok(creditarPacote(nk, logger, texto(p.userId, "userId", 64), texto(p.pagamentoId, "pagamentoId", 100), p.pacote));
};
/** Credita um pacote de Rubis uma vez só por pagamento (site ou Braip). Estorno anterior com Rubis gastos: paga a dívida primeiro. */
function creditarPacote(nk, logger, userId, pagamentoId, pacoteId) {
    var pacote = CONFIG.pacotesRubi.filter(function (x) { return x.id === pacoteId; })[0];
    if (!pacote)
        throw erro("pacote não existe", ERR_NAO_ACHOU);
    // estorno anterior com Rubis já gastos: esta compra paga a dívida primeiro, na mesma gravação da carteira
    var divida = lerDivida(nk, userId);
    var abate = Math.min(divida.valor, pacote.rubis);
    var pago = movimentar(nk, logger, {
        userId: userId, id: "pagamento:" + pagamentoId, coins: 0, rubis: pacote.rubis - abate,
        motivo: "compra " + pacote.id + (abate ? " (abateu " + abate + " de dívida)" : ""),
        extra: { pacote: pacote.rubis, abatido: abate },
        gravar: abate ? [gravacaoDivida(userId, divida.valor - abate, divida.versao)] : [],
    });
    return { creditado: pago, abatido: pago ? abate : 0, saldo: saldoDe(nk, userId) };
}
/**
 * Site: estorno, contestação ou arrependimento. Desfaz a compra inteira:
 * tira os Rubis que ainda estão na carteira e devolve à dívida o que já foi gasto e o que tinha abatido dívida.
 * A dívida fica no armazenamento, na mesma gravação da carteira.
 */
var rpcSiteRubisEstornar = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    return ok(estornarPagamento(nk, logger, texto(p.userId, "userId", 64), texto(p.pagamentoId, "pagamentoId", 100)));
};
/** Desfaz um pagamento creditado (site ou Braip). Pagamento que nunca foi creditado: erro NOT_FOUND. */
function estornarPagamento(nk, logger, userId, pagamentoId) {
    var r = nk.storageRead([{ collection: COL_TRANSACOES, key: chaveSegura(nk, "pagamento:" + pagamentoId), userId: userId }]);
    if (r.length === 0)
        throw erro("pagamento não encontrado", ERR_NAO_ACHOU);
    var reg = r[0].value;
    var creditado = typeof reg.rubis === "number" ? reg.rubis : 0;
    var abatido = typeof reg.abatido === "number" ? reg.abatido : 0;
    var saldo = saldoDe(nk, userId);
    var tirar = Math.min(Math.max(creditado, 0), saldo.rubis);
    // o que saiu da carteira volta; o que já foi gasto e o que abateu dívida viram dívida de novo
    var acrescer = (creditado - tirar) + abatido;
    var divida = lerDivida(nk, userId);
    var feito = movimentar(nk, logger, {
        userId: userId, id: "estorno:" + pagamentoId, coins: 0, rubis: -tirar, motivo: "estorno " + pagamentoId,
        gravar: acrescer > 0 ? [gravacaoDivida(userId, divida.valor + acrescer, divida.versao)] : [],
    });
    return { estornado: feito, tirados: feito ? tirar : 0, divida: feito ? acrescer : 0 };
}
var CHAVE_DIVIDA = "divida_rubis";
function lerDivida(nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_DIVIDA, userId: userId }]);
    return r.length ? { valor: r[0].value.valor || 0, versao: r[0].version } : { valor: 0, versao: "*" };
}
function gravacaoDivida(userId, valor, versao) {
    return { collection: COL_JOGADOR, key: CHAVE_DIVIDA, userId: userId, value: { valor: valor }, version: versao, permissionRead: 0, permissionWrite: 0 };
}
/** Site: resultado da verificação de idade (só o resultado, nunca a foto ou o documento). */
var rpcSiteIdadeVerificada = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    var userId = texto(p.userId, "userId", 64);
    var perfil = lerPerfil(nk, userId);
    perfil.idadeVerificada = p.maiorDe18 === true;
    gravarPerfil(nk, userId, perfil);
    return ok({ chat: modoChat(perfil) });
};
// Endpoint privado configurado pelo operador, nunca pelo jogador.
var rpcCidadePasso = function (ctx, logger, nk, payload) {
    var url = ctx.env["URL_SIMULACAO"];
    if (!url)
        throw erro("cidade indisponivel", ERR_CONDICAO);
    var p = lerPedido(payload);
    var salaId = texto(p.salaId, "salaId", 80);
    var seq = inteiro(p.seq, "seq", 1, 2147483647);
    if (typeof p.puxar !== "boolean" || typeof p.recolher !== "boolean" ||
        typeof p.direcao !== "number" || !isFinite(p.direcao) || Math.abs(p.direcao) > 1)
        throw erro("comando invalido", ERR_ARG);
    var bilhete = JSON.parse(rpcCidadeEntrar(ctx, logger, nk, JSON.stringify({ salaId: salaId }))).bilhete;
    var r = nk.httpRequest(url + "/passo", "post", { "Content-Type": "application/json", Authorization: "Bearer " + bilhete }, JSON.stringify({ seq: seq, puxar: p.puxar, recolher: p.recolher, direcao: p.direcao }), 3500);
    if (r.code !== 200)
        throw erro("passo recusado", r.code >= 500 ? 14 : ERR_CONDICAO);
    var estado = JSON.parse(r.body);
    if (!Array.isArray(estado.pipas) || !estado.pipas.some(function (k) { return k.id === ctx.userId; }))
        throw erro("participante ausente", ERR_PROIBIDO);
    return ok({ salaId: salaId, tick: estado.tick, pipas: estado.pipas, cortes: estado.cortes, recortes: estado.recortes });
};
// Chat por idade (d7): cada um só entra nas salas da sua faixa; abaixo de 13 anos só frases prontas;
// de 13 a 17 com filtro; 18+ verificado pode ter chat livre; o responsável pode limitar ou desligar.
// dados/frases.json: { "frases": { "<id>": "<texto>" } }   dados/palavras_bloqueadas.json: { "palavras": [...] }
// Mensagem do jogo: {"frase":"<id>"} ou {"texto":"..."}.
/**
 * Deixa o texto comparável sem mudar o tamanho (cada letra vira uma letra): minúsculas, sem acento e com os
 * números/símbolos que imitam letras trocados (p0rr4 → porra, m3rd@ → merda). Assim a posição de cada palavra
 * achada no texto comparável é a mesma no texto original.
 */
var NORM_DE = "áàâãäåéèêëíìîïóòôõöúùûüçñý013457@$";
var NORM_PARA = "aaaaaaeeeeiiiiooooouuuucnyoieastas";
function normalizar(t) {
    var r = "";
    for (var i = 0; i < t.length; i++) {
        var c = t.charAt(i).toLowerCase().charAt(0) || t.charAt(i);
        var k = NORM_DE.indexOf(c);
        r += k >= 0 ? NORM_PARA.charAt(k) : c;
    }
    return r;
}
function lerChatDosArquivos(nk) {
    var frases = JSON.parse(nk.fileRead("dados/frases.json")).frases || {};
    var palavras = (JSON.parse(nk.fileRead("dados/palavras_bloqueadas.json")).palavras || []);
    var vistas = {};
    var partes = [];
    for (var _i = 0, palavras_1 = palavras; _i < palavras_1.length; _i++) {
        var p = palavras_1[_i];
        var n = normalizar(p).replace(/\s+/g, " ").trim();
        if (!n || vistas[n])
            continue;
        vistas[n] = true;
        // espaço na lista aceita qualquer quantidade de espaços no chat ("filho  da puta")
        partes.push(n.replace(/[.*+?^${}()|[\]\\]/g, "\\$&").replace(/ /g, "\\s+"));
    }
    // a mais longa primeiro, para "filho da puta" ganhar de "puta"
    partes.sort(function (a, b) { return b.length - a.length; });
    // palavra inteira: antes e depois não pode ter letra nem hífen ("pica-pau" não é "pica")
    var padrao = partes.length ? "(^|[^a-z\\-])(" + partes.join("|") + ")(?=$|[^a-z\\-])" : "";
    return { frases: frases, padrao: padrao, palavras: partes.length };
}
function dadosChat(nk) {
    return emCache(nk, "chat", function () { return lerChatDosArquivos(nk); });
}
function carregarChat(nk, logger) {
    var d = lerChatDosArquivos(nk);
    logger.info("chat: %d frases prontas, %d palavras bloqueadas", Object.keys(d.frases).length, d.palavras);
}
/** Troca as palavras bloqueadas por asteriscos (procura no texto comparável, troca no original). */
function filtrar(nk, t) {
    var padrao = dadosChat(nk).padrao;
    if (!padrao)
        return t;
    var n = normalizar(t);
    var re = new RegExp(padrao, "g");
    var letras = t.split("");
    var m;
    while ((m = re.exec(n)) !== null) {
        var ini = m.index + m[1].length;
        for (var k = ini; k < ini + m[2].length; k++)
            if (letras[k] !== " ")
                letras[k] = "*";
        if (m[0].length === 0)
            re.lastIndex++;
    }
    return letras.join("");
}
/** Salas: "cidade:<faixa>:<cidade>" e "equipe:<faixa>:<id>". Conversa direta (tipo 2) só na mesma faixa. */
var antesEntrarCanal = function (ctx, logger, nk, env) {
    var userId = exigirJogador(ctx, nk);
    var perfil = lerPerfil(nk, userId);
    var modo = modoChat(perfil);
    if (modo === "desligado")
        throw erro("chat desligado para esta conta", ERR_PROIBIDO);
    var j = env.channelJoin;
    var alvo = j.target || "";
    if (j.type === 1) { // sala
        var m = /^(cidade|equipe):([^:]+):[A-Za-z0-9_\-]{1,48}$/.exec(alvo);
        if (!m || m[2] !== perfil.faixa)
            throw erro("sala não permitida", ERR_PROIBIDO);
    }
    else if (j.type === 2) { // conversa direta
        if (modo === "frases")
            throw erro("conversa direta não disponível nesta idade", ERR_PROIBIDO);
        if (lerPerfil(nk, alvo).faixa !== perfil.faixa)
            throw erro("conversa só entre jogadores da mesma faixa de idade", ERR_PROIBIDO);
    }
    else if (j.type === 3) { // grupo: o Nakama não separa por idade, então fica fechado
        throw erro("conversa em grupo não está disponível", ERR_PROIBIDO);
    }
    else {
        throw erro("tipo de conversa inválido", ERR_ARG);
    }
    return env;
};
var antesMandarMensagem = function (ctx, logger, nk, env) {
    var userId = exigirJogador(ctx, nk);
    var modo = modoChat(lerPerfil(nk, userId));
    var c;
    try {
        c = JSON.parse(env.channelMessageSend.content);
    }
    catch (e) {
        throw erro("mensagem inválida", ERR_ARG);
    }
    if (!c || typeof c !== "object")
        throw erro("mensagem inválida", ERR_ARG);
    if (modo === "desligado")
        throw erro("chat desligado para esta conta", ERR_PROIBIDO);
    conferirSilencio(ctx, nk, userId); // 01/12/2026 (decisão 7): silêncio no chat dado pela moderação
    var saida;
    if (typeof c.frase === "string") {
        var frases = dadosChat(nk).frases;
        if (!frases[c.frase])
            throw erro("frase não existe", ERR_ARG);
        saida = { frase: c.frase, texto: frases[c.frase] };
    }
    else if (typeof c.texto === "string") {
        if (modo === "frases")
            throw erro("nesta idade o chat é só com frases prontas", ERR_PROIBIDO);
        var t = c.texto.replace(/[\u0000-\u001f]/g, " ").trim();
        if (!t || t.length > 200)
            throw erro("mensagem vazia ou longa demais", ERR_ARG);
        saida = { texto: modo === "livre" ? t : filtrar(nk, t) };
    }
    else
        throw erro("mensagem inválida", ERR_ARG);
    env.channelMessageSend.content = JSON.stringify(saida);
    return env;
};
// Venda de Rubis pela Braip (Postback).
//
// O Caddy encaminha https://<api>/braip/postback para a rota braip_postback com a http_key (a Braip não a conhece).
// Quem prova que o aviso veio da Braip é a chave do Postback (Braip: Ferramentas > Postback > Documentação), que fica na
// configuração gravada por site_braip_config. Os nomes dos campos também ficam na configuração: a Braip não publica o
// formato fora do painel, então cada aviso recebido é guardado (sem a chave e sem documento/telefone) para conferência.
//
// Quem comprou: 1) o código do jogador (o id da conta), que o jogo põe no link de compra; 2) senão, o e-mail da compra
// igual ao e-mail da conta. Sem jogador, plano desconhecido ou status que não interessa: o aviso fica guardado como
// pendente e a resposta é 200 (a Braip não fica reenviando); nada é creditado.
var COL_BRAIP = "braip";
var BRAIP_MAX_AVISOS = 40;
var BRAIP_PADRAO = {
    chave: "",
    campoChave: ["basic_authentication", "basic_authentication_key", "chave", "token"],
    campoTransacao: ["trans_key", "transaction_key", "trans_code", "transacao", "sale_key"],
    campoStatus: ["trans_status", "trans_status_code", "status", "status_venda"],
    campoEmail: ["client_email", "cliente_email", "email", "buyer_email"],
    campoCodigo: ["meta.xcod", "meta.src", "xcod", "src", "codigo", "cod"], // o site põe ?xcod=<id da conta> no link da Braip; ela devolve em meta
    campoPlano: ["plan_key", "plano_key", "product_key", "produto_key"],
    planos: {},
    doacoes: {},
    grupoLink: "",
    aprovado: ["pagamento aprovado", "aprovado", "aprovada", "paid", "approved"],
    estorno: ["estornad", "chargeback", "devolvid", "reembols", "refund"],
};
function semAcento(s) {
    var de = "áàãâäéèêëíìîïóòõôöúùûüçÁÀÃÂÄÉÈÊËÍÌÎÏÓÒÕÔÖÚÙÛÜÇ", para = "aaaaaeeeeiiiiooooouuuucAAAAAEEEEIIIIOOOOOUUUUC";
    var r = "";
    for (var i = 0; i < s.length; i++) {
        var k = de.indexOf(s.charAt(i));
        r += k >= 0 ? para.charAt(k) : s.charAt(i);
    }
    return r;
}
/** Aviso da Braip: formulário (a=1&b=2) ou JSON. Objetos dentro do JSON viram "pai.filho". */
function lerAvisoBraip(corpo) {
    var saida = {};
    var t = (corpo || "").replace(/^\s+|\s+$/g, "");
    if (t.charAt(0) === "{") {
        var j = void 0;
        try {
            j = JSON.parse(t);
        }
        catch (e) {
            throw erro("aviso da Braip ilegível", ERR_ARG);
        }
        var achatar_1 = function (o, prefixo) {
            for (var k in o) {
                if (!o.hasOwnProperty(k))
                    continue;
                var v = o[k], nome = prefixo ? prefixo + "." + k : k;
                if (v !== null && typeof v === "object")
                    achatar_1(v, nome);
                else
                    saida[nome] = v === null || v === undefined ? "" : String(v);
            }
        };
        achatar_1(j, "");
        return saida;
    }
    var partes = t.split("&");
    for (var _i = 0, partes_1 = partes; _i < partes_1.length; _i++) {
        var p = partes_1[_i];
        if (!p)
            continue;
        var i = p.indexOf("=");
        var dec = function (x) { try {
            return decodeURIComponent(x.replace(/\+/g, " "));
        }
        catch (e) {
            return x;
        } };
        var k = dec(i < 0 ? p : p.substring(0, i)), v = dec(i < 0 ? "" : p.substring(i + 1));
        saida[k] = v;
    }
    return saida;
}
function campoBraip(aviso, nomes) {
    for (var _i = 0, nomes_2 = nomes; _i < nomes_2.length; _i++) {
        var n = nomes_2[_i];
        if (aviso.hasOwnProperty(n) && aviso[n] !== "")
            return aviso[n];
    }
    return "";
}
function statusBate(status, lista) {
    var s = semAcento(status).toLowerCase().replace(/^\s+|\s+$/g, "");
    if (!s)
        return false;
    for (var _i = 0, lista_1 = lista; _i < lista_1.length; _i++) {
        var x = lista_1[_i];
        var y = semAcento(x).toLowerCase();
        if (s === y || (y.length >= 5 && s.indexOf(y) >= 0))
            return true;
    }
    return false;
}
/** "teste" = configuração separada que só os testes automáticos usam (não estraga a configuração real). */
function chaveConfigBraip(conjunto) { return conjunto === "teste" ? "config_teste" : "config"; }
function lerConfigBraip(nk, conjunto) {
    var r = nk.storageRead([{ collection: COL_BRAIP, key: chaveConfigBraip(conjunto), userId: SISTEMA }]);
    var c = copia(BRAIP_PADRAO);
    if (r.length) {
        var v = r[0].value;
        for (var k in c)
            if (c.hasOwnProperty(k) && v.hasOwnProperty(k))
                c[k] = v[k];
    }
    return c;
}
/** O que fica guardado do aviso: sem a chave da Braip e sem documento/telefone do comprador. */
function avisoParaGuardar(aviso, cfg) {
    var g = {};
    for (var k in aviso) {
        if (!aviso.hasOwnProperty(k))
            continue;
        if (cfg.campoChave.indexOf(k) >= 0) {
            g[k] = "(chave)";
            continue;
        }
        if (/cpf|cnpj|document|doc_|telefone|phone|celular|cel_|address|endereco|cep|zip/i.test(k)) {
            g[k] = "(oculto)";
            continue;
        }
        g[k] = aviso[k].length > 300 ? aviso[k].substring(0, 300) : aviso[k];
    }
    return g;
}
function guardarAvisoBraip(nk, registro) {
    var chave = "aviso:" + Date.now() + ":" + nk.uuidv4().substring(0, 8);
    nk.storageWrite([{ collection: COL_BRAIP, key: chave, userId: SISTEMA, value: registro, permissionRead: 0, permissionWrite: 0 }]);
    var lista = (nk.storageList(SISTEMA, COL_BRAIP, 100).objects || []).filter(function (o) { return o.key.indexOf("aviso:") === 0; });
    if (lista.length > BRAIP_MAX_AVISOS) {
        lista.sort(function (a, b) { return a.key < b.key ? -1 : 1; });
        var apagar = lista.slice(0, lista.length - BRAIP_MAX_AVISOS).map(function (o) { return { collection: COL_BRAIP, key: o.key, userId: SISTEMA }; });
        nk.storageDelete(apagar);
    }
}
/** Jogador da compra: código do link (id da conta) ou, sem código, o e-mail da conta. */
function jogadorDaCompra(nk, codigo, email) {
    var c = (codigo || "").toLowerCase().replace(/^\s+|\s+$/g, "");
    if (/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(c)) {
        try {
            nk.accountGetId(c);
            return c;
        }
        catch (e) { /* código de conta que não existe: tenta o e-mail */ }
    }
    var e = (email || "").toLowerCase().replace(/^\s+|\s+$/g, "");
    if (!e || e.indexOf("@") < 1)
        return "";
    var linhas = nk.sqlQuery("SELECT id FROM users WHERE lower(email) = $1 LIMIT 2", [e]);
    return linhas.length === 1 ? String(linhas[0].id) : "";
}
/** A Braip avisa uma venda (aprovada, estornada, chargeback...). */
var rpcBraipPostback = function (ctx, logger, nk, payload) {
    if (ctx.userId)
        throw erro("só a Braip pode chamar", ERR_PROIBIDO);
    var conjunto = ctx.queryParams && ctx.queryParams["conjunto"] && ctx.queryParams["conjunto"][0] === "teste" ? "teste" : "";
    var cfg = lerConfigBraip(nk, conjunto);
    var aviso = lerAvisoBraip(payload);
    var reg = { quando: Date.now(), conjunto: conjunto, aviso: avisoParaGuardar(aviso, cfg), resultado: "" };
    var responder = function (resultado, extra) {
        reg.resultado = resultado;
        if (extra)
            for (var k in extra)
                if (extra.hasOwnProperty(k))
                    reg[k] = extra[k];
        guardarAvisoBraip(nk, reg);
        logger.info("braip: %s", resultado);
        return ok({ recebido: true, resultado: resultado });
    };
    if (!cfg.chave || cfg.chave.length < 8)
        return responder("guardado: Braip ainda não configurada");
    var chave = campoBraip(aviso, cfg.campoChave);
    if (!chave || !igualSeguro(chave, cfg.chave)) {
        reg.resultado = "recusado: chave errada";
        guardarAvisoBraip(nk, reg);
        throw erro("chave do postback inválida", ERR_PROIBIDO);
    }
    var venda = campoBraip(aviso, cfg.campoTransacao);
    var status = campoBraip(aviso, cfg.campoStatus);
    if (!venda)
        return responder("pendente: aviso sem id da venda");
    var aprovado = statusBate(status, cfg.aprovado), estorno = statusBate(status, cfg.estorno);
    if (!aprovado && !estorno)
        return responder("ignorado: status \"" + status + "\" não credita nem estorna", { venda: venda });
    var userId = jogadorDaCompra(nk, campoBraip(aviso, cfg.campoCodigo), campoBraip(aviso, cfg.campoEmail));
    if (!userId)
        return responder("pendente: não achei a conta do comprador (código ou e-mail)", { venda: venda });
    var pagamentoId = "braip:" + venda;
    var plano = campoBraip(aviso, cfg.campoPlano);
    var valorDoacao = cfg.doacoes.hasOwnProperty(plano) ? cfg.doacoes[plano] : 0;
    if (estorno && desfazerDoacao(nk, userId, venda))
        return responder("estornado: doação de fundador", { venda: venda, userId: userId });
    if (!estorno && valorDoacao > 0) {
        var f = registrarDoacao(nk, userId, venda, valorDoacao);
        return responder(f.nova ? "doação registrada: apoiador nível " + f.nivel : "repetido: doação já registrada", { venda: venda, userId: userId, reais: valorDoacao, total: f.total });
    }
    if (estorno) {
        try {
            var r_1 = estornarPagamento(nk, logger, userId, pagamentoId);
            return responder("estornado", { venda: venda, userId: userId, detalhe: r_1 });
        }
        catch (e) {
            return responder("ignorado: estorno de venda que não foi creditada", { venda: venda, userId: userId });
        }
    }
    var pacote = cfg.planos[plano];
    if (!pacote)
        return responder("pendente: plano \"" + plano + "\" sem pacote na configuração", { venda: venda, userId: userId });
    var r = creditarPacote(nk, logger, userId, pagamentoId, pacote);
    return responder(r.creditado ? "creditado" : "repetido: já tinha creditado", { venda: venda, userId: userId, pacote: pacote, detalhe: r });
};
/** Grava a configuração da Braip (chave, planos, nomes dos campos). Só do PC do Eduardo, com o segredo do site. */
var rpcSiteBraipConfig = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    var atual = lerConfigBraip(nk, p.conjunto);
    var novo = p.config || {};
    var _loop_2 = function (k) {
        if (!atual.hasOwnProperty(k) || !novo.hasOwnProperty(k))
            return "continue";
        var v = novo[k];
        if (k === "chave") {
            if (typeof v !== "string" || v.length > 200)
                throw erro("chave inválida", ERR_ARG);
        }
        else if (k === "grupoLink") {
            if (typeof v !== "string" || (v !== "" && !/^https:\/\/chat\.whatsapp\.com\/[A-Za-z0-9]+$/.test(v)))
                throw erro("grupoLink tem de ser um convite https://chat.whatsapp.com/...", ERR_ARG);
        }
        else if (k === "doacoes") {
            if (!v || typeof v !== "object" || Array.isArray(v))
                throw erro("doacoes inválidas", ERR_ARG);
            for (var pl in v)
                if (v.hasOwnProperty(pl) && (typeof v[pl] !== "number" || v[pl] < 1 || v[pl] > 10000))
                    throw erro("doação do plano " + pl + " tem de ser um valor em reais", ERR_ARG);
        }
        else if (k === "planos") {
            if (!v || typeof v !== "object" || Array.isArray(v))
                throw erro("planos inválidos", ERR_ARG);
            var _loop_3 = function (pl) {
                if (v.hasOwnProperty(pl) && !CONFIG.pacotesRubi.some(function (x) { return x.id === v[pl]; }))
                    throw erro("pacote " + v[pl] + " não existe", ERR_ARG);
            };
            for (var pl in v) {
                _loop_3(pl);
            }
        }
        else if (!Array.isArray(v) || v.some(function (x) { return typeof x !== "string"; }))
            throw erro(k + " tem de ser lista de textos", ERR_ARG);
        atual[k] = v;
    };
    for (var k in atual) {
        _loop_2(k);
    }
    nk.storageWrite([{ collection: COL_BRAIP, key: chaveConfigBraip(p.conjunto), userId: SISTEMA, value: atual, permissionRead: 0, permissionWrite: 0 }]);
    var mostrar = copia(atual);
    mostrar.chave = atual.chave ? "(gravada, " + atual.chave.length + " caracteres)" : "";
    return ok({ config: mostrar });
};
/** Últimos avisos da Braip, para conferir o formato e os pendentes. */
var rpcSiteBraipAvisos = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    var lista = (nk.storageList(SISTEMA, COL_BRAIP, 100).objects || []).filter(function (o) { return o.key.indexOf("aviso:") === 0; });
    lista.sort(function (a, b) { return a.key < b.key ? 1 : -1; });
    var quais = lista.map(function (o) { return o.value; }).filter(function (v) { return p.conjunto === "teste" ? v.conjunto === "teste" : v.conjunto !== "teste"; });
    return ok({ avisos: quais, config: (function () { var c = lerConfigBraip(nk, p.conjunto); c.chave = c.chave ? "(gravada)" : ""; return c; })() });
};
// Fundadores: doações do pré-lançamento pela Braip (Eduardo, 06/12/2026).
//
// Cada doação aprovada (braip.ts, planos em ConfigBraip.doacoes) soma no registro da conta. O nível sai da soma
// (CONFIG.fundadorNiveis): desde 06/12/2026 APOIADOR: nível 1 (R$ 10+) = selo Pipa Apoiadora + grupo no WhatsApp + sorteio do beta;
// nível 2 (R$ 200+) = tudo isso + chave do beta garantida (beta: true, sem sorteio).
// Estorno/chargeback tira aquela doação e o nível é recalculado.
// O registro é de leitura pública (o jogo mostra o selo e o título de qualquer jogador); só o servidor grava.
var COL_FUNDADOR = "fundador";
var CHAVE_FUNDADOR = "estado";
/** Nível pela soma em reais (0 = ainda não é fundador). */
function nivelFundador(totalReais) {
    var melhor = { nivel: 0, selo: false, titulo: false, grupo: false, beta: false };
    for (var _i = 0, _a = CONFIG.fundadorNiveis; _i < _a.length; _i++) {
        var n = _a[_i];
        if (totalReais >= n.minimoReais && n.nivel > melhor.nivel)
            melhor = { nivel: n.nivel, selo: n.selo, titulo: n.titulo, grupo: n.grupo, beta: n.beta };
    }
    return melhor;
}
function lerFundador(nk, userId) {
    var r = nk.storageRead([{ collection: COL_FUNDADOR, key: CHAVE_FUNDADOR, userId: userId }]);
    var vazio = { doacoes: {}, total: 0, nivel: 0, selo: false, titulo: false, grupo: false, beta: false, desde: 0, atualizado: 0 };
    if (!r.length)
        return { f: vazio, versao: "*" };
    var v = r[0].value;
    var f = copia(vazio);
    for (var k in f)
        if (f.hasOwnProperty(k) && v.hasOwnProperty(k))
            f[k] = v[k];
    return { f: f, versao: r[0].version };
}
function gravarFundador(nk, userId, f, versao) {
    var total = 0;
    for (var k in f.doacoes)
        if (f.doacoes.hasOwnProperty(k))
            total += f.doacoes[k];
    f.total = Math.round(total * 100) / 100;
    var n = nivelFundador(f.total);
    f.nivel = n.nivel;
    f.selo = n.selo;
    f.titulo = n.titulo;
    f.grupo = n.grupo;
    f.beta = n.beta;
    f.atualizado = Date.now();
    nk.storageWrite([{ collection: COL_FUNDADOR, key: CHAVE_FUNDADOR, userId: userId, value: f, version: versao, permissionRead: 2, permissionWrite: 0 }]);
}
/** Soma uma doação aprovada (a mesma venda duas vezes não soma de novo). */
function registrarDoacao(nk, userId, venda, reais) {
    for (var tentativa = 0; tentativa < 3; tentativa++) {
        var l = lerFundador(nk, userId);
        if (l.f.doacoes.hasOwnProperty(venda))
            return { nova: false, total: l.f.total, nivel: l.f.nivel };
        l.f.doacoes[venda] = reais;
        if (!l.f.desde)
            l.f.desde = Date.now();
        try {
            gravarFundador(nk, userId, l.f, l.versao);
            return { nova: true, total: l.f.total, nivel: l.f.nivel };
        }
        catch (e) { /* outra gravação no meio: lê de novo */ }
    }
    throw erro("não deu para gravar a doação", ERR_INTERNO);
}
/** Tira uma doação estornada. false = essa venda não era doação desta conta. */
function desfazerDoacao(nk, userId, venda) {
    for (var tentativa = 0; tentativa < 3; tentativa++) {
        var l = lerFundador(nk, userId);
        if (!l.f.doacoes.hasOwnProperty(venda))
            return false;
        delete l.f.doacoes[venda];
        try {
            gravarFundador(nk, userId, l.f, l.versao);
            return true;
        }
        catch (e) { /* outra gravação no meio: lê de novo */ }
    }
    throw erro("não deu para desfazer a doação", ERR_INTERNO);
}
/** O que o site mostra em "Minha conta". */
function fundadorParaSite(nk, userId) {
    var f = lerFundador(nk, userId).f;
    var link = f.grupo ? lerConfigBraip(nk, "").grupoLink : "";
    return { nivel: f.nivel, total: f.total, selo: f.selo, titulo: f.titulo, grupo: f.grupo, beta: f.beta, grupo_link: link };
}
/** Lista dos fundadores (para chamar no grupo e liberar o beta no lançamento). Só do PC do Eduardo. */
var rpcSiteBraipFundadores = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    // campos do JSON lidos no SQL (o runtime devolve a coluna jsonb inteira como bytes)
    var linhas = nk.sqlQuery("SELECT s.user_id, s.value->>'nivel' AS nivel, s.value->>'total' AS total, s.value->>'grupo' AS grupo, s.value->>'beta' AS beta, " +
        "a.value->>'telefoneWhatsApp' AS telefone, a.value->>'conviteWhatsapp' AS convite_whatsapp, " +
        "u.email, u.display_name, u.username FROM storage s JOIN users u ON u.id = s.user_id " +
        "LEFT JOIN storage a ON a.user_id = s.user_id AND a.collection = $3 AND a.key = $4 " +
        "WHERE s.collection = $1 AND s.key = $2 ORDER BY s.update_time DESC LIMIT 1000", [COL_FUNDADOR, CHAVE_FUNDADOR, "beta_acesso", "estado"]);
    var lista = linhas.map(function (l) {
        return { userId: String(l.user_id), email: l.email || "", apelido: l.display_name || l.username || "", nivel: Number(l.nivel) || 0, total: Number(l.total) || 0, grupo: l.grupo === "true", beta: l.beta === "true", telefone: l.telefone || "", conviteWhatsapp: l.convite_whatsapp === "true" };
    }).filter(function (x) { return x.nivel > 0; });
    return ok({ fundadores: lista });
};
// Contador público de contas do site (seção "A TURMA NÃO PARA DE CRESCER", pipa-verso.com).
// POST /publico/contas (Caddy põe a http_key) -> { total, hoje, h24, serie: [{ dia: "AAAA-MM-DD", total }] }.
// Conta = usuário com e-mail (contas criadas pelo site, launcher ou Google); o usuário de sistema, contas sem e-mail
// (servidores da cidade) e contas de teste (@teste.pv, @exemplo.com) ficam de fora. "hoje" é o dia de Brasília. A série é o total acumulado no fim de cada um
// dos últimos CONTAGEM_DIAS dias, para o gráfico. Resultado guardado por CONTAGEM_CACHE_S segundos.
var CONTAGEM_DIAS = 30;
var CONTAGEM_CACHE_S = 60;
// contas dos testes automáticos (@teste.pv) e de exemplo não contam: o número do site é de gente de verdade
var CONTAGEM_FILTRO = "email IS NOT NULL AND email <> '' AND id <> '00000000-0000-0000-0000-000000000000' " +
    "AND lower(email) NOT LIKE '%@teste.pv' AND lower(email) NOT LIKE '%@exemplo.com' AND lower(email) NOT LIKE '%@example.com'";
/** Monta a contagem a partir das linhas do banco (separado para teste). */
function montarContagem(total, hoje, h24, antes, porDia, hojeIso) {
    var mapa = {};
    porDia.forEach(function (l) { mapa[l.dia] = l.n; });
    var serie = [];
    var base = Date.parse(hojeIso + "T12:00:00Z");
    var acumulado = antes;
    for (var i = CONTAGEM_DIAS - 1; i >= 0; i--) {
        var dia = new Date(base - i * 86400000).toISOString().slice(0, 10);
        acumulado += mapa[dia] || 0;
        serie.push({ dia: dia, total: acumulado });
    }
    return { total: total, hoje: hoje, h24: h24, serie: serie };
}
function rpcPublicoContas(ctx, logger, nk, payload) {
    var agora = Math.floor(Date.now() / 1000);
    try {
        var c = nk.storageRead([{ collection: "site", key: "contagem_contas", userId: "00000000-0000-0000-0000-000000000000" }]);
        if (c.length && c[0].value.em > agora - CONTAGEM_CACHE_S)
            return JSON.stringify(c[0].value.dados);
    }
    catch (e) { /* sem cache: conta de novo */ }
    var tz = "America/Sao_Paulo";
    var r = nk.sqlQuery("SELECT count(*) AS total, " +
        "count(*) FILTER (WHERE (create_time AT TIME ZONE '" + tz + "')::date = (now() AT TIME ZONE '" + tz + "')::date) AS hoje, " +
        "count(*) FILTER (WHERE create_time > now() - interval '24 hours') AS h24, " +
        "count(*) FILTER (WHERE (create_time AT TIME ZONE '" + tz + "')::date <= (now() AT TIME ZONE '" + tz + "')::date - " + CONTAGEM_DIAS + ") AS antes, " +
        "to_char((now() AT TIME ZONE '" + tz + "')::date, 'YYYY-MM-DD') AS hoje_iso " +
        "FROM users WHERE " + CONTAGEM_FILTRO, []);
    var dias = nk.sqlQuery("SELECT to_char((create_time AT TIME ZONE '" + tz + "')::date, 'YYYY-MM-DD') AS dia, count(*) AS n FROM users " +
        "WHERE " + CONTAGEM_FILTRO + " AND (create_time AT TIME ZONE '" + tz + "')::date > (now() AT TIME ZONE '" + tz + "')::date - " + CONTAGEM_DIAS + " GROUP BY 1", []);
    var l = r[0] || {};
    var dados = montarContagem(Number(l.total) || 0, Number(l.hoje) || 0, Number(l.h24) || 0, Number(l.antes) || 0, dias.map(function (d) { return { dia: String(d.dia), n: Number(d.n) || 0 }; }), String(l.hoje_iso || new Date().toISOString().slice(0, 10)));
    try {
        nk.storageWrite([{ collection: "site", key: "contagem_contas", userId: "00000000-0000-0000-0000-000000000000",
                value: { em: agora, dados: dados }, permissionRead: 0, permissionWrite: 0 }]);
    }
    catch (e) {
        logger.warn("contagem: cache não gravou: %s", String(e));
    }
    return JSON.stringify(dados);
}
// Link pré-assinado (S3 Signature Version 4) para baixar o instalador do Cloudflare R2, que fala a mesma API do S3.
//
// O nk.hmacSha256Hash só aceita a chave como TEXTO (UTF-8): bytes acima de 127 viram 2 bytes e o resultado sai errado
// (conferido no Nakama 3.41 com o caso 2 da RFC 4231), e o nk.binaryToString recusa bytes que não são UTF-8.
// Na SigV4 a chave do 1º HMAC é texto ("AWS4" + segredo) e as outras 3 são bytes soltos. Por isso:
//   - nk.hmacSha256Hash faz o 1º HMAC (chave de texto) e nk.sha256Hash o resumo do pedido (texto);
//   - os HMAC com chave em bytes usam o SHA-256 em JavaScript puro daqui (sha256Bytes), conferido contra o nk.
// O conjunto é conferido contra o exemplo de URL pré-assinada da documentação da AWS (vetorAwsSigV4, rota teste_beta).
var K_SHA256 = [
    0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
    0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
    0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
    0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
    0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
    0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
    0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
    0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2,
];
function rotDir(x, n) {
    return (x >>> n) | (x << (32 - n));
}
/** SHA-256 de uma lista de bytes (0..255). */
function sha256Bytes(m) {
    var h = [0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19];
    var d = m.slice();
    var bits = m.length * 8;
    d.push(0x80);
    while (d.length % 64 !== 56)
        d.push(0);
    var alto = Math.floor(bits / 0x100000000), baixo = bits >>> 0;
    d.push((alto >>> 24) & 255, (alto >>> 16) & 255, (alto >>> 8) & 255, alto & 255, (baixo >>> 24) & 255, (baixo >>> 16) & 255, (baixo >>> 8) & 255, baixo & 255);
    var w = [];
    for (var i = 0; i < d.length; i += 64) {
        for (var t = 0; t < 16; t++)
            w[t] = (d[i + 4 * t] << 24) | (d[i + 4 * t + 1] << 16) | (d[i + 4 * t + 2] << 8) | d[i + 4 * t + 3];
        for (var t = 16; t < 64; t++) {
            var x = w[t - 15], y = w[t - 2];
            var s0 = rotDir(x, 7) ^ rotDir(x, 18) ^ (x >>> 3);
            var s1 = rotDir(y, 17) ^ rotDir(y, 19) ^ (y >>> 10);
            w[t] = (w[t - 16] + s0 + w[t - 7] + s1) | 0;
        }
        var a = h[0], b = h[1], c = h[2], e = h[4], f = h[5], g = h[6], hh = h[7], dd = h[3];
        for (var t = 0; t < 64; t++) {
            var S1 = rotDir(e, 6) ^ rotDir(e, 11) ^ rotDir(e, 25);
            var ch = (e & f) ^ (~e & g);
            var t1 = (hh + S1 + ch + K_SHA256[t] + w[t]) | 0;
            var S0 = rotDir(a, 2) ^ rotDir(a, 13) ^ rotDir(a, 22);
            var maj = (a & b) ^ (a & c) ^ (b & c);
            var t2 = (S0 + maj) | 0;
            hh = g;
            g = f;
            f = e;
            e = (dd + t1) | 0;
            dd = c;
            c = b;
            b = a;
            a = (t1 + t2) | 0;
        }
        h[0] = (h[0] + a) | 0;
        h[1] = (h[1] + b) | 0;
        h[2] = (h[2] + c) | 0;
        h[3] = (h[3] + dd) | 0;
        h[4] = (h[4] + e) | 0;
        h[5] = (h[5] + f) | 0;
        h[6] = (h[6] + g) | 0;
        h[7] = (h[7] + hh) | 0;
    }
    var saida = [];
    for (var i = 0; i < 8; i++)
        saida.push((h[i] >>> 24) & 255, (h[i] >>> 16) & 255, (h[i] >>> 8) & 255, h[i] & 255);
    return saida;
}
/** HMAC-SHA256 com chave e mensagem em bytes (RFC 2104). */
function hmacBytes(chave, msg) {
    var k = chave.length > 64 ? sha256Bytes(chave) : chave.slice();
    while (k.length < 64)
        k.push(0);
    var dentro = [], fora = [];
    for (var i = 0; i < 64; i++) {
        dentro.push(k[i] ^ 0x36);
        fora.push(k[i] ^ 0x5c);
    }
    return sha256Bytes(fora.concat(sha256Bytes(dentro.concat(msg))));
}
/** Texto em bytes UTF-8. */
function utf8Bytes(s) {
    var b = [];
    for (var i = 0; i < s.length; i++) {
        var c = s.charCodeAt(i);
        if (c >= 0xd800 && c <= 0xdbff && i + 1 < s.length) {
            var c2 = s.charCodeAt(i + 1);
            if (c2 >= 0xdc00 && c2 <= 0xdfff) {
                c = 0x10000 + ((c - 0xd800) << 10) + (c2 - 0xdc00);
                i++;
            }
        }
        if (c < 0x80)
            b.push(c);
        else if (c < 0x800)
            b.push(0xc0 | (c >> 6), 0x80 | (c & 63));
        else if (c < 0x10000)
            b.push(0xe0 | (c >> 12), 0x80 | ((c >> 6) & 63), 0x80 | (c & 63));
        else
            b.push(0xf0 | (c >> 18), 0x80 | ((c >> 12) & 63), 0x80 | ((c >> 6) & 63), 0x80 | (c & 63));
    }
    return b;
}
function hexDeBytes(b) {
    var s = "";
    for (var i = 0; i < b.length; i++)
        s += (b[i] < 16 ? "0" : "") + b[i].toString(16);
    return s;
}
function bytesDeBuffer(ab) {
    var u = new Uint8Array(ab), b = [];
    for (var i = 0; i < u.length; i++)
        b.push(u[i]);
    return b;
}
/** Codificação de URI da AWS (RFC 3986): só A-Z a-z 0-9 - _ . ~ ficam como estão; "/" fica no caminho. */
function codificarAws(s, manterBarra) {
    var b = utf8Bytes(s);
    var r = "";
    for (var i = 0; i < b.length; i++) {
        var c = b[i];
        var ch = String.fromCharCode(c);
        if ((c >= 0x41 && c <= 0x5a) || (c >= 0x61 && c <= 0x7a) || (c >= 0x30 && c <= 0x39) || ch === "-" || ch === "_" || ch === "." || ch === "~" || (manterBarra && ch === "/"))
            r += ch;
        else
            r += "%" + (c < 16 ? "0" : "") + c.toString(16).toUpperCase();
    }
    return r;
}
/** "20130524T000000Z" */
function dataAmz(ms) {
    var d = new Date(ms);
    var p = function (n) { return (n < 10 ? "0" : "") + n; };
    return d.getUTCFullYear() + p(d.getUTCMonth() + 1) + p(d.getUTCDate()) + "T" + p(d.getUTCHours()) + p(d.getUTCMinutes()) + p(d.getUTCSeconds()) + "Z";
}
/** URL GET pré-assinada (query string), só com o cabeçalho host assinado e corpo UNSIGNED-PAYLOAD. */
function urlPreAssinada(nk, p) {
    var amz = dataAmz(p.agoraMs), dia = amz.substring(0, 8);
    var escopo = dia + "/" + p.regiao + "/s3/aws4_request";
    var params = [
        ["X-Amz-Algorithm", "AWS4-HMAC-SHA256"],
        ["X-Amz-Credential", p.chaveId + "/" + escopo],
        ["X-Amz-Date", amz],
        ["X-Amz-Expires", String(p.expiraS)],
        ["X-Amz-SignedHeaders", "host"],
    ];
    params.sort(function (x, y) { return x[0] < y[0] ? -1 : x[0] > y[0] ? 1 : 0; });
    var query = params.map(function (kv) { return codificarAws(kv[0], false) + "=" + codificarAws(kv[1], false); }).join("&");
    var caminho = codificarAws(p.caminho, true);
    var canonico = "GET\n" + caminho + "\n" + query + "\nhost:" + p.host + "\n\nhost\nUNSIGNED-PAYLOAD";
    var paraAssinar = "AWS4-HMAC-SHA256\n" + amz + "\n" + escopo + "\n" + nk.sha256Hash(canonico);
    var kData = bytesDeBuffer(nk.hmacSha256Hash(dia, "AWS4" + p.segredo));
    var kRegiao = hmacBytes(kData, utf8Bytes(p.regiao));
    var kServico = hmacBytes(kRegiao, utf8Bytes("s3"));
    var kAssinar = hmacBytes(kServico, utf8Bytes("aws4_request"));
    var assinatura = hexDeBytes(hmacBytes(kAssinar, utf8Bytes(paraAssinar)));
    return "https://" + p.host + caminho + "?" + query + "&X-Amz-Signature=" + assinatura;
}
/**
 * Exemplo de URL pré-assinada da documentação da AWS ("Authenticating Requests: Using Query Parameters", S3):
 * GET /test.txt no examplebucket, 24/05/2013 00:00:00 UTC, 86400 s. Assinatura publicada:
 * aeeed9bbccd4d02ee5c0109b86d86835f995330da4c265957d157751f604d404
 * Confere também o SHA-256/HMAC em JavaScript contra o nk (mesmo texto, chave de texto) e a RFC 4231 caso 2 (chave em bytes).
 */
function vetorAwsSigV4(nk) {
    var url = urlPreAssinada(nk, {
        chaveId: "AKIAIOSFODNN7EXAMPLE", segredo: "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY", regiao: "us-east-1",
        host: "examplebucket.s3.amazonaws.com", caminho: "/test.txt", agoraMs: Date.UTC(2013, 4, 24, 0, 0, 0), expiraS: 86400,
    });
    var assinatura = (/X-Amz-Signature=([0-9a-f]{64})$/.exec(url) || ["", ""])[1];
    var esperado = "aeeed9bbccd4d02ee5c0109b86d86835f995330da4c265957d157751f604d404";
    var jsIgualNk = hexDeBytes(sha256Bytes(utf8Bytes("Pipa Verso ação"))) === nk.sha256Hash("Pipa Verso ação")
        && hexDeBytes(hmacBytes(utf8Bytes("chave-texto"), utf8Bytes("mensagem"))) === nk.base16Encode(nk.hmacSha256Hash("mensagem", "chave-texto")).toLowerCase();
    var k2 = [], d2 = [];
    for (var i = 0; i < 20; i++)
        k2.push(0xaa);
    for (var i = 0; i < 50; i++)
        d2.push(0xdd);
    var rfc4231 = hexDeBytes(hmacBytes(k2, d2)) === "773ea91e36800e46854db8ebd09181a72959098b3ef8c122d9635514ced565fe";
    return { url: url, assinatura: assinatura, esperado: esperado, confere: assinatura === esperado && jsIgualNk && rfc4231, jsIgualNk: jsIgualNk, rfc4231: rfc4231 };
}
// Beta fechado: cadastro pelo site, e-mail confirmado, código do beta, link do instalador, bilhete do launcher e a
// TRAVA GERAL (travaBeta, chamada por exigirJogador em util.ts: toda rota do jogo e o chat passam por ela).
// Contrato com o site e o launcher: tools/online/CONTRATO_BETA.md (nomes, formatos e erros).
//
// Erros destas rotas: o Nakama devolve o envelope dele {"code":N,"message":"..."} com o HTTP do código gRPC;
// aqui o "message" é sempre um JSON em texto {"erro":"<slug>","mensagem":"<texto para o jogador>"} e o HTTP é
// 400 (INVALID_ARGUMENT), 403 (PERMISSION_DENIED) ou 429 (RESOURCE_EXHAUSTED).
var COL_ACESSO = "beta_acesso"; // da conta, chave "estado": e-mail confirmado, beta, revogada (só o servidor lê)
var COL_APELIDOS = "beta_apelidos"; // do sistema: apelidos usados, mesmo depois que a conta for apagada
var COL_COD_EMAIL = "beta_email"; // da conta, chave "confirmar" | "senha": código de 6 números e limites de envio
var COL_TENTATIVAS = "beta_tentativas"; // da conta, chave "codigo": chutes errados de código do beta na última hora
var COL_CODIGOS = "beta_codigos"; // do sistema, chave = HMAC do código (o código em claro nunca é guardado)
var COL_BETA = "beta_config"; // do sistema, chave "estado": beta aberto/fechado e versão mínima do jogo
var COL_BILHETES = "beta_bilhetes"; // do sistema, chave = id da conta: o bilhete vivo do launcher (1 por conta)
var COL_TESTE = "teste"; // só no teste local (TESTE_RELOGIO=1)
var BETA = {
    /** Idade mínima do beta se IDADE_MINIMA_BETA estiver vazia (decisão do Eduardo ainda pendente; recomendação: 18). */
    idadeMinimaPadrao: 18,
    senhaMin: 8,
    senhaMaxBytes: 72, // limite do bcrypt que o Nakama usa
    codigoEmailMinutos: 30,
    tentativasEmail: 5,
    intervaloEnvioS: 60, // reenviar: no máximo 1 por minuto...
    enviosPorDia: 5, // ...e 5 por dia (o do cadastro conta)
    tentativasBetaHora: 5,
    bilheteS: 60,
    downloadS: 900, // link do instalador: 15 min
    /** 31 letras e números, sem 0, O, 1, I e L. */
    alfabeto: "23456789ABCDEFGHJKMNPQRSTUVWXYZ",
};
// ---------------------------------------------------------------- erros e pedidos
/** Erro no formato do contrato do beta. http: 400, 403 ou 429. */
function falha(slug, mensagem, http) {
    var codigo = http === 429 ? 8 : http === 403 ? 7 : 3; // RESOURCE_EXHAUSTED, PERMISSION_DENIED, INVALID_ARGUMENT
    return { message: JSON.stringify({ erro: slug, mensagem: mensagem }), code: codigo };
}
function pedidoBeta(payload) {
    if (!payload)
        return {};
    try {
        var v = JSON.parse(payload);
        if (v === null || typeof v !== "object" || Array.isArray(v))
            throw 0;
        return v;
    }
    catch (e) {
        throw falha("pedido_invalido", "Pedido inválido.", 400);
    }
}
/** Rotas públicas (site/launcher sem sessão, pelo Caddy com a http_key): nunca com sessão de jogador. */
function exigirPublico(ctx) {
    if (ctx.userId)
        throw falha("rota_publica", "Esta rota não usa sessão.", 403);
}
function segredoSite(ctx) {
    var s = ctx.env["SEGREDO_SITE"] || "";
    if (s.length < 24)
        throw falha("servidor_sem_config", "O servidor não está configurado. Tente mais tarde.", 400);
    return s;
}
function modoTeste(ctx) {
    return ctx.env["TESTE_RELOGIO"] === "1";
}
/** Agora em ms. No teste local o relógio pode ser adiantado (rota teste_beta); em produção é sempre o de verdade. */
function agoraMs(ctx, nk) {
    if (!modoTeste(ctx))
        return Date.now();
    var r = nk.storageRead([{ collection: COL_TESTE, key: "deslocamento", userId: SISTEMA }]);
    return Date.now() + (r.length && typeof r[0].value.ms === "number" ? r[0].value.ms : 0);
}
/** Bytes aleatórios (SHA-256 de UUIDs v4 do Nakama, que vêm do gerador seguro do Go). */
function bytesAleatorios(nk, n) {
    var b = [];
    while (b.length < n) {
        var h = nk.sha256Hash(nk.uuidv4() + nk.uuidv4());
        for (var i = 0; i < 64 && b.length < n; i += 2)
            b.push(parseInt(h.substr(i, 2), 16));
    }
    return b;
}
function codigoSeisNumeros(nk) {
    for (;;) {
        var b = bytesAleatorios(nk, 4);
        var v = ((b[0] << 24) >>> 0) + (b[1] << 16) + (b[2] << 8) + b[3];
        if (v >= 4294000000)
            continue; // sem viés: 4294000000 é múltiplo de 1.000.000
        var s = String(v % 1000000);
        return "000000".substring(s.length) + s;
    }
}
/** PV-XXXX-XXXX com o alfabeto de 31 (sorteio sem viés: byte < 248 = 31 × 8). */
function codigoBetaNovo(nk) {
    var s = "";
    while (s.length < 8) {
        var b = bytesAleatorios(nk, 16);
        for (var i = 0; i < b.length && s.length < 8; i++)
            if (b[i] < 248)
                s += BETA.alfabeto.charAt(b[i] % 31);
    }
    return "PV-" + s.substring(0, 4) + "-" + s.substring(4);
}
/** Aceita "pv-7kqm-h4tz", "PV7KQMH4TZ", "7KQM H4TZ"...; devolve "PV-7KQM-H4TZ" ou "" se não for um código possível. */
function normalizarCodigoBeta(v) {
    if (typeof v !== "string" || v.length > 40)
        return "";
    var s = v.toUpperCase().replace(/[\s\-_.]/g, "");
    if (s.length === 10 && s.substring(0, 2) === "PV")
        s = s.substring(2);
    if (s.length !== 8)
        return "";
    for (var i = 0; i < 8; i++)
        if (BETA.alfabeto.indexOf(s.charAt(i)) < 0)
            return "";
    return "PV-" + s.substring(0, 4) + "-" + s.substring(4);
}
/** Chave do código no banco: HMAC com o segredo do servidor (nem quem ler o banco descobre os códigos). */
function chaveCodigoBeta(ctx, nk, codigo) {
    return nk.base16Encode(nk.hmacSha256Hash("beta|" + codigo, segredoSite(ctx))).toLowerCase();
}
function emailDe(v) {
    var e = typeof v === "string" ? v.replace(/^\s+|\s+$/g, "").toLowerCase() : "";
    // o Nakama exige 10 a 255 caracteres no e-mail
    if (e.length < 10 || e.length > 255 || !/^[^\s@<>"',;]+@[^\s@<>"',;]+\.[^\s@<>"',;]+$/.test(e))
        throw falha("email_invalido", "E-mail inválido.", 400);
    return e;
}
function telefoneBrasileiro(v, obrigatorio) {
    if (v === undefined || v === null || v === "") {
        if (obrigatorio)
            throw falha("telefone_obrigatorio", "Informe um celular com DDD para concluir a doação.", 400);
        return "";
    }
    if (typeof v !== "string" || v.length > 32)
        throw falha("telefone_invalido", "Informe um celular brasileiro válido com DDD.", 400);
    var digitos = v.replace(/\D/g, "");
    if (digitos.substring(0, 2) === "55" && digitos.length >= 12)
        digitos = digitos.substring(2);
    if (!/^\d{10,11}$/.test(digitos) || /^(\d)\1+$/.test(digitos))
        throw falha("telefone_invalido", "Informe um celular brasileiro válido com DDD.", 400);
    return "+55" + digitos;
}
function senhaDe(v, nome) {
    if (typeof v !== "string" || v.length < BETA.senhaMin)
        throw falha("senha_curta", "A " + nome + " precisa ter pelo menos " + BETA.senhaMin + " caracteres.", 400);
    if (utf8Bytes(v).length > BETA.senhaMaxBytes)
        throw falha("senha_longa", "A " + nome + " pode ter no máximo " + BETA.senhaMaxBytes + " caracteres.", 400);
    return v;
}
function contaPorEmail(nk, email) {
    var linhas = nk.sqlQuery("SELECT id FROM users WHERE email = $1 LIMIT 1", [email]);
    return linhas.length ? String(linhas[0].id) : "";
}
function chaveApelido(nk, apelido) {
    return "nome_" + nk.sha256Hash(apelido.replace(/^\s+|\s+$/g, "").toLowerCase()).toLowerCase();
}
function contaPorApelido(nk, apelido) {
    var linhas = nk.sqlQuery("SELECT id::text AS id FROM users WHERE lower(COALESCE(NULLIF(btrim(display_name), ''), username)) = lower(btrim($1)) LIMIT 1", [apelido]);
    return linhas.length ? String(linhas[0].id) : "";
}
function existeOutraContaPorApelido(nk, apelido, userId) {
    var consulta = "SELECT id FROM users WHERE lower(COALESCE(NULLIF(btrim(display_name), ''), username)) = lower(btrim($1))";
    var linhas = userId
        ? nk.sqlQuery(consulta + " AND id <> $2::uuid LIMIT 1", [apelido, userId])
        : nk.sqlQuery(consulta + " LIMIT 1", [apelido]);
    return linhas.length > 0;
}
/**
 * Reserva o apelido com compare-and-set. A reserva pertence ao sistema, não à conta, então sobrevive à exclusão dela.
 * Devolve a versão criada; string vazia significa que outro cadastro já reservou o mesmo nome.
 */
function reservarApelido(nk, apelido, userId) {
    var chave = chaveApelido(nk, apelido);
    try {
        var acks = nk.storageWrite([{
                collection: COL_APELIDOS, key: chave, userId: SISTEMA,
                value: { apelido: apelido.replace(/^\s+|\s+$/g, ""), userId: userId || "", reservadoEm: Date.now() },
                version: "*", permissionRead: 0, permissionWrite: 0,
            }]);
        return acks.length ? acks[0].version : "";
    }
    catch (e) {
        if (nk.storageRead([{ collection: COL_APELIDOS, key: chave, userId: SISTEMA }]).length)
            return "";
        throw e;
    }
}
function liberarReservaApelido(nk, apelido, versao) {
    if (!versao)
        return;
    try {
        nk.storageDelete([{ collection: COL_APELIDOS, key: chaveApelido(nk, apelido), userId: SISTEMA, version: versao }]);
    }
    catch (e) {
        // Falha fechada: uma reserva órfã impede o reuso, mas nunca libera um nome já criado.
    }
}
function confirmarReservaApelido(nk, apelido, userId, versao, logger) {
    if (!versao)
        return;
    try {
        nk.storageWrite([{
                collection: COL_APELIDOS, key: chaveApelido(nk, apelido), userId: SISTEMA,
                value: { apelido: apelido.replace(/^\s+|\s+$/g, ""), userId: userId, reservadoEm: Date.now() },
                version: versao, permissionRead: 0, permissionWrite: 0,
            }]);
    }
    catch (e) {
        // A reserva inicial já é permanente; só o vínculo informativo com a conta fica pendente.
        logger.warn("cadastro: não atualizou o dono da reserva do apelido");
    }
}
/** Reserva um nome alterado pela própria conta; permite sua claim atual ou uma reserva pendente já visível nela. */
function reservarApelidoParaConta(nk, apelido, userId, logger) {
    if (existeOutraContaPorApelido(nk, apelido, userId))
        return false;
    var chave = chaveApelido(nk, apelido);
    var r = nk.storageRead([{ collection: COL_APELIDOS, key: chave, userId: SISTEMA }]);
    if (r.length) {
        if (userId && r[0].value.userId === userId)
            return true;
        if (userId && !r[0].value.userId && contaPorApelido(nk, apelido) === userId) {
            confirmarReservaApelido(nk, apelido, userId, r[0].version, logger);
            return true;
        }
        return false;
    }
    var versao = reservarApelido(nk, apelido, userId);
    if (versao)
        return true;
    r = nk.storageRead([{ collection: COL_APELIDOS, key: chave, userId: SISTEMA }]);
    if (!r.length)
        return false;
    if (userId && r[0].value.userId === userId)
        return true;
    if (userId && !r[0].value.userId && contaPorApelido(nk, apelido) === userId) {
        confirmarReservaApelido(nk, apelido, userId, r[0].version, logger);
        return true;
    }
    return false;
}
/** Migra apelidos já existentes antes de aceitar novos cadastros, inclusive os nomes de contas sem display_name. */
function reservarApelidosExistentes(nk) {
    var marcador = { collection: COL_APELIDOS, key: "migracao_v1", userId: SISTEMA };
    if (nk.storageRead([marcador]).length)
        return;
    var cursor = "00000000-0000-0000-0000-000000000000";
    for (;;) {
        var linhas = nk.sqlQuery("SELECT id::text AS id, COALESCE(NULLIF(btrim(display_name), ''), username) AS apelido FROM users WHERE id > $1::uuid ORDER BY id LIMIT 200", [cursor]);
        if (!linhas.length)
            break;
        var porChave = {};
        for (var _i = 0, linhas_1 = linhas; _i < linhas_1.length; _i++) {
            var linha = linhas_1[_i];
            var apelido = typeof linha.apelido === "string" ? linha.apelido : "";
            if (apelido) {
                var chave = chaveApelido(nk, apelido);
                if (!porChave[chave])
                    porChave[chave] = {
                        collection: COL_APELIDOS, key: chave, userId: SISTEMA,
                        value: { apelido: apelido, userId: String(linha.id), reservadoEm: Date.now() },
                        version: "*", permissionRead: 0, permissionWrite: 0,
                    };
            }
            cursor = String(linha.id);
        }
        var pedidos = [];
        for (var chave in porChave)
            pedidos.push({ collection: COL_APELIDOS, key: chave, userId: SISTEMA });
        var existentes = nk.storageRead(pedidos);
        var ocupadas_1 = {};
        for (var _a = 0, existentes_1 = existentes; _a < existentes_1.length; _a++) {
            var existente = existentes_1[_a];
            ocupadas_1[existente.key] = true;
        }
        var novas = [];
        for (var chave in porChave)
            if (!ocupadas_1[chave])
                novas.push(porChave[chave]);
        if (novas.length) {
            try {
                nk.storageWrite(novas);
            }
            catch (e) {
                // Outro nó pode estar fazendo a mesma migração. Confirme item a item; erro real interrompe a inicialização.
                for (var _b = 0, novas_1 = novas; _b < novas_1.length; _b++) {
                    var pedido = novas_1[_b];
                    try {
                        nk.storageWrite([pedido]);
                    }
                    catch (erro) {
                        if (!nk.storageRead([{ collection: COL_APELIDOS, key: pedido.key, userId: SISTEMA }]).length)
                            throw erro;
                    }
                }
            }
        }
    }
    try {
        nk.storageWrite([{
                collection: COL_APELIDOS, key: marcador.key, userId: SISTEMA,
                value: { concluidaEm: Date.now() }, version: "*", permissionRead: 0, permissionWrite: 0,
            }]);
    }
    catch (e) {
        if (!nk.storageRead([marcador]).length)
            throw e;
    }
}
// ---------------------------------------------------------------- acesso da conta e configuração do beta
function lerAcesso(nk, userId) {
    var r = nk.storageRead([{ collection: COL_ACESSO, key: "estado", userId: userId }]);
    return r.length ? { a: copia(r[0].value), versao: r[0].version } : { a: {}, versao: "*" };
}
function gravacaoAcesso(userId, a, versao) {
    return { collection: COL_ACESSO, key: "estado", userId: userId, value: a, version: versao, permissionRead: 0, permissionWrite: 0 };
}
/** Lê, altera e grava o acesso com controle de versão (duas rotas ao mesmo tempo não apagam a mudança uma da outra). */
function alterarAcesso(nk, userId, mudar) {
    for (var i = 0;; i++) {
        var l = lerAcesso(nk, userId);
        mudar(l.a);
        try {
            nk.storageWrite([gravacaoAcesso(userId, l.a, l.versao)]);
            return l.a;
        }
        catch (e) {
            if (i >= 4)
                throw e;
        }
    }
}
function lerConfigBeta(nk) {
    var r = nk.storageRead([{ collection: COL_BETA, key: "estado", userId: SISTEMA }]);
    var c = { aberto: true, versaoMinima: "" }; // sem nada gravado: beta aberto (só entra quem tem código)
    if (r.length) {
        if (r[0].value.aberto === false)
            c.aberto = false;
        if (typeof r[0].value.versaoMinima === "string")
            c.versaoMinima = r[0].value.versaoMinima;
    }
    return { c: c, versao: r.length ? r[0].version : "*" };
}
/**
 * A TRAVA GERAL: e-mail confirmado, beta aberto, conta com código do beta (não revogada) e, desde 01/12/2026 (moderacao.ts),
 * conta não suspensa nem banida.
 */
function travaBeta(ctx, nk, userId) {
    var r = nk.storageRead([
        { collection: COL_ACESSO, key: "estado", userId: userId },
        { collection: COL_BETA, key: "estado", userId: SISTEMA },
        { collection: COL_MODERACAO, key: "estado", userId: userId },
    ]);
    var a = {}, aberto = true, mod = null;
    for (var _i = 0, r_2 = r; _i < r_2.length; _i++) {
        var o = r_2[_i];
        if (o.collection === COL_ACESSO)
            a = o.value;
        else if (o.collection === COL_MODERACAO)
            mod = o.value;
        else if (o.value.aberto === false)
            aberto = false;
    }
    if (!a.emailConfirmado)
        throw falha("email_nao_confirmado", "Confirme seu e-mail antes. Mandamos um código de 6 números para ele.", 403);
    travaModeracao(ctx, nk, mod);
    if (!aberto)
        throw falha("beta_fechado", "O beta está fechado agora. Avisaremos quando abrir de novo.", 403);
    if (!a.beta || a.revogada)
        throw falha("sem_beta", "Sua conta ainda não está no beta. Ative um código do beta no launcher.", 403);
}
function hashCodigoEmail(ctx, nk, userId, tipo, codigo) {
    return nk.base16Encode(nk.hmacSha256Hash("email|" + tipo + "|" + userId + "|" + codigo, segredoSite(ctx))).toLowerCase();
}
function diaDe(ms) {
    return Math.floor((ms + CONFIG.fusoMinutos * 60000) / 86400000);
}
/** Pede ao carteiro (docker-compose) para mandar o código. Sem CARTEIRO_URL (teste local sem carteiro) não manda nada. */
function mandarEmail(ctx, logger, nk, para, tipo, codigo) {
    var url = ctx.env["CARTEIRO_URL"] || "";
    if (!url) {
        logger.warn("CARTEIRO_URL vazio: e-mail de %s não foi enviado", tipo);
        return true;
    }
    try {
        var r = nk.httpRequest(url.replace(/\/+$/, "") + "/enviar", "post", { "Content-Type": "application/json", "X-Segredo": ctx.env["SEGREDO_CARTEIRO"] || "" }, JSON.stringify({ para: para, tipo: tipo, codigo: codigo }), 15000);
        if (r.code !== 200) {
            logger.error("carteiro respondeu %d ao e-mail de %s", r.code, tipo);
            return false;
        }
        return true;
    }
    catch (e) {
        logger.error("carteiro fora do ar (%s): %s", tipo, String(e));
        return false;
    }
}
/**
 * Gera e manda um código novo de 6 números (tipo "confirmar" ou "senha"), respeitando 1 por minuto e 5 por dia.
 * Devolve "ok", "aguarde", "limite" ou "falhou" (o carteiro não mandou).
 */
function enviarCodigo(ctx, logger, nk, userId, email, tipo) {
    var agora = agoraMs(ctx, nk), dia = diaDe(agora);
    var r = nk.storageRead([{ collection: COL_COD_EMAIL, key: tipo, userId: userId }]);
    var ant = r.length ? r[0].value : null;
    if (ant && agora - ant.ultimoEnvio < BETA.intervaloEnvioS * 1000)
        return "aguarde";
    var enviados = ant && ant.dia === dia ? ant.enviosDia : 0;
    if (enviados >= BETA.enviosPorDia)
        return "limite";
    var codigo = codigoSeisNumeros(nk);
    var novo = {
        hash: hashCodigoEmail(ctx, nk, userId, tipo, codigo), expira: agora + BETA.codigoEmailMinutos * 60000, tentativas: 0,
        ultimoEnvio: agora, dia: dia, enviosDia: enviados + 1,
    };
    try {
        nk.storageWrite([{ collection: COL_COD_EMAIL, key: tipo, userId: userId, value: novo, version: r.length ? r[0].version : "*", permissionRead: 0, permissionWrite: 0 }]);
    }
    catch (e) {
        return "aguarde"; // outro pedido ao mesmo tempo acabou de mandar um código
    }
    if (modoTeste(ctx)) {
        // só no teste local: o teste lê o código pela rota teste_beta (em produção, só o e-mail tem o código)
        nk.storageWrite([{ collection: COL_TESTE, key: chaveSegura(nk, "codigo:" + tipo + ":" + email), userId: SISTEMA, value: { codigo: codigo }, permissionRead: 0, permissionWrite: 0 }]);
    }
    return mandarEmail(ctx, logger, nk, email, tipo, codigo) ? "ok" : "falhou";
}
/** Confere o código digitado; certo: marca como usado (os limites de envio continuam valendo). */
function conferirCodigoEmail(ctx, nk, userId, tipo, codigo) {
    var agora = agoraMs(ctx, nk);
    for (var i = 0;; i++) {
        var r = nk.storageRead([{ collection: COL_COD_EMAIL, key: tipo, userId: userId }]);
        var c = r.length ? copia(r[0].value) : null;
        if (!c || !c.hash || c.expira < agora)
            throw falha("codigo_vencido", "O código venceu. Peça um novo.", 400);
        if (c.tentativas >= BETA.tentativasEmail)
            throw falha("tentativas_esgotadas", "Muitas tentativas erradas. Peça um código novo.", 429);
        var certo = typeof codigo === "string" && /^\d{6}$/.test(codigo) && igualSeguro(hashCodigoEmail(ctx, nk, userId, tipo, codigo), c.hash);
        if (certo) {
            c.hash = "";
            c.expira = 0;
        }
        else
            c.tentativas++;
        try {
            nk.storageWrite([{ collection: COL_COD_EMAIL, key: tipo, userId: userId, value: c, version: r[0].version, permissionRead: 0, permissionWrite: 0 }]);
        }
        catch (e) {
            if (i >= 4)
                throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
            continue; // outra tentativa gravou ao mesmo tempo: confere de novo
        }
        if (!certo)
            throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
        return;
    }
}
// ---------------------------------------------------------------- Cloudflare Turnstile (anti-robô)
/**
 * Confere o anti-robô do cadastro. TURNSTILE_SEGREDO vazio: só aceita o token "teste-local" (e avisa no log).
 * Token "pv-teste.<exp>.<HMAC(SEGREDO_SITE)>": só para os testes automáticos (quem tem o SEGREDO_SITE); devolve true.
 */
function conferirTurnstile(ctx, logger, nk, token) {
    var recusar = falha("robo", "Não deu para confirmar que você não é um robô. Tente de novo.", 400);
    if (typeof token !== "string" || !token || token.length > 2048)
        throw recusar;
    var m = /^pv-teste\.(\d{10})\.([0-9a-f]{64})$/.exec(token);
    if (m) {
        var exp = +m[1], agora_1 = Math.floor(Date.now() / 1000);
        var esperado = nk.base16Encode(nk.hmacSha256Hash("turnstile|" + m[1], segredoSite(ctx))).toLowerCase();
        if (exp < agora_1 || exp > agora_1 + 900 || !igualSeguro(m[2], esperado))
            throw recusar;
        return true;
    }
    var segredo = ctx.env["TURNSTILE_SEGREDO"] || "";
    if (!segredo) {
        if (token === "teste-local") {
            logger.warn("TURNSTILE_SEGREDO vazio: cadastro aceito com o token teste-local (só serve para teste)");
            return false;
        }
        throw recusar;
    }
    var resp;
    try {
        resp = nk.httpRequest("https://challenges.cloudflare.com/turnstile/v0/siteverify", "post", { "Content-Type": "application/x-www-form-urlencoded" }, "secret=" + encodeURIComponent(segredo) + "&response=" + encodeURIComponent(token) + (ctx.clientIp ? "&remoteip=" + encodeURIComponent(ctx.clientIp) : ""), 10000);
    }
    catch (e) {
        logger.error("Turnstile fora do ar: %s", String(e));
        throw recusar;
    }
    var j = {};
    try {
        j = JSON.parse(resp.body);
    }
    catch (e) {
        j = {};
    }
    if (resp.code !== 200 || j.success !== true)
        throw recusar;
    return false;
}
function idadeMinimaBeta(ctx, logger) {
    var v = ctx.env["IDADE_MINIMA_BETA"] || "";
    if (v === "")
        return BETA.idadeMinimaPadrao;
    var n = parseInt(v, 10);
    if (!(n >= 0 && n <= 99) || String(n) !== v) {
        logger.warn("IDADE_MINIMA_BETA inválida (%s): usando %d", v, BETA.idadeMinimaPadrao);
        return BETA.idadeMinimaPadrao;
    }
    return n;
}
// ---------------------------------------------------------------- rotas públicas (site e launcher, sem sessão)
/** POST /publico/apelido_disponivel {apelido} -> {disponivel:boolean, motivo?}. Não revela dados da conta dona. */
var rpcPublicoApelidoDisponivel = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var apelido = typeof p.apelido === "string" ? p.apelido.replace(/^\s+|\s+$/g, "") : "";
    if (!apelidoNoFormato(apelido) || filtrar(nk, apelido) !== apelido) {
        throw falha("apelido_invalido", "O apelido precisa ter de 3 a 20 letras ou números, sem palavrão.", 400);
    }
    if (contaPorApelido(nk, apelido))
        return ok({ disponivel: false, motivo: "em_uso" });
    var reserva = nk.storageRead([{ collection: COL_APELIDOS, key: chaveApelido(nk, apelido), userId: SISTEMA }]);
    if (reserva.length)
        return ok({ disponivel: false, motivo: "em_uso" });
    if (apelidoProibidoPara(nk, "", apelido))
        return ok({ disponivel: false, motivo: "reservado" });
    return ok({ disponivel: true });
};
/** POST /publico/cadastrar {apelido,email,senha,nascimento,telefone?,aceite,turnstile} -> {ok:true}. Conta nasce com o e-mail NÃO confirmado. */
var rpcPublicoCadastrar = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var apelido = typeof p.apelido === "string" ? p.apelido.replace(/^\s+|\s+$/g, "") : "";
    if (!apelidoNoFormato(apelido) || filtrar(nk, apelido) !== apelido)
        throw falha("apelido_invalido", "O apelido precisa ter de 3 a 20 letras ou números, sem palavrão.", 400);
    // 01/12/2026 (decisão 3): o nome do Digo é reservado para a conta oficial dele (online.ts)
    if (apelidoProibidoPara(nk, "", apelido))
        throw falha("apelido_reservado", "Esse apelido é reservado. Escolha outro.", 400);
    var email = emailDe(p.email);
    var senha = senhaDe(p.senha, "senha");
    var telefone = telefoneBrasileiro(p.telefone, false);
    var idade;
    try {
        idade = idadeDe(typeof p.nascimento === "string" ? p.nascimento : "");
    }
    catch (e) {
        throw falha("nascimento_invalido", "Data de nascimento inválida (use AAAA-MM-DD).", 400);
    }
    if (p.aceite !== true)
        throw falha("aceite_obrigatorio", "Para criar a conta, aceite os Termos de Uso e a Política de Privacidade.", 400);
    var tokenDeTeste = conferirTurnstile(ctx, logger, nk, p.turnstile);
    // só os testes automáticos (token assinado com o SEGREDO_SITE) criam contas de menores, para testar o responsável e o chat
    var minima = tokenDeTeste && p.teste_sem_idade_minima === true ? 0 : idadeMinimaBeta(ctx, logger);
    if (idade < minima)
        throw falha("idade_minima", "O beta do Pipa Verso é só para quem tem " + minima + " anos ou mais.", 400);
    if (contaPorEmail(nk, email))
        throw falha("email_em_uso", "Esse e-mail já tem conta. Entre ou use \"Esqueci a senha\".", 400);
    var donoApelido = contaPorApelido(nk, apelido);
    if (donoApelido) {
        try {
            reservarApelido(nk, apelido, donoApelido);
        }
        catch (e) {
            logger.warn("cadastro: não gravou a reserva de um apelido existente");
        }
        throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
    }
    var reservaApelido = "";
    try {
        reservaApelido = reservarApelido(nk, apelido, "");
    }
    catch (e) {
        logger.error("cadastro: não reservou o apelido: %s", String(e && e.message ? e.message : e));
        throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
    }
    if (!reservaApelido)
        throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
    var criada;
    try {
        criada = nk.authenticateEmail(email, senha, undefined, true);
    }
    catch (e) {
        liberarReservaApelido(nk, apelido, reservaApelido);
        logger.error("cadastro: %s", String(e && e.message ? e.message : e));
        throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
    }
    // outro cadastro com o mesmo e-mail e a mesma senha no mesmo instante: não mexe na conta que já existe
    if (!criada.created) {
        liberarReservaApelido(nk, apelido, reservaApelido);
        throw falha("email_em_uso", "Esse e-mail já tem conta. Entre ou use \"Esqueci a senha\".", 400);
    }
    var userId = criada.userId;
    confirmarReservaApelido(nk, apelido, userId, reservaApelido, logger);
    nk.accountUpdateId(userId, null, apelido, null, null, null, null, null);
    var perfil = lerPerfil(nk, userId);
    perfil.nascimento = p.nascimento;
    perfil.faixa = faixaDe(idade);
    gravarPerfil(nk, userId, perfil);
    var agora = Date.now();
    nk.storageWrite([gravacaoAcesso(userId, { emailConfirmado: false, beta: false, cadastroEm: agora, aceiteEm: agora,
            telefoneWhatsApp: telefone || undefined, telefoneAtualizadoEm: telefone ? agora : undefined }, "*")]);
    var envio = enviarCodigo(ctx, logger, nk, userId, email, "confirmar");
    if (envio !== "ok")
        logger.warn("cadastro: código de confirmação não saiu (%s); o jogador pode pedir outro", envio);
    return ok();
};
/** POST /publico/confirmar_email {email,codigo} -> {ok:true}. Código vale 30 min, 5 tentativas. */
var rpcPublicoConfirmarEmail = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var email = emailDe(p.email);
    var userId = contaPorEmail(nk, email);
    if (!userId)
        throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
    if (lerAcesso(nk, userId).a.emailConfirmado)
        return ok();
    conferirCodigoEmail(ctx, nk, userId, "confirmar", p.codigo);
    alterarAcesso(nk, userId, function (a) { a.emailConfirmado = true; a.emailConfirmadoEm = Date.now(); });
    return ok();
};
/** POST /publico/reenviar_codigo {email} -> {ok:true}. Máx. 1 por minuto e 5 por dia. E-mail sem conta ou já confirmado: ok sem mandar. */
var rpcPublicoReenviarCodigo = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var email = emailDe(p.email);
    var userId = contaPorEmail(nk, email);
    if (!userId || lerAcesso(nk, userId).a.emailConfirmado)
        return ok();
    var r = enviarCodigo(ctx, logger, nk, userId, email, "confirmar");
    if (r === "aguarde")
        throw falha("aguarde", "Espere 1 minuto para pedir outro código.", 429);
    if (r === "limite")
        throw falha("limite_diario", "Você já pediu " + BETA.enviosPorDia + " códigos hoje. Tente de novo amanhã.", 429);
    if (r === "falhou")
        throw falha("email_indisponivel", "Não deu para mandar o e-mail agora. Tente de novo em instantes.", 400);
    return ok();
};
/** POST /publico/senha_esqueci {email} -> {ok:true} sempre (não revela se o e-mail tem conta). */
var rpcPublicoSenhaEsqueci = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var email = emailDe(p.email);
    var userId = contaPorEmail(nk, email);
    if (userId) {
        var r = enviarCodigo(ctx, logger, nk, userId, email, "senha");
        if (r !== "ok")
            logger.info("senha_esqueci: código não mandado (%s)", r);
    }
    return ok();
};
/**
 * POST /publico/senha_trocar {email,codigo,senha_nova} -> {ok:true}. O código chegou no e-mail, então o e-mail também fica
 * confirmado. Todas as sessões abertas da conta caem.
 */
var rpcPublicoSenhaTrocar = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var email = emailDe(p.email);
    var senha = senhaDe(p.senha_nova, "senha nova");
    var userId = contaPorEmail(nk, email);
    if (!userId)
        throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
    conferirCodigoEmail(ctx, nk, userId, "senha", p.codigo);
    nk.linkEmail(userId, email, senha); // mesmo e-mail, senha nova
    alterarAcesso(nk, userId, function (a) { if (!a.emailConfirmado) {
        a.emailConfirmado = true;
        a.emailConfirmadoEm = Date.now();
    } });
    try {
        nk.sessionLogout(userId);
    }
    catch (e) {
        logger.warn("senha_trocar: não derrubou as sessões: %s", String(e));
    }
    return ok();
};
/**
 * Sessão do Nakama (token + refresh_token) para uma conta que já existe, sem senha: login custom "pv:<conta>" assinado com o
 * SEGREDO_SITE, pela porta interna (o nk.authenticateTokenGenerate não dá refresh_token). Usado pelo bilhete do launcher e
 * pelo login com o Google.
 */
function sessaoDaConta(ctx, logger, nk, userId, rota) {
    var conta = nk.accountGetId(userId);
    var custom = conta.customId || "";
    if (!custom) {
        custom = "pv:" + userId;
        nk.linkCustom(userId, custom);
    }
    var exp = Math.floor(Date.now() / 1000) + 60;
    var assinatura = nk.base16Encode(nk.hmacSha256Hash(custom + "|" + exp, segredoSite(ctx))).toLowerCase();
    var chave = ctx.env["CHAVE_SERVIDOR"] || "";
    var base = (ctx.env["URL_INTERNA"] || "http://127.0.0.1:7350").replace(/\/+$/, "");
    var semSessao = falha("sessao_indisponivel", "Não deu para abrir o jogo agora. Tente de novo.", 400);
    if (!chave) {
        logger.error(rota + ": CHAVE_SERVIDOR não configurada no runtime.env");
        throw semSessao;
    }
    var resp;
    try {
        resp = nk.httpRequest(base + "/v2/account/authenticate/custom?create=false", "post", { "Content-Type": "application/json", "Authorization": "Basic " + nk.base64Encode(chave + ":") }, JSON.stringify({ id: custom, vars: { exp: String(exp), assinatura: assinatura } }), 10000);
    }
    catch (e) {
        logger.error(rota + ": login interno falhou: %s", String(e));
        throw semSessao;
    }
    var j = {};
    try {
        j = JSON.parse(resp.body);
    }
    catch (e) {
        j = {};
    }
    if (resp.code !== 200 || !j.token || !j.refresh_token) {
        logger.error(rota + ": login interno respondeu %d", resp.code);
        throw semSessao;
    }
    var expira = 0;
    try {
        expira = JSON.parse(nk.binaryToString(nk.base64UrlDecode(j.token.split(".")[1], false))).exp;
    }
    catch (e) {
        expira = 0;
    }
    return { token: j.token, refresh_token: j.refresh_token, expira: expira };
}
/**
 * POST /publico/bilhete_trocar {bilhete} -> {token, refresh_token, expira}. O jogo troca o bilhete do launcher pela sessão
 * (a senha nunca passa pelo jogo). Bilhete de uso único, 60 s.
 * A sessão vem do próprio Nakama (login custom "pv:<conta>" assinado com o SEGREDO_SITE, pela porta interna), porque o
 * nk.authenticateTokenGenerate não dá refresh_token.
 */
var rpcPublicoBilheteTrocar = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var invalido = falha("bilhete_invalido", "Abra o jogo pelo launcher de novo.", 403);
    var m = typeof p.bilhete === "string" ? /^([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\.([0-9a-f]{64})$/.exec(p.bilhete) : null;
    if (!m)
        throw invalido;
    var userId = m[1];
    var r = nk.storageRead([{ collection: COL_BILHETES, key: userId, userId: SISTEMA }]);
    if (!r.length || !igualSeguro(nk.sha256Hash(m[2]), r[0].value.hash))
        throw invalido;
    // uso único: apagar com a versão lida; se outro pedido apagou antes, este perde
    try {
        nk.storageDelete([{ collection: COL_BILHETES, key: userId, userId: SISTEMA, version: r[0].version }]);
    }
    catch (e) {
        throw invalido;
    }
    if (r[0].value.expira < agoraMs(ctx, nk))
        throw falha("bilhete_vencido", "O tempo para abrir o jogo acabou. Clique em Jogar de novo no launcher.", 403);
    travaBeta(ctx, nk, userId); // pode ter sido revogada ou o beta fechado nesses segundos
    return JSON.stringify(sessaoDaConta(ctx, logger, nk, userId, "bilhete_trocar"));
};
/**
 * Confere o ID token do botão "Continuar com o Google" (Google Identity Services) no próprio Google (tokeninfo, que já
 * confere assinatura e validade) e exige: emitido para o NOSSO cliente (GOOGLE_CLIENT_ID), pelo Google, e-mail verificado.
 * No teste local (TESTE_RELOGIO=1) aceita também "pv-teste-google.<json base64url>.<HMAC(SEGREDO_SITE)>".
 */
function conferirTokenGoogle(ctx, logger, nk, token) {
    var recusar = falha("google_invalido", "Não deu para entrar com o Google. Tente de novo.", 400);
    if (typeof token !== "string" || !token || token.length > 4096)
        throw recusar;
    var j = {};
    var m = /^pv-teste-google\.([A-Za-z0-9_-]+)\.([0-9a-f]{64})$/.exec(token);
    if (m && modoTeste(ctx)) {
        var esperado = nk.base16Encode(nk.hmacSha256Hash("google|" + m[1], segredoSite(ctx))).toLowerCase();
        if (!igualSeguro(m[2], esperado))
            throw recusar;
        try {
            j = JSON.parse(nk.binaryToString(nk.base64UrlDecode(m[1], false)));
        }
        catch (e) {
            throw recusar;
        }
        j.aud = ctx.env["GOOGLE_CLIENT_ID"] || "";
        j.iss = "accounts.google.com";
    }
    else {
        if (!/^[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$/.test(token))
            throw recusar;
        var resp = void 0;
        try {
            resp = nk.httpRequest("https://oauth2.googleapis.com/tokeninfo?id_token=" + encodeURIComponent(token), "get", {}, "", 10000);
        }
        catch (e) {
            logger.error("google: tokeninfo fora do ar: %s", String(e));
            throw falha("google_indisponivel", "O login com o Google está fora do ar agora. Tente de novo em instantes.", 400);
        }
        if (resp.code !== 200)
            throw recusar;
        try {
            j = JSON.parse(resp.body);
        }
        catch (e) {
            throw recusar;
        }
        if (!(parseInt(j.exp, 10) > Math.floor(Date.now() / 1000)))
            throw recusar;
    }
    var cliente = ctx.env["GOOGLE_CLIENT_ID"] || "";
    if (!cliente)
        throw falha("google_indisponivel", "O login com o Google ainda não está ligado. Use e-mail e senha.", 400);
    if (j.aud !== cliente || (j.iss !== "accounts.google.com" && j.iss !== "https://accounts.google.com"))
        throw recusar;
    if (j.email_verified !== true && j.email_verified !== "true")
        throw falha("google_email", "O e-mail dessa conta Google não está verificado.", 400);
    if (typeof j.sub !== "string" || !/^\d{1,40}$/.test(j.sub))
        throw recusar;
    return { sub: j.sub, email: emailDe(j.email), nome: typeof j.name === "string" ? j.name : "" };
}
/**
 * POST /publico/google {credencial, apelido?, nascimento?, aceite?} -> {token, refresh_token, expira, nova}.
 * - Conta já ligada a esse Google: entra.
 * - Já existe conta com esse e-mail: liga o Google a ela (o Google verificou o e-mail) e entra.
 * - Conta nova: precisa de apelido, nascimento (idade mínima do beta) e aceite dos Termos; sem eles responde
 *   "google_completar" (o site mostra os campos e manda de novo com a mesma credencial). A conta nasce com e-mail
 *   confirmado e uma senha aleatória (para usar o launcher, o jogador define uma senha em "Esqueci a senha").
 */
var rpcPublicoGoogle = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    var p = pedidoBeta(payload);
    var g = conferirTokenGoogle(ctx, logger, nk, p.credencial);
    var userId = "";
    var nova = false;
    var ligada = nk.sqlQuery("SELECT id FROM users WHERE google_id = $1 LIMIT 1", [g.sub]);
    if (ligada.length) {
        userId = String(ligada[0].id);
    }
    else if ((userId = contaPorEmail(nk, g.email))) {
        nk.sqlExec("UPDATE users SET google_id = $1, update_time = now() WHERE id = $2 AND (google_id IS NULL OR google_id = '')", [g.sub, userId]);
        alterarAcesso(nk, userId, function (a) { if (!a.emailConfirmado) {
            a.emailConfirmado = true;
            a.emailConfirmadoEm = Date.now();
        } });
    }
    else {
        var apelido = typeof p.apelido === "string" ? p.apelido.replace(/^\s+|\s+$/g, "") : "";
        if (!apelido && !p.nascimento && p.aceite !== true) {
            throw falha("google_completar", "Falta pouco: escolha seu apelido, informe a data de nascimento e aceite os termos.", 400);
        }
        if (!apelidoNoFormato(apelido) || filtrar(nk, apelido) !== apelido)
            throw falha("apelido_invalido", "O apelido precisa ter de 3 a 20 letras ou números, sem palavrão.", 400);
        if (apelidoProibidoPara(nk, "", apelido))
            throw falha("apelido_reservado", "Esse apelido é reservado. Escolha outro.", 400);
        var idade = void 0;
        try {
            idade = idadeDe(typeof p.nascimento === "string" ? p.nascimento : "");
        }
        catch (e) {
            throw falha("nascimento_invalido", "Data de nascimento inválida (use AAAA-MM-DD).", 400);
        }
        if (p.aceite !== true)
            throw falha("aceite_obrigatorio", "Para criar a conta, aceite os Termos de Uso e a Política de Privacidade.", 400);
        var minima = idadeMinimaBeta(ctx, logger);
        if (idade < minima)
            throw falha("idade_minima", "O beta do Pipa Verso é só para quem tem " + minima + " anos ou mais.", 400);
        var donoApelido = contaPorApelido(nk, apelido);
        if (donoApelido) {
            try {
                reservarApelido(nk, apelido, donoApelido);
            }
            catch (e) {
                logger.warn("google: não gravou a reserva de um apelido existente");
            }
            throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
        }
        var reservaApelido = "";
        try {
            reservaApelido = reservarApelido(nk, apelido, "");
        }
        catch (e) {
            logger.error("google: não reservou o apelido: %s", String(e && e.message ? e.message : e));
            throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
        }
        if (!reservaApelido)
            throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
        var criada = void 0;
        try {
            criada = nk.authenticateEmail(g.email, hexDeBytes(bytesAleatorios(nk, 24)), undefined, true);
        }
        catch (e) {
            liberarReservaApelido(nk, apelido, reservaApelido);
            logger.error("google: cadastro: %s", String(e && e.message ? e.message : e));
            throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
        }
        if (!criada.created) {
            liberarReservaApelido(nk, apelido, reservaApelido);
            throw falha("email_em_uso", "Esse e-mail já tem conta. Tente entrar com o Google de novo.", 400);
        }
        userId = criada.userId;
        nova = true;
        confirmarReservaApelido(nk, apelido, userId, reservaApelido, logger);
        nk.sqlExec("UPDATE users SET google_id = $1 WHERE id = $2", [g.sub, userId]);
        nk.accountUpdateId(userId, null, apelido, null, null, null, null, null);
        var perfil = lerPerfil(nk, userId);
        perfil.nascimento = p.nascimento;
        perfil.faixa = faixaDe(idade);
        gravarPerfil(nk, userId, perfil);
        var agora_2 = Date.now();
        nk.storageWrite([gravacaoAcesso(userId, { emailConfirmado: true, emailConfirmadoEm: agora_2, beta: false, cadastroEm: agora_2, aceiteEm: agora_2 }, "*")]);
    }
    travaModeracao(ctx, nk, lerModeracao(nk, userId).m); // suspensa ou banida não entra
    var s = sessaoDaConta(ctx, logger, nk, userId, "google");
    return JSON.stringify({ token: s.token, refresh_token: s.refresh_token, expira: s.expira, nova: nova });
};
// ---------------------------------------------------------------- login nativo do launcher (/v2/account/authenticate/email)
/**
 * Login por e-mail e senha (launcher): só com create=false e e-mail confirmado. Conta nova só pelo cadastro do site.
 * A senha é conferida aqui antes (nk.authenticateEmail sem criar), para "e-mail não confirmado" não revelar contas a quem
 * não sabe a senha.
 */
var antesLoginEmail = function (ctx, logger, nk, dados) {
    if (dados.create === true)
        throw falha("cadastro_pelo_site", "Crie sua conta pelo site do Pipa Verso.", 403);
    var conta = dados.account || {};
    var credenciais = falha("credenciais_invalidas", "E-mail ou senha incorretos.", 400);
    var email = typeof conta.email === "string" ? conta.email.replace(/^\s+|\s+$/g, "").toLowerCase() : "";
    if (!email || typeof conta.password !== "string" || !conta.password)
        throw credenciais;
    var userId;
    try {
        var r = nk.authenticateEmail(email, conta.password, undefined, false);
        userId = r.userId;
    }
    catch (e) {
        // o Nakama confere a senha antes do banimento: "banned" só chega para quem acertou a senha (moderacao.ts)
        if (/banned/i.test(String(e && e.message ? e.message : e)))
            travaModeracao(ctx, nk, { avisos: [], silenciadoAte: 0, suspensoAte: 0, banido: true });
        throw credenciais;
    }
    if (!lerAcesso(nk, userId).a.emailConfirmado)
        throw falha("email_nao_confirmado", "Confirme seu e-mail para entrar. Mandamos um código de 6 números para ele.", 403);
    travaModeracao(ctx, nk, lerModeracao(nk, userId).m); // 01/12/2026: suspensa ou banida não entra no launcher
    conta.email = email;
    dados.account = conta;
    dados.create = false;
    dados.username = "";
    return dados;
};
// ---------------------------------------------------------------- rotas com sessão (site e launcher), fora da trava
/** conta_situacao -> {apelido, email_confirmado, beta, versao_minima, beta_aberto, fundador} */
var rpcContaSituacao = function (ctx, logger, nk, payload) {
    var userId = exigirLogin(ctx);
    var a = lerAcesso(nk, userId).a;
    var cfg = lerConfigBeta(nk).c;
    var u = nk.accountGetId(userId).user;
    return JSON.stringify({
        apelido: u.displayName || u.username, email_confirmado: !!a.emailConfirmado, beta: !!a.beta && !a.revogada,
        versao_minima: cfg.versaoMinima, beta_aberto: cfg.aberto, fundador: fundadorParaSite(nk, userId),
    });
};
var rpcContaApoiadorTelefone = function (ctx, logger, nk, payload) {
    var userId = exigirLogin(ctx);
    var p = pedidoBeta(payload);
    if (p.remover === true) {
        alterarAcesso(nk, userId, function (a) {
            delete a.telefoneWhatsApp;
            delete a.telefoneAtualizadoEm;
            delete a.conviteWhatsapp;
            delete a.conviteWhatsappEm;
        });
        return JSON.stringify({ telefone: "", conviteWhatsapp: false });
    }
    if (Object.prototype.hasOwnProperty.call(p, "telefone")) {
        var telefone_1 = telefoneBrasileiro(p.telefone, true);
        if (typeof p.conviteWhatsapp !== "boolean")
            throw falha("convite_invalido", "Escolha se quer receber um convite futuro pelo WhatsApp.", 400);
        var atualizado_1 = Date.now();
        var a_1 = alterarAcesso(nk, userId, function (acesso) {
            acesso.telefoneWhatsApp = telefone_1;
            acesso.telefoneAtualizadoEm = atualizado_1;
            acesso.conviteWhatsapp = p.conviteWhatsapp;
            if (p.conviteWhatsapp)
                acesso.conviteWhatsappEm = atualizado_1;
            else
                delete acesso.conviteWhatsappEm;
        });
        return JSON.stringify({ telefone: a_1.telefoneWhatsApp || "", conviteWhatsapp: !!a_1.conviteWhatsapp });
    }
    var a = lerAcesso(nk, userId).a;
    return JSON.stringify({ telefone: a.telefoneWhatsApp || "", conviteWhatsapp: !!a.conviteWhatsapp });
};
function configR2(ctx, nk) {
    var c = {
        conta: ctx.env["R2_CONTA"] || "", chaveId: ctx.env["R2_CHAVE_ID"] || "", segredo: ctx.env["R2_CHAVE_SEGREDO"] || "",
        balde: ctx.env["R2_BALDE"] || "", objeto: ctx.env["R2_OBJETO_INSTALADOR"] || "",
    };
    if (modoTeste(ctx)) {
        // teste local: a rota teste_beta põe uma configuração falsa para conferir a assinatura do link
        var r = nk.storageRead([{ collection: COL_TESTE, key: "r2", userId: SISTEMA }]);
        if (r.length)
            c = r[0].value;
    }
    if (!c.conta || !c.chaveId || !c.segredo || !c.balde || !c.objeto)
        return null;
    return c;
}
/** download_link -> {url, expira}: link do instalador no R2, válido 15 min. Só com e-mail confirmado. */
var rpcDownloadLink = function (ctx, logger, nk, payload) {
    var userId = exigirLogin(ctx);
    if (!lerAcesso(nk, userId).a.emailConfirmado)
        throw falha("email_nao_confirmado", "Confirme seu e-mail para baixar o Pipa Verso.", 403);
    var c = configR2(ctx, nk);
    if (!c)
        throw falha("downloads_indisponiveis", "O download ainda não está disponível. Tente mais tarde.", 400);
    var agora = Date.now();
    var url = urlPreAssinada(nk, {
        chaveId: c.chaveId, segredo: c.segredo, regiao: "auto", host: c.conta + ".r2.cloudflarestorage.com",
        caminho: "/" + c.balde + "/" + c.objeto.replace(/^\/+/, ""), agoraMs: agora, expiraS: BETA.downloadS,
    });
    return JSON.stringify({ url: url, expira: Math.floor(agora / 1000) + BETA.downloadS });
};
/** beta_ativar {codigo} -> {ok:true}. 1 código = 1 conta, para sempre. 5 chutes errados por hora. */
var rpcBetaAtivar = function (ctx, logger, nk, payload) {
    var userId = exigirLogin(ctx);
    var p = pedidoBeta(payload);
    var acesso = lerAcesso(nk, userId);
    if (!acesso.a.emailConfirmado)
        throw falha("email_nao_confirmado", "Confirme seu e-mail antes. Mandamos um código de 6 números para ele.", 403);
    if (acesso.a.revogada)
        throw falha("conta_revogada", "O acesso desta conta ao beta foi encerrado.", 403);
    if (!lerConfigBeta(nk).c.aberto)
        throw falha("beta_fechado", "O beta está fechado agora. Avisaremos quando abrir de novo.", 403);
    if (acesso.a.beta)
        return ok(); // já está no beta: não gasta outro código
    var agora = agoraMs(ctx, nk);
    var rt = nk.storageRead([{ collection: COL_TENTATIVAS, key: "codigo", userId: userId }]);
    var tent = rt.length ? copia(rt[0].value) : { inicio: agora, erros: 0 };
    if (agora - tent.inicio >= 3600000)
        tent = { inicio: agora, erros: 0 };
    if (tent.erros >= BETA.tentativasBetaHora)
        throw falha("tentativas_esgotadas", "Muitas tentativas erradas. Espere 1 hora e tente de novo.", 429);
    var errou = function (slug, mensagem) {
        if (tent.erros === 0)
            tent.inicio = agora;
        tent.erros++;
        nk.storageWrite([{ collection: COL_TENTATIVAS, key: "codigo", userId: userId, value: tent, permissionRead: 0, permissionWrite: 0 }]);
        return falha(slug, mensagem, 400);
    };
    var codigo = normalizarCodigoBeta(p.codigo);
    if (!codigo)
        throw errou("codigo_invalido", "Código do beta inválido. Confira e tente de novo.");
    var chave = chaveCodigoBeta(ctx, nk, codigo);
    var rc = nk.storageRead([{ collection: COL_CODIGOS, key: chave, userId: SISTEMA }]);
    var cod = rc.length ? copia(rc[0].value) : null;
    if (!cod || cod.revogado)
        throw errou("codigo_invalido", "Código do beta inválido. Confira e tente de novo.");
    if (cod.usadoPor && cod.usadoPor !== userId)
        throw errou("codigo_usado", "Este código já foi usado por outra conta.");
    cod.usadoPor = userId;
    cod.usadoEm = Date.now();
    var a = acesso.a;
    a.beta = true;
    a.betaEm = cod.usadoEm;
    a.codigo = chave;
    a.lote = cod.lote;
    // código e conta na mesma gravação, com as versões lidas: dois jogadores com o mesmo código ao mesmo tempo, só um leva
    try {
        nk.storageWrite([
            { collection: COL_CODIGOS, key: chave, userId: SISTEMA, value: cod, version: rc[0].version, permissionRead: 0, permissionWrite: 0 },
            gravacaoAcesso(userId, a, acesso.versao),
        ]);
    }
    catch (e) {
        throw errou("codigo_usado", "Este código já foi usado por outra conta.");
    }
    return ok();
};
/** launcher_bilhete -> {bilhete, expira_em_s: 60}: só conta do beta. O launcher abre o jogo com --bilhete <bilhete>. */
var rpcLauncherBilhete = function (ctx, logger, nk, payload) {
    var userId = exigirLogin(ctx);
    travaBeta(ctx, nk, userId);
    var segredo = hexDeBytes(bytesAleatorios(nk, 32));
    nk.storageWrite([{
            collection: COL_BILHETES, key: userId, userId: SISTEMA, permissionRead: 0, permissionWrite: 0,
            value: { hash: nk.sha256Hash(segredo), expira: agoraMs(ctx, nk) + BETA.bilheteS * 1000 },
        }]);
    return JSON.stringify({ bilhete: userId + "." + segredo, expira_em_s: BETA.bilheteS });
};
// ---------------------------------------------------------------- admin (deploy/beta.sh, com o SEGREDO_SITE)
function todosOsCodigos(nk) {
    var lista = [];
    var cursor = undefined;
    for (var i = 0; i < 1000; i++) {
        var r = nk.storageList(SISTEMA, COL_CODIGOS, 100, cursor);
        for (var _i = 0, _a = r.objects || []; _i < _a.length; _i++) {
            var o = _a[_i];
            lista.push({ chave: o.key, c: o.value, versao: o.version });
        }
        if (!r.cursor)
            break;
        cursor = r.cursor;
    }
    return lista;
}
/**
 * admin_beta {segredo, acao, ...}:
 *   gerar {quantidade 1..500, lote}  -> {lote, codigos:[...]}  (o código em claro só aparece nesta resposta)
 *   listar {lote?}                    -> {aberto, versao_minima, codigos:[{dica, lote, criado, usado, por, quando, revogado}]}
 *   revogar {codigo} | {email}        -> tira o código (e a conta que o usou) ou a conta do beta
 *   abrir | fechar                    -> abre/fecha o beta para todos
 *   versao_minima {versao}            -> versão mínima do jogo que o launcher exige ("" = qualquer)
 */
var rpcAdminBeta = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    var acao = p.acao;
    if (acao === "gerar") {
        var n = inteiro(p.quantidade, "quantidade", 1, 500);
        var lote = texto(p.lote, "lote", 32);
        if (!/^[a-z0-9][a-z0-9_\-]{0,31}$/.test(lote))
            throw erro("lote: letras minúsculas, números, - e _", ERR_ARG);
        var codigos = [];
        for (var i = 0; i < n; i += 100) {
            for (var tentativa = 0;; tentativa++) {
                var parte = [], grav = [];
                for (var k = i; k < Math.min(n, i + 100); k++) {
                    var c = codigoBetaNovo(nk);
                    parte.push(c);
                    grav.push({
                        collection: COL_CODIGOS, key: chaveCodigoBeta(ctx, nk, c), userId: SISTEMA, version: "*", permissionRead: 0, permissionWrite: 0,
                        value: { lote: lote, dica: c.substring(c.length - 4), criado: Date.now() },
                    });
                }
                try {
                    nk.storageWrite(grav);
                    for (var _i = 0, parte_1 = parte; _i < parte_1.length; _i++) {
                        var c = parte_1[_i];
                        codigos.push(c);
                    }
                    break;
                }
                catch (e) {
                    if (tentativa >= 3)
                        throw e;
                } // código repetido (quase impossível): sorteia a leva de novo
            }
        }
        logger.info("admin_beta: %d códigos gerados no lote %s", codigos.length, lote);
        return ok({ lote: lote, codigos: codigos });
    }
    if (acao === "listar") {
        var cfg = lerConfigBeta(nk).c;
        var lista = todosOsCodigos(nk);
        if (typeof p.lote === "string" && p.lote)
            lista = lista.filter(function (x) { return x.c.lote === p.lote; });
        var ids = [];
        for (var _a = 0, lista_2 = lista; _a < lista_2.length; _a++) {
            var x = lista_2[_a];
            if (x.c.usadoPor && ids.indexOf(x.c.usadoPor) < 0)
                ids.push(x.c.usadoPor);
        }
        var contas_1 = {};
        for (var i = 0; i < ids.length; i += 100) {
            for (var _b = 0, _c = nk.accountsGetId(ids.slice(i, i + 100)); _b < _c.length; _b++) {
                var c = _c[_b];
                contas_1[c.user.userId] = { email: c.email || "", apelido: c.user.displayName || c.user.username };
            }
        }
        lista.sort(function (x, y) { return x.c.criado - y.c.criado; });
        return ok({
            aberto: cfg.aberto, versao_minima: cfg.versaoMinima,
            codigos: lista.map(function (x) {
                var por = x.c.usadoPor ? contas_1[x.c.usadoPor] : null;
                return {
                    dica: x.c.dica, lote: x.c.lote, criado: x.c.criado, usado: !!x.c.usadoPor, revogado: !!x.c.revogado, quando: x.c.usadoEm || 0,
                    por: x.c.usadoPor ? { id: x.c.usadoPor, email: por ? por.email : "", apelido: por ? por.apelido : "" } : null,
                };
            }),
        });
    }
    if (acao === "revogar") {
        if (typeof p.email === "string" && p.email) {
            var email = p.email.replace(/^\s+|\s+$/g, "").toLowerCase();
            var userId = contaPorEmail(nk, email);
            if (!userId)
                throw erro("nenhuma conta com este e-mail", ERR_NAO_ACHOU);
            var a = alterarAcesso(nk, userId, function (x) { x.beta = false; x.revogada = true; x.revogadaEm = Date.now(); });
            if (a.codigo) {
                var rc_1 = nk.storageRead([{ collection: COL_CODIGOS, key: a.codigo, userId: SISTEMA }]);
                if (rc_1.length && !rc_1[0].value.revogado) {
                    var c_2 = copia(rc_1[0].value);
                    c_2.revogado = true;
                    c_2.revogadoEm = Date.now();
                    nk.storageWrite([{ collection: COL_CODIGOS, key: a.codigo, userId: SISTEMA, value: c_2, permissionRead: 0, permissionWrite: 0 }]);
                }
            }
            return ok({ revogado: "conta", userId: userId });
        }
        var codigo = normalizarCodigoBeta(p.codigo);
        if (!codigo)
            throw erro("informe o código (PV-XXXX-XXXX) ou o e-mail", ERR_ARG);
        var chave_1 = chaveCodigoBeta(ctx, nk, codigo);
        var rc = nk.storageRead([{ collection: COL_CODIGOS, key: chave_1, userId: SISTEMA }]);
        if (!rc.length)
            throw erro("código não existe", ERR_NAO_ACHOU);
        var c = copia(rc[0].value);
        c.revogado = true;
        c.revogadoEm = Date.now();
        nk.storageWrite([{ collection: COL_CODIGOS, key: chave_1, userId: SISTEMA, value: c, permissionRead: 0, permissionWrite: 0 }]);
        if (c.usadoPor)
            alterarAcesso(nk, c.usadoPor, function (x) { if (x.codigo === chave_1)
                x.beta = false; });
        return ok({ revogado: "codigo", lote: c.lote, usadoPor: c.usadoPor || "" });
    }
    if (acao === "abrir" || acao === "fechar" || acao === "versao_minima" || acao === "estado") {
        var l = lerConfigBeta(nk);
        if (acao === "estado")
            return ok({ aberto: l.c.aberto, versao_minima: l.c.versaoMinima });
        if (acao === "abrir")
            l.c.aberto = true;
        if (acao === "fechar")
            l.c.aberto = false;
        if (acao === "versao_minima") {
            if (typeof p.versao !== "string" || !/^[0-9A-Za-z.\-]{0,32}$/.test(p.versao))
                throw erro("versão inválida (ex.: 0.1.0)", ERR_ARG);
            l.c.versaoMinima = p.versao;
        }
        nk.storageWrite([{ collection: COL_BETA, key: "estado", userId: SISTEMA, value: l.c, permissionRead: 0, permissionWrite: 0 }]);
        logger.info("admin_beta: %s (aberto=%s, versão mínima=%s)", acao, String(l.c.aberto), l.c.versaoMinima);
        return ok({ aberto: l.c.aberto, versao_minima: l.c.versaoMinima });
    }
    throw erro("acao: gerar, listar, revogar, abrir, fechar, versao_minima ou estado", ERR_ARG);
};
// ---------------------------------------------------------------- só no teste local (TESTE_RELOGIO=1)
/**
 * teste_beta {segredo (SEGREDO_SITE), acao}: "relogio" {agora: ms | null} adianta o relógio do beta; "codigo" {email, tipo}
 * lê o último código mandado; "r2" {config | null} põe uma configuração falsa do R2; "sigv4" confere a assinatura com o
 * exemplo da AWS. Em produção (sem TESTE_RELOGIO=1) a rota recusa tudo.
 */
var rpcTesteBeta = function (ctx, logger, nk, payload) {
    if (!modoTeste(ctx))
        throw erro("não permitido", ERR_PROIBIDO);
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    if (p.acao === "relogio") {
        var ms = typeof p.agora === "number" ? p.agora - Date.now() : 0;
        nk.storageWrite([{ collection: COL_TESTE, key: "deslocamento", userId: SISTEMA, value: { ms: ms }, permissionRead: 0, permissionWrite: 0 }]);
        return ok({ deslocamento: ms });
    }
    if (p.acao === "codigo") {
        var r = nk.storageRead([{ collection: COL_TESTE, key: chaveSegura(nk, "codigo:" + p.tipo + ":" + String(p.email).toLowerCase()), userId: SISTEMA }]);
        if (!r.length)
            throw erro("nenhum código", ERR_NAO_ACHOU);
        return ok({ codigo: r[0].value.codigo });
    }
    if (p.acao === "r2") {
        if (p.config)
            nk.storageWrite([{ collection: COL_TESTE, key: "r2", userId: SISTEMA, value: p.config, permissionRead: 0, permissionWrite: 0 }]);
        else
            nk.storageDelete([{ collection: COL_TESTE, key: "r2", userId: SISTEMA }]);
        return ok();
    }
    if (p.acao === "sigv4")
        return ok(vetorAwsSigV4(nk));
    throw erro("acao inválida", ERR_ARG);
};
// Modo Online, decisões do Eduardo de 01/12/2026 (tools/online/modos/LEIA-ME.md):
//  - decisão 3: apelidos do Digo reservados (cadastro do site e troca de apelido), com a marca de conta oficial para o futuro;
//  - decisão 6: a mochila básica é conquistada na missão de boas-vindas da Dona Cida, uma vez por conta;
//  - decisão 8: o que faltava das lojas do jogo no servidor (cores do carretel e a pipa básica grátis da Reelo Pipas).
// ------------------------------------------------------------ apelidos reservados (decisão 3)
/**
 * Formas comparáveis de um apelido: (1) normalizar() do filtro do chat (minúsculas, sem acento, 0→o 1→i 3→e 4→a 5→s 7→t
 * @→a $→s) e só letras; (2) sem acento e sem nenhum número (Digo123 → digo). Nas duas, letras repetidas juntas viram uma
 * ("Diiigo", "Reelo" → "digo", "relo").
 */
function formasApelido(n) {
    var juntar = function (t) { return t.replace(/(.)\1+/g, "$1"); };
    var f1 = juntar(normalizar(n).replace(/[^a-z]/g, ""));
    var semAcento = "";
    for (var i = 0; i < n.length; i++) {
        var c = n.charAt(i).toLowerCase();
        var k = NORM_DE.indexOf(c);
        semAcento += k >= 0 && k < NORM_DE.length - 8 ? NORM_PARA.charAt(k) : c; // só as letras acentuadas (os 8 últimos são números/símbolos)
    }
    var f2 = juntar(semAcento.replace(/[^a-z]/g, ""));
    return f1 === f2 ? [f1] : [f1, f2];
}
/** O apelido imita um nome reservado (CONFIG.nomesReservados)? */
function apelidoReservado(n) {
    for (var _i = 0, _a = formasApelido(n); _i < _a.length; _i++) {
        var f = _a[_i];
        if (CONFIG.nomesReservados.indexOf(f) >= 0)
            return true;
        for (var _b = 0, _c = CONFIG.nomesReservadosDentro; _b < _c.length; _b++) {
            var d = _c[_b];
            if (f.indexOf(d) >= 0)
                return true;
        }
    }
    return false;
}
/** Reservado e a conta não é a oficial (Perfil.contaOficial, só o deploy/moderar.sh liga). userId "" = conta nova (cadastro). */
function apelidoProibidoPara(nk, userId, n) {
    if (!apelidoReservado(n))
        return false;
    return !(userId && lerPerfil(nk, userId).contaOficial === true);
}
// ------------------------------------------------------------ missão de boas-vindas: a mochila (decisão 6)
var CHAVE_BOAS_VINDAS = "boas_vindas";
var ID_MOV_BOAS_VINDAS = "missao:boas_vindas";
function lerBoasVindas(nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_BOAS_VINDAS, userId: userId }]);
    return r.length ? { b: copia(r[0].value), versao: r[0].version } : { b: { aceitaEm: 0, concluidaEm: 0 }, versao: "*" };
}
/** A conta já tem a mochila básica (contas de antes de 01/12/2026 nasceram com ela). */
function temMochila(inv) {
    return temItem(inv, CONFIG.mochilaBasica);
}
function resumoBoasVindas(ctx, nk, userId) {
    var b = lerBoasVindas(nk, userId).b;
    var concluida = b.concluidaEm > 0 || temMochila(lerInventario(nk, userId).inv);
    var falta = b.aceitaEm > 0 && !concluida ? Math.max(0, Math.ceil((b.aceitaEm + CONFIG.boasVindasMinSegundos * 1000 - agoraMs(ctx, nk)) / 1000)) : 0;
    return { aceita: b.aceitaEm > 0, concluida: concluida, faltamSegundos: falta };
}
/** Jogador fala com a Dona Cida e aceita a missão de boas-vindas (uma vez; repetir não muda a hora do aceite). */
var rpcBoasVindasAceitar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    var _a = lerBoasVindas(nk, userId), b = _a.b, versao = _a.versao;
    if (!temMochila(lerInventario(nk, userId).inv) && b.aceitaEm === 0) {
        b.aceitaEm = agoraMs(ctx, nk);
        try {
            nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_BOAS_VINDAS, userId: userId, value: b, version: versao, permissionRead: 1, permissionWrite: 0 }]);
        }
        catch (e) { /* outro aceite chegou junto: vale o dele */ }
    }
    return ok({ boasVindas: resumoBoasVindas(ctx, nk, userId) });
};
/**
 * Jogador voltou à Dona Cida com a encomenda: recebe a mochila básica e já sai vestindo. Só a própria conta que aceitou
 * (o estado é da conta), só depois de CONFIG.boasVindasMinSegundos e uma vez só (movimento "missao:boas_vindas").
 */
var rpcBoasVindasConcluir = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    var _a = lerBoasVindas(nk, userId), b = _a.b, versao = _a.versao;
    var _b = lerInventario(nk, userId), inv = _b.inv, vInv = _b.versao;
    if (b.concluidaEm > 0 || temMochila(inv) || movimentoExiste(nk, userId, ID_MOV_BOAS_VINDAS))
        return ok({ recebida: false, itens: inv.itens, visual: lerVisual(nk, userId), boasVindas: resumoBoasVindas(ctx, nk, userId) });
    if (!b.aceitaEm)
        throw erro("Fale com a Dona Cida primeiro: ela tem uma encomenda para você buscar.", ERR_CONDICAO);
    if (agoraMs(ctx, nk) - b.aceitaEm < CONFIG.boasVindasMinSegundos * 1000)
        throw erro("Ainda falta buscar a encomenda da Dona Cida na Reelo Wear.", ERR_CONDICAO);
    inv.itens.push(CONFIG.mochilaBasica);
    b.concluidaEm = agoraMs(ctx, nk);
    var vis = lerVisual(nk, userId);
    vis.bag = CONFIG.mochilaBasica;
    var feito = movimentar(nk, logger, {
        userId: userId, id: ID_MOV_BOAS_VINDAS, coins: 0, rubis: 0, motivo: "missão de boas-vindas: mochila básica",
        gravar: [
            gravacaoInventario(userId, inv, vInv),
            { collection: COL_JOGADOR, key: CHAVE_BOAS_VINDAS, userId: userId, value: b, version: versao, permissionRead: 1, permissionWrite: 0 },
            { collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: vis, permissionRead: 2, permissionWrite: 0 },
        ],
    });
    return ok({ recebida: feito, itens: lerInventario(nk, userId).inv.itens, visual: lerVisual(nk, userId), boasVindas: resumoBoasVindas(ctx, nk, userId) });
};
// ------------------------------------------------------------ cores do carretel (Demo/CoresCarretel.cs)
function corCarretel(v) {
    if (typeof v !== "string" || CONFIG.carretelCores.indexOf(v) < 0)
        throw erro("Cor desconhecida.", ERR_ARG);
    return v;
}
function temCorCarretel(e, cor) {
    return cor === CONFIG.carretelCorOriginal || (e.coresCarretel || []).indexOf(cor) >= 0;
}
/** CoresCarretel.Comprar: 100 Reelo Coins, compra uma vez e já equipa. Pedido: { cor, pedidoId }. Resposta: { comprado, saldo, equip }. */
var rpcCarretelCorComprar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var cor = corCarretel(p.cor);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perfil = garantirConta(nk, logger, userId);
    var idMov = "carretel_cor:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    if (temCorCarretel(inv.equip, cor))
        throw erro("Essa cor de carretel já é sua.", ERR_JA_EXISTE);
    lojaConferirSaldo(nk, userId, CONFIG.precoCorCarretel, false);
    inv.equip.coresCarretel = (inv.equip.coresCarretel || []).concat([cor]);
    inv.equip.corCarretel = cor;
    var feito = lojaCobrar(nk, logger, userId, perfil, idMov, CONFIG.precoCorCarretel, false, "cor do carretel " + cor, [gravacaoInventario(userId, inv, versao)]);
    return ok({ comprado: feito, preco: CONFIG.precoCorCarretel, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
/** CoresCarretel.Equipar: grátis, só cor que o jogador tem. Pedido: { cor }. Resposta: { equip }. */
var rpcCarretelCorEquipar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var cor = corCarretel(lerPedido(payload).cor);
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    if (!temCorCarretel(inv.equip, cor))
        throw erro("Compre essa cor de carretel primeiro.", ERR_CONDICAO);
    inv.equip.corCarretel = cor;
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: inv.equip });
};
// ------------------------------------------------------------ pipa básica grátis (Equip.PegarPipaGratis, Equipamento.cs:139-153)
var EQ_ORIGEM_GRATIS = "loja_gratis";
var EQ_NOME_PIPA_GRATIS = "Pipa quadrada básica";
/**
 * Sem nenhuma pipa inteira (não rasgada) na bag, a Reelo Pipas dá a quadrada básica montada; o nível acompanha o carretel
 * equipado (maior entre carretel e linha, menos 1, de 1 a 9). A grátis antiga deixada na loja some. Pedido: { pedidoId }.
 * Resposta: { pipa, mensagem, equip }.
 */
var rpcEquipPipaGratis = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var pedidoId = texto(lerPedido(payload).pedidoId, "pedidoId", 64);
    garantirConta(nk, logger, userId);
    var idMov = "pipa_gratis:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ pipa: null, repetido: true, mensagem: "", equip: e });
    for (var _i = 0, _b = e.itens; _i < _b.length; _i++) {
        var it = _b[_i];
        if (it.tipo === "pipa" && it.local === "bag" && !it.rasgada)
            throw erro("Você já tem pipa na bag. A básica grátis é para quem ficou sem pipa.", ERR_CONDICAO);
    }
    var velhas = e.itens.filter(function (i) { return i.tipo === "pipa" && i.origem === EQ_ORIGEM_GRATIS && i.local === "loja"; }).map(function (i) { return i.uid; });
    e.itens = e.itens.filter(function (i) { return velhas.indexOf(i.uid) < 0 && velhas.indexOf(i.dentro) < 0; });
    var c = eqDe(e, e.carretel);
    var lc = eqLinhaNoCarretel(e, c);
    var maior = c ? Math.max(c.nivel, lc ? lc.nivel : c.nivel) : 1;
    var nivel = Math.max(1, Math.min(9, maior - 1));
    var p = eqCriarPipa(e, nivel, EQ_ORIGEM_GRATIS, EQ_NOME_PIPA_GRATIS);
    var atual = eqDe(e, e.pipa);
    if (!atual || atual.rasgada || atual.local !== "bag") {
        var compativel = true;
        try {
            eqConferirCompativel(e, p, c);
        }
        catch (er) {
            compativel = false;
        }
        if (compativel)
            e.pipa = p.uid;
    }
    var mensagem = e.pipa === p.uid ? EQ_NOME_PIPA_GRATIS + " (nível " + nivel + ") é sua e já está equipada." : EQ_NOME_PIPA_GRATIS + " (nível " + nivel + ") está na sua bag.";
    var feito = movimentar(nk, logger, { userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa básica grátis", gravar: [gravacaoInventario(userId, inv, versao)] });
    return ok({ pipa: feito ? p : null, mensagem: feito ? mensagem : "", equip: lerInventario(nk, userId).inv.equip });
};
// 02/12/2026 (lote 02/12, item 07): pipa cortada caída no mapa, no Modo Online (porte do Equip.MandarParaChao/PegarDoChao/
// LevadaDoChao de Historia/Equipamento.cs). Eduardo: "se não for buscar ela deve ficar no mapa pra qualquer um pegar ... acabou o
// tempo qualquer jogador pode pegar, mas se tiver com skin comprada a skin volta pro dono e o resto da pipa fica com o outro cara
// dentro dos níveis permitidos que é de graça".
//   equip_pipa_caiu         o dono avisa que a pipa equipada foi cortada e caiu em (x, y, z): sai do equipamento ("chao") com prazo.
//   equip_linha_abandonar   desconta uma vez o trecho abandonado da linha usada na queda.
//   equip_pipa_chao_pegar   o dono pega a dele de volta (a qualquer momento, enquanto ninguém levou): volta inteira, sem custo.
//   pipa_chao_lista         as pipas caídas de OUTROS jogadores com o prazo vencido (para aparecerem no mapa de quem está jogando).
//   pipa_chao_pegar_outro   outro jogador pega uma caída vencida: o dono perde a pipa (a skin comprada continua na coleção dele) e
//                           quem pegou ganha a quadrada básica no nível grátis (o mesmo da pipa grátis da Reelo Pipas).
// Só o dono pode avisar a queda da PRÓPRIA pipa (ninguém derruba a pipa dos outros por aqui). O índice global (coleção pipas_chao,
// dono SISTEMA) guarda onde está cada caída; o inventário do dono continua sendo a verdade.
var COL_PIPAS_CHAO = "pipas_chao";
/** Equip.ChaoSegundos: só o dono pega por 5 min (Bíblia P1). */
var CHAO_SEGUNDOS = 300;
var ORIGEM_ACHADA = "achada_no_chao";
function chaoChave(dono, uid) { return dono + "_" + uid; }
function chaoNumero(v, nome) {
    if (typeof v !== "number" || !isFinite(v) || Math.abs(v) > 100000)
        throw erro(nome + " inválido", ERR_ARG);
    return v;
}
function chaoAgora() { return Math.floor(Date.now() / 1000); }
/** Nível da pipa grátis (online.ts rpcEquipPipaGratis): maior entre carretel e linha equipados, menos 1, de 1 a 9. */
function chaoNivelGratis(e) {
    var c = eqDe(e, e.carretel);
    var lc = eqLinhaNoCarretel(e, c);
    var maior = c ? Math.max(c.nivel, lc ? lc.nivel : c.nivel) : 1;
    return Math.max(1, Math.min(9, maior - 1));
}
/** Protegida (P2: um componente protegido protege a pipa), campeão ou da campanha: ninguém fica com ela. */
function chaoPodeSerLevada(e, p) {
    if (p.protegido || p.origem === "torneio_campeao" || p.origem === "campanha")
        return false;
    for (var _i = 0, _a = eqComponentesDe(e, p); _i < _a.length; _i++) {
        var c = _a[_i];
        if (c.protegido)
            return false;
    }
    return true;
}
function chaveLinhaQueda(nk, userId, quedaId) {
    return { collection: "linha_queda", userId: userId, key: nk.sha256Hash(quedaId) };
}
/** Mantém o saldo em milímetros durante a conta e preserva a capacidade da linha. */
function descontarLinhaMm(linha, perdaMm) {
    var saldo = Math.max(0, Math.round(linha.metros * 1000) - perdaMm);
    if (perdaMm > 0) {
        linha.metrosCheio = eqLinhaCheia(linha);
        linha.metros = saldo / 1000;
    }
    return saldo;
}
/** Pedido: { pedidoId, uid?, x, y, z, perdaMm? }. Resposta: { pipa, fim, equip }. */
var rpcEquipPipaCaiu = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var perdaMm = p.perdaMm === undefined ? 0 : inteiro(p.perdaMm, "perdaMm", 0, 10000000);
    var x = chaoNumero(p.x, "x"), y = chaoNumero(p.y, "y"), z = chaoNumero(p.z, "z");
    // teste local (TESTE_RELOGIO=1): prazo curto para o teste não esperar 5 minutos
    var prazo = ctx.env["TESTE_RELOGIO"] === "1" && typeof p.prazoTeste === "number" ? Math.max(0, Math.floor(p.prazoTeste)) : CHAO_SEGUNDOS;
    var idMov = "pipa_caiu:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ pipa: null, repetido: true, equip: lerInventario(nk, userId).inv.equip });
    var pipa = eqDe(e, typeof p.uid === "string" && p.uid ? p.uid : e.pipa);
    if (!pipa || pipa.tipo !== "pipa" || (pipa.local !== "bag" && pipa.local !== "bau"))
        throw erro("Pipa não encontrada na bag.", ERR_CONDICAO);
    var fim = chaoAgora() + prazo;
    var linha = eqLinhaNoCarretel(e, eqDe(e, e.carretel));
    var recibo = {
        linhaUid: linha ? linha.uid : "", limiteMm: linha ? descontarLinhaMm(linha, perdaMm) : 0, abandonada: false,
    };
    eqMoverPipa(e, pipa, "chao");
    pipa.chaoX = x;
    pipa.chaoY = y;
    pipa.chaoZ = z;
    pipa.chaoFim = fim;
    if (e.pipa === pipa.uid)
        e.pipa = "";
    var indice = { dono: userId, uid: pipa.uid, x: x, y: y, z: z, fim: fim, nome: pipa.nome };
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa caiu " + pipa.uid,
        gravar: [gravacaoInventario(userId, inv, versao), __assign(__assign({}, chaveLinhaQueda(nk, userId, pedidoId)), { value: recibo, version: "*", permissionRead: 0, permissionWrite: 0 }), { collection: COL_PIPAS_CHAO, key: chaoChave(userId, pipa.uid), userId: SISTEMA, value: indice, permissionRead: 0, permissionWrite: 0 }],
    });
    return ok({ pipa: feito ? pipa : null, fim: fim, equip: lerInventario(nk, userId).inv.equip });
};
/** Pedido: { pedidoId, quedaId, metrosMm }. O saldo após a queda limita o abandono mesmo após recarga. */
var rpcEquipLinhaAbandonar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var quedaId = texto(p.quedaId, "quedaId", 64);
    var metrosMm = inteiro(p.metrosMm, "metrosMm", 1, Number.MAX_SAFE_INTEGER);
    var chave = chaveLinhaQueda(nk, userId, quedaId);
    var registro = nk.storageRead([chave])[0];
    if (!registro)
        throw erro("Queda não encontrada.", ERR_NAO_ACHOU);
    var recibo = registro.value;
    var id = "linha_abandonar:" + nk.sha256Hash(pedidoId);
    if (recibo.abandonada || movimentoExiste(nk, userId, id))
        return ok({ repetido: true, equip: lerInventario(nk, userId).inv.equip });
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var linha = eqDe(inv.equip, recibo.linhaUid);
    if (linha && linha.tipo === "linha")
        descontarLinhaMm(linha, Math.min(metrosMm, recibo.limiteMm));
    // A versão do recibo impede dois abandonos concorrentes com pedidos diferentes.
    try {
        movimentar(nk, logger, {
            userId: userId,
            id: id,
            coins: 0, rubis: 0, motivo: "abandono de linha " + recibo.linhaUid,
            gravar: [gravacaoInventario(userId, inv, versao), __assign(__assign({}, chave), { value: __assign(__assign({}, recibo), { abandonada: true }), version: registro.version, permissionRead: 0, permissionWrite: 0 })],
        });
    }
    catch (err) {
        var atual = nk.storageRead([chave])[0];
        if (!atual || !atual.value.abandonada)
            throw err;
    }
    return ok({ equip: lerInventario(nk, userId).inv.equip });
};
/** O dono pega a dele. Pedido: { pedidoId, uid }. Resposta: { destino, equip }. */
var rpcEquipPipaChaoPegar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var uid = texto(p.uid, "uid", 32);
    var idMov = "pipa_chao_pegar:" + pedidoId;
    var _a = lerInventario(nk, userId), inv = _a.inv, versao = _a.versao;
    var e = inv.equip;
    if (movimentoExiste(nk, userId, idMov))
        return ok({ destino: "", repetido: true, equip: e });
    var pipa = eqDe(e, uid);
    if (!pipa || pipa.local !== "chao")
        throw erro("Essa pipa não está mais caída no mapa: outro jogador levou.", ERR_CONDICAO);
    var semPipa = eqDe(e, e.pipa) === null;
    var destino = semPipa ? "bag" : eqLocalParaNovo(e, "pipa");
    eqMoverPipa(e, pipa, destino);
    if (semPipa && destino === "bag")
        e.pipa = pipa.uid;
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa do chão " + uid,
        gravar: [gravacaoInventario(userId, inv, versao)],
        apagar: [{ collection: COL_PIPAS_CHAO, key: chaoChave(userId, uid), userId: SISTEMA }],
    });
    return ok({ destino: feito ? destino : "", equip: lerInventario(nk, userId).inv.equip });
};
/** Caídas de outros jogadores com o prazo vencido (até 50). Pedido: {}. Resposta: { pipas: [{ dono, uid, x, y, z, nome }] }. */
var rpcPipaChaoLista = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var agora = chaoAgora();
    var lista = [];
    var r = nk.storageList(SISTEMA, COL_PIPAS_CHAO, 100, "");
    for (var _i = 0, _a = (r.objects || []); _i < _a.length; _i++) {
        var o = _a[_i];
        var v = o.value;
        if (!v || v.dono === userId || v.fim > agora)
            continue;
        lista.push(v);
        if (lista.length >= 50)
            break;
    }
    return ok({ pipas: lista });
};
/**
 * Outro jogador pega uma caída vencida. Pedido: { pedidoId, dono, uid }. Resposta: { pipa, skinFicouComDono, mensagem, equip }.
 * Protegida/campanha: ninguém leva — volta para o dono (bag ou baú) e quem tentou não ganha nada.
 */
var rpcPipaChaoPegarOutro = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var dono = texto(p.dono, "dono", 64);
    var uid = texto(p.uid, "uid", 32);
    if (dono === userId)
        throw erro("Essa pipa é sua: pegue pela sua pipa caída.", ERR_ARG);
    var idMov = "pipa_chao_outro:" + pedidoId;
    var meu = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov))
        return ok({ pipa: null, repetido: true, mensagem: "", equip: meu.inv.equip });
    var dele = lerInventario(nk, dono);
    var ed = dele.inv.equip;
    var pipa = eqDe(ed, uid);
    if (!pipa || pipa.local !== "chao")
        throw erro("Alguém já pegou essa pipa.", ERR_CONDICAO);
    if ((pipa.chaoFim || 0) > chaoAgora())
        throw erro("O dono ainda tem tempo para buscar essa pipa.", ERR_CONDICAO);
    var apagar = [{ collection: COL_PIPAS_CHAO, key: chaoChave(dono, uid), userId: SISTEMA }];
    var mensagem = "", nova = null, skin = "";
    if (!chaoPodeSerLevada(ed, pipa)) {
        // protegida: volta para o dono (bag se couber, senão baú), sem equipar (ele pode estar com outra)
        var semPipa = eqDe(ed, ed.pipa) === null;
        var destino = semPipa ? "bag" : eqLocalParaNovo(ed, "pipa");
        eqMoverPipa(ed, pipa, destino);
        if (semPipa && destino === "bag")
            ed.pipa = pipa.uid;
        mensagem = "Essa pipa é protegida: ela voltou para o dono.";
    }
    else {
        skin = pipa.skin || "";
        if (skin && ed.skins.indexOf(skin) < 0)
            ed.skins.push(skin); // a skin comprada fica com o dono
        ed.itens = ed.itens.filter(function (i) { return i.uid !== uid && i.dentro !== uid; });
        if (ed.pipa === uid)
            ed.pipa = "";
        var em = meu.inv.equip;
        nova = eqCriarPipa(em, chaoNivelGratis(em), ORIGEM_ACHADA, "Pipa achada no chão", eqLocalParaNovo(em, "pipa"));
        mensagem = "Você pegou a pipa caída: " + nova.nome + " (nível " + nova.nivel + ") " + (nova.local === "bag" ? "está na sua bag." : "foi para o baú do seu quarto.");
    }
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa achada " + dono + "/" + uid,
        gravar: [gravacaoInventario(userId, meu.inv, meu.versao), gravacaoInventario(dono, dele.inv, dele.versao)],
        apagar: apagar,
    });
    return ok({ pipa: feito ? nova : null, skinFicouComDono: skin, mensagem: feito ? mensagem : "", equip: lerInventario(nk, userId).inv.equip });
};
// Moderação (Eduardo, 01/12/2026, decisão 7), pela minuta dos Termos (PipaVerso_Termos_e_Privacidade_Advogado.html, seção 11):
// "Quem descumprir estes Termos pode receber aviso, silêncio no chat, suspensão ou banimento, conforme a gravidade. Em caso de
// banimento por trapaça ou fraude, os itens, Coins e Rubis da conta são perdidos."
//
// Só o deploy/moderar.sh chama (http_key + SEGREDO_SITE, como o admin_beta). Tudo vai para o histórico da conta (quem, quando,
// motivo). O jogador vê os avisos e os prazos no conta_estado (campo "moderacao").
//   avisar     {motivo}                 aviso que aparece no jogo
//   silenciar  {motivo, horas}          não manda mensagem no chat até a hora (horas 0 = tira o silêncio)
//   suspender  {motivo, dias}           não entra no jogo, no launcher nem no chat até a data; derruba as sessões (dias 0 = tira)
//   banir      {motivo, tipo}           bloqueia o login (ban do próprio Nakama) e derruba as sessões. tipo "trapaca" ou "fraude":
//                                       zera Coins e Rubis, apaga itens, equipamento e compras das lojas (Termos, seção 11);
//                                       tipo "conduta": só bloqueia. O que foi tirado fica guardado no histórico.
//   desbanir   {motivo, restaurar?}     só para engano: libera o login; restaurar: true devolve o que o banimento tirou
//   historico  {}                       o histórico da conta e a situação de agora
//   oficial    {motivo, ligar}          marca de conta oficial (decisão 3: no futuro, a conta do Digo usa os apelidos reservados)
// Conta: {email} ou {userId}. Todas (menos historico) exigem {quem} (quem está moderando) e {motivo}.
var COL_MODERACAO = "moderacao"; // da conta, chave "estado": avisos, silêncio, suspensão, banimento (só o servidor lê)
var COL_MOD_HISTORICO = "moderacao_historico"; // da conta, uma chave por ação (só o servidor lê)
var MOD_TIPOS_BAN = ["trapaca", "fraude", "conduta"];
var MOD_MAX_HORAS = 24 * 30, MOD_MAX_DIAS = 365;
function lerModeracao(nk, userId) {
    var r = nk.storageRead([{ collection: COL_MODERACAO, key: "estado", userId: userId }]);
    var m = r.length ? copia(r[0].value) : { avisos: [], silenciadoAte: 0, suspensoAte: 0 };
    m.avisos = m.avisos || [];
    return { m: m, versao: r.length ? r[0].version : "*" };
}
function gravacaoModeracao(userId, m, versao) {
    return { collection: COL_MODERACAO, key: "estado", userId: userId, value: m, version: versao, permissionRead: 0, permissionWrite: 0 };
}
/** Data e hora de Brasília para as mensagens ao jogador ("05/12/2026 às 14:30"). */
function dataBrasilia(ms) {
    var d = new Date(ms + CONFIG.fusoMinutos * 60000);
    var z = function (n) { return (n < 10 ? "0" : "") + n; };
    return z(d.getUTCDate()) + "/" + z(d.getUTCMonth() + 1) + "/" + d.getUTCFullYear() + " às " + z(d.getUTCHours()) + ":" + z(d.getUTCMinutes());
}
/** Parte da trava geral (travaBeta): conta suspensa ou banida não usa nada do jogo. */
function travaModeracao(ctx, nk, m) {
    if (!m)
        return;
    if (m.banido)
        throw falha("conta_banida", "Esta conta foi banida por descumprir os Termos de Uso. Para recorrer, escreva para o suporte.", 403);
    if (m.suspensoAte && m.suspensoAte > agoraMs(ctx, nk))
        throw falha("conta_suspensa", "Sua conta está suspensa até " + dataBrasilia(m.suspensoAte) + " (horário de Brasília)." + (m.motivoSuspensao ? " Motivo: " + m.motivoSuspensao : ""), 403);
}
/** O que o jogo mostra (conta_estado.moderacao): avisos não lidos e os prazos que ainda valem. */
function resumoModeracao(ctx, nk, userId) {
    var m = lerModeracao(nk, userId).m;
    var agora = agoraMs(ctx, nk);
    return {
        avisos: m.avisos.filter(function (a) { return !a.lido; }).map(function (a) { return { id: a.id, motivo: a.motivo, quando: a.quando }; }),
        silenciadoAte: m.silenciadoAte > agora ? m.silenciadoAte : 0,
        suspensoAte: m.suspensoAte > agora ? m.suspensoAte : 0,
    };
}
/** Chat: silenciado não manda mensagem (lê normalmente). */
function conferirSilencio(ctx, nk, userId) {
    var m = lerModeracao(nk, userId).m;
    if (m.silenciadoAte > agoraMs(ctx, nk))
        throw erro("Você está sem chat até " + dataBrasilia(m.silenciadoAte) + " (horário de Brasília), por decisão da moderação.", ERR_PROIBIDO);
}
/** Jogador viu os avisos (o jogo chama depois de mostrar). */
var rpcModeracaoAvisosLidos = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    for (var i = 0; i < 5; i++) {
        var _a = lerModeracao(nk, userId), m = _a.m, versao = _a.versao;
        if (!m.avisos.some(function (a) { return !a.lido; }))
            break;
        for (var _i = 0, _b = m.avisos; _i < _b.length; _i++) {
            var a = _b[_i];
            a.lido = true;
        }
        try {
            nk.storageWrite([gravacaoModeracao(userId, m, versao)]);
            break;
        }
        catch (e) { /* mudou junto: lê de novo */ }
    }
    return ok();
};
// ------------------------------------------------------------ admin (deploy/moderar.sh)
function contaAlvo(nk, p) {
    if (typeof p.userId === "string" && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(p.userId)) {
        if (nk.accountsGetId([p.userId]).length === 0)
            throw erro("nenhuma conta com este id", ERR_NAO_ACHOU);
        return p.userId;
    }
    if (typeof p.email === "string" && p.email) {
        var id = contaPorEmail(nk, p.email.replace(/^\s+|\s+$/g, "").toLowerCase());
        if (!id)
            throw erro("nenhuma conta com este e-mail", ERR_NAO_ACHOU);
        return id;
    }
    throw erro("informe a conta: email ou userId", ERR_ARG);
}
function historicoDe(nk, userId) {
    var lista = [];
    var cursor = undefined;
    for (var i = 0; i < 100; i++) {
        var r = nk.storageList(userId, COL_MOD_HISTORICO, 100, cursor);
        for (var _i = 0, _a = r.objects || []; _i < _a.length; _i++) {
            var o = _a[_i];
            lista.push(o.value);
        }
        if (!r.cursor)
            break;
        cursor = r.cursor;
    }
    lista.sort(function (a, b) { return a.quando - b.quando; });
    return lista;
}
function chavesLojas(nk) {
    var d = dadosLojas(nk);
    return LOJAS_MANOBRAS.map(function (n) { return d[n].chave; });
}
/** Zera Coins e Rubis, apaga itens, equipamento e as compras das lojas (manobras, peças, visual). Tudo num movimento só. */
function confiscar(nk, logger, userId, idMov) {
    var saldo = saldoDe(nk, userId);
    var leituras = [{ collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId }, { collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId }];
    for (var _i = 0, _a = chavesLojas(nk); _i < _a.length; _i++) {
        var k = _a[_i];
        leituras.push({ collection: COL_JOGADOR, key: k, userId: userId });
    }
    var r = nk.storageRead(leituras);
    var c = { coins: saldo.coins, rubis: saldo.rubis, inventario: null, visual: null, lojas: {} };
    var apagar = [];
    for (var _b = 0, r_3 = r; _b < r_3.length; _b++) {
        var o = r_3[_b];
        if (o.key === CHAVE_INVENTARIO)
            c.inventario = copia(o.value);
        else if (o.key === CHAVE_VISUAL)
            c.visual = copia(o.value);
        else {
            c.lojas[o.key] = copia(o.value);
            apagar.push({ collection: COL_JOGADOR, key: o.key, userId: userId });
        }
    }
    var vazio = { itens: [], equip: { itens: [], pipa: "", carretel: "", maiorNivel: 1, nivelBau: 1, proxUid: 1, skins: [], coresCarretel: [], corCarretel: "" }, semTroca: [] };
    movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -saldo.coins, rubis: -saldo.rubis, motivo: "banimento: itens, Coins e Rubis perdidos (Termos, seção 11)",
        gravar: [
            { collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId, value: vazio, permissionRead: 1, permissionWrite: 0 },
            { collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: visualInicial(), permissionRead: 2, permissionWrite: 0 },
        ],
        apagar: apagar,
    });
    return c;
}
/** Devolve o que o banimento tirou (desbanir por engano, com restaurar: true). */
function devolverConfisco(nk, logger, userId, c, idMov) {
    var gravar = [];
    if (c.inventario)
        gravar.push({ collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId, value: c.inventario, permissionRead: 1, permissionWrite: 0 });
    if (c.visual)
        gravar.push({ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: c.visual, permissionRead: 2, permissionWrite: 0 });
    for (var k in c.lojas)
        gravar.push({ collection: COL_JOGADOR, key: k, userId: userId, value: c.lojas[k], permissionRead: 1, permissionWrite: 0 });
    movimentar(nk, logger, { userId: userId, id: idMov, coins: c.coins, rubis: c.rubis, motivo: "desbanimento por engano: devolvido o que o banimento tirou", gravar: gravar });
}
var rpcAdminModerar = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    var acao = p.acao;
    var acoes = ["avisar", "silenciar", "suspender", "banir", "desbanir", "historico", "oficial"];
    if (acoes.indexOf(acao) < 0)
        throw erro("acao: " + acoes.join(", "), ERR_ARG);
    var userId = contaAlvo(nk, p);
    if (acao === "historico") {
        var u = nk.accountGetId(userId);
        return ok({
            userId: userId, email: u.email || "", apelido: u.user.displayName || u.user.username, banidoNakama: !!u.disableTime,
            oficial: lerPerfil(nk, userId).contaOficial === true, estado: lerModeracao(nk, userId).m, historico: historicoDe(nk, userId),
        });
    }
    var quem = texto(p.quem, "quem", 64);
    var motivo = texto(typeof p.motivo === "string" ? p.motivo.replace(/^\s+|\s+$/g, "") : p.motivo, "motivo", 300);
    var agora = agoraMs(ctx, nk);
    var idAcao = String(agora) + "_" + nk.uuidv4().substr(0, 8);
    var registro = { id: idAcao, acao: acao, motivo: motivo, quem: quem, quando: agora };
    var _a = lerModeracao(nk, userId), m = _a.m, versao = _a.versao;
    var derrubar = false;
    if (acao === "avisar") {
        m.avisos.push({ id: idAcao, motivo: motivo, quando: agora });
    }
    else if (acao === "silenciar") {
        var horas = inteiro(p.horas, "horas", 0, MOD_MAX_HORAS);
        m.silenciadoAte = horas ? agora + horas * 3600000 : 0;
        registro.horas = horas;
        registro.ate = m.silenciadoAte;
    }
    else if (acao === "suspender") {
        var dias = inteiro(p.dias, "dias", 0, MOD_MAX_DIAS);
        m.suspensoAte = dias ? agora + dias * 86400000 : 0;
        m.motivoSuspensao = dias ? motivo : "";
        registro.dias = dias;
        registro.ate = m.suspensoAte;
        derrubar = dias > 0;
    }
    else if (acao === "banir") {
        var tipo = typeof p.tipo === "string" ? p.tipo : "";
        if (MOD_TIPOS_BAN.indexOf(tipo) < 0)
            throw erro("tipo do banimento: " + MOD_TIPOS_BAN.join(", ") + " (trapaça e fraude perdem itens, Coins e Rubis)", ERR_ARG);
        if (m.banido)
            throw erro("a conta já está banida", ERR_JA_EXISTE);
        registro.tipo = tipo;
        if (tipo === "trapaca" || tipo === "fraude")
            registro.confisco = confiscar(nk, logger, userId, "banimento:" + idAcao);
        nk.usersBanId([userId]);
        m.banido = true;
        m.banidoEm = agora;
        derrubar = true;
    }
    else if (acao === "desbanir") {
        if (!m.banido)
            throw erro("a conta não está banida", ERR_CONDICAO);
        nk.usersUnbanId([userId]);
        m.banido = false;
        m.banidoEm = 0;
        if (p.restaurar === true) {
            var bans = historicoDe(nk, userId).filter(function (h) { return h.acao === "banir"; });
            var ultimo = bans.length ? bans[bans.length - 1] : null;
            if (ultimo && ultimo.confisco && !ultimo.devolvido) {
                devolverConfisco(nk, logger, userId, ultimo.confisco, "desbanimento:" + ultimo.id);
                ultimo.devolvido = idAcao;
                nk.storageWrite([{ collection: COL_MOD_HISTORICO, key: ultimo.id, userId: userId, value: ultimo, permissionRead: 0, permissionWrite: 0 }]);
                registro.restaurado = { coins: ultimo.confisco.coins, rubis: ultimo.confisco.rubis, deBanimento: ultimo.id };
            }
            else
                registro.restaurado = null;
        }
    }
    else if (acao === "oficial") {
        var perfil = lerPerfil(nk, userId);
        perfil.contaOficial = p.ligar === true;
        gravarPerfil(nk, userId, perfil);
        registro.ligar = perfil.contaOficial;
    }
    nk.storageWrite([
        gravacaoModeracao(userId, m, versao),
        { collection: COL_MOD_HISTORICO, key: idAcao, userId: userId, value: registro, permissionRead: 0, permissionWrite: 0 },
    ]);
    if (derrubar) {
        try {
            nk.sessionLogout(userId);
        }
        catch (e) {
            logger.warn("moderar: não derrubou as sessões de %s: %s", userId, String(e));
        }
    }
    logger.info("moderar: %s em %s por %s", acao, userId, quem);
    return ok({ userId: userId, registro: registro, estado: m });
};
// ------------------------------------------------------------ missões "A roda da Vila" (09/12/2026)
//
// Seis missões solo com o Otávio (documento de 09/12/2026, sem o tutorial do Digo desde 12/12/2026). No online o servidor é quem manda:
// guarda o progresso por jogador (jogador/missoes_roda_vila), aceita só a missão liberada, confere o mínimo de cada uma na conclusão
// e paga uma vez por missão por jogador (movimento "missao:roda_vila:N", o mesmo id do Modo História). O pagamento, os itens e o
// avanço da etapa vão juntos numa gravação só (movimentar): repetir o pedido, ou o jogo fechar na hora, não paga duas vezes e não
// perde o avanço. 12/12/2026 (Eduardo: sem capítulos nem missões do Digo): não há tutorial; a M01 já começa liberada.
// Cliente: Scripts/JogoRodaVila*.cs e Historia/RodaVila.cs (AplicarDoServidor).
var CHAVE_RODA_VILA = "missoes_roda_vila";
var RODA_MISSOES = 6;
/** Reelo Coins por missão (tabela "Recompensas aprovadas para teste"): 520 no arco. */
var RODA_COINS = [0, 100, 60, 50, 70, 90, 150];
/** Segundos mínimos entre aceitar e concluir (o relô tem 3 rodadas no mínimo). */
var RODA_MIN_SEGUNDOS = [0, 45, 8, 3, 20, 15, 15];
/** M01: Linha nível 2 avulsa (60 m), sem carretel: os carretéis vão ser reformulados (Eduardo, 10/12/2026). */
var RODA_NIVEL_LINHA_M01 = 2;
var RODA_EMBLEMA = "missao_emblema_roda_vila";
/** As estampas da M03 (RodaVila.Estampas no cliente): skin de pipa de papel, grátis, só por esta missão. */
var RODA_ESTAMPAS = ["estampa_vila_laranja_azul", "estampa_vila_amarelo_preto", "estampa_vila_vermelho_branco", "estampa_vila_verde_rosa"];
/** M05: distância mínima entre dois pontos de largada (JogoRodaVilaPosicoes.M05_PERTO). */
var RODA_POSICOES_MIN = 4.5;
function rodaInicial() {
    return { etapa: 1, emAndamento: false, objetivo: 0, concluidas: [], pagas: [], aceitaEm: 0, pontoRoda: null, estampa: "", convites: [false, false], posicoes: [] };
}
function lerRodaVila(nk, userId) {
    var lido = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_RODA_VILA, userId: userId }]);
    if (!lido.length)
        return { r: rodaInicial(), versao: "*" };
    var r = copia(lido[0].value);
    var base = rodaInicial();
    if (!r.concluidas)
        r.concluidas = [];
    if (!r.pagas)
        r.pagas = [];
    if (!r.convites || r.convites.length < 2)
        r.convites = base.convites;
    if (!r.posicoes)
        r.posicoes = [];
    if (typeof r.estampa !== "string")
        r.estampa = "";
    if (typeof r.etapa !== "number")
        r.etapa = 1;
    return { r: r, versao: lido[0].version };
}
function gravacaoRodaVila(userId, r, versao) {
    return { collection: COL_JOGADOR, key: CHAVE_RODA_VILA, userId: userId, value: r, version: versao, permissionRead: 1, permissionWrite: 0 };
}
/** O que o cliente recebe (RodaVila.AplicarDoServidor). */
function resumoRodaVila(r) {
    return {
        etapa: r.etapa, emAndamento: r.emAndamento, objetivo: r.objetivo,
        concluidas: r.concluidas, pagas: r.pagas, pontoRoda: r.pontoRoda, estampa: r.estampa, convites: r.convites, posicoes: r.posicoes,
    };
}
/** Estampa da roda (para o rpcPipaSkinAplicar aceitar como skin que o jogador tem). */
function estampaRodaVila(id) {
    return RODA_ESTAMPAS.indexOf(id) >= 0 ? { coins: 0, material: "Papel" } : null;
}
function lerPontoRoda(v, nome) {
    if (!v || typeof v !== "object")
        throw erro(nome + " inválido", ERR_ARG);
    var p = { x: Number(v.x), y: Number(v.y), z: Number(v.z) };
    if (!isFinite(p.x) || !isFinite(p.y) || !isFinite(p.z) || Math.abs(p.x) > 5000 || Math.abs(p.z) > 5000 || Math.abs(p.y) > 1000)
        throw erro(nome + " inválido", ERR_ARG);
    return { x: Math.round(p.x * 100) / 100, y: Math.round(p.y * 100) / 100, z: Math.round(p.z * 100) / 100 };
}
function missaoDoPedido(p, r) {
    var m = inteiro(p.missao, "missão", 1, RODA_MISSOES);
    if (m !== r.etapa)
        throw erro(r.etapa > RODA_MISSOES ? "Você já completou a roda da Vila." : "Essa missão ainda não está liberada.", ERR_CONDICAO);
    return m;
}
/** Junta ao estado o que a missão escolheu (ponto da roda, estampa, convites, posições), conferindo cada coisa. */
function aplicarEscolhas(p, r, m) {
    if (m === 2 && p.pontoRoda !== undefined)
        r.pontoRoda = lerPontoRoda(p.pontoRoda, "ponto da roda");
    if (m === 3 && p.estampa !== undefined) {
        if (RODA_ESTAMPAS.indexOf(p.estampa) < 0)
            throw erro("estampa desconhecida", ERR_ARG);
        r.estampa = p.estampa;
    }
    if (m === 4 && Array.isArray(p.convites)) {
        // convite feito não se desfaz (interromper conserva os convites)
        r.convites = [r.convites[0] || p.convites[0] === true, r.convites[1] || p.convites[1] === true];
    }
    if (m === 5 && Array.isArray(p.posicoes)) {
        if (p.posicoes.length > 3)
            throw erro("posições demais", ERR_ARG);
        var ps = [];
        for (var i = 0; i < p.posicoes.length; i++)
            ps.push(lerPontoRoda(p.posicoes[i], "posição"));
        r.posicoes = ps;
    }
}
/** Confere o mínimo de cada missão antes de pagar. */
function conferirMissao(r, m) {
    if (m === 2 && !r.pontoRoda)
        throw erro("Faça o voo de teste no ponto com saída para o vento.", ERR_CONDICAO);
    if (m === 3 && RODA_ESTAMPAS.indexOf(r.estampa) < 0)
        throw erro("Escolha a estampa da pipa da roda.", ERR_CONDICAO);
    if (m === 4 && !(r.convites[0] && r.convites[1]))
        throw erro("Ainda falta chamar uma das turmas.", ERR_CONDICAO);
    if (m === 5) {
        if (r.posicoes.length !== 3)
            throw erro("Ponha os três num ponto de largada.", ERR_CONDICAO);
        for (var i = 0; i < 3; i++)
            for (var j = i + 1; j < 3; j++) {
                var a = r.posicoes[i], b = r.posicoes[j];
                if (Math.sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z)) < RODA_POSICOES_MIN)
                    throw erro("Tem dois pontos de largada perto demais.", ERR_CONDICAO);
            }
    }
}
function avancarRoda(r, m) {
    if (r.concluidas.indexOf(m) < 0)
        r.concluidas.push(m);
    if (r.pagas.indexOf(m) < 0)
        r.pagas.push(m);
    r.etapa = Math.max(r.etapa, m + 1);
    r.emAndamento = false;
    r.objetivo = 0;
    r.aceitaEm = 0;
}
/** Estado das missões. Pedido: {}. Resposta: { rodaVila }. */
var rpcMissoesEstado = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    return ok({ rodaVila: resumoRodaVila(lerRodaVila(nk, userId).r) });
};
/** Aceitou a missão liberada (conversa com o Otávio). Repetir não muda a hora do aceite. Pedido: { missao }. Resposta: { rodaVila }. */
var rpcMissoesAceitar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    var p = lerPedido(payload);
    var _a = lerRodaVila(nk, userId), r = _a.r, versao = _a.versao;
    missaoDoPedido(p, r);
    if (!r.emAndamento || !r.aceitaEm) {
        r.emAndamento = true;
        r.objetivo = 0;
        r.aceitaEm = agoraMs(ctx, nk);
        try {
            nk.storageWrite([gravacaoRodaVila(userId, r, versao)]);
        }
        catch (e) {
            throw erro("as missões mudaram em outro lugar, tente de novo", 10);
        }
    }
    return ok({ rodaVila: resumoRodaVila(r) });
};
/**
 * Progresso da missão em andamento (último objetivo, escolhas feitas) ou saída dela. "parou" = a M01 foi interrompida ou perdida:
 * volta a ficar só liberada, com o placar zerado. Pedido: { missao, objetivo, parou?, pontoRoda?, estampa?, convites?, posicoes? }.
 * Resposta: { rodaVila }.
 */
var rpcMissoesProgresso = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    var p = lerPedido(payload);
    var _a = lerRodaVila(nk, userId), r = _a.r, versao = _a.versao;
    var m = missaoDoPedido(p, r);
    if (!r.emAndamento)
        throw erro("Fale com o Otávio para começar a missão.", ERR_CONDICAO);
    if (p.parou === true && m === 1) {
        r.emAndamento = false;
        r.objetivo = 0;
        r.aceitaEm = 0;
    }
    else {
        aplicarEscolhas(p, r, m);
        if (p.objetivo !== undefined)
            r.objetivo = Math.max(r.objetivo, inteiro(p.objetivo, "objetivo", 0, 99));
    }
    try {
        nk.storageWrite([gravacaoRodaVila(userId, r, versao)]);
    }
    catch (e) {
        throw erro("as missões mudaram em outro lugar, tente de novo", 10);
    }
    return ok({ rodaVila: resumoRodaVila(r) });
};
/**
 * Missão cumprida: confere, paga (uma vez: coins + o item da missão), libera só a próxima. Repetido ou já pago: só devolve o estado.
 * M01: Linha nível 2 (60 m, bag) · M03: a estampa escolhida (equip.skins) · M06: o Emblema Da Roda da Vila (itens).
 * Pedido: { missao, pontoRoda?, estampa?, convites?, posicoes? }. Resposta: { pago, saldo, itens, equip, rodaVila }.
 */
var rpcMissoesConcluir = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    var p = lerPedido(payload);
    var _a = lerRodaVila(nk, userId), r = _a.r, versao = _a.versao;
    var m = inteiro(p.missao, "missão", 1, RODA_MISSOES);
    var idMov = "missao:roda_vila:" + m;
    var resposta = function (pago, rr) {
        var inv = lerInventario(nk, userId).inv;
        return ok({ pago: pago, saldo: saldoDe(nk, userId), itens: inv.itens, equip: inv.equip, rodaVila: resumoRodaVila(rr) });
    };
    // já paga (pedido repetido ou o jogo fechou na hora da resposta): reconhece e não paga de novo
    if (r.pagas.indexOf(m) >= 0 || m < r.etapa)
        return resposta(false, r);
    if (movimentoExiste(nk, userId, idMov)) {
        avancarRoda(r, m);
        try {
            nk.storageWrite([gravacaoRodaVila(userId, r, versao)]);
        }
        catch (e) { /* outro pedido já gravou */ }
        return resposta(false, lerRodaVila(nk, userId).r);
    }
    missaoDoPedido(p, r);
    if (!r.emAndamento || !r.aceitaEm)
        throw erro("Fale com o Otávio para começar a missão.", ERR_CONDICAO);
    if (agoraMs(ctx, nk) - r.aceitaEm < RODA_MIN_SEGUNDOS[m] * 1000)
        throw erro("A missão ainda não terminou.", ERR_CONDICAO);
    aplicarEscolhas(p, r, m);
    conferirMissao(r, m);
    var _b = lerInventario(nk, userId), inv = _b.inv, vInv = _b.versao;
    if (m === 1)
        eqNovo(inv.equip, "linha", RODA_NIVEL_LINHA_M01, "missao");
    if (m === 3) {
        if (!inv.equip.skins)
            inv.equip.skins = [];
        if (inv.equip.skins.indexOf(r.estampa) < 0)
            inv.equip.skins.push(r.estampa);
    }
    if (m === 6 && inv.itens.indexOf(RODA_EMBLEMA) < 0)
        inv.itens.push(RODA_EMBLEMA);
    avancarRoda(r, m);
    var feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: RODA_COINS[m], rubis: 0, motivo: "missão A roda da Vila " + m,
        gravar: [gravacaoInventario(userId, inv, vInv), gravacaoRodaVila(userId, r, versao)],
    });
    return resposta(feito, lerRodaVila(nk, userId).r);
};
// Lobby online V4 (12/12/2026, documento do Eduardo "PIPA_VERSO_Implementacao_V4.html", tarefa T3 do pedido 12/12b):
//  - avatar da conta no servidor (o mesmo visual no retrato, no grupo e na cidade), com a posse das peças pagas conferida;
//  - presença online (o lobby e o jogo batem a cada 30 s; online = visto há menos de 60 s);
//  - amigos pelo apelido (pedido + aceite, amigos do próprio Nakama);
//  - grupo temporário de até 4 pessoas contando o dono, convite que vence em 60 s, sem duplicata;
//  - entrada na sala: Casual (o grupo inteiro na MESMA sala pública, reservada numa gravação só; se não cabem juntos, outra sala;
//    sem vaga = erro e todos ficam no lobby), Sala privada (cria código PV0000 ou entra por código; inválido/vencido/cheia = lobby),
//    Treino solo (só quem pediu; o grupo fica). Mesmo pedidoId = mesma resposta (sem entrada dupla).
// As salas aqui são o registro do servidor (qual sala cada um recebeu). Ver os outros jogadores dentro da cidade depende do
// servidor da cidade (FishNet), que ainda não existe — dependência reportada em tools/pedidos_2026-12-12b/t3_lobby/relatorio.md.
// Família e placar não têm regra aqui (o documento manda esperar a aprovação).
var COL_LOBBY = "lobby";
var CHAVE_AVATAR = "avatar";
/** Números do lobby (decisões do coordenador em 12/12/2026, provisórias): convite 60 s, grupo 4 como o documento. */
var LOBBY = {
    grupoMax: 4,
    conviteSegundos: 60,
    /** Online = bateu a presença há menos disto. */
    onlineSegundos: 60,
    /** Reserva de vaga numa sala vale isto sem nova batida de presença de quem está nela. */
    reservaSegundos: 15 * 60,
    /** Código de sala privada vale isto depois de criado (política em aberto no documento). */
    privadaSegundos: 2 * 60 * 60,
    /** Salas públicas lógicas (sem o servidor da cidade, a lista é fixa: "Pública 01" … ). */
    salasPublicas: 50,
};
function agora() { return Date.now(); }
// ------------------------------------------------------------ avatar da conta
function lerAvatar(nk, userId) {
    var r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_AVATAR, userId: userId }]);
    return r.length ? copia(r[0].value) : null;
}
/** Peças da ficha (equippedAssetIds). Ficha que não é JSON de objeto: erro. */
function pecasDaFicha(ficha) {
    var o;
    try {
        o = JSON.parse(ficha);
    }
    catch (e) {
        throw erro("ficha do avatar inválida", ERR_ARG);
    }
    if (o === null || typeof o !== "object" || Array.isArray(o))
        throw erro("ficha do avatar inválida", ERR_ARG);
    var ids = o.equippedAssetIds;
    if (ids === undefined)
        return [];
    if (!Array.isArray(ids))
        throw erro("ficha do avatar inválida", ERR_ARG);
    var lista = [];
    for (var _i = 0, ids_2 = ids; _i < ids_2.length; _i++) {
        var v = ids_2[_i];
        if (typeof v === "string" && v)
            lista.push(v);
    }
    return lista;
}
/** Peça paga do catálogo (Reelo Wear etc.)? Peça fora do catálogo ou de preço 0 é grátis. */
function pecaPaga(nk, id) {
    var it = catalogo(nk)[id];
    return !!it && !it.gratis && (it.coins > 0 || it.rubis > 0);
}
/**
 * Salva o avatar da conta. Peça paga só se está na bag ou já estava no avatar salvo; 13/12/2026 (CQ da T3, coordenador): vale também
 * na primeira gravação (conta sem avatar), para nenhum personagem de outro save subir com peça que a conta não comprou. Nunca cobra nada.
 */
var rpcAvatarSalvar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    garantirConta(nk, logger, userId);
    var ficha = texto(p.ficha, "ficha", 60000);
    var novas = pecasDaFicha(ficha);
    var antes = lerAvatar(nk, userId);
    var tinha = antes ? pecasDaFicha(antes.ficha) : [];
    var inv = lerInventario(nk, userId).inv;
    for (var _i = 0, novas_2 = novas; _i < novas_2.length; _i++) {
        var id = novas_2[_i];
        if (pecaPaga(nk, id) && !temItem(inv, id) && tinha.indexOf(id) < 0)
            throw erro("a peça " + id + " precisa ser comprada na loja antes", ERR_PROIBIDO);
    }
    var av = { ficha: ficha, em: agora() };
    nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_AVATAR, userId: userId, value: av, permissionRead: 1, permissionWrite: 0 }]);
    return ok({ avatar: av, primeira: !antes });
};
// ------------------------------------------------------------ presença
function lerPresencas(nk, ids) {
    var res = {};
    if (!ids.length)
        return res;
    var r = nk.storageRead(ids.map(function (id) { return { collection: COL_LOBBY, key: "presenca", userId: id }; }));
    for (var _i = 0, r_4 = r; _i < r_4.length; _i++) {
        var o = r_4[_i];
        res[o.userId] = o.value;
    }
    return res;
}
function estaOnline(p) {
    return !!p && agora() - p.visto < LOBBY.onlineSegundos * 1000;
}
/** O lobby e o jogo batem a presença ({onde: "lobby"|"mundo"}). No mundo também renova a reserva da sala. */
var rpcLobbyPresenca = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var onde = p.onde === "mundo" ? "mundo" : "lobby";
    var minha = lerMinhaSala(nk, userId);
    // Posição apenas para exibir o grupo. Nunca vale como contato, coleta ou recompensa.
    if (p.posicao !== undefined) {
        if (onde !== "mundo" || !minha || p.salaId !== minha.id || minha.modo === "treino")
            throw erro("reserva incompatível", ERR_CONDICAO);
        var t_1 = agora();
        var s_1 = lerSala(nk, minha.id).s;
        if (!s_1 || !(s_1.reservas[userId] > t_1) || (s_1.vence && s_1.vence <= t_1))
            throw erro("reserva vencida", ERR_CONDICAO);
        var pos = p.posicao;
        if (!Array.isArray(pos) || pos.length !== 4 || pos.some(function (v) {
            return typeof v !== "number" || !isFinite(v) || Math.abs(v) > 100000;
        }))
            throw erro("posição inválida", ERR_ARG);
        var g = grupoDe(nk, userId).g;
        var faixa = lerPerfil(nk, userId).faixa;
        var colegas = g.membros.filter(function (id) {
            return id !== userId && s_1.reservas[id] > t_1;
        });
        var anterior = nk.storageRead([{ collection: COL_LOBBY, key: "posicao", userId: userId }])[0];
        if (!anterior || t_1 - anterior.value.em >= 200) {
            nk.storageWrite([{ collection: COL_LOBBY, key: "posicao", userId: userId,
                    value: { sala: s_1.id, reserva: minha.em, em: t_1, pos: pos },
                    permissionRead: 0, permissionWrite: 0 }]);
        }
        var outros = [];
        if (colegas.length) {
            var rows = nk.storageRead(colegas.map(function (id) {
                return { collection: COL_LOBBY, key: "posicao", userId: id };
            }));
            for (var _i = 0, rows_1 = rows; _i < rows_1.length; _i++) {
                var row = rows_1[_i];
                var id = row.userId;
                var r = row.value;
                if (r.sala !== s_1.id || t_1 - r.em > 3000)
                    continue;
                var reserva = lerMinhaSala(nk, id);
                if (!reserva || reserva.id !== s_1.id || reserva.em !== r.reserva ||
                    lerPerfil(nk, id).faixa !== faixa)
                    continue;
                var av = lerAvatar(nk, id);
                if (av && av.ficha)
                    outros.push({ id: id, pos: r.pos, versao: av.em,
                        ficha: p.versoes && p.versoes[id] === av.em ? "" : av.ficha });
            }
        }
        return ok({ salaId: s_1.id, outros: outros });
    }
    var pr = { visto: agora(), onde: onde, sala: onde === "mundo" && minha ? minha.id : "" };
    nk.storageWrite([{ collection: COL_LOBBY, key: "presenca", userId: userId, value: pr, permissionRead: 1, permissionWrite: 0 }]);
    if (onde === "mundo" && minha)
        renovarReserva(nk, minha.id, userId);
    return ok({ visto: pr.visto });
};
// ------------------------------------------------------------ amigos (pelo apelido)
function apelidoDe(u) {
    return u ? (u.displayName || u.username || "") : "";
}
/** username interno do Nakama (o friendsAdd/friendsDelete exige). */
function nomeUsuario(nk, userId) {
    var u = nk.usersGetId([userId]);
    return u.length ? (u[0].username || "") : "";
}
function apelidos(nk, ids) {
    var r = {};
    if (!ids.length)
        return r;
    for (var _i = 0, _a = nk.usersGetId(ids); _i < _a.length; _i++) {
        var u = _a[_i];
        r[u.userId] = apelidoDe(u);
    }
    return r;
}
/** Amigos (aceitos), pedidos enviados e recebidos, com presença e avatar dos aceitos. */
var rpcAmigosLista = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var lista = nk.friendsList(userId, 100).friends || [];
    var aceitos = [];
    for (var _i = 0, lista_3 = lista; _i < lista_3.length; _i++) {
        var f = lista_3[_i];
        if (f.state === 0 && f.user)
            aceitos.push(f.user.userId);
    }
    var pres = lerPresencas(nk, aceitos);
    var amigos = [], enviados = [], recebidos = [];
    for (var _a = 0, lista_4 = lista; _a < lista_4.length; _a++) {
        var f = lista_4[_a];
        if (!f.user)
            continue;
        var id = f.user.userId;
        var item = { id: id, apelido: apelidoDe(f.user) };
        if (f.state === 0) {
            var pr = pres[id];
            item.online = estaOnline(pr);
            item.onde = item.online ? pr.onde : "";
            var av = lerAvatar(nk, id);
            item.ficha = av ? av.ficha : "";
            amigos.push(item);
        }
        else if (f.state === 1)
            enviados.push(item);
        else if (f.state === 2)
            recebidos.push(item);
    }
    amigos.sort(function (a, b) { return (b.online ? 1 : 0) - (a.online ? 1 : 0) || (a.apelido < b.apelido ? -1 : 1); });
    return ok({ amigos: amigos, enviados: enviados, recebidos: recebidos });
};
/** Pedido de amizade pelo apelido (exato, sem diferença de maiúsculas). Apelido de mais de uma conta: recusa. */
var rpcAmigosPedir = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var apelido = texto(p.apelido, "apelido", 40).replace(/^\s+|\s+$/g, "");
    if (apelido.length < 3)
        throw erro("digite o apelido do seu amigo", ERR_ARG);
    var linhas = nk.sqlQuery("SELECT id::text AS id FROM users WHERE lower(display_name) = lower($1) LIMIT 3", [apelido]);
    if (!linhas.length)
        throw erro("nenhum jogador com esse apelido", ERR_NAO_ACHOU);
    if (linhas.length > 1)
        throw erro("mais de um jogador com esse apelido; peça para ele te adicionar", ERR_CONDICAO);
    var outro = String(linhas[0].id);
    if (outro === userId)
        throw erro("esse apelido é o seu", ERR_ARG);
    nk.friendsAdd(userId, nomeUsuario(nk, userId), [outro], [], {});
    return ok({ id: outro, apelido: apelidos(nk, [outro])[outro] || apelido });
};
/** Aceitar (vira amizade dos dois lados) ou recusar um pedido recebido. */
var rpcAmigosResponder = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var id = texto(p.id, "id", 64);
    var lista = nk.friendsList(userId, 100, 2).friends || [];
    var achou = false;
    for (var _i = 0, lista_5 = lista; _i < lista_5.length; _i++) {
        var f = lista_5[_i];
        if (f.user && f.user.userId === id)
            achou = true;
    }
    if (!achou)
        throw erro("pedido de amizade não encontrado", ERR_NAO_ACHOU);
    if (p.aceitar === true)
        nk.friendsAdd(userId, nomeUsuario(nk, userId), [id], [], {});
    else
        nk.friendsDelete(userId, nomeUsuario(nk, userId), [id], []);
    return ok({ aceito: p.aceitar === true });
};
function saoAmigos(nk, userId, outro) {
    var lista = nk.friendsList(userId, 100, 0).friends || [];
    for (var _i = 0, lista_6 = lista; _i < lista_6.length; _i++) {
        var f = lista_6[_i];
        if (f.user && f.user.userId === outro)
            return true;
    }
    return false;
}
// ------------------------------------------------------------ grupo
function lerDonoDoGrupo(nk, userId) {
    var r = nk.storageRead([{ collection: COL_LOBBY, key: "meu_grupo", userId: userId }]);
    return r.length && r[0].value && typeof r[0].value.dono === "string" && r[0].value.dono ? r[0].value.dono : userId;
}
function lerGrupo(nk, dono) {
    var r = nk.storageRead([{ collection: COL_LOBBY, key: "grupo", userId: dono }]);
    var g = r.length ? copia(r[0].value) : { dono: dono, membros: [dono], convites: {}, sala: null };
    // convites vencidos saem sozinhos
    var t = agora();
    for (var _i = 0, _a = Object.keys(g.convites); _i < _a.length; _i++) {
        var id = _a[_i];
        if (g.convites[id] <= t)
            delete g.convites[id];
    }
    if (g.membros.indexOf(dono) < 0)
        g.membros.unshift(dono);
    return { g: g, versao: r.length ? r[0].version : "*" };
}
/** O grupo de quem pediu (o dele ou aquele em que ele está). Membro que não está mais na lista do dono volta a ser dono de si. */
function grupoDe(nk, userId) {
    var dono = lerDonoDoGrupo(nk, userId);
    if (dono !== userId) {
        var x = lerGrupo(nk, dono);
        if (x.g.membros.indexOf(userId) >= 0)
            return x;
        gravarMeuGrupo(nk, userId, "");
    }
    return lerGrupo(nk, userId);
}
function gravacaoGrupo(g, versao) {
    return { collection: COL_LOBBY, key: "grupo", userId: g.dono, value: g, version: versao, permissionRead: 1, permissionWrite: 0 };
}
function gravarMeuGrupo(nk, userId, dono) {
    if (!dono)
        nk.storageDelete([{ collection: COL_LOBBY, key: "meu_grupo", userId: userId }]);
    else
        nk.storageWrite([{ collection: COL_LOBBY, key: "meu_grupo", userId: userId, value: { dono: dono }, permissionRead: 1, permissionWrite: 0 }]);
}
/** Convites que este jogador recebeu e ainda valem: {dono: vence}. */
function convitesRecebidos(nk, userId) {
    var r = nk.storageRead([{ collection: COL_LOBBY, key: "convites", userId: userId }]);
    var c = r.length ? copia(r[0].value) : {};
    var t = agora();
    for (var _i = 0, _a = Object.keys(c); _i < _a.length; _i++) {
        var d = _a[_i];
        if (c[d] <= t)
            delete c[d];
    }
    return c;
}
function gravarConvitesRecebidos(nk, userId, c) {
    nk.storageWrite([{ collection: COL_LOBBY, key: "convites", userId: userId, value: c, permissionRead: 1, permissionWrite: 0 }]);
}
function resumoGrupo(nk, userId, g) {
    var pend = Object.keys(g.convites);
    var recebidos = convitesRecebidos(nk, userId);
    var donosRec = Object.keys(recebidos);
    var nomes = apelidos(nk, g.membros.concat(pend).concat(donosRec));
    var pres = lerPresencas(nk, g.membros);
    var membros = g.membros.map(function (id) {
        var av = lerAvatar(nk, id);
        return { id: id, apelido: nomes[id] || "", online: id === userId || estaOnline(pres[id]), dono: id === g.dono, ficha: av ? av.ficha : "" };
    });
    return {
        dono: g.dono, eu: userId, limite: LOBBY.grupoMax, membros: membros,
        pendentes: pend.map(function (id) { return { id: id, apelido: nomes[id] || "", vence: g.convites[id] }; }),
        recebidos: donosRec.map(function (d) { return { dono: d, apelido: nomes[d] || "", vence: recebidos[d] }; }),
        sala: g.sala, agora: agora(),
    };
}
var rpcGrupoEstado = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    return ok(resumoGrupo(nk, userId, grupoDe(nk, userId).g));
};
/** Convidar um amigo online para o grupo (só o dono convida; sem duplicata; cheio = membros + pendentes chegou ao limite). */
var rpcGrupoConvidar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var amigo = texto(p.amigo, "amigo", 64);
    if (amigo === userId)
        throw erro("você já está no grupo", ERR_ARG);
    var _a = grupoDe(nk, userId), g = _a.g, versao = _a.versao;
    if (g.dono !== userId)
        throw erro("só quem montou o grupo convida", ERR_PROIBIDO);
    if (!saoAmigos(nk, userId, amigo))
        throw erro("só dá para convidar amigos", ERR_PROIBIDO);
    if (g.membros.indexOf(amigo) >= 0)
        throw erro("esse amigo já está no grupo", ERR_JA_EXISTE);
    if (g.convites[amigo])
        return ok(resumoGrupo(nk, userId, g)); // já pendente: não manda outro
    if (g.membros.length + Object.keys(g.convites).length >= LOBBY.grupoMax)
        throw erro("Grupo cheio. Libere uma vaga antes de fazer outro convite.", ERR_CONDICAO);
    if (!estaOnline(lerPresencas(nk, [amigo])[amigo]))
        throw erro("esse amigo não está online", ERR_CONDICAO);
    var donoDele = lerDonoDoGrupo(nk, amigo);
    if (donoDele !== amigo || lerGrupo(nk, amigo).g.membros.length > 1)
        throw erro("esse amigo já está em outro grupo", ERR_CONDICAO);
    var vence = agora() + LOBBY.conviteSegundos * 1000;
    g.convites[amigo] = vence;
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    var rec = convitesRecebidos(nk, amigo);
    rec[userId] = vence;
    gravarConvitesRecebidos(nk, amigo, rec);
    return ok(resumoGrupo(nk, userId, g));
};
/** Quem recebeu responde. Aceite entra no grupo (se ainda couber); recusa só libera. */
var rpcGrupoResponder = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var dono = texto(p.dono, "dono", 64);
    var rec = convitesRecebidos(nk, userId);
    if (!rec[dono])
        throw erro("o convite venceu ou foi cancelado", ERR_NAO_ACHOU);
    delete rec[dono];
    gravarConvitesRecebidos(nk, userId, rec);
    var _a = lerGrupo(nk, dono), g = _a.g, versao = _a.versao;
    var tinha = !!g.convites[userId];
    delete g.convites[userId];
    if (p.aceitar !== true || !tinha) {
        nk.storageWrite([gravacaoGrupo(g, versao)]);
        if (p.aceitar === true)
            throw erro("o convite venceu ou foi cancelado", ERR_NAO_ACHOU);
        return ok(resumoGrupo(nk, userId, grupoDe(nk, userId).g));
    }
    var meu = grupoDe(nk, userId).g;
    if (meu.membros.length > 1)
        throw erro("saia do seu grupo antes de entrar em outro", ERR_CONDICAO);
    if (g.membros.length >= LOBBY.grupoMax)
        throw erro("o grupo já está cheio", ERR_CONDICAO);
    g.membros.push(userId);
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    gravarMeuGrupo(nk, userId, dono);
    return ok(resumoGrupo(nk, userId, g));
};
/** Dono cancela um convite pendente. */
var rpcGrupoCancelar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var amigo = texto(lerPedido(payload).amigo, "amigo", 64);
    var _a = grupoDe(nk, userId), g = _a.g, versao = _a.versao;
    if (g.dono !== userId)
        throw erro("só quem montou o grupo cancela convites", ERR_PROIBIDO);
    if (g.convites[amigo]) {
        delete g.convites[amigo];
        nk.storageWrite([gravacaoGrupo(g, versao)]);
        var rec = convitesRecebidos(nk, amigo);
        if (rec[userId]) {
            delete rec[userId];
            gravarConvitesRecebidos(nk, amigo, rec);
        }
    }
    return ok(resumoGrupo(nk, userId, g));
};
/** Dono tira alguém do grupo. */
var rpcGrupoRemover = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var membro = texto(lerPedido(payload).membro, "membro", 64);
    var _a = grupoDe(nk, userId), g = _a.g, versao = _a.versao;
    if (g.dono !== userId)
        throw erro("só quem montou o grupo remove", ERR_PROIBIDO);
    if (membro === userId)
        throw erro("use sair do grupo", ERR_ARG);
    var i = g.membros.indexOf(membro);
    if (i < 0)
        throw erro("essa pessoa não está no grupo", ERR_NAO_ACHOU);
    g.membros.splice(i, 1);
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    gravarMeuGrupo(nk, membro, "");
    return ok(resumoGrupo(nk, userId, g));
};
/** Sair do grupo. O dono saindo desfaz o grupo (todos ficam livres; convites pendentes caem). */
var rpcGrupoSair = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var _a = grupoDe(nk, userId), g = _a.g, versao = _a.versao;
    if (g.dono === userId) {
        for (var _i = 0, _b = g.membros; _i < _b.length; _i++) {
            var m = _b[_i];
            if (m !== userId)
                gravarMeuGrupo(nk, m, "");
        }
        for (var _c = 0, _d = Object.keys(g.convites); _c < _d.length; _c++) {
            var a = _d[_c];
            var rec = convitesRecebidos(nk, a);
            if (rec[userId]) {
                delete rec[userId];
                gravarConvitesRecebidos(nk, a, rec);
            }
        }
        var vazio = { dono: userId, membros: [userId], convites: {}, sala: null };
        nk.storageWrite([gravacaoGrupo(vazio, versao)]);
        return ok(resumoGrupo(nk, userId, vazio));
    }
    g.membros.splice(g.membros.indexOf(userId), 1);
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    gravarMeuGrupo(nk, userId, "");
    return ok(resumoGrupo(nk, userId, lerGrupo(nk, userId).g));
};
// ------------------------------------------------------------ salas
function lerSala(nk, id) {
    var r = nk.storageRead([{ collection: COL_LOBBY, key: "sala:" + id, userId: SISTEMA }]);
    return r.length ? { s: copia(r[0].value), versao: r[0].version } : { s: null, versao: "*" };
}
function gravacaoSala(s, versao) {
    return { collection: COL_LOBBY, key: "sala:" + s.id, userId: SISTEMA, value: s, version: versao, permissionRead: 0, permissionWrite: 0 };
}
function limparReservas(s) {
    var t = agora();
    for (var _i = 0, _a = Object.keys(s.reservas); _i < _a.length; _i++) {
        var u = _a[_i];
        if (s.reservas[u] <= t)
            delete s.reservas[u];
    }
}
/** Ocupação = maior entre as reservas vivas e o que o servidor da cidade informou. */
function ocupadas(s) {
    return Math.max(Object.keys(s.reservas).length, s.ocupadasCidade || 0);
}
function lerMinhaSala(nk, userId) {
    var r = nk.storageRead([{ collection: COL_LOBBY, key: "minha_sala", userId: userId }]);
    return r.length ? r[0].value : null;
}
function renovarReserva(nk, salaId, userId) {
    var _a = lerSala(nk, salaId), s = _a.s, versao = _a.versao;
    if (!s || !(s.reservas[userId] > agora()) || (s.vence && s.vence <= agora()))
        return;
    limparReservas(s);
    s.reservas[userId] = agora() + LOBBY.reservaSegundos * 1000;
    try {
        nk.storageWrite([gravacaoSala(s, versao)]);
    }
    catch (e) { /* outro pedido gravou antes: a próxima batida renova */ }
}
/** Tira o jogador da reserva da sala em que estava (voltou ao lobby ou vai para outra). */
function soltarSala(nk, userId) {
    var minha = lerMinhaSala(nk, userId);
    if (!minha)
        return;
    for (var i = 0; i < 3; i++) {
        var _a = lerSala(nk, minha.id), s = _a.s, versao = _a.versao;
        if (!s || !s.reservas[userId])
            break;
        delete s.reservas[userId];
        try {
            nk.storageWrite([gravacaoSala(s, versao)]);
            break;
        }
        catch (e) { /* tenta de novo com a versão nova */ }
    }
    nk.storageDelete([{ collection: COL_LOBBY, key: "minha_sala", userId: userId }]);
}
function nomePublica(n) { return "Pública " + (n < 10 ? "0" + n : String(n)); }
function idPublica(n) { return "publica:" + (n < 10 ? "0" + n : String(n)); }
/** Reserva as vagas de todos numa gravação só (com a versão lida). Devolve null se não couber ou se outro pedido gravou antes. */
function reservar(nk, s, versao, quem, maximo) {
    limparReservas(s);
    var novos = 0;
    for (var _i = 0, quem_1 = quem; _i < quem_1.length; _i++) {
        var u = quem_1[_i];
        if (!s.reservas[u])
            novos++;
    }
    if (ocupadas(s) + novos > maximo)
        return null;
    var vence = agora() + LOBBY.reservaSegundos * 1000;
    for (var _a = 0, quem_2 = quem; _a < quem_2.length; _a++) {
        var u = quem_2[_a];
        s.reservas[u] = vence;
    }
    try {
        nk.storageWrite([gravacaoSala(s, versao)]);
    }
    catch (e) {
        return null;
    }
    return s;
}
function darSala(nk, quem, s) {
    var d = { id: s.id, nome: s.nome, modo: s.modo, codigo: s.codigo, em: agora() };
    nk.storageWrite(quem.map(function (u) {
        return { collection: COL_LOBBY, key: "minha_sala", userId: u, value: d, permissionRead: 1, permissionWrite: 0 };
    }));
    return d;
}
function codigoNovo(nk) {
    for (var i = 0; i < 20; i++) {
        var hex = nk.uuidv4().replace(/-/g, "");
        var c = "PV" + String(parseInt(hex.slice(0, 8), 16) % 10000 + 10000).slice(1);
        if (!lerSala(nk, "privada:" + c).s)
            return c;
    }
    throw erro("não deu para criar a sala agora, tente de novo", ERR_INTERNO);
}
/** Resposta guardada de um pedidoId (repetir o pedido devolve o mesmo, sem nova entrada). */
function respostaGuardada(nk, userId, pedidoId) {
    var r = nk.storageRead([{ collection: COL_LOBBY, key: chaveSegura(nk, "sala_pedido:" + pedidoId), userId: userId }]);
    return r.length ? r[0].value : null;
}
function guardarResposta(nk, userId, pedidoId, resp) {
    nk.storageWrite([{ collection: COL_LOBBY, key: chaveSegura(nk, "sala_pedido:" + pedidoId), userId: userId, value: resp, permissionRead: 0, permissionWrite: 0 }]);
}
/**
 * Entrar no mundo. {modo: "casual"|"privada"|"treino", codigo?, pedidoId}.
 * Casual: o grupo inteiro na mesma sala pública (se o grupo já recebeu uma sala, a mesma). Privada: sem código cria uma para o grupo;
 * com código entra se valer. Treino: só quem pediu; o grupo continua.
 */
var rpcSalaEntrar = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    var p = lerPedido(payload);
    var perfil = garantirConta(nk, logger, userId);
    var b = bloqueioDeEntrada(perfil);
    if (b)
        throw erro(b, ERR_CONDICAO);
    var modo = p.modo === "privada" ? "privada" : p.modo === "treino" ? "treino" : p.modo === "casual" ? "casual" : "";
    if (!modo)
        throw erro("modo inválido", ERR_ARG);
    var pedidoId = texto(p.pedidoId, "pedidoId", 64);
    var guardada = respostaGuardada(nk, userId, pedidoId);
    if (guardada)
        return ok(guardada);
    var _a = grupoDe(nk, userId), g = _a.g, versao = _a.versao;
    var resp;
    if (modo === "treino") {
        soltarSala(nk, userId);
        var s = { id: "treino:" + userId, nome: "Treino individual", modo: "treino", codigo: "", dono: userId,
            criadaEm: agora(), vence: 0, reservas: {}, ocupadasCidade: 0 };
        if (!reservar(nk, s, lerSala(nk, s.id).versao, [userId], 1))
            throw erro("não foi possível reservar o treino, tente novamente", 14);
        var d = darSala(nk, [userId], s);
        resp = { sala: d, membros: [apelidos(nk, [userId])[userId] || ""] };
    }
    else if (modo === "casual") {
        var quem_5 = g.membros.slice();
        var ids = [];
        for (var n = 1; n <= LOBBY.salasPublicas; n++)
            ids.push(idPublica(n));
        var cidades_1 = instancias(nk, ids);
        // Sem nenhuma cidade registrada, mantém o lobby lógico (inclusive nos testes sem FishNet).
        var vinculadas_1 = Object.keys(cidades_1).length > 0;
        if (vinculadas_1 && quem_5.some(function (u) { return u !== userId && lerPerfil(nk, u).faixa !== perfil.faixa; }))
            throw erro("o grupo precisa estar na mesma faixa para entrar na cidade", ERR_CONDICAO);
        var disponiveis = ids.filter(function (id) {
            var c = cidades_1[id];
            return !vinculadas_1 || (c && cidadeAtiva(c) && c.faixa === perfil.faixa);
        });
        if (!disponiveis.length)
            throw erro("nenhuma cidade pública disponível nesta faixa", 14);
        // o grupo já recebeu uma sala pública viva: o resto do grupo vai para a mesma
        if (g.sala && g.sala.modo === "casual") {
            var x = lerSala(nk, g.sala.id);
            var atual_1 = x.s;
            var viva = atual_1 && quem_5.some(function (u) { return atual_1.reservas[u] > agora(); });
            var disponivel = disponiveis.indexOf(g.sala.id) >= 0;
            if (atual_1 && vinculadas_1 && disponivel)
                atual_1.ocupadasCidade = cidades_1[g.sala.id].jogadores;
            if (atual_1 && disponivel && (viva || !vinculadas_1) && reservar(nk, atual_1, x.versao, [userId], CONFIG.salaMaxJogadores)) {
                var d_1 = darSala(nk, [userId], atual_1);
                resp = { sala: d_1, membros: quem_5.map(function (u) { return apelidos(nk, quem_5)[u] || ""; }) };
                if (vinculadas_1)
                    resp.cidade = cidades_1[atual_1.id].id;
                if (vinculadas_1 && ctx.env && ctx.env["URL_SIMULACAO"])
                    resp.sala.protocoloVoo = "comandos-v1";
                guardarResposta(nk, userId, pedidoId, resp);
                return ok(resp);
            }
            if (vinculadas_1 && viva)
                throw erro("a cidade do grupo não está disponível agora", 14);
        }
        for (var _i = 0, quem_3 = quem_5; _i < quem_3.length; _i++) {
            var u = quem_3[_i];
            soltarSala(nk, u);
        }
        var achada = null;
        // enche a sala mais cheia que ainda cabe o grupo inteiro (como o cidade_entrar); sem vaga para todos juntos, ninguém entra
        var candidatas = [];
        for (var _b = 0, disponiveis_1 = disponiveis; _b < disponiveis_1.length; _b++) {
            var id = disponiveis_1[_b];
            var n = Number(id.slice("publica:".length));
            var x = lerSala(nk, id);
            var s = x.s || { id: id, nome: nomePublica(n), modo: "casual", codigo: "", dono: "", criadaEm: agora(), vence: 0, reservas: {}, ocupadasCidade: 0 };
            if (vinculadas_1)
                s.ocupadasCidade = cidades_1[id].jogadores;
            limparReservas(s);
            candidatas.push({ s: s, versao: x.versao });
        }
        candidatas.sort(function (a, b) { return ocupadas(b.s) - ocupadas(a.s); });
        for (var _c = 0, candidatas_1 = candidatas; _c < candidatas_1.length; _c++) {
            var c = candidatas_1[_c];
            if (ocupadas(c.s) + quem_5.length > CONFIG.salaMaxJogadores)
                continue;
            achada = reservar(nk, c.s, c.versao, quem_5, CONFIG.salaMaxJogadores);
            if (achada)
                break;
        }
        if (!achada)
            throw erro("Nenhuma sala pública tem vaga para o grupo inteiro agora. Tente de novo em instantes.", 14);
        var d = darSala(nk, quem_5, achada);
        g.sala = d;
        nk.storageWrite([gravacaoGrupo(g, versao)]);
        var nomes_3 = apelidos(nk, quem_5);
        resp = { sala: d, membros: quem_5.map(function (u) { return nomes_3[u] || ""; }) };
        if (vinculadas_1)
            resp.cidade = cidades_1[achada.id].id;
        if (vinculadas_1 && ctx.env && ctx.env["URL_SIMULACAO"])
            resp.sala.protocoloVoo = "comandos-v1";
    }
    else {
        var codigo = typeof p.codigo === "string" ? p.codigo.replace(/\s+/g, "").toUpperCase() : "";
        if (codigo) {
            if (!/^PV\d{4}$/.test(codigo))
                throw erro("Código inválido.", ERR_NAO_ACHOU);
            var x = lerSala(nk, "privada:" + codigo);
            if (!x.s || x.s.vence <= agora())
                throw erro("Código inválido ou vencido.", ERR_NAO_ACHOU);
            var cidade = instancias(nk, [x.s.id])[x.s.id];
            if (cidade) {
                if (cidade.faixa !== perfil.faixa)
                    throw erro("sala indisponível nesta faixa", ERR_CONDICAO);
                if (!cidadeAtiva(cidade))
                    throw erro("cidade indisponível", 14);
                x.s.ocupadasCidade = cidade.jogadores;
                if (cidade.jogadores >= CONFIG.jogadoresPorCidade)
                    throw erro("A sala está cheia.", ERR_CONDICAO);
            }
            soltarSala(nk, userId);
            var s = reservar(nk, x.s, x.versao, [userId], CONFIG.salaMaxJogadores);
            if (!s)
                throw erro("A sala está cheia.", ERR_CONDICAO);
            var d = darSala(nk, [userId], s);
            resp = { sala: d, membros: [apelidos(nk, [userId])[userId] || ""] };
        }
        else {
            var quem = g.membros.slice();
            for (var _d = 0, quem_4 = quem; _d < quem_4.length; _d++) {
                var u = quem_4[_d];
                soltarSala(nk, u);
            }
            var c = codigoNovo(nk);
            var s = { id: "privada:" + c, nome: "Privada • " + c, modo: "privada", codigo: c, dono: userId,
                criadaEm: agora(), vence: agora() + LOBBY.privadaSegundos * 1000, reservas: {}, ocupadasCidade: 0 };
            var r = reservar(nk, s, "*", quem, CONFIG.salaMaxJogadores);
            if (!r)
                throw erro("não deu para criar a sala agora, tente de novo", ERR_INTERNO);
            var d = darSala(nk, quem, r);
            g.sala = d;
            nk.storageWrite([gravacaoGrupo(g, versao)]);
            var nomes_4 = apelidos(nk, quem);
            resp = { sala: d, membros: quem.map(function (u) { return nomes_4[u] || ""; }) };
        }
    }
    guardarResposta(nk, userId, pedidoId, resp);
    return ok(resp);
};
/** Voltou ao lobby: solta a vaga. O grupo continua; a sala do grupo some quando ninguém do grupo está mais nela. */
var rpcSalaSair = function (ctx, logger, nk, payload) {
    var userId = exigirJogador(ctx, nk);
    soltarSala(nk, userId);
    var _a = grupoDe(nk, userId), g = _a.g, versao = _a.versao;
    if (g.sala) {
        var ainda = g.membros.filter(function (u) { var m = lerMinhaSala(nk, u); return !!m && m.id === g.sala.id; });
        if (!ainda.length) {
            g.sala = null;
            nk.storageWrite([gravacaoGrupo(g, versao)]);
        }
    }
    return ok({});
};
/** Servidor da cidade (FishNet, quando existir) informa quantos jogadores estão de fato numa sala pública. */
var rpcServidorSalaStatus = function (ctx, logger, nk, payload) {
    var p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    var n = inteiro(p.numero, "numero", 1, LOBBY.salasPublicas);
    var id = idPublica(n);
    var x = lerSala(nk, id);
    var s = x.s || { id: id, nome: nomePublica(n), modo: "casual", codigo: "", dono: "", criadaEm: agora(), vence: 0, reservas: {}, ocupadasCidade: 0 };
    s.ocupadasCidade = inteiro(p.jogadores, "jogadores", 0, 1000);
    nk.storageWrite([gravacaoSala(s, x.versao)]);
    return ok({ sala: id, ocupadas: ocupadas(s) });
};
// Entrada do módulo: o Nakama chama InitModule ao ligar. Carrega os dados e registra todas as rotas.
var InitModule = function (ctx, logger, nk, initializer) {
    // confere os dados já na partida (um arquivo quebrado impede o servidor de ligar, em vez de falhar no meio do jogo)
    carregarCatalogo(nk, logger);
    carregarChat(nk, logger);
    carregarLojas(nk, logger);
    carregarSkinsPipa(nk, logger);
    // Reserva os nomes já ocupados antes de aceitar cadastros; as chaves ficam no usuário de sistema após exclusões.
    reservarApelidosExistentes(nk);
    // jogo do jogador
    initializer.registerRpc("conta_estado", rpcContaEstado);
    initializer.registerRpc("conta_nascimento", rpcContaNascimento);
    initializer.registerRpc("responsavel_codigo", rpcResponsavelCodigo);
    initializer.registerRpc("responsavel_aceitar", rpcResponsavelAceitar);
    initializer.registerRpc("responsavel_controles", rpcResponsavelControles);
    initializer.registerRpc("equipar", rpcEquipar);
    initializer.registerRpc("loja_comprar", rpcLojaComprar);
    initializer.registerRpc("loja_comprar_equip", rpcLojaComprarEquip);
    initializer.registerRpc("equip_mover", rpcEquipMover);
    initializer.registerRpc("rubi_para_coin", rpcRubiParaCoin);
    initializer.registerRpc("bau_ofertas", rpcBauOfertas);
    initializer.registerRpc("bau_comprar", rpcBauComprar);
    initializer.registerRpc("lojas_estado", rpcLojasEstado);
    initializer.registerRpc("manobra_comprar", rpcManobraComprar);
    initializer.registerRpc("manobra_equipar", rpcManobraEquipar);
    initializer.registerRpc("manobra_desequipar", rpcManobraDesequipar);
    initializer.registerRpc("rodas_peca_comprar", rpcRodasPecaComprar);
    initializer.registerRpc("rodas_visual", rpcRodasVisual);
    initializer.registerRpc("bike_recuperar", rpcBikeRecuperar);
    initializer.registerRpc("pipa_skin_comprar", rpcPipaSkinComprar);
    initializer.registerRpc("pipa_skin_aplicar", rpcPipaSkinAplicar);
    initializer.registerRpc("equip_recuperar", rpcEquipRecuperar);
    initializer.registerRpc("equip_completar_linha", rpcEquipCompletarLinha);
    initializer.registerRpc("equip_aumentar_rabiola", rpcEquipAumentarRabiola); // 11/12/2026 (item 3)
    initializer.registerRpc("equip_vender", rpcEquipVender);
    initializer.registerRpc("equip_restaurar", rpcEquipRestaurar);
    initializer.registerRpc("equip_equipar_pipa", rpcEquipEquiparPipa);
    initializer.registerRpc("equip_equipar_carretel", rpcEquipEquiparCarretel);
    initializer.registerRpc("equip_instalar_linha", rpcEquipInstalarLinha);
    initializer.registerRpc("equip_montar", rpcEquipMontar);
    initializer.registerRpc("equip_desmontar", rpcEquipDesmontar);
    initializer.registerRpc("diarias_estado", rpcDiariasEstado);
    initializer.registerRpc("cida_aceitar", rpcCidaAceitar);
    initializer.registerRpc("troca_propor", rpcTrocaPropor);
    initializer.registerRpc("troca_aceitar", rpcTrocaAceitar);
    initializer.registerRpc("troca_fechar", rpcTrocaFechar);
    initializer.registerRpc("cidade_entrar", rpcCidadeEntrar);
    initializer.registerRpc("cidade_passo", rpcCidadePasso);
    initializer.registerRpc("fatear_estado", rpcFatearEstado);
    // 12/12/2026: lobby online V4 (lobby.ts)
    initializer.registerRpc("avatar_salvar", rpcAvatarSalvar);
    initializer.registerRpc("lobby_presenca", rpcLobbyPresenca);
    initializer.registerRpc("amigos_lista", rpcAmigosLista);
    initializer.registerRpc("amigos_pedir", rpcAmigosPedir);
    initializer.registerRpc("amigos_responder", rpcAmigosResponder);
    initializer.registerRpc("grupo_estado", rpcGrupoEstado);
    initializer.registerRpc("grupo_convidar", rpcGrupoConvidar);
    initializer.registerRpc("grupo_responder", rpcGrupoResponder);
    initializer.registerRpc("grupo_cancelar", rpcGrupoCancelar);
    initializer.registerRpc("grupo_remover", rpcGrupoRemover);
    initializer.registerRpc("grupo_sair", rpcGrupoSair);
    initializer.registerRpc("sala_entrar", rpcSalaEntrar);
    initializer.registerRpc("sala_sair", rpcSalaSair);
    // Modo Online, decisões de 01/12/2026 (online.ts e moderacao.ts)
    initializer.registerRpc("boas_vindas_aceitar", rpcBoasVindasAceitar);
    initializer.registerRpc("boas_vindas_concluir", rpcBoasVindasConcluir);
    initializer.registerRpc("carretel_cor_comprar", rpcCarretelCorComprar);
    initializer.registerRpc("carretel_cor_equipar", rpcCarretelCorEquipar);
    initializer.registerRpc("equip_pipa_gratis", rpcEquipPipaGratis);
    // 02/12/2026 (lote 02/12, item 07): pipa cortada caída no mapa (pipa_caida.ts)
    initializer.registerRpc("equip_pipa_caiu", rpcEquipPipaCaiu);
    initializer.registerRpc("equip_linha_abandonar", rpcEquipLinhaAbandonar);
    initializer.registerRpc("equip_pipa_chao_pegar", rpcEquipPipaChaoPegar);
    initializer.registerRpc("pipa_chao_lista", rpcPipaChaoLista);
    initializer.registerRpc("pipa_chao_pegar_outro", rpcPipaChaoPegarOutro);
    initializer.registerRpc("moderacao_avisos_lidos", rpcModeracaoAvisosLidos);
    // só servidores (http_key + segredo)
    initializer.registerRpc("servidor_cidade_status", rpcServidorCidadeStatus);
    initializer.registerRpc("servidor_fatear_evento", rpcServidorFatearEvento);
    initializer.registerRpc("servidor_jogador", rpcServidorJogador);
    initializer.registerRpc("servidor_sala_status", rpcServidorSalaStatus); // 12/12/2026: lobby V4
    initializer.registerRpc("servidor_recompensa", rpcServidorRecompensa);
    initializer.registerRpc("servidor_corte", rpcServidorCorte);
    initializer.registerRpc("servidor_cida", rpcServidorCida);
    initializer.registerRpc("servidor_equip_evento", rpcServidorEquipEvento);
    initializer.registerRpc("teste_relogio", rpcTesteRelogio);
    initializer.registerRpc("site_rubis_creditar", rpcSiteRubisCreditar);
    initializer.registerRpc("site_rubis_estornar", rpcSiteRubisEstornar);
    initializer.registerRpc("site_idade_verificada", rpcSiteIdadeVerificada);
    initializer.registerRpc("braip_postback", rpcBraipPostback);
    initializer.registerRpc("site_braip_config", rpcSiteBraipConfig);
    initializer.registerRpc("site_braip_avisos", rpcSiteBraipAvisos);
    initializer.registerRpc("site_braip_fundadores", rpcSiteBraipFundadores);
    // beta fechado (beta.ts; contrato em tools/online/CONTRATO_BETA.md)
    // públicas: o Caddy expõe POST /publico/<nome> e põe a http_key; recusam chamada com sessão
    initializer.registerRpc("publico_apelido_disponivel", rpcPublicoApelidoDisponivel);
    initializer.registerRpc("publico_cadastrar", rpcPublicoCadastrar);
    initializer.registerRpc("publico_confirmar_email", rpcPublicoConfirmarEmail);
    initializer.registerRpc("publico_reenviar_codigo", rpcPublicoReenviarCodigo);
    initializer.registerRpc("publico_senha_esqueci", rpcPublicoSenhaEsqueci);
    initializer.registerRpc("publico_senha_trocar", rpcPublicoSenhaTrocar);
    initializer.registerRpc("publico_bilhete_trocar", rpcPublicoBilheteTrocar);
    initializer.registerRpc("publico_google", rpcPublicoGoogle);
    initializer.registerRpc("publico_contas", rpcPublicoContas); // contador de contas do site (contagem.ts)
    // com sessão, fora da trava (site e launcher)
    initializer.registerRpc("conta_situacao", rpcContaSituacao);
    initializer.registerRpc("conta_apoiador_telefone", rpcContaApoiadorTelefone);
    initializer.registerRpc("download_link", rpcDownloadLink);
    initializer.registerRpc("beta_ativar", rpcBetaAtivar);
    initializer.registerRpc("launcher_bilhete", rpcLauncherBilhete);
    // deploy/beta.sh (http_key + SEGREDO_SITE) e teste local
    initializer.registerRpc("admin_beta", rpcAdminBeta);
    initializer.registerRpc("admin_moderar", rpcAdminModerar); // deploy/moderar.sh (moderacao.ts)
    initializer.registerRpc("teste_beta", rpcTesteBeta);
    // 09/12/2026: missões "A roda da Vila" (missoes.ts)
    initializer.registerRpc("missoes_estado", rpcMissoesEstado);
    initializer.registerRpc("missoes_aceitar", rpcMissoesAceitar);
    initializer.registerRpc("missoes_progresso", rpcMissoesProgresso);
    initializer.registerRpc("missoes_concluir", rpcMissoesConcluir);
    var vetor = vetorAwsSigV4(nk);
    if (!vetor.confere)
        logger.error("assinatura S3 (SigV4) NÃO confere com o exemplo da AWS: download_link vai gerar links errados %s", JSON.stringify(vetor));
    // login e chat
    initializer.registerBeforeAuthenticateEmail(antesLoginEmail);
    initializer.registerBeforeLinkEmail(proibidoParaJogador);
    initializer.registerBeforeUnlinkEmail(proibidoParaJogador);
    initializer.registerBeforeAuthenticateCustom(antesLoginCustom);
    initializer.registerBeforeLinkCustom(antesLigarCustom);
    initializer.registerBeforeUpdateAccount(antesAtualizarConta);
    initializer.registerBeforeWriteStorageObjects(proibidoParaJogador);
    initializer.registerBeforeDeleteStorageObjects(proibidoParaJogador);
    initializer.registerBeforeAuthenticateDevice(proibidoParaJogador);
    initializer.registerBeforeLinkDevice(proibidoParaJogador);
    // Google só pela rota /publico/google (confere o nosso GOOGLE_CLIENT_ID, idade e termos); direto no Nakama, não
    initializer.registerBeforeAuthenticateGoogle(proibidoParaJogador);
    initializer.registerBeforeLinkGoogle(proibidoParaJogador);
    initializer.registerBeforeAuthenticateApple(proibidoParaJogador);
    initializer.registerBeforeLinkApple(proibidoParaJogador);
    initializer.registerBeforeAuthenticateFacebook(proibidoParaJogador);
    initializer.registerBeforeLinkFacebook(proibidoParaJogador);
    initializer.registerBeforeAuthenticateFacebookInstantGame(proibidoParaJogador);
    initializer.registerBeforeLinkFacebookInstantGame(proibidoParaJogador);
    initializer.registerBeforeAuthenticateGameCenter(proibidoParaJogador);
    initializer.registerBeforeLinkGameCenter(proibidoParaJogador);
    initializer.registerBeforeAuthenticateSteam(proibidoParaJogador);
    initializer.registerBeforeLinkSteam(proibidoParaJogador);
    initializer.registerRtBefore("ChannelJoin", antesEntrarCanal);
    initializer.registerRtBefore("ChannelMessageSend", antesMandarMensagem);
    logger.info("Pipa Verse: módulo carregado");
};
