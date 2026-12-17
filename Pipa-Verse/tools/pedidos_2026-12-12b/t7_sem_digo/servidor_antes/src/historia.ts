// Progresso da história no servidor. O jogo continua contando a história (MotorHistoria, capítulos em JSON);
// o servidor confere os marcos com os MESMOS arquivos de capítulo e é o único que paga recompensa.
// Missão feita não se refaz (decisão de 20/10).

const CHAVE_CAMPANHA = "campanha";

interface Campanha {
    prologoConcluido: boolean;
    capitulo: string;
    missao: string;
    passo: number;
    nivelNarrativo: number;
    missoesConcluidas: string[];
    capitulosConcluidos: string[];
    escolhas: { [chave: string]: string };
    pipinhas: string[];
}

interface Missao { id: string; capitulo: string; passos: any[]; }
interface Capitulo { id: string; ordem: number; nivelAoConcluir: number; missoes: Missao[]; }

/** Capítulos, missões por id e a ordem de todas as missões da história, capítulo por capítulo. */
interface DadosHistoria { caps: Capitulo[]; missoes: { [id: string]: Missao }; ordem: string[]; }

function lerHistoriaDosArquivos(nk: nkruntime.Nakama): DadosHistoria {
    const lista = JSON.parse(nk.fileRead("dados/historia/indice.json")) as string[];
    const caps: Capitulo[] = [];
    for (const arq of lista) {
        const c = JSON.parse(nk.fileRead("dados/historia/" + arq)) as any;
        caps.push({
            id: String(c.id), ordem: +c.ordem || 0, nivelAoConcluir: +c.nivelAoConcluir || 0,
            missoes: (c.missoes || []).map(function (m: any) { return { id: String(m.id), capitulo: String(c.id), passos: m.passos || [] }; }),
        });
    }
    caps.sort(function (a, b) { return a.ordem - b.ordem; });
    const missoes: { [id: string]: Missao } = {};
    const ordem: string[] = [];
    for (const c of caps) for (const m of c.missoes) {
        if (missoes[m.id]) throw new Error("história: missão repetida " + m.id);
        missoes[m.id] = m;
        ordem.push(m.id);
    }
    return { caps: caps, missoes: missoes, ordem: ordem };
}

function historia(nk: nkruntime.Nakama): DadosHistoria {
    return emCache(nk, "historia", function () { return lerHistoriaDosArquivos(nk); });
}

function carregarHistoria(nk: nkruntime.Nakama, logger: nkruntime.Logger): void {
    const h = lerHistoriaDosArquivos(nk);
    logger.info("história: %d capítulos, %d missões", h.caps.length, h.ordem.length);
}

function campanhaNova(): Campanha {
    return { prologoConcluido: false, capitulo: "", missao: "", passo: 0, nivelNarrativo: 0, missoesConcluidas: [], capitulosConcluidos: [], escolhas: {}, pipinhas: [] };
}

function lerCampanha(nk: nkruntime.Nakama, userId: string): { c: Campanha, versao: string } {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_CAMPANHA, userId: userId }]);
    return r.length ? { c: copia(r[0].value) as Campanha, versao: r[0].version } : { c: campanhaNova(), versao: "*" };
}

function gravacaoCampanha(userId: string, c: Campanha, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_JOGADOR, key: CHAVE_CAMPANHA, userId: userId, value: c, version: versao, permissionRead: 1, permissionWrite: 0 };
}

function gravarCampanha(nk: nkruntime.Nakama, userId: string, c: Campanha, versao: string): void {
    try { nk.storageWrite([gravacaoCampanha(userId, c, versao)]); }
    catch (e) { throw erro("o progresso mudou em outro lugar, tente de novo", 10 as nkruntime.Codes); }
}

function filhosDe(p: any): any[][] {
    const filhos: any[][] = [];
    if (Array.isArray(p.entao)) filhos.push(p.entao);
    if (Array.isArray(p.senao)) filhos.push(p.senao);
    if (Array.isArray(p.opcoes)) for (const o of p.opcoes) if (o && Array.isArray(o.passos)) filhos.push(o.passos);
    if (Array.isArray(p.passos)) filhos.push(p.passos);
    return filhos;
}

/** Procura, nos passos da missão (inclusive dentro de escolhas e "se"), um passo que satisfaça o teste. */
function acharPasso(passos: any[], teste: (p: any) => boolean): any {
    for (const p of passos) {
        if (p && typeof p === "object") {
            if (teste(p)) return p;
            for (const f of filhosDe(p)) { const r = acharPasso(f, teste); if (r) return r; }
        }
    }
    return null;
}

/** Índice do passo de topo que contém o que o teste procura. O cliente guarda em `passo` quantos de topo já terminaram. */
function indicePassoTopo(passos: any[], teste: (p: any) => boolean): number {
    for (let i = 0; i < passos.length; i++) if (acharPasso([passos[i]], teste)) return i;
    return -1;
}

/** O marco existe neste passo de topo, e o jogador já chegou nele. */
function exigirMarcoAlcancado(c: Campanha, m: Missao, teste: (p: any) => boolean, oQue: string): any {
    const passo = acharPasso(m.passos, teste);
    if (!passo) throw erro(oQue, ERR_NAO_ACHOU);
    const i = indicePassoTopo(m.passos, teste);
    if (c.passo < i + 1) throw erro("esse passo da missão ainda não foi feito", ERR_CONDICAO);
    return passo;
}

/** A missão em andamento é esta? (todas as rotas abaixo exigem isso) */
function exigirMissaoAtual(nk: nkruntime.Nakama, c: Campanha, missao: string): Missao {
    const m = historia(nk).missoes[missao];
    if (!m) throw erro("missão não existe: " + missao, ERR_NAO_ACHOU);
    if (c.missao !== missao) throw erro("esta missão não está em andamento", ERR_CONDICAO);
    return m;
}

const rpcHistoriaPrologo: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const { c, versao } = lerCampanha(nk, userId);
    if (!c.prologoConcluido) { c.prologoConcluido = true; gravarCampanha(nk, userId, c, versao); }
    return ok({ campanha: c });
};

/** Começa uma missão. Só a próxima da ordem da história, e nunca uma já feita. */
const rpcHistoriaIniciar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const missao = texto(p.missao, "missao", 32);
    const { c, versao } = lerCampanha(nk, userId);
    const h = historia(nk);
    const m = h.missoes[missao];
    if (!m) throw erro("missão não existe: " + missao, ERR_NAO_ACHOU);
    if (!c.prologoConcluido) throw erro("termine o Prólogo antes", ERR_CONDICAO);
    if (c.missoesConcluidas.indexOf(missao) >= 0) throw erro("missão já concluída: missões não se refazem", ERR_CONDICAO);
    const i = h.ordem.indexOf(missao);
    for (let j = 0; j < i; j++) if (c.missoesConcluidas.indexOf(h.ordem[j]) < 0) throw erro("termine antes a missão " + h.ordem[j], ERR_CONDICAO);
    if (c.missao !== missao) { c.missao = missao; c.capitulo = m.capitulo; c.passo = 0; }
    gravarCampanha(nk, userId, c, versao);
    return ok({ campanha: c });
};

/** Checkpoint: último passo de topo concluído (só avança). Também grava escolhas feitas na missão. */
const rpcHistoriaPasso: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { c, versao } = lerCampanha(nk, userId);
    const m = exigirMissaoAtual(nk, c, texto(p.missao, "missao", 32));
    const passo = inteiro(p.passo, "passo", 0, m.passos.length);
    if (passo > c.passo + 1) throw erro("não dá para pular passo", ERR_CONDICAO);
    if (passo > c.passo) c.passo = passo;
    if (p.escolhas && typeof p.escolhas === "object") {
        for (const k in p.escolhas) {
            const v = p.escolhas[k];
            if (k.length > 64 || typeof v !== "string" || v.length > 64) throw erro("escolha inválida", ERR_ARG);
            c.escolhas[k] = v;
        }
    }
    gravarCampanha(nk, userId, c, versao);
    return ok({ campanha: c });
};

/** Recompensa, pipinha ou nível de um passo da missão em andamento: só se o passo existe no capítulo. */
const rpcHistoriaMarco: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { c, versao } = lerCampanha(nk, userId);
    const m = exigirMissaoAtual(nk, c, texto(p.missao, "missao", 32));
    const tipo = texto(p.tipo, "tipo", 16);
    if (tipo === "recompensa") {
        const id = texto(p.id, "id", 64);
        const passo = exigirMarcoAlcancado(c, m, function (x) { return x.tipo === "recompensa" && String(x.id) === id; }, "esta missão não tem a recompensa " + id);
        // mesmo id do jogo ("historia:<id>"): quem já recebeu no save local não recebe de novo ao migrar
        const pago = movimentar(nk, logger, { userId: userId, id: "historia:" + id, coins: +passo.coins || 0, rubis: +passo.rubis || 0, motivo: "história " + m.id });
        return ok({ pago: pago, saldo: saldoDe(nk, userId) });
    }
    if (tipo === "pipinha") {
        const cor = texto(p.cor, "cor", 32);
        exigirMarcoAlcancado(c, m, function (x) { return x.tipo === "pipinha" && x.cor === cor; }, "esta missão não dá a pipinha " + cor);
        if (c.pipinhas.indexOf(cor) < 0) c.pipinhas.push(cor);
    } else if (tipo === "nivel") {
        const n = inteiro(p.n, "n", 0, 99);
        exigirMarcoAlcancado(c, m, function (x) { return x.tipo === "nivel" && +x.n === n; }, "esta missão não dá o nível " + n);
        if (n > c.nivelNarrativo) c.nivelNarrativo = n;
    } else throw erro("tipo inválido", ERR_ARG);
    gravarCampanha(nk, userId, c, versao);
    return ok({ campanha: c });
};

/** Conclui a missão em andamento. Se era a última do capítulo, conclui o capítulo. */
const rpcHistoriaConcluir: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const { c, versao } = lerCampanha(nk, userId);
    const m = exigirMissaoAtual(nk, c, texto(p.missao, "missao", 32));
    if (c.passo < m.passos.length) throw erro("a missão ainda não chegou ao fim", ERR_CONDICAO);
    c.missoesConcluidas.push(m.id);
    c.missao = ""; c.passo = 0;
    for (const cap of historia(nk).caps) {
        if (cap.id !== m.capitulo || c.capitulosConcluidos.indexOf(cap.id) >= 0) continue;
        if (cap.missoes.every(function (x) { return c.missoesConcluidas.indexOf(x.id) >= 0; })) {
            c.capitulosConcluidos.push(cap.id);
            if (cap.nivelAoConcluir > c.nivelNarrativo) c.nivelNarrativo = cap.nivelAoConcluir;
            c.capitulo = "";
        }
    }
    gravarCampanha(nk, userId, c, versao);
    return ok({ campanha: c });
};

/** Caiu a internet ou a vida zerou: a missão em andamento volta ao começo. */
const rpcHistoriaReiniciar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const { c, versao } = lerCampanha(nk, userId);
    if (c.missao) { c.passo = 0; gravarCampanha(nk, userId, c, versao); }
    return ok({ campanha: c });
};
