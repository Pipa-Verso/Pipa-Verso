// Teste de ponta a ponta contra um Nakama de verdade com este módulo carregado.
// Uso: node testes/integracao.js <url> <server_key> <http_key> <SEGREDO_CIDADE> <SEGREDO_SITE>
// Cria contas novas a cada rodada (e-mails com carimbo de tempo), então pode rodar quantas vezes quiser.
// <url> passa pelo Caddy (as rotas /publico/* do beta só existem nele): no PC o rodar_local.sh liga um Caddy local.
// Código de 6 números do e-mail: no teste local vem da rota teste_beta; no servidor de verdade, do log do carteiro pelo SSH
// (PV_SSH_CHAVE e PV_SSH_HOST, postos pelo deploy/testar_servidor.sh). PV_LOG_CARTEIRO: log do carteiro local.
const crypto = require("crypto");
const fs = require("fs");
const { execFileSync } = require("child_process");
const [URL_BASE, SERVER_KEY, HTTP_KEY, SEG_CIDADE, SEG_SITE] = process.argv.slice(2);
if (!SEG_SITE) { console.error("faltam argumentos"); process.exit(2); }
const SENHA = "senha-de-teste-123";
const LOTE_TESTE = "teste-integracao";
const BASIC = "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64");
let MODO_LOCAL = false;   // rota teste_beta existe (TESTE_RELOGIO=1): relógio do beta, códigos e R2 falso

let falhas = 0, total = 0;
function conferir(nome, cond, extra) {
    total++;
    if (cond) console.log("  ok   " + nome);
    else { falhas++; console.log("  FALHA " + nome + (extra !== undefined ? "  -> " + JSON.stringify(extra) : "")); }
}
const esperar = (ms) => new Promise(ok => setTimeout(ok, ms));

/** Erro do beta: o "message" do envelope do Nakama é um JSON {erro, mensagem}. */
function erroBeta(corpo) { try { const e = JSON.parse(corpo.message); return e && typeof e === "object" ? e : {}; } catch (x) { return {}; } }

async function http(caminho, opcoes) {
    const r = await fetch(URL_BASE + caminho, opcoes);
    const t = await r.text();
    let j; try { j = JSON.parse(t); } catch (e) { j = { bruto: t }; }
    return { status: r.status, corpo: j, texto: t, cabecalhos: r.headers, e: erroBeta(j) };
}

/** Rota pública do beta, como o site e o launcher chamam: POST /publico/<nome>, sem sessão. */
async function pub(nome, corpo) {
    return http("/publico/" + nome, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(corpo || {}) });
}

/** Login do launcher: e-mail e senha, create=false, com a server key. */
async function login(email, senha, create) {
    return http("/v2/account/authenticate/email" + (create === undefined ? "" : "?create=" + create), {
        method: "POST", headers: { Authorization: BASIC, "Content-Type": "application/json" }, body: JSON.stringify({ email: email, password: senha }),
    });
}

/** Token do anti-robô só para testes: assinado com o SEGREDO_SITE (vale mesmo com o Turnstile ligado). */
function tokenTeste(assinaturaErrada) {
    const exp = String(Math.floor(Date.now() / 1000) + 300);
    const ass = crypto.createHmac("sha256", SEG_SITE).update("turnstile|" + exp).digest("hex");
    return "pv-teste." + exp + "." + (assinaturaErrada ? ass.replace(/^./, c => c === "a" ? "b" : "a") : ass);
}

/** Último código de 6 números mandado para o e-mail. */
async function lerCodigo(email, tipo) {
    if (MODO_LOCAL) {
        const r = await srv("teste_beta", { segredo: SEG_SITE, acao: "codigo", email: email, tipo: tipo });
        return r.ok ? r.d.codigo : null;
    }
    if (!process.env.PV_SSH_HOST) return null;
    for (let i = 0; i < 8; i++) {
        let saida = "";
        try {
            saida = execFileSync("ssh", ["-i", process.env.PV_SSH_CHAVE, "-o", "StrictHostKeyChecking=accept-new", "-o", "ConnectTimeout=15", process.env.PV_SSH_HOST,
                "cd /opt/pipaverse && docker compose logs --no-log-prefix --since 30m carteiro 2>/dev/null | grep -F 'tipo=" + tipo + " para=" + email + " ' | tail -1"]).toString();
        } catch (e) { saida = ""; }
        const m = /codigo=(\d{6})/.exec(saida);
        if (m) return m[1];
        await esperar(1500);
    }
    return null;
}

/** Cadastro pelo site + confirmação do e-mail. Devolve o token do login do launcher. */
async function contaConfirmada(email, nome, nascimento) {
    let r = await pub("cadastrar", { apelido: nome, email: email, senha: SENHA, nascimento: nascimento || "1990-01-01", aceite: true, turnstile: tokenTeste(), teste_sem_idade_minima: true });
    if (r.status !== 200) throw new Error("cadastro falhou: " + r.texto);
    const codigo = await lerCodigo(email, "confirmar");
    if (!codigo) throw new Error("não achei o código de confirmação de " + email);
    r = await pub("confirmar_email", { email: email, codigo: codigo });
    if (r.status !== 200) throw new Error("confirmar e-mail falhou: " + r.texto);
    r = await login(email, SENHA, false);
    if (!r.corpo.token) throw new Error("login falhou: " + r.texto);
    return r.corpo.token;
}

/** Conta pronta para jogar: cadastro, e-mail confirmado e código do beta ativado (substitui o antigo authenticateEmail direto). */
async function contaBeta(email, nome, nascimento) {
    const token = await contaConfirmada(email, nome, nascimento);
    const g = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 1, lote: LOTE_TESTE });
    if (!g.ok) throw new Error("gerar código do beta falhou: " + g.erro);
    const r = await rpc(token, "beta_ativar", { codigo: g.d.codigos[0] });
    if (!r.ok) throw new Error("ativar o beta falhou: " + r.erro);
    return token;
}

/** RPC de jogador: devolve {ok, dados} ou {ok:false, erro}. */
async function rpc(token, id, pedido) {
    const r = await http("/v2/rpc/" + id + "?unwrap", { method: "POST", headers: { Authorization: "Bearer " + token }, body: JSON.stringify(pedido || {}) });
    return r.status === 200 ? { ok: true, d: r.corpo, status: 200 } : { ok: false, status: r.status, e: r.e, erro: r.corpo.message || r.corpo.error || JSON.stringify(r.corpo) };
}

/** RPC servidor-servidor (http_key, sem sessão). */
async function srv(id, pedido) {
    const r = await http("/v2/rpc/" + id + "?unwrap&http_key=" + encodeURIComponent(HTTP_KEY), { method: "POST", body: JSON.stringify(pedido || {}) });
    return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, status: r.status, erro: r.corpo.message || r.corpo.error || JSON.stringify(r.corpo) };
}

/** Assinatura SigV4 de uma URL pré-assinada, calculada aqui com o crypto do Node (independente do módulo). */
function assinaturaNode(url, segredo, regiao) {
    const u = new URL(url);
    const enc = s => encodeURIComponent(s).replace(/[!'()*]/g, c => "%" + c.charCodeAt(0).toString(16).toUpperCase());
    const params = [...u.searchParams.entries()].filter(([k]) => k !== "X-Amz-Signature").sort((a, b) => a[0] < b[0] ? -1 : 1);
    const query = params.map(([k, v]) => enc(k) + "=" + enc(v)).join("&");
    const canonico = ["GET", u.pathname, query, "host:" + u.host, "", "host", "UNSIGNED-PAYLOAD"].join("\n");
    const amz = u.searchParams.get("X-Amz-Date"), dia = amz.slice(0, 8);
    const escopo = dia + "/" + regiao + "/s3/aws4_request";
    const paraAssinar = ["AWS4-HMAC-SHA256", amz, escopo, crypto.createHash("sha256").update(canonico).digest("hex")].join("\n");
    const h = (k, m) => crypto.createHmac("sha256", k).update(m).digest();
    return crypto.createHmac("sha256", h(h(h(h("AWS4" + segredo, dia), regiao), "s3"), "aws4_request")).update(paraAssinar).digest("hex");
}

// Skins da Reelo Pipas usadas no teste: pipas-modelo do jogo (Resources/PipasModelos/catalogo.json, preços de 18/11/2026).
const SKIN_A = "pipa_modelo_delta_verde";             // 950, tecido
const SKIN_E = "pipa_modelo_delta_azul";              // 950, tecido
const SKIN_PAPEL = "pipa_modelo_raia_estrela_laranja"; // 410, papel
// As 12 skins da pipa de 2 varetas apagadas do jogo em 18/11/2026 (Catalogo.SkinsRemovidas): o servidor não pode vendê-las.
const SKINS_APAGADAS = ["pipa_verde", "pipa_sol", "pipa_ceu", "pipa_fogo",
    "pipa_plastico_vermelho", "pipa_plastico_azul", "pipa_plastico_amarelo", "pipa_plastico_fume",
    "pipa_tecido_vermelho", "pipa_tecido_azul", "pipa_tecido_verde", "pipa_tecido_bicolor"];

function idDoToken(token) { return JSON.parse(Buffer.from(token.split(".")[1], "base64url").toString()).uid; }

async function socket(token) {
    const ws = new WebSocket(URL_BASE.replace(/^http/, "ws") + "/ws?format=json&token=" + encodeURIComponent(token));
    const esperando = {};
    let cid = 0;
    ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.cid && esperando[m.cid]) { esperando[m.cid](m); delete esperando[m.cid]; } };
    await new Promise((ok, falha) => { ws.onopen = ok; ws.onerror = falha; });
    return {
        enviar(msg) { const c = String(++cid); msg.cid = c; ws.send(JSON.stringify(msg)); return new Promise(ok => { esperando[c] = ok; }); },
        fechar() { ws.close(); },
    };
}

/** Beta fechado: cadastro, e-mail, código do beta, bilhete do launcher, download e a trava geral (contrato: tools/online/CONTRATO_BETA.md). */
async function testarBeta(t) {
    let r;
    MODO_LOCAL = (await srv("teste_beta", { segredo: SEG_SITE, acao: "relogio", agora: null })).ok;
    // relógio do beta (só no teste local): meio-dia de depois de amanhã em São Paulo, longe da virada do dia
    let relogio = (Math.floor((Date.now() - 3 * 3600000) / 86400000) + 2) * 86400000 + 15 * 3600000;
    let acertadoEm = Date.now();
    const acertarRelogio = async () => { acertadoEm = Date.now(); return (await srv("teste_beta", { segredo: SEG_SITE, acao: "relogio", agora: relogio })).ok; };
    // o relógio do beta continua andando junto com o de verdade; avançar soma ao que ele marca agora
    const avancar = async (ms) => { relogio += (Date.now() - acertadoEm) + ms; return acertarRelogio(); };
    if (MODO_LOCAL) await acertarRelogio();
    else console.log("  (servidor de verdade: rota teste_beta desligada como deve; códigos do e-mail lidos do log do carteiro pelo SSH)");
    conferir("rota de teste do beta exige o segredo do site", !(await srv("teste_beta", { segredo: SEG_CIDADE, acao: "relogio", agora: null })).ok);

    console.log("== beta: rotas públicas pelo Caddy");
    r = await http("/publico/cadastrar", { method: "GET" });
    conferir("GET em rota pública não existe (404)", r.status === 404, r.status);
    r = await http("/publico/servidor_corte", { method: "POST", body: "{}" });
    conferir("Caddy só abre as 9 rotas públicas (/publico/servidor_corte: 404)", r.status === 404, r.status);
    r = await pub("apelido_disponivel", { apelido: "ab" });
    conferir("a rota pública de apelido aceita só nomes válidos", r.status === 400 && r.e.erro === "apelido_invalido", r.corpo);
    r = await http("/publico/admin_beta", { method: "POST", body: JSON.stringify({ segredo: "x", acao: "listar" }) });
    conferir("admin_beta não é rota pública (404)", r.status === 404, r.status);
    r = await http("/v2/rpc/publico_cadastrar?unwrap", { method: "POST", body: "{}" });
    conferir("rota pública direto no Nakama, sem a http_key: recusada (401)", r.status === 401, r.status);
    r = await pub("cadastrar", {});
    conferir("erro no formato do contrato: HTTP 400 e message = {erro, mensagem}", r.status === 400 && r.e.erro === "apelido_invalido" && typeof r.e.mensagem === "string" && r.e.mensagem.length > 5, r.corpo);
    conferir("a http_key não aparece na resposta da rota pública", r.texto.indexOf(HTTP_KEY) < 0 && JSON.stringify([...r.cabecalhos]).indexOf(HTTP_KEY) < 0);
    r = await fetch(URL_BASE + "/publico/apelido_disponivel", { method: "OPTIONS", headers: { Origin: "https://pipa-verso.com", "Access-Control-Request-Method": "POST", "Access-Control-Request-Headers": "content-type" } });
    conferir("CORS: o navegador do site pode consultar o apelido (OPTIONS responde)", r.status < 300 && !!r.headers.get("access-control-allow-origin"), r.status);

    console.log("== beta: cadastro");
    const emailA = "beta.za." + t + "@teste.pv", nomeA = "za" + t;
    const cad = (mudar) => Object.assign({ apelido: nomeA, email: emailA, senha: SENHA, nascimento: "1990-01-01", aceite: true, turnstile: tokenTeste() }, mudar);
    const anoCrianca = new Date().getUTCFullYear() - 5;
    const casos = [
        ["apelido com palavrão", { apelido: "Caralho" }, "apelido_invalido"],
        ["apelido curto", { apelido: "ab" }, "apelido_invalido"],
        ["e-mail inválido", { email: "nao-e-email" }, "email_invalido"],
        ["senha com 7 caracteres", { senha: "1234567" }, "senha_curta"],
        ["nascimento fora do formato AAAA-MM-DD", { nascimento: "10/04/1990" }, "nascimento_invalido"],
        ["sem aceite dos termos", { aceite: false }, "aceite_obrigatorio"],
        ["anti-robô com token falso", { turnstile: "token-falso" }, "robo"],
        ["anti-robô de teste com assinatura errada", { turnstile: tokenTeste(true) }, "robo"],
        ["abaixo da idade mínima do beta", { nascimento: anoCrianca + "-01-01" }, "idade_minima"],
        ["menor pedindo para pular a idade sem o token de teste", { nascimento: anoCrianca + "-01-01", turnstile: "token-falso", teste_sem_idade_minima: true }, "robo"],
    ];
    for (const [nome, mudar, slug] of casos) {
        r = await pub("cadastrar", cad(mudar));
        conferir("cadastro recusa " + nome + " (" + slug + ")", r.status === 400 && r.e.erro === slug, r.corpo);
    }
    r = await pub("cadastrar", cad({}));
    conferir("cadastro certo: {ok:true}", r.status === 200 && r.corpo.ok === true, r.corpo);
    r = await pub("apelido_disponivel", { apelido: nomeA });
    conferir("consulta ao digitar: apelido da conta criada aparece em uso", r.status === 200 && r.corpo.disponivel === false && r.corpo.motivo === "em_uso", r.corpo);
    r = await pub("apelido_disponivel", { apelido: nomeA.toUpperCase() });
    conferir("consulta ao digitar ignora maiúsculas", r.status === 200 && r.corpo.disponivel === false && r.corpo.motivo === "em_uso", r.corpo);
    const apelidoLivre = "v" + String(t).slice(-12);
    r = await pub("apelido_disponivel", { apelido: apelidoLivre });
    conferir("consulta ao digitar aceita apelido livre", r.status === 200 && r.corpo.disponivel === true, r.corpo);
    r = await pub("cadastrar", cad({ email: emailA.toUpperCase() }));
    conferir("o mesmo e-mail (até em maiúsculas) não cadastra de novo (email_em_uso)", r.status === 400 && r.e.erro === "email_em_uso", r.corpo);
    r = await pub("cadastrar", cad({ apelido: nomeA.toUpperCase(), email: "beta.dup." + t + "@teste.pv" }));
    conferir("apelido já cadastrado não pode ser reutilizado em outra caixa (ignora maiúsculas)",
        r.status === 400 && r.e.erro === "apelido_invalido" && /já está em uso/i.test(r.e.mensagem), r.corpo);
    const apelidoConcorrente = "race" + t;
    const cadastrosConcorrentes = await Promise.all([
        pub("cadastrar", cad({ apelido: apelidoConcorrente, email: "beta.race.a." + t + "@teste.pv" })),
        pub("cadastrar", cad({ apelido: apelidoConcorrente.toUpperCase(), email: "beta.race.b." + t + "@teste.pv" })),
    ]);
    const cadastrosAceitos = cadastrosConcorrentes.filter(x => x.status === 200);
    const cadastrosRecusados = cadastrosConcorrentes.filter(x => x.status === 400 && x.e.erro === "apelido_invalido");
    conferir("cadastros simultâneos com o mesmo apelido normalizado: um passa e um recebe apelido_invalido",
        cadastrosAceitos.length === 1 && cadastrosRecusados.length === 1, cadastrosConcorrentes.map(x => ({ status: x.status, erro: x.e && x.e.erro })));
    if (MODO_LOCAL) {
        await esperar(300);
        const log = process.env.PV_LOG_CARTEIRO ? fs.readFileSync(process.env.PV_LOG_CARTEIRO, "utf8") : "";
        conferir("o Nakama chamou o carteiro (código no log, SMTP desligado)", new RegExp("CODIGO tipo=confirmar para=" + emailA.replace(/\./g, "\\.") + " codigo=\\d{6}").test(log));
    }

    console.log("== beta: e-mail e login do launcher");
    r = await login(emailA, SENHA, false);
    conferir("login antes de confirmar o e-mail: email_nao_confirmado (403)", r.status === 403 && r.e.erro === "email_nao_confirmado", r.corpo);
    r = await login(emailA, "senha-errada-123", false);
    conferir("senha errada: credenciais_invalidas (e não revela se o e-mail foi confirmado)", r.status === 400 && r.e.erro === "credenciais_invalidas", r.corpo);
    r = await login(emailA, SENHA, true);
    conferir("login com create=true: cadastro_pelo_site (403)", r.status === 403 && r.e.erro === "cadastro_pelo_site", r.corpo);
    const emailNinguem = "ninguem." + t + "@teste.pv";
    r = await login(emailNinguem, SENHA);
    conferir("login sem create, e-mail sem conta: recusado", r.status !== 200, r.corpo);
    r = await login(emailNinguem, SENHA, true);
    conferir("e não criou a conta escondido", r.status !== 200 && (await login(emailNinguem, SENHA, false)).status !== 200, r.corpo);
    r = await pub("reenviar_codigo", { email: emailA });
    conferir("reenviar logo depois do cadastro: aguarde (429)", r.status === 429 && r.e.erro === "aguarde", r.corpo);
    const codA = await lerCodigo(emailA, "confirmar");
    conferir("código de 6 números chegou", /^\d{6}$/.test(codA || ""), codA);
    r = await pub("confirmar_email", { email: emailA, codigo: String((+codA + 1) % 1000000).padStart(6, "0") });
    conferir("código errado: codigo_invalido", r.status === 400 && r.e.erro === "codigo_invalido", r.corpo);
    r = await pub("confirmar_email", { email: emailNinguem, codigo: "123456" });
    conferir("e-mail sem conta: codigo_invalido (não revela)", r.status === 400 && r.e.erro === "codigo_invalido", r.corpo);
    r = await pub("confirmar_email", { email: emailA, codigo: codA });
    conferir("código certo confirma o e-mail", r.status === 200 && r.corpo.ok === true, r.corpo);
    r = await pub("reenviar_codigo", { email: emailA });
    conferir("reenviar com e-mail já confirmado: ok sem mandar nada", r.status === 200, r.corpo);
    r = await login(emailA, SENHA, false);
    conferir("login do launcher com e-mail confirmado", r.status === 200 && !!r.corpo.token && !!r.corpo.refresh_token, r.corpo);
    const TA = r.corpo.token;
    r = await login(emailA, SENHA);
    conferir("login sem o parâmetro create também entra (conta existe)", r.status === 200 && !!r.corpo.token, r.corpo);
    r = await rpc(TA, "conta_situacao");
    conferir("conta_situacao: apelido, e-mail confirmado, sem beta, versão mínima",
        r.ok && r.d.apelido === nomeA && r.d.email_confirmado === true && r.d.beta === false && typeof r.d.versao_minima === "string", r.d);

    console.log("== beta: trava geral (sem beta / sem e-mail)");
    r = await rpc(TA, "conta_estado");
    conferir("rota do jogo recusa conta sem beta (sem_beta, 403)", !r.ok && r.status === 403 && r.e.erro === "sem_beta", r);
    r = await rpc(TA, "loja_comprar", { item: "pipa_modelo_delta_verde", moeda: "coins", pedidoId: "zx" });
    conferir("loja também recusa (sem_beta)", !r.ok && r.e.erro === "sem_beta", r);
    r = await rpc(TA, "launcher_bilhete");
    conferir("launcher_bilhete só para conta do beta (sem_beta)", !r.ok && r.e.erro === "sem_beta", r);
    const sock = await socket(TA);
    let m = await sock.enviar({ channel_join: { target: "cidade:18mais:c1", type: 1, persistence: false, hidden: false } });
    conferir("chat também recusa conta sem beta", !!m.error, m);
    sock.fechar();
    // conta do Discord (pelo site) nunca confirmou e-mail
    const idDiscord = "discord:" + (200000 + (t % 799999));
    const expD = String(Math.floor(Date.now() / 1000) + 300);
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: BASIC }, body: JSON.stringify({ id: idDiscord, vars: { exp: expD, assinatura: crypto.createHmac("sha256", SEG_SITE).update(idDiscord + "|" + expD).digest("hex") } }) });
    const TD = r.corpo.token;
    r = await rpc(TD, "conta_estado");
    conferir("rota do jogo recusa conta sem e-mail confirmado (email_nao_confirmado, 403)", !r.ok && r.status === 403 && r.e.erro === "email_nao_confirmado", r);
    r = await rpc(TD, "download_link");
    conferir("download_link recusa conta sem e-mail confirmado", !r.ok && r.status === 403 && r.e.erro === "email_nao_confirmado", r);
    r = await rpc(TD, "beta_ativar", { codigo: "PV-2345-6789" });
    conferir("beta_ativar recusa conta sem e-mail confirmado", !r.ok && r.e.erro === "email_nao_confirmado", r);
    r = await rpc(TD, "conta_situacao");
    conferir("conta_situacao funciona sem e-mail confirmado (email_confirmado false)", r.ok && r.d.email_confirmado === false && r.d.beta === false, r.d);
    r = await http("/v2/account/link/email", { method: "POST", headers: { Authorization: "Bearer " + TD, "Content-Type": "application/json" }, body: JSON.stringify({ email: "outro." + t + "@teste.pv", password: SENHA }) });
    conferir("jogo não liga/troca e-mail direto (pularia a confirmação)", r.status !== 200, r.corpo);

    console.log("== beta: link do instalador (R2)");
    if (MODO_LOCAL) await srv("teste_beta", { segredo: SEG_SITE, acao: "r2", config: null });
    r = await rpc(TA, "download_link");
    if (r.ok) conferir("R2 configurado neste servidor: link https assinado, 15 min", /^https:\/\/[^/]+\.r2\.cloudflarestorage\.com\/.+X-Amz-Expires=900.*X-Amz-Signature=[0-9a-f]{64}$/.test(r.d.url), r.d);
    else conferir("sem configuração do R2: downloads_indisponiveis", r.status === 400 && r.e.erro === "downloads_indisponiveis", r);
    if (MODO_LOCAL) {
        r = await srv("teste_beta", { segredo: SEG_SITE, acao: "sigv4" });
        const doc = "aeeed9bbccd4d02ee5c0109b86d86835f995330da4c265957d157751f604d404";
        conferir("SigV4 do módulo bate com o exemplo da documentação da AWS", r.ok && r.d.confere === true && r.d.assinatura === doc, r.d);
        conferir("e o crypto do Node calcula a mesma assinatura para o mesmo exemplo", r.ok && assinaturaNode(r.d.url, "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY", "us-east-1") === doc);
        const r2 = { conta: "0123456789abcdef0123456789abcdef", chaveId: "chave-id-teste", segredo: "segredo/R2+teste=123", balde: "pipaverse-downloads", objeto: "instalador/PipaVerso Instalador.exe" };
        await srv("teste_beta", { segredo: SEG_SITE, acao: "r2", config: r2 });
        r = await rpc(TA, "download_link");
        const agoraS = Math.floor(Date.now() / 1000);
        const u = r.ok ? new URL(r.d.url) : null;
        conferir("download_link: URL do R2 com o caminho do instalador e 15 min",
            !!u && u.host === r2.conta + ".r2.cloudflarestorage.com" && u.pathname === "/pipaverse-downloads/instalador/PipaVerso%20Instalador.exe"
            && u.searchParams.get("X-Amz-Expires") === "900" && Math.abs(r.d.expira - agoraS - 900) <= 5, r.d);
        conferir("download_link: assinatura confere com o crypto do Node", !!u && u.searchParams.get("X-Amz-Signature") === assinaturaNode(r.d.url, r2.segredo, "auto"), r.d && r.d.url);
        await srv("teste_beta", { segredo: SEG_SITE, acao: "r2", config: null });
    }

    console.log("== beta: código do beta");
    r = await srv("admin_beta", { acao: "gerar", quantidade: 4, lote: LOTE_TESTE });
    conferir("admin_beta exige o segredo do site", !r.ok, r);
    r = await rpc(TA, "admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 4, lote: LOTE_TESTE });
    conferir("jogador não chama admin_beta nem com o segredo", !r.ok, r);
    r = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 4, lote: "Lote Errado!" });
    conferir("lote com nome inválido é recusado", !r.ok, r);
    r = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 4, lote: LOTE_TESTE });
    const cods = r.ok ? r.d.codigos : [];
    conferir("gera 4 códigos PV-XXXX-XXXX (31 letras e números, sem 0 O 1 I L)",
        cods.length === 4 && cods.every(c => /^PV-[2-9A-HJKMNP-Z]{4}-[2-9A-HJKMNP-Z]{4}$/.test(c)) && new Set(cods).size === 4, r);
    r = await rpc(TA, "beta_ativar", { codigo: "PV-2345-6789" });
    conferir("código que não existe: codigo_invalido", !r.ok && r.status === 400 && r.e.erro === "codigo_invalido", r);
    r = await rpc(TA, "beta_ativar", { codigo: cods[0].toLowerCase().replace(/-/g, "") });
    conferir("ativa o código (aceita minúsculas e sem traço)", r.ok && r.d.ok === true, r);
    r = await rpc(TA, "conta_situacao");
    conferir("conta_situacao: beta true", r.ok && r.d.beta === true, r.d);
    r = await rpc(TA, "conta_estado");
    conferir("com e-mail e beta, as rotas do jogo funcionam", r.ok && r.d.saldo.coins === 2000, r);
    r = await rpc(TA, "beta_ativar", { codigo: cods[1] });
    conferir("conta que já é do beta não gasta outro código", r.ok, r);
    const emailB = "beta.zb." + t + "@teste.pv";
    let TB = await contaConfirmada(emailB, "zb" + t);
    r = await rpc(TB, "beta_ativar", { codigo: cods[0] });
    conferir("código já usado por outra conta: codigo_usado", !r.ok && r.status === 400 && r.e.erro === "codigo_usado", r);
    r = await srv("admin_beta", { segredo: SEG_SITE, acao: "revogar", codigo: cods[2] });
    conferir("admin revoga um código", r.ok && r.d.revogado === "codigo", r);
    r = await rpc(TB, "beta_ativar", { codigo: cods[2] });
    conferir("código revogado: codigo_invalido", !r.ok && r.e.erro === "codigo_invalido", r);
    const chutes = ["PV-2222-2222", "PV-3333-3333", "PV-0000-0000"];
    let chutesOk = true;
    for (const c of chutes) { r = await rpc(TB, "beta_ativar", { codigo: c }); chutesOk = chutesOk && !r.ok && r.e.erro === "codigo_invalido"; }
    conferir("mais 3 chutes errados (5 na hora): codigo_invalido", chutesOk, r);
    r = await rpc(TB, "beta_ativar", { codigo: cods[1] });
    conferir("6ª tentativa na mesma hora, mesmo com código bom: tentativas_esgotadas (429)", !r.ok && r.status === 429 && r.e.erro === "tentativas_esgotadas", r);
    if (MODO_LOCAL) {
        await avancar(61 * 60000);
        r = await rpc(TB, "beta_ativar", { codigo: cods[1] });
        conferir("depois de 1 hora o código bom entra", r.ok, r);
    } else console.log("  (espera de 1 hora dos chutes: só no teste local, com o relógio do beta)");

    console.log("== beta: bilhete do launcher");
    r = await rpc(TA, "launcher_bilhete");
    conferir("launcher_bilhete: bilhete de uso único, 60 s", r.ok && typeof r.d.bilhete === "string" && r.d.bilhete.length > 40 && r.d.expira_em_s === 60, r);
    const bilhete = r.ok ? r.d.bilhete : "";
    r = await pub("bilhete_trocar", { bilhete: bilhete });
    conferir("jogo troca o bilhete pela sessão {token, refresh_token, expira}",
        r.status === 200 && !!r.corpo.token && !!r.corpo.refresh_token && r.corpo.expira > Date.now() / 1000 && idDoToken(r.corpo.token) === idDoToken(TA), r.corpo);
    const sessaoJogo = r.corpo;
    r = await rpc(sessaoJogo.token, "conta_estado");
    conferir("a sessão do bilhete joga", r.ok && r.d.saldo.coins === 2000, r);
    const vrs = sessaoJogo.token ? JSON.parse(Buffer.from(sessaoJogo.token.split(".")[1], "base64url").toString()).vrs : null;
    conferir("a assinatura interna não fica dentro da sessão", !vrs || !vrs.assinatura, vrs);
    r = await http("/v2/account/session/refresh", { method: "POST", headers: { Authorization: BASIC, "Content-Type": "application/json" }, body: JSON.stringify({ token: sessaoJogo.refresh_token }) });
    conferir("o refresh_token do bilhete renova a sessão", r.status === 200 && !!r.corpo.token, r.corpo);
    r = await pub("bilhete_trocar", { bilhete: bilhete });
    conferir("bilhete reusado: bilhete_invalido (403)", r.status === 403 && r.e.erro === "bilhete_invalido", r.corpo);
    r = await pub("bilhete_trocar", { bilhete: idDoToken(TA) + "." + crypto.randomBytes(32).toString("hex") });
    conferir("bilhete forjado: bilhete_invalido", r.status === 403 && r.e.erro === "bilhete_invalido", r.corpo);
    r = await http("/v2/rpc/publico_bilhete_trocar?unwrap", { method: "POST", headers: { Authorization: "Bearer " + TA }, body: JSON.stringify({ bilhete: bilhete }) });
    conferir("rota pública chamada com sessão: rota_publica (403)", r.status === 403 && r.e.erro === "rota_publica", r.corpo);
    r = await http("/v2/rpc/publico_cadastrar?unwrap", { method: "POST", headers: { Authorization: "Bearer " + TA }, body: JSON.stringify(cad({ email: "x." + t + "@teste.pv" })) });
    conferir("cadastrar com sessão também: rota_publica", r.status === 403 && r.e.erro === "rota_publica", r.corpo);
    r = await rpc(TA, "launcher_bilhete");
    const bilhete2 = r.ok ? r.d.bilhete : "";
    if (MODO_LOCAL) await avancar(61000);
    else { console.log("  (esperando 61 s de verdade para o bilhete vencer)"); await esperar(61000); }
    r = await pub("bilhete_trocar", { bilhete: bilhete2 });
    conferir("bilhete vencido (61 s): bilhete_vencido (403)", r.status === 403 && r.e.erro === "bilhete_vencido", r.corpo);
    r = await pub("bilhete_trocar", { bilhete: bilhete2 });
    conferir("e o bilhete vencido também não serve depois", r.status === 403 && r.e.erro === "bilhete_invalido", r.corpo);

    console.log("== beta: fechar e abrir o beta");
    const emailC = "beta.zc." + t + "@teste.pv";
    const TC = await contaConfirmada(emailC, "zc" + t);
    const estadoAntes = await srv("admin_beta", { segredo: SEG_SITE, acao: "estado" });
    conferir("admin_beta estado", estadoAntes.ok && typeof estadoAntes.d.aberto === "boolean", estadoAntes);
    try {
        r = await srv("admin_beta", { segredo: SEG_SITE, acao: "fechar" });
        conferir("admin fecha o beta", r.ok && r.d.aberto === false, r);
        r = await rpc(TA, "conta_estado");
        conferir("beta fechado: rota do jogo recusa (beta_fechado, 403)", !r.ok && r.status === 403 && r.e.erro === "beta_fechado", r);
        r = await rpc(TA, "launcher_bilhete");
        conferir("beta fechado: sem bilhete", !r.ok && r.e.erro === "beta_fechado", r);
        r = await rpc(TC, "beta_ativar", { codigo: cods[3] });
        conferir("beta fechado: não ativa código", !r.ok && r.status === 403 && r.e.erro === "beta_fechado", r);
        r = await rpc(TA, "conta_situacao");
        conferir("conta_situacao mostra o beta fechado", r.ok && r.d.beta_aberto === false && r.d.beta === true, r.d);
    } finally {
        if (!estadoAntes.ok || estadoAntes.d.aberto) await srv("admin_beta", { segredo: SEG_SITE, acao: "abrir" });
    }
    r = await rpc(TA, "conta_estado");
    conferir("beta aberto de novo: joga", r.ok, r);
    r = await rpc(TC, "beta_ativar", { codigo: cods[3] });
    conferir("beta aberto: ativa o código", r.ok, r);

    console.log("== beta: revogar conta e listar");
    r = await srv("admin_beta", { segredo: SEG_SITE, acao: "revogar", email: emailC });
    conferir("admin revoga a conta pelo e-mail", r.ok && r.d.revogado === "conta", r);
    r = await rpc(TC, "conta_estado");
    conferir("conta revogada: sem_beta", !r.ok && r.e.erro === "sem_beta", r);
    const extra = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 1, lote: LOTE_TESTE });
    r = await rpc(TC, "beta_ativar", { codigo: extra.d.codigos[0] });
    conferir("conta revogada não ativa outro código (conta_revogada)", !r.ok && r.status === 403 && r.e.erro === "conta_revogada", r);
    r = await srv("admin_beta", { segredo: SEG_SITE, acao: "listar", lote: LOTE_TESTE });
    const achar = (c) => r.ok ? r.d.codigos.filter(x => x.dica === c.slice(-4) && x.lote === LOTE_TESTE) : [];
    const l0 = achar(cods[0]), l2 = achar(cods[2]), l3 = achar(cods[3]);
    conferir("listar: lote, usado, por quem e quando",
        l0.some(x => x.usado && x.por && x.por.email === emailA && x.por.apelido === nomeA && x.quando > 0 && !x.revogado), l0);
    conferir("listar: código revogado sem uso e código da conta revogada", l2.some(x => x.revogado && !x.usado) && l3.some(x => x.revogado && x.usado && x.por.email === emailC), { l2, l3 });
    conferir("listar não mostra nenhum código em claro", r.ok && JSON.stringify(r.d).indexOf(cods[0]) < 0);

    console.log("== beta: esqueci a senha");
    r = await pub("senha_esqueci", { email: "ninguem." + t + "@teste.pv" });
    conferir("senha_esqueci com e-mail sem conta: ok (não revela)", r.status === 200 && r.corpo.ok === true, r.corpo);
    r = await pub("senha_esqueci", { email: emailB });
    conferir("senha_esqueci: ok", r.status === 200 && r.corpo.ok === true, r.corpo);
    const codSenha = await lerCodigo(emailB, "senha");
    r = await pub("senha_trocar", { email: emailB, codigo: String((+codSenha + 1) % 1000000).padStart(6, "0"), senha_nova: "senha-nova-456" });
    conferir("senha_trocar com código errado: codigo_invalido", r.status === 400 && r.e.erro === "codigo_invalido", r.corpo);
    r = await pub("senha_trocar", { email: emailB, codigo: codSenha, senha_nova: "curta" });
    conferir("senha_trocar com senha curta: senha_curta", r.status === 400 && r.e.erro === "senha_curta", r.corpo);
    r = await pub("senha_trocar", { email: emailB, codigo: codSenha, senha_nova: "senha-nova-456" });
    conferir("senha_trocar com o código certo: ok", r.status === 200 && r.corpo.ok === true, r.corpo);
    r = await rpc(TB, "conta_situacao");
    conferir("trocar a senha derruba as sessões abertas", !r.ok && r.status === 401, r);
    conferir("senha velha não entra mais", (await login(emailB, SENHA, false)).status !== 200);
    r = await login(emailB, "senha-nova-456", false);
    conferir("senha nova entra", r.status === 200 && !!r.corpo.token, r.corpo);
    r = await pub("senha_trocar", { email: emailB, codigo: codSenha, senha_nova: "outra-senha-789" });
    conferir("o código da senha não serve duas vezes", r.status === 400 && (r.e.erro === "codigo_vencido" || r.e.erro === "codigo_invalido"), r.corpo);
    // alguém cadastrou o e-mail de outra pessoa e não confirmou: o dono recupera pela senha (o código chega nele)
    const emailD = "beta.zd." + t + "@teste.pv";
    await pub("cadastrar", cad({ apelido: "zd" + t, email: emailD }));
    await pub("senha_esqueci", { email: emailD });
    r = await pub("senha_trocar", { email: emailD, codigo: await lerCodigo(emailD, "senha"), senha_nova: "dono-de-verdade-1" });
    conferir("e-mail cadastrado por outro e não confirmado: o dono recupera pela senha", r.status === 200 && (await login(emailD, "dono-de-verdade-1", false)).status === 200, r.corpo);

    console.log("== beta: tentativas do código do e-mail");
    const emailE = "beta.ze." + t + "@teste.pv";
    await pub("cadastrar", cad({ apelido: "ze" + t, email: emailE }));
    let cod = await lerCodigo(emailE, "confirmar");
    const errado = String((+cod + 7) % 1000000).padStart(6, "0");
    let todosInvalidos = true;
    for (let i = 0; i < 5; i++) { r = await pub("confirmar_email", { email: emailE, codigo: errado }); todosInvalidos = todosInvalidos && r.e.erro === "codigo_invalido"; }
    conferir("5 tentativas erradas: codigo_invalido", todosInvalidos, r.corpo);
    r = await pub("confirmar_email", { email: emailE, codigo: cod });
    conferir("6ª tentativa, mesmo certa: tentativas_esgotadas (429)", r.status === 429 && r.e.erro === "tentativas_esgotadas", r.corpo);
    if (MODO_LOCAL) {
        console.log("== beta: validade do código do e-mail e limites de envio (relógio do beta)");
        await avancar(61000);
        r = await pub("reenviar_codigo", { email: emailE });
        conferir("depois de 1 minuto pode pedir outro código (2º do dia)", r.status === 200, r.corpo);
        cod = await lerCodigo(emailE, "confirmar");
        await avancar(31 * 60000);
        r = await pub("confirmar_email", { email: emailE, codigo: cod });
        conferir("código com mais de 30 min: codigo_vencido", r.status === 400 && r.e.erro === "codigo_vencido", r.corpo);
        let enviosOk = true;
        for (let i = 3; i <= 5; i++) { r = await pub("reenviar_codigo", { email: emailE }); enviosOk = enviosOk && r.status === 200; await avancar(61000); }
        conferir("3º, 4º e 5º código do dia saem (1 por minuto)", enviosOk, r.corpo);
        r = await pub("reenviar_codigo", { email: emailE });
        conferir("6º código no mesmo dia: limite_diario (429)", r.status === 429 && r.e.erro === "limite_diario", r.corpo);
        r = await pub("confirmar_email", { email: emailE, codigo: await lerCodigo(emailE, "confirmar") });
        conferir("o último código confirma o e-mail", r.status === 200, r.corpo);
        await srv("teste_beta", { segredo: SEG_SITE, acao: "relogio", agora: null });
    } else console.log("  (validade de 30 min, 5 tentativas no e-mail e 5 códigos por dia: só no teste local, com o relógio do beta)");
}

/**
 * Modo Online, decisões de 01/12/2026: apelidos reservados do Digo, mochila só pela missão de boas-vindas (uma vez), catálogo
 * novo das lojas (peças da Reelo Wear, roupas Genies grátis, cores do carretel, pipa grátis) e moderação nos 4 níveis.
 */
/** Credencial do Google só para o teste local (TESTE_RELOGIO=1): {sub,email,email_verified,name} assinado com o SEGREDO_SITE. */
function credGoogle(dados, assinaturaErrada) {
    const meio = Buffer.from(JSON.stringify(dados)).toString("base64url");
    const ass = crypto.createHmac("sha256", SEG_SITE).update("google|" + meio).digest("hex");
    return "pv-teste-google." + meio + "." + (assinaturaErrada ? ass.replace(/^./, c => c === "a" ? "b" : "a") : ass);
}

async function testarGoogle(t) {
    console.log("== login com o Google (site)");
    if (!MODO_LOCAL) { console.log("  (só no teste local: precisa de credencial de teste)"); return; }
    const sub = String(t) + "01", email = "google.g." + t + "@teste.pv";
    const cred = credGoogle({ sub: sub, email: email, email_verified: true, name: "Gê" });
    let r = await pub("google", { credencial: credGoogle({ sub: sub, email: email, email_verified: true }, true) });
    conferir("credencial forjada: google_invalido (400)", r.status === 400 && r.e.erro === "google_invalido", r.corpo);
    r = await pub("google", { credencial: credGoogle({ sub: sub + "9", email: "x" + email, email_verified: false }) });
    conferir("e-mail do Google não verificado: google_email", r.status === 400 && r.e.erro === "google_email", r.corpo);
    r = await pub("google", { credencial: cred });
    conferir("Google novo sem dados: google_completar (o site pede apelido, nascimento e aceite)", r.status === 400 && r.e.erro === "google_completar", r.corpo);
    r = await pub("google", { credencial: cred, apelido: "g" + t, nascimento: "2012-01-01", aceite: true });
    conferir("Google novo com menos da idade mínima: idade_minima", r.status === 400 && r.e.erro === "idade_minima", r.corpo);
    r = await pub("google", { credencial: cred, apelido: "g" + t, nascimento: "1990-01-01" });
    conferir("Google novo sem aceite: aceite_obrigatorio", r.status === 400 && r.e.erro === "aceite_obrigatorio", r.corpo);
    r = await pub("google", { credencial: cred, apelido: "g" + t, nascimento: "1990-01-01", aceite: true });
    conferir("Google novo completo: conta criada e sessão {token, refresh_token}", r.status === 200 && !!r.corpo.token && !!r.corpo.refresh_token && r.corpo.nova === true, r.corpo);
    const TG = r.corpo.token, idG = TG ? idDoToken(TG) : "";
    const credOutroGoogle = credGoogle({ sub: sub + "9", email: "google.dup." + t + "@teste.pv", email_verified: true });
    r = await pub("google", { credencial: credOutroGoogle, apelido: ("g" + t).toUpperCase(), nascimento: "1990-01-01", aceite: true });
    conferir("novo Google não reutiliza apelido já cadastrado, mesmo com outra caixa", r.status === 400 && r.e.erro === "apelido_invalido", r.corpo);
    r = await rpc(TG, "conta_situacao");
    conferir("conta do Google já nasce com e-mail confirmado e o apelido escolhido", r.ok && r.d.email_confirmado === true && r.d.apelido === "g" + t, r);
    r = await pub("google", { credencial: cred });
    conferir("entrar de novo com o mesmo Google: mesma conta, sem pedir dados", r.status === 200 && r.corpo.nova === false && idDoToken(r.corpo.token) === idG, r.corpo);
    r = await http("/v2/rpc/publico_google?unwrap", { method: "POST", headers: { Authorization: "Bearer " + TG }, body: JSON.stringify({ credencial: cred }) });
    conferir("rota /publico/google com sessão: rota_publica", r.status === 403 && r.e.erro === "rota_publica", r.corpo);
    // conta de e-mail e senha que já existe: o Google com o mesmo e-mail entra nela
    const emailE = "google.e." + t + "@teste.pv";
    const TE = await contaConfirmada(emailE, "ge" + t, "1990-01-01");
    r = await pub("google", { credencial: credGoogle({ sub: String(t) + "02", email: emailE, email_verified: true }) });
    conferir("Google com o e-mail de uma conta que já existe: entra nela (liga o Google)", r.status === 200 && r.corpo.nova === false && idDoToken(r.corpo.token) === idDoToken(TE), r.corpo);
    // launcher: conta do Google define a senha em "Esqueci a senha" e entra com e-mail e senha
    await pub("senha_esqueci", { email: email });
    const cod = await lerCodigo(email, "senha");
    r = await pub("senha_trocar", { email: email, codigo: cod, senha_nova: SENHA });
    conferir("conta do Google define senha pelo Esqueci a senha", r.status === 200, r.corpo);
    r = await login(email, SENHA, false);
    conferir("e entra no launcher com e-mail e senha (mesma conta)", r.status === 200 && idDoToken(r.corpo.token) === idG, r.corpo);
    r = await http("/v2/account/authenticate/google?create=true", { method: "POST", headers: { Authorization: BASIC, "Content-Type": "application/json" }, body: JSON.stringify({ token: "qualquer" }) });
    conferir("login Google direto no Nakama (sem idade e termos): recusado", r.status !== 200, r.status);
}

async function testarOnline(t) {
    // relógio do servidor: no teste local adianta pela rota teste_beta; no servidor de verdade espera de verdade
    const adiantar = async (ms) => {
        if (MODO_LOCAL) return (await srv("teste_beta", { segredo: SEG_SITE, acao: "relogio", agora: Date.now() + ms })).ok;
        await esperar(ms); return true;
    };
    const relogioNormal = async () => { if (MODO_LOCAL) await srv("teste_beta", { segredo: SEG_SITE, acao: "relogio", agora: null }); };
    const mod = (acao, email, extra) => srv("admin_moderar", Object.assign({ segredo: SEG_SITE, acao: acao, email: email, quem: "teste-integracao", motivo: "teste automático" }, extra || {}));
    const quantos = (lista, id) => lista.filter(x => x === id).length;

    console.log("== apelidos reservados (Digo do Rélo)");
    const reservados = ["Digo do Rélo", "Digo do Relo", "DigoDoRelo", "Digo", "Rélo", "D1g0 d0 R3l0", "digo_do.relo", "D i g o", "Digo123", "DIGO-DO-RÉLO", "Reelo", "Diiigo", "xDigoDoRelox"];
    for (let i = 0; i < reservados.length; i++) {
        const r = await pub("cadastrar", { apelido: reservados[i], email: "reservado." + i + "." + t + "@teste.pv", senha: SENHA, nascimento: "1990-01-01", aceite: true, turnstile: tokenTeste() });
        conferir("cadastro recusa o apelido reservado " + JSON.stringify(reservados[i]), r.status === 400 && r.e.erro === "apelido_reservado", r.corpo);
    }
    let r = await pub("cadastrar", { apelido: "Rodrigo da Vila", email: "rodrigo." + t + "@teste.pv", senha: SENHA, nascimento: "1990-01-01", aceite: true, turnstile: tokenTeste() });
    conferir("apelido parecido mas livre passa (Rodrigo da Vila)", r.status === 200, r.corpo);
    const emailN = "nomes." + t + "@teste.pv";
    let N = await contaBeta(emailN, "n" + t);
    r = await rpc(N, "conta_apoiador_telefone");
    conferir("telefone do apoiador começa vazio", r.ok && r.d.telefone === "" && r.d.conviteWhatsapp === false, r);
    r = await rpc(N, "conta_apoiador_telefone", { telefone: "(11) 91234-5678", conviteWhatsapp: true });
    conferir("telefone do apoiador salva normalizado com consentimento", r.ok && r.d.telefone === "+5511912345678" && r.d.conviteWhatsapp === true, r);
    r = await rpc(N, "conta_apoiador_telefone");
    conferir("telefone do apoiador persiste na conta", r.ok && r.d.telefone === "+5511912345678" && r.d.conviteWhatsapp === true, r);
    r = await rpc(N, "conta_apoiador_telefone", { telefone: "00000000000", conviteWhatsapp: true });
    conferir("telefone inválido do apoiador é recusado", !r.ok, r);
    r = await rpc(N, "conta_apoiador_telefone", { remover: true });
    conferir("apagar telefone do apoiador remove o dado e o consentimento", r.ok && r.d.telefone === "" && r.d.conviteWhatsapp === false, r);
    const trocarApelido = (tok, nome) => http("/v2/account", { method: "PUT", headers: { Authorization: "Bearer " + tok, "Content-Type": "application/json" }, body: JSON.stringify({ display_name: nome }) });
    r = await trocarApelido(N, "rODRIGO DA vILA");
    conferir("PUT /v2/account não permite reutilizar apelido de outra conta (ignora maiúsculas)", r.status !== 200, r.corpo);
    r = await trocarApelido(N, "Digo do Rélo");
    conferir("troca de apelido recusa 'Digo do Rélo'", r.status !== 200, r.corpo);
    r = await trocarApelido(N, "D.i.g.o_D.o_R.e.l.o");
    conferir("troca de apelido recusa o disfarce com pontos e underline", r.status !== 200, r.corpo);
    r = await mod("oficial", emailN, { ligar: true });
    conferir("moderar marca a conta oficial", r.ok && r.d.registro.ligar === true, r);
    r = await trocarApelido(N, "Digo do Rélo");
    conferir("conta oficial pode usar o apelido reservado", r.status === 200, r.corpo);
    await mod("oficial", emailN, { ligar: false });

    console.log("== mochila: conta nova sem mochila, missão de boas-vindas uma vez só");
    const emailM = "mochila." + t + "@teste.pv";
    const M = await contaBeta(emailM, "m" + t);
    r = await rpc(M, "conta_estado");
    conferir("conta nova do online começa sem mochila (nem a básica nem a coelhinho, bag vazia)", r.ok && r.d.temMochila === false && r.d.visual.bag === ""
        && r.d.itens.indexOf("mochila_azul_laranja") < 0 && r.d.itens.indexOf("mochila_kawaii") < 0, r.d && { itens: r.d.itens, visual: r.d.visual });
    conferir("o resto do inventário inicial é o de hoje (pipa branca, linha 50, pipa e carretel)", r.ok && r.d.itens.indexOf("pipa_branca") >= 0 && r.d.itens.indexOf("linha_50") >= 0
        && r.d.equip.itens.length === 8 && r.d.saldo.coins === 2000 && r.d.saldo.rubis === 300, r.d);
    conferir("boas-vindas ainda não aceita", r.ok && r.d.boasVindas.aceita === false && r.d.boasVindas.concluida === false, r.d && r.d.boasVindas);
    r = await rpc(M, "equipar", { bag: "mochila_azul_laranja" });
    conferir("não veste a mochila que não tem", !r.ok, r);
    r = await rpc(M, "loja_comprar", { item: "mochila_azul_laranja", moeda: "coins", pedidoId: "m-c0" });
    conferir("a mochila básica não se compra", !r.ok, r);
    r = await rpc(M, "loja_comprar", { item: "mochila_montblank", moeda: "coins", pedidoId: "m-c1" });
    conferir("sem a mochila básica, nenhuma outra mochila (mensagem da missão)", !r.ok && /boas-vindas/.test(r.erro), r);
    r = await rpc(M, "loja_comprar", { item: "mochila_kawaii", moeda: "coins", pedidoId: "m-c2" });
    conferir("nem a coelhinho de graça antes da missão", !r.ok, r);
    r = await rpc(M, "boas_vindas_concluir");
    conferir("concluir sem aceitar é recusado (missão é de quem aceitou)", !r.ok && /Dona Cida/.test(r.erro), r);
    r = await rpc(M, "boas_vindas_aceitar");
    conferir("aceita a missão de boas-vindas", r.ok && r.d.boasVindas.aceita === true && r.d.boasVindas.faltamSegundos > 0, r);
    r = await rpc(M, "boas_vindas_concluir");
    conferir("concluir logo depois de aceitar é recusado (falta buscar a encomenda)", !r.ok && /encomenda/.test(r.erro), r);
    conferir("relógio adiantado 61 s", await adiantar(61000));
    r = await rpc(M, "boas_vindas_concluir");
    conferir("concluiu: ganha a mochila básica e já sai vestindo", r.ok && r.d.recebida === true && r.d.visual.bag === "mochila_azul_laranja" && quantos(r.d.itens, "mochila_azul_laranja") === 1, r);
    r = await rpc(M, "boas_vindas_concluir");
    conferir("concluir de novo não dá outra mochila", r.ok && r.d.recebida === false && quantos(r.d.itens, "mochila_azul_laranja") === 1, r);
    await rpc(M, "boas_vindas_aceitar");
    r = await rpc(M, "conta_estado");
    conferir("conta_estado: tem mochila, missão concluída, uma mochila só, saldo igual", r.ok && r.d.temMochila === true && r.d.boasVindas.concluida === true
        && quantos(r.d.itens, "mochila_azul_laranja") === 1 && r.d.saldo.coins === 2000, r.d);
    await relogioNormal();
    r = await rpc(M, "loja_comprar", { item: "mochila_kawaii", moeda: "coins", pedidoId: "m-c3" });
    conferir("com a mochila básica, a coelhinho se pega de graça", r.ok && r.d.comprado === true && r.d.saldo.coins === 2000 && r.d.itens.indexOf("mochila_kawaii") >= 0, r);
    r = await rpc(M, "loja_comprar", { item: "mochila_montblank", moeda: "coins", pedidoId: "m-c4", equipar: true });
    conferir("compra a mochila preta (90) e já veste", r.ok && r.d.comprado === true && r.d.saldo.coins === 1910 && r.d.visual.bag === "mochila_montblank", r);

    console.log("== missões A roda da Vila (missoes.ts): liberação em ordem, conferência e prêmio uma vez só");
    const R = await contaBeta("roda." + t + "@teste.pv", "r" + t);
    let atraso = 0;
    const passa = async (seg) => { atraso += seg * 1000; return adiantar(atraso); };
    const linhas2 = (eq) => eq.itens.filter(i => i.tipo === "linha" && i.nivel === 2 && i.metros === 60 && i.origem === "missao" && !i.dentro).length;
    r = await rpc(R, "conta_estado");
    conferir("conta nova do online: sem tutorial do Digo e a M01 liberada", r.ok && r.d.rodaVila && !("tutorialFeito" in r.d.rodaVila) && r.d.rodaVila.etapa === 1 && r.d.rodaVila.emAndamento === false, r.d && r.d.rodaVila);
    const coins0 = r.ok ? r.d.saldo.coins : 0;
    r = await rpc(R, "missoes_concluir", { missao: 1 });
    conferir("concluir sem aceitar é recusado", !r.ok && /Otávio/.test(r.erro), r);
    r = await rpc(R, "missoes_aceitar", { missao: 2 });
    conferir("a M02 não se aceita antes da M01", !r.ok && /liberada/.test(r.erro), r);
    r = await rpc(R, "missoes_aceitar", { missao: 1 });
    conferir("aceita a M01", r.ok && r.d.rodaVila.emAndamento === true, r);
    r = await rpc(R, "missoes_concluir", { missao: 1 });
    conferir("concluir a M01 logo depois de aceitar é recusado", !r.ok, r);
    r = await rpc(R, "missoes_progresso", { missao: 1, objetivo: 0, parou: true });
    conferir("saiu do relô: a M01 volta a ficar só liberada", r.ok && r.d.rodaVila.emAndamento === false && r.d.rodaVila.etapa === 1, r);
    await rpc(R, "missoes_aceitar", { missao: 1 });
    conferir("relógio adiantado 46 s", await passa(46));
    r = await rpc(R, "missoes_concluir", { missao: 1 });
    conferir("M01: +100 coins e a linha nível 2 (60 m) avulsa; a M02 liberada", r.ok && r.d.pago === true && r.d.saldo.coins === coins0 + 100 && linhas2(r.d.equip) === 1 && r.d.rodaVila.etapa === 2, r);
    r = await rpc(R, "missoes_concluir", { missao: 1 });
    conferir("concluir a M01 de novo não paga nem dá outra linha", r.ok && r.d.pago === false && r.d.saldo.coins === coins0 + 100 && linhas2(r.d.equip) === 1, r);
    await rpc(R, "missoes_aceitar", { missao: 2 });
    await passa(9);
    r = await rpc(R, "missoes_concluir", { missao: 2 });
    conferir("M02 sem o ponto do voo de teste é recusada", !r.ok && /voo de teste/.test(r.erro), r);
    r = await rpc(R, "missoes_concluir", { missao: 2, pontoRoda: { x: 3.5, y: 13, z: -90 } });
    conferir("M02: +60 e o ponto da roda gravado", r.ok && r.d.pago === true && r.d.saldo.coins === coins0 + 160 && r.d.rodaVila.pontoRoda && r.d.rodaVila.pontoRoda.z === -90, r);
    await rpc(R, "missoes_aceitar", { missao: 3 });
    await passa(4);
    r = await rpc(R, "missoes_concluir", { missao: 3, estampa: "estampa_que_nao_existe" });
    conferir("M03 com estampa desconhecida é recusada", !r.ok, r);
    r = await rpc(R, "missoes_concluir", { missao: 3, estampa: "estampa_vila_verde_rosa" });
    conferir("M03: +50 e a estampa vira skin do jogador", r.ok && r.d.pago === true && r.d.saldo.coins === coins0 + 210 && r.d.equip.skins.indexOf("estampa_vila_verde_rosa") >= 0, r);
    r = await rpc(R, "pipa_skin_aplicar", { skin: "estampa_vila_verde_rosa" });
    conferir("a estampa se aplica na pipa equipada (grátis)", r.ok && r.d.equip.itens.some(i => i.skin === "estampa_vila_verde_rosa"), r);
    r = await rpc(R, "pipa_skin_aplicar", { skin: "estampa_vila_laranja_azul" });
    conferir("estampa que não ganhou não se aplica", !r.ok, r);
    await rpc(R, "missoes_aceitar", { missao: 4 });
    r = await rpc(R, "missoes_progresso", { missao: 4, objetivo: 1, convites: [true, false] });
    conferir("M04: o primeiro convite fica gravado sozinho", r.ok && r.d.rodaVila.convites[0] === true && r.d.rodaVila.convites[1] === false, r);
    await passa(21);
    r = await rpc(R, "missoes_concluir", { missao: 4, convites: [false, false] });
    conferir("M04 com um convite só é recusada (e o feito não se desfaz)", !r.ok && /turmas/.test(r.erro), r);
    r = await rpc(R, "missoes_concluir", { missao: 4, convites: [false, true] });
    conferir("M04: os dois convites, +70", r.ok && r.d.pago === true && r.d.saldo.coins === coins0 + 280 && r.d.rodaVila.convites[0] && r.d.rodaVila.convites[1], r);
    await rpc(R, "missoes_aceitar", { missao: 5 });
    await passa(16);
    r = await rpc(R, "missoes_concluir", { missao: 5, posicoes: [{ x: 0, y: 13, z: -90 }, { x: 2, y: 13, z: -90 }, { x: 10, y: 13, z: -90 }] });
    conferir("M05 com dois pontos de largada colados é recusada", !r.ok && /perto demais/.test(r.erro), r);
    r = await rpc(R, "missoes_concluir", { missao: 5, posicoes: [{ x: 0, y: 13, z: -90 }, { x: 7, y: 13, z: -90 }, { x: -7, y: 13, z: -90 }] });
    conferir("M05: três pontos distintos, +90", r.ok && r.d.pago === true && r.d.saldo.coins === coins0 + 370 && r.d.rodaVila.posicoes.length === 3, r);
    await rpc(R, "missoes_aceitar", { missao: 6 });
    await passa(16);
    r = await rpc(R, "missoes_concluir", { missao: 6 });
    conferir("M06: +150 e o emblema; arco completo (520 no total)", r.ok && r.d.pago === true && r.d.saldo.coins === coins0 + 520 && quantos(r.d.itens, "missao_emblema_roda_vila") === 1 && r.d.rodaVila.etapa === 7, r);
    r = await rpc(R, "missoes_concluir", { missao: 6 });
    conferir("concluir a M06 de novo não paga nem duplica o emblema", r.ok && r.d.pago === false && r.d.saldo.coins === coins0 + 520 && quantos(r.d.itens, "missao_emblema_roda_vila") === 1, r);
    r = await rpc(R, "missoes_aceitar", { missao: 1 });
    conferir("missão já feita não se aceita de novo", !r.ok, r);
    r = await rpc(R, "conta_estado");
    conferir("conta_estado: as seis concluídas e pagas, saldo +520, uma linha nível 2", r.ok && r.d.rodaVila.concluidas.length === 6 && r.d.rodaVila.pagas.length === 6
        && r.d.saldo.coins === coins0 + 520 && linhas2(r.d.equip) === 1, r.d && r.d.rodaVila);
    await relogioNormal();

    console.log("== catálogo novo das lojas");
    r = await rpc(M, "loja_comprar", { item: "ReeloWear/Camiseta_J1", moeda: "coins", pedidoId: "m-p1" });
    conferir("peça da Reelo Wear (Camiseta J1, 60) está no catálogo com o preço do jogo", r.ok && r.d.comprado === true && r.d.saldo.coins === 1850 && r.d.itens.indexOf("ReeloWear/Camiseta_J1") >= 0, r);
    r = await rpc(M, "loja_comprar", { item: "ReeloWear/Tenis_T1", moeda: "coins", pedidoId: "m-p2" });
    conferir("tênis T1 custa 120 como no jogo", r.ok && r.d.saldo.coins === 1730, r);
    r = await rpc(M, "loja_comprar", { item: "roupa_shirt_2_ad", moeda: "coins", pedidoId: "m-g0", equipar: true });
    conferir("roupa Genies se pega de graça e veste em cima", r.ok && r.d.saldo.coins === 1730 && r.d.visual.roupaCima === "roupa_shirt_2_ad", r);
    r = await rpc(M, "loja_comprar", { item: "roupa_pants_1_ad", moeda: "coins", pedidoId: "m-g1", equipar: true });
    conferir("calça Genies veste embaixo", r.ok && r.d.visual.roupaBaixo === "roupa_pants_1_ad" && r.d.visual.roupaCima === "roupa_shirt_2_ad", r);
    r = await rpc(M, "loja_comprar", { item: "roupa_dress_1_ad", moeda: "coins", pedidoId: "m-g2", equipar: true });
    conferir("vestido ocupa cima e baixo", r.ok && r.d.visual.roupaCima === "roupa_dress_1_ad" && r.d.visual.roupaBaixo === "", r);
    r = await rpc(M, "loja_comprar", { item: "roupa_pants_1_ad", moeda: "coins", pedidoId: "m-g3" });
    conferir("o mesmo item não se pega duas vezes", !r.ok, r);
    r = await rpc(M, "carretel_cor_comprar", { cor: "azul", pedidoId: "m-cc1" });
    conferir("cor do carretel azul: 100 Coins e já equipa", r.ok && r.d.comprado === true && r.d.saldo.coins === 1630 && r.d.equip.corCarretel === "azul" && r.d.equip.coresCarretel.indexOf("azul") >= 0, r);
    r = await rpc(M, "carretel_cor_comprar", { cor: "azul", pedidoId: "m-cc1" });
    conferir("mesmo pedidoId da cor não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1630, r);
    r = await rpc(M, "carretel_cor_comprar", { cor: "azul", pedidoId: "m-cc2" });
    conferir("cor que já é sua não se compra de novo", !r.ok, r);
    r = await rpc(M, "carretel_cor_equipar", { cor: "rosa" });
    conferir("não equipa cor que não comprou", !r.ok, r);
    r = await rpc(M, "carretel_cor_equipar", { cor: "branco" });
    conferir("a de fábrica (branco) é de todo mundo", r.ok && r.d.equip.corCarretel === "branco", r);
    r = await rpc(M, "equip_pipa_gratis", { pedidoId: "m-pg1" });
    conferir("pipa grátis só para quem ficou sem pipa", !r.ok && /já tem pipa/.test(r.erro), r);
    r = await rpc(M, "loja_comprar_equip", { tipo: "vela", nivel: 1, moeda: "coins", pedidoId: "m-eq1" });
    conferir("compra de peça devolve o equipamento inteiro", r.ok && r.d.comprado === true && Array.isArray(r.d.equip.itens) && r.d.equip.itens.length === 9, r);

    console.log("== pipa cortada caída no mapa (02/12/2026, item 07)");
    {
        const emailO = "outro." + t + "@teste.pv";
        const O = await contaBeta(emailO, "o" + t);
        const idM = idDoToken(M);
        r = await rpc(M, "conta_estado");
        const pipaM = r.d.equip.pipa;
        r = await rpc(M, "equip_pipa_caiu", { pedidoId: "m-cai1", x: 10, y: 1, z: 20 });
        conferir("pipa cortada sai do equipamento e fica no chão com prazo", r.ok && r.d.equip.pipa === "" && r.d.equip.itens.find(i => i.uid === pipaM).local === "chao" && r.d.fim > Date.now() / 1000, r);
        r = await rpc(M, "equip_pipa_gratis", { pedidoId: "m-pg2" });
        conferir("com a cortada no chão a loja dá a pipa grátis (ignorar e seguir jogando)", r.ok && r.d.pipa && r.d.equip.pipa === r.d.pipa.uid, r);
        r = await rpc(O, "pipa_chao_lista", {});
        conferir("caída dentro do prazo não aparece para os outros", r.ok && !r.d.pipas.some(p => p.uid === pipaM && p.dono === idM), r);
        r = await rpc(O, "pipa_chao_pegar_outro", { pedidoId: "o-pg0", dono: idM, uid: pipaM });
        conferir("outro jogador não pega dentro do prazo", !r.ok && /tempo/.test(r.erro), r);
        r = await rpc(M, "equip_pipa_chao_pegar", { pedidoId: "m-cp1", uid: pipaM });
        conferir("o dono pega a dele de volta (bag ou baú, inteira)", r.ok && ["bag", "bau"].indexOf(r.d.destino) >= 0 && r.d.equip.itens.find(i => i.uid === pipaM).local === r.d.destino, r);
        // de novo, agora com o prazo vencido (prazoTeste só no servidor de teste)
        r = await rpc(M, "equip_pipa_caiu", { pedidoId: "m-cai2", uid: pipaM, x: 11, y: 1, z: 21, prazoTeste: 0 });
        const vencido = r.ok && r.d.fim <= Date.now() / 1000 + 1;
        conferir("pipa cai de novo", r.ok, r);
        if (MODO_LOCAL && vencido) {
            r = await rpc(O, "pipa_chao_lista", {});
            conferir("vencido o prazo, a caída aparece para os outros jogadores", r.ok && r.d.pipas.some(p => p.uid === pipaM && p.dono === idM), r);
            const antesO = (await rpc(O, "conta_estado")).d.equip.itens.length;
            r = await rpc(O, "pipa_chao_pegar_outro", { pedidoId: "o-pg1", dono: idM, uid: pipaM });
            conferir("outro jogador pega: ganha a quadrada no nível grátis", r.ok && r.d.pipa && r.d.pipa.origem === "achada_no_chao" && r.d.pipa.nivel >= 1 && r.d.pipa.nivel <= 9 && r.d.equip.itens.length === antesO + 6, r);
            r = await rpc(O, "pipa_chao_pegar_outro", { pedidoId: "o-pg2", dono: idM, uid: pipaM });
            conferir("a mesma caída não se pega duas vezes", !r.ok, r);
            r = await rpc(M, "conta_estado");
            conferir("o dono perdeu a pipa (a coleção de skins continua dele)", r.ok && !r.d.equip.itens.some(i => i.uid === pipaM || i.dentro === pipaM) && Array.isArray(r.d.equip.skins), r.d && r.d.equip);
            r = await rpc(M, "equip_pipa_chao_pegar", { pedidoId: "m-cp2", uid: pipaM });
            conferir("o dono não pega a que outro levou", !r.ok && /levou/.test(r.erro), r);
        } else conferir("(prazo curto só no teste local: parte do outro jogador não roda aqui)", true);
        r = await rpc(M, "equip_pipa_caiu", { pedidoId: "m-cai3", x: 1e9, y: 0, z: 0 });
        conferir("posição absurda é recusada", !r.ok, r);
    }

    console.log("== moderação: aviso, silêncio, suspensão e banimento");
    r = await srv("admin_moderar", { segredo: SEG_CIDADE, acao: "avisar", email: emailM, quem: "x", motivo: "x" });
    conferir("moderar exige o segredo do site", !r.ok, r);
    r = await mod("avisar", emailM, { motivo: "linguagem no chat" });
    conferir("avisar", r.ok && r.d.registro.acao === "avisar", r);
    r = await rpc(M, "conta_estado");
    conferir("o aviso aparece no jogo (conta_estado.moderacao)", r.ok && r.d.moderacao.avisos.length === 1 && r.d.moderacao.avisos[0].motivo === "linguagem no chat", r.d && r.d.moderacao);
    await rpc(M, "moderacao_avisos_lidos");
    r = await rpc(M, "conta_estado");
    conferir("aviso lido some", r.ok && r.d.moderacao.avisos.length === 0, r.d && r.d.moderacao);
    // silêncio no chat
    let sock = await socket(M);
    let m = await sock.enviar({ channel_join: { target: "cidade:18mais:mod" + (t % 100000), type: 1, persistence: false, hidden: false } });
    const canal = m.channel && m.channel.id;
    m = await sock.enviar({ channel_message_send: { channel_id: canal, content: JSON.stringify({ texto: "oi pessoal" }) } });
    conferir("antes do silêncio o chat manda", !!canal && !m.error, m);
    r = await mod("silenciar", emailM, { horas: 2, motivo: "spam no chat" });
    conferir("silenciar 2 h", r.ok && r.d.estado.silenciadoAte > Date.now() + 3600000, r);
    m = await sock.enviar({ channel_message_send: { channel_id: canal, content: JSON.stringify({ texto: "oi de novo" }) } });
    conferir("silenciado não manda mensagem", !!m.error, m);
    r = await rpc(M, "conta_estado");
    conferir("silenciado continua jogando e vê o prazo", r.ok && r.d.moderacao.silenciadoAte > 0, r.d && r.d.moderacao);
    await mod("silenciar", emailM, { horas: 0, motivo: "fim do silêncio" });
    m = await sock.enviar({ channel_message_send: { channel_id: canal, content: JSON.stringify({ texto: "voltei" }) } });
    conferir("silêncio tirado: manda de novo", !m.error, m);
    sock.fechar();
    // suspensão
    r = await mod("suspender", emailM, { dias: 3, motivo: "brigas repetidas" });
    conferir("suspender 3 dias", r.ok && r.d.estado.suspensoAte > Date.now() + 2 * 86400000, r);
    r = await rpc(M, "conta_estado");
    conferir("suspensa: a sessão aberta cai", !r.ok, r);
    r = await login(emailM, SENHA, false);
    conferir("suspensa: login do launcher recusado (conta_suspensa) com a data", r.status === 403 && r.e.erro === "conta_suspensa" && /suspensa até/.test(r.e.mensagem), r.corpo);
    if (MODO_LOCAL) {
        conferir("relógio adiantado 4 dias", await adiantar(4 * 86400000));
        r = await login(emailM, SENHA, false);
        conferir("passou o prazo: entra de novo", r.status === 200 && !!r.corpo.token, r.corpo);
        await relogioNormal();
    }
    r = await mod("suspender", emailM, { dias: 0, motivo: "suspensão encerrada" });
    r = await login(emailM, SENHA, false);
    conferir("suspensão tirada: entra de novo", r.status === 200 && !!r.corpo.token, r.corpo);
    let M2 = r.corpo.token;
    r = await rpc(M2, "conta_estado");
    const antesBan = r.ok ? r.d : null;
    conferir("antes do banimento a conta tem Coins, Rubis e itens", !!antesBan && antesBan.saldo.coins > 0 && antesBan.saldo.rubis > 0 && antesBan.itens.indexOf("ReeloWear/Camiseta_J1") >= 0, antesBan && antesBan.saldo);
    // banimento por trapaça: perde tudo
    r = await mod("banir", emailM, { tipo: "xyz", motivo: "teste" });
    conferir("banir exige o tipo (trapaca, fraude, conduta)", !r.ok, r);
    r = await mod("banir", emailM, { tipo: "trapaca", motivo: "programa de trapaça na pipa" });
    conferir("banir por trapaça tira todos os Coins e Rubis (guardado no histórico)", r.ok && r.d.registro.confisco && r.d.registro.confisco.coins === antesBan.saldo.coins
        && r.d.registro.confisco.rubis === antesBan.saldo.rubis, r.d && r.d.registro && { coins: r.d.registro.confisco && r.d.registro.confisco.coins });
    r = await rpc(M2, "conta_estado");
    conferir("banida: a sessão aberta cai", !r.ok, r);
    r = await login(emailM, SENHA, false);
    conferir("banida: login recusado (conta_banida)", r.status === 403 && r.e.erro === "conta_banida", r.corpo);
    r = await mod("historico", emailM);
    conferir("histórico tem os 6 registros com quem, quando e motivo", r.ok && r.d.historico.length >= 6 && r.d.historico.every(h => h.quem && h.quando && h.motivo) && r.d.estado.banido === true, r.d && r.d.historico.map(h => h.acao));
    r = await mod("desbanir", emailM, { motivo: "engano: teste sem restaurar" });
    conferir("desbanir (engano)", r.ok && r.d.estado.banido === false, r);
    r = await login(emailM, SENHA, false);
    conferir("desbanida: entra de novo", r.status === 200 && !!r.corpo.token, r.corpo);
    M2 = r.corpo.token;
    r = await rpc(M2, "conta_estado");
    conferir("depois do banimento por trapaça: 0 Coins, 0 Rubis, sem itens comprados, sem equipamento, sem mochila", r.ok && r.d.saldo.coins === 0 && r.d.saldo.rubis === 0
        && r.d.itens.indexOf("ReeloWear/Camiseta_J1") < 0 && r.d.itens.indexOf("mochila_azul_laranja") < 0 && r.d.equip.itens.length === 0 && r.d.visual.bag === "", r.d);
    // banimento por fraude desfeito com restaurar
    const emailF = "fraude." + t + "@teste.pv";
    const F = await contaBeta(emailF, "f" + t);
    await rpc(F, "loja_comprar", { item: "ReeloWear/Calca_C1", moeda: "coins", pedidoId: "f-1" });
    r = await rpc(F, "conta_estado");
    const antesF = r.d;
    r = await mod("banir", emailF, { tipo: "fraude", motivo: "estorno suspeito" });
    conferir("banir por fraude também perde tudo", r.ok && r.d.registro.confisco.coins === antesF.saldo.coins, r.d && r.d.registro && r.d.registro.tipo);
    r = await mod("desbanir", emailF, { motivo: "engano: era o pai pagando", restaurar: true });
    conferir("desbanir com restaurar devolve Coins e Rubis", r.ok && r.d.registro.restaurado && r.d.registro.restaurado.coins === antesF.saldo.coins && r.d.registro.restaurado.rubis === antesF.saldo.rubis, r.d && r.d.registro);
    r = await login(emailF, SENHA, false);
    r = await rpc(r.corpo.token, "conta_estado");
    conferir("restaurada: saldo, itens e equipamento como antes", r.ok && r.d.saldo.coins === antesF.saldo.coins && r.d.saldo.rubis === antesF.saldo.rubis
        && r.d.itens.indexOf("ReeloWear/Calca_C1") >= 0 && r.d.equip.itens.length === antesF.equip.itens.length, r.d && r.d.saldo);
    // banimento por conduta: bloqueia sem tirar nada
    r = await mod("banir", emailF, { tipo: "conduta", motivo: "assédio no chat" });
    conferir("banir por conduta não confisca", r.ok && !r.d.registro.confisco, r);
    r = await login(emailF, SENHA, false);
    conferir("banida por conduta: login recusado", r.status === 403 && r.e.erro === "conta_banida", r.corpo);
    await mod("desbanir", emailF, { motivo: "fim do teste" });
    r = await login(emailF, SENHA, false);
    r = r.corpo.token ? await rpc(r.corpo.token, "conta_estado") : { ok: false };
    conferir("desbanida da conduta: saldo intacto", r.ok && r.d.saldo.coins === antesF.saldo.coins, r.d && r.d.saldo);
    await relogioNormal();
}

(async function () {
    const t = Date.now();
    await testarBeta(t);
    await testarGoogle(t);

    console.log("== contas");
    const A = await contaBeta("adulto.a." + t + "@teste.pv", "a" + t, "1990-04-10");
    const B = await contaBeta("adulto.b." + t + "@teste.pv", "b" + t, "1985-12-31");
    const C = await contaBeta("crianca.c." + t + "@teste.pv", "c" + t, "2016-05-05");
    const D = await contaBeta("crianca.d." + t + "@teste.pv", "d" + t, "2022-01-01");
    const idA = idDoToken(A), idB = idDoToken(B), idC = idDoToken(C);

    let r = await rpc(A, "conta_estado");
    conferir("conta nova tem 2000 Coins e 300 Rubis", r.ok && r.d.saldo.coins === 2000 && r.d.saldo.rubis === 300, r);
    conferir("conta nova tem os itens de graça", r.ok && r.d.itens.indexOf("pipa_branca") >= 0 && r.d.itens.indexOf("linha_50") >= 0, r.d && r.d.itens);
    conferir("conta nova tem pipa e carretel (equipamento inicial)", r.ok && r.d.equip.itens.length === 8 && r.d.equip.pipa === "eq1", r.d && r.d.equip);
    conferir("a data de nascimento vem do cadastro: adulto já pode entrar", r.ok && r.d.nascimentoInformado === true && r.d.bloqueio === "" && r.d.faixa === "18mais", r.d && r.d.bloqueio);
    r = await rpc(A, "conta_estado");
    conferir("abrir de novo não dá saldo inicial outra vez", r.ok && r.d.saldo.coins === 2000, r.d && r.d.saldo);

    console.log("== idade");
    r = await rpc(A, "conta_nascimento", { nascimento: "1990-04-10" });
    conferir("adulto fica na faixa 18mais", r.ok && r.d.faixa === "18mais" && r.d.bloqueio === "", r);
    r = await rpc(A, "conta_nascimento", { nascimento: "2015-01-01" });
    conferir("data de nascimento não muda depois", !r.ok, r);
    await rpc(B, "conta_nascimento", { nascimento: "1985-12-31" });
    r = await rpc(C, "conta_nascimento", { nascimento: "2016-05-05" });
    conferir("criança de 10 anos fica na faixa 9a12, chat só frases", r.ok && r.d.faixa === "9a12" && r.d.chat === "frases", r);
    conferir("criança sem responsável não entra", r.ok && /respons/.test(r.d.bloqueio), r);
    r = await rpc(C, "cidade_entrar");
    conferir("cidade_entrar recusa criança sem responsável", !r.ok, r);
    r = await rpc(D, "conta_nascimento", { nascimento: "2022-01-01" });
    conferir("abaixo da idade mínima fica bloqueado", r.ok && /mínima/.test(r.d.bloqueio), r);

    console.log("== responsável");
    r = await rpc(C, "responsavel_codigo");
    conferir("criança gera código", r.ok && /^[A-Z2-9]{8}$/.test(r.d.codigo), r);
    const codigo = r.d.codigo;
    r = await rpc(D, "responsavel_aceitar", { codigo: codigo });
    conferir("menor não pode ser responsável", !r.ok, r);
    r = await rpc(A, "responsavel_aceitar", { codigo: codigo });
    conferir("adulto sem idade verificada pelo site não aceita o código", !r.ok, r);
    r = await srv("site_idade_verificada", { segredo: SEG_SITE, userId: idA, maiorDe18: true });
    conferir("site confirma que o adulto tem 18 anos", r.ok, r);
    r = await rpc(A, "responsavel_aceitar", { codigo: codigo });
    conferir("adulto verificado aceita o código", r.ok && r.d.menorId === idC, r);
    r = await rpc(B, "responsavel_aceitar", { codigo: codigo });
    conferir("código não serve duas vezes", !r.ok, r);
    r = await rpc(C, "conta_estado");
    conferir("criança com responsável pode entrar, Rubis bloqueados", r.ok && r.d.bloqueio === "" && r.d.gastarRubis === false, r.d);
    r = await rpc(C, "loja_comprar_equip", { tipo: "vela", nivel: 1, moeda: "rubis", pedidoId: "c-r1" });
    conferir("criança não gasta Rubis sem liberação", !r.ok, r);
    r = await rpc(B, "responsavel_controles", { menorId: idC, gastarRubis: true });
    conferir("quem não é responsável não muda controles", !r.ok, r);
    r = await rpc(A, "responsavel_controles", { menorId: idC, gastarRubis: true, chat: "desligado" });
    conferir("responsável libera Rubis e desliga o chat", r.ok && r.d.gastarRubis === true && r.d.chat === "desligado", r);
    r = await rpc(C, "loja_comprar_equip", { tipo: "vela", nivel: 1, moeda: "rubis", pedidoId: "c-r1" });
    conferir("depois de liberado, criança compra com Rubis", r.ok && r.d.comprado === true && r.d.saldo.rubis === 297, r);

    console.log("== loja");
    r = await rpc(A, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "a-1" });
    conferir("compra skin (Delta Verde) por 950 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 1050 && r.d.itens.indexOf(SKIN_A) >= 0, r);
    r = await rpc(A, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "a-1" });
    conferir("mesmo pedido repetido não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1050, r);
    r = await rpc(A, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "a-2" });
    conferir("não compra item que já tem", !r.ok, r);
    for (const [i, id] of SKINS_APAGADAS.entries()) {
        r = await rpc(A, "loja_comprar", { item: id, moeda: "coins", pedidoId: "a-x" + i });
        conferir("skin apagada do jogo não se vende: " + id, !r.ok && /não existe/.test(r.erro), r);
    }
    r = await rpc(A, "loja_comprar", { item: "pipa_branca", moeda: "coins", pedidoId: "a-4" });
    conferir("item de graça não se compra", !r.ok, r);
    r = await rpc(A, "loja_comprar", { item: "nao_existe", moeda: "coins", pedidoId: "a-5" });
    conferir("item inexistente é recusado", !r.ok, r);
    r = await rpc(A, "equipar", { pipaModelo: SKIN_A });
    conferir("equipa a skin comprada", r.ok && r.d.visual.pipaModelo === SKIN_A, r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_modelo_leao" });
    conferir("não equipa skin que não tem", !r.ok, r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_fogo" });
    conferir("não equipa skin apagada do jogo", !r.ok, r);
    r = await rpc(A, "equipar", { bone: SKIN_A });
    conferir("não põe skin de pipa no lugar do boné", !r.ok, r);
    r = await rpc(A, "loja_comprar_equip", { tipo: "armacao", nivel: 3, moeda: "coins", pedidoId: "a-6" });
    conferir("compra armação nível 3 por 200 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 850 && r.d.peca.nivel === 3 && r.d.peca.origem === "loja_coins", r);
    r = await rpc(A, "loja_comprar", { item: "pipa_modelo_leao", moeda: "coins", pedidoId: "a-3" });
    conferir("sem saldo não compra (Delta Leão 900 com 850)", !r.ok && /insuficientes/.test(r.erro), r);
    r = await rpc(A, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "coins", pedidoId: "a-7" });
    conferir("nível 10 não se compra com Coins", !r.ok, r);
    r = await rpc(A, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "a-8" });
    conferir("vela nível 10 por 200 Rubis, protegida", r.ok && r.d.saldo.rubis === 100 && r.d.peca.protegido === true, r);
    r = await rpc(A, "rubi_para_coin", { rubis: 5, pedidoId: "a-9" });
    conferir("5 Rubis viram 100 Coins", r.ok && r.d.saldo.rubis === 95 && r.d.saldo.coins === 950, r);
    r = await rpc(A, "rubi_para_coin", { rubis: 5000, pedidoId: "a-10" });
    conferir("não converte mais Rubis do que tem", !r.ok, r);

    console.log("== baú");
    r = await rpc(A, "bau_ofertas", { categoria: "avancado" });
    const of = r.ok ? r.d.ofertas : [];
    const precoCerto = (o) => Math.floor((o.niveis.reduce((s, nv) => s + [0, 3, 5, 10, 15, 25, 40, 60, 90, 130, 200][nv], 0) * 85 + 99) / 100);
    conferir("baú avançado: 3 ofertas de 4 peças, níveis 5–7, no máximo 1 nível de diferença, preço −15% arredondado para cima",
        of.length === 3 && of.every(o => o.tipos.length === 4 && o.niveis.every(n => n >= 5 && n <= 7) && Math.max(...o.niveis) - Math.min(...o.niveis) <= 1 && o.precoRubis === precoCerto(o)), of);
    r = await rpc(A, "bau_ofertas", { categoria: "avancado" });
    conferir("pedir de novo no mesmo dia mostra as mesmas ofertas", r.ok && r.d.ofertas.map(o => o.tipos.join() + o.niveis.join() + o.precoRubis).join("|") === of.map(o => o.tipos.join() + o.niveis.join() + o.precoRubis).join("|"), r);
    await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idA, pagamentoId: "bauA" + t, pacote: "rubi_550" });
    const antesBau = (await rpc(A, "conta_estado")).d;
    r = await rpc(A, "bau_comprar", { categoria: "avancado", oferta: 1, pedidoId: "bau-1" });
    conferir("compra a oferta 2 pelo preço mostrado e recebe as peças exatas", r.ok && r.d.comprado && r.d.saldo.rubis === antesBau.saldo.rubis - of[1].precoRubis
        && r.d.pecas.map(x => x.tipo + x.nivel).join() === of[1].tipos.map((x, i) => x + of[1].niveis[i]).join(), r);
    r = await rpc(A, "bau_comprar", { categoria: "avancado", oferta: 1, pedidoId: "bau-1" });
    conferir("o mesmo pedido do baú não cobra duas vezes", r.ok && r.d.comprado === false, r);
    r = await rpc(A, "bau_comprar", { categoria: "avancado", oferta: 0, pedidoId: "bau-2" });
    conferir("depois de comprar, as ofertas do dia acabam", !r.ok, r);
    r = await rpc(A, "bau_ofertas", { categoria: "avancado" });
    conferir("comprar não sorteia outro baú no mesmo dia", r.ok && r.d.ofertas.length === 0, r);
    await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idA, pagamentoId: "bauA" + t });

    console.log("== sem história (12/12/2026: capítulos e missões do Digo apagados)");
    for (const rota of ["historia_prologo", "historia_iniciar", "historia_passo", "historia_marco", "historia_concluir", "historia_reiniciar"]) {
        r = await rpc(A, rota, { missao: "1.1", passo: 1 });
        conferir("rota " + rota + " não existe mais", !r.ok, r);
    }
    r = await rpc(A, "conta_estado");
    conferir("conta_estado sem campanha", r.ok && !("campanha" in r.d), r.d && Object.keys(r.d));

    console.log("== servidor da cidade");
    r = await srv("servidor_corte", { userId: idA, corteId: "x1", mundoAberto: true });
    conferir("rota de servidor recusa sem segredo", !r.ok, r);
    r = await rpc(A, "servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "x1", mundoAberto: true });
    conferir("jogador não chama rota de servidor nem com o segredo", !r.ok, r);
    let coins = (await rpc(A, "conta_estado")).d.saldo.coins, bonus = 0;
    for (let i = 1; i <= 10; i++) {
        r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "corte" + t + "-" + i, mundoAberto: true });
        bonus += r.ok ? r.d.bonus : 0;
    }
    let depois = (await rpc(A, "conta_estado")).d.saldo.coins;
    conferir("10 cortes = 100 Coins + 100 de bônus", depois - coins === 200 && bonus === 100, { antes: coins, depois: depois, bonus: bonus });
    r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "corte" + t + "-10", mundoAberto: true });
    conferir("o mesmo corte não paga duas vezes", r.ok && r.d.pago === false, r);
    r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "corte" + t + "-11", mundoAberto: true });
    conferir("depois do 10º, corte paga o normal sem novo bônus", r.ok && r.d.pago && r.d.bonus === 0, r);
    r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idB, corteId: "sala" + t, mundoAberto: false });
    conferir("corte em sala paga mas não conta para a diária", r.ok && r.d.pago && r.d.diarias.cortes === 0, r);

    console.log("== Dona Cida (Bíblia Parte 2: semana fixa)");
    // relógio de teste: uma segunda-feira no futuro (só existe no teste local, TESTE_RELOGIO=1)
    const hojeReal = Math.floor((Date.now() - 3 * 3600000) / 86400000);
    const SEG = hojeReal + ((7 - ((hojeReal + 3) % 7)) % 7) + 70;
    const relogio = async (dia) => (await srv("teste_relogio", { segredo: SEG_CIDADE, dia: dia })).ok;
    const G = await contaBeta("cida.g." + t + "@teste.pv", "cida" + t);
    const idG = idDoToken(G);
    const fazer = async (tarefa) => {
        await rpc(G, "cida_aceitar");
        await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: tarefa, etapa: "feita" });
        return await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: tarefa, etapa: "entregue" });
    };
    const TAREFAS = ["roupa", "gato", "recado", "cachorro", "bicicleta", "filho", "chave"];
    const PECAS = ["armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel"];
    r = await srv("teste_relogio", { dia: SEG });
    conferir("relógio de teste exige o segredo da cidade", !r.ok, r);
    const relogioLigado = await relogio(SEG);
    if (!relogioLigado) {
        // servidor de verdade: TESTE_RELOGIO desligado (ninguém adianta o dia para ganhar prêmio)
        console.log("  (relógio de teste desligado neste servidor, como deve ser fora do teste local: semanas da Dona Cida puladas)");
    } else {
    conferir("relógio de teste numa segunda-feira", true);
    r = await rpc(G, "diarias_estado");
    conferir("segunda: tarefa é a roupa, prévia mostra armação nível 1", r.ok && r.d.cida.tarefa === "roupa" && r.d.cida.diaDaSemana === "segunda"
        && r.d.cida.previa.peca === "armacao" && r.d.cida.previa.nivel === 1, r);
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("não entrega sem aceitar", !r.ok, r);
    await rpc(G, "cida_aceitar");
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("não entrega antes de buscar a roupa", !r.ok, r);
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "gato", etapa: "feita" });
    conferir("segunda não aceita a tarefa de terça", !r.ok, r);
    await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "feita" });
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("entrega dá armação nível 1", r.ok && r.d.pago && r.d.recebidos.length === 1 && r.d.recebidos[0].tipo === "armacao" && r.d.recebidos[0].nivel === 1, r);
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("entrega repetida não dá de novo", r.ok && r.d.pago === false && r.d.recebidos.length === 0, r);
    r = await rpc(G, "cida_aceitar");
    conferir("só uma ajuda por dia", !r.ok, r);
    // semana 1 completa: terça a domingo
    let domingo = null;
    for (let k = 1; k < 7; k++) { await relogio(SEG + k); r = await fazer(TAREFAS[k]); if (k === 6) domingo = r; else if (!(r.ok && r.d.recebidos[0].tipo === PECAS[k])) conferir("dia " + k + " entrega " + PECAS[k], false, r); }
    conferir("domingo da semana completa: carretel nível 1 + pipa extra nível 1, tudo junto",
        domingo && domingo.ok && domingo.d.pipaSemanal === true && domingo.d.recebidos.length === 2 && domingo.d.recebidos[0].tipo === "carretel"
        && domingo.d.recebidos[1].tipo === "pipa" && domingo.d.recebidos[1].nivel === 1, domingo);
    await relogio(SEG + 7);
    r = await rpc(G, "diarias_estado");
    conferir("semana 2: estágio subiu, prévia nível 2", r.ok && r.d.cida.estagio === 2 && r.d.cida.previa.nivel === 2 && r.d.cida.tarefa === "roupa", r);
    // semana 2: aceita segunda e não entrega; terça a tarefa expirou
    await rpc(G, "cida_aceitar");
    await relogio(SEG + 8);
    r = await rpc(G, "diarias_estado");
    conferir("tarefa não feita expira à meia-noite; terça é o gato", r.ok && r.d.tarefaAnteriorExpirou === true && r.d.cida.tarefa === "gato" && r.d.cida.aceita === false, r);
    for (let k = 1; k < 6; k++) { await relogio(SEG + 7 + k); await fazer(TAREFAS[k]); }
    await relogio(SEG + 13);
    r = await fazer("chave");
    conferir("domingo com segunda perdida: só o carretel nível 2, sem pipa", r.ok && r.d.pipaSemanal === false && r.d.recebidos.length === 1
        && r.d.recebidos[0].tipo === "carretel" && r.d.recebidos[0].nivel === 2, r);
    await relogio(SEG + 14);
    r = await rpc(G, "diarias_estado");
    conferir("sem a pipa semanal o estágio não sobe (continua 2)", r.ok && r.d.cida.estagio === 2 && r.d.cida.previa.nivel === 2, r);
    // semana 3 completa, mas a bag já tem a pipa extra da semana 1: 02/12/2026 (item 4) a pipa do domingo vai para o baú do quarto
    for (let k = 0; k < 6; k++) { await relogio(SEG + 14 + k); await fazer(TAREFAS[k]); }
    await relogio(SEG + 20);
    r = await fazer("chave");
    conferir("sem espaço na bag: entrega tudo e a pipa vai para o baú do quarto", r.ok && r.d.pago === true && r.d.pipaSemanal === true
        && r.d.noBau === true && r.d.recebidos[1].local === "bau" && r.d.mensagem === "Mochila cheia: o item foi para o baú do seu quarto.", r);
    await relogio(SEG + 21);
    r = await rpc(G, "diarias_estado");
    conferir("recebeu a pipa semanal: o estágio sobe (3) e a semana nova começa vazia", r.ok && r.d.cida.estagio === 3 && r.d.cida.semana.every(x => !x.feita), r);
    const eqG = (await rpc(G, "conta_estado")).d.equip.itens;
    conferir("as peças recebidas ficam: 20 avulsas + 12 das 2 pipas semanais + 8 iniciais", eqG.length === 8 + 20 + 12, eqG.length);

    // bag e baú: G guarda a pipa extra no baú e passa a ter espaço
    const eqG2 = (await rpc(G, "conta_estado")).d.equip;
    r = await rpc(G, "equip_mover", { uid: eqG2.pipa, destino: "bau" });
    conferir("pipa equipada não vai para o baú", !r.ok, r);
    const extraG = eqG2.itens.filter(x => x.tipo === "pipa" && x.uid !== eqG2.pipa)[0];
    r = await rpc(G, "equip_mover", { uid: extraG.uid, destino: "bau" });
    conferir("pipa extra vai para o baú junto com as 5 peças montadas", r.ok && r.d.equip.itens.filter(x => x.uid === extraG.uid || x.dentro === extraG.uid).every(x => x.local === "bau"), r);
    r = await rpc(G, "equip_mover", { uid: eqG2.itens.filter(x => x.dentro === extraG.uid)[0].uid, destino: "bag" });
    conferir("peça montada não se move sozinha", !r.ok, r);

    // conta nova H: 5 semanas completas (estágios 1 a 5), guardando cada pipa no baú, e depois a fase sorteada
    const H = await contaBeta("cida.h." + t + "@teste.pv", "h" + t);
    const idH = idDoToken(H);
    const fazerH = async (tarefa) => {
        await rpc(H, "cida_aceitar");
        await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idH, tarefa: tarefa, etapa: "feita" });
        return await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idH, tarefa: tarefa, etapa: "entregue" });
    };
    const BASE = SEG + 70;
    let niveisCertos = true;
    for (let sem = 0; sem < 5; sem++) {
        for (let k = 0; k < 7; k++) {
            await relogio(BASE + sem * 7 + k);
            r = await fazerH(TAREFAS[k]);
            if (!(r.ok && r.d.pago && r.d.recebidos.every(x => x.nivel === sem + 1) && r.d.recebidos.length === (k === 6 ? 2 : 1))) { niveisCertos = false; console.log("   semana", sem + 1, "dia", k, JSON.stringify(r).slice(0, 200)); }
            if (k === 6 && r.ok && r.d.recebidos[1]) await rpc(H, "equip_mover", { uid: r.d.recebidos[1].uid, destino: "bau" });
        }
    }
    conferir("5 semanas completas: tudo no nível do estágio (1, 2, 3, 4 e 5)", niveisCertos);
    await relogio(BASE + 35);
    r = await rpc(H, "diarias_estado");
    const previa1 = r.ok ? r.d.cida.previa.nivel : -1;
    conferir("depois da pipa do estágio 5: fase sorteada, nível de 1 a 5", r.ok && r.d.cida.estagio === "sorteado" && previa1 >= 1 && previa1 <= 5, r);
    r = await rpc(H, "diarias_estado");
    conferir("a prévia sorteada não muda ao abrir de novo", r.ok && r.d.cida.previa.nivel === previa1, r);
    r = await fazerH("roupa");
    conferir("a peça entregue tem o nível da prévia", r.ok && r.d.recebidos[0].nivel === previa1, r);
    const vistos = {};
    for (let k = 1; k < 60; k++) { await relogio(BASE + 35 + 7 * k); const e = await rpc(H, "diarias_estado"); if (e.ok) vistos[e.d.cida.previa.nivel] = (vistos[e.d.cida.previa.nivel] || 0) + 1; }
    conferir("o sorteio usa os 5 níveis e nunca passa do 5", Object.keys(vistos).sort().join() === "1,2,3,4,5", vistos);
    }

    console.log("== loja do site (Pix/cartão)");
    r = await srv("site_rubis_creditar", { segredo: SEG_CIDADE, userId: idB, pagamentoId: "pg" + t, pacote: "rubi_550" });
    conferir("segredo da cidade não credita Rubis", !r.ok, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg" + t, pacote: "rubi_550" });
    conferir("pagamento confirmado credita 550 Rubis", r.ok && r.d.creditado && r.d.saldo.rubis === 850, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg" + t, pacote: "rubi_550" });
    conferir("aviso repetido do pagamento não credita de novo", r.ok && r.d.creditado === false && r.d.saldo.rubis === 850, r);
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto" });
    await rpc(B, "loja_comprar_equip", { tipo: "armacao", nivel: 10, moeda: "rubis", pedidoId: "b-gasto2" });
    await rpc(B, "loja_comprar_equip", { tipo: "cabresto", nivel: 10, moeda: "rubis", pedidoId: "b-gasto3" });
    await rpc(B, "loja_comprar_equip", { tipo: "rabiola", nivel: 10, moeda: "rubis", pedidoId: "b-gasto4" });
    r = await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg" + t });
    conferir("estorno com Rubis gastos tira o que tem e guarda a dívida", r.ok && r.d.tirados === 50 && r.d.divida === 500, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg2" + t, pacote: "rubi_1200" });
    conferir("próxima compra paga a dívida primeiro (1200 - 500)", r.ok && r.d.abatido === 500 && r.d.saldo.rubis === 700, r);
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto5" });
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto6" });
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto7" });
    r = await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg2" + t });
    conferir("estorno devolve também a dívida que o pacote já tinha pago", r.ok && r.d.tirados === 100 && r.d.divida === 1100, r);
    conferir("depois desse estorno a carteira fica sem Rubis", (await rpc(B, "conta_estado")).d.saldo.rubis === 0, r);
    r = await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg2" + t });
    conferir("estorno repetido não dobra a dívida", r.ok && r.d.estornado === false, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg3" + t, pacote: "rubi_1200" });
    conferir("a compra seguinte paga a dívida devolvida (1200 - 1100)", r.ok && r.d.abatido === 1100 && r.d.saldo.rubis === 100, r);

    console.log("== Braip (Postback)");
    const braip = async (corpo, tipo) => {
        const r = await http("/v2/rpc/braip_postback?unwrap&conjunto=teste&http_key=" + encodeURIComponent(HTTP_KEY),
            { method: "POST", headers: { "Content-Type": tipo || "application/x-www-form-urlencoded" }, body: corpo });
        return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, status: r.status, erro: r.corpo.message || JSON.stringify(r.corpo) };
    };
    const form = (o) => Object.keys(o).map(k => encodeURIComponent(k) + "=" + encodeURIComponent(o[k])).join("&");
    const emailK = "braip.k." + t + "@teste.pv";
    const K = await contaBeta(emailK, "k" + t, "1990-01-01");
    const idK = idDoToken(K);
    await rpc(K, "conta_nascimento", { nascimento: "1990-01-01" });
    const saldoK = async () => (await rpc(K, "conta_estado")).d.saldo.rubis;
    const rubisK0 = await saldoK();
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { chave: "", planos: {} } });
    conferir("configuração de teste zerada", r.ok, r);
    r = await braip(form({ basic_authentication: "x", trans_key: "v0" + t, trans_status: "Pagamento Aprovado", client_email: emailK, plan_key: "PL550" }));
    conferir("Braip sem configuração: guarda o aviso e não credita", r.ok && /não configurada/.test(r.d.resultado) && (await saldoK()) === rubisK0, r);
    r = await srv("site_braip_config", { segredo: SEG_CIDADE, conjunto: "teste", config: { chave: "chave-braip-teste-123" } });
    conferir("segredo da cidade não configura a Braip", !r.ok, r);
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { planos: { PL550: "rubi_999" } } });
    conferir("plano apontando para pacote que não existe é recusado", !r.ok, r);
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { chave: "chave-braip-teste-123", planos: { PL550: "rubi_550", PL100: "rubi_100" } } });
    conferir("configura a Braip (a chave não volta na resposta)", r.ok && r.d.config.chave.indexOf("chave-braip") < 0 && r.d.config.planos.PL550 === "rubi_550", r);
    r = await braip(form({ basic_authentication: "errada", trans_key: "v1" + t, trans_status: "Pagamento Aprovado", client_email: emailK, plan_key: "PL550" }));
    conferir("aviso com chave errada é recusado", !r.ok && r.status !== 200, r);
    const aprovada = { basic_authentication: "chave-braip-teste-123", trans_key: "v1" + t, trans_status: "Pagamento Aprovado", client_email: emailK.toUpperCase(), plan_key: "PL550", client_cpf: "12345678900" };
    r = await braip(form(aprovada));
    conferir("venda aprovada credita 550 Rubis pelo e-mail da conta", r.ok && r.d.resultado === "creditado" && (await saldoK()) === rubisK0 + 550, r);
    r = await braip(form(aprovada));
    conferir("aviso repetido da mesma venda não credita de novo", r.ok && /repetido/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 550, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v2" + t, trans_status: "Aguardando Pagamento", client_email: emailK, plan_key: "PL100" }));
    conferir("venda aguardando pagamento não credita", r.ok && /ignorado/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 550, r);
    r = await braip(JSON.stringify({ basic_authentication: "chave-braip-teste-123", trans_key: "v3" + t, trans_status: "Pagamento Aprovado", plan_key: "PL100", src: idK, client: { email: "outro@teste.pv" } }), "application/json");
    conferir("aviso em JSON com o código do jogador (src) credita a conta do código", r.ok && r.d.resultado === "creditado" && (await saldoK()) === rubisK0 + 650, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v4" + t, trans_status: "Pagamento Aprovado", client_email: "ninguem." + t + "@teste.pv", plan_key: "PL100" }));
    conferir("comprador sem conta: fica pendente, nada creditado", r.ok && /pendente/.test(r.d.resultado), r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v5" + t, trans_status: "Pagamento Aprovado", client_email: emailK, plan_key: "OUTRO" }));
    conferir("plano sem pacote: fica pendente", r.ok && /pendente/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 650, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v1" + t, trans_status: "Chargeback", client_email: emailK, plan_key: "PL550" }));
    conferir("chargeback desfaz a venda de 550", r.ok && r.d.resultado === "estornado" && (await saldoK()) === rubisK0 + 100, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v9" + t, trans_status: "Estornada", client_email: emailK, plan_key: "PL550" }));
    conferir("estorno de venda que nunca foi creditada não mexe no saldo", r.ok && /ignorado/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 100, r);
    // apoiadores (06/12/2026, era fundador): doação soma; R$ 10+ = nível 1 (selo + grupo + sorteio do beta); R$ 200+ = nível 2 (chave do beta garantida); sem título
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { doacoes: { DOA45: 45, DOA5: 5, DOA80: 80, DOA150: 150 }, grupoLink: "https://chat.whatsapp.com/AbC123teste" } });
    conferir("configura os planos de doação e o convite do grupo", r.ok && r.d.config.doacoes.DOA45 === 45, r);
    // o convite do grupo que "Minha conta" mostra vem da configuração real (banco de teste limpo a cada rodada)
    r = await srv("site_braip_config", { segredo: SEG_SITE, config: { grupoLink: "https://chat.whatsapp.com/AbC123teste" } });
    conferir("grava o convite do grupo na configuração real", r.ok && r.d.config.grupoLink === "https://chat.whatsapp.com/AbC123teste", r);
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { grupoLink: "https://exemplo.com/x" } });
    conferir("convite do grupo que não é do WhatsApp é recusado", !r.ok, r);
    const fund = async () => (await rpc(K, "conta_situacao")).d.fundador;
    let fu = await fund();
    conferir("conta sem doação: nível 0", fu && fu.nivel === 0 && !fu.selo && !fu.grupo_link, fu);
    const doa = (venda, plano, status) => braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: venda, trans_status: status || "Pagamento Aprovado", client_email: emailK, plan_key: plano }));
    r = await doa("d1" + t, "DOA45");
    fu = await fund();
    conferir("doação de R$ 45: apoiador nível 1 (selo + grupo com o convite), sem título e sem beta garantido", r.ok && /apoiador nível 1/.test(r.d.resultado) && fu.nivel === 1 && fu.selo && !fu.titulo && fu.grupo && !fu.beta && fu.grupo_link === "https://chat.whatsapp.com/AbC123teste", [r, fu]);
    conferir("doação não mexe nos Rubis", (await saldoK()) === rubisK0 + 100, null);
    r = await doa("d1" + t, "DOA45");
    conferir("aviso repetido da doação não soma de novo", r.ok && /repetido/.test(r.d.resultado) && (await fund()).total === 45, r);
    r = await doa("d2" + t, "DOA5");
    fu = await fund();
    conferir("R$ 45 + R$ 5 = R$ 50: continua apoiador nível 1 (um nível só)", fu.total === 50 && fu.nivel === 1 && fu.grupo && !fu.beta, fu);
    r = await doa("d3" + t, "DOA80");
    fu = await fund();
    conferir("R$ 130: continua nível 1, beta só por sorteio", fu.total === 130 && fu.nivel === 1 && !fu.beta, fu);
    r = await doa("d3" + t, "DOA80", "Chargeback");
    fu = await fund();
    conferir("chargeback da doação de R$ 80 tira só ela (R$ 50, nível 1)", r.ok && /doação/.test(r.d.resultado) && fu.total === 50 && fu.nivel === 1, [r, fu]);
    r = await braip(JSON.stringify({ basic_authentication: "chave-braip-teste-123", type: "STATUS_ALTERADO", trans_key: "d4" + t, trans_status: "Pagamento Aprovado", trans_status_code: "2", plan_key: "DOA5", client_email: "outro.email@teste.pv", meta: { xcod: idK, utm_source: "site" } }), "application/json");
    conferir("doação em JSON da Braip com meta.xcod (id da conta) cai na conta certa", r.ok && /apoiador/.test(r.d.resultado) && (await fund()).total === 55, r);
    r = await srv("site_braip_fundadores", { segredo: SEG_SITE });
    conferir("lista de fundadores traz a conta com nível e e-mail", r.ok && r.d.fundadores.some(x => x.userId === idK && x.nivel === 1 && x.email === emailK), r);
    r = await doa("d5" + t, "DOA150");
    fu = await fund();
    conferir("R$ 55 + R$ 150 = R$ 205: nível 2 com a chave do beta garantida", fu.total === 205 && fu.nivel === 2 && fu.beta && fu.grupo, fu);
    r = await doa("d5" + t, "DOA150", "Chargeback");
    fu = await fund();
    conferir("chargeback dos R$ 150 volta para o nível 1 sem a chave", fu.total === 55 && fu.nivel === 1 && !fu.beta, fu);
    r = await srv("site_braip_fundadores", { segredo: SEG_CIDADE });
    conferir("segredo da cidade não lista fundadores", !r.ok, r);
    r = await srv("site_braip_avisos", { segredo: SEG_SITE, conjunto: "teste" });
    const ult = r.ok ? r.d.avisos.filter(a => a.aviso && a.aviso.trans_key === "v1" + t) : [];
    conferir("avisos guardados sem a chave e sem o CPF", ult.length >= 3 && ult.every(a => a.aviso.basic_authentication === "(chave)") && ult.filter(a => "client_cpf" in a.aviso).length >= 2 && ult.filter(a => "client_cpf" in a.aviso).every(a => a.aviso.client_cpf === "(oculto)"), r.ok ? ult[0] : r);
    // contador público de contas do site (contagem.ts)
    r = await srv("publico_contas", {});
    conferir("contador de contas: sem as contas de teste (@teste.pv), série de 30 dias que termina no total", r.ok && r.d.total >= 0 && r.d.serie.length === 30 && r.d.serie[29].total === r.d.total && r.d.hoje <= r.d.total && r.d.h24 >= r.d.hoje, r);
    r = await rpc(K, "braip_postback", {});
    conferir("jogador não consegue chamar a rota da Braip", !r.ok, r);

    console.log("== lojas de rodas e manobras (Reelo Bikes, Reelo Skate, manobras de pipa, recuperar bike)");
    // L: adulto que passa por todas as regras; N: criança com responsável; M: gasta o saldo inicial só nestas lojas
    const L = await contaBeta("lojas.l." + t + "@teste.pv", "l" + t, "1990-02-02");
    const idL = idDoToken(L);
    await rpc(L, "conta_nascimento", { nascimento: "1990-02-02" });
    const est = async (tok) => (await rpc(tok, "lojas_estado")).d;
    const compra = (tok, loja, manobra, pedidoId) => rpc(tok, "manobra_comprar", { loja: loja, manobra: manobra, pedidoId: pedidoId });
    r = await rpc(L, "lojas_estado");
    conferir("lojas novas: só as gratuitas, já na vaga 1 (wheelie, manual, desbicar)", r.ok
        && r.d.lojas.bike.colecao.join() === "wheelie" && r.d.lojas.bike.equipadas.join() === "wheelie,,,"
        && r.d.lojas.skate.equipadas.join() === "manual,,," && r.d.lojas.pipa.equipadas.join() === "desbicar,,,"
        && r.d.lojas.bike.pecas.join() === "0,0,0,0,0,0,0" && r.d.lojas.skate.pecas.join() === "0,0,0,0,0" && r.d.lojas.skate.estampa === -1 && r.d.taxaRecuperarBike === 30, r);
    r = await rpc(L, "conta_estado");
    conferir("conta_estado traz as lojas", r.ok && r.d.lojas && r.d.lojas.bike && r.d.lojas.skate && r.d.lojas.pipa && r.d.taxaRecuperarBike === 30, r.d && r.d.lojas);

    console.log("   bike: manobras");
    r = await compra(L, "bike", "hop_360", "l-b0");
    conferir("bike: avançada bloqueada antes das 9 básicas", !r.ok && /9 básicas \(0\/9\)/.test(r.erro), r);
    r = await compra(L, "bike", "double_barspin", "l-b0b");
    conferir("bike: lendária bloqueada antes das 9 básicas", !r.ok && /9 básicas/.test(r.erro), r);
    r = await compra(L, "bike", "manual", "l-b1");
    conferir("bike: básica custa 300 Coins e vai para a vaga 2", r.ok && r.d.comprado && r.d.preco === 300 && r.d.saldo.coins === 1700 && r.d.vaga === 1 && r.d.estado.equipadas[1] === "manual", r);
    r = await compra(L, "bike", "manual", "l-b1");
    conferir("bike: mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.repetido === true && r.d.saldo.coins === 1700, r);
    r = await compra(L, "bike", "manual", "l-b2");
    conferir("bike: não compra manobra que já tem", !r.ok && /coleção/.test(r.erro), r);
    r = await compra(L, "bike", "wheelie", "l-b3");
    conferir("bike: empinar (gratuita) não se compra", !r.ok, r);
    r = await compra(L, "bike", "nao_existe", "l-b3b");
    conferir("bike: manobra inexistente é recusada", !r.ok, r);
    r = await compra(L, "bike", "peg_wheelie", "l-b4");
    conferir("bike: manobra de pegs sem pegs fica só na coleção", r.ok && r.d.comprado && r.d.saldo.coins === 1400 && r.d.vaga === -1
        && r.d.estado.colecao.indexOf("peg_wheelie") >= 0 && r.d.estado.equipadas.indexOf("peg_wheelie") < 0, r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "peg_wheelie", vaga: 2 });
    conferir("bike: não equipa manobra de pegs sem pegs", !r.ok && /pegs/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idL, id: "lojasL1" + t, motivo: "teste lojas", coins: 5000 });
    let okTodas = true;
    for (const [i, m] of ["fakie", "track_stand", "endo", "hop_180", "half_cab", "one_hander", "one_footer"].entries()) {
        r = await compra(L, "bike", m, "l-b" + (5 + i));
        okTodas = okTodas && r.ok && r.d.comprado;
    }
    conferir("bike: as 9 básicas compradas (2100 Coins nas 7 últimas), vagas cheias na ordem", okTodas && r.d.saldo.coins === 4300 && r.d.estado.equipadas.join() === "wheelie,manual,fakie,track_stand", r);
    r = await compra(L, "bike", "hop_360", "l-b12");
    conferir("bike: com as 9 básicas, avançada libera por 600 Coins (vagas cheias: fica na coleção)", r.ok && r.d.comprado && r.d.preco === 600 && r.d.moeda === "coins" && r.d.saldo.coins === 3700 && r.d.vaga === -1, r);
    r = await compra(L, "bike", "double_barspin", "l-b13");
    conferir("bike: 1ª lendária custa 100 Rubis", r.ok && r.d.comprado && r.d.preco === 100 && r.d.moeda === "rubis" && r.d.saldo.rubis === 200 && r.d.saldo.coins === 3700 && r.d.estado.lendariasCompradas === 1, r);
    r = await compra(L, "bike", "truckdriver", "l-b14");
    conferir("bike: 2ª lendária custa 120 Rubis (+20 por lendária)", r.ok && r.d.comprado && r.d.preco === 120 && r.d.saldo.rubis === 80 && r.d.estado.lendariasCompradas === 2, r);
    r = await compra(L, "bike", "backflip", "l-b15");
    conferir("bike: 3ª lendária (140) sem Rubis suficientes é recusada", !r.ok && /Rubis insuficientes: faltam 60/.test(r.erro), r);
    r = await est(L);
    conferir("bike: recusa não muda nada (80 Rubis, 2 lendárias, sem backflip)", r.saldo.rubis === 80 && r.lojas.bike.lendariasCompradas === 2 && r.lojas.bike.colecao.indexOf("backflip") < 0, r);

    console.log("   bike: peças");
    const peca = (tok, loja, p, nivel, pedidoId, extra) => rpc(tok, "rodas_peca_comprar", Object.assign({ loja: loja, peca: p, nivel: nivel, pedidoId: pedidoId }, extra || {}));
    r = await peca(L, "bike", "rodas", 1, "l-p1");
    conferir("bike: peça nível 1 por 300 Coins", r.ok && r.d.comprado && r.d.preco === 300 && r.d.saldo.coins === 3400 && r.d.estado.pecas[0] === 1, r);
    r = await peca(L, "bike", "rodas", 1, "l-p1");
    conferir("bike: peça com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 3400, r);
    r = await peca(L, "bike", "rodas", 1, "l-p2");
    conferir("bike: não compra a peça que já está instalada", !r.ok && /instalada/.test(r.erro), r);
    r = await peca(L, "bike", "rodas", 3, "l-p3");
    conferir("bike: peça nível 3 sai em Rubis (100) e é recusada com 80", !r.ok && /Rubis insuficientes: faltam 20/.test(r.erro), r);
    await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idL, pagamentoId: "lojasL" + t, pacote: "rubi_550" });
    r = await peca(L, "bike", "rodas", 3, "l-p4");
    conferir("bike: peça nível 3 por 100 Rubis (Coins não mudam)", r.ok && r.d.comprado && r.d.moeda === "rubis" && r.d.saldo.rubis === 530 && r.d.saldo.coins === 3400 && r.d.estado.pecas[0] === 3, r);
    r = await peca(L, "bike", "rodas", 2, "l-p5");
    conferir("bike: não volta para uma peça pior", !r.ok && /melhor/.test(r.erro), r);
    r = await peca(L, "bike", "coroa", 2, "l-p6");
    conferir("bike: pode pular direto para o nível 2 (600 Coins)", r.ok && r.d.comprado && r.d.saldo.coins === 2800 && r.d.estado.pecas[1] === 2, r);
    r = await peca(L, "bike", "turbo", 1, "l-p6b");
    conferir("bike: peça inexistente é recusada", !r.ok, r);
    r = await peca(L, "bike", "pegs", 1, "l-p7", { equipar: { manobra: "peg_wheelie", vaga: 0 } });
    conferir("bike: 'Pegs e equipar' instala os pegs (300) e já põe a manobra na vaga pedida", r.ok && r.d.comprado && r.d.saldo.coins === 2500
        && r.d.estado.pecas[6] === 1 && r.d.estado.equipadas[0] === "peg_wheelie", r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "wheelie", vaga: 3 });
    conferir("bike: equipar troca a manobra da vaga (grátis)", r.ok && r.d.estado.equipadas.join() === "peg_wheelie,manual,fakie,wheelie", r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "manual", vaga: 0 });
    conferir("bike: equipar o que já está noutra vaga muda de vaga", r.ok && r.d.estado.equipadas.join() === "manual,,fakie,wheelie", r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "manual", vaga: 4 });
    conferir("bike: vaga 5 não existe", !r.ok, r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "backflip", vaga: 1 });
    conferir("bike: não equipa manobra que não tem", !r.ok && /Compre/.test(r.erro), r);
    r = await rpc(L, "manobra_desequipar", { loja: "bike", manobra: "fakie" });
    conferir("bike: tirar da vaga (continua na coleção)", r.ok && r.d.estado.equipadas[2] === "" && r.d.estado.colecao.indexOf("fakie") >= 0, r);
    r = await rpc(L, "manobra_desequipar", { loja: "bike", manobra: "fakie" });
    conferir("bike: tirar o que não está equipado é recusado", !r.ok, r);

    console.log("   bike: visual e recuperar");
    const visual = (tok, loja, tipo, valor, pedidoId) => rpc(tok, "rodas_visual", { loja: loja, tipo: tipo, valor: valor, pedidoId: pedidoId });
    r = await visual(L, "bike", "quadro", "vermelho", "l-v1");
    conferir("bike: pintar o quadro custa 50 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 2450 && r.d.estado.corQuadro === "vermelho", r);
    r = await visual(L, "bike", "quadro", "vermelho", "l-v1");
    conferir("bike: visual com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 2450, r);
    r = await visual(L, "bike", "quadro", "vermelho", "l-v2");
    conferir("bike: confirmar a cor que já está não cobra", !r.ok && /assim/.test(r.erro), r);
    r = await visual(L, "bike", "quadro", "rosa", "l-v2b");
    conferir("bike: cor que a loja não tem é recusada", !r.ok, r);
    r = await visual(L, "bike", "quadro", "azul", "l-v3");
    r = await visual(L, "bike", "quadro", "vermelho", "l-v4");
    conferir("bike: voltar a uma cor de antes paga de novo (2 × 50)", r.ok && r.d.comprado && r.d.saldo.coins === 2350 && r.d.estado.corQuadro === "vermelho", r);
    r = await visual(L, "bike", "manoplas", "cromado", "l-v5");
    conferir("bike: manoplas usam as cores do quadro (50)", r.ok && r.d.saldo.coins === 2300 && r.d.estado.corManoplas === "cromado", r);
    r = await visual(L, "bike", "pneu", "cromado", "l-v6");
    conferir("bike: pneu não tem a cor cromado", !r.ok, r);
    r = await rpc(L, "bike_recuperar", { pedidoId: "l-r1" });
    conferir("recuperar a bike custa 30 Coins", r.ok && r.d.pago === true && r.d.taxa === 30 && r.d.saldo.coins === 2270, r);
    r = await rpc(L, "bike_recuperar", { pedidoId: "l-r1" });
    conferir("recuperar com o mesmo pedidoId não cobra de novo", r.ok && r.d.pago === false && r.d.repetido === true && r.d.saldo.coins === 2270, r);

    console.log("   skate");
    r = await compra(L, "skate", "shove_360", "l-s0");
    conferir("skate: avançada bloqueada antes das 10 básicas", !r.ok && /10 básicas \(0\/10\)/.test(r.erro), r);
    r = await compra(L, "skate", "tre_flip", "l-s0b");
    conferir("skate: lendária bloqueada antes das 10 básicas", !r.ok, r);
    r = await compra(L, "skate", "nollie", "l-s0c");
    conferir("skate: básica por 300 Coins", r.ok && r.d.comprado && r.d.preco === 300 && r.d.saldo.coins === 1970 && r.d.estado.equipadas[1] === "nollie", r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idL, id: "lojasL2" + t, motivo: "teste lojas", coins: 5000 });
    okTodas = true;
    for (const [i, m] of ["nose_manual", "fakie", "pop_shove_it", "fs_180", "bs_180", "kickflip", "heelflip", "grind_50_50"].entries()) {
        r = await compra(L, "skate", m, "l-s" + (1 + i));
        okTodas = okTodas && r.ok && r.d.comprado;
    }
    conferir("skate: 9 básicas não liberam as avançadas", okTodas && r.d.saldo.coins === 4570 && !(await compra(L, "skate", "shove_360", "l-s9x")).ok, r);
    r = await compra(L, "skate", "boardslide", "l-s10");
    r = await compra(L, "skate", "tre_flip", "l-s11");
    conferir("skate: com as 10 básicas, 1ª lendária por 100 Rubis (contagem separada da bike)", r.ok && r.d.comprado && r.d.preco === 100 && r.d.saldo.rubis === 430 && r.d.saldo.coins === 4270, r);
    r = await compra(L, "skate", "laser_flip", "l-s12");
    conferir("skate: 2ª lendária por 120 Rubis", r.ok && r.d.comprado && r.d.preco === 120 && r.d.saldo.rubis === 310, r);
    r = await compra(L, "skate", "shove_360", "l-s13");
    conferir("skate: avançada por 600 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 3670, r);
    r = await peca(L, "skate", "shape", 2, "l-sp1");
    conferir("skate: shape nível 2 por 600 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 3070 && r.d.estado.pecas[0] === 2, r);
    r = await peca(L, "skate", "shape", 3, "l-sp2");
    conferir("skate: shape nível 3 por 100 Rubis", r.ok && r.d.comprado && r.d.moeda === "rubis" && r.d.saldo.rubis === 210 && r.d.estado.pecas[0] === 3, r);
    r = await peca(L, "skate", "pegs", 1, "l-sp3");
    conferir("skate: não tem pegs", !r.ok, r);
    r = await visual(L, "skate", "estampa", "3", "l-sv1");
    conferir("skate: estampa por 100 Coins (gravada como número)", r.ok && r.d.comprado && r.d.saldo.coins === 2970 && r.d.estado.estampa === 3, r);
    r = await visual(L, "skate", "estampa", 3, "l-sv2");
    conferir("skate: a mesma estampa não cobra", !r.ok && /assim/.test(r.erro), r);
    r = await visual(L, "skate", "estampa", "11", "l-sv3");
    conferir("skate: só há 11 estampas (0 a 10)", !r.ok, r);
    r = await visual(L, "skate", "trucks", "roxo", "l-sv4");
    const r2 = await visual(L, "skate", "lixa", "rosa", "l-sv5");
    const r3 = await visual(L, "skate", "rodas", "bege", "l-sv6");
    conferir("skate: trucks, lixa e rodas por 50 Coins cada", r.ok && r2.ok && r3.ok && r3.d.saldo.coins === 2820
        && r3.d.estado.corTrucks === "roxo" && r3.d.estado.corLixa === "rosa" && r3.d.estado.corRodas === "bege", [r, r2, r3]);

    console.log("   manobras de pipa");
    r = await compra(L, "pipa", "cabecada", "l-pp0");
    conferir("pipa: avançada bloqueada antes das 5 básicas", !r.ok && /5 básicas \(0\/5\)/.test(r.erro), r);
    okTodas = true;
    for (const [i, m] of ["retao", "tenteio", "manda_linha", "dar_tapa", "bracada"].entries()) {
        r = await compra(L, "pipa", m, "l-pp" + (1 + i));
        okTodas = okTodas && r.ok && r.d.comprado && r.d.preco === 300;
    }
    conferir("pipa: 5 básicas por 300 Coins, vagas na ordem", okTodas && r.d.saldo.coins === 1320 && r.d.estado.equipadas.join() === "desbicar,retao,tenteio,manda_linha", r);
    r = await compra(L, "pipa", "cabecada", "l-pp6");
    conferir("pipa: avançada por 600 Coins depois das básicas", r.ok && r.d.comprado && r.d.saldo.coins === 720, r);
    r = await compra(L, "pipa", "oito", "l-pp7");
    conferir("pipa: 1ª lendária por 100 Rubis", r.ok && r.d.comprado && r.d.preco === 100 && r.d.saldo.rubis === 110, r);
    r = await compra(L, "pipa", "cabecada_dupla", "l-pp8");
    conferir("pipa: 2ª lendária custa 120 e é recusada com 110 Rubis", !r.ok && /faltam 10/.test(r.erro), r);
    r = await rpc(L, "manobra_equipar", { loja: "pipa", manobra: "oito", vaga: 0 });
    conferir("pipa: equipar troca o Desbicar pela Oito", r.ok && r.d.estado.equipadas[0] === "oito" && r.d.estado.colecao.indexOf("desbicar") >= 0, r);
    r = await peca(L, "pipa", "vela", 1, "l-pp9");
    conferir("pipa: a loja de manobras de pipa não vende peças por esta rota", !r.ok, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idL, id: "lojasL3" + t, motivo: "teste lojas", coins: 2000 });
    const antesCorrida = await est(L);
    const corrida = await Promise.all([compra(L, "pipa", "finta", "l-c1"), compra(L, "pipa", "rasante", "l-c2")]);
    const depoisCorrida = await est(L);
    const nCompradas = ["finta", "rasante"].filter(m => depoisCorrida.lojas.pipa.colecao.indexOf(m) >= 0).length;
    conferir("pipa: duas compras ao mesmo tempo não se perdem (cobrado = manobras que entraram)",
        nCompradas >= 1 && nCompradas === corrida.filter(x => x.ok && x.d.comprado).length && depoisCorrida.saldo.coins === antesCorrida.saldo.coins - 600 * nCompradas,
        { corrida: corrida, antes: antesCorrida.saldo, depois: depoisCorrida.saldo, nCompradas: nCompradas });

    console.log("   responsável e Rubis");
    const N = await contaBeta("lojas.n." + t + "@teste.pv", "n2" + t, "2016-03-03");
    const idN = idDoToken(N);
    await rpc(N, "conta_nascimento", { nascimento: "2016-03-03" });
    const codN = (await rpc(N, "responsavel_codigo")).d.codigo;
    await rpc(A, "responsavel_aceitar", { codigo: codN });
    okTodas = true;
    for (const [i, m] of ["retao", "tenteio", "manda_linha", "dar_tapa", "bracada"].entries()) {
        r = await compra(N, "pipa", m, "n-" + i);
        okTodas = okTodas && r.ok && r.d.comprado;
    }
    conferir("criança compra manobras com Coins", okTodas && r.d.saldo.coins === 500, r);
    r = await compra(N, "pipa", "oito", "n-5");
    conferir("criança sem liberação não compra lendária (Rubis)", !r.ok && /respons/.test(r.erro), r);
    r = await peca(N, "bike", "rodas", 3, "n-6");
    conferir("criança sem liberação não compra peça nível 3 (Rubis)", !r.ok && /respons/.test(r.erro), r);
    r = await peca(N, "bike", "rodas", 1, "n-7");
    conferir("criança compra peça nível 1 (Coins)", r.ok && r.d.comprado && r.d.saldo.coins === 200, r);
    await rpc(A, "responsavel_controles", { menorId: idN, gastarRubis: true });
    r = await compra(N, "pipa", "oito", "n-8");
    conferir("depois do responsável liberar, a criança compra a lendária", r.ok && r.d.comprado && r.d.saldo.rubis === 200, r);

    console.log("   saldo inicial gasto nestas lojas");
    const M = await contaBeta("lojas.m." + t + "@teste.pv", "m2" + t, "1991-09-09");
    const idM = idDoToken(M);
    await rpc(M, "conta_nascimento", { nascimento: "1991-09-09" });
    await compra(M, "bike", "manual", "m-1");
    await compra(M, "bike", "peg_wheelie", "m-2");
    r = await peca(M, "bike", "pegs", 1, "m-3");
    conferir("1º par de pegs leva as manobras de pegs da coleção para a vaga livre", r.ok && r.d.comprado && r.d.foramParaAsVagas.join() === "peg_wheelie"
        && r.d.estado.equipadas.join() === "wheelie,manual,peg_wheelie,", r);
    await compra(M, "bike", "fakie", "m-4"); await compra(M, "bike", "track_stand", "m-5"); await compra(M, "bike", "endo", "m-6");
    await visual(M, "bike", "quadro", "verde", "m-7"); await visual(M, "bike", "pneu", "branco", "m-8");
    await visual(M, "bike", "guidao", "preto", "m-9"); r = await visual(M, "bike", "selim", "preto", "m-10");
    conferir("M gastou os 2000 Coins iniciais na bicicletaria", r.ok && r.d.saldo.coins === 0, r);
    r = await rpc(M, "bike_recuperar", { pedidoId: "m-11" });
    conferir("recuperar a bike sem Coins é recusado", !r.ok && /insuficientes/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idM, id: "lojasM" + t, motivo: "teste lojas", coins: 950 });
    r = await rpc(M, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "m-12" });
    conferir("M compra skin com Coins ganhas jogando", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(M, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });
    if (!r.ok && /libera com/.test(r.erro)) {
        conferir("conta nova ainda não troca (" + r.erro + ")", true);
    } else {
        conferir("o saldo inicial gasto nas lojas foi descontado: a skin comprada depois pode ser trocada", r.ok && r.d.troca.situacao === "aberta", r);
        if (r.ok) await rpc(M, "troca_fechar", { troca: r.d.troca.id });
    }

    console.log("== serviços da Reelo Pipas (skins, completar linha, recuperar, restaurar, vender)");
    // P: adulto com o equipamento inicial (eq1 = pipa montada com eq2..eq6, eq7 = carretel, eq8 = linha de 50 m)
    const P = await contaBeta("servicos.p." + t + "@teste.pv", "p" + t, "1989-05-05");
    const idP = idDoToken(P);
    await rpc(P, "conta_nascimento", { nascimento: "1989-05-05" });
    const evento = (pedido) => srv("servidor_equip_evento", Object.assign({ segredo: SEG_CIDADE, userId: idP }, pedido));
    const itemDe = (eq, uid) => eq.itens.find(x => x.uid === uid);

    console.log("   skins");
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_PAPEL, pedidoId: "p-k1" });
    conferir("skin de papel (Raia) por 410 Coins: entra na coleção e já vai para a pipa equipada", r.ok && r.d.comprado && r.d.preco === 410 && r.d.saldo.coins === 1590
        && r.d.equip.skins.indexOf(SKIN_PAPEL) >= 0 && r.d.aplicada === true && itemDe(r.d.equip, "eq1").skin === SKIN_PAPEL && itemDe(r.d.equip, "eq1").material === "Papel", r);
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_PAPEL, pedidoId: "p-k1" });
    conferir("skin com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1590, r);
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_PAPEL, pedidoId: "p-k2" });
    conferir("não compra skin que já tem", !r.ok && /já tem/.test(r.erro), r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_branca", pedidoId: "p-k2b" });
    conferir("aparência padrão (grátis) não se compra", !r.ok, r);
    for (const [i, id] of SKINS_APAGADAS.entries()) {
        r = await rpc(P, "pipa_skin_comprar", { skin: id, pedidoId: "p-kx" + i });
        conferir("Reelo Pipas não vende skin apagada do jogo: " + id, !r.ok, r);
    }
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_A, pedidoId: "p-k3" });
    conferir("pipa-modelo de tecido (Delta Verde, 950) troca o material da vela", r.ok && r.d.comprado && r.d.preco === 950 && r.d.saldo.coins === 640 && itemDe(r.d.equip, "eq1").material === "Tecido", r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_modelo_leao", pedidoId: "p-k2c" });
    conferir("pipa-modelo Delta Leão custa 900 e é recusada com 640", !r.ok && /faltam 260/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idP, id: "servP1" + t, motivo: "teste serviços", coins: 5000 });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idP, id: "servP2" + t, motivo: "teste serviços", coins: 660 });
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_modelo_leao", pedidoId: "p-k4" });
    conferir("pipa-modelo comprada pelo preço do catálogo do jogo (900, tecido)", r.ok && r.d.comprado && r.d.preco === 900 && r.d.saldo.coins === 5400 && itemDe(r.d.equip, "eq1").material === "Tecido", r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "" });
    conferir("tirar a skin volta à aparência padrão (papel)", r.ok && itemDe(r.d.equip, "eq1").skin === "" && itemDe(r.d.equip, "eq1").material === "Papel", r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: SKIN_PAPEL });
    conferir("aplicar uma skin da coleção é grátis", r.ok && itemDe(r.d.equip, "eq1").skin === SKIN_PAPEL && (await est(P)).saldo.coins === 5400, r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "pipa_modelo_tigre" });
    conferir("não aplica skin que não tem", !r.ok, r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "pipa_fogo" });
    conferir("não aplica skin apagada do jogo", !r.ok, r);

    console.log("   completar linha");
    r = await rpc(P, "equip_completar_linha", { pedidoId: "p-l0" });
    conferir("linha cheia não se completa", !r.ok && /completa/.test(r.erro), r);
    r = await rpc(P, "servidor_equip_evento", { segredo: SEG_CIDADE, userId: idP, id: "x", evento: "desgaste_linha" });
    conferir("jogador não chama o evento de equipamento da cidade", !r.ok, r);
    r = await srv("servidor_equip_evento", { userId: idP, id: "pdes0" + t, evento: "desgaste_linha" });
    conferir("evento de equipamento sem o segredo da cidade é recusado", !r.ok, r);
    r = await evento({ id: "pdes1" + t, evento: "desgaste_linha" });
    conferir("fim de batalha: a linha equipada perde 10% (50 → 45 m)", r.ok && r.d.aplicado && itemDe(r.d.equip, "eq8").metros === 45, r);
    r = await evento({ id: "pdes1" + t, evento: "desgaste_linha" });
    conferir("o mesmo evento não se aplica duas vezes", r.ok && r.d.aplicado === false && itemDe(r.d.equip, "eq8").metros === 45, r);
    r = await rpc(P, "equip_completar_linha", { pedidoId: "p-l1" });
    conferir("completar linha nível 1: 40% da linha nova (20 Coins), volta aos 50 m", r.ok && r.d.completada && r.d.preco === 20 && r.d.moeda === "coins" && r.d.saldo.coins === 5380 && itemDe(r.d.equip, "eq8").metros === 50, r);
    r = await rpc(P, "equip_completar_linha", { pedidoId: "p-l1" });
    conferir("completar com o mesmo pedidoId não cobra de novo", r.ok && r.d.completada === false && r.d.saldo.coins === 5380, r);

    console.log("   recuperar pipa");
    r = await rpc(P, "equip_recuperar", { uid: "eq1", pedidoId: "p-r0" });
    conferir("não recupera pipa que não está na loja", !r.ok && /não está na loja/.test(r.erro), r);
    r = await evento({ id: "ploja1" + t, evento: "pipa_para_loja" });
    conferir("pipa não recolhida vai para a loja com as peças e sai do equipamento", r.ok && r.d.aplicado && r.d.equip.pipa === ""
        && itemDe(r.d.equip, "eq1").local === "loja" && itemDe(r.d.equip, "eq2").local === "loja", r);
    r = await rpc(P, "equip_recuperar", { uid: "eq1", pedidoId: "p-r1" });
    conferir("recuperar (maior nível 1–4) custa 250 e, sem pipa equipada, volta equipada", r.ok && r.d.recuperada && r.d.preco === 250 && r.d.saldo.coins === 5130
        && r.d.equip.pipa === "eq1" && itemDe(r.d.equip, "eq1").local === "bag" && itemDe(r.d.equip, "eq6").local === "bag", r);
    r = await rpc(P, "equip_recuperar", { uid: "eq1", pedidoId: "p-r1" });
    conferir("recuperar com o mesmo pedidoId não cobra de novo", r.ok && r.d.recuperada === false && r.d.saldo.coins === 5130, r);

    console.log("   poste e restaurar");
    r = await evento({ id: "pposte0" + t, evento: "pipa_no_poste" });
    conferir("pipa no poste precisa do pé do poste (x, y, z)", !r.ok, r);
    r = await evento({ id: "pposte1" + t, evento: "pipa_no_poste", x: 10.5, y: 0, z: -3 });
    conferir("pipa enroscada fica no poste e sai do equipamento", r.ok && r.d.aplicado && r.d.equip.pipa === "" && itemDe(r.d.equip, "eq1").local === "poste" && itemDe(r.d.equip, "eq1").posteX === 10.5, r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t0" });
    conferir("pipa ainda no poste (não rasgada) não se restaura", !r.ok && /rasgada/.test(r.erro), r);
    r = await evento({ id: "presg1" + t, evento: "resgatar_poste", uid: "eq1" });
    conferir("resgatada do poste: volta rasgada, para a bag, e equipada (estava sem pipa)", r.ok && r.d.aplicado && r.d.destino === "bag"
        && itemDe(r.d.equip, "eq1").rasgada === true && r.d.equip.pipa === "eq1", r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t1" });
    conferir("restaurar pipa nível 1: 60% de 50 = 30 Coins (acima do mínimo de 25)", r.ok && r.d.restaurada && r.d.preco === 30 && r.d.saldo.coins === 5100 && itemDe(r.d.equip, "eq1").rasgada === false, r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t1" });
    conferir("restaurar com o mesmo pedidoId não cobra de novo", r.ok && r.d.restaurada === false && r.d.saldo.coins === 5100, r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t2" });
    conferir("pipa já restaurada não se restaura de novo", !r.ok, r);

    console.log("   vender");
    r = await rpc(P, "loja_comprar_equip", { tipo: "armacao", nivel: 3, moeda: "coins", pedidoId: "p-e1" });
    const armacao = r.ok ? r.d.peca.uid : "";
    r = await rpc(P, "equip_vender", { uid: armacao, pedidoId: "p-v1" });
    conferir("vender armação nível 3: 35% de 200 = 70 Coins, e ela sai do equipamento", r.ok && r.d.vendido && r.d.valor === 70 && r.d.saldo.coins === 4970 && !itemDe(r.d.equip, armacao), r);
    r = await rpc(P, "equip_vender", { uid: armacao, pedidoId: "p-v1" });
    conferir("vender com o mesmo pedidoId não paga de novo", r.ok && r.d.vendido === false && r.d.saldo.coins === 4970, r);
    r = await rpc(P, "equip_vender", { uid: armacao, pedidoId: "p-v2" });
    conferir("item já vendido não se vende de novo", !r.ok, r);
    r = await rpc(P, "loja_comprar_equip", { tipo: "linha", nivel: 1, moeda: "coins", pedidoId: "p-e2" });
    r = await rpc(P, "equip_vender", { uid: r.d.peca.uid, pedidoId: "p-v3" });
    conferir("vender linha cheia nível 1: 35% de 50 arredondado para baixo = 17", r.ok && r.d.vendido && r.d.valor === 17, r);
    r = await rpc(P, "loja_comprar_equip", { tipo: "carretel", nivel: 2, moeda: "coins", pedidoId: "p-e3" });
    r = await rpc(P, "equip_vender", { uid: r.d.peca.uid, pedidoId: "p-v4" });
    conferir("vender carretel sem linha nível 2: 35 Coins", r.ok && r.d.vendido && r.d.valor === 35, r);
    r = await rpc(P, "equip_vender", { uid: "eq7", pedidoId: "p-v5" });
    conferir("não vende o carretel equipado", !r.ok && /equipamento/.test(r.erro), r);
    r = await rpc(P, "equip_vender", { uid: "eq2", pedidoId: "p-v6" });
    conferir("não vende peça montada numa pipa", !r.ok && /soltos/.test(r.erro), r);
    r = await rpc(P, "equip_vender", { uid: "eq1", pedidoId: "p-v7" });
    conferir("não vende pipa montada", !r.ok, r);
    r = await rpc(P, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "p-e4" });
    r = await rpc(P, "equip_vender", { uid: r.d.peca.uid, pedidoId: "p-v8" });
    conferir("item nível 10 não se vende (sem valor de recompra)", !r.ok && /nível 10/.test(r.erro), r);

    console.log("   venda de item do saldo inicial");
    // Q: compra uma armação com o saldo inicial e vende; o valor volta para o saldo inicial (sem virar moeda "ganha")
    const Q = await contaBeta("servicos.q." + t + "@teste.pv", "q" + t, "1993-03-03");
    const idQ = idDoToken(Q);
    await rpc(Q, "conta_nascimento", { nascimento: "1993-03-03" });
    r = await rpc(Q, "loja_comprar_equip", { tipo: "armacao", nivel: 1, moeda: "coins", pedidoId: "q-1" });
    r = await rpc(Q, "equip_vender", { uid: r.d.peca.uid, pedidoId: "q-2" });
    conferir("Q vende a armação comprada com o saldo inicial por 17", r.ok && r.d.vendido && r.d.valor === 17 && r.d.saldo.coins === 1967, r);
    for (const [i, m] of ["manual", "fakie", "track_stand", "endo", "hop_180", "half_cab"].entries()) await compra(Q, "bike", m, "q-b" + i);
    for (const [i, c] of ["quadro", "pneu", "guidao"].entries()) r = await visual(Q, "bike", c, "branco", "q-v" + i);
    conferir("Q gasta 1950 na bicicletaria (sobram os 17 da venda)", r.ok && r.d.saldo.coins === 17, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idQ, id: "servQ" + t, motivo: "teste serviços", coins: 933 });
    r = await rpc(Q, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "q-3" });
    conferir("Q compra skin de 950 (17 do saldo inicial + 933 ganhas)", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(Q, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });
    if (!r.ok && /libera com/.test(r.erro)) conferir("conta nova ainda não troca (" + r.erro + ")", true);
    else conferir("o valor da venda continuou como saldo inicial: a skin não pode ser trocada", !r.ok && /saldo inicial/.test(r.erro), r);

    console.log("== bag: montar, desmontar, equipar pipa e carretel, instalar linha");
    // R: equipamento inicial (eq1 = pipa com eq2..eq6, eq7 = carretel, eq8 = linha); compra peças avulsas na loja
    const R = await contaBeta("montar.r." + t + "@teste.pv", "r2" + t, "1988-08-08");
    const idR = idDoToken(R);
    await rpc(R, "conta_nascimento", { nascimento: "1988-08-08" });
    let nPed = 0;
    const comprarPeca = async (tok, tipo, nivel, moeda) => { const x = await rpc(tok, "loja_comprar_equip", { tipo: tipo, nivel: nivel, moeda: moeda || "coins", pedidoId: "pc-" + (++nPed) }); return x.ok ? x.d.peca.uid : "falhou:" + x.erro; };
    const COMPS = ["armacao", "vela", "cabresto", "rabiola", "reforcos"];
    // 13/12/2026 (regra aprovada em 11/12, item 3, commit 65dd294b5): a rabiola comprada entra na pipa equipada e a que estava
    // nela volta solta para a bag. Para montar com cinco peças avulsas, o teste usa a rabiola que ficou solta.
    const rabiolaSolta = async (tok, nivel, comprada) => {
        const eq = (await rpc(tok, "conta_estado")).d.equip;
        const pipa = eq.itens.find(x => x.uid === eq.pipa);
        const nova = eq.itens.find(x => x.uid === comprada);
        const solta = eq.itens.find(x => x.tipo === "rabiola" && x.nivel === nivel && x.dentro === "" && x.local === "bag" && x.uid !== comprada);
        conferir("rabiola comprada (nível " + nivel + ") entra na pipa equipada e a antiga volta solta para a bag (11/12 item 3)",
            !!pipa && !!nova && nova.dentro === pipa.uid && !!solta, { comprada: nova, solta: solta });
        return solta ? solta.uid : "sem-rabiola-solta";
    };
    const a = []; for (const c of COMPS) a.push(await comprarPeca(R, c, 1));
    a[3] = await rabiolaSolta(R, 1, a[3]);
    const v3 = await comprarPeca(R, "vela", 3);
    r = await rpc(R, "equip_montar", { pecas: a.slice(0, 4) });
    conferir("montar sem as cinco peças é recusado", !r.ok && /Para montar precisa/.test(r.erro), r);
    r = await rpc(R, "equip_montar", { pecas: [a[0], v3, a[2], a[3], a[4]] });
    conferir("peças com mais de um nível de diferença não combinam", !r.ok && /não combinam/.test(r.erro), r);
    r = await rpc(R, "equip_montar", { base: a[0] });
    const X = r.ok ? r.d.pipa.uid : "";
    conferir("'Montar pipa' escolhe a peça de nível mais perto (vela 1, não a 3) e monta a Pipa nível 1", r.ok && r.d.pipa.nivel === 1 && r.d.pipa.nome === "Pipa nível 1"
        && r.d.pipa.origem === "montada" && itemDe(r.d.equip, a[1]).dentro === X && itemDe(r.d.equip, v3).dentro === "", r);
    const b = []; for (const c of COMPS) b.push(await comprarPeca(R, c, 1));
    b[3] = await rabiolaSolta(R, 1, b[3]);
    r = await rpc(R, "equip_montar", { pecas: b });
    conferir("a bag só leva uma pipa além da equipada (montar a terceira é recusado)", !r.ok && /só leva uma pipa/.test(r.erro), r);
    r = await rpc(R, "equip_desmontar", { uid: "eq1" });
    conferir("não desmonta a pipa equipada", !r.ok && /Equipe outra/.test(r.erro), r);
    r = await rpc(R, "equip_equipar_pipa", { uid: X });
    conferir("equipa a pipa montada", r.ok && r.d.equip.pipa === X, r);
    r = await srv("servidor_equip_evento", { segredo: SEG_CIDADE, userId: idR, id: "rloja1" + t, evento: "pipa_para_loja" });
    r = await rpc(R, "equip_desmontar", { uid: X });
    conferir("pipa na loja não se desmonta", !r.ok && /Recupere/.test(r.erro), r);
    r = await rpc(R, "equip_equipar_pipa", { uid: X });
    conferir("pipa na loja não se equipa", !r.ok && /bag/.test(r.erro), r);
    r = await rpc(R, "equip_equipar_pipa", { uid: "eq1" });
    r = await rpc(R, "equip_montar", { pecas: b });
    const Y = r.ok ? r.d.pipa.uid : "";
    conferir("com uma pipa na loja, a bag volta a ter lugar para a pipa extra", r.ok && r.d.pipa.nivel === 1, r);
    // 02/12/2026: regra aprovada em 01/12 (lote 01/12 item 04, commit 9343f8319 — baú do quarto sem limite): com a bag cheia
    // a pipa recuperada da loja NÃO é mais recusada; vai para o baú. Antes este teste esperava a recusa ("só leva uma pipa").
    r = await rpc(R, "equip_desmontar", { uid: Y });
    conferir("desmontar devolve as cinco peças soltas e a pipa some", r.ok && !itemDe(r.d.equip, Y) && b.every(u => itemDe(r.d.equip, u).dentro === ""), r);
    r = await rpc(R, "equip_recuperar", { uid: X, pedidoId: "r-rec2" });
    conferir("com lugar na bag, recupera por 250 e não troca a pipa equipada", r.ok && r.d.recuperada && r.d.preco === 250 && r.d.equip.pipa === "eq1" && itemDe(r.d.equip, X).local === "bag", r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idR, id: "rloja2r" + t, motivo: "teste recuperar bag cheia", coins: 250 });
    r = await rpc(R, "equip_equipar_pipa", { uid: X });
    r = await srv("servidor_equip_evento", { segredo: SEG_CIDADE, userId: idR, id: "rloja2" + t, evento: "pipa_para_loja" });
    r = await rpc(R, "equip_equipar_pipa", { uid: "eq1" });
    r = await rpc(R, "equip_montar", { pecas: b });
    const Y2 = r.ok ? r.d.pipa.uid : "";
    const antesRec = (await est(R)).saldo.coins;
    r = await rpc(R, "equip_recuperar", { uid: X, pedidoId: "r-rec3" });
    conferir("bag cheia (equipada + extra): recuperar a pipa da loja cobra 250 e ela vai para o baú do quarto (sem limite)", r.ok && r.d.recuperada && r.d.preco === 250 && r.d.equip.pipa === "eq1" && itemDe(r.d.equip, X).local === "bau" && itemDe(r.d.equip, Y2).local === "bag" && r.d.saldo.coins === antesRec - 250, r);
    r = await rpc(R, "equip_desmontar", { uid: Y2 });
    const c3 = await comprarPeca(R, "carretel", 3);
    r = await rpc(R, "equip_equipar_carretel", { uid: c3 });
    conferir("carretel nível 3 com pipa nível 1: conjunto incompatível", !r.ok && /incompatível/.test(r.erro), r);
    const c2 = await comprarPeca(R, "carretel", 2);
    r = await rpc(R, "equip_equipar_carretel", { uid: c2 });
    conferir("carretel nível 2 com pipa nível 1 equipa e o maior nível sobe para 2", r.ok && r.d.equip.carretel === c2 && r.d.equip.maiorNivel === 2, r);
    // 13/12/2026: regras aprovadas em 11/12 (item 17b, commit 65dd294b5): a linha não tem mais teto por nível no carretel e, com
    // linha já instalada, os metros da nova SOMAM na que está lá (o rolinho é gasto). O conjunto continua valendo no carretel equipado.
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idR, id: "rpipa2" + t, motivo: "teste pipa nível 2", coins: 2000 });
    const l3 = await comprarPeca(R, "linha", 3);
    conferir("compra a linha nível 3", !/^falhou/.test(l3), l3);
    r = await rpc(R, "equip_instalar_linha", { linha: l3 });
    conferir("linha nível 3 no carretel 2 com a pipa nível 1 equipada: conjunto incompatível (nada muda)", !r.ok && /incompatível/.test(r.erro), r);
    // pipa nível 2 (conjunto 2/2/3, compatível) para instalar a linha nível 3 no carretel nível 2
    const w = []; for (const c of COMPS) w.push(await comprarPeca(R, c, 2));
    const w2 = await comprarPeca(R, "rabiola", 2);
    conferir("compra as peças da Pipa nível 2", w.concat([w2]).every(u => !/^falhou/.test(u)), w.concat([w2]));
    w[3] = await rabiolaSolta(R, 2, w2);
    r = await rpc(R, "equip_montar", { pecas: w });
    const W = r.ok ? r.d.pipa.uid : "";
    conferir("monta a Pipa nível 2", r.ok && r.d.pipa.nivel === 2, r);
    r = await rpc(R, "equip_equipar_pipa", { uid: W });
    conferir("pipa nível 2 com carretel nível 2 equipa", r.ok && r.d.equip.pipa === W && r.d.equip.carretel === c2, r);
    r = await rpc(R, "equip_instalar_linha", { linha: l3 });
    conferir("linha nível 3 (80 m) entra no carretel nível 2: sem teto por nível (11/12 item 17b)", r.ok && itemDe(r.d.equip, l3).dentro === c2 && itemDe(r.d.equip, l3).metros === 80, r);
    const l2 = await comprarPeca(R, "linha", 2);
    const m2 = itemDe((await rpc(R, "conta_estado")).d.equip, l2).metros;
    r = await rpc(R, "equip_instalar_linha", { linha: l2 });
    conferir("outra linha no carretel equipado: os metros somam na que está lá e o rolinho some (11/12 item 17b)", r.ok && !itemDe(r.d.equip, l2)
        && itemDe(r.d.equip, l3).dentro === c2 && itemDe(r.d.equip, l3).metros === 80 + m2 && itemDe(r.d.equip, l3).metrosCheio === 80 + m2, r);
    r = await rpc(R, "equip_instalar_linha", { linha: "eq8", carretel: c3 });
    conferir("instala linha num carretel que não está equipado (nível 3, sem conferir o conjunto)", r.ok && itemDe(r.d.equip, "eq8").dentro === c3 && r.d.equip.carretel === c2, r);

    console.log("   subindo de nível: recuperar 350/500 e linha nível 10");
    // S: sem pipa (foi para a loja), sobe um nível por vez só com carretéis até o 10
    const S = await contaBeta("montar.s." + t + "@teste.pv", "s" + t, "1987-07-07");
    const idS = idDoToken(S);
    await rpc(S, "conta_nascimento", { nascimento: "1987-07-07" });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idS, id: "montS1" + t, motivo: "teste montar", coins: 5000 });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idS, id: "montS2" + t, motivo: "teste montar", coins: 5000 });
    await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idS, pagamentoId: "montS" + t, pacote: "rubi_550" });
    const eventoS = (id, ev) => srv("servidor_equip_evento", { segredo: SEG_CIDADE, userId: idS, id: id + t, evento: ev });
    await eventoS("sloja1", "pipa_para_loja");
    const car = {};
    car[3] = await comprarPeca(S, "carretel", 3);
    r = await rpc(S, "equip_equipar_carretel", { uid: car[3] });
    conferir("não pula nível: carretel 3 com maior nível 1", !r.ok && /pular níveis/.test(r.erro), r);
    let subiu = true;
    for (let n = 2; n <= 5; n++) {
        if (!car[n]) car[n] = await comprarPeca(S, "carretel", n);
        r = await rpc(S, "equip_equipar_carretel", { uid: car[n] });
        subiu = subiu && r.ok && r.d.equip.maiorNivel === n;
    }
    conferir("equipando um nível por vez, o maior nível sobe até 5", subiu, r);
    r = await rpc(S, "equip_recuperar", { uid: "eq1", pedidoId: "s-rec1" });
    conferir("recuperar com maior nível 5–7 custa 350", r.ok && r.d.recuperada && r.d.preco === 350, r);
    r = await rpc(S, "equip_equipar_carretel", { uid: car[2] });
    conferir("o maior nível não desce ao equipar um carretel menor", r.ok && r.d.equip.maiorNivel === 5, r);
    r = await rpc(S, "equip_equipar_carretel", { uid: car[5] });
    conferir("pipa nível 1 equipada com carretel 5: incompatível", !r.ok && /incompatível/.test(r.erro), r);
    await eventoS("sloja2", "pipa_para_loja");
    subiu = true;
    for (let n = 5; n <= 8; n++) {
        if (!car[n]) car[n] = await comprarPeca(S, "carretel", n);
        r = await rpc(S, "equip_equipar_carretel", { uid: car[n] });
        subiu = subiu && r.ok && r.d.equip.maiorNivel === n;
    }
    conferir("o maior nível sobe até 8", subiu, r);
    r = await rpc(S, "equip_recuperar", { uid: "eq1", pedidoId: "s-rec2" });
    conferir("recuperar com maior nível 8+ custa 500", r.ok && r.d.recuperada && r.d.preco === 500, r);
    await eventoS("sloja3", "pipa_para_loja");
    car[9] = await comprarPeca(S, "carretel", 9);
    car[10] = await comprarPeca(S, "carretel", 10, "rubis");
    await rpc(S, "equip_equipar_carretel", { uid: car[9] });
    r = await rpc(S, "equip_equipar_carretel", { uid: car[10] });
    conferir("carretel nível 10 (Rubis) equipado, maior nível 10", r.ok && r.d.equip.carretel === car[10] && r.d.equip.maiorNivel === 10, r);
    const l10 = await comprarPeca(S, "linha", 10, "rubis");
    r = await rpc(S, "equip_instalar_linha", { linha: l10, carretel: car[9] });
    // 13/12/2026: 11/12 item 17b (commit 65dd294b5) tirou o teto por nível: a linha 10 entra no carretel 9 (não equipado) com os 300 m
    conferir("linha nível 10 (300 m) entra no carretel 9 (260 m): sem teto por nível (11/12 item 17b)", r.ok && itemDe(r.d.equip, l10).dentro === car[9] && itemDe(r.d.equip, l10).metros === 300 && r.d.equip.carretel === car[10], r);
    r = await rpc(S, "equip_instalar_linha", { linha: l10 });
    conferir("linha nível 10 instalada no carretel 10 equipado", r.ok && itemDe(r.d.equip, l10).dentro === car[10] && itemDe(r.d.equip, l10).metros === 300, r);
    await eventoS("sdes1", "desgaste_linha");
    const antesL10 = await est(S);
    r = await rpc(S, "equip_completar_linha", { pedidoId: "s-l10" });
    conferir("completar linha nível 10 custa 3 Rubis (Coins não mudam) e volta aos 300 m", r.ok && r.d.completada && r.d.preco === 3 && r.d.moeda === "rubis" && r.d.metros === 300
        && r.d.saldo.rubis === antesL10.saldo.rubis - 3 && r.d.saldo.coins === antesL10.saldo.coins && itemDe(r.d.equip, l10).metros === 300, r);

    console.log("== cidade e bilhete");
    r = await rpc(A, "cidade_entrar");
    conferir("sem cidade ligada, avisa para tentar depois", !r.ok, r);
    await srv("servidor_cidade_status", { segredo: SEG_CIDADE, cidade: "adultos-1", faixa: "18mais", endereco: "cidade1.teste", porta: 7770, jogadores: 10 });
    await srv("servidor_cidade_status", { segredo: SEG_CIDADE, cidade: "adultos-cheia", faixa: "18mais", endereco: "cheia.teste", porta: 7771, jogadores: 64 });
    await srv("servidor_cidade_status", { segredo: SEG_CIDADE, cidade: "criancas-1", faixa: "9a12", endereco: "kids.teste", porta: 7772, jogadores: 3 });
    r = await rpc(A, "cidade_entrar");
    const partes = r.ok ? r.d.bilhete.split("|") : [];
    const assinaturaCerta = partes.length === 5 && crypto.createHmac("sha256", SEG_CIDADE).update(partes.slice(0, 4).join("|")).digest("hex") === partes[4].toLowerCase();
    conferir("adulto vai para a cidade adulta com vaga, bilhete assinado", r.ok && r.d.endereco === "cidade1.teste" && partes[0] === idA && assinaturaCerta, r);
    r = await rpc(C, "cidade_entrar");
    conferir("criança vai para a cidade da faixa dela", r.ok && r.d.endereco === "kids.teste", r);
    r = await srv("servidor_jogador", { segredo: SEG_CIDADE, userId: idA });
    conferir("cidade recebe o jogador sem estado de missão da história", r.ok && !("emMissao" in r.d) && !("missao" in r.d) && !!r.d.apelido, r);

    console.log("== troca");
    // E gasta o saldo inicial inteiro (2000) em 3 skins (sem troca) e compra outra com Coins ganhas jogando (com troca)
    const E = await contaBeta("adulto.e." + t + "@teste.pv", "e" + t, "1992-07-20");
    const idE = idDoToken(E);
    await rpc(E, "conta_nascimento", { nascimento: "1992-07-20" });
    r = await rpc(E, "loja_comprar", { item: SKIN_E, moeda: "coins", pedidoId: "e-1" });
    conferir("E compra skin de 950 com o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 1050, r);
    r = await rpc(E, "loja_comprar", { item: "pipa_modelo_passaro", moeda: "coins", pedidoId: "e-1b" });
    conferir("E compra skin de 650 com o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 400, r);
    r = await rpc(E, "loja_comprar", { item: "pipa_modelo_raia_estrela_roxa", moeda: "coins", pedidoId: "e-1c" });
    conferir("E compra skin de 400 e zera o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idE, id: "disputa" + t, motivo: "disputa", coins: 950 });
    r = await rpc(E, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "e-2" });
    conferir("E compra skin de 950 com Coins ganhas jogando", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(E, "troca_propor", { para: idB, meus: [SKIN_E], seus: [] });
    if (!r.ok && /libera com/.test(r.erro)) {
        // servidor de produção: a troca exige dias de conta e estas contas acabaram de nascer
        conferir("conta nova ainda não troca (" + r.erro + ")", true);
        console.log("  (resto da troca pulado: só dá para testar no teste local, com TESTE_TROCA_DIAS=0)");
    } else {
    conferir("item comprado com o saldo inicial não se troca", !r.ok && /saldo inicial/.test(r.erro), r);
    r = await rpc(A, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });
    conferir("A também não troca a skin que comprou com o saldo inicial", !r.ok && /saldo inicial/.test(r.erro), r);
    r = await rpc(E, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });
    conferir("troca só de itens: proposta criada com o item comprado com Coins ganhas", r.ok && r.d.troca.situacao === "aberta", r);
    const troca = r.ok ? r.d.troca.id : "";
    r = await rpc(E, "troca_propor", { para: idC, meus: [SKIN_A], seus: [] });
    conferir("adulto não troca com criança (faixas diferentes)", !r.ok, r);
    r = await rpc(E, "troca_propor", { para: idB, meus: ["pipa_branca"], seus: [] });
    conferir("item de graça não se troca", !r.ok, r);
    r = await rpc(E, "troca_aceitar", { troca: troca });
    conferir("quem propôs não pode aceitar", !r.ok, r);
    r = await rpc(B, "troca_aceitar", { troca: troca });
    conferir("B aceita e recebe a skin", r.ok && r.d.itens.indexOf(SKIN_A) >= 0, r);
    const estE = (await rpc(E, "conta_estado")).d;
    conferir("E ficou sem a skin", estE.itens.indexOf(SKIN_A) < 0, estE.itens);
    r = await rpc(B, "troca_aceitar", { troca: troca });
    conferir("troca não acontece duas vezes", !r.ok, r);
    }

    console.log("== chat");
    const sC = await socket(C), sA = await socket(A), sB = await socket(B);
    let m = await sC.enviar({ channel_join: { target: "cidade:9a12:c1", type: 1, persistence: false, hidden: false } });
    conferir("chat desligado pelo responsável bloqueia a criança", !!m.error, m);
    await rpc(A, "responsavel_controles", { menorId: idC, chat: "frases" });
    sC.fechar();
    const sC2 = await socket(C);
    m = await sC2.enviar({ channel_join: { target: "cidade:9a12:c1", type: 1, persistence: false, hidden: false } });
    conferir("criança entra na sala da faixa dela", !!m.channel, m);
    const canalC = m.channel && m.channel.id;
    m = await sC2.enviar({ channel_message_send: { channel_id: canalC, content: JSON.stringify({ texto: "oi tudo bem" }) } });
    conferir("criança não manda texto livre", !!m.error, m);
    m = await sC2.enviar({ channel_message_send: { channel_id: canalC, content: JSON.stringify({ frase: "bora_pipa" }) } });
    conferir("criança manda frase pronta", !!m.channel_message_ack, m);
    m = await sA.enviar({ channel_join: { target: "cidade:9a12:c1", type: 1, persistence: false, hidden: false } });
    conferir("adulto não entra na sala das crianças", !!m.error, m);
    m = await sA.enviar({ channel_join: { target: idC, type: 2, persistence: false, hidden: false } });
    conferir("adulto não abre conversa direta com criança", !!m.error, m);
    m = await sA.enviar({ channel_join: { target: "grupo-qualquer", type: 3, persistence: false, hidden: false } });
    conferir("chat de grupo é recusado", !!m.error, m);
    m = await sB.enviar({ channel_join: { target: "cidade:18mais:c1", type: 1, persistence: true, hidden: false } });
    const canalB = m.channel && m.channel.id;
    let recebida = null;
    const sObs = await socket(A);
    await sObs.enviar({ channel_join: { target: "cidade:18mais:c1", type: 1, persistence: true, hidden: false } });
    m = await sB.enviar({ channel_message_send: { channel_id: canalB, content: JSON.stringify({ texto: "que porra de vento" }) } });
    conferir("adulto não verificado manda texto", !!m.channel_message_ack, m);
    const hist = await http("/v2/channel/" + encodeURIComponent(canalB) + "?limit=5&forward=false", { headers: { Authorization: "Bearer " + B } });
    const ultima = hist.corpo.messages && hist.corpo.messages[0] && JSON.parse(hist.corpo.messages[0].content);
    conferir("palavrão vira asteriscos para adulto não verificado", ultima && ultima.texto === "que ***** de vento", ultima);
    // o filtro: disfarces com número/acento, frase inteira, e palavras normais do jogo que NÃO podem ser bloqueadas
    const casos = [
        ["p0rr4 de vento", "***** de vento"], ["MERDA!", "*****!"], ["seu filho da  puta", "seu ***** **  ****"],
        ["que cuzão", "que *****"], ["vai se fud3r", "*** ** *****"],
        ["olha o pica-pau na árvore", "olha o pica-pau na árvore"], ["tenha cuidado", "tenha cuidado"],
        ["o rabo da pipa", "o rabo da pipa"], ["rola uma pipa?", "rola uma pipa?"], ["meu cachorro e a galinha", "meu cachorro e a galinha"],
        ["vou comer pipoca", "vou comer pipoca"], ["a linha furou", "a linha furou"], ["fui no barbeiro", "fui no barbeiro"],
        ["computador", "computador"], ["sou gay e daí", "sou gay e daí"],
        ["a vaca e o macaco", "a vaca e o macaco"], ["caiu de bunda", "caiu de bunda"], ["coco doce", "coco doce"],
    ];
    for (const [entra, sai] of casos) {
        await sB.enviar({ channel_message_send: { channel_id: canalB, content: JSON.stringify({ texto: entra }) } });
        const h = await http("/v2/channel/" + encodeURIComponent(canalB) + "?limit=1&forward=false", { headers: { Authorization: "Bearer " + B } });
        const u = h.corpo.messages && JSON.parse(h.corpo.messages[0].content);
        conferir("filtro: " + JSON.stringify(entra) + " -> " + JSON.stringify(sai), u && u.texto === sai, u);
    }
    await srv("site_idade_verificada", { segredo: SEG_SITE, userId: idB, maiorDe18: true });
    m = await sB.enviar({ channel_message_send: { channel_id: canalB, content: JSON.stringify({ texto: "que porra de vento" }) } });
    const hist2 = await http("/v2/channel/" + encodeURIComponent(canalB) + "?limit=1&forward=false", { headers: { Authorization: "Bearer " + B } });
    const ultima2 = hist2.corpo.messages && JSON.parse(hist2.corpo.messages[0].content);
    conferir("adulto verificado tem chat livre", ultima2 && ultima2.texto === "que porra de vento", ultima2);
    sC2.fechar(); sA.fechar(); sB.fechar(); sObs.fechar();

    console.log("== login por Discord/Steam (pelo site)");
    const basic = "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64");
    const idDiscord = "discord:" + (100000 + (t % 899999));
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: idDiscord }) });
    conferir("Discord sem assinatura do site é recusado", r.status !== 200, r.corpo);
    const exp = String(Math.floor(Date.now() / 1000) + 300);
    const ass = crypto.createHmac("sha256", SEG_SITE).update(idDiscord + "|" + exp).digest("hex");
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: idDiscord, vars: { exp: exp, assinatura: ass } }) });
    conferir("Discord com assinatura do site entra", r.status === 200 && !!r.corpo.token, r.corpo);
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: "discord:999", vars: { exp: exp, assinatura: ass } }) });
    conferir("assinatura de outro id é recusada", r.status !== 200, r.corpo);

    console.log("== o que o jogo não pode fazer direto");
    r = await http("/v2/storage", { method: "PUT", headers: { Authorization: "Bearer " + D, "Content-Type": "application/json" },
        body: JSON.stringify({ objects: [{ collection: "jogador", key: "inventario", value: JSON.stringify({ itens: ["pipa_fogo"] }) }] }) });
    conferir("jogador não grava inventário direto no armazenamento", r.status !== 200, r.corpo);
    r = await http("/v2/storage/delete", { method: "PUT", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" },
        body: JSON.stringify({ object_ids: [{ collection: "jogador", key: "inventario" }] }) });
    conferir("jogador não apaga o próprio armazenamento", r.status !== 200, r.corpo);
    r = await http("/v2/account/authenticate/device?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: "aparelho-" + t + "-0123456789" }) });
    conferir("conta anônima por aparelho é recusada", r.status !== 200, r.corpo);
    r = await http("/v2/account/link/custom", { method: "POST", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" }, body: JSON.stringify({ id: "discord:4242" }) });
    conferir("não liga Discord à conta sem a assinatura do site", r.status !== 200, r.corpo);
    r = await http("/v2/account", { method: "PUT", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" }, body: JSON.stringify({ display_name: "Caralho" }) });
    conferir("apelido com palavrão é recusado", r.status !== 200, r.corpo);
    r = await http("/v2/account", { method: "PUT", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" }, body: JSON.stringify({ display_name: "Pipeiro da Vila" }) });
    conferir("apelido normal é aceito", r.status === 200, r.corpo);

    await testarOnline(t);   // 01/12/2026: decisões do Modo Online (apelidos, mochila, lojas, moderação)

    console.log("\n" + (total - falhas) + " de " + total + " conferências passaram" + (falhas ? " — " + falhas + " FALHARAM" : ""));
    process.exit(falhas ? 1 : 0);
})().catch(e => { console.error("ERRO NO TESTE:", e); process.exit(3); });
