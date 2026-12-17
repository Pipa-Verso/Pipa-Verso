# T4: pipas apagadas que ainda estavam na loja e no inventário (18/11/2026)

## Causa
Em 11/11 a pipa de 2 varetas (clássica, comprida, raia e losangos) foi apagada, mas o catálogo fixo (`Catalogo.Itens`, em `Scripts/Demo/EstadoDemo.cs`) ficou com 12 skins que eram essa pipa antiga:
- tingida: Skin Verde, Sol, Céu e Fogo;
- impermeável de 18/10: Pipa de plástico vermelha, azul, amarela e fumê; Pipa de tecido vermelha, azul, verde e bicolor.

A loja lista toda skin com preço, então elas continuavam à venda. O save também guardava essas skins na coleção e na pipa equipada.

## O que mudou
- **`Scripts/Demo/EstadoDemo.cs`**
  - As 12 skins saíram do catálogo, junto com o `Imperm(...)` e a `PrecoPipaImpermeavel`.
  - Novo `Catalogo.SkinsRemovidas`, com o id e o valor de cada skin: as 12 de agora e os 5 losangos apagados em 11/11.
  - Novo `EstadoDemo.LimparPipasRemovidas()`, chamado em `Carregar()`. Ele tira a skin da coleção, da pipa (que volta à quadrada de papel), da lista antiga `itens` e do `pipaModelo`.
  - O valor volta em Reelo Coins uma vez só (transação `t4_devolve_<id>`).
  - Skin com id que nenhum catálogo conhece também sai, mas sem valor e só se o catálogo das pipas-modelo carregou.
  - A migração do save antigo não recria mais as skins Verde/Sol/Céu/Fogo.
- **`Scripts/Demo/Inventario.cs`**: uma linha. Quando houve devolução, a loja ou a bag mostra uma vez "Algumas pipas antigas saíram da Reelo Pipas: você recebeu N Reelo Coins de volta."
- **`Resources/PipasModelos/npc_distribuicao.json`**: `excluirNpc` estava cheio dos 5 losangos apagados e ficou vazio.
- **`tools/ue/rs`**: apaguei `pipa_imperm_fotos.cs`, `pipa_imperm_fotos_painel.cs`, `pipa_imperm_listar.cs` e `pipa_imperm_loja.cs`, que eram testes das skins apagadas.
- Cópias de antes: `tools/pedidos_2026-11-18/t4/antes/`. A lista para a T5 está em `tools/pedidos_2026-11-18/t4/lista_removidas.txt`.

## O que ficou (tem modelo)
- `pipa_branca` (aparência padrão): a quadrada fina de `Resources/PipaRealista`. Também ficam a quadrada grossa e a rasgada.
- As 44 pipas-modelo de `Resources/PipasModelos`, todas com prefab e glb:
  - 16 quadradas: `Raia_*` e `Plastico_*`.
  - 28 personalizadas: deltas, arcos, borboletas etc. O Eduardo mandou manter em 11/11 ("pouco usadas pelos NPCs").

## Prova no Play (11:09–11:14, save de teste, o save dele devolvido)
- **Save antigo de teste**: 450 RC; skins Céu, Plástico azul, Losango chevron, Tecido bicolor (equipada) e Raia cruz azul; `pipa_fogo` em `itens`.
  - Depois de carregar: 8750 RC (+8300, a conta bate).
  - Ficou só a `pipa_modelo_raia_cruz_azul`, a pipa equipada voltou para skin "" e papel, sem erro e sem item fantasma.
  - Log: `[Save] T4: skins apagadas tiradas do save (...); devolvidos 8300 Reelo Coins.`
- **Catálogo**: 44 pipas-modelo, nenhum prefab faltando, 0 skins sem modelo à venda, 0 ids apagados.
- **Reelo Pipas**:
  - Aba "Pipas e peças": 75 cartões, nenhum sem ícone e nenhum nome das pipas apagadas.
  - Aba "Manobras": 14 cartões, todos com ícone.
- **Bag**: as abas Itens, Manobras bike, skate e pipa, todos os cartões com ícone. A "Pipa branca" aparece como a quadrada.
- **Fotos** em `production/qa/evidence/pedidos_2026-11-18/`:
  - `t4_loja_pipas_loja_1..8.png`, `t4_loja_pipas_manobras_1..2.png`;
  - `t4_bag_*.png`;
  - `t4_cena_loja_pipas*.png`: o balcão da loja, como no vídeo.
- Relatório completo: `tools/pedidos_2026-11-18/t4/prova.txt`.
- **Save do Eduardo**: devolvido e conferido com `cmp`; md5 5e2f9d40… (e o .bak 62928e1b…).

## Onde procurei
- `Assets/PipaVerse/Scripts` (todos os .cs) e `Assets/PipaVerse/Resources` (json, txt, asset e prefab), com `git grep --untracked`.
- Nomes de arquivo do projeto inteiro (rastreados e não rastreados).
- `tools/ue/rs`, `tools/online` e o build `globalgamemanagers` (é só o build antigo; o coordenador refaz).
- Recompensas, baús (`Equip.GerarOfertas`, sem skins), missões, diárias e NPCs: nenhum dá essas skins.
- "Skin Céu" e "Skin Fogo" só existiam no `EstadoDemo.cs`. O `JogoDicaPipaCeu.cs` é outra coisa: a dica "pipa no céu".

## O que sobrou (fora do jogo, para decidir)
1. **Servidor online (Nakama), ainda não está no ar**: `tools/online/servidor/modulo/dados/catalogo.json` e `dados/skins_pipa.json` ainda têm as 12 skins.
   - O `catalogo.json` é gerado do `EstadoDemo.cs` por `ferramentas/catalogo_do_jogo.py`.
   - O teste `testes/integracao.js` usa `pipa_verde`, `pipa_sol` e `pipa_plastico_azul` com saldos exatos (cerca de 40 conferências).
   - Não mexi: regerar o catálogo sem refazer o teste quebraria a suíte. Isso fica para a sessão do online.
2. Os 8 quadros de plástico e tecido no painel da Reelo Pipas, dentro da cena (`PipaDecorativa`), são decoração com o modelo da quadrada. Não mexi porque exigiria regravar a ReeloCity.
3. Os materiais `Impermeavel/mat/Pipa_*_quadrada` e `_classica` continuam. Eles servem às pipas-modelo de plástico e nylon (chuva) e ao planador.
4. Os `chuva_teste_final*.cs` citam `pipa_plastico_azul`, mas não quebram: se o item não existe, usam o material Plástico.
