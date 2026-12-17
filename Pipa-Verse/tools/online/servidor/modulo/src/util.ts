// Ajudantes comuns a todas as regras.

/** Erro devolvido ao jogo (vira o código gRPC/HTTP certo no cliente). */
function erro(mensagem: string, codigo: nkruntime.Codes): nkruntime.Error {
    return { message: mensagem, code: codigo };
}

const ERR_ARG = 3 as nkruntime.Codes;          // INVALID_ARGUMENT
const ERR_NAO_ACHOU = 5 as nkruntime.Codes;    // NOT_FOUND
const ERR_JA_EXISTE = 6 as nkruntime.Codes;    // ALREADY_EXISTS
const ERR_PROIBIDO = 7 as nkruntime.Codes;     // PERMISSION_DENIED
const ERR_CONDICAO = 9 as nkruntime.Codes;     // FAILED_PRECONDITION
const ERR_INTERNO = 13 as nkruntime.Codes;     // INTERNAL
const ERR_SEM_LOGIN = 16 as nkruntime.Codes;   // UNAUTHENTICATED

/** Lê o JSON do pedido; pedido vazio vira {}. */
function lerPedido(payload: string): { [k: string]: any } {
    if (!payload) return {};
    try {
        const v = JSON.parse(payload);
        if (v === null || typeof v !== "object" || Array.isArray(v)) throw 0;
        return v;
    } catch (e) {
        throw erro("pedido não é um JSON de objeto", ERR_ARG);
    }
}

/**
 * O Nakama congela as variáveis do módulo depois do InitModule e roda cada pedido numa cópia separada.
 * Dados lidos de arquivo (catálogo, capítulos, chat) ficam no cache de memória do Nakama, que todas as cópias veem.
 */
function emCache<T>(nk: nkruntime.Nakama, chave: string, carregar: () => T): T {
    // o cache só guarda texto, número ou booleano: o objeto vai como JSON
    const guardado = nk.localcacheGet(chave);
    if (typeof guardado === "string") return JSON.parse(guardado) as T;
    const v = carregar();
    nk.localcachePut(chave, JSON.stringify(v), 0);
    return v;
}

/**
 * Exige jogador logado E liberado para jogar (não serve para chamadas servidor-servidor).
 * É a TRAVA GERAL do beta: toda rota do jogo (e o chat) passa por aqui, então conta sem e-mail confirmado,
 * sem código do beta, revogada ou com o beta fechado não usa nada do jogo (beta.ts, travaBeta).
 */
function exigirJogador(ctx: nkruntime.Context, nk: nkruntime.Nakama): string {
    const userId = exigirLogin(ctx);
    travaBeta(ctx, nk, userId);
    return userId;
}

/** Só exige a sessão, sem a trava do beta (rotas do launcher/site: situação da conta, ativar código, download). */
function exigirLogin(ctx: nkruntime.Context): string {
    if (!ctx.userId) throw erro("precisa estar logado", ERR_SEM_LOGIN);
    return ctx.userId;
}

/**
 * Exige chamada servidor-servidor (com a http_key do Nakama, sem sessão de jogador) e o segredo
 * daquele chamador, que vem do ambiente (env do config.yml): o servidor da cidade e o site têm segredos diferentes.
 */
function exigirServidor(ctx: nkruntime.Context, nk: nkruntime.Nakama, pedido: { [k: string]: any }, nomeSegredo: string): void {
    if (ctx.userId) throw erro("só o servidor pode chamar", ERR_PROIBIDO);
    const esperado = ctx.env[nomeSegredo];
    if (!esperado || esperado.length < 24) throw erro("segredo " + nomeSegredo + " não configurado", ERR_INTERNO);
    if (typeof pedido.segredo !== "string" || !igualSeguro(pedido.segredo, esperado)) throw erro("segredo inválido", ERR_PROIBIDO);
}

/** Compara sem parar no primeiro caractere diferente (não vaza o segredo pelo tempo de resposta). */
function igualSeguro(a: string, b: string): boolean {
    if (a.length !== b.length) return false;
    let d = 0;
    for (let i = 0; i < a.length; i++) d |= a.charCodeAt(i) ^ b.charCodeAt(i);
    return d === 0;
}

function texto(v: any, nome: string, max: number): string {
    if (typeof v !== "string" || v.length === 0 || v.length > max) throw erro(nome + " inválido", ERR_ARG);
    return v;
}

function inteiro(v: any, nome: string, min: number, max: number): number {
    if (typeof v !== "number" || Math.floor(v) !== v || v < min || v > max) throw erro(nome + " inválido", ERR_ARG);
    return v;
}

/** Chave de armazenamento: o Nakama aceita até 128 caracteres; ids longos viram hash. */
function chaveSegura(nk: nkruntime.Nakama, id: string): string {
    const limpo = id.replace(/[^A-Za-z0-9_.:\-]/g, "_");
    return limpo.length <= 120 ? limpo : "h:" + nk.sha256Hash(id);
}

/** Dia corrido no fuso de São Paulo (número que muda à meia-noite de lá). */
function diaDeHoje(): number {
    return Math.floor((Date.now() + CONFIG.fusoMinutos * 60000) / 86400000);
}

/** Idade em anos completos a partir de "AAAA-MM-DD", na data de hoje (São Paulo). */
function idadeDe(nascimento: string): number {
    const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(nascimento);
    if (!m) throw erro("data de nascimento deve ser AAAA-MM-DD", ERR_ARG);
    const a = +m[1], mes = +m[2], d = +m[3];
    const agora = new Date(Date.now() + CONFIG.fusoMinutos * 60000);
    const ha = agora.getUTCFullYear(), hm = agora.getUTCMonth() + 1, hd = agora.getUTCDate();
    if (mes < 1 || mes > 12 || d < 1 || d > 31 || a < 1900 || a > ha) throw erro("data de nascimento inválida", ERR_ARG);
    let idade = ha - a;
    if (hm < mes || (hm === mes && hd < d)) idade--;
    if (idade < 0) throw erro("data de nascimento no futuro", ERR_ARG);
    return idade;
}

function faixaDe(idade: number): string {
    let id = CONFIG.faixas[0].id;
    for (const f of CONFIG.faixas) if (idade >= f.min) id = f.id;
    return id;
}

/**
 * Cópia comum (JavaScript puro) de um valor lido do banco. O que o Nakama devolve do armazenamento e da conta não é
 * objeto comum: colocar um item novo numa lista dele e alterar o item depois perde a alteração (22/10: a pipa semanal
 * saía sem as peças montadas). Toda leitura que vai ser alterada passa por aqui.
 */
function copia<T>(v: T): T {
    return v === null || v === undefined ? v : JSON.parse(JSON.stringify(v)) as T;
}

function ok(dados?: { [k: string]: any }): string {
    return JSON.stringify(dados || { ok: true });
}
