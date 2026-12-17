# t11 — Pipa "bugadinha" tremendo (12/11/2026)

**Pedido:** vídeo `C:\Users\Usuário\Desktop\Pipas Bugadas.mp4`. Eduardo: *"Essa pipa bugadinha ali, ó, tremendo."*

## Qual pipa e como ela treme
Olhei os 13 quadros do vídeo (montagem em `antes/video_montagem_pipa_preta.jpg`). É uma **pipa de NPC no ar**: a quadrada escura (vela
preta e vermelha), a mais perto da câmera. Ela é do menino de amarelo e mochila, à direita. A pipa do jogador está fora do quadro
(a linha dele sobe reta).

Em 6 s, a cada meio segundo, ela aparece numa rotação diferente: de lado a 45°, em pé, de ponta-cabeça e de volta. Em vários quadros
ela está borrada de tão rápido que gira. A pipa-peixe e as pequenas fazem o mesmo, só que menos. **É tremor de rotação**, e não de
posição. Não é a física do Unity: a pipa é calculada em `Pipa.Passo`.

## Causa (código)
Arquivo `Assets/PipaVerse/Scripts/Rival.cs`. Esse arquivo controla a pipa da molecada quando ela só está empinando, sem caçar.

1. **Bico atrás da direção da velocidade.** Linha ~214:
   `wantHeading = Mathf.Atan2(Dot(velocity, side), Dot(velocity, up))`.
   - Parada no lugar dela, a pipa fica no vaivém (VIVO_LADO 1,5 m a 1,8 rad/s), e essa direção pula de +90° a −90°.
   - Quando a velocidade passa por zero com componente para baixo, o pedido vai para 180°, de ponta-cabeça.
   - O comando satura (`diff × 1,5`), e o bico corre de um lado para o outro a 2,4 a 4,5 rad/s.
2. **Ajuste de linha usava "dar linha" do carretel.** Linha ~197: `if (lineLength < need − 1) c.release = true`.
   - Em `Pipa.Passo`, isso liga o **giro de soltar** (GIRO_SOLTAR = 5 rad/s). Esse giro é a mecânica do jogador: "dando linha a pipa roda".
   - Liga também a folga de 1,2 m, que dá o giro da linha frouxa (slackSpin 1,6).
   - Depois de cada puxadinha (a cada 1,2 a 2,8 s), a pipa recebia esse ajuste e rodava uns 75°.
3. Juntos, o bico fica de ponta-cabeça 13 a 25% do tempo e dá trancos de giro várias vezes por segundo. É o que o vídeo mostra.

**Onde procurei e descartei:**
- `Pipa.AtualizarVisual`: a LookRotation é só reflexo do heading.
- `EspacoPipas`/PARADA_FORA_DA_TELA: a pipa parada fica parada, não treme.
- CombateLinha: não estava em corte.
- Passo fixo de 60 Hz do `Jogo`: igual para todas as pipas, não explica a rotação.
- CaudaFisica e rabiola: a rabiola não gira a vela.

## O que fiz
Patch pontual em `Rival.cs`, 3 trechos, só no modo "empinando no lugar". Caçar, cortar, defender e subir continuam iguais.
O `Pipa.cs` (t13/t29) não foi tocado.
- **Bico:** `atan2(vLado, vCima + 2,5 m/s)`, limitado a ±1,2 rad (69°) e suavizado a 3/s.
  - Pipa devagar fica de bico em pé. Ela vira para o lado só com velocidade de verdade, sem pulo.
  - A cabeçada (CABECADA ±0,5) e o vaivém, que são o balanço vivo aprovado em 03/11, continuam.
- **Linha:** no lugar, a linha acompanha o ponto pedido a 2/s, no máximo 0,3 m além da distância da pipa.
  - Não usa mais `c.release` (o giro de soltar e a folga de 1,2 m).
  - Puxar (`c.pull`) e as puxadinhas não mudaram.
  - Engarranchada, em contato ou caçando, continua o `c.release` antigo.
- `public static bool Rival.TremorAntigo`: chave só de teste. Com `true`, volta o comportamento de antes, para a prova medir antes e
  depois no mesmo Play. O jogo nunca liga essa chave.
- Patch: `patch_rival.py` relê o disco e só aplica se os 3 trechos exatos existirem. O diff está em `patch_rival.diff`.
- Compilado fora do Unity com o Roslyn do Unity 6000.3.25f1 contra o `Assembly-CSharp.dll` atual: 0 erros no `Rival.cs` com o patch
  e no `t11_prova.cs`.

## Medição ANTES/DEPOIS (simulação; o Play vem na fase B)
`sim/sim_rival.py` é o porte em Python de `Pipa.Passo` + `Rival.Update`, com o mesmo passo de 60 Hz e 4 subpassos, a molecada
"vivo", FIRMEZA 30 e vento 7 m/s. São 60 s por rodada e 3 sementes. Resultado completo em `sim/resultado_sim.txt`.

| medida (60 q/s) | ANTES | DEPOIS |
|---|---|---|
| giro da pipa por quadro, p95 | 4,3° | 1,3° |
| quadros com giro > 3° | 15,5–15,9% | 0,0% |
| **tranco do giro** \|Δgiro\| p95 / máx | 0,32–0,35 / 3,9–4,4° | 0,05–0,06 / 0,16–0,34° |
| bico de ponta-cabeça (\|heading\| > 90°) | 12,6–24,8% do tempo | 0,0% |
| faixa do bico | −180…178° | −51…56° (balanço) |
| tranco de posição, média | 4,2–4,3 mm/q² | 4,7–5,3 mm/q² (igual; picos = puxadinhas aprovadas) |

O tremor de rotação cai cerca de 6× (p95 do tranco). A pipa nunca mais fica de ponta-cabeça. O balanço de ±50°, que vem do vaivém
e da cabeçada, continua.

**Testado e descartado:** uma rampa na puxadinha. Ela piorou o tranco de posição (p95 de 20 para 26 mm) e ficou de fora.

## Fase A (aplicar, sem Play, ≤ 2 min) — para o coordenador
Com a trava do Unity pega:

```
bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t11_pipas_tremendo/aplicar.sh"
```

- O script confere `play=False compilando=False` e pega a trava de arquivo `travas/Rival.cs`.
- Ele relê o disco e aplica os 3 trechos. Se o arquivo mudou e algum trecho não é achado, sai com código 2 sem tocar em nada.
- Depois compila, confere `error CS` no Editor.log e, se houver erro no Rival, devolve o arquivo de antes.
- No fim escreve "APLICADO hh:mm" aqui.
- Não mexe na trava do Unity: quem chamou solta.
- O `Rival.cs` de antes está em `antes/Rival.cs` (md5 7803783914709efc52903ce9a1b0133c).

## Fase B (prova num Play já aberto com a cidade + modo livre, com a molecada empinando)
```
cd "D:/Pipa Verse/Pipa-Verse/tools"; bash rs.sh t11_prova.cs 60
```

- A prova leva uns 55 s. O resultado sai em `tools/agentes_12-11/t11_pipas_tremendo/prova.txt` (espere a linha FIM).
- Fotos: `t11_pipas_tremendo/fotos/t11_antes_1..4.png` e `t11_depois_1..4.png`.
- A prova põe o jogador 9 m atrás do empinador com mais pipas em volta, às 11 h.
- Ela mede 20 s com `TremorAntigo=true` e 20 s com `false`, nas pipas no ar a ≤ 60 m.
- No fim devolve o jogador, a câmera, a hora e `TremorAntigo=false`. Não mexe no save.
- Se a molecada ainda não estiver no ar (céu leva ~45 s depois do modo livre), o prova.txt diz isso. Rodar de novo.

## Status
**APLICAR (fase A) + PROVAR (fase B) pelo coordenador.** O Unity está ocupado: a trava é do o12f desde 17:24 e a fila tem 22 na
frente. Tudo está pronto e conferido fora do Unity.

**Observação, fora do escopo e não mexido:** o `Jogo` roda a física em passos fixos de 60 Hz sem interpolação. Pipas a mais de 50 m
são calculadas 1 passo em 2/4/8. Em fps baixo, isso dá um leve "degrau" no movimento de todas as pipas, do jogador também. Não é o
tremor do vídeo.
APLICADO 19:42 — Rival.cs (3 trechos, patch_rival.py), 0 error CS; cópia de antes: D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t11_pipas_tremendo/antes/Rival_antes_aplicar_193916.cs

## Fase B (22:00) — veredito: PROVA INVÁLIDA
A prova `t11_prova.cs` rodou às 22:01 (`prova.txt`).
- **ANTES: 0 amostras** ("nenhuma pipa com corpo à mostra a ≤ 60 m"). DEPOIS: só **1 pipa**, a 11 q/s. Não há comparação no mesmo Play.
  O DEPOIS (bico de cabeça para baixo 0,0 %, giro p95 42°/s) é coerente com a correção, mas 1 pipa não prova nada.
- Causa da prova vazia: o diálogo do Digo ("Esse é o Marreco") estava aberto e a câmera ficou presa nele. As 8 fotos mostram o Digo e
  nenhuma pipa. A prova aponta a câmera com `rig.yaw/pitch`, e o diálogo ignora isso. As pipas fora da tela ficam sem o corpo à mostra
  (`kiteMesh` inativo) e não entraram na medida, embora 22 estivessem voando a ≤ 35 m.
- Código: o patch continua em Assets (`Rival.cs`, `TremorAntigo` presente; 3 trechos).
- **Rodada 2:** `tools/ue/rs/t11_prova2.cs` (0 erros):
  - fecha o diálogo e aborta se ele continuar aberto;
  - em cada fase espera até 20 s por ≥ 3 pipas com corpo à mostra e registra "voando × à mostra";
  - saída `prova2.txt`, fotos `fotos/t11_r2_*.png`.

  Comandos: `rodada2/ORDEM.txt`.

## Fase C (00:00) — veredito: PROVA INVÁLIDA (o filtro de distância da prova estava errado)
A prova `t11_prova2.cs` rodou às 00:41 (`prova2.txt`).
- **ANTES (código antigo) no Play, 2 pipas e 398 amostras:**
  - bico de cabeça para baixo **45,2 % do tempo**;
  - giro p95 166°/s;
  - tranco do giro p95 98°/s.

  É o tremor do vídeo, agora medido no jogo.
- **DEPOIS: "0 pipas voando a ≤ 60 m"**, e por isso não há comparação. A foto `fotos/t11_r2_depois_2.png` mostra ~10 pipas no céu, altas
  e com linhas longas: elas estavam a mais de 60 m do jogador (linhas de 40–70 m). O filtro da prova (pipa a ≤ 60 m do jogador) pegou 2
  no ANTES por acaso e 0 no DEPOIS, quando a câmera virou para outro lado. Não é defeito do patch:
  - o patch limita a linha a `need` (`Mathf.Min(... , dist0 + 0,3)` só até `need`, patch_rival.diff), então não deixa a linha crescer
    além do pedido;
  - a foto mostra as pipas voando.
- **Rodada 3:** `tools/ue/rs/t11_prova3.cs` (0 erros), gerado por `rodada3/gerar_prova3.py`:
  - escolhe as pipas dos empinadores a ≤ 35 m do jogador. Essas são calculadas a todo passo, porque `Missao.cs:727` usa
    d2 = min(pipa, criança);
  - não limita a distância da pipa, só exige o corpo à mostra;
  - registra em cada fase a linha, a altura e a distância médias.

  Comandos: `rodada3/prova.sh` (igual ao `rodada3/ORDEM.txt`).

## Fase D (01:45) — veredito: PASSOU
A prova `t11_prova3.cs` rodou às 02:05 (`prova3.txt`). Foram 6 pipas dos 18 empinadores a ≤ 35 m do jogador, ~1200 amostras por fase, a
10 q/s, no mesmo Play e com as mesmas pipas:

| medida | ANTES (código antigo) | DEPOIS (patch) |
|---|---|---|
| bico de cabeça para baixo | **41,3 %** do tempo | **0,0 %** |
| giro da pipa, média / p95 / máx (°/s) | 67,8 / 189,4 / 274 | 13,1 / 29,8 / 61 |
| tranco do giro, média / p95 / máx (°/s por quadro) | 13,4 / 85,4 / 143 | 2,2 / **5,4** / 20 |
| tranco de posição, p95 / máx (m/s por quadro) | 2,36 / 6,7 | 1,24 / 2,7 |

- O tranco do giro (o "tremendo" do vídeo) caiu **~16× no p95**, e a pipa nunca fica de ponta-cabeça.
- Linha/altura médias: 30,5 m / 21,6 m antes e 42,6 m / 31,3 m depois. As pipas seguiram subindo durante a prova (a fase DEPOIS vem 24 s
  depois). A linha nunca passa do `need` pedido pelo Rival (o patch limita a ele), e as pipas continuam empinando normalmente.
- Fotos: `fotos/t11_r3_antes_*.png` e `fotos/t11_r3_depois_*.png`. Na `t11_r3_depois_2.png` as pipas estão firmes no céu, com as
  crianças empinando (sem diálogo).
- **Status: FEITO E VISTO NO PLAY.** Sem rodada 4.
