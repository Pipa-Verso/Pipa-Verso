# T7: as 12 skins da pipa de 2 varetas saem do servidor online (18/11/2026)

O pedido foi o "Sim" do Eduardo. A T4 tirou as 12 skins do jogo (Skin Verde/Sol/Céu/Fogo, plástico ×4 e tecido ×4), e agora elas saem também do servidor (Nakama). As 28 pipas personalizadas e as 16 quadradas continuam.

## Causa
- O `catalogo.json` do servidor era gerado de uma cópia antiga do `EstadoDemo.cs`.
- O `skins_pipa.json` listava o material das 12 skins.
- O `integracao.js` comprava `pipa_verde`, `pipa_sol`, `pipa_tecido_azul` e `pipa_plastico_azul`, com saldos exatos.
- **O servidor já não ligava antes desta tarefa.** A rodada de teste anterior está em `tools/pedidos_2026-11-18/t7_catalogo_servidor/teste_antes.txt`. A T5 baixou as pipas-modelo para 25% do preço (260 a 950 RC), e o servidor exigia no mínimo 1000 por skin (`precoMinimo` / `Equip.PrecoSkinBasica`). O erro era `skins: pipa_modelo_leao abaixo do preço mínimo de 1000`. O teste também ainda esperava o Delta Leão a 3600.

## O que mudou (cópias em `tools/pedidos_2026-11-18/t7_catalogo_servidor/antes/`)
- `tools/online/servidor/modulo/ferramentas/catalogo_do_jogo.py`:
  - não procura mais o `Imperm(...)`, que foi apagado;
  - inclui as 44 pipas-modelo de `Resources/PipasModelos/catalogo.json` com o preço do jogo, como faz o `PipasModelos.AdicionarAoCatalogo`. Assim a loja e a troca do servidor enxergam as skins que o jogo vende;
  - **para com erro** se algum id de `Catalogo.SkinsRemovidas` (17 ids: as 12 skins e os 5 losangos) aparecer no catálogo.
- `modulo/dados/catalogo.json`: regerado com 59 itens (15 do `Catalogo.Itens` e 44 pipas-modelo). Nenhuma das 12 skins ficou.
- `modulo/dados/skins_pipa.json`: `materiais` ficou vazio. O `precoMinimo` passou de 1000 para 1, para seguir o preço do jogo da T5; ele só barra skin sem preço.
- `modulo/src/equip_servicos.ts`: só o comentário da regra do preço mínimo mudou.
- `modulo/testes/integracao.js`:
  - as skins do teste agora são pipas-modelo: Delta Verde 950, Delta Azul 950, Raia Estrela Laranja 410 (papel), Pássaro 650, Raia Estrela Roxa 400 e Delta Leão 900;
  - recompensas e saldos foram recalculados, e nenhuma conferência foi desligada;
  - conferências novas: as 12 skins apagadas são recusadas em `loja_comprar` e em `pipa_skin_comprar`, e uma skin apagada não se equipa nem se aplica.
- O `build/` foi regerado pelo próprio teste (`npm run build`).
- Busca pelos 12 ids em `tools/online/servidor/`: sobram só a lista `SKINS_APAGADAS` do teste e os ids usados de propósito nas conferências de recusa. Também aparecem em `tools/online/unity_diarias/` e nas pastas `tools/online/antes_*`. Essas são cópias antigas do jogo e backups, não o servidor, e não mexi nelas.

## Devolução de compras no servidor: não precisa agora
O servidor guarda `inv.itens`, `equip.skins` e o visual. Mesmo assim, ninguém comprou de verdade:
- o cliente online do jogo ainda não está no Unity (não há `ClienteServidor`/`ContaOnline` em `Assets`);
- o servidor de teste na Vultr só tem contas criadas pelo `integracao.js`/`testar_servidor.sh`;
- nada foi publicado nesta tarefa, e o módulo da Vultr continua o antigo.

Se no futuro uma conta real tiver uma dessas skins, ela fica inerte: o catálogo não a conhece, então ela não se vende nem se troca. Antes de abrir para jogadores, dá para fazer a devolução `t4_devolve_<id>` no `lerInventario`.

## Resultado do teste local (`bash modulo/testes/rodar_local.sh`: Nakama 3.41 + PostgreSQL em C:\pvteste)
- Antes: `Nakama não ligou` (preço mínimo 1000).
- Depois: **335 de 335 conferências passaram** (rc=0). O log do Nakama mostra `catálogo: 59 itens` e `skins de pipa: 44`. A saída completa está em `tools/pedidos_2026-11-18/t7_catalogo_servidor/teste_depois.txt`.
- Não houve deploy nem acesso à Vultr, e não fiz commit.

## O que sobrou
- **Decisão do Eduardo:** o servidor tinha a regra "skin mínima de 1000 Coins" (`Equip.PrecoSkinBasica = 1000`, que ainda existe em `Historia/Equipamento.cs:122`). Ela foi trocada pelo preço do jogo (260 a 950). Se ele quiser o piso de 1000 de volta, quem tem que mudar é o preço do jogo (T5).
- Publicar na Vultr (`deploy/atualizar_modulo.sh`) só quando ele mandar.
