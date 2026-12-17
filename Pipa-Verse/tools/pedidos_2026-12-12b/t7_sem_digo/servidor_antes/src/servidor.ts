// Conversa entre os servidores: a cidade (FishNet) e o site (loja de Rubis, login Discord/Steam, verificação de idade).
// Todas estas rotas exigem a http_key do Nakama e o segredo do chamador; o jogo do jogador não consegue chamá-las.

const COL_CIDADES = "cidades";

interface Cidade { id: string; faixa: string; endereco: string; porta: number; jogadores: number; visto: number; }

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
    nk.storageWrite([{ collection: COL_CIDADES, key: c.id, userId: SISTEMA, value: c, permissionRead: 0, permissionWrite: 0 }]);
    return ok();
};

/**
 * Jogador pede para entrar na cidade. Recebe o endereço de uma cidade da faixa dele com vaga
 * e um bilhete assinado que o servidor da cidade confere sem perguntar ao Nakama.
 */
const rpcCidadeEntrar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const perfil = garantirConta(nk, logger, userId);
    const b = bloqueioDeEntrada(perfil);
    if (b) throw erro(b, ERR_CONDICAO);
    const lista = nk.storageList(SISTEMA, COL_CIDADES, 100).objects || [];
    let melhor: Cidade | null = null;
    for (const o of lista) {
        const c = o.value as Cidade;
        if (c.faixa !== perfil.faixa || Date.now() - c.visto > CONFIG.cidadeSilencioSegundos * 1000) continue;
        if (c.jogadores >= CONFIG.jogadoresPorCidade) continue;
        if (!melhor || c.jogadores > melhor.jogadores) melhor = c;   // enche uma cidade antes de abrir outra
    }
    if (!melhor) throw erro("nenhuma cidade com vaga agora, tente em instantes", 14 as nkruntime.Codes);   // UNAVAILABLE
    const exp = Math.floor(Date.now() / 1000) + 60;
    const corpo = userId + "|" + melhor.id + "|" + perfil.faixa + "|" + exp;
    const assinatura = nk.base16Encode(nk.hmacSha256Hash(corpo, ctx.env["SEGREDO_CIDADE"]));
    return ok({ endereco: melhor.endereco, porta: melhor.porta, bilhete: corpo + "|" + assinatura });
};

/** A cidade pergunta como mostrar e tratar um jogador que acabou de entrar. */
const rpcServidorJogador: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const userId = texto(p.userId, "userId", 64);
    const perfil = lerPerfil(nk, userId);
    const conta = nk.accountGetId(userId);
    const camp = lerCampanha(nk, userId).c;
    return ok({
        apelido: conta.user.displayName || conta.user.username, faixa: perfil.faixa || "", chat: modoChat(perfil),
        visual: lerVisual(nk, userId), emMissao: camp.missao !== "", missao: camp.missao,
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
