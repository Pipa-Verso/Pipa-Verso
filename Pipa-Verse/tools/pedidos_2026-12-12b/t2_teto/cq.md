# T2 — 3ª conferência do CORRETOR no Blender (13/12/2026, 02:54–02:56), depois do commit `c1ff3f487`

Arquivo: `APROVAR_teto_2026-12-12.blend`, salvo pelo fazedor às 02:53. Conferido SÓ pela interface (windows-mcp), **sem script, sem
salvar o .blend**, com a trava `tools/.trava_blender`. Fotos: `t2_teto/cq_fotos/v3/`.

## Veredito da 3ª conferência: **APROVADO no Blender** (a G123 ficou com uma cor só; as vizinhas não mudaram)

### R1-v3 — Casa_G123: o degradê saiu
- De cima, em ortográfica: medi 85 pontos nos dois blocos (o do antigo triângulo amarelo e o azul). Todos dão **165**; na 2ª
  conferência iam de 80 a 178. As únicas exceções são a planta (125) e o fio (138), que estão em cima da laje. A mureta dá 149,
  como antes, e é a borda alta. Não vi degrau de cor entre o topo e a mureta, nem na diagonal entre os triângulos
  (foto `G123_topo.png`).
- Em perspectiva, no ângulo da foto (vindo da avenida): o bloco do antigo amarelo e o bloco azul dão 138–139 em 10 pontos, e
  o reflexo claro e o canto escuro sumiram (foto `G123_perspectiva.png`).
- A cota não mudou: os dois triângulos foram medidos a 5,78 na 2ª conferência, e Shade Flat não move vértice.

### Vizinhas: não mudaram
- Olhei de cima a fileira da avenida (G123, G130, G124 e as casas a oeste) e o quarteirão de trás (G104, G105, G78): todas dão
  **165**, o mesmo tom da G123. Não há mancha nem faixa nova (fotos `topo_vizinhas_G123_G130_G124_G104.png` e
  `persp_vizinhas_G123.png`).
- As outras 30 casas da lista já tinham passado na 2ª conferência. O commit `c1ff3f487` só mexe na G123, segundo o fazedor;
  pela interface, não vi nada diferente nas vizinhas.

### Contra o ACEITE
- Item 1 (uma cor só): **passa** nas 31 casas no `.blend`.
- Item 3 (cota de cima, sem degrau): passa.
- Item 6 (nada mais alterado): não vi mudança fora da lista; não há como provar só pela interface.
- Itens 2, 4, 5 e 7 (Unity, Play e prova no jogo): **não executados**. O corretor não grava no Unity nem dá Play. Falta a
  aprovação do Eduardo no Blender, depois a integração e o Play.

Degrau em que parei: conferência visual do `.blend` pela interface, aprovada. Unity e Play **não executados**.

---

# T2 — 2ª conferência do CORRETOR no Blender (13/12/2026, 02:42–02:51), depois do commit `7b5e3484c`

Arquivo: `APROVAR_teto_2026-12-12.blend`, salvo pelo fazedor às 02:40:57. Conferido SÓ pela interface (windows-mcp: Outliner >
Frame Selected, vista de cima ortográfica e perspectiva em sólido, Edit Mode só para ler a cota). **Sem script no Blender, sem salvar
o .blend**, com a trava `tools/.trava_blender`. Fotos novas: `t2_teto/cq_fotos/v2/`.

## Veredito da 2ª conferência: **REPROVADO** (uma casa, a G123)

### R1-v2 — Casa_G123, bloco do antigo triângulo amarelo: a cota está certa, mas o topo ficou em DEGRADÊ escuro
- Cota: no Edit Mode, os dois triângulos do topo desse bloco estão com **Mediana Z = 5,78** (Local). O vão amarelo foi fechado
  (fotos `G123_edit_tri_novo_Z5_78_degrade.png` e `G123_edit_tri_antigo_Z5_78_degrade.png`).
- Cor: o topo do bloco **não tem mais uma cor só**. De cima, em ortográfica, há uma mancha clara no meio e o canto sudeste escuro.
  Medi na captura (tons de cinza): 178 no centro, **80 no canto**; a mureta em volta fica em 152, e as outras lajes ficam em 165–168.
  Em perspectiva aparece igual: um "reflexo" claro e o canto escuro (fotos `G123_topo.png`, `G123_topo_zoom_degrade.png`,
  `G123_perspectiva.png`, `G123_persp_zoom_degrade.png`, `persp_G104_G105_G78_G124_G130_G123.png`).
- **Isto é regressão.** Na 1ª conferência, a metade cinza desse bloco era uniforme, sem degradê (foto `cq_fotos/G123_topo_triangulo_amarelo_continua.png`).
  A própria foto do fazedor, `fotos/R1_depois_G123_topo_tri_novo_Z5_78.png`, já mostra o degradê na metade não selecionada.
- Causa provável (não medi a normal, porque isso exige script ou alterar o arquivo): os dois triângulos estão em sombreamento suave,
  com normais inclinadas. É o mesmo mecanismo da G75 da 1ª conferência. Uma face plana com normal vertical, vista de cima em
  ortográfica, sai com um tom só. Aqui o tom varia de 80 a 178 dentro do mesmo plano a 5,78.
- Pelo ACEITE, falha o **item 1** ("uma cor só", sem mancha nem degrau de cor). O que falta: o bloco precisa ficar com o tom
  uniforme das lajes vizinhas (165–168), nos dois triângulos.

### O resto da lista: passa
| Casa | De cima | Perspectiva | Observação |
|---|---|---|---|
| G75 (Laje + Telhado) | uniforme, 168 nos 5 pontos medidos | uniforme | o triângulo escuro saiu; sem emenda com a mureta |
| G85 | uniforme, 165 nos 7 pontos | — | o degradê da 1ª conferência sumiu |
| G97, G44, G71 | uniformes | uniformes | `topo/persp_G75_G44_G71_G97.png` |
| G58, G15, G10 | uniformes | uniformes | `topo/persp_G58_G15.png`, `topo_G59_G10.png` |
| G66, G72, G101, G39 Telhado, G67 Telhado | uniformes | uniformes | `topo/persp_centro_*.png` |
| G104, G105, G78, G124, G130 | uniformes | uniformes | `topo/persp_G104_*.png` |
| G125 | uniforme | uniforme | `topo/persp_G125_avenida.png` |
| G133 | uniforme | — | `topo_G133.png` |
| G38, G37, G34 (Laje + Telhado) | uniformes | uniformes | `topo/persp_G38_G37_G34.png` |
| G96, G5 | uniformes | uniformes | `topo/persp_G96_G5.png` |
| G7, G4, G33 | uniformes | uniformes | `topo/persp_G7_G4_G33.png` |
| G50 | uniforme | — | `topo_G50.png` |
| G59 (Laje + Telhado) | uniforme | — | `topo_G59_G10.png` |

- Nas 11 casas que passaram a ter o topo em Shade Flat (G58, G66, G71, G72, G78, G85, G97, G104, G105, G124, G125) e na G75,
  não vi emenda nem degrau de cor entre o topo e a mureta ou a parede, nem de cima nem em perspectiva.
- Fora da lista (já anotado na 1ª conferência): a G122 continua com a faixa salmão na diagonal no `.blend`, mas a cena do jogo usa
  `Casa_G122_Laje_t18.asset`. A cunha preta perto da G7 e da G59 é o piso `inst24_1_tri_pedra_fff4e0_1_1_n`. Nenhuma das duas é deste T2.

### Contra o ACEITE (2ª conferência)
- Item 1, uma cor só: **FALHA na G123** (degradê de 80 a 178 no bloco). Passa nas outras 30.
- Item 3, cota de cima sem degrau: passa. G123 a 5,78 nos dois triângulos, medido.
- Item 6, nada mais alterado: no que olhei, não vi mudança fora da lista; não há como provar só pela interface.
- Itens 2, 4, 5 e 7 (no Unity e no Play): **não executados**. O corretor não grava no Unity nem dá Play.

Degrau em que parei: conferência visual do `.blend` pela interface, com cota medida na G123. Play **não executado**.

---

# T2 — teto de casa bugado — conferência do CORRETOR no Blender (13/12/2026, 01:50–02:05)

Arquivo conferido: `cenarios/Mapa Relo City/Vila do Relo/APROVAR_teto_2026-12-12.blend`, aberto no Blender da tela.
Conferido SÓ pela interface (windows-mcp: Outliner > Frame Selected, vista de cima e perspectiva, Edit Mode para ler a cota de uma face),
**sem script nenhum dentro do Blender** e **sem salvar o .blend**. Usei a trava `tools/.trava_blender`.
Fotos: `t2_teto/cq_fotos/`.

## Veredito: **REPROVADO**

Duas casas da lista continuam com o teto em duas cores no `.blend`:

### R1 — Casa_G123 (a da foto do Eduardo): o triângulo amarelo CONTINUA
- Vista de cima, em sólido: o bloco amarelo (parede `fec350`) da laje `Casa_G123_Laje` (malha `Casa_G123_Laje_s`) ainda mostra metade
  do teto em amarelo, na diagonal. Em perspectiva aparece igual à foto, com as listras de z-fighting.
  Fotos: `G123_topo_triangulo_amarelo_continua.png`, `G130_G123_topo.png`, `G123_perspectiva_triangulo_amarelo.png`.
- Medido no Edit Mode: clique no meio do amarelo seleciona uma face da laje com **Mediana Z = 5,60** (Local; laje em Z 0).
  Ali **não existe a face de cima a 5,78**: o que se vê é a face de baixo da laje, virada para cima, no mesmo plano da tampa amarela.
  Escondendo a laje (olho no Outliner) aparece a tampa amarela por baixo; religuei em seguida.
- O fazedor só fechou o vão do bloco azul (`1f74e9`). O vão do bloco amarelo é da **classe A**: a face de baixo está virada para cima,
  então o Face Orientation fica azul e não mostra o vão. Era o método usado nas "22 peças sem vermelho de cima" do PLANO.
  A vista em sólido/cor resolve isso (foi assim que achei).
- Falha nos itens **1** (uma cor só) e **3** (laje inteira na cota de cima, sem degrau de 18 cm) do ACEITE.

### R2 — Casa_G75 (laje): triângulo ESCURO depois da correção (regressão)
- Vista de cima: o bloco cinza da `Casa_G75_Laje` tem metade do teto quase preta (RGB 72,68,63 contra 168,165,155 na outra metade).
  Em perspectiva aparece em dois tons. Fotos: `G75_topo_triangulo_escuro.png`, `G75_perspectiva_duas_tonalidades.png`,
  `visao_G44_G71_G75_G97.png`, `visao_G50_G75.png`.
- A face está na cota certa (Mediana Z **11,78**) e o Face Orientation não mostra vermelho. O escuro é a **normal de sombreamento**.
- É **regressão da correção**. A foto do próprio fazedor `fotos/antes_G75_no_vao_cunha_Z11_60.png` mostra esse triângulo cinza uniforme.
  A foto `fotos/depois_G75_no_vao_Z11_78.png` já mostra o triângulo escuro. Entre as duas, o PLANO registra
  "Merge 203 → 184 … F; Shade Flat" (01:07).
- Falha no item **1** (uma cor só) e no item **6** (nada mais alterado / sem regressão).

## Casa por casa (vista de cima em sólido; perspectiva na G123 e na G75)

| Casa | Resultado no .blend | Foto |
|---|---|---|
| G123 | **REPROVA**: triângulo amarelo, topo a 5,60 (R1) | G123_* , G130_G123_topo |
| G75 (Laje) | **REPROVA**: triângulo escuro, regressão (R2). O Telhado_s está uniforme | G75_* |
| G130 | passa: uma cor, sem triângulo | G130_G123_topo |
| G124, G125, G133 | passam | visao_topo_1_avenida_e_centro_leste, visao_G133_avenida |
| G104, G105, G78 | passam | G104_G105_G78_topo |
| G97, G85 | passam como vão: topo a 8,98 / 11,58 e sem cor de parede. Têm a faixa de degradê (ver abaixo) | G97_topo_degrade, G85_topo_degrade |
| G44, G71 | passam | visao_G44_G71_G75_G97 |
| G101 | passa | G101_topo |
| G72 | passa: os 3 blocos a 8,98 (medido nos dois triângulos do bloco do meio) | G72_topo |
| G39, G66, G67 | passam | visao_centro_G101_G39_G66_G67_G72 |
| G38, G37, G34 (Laje e Telhado) | passam | visao_G38_G37_G34 |
| G96, G5 | passam | visao_G96_G5 |
| G7, G4, G33 | passam | visao_G7_G4_G33 |
| G58, G10 | passam (G58 tem degradê leve, igual ao das casas vizinhas fora da lista) | visao_G58_G10 |
| G15 | passa | visao_G15 |
| G50 | passa | visao_G50_G75 |
| G59 (Telhado) | passa: telha uniforme | visao_G59 |

"Passa" quer dizer **só no .blend, vista de cima em sólido**. A perspectiva casa a casa e o Play não foram feitos nesta conferência.

## Falsos positivos (vão 2) — G38, G72, G104: CONFIRMO
Nas três, o "vão 2" é a placa de 1,90 × 0,95 m a cota de baixo (G72 medido: Z 8,80, dimensões 1,9 × 0,95 × 0).
Ela fica dentro da caixinha separada no alto do muro, com o contorno próprio, e não mostra cor de parede.
Não é o defeito da foto. Fotos: `G72_topo.png`, `G104_G105_G78_topo.png`, `visao_G38_G37_G34.png`.

## G85 / G97 — a faixa de degradê aparece no jogo como defeito?
- No `.blend` é uma faixa clara na diagonal, **cinza sobre cinza**. Não tem cor de parede nem vão: o topo está na cota certa
  (G97 medido: 8,98, espessura 0). É o sombreamento das normais.
- O mesmo degradê existe em várias casas fora da lista (vizinhas da G58, da G101 e da G38), então já existia antes da correção.
- No jogo: **não é o defeito da foto** (não tem triângulo de cor). Pode aparecer como um brilho diagonal leve no teto,
  dependendo da luz. Pela foto do Blender, não dá para afirmar se o Eduardo veria isso como defeito.
  Fica para o teste no Play (ACEITE §3), com print de cima de cada uma. **Não executado** (sem Play nesta tarefa).

## Comparação com o ACEITE (o que dá para ver no Blender)
- **Item 1 (uma cor só):** FALHA na G123 (R1) e na G75 (R2). Nas outras, passa no `.blend`.
- **Item 3 (cota de cima, sem degrau):** FALHA na G123 (bloco amarelo a 5,60, não 5,78). Nas que medi (G72, G97, G75), está na cota.
- **Item 6 (nada mais alterado):** FALHA na G75: o triângulo escuro é novo.
- Itens 2, 4, 5 e 7: só se conferem no Unity/Play. **Não executado.**

## Observações (fora do escopo; não mexi)
- **Casa_G122**, fora da lista: no `.blend` aparece uma faixa salmão na diagonal da laje (`G122_topo_faixa_salmao.png`).
  Na cena `ReeloCity.unity`, a `Casa_G122_Laje` usa outra malha (`Environment/Shops/Shared/MalhasCortadas/Casa_G122_Laje_t18.asset`)
  e não a `_s` do `.blend`. Conferi lendo a cena do disco. Então o PLANO §3 está certo ao deixá-la fora, mas o `.blend` mostra a faixa.
- A cunha preta no chão, perto da G15/G7, é o piso `inst24_1_tri_pedra_fff4e0_1_1_n`, não um teto.

## O que eu mexi no Blender (nada salvo)
Só mudei a vista e a seleção: busca do Outliner, Frame Selected, zoom e órbita. Entrei e saí do Edit Mode, cliquei faces para ler a
mediana (sem mover nada) e liguei/desliguei o olho da `Casa_G123_Laje` (voltou ligado).
O título está com `*` por causa disso. **Não salvar por cima** sem conferir.

## Para o fazedor corrigir (só o que reprovou)
1. G123: fechar também o vão do bloco amarelo (`fec350`) na cota 5,78, e conferir em **sólido, vista de cima** (não só no Face Orientation).
2. G75 Laje: o triângulo grande tem de voltar ao sombreamento uniforme de antes (normal para cima, igual ao resto do topo).
   Conferir em sólido.
3. Rever as 22 peças "sem vermelho" do PLANO também em sólido, de cima. Nesta conferência não achei outras, mas só olhei de cima.
