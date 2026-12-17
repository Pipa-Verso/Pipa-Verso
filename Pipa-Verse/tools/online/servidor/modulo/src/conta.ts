// Conta: criação, idade/faixa, responsável (ECA Digital) e o estado que o jogo baixa ao entrar.
// Dados de idade e controles ficam no metadata da conta: o jogador lê, mas só o servidor grava.

const COL_CONVITES = "convites_responsavel";
const SISTEMA = "00000000-0000-0000-0000-000000000000";

interface Perfil {
    iniciada?: boolean;
    criadaEm?: number;
    nascimento?: string;
    faixa?: string;
    idadeVerificada?: boolean;       // 18+ confirmado por serviço de verificação
    responsavelId?: string;          // conta do responsável (menores até CONFIG.idadeComResponsavel)
    menores?: string[];              // contas de que esta é responsável
    /** Controles do responsável: chat "livre" | "filtrado" | "frases" | "desligado"; Rubis liberados. */
    chat?: string;
    gastarRubis?: boolean;
    /**
     * Quanto do saldo de graça da conta nova ainda não foi gasto (decisão de 22/10: o que for comprado com ele
     * não pode ser trocado, para ninguém criar contas só para passar itens para a conta principal).
     */
    inicialCoins?: number;
    inicialRubis?: number;
    /**
     * 01/12/2026 (decisão 3): conta oficial (no futuro, a do Digo, que vai jogar com o avatar dele). Só ela pode usar os apelidos
     * reservados (CONFIG.nomesReservados). Só o deploy/moderar.sh liga (admin_moderar "oficial"); sem tela por enquanto.
     */
    contaOficial?: boolean;
}

/**
 * Desconta um gasto do saldo inicial restante (o saldo de graça é gasto primeiro).
 * Devolve true se alguma parte do preço saiu dele: aí o item comprado fica sem troca.
 */
function gastarDoInicial(p: Perfil, coins: number, rubis: number): boolean {
    const c = Math.min(coins, p.inicialCoins || 0), r = Math.min(rubis, p.inicialRubis || 0);
    p.inicialCoins = (p.inicialCoins || 0) - c;
    p.inicialRubis = (p.inicialRubis || 0) - r;
    return c > 0 || r > 0;
}

function lerPerfil(nk: nkruntime.Nakama, userId: string): Perfil {
    return copia(nk.accountGetId(userId).user.metadata || {}) as Perfil;
}

function gravarPerfil(nk: nkruntime.Nakama, userId: string, p: Perfil): void {
    nk.accountUpdateId(userId, null, null, null, null, null, null, p);
}

/** Primeira vez que a conta entra: saldo inicial e itens de graça. Seguro chamar várias vezes. */
function garantirConta(nk: nkruntime.Nakama, logger: nkruntime.Logger, userId: string): Perfil {
    const perfil = lerPerfil(nk, userId);
    if (perfil.iniciada) return perfil;
    const { inv, versao } = lerInventario(nk, userId);
    movimentar(nk, logger, {
        userId: userId, id: "conta:inicial", coins: CONFIG.coinsIniciais, rubis: CONFIG.rubisIniciais, motivo: "saldo inicial",
        gravar: versao === "*" ? [gravacaoInventario(userId, inv, "*")] : [],
    });
    perfil.iniciada = true;
    perfil.criadaEm = perfil.criadaEm || Date.now();
    perfil.inicialCoins = CONFIG.coinsIniciais;
    perfil.inicialRubis = CONFIG.rubisIniciais;
    gravarPerfil(nk, userId, perfil);
    return perfil;
}

function idadeAtual(p: Perfil): number {
    return p.nascimento ? idadeDe(p.nascimento) : -1;
}

/** O que o chat deste jogador pode usar agora (idade + controles do responsável + verificação). */
function modoChat(p: Perfil): string {
    const idade = idadeAtual(p);
    if (idade < 0) return "desligado";
    let modo = idade < CONFIG.idadeChatLivre ? "frases" : idade < 18 ? "filtrado" : (p.idadeVerificada ? "livre" : "filtrado");
    const ordem = ["desligado", "frases", "filtrado", "livre"];
    if (p.chat && ordem.indexOf(p.chat) >= 0 && ordem.indexOf(p.chat) < ordem.indexOf(modo)) modo = p.chat;
    return modo;
}

/** Pode jogar online agora? Devolve o motivo se não puder. */
function bloqueioDeEntrada(p: Perfil): string {
    if (!p.nascimento) return "informe a data de nascimento";
    const idade = idadeAtual(p);
    if (idade < CONFIG.idadeMinima) return "idade mínima: " + CONFIG.idadeMinima + " anos";
    if (idade <= CONFIG.idadeComResponsavel && !p.responsavelId) return "conta precisa estar ligada a um responsável";
    return "";
}

function podeGastarRubis(p: Perfil): boolean {
    return idadeAtual(p) >= 18 || p.gastarRubis === true;
}

/** Tudo que o jogo precisa ao entrar: saldo, itens, visual, progresso, idade e situação da conta. */
const rpcContaEstado: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const perfil = garantirConta(nk, logger, userId);
    return ok({
        saldo: saldoDe(nk, userId),
        itens: lerInventario(nk, userId).inv.itens,
        equip: lerInventario(nk, userId).inv.equip,
        visual: lerVisual(nk, userId),
        /** Reelo Bikes, Reelo Skate e manobras de pipa (lojas.ts): { bike, skate, pipa }. */
        lojas: estadoLojas(nk, userId),
        taxaRecuperarBike: CONFIG.taxaRecuperarBike,
        faixa: perfil.faixa || "",
        nascimentoInformado: !!perfil.nascimento,
        chat: modoChat(perfil),
        gastarRubis: podeGastarRubis(perfil),
        bloqueio: bloqueioDeEntrada(perfil),
        pacotesRubi: CONFIG.pacotesRubi,
        coinsPorRubi: CONFIG.coinsPorRubi,
        /** 01/12/2026 (decisão 6): mochila básica e a missão de boas-vindas da Dona Cida (online.ts). */
        temMochila: temMochila(lerInventario(nk, userId).inv),
        boasVindas: resumoBoasVindas(ctx, nk, userId),
        /** 01/12/2026 (decisão 7): avisos não lidos e prazos de silêncio/suspensão (moderacao.ts). */
        moderacao: resumoModeracao(ctx, nk, userId),
        precoCorCarretel: CONFIG.precoCorCarretel,
        /** 09/12/2026: progresso das missões "A roda da Vila" (missoes.ts). */
        rodaVila: resumoRodaVila(lerRodaVila(nk, userId).r),
        /** 12/12/2026: avatar da conta (lobby V4, lobby.ts): {ficha, em} ou null (conta ainda sem personagem). */
        avatar: lerAvatar(nk, userId),
    });
};

/** Data de nascimento: informada uma vez só (mudar depois é pelo suporte). */
const rpcContaNascimento: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const perfil = garantirConta(nk, logger, userId);
    const nasc = texto(p.nascimento, "nascimento", 10);
    // a data vem do cadastro no site (beta.ts); a mesma data de novo só confirma, outra data é recusada
    if (perfil.nascimento === nasc) return ok({ faixa: perfil.faixa, chat: modoChat(perfil), bloqueio: bloqueioDeEntrada(perfil) });
    if (perfil.nascimento) throw erro("a data de nascimento já foi informada; fale com o suporte para corrigir", ERR_JA_EXISTE);
    const idade = idadeDe(nasc);
    perfil.nascimento = nasc;
    perfil.faixa = faixaDe(idade);
    gravarPerfil(nk, userId, perfil);
    return ok({ faixa: perfil.faixa, chat: modoChat(perfil), bloqueio: bloqueioDeEntrada(perfil) });
};

/** Menor gera um código para o responsável digitar na conta dele (vale 24 h). */
const rpcResponsavelCodigo: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const perfil = garantirConta(nk, logger, userId);
    if (!perfil.nascimento) throw erro("informe a data de nascimento antes", ERR_CONDICAO);
    if (perfil.responsavelId) throw erro("a conta já tem responsável", ERR_JA_EXISTE);
    const letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    let codigo = "";
    const bruto = nk.uuidv4().replace(/-/g, "");
    for (let i = 0; i < 8; i++) codigo += letras.charAt(parseInt(bruto.substr(i * 2, 2), 16) % letras.length);
    nk.storageWrite([{
        collection: COL_CONVITES, key: codigo, userId: SISTEMA,
        value: { menorId: userId, expira: Date.now() + 86400000 }, permissionRead: 0, permissionWrite: 0,
    }]);
    return ok({ codigo: codigo, validoHoras: 24 });
};

/** Responsável (adulto) digita o código do menor e passa a ser o responsável pela conta. */
const rpcResponsavelAceitar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const codigo = texto(p.codigo, "codigo", 16).toUpperCase();
    const resp = garantirConta(nk, logger, userId);
    if (idadeAtual(resp) < 18) throw erro("o responsável precisa ter 18 anos ou mais", ERR_PROIBIDO);
    if (!resp.idadeVerificada) throw erro("o responsável precisa ter a idade verificada pelo site", ERR_PROIBIDO);
    const r = nk.storageRead([{ collection: COL_CONVITES, key: codigo, userId: SISTEMA }]);
    if (r.length === 0 || r[0].value.expira < Date.now()) throw erro("código inválido ou vencido", ERR_NAO_ACHOU);
    const menorId = r[0].value.menorId as string;
    if (menorId === userId) throw erro("código inválido", ERR_ARG);
    const menor = lerPerfil(nk, menorId);
    if (menor.responsavelId) throw erro("a conta já tem responsável", ERR_JA_EXISTE);
    menor.responsavelId = userId;
    if (menor.gastarRubis === undefined) menor.gastarRubis = false;
    gravarPerfil(nk, menorId, menor);
    resp.menores = (resp.menores || []).concat([menorId]);
    gravarPerfil(nk, userId, resp);
    nk.storageDelete([{ collection: COL_CONVITES, key: codigo, userId: SISTEMA }]);
    return ok({ menorId: menorId });
};

/** Responsável muda os controles de um menor dele: chat e permissão de gastar Rubis. */
const rpcResponsavelControles: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const menorId = texto(p.menorId, "menorId", 64);
    const menor = lerPerfil(nk, menorId);
    if (menor.responsavelId !== userId) throw erro("você não é o responsável por esta conta", ERR_PROIBIDO);
    if ("chat" in p) {
        if (["livre", "filtrado", "frases", "desligado"].indexOf(p.chat) < 0) throw erro("chat inválido", ERR_ARG);
        menor.chat = p.chat;
    }
    if ("gastarRubis" in p) menor.gastarRubis = p.gastarRubis === true;
    gravarPerfil(nk, menorId, menor);
    return ok({ chat: modoChat(menor), gastarRubis: podeGastarRubis(menor) });
};

/**
 * Login por Discord e Steam: o site faz o OAuth e devolve ao jogo um id assinado.
 * Sem esta conferência qualquer um poderia entrar com o id de outra pessoa.
 * id "discord:<n>" ou "steam:<n>"; vars.exp (segundos) e vars.assinatura = hex(HMAC-SHA256(id|exp, SEGREDO_SITE)).
 * id "pv:<id da conta>": só o próprio servidor assina, na troca do bilhete do launcher pela sessão (beta.ts).
 */
function conferirIdDoSite(ctx: nkruntime.Context, nk: nkruntime.Nakama, conta: nkruntime.AccountCustom): void {
    const id = conta.id || "";
    if (!/^(discord|steam):\d{1,24}$/.test(id) && !/^pv:[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(id)) throw erro("login inválido", ERR_PROIBIDO);
    const vars = conta.vars || {};
    const exp = parseInt(vars.exp || "0", 10);
    const agora = Math.floor(Date.now() / 1000);
    if (!(exp > agora && exp < agora + 600)) throw erro("login vencido, entre de novo pelo site", ERR_PROIBIDO);
    const segredo = ctx.env["SEGREDO_SITE"];
    if (!segredo) throw erro("login por site não configurado", ERR_INTERNO);
    const esperado = nk.base16Encode(nk.hmacSha256Hash(id + "|" + exp, segredo));
    if (!igualSeguro(String(vars.assinatura || "").toLowerCase(), esperado.toLowerCase())) throw erro("login inválido", ERR_PROIBIDO);
}

const antesLoginCustom: nkruntime.BeforeHookFunction<nkruntime.AuthenticateCustomRequest> = function (ctx, logger, nk, dados) {
    conferirIdDoSite(ctx, nk, dados.account || {});
    if (dados.account && /^pv:/.test(dados.account.id || "")) {
        // bilhete do launcher: a conta já existe (nunca cria) e a assinatura não vai parar dentro da sessão
        dados.create = false;
        dados.account.vars = {};
    }
    return dados;
};

/** Ligar Discord/Steam a uma conta que já existe: a mesma conferência do login. */
const antesLigarCustom: nkruntime.BeforeHookFunction<nkruntime.AccountCustom> = function (ctx, logger, nk, dados) {
    conferirIdDoSite(ctx, nk, dados);
    return dados;
};

/**
 * O que o jogo do jogador NÃO pode fazer direto no Nakama: gravar ou apagar armazenamento (forjaria inventário,
 * progresso, trocas) e entrar por formas de login que o Pipa Verse não usa (conta anônima por aparelho facilitaria
 * criar contas em massa para pegar o saldo inicial). Só e-mail, Google e Discord/Steam pelo site.
 */
const proibidoParaJogador: nkruntime.BeforeHookFunction<any> = function (ctx, logger, nk, dados) {
    throw erro("não permitido", ERR_PROIBIDO);
};

/** Formato do apelido (também conferido no cadastro do site, beta.ts). */
function apelidoNoFormato(n: string): boolean {
    return /^[A-Za-zÀ-ÿ0-9 _.\-]{3,20}$/.test(n);
}

/** Apelido visível para os outros: 3 a 20 letras/números, sem palavra bloqueada. */
const antesAtualizarConta: nkruntime.BeforeHookFunction<nkruntime.UserUpdateAccount> = function (ctx, logger, nk, dados) {
    const nomes = [(dados as any).displayName, (dados as any).username];
    for (const n of nomes) {
        if (n === undefined || n === null || n === "") continue;
        if (typeof n !== "string" || !apelidoNoFormato(n)) throw erro("apelido: 3 a 20 letras ou números", ERR_ARG);
        if (filtrar(nk, n) !== n) throw erro("apelido não permitido", ERR_ARG);
        // 01/12/2026 (decisão 3): nome do Digo reservado (só a conta oficial usa)
        if (apelidoProibidoPara(nk, ctx.userId || "", n)) throw erro("Esse apelido é reservado. Escolha outro.", ERR_ARG);
    }
    const apelido = (dados as any).displayName;
    if (typeof apelido === "string" && apelido && !reservarApelidoParaConta(nk, apelido, ctx.userId || "", logger))
        throw erro("Esse apelido já está em uso. Escolha outro.", ERR_ARG);
    return dados;
};
