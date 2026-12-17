# T6: mouse bugado no quarto (18/11/2026)

Fala do Eduardo: "estou dentro do jogo mas o mouse, eu clico, ele não fica dentro do jogo… não consigo movimentar a câmera".

## Causa
No vídeo, a narração do começo do Prólogo está na tela ("Procurando outra coisa, você acha uma caixa antiga…").
- O mouse vinha solto do menu. Ninguém o prendia ao entrar no quarto.
- Com uma fala na tela, o `PodeTravarMouse` (`JogoDemo.cs:1187`) recusava o clique (`dialogo.Ativo`).
- O `DemoAntesDoJogo` (`JogoDemo.cs:1231`) zerava também o olhar (`entrada.Neutralizar()`), então a câmera não girava.
- O cartão "Clique para jogar" fica escondido durante a fala. O jogador não tinha como saber o que fazer.

Reproduzi no Play, ANTES da correção (`antes.txt`): na fala, o clique deixou `lockState=None visible=True`. O mouse mexido deu Δyaw 0,0° e a câmera girou 0,0°.

Nada disso veio do commit 94092f285 (guarda-roupa). O foco da janela também não era a causa.

## O que mudou
- `Scripts/JogoPrologo.cs` (Cena1): o mouse é preso ao começar o quarto. Sem foco na janela (build), a `Entrada` já deixa o cartão pedir o clique.
- `Scripts/JogoDemo.cs`:
  - `PodeTravarMouse`: o clique prende também com uma fala na tela. Não prende na pergunta (1/2 são botões) nem no Continuar, que segue sendo da UI.
  - Método novo `FalaDeixaOlhar()`.
  - Na fala, o mouse gira a câmera: na narração e no cartão do alto. Não gira na pergunta, na conversa enquadrada (a câmera fica em quem fala), com a foto ou o carretel na mão, na cena de loja nem em transição.
- Cópias de antes: `tools/pedidos_2026-11-18/t6_mouse_quarto/antes/`.

## Prova (Play do quarto, editor)
- Caminho: menu → Começar, sem gravar e com as cutscenes puladas.
- Entrada simulada pelo mesmo caminho que o jogo lê: o estado do `Mouse`/`Keyboard` do Input System escrito em `InputSystem.onBeforeUpdate` + `InputState.Change` (update Dynamic). O jogo lê `leftButton.wasPressedThisFrame`, `mouse.delta` e as teclas E/Esc/1/2/Enter como se fossem de verdade.
- Cada passo mede `Cursor.lockState`/`visible` e o yaw/pitch da câmera.
- Scripts: `tools/ue/rs/t6_mouse_prova.cs` (`t6_prova_depois/fala/cidade.cs`).
- Fotos e medidas: `production/qa/evidence/pedidos_2026-11-18/t6_mouse_quarto/` (`antes.txt`, `depois.txt`, `fala.txt`, `cidade.txt`, `folha_depois.png`).

| Passo | Resultado |
|---|---|
| Fala da Cena 1 (o caso do vídeo) | mouse preso (Locked/false). O mouse gira a câmera: yaw 32,9°→−27,3°, pitch −34,4°→−25,8°, a câmera girou 52°. Antes: 0° |
| Fala com o mouse solto + clique no Continuar | não prende (o clique é da UI) |
| Fala com o mouse solto + clique fora do cartão | Locked/false. A câmera girou 34° |
| Guarda-roupa: E → pergunta | None/true (os botões ficam clicáveis) |
| Guarda-roupa: 1 → roupas abertas | None/true |
| Guarda-roupa: Esc (Voltar) | Locked/false. A câmera gira 54° |
| Espelho: E → 2 → aparência aberta | None/true |
| Espelho: Esc | Locked/false. A câmera gira 51° |
| Esc | pausa, None/true |
| Esc de novo | pausa fechada |
| Clique depois da pausa | Locked/false. A câmera gira 44° |
| Caderno: E | cartão aberto, None/true |
| Caderno: Enter | Locked/false |
| Apelido: Enter | Locked/false |
| Porta | "abrir a porta" aparece |
| E na porta | a cidade carrega e o Prólogo segue na rua |
| Rua, conversa com o Digo: clique | Locked/false. A câmera fica no Digo, como deve |
| Rua: Esc, Esc, clique | None/true, depois Locked/false |

Compilação: 0 erros.

Save do Eduardo: `jogador.json` tem md5 5e2f9d40… e está intacto.
- O `jogador.json.bak` já estava diferente quando peguei a trava às 10:53. Foi gravado às 10:43, por outra sessão, com `"passo": 1`.
- Devolvi a cópia original dele, das 08:4x.

ProjectSettings: não mexi. Os M que aparecem são de 11 a 16/11.

## O que sobrou
- Não testei na build `PipaVerse.exe`: a b12 foi gerada antes desta correção e mostraria o bug antigo. Conferir na próxima build.
- Com o mouse no editor, a primeira pessoa mostra os braços do avatar quando se olha para baixo. É assim desde 03/11 ("primeira pessoa com braços"). Agora isso também aparece durante a narração, porque dá para olhar em volta.
- O ciano em algumas fotos de teste é o placeholder do editor enquanto compila shader. Some na recaptura (`diag_agora.png`), não é do jogo.
