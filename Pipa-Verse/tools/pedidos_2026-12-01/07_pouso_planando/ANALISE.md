# Item 7: pouso do planador entorta as pernas (só leitura)

## O pedido
> "C:\Users\Usuário\Desktop\Pouso planando ta bugando as pernas.mp4" Cara olha pra essa merda, olha o que ta acontecendo com as
> pernas do jogador quando ele ta planando e chega ao chão, completamente bugado, ta distorcendo as pernas, tem que arrumar essa porra.

## O que aparece no vídeo (10 s, 1920×1080)
Quadros nesta pasta:
- `quadros/q_*.jpg`: 2 por segundo. Folha de contato: `folha_2fps.jpg`.
- `quadros/p_*.jpg`: 15 por segundo, de 5,6 a 7,6 s, recortados em volta do jogador. Folha: `folha_pouso.jpg`.
- `quadros/r_*.jpg`: 30 por segundo, de 6,45 a 7,05 s. Zoom: `zoom30_a.jpg` e `zoom30_b.jpg`.

| tempo | quadro | o que se vê |
|---|---|---|
| 0–2,5 s | q_0001–q_0006 | corre pela pracinha de terra, que fica num patamar **mais alto** que a rua, e pula lá de cima |
| 3,0–6,5 s | q_0007–q_0013 | plana sobre a rua com a pipa, pernas penduradas e retas (normal) |
| 6,55 s | r_0004 | a pipa some (`Planador.Fim`). Os braços ainda estão na pose do planar e as pernas estão retas |
| 6,58–6,62 s | r_0005–r_0006 | os braços descem e as pernas continuam retas, em pé (está certo) |
| 6,65 s | r_0007 | uma perna começa a dobrar para trás |
| 6,68 s | r_0008 | os dois joelhos dobram ao máximo e os pés vão para trás e para cima |
| **6,72–6,75 s** | **r_0009–r_0010** | **as duas pernas dobradas para cima, por trás do corpo. As solas dos tênis ficam na altura da cabeça, acima da mochila.** O joelho fecha cerca de 180°, a coxa vai para trás além do possível e as pernas atravessam o tronco |
| 6,78 s | r_0011 | os pés ainda estão na altura dos ombros, ao lado da mochila |
| 6,82–6,88 s | r_0012–r_0014 | as pernas vão descendo, agachado e com os joelhos abertos |
| 6,92 s em diante | r_0015 em diante | volta a correr normal |

O defeito dura cerca de 0,2 s. Começa uns 0,13 s depois de a pipa sumir e some sozinho por volta de 6,9 s.

## Causa (achada no código)
Leitura feita em `PipaVerse-Unity63/Assets/PipaVerse/Scripts`: `Planador.cs`, `Jogador.cs`, `PoseCalculadaGenies.cs`,
`PesNoChao.cs`, `LimiteTornozeloJogador.cs`, `Pegada.cs` (IK.DoisOssos), `JogoDemo.cs`, `GTA4/Corpo/CorpoAtivo*.cs` e `Rolamento`.
Também li o git log de `PesNoChao.cs` e de `Planador.cs`.

### A sequência no pouso
1. `Planador.cs:146-154`: ao tocar o chão, `Fim()` chama `j.FimPoseCena()` e devolve o controle ao Jogador
   (`congelado = false`, `poseFixa = null`).
2. `Jogador.cs:687`: a pose do planar sai em 0,15 s (`PosePeso` vai de 1 a 0). Nesse trecho as pernas estão certas (r_0004–r_0006).
3. Quando `PosePeso` chega a 0, `jogador.PoseAtiva` fica falso. O IK de pés do avatar Genies, `PesNoChao`, só espera essa condição
   para religar: `JogoDemo.cs:1131`, `pes.ativo = () => jogador.grounded && !jogador.Escalando && !jogador.PoseAtiva`.
   O peso do IK sobe de 0 a 1 em 0,2 s (`PesNoChao.cs`, `peso = MoveTowards(..., dt*5)`). **Isso bate exatamente com 6,68–6,88 s,
   a janela do defeito.**
4. **O defeito: `PesNoChao` religa com a memória de ANTES do voo.** Quando o IK desliga (`peso <= 0`), ele zera só `offQuadril` e
   `baseAnt` (`PesNoChao.cs`, `LateUpdateIK`: `if (peso <= 0f) { offQuadril = 0f; baseAnt = float.NaN; return; }`). Ficam guardados:
   - `chaoE` / `chaoD` com `temChaoE` / `temChaoD = true`: a altura do chão do último quadro em que o IK valeu, ou seja, o patamar
     de onde ele pulou, metros acima da rua;
   - `antE` / `antD`: a posição do pé daquele quadro, dezenas de metros para trás;
   - `normalE` / `normalD`, `apoioE` / `apoioD`.

   Ao religar, `AcharChao` não usa direto o chão novo, porque `tem` já é verdadeiro. Ele **suaviza** do valor antigo para o novo:
   `chao = Lerp(chao, y, 1 - exp(-18·dt))`, cerca de 26 % por quadro. Com 3 a 4 m de diferença, o "chão" dos pés fica 1 a 3 m
   **acima** dos pés durante uns 10 a 15 quadros.
5. A conta do IK com esse chão errado:
   - `pisoE = chaoE + tornozeloE` fica muito acima do pé.
   - `alvoE = Lerp(Max(aE.y + desloc, pisoE), pisoE, apoioE)` dá o próprio `pisoE`, porque a regra é "nunca abaixo do piso",
     apoiado ou em balanço. O `antE` velho também dá `apoio = 0` no primeiro quadro.
   - `Perna(...)` faz `alvo.y = Lerp(pé, alvoY, peso)` e chama `IK.DoisOssos(coxa, joelho, pé, alvo, dica)`. O pé vira um alvo
     **acima do quadril**.
   - `IK.DoisOssos` (`Pegada.cs:165-186`) aceita qualquer alvo: limita só a distância a `|coxa − canela| + 1e-4`. O joelho então
     fecha cerca de 180° e a perna inteira aponta para o alvo, que está acima. Por isso as solas aparecem na altura da cabeça.
   - À medida que `chao` converge para a rua, as pernas descem (r_0011–r_0014). Esse é o "agachado" de 6,8 s.
6. Nenhum limite pega isso. `LimiteTornozeloJogador` (ordem 20100) só limita tornozelo, extensão e rotação do quadril e pé fora do
   plano. **Não tem limite de flexão do joelho (0…140°) nem de flexão do quadril.** Além disso, o IK não confere se o alvo do pé é
   alcançável sem passar do quadril.

### Por que aparece justamente no planador
O planador quase sempre começa num lugar alto (salto duplo de cima de laje ou queda acima de 4 m, `Planador.cs:38`) e pousa bem mais
embaixo. A diferença entre o chão guardado e o chão real é de metros. Antes de 03/11 havia a animação de guardar a pipa entre o voo e
o chão. Desde 03/11 ("bateu no chão, sai correndo", `Planador.cs:148`) o IK religa uns 0,15 s depois de tocar o chão, ainda com o chão
velho. O mesmo defeito, menor, deve acontecer em qualquer volta do IK depois de ficar desligado mudando de altura: queda normal de um
muro, fim de escalada, fim de pose de cena num nível diferente.

### O que NÃO é a causa (conferido)
- **Pose do planar misturada com a locomoção** (`PoseCalculadaGenies.AplicarPeso`): nos 0,15 s da mistura as pernas estão certas
  (r_0004–r_0006). O defeito começa quando a mistura termina.
- **Rolamento no pouso** (`Jogador.cs:656`): não dispara. Durante o planar, `PassoFixo` congelado zera `verticalSpeed` e força
  `grounded = true` (`Jogador.cs:555-562`).
- **CorpoAtivo e queda alta**: não entram enquanto `plan.Ativo` está ligado (`CorpoAtivo.Quedas.cs:506`), e depois disso
  `NoChaoAgora()` é verdadeiro.
- **Animação `pular`**: não toca. `grounded` fica verdadeiro o tempo todo.

## O que corrigir (só alterar o que já existe, sem sistema novo)
Tudo em **`PesNoChao.cs`**, que serve ao jogador e aos NPCs que o usam:

1. **Ao desligar, esquecer a memória.** No ramo `if (peso <= 0f) { ... return; }` do `LateUpdateIK`, marcar
   `temChaoE = temChaoD = false`, `apoioE = apoioD = 1f`, `minRelE = minRelD = NaN`, `tRel = 0` e um indicador para religar limpo.
   No primeiro quadro com `peso > 0`, fazer `antE = peE.position; antD = peD.position;` antes do `ApoioPorVelocidade`.
   Com `tem = false`, o `AcharChao` já usa o chão real na hora: `chao = tem ? ... : y`. Isso reaproveita o caminho que já existe.
2. **Trava de segurança no chão do pé**, pela mesma faixa que `PisoEm` já usa: depois de suavizar, prender `chaoE` / `chaoD` em
   `[baseY − desceMax − 0,03 ; baseY + sobeMax + 0,03]`. `PisoEm` já descarta acertos fora dessa faixa, então um chão fora dela só
   pode ser memória velha.
3. **Biomecânica (LEI do CLAUDE.md, joelho só para trás 0…140°)**: no `Perna(...)`, limitar o alvo do pé a uma altura em que a perna
   alcança com o joelho a no máximo 140°. A distância mínima entre coxa e pé é `sqrt(la² + lb² − 2·la·lb·cos 40°)`, e o pé nunca vai
   acima de `coxa.y − essa distância`. Hoje `IK.DoisOssos` aceita fechar até cerca de 180°.
   - **Não** mexer em `IK.DoisOssos`. Ele é compartilhado por mãos, bike e Pegada, e lá o limite seria outro. O limite fica no
     `Perna` do PesNoChao.
   - Se decidirem pôr também a flexão do joelho e do quadril no `LimiteTornozeloJogador`, que já mede quadril e pé, tem de ser a mesma
     medida da classe `Biomecanica`. Isso é opcional: com os itens 1 e 2 o caso do vídeo some. O item 3 é a garantia da lei.

Nada muda em `Planador.cs`. O pouso direto continua como ele aprovou em 03/11.

## Como provar e garantir que nunca volta
- **Teste de unidade/integração**, quando liberado:
  - montar o `PesNoChao` com chão alto e IK ativo, desligar o IK (`ativo = false`), mover a raiz 4 m para baixo e religar;
  - medir em todo quadro o joelho (canela × coxa ≤ 140°), o pé sempre abaixo do quadril e `chaoE − baseY` sempre dentro da faixa;
  - o teste falha no código de hoje e passa com a correção.
- **Play, só com ordem do Eduardo**: pular de uma laje alta, planar e pousar na rua, uma vez com W, uma com S e uma sem tecla.
  Gravar 30 qps e conferir quadro a quadro de 0 a 0,4 s depois de a pipa sumir: joelhos, tornozelos, pés sem entrar no corpo.
  Fazer o mesmo numa queda simples de um muro de 2 m sem planar, que usa o mesmo caminho do IK.
- **Contra regressão**: o teste fica na suíte. O registro de depuração do `PesNoChao` ganha um contador de "chão fora da faixa"
  (trava do item 2 agindo), que tem de ficar em 0 depois do item 1.

## Riscos e o que mais o conserto toca
- `PesNoChao` também roda nos NPCs que o usam e no avatar-motor (`JogoDemo.cs:981`). Esquecer a memória ao desligar é neutro para
  quem nunca desliga. Para quem senta ou levanta, o pé apoia já no chão real, que é o correto. Mesmo assim, conferir sentar/levantar
  e a escada (`Escadas`) depois.
- O IK relativo do `andar_jogador` (`relQ`, rodadas t17) usa `chao` suavizado e `minRel`. Zerar `minRel` ao desligar faz ele
  reaprender, como no início do Play. Conferir que o pé não afunda 2–3 cm no primeiro passo depois do pouso.
- A trava do item 3 só age quando o alvo passa do limite. Andar, correr e escada não chegam a 140° de joelho, então ficam iguais.
