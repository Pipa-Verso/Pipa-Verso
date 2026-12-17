# Item 4 — disputas e pipas dos NPCs (b_disputa) — 06/12/2026

Cópias editadas em `b_disputa/Assets/PipaVerse/...`; originais em `b_disputa/antes/Assets/PipaVerse/...`.
Nada foi gravado em PipaVerse-Unity63/Assets, Unity não foi aberto, nada foi compilado. Conferência só por leitura
(chaves/parênteses balanceados, nomes das APIs conferidos nas classes do projeto). EspacoPipas.cs não precisou mudar
(LINHA_USO_MIN já é 30 m: as crianças empinam com ≥ 30 m de linha).

## Arquivos mudados (8) — `git diff --no-index --stat antes/Assets Assets`: +303 / −21

| Arquivo | O que mudou |
|---|---|
| Resources/ajustes_corte_linha.json | +15 campos novos (abaixo), JSON validado |
| Scripts/AjustesCorteLinha.cs | campos: `linhaMinCorte=30`, `derivaCortada=0,45`, `quedaMaxCortada=4`, `impulsoCortada=2`, `alturaImpulsoCortada=30`, `fracaoMinEmbolar=0,03`, `fracaoMaxEmbolar=0,97`, `distMaxNoEmbolar=3`, `velMaxCortada=60`, `raioPousoPerto=15`, `velRecolherJogador=3`, `velRecolherNpc=15`, `fioCheioM=20`, `alfaMinLinhaNpc=0,55`, `rotuloQuadrosOclusao=6` |
| Scripts/CombateLinha.cs | `LinhaAcima(p)`, `AcimaDoMinimo(a,b)` (static, públicas), `SoltarAbaixoMin`, `PassagensAbaixoMin`, `LogCorte(...)` |
| Scripts/Demo/Missao.cs | :589 corte roteirizado, :722 escolha de cortador/vítima, desistência de 45 s, log `[Missao] no ar` |
| Scripts/Rival.cs | :141 Pegar() só fora da vista; :170 caça só acima do mínimo |
| Scripts/Pipa.cs | recolher pela config, impulso/queda/deriva da cortada, embolar sem pulo, proteção do NaN, alfa/fio da linha, `CorpoAMostra`, `[Avoada]` |
| Scripts/PipaNaCidade.cs | `PousoPerto` (15 m antes de 40 m), PousouAvoada no caminho "passou do chão" |
| Scripts/UI/MetrosPipa.cs | rótulo só com corpo desenhado e sem cenário na frente (raio em cache a cada 6 quadros), log `[MetrosPipa]` |

## Por que cada mudança

1. **Corte só acima de 30 m de LINHA (jogador e NPCs).** `CombateLinha.LinhaAcima` compara o número do rótulo
   (`RoundToInt(lineLength) >= linhaMinCorte`, ou seja, "30 m" na etiqueta já vale). `AcimaDoMinimo` = as duas pipas.
   Onde entra:
   - laço de pares: abaixo do mínimo as linhas **passam** (nenhum nó, nenhum desgaste); se uma estava engatada na outra, solta;
   - `Cruzavel` (nada entra no registro de cruzados abaixo do mínimo);
   - `Contato` (topPode/baixoPode = falso → sem desgaste);
   - `Forcar` e `PassoCruzados` (quem recolheu para baixo de 30 m sai do cruzamento **sem** corte; recolher não corta abaixo);
   - `Arrebentar`: trava final; nenhum caminho do combate corta abaixo do mínimo;
   - Missao.cs:589 (corte roteirizado que "cede" aos 14 s) e :722 (cortador/vítima só entre pipas acima do mínimo; era > 15 m);
   - Rival.cs:170 (a criança só caça a pipa do jogador com as duas linhas acima do mínimo; era > 18 m).
   - Procurei todos os `.Cortar(`: o único que sobra é **JogoCapitulo2Desafio.cs:225** (o corte forçado da pipa do jogador aos 30 s,
     no desafio do Cap. 2), que **não é meu arquivo**. Lá também: as pipas do desafio têm alcance 18–30 m e altura 14–22 m
     (linha ~23–37 m), então algumas ficam abaixo de 30 m e, com a regra nova, o `combateDesafio` não corta essas. **Decisão para o
     coordenador / Eduardo:** aplicar a regra lá também (`&& CombateLinha.AcimaDoMinimo(...)` na linha 225 e alcance mínimo das
     pipas do desafio ≥ 30 m), ou deixar o desafio fora da regra.
2. **Pipa enroscada não pula** (Pipa.cs `EmbolarNaLinha`): fração real do cruzamento limitada a 0,03–0,97 (era mín. 0,35, ou 0,12
   para aparar) e, no corte (`Embolar`), se o nó na linha de quem ganhou ficar a mais de 3 m da pipa, ela **não embola, avoa**
   (log `[Avoada] ... não embolou: nó a X m`). `ApararNoAr` (a linha do jogador pegando a sobra de uma avoada) segue sem o limite de
   3 m (o nó fica no pedaço de linha dela, até 15 m); ver pendências.
3. **Pipa cortada cai perto.** `PassoCortada`: na horizontal busca `vento × derivaCortada` (0,45; era o vento inteiro);
   `quedaMaxCortada` 2,5 → 4 m/s; `Cortar`: impulso `impulsoCortada × clamp01(h/alturaImpulsoCortada)`, com h acima da mão (era +2 m/s
   sempre). Conta: D ≈ h × 0,45 × V / 4 (h 30 m, vento 5 m/s, cerca de 17 m). `PousoNaCidade` (pipa do jogador): primeiro o chão alcançável a
   até 15 m (`PousoPerto`: o ponto de NavMesh mais perto e, se não serve, 8 direções a 7,5 e 15 m, o mais perto que serve), só
   depois os 40 m e o `PontoAPe`.
4. **Rótulo de metros só com a pipa visível** (MetrosPipa.cs): `NoCeu` exige `Pipa.CorpoAMostra` (corpo montado, não descarregada,
   objeto ativo) e um raio câmera → pipa contra `Tri.MascaraCenario` (a camada das pipas fica de fora; para 1,2 m antes da pipa),
   guardado por pipa e refeito a cada `rotuloQuadrosOclusao` (6) quadros. Oculta = sem rótulo e o `ceuEm` não renova: ao
   reaparecer, só volta depois de `APARECE_S` (0,6 s). Assim o rótulo não pisca.
5. **Linha mais visível com a mesma grossura**: `FIO_CHEIO_M` 8 → 20 (padrão; o valor em uso é `fioCheioM` da config);
   `AlfaMinLinha` agora −1 = config `alfaMinLinhaNpc` (0,3 → 0,55). A pipa do jogador continua com o valor que o Jogo põe
   (0,7, AjustesPipaJogador). `LinhaPx` (1 px) não mudou.
6. **Desistência de 45 s** (Missao.cs ~:691): só recolhe a pipa se ela estiver fora da vista (`GTA4.VistaCamera.Escondido(pos, 25)`)
   ou já guardada; à vista, a criança segue tentando. O mesmo vale para o Pegar() do Rival (Rival.cs:141), que também fazia a pipa
   do chão sumir na frente do jogador.
   **NaN**: `ConferirConta` depois da integração e da colisão em `PassoCortada` e no fim de `PassoEmbolada`, mais a checagem do
   vento: posição e velocidade têm de ser finitas e |v| ≤ `velMaxCortada` (60 m/s; o arrasto quadrático só diverge com velocidade
   enorme, cerca de 480 m/s com passo de 1/240 s, então alguma etapa injeta velocidade). Na 1ª ocorrência sai
   `[Pipa] NaN/explosão na cortada em '<etapa>': dono, estado, pos antes/depois, vel antes/depois, passo, vento, embolada, noFixo...`
   e o passo volta ao estado anterior com a velocidade limitada. O `Valida()` antigo continua como última rede.
7. **Recolher a 3 m/s** (Pipa.cs:582): `lineLength -= VelRecolher * dt`. `VelRecolher` = campo `velRecolher` da pipa (> 0) ou a
   config: pipa não "leve" (a do jogador, a única não leve que recolhe, pelo F em Jogo.cs:799) usa `velRecolherJogador` = 3; as
   crianças (leve) `velRecolherNpc` = 15 (como antes, para irem para casa à noite).

## Logs de prova (jogo compilado)

- `[Corte] venc=<dono> perd=<dono> linhaV=N linhaP=N altV=x altP=x forcado=0|1 origem=combate|roteiro min=30`, uma linha por corte.
  **Esperado: nenhuma linha com linhaV ou linhaP < 30.**
- `[Avoada] dono=... h0=x vento=x D=x Dprev=x realocada=0|1 t=x` no pouso de cada cortada (D medido contra Dprev = h×0,45×V/4);
  `[Avoada] dono=... não embolou: nó a X m (máx 3)`.
- `[MetrosPipa] ocultos=N rotulos=M` a cada 10 s.
- `[Missao] no ar=X/N (Arena) todas=A/T cortadas=C no chão=P cruzadas=K cortes=Q passagensAbaixoMin=B` a cada 10 s
  (meta: X ≥ 20 de 26).
- `[Pipa] NaN/explosão na cortada em '...'`: no máximo 1 vez; se aparecer, a etapa diz a origem.

Conferir no log: `grep "\[Corte\]" | awk` para nenhum linhaV/linhaP < 30; `grep "\[Missao\] no ar"` para a contagem da Arena.

## Roteiro de fotos (.exe) — `b_disputa/roteiro_b_disputa.txt`

```
esperar 30
foto b4_arena_ceu_1 371 - 49 371 35 90 12 2
foto b4_arena_ceu_2 371 - 49 420 30 49 12 2
foto b4_arena_linhas_perto 371 - 49 371 12 70 6 2
foto b4_arena_rotulos_alto 371 - 49 371 25 100 25 20
esperar 20
foto b4_arena_ceu_3 371 - 49 371 35 90 12 2
foto b4_arena_ceu_4 371 - 49 320 30 49 12 2
esperar 20
foto b4_arena_ceu_5 371 - 49 371 35 90 12 2
foto b4_arena_chao_queda 371 - 49 371 0 75 14 8
foto b4_lajenova_telhados -10 - 323 -10 18 380 8 1
foto b4_vila_telhados 0 - -60 0 20 0 8 1
```
O que olhar: as pipas da Arena no céu em todas as fotos da rajada (sem sumir/aparecer entre ceu_1…ceu_5), linhas visíveis de
longe com 1 px, nenhum rótulo "N m" sem pipa embaixo (principalmente nas fotos por cima dos telhados), pipa cortada no chão perto
de onde foi cortada. **Rajada soltando** (precisa de jogador, não dá por roteiro): na Arena, soltar a pipa no meio da turma de
0 a 30 m de linha. Nenhum `[Corte]` até a etiqueta passar de 30 m, e as linhas se atravessam sem engatar.

## Script de editor

Nenhum é preciso: só código e config (o JSON é lido pelo `AjustesCorteLinha.Carregar`).

## Pendências / avisos ao coordenador

- **JogoCapitulo2Desafio.cs** (não é meu): o corte forçado da linha 225 não passa pela regra dos 30 m, e as pipas do desafio podem
  ficar abaixo de 30 m (o combate do desafio deixa de cortar essas). Precisa de decisão (item 1 acima).
- **Pipa.cs ↔ outro agente**: o agente da pipa do jogador (recolher, item 2) deve saber que a velocidade agora vem de
  `AjustesCorteLinha.velRecolherJogador` (ou `pipa.velRecolher` > 0, se ele quiser pôr pelo AjustesPipaJogador no Jogo).
- Cópias com quebra de linha LF (como os originais); aplicar por cópia direta.
- A descarga por setor pela célula do posto (StreamingSetores.cs:433, resultado_npc.md item 4) não é arquivo meu; não mexi.
