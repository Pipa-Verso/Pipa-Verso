// Lobby online V4 (12/12/2026, documento do Eduardo "PIPA_VERSO_Implementacao_V4.html", tarefa T3 do pedido 12/12b):
//  - avatar da conta no servidor (o mesmo visual no retrato, no grupo e na cidade), com a posse das peças pagas conferida;
//  - presença online (o lobby e o jogo batem a cada 30 s; online = visto há menos de 60 s);
//  - amigos pelo apelido (pedido + aceite, amigos do próprio Nakama);
//  - grupo temporário de até 4 pessoas contando o dono, convite que vence em 60 s, sem duplicata;
//  - entrada na sala: Casual (o grupo inteiro na MESMA sala pública, reservada numa gravação só; se não cabem juntos, outra sala;
//    sem vaga = erro e todos ficam no lobby), Sala privada (cria código PV0000 ou entra por código; inválido/vencido/cheia = lobby),
//    Treino solo (só quem pediu; o grupo fica). Mesmo pedidoId = mesma resposta (sem entrada dupla).
// As salas aqui são o registro do servidor (qual sala cada um recebeu). Ver os outros jogadores dentro da cidade depende do
// servidor da cidade (FishNet), que ainda não existe — dependência reportada em tools/pedidos_2026-12-12b/t3_lobby/relatorio.md.
// Família e placar não têm regra aqui (o documento manda esperar a aprovação).

const COL_LOBBY = "lobby";
const CHAVE_AVATAR = "avatar";

/** Números do lobby (decisões do coordenador em 12/12/2026, provisórias): convite 60 s, grupo 4 como o documento. */
const LOBBY = {
    grupoMax: 4,
    conviteSegundos: 60,
    /** Online = bateu a presença há menos disto. */
    onlineSegundos: 60,
    /** Reserva de vaga numa sala vale isto sem nova batida de presença de quem está nela. */
    reservaSegundos: 15 * 60,
    /** Código de sala privada vale isto depois de criado (política em aberto no documento). */
    privadaSegundos: 2 * 60 * 60,
    /** Salas públicas lógicas (sem o servidor da cidade, a lista é fixa: "Pública 01" … ). */
    salasPublicas: 50,
};

interface AvatarConta { ficha: string; em: number; }
interface Presenca { visto: number; onde: string; sala: string; }
interface Grupo { dono: string; membros: string[]; convites: { [id: string]: number }; sala: SalaDada | null; }
interface SalaDada { id: string; nome: string; modo: string; codigo: string; em: number; }
interface Reservas { [userId: string]: number; }
interface SalaRegistro { id: string; nome: string; modo: string; codigo: string; dono: string; criadaEm: number; vence: number; reservas: Reservas; ocupadasCidade: number; }

function agora(): number { return Date.now(); }

// ------------------------------------------------------------ avatar da conta

function lerAvatar(nk: nkruntime.Nakama, userId: string): AvatarConta | null {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_AVATAR, userId: userId }]);
    return r.length ? (copia(r[0].value) as AvatarConta) : null;
}

/** Peças da ficha (equippedAssetIds). Ficha que não é JSON de objeto: erro. */
function pecasDaFicha(ficha: string): string[] {
    let o: any;
    try { o = JSON.parse(ficha); } catch (e) { throw erro("ficha do avatar inválida", ERR_ARG); }
    if (o === null || typeof o !== "object" || Array.isArray(o)) throw erro("ficha do avatar inválida", ERR_ARG);
    const ids = o.equippedAssetIds;
    if (ids === undefined) return [];
    if (!Array.isArray(ids)) throw erro("ficha do avatar inválida", ERR_ARG);
    const lista: string[] = [];
    for (const v of ids) if (typeof v === "string" && v) lista.push(v);
    return lista;
}

/** Peça paga do catálogo (Reelo Wear etc.)? Peça fora do catálogo ou de preço 0 é grátis. */
function pecaPaga(nk: nkruntime.Nakama, id: string): boolean {
    const it = catalogo(nk)[id];
    return !!it && !it.gratis && (it.coins > 0 || it.rubis > 0);
}

/**
 * Salva o avatar da conta. Peça paga só se está na bag ou já estava no avatar salvo; 13/12/2026 (CQ da T3, coordenador): vale também
 * na primeira gravação (conta sem avatar), para nenhum personagem de outro save subir com peça que a conta não comprou. Nunca cobra nada.
 */
const rpcAvatarSalvar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    garantirConta(nk, logger, userId);
    const ficha = texto(p.ficha, "ficha", 60000);
    const novas = pecasDaFicha(ficha);
    const antes = lerAvatar(nk, userId);
    const tinha = antes ? pecasDaFicha(antes.ficha) : [];
    const inv = lerInventario(nk, userId).inv;
    for (const id of novas)
        if (pecaPaga(nk, id) && !temItem(inv, id) && tinha.indexOf(id) < 0)
            throw erro("a peça " + id + " precisa ser comprada na loja antes", ERR_PROIBIDO);
    const av: AvatarConta = { ficha: ficha, em: agora() };
    nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_AVATAR, userId: userId, value: av, permissionRead: 1, permissionWrite: 0 }]);
    return ok({ avatar: av, primeira: !antes });
};

// ------------------------------------------------------------ presença

function lerPresencas(nk: nkruntime.Nakama, ids: string[]): { [id: string]: Presenca } {
    const res: { [id: string]: Presenca } = {};
    if (!ids.length) return res;
    const r = nk.storageRead(ids.map(function (id) { return { collection: COL_LOBBY, key: "presenca", userId: id }; }));
    for (const o of r) res[o.userId as string] = o.value as Presenca;
    return res;
}

function estaOnline(p: Presenca | undefined): boolean {
    return !!p && agora() - p.visto < LOBBY.onlineSegundos * 1000;
}

/** O lobby e o jogo batem a presença ({onde: "lobby"|"mundo"}). No mundo também renova a reserva da sala. */
const rpcLobbyPresenca: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const onde = p.onde === "mundo" ? "mundo" : "lobby";
    const minha = lerMinhaSala(nk, userId);
    // Presença visual do grupo ou dos convidados por código. Não decide combate nem recompensa.
    if (p.posicao !== undefined) {
        if (onde !== "mundo" || !minha || p.salaId !== minha.id || minha.modo === "treino")
            throw erro("reserva incompatível", ERR_CONDICAO);
        const t = agora();
        const s = lerSala(nk, minha.id).s;
        if (!s || !(s.reservas[userId] > t) || (s.vence && s.vence <= t))
            throw erro("reserva vencida", ERR_CONDICAO);
        const pos = p.posicao;
        if (!Array.isArray(pos) || pos.length !== 4 || pos.some(function (v) {
            return typeof v !== "number" || !isFinite(v) || Math.abs(v) > 100000;
        })) throw erro("posição inválida", ERR_ARG);
        const faixa = lerPerfil(nk, userId).faixa;
        const participantes = s.modo === "privada" ? Object.keys(s.reservas) : grupoDe(nk, userId).g.membros;
        const colegas = participantes.filter(function (id) {
            return id !== userId && s.reservas[id] > t;
        });
        const anterior = nk.storageRead([{collection: COL_LOBBY, key: "posicao", userId: userId}])[0];
        if (!anterior || t - anterior.value.em >= 200) {
            nk.storageWrite([{collection: COL_LOBBY, key: "posicao", userId: userId,
                value: {sala: s.id, reserva: minha.em, em: t, pos: pos},
                permissionRead: 0, permissionWrite: 0}]);
        }
        const outros: {id: string; pos: number[]; ficha: string; versao: number}[] = [];
        if (colegas.length) {
            const rows = nk.storageRead(colegas.map(function (id) {
                return {collection: COL_LOBBY, key: "posicao", userId: id};
            }));
            for (const row of rows) {
                const id = row.userId as string;
                const r = row.value;
                if (r.sala !== s.id || t - r.em > 3000) continue;
                const reserva = lerMinhaSala(nk, id);
                if (!reserva || reserva.id !== s.id || reserva.em !== r.reserva ||
                    lerPerfil(nk, id).faixa !== faixa) continue;
                const av = lerAvatar(nk, id);
                if (av && av.ficha) outros.push({id: id, pos: r.pos, versao: av.em,
                    ficha: p.versoes && p.versoes[id] === av.em ? "" : av.ficha});
                if (outros.length === LOBBY.grupoMax - 1) break;
            }
        }
        return ok({salaId: s.id, outros: outros});
    }
    const pr: Presenca = { visto: agora(), onde: onde, sala: onde === "mundo" && minha ? minha.id : "" };
    nk.storageWrite([{ collection: COL_LOBBY, key: "presenca", userId: userId, value: pr, permissionRead: 1, permissionWrite: 0 }]);
    if (onde === "mundo" && minha) renovarReserva(nk, minha.id, userId);
    return ok({ visto: pr.visto });
};

// ------------------------------------------------------------ amigos (pelo apelido)

function apelidoDe(u: nkruntime.User | undefined): string {
    return u ? (u.displayName || u.username || "") : "";
}

/** username interno do Nakama (o friendsAdd/friendsDelete exige). */
function nomeUsuario(nk: nkruntime.Nakama, userId: string): string {
    const u = nk.usersGetId([userId]);
    return u.length ? (u[0].username || "") : "";
}

function apelidos(nk: nkruntime.Nakama, ids: string[]): { [id: string]: string } {
    const r: { [id: string]: string } = {};
    if (!ids.length) return r;
    for (const u of nk.usersGetId(ids)) r[u.userId as string] = apelidoDe(u);
    return r;
}

/** Amigos (aceitos), pedidos enviados e recebidos, com presença e avatar dos aceitos. */
const rpcAmigosLista: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const lista = nk.friendsList(userId, 100).friends || [];
    const aceitos: string[] = [];
    for (const f of lista) if (f.state === 0 && f.user) aceitos.push(f.user.userId as string);
    const pres = lerPresencas(nk, aceitos);
    const amigos: any[] = [], enviados: any[] = [], recebidos: any[] = [];
    for (const f of lista) {
        if (!f.user) continue;
        const id = f.user.userId as string;
        const item: { [k: string]: any } = { id: id, apelido: apelidoDe(f.user) };
        if (f.state === 0) {
            const pr = pres[id];
            item.online = estaOnline(pr);
            item.onde = item.online ? pr.onde : "";
            const av = lerAvatar(nk, id);
            item.ficha = av ? av.ficha : "";
            amigos.push(item);
        } else if (f.state === 1) enviados.push(item);
        else if (f.state === 2) recebidos.push(item);
    }
    amigos.sort(function (a, b) { return (b.online ? 1 : 0) - (a.online ? 1 : 0) || (a.apelido < b.apelido ? -1 : 1); });
    return ok({ amigos: amigos, enviados: enviados, recebidos: recebidos });
};

/** Pedido de amizade pelo apelido (exato, sem diferença de maiúsculas). Apelido de mais de uma conta: recusa. */
const rpcAmigosPedir: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const apelido = texto(p.apelido, "apelido", 40).replace(/^\s+|\s+$/g, "");
    if (apelido.length < 3) throw erro("digite o apelido do seu amigo", ERR_ARG);
    const linhas = nk.sqlQuery("SELECT id::text AS id FROM users WHERE lower(display_name) = lower($1) LIMIT 3", [apelido]);
    if (!linhas.length) throw erro("nenhum jogador com esse apelido", ERR_NAO_ACHOU);
    if (linhas.length > 1) throw erro("mais de um jogador com esse apelido; peça para ele te adicionar", ERR_CONDICAO);
    const outro = String(linhas[0].id);
    if (outro === userId) throw erro("esse apelido é o seu", ERR_ARG);
    nk.friendsAdd(userId, nomeUsuario(nk, userId), [outro], [], {});
    return ok({ id: outro, apelido: apelidos(nk, [outro])[outro] || apelido });
};

/** Aceitar (vira amizade dos dois lados) ou recusar um pedido recebido. */
const rpcAmigosResponder: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const id = texto(p.id, "id", 64);
    const lista = nk.friendsList(userId, 100, 2).friends || [];
    let achou = false;
    for (const f of lista) if (f.user && f.user.userId === id) achou = true;
    if (!achou) throw erro("pedido de amizade não encontrado", ERR_NAO_ACHOU);
    if (p.aceitar === true) nk.friendsAdd(userId, nomeUsuario(nk, userId), [id], [], {});
    else nk.friendsDelete(userId, nomeUsuario(nk, userId), [id], []);
    return ok({ aceito: p.aceitar === true });
};

function saoAmigos(nk: nkruntime.Nakama, userId: string, outro: string): boolean {
    const lista = nk.friendsList(userId, 100, 0).friends || [];
    for (const f of lista) if (f.user && f.user.userId === outro) return true;
    return false;
}

// ------------------------------------------------------------ grupo

function lerDonoDoGrupo(nk: nkruntime.Nakama, userId: string): string {
    const r = nk.storageRead([{ collection: COL_LOBBY, key: "meu_grupo", userId: userId }]);
    return r.length && r[0].value && typeof r[0].value.dono === "string" && r[0].value.dono ? r[0].value.dono : userId;
}

function lerGrupo(nk: nkruntime.Nakama, dono: string): { g: Grupo, versao: string } {
    const r = nk.storageRead([{ collection: COL_LOBBY, key: "grupo", userId: dono }]);
    const g: Grupo = r.length ? (copia(r[0].value) as Grupo) : { dono: dono, membros: [dono], convites: {}, sala: null };
    // convites vencidos saem sozinhos
    const t = agora();
    for (const id of Object.keys(g.convites)) if (g.convites[id] <= t) delete g.convites[id];
    if (g.membros.indexOf(dono) < 0) g.membros.unshift(dono);
    return { g: g, versao: r.length ? r[0].version : "*" };
}

/** O grupo de quem pediu (o dele ou aquele em que ele está). Membro que não está mais na lista do dono volta a ser dono de si. */
function grupoDe(nk: nkruntime.Nakama, userId: string): { g: Grupo, versao: string } {
    const dono = lerDonoDoGrupo(nk, userId);
    if (dono !== userId) {
        const x = lerGrupo(nk, dono);
        if (x.g.membros.indexOf(userId) >= 0) return x;
        gravarMeuGrupo(nk, userId, "");
    }
    return lerGrupo(nk, userId);
}

function gravacaoGrupo(g: Grupo, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_LOBBY, key: "grupo", userId: g.dono, value: g, version: versao, permissionRead: 1, permissionWrite: 0 };
}

function gravarMeuGrupo(nk: nkruntime.Nakama, userId: string, dono: string): void {
    if (!dono) nk.storageDelete([{ collection: COL_LOBBY, key: "meu_grupo", userId: userId }]);
    else nk.storageWrite([{ collection: COL_LOBBY, key: "meu_grupo", userId: userId, value: { dono: dono }, permissionRead: 1, permissionWrite: 0 }]);
}

/** Convites que este jogador recebeu e ainda valem: {dono: vence}. */
function convitesRecebidos(nk: nkruntime.Nakama, userId: string): { [dono: string]: number } {
    const r = nk.storageRead([{ collection: COL_LOBBY, key: "convites", userId: userId }]);
    const c: { [dono: string]: number } = r.length ? copia(r[0].value) : {};
    const t = agora();
    for (const d of Object.keys(c)) if (c[d] <= t) delete c[d];
    return c;
}

function gravarConvitesRecebidos(nk: nkruntime.Nakama, userId: string, c: { [dono: string]: number }): void {
    nk.storageWrite([{ collection: COL_LOBBY, key: "convites", userId: userId, value: c, permissionRead: 1, permissionWrite: 0 }]);
}

function resumoGrupo(nk: nkruntime.Nakama, userId: string, g: Grupo): { [k: string]: any } {
    const pend = Object.keys(g.convites);
    const recebidos = convitesRecebidos(nk, userId);
    const donosRec = Object.keys(recebidos);
    const nomes = apelidos(nk, g.membros.concat(pend).concat(donosRec));
    const pres = lerPresencas(nk, g.membros);
    const membros = g.membros.map(function (id) {
        const av = lerAvatar(nk, id);
        return { id: id, apelido: nomes[id] || "", online: id === userId || estaOnline(pres[id]), dono: id === g.dono, ficha: av ? av.ficha : "" };
    });
    return {
        dono: g.dono, eu: userId, limite: LOBBY.grupoMax, membros: membros,
        pendentes: pend.map(function (id) { return { id: id, apelido: nomes[id] || "", vence: g.convites[id] }; }),
        recebidos: donosRec.map(function (d) { return { dono: d, apelido: nomes[d] || "", vence: recebidos[d] }; }),
        sala: g.sala, agora: agora(),
    };
}

const rpcGrupoEstado: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    return ok(resumoGrupo(nk, userId, grupoDe(nk, userId).g));
};

/** Convidar um amigo online para o grupo (só o dono convida; sem duplicata; cheio = membros + pendentes chegou ao limite). */
const rpcGrupoConvidar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const amigo = texto(p.amigo, "amigo", 64);
    if (amigo === userId) throw erro("você já está no grupo", ERR_ARG);
    const { g, versao } = grupoDe(nk, userId);
    if (g.dono !== userId) throw erro("só quem montou o grupo convida", ERR_PROIBIDO);
    if (!saoAmigos(nk, userId, amigo)) throw erro("só dá para convidar amigos", ERR_PROIBIDO);
    if (g.membros.indexOf(amigo) >= 0) throw erro("esse amigo já está no grupo", ERR_JA_EXISTE);
    if (g.convites[amigo]) return ok(resumoGrupo(nk, userId, g));   // já pendente: não manda outro
    if (g.membros.length + Object.keys(g.convites).length >= LOBBY.grupoMax)
        throw erro("Grupo cheio. Libere uma vaga antes de fazer outro convite.", ERR_CONDICAO);
    if (!estaOnline(lerPresencas(nk, [amigo])[amigo])) throw erro("esse amigo não está online", ERR_CONDICAO);
    const donoDele = lerDonoDoGrupo(nk, amigo);
    if (donoDele !== amigo || lerGrupo(nk, amigo).g.membros.length > 1) throw erro("esse amigo já está em outro grupo", ERR_CONDICAO);
    const vence = agora() + LOBBY.conviteSegundos * 1000;
    g.convites[amigo] = vence;
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    const rec = convitesRecebidos(nk, amigo);
    rec[userId] = vence;
    gravarConvitesRecebidos(nk, amigo, rec);
    return ok(resumoGrupo(nk, userId, g));
};

/** Quem recebeu responde. Aceite entra no grupo (se ainda couber); recusa só libera. */
const rpcGrupoResponder: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const dono = texto(p.dono, "dono", 64);
    const rec = convitesRecebidos(nk, userId);
    if (!rec[dono]) throw erro("o convite venceu ou foi cancelado", ERR_NAO_ACHOU);
    delete rec[dono];
    gravarConvitesRecebidos(nk, userId, rec);
    const { g, versao } = lerGrupo(nk, dono);
    const tinha = !!g.convites[userId];
    delete g.convites[userId];
    if (p.aceitar !== true || !tinha) {
        nk.storageWrite([gravacaoGrupo(g, versao)]);
        if (p.aceitar === true) throw erro("o convite venceu ou foi cancelado", ERR_NAO_ACHOU);
        return ok(resumoGrupo(nk, userId, grupoDe(nk, userId).g));
    }
    const meu = grupoDe(nk, userId).g;
    if (meu.membros.length > 1) throw erro("saia do seu grupo antes de entrar em outro", ERR_CONDICAO);
    if (g.membros.length >= LOBBY.grupoMax) throw erro("o grupo já está cheio", ERR_CONDICAO);
    g.membros.push(userId);
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    gravarMeuGrupo(nk, userId, dono);
    return ok(resumoGrupo(nk, userId, g));
};

/** Dono cancela um convite pendente. */
const rpcGrupoCancelar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const amigo = texto(lerPedido(payload).amigo, "amigo", 64);
    const { g, versao } = grupoDe(nk, userId);
    if (g.dono !== userId) throw erro("só quem montou o grupo cancela convites", ERR_PROIBIDO);
    if (g.convites[amigo]) {
        delete g.convites[amigo];
        nk.storageWrite([gravacaoGrupo(g, versao)]);
        const rec = convitesRecebidos(nk, amigo);
        if (rec[userId]) { delete rec[userId]; gravarConvitesRecebidos(nk, amigo, rec); }
    }
    return ok(resumoGrupo(nk, userId, g));
};

/** Dono tira alguém do grupo. */
const rpcGrupoRemover: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const membro = texto(lerPedido(payload).membro, "membro", 64);
    const { g, versao } = grupoDe(nk, userId);
    if (g.dono !== userId) throw erro("só quem montou o grupo remove", ERR_PROIBIDO);
    if (membro === userId) throw erro("use sair do grupo", ERR_ARG);
    const i = g.membros.indexOf(membro);
    if (i < 0) throw erro("essa pessoa não está no grupo", ERR_NAO_ACHOU);
    g.membros.splice(i, 1);
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    gravarMeuGrupo(nk, membro, "");
    return ok(resumoGrupo(nk, userId, g));
};

/** Sair do grupo. O dono saindo desfaz o grupo (todos ficam livres; convites pendentes caem). */
const rpcGrupoSair: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const { g, versao } = grupoDe(nk, userId);
    if (g.dono === userId) {
        for (const m of g.membros) if (m !== userId) gravarMeuGrupo(nk, m, "");
        for (const a of Object.keys(g.convites)) {
            const rec = convitesRecebidos(nk, a);
            if (rec[userId]) { delete rec[userId]; gravarConvitesRecebidos(nk, a, rec); }
        }
        const vazio: Grupo = { dono: userId, membros: [userId], convites: {}, sala: null };
        nk.storageWrite([gravacaoGrupo(vazio, versao)]);
        return ok(resumoGrupo(nk, userId, vazio));
    }
    g.membros.splice(g.membros.indexOf(userId), 1);
    nk.storageWrite([gravacaoGrupo(g, versao)]);
    gravarMeuGrupo(nk, userId, "");
    return ok(resumoGrupo(nk, userId, lerGrupo(nk, userId).g));
};

// ------------------------------------------------------------ salas

function lerSala(nk: nkruntime.Nakama, id: string): { s: SalaRegistro | null, versao: string } {
    const r = nk.storageRead([{ collection: COL_LOBBY, key: "sala:" + id, userId: SISTEMA }]);
    return r.length ? { s: copia(r[0].value) as SalaRegistro, versao: r[0].version } : { s: null, versao: "*" };
}

function gravacaoSala(s: SalaRegistro, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_LOBBY, key: "sala:" + s.id, userId: SISTEMA, value: s, version: versao, permissionRead: 0, permissionWrite: 0 };
}

function limparReservas(s: SalaRegistro): void {
    const t = agora();
    for (const u of Object.keys(s.reservas)) if (s.reservas[u] <= t) delete s.reservas[u];
}

/** Ocupação = maior entre as reservas vivas e o que o servidor da cidade informou. */
function ocupadas(s: SalaRegistro): number {
    return Math.max(Object.keys(s.reservas).length, s.ocupadasCidade || 0);
}

function lerMinhaSala(nk: nkruntime.Nakama, userId: string): SalaDada | null {
    const r = nk.storageRead([{ collection: COL_LOBBY, key: "minha_sala", userId: userId }]);
    return r.length ? (r[0].value as SalaDada) : null;
}

function renovarReserva(nk: nkruntime.Nakama, salaId: string, userId: string): void {
    const { s, versao } = lerSala(nk, salaId);
    if (!s || !(s.reservas[userId] > agora()) || (s.vence && s.vence <= agora())) return;
    limparReservas(s);
    s.reservas[userId] = agora() + LOBBY.reservaSegundos * 1000;
    try { nk.storageWrite([gravacaoSala(s, versao)]); } catch (e) { /* outro pedido gravou antes: a próxima batida renova */ }
}

/** Tira o jogador da reserva da sala em que estava (voltou ao lobby ou vai para outra). */
function soltarSala(nk: nkruntime.Nakama, userId: string): void {
    const minha = lerMinhaSala(nk, userId);
    if (!minha) return;
    for (let i = 0; i < 3; i++) {
        const { s, versao } = lerSala(nk, minha.id);
        if (!s || !s.reservas[userId]) break;
        delete s.reservas[userId];
        try { nk.storageWrite([gravacaoSala(s, versao)]); break; } catch (e) { /* tenta de novo com a versão nova */ }
    }
    nk.storageDelete([{ collection: COL_LOBBY, key: "minha_sala", userId: userId }]);
}

function nomePublica(n: number): string { return "Pública " + (n < 10 ? "0" + n : String(n)); }
function idPublica(n: number): string { return "publica:" + (n < 10 ? "0" + n : String(n)); }

/** Reserva as vagas de todos numa gravação só (com a versão lida). Devolve null se não couber ou se outro pedido gravou antes. */
function reservar(nk: nkruntime.Nakama, s: SalaRegistro, versao: string, quem: string[], maximo: number): SalaRegistro | null {
    limparReservas(s);
    let novos = 0;
    for (const u of quem) if (!s.reservas[u]) novos++;
    if (ocupadas(s) + novos > maximo) return null;
    const vence = agora() + LOBBY.reservaSegundos * 1000;
    for (const u of quem) s.reservas[u] = vence;
    try { nk.storageWrite([gravacaoSala(s, versao)]); } catch (e) { return null; }
    return s;
}

function darSala(nk: nkruntime.Nakama, quem: string[], s: SalaRegistro): SalaDada {
    const d: SalaDada = { id: s.id, nome: s.nome, modo: s.modo, codigo: s.codigo, em: agora() };
    nk.storageWrite(quem.map(function (u) {
        return { collection: COL_LOBBY, key: "minha_sala", userId: u, value: d, permissionRead: 1, permissionWrite: 0 } as nkruntime.StorageWriteRequest;
    }));
    return d;
}

function codigoNovo(nk: nkruntime.Nakama): string {
    for (let i = 0; i < 20; i++) {
        const hex = nk.uuidv4().replace(/-/g, "");
        const c = "PV" + String(parseInt(hex.slice(0, 8), 16) % 10000 + 10000).slice(1);
        if (!lerSala(nk, "privada:" + c).s) return c;
    }
    throw erro("não deu para criar a sala agora, tente de novo", ERR_INTERNO);
}

/** Resposta guardada de um pedidoId (repetir o pedido devolve o mesmo, sem nova entrada). */
function respostaGuardada(nk: nkruntime.Nakama, userId: string, pedidoId: string): any {
    const r = nk.storageRead([{ collection: COL_LOBBY, key: chaveSegura(nk, "sala_pedido:" + pedidoId), userId: userId }]);
    return r.length ? r[0].value : null;
}

function guardarResposta(nk: nkruntime.Nakama, userId: string, pedidoId: string, resp: any): void {
    nk.storageWrite([{ collection: COL_LOBBY, key: chaveSegura(nk, "sala_pedido:" + pedidoId), userId: userId, value: resp, permissionRead: 0, permissionWrite: 0 }]);
}

/**
 * Entrar no mundo. {modo: "casual"|"privada"|"treino", codigo?, pedidoId}.
 * Casual: o grupo inteiro na mesma sala pública (se o grupo já recebeu uma sala, a mesma). Privada: sem código cria uma para o grupo;
 * com código entra se valer. Treino: só quem pediu; o grupo continua.
 */
const rpcSalaEntrar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const perfil = garantirConta(nk, logger, userId);
    const b = bloqueioDeEntrada(perfil);
    if (b) throw erro(b, ERR_CONDICAO);
    const modo = p.modo === "privada" ? "privada" : p.modo === "treino" ? "treino" : p.modo === "casual" ? "casual" : "";
    if (!modo) throw erro("modo inválido", ERR_ARG);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const guardada = respostaGuardada(nk, userId, pedidoId);
    if (guardada) return ok(guardada);

    const { g, versao } = grupoDe(nk, userId);
    let resp: { [k: string]: any };
    if (modo === "treino") {
        soltarSala(nk, userId);
        const s: SalaRegistro = { id: "treino:" + userId, nome: "Treino individual", modo: "treino", codigo: "", dono: userId,
            criadaEm: agora(), vence: 0, reservas: {}, ocupadasCidade: 0 };
        if (!reservar(nk, s, lerSala(nk, s.id).versao, [userId], 1))
            throw erro("não foi possível reservar o treino, tente novamente", 14 as nkruntime.Codes);
        const d = darSala(nk, [userId], s);
        resp = { sala: d, membros: [apelidos(nk, [userId])[userId] || ""] };
    } else if (modo === "casual") {
        const quem = g.membros.slice();
        const ids: string[] = [];
        for (let n = 1; n <= LOBBY.salasPublicas; n++) ids.push(idPublica(n));
        const cidades = instancias(nk, ids);
        // Sem nenhuma cidade registrada, mantém o lobby lógico (inclusive nos testes sem FishNet).
        const vinculadas = Object.keys(cidades).length > 0;
        if (vinculadas && quem.some(function (u) { return u !== userId && lerPerfil(nk, u).faixa !== perfil.faixa; }))
            throw erro("o grupo precisa estar na mesma faixa para entrar na cidade", ERR_CONDICAO);
        const disponiveis = ids.filter(function (id) {
            const c = cidades[id];
            return !vinculadas || (c && cidadeAtiva(c) && c.faixa === perfil.faixa);
        });
        if (!disponiveis.length) throw erro("nenhuma cidade pública disponível nesta faixa", 14 as nkruntime.Codes);
        // o grupo já recebeu uma sala pública viva: o resto do grupo vai para a mesma
        if (g.sala && g.sala.modo === "casual") {
            const x = lerSala(nk, g.sala.id);
            const atual = x.s;
            const viva = atual && quem.some(function (u) { return atual.reservas[u] > agora(); });
            const disponivel = disponiveis.indexOf(g.sala.id) >= 0;
            if (atual && vinculadas && disponivel) atual.ocupadasCidade = cidades[g.sala.id].jogadores;
            if (atual && disponivel && (viva || !vinculadas) && reservar(nk, atual, x.versao, [userId], CONFIG.salaMaxJogadores)) {
                const d = darSala(nk, [userId], atual);
                resp = { sala: d, membros: quem.map(function (u) { return apelidos(nk, quem)[u] || ""; }) };
                if (vinculadas) resp.cidade = cidades[atual.id].id;
                if (vinculadas && ctx.env && ctx.env["URL_SIMULACAO"]) resp.sala.protocoloVoo = "comandos-v1";
                guardarResposta(nk, userId, pedidoId, resp);
                return ok(resp);
            }
            if (vinculadas && viva) throw erro("a cidade do grupo não está disponível agora", 14 as nkruntime.Codes);
        }
        for (const u of quem) soltarSala(nk, u);
        let achada: SalaRegistro | null = null;
        // enche a sala mais cheia que ainda cabe o grupo inteiro (como o cidade_entrar); sem vaga para todos juntos, ninguém entra
        const candidatas: { s: SalaRegistro, versao: string }[] = [];
        for (const id of disponiveis) {
            const n = Number(id.slice("publica:".length));
            const x = lerSala(nk, id);
            const s = x.s || { id: id, nome: nomePublica(n), modo: "casual", codigo: "", dono: "", criadaEm: agora(), vence: 0, reservas: {}, ocupadasCidade: 0 };
            if (vinculadas) s.ocupadasCidade = cidades[id].jogadores;
            limparReservas(s);
            candidatas.push({ s: s, versao: x.versao });
        }
        candidatas.sort(function (a, b) { return ocupadas(b.s) - ocupadas(a.s); });
        for (const c of candidatas) {
            if (ocupadas(c.s) + quem.length > CONFIG.salaMaxJogadores) continue;
            achada = reservar(nk, c.s, c.versao, quem, CONFIG.salaMaxJogadores);
            if (achada) break;
        }
        if (!achada) throw erro("Nenhuma sala pública tem vaga para o grupo inteiro agora. Tente de novo em instantes.", 14 as nkruntime.Codes);
        const d = darSala(nk, quem, achada);
        g.sala = d;
        nk.storageWrite([gravacaoGrupo(g, versao)]);
        const nomes = apelidos(nk, quem);
        resp = { sala: d, membros: quem.map(function (u) { return nomes[u] || ""; }) };
        if (vinculadas) resp.cidade = cidades[achada.id].id;
        if (vinculadas && ctx.env && ctx.env["URL_SIMULACAO"]) resp.sala.protocoloVoo = "comandos-v1";
    } else {
        const codigo = typeof p.codigo === "string" ? p.codigo.replace(/\s+/g, "").toUpperCase() : "";
        if (codigo) {
            if (!/^PV\d{4}$/.test(codigo)) throw erro("Código inválido.", ERR_NAO_ACHOU);
            const x = lerSala(nk, "privada:" + codigo);
            if (!x.s || x.s.vence <= agora()) throw erro("Código inválido ou vencido.", ERR_NAO_ACHOU);
            const cidade = instancias(nk, [x.s.id])[x.s.id];
            if (cidade) {
                if (cidade.faixa !== perfil.faixa) throw erro("sala indisponível nesta faixa", ERR_CONDICAO);
                if (!cidadeAtiva(cidade)) throw erro("cidade indisponível", 14 as nkruntime.Codes);
                x.s.ocupadasCidade = cidade.jogadores;
                if (cidade.jogadores >= CONFIG.jogadoresPorCidade) throw erro("A sala está cheia.", ERR_CONDICAO);
            }
            soltarSala(nk, userId);
            const s = reservar(nk, x.s, x.versao, [userId], CONFIG.salaMaxJogadores);
            if (!s) throw erro("A sala está cheia.", ERR_CONDICAO);
            const d = darSala(nk, [userId], s);
            resp = { sala: d, membros: [apelidos(nk, [userId])[userId] || ""] };
        } else {
            const quem = g.membros.slice();
            for (const u of quem) soltarSala(nk, u);
            const c = codigoNovo(nk);
            const s: SalaRegistro = { id: "privada:" + c, nome: "Privada • " + c, modo: "privada", codigo: c, dono: userId,
                criadaEm: agora(), vence: agora() + LOBBY.privadaSegundos * 1000, reservas: {}, ocupadasCidade: 0 };
            const r = reservar(nk, s, "*", quem, CONFIG.salaMaxJogadores);
            if (!r) throw erro("não deu para criar a sala agora, tente de novo", ERR_INTERNO);
            const d = darSala(nk, quem, r);
            g.sala = d;
            nk.storageWrite([gravacaoGrupo(g, versao)]);
            const nomes = apelidos(nk, quem);
            resp = { sala: d, membros: quem.map(function (u) { return nomes[u] || ""; }) };
        }
    }
    guardarResposta(nk, userId, pedidoId, resp);
    return ok(resp);
};

/** Voltou ao lobby: solta a vaga. O grupo continua; a sala do grupo some quando ninguém do grupo está mais nela. */
const rpcSalaSair: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    soltarSala(nk, userId);
    const { g, versao } = grupoDe(nk, userId);
    if (g.sala) {
        const ainda = g.membros.filter(function (u) { const m = lerMinhaSala(nk, u); return !!m && m.id === g.sala!.id; });
        if (!ainda.length) { g.sala = null; nk.storageWrite([gravacaoGrupo(g, versao)]); }
    }
    return ok({});
};

/** Servidor da cidade (FishNet, quando existir) informa quantos jogadores estão de fato numa sala pública. */
const rpcServidorSalaStatus: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const n = inteiro(p.numero, "numero", 1, LOBBY.salasPublicas);
    const id = idPublica(n);
    const x = lerSala(nk, id);
    const s = x.s || { id: id, nome: nomePublica(n), modo: "casual", codigo: "", dono: "", criadaEm: agora(), vence: 0, reservas: {}, ocupadasCidade: 0 };
    s.ocupadasCidade = inteiro(p.jogadores, "jogadores", 0, 1000);
    nk.storageWrite([gravacaoSala(s, x.versao)]);
    return ok({ sala: id, ocupadas: ocupadas(s) });
};
