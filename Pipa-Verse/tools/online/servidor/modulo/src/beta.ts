// Beta fechado: cadastro pelo site, e-mail confirmado, código do beta, link do instalador, bilhete do launcher e a
// TRAVA GERAL (travaBeta, chamada por exigirJogador em util.ts: toda rota do jogo e o chat passam por ela).
// Contrato com o site e o launcher: tools/online/CONTRATO_BETA.md (nomes, formatos e erros).
//
// Erros destas rotas: o Nakama devolve o envelope dele {"code":N,"message":"..."} com o HTTP do código gRPC;
// aqui o "message" é sempre um JSON em texto {"erro":"<slug>","mensagem":"<texto para o jogador>"} e o HTTP é
// 400 (INVALID_ARGUMENT), 403 (PERMISSION_DENIED) ou 429 (RESOURCE_EXHAUSTED).

const COL_ACESSO = "beta_acesso";          // da conta, chave "estado": e-mail confirmado, beta, revogada (só o servidor lê)
const COL_APELIDOS = "beta_apelidos";      // do sistema: apelidos usados, mesmo depois que a conta for apagada
const COL_COD_EMAIL = "beta_email";        // da conta, chave "confirmar" | "senha": código de 6 números e limites de envio
const COL_TENTATIVAS = "beta_tentativas";  // da conta, chave "codigo": chutes errados de código do beta na última hora
const COL_CODIGOS = "beta_codigos";        // do sistema, chave = HMAC do código (o código em claro nunca é guardado)
const COL_BETA = "beta_config";            // do sistema, chave "estado": beta aberto/fechado e versão mínima do jogo
const COL_BILHETES = "beta_bilhetes";      // do sistema, chave = id da conta: o bilhete vivo do launcher (1 por conta)
const COL_TESTE = "teste";                 // só no teste local (TESTE_RELOGIO=1)

const BETA = {
    /** Idade mínima do beta se IDADE_MINIMA_BETA estiver vazia (decisão do Eduardo ainda pendente; recomendação: 18). */
    idadeMinimaPadrao: 18,
    senhaMin: 8,
    senhaMaxBytes: 72,            // limite do bcrypt que o Nakama usa
    codigoEmailMinutos: 30,
    tentativasEmail: 5,
    intervaloEnvioS: 60,          // reenviar: no máximo 1 por minuto...
    enviosPorDia: 5,              // ...e 5 por dia (o do cadastro conta)
    tentativasBetaHora: 5,
    bilheteS: 60,
    downloadS: 900,               // link do instalador: 15 min
    /** 31 letras e números, sem 0, O, 1, I e L. */
    alfabeto: "23456789ABCDEFGHJKMNPQRSTUVWXYZ",
};

interface Acesso extends AcessoApoiador {
    emailConfirmado?: boolean;
    emailConfirmadoEm?: number;
    beta?: boolean;
    betaEm?: number;
    codigo?: string;       // chave (HMAC) do código usado
    lote?: string;
    revogada?: boolean;    // conta tirada do beta pelo admin_beta: não ativa outro código
    revogadaEm?: number;
    cadastroEm?: number;
    aceiteEm?: number;     // aceite dos Termos e da Política no cadastro
}

interface AcessoApoiador { telefoneWhatsApp?: string; telefoneAtualizadoEm?: number; conviteWhatsapp?: boolean; conviteWhatsappEm?: number; }
interface CodigoBeta { lote: string; dica: string; criado: number; usadoPor?: string; usadoEm?: number; revogado?: boolean; revogadoEm?: number; }
interface ConfigBeta { aberto: boolean; versaoMinima: string; }

// ---------------------------------------------------------------- erros e pedidos

/** Erro no formato do contrato do beta. http: 400, 403 ou 429. */
function falha(slug: string, mensagem: string, http: number): nkruntime.Error {
    const codigo = http === 429 ? 8 : http === 403 ? 7 : 3;   // RESOURCE_EXHAUSTED, PERMISSION_DENIED, INVALID_ARGUMENT
    return { message: JSON.stringify({ erro: slug, mensagem: mensagem }), code: codigo as nkruntime.Codes };
}

function pedidoBeta(payload: string): { [k: string]: any } {
    if (!payload) return {};
    try {
        const v = JSON.parse(payload);
        if (v === null || typeof v !== "object" || Array.isArray(v)) throw 0;
        return v;
    } catch (e) {
        throw falha("pedido_invalido", "Pedido inválido.", 400);
    }
}

/** Rotas públicas (site/launcher sem sessão, pelo Caddy com a http_key): nunca com sessão de jogador. */
function exigirPublico(ctx: nkruntime.Context): void {
    if (ctx.userId) throw falha("rota_publica", "Esta rota não usa sessão.", 403);
}

function segredoSite(ctx: nkruntime.Context): string {
    const s = ctx.env["SEGREDO_SITE"] || "";
    if (s.length < 24) throw falha("servidor_sem_config", "O servidor não está configurado. Tente mais tarde.", 400);
    return s;
}

function modoTeste(ctx: nkruntime.Context): boolean {
    return ctx.env["TESTE_RELOGIO"] === "1";
}

/** Agora em ms. No teste local o relógio pode ser adiantado (rota teste_beta); em produção é sempre o de verdade. */
function agoraMs(ctx: nkruntime.Context, nk: nkruntime.Nakama): number {
    if (!modoTeste(ctx)) return Date.now();
    const r = nk.storageRead([{ collection: COL_TESTE, key: "deslocamento", userId: SISTEMA }]);
    return Date.now() + (r.length && typeof r[0].value.ms === "number" ? r[0].value.ms : 0);
}

/** Bytes aleatórios (SHA-256 de UUIDs v4 do Nakama, que vêm do gerador seguro do Go). */
function bytesAleatorios(nk: nkruntime.Nakama, n: number): number[] {
    const b: number[] = [];
    while (b.length < n) {
        const h = nk.sha256Hash(nk.uuidv4() + nk.uuidv4());
        for (let i = 0; i < 64 && b.length < n; i += 2) b.push(parseInt(h.substr(i, 2), 16));
    }
    return b;
}

function codigoSeisNumeros(nk: nkruntime.Nakama): string {
    for (;;) {
        const b = bytesAleatorios(nk, 4);
        const v = ((b[0] << 24) >>> 0) + (b[1] << 16) + (b[2] << 8) + b[3];
        if (v >= 4294000000) continue;   // sem viés: 4294000000 é múltiplo de 1.000.000
        const s = String(v % 1000000);
        return "000000".substring(s.length) + s;
    }
}

/** PV-XXXX-XXXX com o alfabeto de 31 (sorteio sem viés: byte < 248 = 31 × 8). */
function codigoBetaNovo(nk: nkruntime.Nakama): string {
    let s = "";
    while (s.length < 8) {
        const b = bytesAleatorios(nk, 16);
        for (let i = 0; i < b.length && s.length < 8; i++) if (b[i] < 248) s += BETA.alfabeto.charAt(b[i] % 31);
    }
    return "PV-" + s.substring(0, 4) + "-" + s.substring(4);
}

/** Aceita "pv-7kqm-h4tz", "PV7KQMH4TZ", "7KQM H4TZ"...; devolve "PV-7KQM-H4TZ" ou "" se não for um código possível. */
function normalizarCodigoBeta(v: any): string {
    if (typeof v !== "string" || v.length > 40) return "";
    let s = v.toUpperCase().replace(/[\s\-_.]/g, "");
    if (s.length === 10 && s.substring(0, 2) === "PV") s = s.substring(2);
    if (s.length !== 8) return "";
    for (let i = 0; i < 8; i++) if (BETA.alfabeto.indexOf(s.charAt(i)) < 0) return "";
    return "PV-" + s.substring(0, 4) + "-" + s.substring(4);
}

/** Chave do código no banco: HMAC com o segredo do servidor (nem quem ler o banco descobre os códigos). */
function chaveCodigoBeta(ctx: nkruntime.Context, nk: nkruntime.Nakama, codigo: string): string {
    return nk.base16Encode(nk.hmacSha256Hash("beta|" + codigo, segredoSite(ctx))).toLowerCase();
}

function emailDe(v: any): string {
    const e = typeof v === "string" ? v.replace(/^\s+|\s+$/g, "").toLowerCase() : "";
    // o Nakama exige 10 a 255 caracteres no e-mail
    if (e.length < 10 || e.length > 255 || !/^[^\s@<>"',;]+@[^\s@<>"',;]+\.[^\s@<>"',;]+$/.test(e)) throw falha("email_invalido", "E-mail inválido.", 400);
    return e;
}

function telefoneBrasileiro(v: any, obrigatorio: boolean): string {
    if (v === undefined || v === null || v === "") {
        if (obrigatorio) throw falha("telefone_obrigatorio", "Informe um celular com DDD para concluir a doação.", 400);
        return "";
    }
    if (typeof v !== "string" || v.length > 32) throw falha("telefone_invalido", "Informe um celular brasileiro válido com DDD.", 400);
    let digitos = v.replace(/\D/g, "");
    if (digitos.substring(0, 2) === "55" && digitos.length >= 12) digitos = digitos.substring(2);
    if (!/^\d{10,11}$/.test(digitos) || /^(\d)\1+$/.test(digitos)) throw falha("telefone_invalido", "Informe um celular brasileiro válido com DDD.", 400);
    return "+55" + digitos;
}

function senhaDe(v: any, nome: string): string {
    if (typeof v !== "string" || v.length < BETA.senhaMin) throw falha("senha_curta", "A " + nome + " precisa ter pelo menos " + BETA.senhaMin + " caracteres.", 400);
    if (utf8Bytes(v).length > BETA.senhaMaxBytes) throw falha("senha_longa", "A " + nome + " pode ter no máximo " + BETA.senhaMaxBytes + " caracteres.", 400);
    return v;
}

function contaPorEmail(nk: nkruntime.Nakama, email: string): string {
    const linhas = nk.sqlQuery("SELECT id FROM users WHERE email = $1 LIMIT 1", [email]);
    return linhas.length ? String(linhas[0].id) : "";
}

function chaveApelido(nk: nkruntime.Nakama, apelido: string): string {
    return "nome_" + nk.sha256Hash(apelido.replace(/^\s+|\s+$/g, "").toLowerCase()).toLowerCase();
}

function contaPorApelido(nk: nkruntime.Nakama, apelido: string): string {
    const linhas = nk.sqlQuery("SELECT id::text AS id FROM users WHERE lower(COALESCE(NULLIF(btrim(display_name), ''), username)) = lower(btrim($1)) LIMIT 1", [apelido]);
    return linhas.length ? String(linhas[0].id) : "";
}

function existeOutraContaPorApelido(nk: nkruntime.Nakama, apelido: string, userId: string): boolean {
    const consulta = "SELECT id FROM users WHERE lower(COALESCE(NULLIF(btrim(display_name), ''), username)) = lower(btrim($1))";
    const linhas = userId
        ? nk.sqlQuery(consulta + " AND id <> $2::uuid LIMIT 1", [apelido, userId])
        : nk.sqlQuery(consulta + " LIMIT 1", [apelido]);
    return linhas.length > 0;
}

/**
 * Reserva o apelido com compare-and-set. A reserva pertence ao sistema, não à conta, então sobrevive à exclusão dela.
 * Devolve a versão criada; string vazia significa que outro cadastro já reservou o mesmo nome.
 */
function reservarApelido(nk: nkruntime.Nakama, apelido: string, userId: string): string {
    const chave = chaveApelido(nk, apelido);
    try {
        const acks = nk.storageWrite([{
            collection: COL_APELIDOS, key: chave, userId: SISTEMA,
            value: { apelido: apelido.replace(/^\s+|\s+$/g, ""), userId: userId || "", reservadoEm: Date.now() },
            version: "*", permissionRead: 0, permissionWrite: 0,
        }]);
        return acks.length ? acks[0].version : "";
    } catch (e) {
        if (nk.storageRead([{ collection: COL_APELIDOS, key: chave, userId: SISTEMA }]).length) return "";
        throw e;
    }
}

function liberarReservaApelido(nk: nkruntime.Nakama, apelido: string, versao: string): void {
    if (!versao) return;
    try {
        nk.storageDelete([{ collection: COL_APELIDOS, key: chaveApelido(nk, apelido), userId: SISTEMA, version: versao }]);
    } catch (e) {
        // Falha fechada: uma reserva órfã impede o reuso, mas nunca libera um nome já criado.
    }
}

function confirmarReservaApelido(nk: nkruntime.Nakama, apelido: string, userId: string, versao: string, logger: nkruntime.Logger): void {
    if (!versao) return;
    try {
        nk.storageWrite([{
            collection: COL_APELIDOS, key: chaveApelido(nk, apelido), userId: SISTEMA,
            value: { apelido: apelido.replace(/^\s+|\s+$/g, ""), userId: userId, reservadoEm: Date.now() },
            version: versao, permissionRead: 0, permissionWrite: 0,
        }]);
    } catch (e) {
        // A reserva inicial já é permanente; só o vínculo informativo com a conta fica pendente.
        logger.warn("cadastro: não atualizou o dono da reserva do apelido");
    }
}

/** Reserva um nome alterado pela própria conta; permite sua claim atual ou uma reserva pendente já visível nela. */
function reservarApelidoParaConta(nk: nkruntime.Nakama, apelido: string, userId: string, logger: nkruntime.Logger): boolean {
    if (existeOutraContaPorApelido(nk, apelido, userId)) return false;
    const chave = chaveApelido(nk, apelido);
    let r = nk.storageRead([{ collection: COL_APELIDOS, key: chave, userId: SISTEMA }]);
    if (r.length) {
        if (userId && r[0].value.userId === userId) return true;
        if (userId && !r[0].value.userId && contaPorApelido(nk, apelido) === userId) {
            confirmarReservaApelido(nk, apelido, userId, r[0].version, logger);
            return true;
        }
        return false;
    }

    const versao = reservarApelido(nk, apelido, userId);
    if (versao) return true;
    r = nk.storageRead([{ collection: COL_APELIDOS, key: chave, userId: SISTEMA }]);
    if (!r.length) return false;
    if (userId && r[0].value.userId === userId) return true;
    if (userId && !r[0].value.userId && contaPorApelido(nk, apelido) === userId) {
        confirmarReservaApelido(nk, apelido, userId, r[0].version, logger);
        return true;
    }
    return false;
}

/** Migra apelidos já existentes antes de aceitar novos cadastros, inclusive os nomes de contas sem display_name. */
function reservarApelidosExistentes(nk: nkruntime.Nakama): void {
    const marcador = { collection: COL_APELIDOS, key: "migracao_v1", userId: SISTEMA };
    if (nk.storageRead([marcador]).length) return;

    let cursor = "00000000-0000-0000-0000-000000000000";
    for (;;) {
        const linhas = nk.sqlQuery(
            "SELECT id::text AS id, COALESCE(NULLIF(btrim(display_name), ''), username) AS apelido FROM users WHERE id > $1::uuid ORDER BY id LIMIT 200",
            [cursor]);
        if (!linhas.length) break;

        const porChave: { [chave: string]: nkruntime.StorageWriteRequest } = {};
        for (const linha of linhas) {
            const apelido = typeof linha.apelido === "string" ? linha.apelido : "";
            if (apelido) {
                const chave = chaveApelido(nk, apelido);
                if (!porChave[chave]) porChave[chave] = {
                    collection: COL_APELIDOS, key: chave, userId: SISTEMA,
                    value: { apelido: apelido, userId: String(linha.id), reservadoEm: Date.now() },
                    version: "*", permissionRead: 0, permissionWrite: 0,
                };
            }
            cursor = String(linha.id);
        }

        const pedidos: nkruntime.StorageReadRequest[] = [];
        for (const chave in porChave) pedidos.push({ collection: COL_APELIDOS, key: chave, userId: SISTEMA });
        const existentes = nk.storageRead(pedidos);
        const ocupadas: { [chave: string]: boolean } = {};
        for (const existente of existentes) ocupadas[existente.key] = true;
        const novas: nkruntime.StorageWriteRequest[] = [];
        for (const chave in porChave) if (!ocupadas[chave]) novas.push(porChave[chave]);
        if (novas.length) {
            try {
                nk.storageWrite(novas);
            } catch (e) {
                // Outro nó pode estar fazendo a mesma migração. Confirme item a item; erro real interrompe a inicialização.
                for (const pedido of novas) {
                    try { nk.storageWrite([pedido]); }
                    catch (erro) {
                        if (!nk.storageRead([{ collection: COL_APELIDOS, key: pedido.key, userId: SISTEMA }]).length) throw erro;
                    }
                }
            }
        }
    }

    try {
        nk.storageWrite([{
            collection: COL_APELIDOS, key: marcador.key, userId: SISTEMA,
            value: { concluidaEm: Date.now() }, version: "*", permissionRead: 0, permissionWrite: 0,
        }]);
    } catch (e) {
        if (!nk.storageRead([marcador]).length) throw e;
    }
}

// ---------------------------------------------------------------- acesso da conta e configuração do beta

function lerAcesso(nk: nkruntime.Nakama, userId: string): { a: Acesso; versao: string } {
    const r = nk.storageRead([{ collection: COL_ACESSO, key: "estado", userId: userId }]);
    return r.length ? { a: copia(r[0].value) as Acesso, versao: r[0].version } : { a: {}, versao: "*" };
}

function gravacaoAcesso(userId: string, a: Acesso, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_ACESSO, key: "estado", userId: userId, value: a, version: versao, permissionRead: 0, permissionWrite: 0 };
}

/** Lê, altera e grava o acesso com controle de versão (duas rotas ao mesmo tempo não apagam a mudança uma da outra). */
function alterarAcesso(nk: nkruntime.Nakama, userId: string, mudar: (a: Acesso) => void): Acesso {
    for (let i = 0; ; i++) {
        const l = lerAcesso(nk, userId);
        mudar(l.a);
        try {
            nk.storageWrite([gravacaoAcesso(userId, l.a, l.versao)]);
            return l.a;
        } catch (e) {
            if (i >= 4) throw e;
        }
    }
}

function lerConfigBeta(nk: nkruntime.Nakama): { c: ConfigBeta; versao: string } {
    const r = nk.storageRead([{ collection: COL_BETA, key: "estado", userId: SISTEMA }]);
    const c: ConfigBeta = { aberto: true, versaoMinima: "" };   // sem nada gravado: beta aberto (só entra quem tem código)
    if (r.length) {
        if (r[0].value.aberto === false) c.aberto = false;
        if (typeof r[0].value.versaoMinima === "string") c.versaoMinima = r[0].value.versaoMinima;
    }
    return { c: c, versao: r.length ? r[0].version : "*" };
}

/**
 * A TRAVA GERAL: e-mail confirmado, beta aberto, conta com código do beta (não revogada) e, desde 01/12/2026 (moderacao.ts),
 * conta não suspensa nem banida.
 */
function travaBeta(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string): void {
    const r = nk.storageRead([
        { collection: COL_ACESSO, key: "estado", userId: userId },
        { collection: COL_BETA, key: "estado", userId: SISTEMA },
        { collection: COL_MODERACAO, key: "estado", userId: userId },
    ]);
    let a: Acesso = {}, aberto = true, mod: EstadoModeracao | null = null;
    for (const o of r) {
        if (o.collection === COL_ACESSO) a = o.value as Acesso;
        else if (o.collection === COL_MODERACAO) mod = o.value as EstadoModeracao;
        else if (o.value.aberto === false) aberto = false;
    }
    if (!a.emailConfirmado) throw falha("email_nao_confirmado", "Confirme seu e-mail antes. Mandamos um código de 6 números para ele.", 403);
    travaModeracao(ctx, nk, mod);
    if (!aberto) throw falha("beta_fechado", "O beta está fechado agora. Avisaremos quando abrir de novo.", 403);
    if (!a.beta || a.revogada) throw falha("sem_beta", "Sua conta ainda não está no beta. Ative um código do beta no launcher.", 403);
}

// ---------------------------------------------------------------- e-mail (carteiro) e códigos de 6 números

interface CodigoEmail { hash: string; expira: number; tentativas: number; ultimoEnvio: number; dia: number; enviosDia: number; }

function hashCodigoEmail(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string, tipo: string, codigo: string): string {
    return nk.base16Encode(nk.hmacSha256Hash("email|" + tipo + "|" + userId + "|" + codigo, segredoSite(ctx))).toLowerCase();
}

function diaDe(ms: number): number {
    return Math.floor((ms + CONFIG.fusoMinutos * 60000) / 86400000);
}

/** Pede ao carteiro (docker-compose) para mandar o código. Sem CARTEIRO_URL (teste local sem carteiro) não manda nada. */
function mandarEmail(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, para: string, tipo: string, codigo: string): boolean {
    const url = ctx.env["CARTEIRO_URL"] || "";
    if (!url) { logger.warn("CARTEIRO_URL vazio: e-mail de %s não foi enviado", tipo); return true; }
    try {
        const r = nk.httpRequest(url.replace(/\/+$/, "") + "/enviar", "post",
            { "Content-Type": "application/json", "X-Segredo": ctx.env["SEGREDO_CARTEIRO"] || "" },
            JSON.stringify({ para: para, tipo: tipo, codigo: codigo }), 15000);
        if (r.code !== 200) { logger.error("carteiro respondeu %d ao e-mail de %s", r.code, tipo); return false; }
        return true;
    } catch (e) {
        logger.error("carteiro fora do ar (%s): %s", tipo, String(e));
        return false;
    }
}

/**
 * Gera e manda um código novo de 6 números (tipo "confirmar" ou "senha"), respeitando 1 por minuto e 5 por dia.
 * Devolve "ok", "aguarde", "limite" ou "falhou" (o carteiro não mandou).
 */
function enviarCodigo(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, userId: string, email: string, tipo: string): string {
    const agora = agoraMs(ctx, nk), dia = diaDe(agora);
    const r = nk.storageRead([{ collection: COL_COD_EMAIL, key: tipo, userId: userId }]);
    const ant = r.length ? r[0].value as CodigoEmail : null;
    if (ant && agora - ant.ultimoEnvio < BETA.intervaloEnvioS * 1000) return "aguarde";
    const enviados = ant && ant.dia === dia ? ant.enviosDia : 0;
    if (enviados >= BETA.enviosPorDia) return "limite";
    const codigo = codigoSeisNumeros(nk);
    const novo: CodigoEmail = {
        hash: hashCodigoEmail(ctx, nk, userId, tipo, codigo), expira: agora + BETA.codigoEmailMinutos * 60000, tentativas: 0,
        ultimoEnvio: agora, dia: dia, enviosDia: enviados + 1,
    };
    try {
        nk.storageWrite([{ collection: COL_COD_EMAIL, key: tipo, userId: userId, value: novo, version: r.length ? r[0].version : "*", permissionRead: 0, permissionWrite: 0 }]);
    } catch (e) {
        return "aguarde";   // outro pedido ao mesmo tempo acabou de mandar um código
    }
    if (modoTeste(ctx)) {
        // só no teste local: o teste lê o código pela rota teste_beta (em produção, só o e-mail tem o código)
        nk.storageWrite([{ collection: COL_TESTE, key: chaveSegura(nk, "codigo:" + tipo + ":" + email), userId: SISTEMA, value: { codigo: codigo }, permissionRead: 0, permissionWrite: 0 }]);
    }
    return mandarEmail(ctx, logger, nk, email, tipo, codigo) ? "ok" : "falhou";
}

/** Confere o código digitado; certo: marca como usado (os limites de envio continuam valendo). */
function conferirCodigoEmail(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string, tipo: string, codigo: any): void {
    const agora = agoraMs(ctx, nk);
    for (let i = 0; ; i++) {
        const r = nk.storageRead([{ collection: COL_COD_EMAIL, key: tipo, userId: userId }]);
        const c = r.length ? copia(r[0].value) as CodigoEmail : null;
        if (!c || !c.hash || c.expira < agora) throw falha("codigo_vencido", "O código venceu. Peça um novo.", 400);
        if (c.tentativas >= BETA.tentativasEmail) throw falha("tentativas_esgotadas", "Muitas tentativas erradas. Peça um código novo.", 429);
        const certo = typeof codigo === "string" && /^\d{6}$/.test(codigo) && igualSeguro(hashCodigoEmail(ctx, nk, userId, tipo, codigo), c.hash);
        if (certo) { c.hash = ""; c.expira = 0; } else c.tentativas++;
        try {
            nk.storageWrite([{ collection: COL_COD_EMAIL, key: tipo, userId: userId, value: c, version: r[0].version, permissionRead: 0, permissionWrite: 0 }]);
        } catch (e) {
            if (i >= 4) throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
            continue;   // outra tentativa gravou ao mesmo tempo: confere de novo
        }
        if (!certo) throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
        return;
    }
}

// ---------------------------------------------------------------- Cloudflare Turnstile (anti-robô)

/**
 * Confere o anti-robô do cadastro. TURNSTILE_SEGREDO vazio: só aceita o token "teste-local" (e avisa no log).
 * Token "pv-teste.<exp>.<HMAC(SEGREDO_SITE)>": só para os testes automáticos (quem tem o SEGREDO_SITE); devolve true.
 */
function conferirTurnstile(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, token: any): boolean {
    const recusar = falha("robo", "Não deu para confirmar que você não é um robô. Tente de novo.", 400);
    if (typeof token !== "string" || !token || token.length > 2048) throw recusar;
    const m = /^pv-teste\.(\d{10})\.([0-9a-f]{64})$/.exec(token);
    if (m) {
        const exp = +m[1], agora = Math.floor(Date.now() / 1000);
        const esperado = nk.base16Encode(nk.hmacSha256Hash("turnstile|" + m[1], segredoSite(ctx))).toLowerCase();
        if (exp < agora || exp > agora + 900 || !igualSeguro(m[2], esperado)) throw recusar;
        return true;
    }
    const segredo = ctx.env["TURNSTILE_SEGREDO"] || "";
    if (!segredo) {
        if (token === "teste-local") { logger.warn("TURNSTILE_SEGREDO vazio: cadastro aceito com o token teste-local (só serve para teste)"); return false; }
        throw recusar;
    }
    let resp: nkruntime.HttpResponse;
    try {
        resp = nk.httpRequest("https://challenges.cloudflare.com/turnstile/v0/siteverify", "post",
            { "Content-Type": "application/x-www-form-urlencoded" },
            "secret=" + encodeURIComponent(segredo) + "&response=" + encodeURIComponent(token) + (ctx.clientIp ? "&remoteip=" + encodeURIComponent(ctx.clientIp) : ""), 10000);
    } catch (e) {
        logger.error("Turnstile fora do ar: %s", String(e));
        throw recusar;
    }
    let j: any = {};
    try { j = JSON.parse(resp.body); } catch (e) { j = {}; }
    if (resp.code !== 200 || j.success !== true) throw recusar;
    return false;
}

function idadeMinimaBeta(ctx: nkruntime.Context, logger: nkruntime.Logger): number {
    const v = ctx.env["IDADE_MINIMA_BETA"] || "";
    if (v === "") return BETA.idadeMinimaPadrao;
    const n = parseInt(v, 10);
    if (!(n >= 0 && n <= 99) || String(n) !== v) { logger.warn("IDADE_MINIMA_BETA inválida (%s): usando %d", v, BETA.idadeMinimaPadrao); return BETA.idadeMinimaPadrao; }
    return n;
}

// ---------------------------------------------------------------- rotas públicas (site e launcher, sem sessão)

/** POST /publico/apelido_disponivel {apelido} -> {disponivel:boolean, motivo?}. Não revela dados da conta dona. */
const rpcPublicoApelidoDisponivel: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const apelido = typeof p.apelido === "string" ? p.apelido.replace(/^\s+|\s+$/g, "") : "";
    if (!apelidoNoFormato(apelido) || filtrar(nk, apelido) !== apelido) {
        throw falha("apelido_invalido", "O apelido precisa ter de 3 a 20 letras ou números, sem palavrão.", 400);
    }
    if (contaPorApelido(nk, apelido)) return ok({ disponivel: false, motivo: "em_uso" });
    const reserva = nk.storageRead([{ collection: COL_APELIDOS, key: chaveApelido(nk, apelido), userId: SISTEMA }]);
    if (reserva.length) return ok({ disponivel: false, motivo: "em_uso" });
    if (apelidoProibidoPara(nk, "", apelido)) return ok({ disponivel: false, motivo: "reservado" });
    return ok({ disponivel: true });
};

/** POST /publico/cadastrar {apelido,email,senha,nascimento,telefone?,aceite,turnstile} -> {ok:true}. Conta nasce com o e-mail NÃO confirmado. */
const rpcPublicoCadastrar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const apelido = typeof p.apelido === "string" ? p.apelido.replace(/^\s+|\s+$/g, "") : "";
    if (!apelidoNoFormato(apelido) || filtrar(nk, apelido) !== apelido) throw falha("apelido_invalido", "O apelido precisa ter de 3 a 20 letras ou números, sem palavrão.", 400);
    // 01/12/2026 (decisão 3): o nome do Digo é reservado para a conta oficial dele (online.ts)
    if (apelidoProibidoPara(nk, "", apelido)) throw falha("apelido_reservado", "Esse apelido é reservado. Escolha outro.", 400);
    const email = emailDe(p.email);
    const senha = senhaDe(p.senha, "senha");
    const telefone = telefoneBrasileiro(p.telefone, false);
    let idade: number;
    try { idade = idadeDe(typeof p.nascimento === "string" ? p.nascimento : ""); } catch (e) { throw falha("nascimento_invalido", "Data de nascimento inválida (use AAAA-MM-DD).", 400); }
    if (p.aceite !== true) throw falha("aceite_obrigatorio", "Para criar a conta, aceite os Termos de Uso e a Política de Privacidade.", 400);
    const tokenDeTeste = conferirTurnstile(ctx, logger, nk, p.turnstile);
    // só os testes automáticos (token assinado com o SEGREDO_SITE) criam contas de menores, para testar o responsável e o chat
    const minima = tokenDeTeste && p.teste_sem_idade_minima === true ? 0 : idadeMinimaBeta(ctx, logger);
    if (idade < minima) throw falha("idade_minima", "O beta do Pipa Verso é só para quem tem " + minima + " anos ou mais.", 400);
    if (contaPorEmail(nk, email)) throw falha("email_em_uso", "Esse e-mail já tem conta. Entre ou use \"Esqueci a senha\".", 400);
    const donoApelido = contaPorApelido(nk, apelido);
    if (donoApelido) {
        try { reservarApelido(nk, apelido, donoApelido); }
        catch (e) { logger.warn("cadastro: não gravou a reserva de um apelido existente"); }
        throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
    }
    let reservaApelido = "";
    try { reservaApelido = reservarApelido(nk, apelido, ""); }
    catch (e) {
        logger.error("cadastro: não reservou o apelido: %s", String(e && (e as any).message ? (e as any).message : e));
        throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
    }
    if (!reservaApelido) throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
    let criada: nkruntime.AuthResult;
    try {
        criada = nk.authenticateEmail(email, senha, undefined, true);
    } catch (e) {
        liberarReservaApelido(nk, apelido, reservaApelido);
        logger.error("cadastro: %s", String(e && (e as any).message ? (e as any).message : e));
        throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
    }
    // outro cadastro com o mesmo e-mail e a mesma senha no mesmo instante: não mexe na conta que já existe
    if (!criada.created) {
        liberarReservaApelido(nk, apelido, reservaApelido);
        throw falha("email_em_uso", "Esse e-mail já tem conta. Entre ou use \"Esqueci a senha\".", 400);
    }
    const userId = criada.userId;
    confirmarReservaApelido(nk, apelido, userId, reservaApelido, logger);
    nk.accountUpdateId(userId, null, apelido, null, null, null, null, null);
    const perfil = lerPerfil(nk, userId);
    perfil.nascimento = p.nascimento;
    perfil.faixa = faixaDe(idade);
    gravarPerfil(nk, userId, perfil);
    const agora = Date.now();
    nk.storageWrite([gravacaoAcesso(userId, { emailConfirmado: false, beta: false, cadastroEm: agora, aceiteEm: agora,
        telefoneWhatsApp: telefone || undefined, telefoneAtualizadoEm: telefone ? agora : undefined }, "*")]);
    const envio = enviarCodigo(ctx, logger, nk, userId, email, "confirmar");
    if (envio !== "ok") logger.warn("cadastro: código de confirmação não saiu (%s); o jogador pode pedir outro", envio);
    return ok();
};

/** POST /publico/confirmar_email {email,codigo} -> {ok:true}. Código vale 30 min, 5 tentativas. */
const rpcPublicoConfirmarEmail: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const email = emailDe(p.email);
    const userId = contaPorEmail(nk, email);
    if (!userId) throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
    if (lerAcesso(nk, userId).a.emailConfirmado) return ok();
    conferirCodigoEmail(ctx, nk, userId, "confirmar", p.codigo);
    alterarAcesso(nk, userId, function (a) { a.emailConfirmado = true; a.emailConfirmadoEm = Date.now(); });
    return ok();
};

/** POST /publico/reenviar_codigo {email} -> {ok:true}. Máx. 1 por minuto e 5 por dia. E-mail sem conta ou já confirmado: ok sem mandar. */
const rpcPublicoReenviarCodigo: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const email = emailDe(p.email);
    const userId = contaPorEmail(nk, email);
    if (!userId || lerAcesso(nk, userId).a.emailConfirmado) return ok();
    const r = enviarCodigo(ctx, logger, nk, userId, email, "confirmar");
    if (r === "aguarde") throw falha("aguarde", "Espere 1 minuto para pedir outro código.", 429);
    if (r === "limite") throw falha("limite_diario", "Você já pediu " + BETA.enviosPorDia + " códigos hoje. Tente de novo amanhã.", 429);
    if (r === "falhou") throw falha("email_indisponivel", "Não deu para mandar o e-mail agora. Tente de novo em instantes.", 400);
    return ok();
};

/** POST /publico/senha_esqueci {email} -> {ok:true} sempre (não revela se o e-mail tem conta). */
const rpcPublicoSenhaEsqueci: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const email = emailDe(p.email);
    const userId = contaPorEmail(nk, email);
    if (userId) {
        const r = enviarCodigo(ctx, logger, nk, userId, email, "senha");
        if (r !== "ok") logger.info("senha_esqueci: código não mandado (%s)", r);
    }
    return ok();
};

/**
 * POST /publico/senha_trocar {email,codigo,senha_nova} -> {ok:true}. O código chegou no e-mail, então o e-mail também fica
 * confirmado. Todas as sessões abertas da conta caem.
 */
const rpcPublicoSenhaTrocar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const email = emailDe(p.email);
    const senha = senhaDe(p.senha_nova, "senha nova");
    const userId = contaPorEmail(nk, email);
    if (!userId) throw falha("codigo_invalido", "Código errado. Confira o e-mail e tente de novo.", 400);
    conferirCodigoEmail(ctx, nk, userId, "senha", p.codigo);
    nk.linkEmail(userId, email, senha);   // mesmo e-mail, senha nova
    alterarAcesso(nk, userId, function (a) { if (!a.emailConfirmado) { a.emailConfirmado = true; a.emailConfirmadoEm = Date.now(); } });
    try { nk.sessionLogout(userId); } catch (e) { logger.warn("senha_trocar: não derrubou as sessões: %s", String(e)); }
    return ok();
};

/**
 * Sessão do Nakama (token + refresh_token) para uma conta que já existe, sem senha: login custom "pv:<conta>" assinado com o
 * SEGREDO_SITE, pela porta interna (o nk.authenticateTokenGenerate não dá refresh_token). Usado pelo bilhete do launcher e
 * pelo login com o Google.
 */
function sessaoDaConta(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, userId: string, rota: string): { token: string; refresh_token: string; expira: number } {
    const conta = nk.accountGetId(userId);
    let custom = conta.customId || "";
    if (!custom) { custom = "pv:" + userId; nk.linkCustom(userId, custom); }
    const exp = Math.floor(Date.now() / 1000) + 60;
    const assinatura = nk.base16Encode(nk.hmacSha256Hash(custom + "|" + exp, segredoSite(ctx))).toLowerCase();
    const chave = ctx.env["CHAVE_SERVIDOR"] || "";
    const base = (ctx.env["URL_INTERNA"] || "http://127.0.0.1:7350").replace(/\/+$/, "");
    const semSessao = falha("sessao_indisponivel", "Não deu para abrir o jogo agora. Tente de novo.", 400);
    if (!chave) { logger.error(rota + ": CHAVE_SERVIDOR não configurada no runtime.env"); throw semSessao; }
    let resp: nkruntime.HttpResponse;
    try {
        resp = nk.httpRequest(base + "/v2/account/authenticate/custom?create=false", "post",
            { "Content-Type": "application/json", "Authorization": "Basic " + nk.base64Encode(chave + ":") },
            JSON.stringify({ id: custom, vars: { exp: String(exp), assinatura: assinatura } }), 10000);
    } catch (e) {
        logger.error(rota + ": login interno falhou: %s", String(e));
        throw semSessao;
    }
    let j: any = {};
    try { j = JSON.parse(resp.body); } catch (e) { j = {}; }
    if (resp.code !== 200 || !j.token || !j.refresh_token) { logger.error(rota + ": login interno respondeu %d", resp.code); throw semSessao; }
    let expira = 0;
    try { expira = JSON.parse(nk.binaryToString(nk.base64UrlDecode(j.token.split(".")[1], false))).exp; } catch (e) { expira = 0; }
    return { token: j.token, refresh_token: j.refresh_token, expira: expira };
}

/**
 * POST /publico/bilhete_trocar {bilhete} -> {token, refresh_token, expira}. O jogo troca o bilhete do launcher pela sessão
 * (a senha nunca passa pelo jogo). Bilhete de uso único, 60 s.
 * A sessão vem do próprio Nakama (login custom "pv:<conta>" assinado com o SEGREDO_SITE, pela porta interna), porque o
 * nk.authenticateTokenGenerate não dá refresh_token.
 */
const rpcPublicoBilheteTrocar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const invalido = falha("bilhete_invalido", "Abra o jogo pelo launcher de novo.", 403);
    const m = typeof p.bilhete === "string" ? /^([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\.([0-9a-f]{64})$/.exec(p.bilhete) : null;
    if (!m) throw invalido;
    const userId = m[1];
    const r = nk.storageRead([{ collection: COL_BILHETES, key: userId, userId: SISTEMA }]);
    if (!r.length || !igualSeguro(nk.sha256Hash(m[2]), r[0].value.hash)) throw invalido;
    // uso único: apagar com a versão lida; se outro pedido apagou antes, este perde
    try { nk.storageDelete([{ collection: COL_BILHETES, key: userId, userId: SISTEMA, version: r[0].version }]); } catch (e) { throw invalido; }
    if (r[0].value.expira < agoraMs(ctx, nk)) throw falha("bilhete_vencido", "O tempo para abrir o jogo acabou. Clique em Jogar de novo no launcher.", 403);
    travaBeta(ctx, nk, userId);   // pode ter sido revogada ou o beta fechado nesses segundos
    return JSON.stringify(sessaoDaConta(ctx, logger, nk, userId, "bilhete_trocar"));
};


// ---------------------------------------------------------------- login com o Google (site)

interface ContaGoogle { sub: string; email: string; nome: string; }

/**
 * Confere o ID token do botão "Continuar com o Google" (Google Identity Services) no próprio Google (tokeninfo, que já
 * confere assinatura e validade) e exige: emitido para o NOSSO cliente (GOOGLE_CLIENT_ID), pelo Google, e-mail verificado.
 * No teste local (TESTE_RELOGIO=1) aceita também "pv-teste-google.<json base64url>.<HMAC(SEGREDO_SITE)>".
 */
function conferirTokenGoogle(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, token: any): ContaGoogle {
    const recusar = falha("google_invalido", "Não deu para entrar com o Google. Tente de novo.", 400);
    if (typeof token !== "string" || !token || token.length > 4096) throw recusar;
    let j: any = {};
    const m = /^pv-teste-google\.([A-Za-z0-9_-]+)\.([0-9a-f]{64})$/.exec(token);
    if (m && modoTeste(ctx)) {
        const esperado = nk.base16Encode(nk.hmacSha256Hash("google|" + m[1], segredoSite(ctx))).toLowerCase();
        if (!igualSeguro(m[2], esperado)) throw recusar;
        try { j = JSON.parse(nk.binaryToString(nk.base64UrlDecode(m[1], false))); } catch (e) { throw recusar; }
        j.aud = ctx.env["GOOGLE_CLIENT_ID"] || ""; j.iss = "accounts.google.com";
    } else {
        if (!/^[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$/.test(token)) throw recusar;
        let resp: nkruntime.HttpResponse;
        try {
            resp = nk.httpRequest("https://oauth2.googleapis.com/tokeninfo?id_token=" + encodeURIComponent(token), "get", {}, "", 10000);
        } catch (e) {
            logger.error("google: tokeninfo fora do ar: %s", String(e));
            throw falha("google_indisponivel", "O login com o Google está fora do ar agora. Tente de novo em instantes.", 400);
        }
        if (resp.code !== 200) throw recusar;
        try { j = JSON.parse(resp.body); } catch (e) { throw recusar; }
        if (!(parseInt(j.exp, 10) > Math.floor(Date.now() / 1000))) throw recusar;
    }
    const cliente = ctx.env["GOOGLE_CLIENT_ID"] || "";
    if (!cliente) throw falha("google_indisponivel", "O login com o Google ainda não está ligado. Use e-mail e senha.", 400);
    if (j.aud !== cliente || (j.iss !== "accounts.google.com" && j.iss !== "https://accounts.google.com")) throw recusar;
    if (j.email_verified !== true && j.email_verified !== "true") throw falha("google_email", "O e-mail dessa conta Google não está verificado.", 400);
    if (typeof j.sub !== "string" || !/^\d{1,40}$/.test(j.sub)) throw recusar;
    return { sub: j.sub, email: emailDe(j.email), nome: typeof j.name === "string" ? j.name : "" };
}

/**
 * POST /publico/google {credencial, apelido?, nascimento?, aceite?} -> {token, refresh_token, expira, nova}.
 * - Conta já ligada a esse Google: entra.
 * - Já existe conta com esse e-mail: liga o Google a ela (o Google verificou o e-mail) e entra.
 * - Conta nova: precisa de apelido, nascimento (idade mínima do beta) e aceite dos Termos; sem eles responde
 *   "google_completar" (o site mostra os campos e manda de novo com a mesma credencial). A conta nasce com e-mail
 *   confirmado e uma senha aleatória (para usar o launcher, o jogador define uma senha em "Esqueci a senha").
 */
const rpcPublicoGoogle: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    exigirPublico(ctx);
    const p = pedidoBeta(payload);
    const g = conferirTokenGoogle(ctx, logger, nk, p.credencial);
    let userId = "";
    let nova = false;
    const ligada = nk.sqlQuery("SELECT id FROM users WHERE google_id = $1 LIMIT 1", [g.sub]);
    if (ligada.length) {
        userId = String(ligada[0].id);
    } else if ((userId = contaPorEmail(nk, g.email))) {
        nk.sqlExec("UPDATE users SET google_id = $1, update_time = now() WHERE id = $2 AND (google_id IS NULL OR google_id = '')", [g.sub, userId]);
        alterarAcesso(nk, userId, function (a) { if (!a.emailConfirmado) { a.emailConfirmado = true; a.emailConfirmadoEm = Date.now(); } });
    } else {
        const apelido = typeof p.apelido === "string" ? p.apelido.replace(/^\s+|\s+$/g, "") : "";
        if (!apelido && !p.nascimento && p.aceite !== true) {
            throw falha("google_completar", "Falta pouco: escolha seu apelido, informe a data de nascimento e aceite os termos.", 400);
        }
        if (!apelidoNoFormato(apelido) || filtrar(nk, apelido) !== apelido) throw falha("apelido_invalido", "O apelido precisa ter de 3 a 20 letras ou números, sem palavrão.", 400);
        if (apelidoProibidoPara(nk, "", apelido)) throw falha("apelido_reservado", "Esse apelido é reservado. Escolha outro.", 400);
        let idade: number;
        try { idade = idadeDe(typeof p.nascimento === "string" ? p.nascimento : ""); } catch (e) { throw falha("nascimento_invalido", "Data de nascimento inválida (use AAAA-MM-DD).", 400); }
        if (p.aceite !== true) throw falha("aceite_obrigatorio", "Para criar a conta, aceite os Termos de Uso e a Política de Privacidade.", 400);
        const minima = idadeMinimaBeta(ctx, logger);
        if (idade < minima) throw falha("idade_minima", "O beta do Pipa Verso é só para quem tem " + minima + " anos ou mais.", 400);
        const donoApelido = contaPorApelido(nk, apelido);
        if (donoApelido) {
            try { reservarApelido(nk, apelido, donoApelido); }
            catch (e) { logger.warn("google: não gravou a reserva de um apelido existente"); }
            throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
        }
        let reservaApelido = "";
        try { reservaApelido = reservarApelido(nk, apelido, ""); }
        catch (e) {
            logger.error("google: não reservou o apelido: %s", String(e && (e as any).message ? (e as any).message : e));
            throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
        }
        if (!reservaApelido) throw falha("apelido_invalido", "Esse apelido já está em uso. Escolha outro.", 400);
        let criada: nkruntime.AuthResult;
        try {
            criada = nk.authenticateEmail(g.email, hexDeBytes(bytesAleatorios(nk, 24)), undefined, true);
        } catch (e) {
            liberarReservaApelido(nk, apelido, reservaApelido);
            logger.error("google: cadastro: %s", String(e && (e as any).message ? (e as any).message : e));
            throw falha("cadastro_falhou", "Não deu para criar a conta agora. Tente de novo em instantes.", 400);
        }
        if (!criada.created) {
            liberarReservaApelido(nk, apelido, reservaApelido);
            throw falha("email_em_uso", "Esse e-mail já tem conta. Tente entrar com o Google de novo.", 400);
        }
        userId = criada.userId;
        nova = true;
        confirmarReservaApelido(nk, apelido, userId, reservaApelido, logger);
        nk.sqlExec("UPDATE users SET google_id = $1 WHERE id = $2", [g.sub, userId]);
        nk.accountUpdateId(userId, null, apelido, null, null, null, null, null);
        const perfil = lerPerfil(nk, userId);
        perfil.nascimento = p.nascimento;
        perfil.faixa = faixaDe(idade);
        gravarPerfil(nk, userId, perfil);
        const agora = Date.now();
        nk.storageWrite([gravacaoAcesso(userId, { emailConfirmado: true, emailConfirmadoEm: agora, beta: false, cadastroEm: agora, aceiteEm: agora }, "*")]);
    }
    travaModeracao(ctx, nk, lerModeracao(nk, userId).m);   // suspensa ou banida não entra
    const s = sessaoDaConta(ctx, logger, nk, userId, "google");
    return JSON.stringify({ token: s.token, refresh_token: s.refresh_token, expira: s.expira, nova: nova });
};

// ---------------------------------------------------------------- login nativo do launcher (/v2/account/authenticate/email)

/**
 * Login por e-mail e senha (launcher): só com create=false e e-mail confirmado. Conta nova só pelo cadastro do site.
 * A senha é conferida aqui antes (nk.authenticateEmail sem criar), para "e-mail não confirmado" não revelar contas a quem
 * não sabe a senha.
 */
const antesLoginEmail: nkruntime.BeforeHookFunction<nkruntime.AuthenticateEmailRequest> = function (ctx, logger, nk, dados) {
    if ((dados as any).create === true) throw falha("cadastro_pelo_site", "Crie sua conta pelo site do Pipa Verso.", 403);
    const conta = dados.account || ({} as nkruntime.AccountEmail);
    const credenciais = falha("credenciais_invalidas", "E-mail ou senha incorretos.", 400);
    const email = typeof conta.email === "string" ? conta.email.replace(/^\s+|\s+$/g, "").toLowerCase() : "";
    if (!email || typeof conta.password !== "string" || !conta.password) throw credenciais;
    let userId: string;
    try {
        const r = nk.authenticateEmail(email, conta.password, undefined, false);
        userId = r.userId;
    } catch (e) {
        // o Nakama confere a senha antes do banimento: "banned" só chega para quem acertou a senha (moderacao.ts)
        if (/banned/i.test(String(e && (e as any).message ? (e as any).message : e))) travaModeracao(ctx, nk, { avisos: [], silenciadoAte: 0, suspensoAte: 0, banido: true });
        throw credenciais;
    }
    if (!lerAcesso(nk, userId).a.emailConfirmado) throw falha("email_nao_confirmado", "Confirme seu e-mail para entrar. Mandamos um código de 6 números para ele.", 403);
    travaModeracao(ctx, nk, lerModeracao(nk, userId).m);   // 01/12/2026: suspensa ou banida não entra no launcher
    conta.email = email;
    dados.account = conta;
    (dados as any).create = false;
    (dados as any).username = "";
    return dados;
};

// ---------------------------------------------------------------- rotas com sessão (site e launcher), fora da trava

/** conta_situacao -> {apelido, email_confirmado, beta, versao_minima, beta_aberto, fundador} */
const rpcContaSituacao: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirLogin(ctx);
    const a = lerAcesso(nk, userId).a;
    const cfg = lerConfigBeta(nk).c;
    const u = nk.accountGetId(userId).user;
    return JSON.stringify({
        apelido: u.displayName || u.username, email_confirmado: !!a.emailConfirmado, beta: !!a.beta && !a.revogada,
        versao_minima: cfg.versaoMinima, beta_aberto: cfg.aberto, fundador: fundadorParaSite(nk, userId),
    });
};

const rpcContaApoiadorTelefone: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirLogin(ctx);
    const p = pedidoBeta(payload);
    if (p.remover === true) {
        alterarAcesso(nk, userId, function (a) {
            delete a.telefoneWhatsApp;
            delete a.telefoneAtualizadoEm;
            delete a.conviteWhatsapp;
            delete a.conviteWhatsappEm;
        });
        return JSON.stringify({ telefone: "", conviteWhatsapp: false });
    }
    if (Object.prototype.hasOwnProperty.call(p, "telefone")) {
        const telefone = telefoneBrasileiro(p.telefone, true);
        if (typeof p.conviteWhatsapp !== "boolean") throw falha("convite_invalido", "Escolha se quer receber um convite futuro pelo WhatsApp.", 400);
        const atualizado = Date.now();
        const a = alterarAcesso(nk, userId, function (acesso) {
            acesso.telefoneWhatsApp = telefone;
            acesso.telefoneAtualizadoEm = atualizado;
            acesso.conviteWhatsapp = p.conviteWhatsapp;
            if (p.conviteWhatsapp) acesso.conviteWhatsappEm = atualizado;
            else delete acesso.conviteWhatsappEm;
        });
        return JSON.stringify({ telefone: a.telefoneWhatsApp || "", conviteWhatsapp: !!a.conviteWhatsapp });
    }
    const a = lerAcesso(nk, userId).a;
    return JSON.stringify({ telefone: a.telefoneWhatsApp || "", conviteWhatsapp: !!a.conviteWhatsapp });
};

interface ConfigR2 { conta: string; chaveId: string; segredo: string; balde: string; objeto: string; }

function configR2(ctx: nkruntime.Context, nk: nkruntime.Nakama): ConfigR2 | null {
    let c: ConfigR2 = {
        conta: ctx.env["R2_CONTA"] || "", chaveId: ctx.env["R2_CHAVE_ID"] || "", segredo: ctx.env["R2_CHAVE_SEGREDO"] || "",
        balde: ctx.env["R2_BALDE"] || "", objeto: ctx.env["R2_OBJETO_INSTALADOR"] || "",
    };
    if (modoTeste(ctx)) {
        // teste local: a rota teste_beta põe uma configuração falsa para conferir a assinatura do link
        const r = nk.storageRead([{ collection: COL_TESTE, key: "r2", userId: SISTEMA }]);
        if (r.length) c = r[0].value as ConfigR2;
    }
    if (!c.conta || !c.chaveId || !c.segredo || !c.balde || !c.objeto) return null;
    return c;
}

/** download_link -> {url, expira}: link do instalador no R2, válido 15 min. Só com e-mail confirmado. */
const rpcDownloadLink: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirLogin(ctx);
    if (!lerAcesso(nk, userId).a.emailConfirmado) throw falha("email_nao_confirmado", "Confirme seu e-mail para baixar o Pipa Verso.", 403);
    const c = configR2(ctx, nk);
    if (!c) throw falha("downloads_indisponiveis", "O download ainda não está disponível. Tente mais tarde.", 400);
    const agora = Date.now();
    const url = urlPreAssinada(nk, {
        chaveId: c.chaveId, segredo: c.segredo, regiao: "auto", host: c.conta + ".r2.cloudflarestorage.com",
        caminho: "/" + c.balde + "/" + c.objeto.replace(/^\/+/, ""), agoraMs: agora, expiraS: BETA.downloadS,
    });
    return JSON.stringify({ url: url, expira: Math.floor(agora / 1000) + BETA.downloadS });
};

/** beta_ativar {codigo} -> {ok:true}. 1 código = 1 conta, para sempre. 5 chutes errados por hora. */
const rpcBetaAtivar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirLogin(ctx);
    const p = pedidoBeta(payload);
    const acesso = lerAcesso(nk, userId);
    if (!acesso.a.emailConfirmado) throw falha("email_nao_confirmado", "Confirme seu e-mail antes. Mandamos um código de 6 números para ele.", 403);
    if (acesso.a.revogada) throw falha("conta_revogada", "O acesso desta conta ao beta foi encerrado.", 403);
    if (!lerConfigBeta(nk).c.aberto) throw falha("beta_fechado", "O beta está fechado agora. Avisaremos quando abrir de novo.", 403);
    if (acesso.a.beta) return ok();   // já está no beta: não gasta outro código
    const agora = agoraMs(ctx, nk);
    const rt = nk.storageRead([{ collection: COL_TENTATIVAS, key: "codigo", userId: userId }]);
    let tent = rt.length ? copia(rt[0].value) as { inicio: number; erros: number } : { inicio: agora, erros: 0 };
    if (agora - tent.inicio >= 3600000) tent = { inicio: agora, erros: 0 };
    if (tent.erros >= BETA.tentativasBetaHora) throw falha("tentativas_esgotadas", "Muitas tentativas erradas. Espere 1 hora e tente de novo.", 429);
    const errou = function (slug: string, mensagem: string): nkruntime.Error {
        if (tent.erros === 0) tent.inicio = agora;
        tent.erros++;
        nk.storageWrite([{ collection: COL_TENTATIVAS, key: "codigo", userId: userId, value: tent, permissionRead: 0, permissionWrite: 0 }]);
        return falha(slug, mensagem, 400);
    };
    const codigo = normalizarCodigoBeta(p.codigo);
    if (!codigo) throw errou("codigo_invalido", "Código do beta inválido. Confira e tente de novo.");
    const chave = chaveCodigoBeta(ctx, nk, codigo);
    const rc = nk.storageRead([{ collection: COL_CODIGOS, key: chave, userId: SISTEMA }]);
    const cod = rc.length ? copia(rc[0].value) as CodigoBeta : null;
    if (!cod || cod.revogado) throw errou("codigo_invalido", "Código do beta inválido. Confira e tente de novo.");
    if (cod.usadoPor && cod.usadoPor !== userId) throw errou("codigo_usado", "Este código já foi usado por outra conta.");
    cod.usadoPor = userId;
    cod.usadoEm = Date.now();
    const a = acesso.a;
    a.beta = true; a.betaEm = cod.usadoEm; a.codigo = chave; a.lote = cod.lote;
    // código e conta na mesma gravação, com as versões lidas: dois jogadores com o mesmo código ao mesmo tempo, só um leva
    try {
        nk.storageWrite([
            { collection: COL_CODIGOS, key: chave, userId: SISTEMA, value: cod, version: rc[0].version, permissionRead: 0, permissionWrite: 0 },
            gravacaoAcesso(userId, a, acesso.versao),
        ]);
    } catch (e) {
        throw errou("codigo_usado", "Este código já foi usado por outra conta.");
    }
    return ok();
};

/** launcher_bilhete -> {bilhete, expira_em_s: 60}: só conta do beta. O launcher abre o jogo com --bilhete <bilhete>. */
const rpcLauncherBilhete: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirLogin(ctx);
    travaBeta(ctx, nk, userId);
    const segredo = hexDeBytes(bytesAleatorios(nk, 32));
    nk.storageWrite([{
        collection: COL_BILHETES, key: userId, userId: SISTEMA, permissionRead: 0, permissionWrite: 0,
        value: { hash: nk.sha256Hash(segredo), expira: agoraMs(ctx, nk) + BETA.bilheteS * 1000 },
    }]);
    return JSON.stringify({ bilhete: userId + "." + segredo, expira_em_s: BETA.bilheteS });
};

// ---------------------------------------------------------------- admin (deploy/beta.sh, com o SEGREDO_SITE)

function todosOsCodigos(nk: nkruntime.Nakama): { chave: string; c: CodigoBeta; versao: string }[] {
    const lista: { chave: string; c: CodigoBeta; versao: string }[] = [];
    let cursor: string | undefined = undefined;
    for (let i = 0; i < 1000; i++) {
        const r: nkruntime.StorageObjectList = nk.storageList(SISTEMA, COL_CODIGOS, 100, cursor);
        for (const o of r.objects || []) lista.push({ chave: o.key, c: o.value as CodigoBeta, versao: o.version });
        if (!r.cursor) break;
        cursor = r.cursor;
    }
    return lista;
}

/**
 * admin_beta {segredo, acao, ...}:
 *   gerar {quantidade 1..500, lote}  -> {lote, codigos:[...]}  (o código em claro só aparece nesta resposta)
 *   listar {lote?}                    -> {aberto, versao_minima, codigos:[{dica, lote, criado, usado, por, quando, revogado}]}
 *   revogar {codigo} | {email}        -> tira o código (e a conta que o usou) ou a conta do beta
 *   abrir | fechar                    -> abre/fecha o beta para todos
 *   versao_minima {versao}            -> versão mínima do jogo que o launcher exige ("" = qualquer)
 */
const rpcAdminBeta: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    const acao = p.acao;
    if (acao === "gerar") {
        const n = inteiro(p.quantidade, "quantidade", 1, 500);
        const lote = texto(p.lote, "lote", 32);
        if (!/^[a-z0-9][a-z0-9_\-]{0,31}$/.test(lote)) throw erro("lote: letras minúsculas, números, - e _", ERR_ARG);
        const codigos: string[] = [];
        for (let i = 0; i < n; i += 100) {
            for (let tentativa = 0; ; tentativa++) {
                const parte: string[] = [], grav: nkruntime.StorageWriteRequest[] = [];
                for (let k = i; k < Math.min(n, i + 100); k++) {
                    const c = codigoBetaNovo(nk);
                    parte.push(c);
                    grav.push({
                        collection: COL_CODIGOS, key: chaveCodigoBeta(ctx, nk, c), userId: SISTEMA, version: "*", permissionRead: 0, permissionWrite: 0,
                        value: { lote: lote, dica: c.substring(c.length - 4), criado: Date.now() } as CodigoBeta,
                    });
                }
                try { nk.storageWrite(grav); for (const c of parte) codigos.push(c); break; }
                catch (e) { if (tentativa >= 3) throw e; }   // código repetido (quase impossível): sorteia a leva de novo
            }
        }
        logger.info("admin_beta: %d códigos gerados no lote %s", codigos.length, lote);
        return ok({ lote: lote, codigos: codigos });
    }
    if (acao === "listar") {
        const cfg = lerConfigBeta(nk).c;
        let lista = todosOsCodigos(nk);
        if (typeof p.lote === "string" && p.lote) lista = lista.filter(function (x) { return x.c.lote === p.lote; });
        const ids: string[] = [];
        for (const x of lista) if (x.c.usadoPor && ids.indexOf(x.c.usadoPor) < 0) ids.push(x.c.usadoPor);
        const contas: { [id: string]: { email: string; apelido: string } } = {};
        for (let i = 0; i < ids.length; i += 100) {
            for (const c of nk.accountsGetId(ids.slice(i, i + 100))) contas[c.user.userId] = { email: c.email || "", apelido: c.user.displayName || c.user.username };
        }
        lista.sort(function (x, y) { return x.c.criado - y.c.criado; });
        return ok({
            aberto: cfg.aberto, versao_minima: cfg.versaoMinima,
            codigos: lista.map(function (x) {
                const por = x.c.usadoPor ? contas[x.c.usadoPor] : null;
                return {
                    dica: x.c.dica, lote: x.c.lote, criado: x.c.criado, usado: !!x.c.usadoPor, revogado: !!x.c.revogado, quando: x.c.usadoEm || 0,
                    por: x.c.usadoPor ? { id: x.c.usadoPor, email: por ? por.email : "", apelido: por ? por.apelido : "" } : null,
                };
            }),
        });
    }
    if (acao === "revogar") {
        if (typeof p.email === "string" && p.email) {
            const email = p.email.replace(/^\s+|\s+$/g, "").toLowerCase();
            const userId = contaPorEmail(nk, email);
            if (!userId) throw erro("nenhuma conta com este e-mail", ERR_NAO_ACHOU);
            const a = alterarAcesso(nk, userId, function (x) { x.beta = false; x.revogada = true; x.revogadaEm = Date.now(); });
            if (a.codigo) {
                const rc = nk.storageRead([{ collection: COL_CODIGOS, key: a.codigo, userId: SISTEMA }]);
                if (rc.length && !rc[0].value.revogado) {
                    const c = copia(rc[0].value) as CodigoBeta;
                    c.revogado = true; c.revogadoEm = Date.now();
                    nk.storageWrite([{ collection: COL_CODIGOS, key: a.codigo, userId: SISTEMA, value: c, permissionRead: 0, permissionWrite: 0 }]);
                }
            }
            return ok({ revogado: "conta", userId: userId });
        }
        const codigo = normalizarCodigoBeta(p.codigo);
        if (!codigo) throw erro("informe o código (PV-XXXX-XXXX) ou o e-mail", ERR_ARG);
        const chave = chaveCodigoBeta(ctx, nk, codigo);
        const rc = nk.storageRead([{ collection: COL_CODIGOS, key: chave, userId: SISTEMA }]);
        if (!rc.length) throw erro("código não existe", ERR_NAO_ACHOU);
        const c = copia(rc[0].value) as CodigoBeta;
        c.revogado = true; c.revogadoEm = Date.now();
        nk.storageWrite([{ collection: COL_CODIGOS, key: chave, userId: SISTEMA, value: c, permissionRead: 0, permissionWrite: 0 }]);
        if (c.usadoPor) alterarAcesso(nk, c.usadoPor, function (x) { if (x.codigo === chave) x.beta = false; });
        return ok({ revogado: "codigo", lote: c.lote, usadoPor: c.usadoPor || "" });
    }
    if (acao === "abrir" || acao === "fechar" || acao === "versao_minima" || acao === "estado") {
        const l = lerConfigBeta(nk);
        if (acao === "estado") return ok({ aberto: l.c.aberto, versao_minima: l.c.versaoMinima });
        if (acao === "abrir") l.c.aberto = true;
        if (acao === "fechar") l.c.aberto = false;
        if (acao === "versao_minima") {
            if (typeof p.versao !== "string" || !/^[0-9A-Za-z.\-]{0,32}$/.test(p.versao)) throw erro("versão inválida (ex.: 0.1.0)", ERR_ARG);
            l.c.versaoMinima = p.versao;
        }
        nk.storageWrite([{ collection: COL_BETA, key: "estado", userId: SISTEMA, value: l.c, permissionRead: 0, permissionWrite: 0 }]);
        logger.info("admin_beta: %s (aberto=%s, versão mínima=%s)", acao, String(l.c.aberto), l.c.versaoMinima);
        return ok({ aberto: l.c.aberto, versao_minima: l.c.versaoMinima });
    }
    throw erro("acao: gerar, listar, revogar, abrir, fechar, versao_minima ou estado", ERR_ARG);
};

// ---------------------------------------------------------------- só no teste local (TESTE_RELOGIO=1)

/**
 * teste_beta {segredo (SEGREDO_SITE), acao}: "relogio" {agora: ms | null} adianta o relógio do beta; "codigo" {email, tipo}
 * lê o último código mandado; "r2" {config | null} põe uma configuração falsa do R2; "sigv4" confere a assinatura com o
 * exemplo da AWS. Em produção (sem TESTE_RELOGIO=1) a rota recusa tudo.
 */
const rpcTesteBeta: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    if (!modoTeste(ctx)) throw erro("não permitido", ERR_PROIBIDO);
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    if (p.acao === "relogio") {
        const ms = typeof p.agora === "number" ? p.agora - Date.now() : 0;
        nk.storageWrite([{ collection: COL_TESTE, key: "deslocamento", userId: SISTEMA, value: { ms: ms }, permissionRead: 0, permissionWrite: 0 }]);
        return ok({ deslocamento: ms });
    }
    if (p.acao === "codigo") {
        const r = nk.storageRead([{ collection: COL_TESTE, key: chaveSegura(nk, "codigo:" + p.tipo + ":" + String(p.email).toLowerCase()), userId: SISTEMA }]);
        if (!r.length) throw erro("nenhum código", ERR_NAO_ACHOU);
        return ok({ codigo: r[0].value.codigo });
    }
    if (p.acao === "r2") {
        if (p.config) nk.storageWrite([{ collection: COL_TESTE, key: "r2", userId: SISTEMA, value: p.config, permissionRead: 0, permissionWrite: 0 }]);
        else nk.storageDelete([{ collection: COL_TESTE, key: "r2", userId: SISTEMA }]);
        return ok();
    }
    if (p.acao === "sigv4") return ok(vetorAwsSigV4(nk));
    throw erro("acao inválida", ERR_ARG);
};
