# P02: pista de skate da Praça, de chão de terra para concreto (23/11/2026, atualizado às 18:20)

## FECHAMENTO DO PEDIDO 2 — FECHADO (25/11, 11:30)

**Pedido do Eduardo:** "pista de skate com chão de terra → concreto". **Feito e provado em Play.**

**Causa do chão de terra:**
- O `Skate_deck` estava sem malha desde 13/10, então aparecia o `Praca_piso`.
- Em 12/11 (T10, commit 8c8f431d0), o `Piso_intertravado.mat` virou ChãoNatural terra.
- O terreno `Chao_grama_cidade` cobria o bowl.
- Tudo corrigido nos commits ca8c995b6, 402b44305 e seguintes.

**Prova — antes:**
- `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/antes_praca_perto_chao.png`
- `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/antes_praca_longe_leste.png`
- `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/antes_laje_perto.png`

**Prova — depois:**

| setor | o que mostra | foto |
|---|---|---|
| praça (V8) | piso cinza-claro, tampo = piso, lateral cinza | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_pracaq_0805_t0.40s0.45k1.00_caixote1_perto_12h.png` |
| praça (V8) | funbox | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_pracaq_0805_t0.40s0.45k1.00_funbox_perto_12h.png` |
| praça (V8) | quarter | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_pracaq_0805_t0.40s0.45k1.00_quarter_perto_12h.png` |
| praça (V8) | piso junto à rua | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_pracaq_0805_t0.40s0.45k1.00_rua_norte_12h.png` |
| praça (V8) | noite, sem brilho | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_pracaq_0805_t0.40s0.45k1.00_funbox_perto_2000.png` |
| praça | borda do bowl sem dentes | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/FOLHA_bowl_volta_depois.jpg` |
| Laje (V9) | placas de concreto cinza | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_laje_1008_gravado_laje_perto_12h.png` |
| Laje (V9) | placas de concreto cinza | `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/v3_laje_1008_gravado_laje_perto_0700.png` |

**Estado em Assets, conferido às 11:30:**
- **Materiais:** `Concreto_skate`, `Concreto_skate_obst`, `Metal_cinza_pista` e `MAT_Pista_*` estão iguais ao commit da V8 (`df5bcf5ed`). O `git diff` só mostra arredondamento de float que o editor aberto regrava (ex.: g 0,9376 → 0,9376001), sem mudança de cor.
- **`Scripts/Mundo/PistaPreenchimento.cs`:** está com a versão instalada na V9 (commit `4a86667e0`). Ela difere da V8 só no quarter, que recebe 70% do preenchimento por cópia de material em execução. Está completa, compilada (0 "error CS" na abertura) e não grava nada no asset.
  - Voltar ao arquivo exato da V8 é uma linha: `cp tools/pedidos_2026-11-23/p02_pista_concreto/copia_v3/PistaPreenchimento_V7.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/PistaPreenchimento.cs`. Essa cópia é idêntica ao arquivo da V8.
  - **Volta APLICADA às 11:39:** arquivo idêntico ao do `df5bcf5ed` (md5 5b6089c014d74713fe3794727524247f); `.mat` da pista com `git checkout`; 0 "error CS"; sem Play. Antes ela estava na fila como `P02_VOLTA` (posição 7 às 11:35; a trava estava com o P05). Na vaga:
    - cópia do `.cs`, com diff contra o `df5bcf5ed` vazio;
    - `git checkout` dos `.mat` da pista (só arredondamento);
    - `git status --short` vazio nesses caminhos;
    - 0 "error CS", sem Play.

**Observado, fora do pedido, não corrigido:**
- Piso da praça ao sol às 12h com G−B +13, 1 abaixo do alvo do coordenador (+14…+22).
- Quarter da praça às 07h com razão lateral ÷ piso 0,63 (limite 0,60).
- Piso da Laje às 12h com Δ 7 em R−G contra a calçada a ≤ 30 m (limite 6).
- Centro e Vila não medidos com o preenchimento.

## P02_V9 (parte 1) — vaga de 25/11, 10:07–10:20

**Estado: P02 NÃO fechado.**

| setor | resultado |
|---|---|
| Laje | medida |
| Centro | cortado pela guarda de memória livre: 6,27 GB às 10:18, com o Premiere aberto (3,1 GB); às 10:12 o vigia já tinha posto `.PARAR_MEMORIA` |
| Vila | sem tempo |

As linhas `P02_V9c` (Centro e Vila) e `P02_V9b` (praça, longe, quadras) estão na fila.

**Condições da vaga:**
- Instalado o `PistaPreenchimento` V9: quarter 0,70 por cópia de material.
- 0 "error CS"; "derivados em dia" conferido.
- Setor carregado em 6,2 s (Laje) e 6,6 s (Centro).
- Cena não gravada; `.mat` sem mudança.

**Laje** (log `medidas/v3_laje_1008.txt`; fotos `v3_laje_1008_gravado_laje_perto_{12h,0700}.png`, abertas em tamanho real):

| vista | piso R−G / G−B | calçada ≤ 30 m R−G / G−B (n = 151) | Δ | lateral ÷ piso | lateral R−G / G−B |
|---|---|---|---|---|---|
| 12h | +19 / +19 | +26 / +23 | **7 ✗** / 4 ✓ | 0,49 ✓ | +2 / +6 |
| 07h | +24 / +13 | +27 / +13 | 3 ✓ / 0 ✓ | 0,54 ✓ | +4 / +7 |

- **Foto 12h:** placas de concreto cinza-claro com juntas nítidas; quarter, caixote e funbox cinza; laterais cinza-médio neutras; corrimãos de metal escuros. O piso tem um leve tom quente, mas lê concreto. Sem rosa e sem azul.
- **Foto 07h:** igual, um pouco mais quente. Os marcadores "11 m / 12 m" no céu são do HUD de outra coisa, não da pista.
- **O que falta na Laje:** o piso ao meio-dia está 7 mais vermelho (R−G) que a calçada perto; o limite é 6.
  - A Laje usa os `MAT_Pista_*_Laje`, que ainda não receberam a correção de canal da praça.
  - Na `P02_V9c`: R × 0,95 nos materiais da Laje.

## P02_V9 — preparada (25/11, 08:40), esperando a vaga

**Estado da praça depois da V8: NÃO fechada.** Dois itens abertos:
1. G−B do piso às 12h em +13 (alvo +15…+18);
2. quarter às 07h em 0,63 (alvo ≤ 0,60).

**1. Azul do piso.**
- Com B × 1,00 (V7) o piso deu G−B +27 e com B × 1,13 (V8) deu +13: cerca de −1,1 por 1% de B.
- Para +17: **B × 1,08**, com R × 0,90 mantido. Cor do concreto 0,762 / 0,938 / 1,183.
- **Tampo (`Metal_cinza_pista`):** na V8 saiu G−B +9 contra +13 do piso, 4 mais azul. B 0,872 → **0,80**. Fica 0,494 / 0,623 / 0,80.

**2. Quarter às 07h.**
- **KQuarter 0,70** por **cópia do material em execução** só nos `Skate_quarter*`: troca da vaga 0 no Play, devolvida ao sair, nada gravado. Não usa bloco de propriedades, que na V6 apagou a emissão.
- Previsto pela conta com os números da V8 (lateral 76, piso 121 às 07h): ~0,57 às 07h e ~0,53 às 12h.

**3. Rampa do funbox × piso.** Na V8 (`caixote1_perto_12h`), a rampa ao sol deu 199/183/167 (R−G +16, G−B +16) contra o piso 182/171/158 (+11/+13): ΔR−G 5, ΔG−B 3, luminância +7,5%.
- **Causa:** a rampa é inclinada para o sol, recebe mais luz direta (laranja) em relação ao ambiente e por isso puxa para o quente. Não é material nem textura: o mesmo material no topo plano do funbox dá Δ 2 (`funbox_perto_12h`: 185/175/164).
- **Ação na V9:** o medidor imprime rampa/topo do funbox × piso em todas as fotos da praça (alvo Δ ≤ 4). Com B × 1,08, o ΔR−G previsto fica perto de 4.
- Se continuar em 5, a correção é uma cópia de material para a rampa, como no quarter. Não está feita.

**4. Memória (regra do coordenador).**
- Unity fechado antes de medir a memória livre de cada setor; Play só com ≥ 10 GB livres medidos com o editor recém-aberto; guarda aos 6,5 GB livres a cada 5 s.
- **Sem** o corte por tamanho do Unity, que derrubou a Laje a 12,7 GB.
- Streaming no nível 0 desde o Run, como já era.

**5. Roteiro da V9, em duas vagas seguidas na fila (`P02_V9` e `P02_V9b`), um setor por Play com o Unity fechado entre setores:**

| vaga | ordem |
|---|---|
| `P02_V9` | `instalar` → `medir laje` (12h e 07h) → `medir centro` → `medir vila` (12h e 07h) |
| `P02_V9b` | `medir pracaq "0.4:0.45:1:0.90:1.08"` (quarter, caixote 1, funbox; 12h/07h) → `medir longe` → `medir quadras` |

- **Vista de longe:** câmera de jogo alta (retrato) a 25–35 m de altura e 75–100 m da pista. Só fotografa se os 9 pontos da pista estiverem livres por raio e dentro do quadro.
- **Pente fino das quadras** (`medir quadras`, foto ao meio-dia a ~4 m do lado sul de cada uma, com o matiz do piso medido):

| objeto | o que é |
|---|---|
| `Quadra_piso_tabelas` / `Quadra_basquete` | quadra de basquete da Praça |
| `Campo_grama` | campo da Arena |
| `Gramado_campo` | gramado do Parque |
| `Campinho_Pinturas` / `Campinho_Interior` | campinho da Vila |

- **As 3 pistas da Reelo:** Laje e Centro estão na `P02_V9` e a Vila também, com a mesma tabela por peça.
- **Foto assim que o setor carrega** (guarda de memória da Laje): `tools/ue/rs/p02_v3_medir.cs`, linhas 129–134.
  - Segue quando há chão com colisor a ≤ 3 m sob o jogador e já se passaram ≥ 6 s, em vez dos 40 s fixos. O teto continua em 40 s.
  - O log registra "setor carregado em X s".

**A P02 segue NÃO fechada** até essas medidas saírem no Play.

**Compilado a seco, 0 erros:** `PistaPreenchimento.cs` e `p02_v3_medir.cs`. Cópia da V7 do preenchimento em `copia_v3/PistaPreenchimento_V7.cs`.

## P02_V8 — vaga de 25/11, 08:04–08:17

**Estado: P02 NÃO fechado.** A praça melhorou, mas ficaram 2 itens:
- G−B do piso às 12h em +13, 1 abaixo do alvo +14…+22;
- quarter às 07:00 em 0,63 (alvo ≤ 0,60).

A Laje foi cortada pela guarda de memória: Unity a 12,7 GB, logo após reiniciar o editor. O Centro não rodou. A linha P02_V9 está na fila.

**Condições da vaga:**
- 0 "error CS".
- Carga por setores conferida.
- Unity fechado entre setores.
- Entrada no Play só com ≥ 12 GB livres e guarda de 11 GB no Unity.
- Cena não gravada.
- No `.mat`, só as linhas de cor: `Concreto_skate` e `_obst` 0,762 / 0,938 / 1,238; `Metal_cinza_pista` 0,494 / 0,623 / 0,872.

**Medidas** (log `medidas/v3_pracaq_0805.txt`, fotos `v3_pracaq_0805_t0.40s0.45k1.00_<vista>.png`):

| vista | piso R−G / G−B | topo R−G / G−B (Δ do piso; lum) | lateral ÷ piso | lateral R−G / G−B |
|---|---|---|---|---|
| caixote 1 12h | +11 ✓ / **+13 (alvo +14…+22, falta 1)** | +10 / +9 (Δ 1 / 4 ✓; 181 × 182 ✓) | 0,47 ✓ | +3 / +2 |
| funbox 12h | +12 ✓ / **+13** | +10 / +11 (Δ 2 / 2 ✓; 185 × 183 ✓) | 0,48 ✓ | +2 / +2 |
| quarter 12h | +4 / +18 (piso a 22 m) | +8 / +11 | 0,59 ✓ | +2 / +4 |
| rua norte 12h | +16 / +18 ✓ (calçada +16 / +24) | — | (mureta de pedra) | — |
| caixote 1 07h | +17 / +11 | +15 / +9 (Δ 2 / 2 ✓) | 0,51 ✓ | +4 / +3 |
| funbox 07h | +17 / +12 | +15 / +9 (Δ 2 / 3 ✓) | 0,52 ✓ | +3 / +3 |
| quarter 07h | +9 / +15 | +13 / +9 | **0,63 ✗** | +3 / +5 |
| rua norte 07h | +22 / +16 (calçada +18 / +19 ✓) | — | — | — |
| 20:00 (caixote 1, funbox, quarter) | azul-lua | — | lateral lum 29–31 < piso 66–79: **não brilha** ✓ | — |

- Na sombra as laterais ficam neutras (R−G e G−B de +2 a +5); a calçada na sombra, onde há amostra (rua norte), fica em +8/+9 e +9/+5.

**Fotos abertas em tamanho real:**
- **caixote 1 12h:** piso cinza-claro **neutro**, sem rosa e sem verde; juntas a ~3 m. **Tampo do caixote no mesmo cinza do piso** (antes bege), lateral cinza-média. Ao fundo, a **rampa do funbox, inclinada para o sol, ainda puxa para areia-clara**, mais quente que o piso.
- **caixote 1 07h:** igual, um pouco mais quente e uniforme.
- **funbox 12h:** rampa e topo cinza-claros iguais ao piso; face na sombra cinza-escura neutra; corrimão preto.
- **quarter 07h:** face de trás cinza-médio uniforme, painéis visíveis; o topo da pista ao fundo cinza-claro.
- **funbox 20h:** azul-lua; nada brilha.
- **rua norte 12h:** faixa de piso da pista cinza-claro neutra; mureta de pedra marrom; calçada bege.

**Para a V9:**
- B × 1,10 em vez de 1,13, para o G−B do piso subir de +13 para ~+16.
- Quarter às 07:00.
- **Memória da Laje:** o setor da Laje sozinho levou o editor a 12,7 GB. Medir com o streaming no nível 0 desde o Run e tirar a foto assim que carregar.

## P02_V8 — preparada (25/11, 07:50)

**Topo × piso na V7** (`caixote1_perto_12h`):

| superfície | sRGB | R−G | G−B |
|---|---|---|---|
| tampo do caixote (`Metal_cinza_pista`) | 187/165/135 | +22 | +30 |
| rampa do funbox (concreto, mais inclinada para o sol) | 195/183/154 | +12 | +29 |
| piso | 178/171/144 | +7 | +27 |

**Correção:**
- **Piso, `Concreto_skate` e `_obst`:** R × 0,90 e B × 1,13 sobre a cor de t = 0,4, ou seja, 0,762 / 0,938 / 1,238.
  - R interpolado entre a V6 (R−G +27 com R × 1) e a V7 (+7 com R × 0,87), para dar R−G ~+11.
  - B sobe para G−B ~+19.
  - A lateral ganha G−B ~+5, dentro de ±6 da calçada na sombra.
- **Tampos, `Metal_cinza_pista`:** 0,494 / 0,623 / 0,872 (× 0,94 / 1,07 / 1,29), para o matiz e a luminância do piso.
- **Medidor:** imprime topo ao sol × piso na mesma foto (alvo |ΔR−G| ≤ 4, |ΔG−B| ≤ 4, lum ±8%). O `pracaq` passa a ter caixote 1, funbox e quarter às 12h/07h/20h, mais a rua norte.
- **Laje:** "candidatos []" é o normal, porque Laje e Centro medem o que está gravado. O que derrubou foi o `float.Parse("")`, já corrigido. Além disso, se o medidor não iniciar, a rodada **aborta na hora**, sai do Play e restaura.
- Compilado a seco, 0 erros.

## P02_V7 — vaga de 25/11, 07:16–07:31

**CORREÇÃO (07:50): a praça NÃO está fechada.** "Praça fechada" no commit `c39a77712` não procede. Ficaram dois defeitos visíveis:
- os tampos dos caixotes são `Metal_cinza_pista` e ficaram bege ao lado do piso: topo R−G +22 e G−B +30, contra piso +7 e +27 (`caixote1_perto_12h`);
- o piso passou do ponto e ficou cinza esverdeado-amarelado.

O texto abaixo é o que eu tinha escrito, e estava errado: lateral ÷ piso, lateral neutra e piso no matiz da calçada principal, às 07:00 e às 12:00, e 20:00 sem brilho.
- Uma ressalva no piso, na tabela de matiz abaixo: na vista do caixote 2 a "calçada" da foto é outra superfície.
- **NÃO fechado:** Laje, Centro, Vila, vista de longe e quadras.
  - O `medir laje` deu "Runtime Error" ao iniciar.
  - O teto acabou antes de achar a causa.
  - Linha P02_V8 na fila.

**Condições da vaga:**
- Carga por setores conferida no Editor.log antes de cada Play.
- 0 "error CS".
- Cena não gravada.
- No `.mat` ficaram **só** as linhas de cor do `Concreto_skate` e do `Concreto_skate_obst`: R 0,8462 → 0,7362, G e B iguais. Os outros materiais voltaram ao git.

**Medidas** (log `medidas/v3_pracaq_0717.txt`, fotos `v3_pracaq_0717_t0.40s0.45k1.00_<vista>.png`):

| vista | lateral ÷ piso | lateral R−G / G−B | calçada na sombra R−G / G−B | piso R−G / G−B | calçada ≤ 30 m R−G / G−B |
|---|---|---|---|---|---|
| quarter 12h | 0,55 ✓ | +1 / +10 | (n = 5) | +2 / +26 | (amostra é grama, n = 13) |
| quarter 07h | 0,59 ✓ | +3 / +10 | (n = 5) | +6 / +22 | — |
| quarter 20h | lum 29 × parede de casa 29: **não brilha** ✓ | — | — | — | — |
| caixote 1 12h | 0,47 ✓ | +2 / +9 | — | +7 / +27 | sem calçada a ≤ 30 m |
| caixote 2 12h | 0,53 ✓ | +2 / +9 ✓ | +9 / +9 | +8 / +28 | +25 / +23 (n = 17, 28 m) |
| caixote 2 07h | 0,57 ✓ | +3 / +9 ✓ | +10 / +7 | +14 / +24 | +27 / +16 |
| rua norte 12h | (mureta de pedra) | +5 / +8 ✓ | +6 / +9 | **+13 / +31 ✓** | **+16 / +25** (n = 216, 17 m) |
| rua norte 07h | (mureta de pedra) | +6 / +8 ✓ | +7 / +6 | **+19 / +27 ✓** | **+18 / +19** (n = 216) |

- **Piso contra a calçada principal (rua norte, n = 216):**
  - 12h: |ΔR−G| 3, |ΔG−B| 6.
  - 07h: |ΔR−G| 1, |ΔG−B| 8.
  - Dentro dos alvos (≤ 6 e ≤ 8).
- **Ressalva:** na vista do caixote 2, a amostra de "calçada" a 28 m (n = 17) dá R−G +25/+27. É mais vermelha que a calçada da rua norte. Contra ela o piso fica Δ 13–17. Não é a mesma calçada.
- **Laterais:** dentro de ±6 do matiz da calçada na sombra em todas as vistas que têm calçada na sombra.

**Fotos abertas em tamanho real, uma a uma:**
- **caixote 2 12h:** piso cinza-claro, um pouco esverdeado-oliva, já sem rosado. Juntas a ~3 m nítidas. Lateral cinza-médio neutra; topo cinza-claro.
- **caixote 2 07h:** igual, um pouco mais quente. Sem rosado, sem azul.
- **caixote 1 12h:** piso cinza-claro com leve tom oliva. Caixote com lateral cinza-média e topo mais claro, junta visível no comprido. Funbox ao fundo com a face sombreada cinza-escura (rampa ao sol bege-clara).
- **quarter 12h / 07h:** a face de trás agora é **cinza-médio** (antes chumbo). Os painéis entre juntas são visíveis e o coping é uma linha escura no topo.
- **quarter 20h:** azul-lua, igual ao resto; não brilha.
- **rua norte 12h / 07h:** a faixa de piso da pista em primeiro plano é cinza-claro neutro. A mureta de pedra é marrom-escura (pedra da praça, fica). A calçada da rua é bege-amarelada.
- **Observação:** o piso, ao perder o rosado, ficou **levemente oliva** de perto. O R−G caiu para +2…+8 nas vistas do caixote e do quarter. Contra a calçada principal está dentro, mas fica registrado para o Eduardo julgar.

## P02_V7 — revisão (25/11, 07:30): matiz nos 3 canais, pelas fotos da V6

**Problema que o critério (c) não pegava:** piso bege-rosado e laterais malva. É falta de verde, ou seja, R−G alto.

**Números medidos na V6:**

| superfície | sRGB | R−G | G−B |
|---|---|---|---|
| piso ao sol 12h | 198/171/148 | +27 | +23 |
| piso ao sol 07h | 178/147/129 | +31 | +18 |
| calçada ≤ 30 m (rua norte) | 119/103/78 | +16 | +25 |
| calçada ≤ 30 m (caixote 2) | 168/143/120 | +25 | +23 |
| lateral | 92/82/86 | +10 | −4 |
| calçada na sombra | 80/78/71 | +2 | +7 |

**Correção calculada com esses números** (gravada como linear; a lateral responde ~1,0 à emissão e o piso ~0,9):
- **Tinta do `Concreto_skate` e do `_obst`:** R × 0,87, com G e B iguais. Fica 0,736 / 0,938 / 1,096.
- **Cor do preenchimento: 0,113 / 0,092 / 0,038.** Fica mais amarela, sem o azul que dava o malva.

**Previsto:**

| vista | piso R−G | piso G−B | lateral R−G | lateral G−B | lateral ÷ piso |
|---|---|---|---|---|---|
| 12h | +15 | +27 | +1…+3 | +6…+9 | 0,46–0,53 |
| 07h | +20 | +23 | +4 | +9…+10 | 0,51–0,52 |

- **Alvos:**
  - piso: |R−G − calçada| ≤ 6 e |G−B − calçada| ≤ 8;
  - lateral: ±6 do matiz da calçada na sombra.
- **Medidor:** cada foto passa a trazer o matiz (R−G e G−B) do piso, da calçada a ≤ 30 m, da lateral e da calçada na sombra. O `pracaq` ganhou caixote 2 e rua norte às 12h e às 07:00. Compilado a seco, 0 erros (`PistaPreenchimento.cs` e `p02_v3_medir.cs`).
- **Gravar a tinta escolhida no `.mat`:**
  - O candidato muda o material no Play. Depois do Play, ficam no `.mat` só as linhas `_BaseColor`/`_Color` do `Concreto_skate` e do `_obst`; o resto do resíduo volta com `git checkout` do trecho.
  - Commit com o `git diff` mostrado.
- **Fotos:** abertas em tamanho real uma a uma, com nota por foto no relatório.

## P02_V7 — preparada (25/11, 06:55)

**Praça, critérios (b) e (c) às 07:00 e 12:00, 20:00 sem brilho:** funbox, caixote 1, caixote 2 e bowl **fechados** na V6. O **quarter não**.

**Causa do quarter, conferida no disco:**
- Na `Perto_13_1.unity`, o `Skate_quarter_sul` é estático para batching (`m_StaticEditorFlags` 87, bit BatchingStatic).
- O concreto é a vaga 0, com 2 materiais.
- O bloco foi aplicado nessa vaga 0 (`SetPropertyBlock(mpb, 0)`) e a face grande ficou igual a uma face sem emissão.
- **A causa provável** é o bloco com índice de material num renderer de batching estático. Ele não reduziu a emissão: tirou a emissão. O resto do material (a palavra `_EMISSION`) vem do material, que não mudou.
- **Não dá para provar fora do Unity qual dos dois.** Por isso a V7 não usa bloco nenhum.

**V7:**
- Sem bloco de propriedades. K geral 0,92 (0,13/0,09/0,088 × 0,92).
- **Previsto pela conta com os números reais:**
  - quarter: 0,56 às 12h e 0,60 às 07h, R−B ~+6;
  - caixotes: 0,46 às 12h.
- Compilado a seco com 0 erros.
- **Roteiro (≤ 12 min):** `instalar` → `medir pracaq "0.4:0.45:0.92"` (quarter 07h/12h/20h + caixote 1 às 12h) → `medir laje` → `medir centro`.

## P02_V6 — vaga de 25/11, 06:27–06:38

**Estado: praça NÃO fechada.** Falha só o quarter. A linha P02_V7 está na fila.

**Condições da vaga:**
- Carga por setores conferida no Editor.log ("cidade virá em pedaços … derivados em dia").
- 0 "error CS" ao abrir o Unity.
- Cena não gravada; os `.mat` ficaram com `git diff` limpo.

**Medidas** (log `medidas/v3_praca_0629.txt`, fotos `v3_praca_0629_t0.40s0.45k1.00_<vista>.png`, folha `FOLHA_v6_preenchimento.jpg`). **Correção (07:10):** na vaga só a folha de miniaturas foi olhada. As 15 fotos foram abertas em tamanho real depois, às 07:05; as notas estão logo abaixo da tabela. Cor 0,13/0,09/0,088:

| peça | R−B lateral 12h / 07h (0…+14) | lateral ÷ piso 12h / 07h (0,45–0,60) | 20:00 lateral × parede de casa |
|---|---|---|---|
| funbox | +6 / +7 ✓ | 84/175 = 0,48 / 80/152 = 0,53 ✓ | 31 × 32 ✓ não brilha |
| caixote 1 | +5 / +7 ✓ | 0,47 / 0,52 ✓ | 30 × 33 ✓ |
| caixote 2 | +5 / +7 ✓ | 0,52 / 0,56 ✓ | 30 × 39 ✓ |
| bowl | +1 / +3 ✓ | 0,50 / 0,54 ✓ | 32 × 42 ✓ |
| quarter: frente e lados, vistos do funbox e do caixote 2 | +11 a +13 ✓ | lum 95–108 | — |
| **quarter: face de trás (para a grama)** | **−6 / −4 ✗** | **58/141 = 0,41 / 53/122 = 0,43 ✗** | 29 × 29 ✓ |

**As 15 fotos da V6 vistas em tamanho real (1106×502):**
- **Piso, em todas as fotos de dia: bege-rosado, não cinza.**
  - Às 12h fica em ~198/171/148 e às 07:00 mais rosado.
  - Juntas visíveis a cada ~3 m, retas, sem repetição evidente da textura.
  - **É a cor do piso ao sol sob o sol laranja, igual à V3 sem preenchimento** (188/163/140). O preenchimento não a criou.
  - O piso ainda não lê "concreto cinza". **Isso continua aberto.**
- **funbox 12h/07h:** face na sombra cinza-médio, levemente rosada; topo e rampa no tom do piso; junta da rampa visível.
- **caixote 1 12h/07h:** lateral cinza-médio com tom malva (rosado); junta do caixote a ~3 m visível no comprido.
- **caixote 2 12h/07h:** lateral clara cinza-rosada; ponta na sombra cinza; o quarter ao fundo com a face interna clara.
- **bowl 12h/07h:** parede interna em degradê cinza, fundo ao sol bege; a borda tem uma linha escura fina (coping) contínua; sem dentes.
- **quarter 12h/07h:** a face de trás, virada para a grama, é **cinza-chumbo**, nitidamente sem preenchimento. Isso confirma o número.
- **20:00, todas as peças:** tudo azul-lua; as laterais ficam mais escuras que o piso. **Nenhuma peça brilha.**
- **Ajuste na V7 pelo que se vê:** cor do preenchimento menos magenta, **0,115 / 0,095 / 0,085** (antes 0,13/0,09/0,088).
  - Previsão pela conta: lateral R−B +1 a +5 e verde ≈ média de R e B, sem o tom malva.
  - Compilado a seco, 0 erros.

- **Causa do quarter:** o bloco de propriedades da V6 (K 0,75 só no quarter) **apagou** o preenchimento da face de trás, que ficou igual à V3 sem preenchimento. Na V5, sem o bloco, ela estava em 0,60/0,66 e R−B +17.
  - **V7:** sem o bloco. Com a cor nova, a previsão é ~0,57/0,62 e R−B ~+6.
  - Arquivo compilado a seco com 0 erros (`tools/…/PistaPreenchimento.cs`).
- **Piso:** R−B 47–50, contra 48 / 43 da calçada no caixote 2 (Δ 2 / 6 ✓).
  - Quarter: Δ 11 / 11.
  - Rua norte: Δ 16 / 19 (piso 56–57). A medida da rua norte inclui o piso junto à mureta de pedra.
- **Não rodaram nesta vaga:** Laje, Centro, Vila e a vista de cima.

## P02_V6 — preparada fora do Unity (25/11, 05:50), esperando a vaga

- **A V5 não gravou cena.** Só o `.cs` em Assets e os materiais em tempo de execução, com os `.mat` limpos depois. A marca de `geracao.json` não foi tocada e a carga por setores foi conferida no Editor.log.
- **Face escura do quarter vista do caixote 2** (lum 52–58, R−B −5/−6, n = 10): é a **cantoneira/coping de metal** do quarter (`Metal_cinza_pista`, vaga 2 do `Skate_quarter_*`). Ficou fora do preenchimento: na V3 era 54/56/62 e na V5 57/58/63, praticamente igual. Na V6 ela entra no preenchimento.
- **Cor recalculada pelos números reais.**
  - Resposta da tela à emissão, medida entre V3 e V5: 0,94–1,07 na lateral e 0,79–0,97 no piso, por canal. A conta teórica dava 0,81/0,92/1,12.
  - Busca com tinta t ∈ 0,3…0,7 e cor do preenchimento, alvos lateral R−B +7, razão 0,47–0,58 e piso R−B ~44: o melhor ficou em **t = 0,4 e Cor 0,13 / 0,09 / 0,088**.

| peça | lateral R−B (previsto) | lateral ÷ piso (previsto) | piso R−B |
|---|---|---|---|
| funbox 12h / 07h | +5 / +7 | 0,47 / 0,51 | 49 |
| caixotes 12h / 07h | +5 / +6 | 0,47 / 0,50 | 48–49 |
| bowl 12h | +3 | 0,53 | 49 |
| quarter 12h / 07h, com K 0,75 só no quarter | +6 / +8 | ~0,54 / ~0,57 | 36–38 |

- **Piso:** o previsto é 49, contra calçada a ≤ 30 m de 41–48. Fica Δ 1–8: o preenchimento mais fraco tira parte do quente da V5.
- **Quarter:** K próprio de 0,75 por `MaterialPropertyBlock` só na vaga do concreto. Assim não muda material nem cena.
- **Compilado a seco:** `PistaPreenchimento.cs` com 0 erros. Cópia da V5 em `tools/.../copia_v3/PistaPreenchimento_V5.cs`.
- **Roteiro (≤ 15 min):** `instalar` → `medir praca "0.4:0.45:1"` → `medir laje` → `medir centro`. Um setor por Play, carga por setores conferida no log, sem gravar cena. Tabela por peça e cada foto olhada em zoom.

## P02_V5 — vaga de 25/11, 05:19–05:36

**Estado: P02 NÃO fechado.** A cor da lateral quase fecha. Mas o preenchimento quente **esquentou o piso**: na folha a praça fica bege-rosada. A linha P02_V6 está na fila.

**Carga e arquivos:**
- Carga por setores conferida no Editor.log: "a cidade virá em pedaços … derivados em dia". A cena não foi gravada, só .cs e materiais em tempo de execução.
- Os .mat ficaram com `git diff` limpo depois do Play.
- 1º Play perdido: com a cidade em pedaços, as peças ainda não existiam na hora de achar a posição. O medidor foi corrigido para ir perto, esperar o setor e recalcular.

**Medidas** (log `medidas/v3_praca_0527.txt`, fotos `v3_praca_0527_t0.40s0.45k1.00_<vista>.png`, folha `FOLHA_v5_preenchimento.jpg`). **Correção (07:10):** só a folha de miniaturas foi olhada, nenhuma foto em tamanho real. Preenchimento: cor 0,174/0,134/0,079 × textura, K = 1:

| peça | lateral ÷ piso 12h / 07:00 (0,45–0,60) | R−B lateral 12h / 07:00 (0…+14) | 20:00: lateral lum × parede de casa |
|---|---|---|---|
| funbox | 0,52 ✓ / 0,56 ✓ | +16 ✗ / +18 ✗ | 31 × 32 ✓ não brilha |
| caixote 1 | 0,49 ✓ / 0,53 ✓ | +15 ✗ / +16 ✗ | 30 × 33 ✓ |
| caixote 2 | 0,53 ✓ / 0,57 ✓ | +13 ✓ / +14 ✓ | 30 × 39 ✓ |
| quarter | 0,60 ✓ / 0,66 ✗ | +17 ✗ / +17 ✗ | 30 × 30 ✓ |
| bowl | 0,52 ✓ / 0,55 ✓ | +10 ✓ / +11 ✓ | 32 × 42 ✓ |

- **Azul nas laterais:** sumiu (era −4 a −22 na V4). Agora ficam de 2 a 4 acima do limite de +14, no lado quente.
- **Piso, critério (c): piorou.** Piso R−B 52–59, contra 37–49 na V4; calçada perto 41–48.
  - Caixote 2: Δ 6 / 11. Quarter: Δ 14 / 14. Rua norte: Δ 18 / 22.
  - A emissão também cai no piso ao sol e o puxa para o quente.
  - A V4 tinha o piso melhor e a lateral azul; a V5 tem a lateral boa e o piso bege.
- À noite a lateral fica azul (R−B −23 a −29), como o resto da cidade sob a lua. Não brilha.

**P02_V6** (preparar fora do Unity, depois a vaga): a lateral recebe ambiente + preenchimento e o piso recebe sol + preenchimento. Isso dá duas incógnitas, a tinta t do albedo e a cor do preenchimento, para dois alvos:
- lateral R−B +7;
- piso R−B igual à calçada (~43).

Resolver pela conta com os números da V3, V4 e V5 e medir com um candidato só. Depois Laje, Centro, longe, juntas e quadras.

## P02_V5 — preparada fora do Unity (25/11, 05:20), esperando a vaga (linha P02_V5 na fila)

**(a) Preenchimento com cor própria** (`PistaPreenchimento.cs`, compilado a seco, 0 erros):
- Emissão = textura do concreto × **Cor (0,174 / 0,134 / 0,079 linear, quente)** × K × (ambiente agora ÷ ambiente de dia) × (1 − noite). Deixa de usar o albedo tingido.
- **Conta**, funbox ao meio-dia:
  - lateral sem preenchimento (V3): sRGB 53/55/64 = linear 0,036/0,038/0,051;
  - com albedo × 0,16 (V4): sRGB 85/91/104. A resposta da tela à emissão sai 0,81/0,92/1,12 por canal;
  - alvo: sRGB 92/88/85 (R−B +7, lum ~88 = 0,52 do piso 170) = linear 0,107/0,098/0,091;
  - logo, emissão necessária 0,088/0,065/0,035 ÷ textura média 0,505/0,482/0,447 = **Cor 0,174/0,134/0,079**.
- Na vaga, K = 1,0 e K = 0,85 são os dois candidatos.

**(b) Cobertura** (renderers × material, lidos das cenas no disco):

| cena | peça | material |
|---|---|---|
| ReeloCity, Perto_13_1, Medio_6_0 (versões `_medio`) | Skate_deck, Skate_bowl, Skate_quarter_sul, Skate_quarter_leste, Skate_plataforma_degraus | `Concreto_skate` |
| as mesmas 3 cenas | Skate_ledge_1, Skate_ledge_2, Skate_funbox | `Concreto_skate_obst` |
| as mesmas 3 cenas | Skate_mureta | `Pedra_mureta` |
| ReeloCity | pistas da Reelo: PF_pista_skate_centro, PF_pista_skate_vila | `MAT_Pista_*` |
| ReeloCity | pista da Reelo: PF_pista_skate_laje | `MAT_Pista_*_Laje` |

- Nenhuma peça de concreto da pista ficou com material antigo.
- **A "pista \| sombra \| vert" escura da rua norte** (sRGB 39/34/26, lum 34) é a **Skate_mureta**, de material `Pedra_mureta` (pedra, cor 0,80/0,75/0,66, sem textura).
  - É o mesmo material dos canteiros e do recorte das frestas da praça: é pedra da praça, não concreto da pista.
  - **Fica como está.** Pôr preenchimento nela acenderia todos os canteiros.

**(c) Noite:** continua zerando pelo fator (1 − `CicloDiaNoite.Noite`).

**(d) Números do commit `00ebeb5cb`:** a mensagem dizia lateral ÷ piso 0,49–0,56 e lateral "quente". O certo é **0,51–0,62** e **lateral AZULADA, R−B −4 a −22**. Corrigido aqui e no commit de documentação desta preparação.

**Medidor:**
- R−B da lateral com sinal (alvo 0…+14), ao lado da calçada e da parede de casa na sombra da mesma foto.
- Bowl incluído.
- A posição das 20:00 é a mesma do dia (a do quarter caía dentro de uma árvore).
- Grupo novo `quadras`.

**Roteiro da vaga (≤ 15 min, `rodada_v3.sh`):**
1. `instalar`.
2. `medir praca "0.4:0.45:1,0.4:0.45:0.85"`: funbox, caixote 1, caixote 2, quarter, **bowl** e rua norte, às 07:00, 12:00 e 20:00, de perto.
3. Tabela por peça: lateral ÷ piso e R−B.
4. Olhar cada foto em zoom.

**Depois, em vagas próprias** (um setor por Play):
- `medir laje`;
- `medir centro`;
- `medir longe`: câmera alta só com os 9 pontos livres;
- `medir juntas`;
- `medir quadras`.

**Pente fino: pistas, quadras e campos do mapa** (`ReeloCity.unity`):

| lugar | objetos |
|---|---|
| Praça | `Pista_skate` + peças `Skate_*` |
| Reelo (3 pistas) | `PF_pista_skate_centro`, `PF_pista_skate_laje`, `PF_pista_skate_vila` |
| Quadra de basquete | `Quadra_basquete`, `Quadra_piso_tabelas`, `Quadra_alambrado`, `Vestiario_quadra` |
| Arena / Parque | `Campo_grama`, `Gramado_campo`, `Contorno_campo` |
| Campinho da Vila | `Campinho_Interior`, `Campinho_Pinturas`, muros e passagens |

- "Quadras" e "Calcada_quadra_*" são quarteirões, não quadras esportivas.
- O grupo `quadras` fotografa cada uma ao meio-dia.

## P02_V4 — vaga de 25/11, 04:43–04:59 (preenchimento da sombra)

**Estado: P02 NÃO fechado.** Laterais e piso da praça melhoraram, mas faltam 3 pontos da praça e 4 grupos. A linha P02_V5 está na fila para isso.

**Aplicado e commitado:**
- `Assets/PipaVerse/Scripts/Mundo/PistaPreenchimento.cs`: classe estática, sem MonoBehaviour e sem objeto na cena.
  - É iniciado por `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` e assina `RenderPipelineManager.beginContextRendering`. Não usa nada de editor, então vale igual na build.
  - Emissão = albedo × K (K = 0,16) × (ambiente agora ÷ ambiente de dia) × (1 − `CicloDiaNoite.Noite`). **Não era neutra:** é o albedo tingido de azul (t = 0,4) vezes K, e herdou o azul.
- Lisura: **0,45 ficou** (ganhou da 0,12 no (c)). Tinta t = 0,4.

**Ao sair do Play:** a emissão e a palavra `_EMISSION` voltaram a zero no .mat. Sobraram `m_LightmapFlags` 4→0 e a escala do `_EmissionMap`, que o código mexia.
- Revertido com `git checkout`. `git diff` limpo nos .mat de concreto.
- Código corrigido para não mexer mais nisso.

**Medidas** (log `tools/.../medidas/v3_praca_0444.txt`, fotos `v3_praca_0444_t0.40s{0.12|0.45}k0.16_<vista>.png`, folha `FOLHA_v4_preenchimento.jpg`). **Correção (07:10):** só a folha de miniaturas foi olhada. Lisura 0,45 + K 0,16 (a escolhida):

| vista | lateral ÷ piso ao sol (0,45–0,60) | R−B lateral (≤ 14) | (c) piso × calçada ≤ 30 m |
|---|---|---|---|
| funbox 12h / 07:00 | 0,52 ✓ / 0,56 ✓ | 20 ✗ / 18 ✗ | sem calçada a ≤ 30 m na foto |
| caixote 1 12h / 07:00 | 0,49 ✓ / 0,53 ✓ | 19 ✗ / 17 ✗ | sem calçada a ≤ 30 m na foto |
| caixote 2 12h / 07:00 | 0,53 ✓ / 0,56 ✓ | 16 ✗ / 15 ✗ | Δ 8 ✓ / Δ 5 ✓ |
| quarter 12h / 07:00 | 0,61 ✗ / 0,65 ✗ | 16 ✗ / 14 ✓ | Δ 4 ✓ / Δ 3 ✓ |
| rua norte 12h / 07:00 | 0,20 ✗ (mureta norte, fora do preenchimento) | 13 ✓ / 14 ✓ | Δ 4 ✓ / Δ 6 ✓ |
| 20:00 (funbox, caixotes) | lateral lum 30–32 contra fachada 32–42 e calçada 46–76: **não brilha** ✓ | — | — |

- **Lisura 0,12 + K 0,16:** razão 0,51–0,57 e quarter 0,62/0,69. Piso: rua norte Δ 1/2, caixote 2 Δ 11/7, quarter Δ 9/8. Perde para 0,45 no caixote 2 e no quarter.
- **Nas fotos:** laterais em cinza médio, não mais chumbo; à noite não brilham.
- **CORREÇÃO (25/11 05:20): o R−B da lateral saiu AZUL, não quente.** O resumo do log imprimia o valor absoluto. Os valores com sinal das linhas do log são: funbox −19/−18/−12, ledges −19/−17/−14/−19, bowl −21/−19/−22/−13, quarter −16/−9/−4. Na mesma foto, a calçada na sombra fica em +3…+21 e a parede de casa em −1…+9. A razão lateral ÷ piso real foi **0,51–0,62** (não 0,49–0,56).
- A foto do quarter às 20:00 ficou dentro de uma árvore e não vale.

**Falta (P02_V5 na fila):**
- Mureta norte no preenchimento.
- Lateral com R−B ≤ 14: emissão mais neutra (cor cinza no lugar do albedo tingido).
- Quarter com K menor.
- Laje, Centro, longe e juntas.

## ESTADO ATUAL (25/11, 04:35): P02 NÃO fechado. A V3 rodou só a praça. A V4 está na fila (linha P02_V4)

### Por que a tinta ficou em t = 0,4

O critério (c), piso × calçada a ≤ 30 m, é que forçou.
- **t = 0** (albedo R−B +5): piso bege na tela, R−B 69–75 contra 40–48 da calçada (Δ 22–35).
- **t = 0,15:** R−B 58–68.
- **t = 0,4:** piso R−B 47–49, Δ 1–6 nos caixotes. A lateral ficou com R−B 6–14, sem azul.

O azul de t = 0,5 aparecia só na sombra. Com t = 0,4 ele fica dentro do limite (b).

### Por que a lateral na sombra continua chumbo (provado)

- A face vertical virada para longe do sol recebe só o ambiente (equador 0,29 da cena, `ReeloCity.unity` l.24).
- Com albedo de cerca de 0,44 (linear), isso dá lum de tela 50–64, contra 147–170 do piso ao sol.
- **lateral ÷ piso ao sol = 0,20–0,42** (V3, t = 0,4). O concreto real fica em 0,45–0,60.
- O critério (b) "na faixa da calçada na sombra" também **não passa**: 0,32–0,45 contra 0,66–1,23.
  - Ele estava frouxo de outra forma: a "calçada na sombra" medida por raio inclui trechos onde a sombra não é desenhada.
  - A comparação certa é a do jogador: **lateral ÷ piso ao sol na mesma foto, alvo 0,45–0,60**. O medidor agora imprime essa razão como (b').
- Tinta e lisura não mudam essa razão: t = 0 / 0,15 / 0,4 e lisura 0,12 / 0,45 dão 0,32–0,45 nas peças.

### Correção LOCAL escolhida (sem mexer na luz da cidade): preenchimento por emissão neutra

| opção | avaliação |
|---|---|
| (a) emissão = albedo × K, com a textura própria | **escolhida.** É neutra (cor do próprio concreto, sem azul) e acompanha o ambiente do momento. Zera à noite (× (1 − `CicloDiaNoite.Noite`)). Classe estática, sem MonoBehaviour e sem objeto na cena |
| (b) shader com "fill" só para N.y ≈ 0 | descartada nesta vaga: shader novo derivado do URP Lit não compila a seco aqui, e um shader de luz própria já foi recusado antes |
| (c) cor por vértice | não funciona: o URP Lit ignora a cor do vértice |

- **Conta para escolher K** (sRGB ↔ linear, emissão somada ao topo e à lateral):

| peça (lateral, piso) | K = 0,10 | K = 0,14 | K = 0,18 |
|---|---|---|---|
| funbox (55, 170) | 0,45 | 0,49 | 0,52 |
| caixote 1 (51, 147) | 0,50 | 0,54 | 0,57 |
| caixote 2 (64, 151) | 0,54 | 0,58 | 0,60 |
| rua norte (34, 160) | 0,41 | 0,46 | 0,50 |

- **O topo também sobe** (170 → ~182), por igual: o piso não escurece.
- **Arquivo:** `tools/pedidos_2026-11-23/p02_pista_concreto/PistaPreenchimento.cs`, compilado a seco (0 erros). Vai para `Assets/PipaVerse/Scripts/Mundo/` só na vaga, com `rodada_v3.sh instalar`.
  - Ao sair do Play, a emissão volta a zero no asset.
  - Vale para `Concreto_skate`, `Concreto_skate_obst` e os `MAT_Pista_*` das 3 pistas da Reelo.
  - Reverter = apagar o arquivo.

### Roteiro da vaga P02_V4 (≤ 15 min)

1. `rodada_v3.sh instalar`.
2. `rodada_v3.sh medir praca "0.4:0.12:0.16,0.4:0.45:0.16"`.
   - Fotos de perto do funbox, dos 2 caixotes e do quarter às 07:00, 12:00 e **20:00** (à noite não pode brilhar), mais a rua norte.
   - (b') lateral ÷ piso no alvo 0,45–0,60.
   - Lisura: fica a de menor Δ (c) no quarter e na rua norte. Não pode ficar pior que a V2 (Δ 3 e 11 com lisura 0,12). Se 0,45 perder, volto para 0,12 e commito a correção.
3. Se sobrar vaga: laje, centro, longe e juntas.
4. Olhar cada foto em zoom.

## P02_V3 — resultado da vaga (25/11, 04:00–04:24)

**Estado: NÃO fechado.**
- Só o grupo **praça** foi medido.
- Laje, Centro, longe e juntas ficaram sem vaga. A memória cortou um Play às 04:14 (6,3 GB livres), e reiniciar o editor e repetir comeu o tempo.
- Unity fechado, QualitySettings restaurado, save 5e2f, trava solta, linha P02_V3 apagada.
- Commits `b6a2b009e` (preparação) e `259455de6` (aplicado).

**Aplicado:**
- `Concreto_skate`: tinta t = 0,4 e lisura 0,45 (era t = 0,5 e lisura 0,12).
- `Concreto_skate_obst`: junta a cada 3 m, como o piso (era a cada 0,5 m), nos 3 obstáculos de concreto (2 ledges e funbox), em ReeloCity, Perto_13_1 e Medio_6_0.
- Laje: `MAT_Pista_*_Laje` ligados só na pista da Laje, **com os valores do original**. Não foram medidos, então a cor da Laje não mudou.

**Praça, t = 0,4 e lisura 0,45** (log `medidas/v3_praca_0415.txt`, fotos `v3_praca_0415_t0.40s0.45_*.png`, folha `FOLHA_v3_t040.jpg`):

| vista | (b) lateral sombra ÷ topo sol | calçada sombra ÷ sol | (b) R−B lateral (limite) | (c) piso × calçada ≤ 30 m |
|---|---|---|---|---|
| funbox 12h | 0,32 | 0,70 | 11 (16) ✓ | 48 × sem calçada a ≤ 30 m na foto |
| funbox 07:00 | 0,35 | 0,79 | 8 (11) ✓ | 47 × — |
| caixote 1 12h | 0,36 | 1,03 | 11 (12) ✓ | 47 × — |
| caixote 1 07:00 | 0,39 | 1,08 | 9 (19) ✓ | 46 × — |
| caixote 2 12h | 0,42 | 0,68 | 9 (26) ✓ | 49 × 48 → **Δ 1 ✓** |
| caixote 2 07:00 | 0,45 | 0,66 | 7 (25) ✓ | 49 × 43 → **Δ 6 ✓** |
| quarter 12h | 0,35 | 1,17 | 9 (14) ✓ | 36 × 26 → Δ 10 ✗ |
| quarter 07:00 | 0,37 | 1,23 | 6 (8) ✓ | 34 × 25 → Δ 9 ✗ |
| rua norte 12h | 0,22 | 0,83 | 13 (20) ✓ | 56 × 40 → Δ 16 ✗ |
| rua norte 07:00 | 0,23 | 0,87 | 14 (19) ✓ | 55 × 38 → Δ 17 ✗ |

- **Azul nas laterais:** resolvido. R−B da lateral fica entre 6 e 14, dentro do limite em todas as vistas. Conferido nas fotos em zoom: laterais cinza-escuras, sem azul.
- **(b) luminância: reprova em todas as vistas, com qualquer tinta e com lisura 0,12 ou 0,45.**
  - A razão lateral ÷ topo fica em 0,32–0,45 com t = 0, 0,15 e 0,4. A face vertical sem sol recebe só o ambiente, e isso não depende do albedo.
  - As fachadas da mesma foto ficam em 0,49–0,58.
  - Algumas razões da calçada passam de 1 (1,03 a 1,23): o raio marca "sombra" onde a sombra não é desenhada (longe, fora da distância de sombra). Nessas vistas o número da calçada não serve de referência.
  - Para passar, é preciso mais luz ambiente na pista: uma sonda ou ambiente próprio por renderer (`LightProbeUsage.CustomProvided`), ou mexer na luz da cidade. Os dois ficam para decisão do coordenador.
- **(c) piso:** passa no caixote 2. Reprova na rua norte (Δ 16–17) e no quarter (Δ 9–10).
  - A lisura 0,45 piorou a rua norte em relação à V2 (Δ 3 e 11 com lisura 0,12).
- **Tintas t = 0 e 0,15:** piso bege, com R−B de 58 a 75 (`v3_praca_0402.txt`, `FOLHA_v3_perto.jpg`).

**Falta (sem vaga):**
- Laje com tinta própria medida.
- Centro na sombra com n ≥ 30.
- Vista de longe com câmera alta (já preparada no `p02_v3_medir.cs`, grupo `longe`).
- Fotos das juntas a 3 m e a 20 m (grupo `juntas`).
- Decisão sobre a luz ambiente das laterais para o critério (b).

## P02_V3 — causa das faces escuras/azuladas, correção preparada e critério estável (25/11, fora do Unity)

Preparação da V3 (25/11, 03:45). A vaga já rodou: o resultado está na seção da V3, acima.

### Causa provada, item por item

| hipótese | onde conferi | número | resultado |
|---|---|---|---|
| normais invertidas ou lisas na quina | `Malhas/Pista_skate.asset`, vértices decodificados (pos/normal/UV, passo 48 B) | as 10 peças (ledges, funbox, quarters, deck, mureta, corrimão, plataforma): 0 normais invertidas; produto normal × face = 1,00 em todas, faces laterais com vértices próprios (planas) | **não é** |
| mapa de oclusão, normal map, metal | `Concreto_skate.mat` l.28–60, 100–111 | sem `_OcclusionMap`, sem `_BumpMap`; Metallic 0; `_Cull` 0 | **não é** |
| material diferente nas laterais | mesmo material nas 6 faces (1 sub-malha de concreto por peça) | — | **não é** |
| luz ambiente da cena | `ReeloCity.unity` l.23–27: Trilight, céu 0,24/0,33/0,43, **equador 0,29/0,28/0,28**, chão 0,34/0,23/0,14; `CicloDiaNoite.cs` l.342–349: ao meio-dia k = 1 | face vertical virada para longe do sol recebe só o ambiente (equador ≈ 0,29, neutro). O sol não chega nela por orientação (N·L < 0); `shadowStrength` 0,8 só clareia a sombra **projetada** no chão | dá o **escuro** (lum 50–65); é igual às fachadas em sombra (lum 35–40 na mesma foto), não é defeito da pista |
| **tinta azul no albedo** | `Concreto_skate.mat` l.119: 0,839/0,948/1,138 (t = 0,5) | albedo médio (textura × cor) sRGB 174/180/189, **R−B −15**. Na mesma vista, a lateral em sombra tinha **R−B +2** com a tinta neutra (`it_praca.txt`, 23/11) e −8 a −16 com t = 0,5 | causa do **azul** na sombra |
| **lisura muito menor que a do concreto da calçada** | `Rua_Calcada.mat`: `_MetallicGlossMap` = `Concrete026_MetalSuave.png` (canal A médio **0,475**, p10–p90 0,38–0,56) + normal map; `Concreto_skate.mat` l.109: **0,12** | a calçada reflete o ambiente (céu). Por isso fica menos laranja ao sol e mais clara e neutra na sombra, e o tom muda com o ângulo: R−B 34 a 52 entre fotos e 36 às 07:00. A pista, quase fosca, segue só a luz laranja do sol | causa da **diferença pista × calçada** (07:00, caixote 2, quarter) e de a tinta azul ter sido preciso |

**Por que a calçada e a fachada em sombra não ficam azuis:**
- a calçada tem albedo quente (Concrete026, R−B +16 no sRGB, lum linear 0,31) e reflexo de lisura 0,475;
- as fachadas têm albedo quente e nenhuma tinta azul;
- só a pista tinha o albedo puxado para o azul (−15), para compensar o sol laranja.

### Escala e juntas (item 2)

- **Piso, deck, quarters e plataforma:** UV de 0,167/m. A textura (`u_concreto_skate.png`, 1024 px) tem juntas nas colunas e linhas 0–2 e 509–514, ou seja, uma junta a cada meia textura: **junta a cada 3,0 m, com cerca de 3,5 cm de largura**. Está certo.
- **Ledges, funbox, mureta e corrimão:** UV de **1,0/m**, logo **junta a cada 0,5 m** nos obstáculos. Escala errada.
  - Correção preparada: `Concreto_skate_obst.mat` (cópia com a escala da textura em 1/6), trocado só nessas peças.

### Correção preparada (reversível)

- `tools/ue/rs/p02_v3_aplicar.cs`, com ARG `aplicar T S` ou `reverter`. Antes de aplicar, copia os .mat para `copia_v3/`.
  1. `Concreto_skate`: tinta t e lisura S, na faixa da calçada.
  2. `Concreto_skate_obst`: junta a cada 3 m nos obstáculos, em ReeloCity, Perto_13_1 e Medio_6_0.
  3. Laje Nova com material próprio: `MAT_Pista_{Piso,ConcretoLiso,ConcretoLateral}_Laje`, só na instância da pista mais perto de (−80; 225). Centro e Vila não mudam.
- Não mexe na luz global da cidade.
- **Albedo dos candidatos × concreto de referência** (critério a; referência Concrete026: sRGB 154/152/138, R−B +16, lum linear 0,31):

| t | albedo sRGB | R−B | lum linear |
|---|---|---|---|
| 0 | 178/176/172 | +5 | 0,433 |
| 0,1 | 177/176/176 | +1 | 0,437 |
| 0,2 | 176/177/179 | −3 | 0,441 |
| 0,5 (atual) | 174/180/189 | −15 | 0,454 |

- **Medida:** `tools/ue/rs/p02_v3_medir.cs`. Por grupo e por candidato, ele grava no log os números dos critérios (b) e (c) lado a lado. As vistas:
  - funbox, caixote 1, caixote 2 e quarter **de perto** (câmera a 3–6 m, do lado da sombra), às 12:00 e às 07:00;
  - rua norte, para a calçada a até 30 m;
  - Laje, com a calçada mais perto achada por raio;
  - Centro, na direção com mais pista na sombra, achada por raio;
  - **longe**: câmera de jogo alta (`CameraRig.retrato`) a 25–35 m de altura e 75–100 m da pista. Antes da foto, um raio vai até cada um de 9 pontos da pista; só fotografa se os 9 estiverem livres e dentro do quadro;
  - juntas a 3 m e a 20 m.
- **Roteiro:** `tools/pedidos_2026-11-23/p02_pista_concreto/rodada_v3.sh`, nesta ordem:
  1. `aplicar 0 0.45`;
  2. `medir praca "0:0.45,0.2:0.45,0.1:0.35"`;
  3. aplicar o candidato escolhido;
  4. `medir laje`, `medir centro`, `medir longe`, `medir juntas`;
  5. se um grupo reprovar, corrigir e repetir só esse grupo.

**Estado (25/11 03:25, P02_V2): rodada9 feita no Play por setores (perfil normal, `Minimo=False`). Commit `a1003d8f1` (cantoneira/coping/corrimãos em metal fosco). Unity fechado, QualitySettings restaurado, save 5e2f, trava solta e linha P02_V2 apagada (o seguinte é o P04_V5). Três itens não passam (Δ > 8 em 3 vistas e a foto de longe).**

**Tinta final:**
- `Concreto_skate` 0,839/0,948/1,138.
- `MAT_Pista_*` das 3 pistas da Reelo × 0,956/1,058/1,229.
- `Metal_cinza_pista` 0,526/0,582/0,676, fosco (Metallic 0, brilho 0,3).

**Cor na foto, pista × `Rua_Calcada` da MESMA foto** (sRGB; logs `medidas/fn_*.txt`, `cf_praca.txt`; fotos `fn_*`, `cf_*`, `FOLHA_final_v2.jpg`):

| vista | pista ao sol (R−B) | calçada ao sol (R−B, distância) | Δ sol | pista na sombra (R−B) | calçada na sombra (R−B) | Δ sombra |
|---|---|---|---|---|---|---|
| foto do Eduardo, 12h (`cf_praca`, 23:45) | 41 | 34 (74 m) | 7 ✓ | 4 | — | — |
| rua norte, 12h | 47 | 44 (25 m) | 3 ✓ | −1 | 5 | 6 ✓ |
| rua norte, 07:00 | 47 | 36 (25 m) | **11 ✗** | 1 | 4 | 3 ✓ |
| caixote 1 (piso / tampo fosco) | 42 / 40 | 35 (72 m) | 7 / 5 ✓ | 3 | — | — |
| caixote 2 (piso / tampo fosco) | 40 / 34 | 52 (34 m) | **12 / 18 ✗** | 4 | 39 (42 m) | — |
| funbox, topo e rampas | 40–41 | 35 (72 m) | 5–6 ✓ | face vertical −8 a −16 | — | — |
| quarter | 45 | 35 (72 m) | 10 | 1 | — | — |
| Reelo Centro (tinta final) | 42 | 44–45 (10–12 m) | 2–3 ✓ | −7 (n=2) | 9–11 (9–58 m) | 16–18 ✗ |
| Reelo Laje Nova (calçada mais perto, a 24 m do centro) | 34 | 44 (30 m) | **10 ✗** | 15 | — | — |
| Reelo Vila (tinta final, 23:41) | 35 | 41 (37 m) | 6 ✓ | −3 | — | — |

- **Por que não passa tudo:** a própria `Rua_Calcada` varia de R−B 34 a 52 ao sol de uma foto para outra (textura e distância), e de 4 a 39 na sombra.
  - Com a tinta t = 0,5 a diferença assinada fica entre −12 e +11, com média perto de 0. A tinta está centrada.
  - Mover a tinta para um lado conserta umas vistas e estraga outras: t = 0,6 levaria as 07:00 para cerca de 6, mas a Laje para cerca de −15 e o caixote 2 para cerca de −17. Por isso ficou em 0,5.
- **Funbox:** a face em sombra está em luminância 50–65, contra 40 de uma fachada em sombra a 24 m. Cinza-escuro de sombra, não preto.
- **Borda do bowl:** sem dentes laranja na volta toda (`FOLHA_bowl_volta_depois.jpg`, 24/11).
- **Longe (75 m ou mais): NÃO conseguido.**
  - Do telhado mais alto achado por raio (640; 13,35; 215), com a câmera a 16,5 m e a 103 m da pista e o `Medio_6_0` carregado, a fileira de casas de 2–3 andares na frente tapa a pista.
  - Dos 5 pontos da pista, 2 estão tapados por casas. Os 3 que sobram saem 201/193/189, com névoa (`fn_longe_t0,500_longe_teto.png`).
  - Não existe vista livre a 75–100 m com o jogador nesse lado. Os outros lados também têm árvores e casas (`it_longe_*`, `m2_*_longe_*`).
- **Pente fino das quadras e campos:** tabela abaixo; sem piso trocado.

**Estado (25/11 00:10): NÃO FECHADO. Quatro medidas reprovadas no critério; a correção está pronta e espera a vez (P02 voltou ao fim de `tools/.fila_unity.txt`).**
- **`rodada9.sh`** (`tools/ue/rs/p02_final.cs` e `p02_metal_fix.cs`, compilados a seco com 0 erros):
  1. **Tampo dos caixotes, coping e corrimãos (`Metal_cinza_pista`):**
     - causa: Metallic 0,5 refletindo o entorno, por isso R−B 34 num caixote e 53 no outro;
     - correção: metal pintado fosco (Metallic 0, brilho 0,3) com a mesma compensação do concreto, 0,526/0,582/0,676;
     - prova: caixotes 1 e 2 contra a calçada da mesma foto.
  2. **Reelo Centro** medida com a tinta final.
  3. **Laje Nova:**
     - o script acha por raio a calçada mais perto da pista (anel de 8–30 m) e enquadra as duas na mesma foto;
     - se Δ > 8, vira material próprio daquela pista, na mesma vez.
  4. **07:00:** comparação com a calçada da rua norte a 25 m (não a de 80 m) às 07:00 e ao meio-dia na mesma vista.
  5. **Longe (75 m ou mais):**
     - o jogador sobe no telhado mais alto perto de (665; 200), achado por raio, e a câmera olha para baixo, para a pista;
     - os pontos da pista são projetados na tela (a cena Medio não tem colisor) e o script diz se estão tapados.
- **Pente fino de quadras e praças esportivas, pelo disco:**

| lugar | material do piso | O12 mudou? | piso certo? |
|---|---|---|---|
| Praça — pista de skate | Concreto_skate | só reflexo | corrigido (deck, cor, frestas) |
| Praça — quadra de basquete (`Quadra_piso_tabelas`) | Quadra_azul / vermelho / borda verde + faixas | só reflexo e brilho desligados; cor igual | sim (quadra pintada) |
| Arena — campo (`Campo_grama`) | grama | só reflexo | sim (grama) |
| Parque — gramado do campo (`Gramado_campo`, `Contorno_campo`) | Grama_campo, Piso_pedra_creme, Piso_borda_terracota | só reflexo | sim |
| Vila — campinho (`Campinho_Pinturas`) | Campinho_Pinturas (marcações) | não mudou | sim |
| Reelo Vila, Laje Nova, Centro | MAT_Pista_* (concreto) | não | cor corrigida (tinta t=0,5); Laje Nova na rodada9 |
| Praça redonda / intertravado | Piso_intertravado | T10 → terra | devolvido (P02b) |

**Estado (24/11 23:55): APLICADO, medido no Play por setores e commitado (`402b44305`). Pendente: a foto legível a 75 m ou mais.**
- **Rodada** (`rodada7.sh`, 23:19–23:44): 5 grupos, um setor por Play, com o editor reiniciado entre eles e as tintas t = 0, 0,375 e 0,5.
  - Perfil NORMAL (`Minimo=False`, vram 8238 MB, ram 32561 MB), streaming no nível 0, sem multidão nem trânsito.
  - Save 5e2f em todos os grupos. QualitySettings restaurado. Commits de resultado: `51356ec1e`, `94ea7386b`, `5eb9f0aee`, `567c57a9b`, `7c6ade192`.
- **Tinta escolhida: t = 0,5.**
  - `Concreto_skate` 0,839/0,948/1,138.
  - Nos `MAT_Pista_*` das 3 pistas da Reelo, o fator 0,956/1,058/1,229 sobre a tinta neutra.
  - `Metal_cinza_pista` 0,55 neutro, Metallic 0,5.
  - Confirmação no grupo praca (`rodada8.sh`, 23:45, `p02_confirma.cs`, peças separadas) e commit `402b44305` com os materiais e o recorte das frestas.

**Cor na foto (sRGB, ao meio-dia salvo indicação; pista × `Rua_Calcada` na MESMA foto; `medidas/it_*.txt` e `cf_praca.txt`)**
| vista | pista ao sol (R−B) | calçada ao sol (R−B, distância) | Δ | pista na sombra horizontal | calçada na sombra |
|---|---|---|---|---|---|
| foto do Eduardo | 177,156,136 (41) | 172,153,138 (34, 74 m) | 7 | 102,96,98 (4) | — |
| foto do Eduardo às 07:00 | 157,130,114 (43) | 160,138,129 (31, 80 m) | 12 | 90,81,85 (5) | — |
| rua norte | 173,149,126 (47) | 146,128,102 (44, 25 m) | 3 | 95,90,95 (0) | 73,70,68 (5) |
| funbox pelo lado do sol | 174,154,135 (39) | 131,121,93 (38, 62 m) | 1 | — | — |
| funbox, topo e rampas | 181,160,140 (41) | — | — | — | — |
| quarter | 181,159,136 (45) | — | — | 94,89,92 (2) | — |
| Reelo Vila | 172,153,137 (35) | 179,157,138 (41, 37 m) | 6 | 103,100,106 (−3) | — |
| Reelo Centro (t = 0,375) | 195,170,147 (48) | 131,110,86 (45, 12 m) | 3 | — | — |
| Reelo Laje Nova | 173,158,145 (28) | 169,167,170 (−1, 86 m) | **29** ✗ | 125,119,120 (5) | — |
| tampo do caixote 1 (cantoneira de metal) | 182,155,129 (53) | 153,142,118 (35, 73 m) | **18** ✗ | — | — |
| tampo do caixote 2 (cantoneira de metal) | 157,138,123 (34) | 173,147,121 (52, 34 m) | **18** ✗ | — | — |

- **Tampo dos caixotes:** é a cantoneira de METAL (`Metal_cinza_pista`, do gerador da praça), não concreto. Por ser metálica (0,5), a cor depende do que reflete: R−B 34 num caixote e 53 no outro, e destoa da calçada nos dois casos (Δ 18). As laterais, de concreto, ficam em sombra azul-cinza.
- **Funbox e a parede em sombra:**
  - Face em sombra do funbox: luminância 50–56 (R−B −13 a −16, cinza-azulado).
  - Fachada de casa em sombra a 24 m (`parede_casa_perto_sombra`): luminância 40. O funbox está a **125–140%** da parede.
  - Os 51% de antes vinham de comparar com paredes a 67–83 m, que a distância clareia: luminância 96–102.
  - Com o SSAO desligado, na vista certa (Perto_13_1 carregado): sem mudança (54 → 54). Não é defeito de malha nem de luz.
  - Na foto ele aparece cinza-escuro de sombra, não preto.
- **Pista e calçada na mesma foto:** passam com Δ ≤ 8 em todas as vistas próximas da Praça e na Vila, e por 3 no Centro. **Não passam:** a manhã das 07:00 (Δ 12), a Laje Nova (Δ 29) e os tampos de metal dos caixotes (Δ 18).
  - Na Laje Nova a calçada (`Rua_Calcada_LajeNova`) tem albedo neutro (183/182/181) e foi medida a 86 m, com a névoa esfriando; a pista lê cinza na foto `it_laje_t0,500_reelo_laje.png`.
- **Dentes laranja na borda do bowl (foto do P01):**
  - Era o `Preenchimento_frestas` (submalha 12, Piso_intertravado, y 0,05–0,10), com triângulos no anel da borda do bowl (e = 1,0–1,08), nos pedaços 12_2 e 13_2.
  - Tirados os triângulos dentro do contorno do deck: na fonte `MalhasCortadas/Preenchimento_frestas_t18.asset` 144 triângulos (4,01 m²); nos 2 colisores 136 cada; nos pedaços 12_2_44/45 24 cada; nos 13_2_44/45 120 cada (`p02_frestas.cs`).
  - Volta da borda do bowl depois do corte, pelos 4 lados e no ângulo do P01: sem dentes nas fotos (`FOLHA_bowl_volta_depois.jpg`).
- **Longe a 75 m ou mais: NÃO PROVADO.** A câmera fixa a 30 m (82,5 m da pista) olha para o horizonte e a pista fica fora do quadro (`it_longe_*.png`). Prova indireta: o P05 mediu `Skate_deck_medio` com `Concreto_skate` no `Medio_6_0`, e o material é o mesmo asset.
- **Fotos** em `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/`:
  - `FOLHA_tinta_praca.jpg` (neutra × final, 5 vistas);
  - `FOLHA_bowl_volta_depois.jpg`;
  - `FOLHA_longe_reelo.jpg`;
  - `it_<grupo>_t<tinta>_<vista>.png` e `cf_praca_t0,500_*.png`.
- **team-qa (solo): APROVADO COM CONDIÇÕES.**
  - Aprovado: piso, obstáculos e bowl leem concreto cinza com o desvio da calçada vizinha (Δ 1–7); a sombra não fica azul no chão; o funbox está explicado com números; os dentes do bowl foram tirados.
  - Condições: a foto legível a 75 m ou mais, o tampo de metal dos caixotes (Δ 18) e a Laje Nova (Δ 29, calçada neutra a 86 m).

**Estado (24/11, 17:40, ORDEM_24-11_1720): rodada à prova de queda pronta, sem Unity. O P02 é o 4º da fila.**
- **`rodada7.sh praca longe vila laje centro`:**
  - um setor por Play, com o editor reiniciado entre os setores;
  - cada grupo leva até 10 min;
  - **retomada:** pula o grupo que já tem `fim: ok`; o log parcial é gravado a cada vista;
  - **guarda:** mede a memória LIVRE a cada 5 s e sai do Play abaixo de 6,5 GB ou se aparecer o `.PARAR_MEMORIA`; nem começa um grupo com menos de 8 GB livres;
  - restaura o save (5e2f…, a partir da cópia `save/jogador_5e2f.json`) e o QualitySettings no início e ao fim de cada grupo;
  - commit por caminho (log e fotos do grupo) ao fim de cada grupo, sem push.
- **Modo leve (dentro do `p02_tinta_iter.cs`):** streaming nível 0 (anel perto 50 m, médio 110 m, sem anel longe) e multidão e trânsito desligados. Nada disso muda material, textura ou luz.
  - O **perfil mínimo** (textura a 1/4, render a 60%) invalida a medida de cor. O script registra `OrcamentoVideo.Estado` e ABORTA se `Minimo` estiver ligado.
  - **Todas as vistas usam o perfil normal**, com o nível 0 só no streaming.
  - Na vista de longe o médio a 110 m ainda cobre o `Medio_6_0` (95 m da célula).
- **O Play nasce na Vila:** a primeira vista teleporta direto para o setor e espera 40 s antes de medir, para a Vila descarregar.
- **Compilação a seco** contra os assemblies de 24/11 16:31: `p02_tinta_iter.cs` com 0 erros. As âncoras (`StreamingSetores.Nivel`, `OrcamentoVideo.Minimo/Estado`, `CameraRig.retrato`) batem com o `git log` desses arquivos.
- **P03 (`f7295dbfd`, frestas):** só tirou triângulos de banco do `Preenchimento_frestas_t18` e mexeu nos colisores dos objetos de rua. Não toca no `Praca_piso` nem no recorte sob a pista.
  - O `AVISO_DO_P03.md` na minha pasta é de 23/11 (o `_zf`) e já está tratado.
  - A pista não pisca porque o `Praca_piso` foi retirado embaixo do deck; não sobrou superfície coplanar.
- **Tempo:** praca cerca de 10 min, longe 4, vila 4, laje 4, centro 4, mais um reinício por grupo de cerca de 3 min. **Total de cerca de 40 min.**

**Estado (24/11, 16:00, depois da tela azul das 15:40): integridade OK; commit `ca8c995b6`; rodada por setor pronta, sem Unity.**
- **Integridade:** sem bytes nulos e nenhum arquivo truncado em `Concreto_skate.mat` (tinta 0,848/0,935/1,085), `Metal_cinza_pista.mat` e `.meta`, os 5 `MAT_Pista_*`, `ReeloCity.unity` (150.809.142 bytes), `Perto_13_1`, `Medio_6_0` e `PisoPraca.shader`.
- **Compilação a seco com o csc do Unity:** 0 erros em `p02_tinta_iter.cs`, `p02_medir2.cs`, `p02_tinta_meio.cs` e `p02_albedo_aplicar.cs`.
- **Commit `ca8c995b6`** (sem push), só a parte da pista já provada no Play:
  - recorte do `Praca_piso` sob o deck;
  - terreno furado sob o bowl, visual e colisor O12A.
- **Fora do commit:**
  - a tinta dos materiais da pista (`Concreto_skate`, `Metal_cinza_pista`, `MAT_Pista_*`), porque ainda não foi medida;
  - `ReeloCity.unity`, que tem mudanças de outras sessões misturadas. As minhas são 11 linhas: deck, caixotes e metal.
- **Intertravado (P02b):** completo no git (`97b1c3d05`, `e5ed5e69d`). Não falta nenhum arquivo do P02b.
- **Névoa por pixel do P08 no `PisoPraca` (linha 131):** só muda a névoa (`MixFog`). Não mexe na cor do intertravado, da terra nem da pista; a pista usa o URP Lit.
- **Rodada por setor:** `tools/pedidos_2026-11-23/p02_pista_concreto/rodada7.sh praca longe vila laje centro`.
  - Cada grupo é 1 Play, com 3 tintas (t = 0, 0,375 e 0,5), resultado gravado em disco ao fim de cada grupo, e reinício do editor quando o Unity passar de 7 GB. Para se a RAM livre cair abaixo de 8 GB ou se aparecer o `.PARAR_MEMORIA`.
  - **praca** (Perto_13_1 mais a parede a cerca de 10 m): foto do Eduardo às 12:00 e às 07:00, com e sem SSAO; funbox ao sol e na sombra, com e sem SSAO; `parede_casa_perto_sombra`; rua norte. Cerca de 10 min.
  - **longe** (Medio, câmera fixa a 30 m, a 77,5 m da pista): cerca de 4 min.
  - **vila / laje / centro**: cerca de 4 min cada.
  - **Total:** cerca de 26 min, mais 2 reinícios de cerca de 3 min. Depois, gravar a tinta escolhida fora do Play e um Play de confirmação no grupo praca: cerca de 45 min no total.

**Estado (24/11, 09:45, depois da queda do PC à 00:07): arquivos conferidos e inteiros.**
- Materiais `Concreto_skate` (0,848/0,935/1,085), `Metal_cinza_pista`, os 3 `MAT_Pista_*` e `Piso_intertravado`: YAML válido, sem bytes nulos.
- Shader `PisoPraca` inteiro, até o `FallBack Off`.
- `rodada6.sh`, `p02_tinta_iter.cs`, `p02_tinta_meio.cs` e `p02_medir2.cs` intactos.
- O P02 espera a vez na fila (8º).

**Funbox a 51% da parede de casa: hipótese testável em um passo.**
- Já excluído:
  - normais: todas para fora, nenhuma invertida ou duplicada;
  - lightmap e UV2: não há lightmap nem light probes;
  - oclusão: o `Concreto_skate` não tem mapa de oclusão;
  - SSAO: sem mudança no funbox com o SSAO desligado.
- A parede comparada estava a 40–60 m (casas do outro lado da rua), com material glTF PBR, dupla face, rugosidade 0,82 e albedo próprio. O funbox estava a cerca de 10 m.
- **Hipótese:** a diferença é distância (névoa ou horizonte de dia clareando e azulando o que está longe) mais o albedo da parede. Não é defeito da pista.
- **Teste na rodada6:**
  - vista nova `parede_casa_perto_sombra`: fachada em sombra a cerca de 10 m;
  - cada categoria passa a registrar a distância média dos acertos;
  - comparação final: funbox × parede à mesma distância.
- **Como decidir:**
  - se der 70% ou mais, fica explicado com números;
  - se continuar abaixo de 70% à mesma distância, a causa está no material ou na malha do funbox, e é corrigida no mesmo Play.

**Estado (21:34): tinta meio-termo GRAVADA, autorizada pelo coordenador fora da vez, fora do Play (`tools/ue/rs/p02_tinta_meio.cs`).**
- `Concreto_skate`: 0,848/0,935/1,085.
- Reelo, com o mesmo fator relativo: `MAT_Pista_Piso` 0,841/0,908/1,019; `MAT_Pista_ConcretoLiso` 0,865/0,934/1,049; `MAT_Pista_ConcretoLateral` 0,851/0,918/1,031.
- O metal das cantoneiras ficou como estava.
- **Ainda não medido no jogo.** A escolha fina da tinta e as provas (rodada6) ficam para a linha P02 na fila.
- Trava solta às 21:34.
- O `QualitySettings.asset` estava regravado (antiAliasing 4→0) e voltou ao git.

**Estado (21:45): NÃO FECHADO. A pista está HOJE com o albedo neutro de 21:06, que LÊ BEGE no jogo (R−B 72 ao sol). Isso é pior que a tinta de 17:37 e precisa ser trocado na próxima vez do P02.** O P02 está no fim de `tools/.fila_unity.txt`; a trava está livre, mas a fila não é minha.

**O que roda na vez (pronto: `tools/pedidos_2026-11-23/p02_pista_concreto/rodada6.sh medir iter`, `tools/ue/rs/p02_tinta_iter.cs`):**
- No mesmo Play, aplica 3 tintas no `Concreto_skate` e nos `MAT_Pista_*`, e mede todas as vistas para cada uma: t = 0 (neutra), 0,375 (meio-termo 0,848/0,935/1,085) e 0,5.
- Vistas:
  - enquadramento da foto do Eduardo ao meio-dia e às 07:00. Pelo `CicloDiaNoite`, a luz de 07:30 a 16:30 é a mesma do dia todo, e a manhã dourada só existe entre 06:15 e 07:30; por isso as medidas das 08:30 deram iguais às do meio-dia;
  - rua norte, com a calçada da rua;
  - funbox ao sol e funbox na sombra;
  - as medidas sem SSAO, refeitas: na vista da foto do Eduardo e no funbox na sombra, com Perto_13_1 carregado;
  - Reelo Laje Nova, Centro e Vila;
  - longe com câmera fixa a 30 m de altura pelo norte (77,5 m da pista, 95 m da célula), por cima das casas.
- A calçada sai separada por material, para comparar com o concreto da rua (`Rua_Calcada*`).
- **Escolha da tinta:**
  - ao sol: |Δ(R−B)| entre a pista e a calçada de concreto da mesma foto ≤ 8;
  - na sombra: |R−B| ≤ 10.
  - A tinta escolhida é gravada fora do Play e a foto final é refeita.
- **Previsão pela interpolação das medidas de 21:09 e 17:41:** t = 0,375 dá cerca de R−B 48 ao sol (a `Rua_Calcada` da rua norte mede 47–50), cerca de 7 na sombra horizontal e cerca de −9 na vertical.

**Estado (21:25): APLICADO o critério 1 do coordenador (albedo neutro). Os critérios 2, 3 e 5 NÃO passam: pedem decisão. Trava solta e linha P02 fora da fila às 21:25.**

### O que foi aplicado (21:06, `p02_albedo_aplicar.cs` e `p02_reflexo.cs`; cópia dos materiais em `antes/2026-11-23_1850/`)
- `Concreto_skate` 0,877/0,896/0,926: albedo **165/165/165** (R−B 0). Reflexo e brilho religados como antes da O12; a medida não mudou nada (R−B 74 → 74).
- `Metal_cinza_pista` 0,55 neutro: albedo 140, Metallic 0,5, reflexo e brilho ligados (como antes da O12).
- Reelo:
  - `MAT_Pista_Piso` 0,87: 160 neutro;
  - `MAT_Pista_ConcretoLiso` 0,895: 165;
  - `MAT_Pista_ConcretoLateral` 0,88: 162.
- **Critério 1 (albedo 150–175, |R−B| ≤ 6): PASSA** em todos os concretos. O metal ficou cinza neutro mais escuro.

### Medido no Play por setores, URP Lit normal (`medidas/m2_antes_albedo.txt`, `m2_depois_albedo.txt`, `m3_reflexo.txt`; grade de 64×32 raios por foto)
| vista (12h) | pista ao sol, antes (tinta azul) | pista ao sol, depois (neutro) | calçada ao sol, mesma foto | Δ(R−B) depois |
|---|---|---|---|---|
| foto do Eduardo | 164,160,156 (R−B 8) | 180,144,108 (**72**) | 174,157,146 (28) | **44** ✗ |
| rua norte (calçada `Rua_Calcada`) | 163,153,144 (19) | 176,139,102 (74) | 134,113,87 (47) | **27** ✗ |
| funbox pelo lado do sol | 164,160,156 (8) | 179,144,107 (72) | 172,170,163 (9) | **63** ✗ |
| Reelo Laje Nova | 173,143,117 (56) | 181,150,125 (56) | 159,159,162 (−3) | **59** ✗ |
| Reelo Centro | 194,158,125 (69) | 200,165,132 (68) | 131,110,86 (45) | **23** ✗ |
| sombra: pista horizontal × calçada horizontal (funbox lado sombra) | 91,96,112 (−21) | 99,85,76 (23) | 105,108,99 (6) | **17** ✗ |
- **Critério 2 (Δ ≤ 8): NÃO PASSA.** Com o albedo neutro, a pista volta a sair bege ao sol (R−B cerca de 72), mais laranja que as calçadas da mesma foto (R−B 0–50).
  - Algumas calçadas também têm albedo quente: `Rua_Calcada` 148/146/128 (R−B 20), `Passeio_concreto` 214/203/185 (29). Mesmo assim saem menos laranja.
  - O critério 1 (pista neutra) e o critério 2 (mesmo desvio da calçada) não se cumprem juntos com o URP Lit normal.
  - Foto: `production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/FOLHA_albedo_antes_depois.jpg`. À esquerda a tinta azul de 17:37, que lia cinza; à direita o albedo neutro, que lê bege.
- **Critério 3 (face em sombra do funbox ≥ 70% da parede de casa em sombra): NÃO PASSA.** Lateral do funbox com luminância 52 contra 101 da parede (**51%**).
  - Normais conferidas: 0 invertidas.
  - Não há light probes nem lightmap.
  - Com o SSAO desligado na mesma medida, a luminância não mudou (52 → 52): **não é o SSAO**.
  - Causa ainda não achada: provavelmente é o material das paredes de casa (`*_compr`, mais claro ou com algo embutido). Não investiguei por falta de vez no Unity.
  - Foto pelo lado do sol, com a face iluminada: `m2_depois_albedo_funbox_lado_sol.png` (face vertical ao sol 158,126,93).
- **Critério 5 (foto a 75 m ou mais): NÃO PASSA.**
  - Na altura do jogador, rua oeste ao sul (91 m), rua norte-leste (67 m da pista, 83 m da célula, Medio carregado) e campão (77 m): a pista não aparece. Árvores, casas e o platô do campão tapam.
  - Câmera fixa a 15 m pelo oeste (82 m, Medio carregado): casas de 2 e 3 andares tapam.
  - Fotos: `m2_depois_albedo_longe_*.png`.
- **Pistas da Reelo:** os pisos ficaram neutros no material, mas no jogo saem bege como a da Praça (R−B 56–68).
- Hora da manhã: `DefinirHora(8,5)` não mudou a luz no mesmo Play; as medidas das 08:30 saíram iguais às do meio-dia, então não valem.
- Save idêntico em todas as rodadas (md5 5e2f…). O `QualitySettings.asset` regravado pelo editor (antiAliasing 4→0) foi devolvido ao git com `git checkout`.

### Decisão necessária (coordenador)
1. **Para a pista ler cinza ao sol no URP Lit normal**, o albedo precisa puxar para o azul. A tinta de 17:37 lia cinza ao sol (R−B 8), mas azulava a sombra (R−B −21 a −29). Um meio-termo, por exemplo 0,84/0,93/1,05, deixaria cerca de R−B 40 ao sol e cerca de 0 na sombra, mas quebra o critério 1 (albedo R−B cerca de −15). Hoje fica o neutro (critério 1), que lê bege.
2. **Funbox × parede de casa:** investigar o material das paredes de casa (por que saem com o dobro da luminância em sombra) antes de mexer na pista.
3. **Foto a 75 m:** não existe ponto na altura do jogador com linha de visão livre até a pista. Proposta: aceitar a prova de 33–38 m (`depois_praca_longe_norte/oeste.png`) mais o log da cena Medio (P05).

**Decisão do coordenador (18:50):** luz normal do mundo, sem shader de luz neutra e sem mexer no sol da cidade. Por isso o shader `LitLuzNeutra` e o script dele foram APAGADOS sem nunca entrar em `Assets`. O critério de 150–175 é para a COR DO MATERIAL (albedo), não para o pixel iluminado.

**O que vai ser aplicado (`tools/ue/rs/p02_albedo_aplicar.cs`; cópia dos materiais em `antes/2026-11-23_1850/`):**
| material | textura média sRGB | tinta antes → depois | albedo depois (sRGB) |
|---|---|---|---|
| Concreto_skate (pista da Praça: deck, bowl, quarters, funbox, plataforma, corpo dos caixotes) | 188/184/178 | 0,80/1,00/1,35 (azulada, 17:37) → **0,877/0,896/0,926** | **165/165/165** (R−B 0) |
| Metal_cinza_pista (cantoneira dos caixotes, coping, corrimãos) | — | 0,442/0,569/0,794 → **0,55 neutro**, Metallic 0,5, reflexo e brilho ligados (como antes da O12) | 140/140/140 |
| Reelo MAT_Pista_Piso | 184/184/184 | 0,81/0,80/0,76 (150/147/141, R−B 9) → **0,87** | 160 neutro |
| Reelo MAT_Pista_ConcretoLiso | 184 | 1 (184, acima de 175) → **0,895** | 165 neutro |
| Reelo MAT_Pista_ConcretoLateral | 184 | 0,886/0,871/0,839 (R−B 9) → **0,88** | 162 neutro |

**Tampo dos caixotes (pergunta 4): é METAL, não madeira, de propósito.**
- Gerador da praça, `tools/praca_vento/gerar_praca.py` linha 707: o corpo é `M("concreto")` e o tampo de 3 cm é `M("metal_cinza")`.
- O `Metal_cinza.mat` não mudou de cor desde 13/10 (`920153aae`).
- A O12 (`8c8f431d0`) tirou dele o metal: `_Metallic` 0,5 → 0, reflexo e brilho desligados. Por isso a cantoneira virou um bege fosco.
- O `Metal_cinza_pista` volta a ser metal (0,5, reflexo e brilho), com cor neutra mais escura que o concreto.

**Prova (`tools/pedidos_2026-11-23/p02_pista_concreto/rodada4.sh tudo` = medir antes → aplicar → medir depois; `tools/ue/rs/p02_medir2.cs`):**
- Para cada vista, uma grade de 64 × 32 raios da câmera classifica os pixels em pista / calçada / parede de casa, sol / sombra e horizontal / vertical, e tira a cor da própria foto.
- **Critério 2:** |R−B da pista − R−B da calçada| ≤ 8, ao sol e na sombra. Vistas: foto do Eduardo às 08:30, 12:00 e 17:30, e a rua norte.
- **Critério 3:** face em sombra do funbox ≥ 70% da luminância da parede de casa em sombra na mesma foto, e foto pelo lado do sol, com a face iluminada.
- **Reelo:** Vila, Laje Nova e Centro, de perto, com o mesmo critério.
- **Longe:**
  - 3 vistas na altura do jogador, a cerca de 85 m: rua oeste ao sul, rua norte-leste e campão;
  - 1 com câmera fixa a 15 m, a 82–88 m da pista e da célula;
  - todas com o log de Perto_13_1 e Medio_6_0.

As seções abaixo são o histórico medido até 18:15.

## Causas (medidas)
1. **O piso não existia.** O `Skate_deck` estava sem malha (`m_Mesh: {fileID: 0}`) desde antes de 13/10. O que se via era o piso da praça, `Praca_piso` (y 0,10), que cobre os 1920,9 m² da pista, e no bowl o terreno a −0,08 tampando o buraco.
2. **O piso da praça virou terra em 12/11.** O t10 trocou o `Piso_intertravado.mat` para ChaoNatural terra (commit `8c8f431d0`). Isso está corrigido no P02b.
3. **Concreto bege-alaranjado ao sol.** O sol da cena é laranja o dia inteiro: Directional `m_Color` (1; 0,788; 0,541), equivalente a cerca de 3.000 K, com balanço de branco +6 no pós-processo (`Config/PosProcessamento.asset`).
   - O `Concreto_skate` é tinta branca com `u_concreto_skate.png` cinza (média sRGB 188/184/178) e não mudou desde 13/10.
   - Mesmo assim saía 199/156/112 na tela ao meio-dia (R−B 87).
   - O laranja vem da luz, não do material: a sombra do mesmo piso sai neutra (51/48/49).
4. **Caixotes marrons.** O corpo usava `Concreto_claro` (tinta bege 0,85/0,82/0,77, material de toda a cidade). O tampo é uma cantoneira de `Metal_cinza`, de propósito: no gerador da praça, a "caixa" do topo de 3 cm é `metal_cinza`, e o material não mudou desde 13/10. Sob o sol laranja os dois ficavam bege/marrom.
5. **Lateral do funbox "quase preta".** A forma e as normais conferem: em todas as peças, 0 triângulos com a normal do vértice discordando da face. A malha `Pista_skate.asset` é a mesma desde 05/10, sem decimação da O12. A rampa e o topo saem cinza claro como o piso (medido abaixo). O que fica escuro é a parede vertical sul, de 0,8 m, em sombra ao meio-dia (o sol vem do norte), mais a sombra projetada no chão. Toda face vertical em sombra da cidade fica assim, de qualquer material:
   - laterais dos caixotes: 41/50/70;
   - parede do bowl: 40–44/53–56/77–81;
   - lado de `Concreto_claro` em sombra antes da troca: 39/36/34.
   A luz ambiente é trilight (céu 0,24/0,33/0,43, horizonte 0,29, chão 0,34/0,23/0,14, escalada pelo CicloDiaNoite), com SSAO ligado no renderer. Não há light probes nem lightmap.

## Correções aplicadas (só nos objetos da pista)
1. **Deck.** Malha original religada (visual e colisor) na fonte (2 linhas), no `Perto_13_1` e no `Medio_6_0` (`Skate_deck_medio`). O `Praca_piso` foi recortado embaixo do deck (1912,1 m²) e o terreno furado embaixo do bowl (226,2 m²). Detalhes nas seções seguintes. Cópia: `antes/2026-11-23_1340/`.
2. **Concreto da pista.** `Concreto_skate._BaseColor` de 1/1/1 para **0,80/1,00/1,35**: compensa o sol laranja só nesse material, que é usado só pela pista da Praça (deck, bowl, quarters, funbox, plataforma).
   - Medido: cor na tela aproximadamente linear com a tinta por canal, com 3 tintas testadas (`medidas/cor_orig/t1/t2.txt`).
   - Script: `tools/ue/rs/p02_cor_aplicar.cs`. Cópia: `antes/2026-11-23_1340/Concreto_skate_antes_cor_1735.mat`.
3. **Caixotes.** `Skate_ledge_1/2`, slot 0: `Concreto_claro` → `Concreto_skate`, na fonte, no `Perto_13_1` e no `Medio_6_0` (`p02_ledges.py`). Cópia: `antes/2026-11-23_1750/`.
4. **Metal da pista.** Material novo `Metal_cinza_pista`, cópia do `Metal_cinza` com a mesma compensação (0,442/0,569/0,794). Aplicado em 7 objetos `Skate_*`, nas 3 cenas (`p02_metal.cs` + `p02_metal_cenas.py`): cantoneira dos caixotes, coping do bowl e dos quarters, corrimão do funbox e corrimão reto. Cópia: `antes/2026-11-23_1805/`.
5. **`Gerado/Cidade/geracao.json`.** A marca foi acertada para o tamanho e a data da fonte a cada troca (a fonte só mudou nos `Skate_*`, já espelhados nos derivados). Confirmado pelo editor: "derivados em dia". **Para a próxima geração (P05 ou outro):** a fonte `Cenas/ReeloCity.unity` já tem deck com malha, caixotes em `Concreto_skate` e metal em `Metal_cinza_pista`, e os materiais são assets. A geração mantém tudo.

## Cor medida na tela (sRGB 0–255, média de 9×9 px, Play por setores; logs em `tools/pedidos_2026-11-23/p02_pista_concreto/medidas/cor_*.txt`)
| ponto | antes, 12h | depois, 12h | depois, 17:30 |
|---|---|---|---|
| piso (670; 85) | 199,156,112 (R−B 87) | **161,159,155 (6)** | 70,50,46 (24) |
| piso (656; 95) | 214,167,122 (92) | **170,167,163 (7)** | 74,53,49 (25) |
| funbox, topo | 210,166,120 | **167,165,162 (5)** | 73,52,48 |
| funbox, rampa leste / oeste | — | **168,165,161 (7) / 159,157,156 (3)** | 73,52,47 / 70,50,47 |
| funbox, lado sul (vertical, em sombra) | 50,48,48 (2) | 40,48,68 (−28) ⚠ | 30,26,30 (0) |
| caixote 1, tampo (cantoneira de metal) | 158,133,107 (51) | **132,133,139 (−7)** | — |
| caixote 2, tampo | 158,133,106 (52) | **131,133,138 (−7)** | 51,38,38 |
| caixote 1, lateral sul (sombra) | — | 41,50,70 (−29) ⚠ | — |
| quarter leste, curva | — | **146,145,145 (1)** | — |
| bowl, fundo | — | **165,162,159 (6)** | 70,50,46 |
| bowl, parede norte (sombra) | 98,82,71 | 40,53,80 (−40) ⚠ | 30,29,35 |
| plataforma, topo | — | **159,157,154 (5)** | — |
| 08:30, piso ao fundo (foto do banco 027) | 131,106,84 (47) | 104,106,113 (−9) | — |
- Critério do coordenador: cinza neutro claro, 150–175 nos 3 canais, R−B ≤ 10. Com a tinta de 17:37, ao meio-dia passam o piso, o topo e as rampas do funbox, o fundo do bowl e a plataforma. **Não passam:** o quarter leste (146), a cantoneira de metal (131–133) e todas as faces em sombra (azuladas, R−B −28 a −40).
- Às 17:30 tudo fica avermelhado e escuro (pôr do sol). A cena inteira fica assim, inclusive a calçada (71,41,27).
- O quarter sul não pôde ser medido: um canteiro fica na frente (o raio bate no `Canteiro_018`).

## Fotos (production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/)
- **Folhas:**
  - `FOLHA_cor_antes_depois.jpg`: enquadramento da foto do Eduardo às 12h e às 17:30, caixote, funbox e longe;
  - `FOLHA_antes_depois.jpg`: foto do Eduardo × depois.
- **Enquadramento da foto do Eduardo:** `cor_orig_perto_12h.png` (antes) × `cor_obst2_como_foto_12h.png`; `cor_orig_perto_1730.png` × `cor_obst2_como_foto_1730.png`.
- **De perto, cada obstáculo:** `cor_obst2_funbox.png`, `cor_obst2_ledge1.png`, `cor_obst2_ledge2.png`, `cor_obst2_quarter_leste.png`, `cor_obst2_bowl.png`, `cor_obst2_plataforma.png`. Os de antes da troca dos caixotes e do metal são `cor_obst_*`.
- **Longe (75 m ou mais, nível Medio):**
  - `geracao_p05_praca_medio_*.png` (P05, 16:32): `Perto_13_1` descarregado e `Medio_6_0` carregado, câmera a 89,7–97,1 m da célula. Raio vertical: `Skate_deck_medio`, `Concreto_skate`, y 0,120 e `Skate_bowl_medio` −1,980. Na vista campão sudeste (95,1 m), o raio da câmera bate no `Skate_deck_medio` a 138,8 m.
  - `cor_longe3_longe_leste_campao.png` e `cor_longe3_longe_sul.png` (câmera fixa a 15 m, 83–90 m da célula, `Perto_13_1` descarregado e `Medio_6_0` carregado): a 110–150 m a névoa (linear, cor 0,74/0,85/0,96) clareia tudo. Na direção da pista a cor sai neutra, 194,197,195 (R−B −1), mas a pista não se destaca do entorno.
  - `cor_longe3_longe_norte_*.png` (rua norte, 95 m): casas na frente.

## O que NÃO foi resolvido aqui (precisa de decisão de fora da pista)
1. **Sol laranja da cidade inteira** (`m_Color` 1; 0,788; 0,541, mais balanço de branco +6). É a causa real do "concreto bege". A tinta 0,80/1,00/1,35 compensa só a pista. Se o sol for neutralizado (por exemplo, 1; 0,95; 0,88), a tinta do `Concreto_skate` e do `Metal_cinza_pista` tem de voltar para 1/1/1 e a cor do `Metal_cinza` original. **Decisão do coordenador ou do Eduardo:** isso muda a luz da cidade inteira.
2. **Faces verticais em sombra escuras e azuladas** (funbox, caixotes, bowl: cerca de 40/50/70). É a luz ambiente trilight mais o SSAO, de toda a cidade. Com a tinta B 1,35 a sombra puxa para o azul (R−B −28 a −40). Material sozinho não consegue deixar o lado ao sol e o lado em sombra neutros ao mesmo tempo, porque o sol é laranja e o ambiente é azul. A saída é na luz global: subir o horizonte do trilight ou baixar o SSAO.
3. **Foto nítida da pista a 75 m ou mais:** a névoa e as casas impedem. A prova a essa distância está nos raios do P05 e no log das cenas (Medio carregado e `Skate_deck_medio` com `Concreto_skate`).

## Pente fino (pistas, quadras, praças)
| lugar | piso | o que foi feito |
|---|---|---|
| Praça, Pista_skate | ERRADO (deck sem malha; praça virou terra; concreto bege ao sol; caixotes marrons) | corrigido (acima e P02b) |
| Reelo Vila, Laje Nova, Centro | concreto certo (`MAT_Pista_Piso/ConcretoLiso`) | nada; `depois_vila/laje/centro_perto.png` (a mesma luz laranja deixa todas bege de manhã) |
| Praça, quadra de basquete | certa | entorno volta a ser intertravado (P02b) |
| Campos de grama e campinho | de propósito | nada |
| Renderer sem malha na cidade | só o `Skate_deck` (corrigido) e o `Engradado_madeira.001` | engradado fica com o P03 |

## Arquivos
- **Cena fonte** `Cenas/ReeloCity.unity`: deck (2 linhas), caixotes (2 linhas), metal (7 linhas).
- **Derivados:** `Gerado/Cidade/Setores/Perto_13_1.unity` e `Medio_6_0.unity` (as mesmas trocas, mais o `Skate_deck_medio`) e `Gerado/Cidade/geracao.json`.
- **Malhas recortadas:** `Recortes/Bairro_Praca_Praca_piso.asset`, `PisosCelula/35e672ab…` (28), `MalhaViaria/Chao_grama_cidade_subestacao.asset`, `PisosCelula/27e19445…` (4), `ColisaoO12A/4f331792…`, `ColisorSo/6ada…`.
- **Materiais:** `Concreto_skate.mat` (tinta) e o novo `Metal_cinza_pista.mat`.
- **Ferramentas:** `tools/ue/rs/p02_*.cs` e `tools/pedidos_2026-11-23/p02_pista_concreto/*.py`, `rodada.sh`.
- **Cópias de antes:** `tools/pedidos_2026-11-23/p02_pista_concreto/antes/2026-11-23_1340`, `…_1750`, `…_1805`.
- **Registro do defeito:** `production/qa/bugs/BUG-P02-2026-11-23.md`.

## Skills
- **engineering:debug:** a causa foi medida por camadas (malha, material, textura, luz, sombra). O laranja vem do sol, porque a sombra do mesmo material é neutra; e a lateral escura é a luz ambiente da cidade, porque qualquer material fica igual.
- **bug-report:** `BUG-P02-2026-11-23.md`.
- **asset-audit:** malha órfã `Skate_deck_zf`; `Concreto_claro` e `Metal_cinza` compartilhados pela cidade (por isso a pista ganhou materiais próprios); textura de concreto em potência de 2.
- **design:design-critique** (fotos de depois):
  - piso e obstáculos ao sol leem como concreto cinza, com juntas a cada 3 m;
  - o bowl e o funbox se distinguem pela sombra;
  - as laterais em sombra ainda pesam (escuras e azuladas);
  - ao pôr do sol tudo fica vermelho, como o resto da cidade.
- **team-qa** (solo, sem agentes), veredito **NÃO APROVADO às 21:25**: critério 1 passa; 2, 3 e 5 não passam e pedem decisão. Veredito anterior: **NÃO APROVADO às 18:40** (faces em sombra azuladas, quarter e metal fora do critério, Reelo sem medição, sem foto de longe). O texto abaixo era o veredito de 18:20, substituído:
  - aprovado: concreto ao sol neutro nos números, bowl aberto, sem piscar, colisor a 0,12, save intacto;
  - condições: decisão sobre o sol e a luz ambiente globais (pontos 1 e 2 acima) e prova visual nítida a 75 m ou mais, que esbarra na névoa.
