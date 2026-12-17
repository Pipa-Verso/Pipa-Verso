// Conversa entre os servidores: a cidade (FishNet) e o site (loja de Rubis, login Discord/Steam, verificação de idade).
// As rotas servidor_* exigem a http_key do Nakama e o segredo do chamador.

const COL_CIDADES = "cidades";

const COL_INSTANCIAS = "cidades_por_sala";
interface Cidade { id: string; faixa: string; endereco: string; porta: number; jogadores: number; visto: number; salaId?: string; }

function cidadeAtiva(c: Cidade): boolean {
    return Date.now() - c.visto <= CONFIG.cidadeSilencioSegundos * 1000;
}

function instancias(nk: nkruntime.Nakama, ids: string[]): { [id: string]: Cidade } {
    const mapa: { [id: string]: Cidade } = {};
    for (const r of nk.storageRead(ids.map(function (id) {
        return { collection: COL_INSTANCIAS, key: id, userId: SISTEMA };
    }))) mapa[r.key] = r.value as Cidade;
    return mapa;
}

/** Cidade avisa que está viva, a cada poucos segundos. */
const rpcServidorCidadeStatus: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const c: Cidade = {
        id: texto(p.cidade, "cidade", 64), faixa: texto(p.faixa, "faixa", 16),
        endereco: texto(p.endereco, "endereco", 255), porta: inteiro(p.porta, "porta", 1, 65535),
        jogadores: inteiro(p.jogadores, "jogadores", 0, 1000), visto: Date.now(),
    };
    if (CONFIG.faixas.map(function (f) { return f.id; }).indexOf(c.faixa) < 0) throw erro("faixa inválida", ERR_ARG);
    // O bilhete assina o id da cidade. Nunca reutilizar esse id para outra sala.
    if (p.salaId !== undefined) {
        c.salaId = texto(p.salaId, "salaId", 80);
        const numero = Number(c.salaId.slice("publica:".length));
        const publica = numero >= 1 && numero <= LOBBY.salasPublicas && Math.floor(numero) === numero && c.salaId === idPublica(numero);
        if (!publica && !/^privada:PV\d{4}$/.test(c.salaId)
            && !/^treino:[a-zA-Z0-9_-]+$/.test(c.salaId)) throw erro("sala inválida", ERR_ARG);
    }
    const anterior = nk.storageRead([{ collection: COL_CIDADES, key: c.id, userId: SISTEMA }])[0];
    if (anterior && anterior.value.salaId !== c.salaId) throw erro("cidade já vinculada a outro destino", ERR_CONDICAO);
    const gravar: nkruntime.StorageWriteRequest[] = [{ collection: COL_CIDADES, key: c.id, userId: SISTEMA,
        value: c, version: anterior ? anterior.version : "*", permissionRead: 0, permissionWrite: 0 }];
    if (c.salaId) {
        const atual = nk.storageRead([{ collection: COL_INSTANCIAS, key: c.salaId, userId: SISTEMA }])[0];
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
const rpcCidadeEntrar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const perfil = garantirConta(nk, logger, userId);
    const b = bloqueioDeEntrada(perfil);
    if (b) throw erro(b, ERR_CONDICAO);
    const minha = lerMinhaSala(nk, userId);
    const pedido = lerPedido(payload);
    if (pedido.salaId !== undefined && (!minha || pedido.salaId !== minha.id))
        throw erro("a reserva mudou, volte ao lobby", ERR_CONDICAO);
    let melhor: Cidade | null = null;
    if (minha) {
        const s = lerSala(nk, minha.id).s;
        if (!s || s.modo !== minha.modo || !(s.reservas[userId] > agora()) ||
            (s.vence && s.vence <= agora()) || (s.modo === "treino" && s.dono !== userId))
            throw erro("reserva inválida ou vencida, volte ao lobby", ERR_CONDICAO);
        const c = instancias(nk, [s.id])[s.id];
        if (c && c.salaId === s.id && c.faixa === perfil.faixa && cidadeAtiva(c)
            && c.jogadores < (s.modo === "treino" ? 1 : CONFIG.jogadoresPorCidade)) melhor = c;
    } else {
        // Clientes anteriores ao lobby só podem receber cidades sem vínculo.
        let cursor: string | undefined;
        do {
            const pagina = nk.storageList(SISTEMA, COL_CIDADES, 100, cursor);
            for (const o of pagina.objects || []) {
                const c = o.value as Cidade;
                if (c.salaId || c.faixa !== perfil.faixa || !cidadeAtiva(c) || c.jogadores >= CONFIG.jogadoresPorCidade) continue;
                if (!melhor || c.jogadores > melhor.jogadores) melhor = c;
            }
            cursor = pagina.cursor;
        } while (cursor);
    }
    if (!melhor) throw erro("nenhuma cidade com vaga agora, tente em instantes", 14 as nkruntime.Codes);   // UNAVAILABLE
    const exp = Math.floor(Date.now() / 1000) + 60;
    const corpo = userId + "|" + melhor.id + "|" + perfil.faixa + "|" + exp;
    const assinatura = nk.base16Encode(nk.hmacSha256Hash(corpo, ctx.env["SEGREDO_CIDADE"]));
    return ok({ endereco: melhor.endereco, porta: melhor.porta, bilhete: corpo + "|" + assinatura });
};

// T4. A cidade decide contatos e física. Cada vooId é único, inclusive entre salas.
// A revisão é a esperada ANTES do evento. Ordem é o contador crescente da simulação.
const COL_FATEAR = "fatear";
interface EstadoFatear {
    vooId: string; cidade: string; salaId: string; participantes: string[]; dono: string;
    revisao: number; ordem: number; linhaMm: number; rabiolaMm: number;
    fase: "controlada" | "solta" | "enroscada" | "coletada";
    enroscadaPor: string; coletadaPor: string; tipo: string; ator: string; eventoId: string;
}

function idFatear(v: any, nome: string): string {
    const id = texto(v, nome, 64);
    if (!/^[A-Za-z0-9_-]+$/.test(id)) throw erro(nome + " inválido", ERR_ARG);
    return id;
}

function validarInstanciaFatear(nk: nkruntime.Nakama, cidade: string, salaId: string, ids: string[]): void {
    const c = instancias(nk, [salaId])[salaId];
    if (!c || c.id !== cidade || c.salaId !== salaId || !cidadeAtiva(c))
        throw erro("cidade ausente ou sem vínculo ativo", ERR_CONDICAO);
    const s = lerSala(nk, salaId).s;
    if (!s || s.id !== salaId || (s.vence && s.vence <= agora())) throw erro("sala indisponível", ERR_CONDICAO);
    // Primeiro a reserva da sala. Só consultar contas de quem consta nela.
    for (const id of ids) {
        if (!(s.reservas[id] > agora()) || (s.modo === "treino" && s.dono !== id))
            throw erro("participante sem reserva nesta instância", ERR_PROIBIDO);
    }
    const reservas = nk.storageRead(ids.map(function (userId) {
        return { collection: COL_LOBBY, key: "minha_sala", userId };
    }));
    if (reservas.length !== ids.length || reservas.some(function (r) {
        return r.value.id !== salaId || r.value.modo !== s.modo;
    })) throw erro("participante fora da sala", ERR_PROIBIDO);
    const contas = nk.accountsGetId(ids);
    if (contas.length !== ids.length || contas.some(function (a) {
        return !a.user.metadata || a.user.metadata.faixa !== c.faixa;
    })) throw erro("participante fora da faixa da cidade", ERR_PROIBIDO);
}

const rpcFatearEstado: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const id = exigirJogador(ctx, nk);
    const vooId = idFatear(lerPedido(payload).vooId, "vooId");
    const r = nk.storageRead([{ collection: COL_FATEAR, key: "voo:" + vooId, userId: SISTEMA }])[0];
    const e = r && r.value as EstadoFatear;
    if (!e || e.participantes.indexOf(id) < 0) throw erro("voo indisponível", ERR_NAO_ACHOU);
    validarInstanciaFatear(nk, e.cidade, e.salaId, [id]);
    return ok(e);
};

function aplicarFatear(e: EstadoFatear, tipo: string, ator: string, linha: number, rabiola: number): void {
    const invalido = erro("transição de fatear inválida", ERR_CONDICAO);
    if (e.fase === "coletada") throw invalido;
    if (tipo !== "rabiola" && rabiola !== e.rabiolaMm) throw invalido;
    if (tipo !== "corte" && tipo !== "fatear" && linha !== e.linhaMm) throw invalido;
    switch (tipo) {
        case "corte":
            if (e.fase !== "controlada" || linha > e.linhaMm) throw invalido;
            e.fase = "solta";
            break;
        case "fatear":
            if (e.fase !== "solta" || linha >= e.linhaMm) throw invalido;
            break;
        case "rabiola":
            if (rabiola >= e.rabiolaMm) throw invalido;
            break;
        case "enrosco":
            if (e.fase !== "solta" || !linha) throw invalido;
            e.fase = "enroscada";
            e.enroscadaPor = ator;
            break;
        case "ruptura":
            if (e.fase !== "enroscada" || e.enroscadaPor !== ator) throw invalido;
            e.fase = "solta";
            e.enroscadaPor = "";
            break;
        case "coleta":
            if (e.fase !== "solta" && e.enroscadaPor !== ator) throw invalido;
            e.fase = "coletada";
            e.enroscadaPor = "";
            e.coletadaPor = ator;
            break;
        default: throw erro("evento desconhecido", ERR_ARG);
    }
}

const rpcServidorFatearEvento: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const cidade = texto(p.cidade, "cidade", 64), salaId = texto(p.salaId, "salaId", 80);
    const vooId = idFatear(p.vooId, "vooId"), eventoId = idFatear(p.eventoId, "eventoId");
    const tipo = texto(p.tipo, "tipo", 16), ator = idFatear(p.ator, "ator");
    const revisao = inteiro(p.revisao, "revisao", 0, 2147483646);
    const ordem = inteiro(p.ordem, "ordem", 1, 2147483647);
    const linha = inteiro(p.linhaMm, "linhaMm", 0, 2147483647);
    const rabiola = inteiro(p.rabiolaMm, "rabiolaMm", 0, 2147483647);
    const voo = { collection: COL_FATEAR, key: "voo:" + vooId, userId: SISTEMA };
    const evento = { collection: COL_FATEAR, key: "evento:" + nk.sha256Hash(vooId + ":" + eventoId), userId: SISTEMA };
    const anterior = nk.storageRead([voo])[0];
    const atual = anterior && anterior.value as EstadoFatear;
    if (atual && (atual.cidade !== cidade || atual.salaId !== salaId)) throw erro("outra instância", ERR_PROIBIDO);
    let participantes: string[];
    if (tipo === "inicio") {
        if (!Array.isArray(p.participantes) || !p.participantes.length || p.participantes.length > CONFIG.salaMaxJogadores)
            throw erro("participantes inválidos", ERR_ARG);
        participantes = [];
        for (const v of p.participantes) {
            const id = idFatear(v, "participante");
            if (participantes.indexOf(id) >= 0) throw erro("participante repetido", ERR_ARG);
            participantes.push(id);
        }
        participantes.sort();
        if (revisao !== 0 || !linha) throw erro("início inválido", ERR_ARG);
    } else {
        if (!atual) throw erro("voo inexistente", ERR_NAO_ACHOU);
        if (p.participantes !== undefined) throw erro("participantes fixados no início", ERR_ARG);
        participantes = atual.participantes;
    }
    // Mesmo no reenvio de início, a lista recebida não pode autorizar um novo ator.
    if (participantes.indexOf(ator) < 0 || (atual && atual.participantes.indexOf(ator) < 0))
        throw erro("ator fora do voo", ERR_PROIBIDO);
    // Só a criação exige todos presentes. Antes de consultar recibos, revalidar ator e instância.
    validarInstanciaFatear(nk, cidade, salaId, atual ? [ator] : participantes);
    // Só os campos do contrato entram no recibo. Nunca persistir o payload de autenticação.
    const assinatura = nk.sha256Hash(JSON.stringify([cidade, salaId, vooId, eventoId, tipo, ator, revisao, ordem, linha, rabiola, participantes]));
    function repeticao(): string | null {
        const r = nk.storageRead([evento])[0];
        if (!r) return null;
        if (r.value.assinatura !== assinatura) throw erro("eventoId reutilizado", ERR_JA_EXISTE);
        return ok(r.value.estado);
    }
    const repetido = repeticao();
    if (repetido) return repetido;
    if (atual && (tipo === "inicio" || revisao !== atual.revisao || ordem <= atual.ordem))
        throw erro("revisão ou ordem inválida", ERR_CONDICAO);
    const e: EstadoFatear = atual || {
        vooId, cidade, salaId, participantes, dono: ator, fase: "controlada", enroscadaPor: "", coletadaPor: "",
        tipo, ator, eventoId, revisao: 0, ordem, linhaMm: linha, rabiolaMm: rabiola,
    };
    if (atual) aplicarFatear(e, tipo, ator, linha, rabiola);
    e.revisao = revisao + 1; e.ordem = ordem; e.tipo = tipo; e.ator = ator; e.eventoId = eventoId;
    e.linhaMm = linha; e.rabiolaMm = rabiola;
    try {
        // Um lote condicional: duas coletas da mesma revisão não podem vencer.
        nk.storageWrite([
            { collection: COL_FATEAR, key: voo.key, userId: SISTEMA, value: e,
                version: anterior ? anterior.version : "*", permissionRead: 0, permissionWrite: 0 },
            { collection: COL_FATEAR, key: evento.key, userId: SISTEMA, value: { assinatura, estado: e },
                version: "*", permissionRead: 0, permissionWrite: 0 },
        ]);
    } catch (err) {
        const resposta = repeticao();
        if (resposta) return resposta;
        const ultimo = nk.storageRead([voo])[0];
        if (ultimo && (!anterior || ultimo.version !== anterior.version)) throw erro("voo alterado, releia o estado", ERR_CONDICAO);
        throw err;
    }
    return ok(e);
};

/** A cidade pergunta como mostrar e tratar um jogador que acabou de entrar. */
const rpcServidorJogador: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const userId = texto(p.userId, "userId", 64);
    const perfil = lerPerfil(nk, userId);
    const conta = nk.accountGetId(userId);
    return ok({
        apelido: conta.user.displayName || conta.user.username, faixa: perfil.faixa || "", chat: modoChat(perfil),
        visual: lerVisual(nk, userId),   // 12/12/2026: sem capítulos, ninguém está "em missão da história" (emMissao/missao saíram)
        avatar: lerAvatar(nk, userId),   // 12/12/2026: o mesmo avatar do lobby (lobby.ts)
    });
};

/** Recompensa que só a cidade pode confirmar (corte de pipa, disputa). Só Coins; Rubi não sai daqui. */
const rpcServidorRecompensa: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const userId = texto(p.userId, "userId", 64);
    const id = texto(p.id, "id", 100);
    const motivo = texto(p.motivo, "motivo", 64);
    const coins = inteiro(p.coins, "coins", 1, 5000);
    const pago = movimentar(nk, logger, { userId: userId, id: "cidade:" + id, coins: coins, rubis: 0, motivo: motivo });
    return ok({ pago: pago });
};

/** Site: pagamento confirmado pelo Pix/cartão. pagamentoId é o id do pagamento no Mercado Pago/Stripe. */
const rpcSiteRubisCreditar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    return ok(creditarPacote(nk, logger, texto(p.userId, "userId", 64), texto(p.pagamentoId, "pagamentoId", 100), p.pacote));
};

/** Credita um pacote de Rubis uma vez só por pagamento (site ou Braip). Estorno anterior com Rubis gastos: paga a dívida primeiro. */
function creditarPacote(nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string, pagamentoId: string, pacoteId: any): { [k: string]: any } {
    const pacote = CONFIG.pacotesRubi.filter(function (x) { return x.id === pacoteId; })[0];
    if (!pacote) throw erro("pacote não existe", ERR_NAO_ACHOU);
    // estorno anterior com Rubis já gastos: esta compra paga a dívida primeiro, na mesma gravação da carteira
    const divida = lerDivida(nk, userId);
    const abate = Math.min(divida.valor, pacote.rubis);
    const pago = movimentar(nk, logger, {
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
const rpcSiteRubisEstornar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    return ok(estornarPagamento(nk, logger, texto(p.userId, "userId", 64), texto(p.pagamentoId, "pagamentoId", 100)));
};

/** Desfaz um pagamento creditado (site ou Braip). Pagamento que nunca foi creditado: erro NOT_FOUND. */
function estornarPagamento(nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string, pagamentoId: string): { [k: string]: any } {
    const r = nk.storageRead([{ collection: COL_TRANSACOES, key: chaveSegura(nk, "pagamento:" + pagamentoId), userId: userId }]);
    if (r.length === 0) throw erro("pagamento não encontrado", ERR_NAO_ACHOU);
    const reg = r[0].value;
    const creditado = typeof reg.rubis === "number" ? reg.rubis : 0;
    const abatido = typeof reg.abatido === "number" ? reg.abatido : 0;
    const saldo = saldoDe(nk, userId);
    const tirar = Math.min(Math.max(creditado, 0), saldo.rubis);
    // o que saiu da carteira volta; o que já foi gasto e o que abateu dívida viram dívida de novo
    const acrescer = (creditado - tirar) + abatido;
    const divida = lerDivida(nk, userId);
    const feito = movimentar(nk, logger, {
        userId: userId, id: "estorno:" + pagamentoId, coins: 0, rubis: -tirar, motivo: "estorno " + pagamentoId,
        gravar: acrescer > 0 ? [gravacaoDivida(userId, divida.valor + acrescer, divida.versao)] : [],
    });
    return { estornado: feito, tirados: feito ? tirar : 0, divida: feito ? acrescer : 0 };
}

const CHAVE_DIVIDA = "divida_rubis";

function lerDivida(nk: nkruntime.Nakama, userId: string): { valor: number; versao: string } {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_DIVIDA, userId: userId }]);
    return r.length ? { valor: r[0].value.valor || 0, versao: r[0].version } : { valor: 0, versao: "*" };
}

function gravacaoDivida(userId: string, valor: number, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_JOGADOR, key: CHAVE_DIVIDA, userId: userId, value: { valor: valor }, version: versao, permissionRead: 0, permissionWrite: 0 };
}

/** Site: resultado da verificação de idade (só o resultado, nunca a foto ou o documento). */
const rpcSiteIdadeVerificada: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    const userId = texto(p.userId, "userId", 64);
    const perfil = lerPerfil(nk, userId);
    perfil.idadeVerificada = p.maiorDe18 === true;
    gravarPerfil(nk, userId, perfil);
    return ok({ chat: modoChat(perfil) });
};

// Endpoint privado configurado pelo operador, nunca pelo jogador.
const rpcCidadePasso: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const url = ctx.env["URL_SIMULACAO"];
    if (!url) throw erro("cidade indisponivel", ERR_CONDICAO);
    const p = lerPedido(payload);
    const salaId = texto(p.salaId, "salaId", 80);
    const seq = inteiro(p.seq, "seq", 1, 2147483647);
    if (typeof p.puxar !== "boolean" || typeof p.recolher !== "boolean" ||
        typeof p.direcao !== "number" || !isFinite(p.direcao) || Math.abs(p.direcao) > 1)
        throw erro("comando invalido", ERR_ARG);
    const bilhete = JSON.parse(rpcCidadeEntrar(ctx, logger, nk, JSON.stringify({salaId})) as string).bilhete;
    const r = nk.httpRequest(url + "/passo", "post",
        { "Content-Type": "application/json", Authorization: "Bearer " + bilhete },
        JSON.stringify({seq, puxar:p.puxar, recolher:p.recolher, direcao:p.direcao}), 3500);
    if (r.code !== 200) throw erro("passo recusado", r.code >= 500 ? 14 as nkruntime.Codes : ERR_CONDICAO);
    const estado = JSON.parse(r.body);
    if (!Array.isArray(estado.pipas) || !estado.pipas.some(function (k:any) {return k.id === ctx.userId;}))
        throw erro("participante ausente", ERR_PROIBIDO);
    return ok({salaId, tick:estado.tick, pipas:estado.pipas, cortes:estado.cortes, recortes:estado.recortes});
};
