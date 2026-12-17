// Moderação (Eduardo, 01/12/2026, decisão 7), pela minuta dos Termos (PipaVerso_Termos_e_Privacidade_Advogado.html, seção 11):
// "Quem descumprir estes Termos pode receber aviso, silêncio no chat, suspensão ou banimento, conforme a gravidade. Em caso de
// banimento por trapaça ou fraude, os itens, Coins e Rubis da conta são perdidos."
//
// Só o deploy/moderar.sh chama (http_key + SEGREDO_SITE, como o admin_beta). Tudo vai para o histórico da conta (quem, quando,
// motivo). O jogador vê os avisos e os prazos no conta_estado (campo "moderacao").
//   avisar     {motivo}                 aviso que aparece no jogo
//   silenciar  {motivo, horas}          não manda mensagem no chat até a hora (horas 0 = tira o silêncio)
//   suspender  {motivo, dias}           não entra no jogo, no launcher nem no chat até a data; derruba as sessões (dias 0 = tira)
//   banir      {motivo, tipo}           bloqueia o login (ban do próprio Nakama) e derruba as sessões. tipo "trapaca" ou "fraude":
//                                       zera Coins e Rubis, apaga itens, equipamento e compras das lojas (Termos, seção 11);
//                                       tipo "conduta": só bloqueia. O que foi tirado fica guardado no histórico.
//   desbanir   {motivo, restaurar?}     só para engano: libera o login; restaurar: true devolve o que o banimento tirou
//   historico  {}                       o histórico da conta e a situação de agora
//   oficial    {motivo, ligar}          marca de conta oficial (decisão 3: no futuro, a conta do Digo usa os apelidos reservados)
// Conta: {email} ou {userId}. Todas (menos historico) exigem {quem} (quem está moderando) e {motivo}.

const COL_MODERACAO = "moderacao";              // da conta, chave "estado": avisos, silêncio, suspensão, banimento (só o servidor lê)
const COL_MOD_HISTORICO = "moderacao_historico"; // da conta, uma chave por ação (só o servidor lê)
const MOD_TIPOS_BAN = ["trapaca", "fraude", "conduta"];
const MOD_MAX_HORAS = 24 * 30, MOD_MAX_DIAS = 365;

interface AvisoModeracao { id: string; motivo: string; quando: number; lido?: boolean; }
interface EstadoModeracao { avisos: AvisoModeracao[]; silenciadoAte: number; suspensoAte: number; motivoSuspensao?: string; banido?: boolean; banidoEm?: number; }

function lerModeracao(nk: nkruntime.Nakama, userId: string): { m: EstadoModeracao, versao: string } {
    const r = nk.storageRead([{ collection: COL_MODERACAO, key: "estado", userId: userId }]);
    const m = r.length ? copia(r[0].value) as EstadoModeracao : { avisos: [], silenciadoAte: 0, suspensoAte: 0 };
    m.avisos = m.avisos || [];
    return { m: m, versao: r.length ? r[0].version : "*" };
}

function gravacaoModeracao(userId: string, m: EstadoModeracao, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_MODERACAO, key: "estado", userId: userId, value: m, version: versao, permissionRead: 0, permissionWrite: 0 };
}

/** Data e hora de Brasília para as mensagens ao jogador ("05/12/2026 às 14:30"). */
function dataBrasilia(ms: number): string {
    const d = new Date(ms + CONFIG.fusoMinutos * 60000);
    const z = function (n: number): string { return (n < 10 ? "0" : "") + n; };
    return z(d.getUTCDate()) + "/" + z(d.getUTCMonth() + 1) + "/" + d.getUTCFullYear() + " às " + z(d.getUTCHours()) + ":" + z(d.getUTCMinutes());
}

/** Parte da trava geral (travaBeta): conta suspensa ou banida não usa nada do jogo. */
function travaModeracao(ctx: nkruntime.Context, nk: nkruntime.Nakama, m: EstadoModeracao | null): void {
    if (!m) return;
    if (m.banido) throw falha("conta_banida", "Esta conta foi banida por descumprir os Termos de Uso. Para recorrer, escreva para o suporte.", 403);
    if (m.suspensoAte && m.suspensoAte > agoraMs(ctx, nk))
        throw falha("conta_suspensa", "Sua conta está suspensa até " + dataBrasilia(m.suspensoAte) + " (horário de Brasília)." + (m.motivoSuspensao ? " Motivo: " + m.motivoSuspensao : ""), 403);
}

/** O que o jogo mostra (conta_estado.moderacao): avisos não lidos e os prazos que ainda valem. */
function resumoModeracao(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string): { [k: string]: any } {
    const m = lerModeracao(nk, userId).m;
    const agora = agoraMs(ctx, nk);
    return {
        avisos: m.avisos.filter(function (a) { return !a.lido; }).map(function (a) { return { id: a.id, motivo: a.motivo, quando: a.quando }; }),
        silenciadoAte: m.silenciadoAte > agora ? m.silenciadoAte : 0,
        suspensoAte: m.suspensoAte > agora ? m.suspensoAte : 0,
    };
}

/** Chat: silenciado não manda mensagem (lê normalmente). */
function conferirSilencio(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string): void {
    const m = lerModeracao(nk, userId).m;
    if (m.silenciadoAte > agoraMs(ctx, nk)) throw erro("Você está sem chat até " + dataBrasilia(m.silenciadoAte) + " (horário de Brasília), por decisão da moderação.", ERR_PROIBIDO);
}

/** Jogador viu os avisos (o jogo chama depois de mostrar). */
const rpcModeracaoAvisosLidos: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    for (let i = 0; i < 5; i++) {
        const { m, versao } = lerModeracao(nk, userId);
        if (!m.avisos.some(function (a) { return !a.lido; })) break;
        for (const a of m.avisos) a.lido = true;
        try { nk.storageWrite([gravacaoModeracao(userId, m, versao)]); break; } catch (e) { /* mudou junto: lê de novo */ }
    }
    return ok();
};

// ------------------------------------------------------------ admin (deploy/moderar.sh)

function contaAlvo(nk: nkruntime.Nakama, p: { [k: string]: any }): string {
    if (typeof p.userId === "string" && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(p.userId)) {
        if (nk.accountsGetId([p.userId]).length === 0) throw erro("nenhuma conta com este id", ERR_NAO_ACHOU);
        return p.userId;
    }
    if (typeof p.email === "string" && p.email) {
        const id = contaPorEmail(nk, p.email.replace(/^\s+|\s+$/g, "").toLowerCase());
        if (!id) throw erro("nenhuma conta com este e-mail", ERR_NAO_ACHOU);
        return id;
    }
    throw erro("informe a conta: email ou userId", ERR_ARG);
}

function historicoDe(nk: nkruntime.Nakama, userId: string): { [k: string]: any }[] {
    const lista: { [k: string]: any }[] = [];
    let cursor: string | undefined = undefined;
    for (let i = 0; i < 100; i++) {
        const r: nkruntime.StorageObjectList = nk.storageList(userId, COL_MOD_HISTORICO, 100, cursor);
        for (const o of r.objects || []) lista.push(o.value);
        if (!r.cursor) break;
        cursor = r.cursor;
    }
    lista.sort(function (a, b) { return a.quando - b.quando; });
    return lista;
}

/** O que um banimento por trapaça/fraude tira da conta, guardado no histórico para o desbanir por engano devolver. */
interface Confisco { coins: number; rubis: number; inventario: any; visual: any; lojas: { [chave: string]: any }; }

function chavesLojas(nk: nkruntime.Nakama): string[] {
    const d = dadosLojas(nk);
    return LOJAS_MANOBRAS.map(function (n) { return d[n].chave; });
}

/** Zera Coins e Rubis, apaga itens, equipamento e as compras das lojas (manobras, peças, visual). Tudo num movimento só. */
function confiscar(nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string, idMov: string): Confisco {
    const saldo = saldoDe(nk, userId);
    const leituras: nkruntime.StorageReadRequest[] = [{ collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId }, { collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId }];
    for (const k of chavesLojas(nk)) leituras.push({ collection: COL_JOGADOR, key: k, userId: userId });
    const r = nk.storageRead(leituras);
    const c: Confisco = { coins: saldo.coins, rubis: saldo.rubis, inventario: null, visual: null, lojas: {} };
    const apagar: nkruntime.StorageDeleteRequest[] = [];
    for (const o of r) {
        if (o.key === CHAVE_INVENTARIO) c.inventario = copia(o.value);
        else if (o.key === CHAVE_VISUAL) c.visual = copia(o.value);
        else { c.lojas[o.key] = copia(o.value); apagar.push({ collection: COL_JOGADOR, key: o.key, userId: userId }); }
    }
    const vazio: Inventario = { itens: [], equip: { itens: [], pipa: "", carretel: "", maiorNivel: 1, nivelBau: 1, proxUid: 1, skins: [], coresCarretel: [], corCarretel: "" }, semTroca: [] };
    movimentar(nk, logger, {
        userId: userId, id: idMov, coins: -saldo.coins, rubis: -saldo.rubis, motivo: "banimento: itens, Coins e Rubis perdidos (Termos, seção 11)",
        gravar: [
            { collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId, value: vazio, permissionRead: 1, permissionWrite: 0 },
            { collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: visualInicial(), permissionRead: 2, permissionWrite: 0 },
        ],
        apagar: apagar,
    });
    return c;
}

/** Devolve o que o banimento tirou (desbanir por engano, com restaurar: true). */
function devolverConfisco(nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string, c: Confisco, idMov: string): void {
    const gravar: nkruntime.StorageWriteRequest[] = [];
    if (c.inventario) gravar.push({ collection: COL_JOGADOR, key: CHAVE_INVENTARIO, userId: userId, value: c.inventario, permissionRead: 1, permissionWrite: 0 });
    if (c.visual) gravar.push({ collection: COL_JOGADOR, key: CHAVE_VISUAL, userId: userId, value: c.visual, permissionRead: 2, permissionWrite: 0 });
    for (const k in c.lojas) gravar.push({ collection: COL_JOGADOR, key: k, userId: userId, value: c.lojas[k], permissionRead: 1, permissionWrite: 0 });
    movimentar(nk, logger, { userId: userId, id: idMov, coins: c.coins, rubis: c.rubis, motivo: "desbanimento por engano: devolvido o que o banimento tirou", gravar: gravar });
}

const rpcAdminModerar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    const acao = p.acao;
    const acoes = ["avisar", "silenciar", "suspender", "banir", "desbanir", "historico", "oficial"];
    if (acoes.indexOf(acao) < 0) throw erro("acao: " + acoes.join(", "), ERR_ARG);
    const userId = contaAlvo(nk, p);
    if (acao === "historico") {
        const u = nk.accountGetId(userId);
        return ok({
            userId: userId, email: u.email || "", apelido: u.user.displayName || u.user.username, banidoNakama: !!(u as any).disableTime,
            oficial: lerPerfil(nk, userId).contaOficial === true, estado: lerModeracao(nk, userId).m, historico: historicoDe(nk, userId),
        });
    }
    const quem = texto(p.quem, "quem", 64);
    const motivo = texto(typeof p.motivo === "string" ? p.motivo.replace(/^\s+|\s+$/g, "") : p.motivo, "motivo", 300);
    const agora = agoraMs(ctx, nk);
    const idAcao = String(agora) + "_" + nk.uuidv4().substr(0, 8);
    const registro: { [k: string]: any } = { id: idAcao, acao: acao, motivo: motivo, quem: quem, quando: agora };
    const { m, versao } = lerModeracao(nk, userId);
    let derrubar = false;

    if (acao === "avisar") {
        m.avisos.push({ id: idAcao, motivo: motivo, quando: agora });
    } else if (acao === "silenciar") {
        const horas = inteiro(p.horas, "horas", 0, MOD_MAX_HORAS);
        m.silenciadoAte = horas ? agora + horas * 3600000 : 0;
        registro.horas = horas; registro.ate = m.silenciadoAte;
    } else if (acao === "suspender") {
        const dias = inteiro(p.dias, "dias", 0, MOD_MAX_DIAS);
        m.suspensoAte = dias ? agora + dias * 86400000 : 0;
        m.motivoSuspensao = dias ? motivo : "";
        registro.dias = dias; registro.ate = m.suspensoAte;
        derrubar = dias > 0;
    } else if (acao === "banir") {
        const tipo = typeof p.tipo === "string" ? p.tipo : "";
        if (MOD_TIPOS_BAN.indexOf(tipo) < 0) throw erro("tipo do banimento: " + MOD_TIPOS_BAN.join(", ") + " (trapaça e fraude perdem itens, Coins e Rubis)", ERR_ARG);
        if (m.banido) throw erro("a conta já está banida", ERR_JA_EXISTE);
        registro.tipo = tipo;
        if (tipo === "trapaca" || tipo === "fraude") registro.confisco = confiscar(nk, logger, userId, "banimento:" + idAcao);
        nk.usersBanId([userId]);
        m.banido = true; m.banidoEm = agora;
        derrubar = true;
    } else if (acao === "desbanir") {
        if (!m.banido) throw erro("a conta não está banida", ERR_CONDICAO);
        nk.usersUnbanId([userId]);
        m.banido = false; m.banidoEm = 0;
        if (p.restaurar === true) {
            const bans = historicoDe(nk, userId).filter(function (h) { return h.acao === "banir"; });
            const ultimo = bans.length ? bans[bans.length - 1] : null;
            if (ultimo && ultimo.confisco && !ultimo.devolvido) {
                devolverConfisco(nk, logger, userId, ultimo.confisco as Confisco, "desbanimento:" + ultimo.id);
                ultimo.devolvido = idAcao;
                nk.storageWrite([{ collection: COL_MOD_HISTORICO, key: ultimo.id, userId: userId, value: ultimo, permissionRead: 0, permissionWrite: 0 }]);
                registro.restaurado = { coins: ultimo.confisco.coins, rubis: ultimo.confisco.rubis, deBanimento: ultimo.id };
            } else registro.restaurado = null;
        }
    } else if (acao === "oficial") {
        const perfil = lerPerfil(nk, userId);
        perfil.contaOficial = p.ligar === true;
        gravarPerfil(nk, userId, perfil);
        registro.ligar = perfil.contaOficial;
    }
    nk.storageWrite([
        gravacaoModeracao(userId, m, versao),
        { collection: COL_MOD_HISTORICO, key: idAcao, userId: userId, value: registro, permissionRead: 0, permissionWrite: 0 },
    ]);
    if (derrubar) { try { nk.sessionLogout(userId); } catch (e) { logger.warn("moderar: não derrubou as sessões de %s: %s", userId, String(e)); } }
    logger.info("moderar: %s em %s por %s", acao, userId, quem);
    return ok({ userId: userId, registro: registro, estado: m });
};
