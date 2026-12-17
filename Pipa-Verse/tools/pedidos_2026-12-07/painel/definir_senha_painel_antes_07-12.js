// Define (ou troca) o usuário e a senha do painel das chaves do beta (https://pipa-verso.com/admin/chaves).
// Rodar no PowerShell, dentro de D:\Pipa Verse\landing_site:   node ferramentas\definir_senha_painel.js
// A senha é digitada escondida, vira um hash scrypt e só o hash vai para a Vercel (PAINEL_SENHA_HASH). A senha não fica salva
// em lugar nenhum. Também troca PAINEL_SEGREDO (quem estiver logado no painel sai) e publica o site de novo.
const crypto = require("crypto"), readline = require("readline"), { spawnSync } = require("child_process"), path = require("path");
const PUBLICO = path.resolve(__dirname, "..", "public");

function perguntar(texto, escondido) {
  return new Promise((ok) => {
    const rl = readline.createInterface({ input: process.stdin, output: process.stdout, terminal: true });
    if (escondido) rl._writeToOutput = function (s) { if (s.includes(texto)) rl.output.write(texto); else if (s === "\r\n" || s === "\n") rl.output.write(s); };
    rl.question(texto, (r) => { rl.close(); if (escondido) process.stdout.write("\n"); ok(r); });
  });
}
function vercel(args, entrada) {
  const r = spawnSync("npx", ["--yes", "vercel@latest", ...args, "--scope", "pipa-verso"], { cwd: PUBLICO, input: entrada, encoding: "utf8", shell: true });
  return { ok: r.status === 0, saida: (r.stdout || "") + (r.stderr || "") };
}
function gravar(nome, valor) {
  // --force sobrescreve se já existir (troca de senha); o valor vai pela entrada padrão, nunca na linha de comando
  const r = vercel(["env", "add", nome, "--environment", "production", "--sensitive", "--force"], valor);
  if (!r.ok) { console.log("ERRO ao gravar " + nome + " na Vercel:\n" + r.saida.replace(valor, "***")); process.exit(1); }
  console.log("  ok: " + nome);
}

(async () => {
  console.log("== Login do painel das chaves do beta ==");
  const usuario = (await perguntar("Usuário (ex.: eduardo): ")).trim().toLowerCase();
  if (!/^[a-z0-9._-]{3,32}$/.test(usuario)) { console.log("Usuário: 3 a 32 letras minúsculas, números, ponto, - ou _."); process.exit(1); }
  const senha = await perguntar("Senha (mínimo 12 caracteres; não aparece na tela): ", true);
  if (senha.length < 12) { console.log("A senha precisa ter pelo menos 12 caracteres."); process.exit(1); }
  const repetir = await perguntar("Repita a senha: ", true);
  if (senha !== repetir) { console.log("As senhas não são iguais."); process.exit(1); }
  const N = 32768, sal = crypto.randomBytes(16);
  const hash = crypto.scryptSync(senha, sal, 32, { N, r: 8, p: 1, maxmem: 256 * 1024 * 1024 });
  console.log("Gravando na Vercel (só o hash da senha):");
  gravar("PAINEL_USUARIO", usuario);
  gravar("PAINEL_SENHA_HASH", "scrypt$" + N + "$" + sal.toString("base64") + "$" + hash.toString("base64"));
  gravar("PAINEL_SEGREDO", crypto.randomBytes(48).toString("base64url"));
  console.log("Publicando o site para valer agora...");
  const d = vercel(["deploy", "--prod", "--yes"]);
  require("fs").rmSync(path.join(PUBLICO, ".env.local"), { force: true });
  console.log(d.ok ? "PRONTO: entre em https://pipa-verso.com/admin/chaves com o usuário " + usuario + "." : "ERRO na publicação:\n" + d.saida);
})();
