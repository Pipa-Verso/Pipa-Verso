// Missões diárias no online (decisão de 21/10), pela Bíblia Mestra Parte 2 (que substitui a Parte 1 e o documento de 14/10
// no calendário, na qualificação semanal, no recebimento, na expiração e na progressão dos prêmios).
//
// Diária 1: 10 cortes válidos no mundo aberto por dia; cada corte paga 10 Coins e o 10º dá +100 uma vez no dia.
//           Cortes de salas e torneios pagam, mas não contam. Virada à meia-noite de Brasília.
// Diária 2: ajuda à Dona Cida em SEMANA FIXA de segunda a domingo, uma tarefa por dia da semana:
//   seg roupa → armação · ter gato → vela · qua recado → cabresto · qui cachorro → rabiola · sex bicicleta → reforços
//   sáb filho → linha · dom chave → carretel (+ pipa extra surpresa SÓ se as 7 tarefas da mesma semana foram feitas).
//   - A tarefa pertence ao dia: não feita até a meia-noite, expira; dia perdido não se compensa.
//   - Prévia: antes de aceitar, mostra a peça do dia e o nível. A pipa de domingo é surpresa (não aparece na prévia).
//   - Estágio: componentes e pipa no nível do estágio (1 a 5). Só sobe quando o jogador RECEBE a pipa semanal.
//     Depois de receber a pipa do estágio 5: nível sorteado, 20% para cada nível de 1 a 5, cada prêmio separado.
//     O prêmio sorteado fica fixo (sair do jogo ou falar de novo com o NPC não muda).
//   - Entrega: o pacote inteiro (no domingo, carretel + pipa) sai sempre; 02/12/2026 (Eduardo, item 4): sem espaço na bag a pipa
//     vai para o baú do quarto ("Mochila cheia: o item foi para o baú do seu quarto."), que não tem limite.
// Quem vê o jogador pegar o pacote, trazer o gato etc. é o servidor da cidade: ele avisa o Nakama (rotas servidor_*).

const CHAVE_DIARIAS = "diarias";

/** Uma tarefa por dia da semana, de segunda (0) a domingo (6). */
const CIDA_TAREFAS = [
    { id: "roupa", dia: "segunda", titulo: "A roupa reservada", objetivo: "Busque a roupa da Dona Cida na loja de roupas", peca: "armacao" },
    { id: "gato", dia: "terça", titulo: "O gato que fugiu", objetivo: "Encontre o gato nas vielas e traga de volta", peca: "vela" },
    { id: "recado", dia: "quarta", titulo: "Um recado no Centro Reelo", objetivo: "Leve o recado ao Seu Antônio no Centro Reelo", peca: "cabresto" },
    { id: "cachorro", dia: "quinta", titulo: "O cachorro na Praça do Vento", objetivo: "Encontre o cachorro na Praça do Vento", peca: "rabiola" },
    { id: "bicicleta", dia: "sexta", titulo: "A bicicleta que ficou pronta", objetivo: "Busque a bicicleta na bicicletaria", peca: "reforcos" },
    { id: "filho", dia: "sábado", titulo: "Chamar o filho na praça", objetivo: "Chame o Lucas na Praça do Vento", peca: "linha" },
    { id: "chave", dia: "domingo", titulo: "A chave perdida", objetivo: "Procure a chave perto da casa da Dona Cida", peca: "carretel" },
];

interface EstadoDiarias {
    dia: number;              // dia (Brasília) da contagem de cortes e da tarefa de hoje
    cortes: number;           // cortes válidos no mundo aberto hoje
    bonusPago: boolean;       // +100 do dia já pago
    semana: number;           // semana (segunda a domingo) das tarefas marcadas em feitasSemana
    feitasSemana: boolean[];  // [seg..dom]: tarefa entregue naquele dia desta semana
    estagio: number;          // 1..5 = nível fixo; 6 = fase sorteada (depois de receber a pipa do estágio 5)
    aceita: boolean;          // aceitou a tarefa de hoje
    feita: boolean;           // a cidade confirmou a ação principal de hoje (só falta entregar)
    entregue: boolean;        // o presente de hoje já foi recebido
}

/** Dia corrido de Brasília (ou o relógio de teste, só no teste local). */
function diaDiarias(ctx: nkruntime.Context, nk: nkruntime.Nakama): number {
    if (ctx.env["TESTE_RELOGIO"] === "1") {
        const r = nk.storageRead([{ collection: "teste", key: "relogio", userId: SISTEMA }]);
        if (r.length) return r[0].value.dia as number;
    }
    return diaDeHoje();
}

/** 0 = segunda ... 6 = domingo. O dia 0 (01/01/1970) foi quinta-feira. */
function diaDaSemana(dia: number): number { return ((dia + 3) % 7 + 7) % 7; }
function semanaDe(dia: number): number { return Math.floor((dia + 3) / 7); }

function estadoNovo(dia: number): EstadoDiarias {
    return { dia: dia, cortes: 0, bonusPago: false, semana: semanaDe(dia), feitasSemana: [false, false, false, false, false, false, false],
        estagio: 1, aceita: false, feita: false, entregue: false };
}

/** Lê o estado e aplica a virada: à meia-noite expiram a tarefa, o presente não recebido e a contagem de cortes. */
function lerDiarias(ctx: nkruntime.Context, nk: nkruntime.Nakama, userId: string): { d: EstadoDiarias, versao: string, expirou: boolean } {
    const r = nk.storageRead([{ collection: COL_JOGADOR, key: CHAVE_DIARIAS, userId: userId }]);
    const hoje = diaDiarias(ctx, nk);
    const d: EstadoDiarias = r.length ? (copia(r[0].value) as EstadoDiarias) : estadoNovo(hoje);
    let expirou = false;
    if (d.dia !== hoje) {
        expirou = d.aceita && !d.entregue;   // tarefa aceita e não concluída no dia dela
        d.dia = hoje; d.cortes = 0; d.bonusPago = false;
        d.aceita = false; d.feita = false; d.entregue = false;
    }
    if (d.semana !== semanaDe(hoje)) { d.semana = semanaDe(hoje); d.feitasSemana = [false, false, false, false, false, false, false]; }
    return { d: d, versao: r.length ? r[0].version : "*", expirou: expirou };
}

function gravacaoDiarias(userId: string, d: EstadoDiarias, versao: string): nkruntime.StorageWriteRequest {
    return { collection: COL_JOGADOR, key: CHAVE_DIARIAS, userId: userId, value: d, version: versao, permissionRead: 1, permissionWrite: 0 };
}

/** Sorteio fixo: 20% para cada nível de 1 a 5, sempre o mesmo para aquele jogador, dia e prêmio. */
function nivelSorteado(nk: nkruntime.Nakama, userId: string, chave: string): number {
    const h = nk.sha256Hash("diaria|" + userId + "|" + chave);
    return 1 + (parseInt(h.substr(0, 8), 16) % CONFIG.cidaNivelMaximo);
}

function nivelDaPeca(nk: nkruntime.Nakama, userId: string, d: EstadoDiarias): number {
    return d.estagio <= CONFIG.cidaCiclosFixos ? d.estagio : nivelSorteado(nk, userId, "peca|" + d.dia);
}

function nivelDaPipa(nk: nkruntime.Nakama, userId: string, d: EstadoDiarias): number {
    return d.estagio <= CONFIG.cidaCiclosFixos ? d.estagio : nivelSorteado(nk, userId, "pipa|" + d.semana);
}

/** Domingo dá a pipa extra só se segunda a sábado desta mesma semana foram entregues. */
function ganhaPipaSemanal(d: EstadoDiarias): boolean {
    if (diaDaSemana(d.dia) !== 6) return false;
    for (let i = 0; i < 6; i++) if (!d.feitasSemana[i]) return false;
    return true;
}

function resumoDiarias(nk: nkruntime.Nakama, userId: string, d: EstadoDiarias): { [k: string]: any } {
    const i = diaDaSemana(d.dia);
    const t = CIDA_TAREFAS[i];
    return {
        dia: d.dia,
        cortes: Math.min(d.cortes, CONFIG.cortesPorDia), cortesMeta: CONFIG.cortesPorDia, bonusPago: d.bonusPago, bonus: CONFIG.bonusCortesDia,
        cida: {
            diaDaSemana: t.dia, tarefa: t.id, titulo: t.titulo, objetivo: t.objetivo,
            // prévia: a peça do dia e o nível. A pipa de domingo não aparece (surpresa).
            previa: { peca: t.peca, nivel: nivelDaPeca(nk, userId, d) },
            aceita: d.aceita, acaoFeita: d.feita, entregue: d.entregue,
            semana: d.feitasSemana.map(function (x, k) { return { dia: CIDA_TAREFAS[k].dia, feita: x }; }),
            estagio: d.estagio <= CONFIG.cidaCiclosFixos ? d.estagio : "sorteado",
        },
    };
}

const rpcDiariasEstado: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const { d, expirou } = lerDiarias(ctx, nk, userId);
    const r = resumoDiarias(nk, userId, d);
    r.tarefaAnteriorExpirou = expirou;
    return ok(r);
};

/** Jogador conversa com a Dona Cida e aceita a tarefa de hoje (uma por dia). */
const rpcCidaAceitar: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const userId = exigirJogador(ctx, nk);
    const { d, versao } = lerDiarias(ctx, nk, userId);
    if (d.entregue) throw erro("a próxima ajuda fica disponível amanhã", ERR_CONDICAO);
    if (!d.aceita) { d.aceita = true; d.feita = false; nk.storageWrite([gravacaoDiarias(userId, d, versao)]); }
    return ok(resumoDiarias(nk, userId, d));
};

/**
 * Cidade confirmou um corte válido. Paga o corte normal (uma vez por corteId) e, se for no mundo aberto,
 * conta para a diária; o 10º do dia paga o bônus de 100 uma única vez. Cortes de sala e torneio não contam.
 */
const rpcServidorCorte: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const userId = texto(p.userId, "userId", 64);
    const corteId = texto(p.corteId, "corteId", 100);
    const mundoAberto = p.mundoAberto === true;
    const { d, versao } = lerDiarias(ctx, nk, userId);
    let bonus = 0;
    if (mundoAberto) {
        d.cortes++;
        if (d.cortes >= CONFIG.cortesPorDia && !d.bonusPago) { d.bonusPago = true; bonus = CONFIG.bonusCortesDia; }
    }
    const pago = movimentar(nk, logger, {
        userId: userId, id: "corte:" + corteId, coins: CONFIG.coinsPorCorte + bonus, rubis: 0,
        motivo: bonus ? "corte + objetivo diário" : "corte", gravar: mundoAberto ? [gravacaoDiarias(userId, d, versao)] : [],
    });
    return ok({ pago: pago, bonus: pago ? bonus : 0, diarias: resumoDiarias(nk, userId, pago ? d : lerDiarias(ctx, nk, userId).d) });
};

/**
 * Cidade confirmou uma etapa da tarefa de hoje:
 *  etapa "feita"    = a ação principal (pegou a roupa, alcançou o gato, deu o recado...);
 *  etapa "entregue" = voltou e falou com a Dona Cida (com o gato/cachorro/filho/bicicleta presentes).
 * A entrega dá a peça do dia e, no domingo de uma semana completa, também a pipa extra, tudo de uma vez.
 * Sem espaço na bag não entrega nada: responde a fala aprovada e o presente espera até a meia-noite.
 */
const rpcServidorCida: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const userId = texto(p.userId, "userId", 64);
    const tarefa = texto(p.tarefa, "tarefa", 16);
    const etapa = texto(p.etapa, "etapa", 16);
    const { d, versao } = lerDiarias(ctx, nk, userId);
    const hoje = diaDaSemana(d.dia);
    const t = CIDA_TAREFAS[hoje];
    if (t.id !== tarefa) throw erro("a tarefa de hoje (" + t.dia + ") é " + t.id, ERR_CONDICAO);
    if (!d.aceita) throw erro("a tarefa não foi aceita", ERR_CONDICAO);
    if (d.entregue) return ok({ pago: false, recebidos: [], diarias: resumoDiarias(nk, userId, d) });
    if (etapa === "feita") {
        if (!d.feita) { d.feita = true; nk.storageWrite([gravacaoDiarias(userId, d, versao)]); }
        return ok(resumoDiarias(nk, userId, d));
    }
    if (etapa !== "entregue") throw erro("etapa inválida", ERR_ARG);
    if (!d.feita) throw erro("a tarefa ainda não foi feita", ERR_CONDICAO);

    const { inv, versao: vInv } = lerInventario(nk, userId);
    const comPipa = ganhaPipaSemanal(d);
    // 02/12/2026 (item 4, igual ao RegrasDiarias.Entregar): sem espaço na bag a pipa semanal vai para o baú do quarto (antes não entregava)
    const localPipa = comPipa ? eqLocalParaNovo(inv.equip, "pipa") : "bag";

    const recebidos: ItemEq[] = [];
    recebidos.push(eqNovo(inv.equip, t.peca, nivelDaPeca(nk, userId, d), "diaria"));
    if (comPipa) recebidos.push(eqCriarPipa(inv.equip, nivelDaPipa(nk, userId, d), "diaria", "Pipa da Dona Cida", localPipa));
    d.entregue = true;
    d.feitasSemana[hoje] = true;
    if (comPipa && d.estagio <= CONFIG.cidaCiclosFixos) d.estagio++;   // só sobe ao RECEBER a pipa semanal
    const pago = movimentar(nk, logger, {
        userId: userId, id: "cida:" + d.dia, coins: 0, rubis: 0, motivo: "ajuda Dona Cida " + t.id + (comPipa ? " + pipa semanal" : ""),
        gravar: [gravacaoInventario(userId, inv, vInv), gravacaoDiarias(userId, d, versao)],
    });
    return ok({ pago: pago, recebidos: pago ? recebidos : [], pipaSemanal: pago && comPipa, noBau: pago && localPipa === "bau",
        mensagem: pago && localPipa === "bau" ? EQ_MSG_MOCHILA_CHEIA : "", diarias: resumoDiarias(nk, userId, pago ? d : lerDiarias(ctx, nk, userId).d) });
};

/** Só no teste local (TESTE_RELOGIO=1 no config): muda o dia do relógio das diárias. Em produção a rota recusa. */
const rpcTesteRelogio: nkruntime.RpcFunction = function (ctx, logger, nk, payload) {
    if (ctx.env["TESTE_RELOGIO"] !== "1") throw erro("não permitido", ERR_PROIBIDO);
    const p = lerPedido(payload);
    exigirServidor(ctx, nk, p, "SEGREDO_CIDADE");
    const dia = inteiro(p.dia, "dia", 1, 1000000);
    nk.storageWrite([{ collection: "teste", key: "relogio", userId: SISTEMA, value: { dia: dia }, permissionRead: 0, permissionWrite: 0 }]);
    return ok({ dia: dia, diaDaSemana: CIDA_TAREFAS[diaDaSemana(dia)].dia });
};
