// Teste do lobby online V4 (lobby.ts, 12/12/2026) contra um Nakama de verdade.
// Uso: PV_TESTE=lobby.js bash testes/rodar_local.sh   (mesmos argumentos de integracao.js)
// Contas reais criadas a cada rodada (cadastro, e-mail confirmado, código do beta), como o launcher faz.
const crypto = require("crypto");
const [URL_BASE, SERVER_KEY, HTTP_KEY, SEG_CIDADE, SEG_SITE] = process.argv.slice(2);
if (!SEG_SITE) { console.error("faltam argumentos"); process.exit(2); }
const SENHA = "senha-de-teste-123";
const BASIC = "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64");

let falhas = 0, total = 0;
function conferir(nome, cond, extra) {
    total++;
    if (cond) console.log("  ok   " + nome);
    else { falhas++; console.log("  FALHA " + nome + (extra !== undefined ? "  -> " + JSON.stringify(extra).slice(0, 600) : "")); }
}
const esperar = (ms) => new Promise(ok => setTimeout(ok, ms));

async function http(caminho, opcoes) {
    const r = await fetch(URL_BASE + caminho, opcoes);
    const t = await r.text();
    let j; try { j = JSON.parse(t); } catch (e) { j = { bruto: t }; }
    return { status: r.status, corpo: j, texto: t };
}
const pub = (nome, corpo) => http("/publico/" + nome, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(corpo || {}) });
const login = (email, senha) => http("/v2/account/authenticate/email?create=false", {
    method: "POST", headers: { Authorization: BASIC, "Content-Type": "application/json" }, body: JSON.stringify({ email: email, password: senha }) });
function tokenTeste() {
    const exp = String(Math.floor(Date.now() / 1000) + 300);
    return "pv-teste." + exp + "." + crypto.createHmac("sha256", SEG_SITE).update("turnstile|" + exp).digest("hex");
}
async function rpc(token, id, pedido) {
    const r = await http("/v2/rpc/" + id + "?unwrap", { method: "POST", headers: { Authorization: "Bearer " + token }, body: JSON.stringify(pedido || {}) });
    return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, status: r.status, erro: r.corpo.message || r.corpo.error || JSON.stringify(r.corpo) };
}
async function srv(id, pedido) {
    const r = await http("/v2/rpc/" + id + "?unwrap&http_key=" + encodeURIComponent(HTTP_KEY), { method: "POST", body: JSON.stringify(pedido || {}) });
    return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, status: r.status, erro: r.corpo.message || r.corpo.error || JSON.stringify(r.corpo) };
}

/** Conta pronta para jogar (como o launcher deixa): devolve {token, id, apelido}. */
async function conta(apelido) {
    const email = apelido.toLowerCase() + "@teste.pipa-verso.com";
    let r = await pub("cadastrar", { apelido: apelido, email: email, senha: SENHA, nascimento: "1990-01-01", aceite: true, turnstile: tokenTeste(), teste_sem_idade_minima: true });
    if (r.status !== 200) throw new Error("cadastro " + apelido + ": " + r.texto);
    const c = await srv("teste_beta", { segredo: SEG_SITE, acao: "codigo", email: email, tipo: "confirmar" });
    if (!c.ok) throw new Error("código de " + apelido + ": " + c.erro);
    r = await pub("confirmar_email", { email: email, codigo: c.d.codigo });
    if (r.status !== 200) throw new Error("confirmar " + apelido + ": " + r.texto);
    r = await login(email, SENHA);
    const token = r.corpo.token;
    const g = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 1, lote: "teste-lobby" });
    const a = await rpc(token, "beta_ativar", { codigo: g.d.codigos[0] });
    if (!a.ok) throw new Error("beta " + apelido + ": " + a.erro);
    const conta = await http("/v2/account", { headers: { Authorization: "Bearer " + token } });
    return { token: token, id: conta.corpo.user.id, apelido: apelido };
}

const ficha = (ids) => JSON.stringify({ JsonVersion: "2-0-0", equippedAssetIds: ids, colors: {} });

(async function () {
    const rel = await srv("teste_beta", { segredo: SEG_SITE, acao: "relogio", agora: null });
    if (!rel.ok) { console.error("precisa do servidor LOCAL (rota teste_beta): " + rel.erro); process.exit(2); }
    const t = String(Date.now()).slice(-6);
    const [A, B, C, D, E] = await Promise.all(["Lobi" + t + "a", "Lobi" + t + "b", "Lobi" + t + "c", "Lobi" + t + "d", "Lobi" + t + "e"].map(conta));
    let r;

    console.log("== avatar da conta");
    r = await rpc(A.token, "conta_estado");
    conferir("conta nova vem sem avatar (avatar null)", r.ok && r.d.avatar === null, r);
    const saldoAntes = r.d.saldo;
    const paga = "ReeloWear/Camiseta_J1";
    // 13/12/2026 (CQ da T3): peça paga fora da bag é recusada também na primeira gravação (antes a primeira aceitava tudo)
    r = await rpc(A.token, "avatar_salvar", { ficha: ficha(["AvatarBase/x", paga]) });
    conferir("primeira gravação com peça paga fora da bag é recusada", !r.ok && /comprada/.test(r.erro), r);
    r = await rpc(A.token, "conta_estado");
    conferir("a recusa não grava avatar (continua null)", r.ok && r.d.avatar === null, r.d && r.d.avatar);
    r = await rpc(A.token, "loja_comprar", { item: paga, moeda: "coins", pedidoId: "lob-j1" });
    conferir("comprar a peça paga da primeira criação", r.ok, r);
    const saldoAntes2 = (await rpc(A.token, "conta_estado")).d.saldo;
    r = await rpc(A.token, "avatar_salvar", { ficha: ficha(["AvatarBase/x", paga]) });
    conferir("primeira gravação com a peça paga na bag é aceita", r.ok && r.d.primeira === true, r);
    r = await rpc(A.token, "conta_estado");
    conferir("conta_estado devolve o avatar salvo", r.ok && r.d.avatar && r.d.avatar.ficha.indexOf(paga) >= 0, r.d && r.d.avatar);
    conferir("salvar o avatar não mexe no saldo", r.ok && r.d.saldo.coins === saldoAntes2.coins && r.d.saldo.rubis === saldoAntes2.rubis, [saldoAntes2, r.d && r.d.saldo]);
    r = await rpc(A.token, "avatar_salvar", { ficha: ficha(["AvatarBase/x", paga]) });
    conferir("manter a peça que já estava no avatar salvo é aceito", r.ok && r.d.primeira === false, r);
    r = await rpc(A.token, "avatar_salvar", { ficha: ficha(["AvatarBase/x", "ReeloWear/Camiseta_J5"]) });
    conferir("depois da criação, peça paga fora da bag é recusada", !r.ok && /comprada/.test(r.erro), r);
    r = await rpc(A.token, "loja_comprar", { item: "ReeloWear/Camiseta_J5", moeda: "coins", pedidoId: "lob-j5" });
    conferir("comprar a peça na loja", r.ok, r);
    const depoisCompra = (await rpc(A.token, "conta_estado")).d.saldo;
    r = await rpc(A.token, "avatar_salvar", { ficha: ficha(["AvatarBase/x", "ReeloWear/Camiseta_J5"]) });
    conferir("com a peça na bag o avatar salva", r.ok, r);
    r = await rpc(A.token, "avatar_salvar", { ficha: ficha(["AvatarBase/y", "ReeloWear/Camiseta_J5"]) });
    const s2 = (await rpc(A.token, "conta_estado")).d.saldo;
    conferir("equipar de novo o item comprado não cobra", r.ok && s2.coins === depoisCompra.coins, [depoisCompra, s2]);
    r = await rpc(A.token, "avatar_salvar", { ficha: "não é json" });
    conferir("ficha inválida é recusada e o avatar anterior fica", !r.ok && (await rpc(A.token, "conta_estado")).d.avatar.ficha.indexOf("AvatarBase/y") >= 0, r);
    r = await srv("servidor_jogador", { segredo: SEG_CIDADE, userId: A.id });
    conferir("a cidade recebe o mesmo avatar (servidor_jogador)", r.ok && r.d.avatar && r.d.avatar.ficha.indexOf("AvatarBase/y") >= 0, r);
    r = await rpc(B.token, "conta_estado");
    conferir("o avatar de uma conta não muda o da outra", r.ok && r.d.avatar === null, r.d && r.d.avatar);

    console.log("== presença e amigos pelo apelido");
    for (const x of [A, B, C, D, E]) await rpc(x.token, "lobby_presenca", { onde: "lobby" });
    r = await rpc(A.token, "amigos_lista");
    conferir("sem amigos: lista vazia", r.ok && r.d.amigos.length === 0, r);
    r = await rpc(A.token, "amigos_pedir", { apelido: "ninguem-com-esse-nome-" + t });
    conferir("apelido que não existe é recusado", !r.ok, r);
    r = await rpc(A.token, "amigos_pedir", { apelido: A.apelido });
    conferir("não dá para se adicionar", !r.ok, r);
    for (const x of [B, C, D, E]) {
        r = await rpc(A.token, "amigos_pedir", { apelido: x.apelido.toUpperCase() });
        conferir("pedido de amizade para " + x.apelido + " (sem diferença de maiúsculas)", r.ok && r.d.id === x.id, r);
    }
    r = await rpc(B.token, "amigos_lista");
    conferir("B vê o pedido recebido de A", r.ok && r.d.recebidos.length === 1 && r.d.recebidos[0].id === A.id, r);
    for (const x of [B, C, D, E]) { r = await rpc(x.token, "amigos_responder", { id: A.id, aceitar: true }); conferir(x.apelido + " aceita a amizade", r.ok, r); }
    r = await rpc(A.token, "amigos_lista");
    conferir("A tem 4 amigos, todos online", r.ok && r.d.amigos.length === 4 && r.d.amigos.every(a => a.online), r.d);
    conferir("lista do amigo traz o avatar dele (vazio se não criou)", r.ok && r.d.amigos.every(a => typeof a.ficha === "string"), r.d);

    console.log("== grupo: convite, recusa, aceite, limite");
    r = await rpc(A.token, "grupo_estado");
    conferir("sem grupo: só o próprio jogador (1/4)", r.ok && r.d.membros.length === 1 && r.d.limite === 4, r);
    r = await rpc(A.token, "grupo_convidar", { amigo: B.id });
    conferir("convite para B fica pendente", r.ok && r.d.pendentes.length === 1 && r.d.pendentes[0].id === B.id, r);
    const venceB = r.d.pendentes[0].vence;
    conferir("convite vence em 60 s", Math.abs(venceB - Date.now() - 60000) < 5000, venceB - Date.now());
    r = await rpc(A.token, "grupo_convidar", { amigo: B.id });
    conferir("convidar de novo não duplica", r.ok && r.d.pendentes.length === 1, r);
    r = await rpc(B.token, "grupo_estado");
    conferir("B recebeu 1 convite só", r.ok && r.d.recebidos.length === 1 && r.d.recebidos[0].dono === A.id, r);
    r = await rpc(B.token, "grupo_responder", { dono: A.id, aceitar: false });
    conferir("B recusa", r.ok, r);
    r = await rpc(A.token, "grupo_estado");
    conferir("depois da recusa: sem pendente e A sozinho (botão livre)", r.ok && r.d.pendentes.length === 0 && r.d.membros.length === 1, r);
    r = await rpc(A.token, "grupo_convidar", { amigo: C.id });
    r = await rpc(C.token, "grupo_responder", { dono: A.id, aceitar: true });
    conferir("C aceita e entra (2/4)", r.ok && r.d.membros.length === 2, r);
    r = await rpc(C.token, "grupo_convidar", { amigo: D.id });
    conferir("só o dono convida", !r.ok, r);
    r = await rpc(A.token, "grupo_convidar", { amigo: D.id }); await rpc(D.token, "grupo_responder", { dono: A.id, aceitar: true });
    r = await rpc(A.token, "grupo_convidar", { amigo: B.id }); await rpc(B.token, "grupo_responder", { dono: A.id, aceitar: true });
    r = await rpc(A.token, "grupo_estado");
    conferir("grupo cheio 4/4", r.ok && r.d.membros.length === 4, r);
    r = await rpc(A.token, "grupo_convidar", { amigo: E.id });
    conferir("5ª pessoa bloqueada (Grupo cheio)", !r.ok && /cheio/i.test(r.erro), r);
    r = await rpc(B.token, "grupo_estado");
    conferir("B vê o mesmo grupo de 4, com os avatares", r.ok && r.d.dono === A.id && r.d.membros.length === 4 && r.d.membros.some(m => m.id === A.id && m.ficha), r);

    console.log("== salas");
    // Treino: só quem pediu; o grupo fica
    r = await rpc(B.token, "sala_entrar", { modo: "treino", pedidoId: "tb-" + t });
    conferir("treino: só o jogador na sala", r.ok && r.d.sala.modo === "treino" && r.d.membros.length === 1, r);
    r = await rpc(A.token, "grupo_estado");
    conferir("treino não desfaz o grupo", r.ok && r.d.membros.length === 4, r);
    await rpc(B.token, "sala_sair");
    // Casual: o grupo inteiro na mesma sala; uma sala com 23 ocupadas não serve para 4
    r = await srv("servidor_sala_status", { segredo: SEG_CIDADE, numero: 1, jogadores: 23 });
    conferir("cidade informa Pública 01 com 23", r.ok, r);
    r = await rpc(A.token, "sala_entrar", { modo: "casual", pedidoId: "ca-" + t });
    conferir("casual: o grupo vai junto para outra sala (a 01 não cabe os 4)", r.ok && r.d.sala.id !== "publica:01" && r.d.membros.length === 4, r);
    const salaA = r.ok ? r.d.sala.id : "";
    const r2 = await rpc(A.token, "sala_entrar", { modo: "casual", pedidoId: "ca-" + t });
    conferir("mesmo pedidoId = mesma resposta (sem entrada dupla)", r2.ok && r2.d.sala.id === r.d.sala.id && r2.d.sala.em === r.d.sala.em && r2.d.membros.join() === r.d.membros.join(), r2);
    const [rc, rd] = await Promise.all([rpc(C.token, "sala_entrar", { modo: "casual", pedidoId: "cc-" + t }), rpc(D.token, "sala_entrar", { modo: "casual", pedidoId: "cd-" + t })]);
    conferir("C e D recebem o MESMO id de sala de A", rc.ok && rd.ok && rc.d.sala.id === salaA && rd.d.sala.id === salaA, [salaA, rc, rd]);
    r = await rpc(B.token, "grupo_estado");
    conferir("o grupo mostra a sala para quem ainda está no lobby", r.ok && r.d.sala && r.d.sala.id === salaA, r);
    // sem vaga para o grupo em nenhuma sala: ninguém entra
    for (let n = 1; n <= 50; n++) await srv("servidor_sala_status", { segredo: SEG_CIDADE, numero: n, jogadores: 22 });
    await rpc(E.token, "amigos_pedir", { apelido: B.apelido }); await rpc(B.token, "amigos_responder", { id: E.id, aceitar: true });
    await rpc(B.token, "grupo_sair");
    await rpc(B.token, "lobby_presenca", { onde: "lobby" }); await rpc(E.token, "lobby_presenca", { onde: "lobby" });
    r = await rpc(B.token, "grupo_convidar", { amigo: E.id }); await rpc(E.token, "grupo_responder", { dono: B.id, aceitar: true });
    await rpc(B.token, "grupo_convidar", { amigo: A.id });
    r = await rpc(A.token, "grupo_sair");   // A desfaz o grupo dele (C e D ficam livres)
    await rpc(C.token, "sala_sair"); await rpc(D.token, "sala_sair"); await rpc(A.token, "sala_sair");
    for (const x of [A, C, D]) await rpc(x.token, "lobby_presenca", { onde: "lobby" });
    r = await rpc(B.token, "grupo_estado");
    const tamB = r.ok ? r.d.membros.length : 0;
    // enche todas as salas até não caber o grupo de B (22 + reservas vivas)
    for (let n = 1; n <= 50; n++) await srv("servidor_sala_status", { segredo: SEG_CIDADE, numero: n, jogadores: 24 - tamB + 1 });
    r = await rpc(B.token, "sala_entrar", { modo: "casual", pedidoId: "cheio-" + t });
    conferir("sem vaga para o grupo inteiro: erro e ninguém entra (nunca divide)", !r.ok && /vaga/.test(r.erro), r);
    r = await rpc(E.token, "grupo_estado");
    conferir("depois da recusa o grupo continua sem sala", r.ok && !r.d.sala, r);
    for (let n = 1; n <= 50; n++) await srv("servidor_sala_status", { segredo: SEG_CIDADE, numero: n, jogadores: 0 });
    // Sala privada
    r = await rpc(C.token, "sala_entrar", { modo: "privada", codigo: "XX12", pedidoId: "pi-" + t });
    conferir("privada: código inválido fica no lobby", !r.ok && /inválido/i.test(r.erro), r);
    r = await rpc(C.token, "sala_entrar", { modo: "privada", codigo: "PV0000", pedidoId: "pi2-" + t });
    conferir("privada: código que não existe é recusado", !r.ok, r);
    r = await rpc(B.token, "sala_entrar", { modo: "privada", pedidoId: "pc-" + t });
    conferir("privada: criar devolve código PV0000 para o grupo", r.ok && /^PV\d{4}$/.test(r.d.sala.codigo) && r.d.membros.length === tamB, r);
    const cod = r.ok ? r.d.sala.codigo : "";
    r = await rpc(C.token, "sala_entrar", { modo: "privada", codigo: cod.toLowerCase(), pedidoId: "pe-" + t });
    conferir("privada: entrar pelo código válido", r.ok && r.d.sala.codigo === cod, r);

    console.log("== nada mexeu no saldo");
    const sFim = (await rpc(B.token, "conta_estado")).d.saldo;
    const sIni = (await rpc(E.token, "conta_estado")).d.saldo;
    conferir("lobby, grupo e salas não mudam saldo (B igual a uma conta nova sem uso)", sFim.coins === sIni.coins && sFim.rubis === sIni.rubis, [sFim, sIni]);

    console.log("\n" + (total - falhas) + " de " + total + " conferências passaram" + (falhas ? " — " + falhas + " FALHARAM" : ""));
    process.exit(falhas ? 1 : 0);
})().catch(e => { console.error("ERRO NO TESTE:", e); process.exit(3); });
