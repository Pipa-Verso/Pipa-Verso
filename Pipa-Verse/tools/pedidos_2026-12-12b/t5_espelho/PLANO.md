# T5 — Espelho: boneco vibrando ao arrastar os controles — PLANO (FAZEDOR)

Pedido do Eduardo (12/12): "ta bugando quando tento arrumar ali ele fica vibrando ta vendo".
Vídeo: `C:\Users\Usuário\Desktop\WhatsApp Video 2026-12-12 at 14.51.56.mp4` (35,6 s, 30 fps, 1068 quadros).
Nada foi gravado no Unity. Só leitura de código e do disco.

## 1. O que o vídeo mostra (medido quadro a quadro)

Medidas em `medidas_video/` (scripts `med.py` e `bb.py`, saída por quadro):

- **A bolinha do controle NÃO vibra.** Posição da bolinha nas 4 linhas (Olhos grandes/altos/afastados/puxados) em todos
  os 1068 quadros: 337 quadros em movimento, **0 inversões de sentido** (`bolinhas_por_quadro.txt`). Ela segue o mouse.
- **Quem vibra é o boneco inteiro.** Topo da silhueta na prévia (`silhueta_por_quadro.txt`):
  - parado (q30–70): topo entre 297 e 304 px, 0 saltos;
  - arrastando (q71–136 e q171–260): topo entre 286 e 332 px, 13 + 13 saltos de até ~20 px, cada posição **fica parada
    por vários quadros e depois pula** (degraus, não tremor contínuo);
  - junto com o salto do topo a largura da cabeça muda ~4 % (ex.: q190 124 px → q195 120 px) = **o quadro inteiro
    aproxima/afasta** (mudança de enquadramento da câmera), não só o rosto.
- **Comparado com as medidas do corretor** (`quadros_antes/medidas_por_quadro.csv`, coluna "topo da cabeça", meia
  resolução) contra as minhas ÷ 2 (`medidas_video/silhueta_por_quadro.txt`), quadro a quadro nos 1068 quadros:
  correlação 0,998, diferença média 0,21 px; parado q30–70: ele 149–152, eu 148,5–152; arraste q71–136: ele 145–165,
  eu 144,5–164,5; arraste q171–260: ele 143–166, eu 143–166; faixa total igual (143–173); saltos > 2 px: ele 107, eu 108,
  **107 nos mesmos quadros**. As duas medições batem.
- A montagem do corretor (`quadros_antes/montagem_tremor_2.43-3.87s.jpg`) mostra também que o corpo **gira** (ora de
  frente, ora virado) e os pés mudam de lugar entre os saltos. Câmera reenquadrando sozinha (Causa A) explica tamanho e
  altura, mas **não explica o giro**: o giro aponta para a pose do esqueleto mudando (Causa B). Por isso a medição do
  passo 1 registra também as rotações.
- Foto: `medidas_video/cabeca_q196-211.jpg` (16 quadros seguidos: o rosto muda de tamanho/proporção a cada poucos quadros).

## 2. Causa no código

Todos os 27 controles (Corpo › Medidas e Rosto › Olhos/Sobrancelhas/Nariz/Boca/Queixo) nascem da MESMA função:
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/CriacaoGenies.cs:623-675` (`LinhaTraco`). O arrastar chama, a cada
evento do mouse, `CriacaoGenies.cs:656-660` → `AvatarMontado.DefinirAtributo` (`AvatarMontado.cs:481`) →
`AvatarMontado.AplicarCorpo()` (`AvatarMontado.cs:806-844`).

Causa A — **reenquadramento da câmera da prévia** (bate com os degraus medidos):
- `CriacaoGenies.cs:1250-1256`: centro e distância da câmera = função de `AlturaPersonagem(raizVisivel)`.
- `CriacaoGenies.cs:1259-1274`: `AlturaPersonagem` usa o cache e só remede **a cada 30 quadros**
  (`Time.frameCount % 30`), pelo `bounds.max.y` de TODOS os Renderers do avatar, e o valor novo entra **de uma vez**
  (sem suavizar). Parado, a altura medida é estável → câmera estável. Arrastando, cada `AplicarCorpo` mexe no esqueleto
  e a medida das malhas varia de uma amostra para a outra → a cada remedição a câmera salta de distância e altura
  (degraus que ficam parados alguns quadros = o cache de 30 quadros). Um erro de 4,5 % na altura = 4,5 % de zoom, que é
  exatamente o que o vídeo mostra.

Causa B — **AplicarCorpo zera o esqueleto inteiro a cada evento** (o que faz a medida das malhas variar):
- `AvatarMontado.cs:808`: `foreach (var kv in repouso) … localPosition = repouso; localScale = repouso` — `repouso`
  (`AvatarMontado.cs:76-83`) tem **todas** as Transforms do avatar, inclusive a própria raiz e os ossos humanoides
  (Hips, pernas, pés, cabeça), que o Animator anima. Todo traço do catálogo mexe também em Hips/LeftLeg/LeftFoot/
  RightLeg/RightFoot (conferido em `Resources/AvatarProprio/Catalogo.asset`, ex.: `Eyes_Size` linhas 5357-5400).
- `AvatarMontado.cs:834-843`: a cada evento `FormaCorpoOssos.Definir` → `FormaCorpoOssosLote.Mudou()` → o lote de TODOS os
  personagens é refeito no LateUpdate seguinte (`FormaCorpoOssosLote.cs:72-76`).
- Não é realimentação valor→controle: o listener só lê `x`; o encaixe no meio (`|x| < 0,06 → 0`, linha 658) não volta
  para o controle e não aparece no vídeo (a bolinha não pula).

O que ainda não está provado só pela leitura: QUAL parte do esqueleto/malha muda a medida de altura entre duas amostras
(quadril zerado para o repouso antes do Animator? escala de algum osso? malha de outro objeto entrando no
`GetComponentsInChildren<Renderer>`). Por isso o passo 1 do conserto é medir (LEIS l.46: medir antes, aplicar uma vez).

## 3. O que vai mudar (depois da aprovação)

Passo 1 — Medir no Play (sem gravar nada no jogo, só leitura): sonda temporária em `tools/pedidos_2026-12-12b/t5_espelho/`
copiada com trava, fora do Play, que registra por quadro enquanto um traço é arrastado por script (`sl.value` de −1 a +1
em 60 quadros): `alturaCache`, posição e rotação da `camPreview`, posição e rotação (mundo) de `Hips` e `Head`,
`Hips.localPosition`, escala da raiz e de `LeftEyeSocketBind`, qual Renderer dá o `bounds.max.y`, `Slider.value` e
`Time.unscaledDeltaTime`; cada valor lido em dois pontos do quadro (logo depois do evento do controle e no início do
desenho da câmera da prévia), para saber se o salto/giro vem da câmera, do esqueleto zerado antes do Animator, ou dos
dois. Resultado em `medicao_antes.md`. A sonda é APAGADA depois.

Passo 2 — Conserto (um lugar só, vale para os 27 controles, nada desligado):
- **C1 (Causa A, `CriacaoGenies.cs`)**: o enquadramento deixa de pular. O listener do traço (linha 656) anota o quadro da
  última mudança; enquanto um traço muda (e até 0,3 s depois de soltar) `AlturaPersonagem` não remede — usa a altura
  que já tinha. Fora disso continua medindo como hoje, mas a câmera vai até a altura nova **suave** (mesmo Lerp do zoom,
  `Time.unscaledDeltaTime * 6f`, linha 1250), nunca de uma vez. Parado, o enquadramento fica idêntico ao de hoje.
- **C2 (Causa B, `AvatarMontado.cs:808`, se a medição do passo 1 mostrar o esqueleto/raiz mudando entre amostras — o giro
  visto na montagem do corretor indica que sim)**:
  o "volta ao repouso" deixa de mexer na raiz do avatar (`transform` do próprio AvatarMontado — posição/escala dela são
  do jogador/NPC, não do corpo) e de zerar os ossos que o Animator escreve no mesmo quadro, de modo que o resultado final
  de `AplicarCorpo` seja o mesmo de hoje (mesmos números de osso no fim, conferidos pela sonda antes×depois).
- O rosto continua mudando AO VIVO a cada movimento do controle (não vira "aplica ao soltar").

O que NÃO muda: visual dos controles, faixa −1…+1, encaixe no meio, botões −/+, nomes, catálogo, valores dos traços,
ficha salva, barbearia (`modoBarbearia`, linhas 1230-1248, não é tocada), guarda-roupa, outros 19 itens aprovados do
pedido 11/12.

## 4. Como provar no Play

- Setor: quarto do jogador (cena Quarto, espelho do guarda-roupa); nunca a cidade inteira. Fila
  `tools/pedidos_2026-12-12b/fila_trava.txt` + TRAVA DO UNITY + travas de .cs (`travas/CriacaoGenies.cs`,
  `travas/AvatarMontado.cs`). Save copiado e devolvido; sem_gravar; play_on/fundo_on.
- ANTES (com a sonda, sem conserto) e DEPOIS: arrasto por script dos 4 controles de Olhos e de 1 controle de cada
  subaba (Sobrancelhas, Nariz, Boca, Queixo, Corpo › Medidas), sequência de prints `cap_tela.cs` a cada quadro durante
  o arrasto (≥ 30 prints por controle) em `production/qa/evidence/pedido-2026-12-12b/t5/`.
- Critério numérico (mesmo método do vídeo, `bb.py`): topo da silhueta durante o arrasto varia no máximo o que varia
  parado (hoje 297–304 px), 0 saltos > 3 px entre quadros seguidos que não venham do próprio traço; largura da cabeça
  sem degraus; olhos mudando de tamanho de forma contínua acompanhando a bolinha.
- 0 `error CS` no Editor.log; `git status PipaVerse-Unity63/ProjectSettings` limpo; Unity fechado no fim.

### Prova de cada item do ACEITE.md do corretor (A1–A10)

| Item | Como o FAZEDOR prova antes de entregar |
|---|---|
| A1 boneco não vibra | gravação 30 qps (ffmpeg gdigrab) do arraste dos 27 controles (Olhos: os 4; demais sub-abas e Medidas: todos, um após o outro) + mesma medida do vídeo (`bb.py`/coluna do corretor): saltos > 8 no arraste ≤ parado (≤ 1/100 quadros) |
| A2 não gira/encolhe | log da sonda por quadro: rotação de Hips ≤ 0,5° e posição da câmera da prévia ≤ 2 mm entre quadros do arraste (descontado o que a animação parada já faz) |
| A3 só muda a parte do traço | fotos −1 / 0 / +1 de cada um dos 27 controles com zoom; comparar com a foto do 0: só a parte do traço difere |
| A4 bolinha segue o mouse | log de `Slider.value` e posição da bolinha × ponto do arraste por quadro: sem vaivém, ≤ 4 px |
| A5 soltar não pula | valor e prints no último quadro do arraste e 10 quadros depois (dif. ≤ 0,01; boneco igual); teste extra soltando com |valor| < 0,06 |
| A6 − e + | 2× "+" e 2× "−" num controle de cada sub-aba, prints a cada clique: passo 0,25, sem salto |
| A7 Aleatório | 3 cliques, prints antes/depois: sorteia corpo/pele/cabelo/olhos, controles mostram os valores novos, sem aviso |
| A8 Era eu mesmo | mexer 3 controles, confirmar, print do jogador no quarto com os mesmos traços; Prólogo segue |
| A9 sem regressão | Console sem erro/aviso novo; Cor dos olhos, Cor sobrancelha, Pele, Cabelo, Corpo>Corpo, giro/zoom da prévia testados com print; barbearia aberta 1× com print |
| A10 desempenho | `Time.unscaledDeltaTime` no log durante o arraste ≤ 33 ms no editor |

Tudo em `production/qa/evidence/pedido-2026-12-12b/t5/` e resumido em `relatorio.md` (ANTES × DEPOIS com números).

## 5. Leis que se aplicam

LEIS.md l.46 (certo de primeira: medir antes/depois), l.60–100 (trava do Unity, travas de .cs, teste no Play com save
copiado, cap_tela, sem câmera temporária/RenderTexture nova), l.659 (sem regressão: barbearia, guarda-roupa e itens
aprovados intactos), l.1010–1012 (sem remendo: se o tremor voltar na 2ª rodada, refazer a aplicação do corpo inteira de
forma coerente). Um MonoBehaviour por arquivo (a sonda é arquivo próprio e é apagada). Nada de build, nada de clicar no
Unity, commit só por caminho, sem push.
