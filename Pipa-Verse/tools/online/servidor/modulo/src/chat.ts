// Chat por idade (d7): cada um só entra nas salas da sua faixa; abaixo de 13 anos só frases prontas;
// de 13 a 17 com filtro; 18+ verificado pode ter chat livre; o responsável pode limitar ou desligar.
// dados/frases.json: { "frases": { "<id>": "<texto>" } }   dados/palavras_bloqueadas.json: { "palavras": [...] }
// Mensagem do jogo: {"frase":"<id>"} ou {"texto":"..."}.

/** Frases prontas e o padrão das palavras bloqueadas (texto da expressão regular; "" = sem filtro). */
interface DadosChat { frases: { [id: string]: string }; padrao: string; palavras: number; }

/**
 * Deixa o texto comparável sem mudar o tamanho (cada letra vira uma letra): minúsculas, sem acento e com os
 * números/símbolos que imitam letras trocados (p0rr4 → porra, m3rd@ → merda). Assim a posição de cada palavra
 * achada no texto comparável é a mesma no texto original.
 */
const NORM_DE = "áàâãäåéèêëíìîïóòôõöúùûüçñý013457@$";
const NORM_PARA = "aaaaaaeeeeiiiiooooouuuucnyoieastas";
function normalizar(t: string): string {
    let r = "";
    for (let i = 0; i < t.length; i++) {
        const c = t.charAt(i).toLowerCase().charAt(0) || t.charAt(i);
        const k = NORM_DE.indexOf(c);
        r += k >= 0 ? NORM_PARA.charAt(k) : c;
    }
    return r;
}

function lerChatDosArquivos(nk: nkruntime.Nakama): DadosChat {
    const frases = (JSON.parse(nk.fileRead("dados/frases.json")) as any).frases || {};
    const palavras = ((JSON.parse(nk.fileRead("dados/palavras_bloqueadas.json")) as any).palavras || []) as string[];
    const vistas: { [k: string]: boolean } = {};
    const partes: string[] = [];
    for (const p of palavras) {
        const n = normalizar(p).replace(/\s+/g, " ").trim();
        if (!n || vistas[n]) continue;
        vistas[n] = true;
        // espaço na lista aceita qualquer quantidade de espaços no chat ("filho  da puta")
        partes.push(n.replace(/[.*+?^${}()|[\]\\]/g, "\\$&").replace(/ /g, "\\s+"));
    }
    // a mais longa primeiro, para "filho da puta" ganhar de "puta"
    partes.sort(function (a, b) { return b.length - a.length; });
    // palavra inteira: antes e depois não pode ter letra nem hífen ("pica-pau" não é "pica")
    const padrao = partes.length ? "(^|[^a-z\\-])(" + partes.join("|") + ")(?=$|[^a-z\\-])" : "";
    return { frases: frases, padrao: padrao, palavras: partes.length };
}

function dadosChat(nk: nkruntime.Nakama): DadosChat {
    return emCache(nk, "chat", function () { return lerChatDosArquivos(nk); });
}

function carregarChat(nk: nkruntime.Nakama, logger: nkruntime.Logger): void {
    const d = lerChatDosArquivos(nk);
    logger.info("chat: %d frases prontas, %d palavras bloqueadas", Object.keys(d.frases).length, d.palavras);
}

/** Troca as palavras bloqueadas por asteriscos (procura no texto comparável, troca no original). */
function filtrar(nk: nkruntime.Nakama, t: string): string {
    const padrao = dadosChat(nk).padrao;
    if (!padrao) return t;
    const n = normalizar(t);
    const re = new RegExp(padrao, "g");
    const letras = t.split("");
    let m: RegExpExecArray | null;
    while ((m = re.exec(n)) !== null) {
        const ini = m.index + m[1].length;
        for (let k = ini; k < ini + m[2].length; k++) if (letras[k] !== " ") letras[k] = "*";
        if (m[0].length === 0) re.lastIndex++;
    }
    return letras.join("");
}

/** Salas: "cidade:<faixa>:<cidade>" e "equipe:<faixa>:<id>". Conversa direta (tipo 2) só na mesma faixa. */
const antesEntrarCanal: nkruntime.RtBeforeHookFunction<nkruntime.EnvelopeChannelJoin> = function (ctx, logger, nk, env) {
    const userId = exigirJogador(ctx, nk);
    const perfil = lerPerfil(nk, userId);
    const modo = modoChat(perfil);
    if (modo === "desligado") throw erro("chat desligado para esta conta", ERR_PROIBIDO);
    const j = env.channelJoin;
    const alvo = j.target || "";
    if (j.type === 1) {          // sala
        const m = /^(cidade|equipe):([^:]+):[A-Za-z0-9_\-]{1,48}$/.exec(alvo);
        if (!m || m[2] !== perfil.faixa) throw erro("sala não permitida", ERR_PROIBIDO);
    } else if (j.type === 2) {   // conversa direta
        if (modo === "frases") throw erro("conversa direta não disponível nesta idade", ERR_PROIBIDO);
        if (lerPerfil(nk, alvo).faixa !== perfil.faixa) throw erro("conversa só entre jogadores da mesma faixa de idade", ERR_PROIBIDO);
    } else if (j.type === 3) {   // grupo: o Nakama não separa por idade, então fica fechado
        throw erro("conversa em grupo não está disponível", ERR_PROIBIDO);
    } else {
        throw erro("tipo de conversa inválido", ERR_ARG);
    }
    return env;
};

const antesMandarMensagem: nkruntime.RtBeforeHookFunction<nkruntime.EnvelopeChannelMessageSend> = function (ctx, logger, nk, env) {
    const userId = exigirJogador(ctx, nk);
    const modo = modoChat(lerPerfil(nk, userId));
    let c: any;
    try { c = JSON.parse(env.channelMessageSend.content); } catch (e) { throw erro("mensagem inválida", ERR_ARG); }
    if (!c || typeof c !== "object") throw erro("mensagem inválida", ERR_ARG);
    if (modo === "desligado") throw erro("chat desligado para esta conta", ERR_PROIBIDO);
    conferirSilencio(ctx, nk, userId);   // 01/12/2026 (decisão 7): silêncio no chat dado pela moderação
    let saida: { [k: string]: string };
    if (typeof c.frase === "string") {
        const frases = dadosChat(nk).frases;
        if (!frases[c.frase]) throw erro("frase não existe", ERR_ARG);
        saida = { frase: c.frase, texto: frases[c.frase] };
    } else if (typeof c.texto === "string") {
        if (modo === "frases") throw erro("nesta idade o chat é só com frases prontas", ERR_PROIBIDO);
        const t = c.texto.replace(/[\u0000-\u001f]/g, " ").trim();
        if (!t || t.length > 200) throw erro("mensagem vazia ou longa demais", ERR_ARG);
        saida = { texto: modo === "livre" ? t : filtrar(nk, t) };
    } else throw erro("mensagem inválida", ERR_ARG);
    env.channelMessageSend.content = JSON.stringify(saida);
    return env;
};
