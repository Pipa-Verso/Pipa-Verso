// Troca entre jogadores (d6): só itens do jogo, nunca Reelo Coin nem Reelo Rubi.
// A proposta fica no servidor; só vale quando o outro aceita, e os dois inventários mudam juntos.

const COL_TROCAS = "trocas";

interface Troca {
    id: string; de: string; para: string;
    deItens: string[]; paraItens: string[];
    criada: number; expira: number;
    situacao: string;   // "aberta" | "feita" | "recusada" | "cancelada"
}

function lerTroca(nk: nkruntime.Nakama, id: string): { t: Troca, versao: string } {
    const r = nk.storageRead([{ collection: COL_TROCAS, key: id, userId: SISTEMA }]);
    if (r.length === 0) throw erro("troca não existe", ERR_NAO_ACHOU);
    return { t: copia(r[0].value) as Troca, versao: r[0].version };
}

function gravacaoTroca(t: Troca, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_TROCAS, key: t.id, userId: SISTEMA, value: t, version: versao, permissionRead: 0, permissionWrite: 0 };
}

function listaItens(nk: nkruntime.Nakama, v: any, nome: string): string[] {
    if (!Array.isArray(v) || v.length > CONFIG.trocaMaxItensPorLado) throw erro(nome + " inválido", ERR_ARG);
    const vistos: { [k: string]: boolean } = {};
    for (const id of v) {
        if (typeof id !== "string" || vistos[id]) throw erro(nome + " inválido", ERR_ARG);
        const it = catalogo(nk)[id];
        if (!it) throw erro("item não existe: " + id, ERR_NAO_ACHOU);
        if (!it.trocavel || it.gratis) throw erro("este item não pode ser trocado: " + id, ERR_PROIBIDO);
        vistos[id] = true;
    }
    return v as string[];
}

/** Item comprado com o saldo inicial da conta não vai para outra conta (decisão de 22/10). */
function conferirSemTroca(inv: Inventario, itens: string[], quem: string): void {
    for (const id of itens) if ((inv.semTroca || []).indexOf(id) >= 0) throw erro(quem + " " + id + " com o saldo inicial: não pode ser trocado", ERR_PROIBIDO);
}

/** As duas contas podem trocar? Mesma faixa de idade, conta com dias suficientes, menor com responsável. */
function conferirTrocador(ctx: nkruntime.Context, nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string): Perfil {
    // TESTE_TROCA_DIAS só existe no teste local (contas recém-criadas); em produção vale o CONFIG
    const dias = ctx.env["TESTE_TROCA_DIAS"] !== undefined ? +ctx.env["TESTE_TROCA_DIAS"] : CONFIG.trocaDiasDeConta;
    const p = garantirConta(nk, logger, userId);
    const b = bloqueioDeEntrada(p);
    if (b) throw erro(b, ERR_CONDICAO);
    if (Date.now() - (p.criadaEm || 0) < dias * 86400000) throw erro("a troca libera com " + dias + " dias de conta", ERR_CONDICAO);
    return p;
}

const rpcTrocaPropor: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const para = texto(p.para, "para", 64);
    if (para === userId) throw erro("não dá para trocar consigo mesmo", ERR_ARG);
    const meus = listaItens(nk, p.meus || [], "meus");
    const seus = listaItens(nk, p.seus || [], "seus");
    if (meus.length + seus.length === 0) throw erro("troca vazia", ERR_ARG);
    const eu = conferirTrocador(ctx, nk, logger, userId);
    const ele = conferirTrocador(ctx, nk, logger, para);
    if (eu.faixa !== ele.faixa) throw erro("troca só entre jogadores da mesma faixa de idade", ERR_PROIBIDO);
    const meuInv = lerInventario(nk, userId).inv, seuInv = lerInventario(nk, para).inv;
    for (const id of meus) if (!temItem(meuInv, id)) throw erro("você não tem " + id, ERR_CONDICAO);
    for (const id of seus) if (!temItem(seuInv, id)) throw erro("o outro jogador não tem " + id, ERR_CONDICAO);
    conferirSemTroca(meuInv, meus, "você comprou");
    conferirSemTroca(seuInv, seus, "o outro jogador comprou");
    const t: Troca = {
        id: nk.uuidv4(), de: userId, para: para, deItens: meus, paraItens: seus,
        criada: Date.now(), expira: Date.now() + CONFIG.trocaValidadeMinutos * 60000, situacao: "aberta",
    };
    nk.storageWrite([gravacaoTroca(t, "*")]);
    nk.notificationSend(para, "Proposta de troca", { troca: t }, 101, userId, false);
    return ok({ troca: t });
};

/** Quem recebeu aceita. Confere tudo de novo e troca os itens de uma vez. */
const rpcTrocaAceitar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { t, versao } = lerTroca(nk, texto(p.troca, "troca", 64));
    if (t.para !== userId) throw erro("esta troca não é para você", ERR_PROIBIDO);
    if (t.situacao !== "aberta") throw erro("esta troca já foi " + t.situacao, ERR_CONDICAO);
    if (t.expira < Date.now()) throw erro("a proposta venceu", ERR_CONDICAO);
    conferirTrocador(ctx, nk, logger, t.de);
    conferirTrocador(ctx, nk, logger, t.para);
    const a = lerInventario(nk, t.de), b = lerInventario(nk, t.para);
    for (const id of t.deItens) if (!temItem(a.inv, id)) throw erro("o outro jogador não tem mais " + id, ERR_CONDICAO);
    for (const id of t.paraItens) if (!temItem(b.inv, id)) throw erro("você não tem mais " + id, ERR_CONDICAO);
    for (const id of t.paraItens) if (temItem(a.inv, id)) throw erro("o outro jogador já tem " + id, ERR_CONDICAO);
    for (const id of t.deItens) if (temItem(b.inv, id)) throw erro("você já tem " + id, ERR_CONDICAO);
    conferirSemTroca(a.inv, t.deItens, "o outro jogador comprou");
    conferirSemTroca(b.inv, t.paraItens, "você comprou");
    a.inv.itens = a.inv.itens.filter(function (x) { return t.deItens.indexOf(x) < 0; }).concat(t.paraItens);
    b.inv.itens = b.inv.itens.filter(function (x) { return t.paraItens.indexOf(x) < 0; }).concat(t.deItens);
    t.situacao = "feita";
    try {
        nk.multiUpdate(null, [gravacaoInventario(t.de, a.inv, a.versao), gravacaoInventario(t.para, b.inv, b.versao), gravacaoTroca(t, versao)], null, null, false);
    } catch (e) {
        throw erro("os itens mudaram durante a troca, tente de novo", 10 as nkruntime.Codes);
    }
    nk.notificationSend(t.de, "Troca feita", { troca: t }, 102, userId, false);
    return ok({ troca: t, itens: b.inv.itens });
};

/** Quem recebeu recusa, ou quem propôs cancela. */
const rpcTrocaFechar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { t, versao } = lerTroca(nk, texto(p.troca, "troca", 64));
    if (t.situacao !== "aberta") throw erro("esta troca já foi " + t.situacao, ERR_CONDICAO);
    if (userId === t.para) t.situacao = "recusada";
    else if (userId === t.de) t.situacao = "cancelada";
    else throw erro("esta troca não é sua", ERR_PROIBIDO);
    nk.storageWrite([gravacaoTroca(t, versao)]);
    nk.notificationSend(userId === t.de ? t.para : t.de, "Troca " + t.situacao, { troca: t }, 103, userId, false);
    return ok({ troca: t });
};
