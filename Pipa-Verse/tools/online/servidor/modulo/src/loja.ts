// Lojas do jogo: o preço vem do catálogo do servidor, nunca do jogo.
// dados/catalogo.json é exportado do Catalogo do Unity (ferramenta ExportarCatalogoServidor).

interface ItemCatalogo {
    id: string;
    /** Preço em Coins (0 = não se compra com Coins). */
    coins: number;
    /** Preço em Rubis (0 = não se compra com Rubis). */
    rubis: number;
    /** Campo do visual em que o item é usado ("" = não é de vestir). */
    campo: string;
    /** Toda conta já começa com ele. */
    gratis: boolean;
    /** Pode ir para outra conta pela troca. */
    trocavel: boolean;
    /** Roupa Genies: "cima", "baixo" ou "inteira" (vestido ocupa cima e baixo). */
    parte?: string;
    /** Preço 0 que se pega de graça na loja (roupas Genies, mochila coelhinho): loja_comprar sem cobrar. */
    pegar?: boolean;
    /** De onde vem um item que não se compra (ex.: "boas_vindas" = mochila básica da missão). Só informativo. */
    missao?: string;
}

function lerCatalogoDoArquivo(nk: nkruntime.Nakama): { [id: string]: ItemCatalogo } {
    const bruto = JSON.parse(nk.fileRead("dados/catalogo.json")) as { itens: ItemCatalogo[] };
    const novo: { [id: string]: ItemCatalogo } = {};
    for (const it of bruto.itens) {
        if (!it.id || novo[it.id]) throw new Error("catálogo: id vazio ou repetido: " + it.id);
        if (it.coins < 0 || it.rubis < 0) throw new Error("catálogo: preço negativo em " + it.id);
        novo[it.id] = it;
    }
    return novo;
}

function catalogo(nk: nkruntime.Nakama): { [id: string]: ItemCatalogo } {
    return emCache(nk, "catalogo", function () { return lerCatalogoDoArquivo(nk); });
}

function carregarCatalogo(nk: nkruntime.Nakama, logger: nkruntime.Logger): void {
    logger.info("catálogo: %d itens", Object.keys(lerCatalogoDoArquivo(nk)).length);
}

/**
 * Compra um item. pedidoId (gerado pelo jogo) faz o mesmo clique repetido valer uma vez só.
 * 01/12/2026 (Modo Online, decisões 6 e 8): item "pegar" (preço 0) sai de graça, como o "Pegar" da loja do jogo; mochila (campo
 * "bag") só depois da mochila básica; equipar: true já veste (igual ao Clicar do Inventario.cs: "comprado! Já está equipado").
 * Pedido: { item, moeda, pedidoId, equipar? }. Resposta: { comprado, saldo, itens, visual }.
 */
const rpcLojaComprar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const id = texto(p.item, "item", 80);
    const moeda = p.moeda === "rubis" ? "rubis" : "coins";
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const item = catalogo(nk)[id];
    if (!item) throw erro("item não existe: " + id, ERR_NAO_ACHOU);
    const pegar = item.pegar === true && item.coins === 0 && item.rubis === 0;
    const preco = pegar ? 0 : moeda === "rubis" ? item.rubis : item.coins;
    if (!pegar && preco <= 0) throw erro("este item não se compra com " + moeda, ERR_CONDICAO);
    if (moeda === "rubis" && !pegar && !podeGastarRubis(perfil)) throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    const { inv, versao } = lerInventario(nk, userId);
    // o mesmo clique chegando de novo (reconexão): responde o que já aconteceu, sem cobrar
    if (movimentoExiste(nk, userId, "loja:" + pedidoId)) return ok({ comprado: false, saldo: saldoDe(nk, userId), itens: inv.itens, visual: lerVisual(nk, userId) });
    if (temItem(inv, id)) throw erro("você já tem este item", ERR_JA_EXISTE);
    if (item.campo === "bag" && !temMochila(inv)) throw erro(MSG_SEM_MOCHILA, ERR_CONDICAO);
    inv.itens.push(id);
    if (!pegar && gastarDoInicial(perfil, moeda === "coins" ? preco : 0, moeda === "rubis" ? preco : 0)) inv.semTroca = (inv.semTroca || []).concat([id]);
    const gravar: nkruntime.StorageWriteRequest[] = [gravacaoInventario(userId, inv, versao)];
    if (p.equipar === true && item.campo && CAMPOS_VISUAL.indexOf(item.campo) >= 0) {
        const vis = lerVisual(nk, userId);
        (vis as any)[item.campo] = id;
        // vestido ocupa cima e baixo (Inventario.VestirRoupa)
        if (item.campo === "roupaCima" && item.parte === "inteira") vis.roupaBaixo = "";
        if (item.campo === "roupaBaixo") { const cima = catalogo(nk)[vis.roupaCima]; if (cima && cima.parte === "inteira") vis.roupaCima = ""; }
        gravar.push({ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: vis, permissionRead: 2, permissionWrite: 0 });
    }
    const feito = movimentar(nk, logger, {
        userId: userId, id: "loja:" + pedidoId,
        coins: moeda === "coins" ? -preco : 0, rubis: moeda === "rubis" ? -preco : 0,
        motivo: (pegar ? "pegou " : "compra ") + id, gravar: gravar, perfil: pegar ? undefined : perfil,
    });
    return ok({ comprado: feito, saldo: saldoDe(nk, userId), itens: lerInventario(nk, userId).inv.itens, visual: lerVisual(nk, userId) });
};

/** Converte Rubis em Coins (só neste sentido). */
const rpcRubiParaCoin: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const rubis = inteiro(p.rubis, "rubis", 1, 100000);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    if (!podeGastarRubis(perfil)) throw erro("o responsável precisa liberar o uso de Rubis", ERR_PROIBIDO);
    const antes = perfil.inicialRubis || 0;
    gastarDoInicial(perfil, 0, rubis);
    perfil.inicialCoins = (perfil.inicialCoins || 0) + (antes - (perfil.inicialRubis || 0)) * CONFIG.coinsPorRubi;
    const feito = movimentar(nk, logger, {
        userId: userId, id: "conversao:" + pedidoId, coins: rubis * CONFIG.coinsPorRubi, rubis: -rubis, motivo: "rubi para coin", perfil: perfil,
    });
    return ok({ convertido: feito, saldo: saldoDe(nk, userId) });
};
