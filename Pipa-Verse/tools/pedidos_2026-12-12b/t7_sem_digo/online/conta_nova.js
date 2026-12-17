// T7 (cópia do contas.js da T3, sem mexer no dela): conta NOVA para o "jogo novo pelo lobby" + bilhete. node conta_nova.js novo | bilhete | bilhete_eu
// Base: contas de teste no Nakama LOCAL para o Play do lobby (só http://127.0.0.1:17380).
// node contas.js criar            -> cria Eu (sem avatar; o lobby sobe o do save), Bia, Caio, Duda (com avatar), amizades, presença
// node contas.js bilhete          -> bilhete do launcher para "Eu" (vale 60 s), impresso sozinho na última linha
// node contas.js aceitar <Nome>   -> o amigo aceita o convite de grupo do Eu
// node contas.js recusar <Nome>   -> o amigo recusa
// node contas.js convidar <Nome>  -> o amigo convida o Eu para o grupo dele
// node contas.js pedir <Nome>     -> o amigo pede amizade ao Eu (precisa de conta nova: use "novo")
// node contas.js presenca         -> amigos online no lobby
const crypto = require("crypto"), fs = require("fs"), path = require("path");
const URL_BASE = "http://127.0.0.1:17380", SERVER_KEY = "chave-servidor-teste", HTTP_KEY = "http-key-teste", SEG_SITE = "segredo-site-teste-0123456789abcdef00";
const ARQ = path.join(__dirname, "conta_nova.json"), ARQ_T3 = path.join(__dirname, "../../t3_lobby/servidor/contas_local.json"), SENHA = "senha-de-teste-123";
const BASIC = "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64");
async function http(c, o) { const r = await fetch(URL_BASE + c, o); const t = await r.text(); let j; try { j = JSON.parse(t); } catch (e) { j = { bruto: t }; } return { status: r.status, corpo: j, texto: t }; }
const pub = (n, b) => http("/publico/" + n, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(b || {}) });
const login = (e) => http("/v2/account/authenticate/email?create=false", { method: "POST", headers: { Authorization: BASIC, "Content-Type": "application/json" }, body: JSON.stringify({ email: e, password: SENHA }) });
function tokenTeste() { const exp = String(Math.floor(Date.now() / 1000) + 300); return "pv-teste." + exp + "." + crypto.createHmac("sha256", SEG_SITE).update("turnstile|" + exp).digest("hex"); }
async function rpc(tk, id, p) { const r = await http("/v2/rpc/" + id + "?unwrap", { method: "POST", headers: { Authorization: "Bearer " + tk }, body: JSON.stringify(p || {}) }); if (r.status !== 200) throw new Error(id + ": " + r.texto); return r.corpo; }
async function srv(id, p) { const r = await http("/v2/rpc/" + id + "?unwrap&http_key=" + encodeURIComponent(HTTP_KEY), { method: "POST", body: JSON.stringify(p || {}) }); if (r.status !== 200) throw new Error(id + ": " + r.texto); return r.corpo; }
async function conta(apelido) {
  const email = apelido.toLowerCase() + "@teste.pipa-verso.com";
  let r = await pub("cadastrar", { apelido, email, senha: SENHA, nascimento: "1990-01-01", aceite: true, turnstile: tokenTeste(), teste_sem_idade_minima: true });
  if (r.status !== 200) throw new Error("cadastro " + r.texto);
  const c = await srv("teste_beta", { segredo: SEG_SITE, acao: "codigo", email, tipo: "confirmar" });
  r = await pub("confirmar_email", { email, codigo: c.codigo }); if (r.status !== 200) throw new Error("confirmar " + r.texto);
  return { email, apelido };
}
async function token(c) { const r = await login(c.email); return r.corpo.token; }
function fichaSave(troca, pele) {
  const s = path.join(process.env.USERPROFILE, "AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador_online.json");
  const f = JSON.parse(JSON.parse(fs.readFileSync(s, "utf8")).avatarGenies);
  if (troca) f.equippedAssetIds = f.equippedAssetIds.map(x => x === "ReeloWear/Moletom_M1" ? troca : x);
  if (pele && f.colors && f.colors["unified-skin"]) Object.assign(f.colors["unified-skin"], pele);
  return JSON.stringify(f);
}
(async () => {
  const [acao, nome] = process.argv.slice(2);
  if (acao === "novo") {
    const c = await conta("Novo" + String(Date.now()).slice(-5)); const tk = await token(c);
    const g = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 1, lote: "t7-play" });
    await rpc(tk, "beta_ativar", { codigo: g.codigos[0] }); fs.writeFileSync(ARQ, JSON.stringify(c, null, 1)); console.log("conta nova " + c.apelido); return;
  }
  if (acao === "bilhete") { const c = JSON.parse(fs.readFileSync(ARQ, "utf8")); console.log((await rpc(await token(c), "launcher_bilhete")).bilhete); return; }
  if (acao === "bilhete_eu") { const c = JSON.parse(fs.readFileSync(ARQ_T3, "utf8")).eu; console.log((await rpc(await token(c), "launcher_bilhete")).bilhete); return; }
  if (acao === "criar") { console.error("T7: use o contas.js da T3 para criar as contas Eu/Bia/Caio/Duda (esta cópia não grava avatar)"); process.exit(2); }
  if (false) {
    const t = String(Date.now()).slice(-4);
    const nomes = { eu: "Pipeiro" + t, bia: "Bia" + t, caio: "Caio" + t, duda: "Duda" + t };
    const C = {};
    for (const k of Object.keys(nomes)) C[k] = await conta(nomes[k]);
    for (const k of Object.keys(C)) {
      const tk = await token(C[k]);
      const g = await srv("admin_beta", { segredo: SEG_SITE, acao: "gerar", quantidade: 1, lote: "t3-play" });
      await rpc(tk, "beta_ativar", { codigo: g.codigos[0] });
    }
    const fichas = { bia: fichaSave("ReeloWear/Camiseta_J1", { r: 0.55, g: 0.38, b: 0.27 }), caio: fichaSave(null, { r: 0.76, g: 0.57, b: 0.42 }), duda: fichaSave("ReeloWear/Camiseta_J1", { r: 0.98, g: 0.86, b: 0.76 }) };
    for (const k of ["bia", "caio", "duda"]) {
      const tk = await token(C[k]);
      await rpc(tk, "avatar_salvar", { ficha: fichas[k] });
      await rpc(tk, "amigos_pedir", { apelido: nomes.eu });
      const eu = await token(C.eu);
      const l = await rpc(eu, "amigos_lista"); const x = l.recebidos.find(z => z.apelido === nomes[k]);
      await rpc(eu, "amigos_responder", { id: x.id, aceitar: true });
      await rpc(tk, "lobby_presenca", { onde: "lobby" });
    }
    fs.writeFileSync(ARQ, JSON.stringify(C, null, 1));
    const eu = await token(C.eu); const l = await rpc(eu, "amigos_lista");
    console.log("contas criadas:", Object.values(nomes).join(", "), "| amigos do Eu:", l.amigos.map(a => a.apelido + (a.online ? "(on)" : "")).join(", "));
    return;
  }
  const C = JSON.parse(fs.readFileSync(ARQ, "utf8"));
  const k = (nome || "").toLowerCase();
  if (acao === "bilhete") { const r = await rpc(await token(C.eu), "launcher_bilhete"); console.log(r.bilhete); return; }
  if (acao === "presenca") { for (const x of ["bia", "caio", "duda"]) await rpc(await token(C[x]), "lobby_presenca", { onde: "lobby" }); console.log("ok"); return; }
  const tk = await token(C[k]); const eu = await token(C.eu);
  const euId = (await http("/v2/account", { headers: { Authorization: "Bearer " + eu } })).corpo.user.id;
  if (acao === "aceitar" || acao === "recusar") console.log(JSON.stringify(await rpc(tk, "grupo_responder", { dono: euId, aceitar: acao === "aceitar" })).slice(0, 300));
  else if (acao === "convidar") { const id = (await rpc(tk, "amigos_lista")).amigos.find(a => a.apelido === C.eu.apelido).id; console.log(JSON.stringify(await rpc(tk, "grupo_convidar", { amigo: id })).slice(0, 300)); }
  else console.log("ação?");
})().catch(e => { console.error("ERRO " + e.message); process.exit(1); });
