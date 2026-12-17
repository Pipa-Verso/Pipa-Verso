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
function eqConferirCompativel(e: EstadoEquipamento, pipa: ItemEq | null, carretel: ItemEq | null): void {
    const niveis: number[] = [];
    if (pipa && pipa.origem !== "torneio_campeao") for (const c of eqComponentesDe(e, pipa)) niveis.push(c.nivel);
    if (carretel) {
        niveis.push(carretel.nivel);
        const l = eqLinhaNoCarretel(e, carretel);
        if (l) niveis.push(l.nivel);
    }
    if (niveis.length === 0) return;
    const min = Math.min.apply(null, niveis), max = Math.max.apply(null, niveis);
    if (max - min > 1) throw erro("Conjunto incompatível: nível " + min + " com nível " + max + " (a diferença máxima é de um nível).", ERR_CONDICAO);
    if (max > e.maiorNivel + 1) throw erro("Não dá para pular níveis: você chegou no nível " + e.maiorNivel + "; o próximo é o " + (e.maiorNivel + 1) + ".", ERR_CONDICAO);
}

/**
 * 11/12/2026 (item 3, Equip.PorRabiolaNaPipa do jogo): a rabiola comprada entra na pipa equipada no lugar da que estava (que volta
 * solta para a bag/baú); a pipa continua a mesma (uid, skin, tamanho). Não entra (fica na bag) se o conjunto passar de um nível de
 * diferença ou ficar incompatível com o carretel. Devolve se entrou.
 */
function eqPorRabiolaNaPipa(e: EstadoEquipamento, nova: ItemEq): boolean {
    const pipa = eqDe(e, e.pipa);
    if (!pipa || nova.tipo !== "rabiola" || pipa.local !== "bag") return false;
    const comps = eqComponentesDe(e, pipa);
    let velha: ItemEq | null = null;
    for (const c of comps) if (c.tipo === "rabiola") velha = c;
    if (pipa.origem !== "torneio_campeao") {
        const niveis: number[] = [nova.nivel];
        for (const c of comps) if (c !== velha) niveis.push(c.nivel);
        if (Math.max.apply(null, niveis) - Math.min.apply(null, niveis) > 1) return false;
    }
    const localAntes = nova.local;
    nova.dentro = pipa.uid; nova.local = pipa.local;
    if (velha) { velha.dentro = ""; velha.local = eqLocalParaNovo(e, "rabiola"); }
    try { eqConferirCompativel(e, pipa, eqDe(e, e.carretel)); }
    catch (er) {
        nova.dentro = ""; nova.local = localAntes;
        if (velha) { velha.dentro = pipa.uid; velha.local = pipa.local; }
        return false;
    }
    eqRegistrarNivel(e);
    return true;
}

/** Equip.RegistrarNivel: o maior nível usado fica gravado para sempre (nunca diminui; teto 10). */
function eqRegistrarNivel(e: EstadoEquipamento): void {
    const p = eqDe(e, e.pipa), c = eqDe(e, e.carretel);
    let max = e.maiorNivel;
    if (p && p.origem !== "torneio_campeao") for (const k of eqComponentesDe(e, p)) max = Math.max(max, k.nivel);
    if (c) { max = Math.max(max, c.nivel); const l = eqLinhaNoCarretel(e, c); if (l) max = Math.max(max, l.nivel); }
    e.maiorNivel = Math.min(10, max);
}

function eqGravar(nk: nkruntime.Nakama, userId: string, inv: Inventario, versao: string): void {
    try { nk.storageWrite([gravacaoInventario(userId, inv, versao)]); }
    catch (er) { throw erro("o inventário mudou em outro lugar, tente de novo", 10 as nkruntime.Codes); }   // ABORTED
}

/** Equipa uma pipa montada da bag (pode estar rasgada: equipa, mas só sobe depois de restaurada). Pedido: { uid }. Resposta: { equip }. */
const rpcEquipEquiparPipa: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const uid = texto(lerPedido(payload).uid, "uid", 32);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    const pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa") throw erro("Isso não é uma pipa.", ERR_CONDICAO);
    if (pipa.local !== "bag") throw erro("Leve a pipa para a bag antes de equipar.", ERR_CONDICAO);
    eqConferirCompativel(e, pipa, eqDe(e, e.carretel));
    e.pipa = pipa.uid;
    eqRegistrarNivel(e);
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};

/** Equipa um carretel da bag (com a linha que estiver nele). Pedido: { uid }. Resposta: { equip }. */
const rpcEquipEquiparCarretel: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const uid = texto(lerPedido(payload).uid, "uid", 32);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    const car = eqDe(e, uid);
    if (!car || car.tipo !== "carretel") throw erro("Isso não é um carretel.", ERR_CONDICAO);
    if (car.local !== "bag") throw erro("Leve o carretel para a bag antes de equipar.", ERR_CONDICAO);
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
const rpcEquipInstalarLinha: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const uidLinha = texto(p.linha, "linha", 32);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    const linha = eqDe(e, uidLinha);
    const car = eqDe(e, p.carretel === undefined || p.carretel === null || p.carretel === "" ? e.carretel : texto(p.carretel, "carretel", 32));
    if (!linha || linha.tipo !== "linha" || !car || car.tipo !== "carretel") throw erro("Escolha uma linha e um carretel.", ERR_CONDICAO);
    if (linha.local !== "bag" || car.local !== "bag") throw erro("A linha e o carretel precisam estar na bag.", ERR_CONDICAO);
    const antiga = eqLinhaNoCarretel(e, car);
    if (antiga && antiga.uid !== linha.uid) {
        // 11/12/2026 (Eduardo, item 17b: "se ele comprar 3 e quiser pôr tudo no carretel, pode, e a distância soma sem limite")
        const cheio = eqLinhaCheia(antiga) + eqLinhaCheia(linha);
        antiga.metros = Math.round((antiga.metros + Math.max(0, linha.metros)) * 10) / 10;
        antiga.metrosCheio = Math.round(cheio * 10) / 10;
        e.itens = e.itens.filter(i => i.uid !== linha.uid);
        if (car.uid === e.carretel) eqRegistrarNivel(e);
        eqGravar(nk, userId, inv, versao);
        return ok({ equip: e });
    }
    linha.dentro = car.uid;
    if (antiga && antiga.uid !== linha.uid) antiga.dentro = "";
    // no carretel equipado o conjunto novo precisa ser compatível (se não for, nada muda: o pedido falha sem gravar)
    if (car.uid === e.carretel) { eqConferirCompativel(e, eqDe(e, e.pipa), car); eqRegistrarNivel(e); }
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};

/**
 * Monta uma pipa com um componente de cada tipo, soltos no mesmo lugar, com no máximo um nível de diferença.
 * Pedido: { pecas: [5 uids] } (Equip.Montar) ou { base: uid } (botão "Montar pipa": MontarCom escolhe, para cada outro
 * tipo, a peça solta do mesmo lugar com nível mais perto da base). Resposta: { pipa, equip }.
 */
const rpcEquipMontar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    const pecas: ItemEq[] = [];
    if (p.base !== undefined) {
        const base = eqDe(e, texto(p.base, "base", 32));
        if (!base || EQ_COMPONENTES.indexOf(base.tipo) < 0) throw erro("Escolha uma peça de pipa.", ERR_CONDICAO);
        pecas.push(base);
        for (const t of EQ_COMPONENTES) {
            if (t === base.tipo) continue;
            let melhor: ItemEq | null = null;
            for (const c of e.itens)
                if (c.local === base.local && !c.dentro && c.tipo === t && (!melhor || Math.abs(c.nivel - base.nivel) < Math.abs(melhor.nivel - base.nivel))) melhor = c;
            if (!melhor) throw erro("Falta " + eqNomeTipo(t).toLowerCase() + " para montar a pipa.", ERR_CONDICAO);
            pecas.push(melhor);
        }
    } else {
        if (!Array.isArray(p.pecas) || p.pecas.length > 10) throw erro("pecas inválido", ERR_ARG);
        for (const u of p.pecas) {
            const it = eqDe(e, texto(u, "peca", 32));
            if (!it) throw erro("peça não encontrada: " + u, ERR_NAO_ACHOU);
            if (pecas.indexOf(it) < 0) pecas.push(it);
        }
    }
    // Equip.Montar
    let umDeCada = pecas.length === EQ_COMPONENTES.length;
    for (const t of EQ_COMPONENTES) if (pecas.filter(function (x) { return x.tipo === t; }).length !== 1) umDeCada = false;
    if (!umDeCada) throw erro("Para montar precisa de uma armação, uma vela, um cabresto, uma rabiola e reforços.", ERR_CONDICAO);
    const local = pecas[0].local;
    for (const x of pecas) if (x.local !== local || x.dentro) throw erro("As peças precisam estar soltas no mesmo lugar.", ERR_CONDICAO);
    if (local !== "bag" && local !== "bau") throw erro("As peças precisam estar soltas no mesmo lugar.", ERR_CONDICAO);
    let min = pecas[0].nivel, max = pecas[0].nivel;
    for (const x of pecas) { min = Math.min(min, x.nivel); max = Math.max(max, x.nivel); }
    if (max - min > 1) throw erro("Peças de nível " + min + " e " + max + " não combinam (diferença máxima de um nível).", ERR_CONDICAO);
    if (local === "bag" && !eqCabeNaBag(e, "pipa")) throw erro("A bag só leva uma pipa além da equipada. Guarde uma no baú do seu quarto.", ERR_CONDICAO);
    // a pipa montada ocupa 1 espaço no baú no lugar das 5 peças: no baú sempre cabe
    const pipa: ItemEq = {
        uid: "eq" + e.proxUid++, tipo: "pipa", nivel: min, metros: 0, origem: "montada", protegido: false, dentro: "", local: local,
        nome: "Pipa nível " + min,
    };
    e.itens.push(pipa);
    for (const x of pecas) x.dentro = pipa.uid;
    eqGravar(nk, userId, inv, versao);
    return ok({ pipa: pipa, equip: e });
};

/** Desmonta uma pipa (cada peça mantém sua origem e proteção). Pedido: { uid }. Resposta: { equip }. */
const rpcEquipDesmontar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const uid = texto(lerPedido(payload).uid, "uid", 32);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    const pipa = eqDe(e, uid);
    if (!pipa || pipa.tipo !== "pipa") throw erro("Isso não é uma pipa.", ERR_CONDICAO);
    if (pipa.origem === "torneio_campeao" || pipa.origem === "torneio") throw erro("Pipa exclusiva de torneio não pode ser desmontada.", ERR_CONDICAO);
    if (pipa.uid === e.pipa || pipa.uid === e.carretel) throw erro("Equipe outra pipa antes de desmontar esta.", ERR_CONDICAO);
    if (pipa.local === "loja") throw erro("Recupere a pipa na loja primeiro.", ERR_CONDICAO);
    if (pipa.local === "poste") throw erro("Resgate a pipa do poste primeiro.", ERR_CONDICAO);
    if (pipa.rasgada) throw erro("Restaure a pipa antes de desmontar.", ERR_CONDICAO);
    const pecas = eqComponentesDe(e, pipa);
    for (const x of pecas) x.dentro = "";
    e.itens = e.itens.filter(function (x) { return x.uid !== pipa.uid; });
    eqGravar(nk, userId, inv, versao);
    return ok({ equip: e });
};
