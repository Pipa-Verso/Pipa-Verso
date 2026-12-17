// Equipamento da pipa (porte do Historia/Equipamento.cs do jogo, mesma forma de dados do EstadoEquipamento).
// O servidor é quem cria peças: compra na loja, diárias, prêmios. Cada peça tem uid próprio.

interface ItemEq {
    uid: string; tipo: string; nivel: number; metros: number; origem: string;
    protegido: boolean; dentro: string; local: string; nome: string;
    /** Comprada com o saldo inicial da conta: não vai para outra conta pela troca. */
    semTroca?: boolean;
    /** Pipa montada: skin aplicada ("" = aparência padrão) e material da vela (Papel · Plastico · Tecido), como no ItemEq do jogo. */
    skin?: string;
    material?: string;
    /** Pipa resgatada do poste: só sobe depois de restaurada (equip_servicos.ts). */
    rasgada?: boolean;
    /** Pé do poste em que a pipa enroscou (local = "poste"). */
    posteX?: number; posteY?: number; posteZ?: number;
    /** 11/12/2026 (item 4): o nó no cabo/poste em que a pipa ficou pendurada (o jogo pendura de novo e o resgate é pelo réu). */
    noX?: number; noY?: number; noZ?: number;
    /** 11/12/2026 (item 17b): linha: total de metros dos rolinhos que foram para ela (o "cheio" do Completar; sem teto por nível). */
    metrosCheio?: number;
    /** 11/12/2026 (item 3): pipa: tamanho da rabiola ("curta" · "" = média · "longa"), como ItemEq.rabiola do jogo. */
    rabiola?: string;
    /** 02/12/2026 (item 07): pipa cortada caída no mapa (local = "chao"): onde está e até quando (s Unix) só o dono pega (pipa_caida.ts). */
    chaoX?: number; chaoY?: number; chaoZ?: number; chaoFim?: number;
}

interface EstadoEquipamento {
    itens: ItemEq[]; pipa: string; carretel: string; maiorNivel: number; nivelBau: number; proxUid: number; skins: string[];
    /** Cores do carretel novo compradas e a equipada (EstadoEquipamento.coresCarretel/corCarretel do jogo; "" = a de fábrica). */
    coresCarretel?: string[]; corCarretel?: string;
}

const EQ_COMPONENTES = ["armacao", "vela", "cabresto", "rabiola", "reforcos"];
const EQ_TIPOS_LOJA = ["armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel"];
// Bíblia P1 "Tabela de preços por componente e capacidades de carretel" (índice = nível; 0 não existe)
const EQ_PRECO_COINS = [0, 50, 100, 200, 300, 500, 800, 1200, 1800, 2600, 0];
const EQ_PRECO_RUBIS = [0, 3, 5, 10, 15, 25, 40, 60, 90, 130, 200];
const EQ_CAPACIDADE = [0, 50, 60, 80, 100, 125, 150, 180, 220, 260, 300];

function eqNomeTipo(tipo: string): string {
    const n: { [k: string]: string } = { pipa: "Pipa", armacao: "Armação", vela: "Vela", cabresto: "Cabresto", rabiola: "Rabiola", reforcos: "Reforços", linha: "Linha", carretel: "Carretel" };
    return n[tipo] || tipo;
}

/** 11/12/2026 (item 17b, Equip.Cheio do jogo): metros da linha cheia = soma dos rolinhos que foram para ela (nunca o teto do nível). */
function eqLinhaCheia(l: ItemEq): number {
    const base = l.metrosCheio && l.metrosCheio > 0 ? l.metrosCheio : EQ_CAPACIDADE[eqLimitar(l.nivel)];
    return Math.max(base, l.metros);
}

function eqLimitar(nivel: number): number { return Math.max(1, Math.min(10, Math.floor(nivel))); }

function eqNovo(e: EstadoEquipamento, tipo: string, nivel: number, origem: string, local?: string): ItemEq {
    const nv = eqLimitar(nivel);
    const it: ItemEq = {
        uid: "eq" + e.proxUid++, tipo: tipo, nivel: nv, metros: 0, origem: origem, dentro: "", local: local || "bag",
        nome: eqNomeTipo(tipo) + " nível " + nv,
        // P2: compra direta com Rubis e nível 10 protegem; item comum de baú abaixo do 10 não
        protegido: origem === "loja_rubis" || origem === "torneio_campeao" || origem === "torneio" || nv >= 10,
    };
    if (tipo === "linha") it.metros = it.metrosCheio = EQ_CAPACIDADE[nv];
    e.itens.push(it);
    return it;
}

/** Pipa completa: os cinco componentes no mesmo nível, montados nela. */
function eqCriarPipa(e: EstadoEquipamento, nivel: number, origem: string, nome?: string, local?: string): ItemEq {
    const p = eqNovo(e, "pipa", nivel, origem, local);
    p.nome = nome || "Pipa nível " + p.nivel;
    for (const c of EQ_COMPONENTES) eqNovo(e, c, nivel, origem, local).dentro = p.uid;
    return p;
}

function eqCriarCarretelComLinha(e: EstadoEquipamento, nivel: number, origem: string): ItemEq {
    const c = eqNovo(e, "carretel", nivel, origem);
    eqNovo(e, "linha", nivel, origem).dentro = c.uid;
    return c;
}

/** Jogador novo (P1): pipa branca básica + carretel nível 1 com linha de 50 m. */
function eqInicial(): EstadoEquipamento {
    const e: EstadoEquipamento = { itens: [], pipa: "", carretel: "", maiorNivel: 1, nivelBau: 1, proxUid: 1, skins: [], coresCarretel: [], corCarretel: "" };
    e.pipa = eqCriarPipa(e, 1, "inicial", "Pipa branca").uid;
    e.carretel = eqCriarCarretelComLinha(e, 1, "inicial").uid;
    return e;
}

/** Compra de peça avulsa na loja: preço da tabela do nível. Nível 10 só por Rubis. */
const rpcLojaComprarEquip: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const tipo = texto(p.tipo, "tipo", 16);
    if (EQ_TIPOS_LOJA.indexOf(tipo) < 0) throw erro("tipo de peça inválido", ERR_ARG);
    const nivel = inteiro(p.nivel, "nivel", 1, 10);
    const moeda = p.moeda === "rubis" ? "rubis" : "coins";
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    const preco = moeda === "rubis" ? EQ_PRECO_RUBIS[nivel] : EQ_PRECO_COINS[nivel];
    if (preco <= 0) throw erro("nível " + nivel + " não se compra com " + moeda, ERR_CONDICAO);
    if (moeda === "rubis" && !podeGastarRubis(perfil)) throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    const { inv, versao } = lerInventario(nk, userId);
    // 02/12/2026 (item 4, igual ao Inventario.cs Comprar): o que não cabe na bag vai para o baú do quarto (sem limite)
    const it = eqNovo(inv.equip, tipo, nivel, moeda === "rubis" ? "loja_rubis" : "loja_coins", eqLocalParaNovo(inv.equip, tipo));
    if (gastarDoInicial(perfil, moeda === "coins" ? preco : 0, moeda === "rubis" ? preco : 0)) it.semTroca = true;
    if (tipo === "rabiola") eqPorRabiolaNaPipa(inv.equip, it);   // 11/12/2026 (item 3): vai para a pipa equipada (Equip.PorRabiolaNaPipa)
    const feito = movimentar(nk, logger, {
        userId: userId, id: "loja:" + pedidoId, coins: moeda === "coins" ? -preco : 0, rubis: moeda === "rubis" ? -preco : 0,
        motivo: "compra " + tipo + " nv" + nivel, gravar: [gravacaoInventario(userId, inv, versao)], perfil: perfil,
    });
    return ok({ comprado: feito, peca: feito ? it : null, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};

// ------------------------------------------------------------ bag e baú do quarto (porte do Equip, 02/12/2026)
// Eduardo (02/12/2026): bag "mantém como está" (uma pipa além da equipada) e baú "inventário completo" = SEM LIMITE (os níveis
// 19/26/33/47 deixaram de limitar e foram apagados; o campo nivelBau fica no inventário gravado só por compatibilidade).
const EQ_PIPAS_EXTRAS_NA_BAG_MAX = 1;
const EQ_MSG_MOCHILA_CHEIA = "Mochila cheia: o item foi para o baú do seu quarto.";

/** A bag leva uma pipa além da equipada (EQ_PIPAS_EXTRAS_NA_BAG_MAX); o resto não tem limite. */
function eqCabeNaBag(e: EstadoEquipamento, tipo: string, quantos?: number): boolean {
    if (tipo !== "pipa") return true;
    let extras = 0;
    for (const it of e.itens) if (it.tipo === "pipa" && it.local === "bag" && !it.dentro && it.uid !== e.pipa) extras++;
    return extras + (quantos || 1) <= EQ_PIPAS_EXTRAS_NA_BAG_MAX;
}

/** Equip.LocalParaNovo: item novo vai para a bag se couber; senão para o baú do quarto (sem limite). */
function eqLocalParaNovo(e: EstadoEquipamento, tipo: string): string { return eqCabeNaBag(e, tipo) ? "bag" : "bau"; }

/** Move um item solto (com o que estiver montado nele) entre a bag e o baú da casa, com as mesmas regras do jogo. */
const rpcEquipMover: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const uid = texto(p.uid, "uid", 32);
    const destino = p.destino === "bau" ? "bau" : p.destino === "bag" ? "bag" : "";
    if (!destino) throw erro("destino deve ser bag ou bau", ERR_ARG);
    const { inv, versao } = lerInventario(nk, userId);
    const e = inv.equip;
    let it: ItemEq | null = null;
    for (const x of e.itens) if (x.uid === uid) it = x;
    if (!it || it.dentro) throw erro("Escolha um item solto.", ERR_CONDICAO);
    if (it.local === destino) return ok({ equip: e });
    if (it.uid === e.pipa || it.uid === e.carretel) throw erro("Item equipado não vai para o baú.", ERR_CONDICAO);
    if (destino === "bag" && !eqCabeNaBag(e, it.tipo)) throw erro("A bag só leva uma pipa além da equipada.", ERR_CONDICAO);
    const alvo = it;
    alvo.local = destino;
    for (const d of e.itens) if (d.dentro === alvo.uid) d.local = destino;
    try { nk.storageWrite([gravacaoInventario(userId, inv, versao)]); }
    catch (er) { throw erro("o inventário mudou em outro lugar, tente de novo", 10 as nkruntime.Codes); }
    return ok({ equip: e });
};
