# CQ do pedido 11/12/2026: Etapa 1b (reconferência do código)

Feita em 11/12, perto das 23h, só lendo: sem Unity e sem gravar nada.
Conferi a cópia de trabalho atual e os commits novos (desde `04cd6eab6` só entrou `ae30f48f0`, do Otávio, que não toca nestes itens).
Repeti os greps de todos os caminhos.

Atenção: tudo o que está abaixo como corrigido está **só na cópia de trabalho**, que ainda não foi gravada. O commit `fa229b950` continua sem compilar (ver `cq_etapa1.md`, A0) até o corretor gravar.

| Item | Estado na cópia de trabalho | Veredito do código |
|---|---|---|
| A0 compilação | `LacosRabiola` agora fora de `CorPipaEquipada()` (`JogoEquipamento.cs:283` e `:286`) | OK na cópia de trabalho. Falta commit que compile sozinho. A prova vale só no Editor.log com 0 `error CS` |
| 18 (laço do marcador) | `AtualizarMarcasPoste()` antes de `if (!pipaCaida) return;` (`JogoEquipamento.cs:337-338`) | OK |
| 4 (réu) | O "resgatar a pipa" direto **sumiu**. `RecriarResgatesPoste` só marca no mapa (`JogoAparar.cs:68-72`). O E sempre chama `GarantirPendurada`, que pendura a pipa de novo no nó salvo até 150 m, e depois `JogarReu` (`JogoAparar.cs:102-120`). O nó passa a ser salvo (`MandarParaPoste(..., no.x, no.y, no.z)`, `:55`) | OK no código. Conferir no Play: enroscar, ir ao quarto, voltar e jogar o réu |
| 17a (ícone de completar) | Prévia e cartão: linha solta (`VitrinePrevia.cs:260`, `:327`). Rotação de rolinho não se aplica a "completar" (`:700`). Na mão do avatar: `JogoCenasLoja.cs:1190` cria `CriarLinhaSolta` quando `oferta == "completar"` (`PecaNovaNaMao`, `:1066-1070`, não é mais chamado, `:1065`) | OK no código. Conferir no Play |
| 17b (sem limite por nível) | `InstalarLinha` soma e guarda `metrosCheio` sem rebaixar o nível (`Equipamento.cs:399-410`). `CompletarLinha` volta a `Cheio` = soma (`:520`, `:527`). Loja e venda usam `Cheio` (`Inventario.cs:371-372`, `Equipamento.cs:674`). Servidor: instalar soma (`equip_montar.ts:107-133`) e completar usa `eqLinhaCheia` (`equip_servicos.ts:246-252`) | OK. Observação: `JogoRodaVila.cs:184` e `JogoRodaVilaDuelo.cs:49` (`maxLine = 50f`) são das pipas de **NPC** da roda (Otávio e crianças), não do jogador, então não é defeito |
| 7 (gerador das placas) | `tools/sinalizacao/plano_do_jogo.py` (novo) reescreve `placas_plano.json` a partir do JSON do jogo. `placas_plano.json` (22:16) já tem as mesmas 270 posições do jogo (conferido: 270 = 270, a primeira igual). `montar_json_unity.py` grava em `tools/sinalizacao/unity/...`, não no Resources do jogo | OK. Observação: `tools/sinalizacao/` está fora do git (untracked) |
| 3 (rabiola na loja) | Comprar: `Equip.PorRabiolaNaPipa` põe a rabiola na pipa equipada, mesma uid/skin/tamanho (`Equipamento.cs:434-456`; `Inventario.cs:1270-1274`). Só fica na bag se a pipa não está com o jogador ou se a diferença de nível passa de 1 (regra do jogo), com aviso. Tamanho máximo: cartão "Rabiola já no tamanho máximo" (`Inventario.cs:383-386`). Abas: 7 × 76 px + 6 × 8 = 580 (`InventarioRodas.cs:29`). Online: rota `equip_aumentar_rabiola` (`main.ts:35`, `equip_servicos.ts:202+`) e campo `rabiola` no `ItemEq` (`equip.ts:20-21`) | **DEFEITO (ver abaixo)** |

## Defeito que continua: item 3

**Onde:** `JogoEquipamento.cs:216-220` (pipa-modelo) junto com `Pipa.cs:349` e `:358-360`.

**O que acontece:**
- Na pipa-modelo **com cauda própria** (`PipasModelos.TemCauda(modelo) == true`), a pipa fica com `pipa.tail = false`.
- `pipa.ComprimentoRabiola(LacosRabiola(p))` só muda a rabiola de fitas (`rabiola.Comprimento`), que está desligada nessa pipa.
- O que o jogador vê no céu é a cauda com física (`CaudaModelo` / `CaudaFisica`), e ela **não muda de tamanho**.
- "Aumentar a rabiola" nessas pipas só faz `FirmezaDaRabiola` (+6% de estabilidade). Cobra 50 RC, e o texto promete que "a pipa fica mais firme no vento".

**Por que reprova:** o Eduardo pediu "opção de aumentar o tamanho dela". O tamanho precisa aparecer na pipa que o jogador está usando.

**O que mudar (uma das duas):**
- (a) O tamanho vale também na cauda com física da pipa-modelo: comprimento ou número de segmentos da `CaudaFisica` proporcional a curta/média/longa (14/21/30).
- (b) A loja **não oferece** "Aumentar" quando a pipa equipada tem cauda própria. Mostrar o cartão com o aviso "esta pipa tem cauda própria".

Para o Eduardo, (a) é o que cumpre o pedido.

## Pendente para o Play (Etapa 2)
Itens 3, 4, 17a, 17b e 18: fazer a ação de verdade no Play.
- comprar a rabiola e aumentar;
- completar a linha e somar 3 rolinhos;
- enroscar no fio, ver o mapa e o minimapa, ir ao quarto, voltar e jogar o réu.

## Atualização 12/12, ~01:10 (conferência do que o corretor disse)
- **HEAD (`ae30f48f0`)**: `JogoEquipamento.cs` compila na ordem certa. `LacosRabiola` está na linha 281, `CorPipaEquipada()` na 284 com o `{` logo depois, e `AtualizarMarcasPoste()` na 335, antes de `if (!pipaCaida) return;` (336). Também estão no HEAD:
  - item 4: sem "resgatar a pipa" direto e com `GarantirPendurada` (`JogoAparar.cs:109`, `:114`);
  - item 17b: `Cheio`/`CompletarLinha`/venda (`Equipamento.cs:514`, `:521`, `:668`) e loja (`Inventario.cs:358-359`);
  - item 17a: linha solta na mão (`JogoCenasLoja.cs:1190`).

  **Confirmado: 4, 17a, 17b e 18 estão no HEAD.**
- **Item 3 (cauda com física)**: `CaudaFisica.FatorComprimento` (`CaudaFisica.cs:69`, `:297`), ligado em `Pipa.cs:300`, `:355`, `:1734` e `:1970`. A prova `item03_cauda_curta_x_longa.png` mostra a cauda da pipa-modelo visivelmente mais comprida na "longa". **Mas isso ainda NÃO está no HEAD.** Estão na cópia de trabalho e não foram gravados:
  - `CaudaFisica.cs` (+188), `Pipa.cs` (+303), `PipasModelos.cs` (+106), `Inventario.cs` (+167), `JogoEquipamento.cs` (+26);
  - o servidor (`equip.ts`, `equip_montar.ts`, `equip_servicos.ts`, `main.ts`).

  Aceito só depois do commit e do Play.
- **Editor.log** (12/12 01:08): 0 `error CS`.
