# T15: nome de quem fala em tinta na etiqueta laranja (18/11/2026)

**Pedido do Eduardo:** "Pode trocar". O nome na etiqueta laranja (#ff9d45) dos cartões de fala estava em branco, com contraste de 2,1:1. Passou para a cor **tinta** da paleta Pipaverso (#26253a, `Pv.Tinta`). O fundo laranja e o resto do cartão não mudaram.

## O que mudou
Foi trocada só a cor do texto `quem`, de `Color.white` para `Pv.Tinta`, com uma edição pontual em cada lugar:

| Arquivo | Cartão |
|---|---|
| `Scripts/Demo/Dialogo.cs` (linha 91) | `dialogo`: cartão de baixo, com Continuar e com as perguntas de 2 respostas |
| `Scripts/Demo/Dialogo.cs` (linha 114) | `fala_canto`: fala do Digo e dos personagens da história |
| `Scripts/Historia/EscolhaUI.cs` (linha 40) | `escolha_historia`: escolhas da história |
| `Scripts/UI/BalaoCartoon.cs` (linha 163) | balão dos moradores em cima da cabeça, que usa a mesma etiqueta |

- O `HudUI.cs` não tem etiqueta de nome, por isso ficou sem mudança.
- As edições foram feitas com a trava `tools/.trava_codigo`.
- O `BalaoCartoon.cs` manteve o final de linha CRLF.
- As cópias de antes estão em `tools/pedidos_2026-11-18b/t15_nome_balao/antes/`.

## Prova no Play
O teste foi na cidade (ReeloCity), em modo livre, a 1920x1080.
- Script do Play: `tools/ue/rs/t15_prova.cs`.
- Script que mede os pixels: `tools/pedidos_2026-11-18b/t15_nome_balao/medir_contraste.py`.
- Resultados: `prova_resumo.txt` e `contraste_pixels.txt`.

| Cartão | Cor no componente | Pixels: fundo × texto | Contraste medido |
|---|---|---|---|
| Fala do Digo (`fala_canto`) | #26253A | #ff9d45 × #26263b | **7,14:1** |
| Cartão de baixo, "Seu Zé da Banca" | #26253A | #ff9d45 × #26263b | **7,14:1** |
| Escolha da história, "Digo" | #26253A | #ff9d45 × #26263b | **7,14:1** |
| Balão de morador, "Marreco" | #26253A | #ff9d45 × #26263b | **7,14:1** |

- **Antes:** o branco dava 2,07:1. **Teórico agora:** 7,22:1. Os quatro cartões passam no AA para texto normal (4,5:1).
- **Fotos:** ficam em `production/qa/evidence/pedidos_2026-11-18b/t15/`.
  - Cena: `t15_digo_fala_canto_1920x1080.png`.
  - Zoom da etiqueta do Digo: `..._zoom_etiqueta.png`.
  - Zoom das outras três: `t15_zoom_outros_cartoes.png`.
- **Nas fotos ampliadas** as letras ficam nítidas, sem contorno branco, e o fundo laranja está igual.
- **Save do Eduardo:** intacto. O md5 é 5e2f9d401ff689a8586e90df1911060b, e o `cmp` deu igual à cópia de antes.
- **Travas:** a do Unity e a de código foram soltas. O editor ficou fora do Play.

## Observações
- O `git status` mostra arquivos de `ProjectSettings` alterados: NavMeshAreas, ProjectSettings, Quality, Timeline e VersionControl. A T15 não mexeu neles. O coordenador deve conferir antes da build.
- Não fiz commit nem build.
