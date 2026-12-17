# T5 — Espelho vibrando — CONFERÊNCIA DO CORRETOR

**Veredito: APROVADO** (13/12/2026 00:45, 2ª conferência) — o boneco não vibra e muda ao vivo enquanto o controle é arrastado, inclusive com o boneco inteiro na prévia, como no vídeo do Eduardo. Uma ressalva de teste em A9 (giro pela prévia), explicada abaixo.

- 1ª conferência: 12/12, 22:34–22:48. O controle de qualidade a reprovou por 4 pontos: A10 acima do limite (71 ms), passos de câmera > 2 mm em A2 sem explicação, A9 incompleto, faltava a gravação ANTES × DEPOIS.
- 2ª conferência: 13/12, 00:26–00:35, Play só no quarto, correção `e141cfb00`. Save copiado e devolvido (`cmp` igual), ProjectSettings sem mudança, trava solta às 00:35 (próxima da fila: t6, aviso em `AVISO_TRAVA_LIVRE_t6.txt`).

**Pedido do Eduardo:** "ta bugando quando tento arrumar ali ele fica vibrando ta vendo" (O espelho, Rosto > Olhos).

## Como conferi (medição minha, independente da do fazedor)

### Como o controle foi arrastado
- Usei o **mouse do Input System** (estado escrito no update Dynamic). O clique passa pelo EventSystem e chega em `Slider.OnPointerDown/OnDrag`, o mesmo caminho da mão do Eduardo.
- A sonda do fazedor escrevia `Slider.value` direto; a minha não.
- Script: `t5_espelho/cq/t5c_prova.cs`.

### O arraste de cada controle
1. 15 quadros parado.
2. Aperta na bolinha.
3. Arrasta até −1 em 30 quadros, até +1 em 60 quadros e até +0,6 em 20 quadros.
4. Segura 5 quadros e solta.
5. 25 quadros solto.

Antes de clicar, a linha é rolada até ficar visível e o ponto do clique é conferido.

### O que foi registrado a cada quadro, depois do desenho
- Câmera da prévia (posição e rotação).
- Base do avatar (posição, rotação e escala).
- Quadril e cabeça (posição e rotação).
- Cabeça e pé projetados na câmera da prévia, em px, e a altura aparente do boneco.
- Valor do controle × atributo do avatar.
- Mouse × bolinha.
- Tempo de quadro.

### Rodadas
- **"a"** — os 27 controles: Medidas 9, Olhos 4, Sobrancelhas 4, Nariz 5, Boca 3, Queixo 2.
- **"z0"** — Rosto > Olhos com o **boneco inteiro na prévia**, a mesma vista do vídeo do Eduardo (zoom 0).
- **Fotos da tela a cada 3 quadros** durante o arraste: Olhos grandes e Olhos afastados (boneco inteiro), Nariz largo e Ombros. Nelas apliquei a mesma medida que fiz no vídeo: topo do boneco, nº de pixels e diferença da cabeça.

### Ambiente do teste
- Play só no quarto (cena Quarto).
- Fila e trava respeitadas.
- Save copiado e devolvido: `jogador.json` e `.bak` iguais pelo `cmp`.
- ProjectSettings sem mudança.

## Resultado item por item (números das duas conferências)

| # | Critério | Medido | Veredito |
|---|---|---|---|
| A1 | Boneco não vibra no arraste | **0 vaivéns** em 38 arrastes pelo mouse (27 + 4 + 3 Braços + 4 Olhos gravados): câmera, cabeça na prévia e altura aparente nunca mudam de sentido. **Gravação gdigrab 30 qps do Rosto > Olhos com o boneco inteiro (mesma medida do vídeo):** ANTES 95 saltos em 523 quadros arrastando, topo do boneco 143→173 px; DEPOIS **0 saltos** nos 7 arrastes reais, topo 295–297 px (2 px). A mudança da imagem do tronco/cabeça por quadro é a mesma arrastando (0,51) e parado (0,54): arrastar não acrescenta movimento. | **APROVADO** |
| A2 | Corpo não gira nem encolhe sozinho | Base do avatar 0,00 mm / 0,00° em todos os quadros. Quadril ≤ 0,13°/quadro. **Câmera na 2ª conferência (sem fotos): 0 passos > 2 mm** — Braços 3× máx. 0,54 mm; Olhos com boneco inteiro máx. 0,61 mm arrastando e 1,53 mm solto. Os passos > 2 mm da 1ª conferência foram investigados quadro a quadro: (a) os grandes (até 29 mm) só no 1º controle depois de trocar de sub-aba (Olhos grandes, Pescoço): é a aproximação da câmera da troca de aba, só no eixo Z, num sentido só (0 vaivéns), que a prova começou a arrastar 15 quadros depois do clique na aba; esperando a câmera chegar (rodada 2), 0 passos; (b) 2,3–2,9 mm: a re-medição da altura a cada 30 quadros caindo num quadro lento; não se repetiu em 3 arrastes de Braços; (c) 5,56 mm: só nas rodadas que tiravam foto a cada 3 quadros (quadro de ~100 ms). Nenhum é salto de ida e volta. | **APROVADO** |
| A3 | Só muda a parte do traço | `montagem_a3_menos1_zero_mais1.jpg` (1ª conferência): cada controle muda só a sua parte. | **APROVADO** |
| A4 | Bolinha segue o mouse | Bolinha × mouse 0,0 px e valor = atributo (0,000) nos 38 arrastes. | **APROVADO** |
| A5 | Soltar não pula | Segurando 0,600 → solto 0,600 → fim 0,600 em todos. | **APROVADO** |
| A6 | "−" e "+" | 6 sub-abas: + + − − = 0,25 / 0,50 / 0,25 / 0,00. | **APROVADO** |
| A7 | Aleatório | 3 cliques, ficha mudou nos 3, 0 erros (não sorteia os traços — já era assim). | **APROVADO** |
| A8 | "Era eu mesmo" | 0,75 / −0,50 / 0,50 ficaram no avatar e o espelho fechou. | **APROVADO** |
| A9 | Outras abas, giro/zoom, Console | Clique real em Cor dos olhos, Cor sobrancelha, Pele, Cabelo, Cor do cabelo e Corpo > Corpo: a ficha mudou nos 6 e a prévia mostra a troca (`montagem_a9_abas.jpg`, fotos antes/depois de cada). Zoom pela roda do mouse real: 1,00 → 0,00 → 1,00 (`montagem_a9_zoom.jpg`). **Giro: ressalva** — o arraste simulado na prévia chegou como clique (PointerDown/Up) mas o EventSystem não gerou Drag, então o giro não mudou pelo mouse simulado; chamando o `OnDrag` da prévia, girou 17,5° por 50 px e a prévia mostra o boneco girado (`montagem_a9_zoom.jpg`). O fazedor não mexeu no giro nem na `ArrastoPreview` (diff de `e141cfb00`/`b8e5a77aa` conferido), então não é regressão da T5; falta só a prova com a mão. Console: 0 erros e 0 avisos em todas as provas. | **APROVADO com ressalva de teste** |
| A10 | Tempo de quadro ≤ 33 ms | Braços 3× + Olhos gravados: 1106 quadros, mediana 8,5 ms, p99 17,0 ms, **máx. 24,3 ms, 0 > 33 ms**. A rajada de 71 ms da 1ª conferência não se repetiu nas 3 repetições de Braços (máx. 13,7 ms). | **APROVADO** |

## Para o coordenador saber
- O defeito do vídeo era **o boneco inteiro saltando de tamanho e de giro**, não a bolinha. Medido agora: base fixa, câmera sem salto e altura aparente sem vaivém.
- Observação fora do pedido (não mexi): em Medidas, "Ombros" em −1 deixa os ombros mais largos e em +1 mais estreitos. Parece invertido, mas é o catálogo de antes da T5 e não faz parte deste pedido.
- Durante a 1ª rodada, um clique da minha prova caiu no "Era eu mesmo", porque 3 linhas de Medidas estavam fora da área visível. A prova foi corrigida para rolar a lista antes de clicar e a rodada foi refeita inteira. Isso foi do teste, não do jogo: o botão fez o que devia.

## Arquivos
- Provas da 2ª conferência: `production/qa/evidence/pedido-2026-12-12b/t5/cq/conferencia2/` — `gravacao_depois_olhos.mp4` (gdigrab 30 qps), `medidas_gravacao_depois.csv`, `montagem_gravacao_depois_olhos_grandes.jpg`, `montagem_gravacao_parado.jpg`, `montagem_a9_abas.jpg`, `montagem_a9_zoom.jpg`, fotos `t5c_a9_*`, `log_*.txt`, CSVs em `csv/`.
- Provas da 1ª conferência: `production/qa/evidence/pedido-2026-12-12b/t5/cq/` — montagens, fotos A7/A8, `resumo_a.txt`, `resumo_z0.txt`, `vaivem_*.txt`, `log_*.txt` e CSVs quadro a quadro em `csv/`.
- Ferramentas: `tools/pedidos_2026-12-12b/t5_espelho/cq/` — `t5c_prova.cs`, `analisar_cq.py`, `vaivem_cq.py`, `fotos_cq.py`.
- ANTES (vídeo do Eduardo): `t5_espelho/quadros_antes/` — `montagem_tremor_2.43-3.87s.jpg` e `medidas_por_quadro.csv`.
