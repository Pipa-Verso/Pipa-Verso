// Fundadores: doações do pré-lançamento pela Braip (Eduardo, 06/12/2026).
//
// Cada doação aprovada (braip.ts, planos em ConfigBraip.doacoes) soma no registro da conta. O nível sai da soma
// (CONFIG.fundadorNiveis): desde 06/12/2026 APOIADOR: nível 1 (R$ 10+) = selo Pipa Apoiadora + grupo no WhatsApp + sorteio do beta;
// nível 2 (R$ 200+) = tudo isso + chave do beta garantida (beta: true, sem sorteio).
// Estorno/chargeback tira aquela doação e o nível é recalculado.
// O registro é de leitura pública (o jogo mostra o selo e o título de qualquer jogador); só o servidor grava.

const COL_FUNDADOR = "fundador";
const CHAVE_FUNDADOR = "estado";

interface Fundador {
    doacoes: { [venda: string]: number };   // id da venda na Braip -> reais
    total: number;
    nivel: number;
    selo: boolean;
    titulo: boolean;
    grupo: boolean;
    beta: boolean;
    desde: number;                           // 1ª doação aprovada (ms)
    atualizado: number;
}

/** Nível pela soma em reais (0 = ainda não é fundador). */
function nivelFundador(totalReais: number): { nivel: number; selo: boolean; titulo: boolean; grupo: boolean; beta: boolean } {
    let melhor = { nivel: 0, selo: false, titulo: false, grupo: false, beta: false };
    for (const n of CONFIG.fundadorNiveis) {
        if (totalReais >= n.minimoReais && n.nivel > melhor.nivel) melhor = { nivel: n.nivel, selo: n.selo, titulo: n.titulo, grupo: n.grupo, beta: n.beta };
    }
    return melhor;
}

function lerFundador(nk: nkruntime.Nakama, userId: string): { f: Fundador; versao: string } {
    const r = nk.storageRead([{ collection: COL_FUNDADOR, key: CHAVE_FUNDADOR, userId: userId }]);
    const vazio: Fundador = { doacoes: {}, total: 0, nivel: 0, selo: false, titulo: false, grupo: false, beta: false, desde: 0, atualizado: 0 };
    if (!r.length) return { f: vazio, versao: "*" };
    const v = r[0].value as any;
    const f = copia(vazio);
    for (const k in f) if (f.hasOwnProperty(k) && v.hasOwnProperty(k)) (f as any)[k] = v[k];
    return { f: f, versao: r[0].version };
}

function gravarFundador(nk: nkruntime.Nakama, userId: string, f: Fundador, versao: string): void {
    let total = 0;
    for (const k in f.doacoes) if (f.doacoes.hasOwnProperty(k)) total += f.doacoes[k];
    f.total = Math.round(total * 100) / 100;
    const n = nivelFundador(f.total);
    f.nivel = n.nivel; f.selo = n.selo; f.titulo = n.titulo; f.grupo = n.grupo; f.beta = n.beta;
    f.atualizado = Date.now();
    nk.storageWrite([{ collection: COL_FUNDADOR, key: CHAVE_FUNDADOR, userId: userId, value: f, version: versao, permissionRead: 2, permissionWrite: 0 }]);
}

/** Soma uma doação aprovada (a mesma venda duas vezes não soma de novo). */
function registrarDoacao(nk: nkruntime.Nakama, userId: string, venda: string, reais: number): { nova: boolean; total: number; nivel: number } {
    for (let tentativa = 0; tentativa < 3; tentativa++) {
        const l = lerFundador(nk, userId);
        if (l.f.doacoes.hasOwnProperty(venda)) return { nova: false, total: l.f.total, nivel: l.f.nivel };
        l.f.doacoes[venda] = reais;
        if (!l.f.desde) l.f.desde = Date.now();
        try { gravarFundador(nk, userId, l.f, l.versao); return { nova: true, total: l.f.total, nivel: l.f.nivel }; }
        catch (e) { /* outra gravação no meio: lê de novo */ }
    }
    throw erro("não deu para gravar a doação", ERR_INTERNO);
}

/** Tira uma doação estornada. false = essa venda não era doação desta conta. */
function desfazerDoacao(nk: nkruntime.Nakama, userId: string, venda: string): boolean {
    for (let tentativa = 0; tentativa < 3; tentativa++) {
        const l = lerFundador(nk, userId);
        if (!l.f.doacoes.hasOwnProperty(venda)) return false;
        delete l.f.doacoes[venda];
        try { gravarFundador(nk, userId, l.f, l.versao); return true; }
        catch (e) { /* outra gravação no meio: lê de novo */ }
    }
    throw erro("não deu para desfazer a doação", ERR_INTERNO);
}

/** O que o site mostra em "Minha conta". */
function fundadorParaSite(nk: nkruntime.Nakama, userId: string): { [k: string]: any } {
    const f = lerFundador(nk, userId).f;
    const link = f.grupo ? lerConfigBraip(nk, "").grupoLink : "";
    return { nivel: f.nivel, total: f.total, selo: f.selo, titulo: f.titulo, grupo: f.grupo, beta: f.beta, grupo_link: link };
}

/** Lista dos fundadores (para chamar no grupo e liberar o beta no lançamento). Só do PC do Eduardo. */
const rpcSiteBraipFundadores: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_SITE");
    // campos do JSON lidos no SQL (o runtime devolve a coluna jsonb inteira como bytes)
    const linhas = nk.sqlQuery(
        "SELECT s.user_id, s.value->>'nivel' AS nivel, s.value->>'total' AS total, s.value->>'grupo' AS grupo, s.value->>'beta' AS beta, " +
        "a.value->>'telefoneWhatsApp' AS telefone, a.value->>'conviteWhatsapp' AS convite_whatsapp, " +
        "u.email, u.display_name, u.username FROM storage s JOIN users u ON u.id = s.user_id " +
        "LEFT JOIN storage a ON a.user_id = s.user_id AND a.collection = $3 AND a.key = $4 " +
        "WHERE s.collection = $1 AND s.key = $2 ORDER BY s.update_time DESC LIMIT 1000", [COL_FUNDADOR, CHAVE_FUNDADOR, "beta_acesso", "estado"]);
    const lista = linhas.map(function (l: any) {
        return { userId: String(l.user_id), email: l.email || "", apelido: l.display_name || l.username || "", nivel: Number(l.nivel) || 0, total: Number(l.total) || 0, grupo: l.grupo === "true", beta: l.beta === "true", telefone: l.telefone || "", conviteWhatsapp: l.convite_whatsapp === "true" };
    }).filter(function (x: any) { return x.nivel > 0; });
    return ok({ fundadores: lista });
};
