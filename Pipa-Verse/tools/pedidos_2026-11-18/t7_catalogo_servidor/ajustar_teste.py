# T7 (18/11/2026): troca as 12 skins apagadas do jogo por pipas-modelo em testes/integracao.js, com os saldos recalculados.
# Rodar uma vez, de tools/online/servidor/modulo. Cada trecho tem que aparecer exatamente 1 vez.
import pathlib, sys
p = pathlib.Path("testes/integracao.js"); t = p.read_text(encoding="utf-8")

def sub(a, b):
    global t
    n = t.count(a)
    if n != 1: sys.exit("trecho achado %d vezes: %r" % (n, a[:100]))
    t = t.replace(a, b)

sub('''function idDoToken(token)''', '''// Skins da Reelo Pipas usadas no teste: pipas-modelo do jogo (Resources/PipasModelos/catalogo.json, preços de 18/11/2026).
const SKIN_A = "pipa_modelo_delta_verde";             // 950, tecido
const SKIN_E = "pipa_modelo_delta_azul";              // 950, tecido
const SKIN_PAPEL = "pipa_modelo_raia_estrela_laranja"; // 410, papel
// As 12 skins da pipa de 2 varetas apagadas do jogo em 18/11/2026 (Catalogo.SkinsRemovidas): o servidor não pode vendê-las.
const SKINS_APAGADAS = ["pipa_verde", "pipa_sol", "pipa_ceu", "pipa_fogo",
    "pipa_plastico_vermelho", "pipa_plastico_azul", "pipa_plastico_amarelo", "pipa_plastico_fume",
    "pipa_tecido_vermelho", "pipa_tecido_azul", "pipa_tecido_verde", "pipa_tecido_bicolor"];

function idDoToken(token)''')

# ---------- A (loja)
sub('''    r = await rpc(A, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "a-1" });
    conferir("compra skin por 1000 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 1000 && r.d.itens.indexOf("pipa_verde") >= 0, r);
    r = await rpc(A, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "a-1" });
    conferir("mesmo pedido repetido não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1000, r);
    r = await rpc(A, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "a-2" });
    conferir("não compra item que já tem", !r.ok, r);
    r = await rpc(A, "loja_comprar", { item: "pipa_plastico_azul", moeda: "coins", pedidoId: "a-3" });
    conferir("sem saldo não compra", !r.ok && /insuficientes/.test(r.erro), r);
''', '''    r = await rpc(A, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "a-1" });
    conferir("compra skin (Delta Verde) por 950 Coins", r.ok && r.d.comprado && r.d.saldo.coins === 1050 && r.d.itens.indexOf(SKIN_A) >= 0, r);
    r = await rpc(A, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "a-1" });
    conferir("mesmo pedido repetido não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1050, r);
    r = await rpc(A, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "a-2" });
    conferir("não compra item que já tem", !r.ok, r);
    for (const [i, id] of SKINS_APAGADAS.entries()) {
        r = await rpc(A, "loja_comprar", { item: id, moeda: "coins", pedidoId: "a-x" + i });
        conferir("skin apagada do jogo não se vende: " + id, !r.ok && /não existe/.test(r.erro), r);
    }
''')
sub('''    r = await rpc(A, "equipar", { pipaModelo: "pipa_verde" });
    conferir("equipa a skin comprada", r.ok && r.d.visual.pipaModelo === "pipa_verde", r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_fogo" });
    conferir("não equipa skin que não tem", !r.ok, r);
    r = await rpc(A, "equipar", { bone: "pipa_verde" });''', '''    r = await rpc(A, "equipar", { pipaModelo: SKIN_A });
    conferir("equipa a skin comprada", r.ok && r.d.visual.pipaModelo === SKIN_A, r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_modelo_leao" });
    conferir("não equipa skin que não tem", !r.ok, r);
    r = await rpc(A, "equipar", { pipaModelo: "pipa_fogo" });
    conferir("não equipa skin apagada do jogo", !r.ok, r);
    r = await rpc(A, "equipar", { bone: SKIN_A });''')
sub('''r.d.comprado && r.d.saldo.coins === 800 && r.d.peca.nivel === 3 && r.d.peca.origem === "loja_coins", r);
''', '''r.d.comprado && r.d.saldo.coins === 850 && r.d.peca.nivel === 3 && r.d.peca.origem === "loja_coins", r);
    r = await rpc(A, "loja_comprar", { item: "pipa_modelo_leao", moeda: "coins", pedidoId: "a-3" });
    conferir("sem saldo não compra (Delta Leão 900 com 850)", !r.ok && /insuficientes/.test(r.erro), r);
''')
sub('''r.d.saldo.rubis === 95 && r.d.saldo.coins === 900, r);''', '''r.d.saldo.rubis === 95 && r.d.saldo.coins === 950, r);''')

# ---------- M
sub('''id: "lojasM" + t, motivo: "teste lojas", coins: 1000 });
    r = await rpc(M, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "m-12" });''', '''id: "lojasM" + t, motivo: "teste lojas", coins: 950 });
    r = await rpc(M, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "m-12" });''')
sub('''r = await rpc(M, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });''', '''r = await rpc(M, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });''')

# ---------- P (serviços da Reelo Pipas: skins)
sub('''    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_sol", pedidoId: "p-k1" });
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
''', '''    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_PAPEL, pedidoId: "p-k1" });
    conferir("skin de papel (Raia) por 410 Coins: entra na coleção e já vai para a pipa equipada", r.ok && r.d.comprado && r.d.preco === 410 && r.d.saldo.coins === 1590
        && r.d.equip.skins.indexOf(SKIN_PAPEL) >= 0 && r.d.aplicada === true && itemDe(r.d.equip, "eq1").skin === SKIN_PAPEL && itemDe(r.d.equip, "eq1").material === "Papel", r);
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_PAPEL, pedidoId: "p-k1" });
    conferir("skin com o mesmo pedidoId não cobra de novo", r.ok && r.d.comprado === false && r.d.saldo.coins === 1590, r);
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_PAPEL, pedidoId: "p-k2" });
    conferir("não compra skin que já tem", !r.ok && /já tem/.test(r.erro), r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_branca", pedidoId: "p-k2b" });
    conferir("aparência padrão (grátis) não se compra", !r.ok, r);
    for (const [i, id] of SKINS_APAGADAS.entries()) {
        r = await rpc(P, "pipa_skin_comprar", { skin: id, pedidoId: "p-kx" + i });
        conferir("Reelo Pipas não vende skin apagada do jogo: " + id, !r.ok, r);
    }
    r = await rpc(P, "pipa_skin_comprar", { skin: SKIN_A, pedidoId: "p-k3" });
    conferir("pipa-modelo de tecido (Delta Verde, 950) troca o material da vela", r.ok && r.d.comprado && r.d.preco === 950 && r.d.saldo.coins === 640 && itemDe(r.d.equip, "eq1").material === "Tecido", r);
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_modelo_leao", pedidoId: "p-k2c" });
    conferir("pipa-modelo Delta Leão custa 900 e é recusada com 640", !r.ok && /faltam 260/.test(r.erro), r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idP, id: "servP1" + t, motivo: "teste serviços", coins: 5000 });
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idP, id: "servP2" + t, motivo: "teste serviços", coins: 660 });
    r = await rpc(P, "pipa_skin_comprar", { skin: "pipa_modelo_leao", pedidoId: "p-k4" });
    conferir("pipa-modelo comprada pelo preço do catálogo do jogo (900, tecido)", r.ok && r.d.comprado && r.d.preco === 900 && r.d.saldo.coins === 5400 && itemDe(r.d.equip, "eq1").material === "Tecido", r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "" });
    conferir("tirar a skin volta à aparência padrão (papel)", r.ok && itemDe(r.d.equip, "eq1").skin === "" && itemDe(r.d.equip, "eq1").material === "Papel", r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: SKIN_PAPEL });
    conferir("aplicar uma skin da coleção é grátis", r.ok && itemDe(r.d.equip, "eq1").skin === SKIN_PAPEL && (await est(P)).saldo.coins === 5400, r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "pipa_modelo_tigre" });
    conferir("não aplica skin que não tem", !r.ok, r);
    r = await rpc(P, "pipa_skin_aplicar", { skin: "pipa_fogo" });
    conferir("não aplica skin apagada do jogo", !r.ok, r);
''')

# ---------- Q
sub('''id: "servQ" + t, motivo: "teste serviços", coins: 983 });''', '''id: "servQ" + t, motivo: "teste serviços", coins: 933 });''')
sub('''    r = await rpc(Q, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "q-3" });
    conferir("Q compra skin de 1000 (17 do saldo inicial + 983 ganhas)", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(Q, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });''', '''    r = await rpc(Q, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "q-3" });
    conferir("Q compra skin de 950 (17 do saldo inicial + 933 ganhas)", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(Q, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });''')

# ---------- E (troca)
sub('''    // E gasta o saldo inicial inteiro numa skin de 2000 (sem troca) e compra outra com Coins ganhas jogando (com troca)''',
    '''    // E gasta o saldo inicial inteiro (2000) em 3 skins (sem troca) e compra outra com Coins ganhas jogando (com troca)''')
sub('''    r = await rpc(E, "loja_comprar", { item: "pipa_plastico_azul", moeda: "coins", pedidoId: "e-1" });
    conferir("E compra skin de 2000 com o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idE, id: "disputa" + t, motivo: "disputa", coins: 1000 });
    r = await rpc(E, "loja_comprar", { item: "pipa_verde", moeda: "coins", pedidoId: "e-2" });
    conferir("E compra skin de 1000 com Coins ganhas jogando", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(E, "troca_propor", { para: idB, meus: ["pipa_plastico_azul"], seus: [] });''', '''    r = await rpc(E, "loja_comprar", { item: SKIN_E, moeda: "coins", pedidoId: "e-1" });
    conferir("E compra skin de 950 com o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 1050, r);
    r = await rpc(E, "loja_comprar", { item: "pipa_modelo_passaro", moeda: "coins", pedidoId: "e-1b" });
    conferir("E compra skin de 650 com o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 400, r);
    r = await rpc(E, "loja_comprar", { item: "pipa_modelo_raia_estrela_roxa", moeda: "coins", pedidoId: "e-1c" });
    conferir("E compra skin de 400 e zera o saldo inicial", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    await srv("servidor_recompensa", { segredo: SEG_CIDADE, userId: idE, id: "disputa" + t, motivo: "disputa", coins: 950 });
    r = await rpc(E, "loja_comprar", { item: SKIN_A, moeda: "coins", pedidoId: "e-2" });
    conferir("E compra skin de 950 com Coins ganhas jogando", r.ok && r.d.comprado && r.d.saldo.coins === 0, r);
    r = await rpc(E, "troca_propor", { para: idB, meus: [SKIN_E], seus: [] });''')
sub('''    r = await rpc(A, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });
    conferir("A também''', '''    r = await rpc(A, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });
    conferir("A também''')
sub('''    r = await rpc(E, "troca_propor", { para: idB, meus: ["pipa_verde"], seus: [] });
    conferir("troca só''', '''    r = await rpc(E, "troca_propor", { para: idB, meus: [SKIN_A], seus: [] });
    conferir("troca só''')
sub('''r = await rpc(E, "troca_propor", { para: idC, meus: ["pipa_verde"], seus: [] });''', '''r = await rpc(E, "troca_propor", { para: idC, meus: [SKIN_A], seus: [] });''')
sub('''r.ok && r.d.itens.indexOf("pipa_verde") >= 0, r);''', '''r.ok && r.d.itens.indexOf(SKIN_A) >= 0, r);''')
sub('''estE.itens.indexOf("pipa_verde") < 0, estE.itens);''', '''estE.itens.indexOf(SKIN_A) < 0, estE.itens);''')
p.write_text(t, encoding="utf-8")
print("ok")
