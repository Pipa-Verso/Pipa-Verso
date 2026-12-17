# t13 — Pipa não mexe com o mouse (12/11/2026)

**Pedido** (vídeo `C:\Users\Usuário\Desktop\Pipa não ta mexendo com o mouse.mp4`): "não tô mais conseguindo mexer a pipa com o mouse,
não tá saindo do lugar". Nos 16 quadros a pipa fica parada no alto, em cima do jogador, enquanto a mão dele vai e volta com o mouse.
Não aparece cursor nem o cartão "Clique para jogar", então o mouse estava travado no jogo. Montagem dos quadros: `fotos/montagem_video.jpg`.

## Causa
Arquivo `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs`, função `MaoDaLinha`, linhas 649–655 do disco de 12/11. Vem do item 5 de 29/10
(piloto automático, `tools/agentes_29-10/item05_pipa_automatico`):

```csharp
float dxMouse = pipa.automatico && !a.pull ? 0f : entrada.mouseLinhaDX;      // sem clique segurado, o movimento do mouse vira 0
...
if (pipa.automatico && !a.pull) maoLinha = Mathf.MoveTowards(maoLinha, 0f, dt * 6f);   // e a mão volta ao centro na hora
```

O `Jogo.PassoFixo` liga o `pipa.automatico` sempre, só não liga durante manobra ou no piloto de teste. Então, desde 29/10, mexer o mouse
sem segurar o clique esquerdo não faz nada. Para piorar, o clique esquerdo é a *puxada*, que faz a pipa mergulhar. Antes de 29/10, o
mouse sozinho levava a mão da linha; o original está em `tools/agentes_29-10/item05_pipa_automatico/antes/Jogo.cs:544`.

Onde mais procurei:
- `Entrada.cs`: o delta do mouse vai para `mouseLinhaDX` empinando. O diff do item 7 de 11/11 (foco da janela) não interfere.
- `Pipa.cs` (`Passo`, `PilotoAutomatico`): os diffs de 11/11 são só da largura da linha.
- `CameraRig.cs`, `EmpinarComoJogador.cs` e os commits de 04 a 10/11 em Pipa, Jogo, Entrada e CameraRig: nenhum deles muda steer ou mouse.

## Correção (patch pontual, 2 trechos exatos em Jogo.cs, `aplicar.py`)
- O mouse volta a levar a mão da linha **sempre**, com ou sem clique, na mesma sensibilidade de antes (`MOUSE_LINHA` 1/90 por px).
- O clique esquerdo continua sendo a puxada, que baixa a pipa e a leva para o lado do cursor. O direito continua dando linha e o Z recolhendo.
- O piloto automático do item 5 continua. Com o mouse parado há mais de 0,15 s (`MOUSE_PARADO`) e sem clique, a mão volta ao centro em
  ~0,3 s. A partir daí o piloto segura a pipa no lado **novo**, onde o mouse a deixou.
- Pipa.cs não foi tocado, então não há conflito com t11 nem com t29.

## Arquivos
- Alterado: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs`. Ganha `MOUSE_PARADO` e `mouseParadoT`, e o bloco do `dxMouse` muda.
- Cópias "antes": `t13_pipa_mouse/antes/Jogo.cs`, `Entrada.cs` e `Pipa.cs`. O `aplicar.sh` copia de novo na hora, como `antes/Jogo_na_hora_HHMM.cs`.
- Para desfazer: `python t13_pipa_mouse/aplicar.py desfazer`. Testado numa cópia: aplicar, desfazer e voltar ao arquivo idêntico (cmp).
- Prova: `tools/ue/rs/t13_prova.cs`. Compilado fora do editor com o Roslyn do Unity contra o Assembly-CSharp e o Unity.InputSystem: 0 erros.

## Comandos (coordenador)
FASE A (sem Play, < 2 min; trava `travas/Jogo.cs`; desfaz sozinho se der error CS no Jogo.cs):
```
bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t13_pipa_mouse/aplicar.sh"
```
FASE B (dentro do Play já aberto com a cidade; não entra nem sai do Play, não mexe no save; ~30 s, ou ~50 s se a pipa não estiver no ar):
```
cd "D:/Pipa Verse/Pipa-Verse/tools"; bash rs.sh t13_prova.cs 60; sleep 55; cat agentes_12-11/t13_pipa_mouse/prova.txt
```
O que a prova faz:
1. Se a pipa não estiver no ar, lança e dá 8 s de linha.
2. Mexe o mouse REAL pelo Input System (delta do `Mouse.current` no passo Dynamic, como o a9_zb faz com o teclado), sem clique:
   4 s parado, 1,5 s para a direita (450 px/s), 3 s parado, 1,5 s para a esquerda, 3 s parado.
3. Mede o lado da pipa (graus em volta da mão e metros no eixo direito da câmera), a mão da linha, o steer e quanto tempo o piloto segura.
4. Tira 3 fotos: `t13_pipa_mouse/fotos/t13_1_antes_do_mouse.png`, `t13_2_depois_mouse_direita.png` e `t13_3_depois_mouse_esquerda.png`.
5. Dá **OK** se a pipa andar mais de 2 m para um lado com o mouse à direita e mais de 2 m para o outro com o mouse à esquerda.

A 1ª linha do `prova.txt` diz se o patch estava carregado. Rodando antes da FASE A, a mesma prova serve de medição ANTES (deve dar ~0 m).

## Status
**BLOQUEADO (fila do Unity)**: tudo pronto para a FASE A e a FASE B, mas não apliquei nem provei, porque o Unity está disputado e a ordem
é não esperar na fila. Ainda não há medição ANTES/DEPOIS no Play nem prints do Play: saem da FASE B.
- APLICADO 19:44 (Jogo.cs MaoDaLinha: mouse leva a mão da linha sem precisar do clique; 0 error CS)
- APLICADO 19:52 (Jogo.cs MaoDaLinha: mouse leva a mão da linha sem precisar do clique; 0 error CS)

## Fase B (22:00) — veredito: PROVA INVÁLIDA
A prova `t13_prova.cs` rodou às 22:02 (`prova.txt`: "FALHOU: a pipa não seguiu o mouse").
- A pipa ficou **Caida** (17,1 m de linha, −2,2 m de altura) nas 5 fases. O jogador estava **dentro do lago** (−112; −253, herança do
  t04 e do t11), às 05:00, com o diálogo do Digo aberto. A foto `fotos/t13_2_depois_mouse_direita.png` mostra a caixa do Digo, o aviso
  "A pipa caiu!" e o minimapa com o ícone de água. Sem pipa no ar, os "0 m para o lado" não medem o patch.
- O que a prova mostrou do patch: **a mão da linha e o steer seguiram o mouse sem clique**. Ficaram em +0,94 com o mouse à direita e
  −0,93 à esquerda, com 43 quadros de delta lido pelo Input System. Antes do patch, sem clique, esse valor era 0. Falta ver a pipa
  mudar de lado.
- Código: o patch continua em Assets (`Jogo.cs`, `mouseParadoT`).
- **Rodada 2:** `tools/ue/rs/t13_prova2.cs` (0 erros):
  - fecha o diálogo e põe 11 h;
  - leva o jogador à praça seca e aberta (385,8; 65,3, onde o t11 achou 22 pipas no ar; NavMesh) e confere o teto e que ele não está
    nadando;
  - lança e dá linha até a pipa estar Voando ≥ 8 m acima da mão (2 tentativas; senão "PROVA INVÁLIDA");
  - só então mexe o mouse;
  - saída `prova2.txt`, fotos `fotos/t13_r2_*.png`.

  Comandos: `rodada2/ORDEM.txt`.

## Fase C (00:00) — veredito: PROVA INVÁLIDA (o lançamento da prova derrubava a pipa)
A prova `t13_prova2.cs` rodou às 00:43 (`prova2.txt`): o jogador estava no chão seco da praça (385,8; 3,2; 65,3), sem nadar, sem teto,
às 11 h, mas a pipa terminou "Caida" nas 2 tentativas (linha 15,9 m, altura −1,3 m).
- **A causa é a prova, não o patch nem o lugar.** A prova dava linha 8 s SEGUIDOS (`SoltarTeste`) logo depois do `Lancar` (pipa a 4 m).
  A linha afrouxa (folga de 1,2 m) e liga o giro de soltar (5 rad/s): a pipa roda e cai.
  - Simulação fora do Unity: `rodada3/sim_lancar.py`, com o porte do `Pipa.Passo` feito pelo t11.
  - Linha seguida desde o lançamento: **caiu em 2,1 s, com 16,6 m de linha e −1,3 m de altura**, o mesmo que se viu no Play.
  - Sem dar linha: fica no ar.
  - Esperando 4 s e dando linha em pulsos (1 s dando / 1,5 s parado): sobe a 24 m com 30 m de linha.
  - Prova cruzada no mesmo Play: a `t29_prova2` lançou a pipa normal sem dar linha, e 4 s depois ela estava Voando
    (`prova2_depois_4_pipa_normal_com_rabiola.png`).
- O patch está ativo (1ª linha: "patch no Jogo.cs: SIM"). Na Fase B a mão da linha já seguia o mouse sem clique (±0,94).
- **Rodada 3:** `tools/ue/rs/t13_prova3.cs` (0 erros), gerado por `rodada3/gerar_prova3.py`:
  - lança como o jogador: espera 4 s e dá linha em pulsos até ≥ 12 m de altura (máx. 35 m de linha);
  - só então mexe o mouse;
  - saída `prova3.txt`, fotos `fotos/t13_r3_*.png`.

  Comandos: `rodada3/prova.sh`.

## Fase D (01:45) — veredito: PASSOU pela medida no mundo (o "FALHOU" da prova3 vem de um eixo errado)
A prova `t13_prova3.cs` rodou às 02:07 (`prova3.txt`). A pipa ficou no ar na 1ª tentativa (Voando, 27,2 m de linha, 19,1 m de altura),
na praça seca, às 11 h, sem diálogo. A prova imprimiu "FALHOU" pelo critério "metros para a direita da câmera" (+0,4 / −0,5 / −1,6 / +2,0).
- **Esse critério é inválido:** a câmera segue a pipa. Em `Jogo.cs:465`, `focus = pipa.position` quando ela voa, e o `rig.Update(...,
  focus)` (linha 471) gira a câmera junto. O eixo "direita da câmera" acompanha a pipa e a medida tende a 0 por construção. Os sinais
  contraditórios provam isso: no último trecho o rumo foi para a esquerda e os "metros" para a direita.
- **Medida no mundo (rumo da linha em volta da mão, "lado °"):**
  - parado, com o piloto segurando: −4,6° (deriva lenta de ~1°/s para o meio da janela do vento, já existia no item 5);
  - **mouse à direita, sem clique: +4,5°** (≈ +1,5 m a 19 m de raio; +9° contra a deriva);
  - parado: −4,7° (a mesma deriva);
  - **mouse à esquerda, sem clique: −26,8°** (≈ −9 m);
  - parado: −3,2°.

  A mão da linha e o steer foram a +0,93 / −0,92 sem clique (antes do patch: 0). **A pipa sai do lugar com o mouse**, que era o pedido
  ("não tô mais conseguindo mexer a pipa com o mouse, não tá saindo do lugar").
- **Conferido por simulação:** `rodada4/sim_mouse.py` é o porte do `Pipa.Passo` + `PilotoAutomatico` da pipa do jogador e do
  `Jogo.MaoDaLinha` com o patch, com a mesma sequência de mouse:
  - a 10 fps (como o editor da Fase D: 3 passos de 1/60 por quadro), +2,4 m à direita e −4,4 m à esquerda, a mesma ordem de grandeza
    e a mesma assimetria do vento (a favor/contra) que o Play;
  - a 60 fps (jogo normal), **+5,2 m e −11,6 m em 1,5 s**.

  Depois que o mouse para, o piloto segura a pipa do lado novo (fica em +2,9 m e −5,6 m). Ela devolve ~40 % para o meio da janela do
  vento, que é o comportamento do piloto do item 5 (aprovado em 29/10). Testei manter o integrador, integrador 4× e centrar a mão na
  hora: nenhum muda isso (≤ 0,3 m). Não mexo no item 5 sem pedido.
- Fotos `fotos/t13_r3_*.png`: a pipa no ar, linha esticada, dica "Segure o clique esquerdo e mova o mouse". Como a câmera segue a
  pipa, as fotos não mostram o deslocamento lateral.
- **Confirmação opcional (rodada 4, só prova, nada em Assets):** `tools/ue/rs/t13_prova4.cs` (0 erros), igual à prova3 mas medindo os
  metros num eixo FIXO do mundo (perpendicular ao vento, tomado antes do mouse). Comando: `rodada4/prova.sh`. Esperado: direita e
  esquerda com sinais opostos e |m| > 2 m.
- **Status: FEITO E VISTO NO PLAY** (pela medida do mundo). Não há correção de código pendente.


## Fase E (08:37) — veredito: PROVADO NO PLAY — 13/11
`t13_prova4.cs` rodou 08:51 (`prova4.txt` = `faseE/t13_pipa_mouse_rodada4.txt`): patch no Jogo.cs SIM; praça seca (385,8; 3,2; 65,3),
11 h, sem diálogo; pipa Voando na 1ª tentativa (linha 23,8 m, altura 19,9 m). Eixo FIXO do mundo (−0,94; 0; 0,34):
- parado: +0,4 m · **mouse direita sem clique: +5,9 m** (lado +23,6°, steer +0,95) · parado: −2,4 m ·
  **mouse esquerda sem clique: −10,4 m** (lado −41,7°, steer −0,95) · parado: +2,7 m. Mouse lido pelo Input System em 55 quadros.
- RESULTADO da prova: direita +3,5 m, esquerda −7,6 m, sinais opostos e |m| > 2 m → OK; bate com a simulação (`rodada4/sim_mouse.py`).
- Fotos conferidas (08:51, normais): `fotos/t13_r4_1_antes_do_mouse.png` (tensão 6,9 N, estátua à esquerda do centro),
  `t13_r4_2_depois_mouse_direita.png` (tensão 20,1 N; a câmera, que segue a pipa, girou para a direita — estátua foi para a borda
  esquerda), `t13_r4_3_depois_mouse_esquerda.png` (tensão 25,9 N; câmera girou para a esquerda — estátua no centro). Pipa no ar e linha
  esticada nas 3. Rodada 5: não precisa.
