# Item 07 — pouso planando entorta as pernas — RELATÓRIO DA CORREÇÃO (02/12/2026)

## O pedido
> "Pouso planando ta bugando as pernas.mp4" — "olha o que ta acontecendo com as pernas do jogador quando ele ta planando e chega ao
> chão, completamente bugado, ta distorcendo as pernas, tem que arrumar essa porra."

## Causa (da ANALISE.md, conferida de novo no código)
`PesNoChao.cs` (IK dos pés do avatar do jogador): quando o IK desliga (`peso <= 0`, no voo do planador) ele zerava só `offQuadril` e
`baseAnt`. Ficavam guardados o chão da laje de onde o jogador pulou (`chaoE/D`, `temChaoE/D = true`), `antE/D`, `apoioE/D`, `normalE/D`.
Ao religar na rua, `AcharChao` suavizava do chão velho (metros acima) para o novo, 26 % por quadro: o alvo do pé ficava acima do
quadril e o `IK.DoisOssos` fechava o joelho até ~180° (solas na altura da cabeça, 6,72–6,75 s do vídeo). Nada limitava o joelho.

## O que foi feito (só `PesNoChao.cs`, os 3 itens da análise; nada em `Planador.cs` nem em `IK.DoisOssos`)
1. **Ao desligar, esquece a memória**: no ramo `peso <= 0` do `LateUpdateIK`: `temChaoE = temChaoD = false`, `normalE/D = up`,
   `apoioE = apoioD = 1`, `minRelE/D = NaN`, `tRel = 0`, `religar = true`. No 1º quadro com `peso > 0`: `antE/D = posição atual dos pés`
   antes do `ApoioPorVelocidade`. Com `tem = false` o `AcharChao` já usa o chão real na hora (caminho que já existia).
2. **Trava do chão do pé** (`NaFaixa`): depois de suavizar, nos dois ramos do `AcharChao`, o chão fica em
   `[baseY − desceMax − 0,03 ; baseY + sobeMax + 0,03]` — a mesma faixa que o `PisoEm` aceita. Contador público
   `chaoForaDaFaixa` (aparece no `depuracao`); com o item 1 tem de ficar 0 (contra regressão).
3. **LEI do joelho 0…140°** no `Perna(...)`: o alvo do pé nunca fica mais perto da coxa do que a perna alcança com o joelho a 140°
   (ângulo interno 40°, `JOELHO_MAX_GRAUS_INTERNO`), nem acima da coxa:
   `alvo.y = min(alvo.y, coxa.y − sqrt(max(0, dMin² − hx² − hz²)))`, `dMin² = la² + lb² − 2·la·lb·cos 40°`.
   Só age quando o alvo passaria do limite (andar, correr e escada não chegam a 140°: ficam iguais).

## Conferência POR CÁLCULO (lei so-codigo-sem-medir: sem Play, sem medir no Unity)
`conta_ik.py` (nesta pasta) refaz em Python a conta do `LateUpdateIK`/`AcharChao`/`Perna` e do `IK.DoisOssos` no pouso (IK religando
na rua com o chão guardado da laje, 60 quadros/s). Saída em `conta_ik.txt`.

| | joelho máximo | quadros com o pé acima da coxa | chão preso pela faixa |
|---|---|---|---|
| ANTES (código de hoje), varredura quedas 0,5…14 m × coxa/canela 0,30…0,48 m × pé 0…0,3 m à frente | **179,7°** | **874** | — |
| DEPOIS (itens 1+2+3) | **37,6°** | **0** | **0** |
| Só o item 3 (memória velha mantida de propósito) | **140,0°** (no limite da lei) | **0** | — |

Caso do vídeo (queda 4 m, coxa 0,42, canela 0,42): ANTES o chão do pé começa 2,96 m acima da rua e leva ~15 quadros para chegar;
DEPOIS o chão é a rua desde o 1º quadro. Tornozelo: não é tocado por esta correção; continua preso a −34…+19° em todo quadro pelo
`LimitarTornozelos` (roda depois do IK, no mesmo `LateUpdate`, e de novo no `LimiteTornozeloJogador`).

## Arquivos alterados
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs`
- `tools/pedidos_2026-12-01/07_pouso_planando/conta_ik.py`, `conta_ik.txt`, `conta_regressao.py`, `conta_regressao.txt`, `RELATORIO.md`, `prep/PesNoChao.cs` (cópia preparada) e
  `prep/PesNoChao.cs.orig` (original de antes, para desfazer)

## Regressão — conferida POR CÁLCULO (riscos da análise), `conta_regressao.py` → `conta_regressao.txt`
- **(a) 1º passo depois do pouso (`minRelE/D = NaN`, `tRel = 0`)**: `CorrRel` não é chamado em lugar nenhum; `minRel` só é escrito
  (aprendizado), nunca entra no alvo do pé → zerar muda **0,0 mm**. Erro do chão sob o pé no 1º passo: pousando 4 m abaixo,
  antes até 2963 mm, **depois 0,0 mm** (lei de contato ≤ 8 mm: OK); pousando no mesmo nível, 0 mm antes e depois.
- **(b) sentar/levantar** (IK desliga e religa no mesmo piso, com e sem malha visual): chão **idêntico ao antigo (0,0 mm)**, NaFaixa
  preso **0** quadros. **Escada andando** (espelho 0,15/0,18/0,20 m, subindo e descendo) e **meio-fio ±0,2 m** andando e correndo:
  chão idêntico ao antigo (0,0 mm), **0** quadros presos. **Escada correndo descendo**: idêntico, 0 presos.
  **Escada correndo subindo (espelho 0,18–0,20)**: o NaFaixa age (203 quadros), porque a suavização antiga (18/s) fica até 250,6 mm
  ABAIXO do degrau real com a cápsula subindo ~4 m/s (pé afundando no degrau no código de hoje). Com a trava o chão fica até 204,8 mm
  do degrau: mais perto, e nunca passa para o outro lado (0 quadros). Ou seja, onde age, só reduz um erro que já existia; não piora nada.
- **(c) andar e correr**: flexão do joelho lida das curvas `Lower Leg Stretch` dos clipes em disco (bate com os geradores do Blender:
  andar 74/70°, subir escada 104/107°, descer 123/122°): `andar_jogador` ≤ 77,6°, `andar` ≤ 73,6°, `correr` ≤ 126,1°,
  `subir_escada` ≤ 106,7°, `descer_escada` ≤ 123,2°, `idle` ≤ 22,8° → todos < 140°: **a trava do joelho não age** na locomoção.

Nada fica para o Eduardo conferir: todos os riscos da análise foram fechados pela conta acima.

## Aplicação no Unity (02/12, 08:36–08:40, trava do editor + trava do arquivo, editor fora do Play)
- Original conferido por md5 antes de copiar (ninguém tinha mexido); aplicado 08:37:01; compilação terminou 08:39:38.
- **0 `error CS` em `PesNoChao.cs`.** A mesma compilação deu 33 erros em OUTROS arquivos, todos do item 04 (baú), que está no meio
  da edição com as travas de arquivo dele: `Historia/Equipamento.cs` (12), `Demo/Inventario.cs` (9), `JogoReu.cs` (9),
  `JogoAparar.cs` (3) — `Equip.CabeNoBau`, `CapacidadeBau`, `EspacosBau`, `nivelBau` ainda não existem. Não são meus e não mexi neles.
  Enquanto o item 04 não fechar, o Unity não carrega nenhuma mudança nova (inclusive esta).
- `git status PipaVerse-Unity63/ProjectSettings`: sem mudança.
- Sem Play, sem prints, sem medir no Unity (correção do coordenador, lei so-codigo-sem-medir). O script de prova em Play que eu tinha
  começado a preparar (`tools/ue/rs/l07_prova.cs`) foi APAGADO sem ter rodado; nenhum Play foi aberto por mim.

## Status
**APLICADO E COMPILADO (0 error CS no PesNoChao.cs)** — o projeto só fica com 0 erros no total quando o item 04 terminar o dele.
