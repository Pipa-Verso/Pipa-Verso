# T1 — linha grudando + Sistema de Fatear — relatório do fazedor

Pedido do Eduardo (12/12): "OLHA A LINHA GRUDANDO NA OUTRA DO NADA, QUANDO VOU COMEÇAR A CORTA ELA FICA TRAVADA NO LUGAR,
QUANDO VOU RECOOLHER VEM PRA CIMA DE MIM E FICA BUGADA IGUAL FALEI ANTES". Plano: `PLANO.md` (aprovado). Aceite: `ACEITE.md`.

## Etapa 0 — diagnóstico ANTES (código de antes, sem mudança)

### Teste de lógica (editor, fora do Play) — `tools/ue/rs/t1_diag_logica.cs` → `antes/diag_logica_ANTES.txt`

| Causa | Medição ANTES |
|---|---|
| C1 lado errado (altura dos pontos, não a perpendicular) | B subindo 1 m/s através de A: **30 s cruzado com as linhas a 20,4 m**, 1498 "empurrões", **0 cortes** |
| C1 saída sem corte (`Desfazer`) | B descendo: **soltou sem corte** a 1,2 m em 1,9 s |
| C2 paralelas "grudam do nada" | linhas paralelas a 0,6 m (±5 cm de tremor) **entraram no cruzamento em 0,08 s e ficaram engatadas 296/300 passos** sem nunca se cruzar |
| C3 nó forçado arrasta a pipa | `Engatar(forcar)` a 8 m da linha: sobra 3,6 m (limite 1,5); a linha da outra andou 6 m → **a pipa do jogador foi arrastada 13,6 m** ("fica travada no lugar") |
| C4 recolher engatado "vem pra cima" | recolher com nó: a pipa chega a **18–21 m/s** na mão (recolher = 12 m/s) |
| C4b par preso sem corte | B voando: **nenhum corte em 20 s** |

### Play ANTES (Vila, praça da Luna 2) — `antes/vigia_antes1.txt`, fotos `antes/fotos/`
Um cruzamento com a IA pilotando a pipa do jogador (`Jogo.PilotoTeste`): 89 quadros cruzados, linhas a até 1,63 m ainda
"cruzadas", 19 quadros com tensão < 0,5 N; terminou com o jogador cortado.

## Etapa 1a — o defeito do vídeo (FEITO no código e no Assets)

Arquivos: `CombateLinha.cs`, `AjustesCorteLinha.cs` (cópias de antes em `antes/`, novas em `novo/`).

1. **Lado medido na perpendicular comum das duas linhas** (`Lado`/`Normal`), não pela altura dos pontos. Paralelas (< 10°) não
   têm lado: só se roçam, nunca entram no cruzamento. Atravessou = trocou de lado entre dois passos, perto, e no meio das duas
   linhas (não pela ponta). → A1 / C1 / C2.
2. **Sem nó no cruzamento**: a linha de baixo não passa mais a sair de um ponto da linha do outro (`Engatar(forcar)` não é mais
   chamado). Cada pipa segue na mão do dono; as linhas ficam no registro, desgastam no contato e o par termina em corte. Um nó de
   outro combate em par cortável é desfeito. → A2 / A3 / A4 / C3 / C4.
3. **A perpendicular do cruzamento é guardada** (`Cruz.n`) e o "empurrando" é medido contra ela (antes era recalculada e virava
   sozinha, deixando o par "empurrando" a 10–20 m). Contato só até `distSeparar` (1,2 m) encostadas / `distEmpurrar` (2,5 m)
   uma passando pela outra; **mais que isso = arrebentou = corte**. → A5 / C1.
4. **`Desfazer` agora corta** (`Forcar`, a regra de sempre: perde a mais gasta). → A5 (lei l.1202).
5. **Pipa caída (`Caida`) não cruza** e, cruzada que cai, corta no mesmo passo. → A7.
6. **Recolhendo cruzada a < 4 m da mão** (`distMaoCorte`): corta antes de guardar. → A5/A6.
7. **Duração máxima declarada: 8 s** (`tempoMaxSeguranca`, era 45 s) — o corte vem com as pipas no ar. → A6.

### Teste de lógica DEPOIS — `depois/diag_logica_DEPOIS.txt`

| Caso | ANTES | DEPOIS |
|---|---|---|
| C1 B sobe através de A | 30 s cruzado, linhas a 20,4 m, 0 cortes | 1,9 s, máx. 1,2 m, **1 corte**, 0 empurrões |
| C1 B desce | soltou sem corte | 3,8 s, máx. 2,5 m, **1 corte** |
| C2 paralelas 0,6 m | cruzou em 0,08 s, engatada 296/300 | **não entra**, 0/300 |
| C2 paralelas 1,0 m | não | não |
| C4b B voando | nenhum corte em 20 s | **corte em 8,04 s** (a duração máxima) |
| C4b B recolhendo | corte em 4,0 s | corte em 4,0 s |
| C3/C4 | (medem `Pipa.Engatar(forcar)` chamado à mão) | o combate não chama mais o nó forçado; recolher cruzado = sem nó |

### Play DEPOIS (1º cruzamento) — `depois/vigia_depois1.txt`, fotos `depois/fotos/`
Cruzamento das 9,6 s às 17,0 s (7,3 s ≤ 8 s), terminou em corte (o jogador perdeu: lei "crianças cortam o jogador" mantida),
pipas no ar (alt. 29 m), linhas a ≤ 1,35 m enquanto cruzadas (ANTES chegou a 20 m na lógica).
**Achado novo no Play:** um cruzamento das 3,99 s acabou em 0,2 s **sem corte** (`SaidasSemCorte` 0→1): o parceiro saiu do ar sem
ser cortado. Causa: a criança guarda a pipa quando o "céu dela" fica ocupado (`Missao` põe `Rival.esperarCeu` e o `Rival` chama
`Guardar()`) — a pipa do jogador cruzando é justamente o que ocupa o céu. Correção preparada (`novo/`):
`CombateLinha.Cruzando(pipa)` (conjunto das pipas em cruzamento) e `Rival.cs`: cruzada não guarda — espera o corte.
**Aguardando a vez na fila do Unity** para aplicar (`Rival.cs` + `CombateLinha.cs`) e repetir os 10 cruzamentos (5 parado,
5 recolhendo) com `t1_vigia.cs` + `t1_driver.cs`.

Observação A3: a tensão 0 N aparece também FORA do cruzamento quando a IA de teste pilota a pipa do jogador (ela dá linha);
o cruzamento não mexe mais na pipa (o contato só desgasta). A medição de A3 com o comando de direção do jogador fica para a
rodada dos 10 cruzamentos.

ProjectSettings: `ProjectSettings.asset` (18:59) e `QualitySettings.asset` (16:15) já estavam modificados ANTES de eu abrir o
Unity (20:21) — não são deste trabalho; não reverti (não são meus) e aviso o coordenador.

## Ferramentas de teste (tools/ue/rs)
`t1_diag_logica.cs` / `t1_diag_logica2.cs` (lógica), `t1_vigia.cs` (vigia por quadro: estado, cruz, tCruz, linha, tensão,
altura, desgastes, distâncias, toques/cortes/semCorte, linha×corpo, parceiro, status, toast), `t1_driver.cs` (conduz um
cruzamento: `parado NOME` / `recolher NOME` / `pegar`), `t1_corta.cs`, `t1_listar.cs`, `t1_jogos.cs`, `t1_pode_empinar.cs`,
`t1_ir.cs`, `t1_ir_pipa.cs`, `t1_piloto.cs`, `t1_versao.cs`.

## Rodada 2 (12/12, 21:41–22:15) — Rival.cs + etapa 1b aplicados, 10 cruzamentos no Play da Vila

Aplicado com as travas (Unity reiniciado antes pelo protocolo: 8,8 GB, cena limpa): `CombateLinha.cs` (+`Cruzando`), `Rival.cs`
(pipa cruzada não é guardada), `Pipa.cs`, `Jogo.cs`, `Entrada.cs`, `TrechoLinha.cs` (novo). 0 `error CS`.

### 10 cruzamentos (`tools/ue/rs/t1_lote.cs` → `vigia/lote.txt`; vigia por quadro `vigia/vigia_lote1.txt`, `vigia_lote2.txt`)
**10/10 terminaram em corte, 0 saídas sem corte** (5 parado, 5 recolhendo). Duração 0,5–5,1 s (≤ 8 s). O jogador perdeu os 10
(ele não puxava; as crianças cortam o jogador — A8).

### Etapa 1b — NÃO aprovada ainda (defeito aberto, corrigido em `novo/`, falta provar no Play)
| Caso | Resultado |
|---|---|
| #1–#4 (praça, linha ~33 m) | linha da mão 31,4 / 31,6 / 31,3 / — m = f×L ±0,4 m ✓ |
| #6, #8, #10 (linha 3,8 m) | 1,9 / 2,2 / 1,0 m = f×L ✓ (as duas partes somam a linha: 1,9+1,9, 2,2+1,6) |
| #9 | 0,8 m = 0,08×9,9 ✓ |
| **#5** | **sem linha da mão**: o cruzamento foi registrado com fração 0,00 (as linhas se tocaram na MÃO do jogador) |
| **#7** | **sem linha da mão (esperado 7,8 m)**: o pedaço da pipa ficou com 10,4 m = a linha inteira → `Cortar` recebeu fração ≈ 0 |
| salto no quadro do corte (B1.2) | 0,163 m e 0,193 m (≤ 0,3 m) ✓ |

**Causa (#5 e #7):** `CombateLinha.PassoCruzados` recalcula a cada passo a fração do ponto mais perto (`MinDistancia`) e a passa ao
`Contato` → `Arrebentar` → `Cortar(fL)`. Quando as linhas se afastam pela ponta, esse ponto escorrega para a mão (fração 0): o
corte saía "na mão" e não sobrava linha na mão. No #5 o toque já foi na mão desde o começo.
**Correção (em `novo/CombateLinha.cs`, ainda NÃO no Assets):** (1) no `PassoCruzados`, fração na ponta (fora de 0,02–0,98) usa a
fração de onde as linhas se cruzaram; no meio, acompanha; (2) toque pela ponta (mão ou pipa) não registra cruzamento — só no meio
das duas linhas (o mesmo critério do "atravessou" da etapa 1a).

### Recolher da linha da mão (Espaço segurado)
- Sintético, em tempo simulado (`t1_recolher_sim.cs` → `depois/recolher_sim.txt`): 30 m em 149 passos de 1/60 s = **11,96 m/s**,
  linear (30 → 24 → 18 → 12 → 6 m a cada 0,5 s), sem desacelerar no fim.
- No Play, contando os passos fixos (`t1_medir_trecho.cs` → `depois/recolher_play.txt`): 30,4 m em 150 passos = **12,14 m/s
  simulados**; no relógio real 9,63 m/s porque o editor (~15 fps) simula 0,79 do tempo real (`MAX_STEPS = 3` passos por quadro;
  medido 44,7 passos/s reais = 14,9 fps × 3). Os 6,1–6,6 m/s do lote eram tempo real com o editor mais lento logo após o corte.

### Largar andando (`t1_largar.cs` → `depois/largar.txt`, foto `depois/fotos/t1_b1_largada.png`)
- 1º teste: "linha da mão 0,0 m" — **erro do teste**: a pipa ainda estava `Cortada` do #10 e `Pipa.Cortar` não faz nada fora do ar
  (`if (!Active) return;`). O teste foi refeito esperando a pipa voar com ≥ 15 m.
- 2º teste: linha 15,0 m cortada no meio → linha da mão 7,5 m; pousou (ponta no chão em 4 s); andando para longe da ponta, a
  linha foi **largada** com 3,8 m andados (mão→ponta 7,3 m + folga 0,5 m > 7,5 m) e ficou no chão (some 20 s depois de pousada).

### ProjectSettings
O reinício do Unity (21:42) regravou `QualitySettings.asset` (antiAliasing 4→0) e `VersionControlSettings.asset` (m_Mode →
Unity Version Control): **revertidos** com `git checkout --`. `ProjectSettings.asset` já estava modificado antes (18:59), não
commitado nem revertido.

## Rodada 3 (12/12, 22:59–23:09, ≤ 10 min de trava) — SEM PROVA
Aplicado no Assets `CombateLinha.cs` com a correção de #5/#7 (0 `error CS`). No Play (Vila) o lote de 6 **não teve nenhum
cruzamento em 4 min** (1ª tentativa: a pipa do jogador saiu do ar antes de cruzar, `Guardada`); a trava foi solta às 23:09 sem
prova. Save devolvido (`cmp` ok); `git diff ProjectSettings` vazio.

**Causa provável:** a regra "toque pela ponta não registra cruzamento" valia para as duas pontas, também a da PIPA (f ≈ 1). A IA de
teste leva a pipa do jogador até a linha da criança — o ponto de contato na linha do jogador fica junto da pipa (na rodada 2 os
cruzamentos registraram com f = 0,92–0,94, no limite). Os defeitos #5/#7 eram só na MÃO (f ≈ 0).
**Correção (em `novo/`, NÃO aplicada; o Assets está com a versão da rodada 3):** a regra vale só para a ponta da mão
(`LongeDaMao(f) = f > 0,02`), no registro e no `PassoCruzados`. O lote (`t1_lote.cs`) agora põe o jogador embaixo da linha da
criança escolhida a cada tentativa (como o `a9_cruzar`), para não perseguir linhas longe.

### Rodada 3 — quem guardou a pipa do jogador ("#1 pipa saiu do ar antes de cruzar (Guardada)")
No `vigia/vigia_lote3.txt`, quadro t = 73,8 s: a pipa do jogador (49 m de linha, voando) passa de `Voando` para `Guardada`.
No mesmo quadro o HUD mostra "Sua pipa enroscou no fio! Vá até o poste…". É o enrosco em fio de poste que já existia:
`Pipa.Enroscar` (Pipa.cs:1739) cria a cópia presa no poste e põe a pipa do jogador em `Guardada`. **Não vem da mudança do
CombateLinha** (que só decide quando duas linhas cruzam). Na rodada 3 o jogador estava perto de postes da Vila e a IA de teste
passou a pipa pelos fios; o lote novo põe o jogador embaixo da linha da criança a cada tentativa.

### Situação do Assets (23:20)
A versão intermediária (regra das duas pontas, commit c51a5d246) é **regressão**: bloqueia o cruzamento perto da pipa, que é o
fatear normal. Ela volta para a versão provada (63c6880f9) assim que a trava do Unity soltar (está com o t7). Nenhuma build
pode sair com ela.

## Preparação das etapas 2, 3 e 6 (enquanto a trava estava com o t7) — código em `novo/etapas2_3/`, NADA no Assets
`novo/CombateLinha.cs` continua só com a correção 1b (`LongeDaMao`); `novo/Pipa.cs` = a versão provada (63c6880f9).
`novo/etapas2_3/` = 1b + etapas 2 e 3 (entra no Assets só depois de a 1b ser provada e o corretor conferir A + B1).

**Etapa 2 — queda fluida, sem "cobra louca" (`Pipa.SimularSobra`).** Causa: a linha que fica com a pipa cortada seguia a pipa só
pela ponta, num passe só (líder-seguidor): todo tranco da pipa girando descia a linha inteira de uma vez, como chicote/serpente.
Agora: (1) a velocidade de cada ponto é amaciada pela dos vizinhos (`amaciarSobra` 0,35: atrito interno, some o zigue-zague);
(2) nenhum ponto passa de `velMaxSobra` 12 m/s em relação ao vento; (3) a corda é resolvida 6× por passo nos dois sentidos, com a
ponta da pipa fixa (o tranco se divide ao longo da linha). O passo é sempre 1/60 s (`Jogo.PassoFixo`), então 30 × 60 fps não muda
a conta (B2.2). Teste: `tools/ue/rs/t1_queda.cs <vento>` — por segmento, giro entre quadros (≤ 15°), inversões de lado (0),
velocidade horizontal (≤ vento + 2 m/s), estica (≤ 1,01). Roda ANTES (Assets atual) e DEPOIS, vento 4 e 8 m/s.

**Etapa 3 — fatear (`Pipa.FatearSobra` + `CombateLinha.ApararAvoadas`).** O cruzamento real com a linha solta de uma cortada já era
detectado (troca de lado, ângulo ≥ 30°, velocidade ≥ 1,5 m/s). Agora, se quem cruza está dando puxão (a mesma regra de "tentando
cortar" da rabiola: `Puxando`, ou a criança caçando e serrando), a linha solta arrebenta no ponto: o pedaço da pipa até ali fica
com ela (os pontos são os mesmos da linha de antes, redistribuídos: nada salta), o resto vira `TrechoLinha` largado que cai e
some 20 s depois de pousar. Log `[Fatear]` + som `SomLinhaCortando`. Sem puxão = enrosco (regra de hoje). Sem botão novo, sem
limite (vale enquanto houver ≥ 0,5 m dos dois lados); um evento por cruzamento (a memória de lado é apagada no evento). Contador
`Fateadas` separado: não é corte ativo, não dá recompensa (B3.4). Teste: `tools/ue/rs/t1_fatear.cs puxao|sem` (em Play, pipas
sintéticas): 3 travessias a 80/50/25 % da linha solta, eventos por travessia, comprimento esperado, salto da ponta da pipa.

**Etapa 6 — escolha após perder.** Abandonar = andar além do comprimento da linha da mão (já feito na 1b: `TrechoLinha.Esticada` →
`Largar`, sem F e sem cobrança, provado com 7,5 m largados depois de 3,8 m de caminhada); recolher = Espaço segurado (1b, 12,1 m/s
em tempo de jogo); preparar outra = `JogoEquipamento.IgnorarPipaCaidaNoF`/`LargarPipaCaida` (já existe). Falta só a prova no Play
das três escolhas em sequência (fotos) — vai junto com a prova das etapas 2–3.

**Etapa 5 — enrosco e resgate aéreo (preparado em `novo/etapa5/Pipa.cs` = etapas 2–3 + isto; NADA no Assets).** O que já existia:
cruzar a linha solta sem puxão enrosca (`ApararNoAr`), a pendurada escorrega linha abaixo e só entra no inventário quando o dono
recolhe até a mão (`Aparar`); se a linha que carrega é cortada/sai do ar, a pendurada solta com a velocidade que tinha
(`PassoEmbolada`: `!v.Active → Desembolar + PassoCortada`). Acrescentado: (a) **peso**: esticada, a pendurada passa peso e tranco
para a pipa que a carrega, na proporção das massas e da posição do nó (`pesoEnrosco` 1); (b) **manobra brusca rompe**: com o dono
dando puxão e o nó acelerando acima de `romperEnroscoAcel` (60 m/s², a medir no Play com puxões reais antes de fixar), a pendurada
escapa e volta a avoar com a mesma velocidade (sem salto), log `[Enrosco] … escapou`.

**Compilação fora do Unity (23:37, sem trava, sem tocar no Assets):** o `Assembly-CSharp.rsp` do editor (23:16) foi compilado com o
`csc` do próprio Unity 6000.3.25f1, trocando só Pipa/CombateLinha/TrechoLinha pelas cópias: `novo/` (1b) → **0 error CS**;
`novo/etapa5` + `novo/etapas2_3` (etapas 2, 3 e 5) → **0 error CS**. A DLL foi gerada no scratchpad e apagada.
Testes prontos em `tools/ue/rs/`: `t1_queda.cs` (etapa 2), `t1_fatear.cs` (etapa 3), `t1_rabiola.cs` (etapa 4), `t1_lote.cs` (1b).

## Revert (23:51–23:52)
Trava pega às 23:51 (t1 1º da fila). `CombateLinha.cs` do Assets voltou byte a byte ao 63c6880f9, compilado às 23:51:46 com 0
`error CS`, sem Play. Trava solta às 23:52:14. Commit b930e5a51. ProjectSettings sem diferença.

## Rodada 4 (13/12, 00:48–01:00) — correção 1b aplicada, 6 cruzamentos, NÃO aprovada (B1.2), revertida antes de soltar
Trava 00:48:28 → 01:00:35 (12 min: inclui ~1,5 min de reinício do Unity, que estava com 9,1 GB — protocolo; QualitySettings e
VersionControlSettings reescritos pelo fechamento foram revertidos com `git checkout`; ProjectSettings.asset é o diff antigo).
`novo/CombateLinha.cs` (só a ponta da MÃO é ignorada) compilado com 0 `error CS`; save conferido igual ao backup antes e devolvido
depois (`cmp` ok). Lote `vigia/lote_rodada4.txt`, vigia `vigia/vigia_lote4.txt`:

| # | modo | cruzado | corte | linha da mão (medida × f×L) | salto no quadro do corte |
|---|---|---|---|---|---|
| 1 | parado | 3,0 s | SIM (jogador) | 30,1 × 30,1 m | 0,167 m |
| 2 | recolher | 0,5 s | SIM (jogador) | 44,6 × 45,0 m (f = 1,00) | **0,594 m** |
| 3 | parado | 0,8 s | SIM (jogador) | 42,8 × 42,9 m | 0,170 m |
| 4 | recolher | 0,5 s | SIM (jogador) | 30,6 × 30,8 m (f = 1,00) | **1,276 m** |
| 5 | parado | 1,5 s | SIM (jogador) | 32,6 × 32,6 m | 0,157 m |
| 6 | recolher | 0,6 s | SIM (a criança foi cortada) | — | — |

Resultado: **6/6 cruzamentos terminaram em corte, 0 saídas sem corte**; os 6 cruzamentos saíram em 4,3 min (antes da correção, na
rodada 3, foram 0 em 4 min); **linha da mão = f×L em 5/5 cortes do jogador** (maior diferença 0,4 m ≤ 0,5); recolher 10,2–10,7 m/s
em tempo real (12 m/s em tempo de jogo, medido antes). **Falhou B1.2 (salto ≤ 0,3 m) em #2 e #4**: os dois são cortes na ponta da
pipa (f = 1,00) DURANTE o recolher. Nesses quadros a pipa andava 0,8–0,9 m por quadro do editor (~15 fps) e a tensão subia de
76 para 135 N: o vigia compara a linha nova com a linha do quadro ANTERIOR, então o "salto" mistura o movimento normal da linha
com um eventual salto de verdade. Não dá para afirmar nenhum dos dois sem medir de novo.
Por isso o `CombateLinha.cs` do Assets **voltou ao 63c6880f9** (0 `error CS` às 00:57:50) antes de soltar a trava; nada novo commitado
no Assets. Próximo: o vigia agora registra também o movimento da linha por quadro antes do corte e o salto contra a linha do
quadro anterior seguindo o próprio movimento (descontando o movimento normal); na próxima vez repito o lote com ele. Se o salto
descontado passar de 0,3 m, corrijo o `CriarTrechoMao` para partir da linha que está DESENHADA naquele quadro (`vista`).

## Correção do salto no corte (13/12, fora do Assets, pedido do coordenador)
A linha da mão passa a nascer **exatamente nos pontos que estão na tela no quadro do corte**: `Pipa.LinhaNaTela()` lê o
`LineRenderer` (a vista interpolada entre os passos fixos), e não a linha do passo, que pode estar até 1 passo à frente.
Assim o salto é zero por construção; o que sobra é o movimento normal da linha nos passos que ainda rodam no mesmo quadro.
Se a linha mostrada até o corte é mais comprida que f×L (barriga), a corda nasce com o comprimento mostrado e encolhe a 1 m/s até
f×L (`TrechoLinha.ComprimentoAlvo`). Antes, a restrição puxava os pontos de uma vez no primeiro passo, o que é um salto possível no recolher.
O lote e o vigia registram o comprimento verdadeiro (f×L) e o da corda no nascimento. O vigia mede o salto também descontando o
movimento normal. Aplicado em `novo/Pipa.cs` + `novo/TrechoLinha.cs` (1b) e repetido em `novo/etapas2_3` e `novo/etapa5`.
Compilado fora do Unity: as duas versões com **0 error CS**; `t1_vigia` e `t1_lote` compilam.
Próxima vez na fila: aplicar `novo/CombateLinha.cs` + `novo/Pipa.cs` + `novo/TrechoLinha.cs` juntos, lote de 6 com cortes no recolher,
critério salto ≤ 0,3 m, linha da mão = f×L ± 0,5 m, 0 saídas sem corte; senão, reverter tudo antes de soltar.

## Rodada 5 (13/12, 01:41–01:51, trava 9,2 min) — linha da mão nascendo na tela: melhorou, ainda NÃO aprovada, revertida
Unity com 8,7 GB → reiniciado pelo protocolo antes (QualitySettings/VersionControlSettings revertidos). `novo/CombateLinha.cs` +
`Pipa.cs` + `TrechoLinha.cs` aplicados juntos com o Unity fechado; compilado na abertura (01:42:41) com 0 `error CS`; save igual ao
backup antes e devolvido (`cmp` ok). Lote `vigia/lote_rodada5.txt`, vigia `vigia/vigia_lote5.txt` (5 cruzamentos até 01:50):

| # | modo | corte | linha da mão × f×L | salto bruto | movimento normal/quadro | salto descontando o movimento |
|---|---|---|---|---|---|---|
| 1 | parado | SIM | 30,3 × 30,3 m | 0,096 | 0,079 | 0,027 m |
| 2 | recolher (f = 1,00) | SIM | 31,3 × 31,7 m | 1,724 | 1,362 | **0,646 m** |
| 3 | parado | SIM | 33,2 × 33,3 m | 0,146 | 0,418 | 0,216 m |
| 4 | recolher | SIM | 41,2 × 41,0 m | 0,477 | 0,451 | 0,267 m |
| 5 | parado | SIM | 29,3 × 29,4 m | 0,058 | 0,073 | 0,045 m |

Mais dois `# CORTE` no vigia não são cortes do lote: um no relançamento (#3 "saiu do ar (Cortada)": linha recriada, movimento de
23,7 m), e uma pipa que já estava caída. 5/5 cortes com 0 saídas sem corte; linha da mão = f×L ± 0,4 m. **B1.2 falhou de novo só no corte na
ponta durante o recolher (0,65 m)**. Assets revertido ao HEAD nos 3 arquivos (0 `error CS` às 01:50:42) antes de soltar.
Causa provável: os pontos da linha da mão nasciam com a velocidade da PIPA × fração (`vk·f`). Recolhendo, a linha inteira corre
para a mão na velocidade do carretel; com `vk·f` os pontos do meio paravam de repente. **Correção (em `novo/`, 0 error CS fora do
Unity):** a inércia de cada ponto passa a ser a da própria linha desenhada (diferença entre os dois últimos passos mostrados).
O `rodada.sh lote` agora apaga o `lote.txt` antigo antes (na rodada 5 ele leu o arquivo da rodada 4 antes de o novo começar).
