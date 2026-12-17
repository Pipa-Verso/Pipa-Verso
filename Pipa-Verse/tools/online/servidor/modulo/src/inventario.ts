// Inventário e o que o jogador está usando. Gravado só pelo servidor (permissionWrite 0); o dono pode ler.

const COL_JOGADOR = "jogador";
const CHAVE_INVENTARIO = "inventario";
const CHAVE_VISUAL = "visual";

interface Inventario {
    /** Itens do catálogo (skins, bonés, mochilas...): um de cada. */
    itens: string[];
    /** Peças de pipa (cada uma com uid), igual ao EstadoEquipamento do jogo. */
    equip: EstadoEquipamento;
    /** Itens do catálogo comprados (no todo ou em parte) com o saldo inicial: não podem ser trocados. */
    semTroca?: string[];
}

/** O que o jogador usa (mesmos campos do EstadoDemo do jogo). Cada valor precisa ser um item que ele tem. */
interface Visual {
    pipaModelo: string; linha: string; rabiola: string; bone: string; bag: string;
    roupaCima: string; roupaBaixo: string;
}

const CAMPOS_VISUAL = ["pipaModelo", "linha", "rabiola", "bone", "bag", "roupaCima", "roupaBaixo"];
/** 01/12/2026 (decisão 6): mochila (campo "bag") só depois da mochila básica da missão de boas-vindas. */
const MSG_SEM_MOCHILA = "Conquiste a mochila na missão de boas-vindas da Dona Cida primeiro.";

/**
 * Itens de graça que toda conta tem (os "gratis" do catálogo: pipa branca e linha 50). Desde 01/12/2026 (decisão 6) a mochila
 * básica não é mais "gratis": a conta nova começa sem mochila e ganha a básica na missão de boas-vindas (online.ts).
 */
function itensIniciais(nk: nkruntime.Nakama): string[] {
    const lista: string[] = [];
    const cat = catalogo(nk);
    for (const id in cat) if (cat[id].gratis) lista.push(id);
    return lista;
}

function visualInicial(): Visual {
    // 01/12/2026 (decisão 6): sem mochila até a missão de boas-vindas (era bag: "mochila_azul_laranja")
    return { pipaModelo: "pipa_branca", linha: "linha_50", rabiola: "", bone: "", bag: "", roupaCima: "", roupaBaixo: "" };
}

function lerInventario(nk: nkruntime.Nakama, userId: string): { inv: Inventario, versao: string } {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId }]);
    if (r.length === 0) return { inv: { itens: itensIniciais(nk), equip: eqInicial() }, versao: "*" };
    const inv = copia(r[0].value) as Inventario;
    if (!inv.equip) inv.equip = eqInicial();
    // item de graça que entrou no catálogo depois que a conta foi criada
    for (const id of itensIniciais(nk)) if (inv.itens.indexOf(id) < 0) inv.itens.push(id);
    return { inv: inv, versao: r[0].version };
}

/** Pedido de gravação do inventário, com a versão lida (se outro pedido mudou antes, este falha). */
function gravacaoInventario(userId: string, inv: Inventario, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId, value: inv, version: versao, permissionRead: 1, permissionWrite: 0 };
}

function lerVisual(nk: nkruntime.Nakama, userId: string): Visual {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId }]);
    return r.length ? (copia(r[0].value) as Visual) : visualInicial();
}

function temItem(inv: Inventario, id: string): boolean {
    return inv.itens.indexOf(id) >= 0;
}

/** Jogador escolhe o que usar. Só aceita item que ele tem (vazio = tirar). */
const rpcEquipar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { inv } = lerInventario(nk, userId);
    const vis = lerVisual(nk, userId);
    for (const campo of CAMPOS_VISUAL) {
        if (!(campo in p)) continue;
        const v = p[campo];
        if (v === "" && campo !== "pipaModelo" && campo !== "linha") { (vis as any)[campo] = ""; continue; }
        if (typeof v !== "string" || !temItem(inv, v)) throw erro("você não tem o item " + String(v), ERR_PROIBIDO);
        if (campo === "bag" && !temMochila(inv)) throw erro(MSG_SEM_MOCHILA, ERR_CONDICAO);
        const item = catalogo(nk)[v];
        if (!item || item.campo !== campo) throw erro("o item " + v + " não vai em " + campo, ERR_ARG);
        (vis as any)[campo] = v;
    }
    nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: vis, permissionRead: 2, permissionWrite: 0 }]);
    return ok({ visual: vis });
};
