// Controla o launcher DE VERDADE pelo protocolo de depuração do WebView2, para tirar prints.
// Abra o launcher com WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333
//   node cdp.mjs eval "<js>"          roda JS na janela (await permitido) e imprime o resultado
//   node cdp.mjs arquivo <x.js>      igual ao eval, lendo o JS de um arquivo (caminhos com \)
//   node cdp.mjs foto <arquivo.png>   salva a tela da janela
//   node cdp.mjs esperar "<js>" [s]   espera a expressão ficar verdadeira
import { readFileSync, writeFileSync } from "node:fs";

const porta = process.env.CDP_PORTA || "9333";
const [, , acao, arg, arg2] = process.argv;

async function alvo() {
  for (let i = 0; i < 60; i++) {
    try {
      const l = await (await fetch(`http://127.0.0.1:${porta}/json`)).json();
      const p = l.find((x) => x.type === "page" && /tauri\.localhost/.test(x.url));
      if (p) return p.webSocketDebuggerUrl;
    } catch {}
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error("launcher não encontrado na porta " + porta);
}

const ws = new WebSocket(await alvo());
await new Promise((r, e) => { ws.onopen = r; ws.onerror = e; });
let id = 0;
const pend = new Map();
ws.onmessage = (m) => {
  const d = JSON.parse(m.data);
  if (d.id && pend.has(d.id)) { pend.get(d.id)(d); pend.delete(d.id); }
};
const cmd = (method, params = {}) =>
  new Promise((r) => { const i = ++id; pend.set(i, r); ws.send(JSON.stringify({ id: i, method, params })); });

async function avaliar(js) {
  const r = await cmd("Runtime.evaluate", { expression: `(async()=>{ return (${js}); })()`, awaitPromise: true, returnByValue: true });
  if (r.result?.exceptionDetails) throw new Error(JSON.stringify(r.result.exceptionDetails));
  return r.result?.result?.value;
}

if (acao === "arquivo") {
  console.log(JSON.stringify(await avaliar(readFileSync(arg, "utf8"))));
} else if (acao === "eval") {
  console.log(JSON.stringify(await avaliar(arg)));
} else if (acao === "esperar") {
  const lim = Date.now() + (Number(arg2) || 30) * 1000;
  let ok = false;
  while (Date.now() < lim) { if (await avaliar(arg)) { ok = true; break; } await new Promise((r) => setTimeout(r, 250)); }
  console.log(ok ? "ok" : "TEMPO ESGOTADO");
  if (!ok) process.exitCode = 1;
} else if (acao === "foto") {
  const r = await cmd("Page.captureScreenshot", { format: "png" });
  writeFileSync(arg, Buffer.from(r.result.data, "base64"));
  console.log("foto " + arg);
}
ws.close();
