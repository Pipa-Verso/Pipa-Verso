// Baús de equipamento (porte do Equip.GerarOfertas/PrecoBau/AbrirBau do jogo, Bíblia P1 + P2 §13).
// Mostram as peças exatas e o preço antes de comprar (sem sorteio depois de pagar: decisão d8).
// As três ofertas são geradas pelo servidor e ficam guardadas até a compra ou a virada do dia,
// para ninguém pedir ofertas novas sem parar até sair uma boa.

const CHAVE_BAU = "bau_ofertas";
const BAU_TIPOS = ["armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel"];

interface OfertaBau { categoria: string; tipos: string[]; niveis: number[]; precoRubis: number; }

/** Comum: 3 peças níveis 1–4 · Avançado: 4 peças 5–7 · Lendário: 5 peças 8–10. */
function bauFaixa(categoria: string): { pecas: number, min: number, max: number } {
    return categoria === "lendario" ? { pecas: 5, min: 8, max: 10 } : categoria === "avancado" ? { pecas: 4, min: 5, max: 7 } : { pecas: 3, min: 1, max: 4 };
}

/** P2 §13: soma dos preços em Rubis das peças, −15%, arredondado para cima (conta em inteiros, igual ao jogo). */
function bauPreco(o: OfertaBau): number {
    let soma = 0;
    for (const nv of o.niveis) soma += EQ_PRECO_RUBIS[nv];
    return Math.floor((soma * 85 + 99) / 100);
}

/** Números aleatórios a partir de um uuid novo (o Nakama não tem Math.random confiável entre cópias). */
function bauSorteador(nk: nkruntime.Nakama): (n: number) => number {
    let bytes = "";
    return function (n: number): number {
        if (bytes.length < 8) bytes += nk.uuidv4().replace(/-/g, "");
        const v = parseInt(bytes.substr(0, 8), 16);
        bytes = bytes.substr(8);
        return v % n;
    };
}

function bauGerarOfertas(nk: nkruntime.Nakama, categoria: string): OfertaBau[] {
    const f = bauFaixa(categoria);
    const r = bauSorteador(nk);
    const lista: OfertaBau[] = [];
    for (let k = 0; k < 3; k++) {
        const o: OfertaBau = { categoria: categoria, tipos: [], niveis: [], precoRubis: 0 };
        const base = f.min + r(f.max - f.min + 1);
        // um só sentido: no máximo 1 nível de diferença entre as peças (compatibilidade)
        const lado = base === f.max ? -1 : base === f.min ? 1 : (r(2) === 0 ? -1 : 1);
        const tipos = BAU_TIPOS.slice();
        for (let i = tipos.length - 1; i > 0; i--) { const j = r(i + 1); const x = tipos[i]; tipos[i] = tipos[j]; tipos[j] = x; }
        for (const t of tipos.slice(0, f.pecas)) {
            o.tipos.push(t);
            o.niveis.push(Math.max(f.min, Math.min(f.max, base + (r(3) === 0 ? lado : 0))));
        }
        o.precoRubis = bauPreco(o);
        lista.push(o);
    }
    return lista;
}

function bauCategoria(v: any): string {
    if (["comum", "avancado", "lendario"].indexOf(v) < 0) throw erro("categoria de baú inválida", ERR_ARG);
    return v;
}

function lerOfertas(nk: nkruntime.Nakama, userId: string): { o: { [cat: string]: { dia: number, ofertas: OfertaBau[] } }, versao: string } {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_BAU, userId: userId }]);
    return r.length ? { o: copia(r[0].value) as any, versao: r[0].version } : { o: {}, versao: "*" };
}

/** As ofertas do dia para a categoria. Comprar zera a lista; lista vazia no mesmo dia não sorteia outra. */
const rpcBauOfertas: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const cat = bauCategoria(lerPedido(payload).categoria);
    const { o, versao } = lerOfertas(nk, userId);
    const hoje = diaDeHoje();
    // dia já gravado, mesmo com a lista vazia: a compra encerrou o conjunto e não sorteia outro até a meia-noite
    if (!o[cat] || o[cat].dia !== hoje) {
        o[cat] = { dia: hoje, ofertas: bauGerarOfertas(nk, cat) };
        nk.storageWrite([{ collection: COL_JOGADOR, key: CHAVE_BAU, userId: userId, value: o, version: versao, permissionRead: 1, permissionWrite: 0 }]);
    }
    return ok({ categoria: cat, ofertas: o[cat].ofertas });
};

/** Compra uma das três ofertas pelo preço mostrado. As peças entram no equipamento; as ofertas do dia acabam. */
const rpcBauComprar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const p = lerPedido(payload);
    const cat = bauCategoria(p.categoria);
    const indice = inteiro(p.oferta, "oferta", 0, 2);
    const pedidoId = texto(p.pedidoId, "pedidoId", 64);
    const perfil = garantirConta(nk, logger, userId);
    if (movimentoExiste(nk, userId, "bau:" + pedidoId)) return ok({ comprado: false, saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
    if (!podeGastarRubis(perfil)) throw erro("o responsável precisa liberar compras com Rubis", ERR_PROIBIDO);
    const { o, versao } = lerOfertas(nk, userId);
    const grupo = o[cat];
    if (!grupo || grupo.dia !== diaDeHoje() || !grupo.ofertas[indice]) throw erro("oferta vencida: abra o baú de novo", ERR_CONDICAO);
    const oferta = grupo.ofertas[indice];
    if (oferta.precoRubis !== bauPreco(oferta)) throw erro("preço da oferta inválido", ERR_INTERNO);
    const { inv, versao: vInv } = lerInventario(nk, userId);
    const pecas: ItemEq[] = [];
    for (let i = 0; i < oferta.tipos.length; i++) pecas.push(eqNovo(inv.equip, oferta.tipos[i], oferta.niveis[i], "bau_equip"));
    if (gastarDoInicial(perfil, 0, oferta.precoRubis)) for (const pc of pecas) pc.semTroca = true;
    grupo.ofertas = [];
    const feito = movimentar(nk, logger, {
        userId: userId, id: "bau:" + pedidoId, coins: 0, rubis: -oferta.precoRubis, motivo: "baú " + cat, perfil: perfil,
        gravar: [gravacaoInventario(userId, inv, vInv),
            { collection: COL_JOGADOR, key: CHAVE_BAU, userId: userId, value: o, version: versao, permissionRead: 1, permissionWrite: 0 }],
    });
    return ok({ comprado: feito, pecas: feito ? pecas : [], saldo: saldoDe(nk, userId), equip: lerInventario(nk, userId).inv.equip });
};
