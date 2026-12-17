// Venda de Rubis pela Braip (Postback).
//
// O Caddy encaminha https://<api>/braip/postback para a rota braip_postback com a http_key (a Braip não a conhece).
// Quem prova que o aviso veio da Braip é a chave do Postback (Braip: Ferramentas > Postback > Documentação), que fica na
// configuração gravada por site_braip_config. Os nomes dos campos também ficam na configuração: a Braip não publica o
// formato fora do painel, então cada aviso recebido é guardado (sem a chave e sem documento/telefone) para conferência.
//
// Quem comprou: 1) o código do jogador (o id da conta), que o jogo põe no link de compra; 2) senão, o e-mail da compra
// igual ao e-mail da conta. Sem jogador, plano desconhecido ou status que não interessa: o aviso fica guardado como
// pendente e a resposta é 200 (a Braip não fica reenviando); nada é creditado.

const COL_BRAIP = "braip";
const BRAIP_MAX_AVISOS = 40;

interface ConfigBraip {
    chave: string;                       // chave do Postback da Braip
    campoChave: string[];                // onde vem a chave no aviso
    campoTransacao: string[];            // id da venda (vira o pagamentoId: um crédito por venda)
    campoStatus: string[];               // status da venda (texto ou código)
    campoEmail: string[];                // e-mail do comprador
    campoCodigo: string[];               // código do jogador vindo do link de compra (ex.: src)
    campoPlano: string[];                // chave do plano/produto
    planos: { [chavePlano: string]: string };   // chave do plano na Braip -> pacote (rubi_100, rubi_550...)
    doacoes: { [chavePlano: string]: number };  // chave do plano de doação na Braip -> valor em reais (fundador.ts)
    grupoLink: string;                   // convite do grupo dos fundadores no WhatsApp (nível 2+); vazio = "vamos te chamar"
    aprovado: string[];                  // status que creditam (sem acento, minúsculo; compara inteiro ou por pedaço)
    estorno: string[];                   // status que desfazem
}

const BRAIP_PADRAO: ConfigBraip = {
    chave: "",
    campoChave: ["basic_authentication", "basic_authentication_key", "chave", "token"],
    campoTransacao: ["trans_key", "transaction_key", "trans_code", "transacao", "sale_key"],
    campoStatus: ["trans_status", "trans_status_code", "status", "status_venda"],
    campoEmail: ["client_email", "cliente_email", "email", "buyer_email"],
    campoCodigo: ["meta.xcod", "meta.src", "xcod", "src", "codigo", "cod"],   // o site põe ?xcod=<id da conta> no link da Braip; ela devolve em meta
    campoPlano: ["plan_key", "plano_key", "product_key", "produto_key"],
    planos: {},
    doacoes: {},
    grupoLink: "",
    aprovado: ["pagamento aprovado", "aprovado", "aprovada", "paid", "approved"],
    estorno: ["estornad", "chargeback", "devolvid", "reembols", "refund"],
};

function semAcento(s: string): string {
    const de = "áàãâäéèêëíìîïóòõôöúùûüçÁÀÃÂÄÉÈÊËÍÌÎÏÓÒÕÔÖÚÙÛÜÇ", para = "aaaaaeeeeiiiiooooouuuucAAAAAEEEEIIIIOOOOOUUUUC";
    let r = "";
    for (let i = 0; i < s.length; i++) { const k = de.indexOf(s.charAt(i)); r += k >= 0 ? para.charAt(k) : s.charAt(i); }
    return r;
}

/** Aviso da Braip: formulário (a=1&b=2) ou JSON. Objetos dentro do JSON viram "pai.filho". */
function lerAvisoBraip(corpo: string): { [k: string]: string } {
    const saida: { [k: string]: string } = {};
    const t = (corpo || "").replace(/^\s+|\s+$/g, "");
    if (t.charAt(0) === "{") {
        let j: any;
        try { j = JSON.parse(t); } catch (e) { throw erro("aviso da Braip ilegível", ERR_ARG); }
        const achatar = function (o: any, prefixo: string) {
            for (const k in o) {
                if (!o.hasOwnProperty(k)) continue;
                const v = o[k], nome = prefixo ? prefixo + "." + k : k;
                if (v !== null && typeof v === "object") achatar(v, nome);
                else saida[nome] = v === null || v === undefined ? "" : String(v);
            }
        };
        achatar(j, "");
        return saida;
    }
    const partes = t.split("&");
    for (const p of partes) {
        if (!p) continue;
        const i = p.indexOf("=");
        const dec = function (x: string) { try { return decodeURIComponent(x.replace(/\+/g, " ")); } catch (e) { return x; } };
        const k = dec(i < 0 ? p : p.substring(0, i)), v = dec(i < 0 ? "" : p.substring(i + 1));
        saida[k] = v;
    }
    return saida;
}

function campoBraip(aviso: { [k: string]: string }, nomes: string[]): string {
    for (const n of nomes) if (aviso.hasOwnProperty(n) && aviso[n] !== "") return aviso[n];
    return "";
}

function statusBate(status: string, lista: string[]): boolean {
    const s = semAcento(status).toLowerCase().replace(/^\s+|\s+$/g, "");
    if (!s) return false;
    for (const x of lista) {
        const y = semAcento(x).toLowerCase();
        if (s === y || (y.length >= 5 && s.indexOf(y) >= 0)) return true;
    }
    return false;
}

/** "teste" = configuração separada que só os testes automáticos usam (não estraga a configuração real). */
function chaveConfigBraip(conjunto: any): string { return conjunto === "teste" ? "config_teste" : "config"; }

function lerConfigBraip(nk: nkruntime.Nakama, conjunto: any): ConfigBraip {
    const r = nk.storageRead([{ collection: COL_BRAIP, key: chaveConfigBraip(conjunto), userId: SISTEMA }]);
    const c = copia(BRAIP_PADRAO);
    if (r.length) {
        const v = r[0].value as any;
        for (const k in c) if (c.hasOwnProperty(k) && v.hasOwnProperty(k)) (c as any)[k] = v[k];
    }
    return c;
}

/** O que fica guardado do aviso: sem a chave da Braip e sem documento/telefone do comprador. */
function avisoParaGuardar(aviso: { [k: string]: string }, cfg: ConfigBraip): { [k: string]: string } {
    const g: { [k: string]: string } = {};
    for (const k in aviso) {
        if (!aviso.hasOwnProperty(k)) continue;
        if (cfg.campoChave.indexOf(k) >= 0) { g[k] = "(chave)"; continue; }
        if (/cpf|cnpj|document|doc_|telefone|phone|celular|cel_|address|endereco|cep|zip/i.test(k)) { g[k] = "(oculto)"; continue; }
        g[k] = aviso[k].length > 300 ? aviso[k].substring(0, 300) : aviso[k];
    }
    return g;
}

function guardarAvisoBraip(nk: nkruntime.Nakama, registro: { [k: string]: any }): void {
    const chave = "aviso:" + Date.now() + ":" + nk.uuidv4().substring(0, 8);
    nk.storageWrite([{ collection: COL_BRAIP, key: chave, userId: SISTEMA, value: registro, permissionRead: 0, permissionWrite: 0 }]);
    const lista = (nk.storageList(SISTEMA, COL_BRAIP, 100).objects || []).filter(function (o) { return o.key.indexOf("aviso:") === 0; });
    if (lista.length > BRAIP_MAX_AVISOS) {
        lista.sort(function (a, b) { return a.key < b.key ? -1 : 1; });
        const apagar = lista.slice(0, lista.length - BRAIP_MAX_AVISOS).map(function (o) { return { collection: COL_BRAIP, key: o.key, userId: SISTEMA }; });
        nk.storageDelete(apagar);
    }
}

/** Jogador da compra: código do link (id da conta) ou, sem código, o e-mail da conta. */
function jogadorDaCompra(nk: nkruntime.Nakama, codigo: string, email: string): string {
    const c = (codigo || "").toLowerCase().replace(/^\s+|\s+$/g, "");
    if (/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(c)) {
        try { nk.accountGetId(c); return c; } catch (e) { /* código de conta que não existe: tenta o e-mail */ }
    }
    const e = (email || "").toLowerCase().replace(/^\s+|\s+$/g, "");
    if (!e || e.indexOf("@") < 1) return "";
    const linhas = nk.sqlQuery("SELECT id FROM users WHERE lower(email) = $1 LIMIT 2", [e]);
    return linhas.length === 1 ? String(linhas[0].id) : "";
}

/** A Braip avisa uma venda (aprovada, estornada, chargeback...). */
const rpcBraipPostback: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    if (ctx.userId) throw erro("só a Braip pode chamar", ERR_PROIBIDO);
    const conjunto = ctx.queryParams && ctx.queryParams["conjunto"] && ctx.queryParams["conjunto"][0] === "teste" ? "teste" : "";
    const cfg = lerConfigBraip(nk, conjunto);
    const aviso = lerAvisoBraip(payload);
    const reg: { [k: string]: any } = { quando: Date.now(), conjunto: conjunto, aviso: avisoParaGuardar(aviso, cfg), resultado: "" };
    const responder = function (resultado: string, extra?: { [k: string]: any }) {
        reg.resultado = resultado;
        if (extra) for (const k in extra) if (extra.hasOwnProperty(k)) reg[k] = extra[k];
        guardarAvisoBraip(nk, reg);
        logger.info("braip: %s", resultado);
        return ok({ recebido: true, resultado: resultado });
    };
    if (!cfg.chave || cfg.chave.length < 8) return responder("guardado: Braip ainda não configurada");
    const chave = campoBraip(aviso, cfg.campoChave);
    if (!chave || !igualSeguro(chave, cfg.chave)) {
        reg.resultado = "recusado: chave errada";
        guardarAvisoBraip(nk, reg);
        throw erro("chave do postback inválida", ERR_PROIBIDO);
    }
    const venda = campoBraip(aviso, cfg.campoTransacao);
    const status = campoBraip(aviso, cfg.campoStatus);
    if (!venda) return responder("pendente: aviso sem id da venda");
    const aprovado = statusBate(status, cfg.aprovado), estorno = statusBate(status, cfg.estorno);
    if (!aprovado && !estorno) return responder("ignorado: status \"" + status + "\" não credita nem estorna", { venda: venda });
    const userId = jogadorDaCompra(nk, campoBraip(aviso, cfg.campoCodigo), campoBraip(aviso, cfg.campoEmail));
    if (!userId) return responder("pendente: não achei a conta do comprador (código ou e-mail)", { venda: venda });
    const pagamentoId = "braip:" + venda;
    const plano = campoBraip(aviso, cfg.campoPlano);
    const valorDoacao = cfg.doacoes.hasOwnProperty(plano) ? cfg.doacoes[plano] : 0;
    if (estorno && desfazerDoacao(nk, userId, venda)) return responder("estornado: doação de fundador", { venda: venda, userId: userId });
    if (!estorno && valorDoacao > 0) {
        const f = registrarDoacao(nk, userId, venda, valorDoacao);
        return responder(f.nova ? "doação registrada: apoiador nível " + f.nivel : "repetido: doação já registrada", { venda: venda, userId: userId, reais: valorDoacao, total: f.total });
    }
    if (estorno) {
        try {
            const r = estornarPagamento(nk, logger, userId, pagamentoId);
            return responder("estornado", { venda: venda, userId: userId, detalhe: r });
        } catch (e) {
            return responder("ignorado: estorno de venda que não foi creditada", { venda: venda, userId: userId });
        }
    }
    const pacote = cfg.planos[plano];
    if (!pacote) return responder("pendente: plano \"" + plano + "\" sem pacote na configuração", { venda: venda, userId: userId });
    const r = creditarPacote(nk, logger, userId, pagamentoId, pacote);
    return responder(r.creditado ? "creditado" : "repetido: já tinha creditado", { venda: venda, userId: userId, pacote: pacote, detalhe: r });
};

/** Grava a configuração da Braip (chave, planos, nomes dos campos). Só do PC do Eduardo, com o segredo do site. */
const rpcSiteBraipConfig: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    const atual = lerConfigBraip(nk, p.conjunto);
    const novo = p.config || {};
    for (const k in atual) {
        if (!atual.hasOwnProperty(k) || !novo.hasOwnProperty(k)) continue;
        const v = novo[k];
        if (k === "chave") { if (typeof v !== "string" || v.length > 200) throw erro("chave inválida", ERR_ARG); }
        else if (k === "grupoLink") { if (typeof v !== "string" || (v !== "" && !/^https:\/\/chat\.whatsapp\.com\/[A-Za-z0-9]+$/.test(v))) throw erro("grupoLink tem de ser um convite https://chat.whatsapp.com/...", ERR_ARG); }
        else if (k === "doacoes") {
            if (!v || typeof v !== "object" || Array.isArray(v)) throw erro("doacoes inválidas", ERR_ARG);
            for (const pl in v) if (v.hasOwnProperty(pl) && (typeof v[pl] !== "number" || v[pl] < 1 || v[pl] > 10000)) throw erro("doação do plano " + pl + " tem de ser um valor em reais", ERR_ARG);
        }
        else if (k === "planos") {
            if (!v || typeof v !== "object" || Array.isArray(v)) throw erro("planos inválidos", ERR_ARG);
            for (const pl in v) if (v.hasOwnProperty(pl) && !CONFIG.pacotesRubi.some(function (x) { return x.id === v[pl]; })) throw erro("pacote " + v[pl] + " não existe", ERR_ARG);
        } else if (!Array.isArray(v) || v.some(function (x: any) { return typeof x !== "string"; })) throw erro(k + " tem de ser lista de textos", ERR_ARG);
        (atual as any)[k] = v;
    }
    nk.storageWrite([{ collection: COL_BRAIP, key: chaveConfigBraip(p.conjunto), userId: SISTEMA, value: atual, permissionRead: 0, permissionWrite: 0 }]);
    const mostrar = copia(atual);
    mostrar.chave = atual.chave ? "(gravada, " + atual.chave.length + " caracteres)" : "";
    return ok({ config: mostrar });
};

/** Últimos avisos da Braip, para conferir o formato e os pendentes. */
const rpcSiteBraipAvisos: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    const lista = (nk.storageList(SISTEMA, COL_BRAIP, 100).objects || []).filter(function (o) { return o.key.indexOf("aviso:") === 0; });
    lista.sort(function (a, b) { return a.key < b.key ? 1 : -1; });
    const quais = lista.map(function (o) { return o.value as any; }).filter(function (v) { return p.conjunto === "teste" ? v.conjunto === "teste" : v.conjunto !== "teste"; });
    return ok({ avisos: quais, config: (function () { const c = lerConfigBraip(nk, p.conjunto); c.chave = c.chave ? "(gravada)" : ""; return c; })() });
};
