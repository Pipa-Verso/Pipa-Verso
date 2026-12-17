// Teste de ponta a ponta contra um Nakama de verdade com este módulo carregado.
// Uso: node testes/integracao.js <url> <server_key> <http_key> <SEGREDO_CIDADE> <SEGREDO_SITE>
// Cria contas novas a cada rodada (e-mails com carimbo de tempo), então pode rodar quantas vezes quiser.
const crypto = require("crypto");
const [URL_BASE, SERVER_KEY, HTTP_KEY, SEG_CIDADE, SEG_SITE] = process.argv.slice(2);
if (!SEG_SITE) { console.error("faltam argumentos"); process.exit(2); }

let falhas = 0, total = 0;
function conferir(nome, cond, extra) {
    total++;
    if (cond) console.log("  ok   " + nome);
    else { falhas++; console.log("  FALHA " + nome + (extra !== undefined ? "  -> " + JSON.stringify(extra) : "")); }
}

async function http(caminho, opcoes) {
    const r = await fetch(URL_BASE + caminho, opcoes);
    const t = await r.text();
    let j; try { j = JSON.parse(t); } catch (e) { j = { bruto: t }; }
    return { status: r.status, corpo: j };
}

async function criarConta(email, nome) {
    const r = await http("/v2/account/authenticate/email?create=true&username=" + nome, {
        method: "POST", headers: { Authorization: "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64"), "Content-Type": "application/json" },
        body: JSON.stringify({ email: email, password: "senha-de-teste-123" }),
    });
    if (!r.corpo.token) throw new Error("login falhou: " + JSON.stringify(r.corpo));
    return r.corpo.token;
}

/** RPC de jogador: devolve {ok, dados} ou {ok:false, erro}. */
async function rpc(token, id, pedido) {
    const r = await http("/v2/rpc/" + id + "?unwrap", { method: "POST", headers: { Authorization: "Bearer " + token }, body: JSON.stringify(pedido || {}) });
    return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, erro: r.corpo.message || r.corpo.error || JSON.stringify(r.corpo) };
}

/** RPC servidor-servidor (http_key, sem sessão). */
async function srv(id, pedido) {
    const r = await http("/v2/rpc/" + id + "?unwrap&http_key=" + encodeURIComponent(HTTP_KEY), { method: "POST", body: JSON.stringify(pedido || {}) });
    return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, erro: r.corpo.message || r.corpo.error || JSON.stringify(r.corpo) };
}

function idDoToken(token) { return JSON.parse(Buffer.from(token.split(".")[1], "base64url").toString()).uid; }

async function socket(token) {
    const ws = new WebSocket(URL_BASE.replace(/^http/, "ws") + "/ws?format=json&token=" + encodeURIComponent(token));
    const esperando = {};
    let cid = 0;
    ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.cid && esperando[m.cid]) { esperando[m.cid](m); delete esperando[m.cid]; } };
    await new Promise((ok, falha) => { ws.onopen = ok; ws.onerror = falha; });
    return {
        enviar(msg) { const c = String(++cid); msg.cid = c; ws.send(JSON.stringify(msg)); return new Promise(ok => { esperando[c] = ok; }); },
        fechar() { ws.close(); },
    };
}

(async function () {
    const t = Date.now();
    console.log("== contas");
    const A = await criarConta("adulto.a." + t + "@teste.pv", "a" + t);
    const B = await criarConta("adulto.b." + t + "@teste.pv", "b" + t);
    const C = await criarConta("crianca.c." + t + "@teste.pv", "c" + t);
    const D = await criarConta("crianca.d." + t + "@teste.pv", "d" + t);
    const idA = idDoToken(A), idB = idDoToken(B), idC = idDoToken(C);

    let r = await rpc(A, "conta_estado");
    conferir("conta nova tem 2000 Coins e 300 Rubis", r.ok && r.d.saldo.coins === 2000 && r.d.saldo.rubis === 300, r);
    conferir("conta nova tem os itens de graça", r.ok && r.d.itens.indexOf("pipa_branca") >= 0 && r.d.itens.indexOf("linha_50") >= 0, r.d && r.d.itens);
    conferir("conta nova tem pipa e carretel (equipamento inicial)", r.ok && r.d.equip.itens.length === 8 && r.d.equip.pipa === "eq1", r.d && r.d.equip);
    conferir("sem data de nascimento não entra na cidade", r.ok && r.d.bloqueio !== "", r.d && r.d.bloqueio);
    r = await rpc(A, "conta_estado");
    conferir("abrir de novo não dá saldo inicial outra vez", r.ok && r.d.saldo.coins === 2000, r.d && r.d.saldo);

    console.log("== idade");
    r = await rpc(A, "conta_nascimento", { nascimento: "1990-04-10" });
    conferir("adulto fica na faixa 18mais", r.ok && r.d.faixa === "18mais" && r.d.bloqueio === "", r);
    r = await rpc(A, "conta_nascimento", { nascimento: "2015-01-01" });
    conferir("data de nascimento não muda depois", !r.ok, r);
    await rpc(B, "conta_nascimento", { nascimento: "1985-12-31" });
    r = await rpc(C, "conta_nascimento", { nascimento: "2016-05-05" });
    conferir("criança de 10 anos fica na faixa 9a12, chat só frases", r.ok && r.d.faixa === "9a12" && r.d.chat === "frases", r);
    conferir("criança sem responsável não entra", r.ok && /respons/.test(r.d.bloqueio), r);
    r = await rpc(C, "cidade_entrar");
    conferir("cidade_entrar recusa criança sem responsável", !r.ok, r);
    r = await rpc(D, "conta_nascimento", { nascimento: "2022-01-01" });
    conferir("abaixo da idade mínima fica bloqueado", r.ok && /mínima/.test(r.d.bloqueio), r);

    console.log("== responsável");
    r = await rpc(C, "responsavel_codigo");
    conferir("criança gera código", r.ok && /^[A-Z2-9]{8}$/.test(r.d.codigo), r);
    const codigo = r.d.codigo;
    r = await rpc(D, "responsavel_aceitar", { codigo: codigo });
    conferir("menor não pode ser responsável", !r.ok, r);
    r = await rpc(A, "responsavel_aceitar", { codigo: codigo });
    conferir("adulto sem idade verificada pelo site não aceita o código", !r.ok, r);
    r = await srv("site_idade_verificada", { segredo: SEG_SITE, userId: idA, maiorDe18: true });
    conferir("site confirma que o adulto tem 18 anos", r.ok, r);
    r = await rpc(A, "responsavel_aceitar", { codigo: codigo });
    conferir("adulto verificado aceita o código", r.ok && r.d.menorId === idC, r);
    r = await rpc(B, "responsavel_aceitar", { codigo: codigo });
    conferir("código não serve duas vezes", !r.ok, r);
    r = await rpc(C, "conta_estado");
    conferir("criança com responsável pode entrar, Rubis bloqueados", r.ok && r.d.bloqueio === "" && r.d.gastarRubis === false, r.d);
    r = await rpc(C, "loja_comprar_equip", { tipo: "vela", nivel: 1, moeda: "rubis", pedidoId: "c-r1" });
    conferir("criança não gasta Rubis sem liberação", !r.ok, r);
    r = await rpc(B, "responsavel_controles", { menorId: idC, gastarRubis: true });
    conferir("quem não é responsável não muda controles", !r.ok, r);
    r = await rpc(A, "responsavel_controles", { menorId: idC, gastarRubis: true, chat: "desligado" });
    conferir("responsável libera Rubis e desliga o chat", r.ok && r.d.gastarRubis === true && r.d.chat === "desligado", r);
    r = await rpc(C, "loja_comprar_equip", { tipo: "vela", nivel: 1, moeda: "rubis", pedidoId: "c-r1" });
    conferir("depois de liberado, criança compra com Rubis", r.ok && r.d.comprado === true && r.d.saldo.rubis === 297, r);

    console.log("== loja");
    r = await rpc(A, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "a-1" });
    conferir("compra skin por 1000 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 1000 && r.d.itens.indexOf("pipa_verde") >= 0, r);
    r = await rpc(A, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "a-1" });
    conferir("mesmo pedido repetido não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1000, r);
    r = await rpc(A, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "a-2" });
    conferir("não compra item que já tem", !r.ok, r);
    r = await rpc(A, "loja_comprar", { item: "pipa_plastico_azul", moeda: "coins", pedidoId: "a-3" });
    conferir("sem saldo não compra", !r.ok && /insuficientes/.test(r.erro), r);
    r = await rpc(A, "loja_comprar", { item: "pipa_branca", moeda: "coins", pedidoId: "a-4" });
    conferir("item de graça não se compra", !r.ok, r);
    r = await rpc(A, "loja_comprar", { item: "nao_existe", moeda: "coins", pedidoId: "a-5" });
    conferir("item inexistente é recusado", !r.ok, r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_verde" });
    conferir("equipa a skin comprada", r.ok && r.d.visual.pipaModelo === "pipa_verde", r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_fogo" });
    conferir("não equipa skin que não tem", !r.ok, r);
    r = await rpc(A, "equipar", { bone: "pipa_verde" });
    conferir("não põe skin de pipa no lugar do boné", !r.ok, r);
    r = await rpc(A, "loja_comprar_equip", { tipo: "armacao", nivel: 3, moeda: "coins", pedidoId: "a-6" });
    conferir("compra armação nível 3 por 200 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 800 && r.d.peca.nivel === 3 && r.d.peca.origem === "loja_coins", r);
    r = await rpc(A, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "coins", pedidoId: "a-7" });
    conferir("nível 10 não se compra com Coins", !r.ok, r);
    r = await rpc(A, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "a-8" });
    conferir("vela nível 10 por 200 Rubis, protegida", r.ok && r.d.saldo.rubis === 100 && r.d.peca.protegido === true, r);
    r = await rpc(A, "rubi_para_coin", { rubis: 5, pedidoId: "a-9" });
    conferir("5 Rubis viram 100 Coins", r.ok && r.d.saldo.rubis === 95 && r.d.saldo.coins === 900, r);
    r = await rpc(A, "rubi_para_coin", { rubis: 5000, pedidoId: "a-10" });
    conferir("não converte mais Rubis do que tem", !r.ok, r);

    console.log("== baú");
    r = await rpc(A, "bau_ofertas", { categoria: "avancado" });
    const of = r.ok ? r.d.ofertas : [];
    const precoCerto = (o) => Math.floor((o.niveis.reduce((s, nv) => s + [0, 3, 5, 10, 15, 25, 40, 60, 90, 130, 200][nv], 0) * 85 + 99) / 100);
    conferir("baú avançado: 3 ofertas de 4 peças, níveis 5–7, no máximo 1 nível de diferença, preço −15% arredondado para cima",
        of.length === 3 && of.every(o => o.tipos.length === 4 && o.niveis.every(n => n >= 5 && n <= 7) && Math.max(...o.niveis) - Math.min(...o.niveis) <= 1 && o.precoRubis === precoCerto(o)), of);
    r = await rpc(A, "bau_ofertas", { categoria: "avancado" });
    conferir("pedir de novo no mesmo dia mostra as mesmas ofertas", r.ok && r.d.ofertas.map(o => o.tipos.join() + o.niveis.join() + o.precoRubis).join("|") === of.map(o => o.tipos.join() + o.niveis.join() + o.precoRubis).join("|"), r);
    await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idA, pagamentoId: "bauA" + t, pacote: "rubi_550" });
    const antesBau = (await rpc(A, "conta_estado")).d;
    r = await rpc(A, "bau_comprar", { categoria: "avancado", oferta: 1, pedidoId: "bau-1" });
    conferir("compra a oferta 2 pelo preço mostrado e recebe as peças exatas", r.ok && r.d.comprado && r.d.saldo.rubis === antesBau.saldo.rubis - of[1].precoRubis
        && r.d.pecas.map(x => x.tipo + x.nivel).join() === of[1].tipos.map((x, i) => x + of[1].niveis[i]).join(), r);
    r = await rpc(A, "bau_comprar", { categoria: "avancado", oferta: 1, pedidoId: "bau-1" });
    conferir("o mesmo pedido do baú não cobra duas vezes", r.ok && r.d.comprado === false, r);
    r = await rpc(A, "bau_comprar", { categoria: "avancado", oferta: 0, pedidoId: "bau-2" });
    conferir("depois de comprar, as ofertas do dia acabam", !r.ok, r);
    r = await rpc(A, "bau_ofertas", { categoria: "avancado" });
    conferir("comprar não sorteia outro baú no mesmo dia", r.ok && r.d.ofertas.length === 0, r);
    await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idA, pagamentoId: "bauA" + t });

    console.log("== história");
    r = await rpc(A, "historia_iniciar", { missao: "1.1" });
    conferir("não começa missão antes do Prólogo", !r.ok, r);
    await rpc(A, "historia_prologo");
    r = await rpc(A, "historia_iniciar", { missao: "1.2" });
    conferir("não pula missão", !r.ok, r);
    r = await rpc(A, "historia_iniciar", { missao: "1.1" });
    conferir("começa a 1.1", r.ok && r.d.campanha.missao === "1.1", r);
    r = await rpc(A, "historia_concluir", { missao: "1.1" });
    conferir("não conclui missão no começo", !r.ok, r);
    r = await rpc(A, "historia_marco", { missao: "1.1", tipo: "recompensa", id: "inventada" });
    conferir("recompensa que não existe no capítulo é recusada", !r.ok, r);
    r = await rpc(A, "historia_passo", { missao: "1.1", passo: 999 });
    conferir("passo além do fim é recusado", !r.ok, r);
    r = await rpc(A, "historia_passo", { missao: "1.1", passo: 3, escolhas: { "teste_escolha": "b" } });
    conferir("não dá para pular passo da missão", !r.ok, r);
    for (let i = 1; i <= 3; i++) {
        const pedido = { missao: "1.1", passo: i };
        if (i === 3) pedido.escolhas = { "teste_escolha": "b" };
        r = await rpc(A, "historia_passo", pedido);
        if (!r.ok) break;
    }
    conferir("checkpoint e escolha gravados", r.ok && r.d.campanha.passo === 3 && r.d.campanha.escolhas.teste_escolha === "b", r);
    r = await rpc(A, "historia_reiniciar");
    conferir("reiniciar volta a missão ao começo", r.ok && r.d.campanha.passo === 0 && r.d.campanha.missao === "1.1", r);
    // chega ao fim real: o número de passos de topo da 1.1 vem do próprio capítulo
    const cap01 = require("../build/dados/historia/cap01.json");
    const passos11 = cap01.missoes.filter(m => m.id === "1.1")[0].passos.length;
    r = await rpc(A, "historia_passo", { missao: "1.1", passo: passos11 });
    conferir("não pula para o fim da missão", !r.ok, r);
    for (let i = 1; i < passos11; i++) {
        r = await rpc(A, "historia_passo", { missao: "1.1", passo: i });
        if (!r.ok) break;
    }
    r = await rpc(A, "historia_concluir", { missao: "1.1" });
    conferir("não conclui um passo antes do fim", !r.ok, r);
    r = await rpc(A, "historia_passo", { missao: "1.1", passo: passos11 });
    r = await rpc(A, "historia_concluir", { missao: "1.1" });
    conferir("conclui a 1.1 no fim", r.ok && r.d.campanha.missoesConcluidas.indexOf("1.1") >= 0, r);
    r = await rpc(A, "historia_iniciar", { missao: "1.1" });
    conferir("missão feita não se refaz", !r.ok && /refazem/.test(r.erro), r);
    r = await rpc(A, "historia_iniciar", { missao: "1.2" });
    conferir("a próxima (1.2) libera", r.ok && r.d.campanha.missao === "1.2", r);

    console.log("== servidor da cidade");
    r = await srv("servidor_corte", { userId: idA, corteId: "x1", mundoAberto: true });
    conferir("rota de servidor recusa sem segredo", !r.ok, r);
    r = await rpc(A, "servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "x1", mundoAberto: true });
    conferir("jogador não chama rota de servidor nem com o segredo", !r.ok, r);
    let coins = (await rpc(A, "conta_estado")).d.saldo.coins, bonus = 0;
    for (let i = 1; i <= 10; i++) {
        r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "corte" + t + "-" + i, mundoAberto: true });
        bonus += r.ok ? r.d.bonus : 0;
    }
    let depois = (await rpc(A, "conta_estado")).d.saldo.coins;
    conferir("10 cortes = 100 Coins + 100 de bônus", depois - coins === 200 && bonus === 100, { antes: coins, depois: depois, bonus: bonus });
    r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "corte" + t + "-10", mundoAberto: true });
    conferir("o mesmo corte não paga duas vezes", r.ok && r.d.pago === false, r);
    r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idA, corteId: "corte" + t + "-11", mundoAberto: true });
    conferir("depois do 10º, corte paga o normal sem novo bônus", r.ok && r.d.pago && r.d.bonus === 0, r);
    r = await srv("servidor_corte", { segredo: SEG_CIDADE, userId: idB, corteId: "sala" + t, mundoAberto: false });
    conferir("corte em sala paga mas não conta para a diária", r.ok && r.d.pago && r.d.diarias.cortes === 0, r);

    console.log("== Dona Cida (Bíblia Parte 2: semana fixa)");
    // relógio de teste: uma segunda-feira no futuro (só existe no teste local, TESTE_RELOGIO=1)
    const hojeReal = Math.floor((Date.now() - 3 * 3600000) / 86400000);
    const SEG = hojeReal + ((7 - ((hojeReal + 3) % 7)) % 7) + 70;
    const relogio = async (dia) => (await srv("teste_relogio", { segredo: SEG_CIDADE, dia: dia })).ok;
    const G = await criarConta("cida.g." + t + "@teste.pv", "g" + t);
    const idG = idDoToken(G);
    const fazer = async (tarefa) => {
        await rpc(G, "cida_aceitar");
        await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: tarefa, etapa: "feita" });
        return await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: tarefa, etapa: "entregue" });
    };
    const TAREFAS = ["roupa", "gato", "recado", "cachorro", "bicicleta", "filho", "chave"];
    const PECAS = ["armacao", "vela", "cabresto", "rabiola", "reforcos", "linha", "carretel"];
    r = await srv("teste_relogio", { dia: SEG });
    conferir("relógio de teste exige o segredo da cidade", !r.ok, r);
    const relogioLigado = await relogio(SEG);
    if (!relogioLigado) {
        // servidor de verdade: TESTE_RELOGIO desligado (ninguém adianta o dia para ganhar prêmio)
        console.log("  (relógio de teste desligado neste servidor, como deve ser fora do teste local: semanas da Dona Cida puladas)");
    } else {
    conferir("relógio de teste numa segunda-feira", true);
    r = await rpc(G, "diarias_estado");
    conferir("segunda: tarefa é a roupa, prévia mostra armação nível 1", r.ok && r.d.cida.tarefa === "roupa" && r.d.cida.diaDaSemana === "segunda"
        && r.d.cida.previa.peca === "armacao" && r.d.cida.previa.nivel === 1, r);
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("não entrega sem aceitar", !r.ok, r);
    await rpc(G, "cida_aceitar");
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("não entrega antes de buscar a roupa", !r.ok, r);
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "gato", etapa: "feita" });
    conferir("segunda não aceita a tarefa de terça", !r.ok, r);
    await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "feita" });
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("entrega dá armação nível 1", r.ok && r.d.pago && r.d.recebidos.length === 1 && r.d.recebidos[0].tipo === "armacao" && r.d.recebidos[0].nivel === 1, r);
    r = await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idG, tarefa: "roupa", etapa: "entregue" });
    conferir("entrega repetida não dá de novo", r.ok && r.d.pago === false && r.d.recebidos.length === 0, r);
    r = await rpc(G, "cida_aceitar");
    conferir("só uma ajuda por dia", !r.ok, r);
    // semana 1 completa: terça a domingo
    let domingo = null;
    for (let k = 1; k < 7; k++) { await relogio(SEG + k); r = await fazer(TAREFAS[k]); if (k === 6) domingo = r; else if (!(r.ok && r.d.recebidos[0].tipo === PECAS[k])) conferir("dia " + k + " entrega " + PECAS[k], false, r); }
    conferir("domingo da semana completa: carretel nível 1 + pipa extra nível 1, tudo junto",
        domingo && domingo.ok && domingo.d.pipaSemanal === true && domingo.d.recebidos.length === 2 && domingo.d.recebidos[0].tipo === "carretel"
        && domingo.d.recebidos[1].tipo === "pipa" && domingo.d.recebidos[1].nivel === 1, domingo);
    await relogio(SEG + 7);
    r = await rpc(G, "diarias_estado");
    conferir("semana 2: estágio subiu, prévia nível 2", r.ok && r.d.cida.estagio === 2 && r.d.cida.previa.nivel === 2 && r.d.cida.tarefa === "roupa", r);
    // semana 2: aceita segunda e não entrega; terça a tarefa expirou
    await rpc(G, "cida_aceitar");
    await relogio(SEG + 8);
    r = await rpc(G, "diarias_estado");
    conferir("tarefa não feita expira à meia-noite; terça é o gato", r.ok && r.d.tarefaAnteriorExpirou === true && r.d.cida.tarefa === "gato" && r.d.cida.aceita === false, r);
    for (let k = 1; k < 6; k++) { await relogio(SEG + 7 + k); await fazer(TAREFAS[k]); }
    await relogio(SEG + 13);
    r = await fazer("chave");
    conferir("domingo com segunda perdida: só o carretel nível 2, sem pipa", r.ok && r.d.pipaSemanal === false && r.d.recebidos.length === 1
        && r.d.recebidos[0].tipo === "carretel" && r.d.recebidos[0].nivel === 2, r);
    await relogio(SEG + 14);
    r = await rpc(G, "diarias_estado");
    conferir("sem a pipa semanal o estágio não sobe (continua 2)", r.ok && r.d.cida.estagio === 2 && r.d.cida.previa.nivel === 2, r);
    // semana 3 completa, mas a bag já tem a pipa extra da semana 1: domingo sem espaço
    for (let k = 0; k < 6; k++) { await relogio(SEG + 14 + k); await fazer(TAREFAS[k]); }
    await relogio(SEG + 20);
    r = await fazer("chave");
    conferir("sem espaço na bag: não entrega nada e a Dona Cida diz a fala aprovada", r.ok && r.d.pago === false && r.d.semEspaco === true
        && r.d.fala === "Libere espaço na bag e volte para pegar seu presente.", r);
    await relogio(SEG + 21);
    r = await rpc(G, "diarias_estado");
    conferir("presente não recebido some na virada e o estágio não sobe", r.ok && r.d.cida.estagio === 2 && r.d.cida.semana.every(x => !x.feita), r);
    const eqG = (await rpc(G, "conta_estado")).d.equip.itens;
    conferir("as peças recebidas ficam: 19 avulsas + 6 da pipa semanal + 8 iniciais", eqG.length === 8 + 19 + 6, eqG.length);

    // bag e baú: G guarda a pipa extra no baú e passa a ter espaço
    const eqG2 = (await rpc(G, "conta_estado")).d.equip;
    r = await rpc(G, "equip_mover", { uid: eqG2.pipa, destino: "bau" });
    conferir("pipa equipada não vai para o baú", !r.ok, r);
    const extraG = eqG2.itens.filter(x => x.tipo === "pipa" && x.uid !== eqG2.pipa)[0];
    r = await rpc(G, "equip_mover", { uid: extraG.uid, destino: "bau" });
    conferir("pipa extra vai para o baú junto com as 5 peças montadas", r.ok && r.d.equip.itens.filter(x => x.uid === extraG.uid || x.dentro === extraG.uid).every(x => x.local === "bau"), r);
    r = await rpc(G, "equip_mover", { uid: eqG2.itens.filter(x => x.dentro === extraG.uid)[0].uid, destino: "bag" });
    conferir("peça montada não se move sozinha", !r.ok, r);

    // conta nova H: 5 semanas completas (estágios 1 a 5), guardando cada pipa no baú, e depois a fase sorteada
    const H = await criarConta("cida.h." + t + "@teste.pv", "h" + t);
    const idH = idDoToken(H);
    const fazerH = async (tarefa) => {
        await rpc(H, "cida_aceitar");
        await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idH, tarefa: tarefa, etapa: "feita" });
        return await srv("servidor_cida", { segredo: SEG_CIDADE, userId: idH, tarefa: tarefa, etapa: "entregue" });
    };
    const BASE = SEG + 70;
    let niveisCertos = true;
    for (let sem = 0; sem < 5; sem++) {
        for (let k = 0; k < 7; k++) {
            await relogio(BASE + sem * 7 + k);
            r = await fazerH(TAREFAS[k]);
            if (!(r.ok && r.d.pago && r.d.recebidos.every(x => x.nivel === sem + 1) && r.d.recebidos.length === (k === 6 ? 2 : 1))) { niveisCertos = false; console.log("   semana", sem + 1, "dia", k, JSON.stringify(r).slice(0, 200)); }
            if (k === 6 && r.ok && r.d.recebidos[1]) await rpc(H, "equip_mover", { uid: r.d.recebidos[1].uid, destino: "bau" });
        }
    }
    conferir("5 semanas completas: tudo no nível do estágio (1, 2, 3, 4 e 5)", niveisCertos);
    await relogio(BASE + 35);
    r = await rpc(H, "diarias_estado");
    const previa1 = r.ok ? r.d.cida.previa.nivel : -1;
    conferir("depois da pipa do estágio 5: fase sorteada, nível de 1 a 5", r.ok && r.d.cida.estagio === "sorteado" && previa1 >= 1 && previa1 <= 5, r);
    r = await rpc(H, "diarias_estado");
    conferir("a prévia sorteada não muda ao abrir de novo", r.ok && r.d.cida.previa.nivel === previa1, r);
    r = await fazerH("roupa");
    conferir("a peça entregue tem o nível da prévia", r.ok && r.d.recebidos[0].nivel === previa1, r);
    const vistos = {};
    for (let k = 1; k < 60; k++) { await relogio(BASE + 35 + 7 * k); const e = await rpc(H, "diarias_estado"); if (e.ok) vistos[e.d.cida.previa.nivel] = (vistos[e.d.cida.previa.nivel] || 0) + 1; }
    conferir("o sorteio usa os 5 níveis e nunca passa do 5", Object.keys(vistos).sort().join() === "1,2,3,4,5", vistos);
    }

    console.log("== loja do site (Pix/cartão)");
    r = await srv("site_rubis_creditar", { segredo: SEG_CIDADE, userId: idB, pagamentoId: "pg" + t, pacote: "rubi_550" });
    conferir("segredo da cidade não credita Rubis", !r.ok, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg" + t, pacote: "rubi_550" });
    conferir("pagamento confirmado credita 550 Rubis", r.ok && r.d.creditado && r.d.saldo.rubis === 850, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg" + t, pacote: "rubi_550" });
    conferir("aviso repetido do pagamento não credita de novo", r.ok && r.d.creditado === false && r.d.saldo.rubis === 850, r);
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto" });
    await rpc(B, "loja_comprar_equip", { tipo: "armacao", nivel: 10, moeda: "rubis", pedidoId: "b-gasto2" });
    await rpc(B, "loja_comprar_equip", { tipo: "cabresto", nivel: 10, moeda: "rubis", pedidoId: "b-gasto3" });
    await rpc(B, "loja_comprar_equip", { tipo: "rabiola", nivel: 10, moeda: "rubis", pedidoId: "b-gasto4" });
    r = await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg" + t });
    conferir("estorno com Rubis gastos tira o que tem e guarda a dívida", r.ok && r.d.tirados === 50 && r.d.divida === 500, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg2" + t, pacote: "rubi_1200" });
    conferir("próxima compra paga a dívida primeiro (1200 - 500)", r.ok && r.d.abatido === 500 && r.d.saldo.rubis === 700, r);
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto5" });
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto6" });
    await rpc(B, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "b-gasto7" });
    r = await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg2" + t });
    conferir("estorno devolve também a dívida que o pacote já tinha pago", r.ok && r.d.tirados === 100 && r.d.divida === 1100, r);
    conferir("depois desse estorno a carteira fica sem Rubis", (await rpc(B, "conta_estado")).d.saldo.rubis === 0, r);
    r = await srv("site_rubis_estornar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg2" + t });
    conferir("estorno repetido não dobra a dívida", r.ok && r.d.estornado === false, r);
    r = await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idB, pagamentoId: "pg3" + t, pacote: "rubi_1200" });
    conferir("a compra seguinte paga a dívida devolvida (1200 - 1100)", r.ok && r.d.abatido === 1100 && r.d.saldo.rubis === 100, r);

    console.log("== Braip (Postback)");
    const braip = async (corpo, tipo) => {
        const r = await http("/v2/rpc/braip_postback?unwrap&conjunto=teste&http_key=" + encodeURIComponent(HTTP_KEY),
            { method: "POST", headers: { "Content-Type": tipo || "application/x-www-form-urlencoded" }, body: corpo });
        return r.status === 200 ? { ok: true, d: r.corpo } : { ok: false, status: r.status, erro: r.corpo.message || JSON.stringify(r.corpo) };
    };
    const form = (o) => Object.keys(o).map(k => encodeURIComponent(k) + "=" + encodeURIComponent(o[k])).join("&");
    const emailK = "braip.k." + t + "@teste.pv";
    const K = await criarConta(emailK, "k" + t);
    const idK = idDoToken(K);
    await rpc(K, "conta_nascimento", { nascimento: "1990-01-01" });
    const saldoK = async () => (await rpc(K, "conta_estado")).d.saldo.rubis;
    const rubisK0 = await saldoK();
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { chave: "", planos: {} } });
    conferir("configuração de teste zerada", r.ok, r);
    r = await braip(form({ basic_authentication: "x", trans_key: "v0" + t, trans_status: "Pagamento Aprovado", client_email: emailK, plan_key: "PL550" }));
    conferir("Braip sem configuração: guarda o aviso e não credita", r.ok && /não configurada/.test(r.d.resultado) && (await saldoK()) === rubisK0, r);
    r = await srv("site_braip_config", { segredo: SEG_CIDADE, conjunto: "teste", config: { chave: "chave-braip-teste-123" } });
    conferir("segredo da cidade não configura a Braip", !r.ok, r);
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { planos: { PL550: "rubi_999" } } });
    conferir("plano apontando para pacote que não existe é recusado", !r.ok, r);
    r = await srv("site_braip_config", { segredo: SEG_SITE, conjunto: "teste", config: { chave: "chave-braip-teste-123", planos: { PL550: "rubi_550", PL100: "rubi_100" } } });
    conferir("configura a Braip (a chave não volta na resposta)", r.ok && r.d.config.chave.indexOf("chave-braip") < 0 && r.d.config.planos.PL550 === "rubi_550", r);
    r = await braip(form({ basic_authentication: "errada", trans_key: "v1" + t, trans_status: "Pagamento Aprovado", client_email: emailK, plan_key: "PL550" }));
    conferir("aviso com chave errada é recusado", !r.ok && r.status !== 200, r);
    const aprovada = { basic_authentication: "chave-braip-teste-123", trans_key: "v1" + t, trans_status: "Pagamento Aprovado", client_email: emailK.toUpperCase(), plan_key: "PL550", client_cpf: "12345678900" };
    r = await braip(form(aprovada));
    conferir("venda aprovada credita 550 Rubis pelo e-mail da conta", r.ok && r.d.resultado === "creditado" && (await saldoK()) === rubisK0 + 550, r);
    r = await braip(form(aprovada));
    conferir("aviso repetido da mesma venda não credita de novo", r.ok && /repetido/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 550, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v2" + t, trans_status: "Aguardando Pagamento", client_email: emailK, plan_key: "PL100" }));
    conferir("venda aguardando pagamento não credita", r.ok && /ignorado/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 550, r);
    r = await braip(JSON.stringify({ basic_authentication: "chave-braip-teste-123", trans_key: "v3" + t, trans_status: "Pagamento Aprovado", plan_key: "PL100", src: idK, client: { email: "outro@teste.pv" } }), "application/json");
    conferir("aviso em JSON com o código do jogador (src) credita a conta do código", r.ok && r.d.resultado === "creditado" && (await saldoK()) === rubisK0 + 650, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v4" + t, trans_status: "Pagamento Aprovado", client_email: "ninguem." + t + "@teste.pv", plan_key: "PL100" }));
    conferir("comprador sem conta: fica pendente, nada creditado", r.ok && /pendente/.test(r.d.resultado), r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v5" + t, trans_status: "Pagamento Aprovado", client_email: emailK, plan_key: "OUTRO" }));
    conferir("plano sem pacote: fica pendente", r.ok && /pendente/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 650, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v1" + t, trans_status: "Chargeback", client_email: emailK, plan_key: "PL550" }));
    conferir("chargeback desfaz a venda de 550", r.ok && r.d.resultado === "estornado" && (await saldoK()) === rubisK0 + 100, r);
    r = await braip(form({ basic_authentication: "chave-braip-teste-123", trans_key: "v9" + t, trans_status: "Estornada", client_email: emailK, plan_key: "PL550" }));
    conferir("estorno de venda que nunca foi creditada não mexe no saldo", r.ok && /ignorado/.test(r.d.resultado) && (await saldoK()) === rubisK0 + 100, r);
    r = await srv("site_braip_avisos", { segredo: SEG_SITE, conjunto: "teste" });
    const ult = r.ok ? r.d.avisos.filter(a => a.aviso && a.aviso.trans_key === "v1" + t) : [];
    conferir("avisos guardados sem a chave e sem o CPF", ult.length >= 3 && ult.every(a => a.aviso.basic_authentication === "(chave)") && ult.filter(a => "client_cpf" in a.aviso).length >= 2 && ult.filter(a => "client_cpf" in a.aviso).every(a => a.aviso.client_cpf === "(oculto)"), r.ok ? ult[0] : r);
    r = await rpc(K, "braip_postback", {});
    conferir("jogador não consegue chamar a rota da Braip", !r.ok, r);

    console.log("== lojas de rodas e manobras (Reelo Bikes, Reelo Skate, manobras de pipa, recuperar bike)");
    // L: adulto que passa por todas as regras; N: criança com responsável; M: gasta o saldo inicial só nestas lojas
    const L = await criarConta("lojas.l." + t + "@teste.pv", "l" + t);
    const idL = idDoToken(L);
    await rpc(L, "conta_nascimento", { nascimento: "1990-02-02" });
    const est = async (tok) => (await rpc(tok, "lojas_estado")).d;
    const compra = (tok, loja, manobra, pedidoId) => rpc(tok, "manobra_comprar", { loja: loja, manobra: manobra, pedidoId: pedidoId });
    r = await rpc(L, "lojas_estado");
    conferir("lojas novas: só as gratuitas, já na vaga 1 (wheelie, manual, desbicar)", r.ok
        && r.d.lojas.bike.colecao.join() === "wheelie" && r.d.lojas.bike.equipadas.join() === "wheelie,,,"
        && r.d.lojas.skate.equipadas.join() === "manual,,," && r.d.lojas.pipa.equipadas.join() === "desbicar,,,"
        && r.d.lojas.bike.pecas.join() === "0,0,0,0,0,0,0" && r.d.lojas.skate.pecas.join() === "0,0,0,0,0" && r.d.lojas.skate.estampa === -1 && r.d.taxaRecuperarBike === 30, r);
    r = await rpc(L, "conta_estado");
    conferir("conta_estado traz as lojas", r.ok && r.d.lojas && r.d.lojas.bike && r.d.lojas.skate && r.d.lojas.pipa && r.d.taxaRecuperarBike === 30, r.d && r.d.lojas);

    console.log("   bike: manobras");
    r = await compra(L, "bike", "hop_360", "l-b0");
    conferir("bike: avançada bloqueada antes das 9 básicas", !r.ok && /9 básicas \(0\/9\)/.test(r.erro), r);
    r = await compra(L, "bike", "double_barspin", "l-b0b");
    conferir("bike: lendária bloqueada antes das 9 básicas", !r.ok && /9 básicas/.test(r.erro), r);
    r = await compra(L, "bike", "manual", "l-b1");
    conferir("bike: básica custa 300 Coins e vai para a vaga 2", r.ok && r.d.comprado && r.d.preco === 300 && r.d.saldo.coins === 1700 && r.d.vaga === 1 && r.d.estado.equipadas[1] === "manual", r);
    r = await compra(L, "bike", "manual", "l-b1");
    conferir("bike: mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.repetido === true && r.d.saldo.coins === 1700, r);
    r = await compra(L, "bike", "manual", "l-b2");
    conferir("bike: não compra manobra que já tem", !r.ok && /coleção/.test(r.erro), r);
    r = await compra(L, "bike", "wheelie", "l-b3");
    conferir("bike: empinar (gratuita) não se compra", !r.ok, r);
    r = await compra(L, "bike", "nao_existe", "l-b3b");
    conferir("bike: manobra inexistente é recusada", !r.ok, r);
    r = await compra(L, "bike", "peg_wheelie", "l-b4");
    conferir("bike: manobra de pegs sem pegs fica só na coleção", r.ok && r.d.comprado && r.d.saldo.coins === 1400 && r.d.vaga === -1
        && r.d.estado.colecao.indexOf("peg_wheelie") >= 0 && r.d.estado.equipadas.indexOf("peg_wheelie") < 0, r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "peg_wheelie", vaga: 2 });
    conferir("bike: não equipa manobra de pegs sem pegs", !r.ok && /pegs/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idL, id: "lojasL1" + t, motivo: "teste lojas", coins: 5000 });
    let okTodas = true;
    for (const [i, m] of ["fakie", "track_stand", "endo", "hop_180", "half_cab", "one_hander", "one_footer"].entries()) {
        r = await compra(L, "bike", m, "l-b" + (5 + i));
        okTodas = okTodas && r.ok && r.d.comprado;
    }
    conferir("bike: as 9 básicas compradas (2100 Coins nas 7 últimas), vagas cheias na ordem", okTodas && r.d.saldo.coins === 4300 && r.d.estado.equipadas.join() === "wheelie,manual,fakie,track_stand", r);
    r = await compra(L, "bike", "hop_360", "l-b12");
    conferir("bike: com as 9 básicas, avançada libera por 600 Coins (vagas cheias: fica na coleção)", r.ok && r.d.comprado && r.d.preco === 600 && r.d.moeda === "coins" && r.d.saldo.coins === 3700 && r.d.vaga === -1, r);
    r = await compra(L, "bike", "double_barspin", "l-b13");
    conferir("bike: 1ª lendária custa 100 Rubis", r.ok && r.d.comprado && r.d.preco === 100 && r.d.moeda === "rubis" && r.d.saldo.rubis === 200 && r.d.saldo.coins === 3700 && r.d.estado.lendariasCompradas === 1, r);
    r = await compra(L, "bike", "truckdriver", "l-b14");
    conferir("bike: 2ª lendária custa 120 Rubis (+20 por lendária)", r.ok && r.d.comprado && r.d.preco === 120 && r.d.saldo.rubis === 80 && r.d.estado.lendariasCompradas === 2, r);
    r = await compra(L, "bike", "backflip", "l-b15");
    conferir("bike: 3ª lendária (140) sem Rubis suficientes é recusada", !r.ok && /Rubis insuficientes: faltam 60/.test(r.erro), r);
    r = await est(L);
    conferir("bike: recusa não muda nada (80 Rubis, 2 lendárias, sem backflip)", r.saldo.rubis === 80 && r.lojas.bike.lendariasCompradas === 2 && r.lojas.bike.colecao.indexOf("backflip") < 0, r);

    console.log("   bike: peças");
    const peca = (tok, loja, p, nivel, pedidoId, extra) => rpc(tok, "rodas_peca_comprar", Object.assign({ loja: loja, peca: p, nivel: nivel, pedidoId: pedidoId }, extra || {}));
    r = await peca(L, "bike", "rodas", 1, "l-p1");
    conferir("bike: peça nível 1 por 300 Coins", r.ok && r.d.comprado && r.d.preco === 300 && r.d.saldo.coins === 3400 && r.d.estado.pecas[0] === 1, r);
    r = await peca(L, "bike", "rodas", 1, "l-p1");
    conferir("bike: peça com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 3400, r);
    r = await peca(L, "bike", "rodas", 1, "l-p2");
    conferir("bike: não compra a peça que já está instalada", !r.ok && /instalada/.test(r.erro), r);
    r = await peca(L, "bike", "rodas", 3, "l-p3");
    conferir("bike: peça nível 3 sai em Rubis (100) e é recusada com 80", !r.ok && /Rubis insuficientes: faltam 20/.test(r.erro), r);
    await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idL, pagamentoId: "lojasL" + t, pacote: "rubi_550" });
    r = await peca(L, "bike", "rodas", 3, "l-p4");
    conferir("bike: peça nível 3 por 100 Rubis (Coins não mudam)", r.ok && r.d.comprado && r.d.moeda === "rubis" && r.d.saldo.rubis === 530 && r.d.saldo.coins === 3400 && r.d.estado.pecas[0] === 3, r);
    r = await peca(L, "bike", "rodas", 2, "l-p5");
    conferir("bike: não volta para uma peça pior", !r.ok && /melhor/.test(r.erro), r);
    r = await peca(L, "bike", "coroa", 2, "l-p6");
    conferir("bike: pode pular direto para o nível 2 (600 Coins)", r.ok && r.d.comprado && r.d.saldo.coins === 2800 && r.d.estado.pecas[1] === 2, r);
    r = await peca(L, "bike", "turbo", 1, "l-p6b");
    conferir("bike: peça inexistente é recusada", !r.ok, r);
    r = await peca(L, "bike", "pegs", 1, "l-p7", { equipar: { manobra: "peg_wheelie", vaga: 0 } });
    conferir("bike: 'Pegs e equipar' instala os pegs (300) e já põe a manobra na vaga pedida", r.ok && r.d.comprado && r.d.saldo.coins === 2500
        && r.d.estado.pecas[6] === 1 && r.d.estado.equipadas[0] === "peg_wheelie", r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "wheelie", vaga: 3 });
    conferir("bike: equipar troca a manobra da vaga (grátis)", r.ok && r.d.estado.equipadas.join() === "peg_wheelie,manual,fakie,wheelie", r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "manual", vaga: 0 });
    conferir("bike: equipar o que já está noutra vaga muda de vaga", r.ok && r.d.estado.equipadas.join() === "manual,,fakie,wheelie", r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "manual", vaga: 4 });
    conferir("bike: vaga 5 não existe", !r.ok, r);
    r = await rpc(L, "manobra_equipar", { loja: "bike", manobra: "backflip", vaga: 1 });
    conferir("bike: não equipa manobra que não tem", !r.ok && /Compre/.test(r.erro), r);
    r = await rpc(L, "manobra_desequipar", { loja: "bike", manobra: "fakie" });
    conferir("bike: tirar da vaga (continua na coleção)", r.ok && r.d.estado.equipadas[2] === "" && r.d.estado.colecao.indexOf("fakie") >= 0, r);
    r = await rpc(L, "manobra_desequipar", { loja: "bike", manobra: "fakie" });
    conferir("bike: tirar o que não está equipado é recusado", !r.ok, r);

    console.log("   bike: visual e recuperar");
    const visual = (tok, loja, tipo, valor, pedidoId) => rpc(tok, "rodas_visual", { loja: loja, tipo: tipo, valor: valor, pedidoId: pedidoId });
    r = await visual(L, "bike", "quadro", "vermelho", "l-v1");
    conferir("bike: pintar o quadro custa 50 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 2450 && r.d.estado.corQuadro === "vermelho", r);
    r = await visual(L, "bike", "quadro", "vermelho", "l-v1");
    conferir("bike: visual com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 2450, r);
    r = await visual(L, "bike", "quadro", "vermelho", "l-v2");
    conferir("bike: confirmar a cor que já está não cobra", !r.ok && /assim/.test(r.erro), r);
    r = await visual(L, "bike", "quadro", "rosa", "l-v2b");
    conferir("bike: cor que a loja não tem é recusada", !r.ok, r);
    r = await visual(L, "bike", "quadro", "azul", "l-v3");
    r = await visual(L, "bike", "quadro", "vermelho", "l-v4");
    conferir("bike: voltar a uma cor de antes paga de novo (2 × 50)", r.ok && r.d.comprado && r.d.saldo.coins === 2350 && r.d.estado.corQuadro === "vermelho", r);
    r = await visual(L, "bike", "manoplas", "cromado", "l-v5");
    conferir("bike: manoplas usam as cores do quadro (50)", r.ok && r.d.saldo.coins === 2300 && r.d.estado.corManoplas === "cromado", r);
    r = await visual(L, "bike", "pneu", "cromado", "l-v6");
    conferir("bike: pneu não tem a cor cromado", !r.ok, r);
    r = await rpc(L, "bike_recuperar", { pedidoId: "l-r1" });
    conferir("recuperar a bike custa 30 Coins", r.ok && r.d.pago === true && r.d.taxa === 30 && r.d.saldo.coins === 2270, r);
    r = await rpc(L, "bike_recuperar", { pedidoId: "l-r1" });
    conferir("recuperar com o mesmo pedidoId não cobra de novo", r.ok && r.d.pago === false && r.d.repetido === true && r.d.saldo.coins === 2270, r);

    console.log("   skate");
    r = await compra(L, "skate", "shove_360", "l-s0");
    conferir("skate: avançada bloqueada antes das 10 básicas", !r.ok && /10 básicas \(0\/10\)/.test(r.erro), r);
    r = await compra(L, "skate", "tre_flip", "l-s0b");
    conferir("skate: lendária bloqueada antes das 10 básicas", !r.ok, r);
    r = await compra(L, "skate", "nollie", "l-s0c");
    conferir("skate: básica por 300 Coins", r.ok && r.d.comprado && r.d.preco === 300 && r.d.saldo.coins === 1970 && r.d.estado.equipadas[1] === "nollie", r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idL, id: "lojasL2" + t, motivo: "teste lojas", coins: 5000 });
    okTodas = true;
    for (const [i, m] of ["nose_manual", "fakie", "pop_shove_it", "fs_180", "bs_180", "kickflip", "heelflip", "grind_50_50"].entries()) {
        r = await compra(L, "skate", m, "l-s" + (1 + i));
        okTodas = okTodas && r.ok && r.d.comprado;
    }
    conferir("skate: 9 básicas não liberam as avançadas", okTodas && r.d.saldo.coins === 4570 && !(await compra(L, "skate", "shove_360", "l-s9x")).ok, r);
    r = await compra(L, "skate", "boardslide", "l-s10");
    r = await compra(L, "skate", "tre_flip", "l-s11");
    conferir("skate: com as 10 básicas, 1ª lendária por 100 Rubis (contagem separada da bike)", r.ok && r.d.comprado && r.d.preco === 100 && r.d.saldo.rubis === 430 && r.d.saldo.coins === 4270, r);
    r = await compra(L, "skate", "laser_flip", "l-s12");
    conferir("skate: 2ª lendária por 120 Rubis", r.ok && r.d.comprado && r.d.preco === 120 && r.d.saldo.rubis === 310, r);
    r = await compra(L, "skate", "shove_360", "l-s13");
    conferir("skate: avançada por 600 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 3670, r);
    r = await peca(L, "skate", "shape", 2, "l-sp1");
    conferir("skate: shape nível 2 por 600 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 3070 && r.d.estado.pecas[0] === 2, r);
    r = await peca(L, "skate", "shape", 3, "l-sp2");
    conferir("skate: shape nível 3 por 100 Rubis", r.ok && r.d.comprado && r.d.moeda === "rubis" && r.d.saldo.rubis === 210 && r.d.estado.pecas[0] === 3, r);
    r = await peca(L, "skate", "pegs", 1, "l-sp3");
    conferir("skate: não tem pegs", !r.ok, r);
    r = await visual(L, "skate", "estampa", "3", "l-sv1");
    conferir("skate: estampa por 100 Coins (gravada como número)", r.ok && r.d.comprado && r.d.saldo.coins === 2970 && r.d.estado.estampa === 3, r);
    r = await visual(L, "skate", "estampa", 3, "l-sv2");
    conferir("skate: a mesma estampa não cobra", !r.ok && /assim/.test(r.erro), r);
    r = await visual(L, "skate", "estampa", "11", "l-sv3");
    conferir("skate: só há 11 estampas (0 a 10)", !r.ok, r);
    r = await visual(L, "skate", "trucks", "roxo", "l-sv4");
    const r2 = await visual(L, "skate", "lixa", "rosa", "l-sv5");
    const r3 = await visual(L, "skate", "rodas", "bege", "l-sv6");
    conferir("skate: trucks, lixa e rodas por 50 Coins cada", r.ok && r2.ok && r3.ok && r3.d.saldo.coins === 2820
        && r3.d.estado.corTrucks === "roxo" && r3.d.estado.corLixa === "rosa" && r3.d.estado.corRodas === "bege", [r, r2, r3]);

    console.log("   manobras de pipa");
    r = await compra(L, "pipa", "cabecada", "l-pp0");
    conferir("pipa: avançada bloqueada antes das 5 básicas", !r.ok && /5 básicas \(0\/5\)/.test(r.erro), r);
    okTodas = true;
    for (const [i, m] of ["retao", "tenteio", "manda_linha", "dar_tapa", "bracada"].entries()) {
        r = await compra(L, "pipa", m, "l-pp" + (1 + i));
        okTodas = okTodas && r.ok && r.d.comprado && r.d.preco === 300;
    }
    conferir("pipa: 5 básicas por 300 Coins, vagas na ordem", okTodas && r.d.saldo.coins === 1320 && r.d.estado.equipadas.join() === "desbicar,retao,tenteio,manda_linha", r);
    r = await compra(L, "pipa", "cabecada", "l-pp6");
    conferir("pipa: avançada por 600 Coins depois das básicas", r.ok && r.d.comprado && r.d.saldo.coins === 720, r);
    r = await compra(L, "pipa", "oito", "l-pp7");
    conferir("pipa: 1ª lendária por 100 Rubis", r.ok && r.d.comprado && r.d.preco === 100 && r.d.saldo.rubis === 110, r);
    r = await compra(L, "pipa", "cabecada_dupla", "l-pp8");
    conferir("pipa: 2ª lendária custa 120 e é recusada com 110 Rubis", !r.ok && /faltam 10/.test(r.erro), r);
    r = await rpc(L, "manobra_equipar", { loja: "pipa", manobra: "oito", vaga: 0 });
    conferir("pipa: equipar troca o Desbicar pela Oito", r.ok && r.d.estado.equipadas[0] === "oito" && r.d.estado.colecao.indexOf("desbicar") >= 0, r);
    r = await peca(L, "pipa", "vela", 1, "l-pp9");
    conferir("pipa: a loja de manobras de pipa não vende peças por esta rota", !r.ok, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idL, id: "lojasL3" + t, motivo: "teste lojas", coins: 2000 });
    const antesCorrida = await est(L);
    const corrida = await Promise.all([compra(L, "pipa", "finta", "l-c1"), compra(L, "pipa", "rasante", "l-c2")]);
    const depoisCorrida = await est(L);
    const nCompradas = ["finta", "rasante"].filter(m => depoisCorrida.lojas.pipa.colecao.indexOf(m) >= 0).length;
    conferir("pipa: duas compras ao mesmo tempo não se perdem (cobrado = manobras que entraram)",
        nCompradas >= 1 && nCompradas === corrida.filter(x => x.ok && x.d.comprado).length && depoisCorrida.saldo.coins === antesCorrida.saldo.coins - 600 * nCompradas,
        { corrida: corrida, antes: antesCorrida.saldo, depois: depoisCorrida.saldo, nCompradas: nCompradas });

    console.log("   responsável e Rubis");
    const N = await criarConta("lojas.n." + t + "@teste.pv", "n" + t);
    const idN = idDoToken(N);
    await rpc(N, "conta_nascimento", { nascimento: "2016-03-03" });
    const codN = (await rpc(N, "responsavel_codigo")).d.codigo;
    await rpc(A, "responsavel_aceitar", { codigo: codN });
    okTodas = true;
    for (const [i, m] of ["retao", "tenteio", "manda_linha", "dar_tapa", "bracada"].entries()) {
        r = await compra(N, "pipa", m, "n-" + i);
        okTodas = okTodas && r.ok && r.d.comprado;
    }
    conferir("criança compra manobras com Coins", okTodas && r.d.saldo.coins === 500, r);
    r = await compra(N, "pipa", "oito", "n-5");
    conferir("criança sem liberação não compra lendária (Rubis)", !r.ok && /respons/.test(r.erro), r);
    r = await peca(N, "bike", "rodas", 3, "n-6");
    conferir("criança sem liberação não compra peça nível 3 (Rubis)", !r.ok && /respons/.test(r.erro), r);
    r = await peca(N, "bike", "rodas", 1, "n-7");
    conferir("criança compra peça nível 1 (Coins)", r.ok && r.d.comprado && r.d.saldo.coins === 200, r);
    await rpc(A, "responsavel_controles", { menorId: idN, gastarRubis: true });
    r = await compra(N, "pipa", "oito", "n-8");
    conferir("depois do responsável liberar, a criança compra a lendária", r.ok && r.d.comprado && r.d.saldo.rubis === 200, r);

    console.log("   saldo inicial gasto nestas lojas");
    const M = await criarConta("lojas.m." + t + "@teste.pv", "m" + t);
    const idM = idDoToken(M);
    await rpc(M, "conta_nascimento", { nascimento: "1991-09-09" });
    await compra(M, "bike", "manual", "m-1");
    await compra(M, "bike", "peg_wheelie", "m-2");
    r = await peca(M, "bike", "pegs", 1, "m-3");
    conferir("1º par de pegs leva as manobras de pegs da coleção para a vaga livre", r.ok && r.d.comprado && r.d.foramParaAsVagas.join() === "peg_wheelie"
        && r.d.estado.equipadas.join() === "wheelie,manual,peg_wheelie,", r);
    await compra(M, "bike", "fakie", "m-4"); await compra(M, "bike", "track_stand", "m-5"); await compra(M, "bike", "endo", "m-6");
    await visual(M, "bike", "quadro", "verde", "m-7"); await visual(M, "bike", "pneu", "branco", "m-8");
    await visual(M, "bike", "guidao", "preto", "m-9"); r = await visual(M, "bike", "selim", "preto", "m-10");
    conferir("M gastou os 2000 Coins iniciais na bicicletaria", r.ok && r.d.saldo.coins === 0, r);
    r = await rpc(M, "bike_recuperar", { pedidoId: "m-11" });
    conferir("recuperar a bike sem Coins é recusado", !r.ok && /insuficientes/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idM, id: "lojasM" + t, motivo: "teste lojas", coins: 1000 });
    r = await rpc(M, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "m-12" });
    conferir("M compra skin com Coins ganhas jogando", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(M, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });
    if (!r.ok && /libera com/.test(r.erro)) {
        conferir("conta nova ainda não troca (" + r.erro + ")", true);
    } else {
        conferir("o saldo inicial gasto nas lojas foi descontado: a skin comprada depois pode ser trocada", r.ok && r.d.troca.situacao === "aberta", r);
        if (r.ok) await rpc(M, "troca_fechar", { troca: r.d.troca.id });
    }

    console.log("== serviços da Reelo Pipas (skins, completar linha, recuperar, restaurar, vender)");
    // P: adulto com o equipamento inicial (eq1 = pipa montada com eq2..eq6, eq7 = carretel, eq8 = linha de 50 m)
    const P = await criarConta("servicos.p." + t + "@teste.pv", "p" + t);
    const idP = idDoToken(P);
    await rpc(P, "conta_nascimento", { nascimento: "1989-05-05" });
    const evento = (pedido) => srv("servidor_equip_evento", Object.assign({ segredo: SEG_CIDADE, userId: idP }, pedido));
    const itemDe = (eq, uid) => eq.itens.find(x => x.uid === uid);

    console.log("   skins");
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_sol", pedidoId: "p-k1" });
    conferir("skin básica por 1000 Coins: entra na coleção e já vai para a pipa equipada", r.ok && r.d.comprado && r.d.preco === 1000 && r.d.saldo.coins === 1000
        && r.d.equip.skins.indexOf("pipa_sol") >= 0 && r.d.aplicada === true && itemDe(r.d.equip, "eq1").skin === "pipa_sol" && itemDe(r.d.equip, "eq1").material === "Papel", r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_sol", pedidoId: "p-k1" });
    conferir("skin com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1000, r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_sol", pedidoId: "p-k2" });
    conferir("não compra skin que já tem", !r.ok && /já tem/.test(r.erro), r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_branca", pedidoId: "p-k2b" });
    conferir("aparência padrão (grátis) não se compra", !r.ok, r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_modelo_leao", pedidoId: "p-k2c" });
    conferir("pipa-modelo Delta Leão custa 3600 e é recusada com 1000", !r.ok && /faltam 2600/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idP, id: "servP1" + t, motivo: "teste serviços", coins: 5000 });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idP, id: "servP2" + t, motivo: "teste serviços", coins: 5000 });
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_tecido_azul", pedidoId: "p-k3" });
    conferir("pipa de tecido custa 2000 (2× a básica) e troca o material da vela", r.ok && r.d.comprado && r.d.preco === 2000 && r.d.saldo.coins === 9000 && itemDe(r.d.equip, "eq1").material === "Tecido", r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_modelo_leao", pedidoId: "p-k4" });
    conferir("pipa-modelo comprada pelo preço do catálogo do jogo (3600, tecido)", r.ok && r.d.comprado && r.d.preco === 3600 && r.d.saldo.coins === 5400 && itemDe(r.d.equip, "eq1").material === "Tecido", r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "" });
    conferir("tirar a skin volta à aparência padrão (papel)", r.ok && itemDe(r.d.equip, "eq1").skin === "" && itemDe(r.d.equip, "eq1").material === "Papel", r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "pipa_sol" });
    conferir("aplicar uma skin da coleção é grátis", r.ok && itemDe(r.d.equip, "eq1").skin === "pipa_sol" && (await est(P)).saldo.coins === 5400, r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "pipa_fogo" });
    conferir("não aplica skin que não tem", !r.ok, r);

    console.log("   completar linha");
    r = await rpc(P, "equip_completar_linha", { pedidoId: "p-l0" });
    conferir("linha cheia não se completa", !r.ok && /completa/.test(r.erro), r);
    r = await rpc(P, "servidor_equip_evento", { segredo: SEG_CIDADE, userId: idP, id: "x", evento: "desgaste_linha" });
    conferir("jogador não chama o evento de equipamento da cidade", !r.ok, r);
    r = await srv("servidor_equip_evento", { userId: idP, id: "pdes0" + t, evento: "desgaste_linha" });
    conferir("evento de equipamento sem o segredo da cidade é recusado", !r.ok, r);
    r = await evento({ id: "pdes1" + t, evento: "desgaste_linha" });
    conferir("fim de batalha: a linha equipada perde 10% (50 → 45 m)", r.ok && r.d.aplicado && itemDe(r.d.equip, "eq8").metros === 45, r);
    r = await evento({ id: "pdes1" + t, evento: "desgaste_linha" });
    conferir("o mesmo evento não se aplica duas vezes", r.ok && r.d.aplicado === false && itemDe(r.d.equip, "eq8").metros === 45, r);
    r = await rpc(P, "equip_completar_linha", { pedidoId: "p-l1" });
    conferir("completar linha nível 1: 40% da linha nova (20 Coins), volta aos 50 m", r.ok && r.d.completada && r.d.preco === 20 && r.d.moeda === "coins" && r.d.saldo.coins === 5380 && itemDe(r.d.equip, "eq8").metros === 50, r);
    r = await rpc(P, "equip_completar_linha", { pedidoId: "p-l1" });
    conferir("completar com o mesmo pedidoId não cobra de novo", r.ok && r.d.completada === false && r.d.saldo.coins === 5380, r);

    console.log("   recuperar pipa");
    r = await rpc(P, "equip_recuperar", { uid: "eq1", pedidoId: "p-r0" });
    conferir("não recupera pipa que não está na loja", !r.ok && /não está na loja/.test(r.erro), r);
    r = await evento({ id: "ploja1" + t, evento: "pipa_para_loja" });
    conferir("pipa não recolhida vai para a loja com as peças e sai do equipamento", r.ok && r.d.aplicado && r.d.equip.pipa === ""
        && itemDe(r.d.equip, "eq1").local === "loja" && itemDe(r.d.equip, "eq2").local === "loja", r);
    r = await rpc(P, "equip_recuperar", { uid: "eq1", pedidoId: "p-r1" });
    conferir("recuperar (maior nível 1–4) custa 250 e, sem pipa equipada, volta equipada", r.ok && r.d.recuperada && r.d.preco === 250 && r.d.saldo.coins === 5130
        && r.d.equip.pipa === "eq1" && itemDe(r.d.equip, "eq1").local === "bag" && itemDe(r.d.equip, "eq6").local === "bag", r);
    r = await rpc(P, "equip_recuperar", { uid: "eq1", pedidoId: "p-r1" });
    conferir("recuperar com o mesmo pedidoId não cobra de novo", r.ok && r.d.recuperada === false && r.d.saldo.coins === 5130, r);

    console.log("   poste e restaurar");
    r = await evento({ id: "pposte0" + t, evento: "pipa_no_poste" });
    conferir("pipa no poste precisa do pé do poste (x, y, z)", !r.ok, r);
    r = await evento({ id: "pposte1" + t, evento: "pipa_no_poste", x: 10.5, y: 0, z: -3 });
    conferir("pipa enroscada fica no poste e sai do equipamento", r.ok && r.d.aplicado && r.d.equip.pipa === "" && itemDe(r.d.equip, "eq1").local === "poste" && itemDe(r.d.equip, "eq1").posteX === 10.5, r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t0" });
    conferir("pipa ainda no poste (não rasgada) não se restaura", !r.ok && /rasgada/.test(r.erro), r);
    r = await evento({ id: "presg1" + t, evento: "resgatar_poste", uid: "eq1" });
    conferir("resgatada do poste: volta rasgada, para a bag, e equipada (estava sem pipa)", r.ok && r.d.aplicado && r.d.destino === "bag"
        && itemDe(r.d.equip, "eq1").rasgada === true && r.d.equip.pipa === "eq1", r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t1" });
    conferir("restaurar pipa nível 1: 60% de 50 = 30 Coins (acima do mínimo de 25)", r.ok && r.d.restaurada && r.d.preco === 30 && r.d.saldo.coins === 5100 && itemDe(r.d.equip, "eq1").rasgada === false, r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t1" });
    conferir("restaurar com o mesmo pedidoId não cobra de novo", r.ok && r.d.restaurada === false && r.d.saldo.coins === 5100, r);
    r = await rpc(P, "equip_restaurar", { uid: "eq1", pedidoId: "p-t2" });
    conferir("pipa já restaurada não se restaura de novo", !r.ok, r);

    console.log("   vender");
    r = await rpc(P, "loja_comprar_equip", { tipo: "armacao", nivel: 3, moeda: "coins", pedidoId: "p-e1" });
    const armacao = r.ok ? r.d.peca.uid : "";
    r = await rpc(P, "equip_vender", { uid: armacao, pedidoId: "p-v1" });
    conferir("vender armação nível 3: 35% de 200 = 70 Coins, e ela sai do equipamento", r.ok && r.d.vendido && r.d.valor === 70 && r.d.saldo.coins === 4970 && !itemDe(r.d.equip, armacao), r);
    r = await rpc(P, "equip_vender", { uid: armacao, pedidoId: "p-v1" });
    conferir("vender com o mesmo pedidoId não paga de novo", r.ok && r.d.vendido === false && r.d.saldo.coins === 4970, r);
    r = await rpc(P, "equip_vender", { uid: armacao, pedidoId: "p-v2" });
    conferir("item já vendido não se vende de novo", !r.ok, r);
    r = await rpc(P, "loja_comprar_equip", { tipo: "linha", nivel: 1, moeda: "coins", pedidoId: "p-e2" });
    r = await rpc(P, "equip_vender", { uid: r.d.peca.uid, pedidoId: "p-v3" });
    conferir("vender linha cheia nível 1: 35% de 50 arredondado para baixo = 17", r.ok && r.d.vendido && r.d.valor === 17, r);
    r = await rpc(P, "loja_comprar_equip", { tipo: "carretel", nivel: 2, moeda: "coins", pedidoId: "p-e3" });
    r = await rpc(P, "equip_vender", { uid: r.d.peca.uid, pedidoId: "p-v4" });
    conferir("vender carretel sem linha nível 2: 35 Coins", r.ok && r.d.vendido && r.d.valor === 35, r);
    r = await rpc(P, "equip_vender", { uid: "eq7", pedidoId: "p-v5" });
    conferir("não vende o carretel equipado", !r.ok && /equipamento/.test(r.erro), r);
    r = await rpc(P, "equip_vender", { uid: "eq2", pedidoId: "p-v6" });
    conferir("não vende peça montada numa pipa", !r.ok && /soltos/.test(r.erro), r);
    r = await rpc(P, "equip_vender", { uid: "eq1", pedidoId: "p-v7" });
    conferir("não vende pipa montada", !r.ok, r);
    r = await rpc(P, "loja_comprar_equip", { tipo: "vela", nivel: 10, moeda: "rubis", pedidoId: "p-e4" });
    r = await rpc(P, "equip_vender", { uid: r.d.peca.uid, pedidoId: "p-v8" });
    conferir("item nível 10 não se vende (sem valor de recompra)", !r.ok && /nível 10/.test(r.erro), r);

    console.log("   venda de item do saldo inicial");
    // Q: compra uma armação com o saldo inicial e vende; o valor volta para o saldo inicial (sem virar moeda "ganha")
    const Q = await criarConta("servicos.q." + t + "@teste.pv", "q" + t);
    const idQ = idDoToken(Q);
    await rpc(Q, "conta_nascimento", { nascimento: "1993-03-03" });
    r = await rpc(Q, "loja_comprar_equip", { tipo: "armacao", nivel: 1, moeda: "coins", pedidoId: "q-1" });
    r = await rpc(Q, "equip_vender", { uid: r.d.peca.uid, pedidoId: "q-2" });
    conferir("Q vende a armação comprada com o saldo inicial por 17", r.ok && r.d.vendido && r.d.valor === 17 && r.d.saldo.coins === 1967, r);
    for (const [i, m] of ["manual", "fakie", "track_stand", "endo", "hop_180", "half_cab"].entries()) await compra(Q, "bike", m, "q-b" + i);
    for (const [i, c] of ["quadro", "pneu", "guidao"].entries()) r = await visual(Q, "bike", c, "branco", "q-v" + i);
    conferir("Q gasta 1950 na bicicletaria (sobram os 17 da venda)", r.ok && r.d.saldo.coins === 17, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idQ, id: "servQ" + t, motivo: "teste serviços", coins: 983 });
    r = await rpc(Q, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "q-3" });
    conferir("Q compra skin de 1000 (17 do saldo inicial + 983 ganhas)", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(Q, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });
    if (!r.ok && /libera com/.test(r.erro)) conferir("conta nova ainda não troca (" + r.erro + ")", true);
    else conferir("o valor da venda continuou como saldo inicial: a skin não pode ser trocada", !r.ok && /saldo inicial/.test(r.erro), r);

    console.log("== bag: montar, desmontar, equipar pipa e carretel, instalar linha");
    // R: equipamento inicial (eq1 = pipa com eq2..eq6, eq7 = carretel, eq8 = linha); compra peças avulsas na loja
    const R = await criarConta("montar.r." + t + "@teste.pv", "r" + t);
    const idR = idDoToken(R);
    await rpc(R, "conta_nascimento", { nascimento: "1988-08-08" });
    let nPed = 0;
    const comprarPeca = async (tok, tipo, nivel, moeda) => { const x = await rpc(tok, "loja_comprar_equip", { tipo: tipo, nivel: nivel, moeda: moeda || "coins", pedidoId: "pc-" + (++nPed) }); return x.ok ? x.d.peca.uid : "falhou:" + x.erro; };
    const COMPS = ["armacao", "vela", "cabresto", "rabiola", "reforcos"];
    const a = []; for (const c of COMPS) a.push(await comprarPeca(R, c, 1));
    const v3 = await comprarPeca(R, "vela", 3);
    r = await rpc(R, "equip_montar", { pecas: a.slice(0, 4) });
    conferir("montar sem as cinco peças é recusado", !r.ok && /Para montar precisa/.test(r.erro), r);
    r = await rpc(R, "equip_montar", { pecas: [a[0], v3, a[2], a[3], a[4]] });
    conferir("peças com mais de um nível de diferença não combinam", !r.ok && /não combinam/.test(r.erro), r);
    r = await rpc(R, "equip_montar", { base: a[0] });
    const X = r.ok ? r.d.pipa.uid : "";
    conferir("'Montar pipa' escolhe a peça de nível mais perto (vela 1, não a 3) e monta a Pipa nível 1", r.ok && r.d.pipa.nivel === 1 && r.d.pipa.nome === "Pipa nível 1"
        && r.d.pipa.origem === "montada" && itemDe(r.d.equip, a[1]).dentro === X && itemDe(r.d.equip, v3).dentro === "", r);
    const b = []; for (const c of COMPS) b.push(await comprarPeca(R, c, 1));
    r = await rpc(R, "equip_montar", { pecas: b });
    conferir("a bag só leva uma pipa além da equipada (montar a terceira é recusado)", !r.ok && /só leva uma pipa/.test(r.erro), r);
    r = await rpc(R, "equip_desmontar", { uid: "eq1" });
    conferir("não desmonta a pipa equipada", !r.ok && /Equipe outra/.test(r.erro), r);
    r = await rpc(R, "equip_equipar_pipa", { uid: X });
    conferir("equipa a pipa montada", r.ok && r.d.equip.pipa === X, r);
    r = await srv("servidor_equip_evento", { segredo: SEG_CIDADE, userId: idR, id: "rloja1" + t, evento: "pipa_para_loja" });
    r = await rpc(R, "equip_desmontar", { uid: X });
    conferir("pipa na loja não se desmonta", !r.ok && /Recupere/.test(r.erro), r);
    r = await rpc(R, "equip_equipar_pipa", { uid: X });
    conferir("pipa na loja não se equipa", !r.ok && /bag/.test(r.erro), r);
    r = await rpc(R, "equip_equipar_pipa", { uid: "eq1" });
    r = await rpc(R, "equip_montar", { pecas: b });
    const Y = r.ok ? r.d.pipa.uid : "";
    conferir("com uma pipa na loja, a bag volta a ter lugar para a pipa extra", r.ok && r.d.pipa.nivel === 1, r);
    r = await rpc(R, "equip_recuperar", { uid: X, pedidoId: "r-rec1" });
    conferir("bag cheia (equipada + extra): recuperar a pipa da loja é recusado sem cobrar", !r.ok && /só leva uma pipa/.test(r.erro) && (await est(R)).saldo.coins === 2000 - 250 - 200 - 250, r);
    r = await rpc(R, "equip_desmontar", { uid: Y });
    conferir("desmontar devolve as cinco peças soltas e a pipa some", r.ok && !itemDe(r.d.equip, Y) && b.every(u => itemDe(r.d.equip, u).dentro === ""), r);
    r = await rpc(R, "equip_recuperar", { uid: X, pedidoId: "r-rec2" });
    conferir("com lugar na bag, recupera por 250 e não troca a pipa equipada", r.ok && r.d.recuperada && r.d.preco === 250 && r.d.equip.pipa === "eq1" && itemDe(r.d.equip, X).local === "bag", r);
    const c3 = await comprarPeca(R, "carretel", 3);
    r = await rpc(R, "equip_equipar_carretel", { uid: c3 });
    conferir("carretel nível 3 com pipa nível 1: conjunto incompatível", !r.ok && /incompatível/.test(r.erro), r);
    const c2 = await comprarPeca(R, "carretel", 2);
    r = await rpc(R, "equip_equipar_carretel", { uid: c2 });
    conferir("carretel nível 2 com pipa nível 1 equipa e o maior nível sobe para 2", r.ok && r.d.equip.carretel === c2 && r.d.equip.maiorNivel === 2, r);
    const l3 = await comprarPeca(R, "linha", 3);
    r = await rpc(R, "equip_instalar_linha", { linha: l3 });
    conferir("linha nível 3 (80 m) não cabe no carretel nível 2 (60 m)", !r.ok && /não cabe/.test(r.erro), r);
    const l2 = await comprarPeca(R, "linha", 2);
    r = await rpc(R, "equip_instalar_linha", { linha: l2 });
    conferir("instala a linha nível 2 no carretel equipado", r.ok && itemDe(r.d.equip, l2).dentro === c2, r);
    r = await rpc(R, "equip_instalar_linha", { linha: "eq8" });
    conferir("instalar outra linha: a anterior volta solta para a bag (e a nova sai do carretel antigo)", r.ok && itemDe(r.d.equip, "eq8").dentro === c2 && itemDe(r.d.equip, l2).dentro === "", r);
    r = await rpc(R, "equip_instalar_linha", { linha: l2, carretel: c3 });
    conferir("instala linha num carretel que não está equipado (nível 3, sem conferir o conjunto)", r.ok && itemDe(r.d.equip, l2).dentro === c3 && r.d.equip.carretel === c2, r);

    console.log("   subindo de nível: recuperar 350/500 e linha nível 10");
    // S: sem pipa (foi para a loja), sobe um nível por vez só com carretéis até o 10
    const S = await criarConta("montar.s." + t + "@teste.pv", "s" + t);
    const idS = idDoToken(S);
    await rpc(S, "conta_nascimento", { nascimento: "1987-07-07" });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idS, id: "montS1" + t, motivo: "teste montar", coins: 5000 });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idS, id: "montS2" + t, motivo: "teste montar", coins: 5000 });
    await srv("site_rubis_creditar", { segredo: SEG_SITE, userId: idS, pagamentoId: "montS" + t, pacote: "rubi_550" });
    const eventoS = (id, ev) => srv("servidor_equip_evento", { segredo: SEG_CIDADE, userId: idS, id: id + t, evento: ev });
    await eventoS("sloja1", "pipa_para_loja");
    const car = {};
    car[3] = await comprarPeca(S, "carretel", 3);
    r = await rpc(S, "equip_equipar_carretel", { uid: car[3] });
    conferir("não pula nível: carretel 3 com maior nível 1", !r.ok && /pular níveis/.test(r.erro), r);
    let subiu = true;
    for (let n = 2; n <= 5; n++) {
        if (!car[n]) car[n] = await comprarPeca(S, "carretel", n);
        r = await rpc(S, "equip_equipar_carretel", { uid: car[n] });
        subiu = subiu && r.ok && r.d.equip.maiorNivel === n;
    }
    conferir("equipando um nível por vez, o maior nível sobe até 5", subiu, r);
    r = await rpc(S, "equip_recuperar", { uid: "eq1", pedidoId: "s-rec1" });
    conferir("recuperar com maior nível 5–7 custa 350", r.ok && r.d.recuperada && r.d.preco === 350, r);
    r = await rpc(S, "equip_equipar_carretel", { uid: car[2] });
    conferir("o maior nível não desce ao equipar um carretel menor", r.ok && r.d.equip.maiorNivel === 5, r);
    r = await rpc(S, "equip_equipar_carretel", { uid: car[5] });
    conferir("pipa nível 1 equipada com carretel 5: incompatível", !r.ok && /incompatível/.test(r.erro), r);
    await eventoS("sloja2", "pipa_para_loja");
    subiu = true;
    for (let n = 5; n <= 8; n++) {
        if (!car[n]) car[n] = await comprarPeca(S, "carretel", n);
        r = await rpc(S, "equip_equipar_carretel", { uid: car[n] });
        subiu = subiu && r.ok && r.d.equip.maiorNivel === n;
    }
    conferir("o maior nível sobe até 8", subiu, r);
    r = await rpc(S, "equip_recuperar", { uid: "eq1", pedidoId: "s-rec2" });
    conferir("recuperar com maior nível 8+ custa 500", r.ok && r.d.recuperada && r.d.preco === 500, r);
    await eventoS("sloja3", "pipa_para_loja");
    car[9] = await comprarPeca(S, "carretel", 9);
    car[10] = await comprarPeca(S, "carretel", 10, "rubis");
    await rpc(S, "equip_equipar_carretel", { uid: car[9] });
    r = await rpc(S, "equip_equipar_carretel", { uid: car[10] });
    conferir("carretel nível 10 (Rubis) equipado, maior nível 10", r.ok && r.d.equip.carretel === car[10] && r.d.equip.maiorNivel === 10, r);
    const l10 = await comprarPeca(S, "linha", 10, "rubis");
    r = await rpc(S, "equip_instalar_linha", { linha: l10, carretel: car[9] });
    conferir("linha nível 10 (300 m) não cabe no carretel 9 (260 m)", !r.ok && /não cabe/.test(r.erro), r);
    r = await rpc(S, "equip_instalar_linha", { linha: l10 });
    conferir("linha nível 10 instalada no carretel 10 equipado", r.ok && itemDe(r.d.equip, l10).dentro === car[10] && itemDe(r.d.equip, l10).metros === 300, r);
    await eventoS("sdes1", "desgaste_linha");
    const antesL10 = await est(S);
    r = await rpc(S, "equip_completar_linha", { pedidoId: "s-l10" });
    conferir("completar linha nível 10 custa 3 Rubis (Coins não mudam) e volta aos 300 m", r.ok && r.d.completada && r.d.preco === 3 && r.d.moeda === "rubis" && r.d.metros === 300
        && r.d.saldo.rubis === antesL10.saldo.rubis - 3 && r.d.saldo.coins === antesL10.saldo.coins && itemDe(r.d.equip, l10).metros === 300, r);

    console.log("== cidade e bilhete");
    r = await rpc(A, "cidade_entrar");
    conferir("sem cidade ligada, avisa para tentar depois", !r.ok, r);
    await srv("servidor_cidade_status", { segredo: SEG_CIDADE, cidade: "adultos-1", faixa: "18mais", endereco: "cidade1.teste", porta: 7770, jogadores: 10 });
    await srv("servidor_cidade_status", { segredo: SEG_CIDADE, cidade: "adultos-cheia", faixa: "18mais", endereco: "cheia.teste", porta: 7771, jogadores: 64 });
    await srv("servidor_cidade_status", { segredo: SEG_CIDADE, cidade: "criancas-1", faixa: "9a12", endereco: "kids.teste", porta: 7772, jogadores: 3 });
    r = await rpc(A, "cidade_entrar");
    const partes = r.ok ? r.d.bilhete.split("|") : [];
    const assinaturaCerta = partes.length === 5 && crypto.createHmac("sha256", SEG_CIDADE).update(partes.slice(0, 4).join("|")).digest("hex") === partes[4].toLowerCase();
    conferir("adulto vai para a cidade adulta com vaga, bilhete assinado", r.ok && r.d.endereco === "cidade1.teste" && partes[0] === idA && assinaturaCerta, r);
    r = await rpc(C, "cidade_entrar");
    conferir("criança vai para a cidade da faixa dela", r.ok && r.d.endereco === "kids.teste", r);
    r = await srv("servidor_jogador", { segredo: SEG_CIDADE, userId: idA });
    conferir("cidade sabe que A está em missão (some para os outros)", r.ok && r.d.emMissao === true && r.d.missao === "1.2", r);

    console.log("== troca");
    // E gasta o saldo inicial inteiro numa skin de 2000 (sem troca) e compra outra com Coins ganhas jogando (com troca)
    const E = await criarConta("adulto.e." + t + "@teste.pv", "e" + t);
    const idE = idDoToken(E);
    await rpc(E, "conta_nascimento", { nascimento: "1992-07-20" });
    r = await rpc(E, "loja_comprar", { item: "pipa_plastico_azul", moeda: "coins", pedidoId: "e-1" });
    conferir("E compra skin de 2000 com o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idE, id: "disputa" + t, motivo: "disputa", coins: 1000 });
    r = await rpc(E, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "e-2" });
    conferir("E compra skin de 1000 com Coins ganhas jogando", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(E, "troca_propor", { para: idB, meus: ["pipa_plastico_azul"], seus: [] });
    if (!r.ok && /libera com/.test(r.erro)) {
        // servidor de produção: a troca exige dias de conta e estas contas acabaram de nascer
        conferir("conta nova ainda não troca (" + r.erro + ")", true);
        console.log("  (resto da troca pulado: só dá para testar no teste local, com TESTE_TROCA_DIAS=0)");
    } else {
    conferir("item comprado com o saldo inicial não se troca", !r.ok && /saldo inicial/.test(r.erro), r);
    r = await rpc(A, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });
    conferir("A também não troca a skin que comprou com o saldo inicial", !r.ok && /saldo inicial/.test(r.erro), r);
    r = await rpc(E, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });
    conferir("troca só de itens: proposta criada com o item comprado com Coins ganhas", r.ok && r.d.troca.situacao === "aberta", r);
    const troca = r.ok ? r.d.troca.id : "";
    r = await rpc(E, "troca_propor", { para: idC, meus: ["pipa_verde"], seus: [] });
    conferir("adulto não troca com criança (faixas diferentes)", !r.ok, r);
    r = await rpc(E, "troca_propor", { para: idB, meus: ["pipa_branca"], seus: [] });
    conferir("item de graça não se troca", !r.ok, r);
    r = await rpc(E, "troca_aceitar", { troca: troca });
    conferir("quem propôs não pode aceitar", !r.ok, r);
    r = await rpc(B, "troca_aceitar", { troca: troca });
    conferir("B aceita e recebe a skin", r.ok && r.d.itens.indexOf("pipa_verde") >= 0, r);
    const estE = (await rpc(E, "conta_estado")).d;
    conferir("E ficou sem a skin", estE.itens.indexOf("pipa_verde") < 0, estE.itens);
    r = await rpc(B, "troca_aceitar", { troca: troca });
    conferir("troca não acontece duas vezes", !r.ok, r);
    }

    console.log("== chat");
    const sC = await socket(C), sA = await socket(A), sB = await socket(B);
    let m = await sC.enviar({ channel_join: { target: "cidade:9a12:c1", type: 1, persistence: false, hidden: false } });
    conferir("chat desligado pelo responsável bloqueia a criança", !!m.error, m);
    await rpc(A, "responsavel_controles", { menorId: idC, chat: "frases" });
    sC.fechar();
    const sC2 = await socket(C);
    m = await sC2.enviar({ channel_join: { target: "cidade:9a12:c1", type: 1, persistence: false, hidden: false } });
    conferir("criança entra na sala da faixa dela", !!m.channel, m);
    const canalC = m.channel && m.channel.id;
    m = await sC2.enviar({ channel_message_send: { channel_id: canalC, content: JSON.stringify({ texto: "oi tudo bem" }) } });
    conferir("criança não manda texto livre", !!m.error, m);
    m = await sC2.enviar({ channel_message_send: { channel_id: canalC, content: JSON.stringify({ frase: "bora_pipa" }) } });
    conferir("criança manda frase pronta", !!m.channel_message_ack, m);
    m = await sA.enviar({ channel_join: { target: "cidade:9a12:c1", type: 1, persistence: false, hidden: false } });
    conferir("adulto não entra na sala das crianças", !!m.error, m);
    m = await sA.enviar({ channel_join: { target: idC, type: 2, persistence: false, hidden: false } });
    conferir("adulto não abre conversa direta com criança", !!m.error, m);
    m = await sA.enviar({ channel_join: { target: "grupo-qualquer", type: 3, persistence: false, hidden: false } });
    conferir("chat de grupo é recusado", !!m.error, m);
    m = await sB.enviar({ channel_join: { target: "cidade:18mais:c1", type: 1, persistence: true, hidden: false } });
    const canalB = m.channel && m.channel.id;
    let recebida = null;
    const sObs = await socket(A);
    await sObs.enviar({ channel_join: { target: "cidade:18mais:c1", type: 1, persistence: true, hidden: false } });
    m = await sB.enviar({ channel_message_send: { channel_id: canalB, content: JSON.stringify({ texto: "que porra de vento" }) } });
    conferir("adulto não verificado manda texto", !!m.channel_message_ack, m);
    const hist = await http("/v2/channel/" + encodeURIComponent(canalB) + "?limit=5&forward=false", { headers: { Authorization: "Bearer " + B } });
    const ultima = hist.corpo.messages && hist.corpo.messages[0] && JSON.parse(hist.corpo.messages[0].content);
    conferir("palavrão vira asteriscos para adulto não verificado", ultima && ultima.texto === "que ***** de vento", ultima);
    // o filtro: disfarces com número/acento, frase inteira, e palavras normais do jogo que NÃO podem ser bloqueadas
    const casos = [
        ["p0rr4 de vento", "***** de vento"], ["MERDA!", "*****!"], ["seu filho da  puta", "seu ***** **  ****"],
        ["que cuzão", "que *****"], ["vai se fud3r", "*** ** *****"],
        ["olha o pica-pau na árvore", "olha o pica-pau na árvore"], ["tenha cuidado", "tenha cuidado"],
        ["o rabo da pipa", "o rabo da pipa"], ["rola uma pipa?", "rola uma pipa?"], ["meu cachorro e a galinha", "meu cachorro e a galinha"],
        ["vou comer pipoca", "vou comer pipoca"], ["a linha furou", "a linha furou"], ["fui no barbeiro", "fui no barbeiro"],
        ["computador", "computador"], ["sou gay e daí", "sou gay e daí"],
        ["a vaca e o macaco", "a vaca e o macaco"], ["caiu de bunda", "caiu de bunda"], ["coco doce", "coco doce"],
    ];
    for (const [entra, sai] of casos) {
        await sB.enviar({ channel_message_send: { channel_id: canalB, content: JSON.stringify({ texto: entra }) } });
        const h = await http("/v2/channel/" + encodeURIComponent(canalB) + "?limit=1&forward=false", { headers: { Authorization: "Bearer " + B } });
        const u = h.corpo.messages && JSON.parse(h.corpo.messages[0].content);
        conferir("filtro: " + JSON.stringify(entra) + " -> " + JSON.stringify(sai), u && u.texto === sai, u);
    }
    await srv("site_idade_verificada", { segredo: SEG_SITE, userId: idB, maiorDe18: true });
    m = await sB.enviar({ channel_message_send: { channel_id: canalB, content: JSON.stringify({ texto: "que porra de vento" }) } });
    const hist2 = await http("/v2/channel/" + encodeURIComponent(canalB) + "?limit=1&forward=false", { headers: { Authorization: "Bearer " + B } });
    const ultima2 = hist2.corpo.messages && JSON.parse(hist2.corpo.messages[0].content);
    conferir("adulto verificado tem chat livre", ultima2 && ultima2.texto === "que porra de vento", ultima2);
    sC2.fechar(); sA.fechar(); sB.fechar(); sObs.fechar();

    console.log("== login por Discord/Steam (pelo site)");
    const basic = "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64");
    const idDiscord = "discord:" + (100000 + (t % 899999));
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: idDiscord }) });
    conferir("Discord sem assinatura do site é recusado", r.status !== 200, r.corpo);
    const exp = String(Math.floor(Date.now() / 1000) + 300);
    const ass = crypto.createHmac("sha256", SEG_SITE).update(idDiscord + "|" + exp).digest("hex");
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: idDiscord, vars: { exp: exp, assinatura: ass } }) });
    conferir("Discord com assinatura do site entra", r.status === 200 && !!r.corpo.token, r.corpo);
    r = await http("/v2/account/authenticate/custom?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: "discord:999", vars: { exp: exp, assinatura: ass } }) });
    conferir("assinatura de outro id é recusada", r.status !== 200, r.corpo);

    console.log("== o que o jogo não pode fazer direto");
    r = await http("/v2/storage", { method: "PUT", headers: { Authorization: "Bearer " + D, "Content-Type": "application/json" },
        body: JSON.stringify({ objects: [{ collection: "jogador", key: "inventario", value: JSON.stringify({ itens: ["pipa_fogo"] }) }] }) });
    conferir("jogador não grava inventário direto no armazenamento", r.status !== 200, r.corpo);
    r = await http("/v2/storage/delete", { method: "PUT", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" },
        body: JSON.stringify({ object_ids: [{ collection: "jogador", key: "inventario" }] }) });
    conferir("jogador não apaga o próprio armazenamento", r.status !== 200, r.corpo);
    r = await http("/v2/account/authenticate/device?create=true", { method: "POST", headers: { Authorization: basic }, body: JSON.stringify({ id: "aparelho-" + t + "-0123456789" }) });
    conferir("conta anônima por aparelho é recusada", r.status !== 200, r.corpo);
    r = await http("/v2/account/link/custom", { method: "POST", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" }, body: JSON.stringify({ id: "discord:4242" }) });
    conferir("não liga Discord à conta sem a assinatura do site", r.status !== 200, r.corpo);
    r = await http("/v2/account", { method: "PUT", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" }, body: JSON.stringify({ display_name: "Caralho" }) });
    conferir("apelido com palavrão é recusado", r.status !== 200, r.corpo);
    r = await http("/v2/account", { method: "PUT", headers: { Authorization: "Bearer " + A, "Content-Type": "application/json" }, body: JSON.stringify({ display_name: "Pipeiro da Vila" }) });
    conferir("apelido normal é aceito", r.status === 200, r.corpo);

    console.log("\n" + (total - falhas) + " de " + total + " conferências passaram" + (falhas ? " — " + falhas + " FALHARAM" : ""));
    process.exit(falhas ? 1 : 0);
})().catch(e => { console.error("ERRO NO TESTE:", e); process.exit(3); });
