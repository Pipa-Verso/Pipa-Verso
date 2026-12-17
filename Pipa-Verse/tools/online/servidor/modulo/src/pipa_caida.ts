// 02/12/2026 (lote 02/12, item 07): pipa cortada caída no mapa, no Modo Online (porte do Equip.MandarParaChao/PegarDoChao/
// LevadaDoChao de Historia/Equipamento.cs). Eduardo: "se não for buscar ela deve ficar no mapa pra qualquer um pegar ... acabou o
// tempo qualquer jogador pode pegar, mas se tiver com skin comprada a skin volta pro dono e o resto da pipa fica com o outro cara
// dentro dos níveis permitidos que é de graça".
//   equip_pipa_caiu         o dono avisa que a pipa equipada foi cortada e caiu em (x, y, z): sai do equipamento ("chao") com prazo.
//   equip_linha_abandonar   desconta uma vez o trecho abandonado da linha usada na queda.
//   equip_pipa_chao_pegar   o dono pega a dele de volta (a qualquer momento, enquanto ninguém levou): volta inteira, sem custo.
//   pipa_chao_lista         as pipas caídas de OUTROS jogadores com o prazo vencido (para aparecerem no mapa de quem está jogando).
//   pipa_chao_pegar_outro   outro jogador pega uma caída vencida: o dono perde a pipa (a skin comprada continua na coleção dele) e
//                           quem pegou ganha a quadrada básica no nível grátis (o mesmo da pipa grátis da Reelo Pipas).
// Só o dono pode avisar a queda da PRÓPRIA pipa (ninguém derruba a pipa dos outros por aqui). O índice global (coleção pipas_chao,
// dono SISTEMA) guarda onde está cada caída; o inventário do dono continua sendo a verdade.

const COL_PIPAS_CHAO = "pipas_chao";
/** Equip.ChaoSegundos: só o dono pega por 5 min (Bíblia P1). */
const CHAO_SEGUNDOS = 300;
const ORIGEM_ACHADA = "achada_no_chao";

interface PipaNoChao { dono: string; uid: string; x: number; y: number; z: number; fim: number; nome: string; }

function chaoChave(dono: string, uid: string): string { return dono + "_" + uid; }

function chaoNumero(v: any, nome: string): number {
    if (typeof v !== "number" || !isFinite(v) || Math.abs(v) > 100000) throw erro(nome + " inválido", ERR_ARG);
    return v;
}

function chaoAgora(): number { return Math.floor(Date.now() / 1000); }

/** Nível da pipa grátis (online.ts rpcEquipPipaGratis): maior entre carretel e linha equipados, menos 1, de 1 a 9. */
function chaoNivelGratis(e: EstadoEquipamento): number {
    const c = eqDe(e, e.carretel);
    const lc = eqLinhaNoCarretel(e, c);
    const maior = c ? Math.max(c.nivel, lc ? lc.nivel : c.nivel) : 1;
    return Math.max(1, Math.min(9, maior - 1));
}

/** Protegida (P2: um componente protegido protege a pipa), campeão ou da campanha: ninguém fica com ela. */
function chaoPodeSerLevada(e: EstadoEquipamento, p: ItemEq): boolean {
    if (p.protegido || p.origem === "torneio_campeao" || p.origem === "campanha") return false;
    for (const c of eqComponentesDe(e, p)) if (c.protegido) return false;
    return true;
}

interface ReciboLinhaQueda { linhaUid: string; limiteMm: number; abandonada: boolean; }

function chaveLinhaQueda(nk: nkruntime.Nakama, userId: string, quedaId: string) {
    return { collection: "linha_queda", userId, key: nk.sha256Hash(quedaId) };
}

/** Mantém o saldo em milímetros durante a conta e preserva a capacidade da linha. */
function descontarLinhaMm(linha: ItemEq, perdaMm: number): number {
    const saldo = Math.max(0, Math.round(linha.metros * 1000) - perdaMm);
    if (perdaMm > 0) {
        linha.metrosCheio = eqLinhaCheia(linha);
        linha.metros = saldo / 1000;
    }
    return saldo;
}

/** Pedido: { pedidoId, uid?, x, y, z, perdaMm? }. Resposta: { pipa, fim, equip }. */
const rpcEquipPipaCaiu: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perdaMm = p.perdaMm === undefined ? 0 : inteiro(p.perdaMm, "perdaMm", 0, 10000000);
    const x = chaoNumero(p.x, "x"), y = chaoNumero(p.y, "y"), z = chaoNumero(p.z, "z");
    // teste local (TESTE_RELOGIO=1): prazo curto para o teste não esperar 5 minutos
    const prazo = ctx.env["TESTE_RELOGIO"] === "1" && typeof p.prazoTeste === "number" ? Math.max(0, Math.floor(p.prazoTeste)) : CHAO_SEGUNDOS;
    const idMov = "pipa_caiu:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    if (movimentoExiste(nk, userId, idMov)) return ok({ pipa: null, repetido: true, equip: lerInventario(nk, userId).inv.equip });
    const pipa = eqDe(e, typeof p.uid === "string" && p.uid ? p.uid : e.pipa);
    if (!pipa || pipa.tipo !== "pipa" || (pipa.local !== "bag" && pipa.local !== "bau")) throw erro("Pipa não encontrada na bag.", ERR_CONDICAO);
    const fim = chaoAgora() + prazo;
    const linha = eqLinhaNoCarretel(e, eqDe(e, e.carretel));
    const recibo: ReciboLinhaQueda = {
        linhaUid: linha ? linha.uid : "", limiteMm: linha ? descontarLinhaMm(linha, perdaMm) : 0, abandonada: false,
    };
    eqMoverPipa(e, pipa, "chao");
    pipa.chaoX = x; pipa.chaoY = y; pipa.chaoZ = z; pipa.chaoFim = fim;
    if (e.pipa === pipa.uid) e.pipa = "";
    const indice: PipaNoChao = { dono: userId, uid: pipa.uid, x: x, y: y, z: z, fim: fim, nome: pipa.nome };
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa caiu " + pipa.uid,
        gravar: [gravacaoInventario(userId, inv, versao),
            { ...chaveLinhaQueda(nk, userId, pedidoId), value: recibo, version: "*", permissionRead: 0, permissionWrite: 0 },
            { collection: COL_PIPAS_CHAO, key: chaoChave(userId, pipa.uid), userId: SISTEMA, value: indice, permissionRead: 0, permissionWrite: 0 }],
    });
    return ok({ pipa: feito ? pipa : null, fim: fim, equip: lerInventario(nk, userId).inv.equip });
};

/** Pedido: { pedidoId, quedaId, metrosMm }. O saldo após a queda limita o abandono mesmo após recarga. */
const rpcEquipLinhaAbandonar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const quedaId = texto(p.quedaId, "quedaId", 64);
    const metrosMm = inteiro(p.metrosMm, "metrosMm", 1, Number.MAX_SAFE_INTEGER);
    const chave = chaveLinhaQueda(nk, userId, quedaId);
    const registro = nk.storageRead([chave])[0];
    if (!registro) throw erro("Queda não encontrada.", ERR_NAO_ACHOU);
    const recibo = registro.value as ReciboLinhaQueda;
    const id = "linha_abandonar:" + nk.sha256Hash(pedidoId);
    if (recibo.abandonada || movimentoExiste(nk, userId, id))
        return ok({ repetido: true, equip: lerInventario(nk, userId).inv.equip });
    const { inv, versao } = lerInventario(nk, userId);
    const linha = eqDe(inv.equip, recibo.linhaUid);
    if (linha && linha.tipo === "linha") descontarLinhaMm(linha, Math.min(metrosMm, recibo.limiteMm));
    // A versão do recibo impede dois abandonos concorrentes com pedidos diferentes.
    try {
        movimentar(nk, logger, {
            userId, id, coins: 0, rubis: 0, motivo: "abandono de linha " + recibo.linhaUid,
            gravar: [gravacaoInventario(userId, inv, versao),
                { ...chave, value: { ...recibo, abandonada: true }, version: registro.version, permissionRead: 0, permissionWrite: 0 }],
        });
    } catch (err) {
        const atual = nk.storageRead([chave])[0];
        if (!atual || !atual.value.abandonada) throw err;
    }
    return ok({ equip: lerInventario(nk, userId).inv.equip });
};

/** O dono pega a dele. Pedido: { pedidoId, uid }. Resposta: { destino, equip }. */
const rpcEquipPipaChaoPegar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const uid = texto(p.uid, "uid", 32);
    const idMov = "pipa_chao_pegar:" + pedidoId;
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    if (movimentoExiste(nk, userId, idMov)) return ok({ destino: "", repetido: true, equip: e });
    const pipa = eqDe(e, uid);
    if (!pipa || pipa.local !== "chao") throw erro("Essa pipa não está mais caída no mapa: outro jogador levou.", ERR_CONDICAO);
    const semPipa = eqDe(e, e.pipa) === null;
    const destino = semPipa ? "bag" : eqLocalParaNovo(e, "pipa");
    eqMoverPipa(e, pipa, destino);
    if (semPipa && destino === "bag") e.pipa = pipa.uid;
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa do chão " + uid,
        gravar: [gravacaoInventario(userId, inv, versao)],
        apagar: [{ collection: COL_PIPAS_CHAO, key: chaoChave(userId, uid), userId: SISTEMA }],
    });
    return ok({ destino: feito ? destino : "", equip: lerInventario(nk, userId).inv.equip });
};

/** Caídas de outros jogadores com o prazo vencido (até 50). Pedido: {}. Resposta: { pipas: [{ dono, uid, x, y, z, nome }] }. */
const rpcPipaChaoLista: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const agora = chaoAgora();
    const lista: PipaNoChao[] = [];
    const r = nk.storageList(SISTEMA, COL_PIPAS_CHAO, 100, "");
    for (const o of (r.objects || [])) {
        const v = o.value as PipaNoChao;
        if (!v || v.dono === userId || v.fim > agora) continue;
        lista.push(v);
        if (lista.length >= 50) break;
    }
    return ok({ pipas: lista });
};

/**
 * Outro jogador pega uma caída vencida. Pedido: { pedidoId, dono, uid }. Resposta: { pipa, skinFicouComDono, mensagem, equip }.
 * Protegida/campanha: ninguém leva — volta para o dono (bag ou baú) e quem tentou não ganha nada.
 */
const rpcPipaChaoPegarOutro: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const dono = texto(p.dono, "dono", 64);
    const uid = texto(p.uid, "uid", 32);
    if (dono === userId) throw erro("Essa pipa é sua: pegue pela sua pipa caída.", ERR_ARG);
    const idMov = "pipa_chao_outro:" + pedidoId;
    const meu = lerInventario(nk, userId);
    if (movimentoExiste(nk, userId, idMov)) return ok({ pipa: null, repetido: true, mensagem: "", equip: meu.inv.equip });
    const dele = lerInventario(nk, dono);
    const ed = dele.inv.equip;
    const pipa = eqDe(ed, uid);
    if (!pipa || pipa.local !== "chao") throw erro("Alguém já pegou essa pipa.", ERR_CONDICAO);
    if ((pipa.chaoFim || 0) > chaoAgora()) throw erro("O dono ainda tem tempo para buscar essa pipa.", ERR_CONDICAO);
    const apagar: nkruntime.StorageDeleteRequest[] = [{ collection: COL_PIPAS_CHAO, key: chaoChave(dono, uid), userId: SISTEMA }];
    let mensagem = "", nova: ItemEq | null = null, skin = "";
    if (!chaoPodeSerLevada(ed, pipa)) {
        // protegida: volta para o dono (bag se couber, senão baú), sem equipar (ele pode estar com outra)
        const semPipa = eqDe(ed, ed.pipa) === null;
        const destino = semPipa ? "bag" : eqLocalParaNovo(ed, "pipa");
        eqMoverPipa(ed, pipa, destino);
        if (semPipa && destino === "bag") ed.pipa = pipa.uid;
        mensagem = "Essa pipa é protegida: ela voltou para o dono.";
    } else {
        skin = pipa.skin || "";
        if (skin && ed.skins.indexOf(skin) < 0) ed.skins.push(skin);   // a skin comprada fica com o dono
        ed.itens = ed.itens.filter(function (i) { return i.uid !== uid && i.dentro !== uid; });
        if (ed.pipa === uid) ed.pipa = "";
        const em = meu.inv.equip;
        nova = eqCriarPipa(em, chaoNivelGratis(em), ORIGEM_ACHADA, "Pipa achada no chão", eqLocalParaNovo(em, "pipa"));
        mensagem = "Você pegou a pipa caída: " + nova.nome + " (nível " + nova.nivel + ") " + (nova.local === "bag" ? "está na sua bag." : "foi para o baú do seu quarto.");
    }
    const feito = movimentar(nk, logger, {
        userId: userId, id: idMov, coins: 0, rubis: 0, motivo: "pipa achada " + dono + "/" + uid,
        gravar: [gravacaoInventario(userId, meu.inv, meu.versao), gravacaoInventario(dono, dele.inv, dele.versao)],
        apagar: apagar,
    });
    return ok({ pipa: feito ? nova : null, skinFicouComDono: skin, mensagem: feito ? mensagem : "", equip: lerInventario(nk, userId).inv.equip });
};
