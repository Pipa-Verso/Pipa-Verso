# T5 — Espelho: boneco vibrando ao arrastar os controles — RELATÓRIO (FAZEDOR)

**Pedido do Eduardo (12/12):** "ta bugando quando tento arrumar ali ele fica vibrando ta vendo" (vídeo WhatsApp 14.51.56, Rosto > Olhos).
**Status: FEITO E VISTO NO PLAY** (quarto do jogador, save copiado e conferido com `cmp`, sem gravar). Aguarda o CORRETOR.

## Causa (medida no Play pela sonda, `sonda/antes_Eyes_Size.csv`, 3 leituras por quadro)

1. **Raiz do avatar mexida a cada movimento do controle** — `AvatarMontado.cs:808` (antigo) zerava TODA Transform ao repouso,
   inclusive a raiz: durante o arraste a raiz ficou 2 cm acima (300,02 em vez de 300,00), o quadril compensou 2 cm para baixo
   (0,724 → 0,703–0,705) e ao soltar a raiz caiu de uma vez (20 mm num quadro) e o quadril voltou em vários quadros.
2. **Câmera da prévia reenquadrando aos saltos** — `CriacaoGenies.cs:1250-1274`: a altura medida pelas malhas a cada 30 quadros
   saía errada no meio do quadro durante o arraste (topo das malhas lido no Update/LateUpdate até 301,669 contra 301,620 desenhado;
   altura 1,576 → **1,647 m**) e a câmera pulava até **111 mm** de uma vez.
   Juntos = o boneco "salta" de tamanho/altura a cada poucos quadros, exatamente o que o vídeo mostra.
   (A bolinha nunca vibrou; o encaixe no meio e os botões não têm a ver.)

## O que mudou (2 arquivos, edição mínima; cópias de antes em `antes/`)

- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/AvatarProprio/AvatarMontado.cs` — `AplicarCorpo()`: os valores finais (repouso +
  forma + traços) são calculados à parte e gravados uma vez; **a raiz não é tocada**; a posição do **quadril** só é gravada quando
  nenhuma animação a escreve (o Animator a reescreve no mesmo quadro: gravado 0,769 → 0,723 pelo Animator). Todos os outros ossos
  recebem exatamente os mesmos valores de antes (conferido: topo da cabeça parado 301,594 antes e depois; ver nota abaixo).
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/CriacaoGenies.cs` — enquanto um traço muda (e 0,3 s depois) a altura de
  enquadramento não é remedida; a câmera vai até a altura nova suave (mesmo Lerp do zoom). Parado, o enquadramento é o mesmo.
- Vale para os 27 controles (todos saem de `LinhaTraco`). Nada foi desligado: o boneco muda ao vivo enquanto arrasta.

Nota (feito certo, não remendo): na 1ª versão do C2 eu também deixei de gravar a posição dos outros ossos humanoides; a sonda
mostrou o topo da cabeça parado 4 cm mais baixo (301,554 contra 301,594) — esses ossos NÃO são reescritos pelo Animator. Corrigido
antes de entregar (só o quadril fica de fora); a rodada descartada está em `sonda/rodada1_descartada/`.

## Medição ANTES × DEPOIS (sonda: 30 quadros parado, arraste −1→+1→0 em 120 quadros, 20 soltos; câmera da prévia no desenho)

Coluna DEPOIS = PIOR valor medido depois da correção, juntando a rodada `depois` de Olhos grandes (com foto a cada 4 quadros,
que trava o quadro em ~100–230 ms) e a rodada `final` dos 27 controles (sem fotos).

| | ANTES (Olhos grandes) | DEPOIS (pior caso) |
|---|---|---|
| saltos da câmera > 2 mm durante o arraste | 4 (máx. 111 mm) | **0** (máx. 1,7 mm) |
| remedições da altura durante o arraste | 4 (1,576 → 1,647 m) | **0** |
| raiz do avatar | 300,00 → 300,02 → 300,00 | **300,00 fixo** |
| quadril (altura local) arrastando | 0,703–0,724 | 0,723–0,726 (= parado) |
| salto do quadril ao soltar | 20 mm | ≤ 1 mm |
| giro do quadril entre quadros | até 0,42° | até 0,42° — **igual ao antes, não é melhora**; dentro do limite de 0,5° do A2 (é a respiração da animação parada) |
| topo da cabeça entre quadros | até 6,1 mm arrastando, 20,2 mm ao soltar | até 3,0 mm |
| giro da cabeça > 0,5° entre quadros | 19 de 120 no arraste; 6 de 30 parado | 23 de 120 no arraste; 5 de 30 parado — mesma proporção da respiração parada (só na rodada com fotos; 0 nos 27 controles sem fotos) |

Tempo de quadro (rodada `final`, 27 controles, sem fotos): mediana 10 ms; arraste máx. **48,7 ms**, 3 quadros acima de 33 ms
(de 3240); parado máx. 181 ms, 6 quadros acima de 33 ms (de 810). O A10 pede ≤ 33 ms: **fica para o corretor julgar**.

Tabelas completas: `sonda/final_resumo.txt` (27 controles), `production/qa/evidence/pedido-2026-12-12b/t5/antes_resumo.txt` e o
resumo da rodada `depois` (`python analisar_sonda.py sonda depois`).

## Provas (aceite A1–A10 do corretor)

- A1/A2: `sequencia_arraste_antes.jpg` (o boneco muda de tamanho em q080 e q112) × `sequencia_arraste_depois.jpg` (32 quadros
  do arraste, enquadramento constante); números acima.
- A3: `prova/a3_*.txt` + 81 fotos `prova/t5_a3_<sub>_<traço>_{menos1,zero,mais1}.png`; `prova/montagem_a3.jpg` (Olhos grandes,
  Olhos afastados, Nariz largo, Ombros): só a parte do traço muda.
- A4: valor do controle = atributo em todos os quadros (CSV `valor`), sem vaivém.
- A5: `prova/a5.txt`: último quadro 0,600 = 10 quadros depois 0,600; solto em 0,04 → atributo 0 (encaixe que já existia).
- A6: `prova/a6.txt`: + + − − = 0,25 / 0,50 / 0,25 / 0,00 numa linha de cada sub-aba.
- A7: `prova/a7.txt`: 3× "Sorteado!", controles iguais aos atributos, sem aviso.
- A8: `prova/a8.txt`: Era eu mesmo fecha o espelho e o jogador fica com 0,75 / −0,50 / 0,50 escolhidos; foto do quarto.
- A9: Editor.log do Play sem exceção nova; 0 `error CS`; barbearia não foi tocada (`modoBarbearia` sai antes do código novo).
- A10: tempo de quadro acima.
Cópias em `production/qa/evidence/pedido-2026-12-12b/t5/`.

## Ferramentas (fora do projeto)
`scripts/t5_sonda.cs` e `scripts/t5_prova.cs` (rodam pelo `rs.sh` com `@ARG@`; sem câmera/RenderTexture nova), `analisar_sonda.py`.
A sonda foi tirada de `tools/ue/rs` (apagada de lá) e guardada só aqui como registro.

## Regras
Trava do Unity pega 21:10 (t1 segurou de 20:21 a 21:10; fila respeitada), solta 21:31 — passei dos 10 min por ter duas rodadas de
Play (antes/depois). Travas de .cs `CriacaoGenies.cs` e `AvatarMontado.cs` pegas e soltas. Save `jogador.json`/`.bak` iguais
(`cmp`). ProjectSettings/QualitySettings regravados pelo editor (ícones de plataforma) → `git checkout --` (limpo).
`CriacaoGenies.cs` já tinha mudança de outro agente não commitada: o commit leva só as linhas da T5.
