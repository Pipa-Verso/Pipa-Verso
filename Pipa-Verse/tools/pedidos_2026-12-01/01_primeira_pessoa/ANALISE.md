# L01 — Item 1 (01/12/2026): braços na 1ª pessoa ao andar/correr — SÓ ANÁLISE (nada corrigido)

## 1. O pedido e o vídeo

Frase do Eduardo: *"a visao de primeira pessoa tinha que aparecer os braços pelos menos quando corre pra ficar mais interativo e
nao um negocio estranho que fica andando no mapa sem fisica parece."*

Vídeo `C:\Users\Usuário\Desktop\Visão primeira pessoa.mp4` (OBS, 1920×1080, 60 fps, ~13 s). Quadros 2/s em
`quadros/q_0001…q_0027.jpg` (q_0001 = 0,0 s).
- q_0001 (0,0 s) e q_0026 (12,5 s): menu de pausa (começo e fim da gravação).
- q_0008 (3,5 s), q_0010 (4,5 s), q_0014 (6,5 s), q_0017 (8,0 s), q_0020 (9,5 s), q_0023 (11,0 s): andando/correndo na praça da Vila
  em 1ª pessoa, olhando quase no horizonte. **Nenhum quadro mostra mão, braço, ombro ou tronco** — só cenário e HUD. A linha do
  horizonte fica praticamente na mesma altura em todos os quadros e a imagem não inclina: a impressão é de uma câmera deslizando a
  1,6 m do chão ("andando no mapa sem física").
- Sem pipa na mão (não há linha nem carretel na tela), então é a 1ª pessoa comum (tecla V), não a 1ª pessoa de empinar.
- (Transcrição da fala não feita: o faster_whisper instalado falhou com a versão do `av` — `transcrever.py` fica na pasta; a frase
  escrita do pedido já é clara.)

## 2. O que existe hoje (onde procurei)

Procurei em `PipaVerse-Unity63/Assets/PipaVerse/Scripts` (grep `primeiraPessoa`, `EsconderCabeca`, `OlhoLocal`, `faceYaw`, `fieldOfView`,
`correr`), em `Resources/AnimacoesJogadorGenies`, em `tools/pedidos_2026-11-29/i01_i02_camera_pipa` (PROVA.txt e cópias antes/novo),
`tools/agentes_*` e `git log`.

| Peça | Arquivo:linha | O que faz hoje |
|---|---|---|
| Câmera 1ª pessoa | `CameraRig.cs:164-179` | Câmera = olho do avatar (`olhoPrimeiraPessoa`) − recuo; rotação = só `yaw`/`pitch` do mouse (`Quaternion.LookRotation(look, up)`); near 0,08 m. **Nenhum balanço, inclinação, inércia ou FOV de corrida.** O recuo (0,07 m) e o afastamento pela mira (i01 de 29/11, até 0,35 m) só valem com a pipa no ar (`seguindoPipaFP`) — andando sem pipa ficam 0. |
| Olho do avatar | `Avatar/AvatarJogador.cs:513-520` (`MedirOlho`) e `Jogo.cs:473` | Olho = osso Head + 0,075 m para cima (eixo do MUNDO) + 0,11 m para a **frente do corpo** (`Tri.Frente(jogador.facing)`). A posição sobe/desce com o osso da cabeça do clipe; a rotação da cabeça é ignorada. Lido do LateUpdate do quadro anterior (rig.Update roda no Update do Jogo → 1 quadro de atraso). |
| Corpo visível | `Jogo.cs:481-490` | Desde 03/11 o avatar Genies fica SEMPRE visível em 1ª pessoa; só a cabeça (cabelo, boné, óculos, olhos) é escondida (`EsconderCabeca`, `AvatarJogador.cs:459-510`, `forceRenderingOff`). **Ou seja, os braços NÃO estão escondidos — estão fora do campo de visão.** O lote 29/11 (i01) não escondeu braço nenhum; escondeu só pedaços da cabeça (BUG2 28/11) e afastou a câmera apenas empinando. |
| Animações do corpo | `Jogador.cs:757-772` | Andar → `andar_jogador` (ciclo aprovado 2,6 m/s, 13/11), correr → `correr` (`Resources/AnimacoesJogadorGenies/correr.anim`, 0,667 s, 30 fps). São as mesmas da 3ª pessoa — nada específico de 1ª pessoa. |
| Para onde o corpo vira | `Jogador.cs:678-680` + `Jogo.cs:539-541` | O corpo vira para a DIREÇÃO DO MOVIMENTO (`intent.faceYaw` = null fora do empinar). Em 1ª pessoa a câmera olha para o mouse e o corpo para onde anda: com S (para trás) o corpo dá meia-volta e o olho vai 0,11 m "para a frente do corpo" = para trás da câmera; com A/D o corpo fica de lado. |
| Braços calculados na 1ª pessoa | `MaosPipaPrimeiraPessoa.cs` (648 linhas), chamado só por `CarretelNaMao.cs:353-364` (`CarretelEMaosDoJogador`) | Já existe o sistema de braços calculados para a câmera (alvo da mão no referencial da câmera, IK `Braco` com dobradiça do cotovelo do próprio clipe, punho medido e preso ±70/±25, torção repartida nos ForeArmTwist ≤ 36°, folga do peito calculada da malha). **Só liga empinando** (`primeiraPessoaPipa && aj.vooNovo`). |
| Campo de visão | `ReeloCity.unity` (câmera principal) | 65° vertical (meio = 32,5°), conforme PROVA.txt do i01. |

## 3. Causa

1. **Braços fora do quadro (geometria, não "escondidos")**. Andando, o `pitch` fica perto de 0,12 rad (7° para cima): a borda de
   baixo da tela fica a 32,5 − 7 ≈ 25° abaixo do horizonte. No ciclo `correr` a mão no ponto mais à frente fica, pelo esqueleto
   Genies (braço 0,41 m, ombro ~0,20 m abaixo e ~0,05 m atrás do olho), na altura do peito/umbigo: ~0,30–0,40 m abaixo do olho e
   ~0,20–0,30 m à frente → 45–60° abaixo do horizonte. Para entrar na tela precisaria ficar a menos de ~23° (ex.: 0,12 m abaixo a
   0,30 m à frente). No `andar_jogador` os braços pendem ainda mais baixo. Por isso a 1ª pessoa nunca mostra mão ao andar/correr,
   mesmo com o corpo inteiro desenhado. (Valores estimados pelo esqueleto — confirmar medindo os ossos posados quando houver
   ordem de abrir o Unity; ver §5.)
2. **"Sem física"**: a câmera não recebe nada do passo — rotação 100% do mouse, sem inclinação/arfagem pelo ciclo, sem FOV de
   corrida, sem afundar no pouso. O único movimento é a altura do osso Head do clipe, que nos ciclos aprovados é estabilizada
   (os quadros do vídeo mostram o horizonte parado).
3. **Corpo não acompanha a câmera em 1ª pessoa** (`Jogo.cs:531/539`, `Jogador.cs:678`): mesmo se os braços subissem, andando de
   lado/para trás eles ficariam de lado/atrás da câmera, e o olho (que usa `facing`) sai do lugar certo. Isto também ajuda o
   "estranho": a câmera desliza para qualquer lado sem o corpo virar com ela.

Não é regressão do 29/11: o i01 só mexeu na 1ª pessoa empinando (`seguindoPipaFP`); andando sem pipa a câmera é a mesma de 03/11.
Nunca existiu braço na 1ª pessoa de andar/correr (procurado em git log e tools/agentes_*).

## 4. O que corrigir (alterar o que já existe; nada de sistema paralelo)

### 4.1 Braços da corrida em `MaosPipaPrimeiraPessoa` (reaproveitar o IK com biomecânica que já existe)
- Acrescentar a esse mesmo arquivo um segundo modo, **"corrida"**, ativo quando `rig.primeiraPessoa && !pipa na mão && jogador
  andando/correndo no chão` (peso sobe/desce em 0,3 s como o `Peso` atual; parado, pulando, nadando, escada, bike/skate = peso 0).
- A pose de partida é a do CLIPE APROVADO que está tocando (`correr` / `andar_jogador`): a cada quadro lê-se a posição da mão e
  do cotovelo já posados pelo clipe e calcula-se o alvo da mão = posição do clipe **deslocada no referencial da câmera** só o
  necessário para o ponto mais à frente do balanço entrar na parte de baixo da tela (ex.: mão da frente a ~0,15–0,20 m abaixo
  do olho e ~0,30 m à frente, ~25–30° abaixo do centro). O deslocamento é proporcional à fase do braço no clipe (mão indo para
  trás volta à posição do clipe e sai da tela por baixo; mão vindo à frente sobe para o canto de baixo) — assim o ritmo, a
  amplitude e a alternância braço/perna continuam sendo os da animação aprovada, e a velocidade do clipe (scale de
  `Jogador.Animar`) já acompanha a velocidade.
- O braço vai ao alvo pelo `Braco(...)` que já existe (cotovelo só na dobradiça do clipe, 5…140°; punho preso; torção nos Twist
  ≤ 36°; folga do peito da malha → mão nunca entra no tronco). Andando (`andar_jogador`) o deslocamento é menor (mão aparece só
  na ponta do balanço) ou zero — ele pediu "pelo menos quando corre"; proponho correr = braços visíveis, andar = como o clipe,
  e o Eduardo decide se quer também no andar.
- Chamada: hoje o `Aplicar` só é chamado dentro de `CarretelNaMao.CarretelEMaosDoJogador` (depois da pose, ordem 21000). O modo
  corrida deve ser chamado do mesmo `LateUpdate` do `CarretelNaMao` (ele já está no jogador e já roda depois do
  `PoseCalculadaGenies`, 20000) num ramo que não depende do carretel estar visível — sem novo MonoBehaviour.
- Tuning no `AjustesPipaJogador` (já é o inspector das mãos FP): alturas/frente da mão na corrida, peso no andar, resposta.

### 4.2 Peso/balanço da câmera em `CameraRig` (bloco `if (primeiraPessoa)`, linhas 164-179)
- Inclinação e arfagem pequenas tiradas do PRÓPRIO CORPO, não de seno inventado: rolagem = fração (ex. 25–35%) da inclinação
  lateral do osso Chest/Head do clipe no quadro; arfagem = fração da subida/descida do quadril no ciclo (já vem na posição do
  olho). Limites de poucos graus (≈ ±2° rolagem, ±1,5° arfagem) para não enjoar, com opção no inspector para desligar.
- FOV +4…6° em corrida (entra/sai suave) e pequeno afundamento do olho no pouso de pulo/queda (o `Jogador` já detecta o pouso
  em `Jogador.cs:652`).
- Ler o olho no mesmo quadro (hoje vem do LateUpdate anterior): ou o CameraRig da 1ª pessoa passa a ser posicionado depois da
  pose (no fim do LateUpdate do avatar/Carretel), ou se aceita o atraso de 1 quadro — com balanço ligado o atraso aparece como
  tremor, então o certo é posicionar depois da pose.

### 4.3 Corpo virado para a câmera em 1ª pessoa (`Jogo.PassoFixo`, `Jogo.cs:537-548`)
- Em 1ª pessoa fora do empinar: `intent.faceYaw = rig.yaw` andando para frente/diagonal (o corpo e os braços ficam sempre na
  frente da câmera; `MedirOlho` passa a usar a frente da câmera ou do corpo — que agora coincidem).
- Andando de lado/para trás **não há clipe aprovado de passo lateral nem de ré** (só `andar_jogador` e `correr`, para frente).
  Opções para o Eduardo decidir (não decidir sozinho, nem criar clipe no Blender sem ordem — lei "Blender só quando ele mandar"):
  (a) corpo vira até ±60° para o lado do movimento com o tronco compensando (coluna ≤ ~45° dentro da Biomecanica) e para trás
      toca `andar_jogador` de trás para frente; (b) em 1ª pessoa S só anda devagar; (c) fazer clipes de lado/ré no Blender (só
      com ordem). Sem decidir isto, a correção dos braços vale para W/diagonais.

### 4.4 O que NÃO mexer / apagar
- Não mexer na 1ª pessoa de empinar (i01/i02 de 29/11 e T04/T27): o modo corrida tem peso 0 com a pipa na mão.
- Nada de "esconder" braço/corpo; nada de câmera temporária/RenderTexture. Não há código antigo de braços de corrida para apagar.

## 5. Como provar e garantir que não volta (só quando ele mandar aplicar)
- Play na praça da Vila, 1ª pessoa (V), sem pipa: prints retidos em `production/qa/evidence/` de correr (fase mão D à frente,
  mão E à frente), andar, parar, pular, virar para os lados — braços aparecem na corrida, sem cortar no plano próximo.
- **Biomecânica em TODOS os quadros** (lei do CLAUDE.md): rodar a conferência equivalente à `Biomecanica` nos ossos posados
  (cotovelo 0…145, punho ±80/±30, Twist ≤ 36°) e a malha do braço/mão contra a malha do tronco/quadril (vértice dentro = falha),
  com zoom em cotovelos e punhos — usar o `Juntas`/`TorcaoTexto` que o `MaosPipaPrimeiraPessoa` já expõe. Só mostrar se tudo
  passar.
- Medir no Play o ângulo da mão abaixo do centro da tela nas fases do ciclo (antes/depois) para provar que entra no quadro.
- Regressão: assert/log no modo de diagnóstico do `CameraRig` (`AfastamentoAtualFP` já existe; acrescentar peso do modo
  corrida e ângulo da mão) + conferir que empinando a 1ª pessoa fica idêntica às provas do i01 (MD5/prints de 29/11).

## 6. Riscos e o que mais toca
- `MaosPipaPrimeiraPessoa`/`CarretelNaMao`/`CameraRig` são os mesmos do i01/T04 de 29/11 e 26/11 — risco de quebrar a 1ª
  pessoa de empinar; separar pelo peso e conferir as duas.
- Virar o corpo para a câmera (4.3) muda o movimento em 1ª pessoa (strafe/ré) — precisa da decisão dele.
- Balanço de câmera pode enjoar; deixar fraco e com chave no inspector.
- Sombra do avatar e a cabeça escondida não mudam. Outras câmeras 1ª pessoa (Prólogo, `JogoPercurso`) não devem pegar o modo
  corrida (lá o jogador não corre; conferir).
- Custo: IK de 2 braços por quadro só no jogador — desprezível perto do que já roda empinando.
