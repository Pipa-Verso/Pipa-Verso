// Carteira de Reelo Coin e Reelo Rubi. Só o servidor mexe nela; o jogo só pede.
// Cada movimento tem um id: o mesmo id nunca é aplicado duas vezes (mesma regra do Carteira.Aplicar do jogo).
// A trava do id, o saldo e o que mais mudar (inventário, progresso) vão juntos num multiUpdate: ou tudo acontece, ou nada.

const COL_TRANSACOES = "transacoes";
const MOEDA_COIN = "coins";
const MOEDA_RUBI = "rubis";

interface Movimento {
    userId: string;
    /** Id único do movimento, ex.: "historia:1.3:p7", "loja:<uuid>", "pix:<id do pagamento>". */
    id: string;
    coins: number;
    rubis: number;
    motivo: string;
    /** Outras gravações que precisam acontecer junto (ex.: o item comprado). */
    gravar?: nkruntime.StorageWriteRequest[];
    apagar?: nkruntime.StorageDeleteRequest[];
    /** Perfil (metadata da conta) para gravar junto, quando o movimento muda o saldo inicial restante. */
    perfil?: Perfil;
    /** Campos extras do registro da transação (pacote e abatimento, para o estorno desfazer a compra inteira). */
    extra?: { pacote?: number; abatido?: number };
}

/** Já foi aplicado? */
function movimentoExiste(nk: nkruntime.Nakama, userId: string, id: string): boolean {
    return nk.storageRead([{ collection: COL_TRANSACOES, key: chaveSegura(nk, id), userId: userId }]).length > 0;
}

/**
 * Aplica o movimento uma única vez. Devolve false se o id já foi usado.
 * Erro se faltar saldo (o Nakama recusa carteira negativa) ou se outra gravação conflitar.
 */
function movimentar(nk: nkruntime.Nakama, logger: nkruntime.Logger, m: Movimento): boolean {
    if (movimentoExiste(nk, m.userId, m.id)) return false;
    const saldo = saldoDe(nk, m.userId);
    if (saldo.coins + m.coins < 0) throw erro("Reelo Coins insuficientes", ERR_CONDICAO);
    if (saldo.rubis + m.rubis < 0) throw erro("Reelo Rubis insuficientes", ERR_CONDICAO);

    const registro: { [k: string]: any } = { id: m.id, coins: m.coins, rubis: m.rubis, motivo: m.motivo, quando: Date.now() };
    if (m.extra) {
        if (typeof m.extra.pacote === "number") registro.pacote = m.extra.pacote;
        if (typeof m.extra.abatido === "number") registro.abatido = m.extra.abatido;
    }
    const trava: nkruntime.StorageWriteRequest = {
        collection: COL_TRANSACOES, key: chaveSegura(nk, m.id), userId: m.userId,
        value: registro,
        version: "*",                 // só cria: se outro pedido igual chegou antes, este falha inteiro
        permissionRead: 1, permissionWrite: 0,
    };
    const carteira: nkruntime.WalletUpdate[] = [];
    if (m.coins !== 0 || m.rubis !== 0) {
        const mudanca: { [k: string]: number } = {};
        if (m.coins !== 0) mudanca[MOEDA_COIN] = m.coins;
        if (m.rubis !== 0) mudanca[MOEDA_RUBI] = m.rubis;
        carteira.push({ userId: m.userId, changeset: mudanca, metadata: { id: m.id, motivo: m.motivo } });
    }
    try {
        const contas: nkruntime.UserUpdateAccount[] | null = m.perfil ? [{ userId: m.userId, metadata: m.perfil }] : null;
        nk.multiUpdate(contas, [trava].concat(m.gravar || []), m.apagar || null, carteira, true);
    } catch (e) {
        if (movimentoExiste(nk, m.userId, m.id)) return false;   // corrida com o mesmo id: o outro venceu
        logger.warn("movimento %s de %s recusado: %s", m.id, m.userId, String((e as any).message || e));
        throw erro("não foi possível concluir, tente de novo", 10 as nkruntime.Codes);   // ABORTED
    }
    return true;
}

function saldoDe(nk: nkruntime.Nakama, userId: string): { coins: number, rubis: number } {
    const w = nk.accountGetId(userId).wallet || {};
    return { coins: w[MOEDA_COIN] || 0, rubis: w[MOEDA_RUBI] || 0 };
}
