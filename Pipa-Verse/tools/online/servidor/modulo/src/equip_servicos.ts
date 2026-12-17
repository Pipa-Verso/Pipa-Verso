// Serviços da Reelo Pipas sobre o equipamento: skins, recuperar pipa, completar linha, vender peça e restaurar pipa rasgada.
// Porte de Demo/Inventario.cs (DetalheEq, :736-866) com as regras e preços de Historia/Equipamento.cs (Equip).
// Tudo grava o inventário junto com a carteira no mesmo movimentar(), com a versão lida, e cada pedido tem pedidoId.
//
// Pipa na loja, linha gasta e pipa rasgada nascem de eventos do jogo (pipa não recolhida, fim de batalha, pipa enroscada
// no poste). Esses eventos são do servidor da cidade, que vê a partida: rota servidor_equip_evento (segredo da cidade).

const MATERIAIS_PIPA = ["Papel", "Plastico", "Tecido"];

/** Equip.PrecoRecuperacao (Equipamento.cs:110): faixa do maior nível já alcançado. */
function eqPrecoRecuperacao(maiorNivel: number): number {
    return maiorNivel >= 8 ? 500 : maiorNivel >= 5 ? 350 : 250;
}

/** Equip.PrecoCompletarCoins (Equipamento.cs:107): 40% da linha nova em Coins, níveis 1–9 (todos dão número inteiro). */
function eqPrecoCompletarCoins(nivel: number): number {
    return nivel >= 10 ? 0 : Math.round(EQ_PRECO_COINS[nivel] * 0.4);
}
/** Equip.PrecoCompletarRubisNivel10 (Equipamento.cs:108). */
const EQ_COMPLETAR_RUBIS_NIVEL10 = 3;
/** Equip.RestaurarPorcento / RestaurarMinimo (Equipamento.cs:114, :116). */
const EQ_RESTAURAR_PORCENTO = 60;
const EQ_RESTAURAR_MINIMO = 25;
/** Equip.PodeVender (Equipamento.cs:468): 35% do preço em Coins do nível, arredondado para baixo. */
const EQ_VENDA_PORCENTO = 35;

function eqDe(e: EstadoEquipamento, uid: string): ItemEq | null {
    if (!uid) return null;
    for (const it of e.itens) if (it.uid === uid) return it;
    return null;
}

function eqComponentesDe(e: EstadoEquipamento, pipa: ItemEq): ItemEq[] {
    const l: ItemEq[] = [];
    for (const it of e.itens) if (it.dentro === pipa.uid && it.tipo !== "linha") l.push(it);
    return l;
}

function eqLinhaNoCarretel(e: EstadoEquipamento, carretel: ItemEq | null): ItemEq | null {
    if (!carretel) return null;
    for (const it of e.itens) if (it.tipo === "linha" && it.dentro === carretel.uid) return it;
    return null;
}

/** Equip.NivelPipa: o menor nível entre os componentes. */
function eqNivelPipa(e: EstadoEquipamento, pipa: ItemEq): number {
    const c = eqComponentesDe(e, pipa);
    if (c.length === 0) return pipa.nivel || 1;
    let m = c[0].nivel;
    for (const x of c) if (x.nivel < m) m = x.nivel;
    return m;
}

/** Equip.PrecoRestaurar (Equipamento.cs:118-119): 60% do preço de um componente do nível da pipa (o 10 usa o 9), mínimo 25. */
function eqPrecoRestaurar(e: EstadoEquipamento, pipa: ItemEq): number {
    const nv = Math.max(1, Math.min(9, eqNivelPipa(e, pipa)));
    return Math.max(EQ_RESTAURAR_MINIMO, Math.floor(EQ_PRECO_COINS[nv] * EQ_RESTAURAR_PORCENTO / 100));
}

/** Equip.PodeVender (Equipamento.cs:457-470). Devolve o valor ou lança o motivo do jogo. */
function eqValorVenda(e: EstadoEquipamento, it: ItemEq | null): number {
    if (!it || it.local !== "bag" || it.dentro) throw erro("Só itens soltos da bag.", ERR_CONDICAO);
    if (it.uid === e.pipa || it.uid === e.carretel) throw erro("Tire do equipamento antes de vender.", ERR_CONDICAO);
    if (it.origem === "torneio" || it.origem === "torneio_campeao") throw erro("Prêmios de torneio não são vendidos à loja (só troca direta ou consignado).", ERR_CONDICAO);
    if (it.origem === "campanha") throw erro("A primeira pipa da campanha não pode ser perdida.", ERR_CONDICAO);
    if (it.tipo === "pipa") throw erro("Desmonte a pipa para vender as peças (a recompra de conjuntos ainda vai ser definida).", ERR_CONDICAO);
    if (it.nivel >= 10) throw erro("Itens nível 10 ainda não têm valor de recompra definido.", ERR_CONDICAO);
    if (it.tipo === "linha" && it.metros < eqLinhaCheia(it) - 0.01) throw erro("Linha gasta: complete antes de vender (a recompra com desgaste ainda vai ser definida).", ERR_CONDICAO);
    if (it.tipo === "carretel" && eqLinhaNoCarretel(e, it)) throw erro("Tire a linha do carretel antes de vender.", ERR_CONDICAO);
    return Math.floor(EQ_PRECO_COINS[it.nivel] * EQ_VENDA_PORCENTO / 100);
}

/** Move a pipa e o que está montado nela. */
function eqMoverPipa(e: EstadoEquipamento, pipa: ItemEq, local: string): void {
    pipa.local = local;
    for (const d of e.itens) if (d.dentro === pipa.uid) d.local = local;
}

// ------------------------------------------------------------ skins

/** Skins à venda: id -> { coins, material }. Básicas do catalogo.json (+ material de dados/skins_pipa.json) e as pipas-modelo do jogo. */
function lerSkinsDoArquivo(nk: nkruntime.Nakama): { [id: string]: { coins: number, material: string } } {
    const tab = JSON.parse(nk.fileRead("dados/skins_pipa.json")) as { precoMinimo: number, materiais: { [id: string]: string } };
    const modelos = JSON.parse(nk.fileRead("dados/pipas_modelos.json")) as { pipas: { id: string, preco: number, material: string }[] };
    const cat = lerCatalogoDoArquivo(nk);
    const s: { [id: string]: { coins: number, material: string } } = {};
    for (const id in tab.materiais) {
        const it = cat[id];
        if (!it || it.campo !== "pipaModelo" || it.coins <= 0) throw new Error("skins_pipa.json: " + id + " não é skin à venda no catálogo");
        s[id] = { coins: it.coins, material: tab.materiais[id] };
    }
    for (const p of modelos.pipas) {
        if (!p.id || s[p.id]) throw new Error("pipas_modelos.json: id vazio ou repetido: " + p.id);
        s[p.id] = { coins: p.preco, material: MATERIAIS_PIPA.indexOf(p.material) >= 0 ? p.material : "Papel" };
    }
    for (const id in s) {
        if (MATERIAIS_PIPA.indexOf(s[id].material) < 0) throw new Error("skins: material inválido em " + id);
        // preço mínimo de dados/skins_pipa.json (era 1.000 = Equip.PrecoSkinBasica; 18/11/2026 a loja do jogo baixou as pipas-modelo para 260–950)
        if (!(s[id].coins >= tab.precoMinimo)) throw new Error("skins: " + id + " abaixo do preço mínimo de " + tab.precoMinimo);
    }
    return s;
}

function skinsPipa(nk: nkruntime.Nakama): { [id: string]: { coins: number, material: string } } {
    return emCache(nk, "skins_pipa", function () { return lerSkinsDoArquivo(nk); });
}

function carregarSkinsPipa(nk: nkruntime.Nakama, logger: nkruntime.Logger): void {
    logger.info("skins de pipa: %d", Object.keys(lerSkinsDoArquivo(nk)).length);
}

/** Tem a skin: na coleção de skins do equipamento ou comprada antes pelo loja_comprar (itens do catálogo). */
function temSkin(inv: Inventario, id: string): boolean {
    return (inv.equip.skins || []).indexOf(id) >= 0 || temItem(inv, id);
}

/**
 * Compra uma skin de pipa (Inventario.cs:740-750): só Coins; entra na coleção (equip.skins) e já vai para a pipa equipada,
 * com o material da vela. Pedido: { skin, pedidoId }. Resposta: { comprado, preco, aplicada, saldo, equip }.
 */
const rpcPipaSkinComprar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const id = texto(p.skin, "skin", 80);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "skin:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    const skin = skinsPipa(nk)[id];
    if (!skin) throw erro("skin não existe: " + id, ERR_NAO_ACHOU);
    if (temSkin(inv, id)) throw erro("Você já tem esta skin.", ERR_JA_EXISTE);
    lojaConferirSaldo(nk, userId, skin.coins, false);
    const e = inv.equip;
    e.skins = (e.skins || []).concat([id]);
    const pipa = eqDe(e, e.pipa);
    if (pipa) { pipa.skin = id; pipa.material = skin.material; }   // 18/10: papel · plástico · tecido
    gastarDoInicial(perfil, skin.coins, 0);
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -skin.coins, rubis: 0, motivo: "skin " + id, perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ comprado: feito, preco: skin.coins, aplicada: feito && !!pipa, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};

/**
 * Aplica uma skin que o jogador tem na pipa equipada, ou tira (skin "") — Inventario.cs:753-761. Grátis.
 * Pedido: { skin }. Resposta: { equip }.
 */
const rpcPipaSkinAplicar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const id = typeof p.skin === "string" ? p.skin : "";
    if (id.length > 80) throw erro("skin inválido", ERR_ARG);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    const pipa = eqDe(e, e.pipa);
    if (!pipa) throw erro("Equipe uma pipa antes.", ERR_CONDICAO);
    if (id === "") { pipa.skin = ""; pipa.material = "Papel"; }
    else {
        const skin = skinsPipa(nk)[id] || estampaRodaVila(id);   // 09/12/2026: a estampa da roda (M03, missoes.ts) também
        if (!skin || !temSkin(inv, id)) throw erro("você não tem a skin " + id, ERR_PROIBIDO);
        pipa.skin = id; pipa.material = skin.material;
    }
    try { nk.storageWrite([gravacaoInventario(userId, inv, versao)]); }
    catch (er) { throw erro("o inventário mudou em outro lugar, tente de novo", 10 as nkruntime.Codes); }
    return ok({ equip: e });
};

// ------------------------------------------------------------ serviços pagos

/**
 * Recupera na loja a pipa que não foi recolhida (Inventario.cs:766-777, Equip.Recuperar :435-444).
 * Preço pela faixa do maior nível: 250 (1–4) · 350 (5–7) · 500 (8+). Sem pipa equipada, ela volta equipada.
 * Pedido: { uid, pedidoId }. Resposta: { recuperada, preco, saldo, equip }.
 */
const rpcEquipRecuperar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const uid = texto(p.uid, "uid", 32);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "recuperar_pipa:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ recuperada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    const e = inv.equip;
    const pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa" || pipa.local !== "loja") throw erro("Essa pipa não está na loja.", ERR_CONDICAO);
    const preco = eqPrecoRecuperacao(e.maiorNivel);
    lojaConferirSaldo(nk, userId, preco, false);
    const semPipa = eqDe(e, e.pipa) === null;
    // 02/12/2026 (item 4, igual ao Equip.Recuperar): com a bag cheia a pipa recuperada vai para o baú do quarto
    eqMoverPipa(e, pipa, semPipa ? "bag" : eqLocalParaNovo(e, "pipa"));
    if (semPipa) e.pipa = pipa.uid;
    gastarDoInicial(perfil, preco, 0);
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -preco, rubis: 0, motivo: "recuperar " + uid, perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ recuperada: feito, preco: preco, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};

/**
 * 11/12/2026 (item 3, Inventario.cs "aumentar_rabiola"): sobe um tamanho a rabiola da pipa equipada (curta → média → longa) por
 * Equip.PrecoAumentarRabiola (o preço da rabiola nível 1 em Coins). Pedido: { pedidoId, uid }. Resposta: { aumentada, rabiola, saldo, equip }.
 */
const rpcEquipAumentarRabiola: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "aumentar_rabiola:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ aumentada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    const e = inv.equip;
    const pipa = eqDe(e, typeof p.uid === "string" && p.uid ? p.uid : e.pipa);
    if (!pipa || pipa.tipo !== "pipa" || pipa.uid !== e.pipa) throw erro("Equipe a pipa antes de aumentar a rabiola.", ERR_CONDICAO);
    const atual = pipa.rabiola || "";
    const maior = atual === "curta" ? "media" : atual === "longa" ? null : "longa";
    if (!maior) throw erro("A rabiola já está no tamanho máximo.", ERR_JA_EXISTE);
    const preco = EQ_PRECO_COINS[1];
    lojaConferirSaldo(nk, userId, preco, false);
    pipa.rabiola = maior;
    gastarDoInicial(perfil, preco, 0);
    const feito = movimentar(nk, logger, {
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
const rpcEquipCompletarLinha: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "completar_linha:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ completada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    const e = inv.equip;
    const linha = eqLinhaNoCarretel(e, eqDe(e, e.carretel));
    if (!linha) throw erro("Seu carretel está sem linha.", ERR_CONDICAO);
    const capacidade = eqLinhaCheia(linha);   // 11/12/2026 (item 17b): a soma dos rolinhos, sem teto por nível
    if (linha.metros >= capacidade) throw erro("A linha já está completa.", ERR_JA_EXISTE);
    const rubis = linha.nivel >= 10;
    const preco = rubis ? EQ_COMPLETAR_RUBIS_NIVEL10 : eqPrecoCompletarCoins(linha.nivel);
    if (rubis && !podeGastarRubis(perfil)) throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    lojaConferirSaldo(nk, userId, preco, rubis);
    linha.metros = linha.metrosCheio = capacidade;
    gastarDoInicial(perfil, rubis ? 0 : preco, rubis ? preco : 0);
    const feito = movimentar(nk, logger, {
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
const rpcEquipVender: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const uid = texto(p.uid, "uid", 32);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "vender:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ vendido: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    const e = inv.equip;
    const it = eqDe(e, uid);
    const valor = eqValorVenda(e, it);
    e.itens = e.itens.filter(function (x) { return x.uid !== uid; });
    if (it!.semTroca) perfil.inicialCoins = (perfil.inicialCoins || 0) + valor;
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: valor, rubis: 0, motivo: "venda " + it!.tipo + " nv" + it!.nivel,
        perfil: perfil, gravar: [gravacaoInventario(userId, inv, versao)],
    });
    return ok({ vendido: feito, valor: valor, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};

/**
 * Restaura a pipa rasgada (Inventario.cs:854-866, Equip.Restaurar :426-433): 60% do preço de um componente do nível da pipa
 * (o 10 usa o 9), mínimo 25 Coins. A pipa precisa estar na bag ou no baú. Pedido: { uid, pedidoId }.
 * Resposta: { restaurada, preco, saldo, equip }.
 */
const rpcEquipRestaurar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const uid = texto(p.uid, "uid", 32);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "restaurar:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ restaurada: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    const e = inv.equip;
    const pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa" || !pipa.rasgada) throw erro("Essa pipa não está rasgada.", ERR_CONDICAO);
    if (pipa.local !== "bag" && pipa.local !== "bau") throw erro("A pipa precisa estar na bag ou no baú.", ERR_CONDICAO);
    const preco = eqPrecoRestaurar(e, pipa);
    lojaConferirSaldo(nk, userId, preco, false);
    pipa.rasgada = false;
    gastarDoInicial(perfil, preco, 0);
    const feito = movimentar(nk, logger, {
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
const rpcServidorEquipEvento: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const userId = texto(p.userId, "userId", 64);
    const id = texto(p.id, "id", 100);
    const evento = texto(p.evento, "evento", 24);
    const idMov = "cidade_equip:" + id;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ aplicado: false, repetido: true, equip: inv.equip });
    const e = inv.equip;
    let destino = "";
    if (evento === "pipa_para_loja" || evento === "pipa_no_poste") {
        const pipa = eqDe(e, typeof p.uid === "string" && p.uid ? p.uid : e.pipa);
        if (!pipa || pipa.tipo !== "pipa" || (pipa.local !== "bag" && pipa.local !== "bau")) throw erro("pipa não encontrada na bag", ERR_CONDICAO);
        eqMoverPipa(e, pipa, evento === "pipa_para_loja" ? "loja" : "poste");
        if (evento === "pipa_no_poste") {
            if (typeof p.x !== "number" || typeof p.y !== "number" || typeof p.z !== "number") throw erro("x, y e z do poste são obrigatórios", ERR_ARG);
            pipa.posteX = p.x; pipa.posteY = p.y; pipa.posteZ = p.z;
            // 11/12/2026 (item 4): o nó no cabo (opcional): o jogo pendura a pipa de novo nele e o resgate é jogando o réu
            if (typeof p.nx === "number" && typeof p.ny === "number" && typeof p.nz === "number") { pipa.noX = p.nx; pipa.noY = p.ny; pipa.noZ = p.nz; }
        }
        if (e.pipa === pipa.uid) e.pipa = "";
        destino = pipa.local;
    } else if (evento === "resgatar_poste") {
        const pipa = eqDe(e, texto(p.uid, "uid", 32));
        if (!pipa || pipa.local !== "poste") throw erro("Essa pipa não está no poste.", ERR_CONDICAO);
        const semPipa = eqDe(e, e.pipa) === null;
        destino = semPipa ? "bag" : eqLocalParaNovo(e, "pipa");   // 02/12/2026 (item 4): baú do quarto sem limite
        eqMoverPipa(e, pipa, destino);
        pipa.rasgada = true;
        if (semPipa && destino === "bag") e.pipa = pipa.uid;
    } else if (evento === "desgaste_linha") {
        const linha = eqLinhaNoCarretel(e, eqDe(e, e.carretel));
        if (linha) linha.metros = Math.round(linha.metros * 0.9 * 10) / 10;
    } else throw erro("evento inválido: " + evento, ERR_ARG);
    const feito = movimentar(nk, logger, { userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "equip " + evento, gravar: [gravacaoInventario(userId, inv, versao)] });
    return ok({ aplicado: feito, destino: destino, equip: lerInventario(nk, userId).inv.equip });
};
