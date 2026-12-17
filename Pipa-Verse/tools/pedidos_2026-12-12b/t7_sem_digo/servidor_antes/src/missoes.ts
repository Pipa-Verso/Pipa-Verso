// ------------------------------------------------------------ missões "A roda da Vila" (09/12/2026)
//
// Documento "Tutorial e Missões do Otávio" (v1.0, 09/12/2026): seis missões solo com o Otávio. No online o servidor é quem manda:
// guarda o progresso por jogador (jogador/missoes_roda_vila), aceita só a missão liberada, confere o mínimo de cada uma na conclusão
// e paga uma vez por missão por jogador (movimento "missao:roda_vila:N", o mesmo id do Modo História). O pagamento, os itens e o
// avanço da etapa vão juntos numa gravação só (movimentar): repetir o pedido, ou o jogo fechar na hora, não paga duas vezes e não
// perde o avanço. Sem o Digo no online (decisão de 01/12/2026): o tutorial conta como feito e a M01 já fica liberada.
// Cliente: Scripts/JogoRodaVila*.cs e Historia/RodaVila.cs (AplicarDoServidor).

const CHAVE_RODA_VILA = "missoes_roda_vila";
const RODA_MISSOES = 6;
/** Reelo Coins por missão (tabela "Recompensas aprovadas para teste"): 520 no arco. */
const RODA_COINS = [0, 100, 60, 50, 70, 90, 150];
/** Segundos mínimos entre aceitar e concluir (o relô tem 3 rodadas no mínimo). */
const RODA_MIN_SEGUNDOS = [0, 45, 8, 3, 20, 15, 15];
/** M01: Linha nível 2 avulsa (60 m), sem carretel: os carretéis vão ser reformulados (Eduardo, 10/12/2026). */
const RODA_NIVEL_LINHA_M01 = 2;
const RODA_EMBLEMA = "missao_emblema_roda_vila";
/** As estampas da M03 (RodaVila.Estampas no cliente): skin de pipa de papel, grátis, só por esta missão. */
const RODA_ESTAMPAS = ["estampa_vila_laranja_azul", "estampa_vila_amarelo_preto", "estampa_vila_vermelho_branco", "estampa_vila_verde_rosa"];
/** M05: distância mínima entre dois pontos de largada (JogoRodaVilaPosicoes.M05_PERTO). */
const RODA_POSICOES_MIN = 4.5;

interface PontoRoda { x: number; y: number; z: number; }

interface EstadoRodaVilaSrv {
    tutorialFeito: boolean;
    /** Missão liberada (1–6); 7 = arco concluído. */
    etapa: number;
    emAndamento: boolean;
    /** Último objetivo concluído da missão em andamento (99 = tudo feito, falta receber). */
    objetivo: number;
    concluidas: number[];
    pagas: number[];
    /** Hora do aceite da missão em andamento (ms). */
    aceitaEm: number;
    pontoRoda: PontoRoda | null;
    estampa: string;
    convites: boolean[];
    posicoes: PontoRoda[];
}

function rodaInicial(): EstadoRodaVilaSrv {
    return { tutorialFeito: true, etapa: 1, emAndamento: false, objetivo: 0, concluidas: [], pagas: [], aceitaEm: 0, pontoRoda: null, estampa: "", convites: [false, false], posicoes: [] };
}

function lerRodaVila(nk: nkruntime.Nakama, userId: string): { r: EstadoRodaVilaSrv, versao: string } {
    const lido = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_RODA_VILA, userId: userId }]);
    if (!lido.length) return { r: rodaInicial(), versao: "*" };
    const r = copia(lido[0].value) as EstadoRodaVilaSrv;
    const base = rodaInicial();
    if (!r.concluidas) r.concluidas = [];
    if (!r.pagas) r.pagas = [];
    if (!r.convites || r.convites.length < 2) r.convites = base.convites;
    if (!r.posicoes) r.posicoes = [];
    if (typeof r.estampa !== "string") r.estampa = "";
    if (typeof r.etapa !== "number") r.etapa = 1;
    return { r: r, versao: lido[0].version };
}

function gravacaoRodaVila(userId: string, r: EstadoRodaVilaSrv, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_JOGADOR, key: CHAVE_RODA_VILA, userId: userId, value: r, version: versao, permissionRead: 1, permissionWrite: 0 };
}

/** O que o cliente recebe (RodaVila.AplicarDoServidor). */
function resumoRodaVila(r: EstadoRodaVilaSrv): { [k: string]: any } {
    return {
        tutorialFeito: r.tutorialFeito, etapa: r.etapa, emAndamento: r.emAndamento, objetivo: r.objetivo,
        concluidas: r.concluidas, pagas: r.pagas, pontoRoda: r.pontoRoda, estampa: r.estampa, convites: r.convites, posicoes: r.posicoes,
    };
}

/** Estampa da roda (para o rpcPipaSkinAplicar aceitar como skin que o jogador tem). */
function estampaRodaVila(id: string): { coins: number, material: string } | null {
    return RODA_ESTAMPAS.indexOf(id) >= 0 ? { coins: 0, material: "Papel" } : null;
}

function lerPontoRoda(v: any, nome: string): PontoRoda {
    if (!v || typeof v !== "object") throw erro(nome + " inválido", ERR_ARG);
    const p = { x: Number(v.x), y: Number(v.y), z: Number(v.z) };
    if (!isFinite(p.x) || !isFinite(p.y) || !isFinite(p.z) || Math.abs(p.x) > 5000 || Math.abs(p.z) > 5000 || Math.abs(p.y) > 1000)
        throw erro(nome + " inválido", ERR_ARG);
    return { x: Math.round(p.x * 100) / 100, y: Math.round(p.y * 100) / 100, z: Math.round(p.z * 100) / 100 };
}

function missaoDoPedido(p: { [k: string]: any }, r: EstadoRodaVilaSrv): number {
    const m = inteiro(p.missao, "missão", 1, RODA_MISSOES);
    if (m !== r.etapa) throw erro(r.etapa > RODA_MISSOES ? "Você já completou a roda da Vila." : "Essa missão ainda não está liberada.", ERR_CONDICAO);
    return m;
}

/** Junta ao estado o que a missão escolheu (ponto da roda, estampa, convites, posições), conferindo cada coisa. */
function aplicarEscolhas(p: { [k: string]: any }, r: EstadoRodaVilaSrv, m: number): void {
    if (m === 2 && p.pontoRoda !== undefined) r.pontoRoda = lerPontoRoda(p.pontoRoda, "ponto da roda");
    if (m === 3 && p.estampa !== undefined) {
        if (RODA_ESTAMPAS.indexOf(p.estampa) < 0) throw erro("estampa desconhecida", ERR_ARG);
        r.estampa = p.estampa;
    }
    if (m === 4 && Array.isArray(p.convites)) {
        // convite feito não se desfaz (interromper conserva os convites)
        r.convites = [r.convites[0] || p.convites[0] === true, r.convites[1] || p.convites[1] === true];
    }
    if (m === 5 && Array.isArray(p.posicoes)) {
        if (p.posicoes.length > 3) throw erro("posições demais", ERR_ARG);
        const ps: PontoRoda[] = [];
        for (let i = 0; i < p.posicoes.length; i++) ps.push(lerPontoRoda(p.posicoes[i], "posição"));
        r.posicoes = ps;
    }
}

/** Confere o mínimo de cada missão antes de pagar. */
function conferirMissao(r: EstadoRodaVilaSrv, m: number): void {
    if (m === 2 && !r.pontoRoda) throw erro("Faça o voo de teste no ponto com saída para o vento.", ERR_CONDICAO);
    if (m === 3 && RODA_ESTAMPAS.indexOf(r.estampa) < 0) throw erro("Escolha a estampa da pipa da roda.", ERR_CONDICAO);
    if (m === 4 && !(r.convites[0] && r.convites[1])) throw erro("Ainda falta chamar uma das turmas.", ERR_CONDICAO);
    if (m === 5) {
        if (r.posicoes.length !== 3) throw erro("Ponha os três num ponto de largada.", ERR_CONDICAO);
        for (let i = 0; i < 3; i++) for (let j = i + 1; j < 3; j++) {
            const a = r.posicoes[i], b = r.posicoes[j];
            if (Math.sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z)) < RODA_POSICOES_MIN) throw erro("Tem dois pontos de largada perto demais.", ERR_CONDICAO);
        }
    }
}

function avancarRoda(r: EstadoRodaVilaSrv, m: number): void {
    if (r.concluidas.indexOf(m) < 0) r.concluidas.push(m);
    if (r.pagas.indexOf(m) < 0) r.pagas.push(m);
    r.etapa = Math.max(r.etapa, m + 1);
    r.emAndamento = false; r.objetivo = 0; r.aceitaEm = 0;
}

/** Estado das missões. Pedido: {}. Resposta: { rodaVila }. */
const rpcMissoesEstado: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    return ok({ rodaVila: resumoRodaVila(lerRodaVila(nk, userId).r) });
};

/** Aceitou a missão liberada (conversa com o Otávio). Repetir não muda a hora do aceite. Pedido: { missao }. Resposta: { rodaVila }. */
const rpcMissoesAceitar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    const p = lerPedido(payload);
    const { r, versao } = lerRodaVila(nk, userId);
    missaoDoPedido(p, r);
    if (!r.emAndamento || !r.aceitaEm) {
        r.emAndamento = true; r.objetivo = 0; r.aceitaEm = agoraMs(ctx, nk);
        try { nk.storageWrite([gravacaoRodaVila(userId, r, versao)]); }
        catch (e) { throw erro("as missões mudaram em outro lugar, tente de novo", 10 as nkruntime.Codes); }
    }
    return ok({ rodaVila: resumoRodaVila(r) });
};

/**
 * Progresso da missão em andamento (último objetivo, escolhas feitas) ou saída dela. "parou" = a M01 foi interrompida ou perdida:
 * volta a ficar só liberada, com o placar zerado. Pedido: { missao, objetivo, parou?, pontoRoda?, estampa?, convites?, posicoes? }.
 * Resposta: { rodaVila }.
 */
const rpcMissoesProgresso: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    const p = lerPedido(payload);
    const { r, versao } = lerRodaVila(nk, userId);
    const m = missaoDoPedido(p, r);
    if (!r.emAndamento) throw erro("Fale com o Otávio para começar a missão.", ERR_CONDICAO);
    if (p.parou === true && m === 1) { r.emAndamento = false; r.objetivo = 0; r.aceitaEm = 0; }
    else {
        aplicarEscolhas(p, r, m);
        if (p.objetivo !== undefined) r.objetivo = Math.max(r.objetivo, inteiro(p.objetivo, "objetivo", 0, 99));
    }
    try { nk.storageWrite([gravacaoRodaVila(userId, r, versao)]); }
    catch (e) { throw erro("as missões mudaram em outro lugar, tente de novo", 10 as nkruntime.Codes); }
    return ok({ rodaVila: resumoRodaVila(r) });
};

/**
 * Missão cumprida: confere, paga (uma vez: coins + o item da missão), libera só a próxima. Repetido ou já pago: só devolve o estado.
 * M01: Linha nível 2 (60 m, bag) · M03: a estampa escolhida (equip.skins) · M06: o Emblema Da Roda da Vila (itens).
 * Pedido: { missao, pontoRoda?, estampa?, convites?, posicoes? }. Resposta: { pago, saldo, itens, equip, rodaVila }.
 */
const rpcMissoesConcluir: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    const p = lerPedido(payload);
    const { r, versao } = lerRodaVila(nk, userId);
    const m = inteiro(p.missao, "missão", 1, RODA_MISSOES);
    const idMov = "missao:roda_vila:" + m;
    const resposta = function (pago: boolean, rr: EstadoRodaVilaSrv) {
        const inv = lerInventario(nk, userId).inv;
        return ok({ pago: pago, saldo: saldoDe(nk, userId), itens: inv.itens, equip: inv.equip, rodaVila: resumoRodaVila(rr) });
    };
    // já paga (pedido repetido ou o jogo fechou na hora da resposta): reconhece e não paga de novo
    if (r.pagas.indexOf(m) >= 0 || m < r.etapa) return resposta(false, r);
    if (movimentoExiste(nk, userId, idMov)) {
        avancarRoda(r, m);
        try { nk.storageWrite([gravacaoRodaVila(userId, r, versao)]); } catch (e) { /* outro pedido já gravou */ }
        return resposta(false, lerRodaVila(nk, userId).r);
    }
    missaoDoPedido(p, r);
    if (!r.emAndamento || !r.aceitaEm) throw erro("Fale com o Otávio para começar a missão.", ERR_CONDICAO);
    if (agoraMs(ctx, nk) - r.aceitaEm < RODA_MIN_SEGUNDOS[m] * 1000) throw erro("A missão ainda não terminou.", ERR_CONDICAO);
    aplicarEscolhas(p, r, m);
    conferirMissao(r, m);
    const { inv, versao: vInv } = lerInventario(nk, userId);
    if (m === 1) eqNovo(inv.equip, "linha", RODA_NIVEL_LINHA_M01, "missao");
    if (m === 3) { if (!inv.equip.skins) inv.equip.skins = []; if (inv.equip.skins.indexOf(r.estampa) < 0) inv.equip.skins.push(r.estampa); }
    if (m === 6 && inv.itens.indexOf(RODA_EMBLEMA) < 0) inv.itens.push(RODA_EMBLEMA);
    avancarRoda(r, m);
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: RODA_COINS[m], rubis: 0, motivo: "missão A roda da Vila " + m,
        gravar: [gravacaoInventario(userId, inv, vInv), gravacaoRodaVila(userId, r, versao)],
    });
    return resposta(feito, lerRodaVila(nk, userId).r);
};
