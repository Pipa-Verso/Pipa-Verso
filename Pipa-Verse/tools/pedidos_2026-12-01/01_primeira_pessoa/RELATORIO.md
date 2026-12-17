# L01 — Item 1 (lote 01/12/2026): braços na 1ª pessoa ao andar/correr — RELATÓRIO DA CORREÇÃO

Pedido do Eduardo (01/12): *"a visão de primeira pessoa tinha que aparecer os braços pelo menos quando corre pra ficar mais
interativo e não um negócio estranho que fica andando no mapa sem física parece."*
Decisão já tomada (REGRAS_CORRECAO): em 1ª pessoa sem pipa o corpo vira junto com a câmera; empinar fica idêntico ao i01/T04;
balanço de câmera fraco, com chave no inspector.
Regra desta fase (lei feedback-so-codigo-sem-medir, 26/11): nada de Play de medição nem prints; correção pela conta, Unity só
para aplicar e compilar.

## O que foi feito (alterando o que já existia; nenhum sistema novo, nenhum MonoBehaviour novo)

1. **Braços da corrida** — `MaosPipaPrimeiraPessoa.cs` ganhou o modo `AplicarCorrida` (mesma classe, mesmo IK `Braco`).
   A pose de partida é a do clipe aprovado tocando (`correr`; `andar_jogador` com peso `pesoMaosAndar`, padrão 0 = andar como
   era). Pela fase do balanço (quanto a mão do clipe está à frente do ombro, entre o mais atrás e o mais à frente vistos no ciclo)
   o alvo da mão vai da posição do clipe (mão atrás: clipe intacto, peso 0) ao canto de baixo da tela no ponto mais à frente
   (`maoCorridaTela`, esquerda espelhada). Ritmo, amplitude e alternância vêm do clipe. Limites da lei pelo mesmo `Braco`:
   cotovelo só na dobradiça do clipe 5…140°, punho do clipe preso ±70/±25 (`LimitarPunho`, também depois da mistura de peso),
   torção repartida nos ForeArmTwist ≤ 36° nos dois braços (`RepartirTorcao`), folga do peito calculada da malha com a mão à frente.
   `Braco` passou a receber o peso e a fração da folga do peito por parâmetro; as 3 chamadas do empinar passam `Peso, 1f`
   (exatamente o comportamento de antes).
   Diagnóstico novo: `FolgaBracoTronco()` (vértices visíveis do tronco × ossos do antebraço/mão menos o raio do braço da malha)
   e `CarretelNaMao.DiagCorrida` (peso, fases, juntas, torção, folga).
2. **Chamada** — `CarretelNaMao.cs` (já no jogador, LateUpdate depois da pose, ordem 21000): fora do ramo da pipa chama
   `AplicarCorrida` com `pesoMaosCorrida`; no ramo da pipa chama `ZerarCorrida()` (o empinar fica idêntico).
3. **Quem liga** — `JogoPipaJogabilidade.cs` (`PrimeiraPessoaSemPipa`): peso 1 com o clipe `correr`, `pesoMaosAndar` andando,
   0 com pipa na mão, fora do jogo/loja, nadando, escada calculada, bike, skate, planador (no ar o clipe vira `pular` → 0).
   Mede a inclinação lateral do tronco no esqueleto (quadril → pescoço, em volta da frente do corpo) para o balanço e avisa o
   pouso depois de 0,2 s no ar.
4. **Corpo vira com a câmera** — `Jogo.cs` (`PassoFixo`, ramo sem pipa): em 1ª pessoa, a pé, `intent.faceYaw = yaw da câmera`.
   Empinando nada muda (ramo `else` intacto). Andando de lado/para trás toca o mesmo clipe de frente (não há clipe lateral/ré
   aprovado; as pernas quase não aparecem em 1ª pessoa — a sombra mostra).
5. **Balanço da câmera** — `CameraRig.cs` (bloco da 1ª pessoa): só sem pipa (`balancoFP && !seguindoPipaFP`); rolagem = 30% da
   inclinação do tronco, máx. ±2°; FOV +5° correndo (12°/s, aplicado como DIFERENÇA sobre o FOV da câmera, tirado na hora fora
   da 1ª pessoa); olho afunda 3 cm no pouso e volta em 0,25 s. Com a pipa no ar rolagem/pouso zeram na hora.
6. **Inspector** — `AjustesPipaJogador.cs`, cabeçalho "Primeira pessoa sem pipa": `maoCorridaTela`, `pesoMaosAndar`,
   `pitchMaosCorrida`, `balancoCamera` (chave liga/desliga), `fracaoRolagem`, `rolagemMax`, `fovCorrida`, `pousoCamera`.

## A conta (fora do Unity) — `conta_bracos_corrida.py`
Esqueleto de repouso lido do texto do `Genies_Jogador.prefab`; olho como o `AvatarJogador.MedirOlho` (Head + 0,075 m cima +
0,11 m frente). Braço 0,206 + antebraço 0,202 = 0,409 m; ombro a 0,144 m para o lado, 0,223 m abaixo e **0,162 m atrás** do olho.
- 1º alvo pensado (0,17; −0,14; 0,30) **não alcançava** (ombro → alvo 0,47–0,52 m > 0,409 m: braço travado reto) — descartado
  pela conta, sem tentativa no Unity.
- Alvo aplicado (0,13; −0,065; 0,15), câmera das mãos limitada a ±15°:

| olhar | ombro → alvo | cotovelo | mão abaixo do centro (meio campo 32,5°) | folga do peito |
|---|---|---|---|---|
| −15° | 0,315 m (alcança) | 79,2° | 23,4° — na tela | +93 mm |
| 0° | 0,350 m | 62,1° | 23,4° — na tela | +115 mm |
| +7° (olhar do vídeo) | 0,365 m | 53,5° | 23,4° — na tela | +122 mm |
| +15° | 0,380 m | 42,9° | 23,4° — na tela | +127 mm |
| +30° | 0,380 m | 42,9° | 38,4° — sai por baixo (de propósito: olhando para cima o braço não sobe atrás da mira) | +127 mm |

Antes: mão do clipe a 45–60° abaixo do horizonte (análise §3) → fora do quadro de 32,5°. Depois: 23,4° no ponto mais à frente.
Cotovelo 43–79° (lei 0…145, código prende 5…140); punho = o do clipe, preso ±70/±25; Twist ≤ 36° por construção.

## Conferência de regressão por código — `conferir_regressao.py`
Lê os .cs e confere: ramo da pipa zera a corrida antes das mãos do empinar; `AplicarCorrida` só fora dele; peso/balanço só
sem pipa na mão; balanço desligado com a pipa no ar; assinatura e as 3 chamadas do empinar iguais às de antes; corrida pelo
mesmo `Braco` com as constantes da lei; corpo com a câmera só em 1ª pessoa a pé e só no ramo sem pipa; números do inspector =
os da conta. Resultado na cópia `novo/`: **PASSA (14/14)**.

## Conferência das cópias (diff antes/ × novo/)
- Fiz 3 edições com `python - <<EOF` (CarretelNaMao.cs e JogoPipaJogabilidade.cs em `novo/`, e conta_bracos_corrida.py), o que
  vai contra a regra "nada de heredoc que edita arquivo". Por isso conferi linha a linha:
  `JogoPipaJogabilidade.cs` = só a chamada `PrimeiraPessoaSemPipa(naMao)` + o método novo (arFP, `livre` sem `grounded`, Pousar
  depois de 0,2 s no ar); `CarretelNaMao.cs` = 8 linhas (pesoMaosCorrida, DiagCorrida, ZerarCorrida, AplicarCorrida);
  `Jogo.cs` = 5 linhas (faceYaw). Os finais de linha batem com os de `antes/` (CRLF: CarretelNaMao, Jogo, CameraRig,
  AjustesPipaJogador; LF: MaosPipaPrimeiraPessoa, JogoPipaJogabilidade). Daqui em diante, só Edit/Write.

## Arquivos alterados (lista exata)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/MaosPipaPrimeiraPessoa.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/CarretelNaMao.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/CameraRig.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoPipaJogabilidade.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/AjustesPipaJogador.cs`
- `tools/pedidos_2026-12-01/01_primeira_pessoa/` (antes/, novo/, conta_bracos_corrida.py, conferir_regressao.py, RELATORIO.md)

## Status: APLICADO E COMPILADO (0 error CS)
- Trava pega às 08:47, mas o `.PARAR_MEMORIA` estava lá desde 08:41: soltei a trava na hora sem usar o Unity. Peguei de novo às
  09:09, quando o arquivo sumiu. `cmp` de Assets contra `antes/` = iguais. Apliquei os 6 .cs às 09:10:04 com `play=False`.
  O Assembly-CSharp.dll foi gerado às 09:10:20 (já com `AplicarCorrida` dentro). **0 `error CS`** no Editor.log depois disso.
  `git status PipaVerse-Unity63/ProjectSettings` limpo. Trava do Unity e as 6 travas de arquivo soltas às 09:46. Segurei a trava
  36 min porque a recompilação/recarga levou mais tempo que o esperado (o editor ficou parado; o coordenador avisou).
- `conferir_regressao.py` nos .cs de Assets: PASSA (14/14). `conta_bracos_corrida.py`: PASSA.
- Sem Play e sem prints, pela regra desta fase (lei feedback-so-codigo-sem-medir, aviso do coordenador de 02/12). O controle de
  qualidade (hook) pediu Play com prints e medição das juntas. Isso fica para o coordenador decidir; a conferência das juntas
  aqui é por construção no código (Braco/LimitarPunho/RepartirTorcao) e pela conta do alcance.
- Pontos em aberto para o Eduardo: (1) andando de lado/para trás em 1ª pessoa toca o clipe de frente (as pernas quase não
  aparecem; a sombra mostra); (2) andar sem braços na tela (`pesoMaosAndar` = 0, ele pediu "pelo menos quando corre"); (3) a
  folga braço × tronco nos quadros intermediários do balanço não foi medida (`DiagCorrida`/`FolgaBracoTronco()` ficam prontos
  para quando houver ordem de Play).
