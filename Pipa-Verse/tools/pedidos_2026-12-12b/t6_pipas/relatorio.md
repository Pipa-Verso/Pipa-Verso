# T6 — 40 pipas novas — RELATÓRIO do FAZEDOR (12–13/12/2026)

Pedido do Eduardo: "C:\Users\Usuário\Desktop\Pipa_Verso_40_Pipas_PNG Pipas para implementar."
Escopo: era só as 15 originais (coordenador); **DECISÃO DO EDUARDO (13/12): entram TODAS as 40**, nenhuma excluída, pelo mesmo método (ver seção 10 e PLANO §8).
Plano aprovado pelo coordenador:
- opção A, com a vela do lote 2, o .bin copiado sem criar vértice e o PNG intacto;
- preços da tabela;
- GT_02 renomeada para "GT Guerreiro da Faixa Vermelha";
- servidor só local.

**STATUS (13/12): as 40 PREPARADAS fora do Unity (seção 10). No Unity ainda estão as 15 da 1ª aplicação (proporção errada, seção 9). PENDENTE na vez da fila: aplicar as 40, loja/bag/ícones/cor, voo das 40 e E4.**
Os dois dependem do 2º Play, que está na fila: t3 e t5 na frente, t1 com a trava. A espera está vigiada pelo comando de fundo b51b9qxre e por um Monitor.

## 1. Aplicação (feito)
**Assets:** 45 arquivos em `PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/Lote2/*-P40_*.{png,bin,gltf}`, mais os .meta. Gerados por `t6_pipas/gerar.py`, saída em `t6_pipas/novos_v2/`.
- **PNG:** cópia byte a byte do Desktop. As 15 têm sha256 igual ao original (conferido por script).
- **.bin:** cópia byte a byte de uma vela do lote 2 da mesma família, a de proporção mais próxima. As 15 têm sha256 igual a um .bin do lote 2. São 544 vértices e 512 triângulos, iguais aos do molde.
- **.gltf:** é o JSON do molde. Mudam só os nomes, a uri e a escala do nó: X e Z com o mesmo fator e Y com o seu.
- `t6_pipas/conferencia.txt` traz, por pipa:
  - o molde e a escala;
  - a proporção plana igual à do PNG (erro 0,00 %);
  - flecha/largura 0,077, igual à do lote 2;
  - UV de 0 a 1 (a imagem inteira).

**Unity:** `tools/ue/rs/t6_pipas_aplicar.cs`, rodado fora do Play e com a trava, deu **15/15 OK**:
- prefab carregado de Resources;
- material com a textura certa;
- textura de **1024×1024 em DXT5**;
- `maxTextureSize 2048`, Compressed, `streamingMipmaps false`, mipmaps ligados — os mesmos ajustes do lote 2;
- **0 `error CS`**.

**Catálogo:** `Resources/PipasModelos/catalogo.json` passa de **281 para 296**.
- As 281 antigas ficam byte a byte: o arquivo antigo, de sha 63ed50c669c4bd01, é prefixo do novo, e o `mesclar.py` confere campo a campo.
- Cópia de segurança em `t6_pipas/antes/catalogo.json`.

**Servidor (só local):** `node testes/copiar_dados.js` gerou `tools/online/servidor/modulo/build/dados/pipas_modelos.json`.
- O arquivo é idêntico ao do cliente: 296 pipas, 15 P40.
- Passou na validação de `lerSkinsDoArquivo`: sem id repetido, material válido e preço ≥ precoMinimo (1).
- A pasta `build/` está no .gitignore. Nada foi publicado.

## 2. Loja no Play (feito, 1º Play)
O teste usou `t6_prova.cs` (modos loja e comprar), registrado em `t6_pipas/loja_compra.txt`. Fotos em `production/qa/evidence/pedido-2026-12-12b/t6/loja_<formato>_<nn>.png`.
- As 15 aparecem na aba Pipas, ordenadas por preço junto das skins (lista de 297 cartões: a quadrada grátis + 296).

| Pipa | Preço | Posição | Pago |
|---|---|---|---|
| Britt Monstro Roxo | 490 | 43 | 490 |
| Britt Olho Hipnótico | 550 | 98 | 550 |
| Britt Elmo Dourado | 520 | 68 | 520 |
| Charuto Robô DJ | 530 | 75 | 530 |
| Charuto Piloto Xadrez | 570 | 122 | 570 |
| Charuto Garoto do Fone | 500 | 50 | 500 |
| Charuto Motocross | 550 | 103 | 550 |
| Charuto Moleque de Boné | 500 | 52 | 500 |
| GT Guerreiro da Faixa Vermelha | 540 | 93 | 540 |
| GT Sol Rei | 470 | 33 | 470 |
| GT Rei da Quebrada | 470 | 32 | 470 |
| Lápis Skatista | 580 | 134 | 580 |
| Lápis Astronauta | 540 | 94 | 540 |
| Lápis Gato Robô | 500 | 55 | 500 |
| Lápis Armadura Vermelha | 570 | 124 | 570 |

- Compra pelo botão real (`acao.onClick`): Reelo Coins descontados exatamente no preço nas 15.
  - A mensagem foi "Skin <nome> comprada e aplicada na pipa equipada.".
  - O nível da pipa equipada continuou 1 → 1.
- Sem saldo, o botão fica desligado e a mensagem diz "Faltam N Reelo Coins" (visto em 12 pipas).
  - Depois disso, o teste deu +7000 RC só nesta sessão, com SemGravar.
- A vitrine grande mostra a pipa de frente, com a arte certa e o nome inteiro (ver `loja_britt_08.png`).
- **Observação para o corretor:** no ícone e na vitrine, as cores saem mais claras/acinzentadas que o PNG.
  - Isso vem da luz da vitrine do lote 2, sem `BrilhoSedaLote2` (`vitrine:true`), e não foi mudado.
  - A comparação lado a lado com uma pipa antiga do lote 2 fica para o 2º Play.

## 3. Bag no Play (feito, 1º Play)
Fotos em `production/qa/evidence/pedido-2026-12-12b/t6/`:
- **`bag_colecao.png`:** as 15 aparecem na bag como cartões da coleção.
- **Empinar:** "Empinar esta" na Britt Monstro Roxo deixa a skin da equipada = `pipa_p40_britt_02`.
- **`bag_aplicada_britt02.png`:** com a Britt aplicada, o cartão equipado mostra "Britt Monstro Roxo (rasgada)".
  - "(rasgada)" é o estado real da pipa deste save.
- **`bag_padrao.png`:** desaplicar ("Pipa quadrada básica") deixa a skin = '' e as 15 continuam na coleção.
- **Reaplicar:** a Britt volta a ser a skin = `pipa_p40_britt_02`.

## 4. Fechamento do 1º Play (feito)
- `parar_play`.
- Save: `jogador.json` e `.bak` iguais à cópia (`cmp`); md5 do jogador.json = b5adaa6c257663f89ef4fa5523294853.
- `com_gravar`: "gravando normal".
- `git status ProjectSettings`: limpo.
- 0 `error CS`.
- Trava solta às 21h42; o t6 voltou ao fim da fila.

## 5. PENDENTE (2º Play, na fila)
Motivo: o 1º Play passou de 10 min com outros esperando (t1, t3, t5) e o quarto do save é interior, sem céu para voar. Saí e entrei de novo na fila.
Na vez, `t6_prova.cs` roda, nesta ordem:
- **`irpipas`:** vai à rua da Reelo Pipas (`lojaPipas`). Só no teste, com SemGravar, tira o rasgo para a pipa voar.
- **Para cada uma das 15, `skin` e depois `voar`:**
  - fotos `voo_<id>_perto.png` (1,2 s) e `voo_<id>.png` (~14 s, de longe);
  - medida em `t6_pipas/voo.txt`: textura da vela, proporção projetada/plana (esperado 0,9845, como o lote 2), escala do nó, `tail`, `BrilhoSedaLote2`, altura e distância.
- **`icones`:** RenderTextures `icone_*pipa_p40_*`, com formato (esperado ARGB32, sem compressão), 160×160 e sem mips.
- Depois: parar Play, devolver e conferir o save, `com_gravar`, 0 `error CS`, ProjectSettings, completar este relatório, commit por caminho e avisar o coordenador.

## 6. ACEITE (status agora)

| Item | Status | Prova |
|---|---|---|
| A1 sem malha nova | OK | .bin com sha igual ao do lote 2 (15/15), mesma contagem de vértices; nenhum .blend/.glb/.fbx |
| A2 silhueta pelo alfa | OK na loja/bag (fotos); voo PENDENTE | alphaMode BLEND do molde, PNG intacto |
| A3 arte inteira | OK (UV 0..1, imagem inteira; vitrine) | conferencia.txt, loja_*.png |
| A4 sem esticar | OK nos dados: plana = PNG, erro 0,00 %; medida no voo PENDENTE | conferencia.txt |
| A5 sem halo | PENDENTE (zoom no voo) | — |
| A6 PNG intacto | OK | sha256 = original (15/15) |
| B1 textura ≤ 2048, comprimida | OK | 1024 DXT5, max 2048 |
| B2 .bin ao lado, sem .glb | OK | 15 trios |
| B3 0 error CS | OK | Editor.log |
| C1 cliente e servidor | OK | 296 = 296, idênticos |
| C2 id/nome únicos | OK | ids `pipa_p40_*`; GT_02 = "GT Guerreiro da Faixa Vermelha" |
| C3 nome padrão, sem personagem | OK | "<Formato> <descrição>" |
| C4 preço na faixa | OK | Britt 490–550, Charuto 500–570, GT 470–540, Lápis 540–580 |
| C5 lote 2 | OK | `lote:2`, `cauda:false`, `referencia = <Formato>_NN.png` |
| D1–D4 loja | OK | ver 2 (cor do ícone: observação acima) |
| E1–E3 bag | OK | ver 3 |
| E4 persistência | PENDENTE — eu faço no 2º Play | save de TESTE (as 15 compradas + 1 aplicada, gravação ligada só nisso) → parar Play → Play de novo → cidade → `t6_prova conferir`; depois o save do Eduardo volta byte a byte (cmp com t6_pipas/save/, md5 b5adaa6c…) |
| F1–F6 voo | PENDENTE | 2º Play |
| G1 exatamente 15 | OK | 296; 15 P40 |
| G2 25 de fora | OK | só 15 PNG P40 em Assets; nenhuma outra arte copiada |
| G3 antigas intactas | OK | prefixo byte a byte; Lote2 antigos sem mudança (só arquivos novos); npc_distribuicao sha f31b3f224cecd6db |
| G4 fora dos NPCs | OK | lote 2 = `ForaDosNpc`; npc_distribuicao intacto |
| G5 texturas ≤ 2048 com mip | OK | — |
| G6 ProjectSettings e save | OK no 1º Play | — |

## 7. Arquivos
- **Assets:** `Resources/PipasModelos/Lote2/*-P40_*` (45 + .meta), `Resources/PipasModelos/catalogo.json`.
- **Ferramentas:**
  - `tools/pedidos_2026-12-12b/t6_pipas/`: `gerar.py`, `mesclar.py`, `novos_v2/`, `antes/`, `conferencia.txt`, `loja_compra.txt`, `save/`.
  - `novos/` é o rascunho antigo, com o nome "GT Samurai"; não foi usado.
  - `tools/ue/rs/`: `t6_pipas_aplicar.cs`, `t6_prova.cs`, `t6_moedas.cs`, `t6_ir_loja.cs` (sem uso).
- **Evidências:** `production/qa/evidence/pedido-2026-12-12b/t6/`.
- **Servidor local:** `build/dados/pipas_modelos.json`, ignorado pelo git.

## 8. Fila (aviso)
- 22h13: a trava do Unity está com o t1 desde 21h41:54 ("aplicar Rival+1b, Play 10 cruzamentos"), há mais de 25 min. A fila é t3, t5, t6, t7.
- Não quebrei a trava de outra tarefa (regra). A espera segue vigiada: comando de fundo + Monitor rearmado.

## 9. DEFEITO ACHADO no 2º Play (22h51–23h00) e correção
- **Medido no voo** (`t6_pipas/voo.txt`, 10 pipas antes de parar): a vela das que têm proporção diferente da do molde saía na proporção ERRADA.
  - Britt 02/08/09: projetada 0,9845 em vez de 0,775 (razão 1,25).
  - Charuto 01: razão 1,09.
  - GT 02: 0,92.
  - GT 06: 1,06.
  - As que têm a escala 1,000 (Charuto 02/06/07/10) saíram certas: razão 0,9845, igual ao lote 2.
- **Causa:** o .gltf tinha 1 nó só, e o glTFast pôs a malha e a escala do nó no objeto RAIZ do prefab.
  - `PipasModelos.Construir` faz `mod.transform.localScale = Vector3.one * s` na raiz (`PipasModelos.cs:135-136`) e apagava a escala de proporção.
  - O aplicador tinha conferido a escala no prefab, mas não depois do `Construir`: a conferência estava no lugar errado.
- **Consequência:** as fotos de loja e bag do 1º Play mostram as Britt/GT/Lápis/Charuto 01 na proporção errada. Elas serão refeitas.
- **Correção (sem código e sem geometria nova):** no .gltf, a raiz vira um nó vazio (sem escala) e a escala vai para um nó filho "`<nome>_vela`" com a mesma malha 0.
  - O .bin e o PNG continuam byte a byte iguais.
  - O aplicador agora exige a vela em nó filho e a raiz com escala 1.
  - O `voo.txt` mede a proporção no objeto do jogo.
- Play parado, save devolvido (`cmp`: igual), `com_gravar`, ProjectSettings limpo, 0 `error CS`, trava solta às 23h00. O t6 voltou à fila (t1, t7, t3, t5, t6).
- **Na vez:** copiar os 15 .gltf corrigidos, reimportar, e no Play refazer a loja (15 fotos), os ícones, a cor, o voo das 15 e o E4.

## 10. As 40 (decisão do Eduardo) — preparado fora do Unity
- `novos_v2/Lote2/` tem 120 arquivos (40 trios gltf/bin/png); as .gltf das 15 já vêm com a correção do nó filho.
- `novos_v2/catalogo.json` tem 321 entradas: as 281 antigas iguais byte a byte, as 15 nas mesmas posições e as 25 no fim.
- **Conferido:**
  - PNG = original 40/40 (sha256);
  - .bin = um .bin do lote 2 40/40;
  - proporção plana com erro de 0,00 %, flecha/largura 0,077 e UV de 0 a 1 nas 40 (`conferencia.txt`);
  - ids e nomes únicos, 321/321.
- Nomes e preços das 25: tabela no PLANO §8.
- **Assets hoje:** ainda há só as 15 com a .gltf ANTIGA (proporção errada no jogo) e o catálogo de 296. A troca entra na minha vez com `rodada4.sh aplicar`.
- **Vezes na fila (cada Play ≤ 10 min):**
  1. aplicar + loja/compra/cor/bag/ícones das 40;
  2. voo 1–20;
  3. voo 21–40 + E4.
  Ao fim de cada vez: save devolvido com cmp, com_gravar, ProjectSettings limpo e 0 `error CS`.
- **ACEITE G1/G2** ficaram substituídos pela decisão do Eduardo. Agora a conferência é: 321 no catálogo, 40 P40 e nenhuma arte de fora.
- O vigia da vez é o Monitor `bmb7ovgh3`, que espera o t6 ser o primeiro da fila, a trava estar livre e haver 0 `error CS` depois da última compilação.

## 11. Vez 1 de 3 (13/12, 00h35–00h48) — aplicar 40 + loja/bag/ícones
- **Trava:** peguei às 00h35:46, com o t6 em 1º na fila e 0 `error CS`, e soltei às 00h48. O t6 voltou ao fim da fila para as vezes 2 e 3.
- **Aplicação** (`rodada4.sh aplicar`, 39 s, fora do Play):
  - as 40 ficaram OK: prefab, textura 1024×1024 DXT5, max 2048, comprimida, sem streaming;
  - raiz com escala (1,1,1) e vela em nó FILHO com a escala da proporção, nas 40;
  - catálogo com 321; servidor local = cliente (cmp); 0 `error CS`.
- **Play A (00h36–00h41):**
  - o `t6_prova.cs` não compilou, porque o campo `EstadoDemo.introConcluida` foi removido pela T7 (capítulos apagados);
  - tirei a linha, que só pulava a intro; nenhum arquivo do jogo foi tocado;
  - Play fechado com o save devolvido (cmp igual) e `com_gravar`.
- **Play B (00h43–00h47), loja:**
  - foram 41 fotos (`loja_<id>.png` das 40 + `loja_antiga_lote2_britt_galo.png`), todas mostrando a vela em proporção certa (ex.: Britt_05 alongada);
  - as **25 novas foram compradas pelo botão**, 25/25 com "pago = preço" e a skin na coleção, sem mudar o nível da pipa (1→1);
  - as 15 já tinham sido compradas pelo botão no 1º Play (seção 2);
  - `loja_compra.txt` tem as 41 linhas de loja e as 25 de compra.
- **Bag (Play B):**
  - os 40 cartões P40 aparecem na bag;
  - "Empinar esta" na GT Sol Rei fez a skin equipada virar `pipa_p40_gt_06`;
  - fotos `bag_colecao.png` e `bag_aplicada_gt06.png`; detalhes em `bag.txt`.
- **Ícones de UI (Play B):**
  - 80 RenderTextures `icone_*pipa_p40_*` (cartão + equipada), 80/80 sem compressão (R8G8B8A8_SRGB = ARGB32), 160×160, sem mips (`icones.txt`).
- **Cor do ícone × lote 2 antigo (Play B):**
  - a medida automática (`cor.txt`) NÃO serve: deu a mesma cor #E5D4AB para todas, inclusive as 2 antigas, ou seja, mediu o fundo creme do ícone e não a pipa;
  - a comparação foi feita pelas fotos: `loja_britt_05.png` × `loja_antiga_lote2_britt_galo.png` mostram a vitrine grande com o MESMO tom levemente esmaecido na P40 e na antiga do lote 2;
  - portanto, **a P40 não está mais clara que a antiga** e não há o que corrigir na P40. Esse tom é o mesmo da vitrine de todo o lote 2 (237 pipas aprovadas).
- **Fechamento:** Play parado; save do Eduardo devolvido byte a byte (cmp, md5 b5adaa6c…); `com_gravar`; ProjectSettings limpo; 0 `error CS`.
- **Faltam:** vez 2 (voo 1–20) e vez 3 (voo 21–40 + E4), na fila.

## 12. Vez 2 de 3 (13/12, 01h35–01h42): voo das pipas 1–20
- **Trava:** peguei às 01h35:22, com o t6 em 1º na fila e 0 `error CS`. Soltei às 01h42 e o t6 voltou ao fim da fila.
- **Play:** 01h35:37–01h41:04 (5,5 min), na laje perto de casa (`tel ir casa_entrar`, chão carregado).
- **`voo.txt`:** 20 linhas, uma por pipa:
  - 15 antigas: britt_02/08/09, charuto_01/02/06/07/10, gt_02/06/10, lapis_02/05/08/10;
  - 5 novas: britt_01/03/04/05/06.
- **Resultado:**
  - a vela usa a textura da própria arte (`tex` = nome do PNG) nas 20/20;
  - **proporção em voo, razão projetada/plana: 0,9845 em 16 e 0,9846 em 4**, igual ao lote 2 (0,9845). O defeito da seção 9 está corrigido; antes as Britt davam 1,25;
  - escala no nó `_vela`, raiz 1;
  - `BrilhoSedaLote2` ligado e estado `Voando` nas 20/20;
  - rabiola e linha presentes (`tail=True`);
  - altura 19–25 m, linha 24–29 m.
- **Fotos:** `voo_<id>_perto.png` (1,2 s) e `voo_<id>.png` (~9 s, longe).
  - Ex.: `voo_gt_02_perto.png` mostra a arte na vela GT com a rabiola.
  - Algumas "perto" pegam a pipa ainda girando, de costas (varetas à mostra); as "longe" mostram a pipa pequena a 24–29 m.
  - O aviso "Clique para jogar" aparece no centro porque o editor não está em foco; não cobre a pipa.
  - Câmera temporária é proibida, então não há foto mais próxima no ar. A arte certa no ar está provada pela textura medida.
- **Fechamento:** Play parado; save do Eduardo devolvido byte a byte (cmp, md5 b5adaa6c…); `com_gravar`; ProjectSettings limpo; 0 `error CS`.

## 13. Vez 3 de 3 (13/12, 03h24–03h33): voo 21–40 + E4
- **Trava:** peguei às 03h24:36, com o t6 em 1º na fila e 0 `error CS`. Soltei às 03h33.
- **Entrada pelo caminho novo** (aviso do coordenador: o jogo começa na Abertura, onde não há o objeto Jogo): sem_gravar → play_on → `TelaAbertura.Ir(Continuar, ReeloCity)`. É o mesmo Continuar do `PercursoContinuar`, com destino na cidade. Tirei o `continuar_sem_gravar.cs`, que procurava o Jogo. A cidade carregou (`jogo=True`) nos 2 Plays.
- **Voo das 21–40 (Play 03h24–03h30):**
  - 19 das 20 medidas. **Total no `voo.txt`: 39/40.**
  - Nas 39: razão projetada/plana de **0,9845 (28) e 0,9846 (11)**, igual ao lote 2; a textura é a própria arte; `BrilhoSedaLote2` ligado; estado `Voando`; rabiola presente.
  - **Faltou `charuto_03`:** a chamada não rodou, não há foto nem linha. Fica refeito na vez 4.
- **E4, 1ª tentativa (Plays 03h24–03h32):**
  - salvei um save de TESTE com as 40 e a `lapis_07` aplicada (md5 467b0e40…), parei e entrei de novo;
  - depois de recarregar: **skins P40 = 40/40, equipada = `pipa_p40_lapis_07`. Persistência OK;**
  - porém a pipa na mão estava `ModeloAtual=quadrada_fina`. **Causa:** o meu `conferir` leu ANTES de o Continuar da cidade terminar, porque no caminho novo o `ContinuarExplorando`, que aplica o equipamento, roda com a barra de carga (`ComCarregamento`). Prova disso: o `db_modo_livre` respondeu `livre=False`; nas vezes 1 e 2, `livre=True`;
  - **Não é defeito das P40.** Mesmo assim, a prova tem que mostrar a pipa recarregada na mão. Ajustei o `entrar` para esperar `livre=True` e criei o modo `e4b`.
- **Fechamento:** save do Eduardo devolvido byte a byte (cmp, md5 b5adaa6c…); `com_gravar`; ProjectSettings limpo; 0 `error CS`.
- **Vez 4 (curta, ~6 min, na fila):**
  - `e4b`: refaz o E4 esperando o mundo livre, confere `ModeloAtual=ref:…lapis_07` e põe a recarregada para voar (foto `voo_e4_lapis_07_recarregada`);
  - voa a `charuto_03` (40/40);
  - `fechar`.
