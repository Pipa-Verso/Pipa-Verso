# T12: legenda do diálogo embaixo, alinhada ao GPS (18/11/2026)

**Pedido do Eduardo:** "Essa legenda ai tem que ficar em baixo centralizado na horizontal com o gps e na vertical com toda a tela." A foto dele está em `foto_eduardo.png`.

## Causa
A fala do Digo e dos personagens da história, quando o personagem está longe ou fora da missão, abre no cartão `fala_canto` do `Demo/Dialogo.cs`. Esse cartão fica no alto à direita (decisão de 17/10), por cima do Réelo Rubi e do HUD.

O cartão de baixo (`dialogo`, com o botão Continuar) já ficava embaixo, mas com a **base** na linha da base do GPS, e não com o centro.

## O que mudou
### `Scripts/UI/HudUI.cs`
- A pilha do rodapé ganhou o `fala_canto`. A ordem ficou `dialogo`, `fala_canto`, `escolha_historia` e depois o resto.
- O cartão de fala que abre a pilha fica com o **centro na altura do centro do GPS** (`CENTRO_GPS_Y = 16 + 168/2 = 100` un.) e no meio da largura da tela.
- Prompt, dicas, missão e avisos continuam empilhados por cima dele, sem sobrepor.
- Novos: `CENTRO_GPS_Y` e `BaseFalaNoGps(altura)`.

### `Scripts/Demo/Dialogo.cs`
- O `fala_canto` agora é ancorado embaixo, no centro.
- Largura de 430 para 560 e letra de 16 para 18, a mesma do cartão de baixo, para ler como legenda.
- A posição é recalculada pela altura do texto.

Vale para tudo o que passa pelo `Dialogo`: Digo, personagens da história, missões, perguntas e escolhas da história. Os balões dos moradores (`BalaoCartoon`) continuam em cima da cabeça.

As cópias de antes estão em `tools/pedidos_2026-11-18b/t12_legenda_baixo/antes/`. A prova está em `tools/ue/rs/t12_prova.cs`.

## Prova no Play
Teste feito na cidade (ReeloCity), em modo livre, em 5 resoluções. As medidas estão em `tools/pedidos_2026-11-18b/t12_legenda_baixo/prova_resumo.txt` e as fotos em `production/qa/evidence/pedidos_2026-11-18b/t12/`.

| Resolução | Cartão | Centro × centro da tela (Δx) | Centro × centro do GPS (Δy) | Folga até o GPS | Folga até o arco das manobras |
|---|---|---|---|---|---|
| 1920x1080 | fala do Digo | 0,0 px | 0,0 px | 257 px | 168 px |
| 1920x1080 | com Continuar | 0,0 | 0,0 | 167 | 78 |
| 1600x900 | fala do Digo | 0,0 | 0,0 | 214 | 140 |
| 1600x900 | com Continuar | 0,0 | 0,0 | 139 | 65 |
| 1366x768 | fala do Digo | 0,0 | 0,0 | 183 | 120 |
| 1366x768 | com Continuar | 0,0 | 0,0 | 119 | 56 |
| 1680x1050 (16:10) | fala do Digo | 0,0 | 0,0 | 224 | 147 |
| 1680x1050 (16:10) | com Continuar | 0,0 | 0,0 | 146 | 68 |
| 1024x768 (4:3) | fala do Digo | 0,0 | 0,0 | 137 | 90 |
| 1024x768 (4:3) | com Continuar | 0,0 | 0,0 | 89 | 42 |

- **Nada do HUD fica por baixo do cartão** em nenhuma das 10 medidas.
- **Arco das manobras:** foi ligado só durante a medida e não encosta em nenhuma resolução.
- **Texto cortado:** o medidor acusou 1 caso, no cartão com Continuar em 1366x768. Na foto o texto aparece inteiro, em 2 linhas, então foi falso positivo do medidor.
- **Save do Eduardo:** intacto. O md5 é 5e2f9d401ff689a8586e90df1911060b antes e depois, e o `cmp` deu igual.
- **Travas:** a do Unity e a de código foram soltas.

## Conferência de design (design-critique)
- **Hierarquia:** a fala agora lê como legenda, embaixo e no centro, sem competir com o placar (Rubi/Coin) nem com o vento e o relógio. O nome na etiqueta laranja vem antes do texto.
- **Contraste:** o texto em tinta sobre o papel dá 14,3:1, e o "E continuar" em cinza sobre o papel dá 5,8:1. Os dois passam no AA.
- **Etiqueta do nome:** o branco sobre o laranja #ff9d45 dá **2,1:1**, abaixo de 3:1 até para texto grande. Não mexi, porque é a identidade visual aprovada. Se o Eduardo quiser, dá para trocar o texto para tinta (7,2:1).
- **Legibilidade:** com letra 18 e cartão de 560 un., cabem até cerca de 60 caracteres por linha, e as falas longas ficam em 2 linhas.

## O que sobrou
- O seletor de manobras (só abre com a tecla da vaga vazia, e o diálogo bloqueia as teclas) pode cobrir o cartão se já estiver aberto quando a fala começa. Isso já acontecia antes.
- O enquadramento da câmera de conversa não mudou. O cartão com Continuar subiu 17 un. (base de 16 para 33).
- Não fiz commit nem build.
