// Lojas de rodas e de manobras: Reelo Bikes, Reelo Skate e a aba Manobras da Reelo Pipas.
// Porte das regras do jogo (Historia/Bicicletaria.cs, Historia/LojaSkate.cs, Historia/ManobrasPipa.cs) e das compras feitas nas
// telas Demo/InventarioRodas.cs e Demo/InventarioManobrasPipa.cs, mais a taxa de Bike/JogoRecuperarBike.cs.
// Preços e catálogos ficam em dados/lojas.json (com a origem de cada tabela no C#); o jogo é a fonte da verdade.
//
// Cada loja guarda o estado do jogador numa chave própria da coleção "jogador" (loja_bike, loja_skate, loja_pipa_manobras),
// no mesmo formato do EstadoBike/EstadoSkate/EstadoPipaManobras do jogo (só os campos de compra: a posição da bike/skate
// continua no jogo). Toda compra grava esse estado junto com a carteira no mesmo movimentar(), com a versão lida:
// se dois pedidos chegarem juntos, o segundo falha inteiro (ABORTED) e o jogo pede de novo.

const LOJAS_MANOBRAS = ["bike", "skate", "pipa"];
const LOJAS_RODAS = ["bike", "skate"];
const CATEGORIAS_MANOBRA = ["gratuita", "basica", "avancada", "lendaria"];

interface DefVisual { campo: string; preco: number; padrao: string | number; inteiro?: boolean; valores: string[]; }

interface DefLoja {
    chave: string; gratuita: string; vagas: number; basicasParaLiberar: number;
    precoBasica: number; precoAvancada: number; lendariaPrimeira: number; lendariaPasso: number;
    /** id da manobra -> categoria (gratuita · basica · avancada · lendaria). */
    manobras: { [id: string]: string };
    /** Manobras que só vão para uma vaga com pegs instalados (só a bike). */
    dePegs?: string[];
    /** Peças na ordem do jogo (Bike.Pecas / SkateLoja.Pecas); nível 0 = padrão. Lojas sem peças não têm este campo. */
    pecas?: string[];
    /** Preço por nível (índice = nível 1–3); no nivelPecaEmRubis o preço é em Rubis. */
    precoPeca?: number[];
    nivelPecaEmRubis?: number;
    visual?: { [tipo: string]: DefVisual };
}

/** Estado de uma loja do jogador (mesmos nomes de campo do jogo). */
interface EstadoLoja {
    colecao: string[];
    equipadas: string[];
    lendariasCompradas: number;
    pecas?: number[];
    [campo: string]: any;
}

function lerLojasDoArquivo(nk: nkruntime.Nakama): { [loja: string]: DefLoja } {
    const bruto = JSON.parse(nk.fileRead("dados/lojas.json")) as { [loja: string]: any };
    const lojas: { [loja: string]: DefLoja } = {};
    for (const nome of LOJAS_MANOBRAS) {
        const d = bruto[nome] as DefLoja;
        if (!d || !d.chave || !d.manobras) throw new Error("lojas.json: falta a loja " + nome);
        if (d.manobras[d.gratuita] !== "gratuita") throw new Error("lojas.json: " + nome + ": a manobra gratuita não está no catálogo");
        let basicas = 0;
        for (const id in d.manobras) {
            if (CATEGORIAS_MANOBRA.indexOf(d.manobras[id]) < 0) throw new Error("lojas.json: " + nome + ": categoria inválida em " + id);
            if (d.manobras[id] === "basica") basicas++;
        }
        if (d.basicasParaLiberar < 1 || d.basicasParaLiberar > basicas) throw new Error("lojas.json: " + nome + ": basicasParaLiberar fora do catálogo");
        if (!(d.vagas >= 1) || !(d.precoBasica > 0) || !(d.precoAvancada > 0) || !(d.lendariaPrimeira > 0) || !(d.lendariaPasso >= 0))
            throw new Error("lojas.json: " + nome + ": vagas ou preço inválido");
        if (d.pecas && (!d.precoPeca || d.precoPeca.length !== 4 || !d.nivelPecaEmRubis)) throw new Error("lojas.json: " + nome + ": precoPeca deve ter 4 posições (0..3)");
        for (const id of d.dePegs || []) if (!d.manobras[id]) throw new Error("lojas.json: " + nome + ": dePegs com manobra que não existe: " + id);
        if (d.dePegs && (!d.pecas || d.pecas.indexOf("pegs") < 0)) throw new Error("lojas.json: " + nome + ": dePegs sem a peça pegs");
        for (const t in d.visual || {}) {
            const v = d.visual![t];
            if (!v.campo || !(v.preco > 0) || !v.valores || v.valores.length === 0) throw new Error("lojas.json: " + nome + ": visual " + t + " inválido");
        }
        lojas[nome] = d;
    }
    return lojas;
}

function dadosLojas(nk: nkruntime.Nakama): { [loja: string]: DefLoja } {
    return emCache(nk, "lojas", function () { return lerLojasDoArquivo(nk); });
}

function carregarLojas(nk: nkruntime.Nakama, logger: nkruntime.Logger): void {
    const l = lerLojasDoArquivo(nk);
    logger.info("lojas: bike %d manobras, skate %d, pipa %d", Object.keys(l.bike.manobras).length, Object.keys(l.skate.manobras).length, Object.keys(l.pipa.manobras).length);
}

function nomeLoja(v: any, lista: string[]): string {
    if (typeof v !== "string" || lista.indexOf(v) < 0) throw erro("loja deve ser " + lista.join(" ou "), ERR_ARG);
    return v;
}

/** Estado de quem nunca comprou nada: só a manobra gratuita, já na vaga 1 (igual aos construtores do jogo). */
function lojaInicial(d: DefLoja): EstadoLoja {
    const e: EstadoLoja = { colecao: [d.gratuita], equipadas: [d.gratuita], lendariasCompradas: 0 };
    lojaNormalizar(d, e);
    return e;
}

/** Igual ao Normalizar do jogo: listas no tamanho certo, campos novos com o padrão, manobras tiradas do catálogo saem. */
function lojaNormalizar(d: DefLoja, e: EstadoLoja): void {
    e.colecao = (e.colecao || [d.gratuita]).filter(function (id) { return !!d.manobras[id]; });
    if (e.colecao.indexOf(d.gratuita) < 0) e.colecao.unshift(d.gratuita);
    e.equipadas = e.equipadas || [];
    for (let i = 0; i < e.equipadas.length; i++) if (e.equipadas[i] && !d.manobras[e.equipadas[i]]) e.equipadas[i] = "";
    while (e.equipadas.length < d.vagas) e.equipadas.push("");
    e.lendariasCompradas = e.lendariasCompradas || 0;
    if (d.pecas) {
        e.pecas = e.pecas || [];
        while (e.pecas.length < d.pecas.length) e.pecas.push(0);
    }
    for (const t in d.visual || {}) {
        const v = d.visual![t];
        if (e[v.campo] === undefined || e[v.campo] === null) e[v.campo] = v.padrao;
    }
}

function lerLoja(nk: nkruntime.Nakama, userId: string, nome: string): { e: EstadoLoja, versao: string } {
    const d = dadosLojas(nk)[nome];
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: d.chave, userId: userId }]);
    if (r.length === 0) return { e: lojaInicial(d), versao: "*" };
    const e = copia(r[0].value) as EstadoLoja;
    lojaNormalizar(d, e);
    return { e: e, versao: r[0].version };
}

function gravacaoLoja(nk: nkruntime.Nakama, userId: string, nome: string, e: EstadoLoja, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_JOGADOR, key: dadosLojas(nk)[nome].chave, userId: userId, value: e, version: versao, permissionRead: 1, permissionWrite: 0 };
}

/** Estado das três lojas, como vai no conta_estado e no lojas_estado. */
function estadoLojas(nk: nkruntime.Nakama, userId: string): { [loja: string]: EstadoLoja } {
    const s: { [loja: string]: EstadoLoja } = {};
    for (const nome of LOJAS_MANOBRAS) s[nome] = lerLoja(nk, userId, nome).e;
    return s;
}

function lojaBasicas(d: DefLoja, e: EstadoLoja): number {
    let n = 0;
    for (const id of e.colecao) if (d.manobras[id] === "basica") n++;
    return n;
}

/** Bike.Preco / SkateLoja.Preco / PipaManobras.Preco: básica 300, avançada 600 (Coins), lendária 100 + 20 por lendária já comprada (Rubis). */
function lojaPrecoManobra(d: DefLoja, e: EstadoLoja, categoria: string): { preco: number, rubis: boolean } {
    if (categoria === "basica") return { preco: d.precoBasica, rubis: false };
    if (categoria === "avancada") return { preco: d.precoAvancada, rubis: false };
    if (categoria === "lendaria") return { preco: d.lendariaPrimeira + d.lendariaPasso * e.lendariasCompradas, rubis: true };
    return { preco: 0, rubis: false };
}

function lojaNivelPeca(d: DefLoja, e: EstadoLoja, peca: string): number {
    const i = d.pecas ? d.pecas.indexOf(peca) : -1;
    return i < 0 || !e.pecas ? 0 : e.pecas[i];
}

function lojaTemPegs(d: DefLoja, e: EstadoLoja): boolean {
    return lojaNivelPeca(d, e, "pegs") > 0;
}

function lojaPrecisaPegs(d: DefLoja, id: string): boolean {
    return (d.dePegs || []).indexOf(id) >= 0;
}

/** Mesma conferência de saldo do jogo ("Faltam N ..."), antes de mexer em qualquer coisa. */
function lojaConferirSaldo(nk: nkruntime.Nakama, userId: string, preco: number, rubis: boolean): void {
    const s = saldoDe(nk, userId);
    const tem = rubis ? s.rubis : s.coins;
    if (tem < preco) throw erro((rubis ? "Reelo Rubis insuficientes: faltam " : "Reelo Coins insuficientes: faltam ") + (preco - tem) + ".", ERR_CONDICAO);
}

/**
 * Cobra e grava a loja junto. O gasto sai primeiro do saldo inicial da conta (gastarDoInicial), como em toda compra:
 * manobras, peças e visual não vão para a troca, mas sem isto o saldo inicial "sobraria" e marcaria como sem troca
 * um item comprado depois com moedas ganhas jogando.
 */
function lojaCobrar(nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string, perfil: Perfil, idMov: string,
    preco: number, rubis: boolean, motivo: string, gravar: nkruntime.StorageWriteRequest[]): boolean {
    gastarDoInicial(perfil, rubis ? 0 : preco, rubis ? preco : 0);
    return movimentar(nk, logger, {
        userId: userId, id: idMov, coins: rubis ? 0 : -preco, rubis: rubis ? -preco : 0, motivo: motivo, gravar: gravar, perfil: perfil,
    });
}

function lojaGravarSemCobrar(nk: nkruntime.Nakama, userId: string, nome: string, e: EstadoLoja, versao: string): void {
    try { nk.storageWrite([gravacaoLoja(nk, userId, nome, e, versao)]); }
    catch (er) { throw erro("a loja mudou em outro lugar, tente de novo", 10 as nkruntime.Codes); }   // ABORTED
}

/** Equipa numa vaga (Bike.Equipar / SkateLoja.Equipar / PipaManobras.Equipar). Erro com a mensagem do jogo. */
function lojaEquipar(d: DefLoja, e: EstadoLoja, id: string, vaga: number): void {
    if (e.colecao.indexOf(id) < 0) throw erro("Compre a manobra antes de equipar.", ERR_CONDICAO);
    if (vaga < 0 || vaga >= d.vagas) throw erro("Vaga inválida.", ERR_ARG);
    if (lojaPrecisaPegs(d, id) && !lojaTemPegs(d, e)) throw erro("Essa manobra precisa de pegs: compre na aba Peças.", ERR_CONDICAO);
    const ja = e.equipadas.indexOf(id);
    if (ja >= 0) e.equipadas[ja] = "";
    e.equipadas[vaga] = id;
}

// ------------------------------------------------------------ rotas

/** Estado das três lojas e o saldo (o mesmo campo "lojas" vem no conta_estado). */
const rpcLojasEstado: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    garantirConta(nk, logger, userId);
    return ok({ saldo: saldoDe(nk, userId), lojas: estadoLojas(nk, userId), taxaRecuperarBike: CONFIG.taxaRecuperarBike });
};

/**
 * Compra uma manobra (Bike.Comprar / SkateLoja.Comprar / PipaManobras.Comprar). Pedido: { loja, manobra, pedidoId }.
 * A manobra entra na coleção e vai para a primeira vaga livre (na bike, manobra de pegs sem pegs fica só na coleção).
 */
const rpcManobraComprar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const nome = nomeLoja(p.loja, LOJAS_MANOBRAS);
    const id = texto(p.manobra, "manobra", 40);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const d = dadosLojas(nk)[nome];
    const idMov = "manobra_" + nome + ":" + pedidoId;
    const { e, versao } = lerLoja(nk, userId, nome);
    // o mesmo clique chegando de novo: responde o que já aconteceu, sem cobrar
    if (movimentoExiste(nk, userId, idMov)) return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), estado: e });
    const cat = d.manobras[id];
    if (!cat) throw erro("manobra não existe: " + id, ERR_NAO_ACHOU);
    if (cat === "gratuita") throw erro("Esta manobra já é sua, de graça.", ERR_CONDICAO);
    if (e.colecao.indexOf(id) >= 0) throw erro("Já está na sua coleção.", ERR_JA_EXISTE);
    if (cat !== "basica" && lojaBasicas(d, e) < d.basicasParaLiberar)
        throw erro("Libera depois das " + d.basicasParaLiberar + " básicas (" + lojaBasicas(d, e) + "/" + d.basicasParaLiberar + ").", ERR_CONDICAO);
    const { preco, rubis } = lojaPrecoManobra(d, e, cat);
    if (rubis && !podeGastarRubis(perfil)) throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    lojaConferirSaldo(nk, userId, preco, rubis);
    if (rubis) e.lendariasCompradas++;
    e.colecao.push(id);
    const vaga = lojaPrecisaPegs(d, id) && !lojaTemPegs(d, e) ? -1 : e.equipadas.indexOf("");
    if (vaga >= 0) e.equipadas[vaga] = id;
    const feito = lojaCobrar(nk, logger, userId, perfil, idMov, preco, rubis, "manobra " + nome + " " + id, [gravacaoLoja(nk, userId, nome, e, versao)]);
    return ok({ comprado: feito, preco: preco, moeda: rubis ? "rubis" : "coins", vaga: feito ? vaga : -1,
        saldo: saldoDe(nk, userId), estado: lerLoja(nk, userId, nome).e });
};

/** Põe uma manobra da coleção numa vaga (0–3), trocando a que estava lá. Grátis. Pedido: { loja, manobra, vaga }. */
const rpcManobraEquipar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const nome = nomeLoja(p.loja, LOJAS_MANOBRAS);
    const id = texto(p.manobra, "manobra", 40);
    const d = dadosLojas(nk)[nome];
    const vaga = inteiro(p.vaga, "vaga", 0, d.vagas - 1);
    const { e, versao } = lerLoja(nk, userId, nome);
    lojaEquipar(d, e, id, vaga);
    lojaGravarSemCobrar(nk, userId, nome, e, versao);
    return ok({ estado: e });
};

/** Tira a manobra da vaga (continua na coleção). Grátis. Pedido: { loja, manobra }. */
const rpcManobraDesequipar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const nome = nomeLoja(p.loja, LOJAS_MANOBRAS);
    const id = texto(p.manobra, "manobra", 40);
    const { e, versao } = lerLoja(nk, userId, nome);
    const i = e.equipadas.indexOf(id);
    if (i < 0) throw erro("Não está equipada.", ERR_CONDICAO);
    e.equipadas[i] = "";
    lojaGravarSemCobrar(nk, userId, nome, e, versao);
    return ok({ estado: e });
};

/**
 * Compra e instala uma peça (Bike.ComprarPeca / SkateLoja.ComprarPeca): nível 1 = 300 Coins, 2 = 600 Coins, 3 = 100 Rubis;
 * só para cima (pode pular nível). Pedido: { loja: "bike"|"skate", peca, nivel, pedidoId, equipar?: { manobra, vaga } }.
 * Primeiro par de pegs na bike: as manobras de pegs da coleção vão para as vagas livres. "equipar" é o botão
 * "Pegs (...) e equipar" da bicicletaria (InventarioRodas.cs): instala e já equipa a manobra, na mesma gravação.
 */
const rpcRodasPecaComprar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const nome = nomeLoja(p.loja, LOJAS_RODAS);
    const peca = texto(p.peca, "peca", 24);
    const nivel = inteiro(p.nivel, "nivel", 1, 3);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const d = dadosLojas(nk)[nome];
    const idMov = "peca_" + nome + ":" + pedidoId;
    const { e, versao } = lerLoja(nk, userId, nome);
    if (movimentoExiste(nk, userId, idMov)) return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), estado: e });
    const indice = d.pecas!.indexOf(peca);
    if (indice < 0) throw erro("peça não existe: " + peca, ERR_NAO_ACHOU);
    const atual = e.pecas![indice];
    if (nivel <= atual) throw erro(nivel === atual ? "É a peça que já está instalada." : "Já tem uma peça melhor instalada.", ERR_JA_EXISTE);
    let equipar: { manobra: string, vaga: number } | null = null;
    if (p.equipar !== undefined && p.equipar !== null) {
        if (peca !== "pegs" || !d.dePegs) throw erro("equipar junto só vale na compra dos pegs", ERR_ARG);
        equipar = { manobra: texto(p.equipar.manobra, "equipar.manobra", 40), vaga: inteiro(p.equipar.vaga, "equipar.vaga", 0, d.vagas - 1) };
        if (e.colecao.indexOf(equipar.manobra) < 0) throw erro("Compre a manobra antes de equipar.", ERR_CONDICAO);
    }
    const preco = d.precoPeca![nivel];
    const rubis = nivel === d.nivelPecaEmRubis;
    if (rubis && !podeGastarRubis(perfil)) throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    lojaConferirSaldo(nk, userId, preco, rubis);
    e.pecas![indice] = nivel;
    const foram: string[] = [];
    if (peca === "pegs" && atual === 0 && d.dePegs) {
        // Bicicletaria.cs ComprarPeca (03/11/2026): no primeiro par de pegs, as manobras de pegs da coleção vão para as vagas livres
        for (const m of e.colecao) {
            if (!lojaPrecisaPegs(d, m) || e.equipadas.indexOf(m) >= 0) continue;
            const vaga = e.equipadas.indexOf("");
            if (vaga < 0) break;
            e.equipadas[vaga] = m;
            foram.push(m);
        }
    }
    if (equipar && e.equipadas.indexOf(equipar.manobra) < 0) lojaEquipar(d, e, equipar.manobra, equipar.vaga);
    const feito = lojaCobrar(nk, logger, userId, perfil, idMov, preco, rubis, "peça " + nome + " " + peca + " nv" + nivel, [gravacaoLoja(nk, userId, nome, e, versao)]);
    return ok({ comprado: feito, preco: preco, moeda: rubis ? "rubis" : "coins", foramParaAsVagas: feito ? foram : [],
        saldo: saldoDe(nk, userId), estado: lerLoja(nk, userId, nome).e });
};

/**
 * Serviço visual (Bike.Servico / SkateLoja.Servico): cada troca confirmada é cobrada em Coins, mesmo voltando a uma cor
 * de antes; confirmar o que já está não é troca. Pedido: { loja, tipo, valor, pedidoId }.
 * Bike: quadro · pneu · guidao · selim · manoplas (50). Skate: estampa "0".."10" (100) · rodas · trucks · lixa (50).
 */
const rpcRodasVisual: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const nome = nomeLoja(p.loja, LOJAS_RODAS);
    const tipo = texto(p.tipo, "tipo", 16);
    const valor = typeof p.valor === "number" ? String(p.valor) : texto(p.valor, "valor", 24);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const d = dadosLojas(nk)[nome];
    const idMov = "visual_" + nome + ":" + pedidoId;
    const { e, versao } = lerLoja(nk, userId, nome);
    if (movimentoExiste(nk, userId, idMov)) return ok({ comprado: false, repetido: true, saldo: saldoDe(nk, userId), estado: e });
    const v = (d.visual || {})[tipo];
    if (!v) throw erro("tipo de visual inválido: " + tipo, ERR_ARG);
    if (v.valores.indexOf(valor) < 0) throw erro("opção inválida para " + tipo + ": " + valor, ERR_ARG);
    if (String(e[v.campo]) === valor) throw erro("Já está assim.", ERR_JA_EXISTE);
    lojaConferirSaldo(nk, userId, v.preco, false);
    e[v.campo] = v.inteiro ? parseInt(valor, 10) : valor;
    const feito = lojaCobrar(nk, logger, userId, perfil, idMov, v.preco, false, "visual " + nome + " " + tipo + " " + valor, [gravacaoLoja(nk, userId, nome, e, versao)]);
    return ok({ comprado: feito, preco: v.preco, saldo: saldoDe(nk, userId), estado: lerLoja(nk, userId, nome).e });
};

/**
 * Taxa de recuperar a bike perdida (Bike/JogoRecuperarBike.cs RecuperarBikePaga). Pedido: { pedidoId }.
 * Só cobra: se a bike está mesmo perdida (longe do jogador, ninguém em cima) e para onde ela vai é decisão do jogo/da
 * cidade, que conhece as posições; o jogo só move a bike depois de "pago": true.
 */
const rpcBikeRecuperar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const idMov = "bike_recuperar:" + pedidoId;
    if (movimentoExiste(nk, userId, idMov)) return ok({ pago: false, repetido: true, taxa: CONFIG.taxaRecuperarBike, saldo: saldoDe(nk, userId) });
    const taxa = Math.max(0, CONFIG.taxaRecuperarBike);
    lojaConferirSaldo(nk, userId, taxa, false);
    const feito = lojaCobrar(nk, logger, userId, perfil, idMov, taxa, false, "recuperar bike", []);
    return ok({ pago: feito, taxa: taxa, saldo: saldoDe(nk, userId) });
};
