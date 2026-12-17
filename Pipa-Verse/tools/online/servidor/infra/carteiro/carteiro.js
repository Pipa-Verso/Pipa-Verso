// Carteiro do Pipa Verso: o Nakama (JavaScript) não fala SMTP, então ele pede a este serviço pequeno, pela rede
// interna do Docker, que mande o e-mail com o código (confirmar e-mail ou trocar a senha).
//
//   POST /enviar   cabeçalho X-Segredo: <SEGREDO_CARTEIRO>   corpo {"para":"...","tipo":"confirmar"|"senha","codigo":"123456"}
//   GET  /saude    -> 200 (healthcheck do Docker)
//
// Dois jeitos de enviar pelo Google Workspace:
//   SMTP_MODO=relay -> smtp-relay.gmail.com:587 com TLS e SEM senha; o Google aceita só o IP do servidor
//                      (Admin > Gmail > Roteamento > Serviço de redirecionamento SMTP, regra "Servidor Pipa Verso").
//   senão           -> smtp.gmail.com:587 (STARTTLS) com SMTP_USUARIO e SMTP_SENHA (senha de app).
// SMTP_REMETENTE é o "De" (padrão nao-responda@pipa-verso.com, apelido da conta administrador).
// SEM SMTP configurado o e-mail NÃO sai: o código vai só para o log deste container (serve só para teste).
// Endereços @teste.pv (contas dos testes automáticos; o domínio não existe) nunca são enviados: o código vai para o log.
"use strict";
const http = require("http");
const crypto = require("crypto");

const PORTA = parseInt(process.env.PORTA || "8025", 10);
const SEGREDO = process.env.SEGREDO_CARTEIRO || "";
const USUARIO = (process.env.SMTP_USUARIO || "").trim();
const SENHA = (process.env.SMTP_SENHA || "").replace(/\s+/g, "");   // a senha de app do Google vem em grupos de 4 com espaço
const REMETENTE = (process.env.SMTP_REMETENTE || "").trim() || "nao-responda@pipa-verso.com";
const SMTP_HOST = (process.env.SMTP_HOST || "").trim() || "smtp.gmail.com";
const SMTP_PORTA = parseInt(process.env.SMTP_PORTA || "587", 10);
const RELAY = (process.env.SMTP_MODO || "").trim().toLowerCase() === "relay";
const HOST_FINAL = RELAY ? ((process.env.SMTP_HOST || "").trim() || "smtp-relay.gmail.com") : SMTP_HOST;
const SMTP_PRONTO = RELAY || !!(USUARIO && SENHA);

if (SEGREDO.length < 24) { console.error("SEGREDO_CARTEIRO não configurado (mínimo 24 caracteres)"); process.exit(1); }

// nodemailer só é carregado quando há SMTP (no teste local o carteiro roda sem instalar nada)
const transporte = SMTP_PRONTO ? require("nodemailer").createTransport({
    host: HOST_FINAL, port: SMTP_PORTA, secure: SMTP_PORTA === 465, requireTLS: SMTP_PORTA !== 465,
    // no relay o Google identifica o servidor pelo IP; o nome do HELO precisa ser um domínio nosso
    ...(RELAY ? { name: (process.env.SMTP_HELO || "").trim() || "api.pipa-verso.com" } : { auth: { user: USUARIO, pass: SENHA } }),
}) : null;

const TEXTOS = {
    confirmar: {
        assunto: "Seu código do Pipa Verso: {codigo}",
        titulo: "Confirme seu e-mail",
        frase: "Use este código para confirmar seu e-mail no Pipa Verso:",
        rodape: "O código vale por 30 minutos. Se não foi você que criou a conta, é só ignorar este e-mail.",
    },
    senha: {
        assunto: "Código para trocar a senha do Pipa Verso: {codigo}",
        titulo: "Trocar a senha",
        frase: "Use este código para criar uma senha nova no Pipa Verso:",
        rodape: "O código vale por 30 minutos. Se não foi você que pediu, ignore este e-mail: sua senha continua a mesma.",
    },
};

function mensagem(tipo, codigo) {
    const t = TEXTOS[tipo];
    const assunto = t.assunto.replace("{codigo}", codigo);
    const texto = t.titulo + "\n\n" + t.frase + "\n\n    " + codigo + "\n\n" + t.rodape + "\n\nPipa Verso";
    const html =
        '<div style="font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#1d1d1f">' +
        '<h2 style="margin:0 0 16px">' + t.titulo + "</h2>" +
        '<p style="margin:0 0 16px">' + t.frase + "</p>" +
        '<p style="font-size:32px;font-weight:bold;letter-spacing:8px;margin:0 0 16px;padding:16px;background:#f2f2f2;text-align:center;border-radius:8px">' + codigo + "</p>" +
        '<p style="margin:0 0 16px;color:#555;font-size:14px">' + t.rodape + "</p>" +
        '<p style="margin:0;color:#555;font-size:14px">Pipa Verso</p></div>';
    return { assunto, texto, html };
}

function igualSeguro(a, b) {
    const x = Buffer.from(String(a)), y = Buffer.from(String(b));
    return x.length === y.length && crypto.timingSafeEqual(x, y);
}

function responder(res, status, corpo) {
    res.writeHead(status, { "Content-Type": "application/json" });
    res.end(JSON.stringify(corpo));
}

const servidor = http.createServer((req, res) => {
    if (req.method === "GET" && req.url === "/saude") return responder(res, 200, { ok: true, smtp: SMTP_PRONTO });
    if (req.method !== "POST" || req.url !== "/enviar") return responder(res, 404, { erro: "nao_existe" });
    if (!igualSeguro(req.headers["x-segredo"] || "", SEGREDO)) return responder(res, 403, { erro: "segredo" });
    let corpo = "";
    req.setEncoding("utf8");
    req.on("data", (d) => { corpo += d; if (corpo.length > 4096) req.destroy(); });
    req.on("end", async () => {
        let p;
        try { p = JSON.parse(corpo); } catch (e) { return responder(res, 400, { erro: "json" }); }
        const para = String(p.para || "").trim().toLowerCase(), tipo = String(p.tipo || ""), codigo = String(p.codigo || "");
        if (!/^[^\s@<>"',;]+@[^\s@<>"',;]+\.[^\s@<>"',;]+$/.test(para) || para.length > 255) return responder(res, 400, { erro: "para" });
        if (!TEXTOS[tipo]) return responder(res, 400, { erro: "tipo" });
        if (!/^\d{6}$/.test(codigo)) return responder(res, 400, { erro: "codigo" });
        if (!SMTP_PRONTO || /@teste\.pv$/.test(para)) {
            // só teste: o código fica no log do container (deploy/testar_servidor.sh lê daqui pelo SSH)
            console.log("CODIGO tipo=" + tipo + " para=" + para + " codigo=" + codigo + (SMTP_PRONTO ? "" : " (SMTP não configurado: e-mail NÃO enviado)"));
            return responder(res, 200, { enviado: false, registrado: true });
        }
        const m = mensagem(tipo, codigo);
        try {
            await transporte.sendMail({ from: { name: "Pipa Verso", address: REMETENTE }, to: para, subject: m.assunto, text: m.texto, html: m.html });
            console.log("enviado tipo=" + tipo + " para=" + para.replace(/^(.).*(@.*)$/, "$1***$2"));
            responder(res, 200, { enviado: true });
        } catch (e) {
            console.error("falha no SMTP (" + tipo + "): " + (e && e.message ? e.message : e));
            responder(res, 502, { erro: "smtp" });
        }
    });
});

servidor.listen(PORTA, () => {
    console.log("carteiro na porta " + PORTA + (SMTP_PRONTO ? " (SMTP " + (RELAY ? "relay " : "") + HOST_FINAL + ":" + SMTP_PORTA + ", remetente " + REMETENTE + ")"
        : " SEM SMTP: os códigos só vão para este log, nenhum e-mail sai (configure SMTP_USUARIO e SMTP_SENHA no .env)"));
});
