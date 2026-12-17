# t28 — Manobras de graça (12/11/2026)

**Pedido do Eduardo:** "Vamos deixar todas as manobras vendidas na loja de graça por enquanto."

**Status: FEITO E VISTO NO PLAY** (13:37–13:45, save do Eduardo intacto: `cmp` igual em jogador.json e .bak)

## Onde ficavam os preços (procurei em Scripts/Historia, Scripts/Demo, JogoLojasRodas, PreviaManobra, BarraManobras)
Há três catálogos de manobras à venda, e cada um tem o seu `Preco()`:
- Reelo Bikes: `Historia/Bicicletaria.cs:127` `Bike.Preco` (básica 300 RC, avançada 600 RC, lendária 100 Rubis +20 por lendária) — 21 manobras.
- Reelo Skate: `Historia/LojaSkate.cs:132` `SkateLoja.Preco` (mesma tabela) — 30 manobras.
- Reelo Pipas, aba Manobras: `Historia/ManobrasPipa.cs:125` `PipaManobras.Preco` (mesma tabela) — 13 manobras.
A tela da loja (`Demo/InventarioRodas.cs` e `Demo/InventarioManobrasPipa.cs`) mostrava "0 Reelo Coins" / "Comprar por 0 RC" quando o preço era 0.
PreviaManobra, JogoLojasRodas e BarraManobras não têm preço.

## O que fiz (uma chave, num lugar só)
- NOVO `Scripts/Historia/ManobrasGratis.cs` (classe estática, não é MonoBehaviour): `ManobrasGratis.Gratis = true`.
  **Para voltar a cobrar: `Gratis = false`.**
- Nos três catálogos o `Preco()` antigo virou `PrecoOriginal()` (os valores ficam intactos), e `Preco()` agora é
  `ManobrasGratis.Aplicar(PrecoOriginal(...))`, que devolve 0 (sem Rubis) enquanto a chave está ligada. A compra continua passando
  por `Comprar()`: a manobra entra na coleção, vai para a vaga livre e desconta 0.
- Loja (2 pontos em InventarioRodas e 1 em InventarioManobrasPipa): quando o preço é 0 o texto é "Grátis" (verde), o botão
  "Pegar grátis" (verde) e o som de moedas não toca. Os cartões já mostravam "grátis".
- Peças, cores e estampas continuam pagas (o pedido era só das manobras).
- Decisão: a ordem de liberação (avançadas e lendárias só depois das básicas) **continua**, porque não é preço. Os cartões
  mostram "bloqueada" até o jogador pegar as básicas (agora de graça). Para tirar isso é só remover a checagem `AvancadasLiberadas` em `PodeComprar`.
- Edições mínimas, com trava por arquivo. Fim de linha e BOM preservados (`aplicar.py`). Compilou com **0 `error CS`**.

## Prova no Play (`tools/ue/rs/t28_teste_gratis.cs` → `teste.txt`)
- Preços medidos: Bikes **21/21**, Skate **30/30** e Pipas **13/13** custando 0. O original está guardado (300/600 RC, 100 Rubis).
- Rótulo do botão "Pegar grátis": 102 px num botão de 292 px, fonte 20, **CABE** (não sai do botão).
- Bike, Fakie: Coins 2000→2000, Rubis 300→300 (**IGUAIS**). Ficou na coleção, na tecla K. "Fakie comprada e equipada."
- Skate, Fakie: Coins 2000→2000, Rubis 300→300 (**IGUAIS**). Ficou na coleção, na tecla K.
- Pipa, Tenteio: Coins 2000→2000, Rubis 300→300 (**IGUAIS**). Ficou na coleção, na tecla K.
- (1ª rodada, com a tela de carregamento por cima: Manual na bike, Nose Manual no skate, Retão na pipa; também iguais. `teste_1_tela_carregando.txt`)

Prints (pasta `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t28_manobras_gratis\fotos\`):
- `t28_bike_1_antes.png` (Grátis / Pegar grátis), `t28_bike_2_depois.png` (Equipada na tecla K), `t28_bike_3_bag.png` (bag, Manobras bike)
- `t28_skate_1_antes.png`, `t28_skate_2_depois.png`, `t28_skate_3_bag.png`
- `t28_pipa_1_antes.png`, `t28_pipa_2_depois.png`, `t28_pipa_3_bag.png`
As compras foram feitas só em memória (`SemGravar`). O save não foi gravado.

## Arquivos
- Novo: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Historia/ManobrasGratis.cs` (+ .meta)
- Alterados: `Historia/Bicicletaria.cs`, `Historia/LojaSkate.cs`, `Historia/ManobrasPipa.cs`, `Demo/InventarioRodas.cs`, `Demo/InventarioManobrasPipa.cs`
- Cópias de antes: `antes/`. Aplicador: `aplicar.py`. Teste: `tools/ue/rs/t28_teste_gratis.cs`.

## Observações (não são do t28)
- Na Reelo Skate a prévia 3D do Fakie aparece vazia, e o texto diz "Animação em produção" (o skate fakie não tem clipe; já estava assim).
- O ProjectSettings já tinha alterações de antes da minha trava (NavMeshAreas 11:26, ProjectSettings 09:33, Quality 00:27…). Não mexi nelas.
- Esperei a trava das 11:10 às 13:15: o t14 a segurou de 11:05 a ~11:50 com o editor travado, e o editor caiu às 12:59.

## Fase B (22:00) — veredito: PASSOU (já visto no Play antes; evidência e relatório conferidos)
- Código: em Assets, Bicicletaria, LojaSkate, ManobrasPipa, InventarioRodas e InventarioManobrasPipa são idênticos às cópias de
  `novo/Scripts`. `ManobrasGratis.Gratis = true` (ManobrasGratis.cs:14), e `ManobrasGratis.Aplicar` é usado nos 3 catálogos.
- `teste.txt`:
  - Bikes 21/21, Skate 30/30 e Pipas 13/13 custando 0;
  - compras de Fakie (bike), Fakie (skate) e Tenteio (pipa) com Coins 2000→2000 e Rubis 300→300;
  - a manobra entrou na coleção e na tecla K.
- Foto `fotos/t28_bike_1_antes.png`: "Grátis" e o botão "Pegar grátis" (o rótulo cabe: 102/292 px).
- Sem rodada 2.
