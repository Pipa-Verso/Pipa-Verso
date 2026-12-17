# T5 — Espelho vibrando ao arrastar os controles — ACEITE (CORRETOR)

**Fala do Eduardo (12/12/2026):** "ta bugando quando tento arrumar ali ele fica vibrando ta vendo"
**Vídeo:** `C:\Users\Usuário\Desktop\WhatsApp Video 2026-12-12 at 14.51.56.mp4` (35,6 s, 2098×1160, 30 qps).
**Tela:** "O espelho" (CriacaoGenies.MostrarEtapa chamado por JogoGuardaRoupa.cs:60), aba **Rosto > Olhos**, 4 controles
(Olhos grandes, Olhos altos, Olhos afastados, Olhos puxados).

## 1. O defeito medido no vídeo (ANTES)

Medi os 1068 quadros a 30 qps (ffmpeg → `quadros_antes/medidas_por_quadro.csv`; colunas: quadro, tempo, posição X da bolinha
das 4 linhas, topo da cabeça do boneco em px, centro X do boneco, nº de pixels do boneco, diferença média da região da cabeça
em relação ao quadro anterior).

**O que vibra é o BONECO INTEIRO na prévia, não a bolinha.**
- **Bolinha do controle:** anda lisa e na direção do mouse em todos os 19 arrastes — 0 vaivéns medidos (nenhum quadro em que
  ela volta para trás). Ela segue o mouse; soltar não a faz pular.
- **Boneco:** enquanto o controle é arrastado, a cada 3–5 quadros o corpo todo dá um "salto": muda de tamanho (topo da cabeça
  oscila 143→173 px em meia resolução, até 19 px = ~4,5 % da altura dele, vai e volta), gira um pouco para um lado e para o
  outro (ora de frente, ora virado para a esquerda/direita) e as proporções do tronco mudam, mesmo com o valor do controle
  indo sempre para o mesmo lado. **95 saltos** (diferença da cabeça > 8) nos 523 quadros com arraste contra **5** nos
  545 quadros parado (piscar/respirar). Não é a câmera tremendo solta: só acontece enquanto o valor muda.
- Acontece nas 4 linhas que ele mexeu (Olhos grandes 2,2–4,6 s / 5,6–6,9 s / 15,1–16,7 s / 33,4–34,2 s; Olhos altos 9,3–14 s;
  Olhos afastados 18,5–29,5 s; Olhos puxados 30–32,2 s).

Provas na pasta `tools/pedidos_2026-12-12b/t5_espelho/quadros_antes/`:
- `montagem_tremor_2.43-3.87s.jpg` — 8 quadros seguidos do 1º arraste (Olhos grandes indo para "−"): em cima a cabeça em
  zoom, no meio a bolinha (que só anda para a esquerda), embaixo o boneco inteiro (muda de tamanho e de giro a cada salto).
- `q0060_t2.00s.jpg` (parado, antes) e `q0073…q0116_t*.jpg` (mesmos quadros em resolução cheia), `q0804_t26.80s.jpg` /
  `q0811_t27.03s.jpg` (salto no arraste de Olhos afastados).

Código envolvido (para o FAZEDOR achar a causa — hipóteses, não veredito): cada evento do Slider chama
`CriacaoGenies.cs:656-660` → `AvatarMontado.DefinirAtributo` (`AvatarMontado.cs:481`) → `AplicarCorpo()` (`AvatarMontado.cs:806-844`),
que devolve TODOS os ossos ao `repouso` e reaplica preset/forma/atributos e o `FormaCorpoOssos` a cada mudança, brigando com o
Animator; e a câmera da prévia (`CriacaoGenies.cs:1250-1256`) se reenquadra pela `AlturaPersonagem` (bounds das malhas,
`:1260-1273`), que muda quando a malha pula.

## 2. Aceite — o que tem de acontecer no Play para APROVAR

Tudo no espelho do Prólogo (o mesmo do vídeo), com o boneco parado na prévia. Vale para **todos os controles deslizantes de
todas as abas do espelho**: Corpo > Medidas (9: Pescoço, Ombros, Peito, Braços, Cintura, Barriga, Quadril, Bumbum, Pernas);
Rosto > Olhos (4), Sobrancelhas (4), Nariz (5), Boca (3), Queixo (2) — **27 controles**.

| # | Critério | Como medir | Passa se |
|---|---|---|---|
| A1 | Boneco não vibra durante o arraste | gravação 30 qps da tela + mesma medida do vídeo (diferença da cabeça quadro a quadro, topo da cabeça, nº de pixels) | saltos (diferença > 8) durante o arraste no máximo iguais ao boneco parado (≤ 1 por 100 quadros); topo da cabeça sem vaivém — só muda o que o traço muda (ex.: Olhos grandes não muda a altura do corpo) |
| A2 | Corpo não gira/encolhe sozinho | log por quadro: posição/rotação de Hips e Head (mundo) e posição/rotação da câmera da prévia | rotação do Hips varia ≤ 0,5° e posição da câmera ≤ 2 mm entre quadros do arraste (fora o que a animação parada já faz com o controle solto) |
| A3 | Só muda a parte do traço | fotos de cada linha em −1, 0, +1 | Olhos mexem só os olhos; Nariz só o nariz; Medidas só a parte do corpo; o resto idêntico |
| A4 | A bolinha não treme e segue o mouse | gravação + log do `Slider.value` por quadro | valor/posição sempre na direção do mouse, sem vaivém; bolinha embaixo do cursor (≤ 4 px) |
| A5 | Soltar não pula | valor no último quadro do arraste × 10 quadros depois de soltar | igual (diferença ≤ 0,01); boneco não muda depois de soltar. Única exceção já existente: perto do meio (|valor| < 0,06) encaixa no 0 — o boneco tem de ficar igual ao do 0, sem salto |
| A6 | "−" e "+" continuam | clicar 2× "+" e 2× "−" em 1 controle de cada sub-aba | passo de 0,25, boneco muda sem tremer |
| A7 | Aleatório continua | clicar Aleatório 3× | cada clique sorteia corpo/pele/cabelo/olhos (espelho não troca roupa), controles mostram os novos valores, sem tremer e sem aviso de erro |
| A8 | "Era eu mesmo" continua | mexer 3 controles, clicar Era eu mesmo | espelho fecha, o jogador no quarto fica com os valores escolhidos (mesmos olhos/medidas da prévia) e o Prólogo segue |
| A9 | Sem regressão | Console + abas não deslizantes | 0 erros/avisos novos no Console; Cor dos olhos, Cor sobrancelha, Pele, Cabelo, Corpo>Corpo continuam trocando; giro/zoom da prévia pelo arrastar na prévia continuam; nada dos 19 itens aprovados de 11/12 mexido |
| A10 | Desempenho | tempo de quadro durante o arraste | arrastar não derruba o quadro (sem engasgo visível; ≤ 33 ms por quadro no editor) |

Reprova se QUALQUER controle de QUALQUER aba ainda der um salto no boneco, se a bolinha andar diferente do mouse, ou se
"consertar" for desligar o efeito ao vivo (o boneco tem de continuar mudando ENQUANTO arrasta — é o que ele quer ver ao "arrumar").

## 3. Como testar e provar (CORRETOR, quando o coordenador mandar)

Com a trava e a fila (`tools/pedidos_2026-12-12b/fila_trava.txt`), save copiado e devolvido (LEIS.md l.81-89), sem câmera
temporária/RenderTexture nova.
1. `sem_gravar → play_on → fundo_on → continuar_sem_gravar → fundo_on`; levar ao espelho do Prólogo (`tools/ue/rs/espelho_t.cs`
   / `achar_espelho.cs`) e abrir "O espelho".
2. **Arraste real e contínuo** em cada controle: script de teste (base: `tools/ue/rs/tracos_mouse.cs`) que faz `pointerDown`
   na bolinha e envia `drag` com o ponto andando de −1 até +1 e de volta a 0 em ~60 quadros (um passo por quadro, como a mão do
   Eduardo), e registra por quadro: `Slider.value`, posição da bolinha na tela, atributo no `AvatarMontado`, Hips/Head
   (posição+rotação), câmera da prévia (posição+rotação), `Time.unscaledDeltaTime` → `t5/log_arraste_<traco>.csv`.
3. **Gravação da tela** durante os arrastes de Rosto>Olhos (o caso do vídeo), 1 de cada outra sub-aba e Medidas:
   `C:/Users/Usuário/bin/ffmpeg -f gdigrab -framerate 30 -i title="<janela do Unity>" …` → `t5/arraste_<sub>.mp4`, e rodar
   a mesma medida do ANTES (topo/pixels/diferença da cabeça) → tabela ANTES × DEPOIS.
4. **Sequência de fotos** (cap_tela.cs, `t5_<traco>_<passo>`): para Olhos grandes, Olhos afastados, Nariz largo e Ombros —
   valor −1, −0,5, 0, +0,5, +1 PARADO e 3 fotos durante o arraste (começo, meio, fim) + 1 foto 10 quadros depois de soltar;
   montar uma tira por controle (como `montagem_tremor_*.jpg`) com zoom no rosto.
5. A7/A8: fotos antes/depois de cada Aleatório e do quarto depois de "Era eu mesmo".
6. `parar_play`, devolver o save (`cmp`), `com_gravar`, soltar a trava, `git status PipaVerse-Unity63/ProjectSettings`.

Evidências em `production/qa/evidence/pedido-2026-12-12b/t5/`; veredito em `t5_espelho/cq.md` (APROVADO / REPROVADO por item
A1–A10, com os números e os caminhos das fotos/vídeos).
