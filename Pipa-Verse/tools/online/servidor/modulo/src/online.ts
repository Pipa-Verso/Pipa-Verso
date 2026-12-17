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
function formasApelido(n: string): string[] {
    const juntar = function (t: string): string { return t.replace(/(.)\1+/g, "$1"); };
    const f1 = juntar(normalizar(n).replace(/[^a-z]/g, ""));
    let semAcento = "";
    for (let i = 0; i < n.length; i++) {
        const c = n.charAt(i).toLowerCase();
        const k = NORM_DE.indexOf(c);
        semAcento += k >= 0 && k < NORM_DE.length - 8 ? NORM_PARA.charAt(k) : c;   // só as letras acentuadas (os 8 últimos são números/símbolos)
    }
    const f2 = juntar(semAcento.replace(/[^a-z]/g, ""));
    return f1 === f2 ? [f1] : [f1, f2];
}

/** O apelido imita um nome reservado (CONFIG.nomesReservados)? */
function apelidoReservado(n: string): boolean {
    for (const f of formasApelido(n)) {
        if (CONFIG.nomesReservados.indexOf(f) >= 0) return true;
        for (const d of CONFIG.nomesReservadosDentro) if (f.indexOf(d) >= 0) return true;
    }
    return false;
}

/** Reservado e a conta não é a oficial (Perfil.contaOficial, só o deploy/moderar.sh liga). userId "" = conta nova (cadastro). */
function apelidoProibidoPara(nk: nkruntime.Nakama, userId: string, n: string): boolean {
    if (!apelidoReservado(n)) return false;
    return !(userId && lerPerfil(nk, userId).contaOficial === true);
}

// ------------------------------------------------------------ missão de boas-vindas: a mochila (decisão 6)

const CHAVE_BOAS_VINDAS = "boas_vindas";
const ID_MOV_BOAS_VINDAS = "missao:boas_vindas";

interface EstadoBoasVindas { aceitaEm: number; concluidaEm: number; }

function lerBoasVindas(nk: nkruntime.Nakama, userId: string): { b: EstadoBoasVindas, versao: string } {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_BOAS_VINDAS, userId: userId }]);
    return r.length ? { b: copia(r[0].value) as EstadoBoasVindas, versao: r[0].version } : { b: { aceitaEm: 0, concluidaEm: 0 }, versao: "*" };
}

/** A conta já tem a mochila básica (contas de antes de 01/12/2026 nasceram com ela). */
function temMochila(inv: Inventario): boolean {
    return temItem(inv, CONFIG.mochilaBasica);
}

function resumoBoasVindas(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string): { [k: string]: any } {
    const b = lerBoasVindas(nk, userId).b;
    const concluida = b.concluidaEm > 0 || temMochila(lerInventario(nk, userId).inv);
    const falta = b.aceitaEm > 0 && !concluida ? Math.max(0, Math.ceil((b.aceitaEm + CONFIG.boasVindasMinSegundos * 1000 - agoraMs(ctx, nk)) / 1000)) : 0;
    return { aceita: b.aceitaEm > 0, concluida: concluida, faltamSegundos: falta };
}

/** Jogador fala com a Dona Cida e aceita a missão de boas-vindas (uma vez; repetir não muda a hora do aceite). */
const rpcBoasVindasAceitar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    const { b, versao } = lerBoasVindas(nk, userId);
    if (!temMochila(lerInventario(nk, userId).inv) && b.aceitaEm === 0) {
        b.aceitaEm = agoraMs(ctx, nk);
        try { nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_BOAS_VINDAS, userId: userId, value: b, version: versao, permissionRead: 1, permissionWrite: 0 }]); }
        catch (e) { /* outro aceite chegou junto: vale o dele */ }
    }
    return ok({ boasVindas: resumoBoasVindas(ctx, nk, userId) });
};

/**
 * Jogador voltou à Dona Cida com a encomenda: recebe a mochila básica e já sai vestindo. Só a própria conta que aceitou
 * (o estado é da conta), só depois de CONFIG.boasVindasMinSegundos e uma vez só (movimento "missao:boas_vindas").
 */
const rpcBoasVindasConcluir: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    const { b, versao } = lerBoasVindas(nk, userId);
    const { inv, versao: vInv } = lerInventario(nk, userId);
    if (b.concluidaEm > 0 || temMochila(inv) || movimentoExiste(nk, userId, ID_MOV_BOAS_VINDAS))
        return ok({ recebida: false, itens: inv.itens, visual: lerVisual(nk, userId), boasVindas: resumoBoasVindas(ctx, nk, userId) });
    if (!b.aceitaEm) throw erro("Fale com a Dona Cida primeiro: ela tem uma encomenda para você buscar.", ERR_CONDICAO);
    if (agoraMs(ctx, nk) - b.aceitaEm < CONFIG.boasVindasMinSegundos * 1000)
        throw erro("Ainda falta buscar a encomenda da Dona Cida na Reelo Wear.", ERR_CONDICAO);
    inv.itens.push(CONFIG.mochilaBasica);
    b.concluidaEm = agoraMs(ctx, nk);
    const vis = lerVisual(nk, userId);
    vis.bag = CONFIG.mochilaBasica;
    const feito = movimentar(nk, logger, {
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

function corCarretel(v: any): string {
    if (typeof v !== "string" || CONFIG.carretelCores.indexOf(v) < 0) throw erro("Cor desconhecida.", ERR_ARG);
    return v;
}

function temCorCarretel(e: EstadoEquipamento, cor: string): boolean {
    return cor === CONFIG.carretelCorOriginal || (e.coresCarretel || []).indexOf(cor) >= 0;
}

/** CoresCarretel.Comprar: 100 Reelo Coins, compra uma vez e já equipa. Pedido: { cor, pedidoId }. Resposta: { comprado, saldo, equip }. */
const rpcCarretelCorComprar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const cor = corCarretel(p.cor);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "carretel_cor:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), equip: inv.equip });
    if (temCorCarretel(inv.equip, cor)) throw erro("Essa cor de carretel já é sua.", ERR_JA_EXISTE);
    lojaConferirSaldo(nk, userId, CONFIG.precoCorCarretel, false);
    inv.equip.coresCarretel = (inv.equip.coresCarretel || []).concat([cor]);
    inv.equip.corCarretel = cor;
    const feito = lojaCobrar(nk, logger, userId, perfil, idMov, CONFIG.precoCorCarretel, false, "cor do carretel " + cor, [gravacaoInventario(userId, inv, versao)]);
    return ok({ comprado: feito, preco: CONFIG.precoCorCarretel, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};

/** CoresCarretel.Equipar: grátis, só cor que o jogador tem. Pedido: { cor }. Resposta: { equip }. */
const rpcCarretelCorEquipar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const cor = corCarretel(lerPedido(payload).cor);
    const { inv, versao } = lerInventario(nk, userId);
    if (!temCorCarretel(inv.equip, cor)) throw erro("Compre essa cor de carretel primeiro.", ERR_CONDICAO);
    inv.equip.corCarretel = cor;
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: inv.equip });
};

// ------------------------------------------------------------ pipa básica grátis (Equip.PegarPipaGratis, Equipamento.cs:139-153)

const EQ_ORIGEM_GRATIS = "loja_gratis";
const EQ_NOME_PIPA_GRATIS = "Pipa quadrada básica";

/**
 * Sem nenhuma pipa inteira (não rasgada) na bag, a Reelo Pipas dá a quadrada básica montada; o nível acompanha o carretel
 * equipado (maior entre carretel e linha, menos 1, de 1 a 9). A grátis antiga deixada na loja some. Pedido: { pedidoId }.
 * Resposta: { pipa, mensagem, equip }.
 */
const rpcEquipPipaGratis: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const pedidoId = texto(lerPedido(payload).pedidoId, "pedidoId", 64);
    garantirConta(nk, logger, userId);
    const idMov = "pipa_gratis:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    if (movimentoExiste(nk, userId, idMov)) return ok({ pipa: null, repetido: true, mensagem: "", equip: e });
    for (const it of e.itens) if (it.tipo === "pipa" && it.local === "bag" && !it.rasgada)
        throw erro("Você já tem pipa na bag. A básica grátis é para quem ficou sem pipa.", ERR_CONDICAO);
    const velhas = e.itens.filter(function (i) { return i.tipo === "pipa" && i.origem === EQ_ORIGEM_GRATIS && i.local === "loja"; }).map(function (i) { return i.uid; });
    e.itens = e.itens.filter(function (i) { return velhas.indexOf(i.uid) < 0 && velhas.indexOf(i.dentro) < 0; });
    const c = eqDe(e, e.carretel);
    const lc = eqLinhaNoCarretel(e, c);
    const maior = c ? Math.max(c.nivel, lc ? lc.nivel : c.nivel) : 1;
    const nivel = Math.max(1, Math.min(9, maior - 1));
    const p = eqCriarPipa(e, nivel, EQ_ORIGEM_GRATIS, EQ_NOME_PIPA_GRATIS);
    const atual = eqDe(e, e.pipa);
    if (!atual || atual.rasgada || atual.local !== "bag") {
        let compativel = true;
        try { eqConferirCompativel(e, p, c); } catch (er) { compativel = false; }
        if (compativel) e.pipa = p.uid;
    }
    const mensagem = e.pipa === p.uid ? EQ_NOME_PIPA_GRATIS + " (nível " + nivel + ") é sua e já está equipada." : EQ_NOME_PIPA_GRATIS + " (nível " + nivel + ") está na sua bag.";
    const feito = movimentar(nk, logger, { userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa básica grátis", gravar: [gravacaoInventario(userId, inv, versao)] });
    return ok({ pipa: feito ? p : null, mensagem: feito ? mensagem : "", equip: lerInventario(nk, userId).inv.equip });
};
