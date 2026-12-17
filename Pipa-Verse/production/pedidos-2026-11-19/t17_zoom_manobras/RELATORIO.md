# T17: zoom da câmera nas manobras de skate (19/11/2026). FEITO e medido no Play

**Pedido:** "ele dá zoom no cara... Não precisa mudar a câmera, mantém a câmera, ele só pula e faz a manobra."

## Causa
O problema não veio da otimização. É um recurso de 19/10, quando o Eduardo pediu "a câmera nas manobras precisa mudar o foco automaticamente pra aparecer o avatar de corpo inteiro no skate". O código está no commit ec0e29d3b.

Funcionava assim:
- A cada quadro em manobra, `Jogo.cs` chamava `rig.Enquadrar(skate.BaixoManobra, skate.CimaManobra)`.
- Em 0,35 s, a `CameraRig` tirava o pivô do ombro e o levava ao meio do corpo + skate, baixava a câmera e virava a mira para o centro.
- Na volta, fazia o mesmo ao contrário.

O FOV nunca mudava. A bike não tem nada parecido: conferi Pedalar, Bicicleta, JogoBike e CameraVeiculoGTA.

## O que mudou
Edições pontuais, feitas com `tools/.trava_codigo` depois de reler os arquivos do disco:
- `Assets/PipaVerse/Scripts/Jogo.cs`: apagada a linha do `rig.Enquadrar(...)`.
- `Assets/PipaVerse/Scripts/CameraRig.cs`: apagados os campos `enq*`, `pesoEnq` e `ENQ_*`, o método `Enquadrar()`, o peso no `Update`, o bloco `if (pe > 0f)` e o `Slerp` da mira. No lugar ficou um comentário de 19/11 explicando por quê.
- `Assets/PipaVerse/Scripts/Skate.cs`: apagados `BaixoManobra` e `CimaManobra`. O `EmManobra` fica, só com o comentário novo. As mudanças do T19 e do T20 nesse arquivo foram preservadas.

A compilação terminou com 0 erros. Cópias de antes: `tools/pedidos_2026-11-19/t17_zoom_manobras/antes/`.

## Prova no Play
O teste rodou na cidade por setores, de skate. O roteiro foi: remar, ollie, remar, kickflip, remar, pop shove-it. Script: `tools/pedidos_2026-11-19/t17_zoom_manobras/t17_prova.cs`. Os dados quadro a quadro estão em `quadros_antes.csv` e `quadros_depois.csv`; os resumos, em `prova_antes.txt` e `prova_depois.txt`.

| medida | ANTES, em manobra | DEPOIS, no chão e em manobra |
|---|---|---|
| distância da câmera à cabeça | 5,474–5,527 m | 5,527 m fixa |
| altura da câmera sobre os pés | caía de 2,055 para 1,32 m | 2,055 m fixa |
| mira (desvio em relação à cabeça) | 2,0–9,7° | 9,7° fixa |
| FOV | 65° | 65° |
| peso do enquadramento | ia até 1,00 | 0 |
| maior salto entre 2 quadros | 276 mm na altura da câmera e 6,05° na mira | 0 mm e 0° |

**Resultado:** depois da correção, a câmera é a mesma no chão, no ollie, no kickflip e no shove-it. Não há salto nem ao entrar nem ao sair da manobra.

**Fotos:** ficam em `production/qa/evidence/pedidos_2026-11-19/t17/`. São cinco fases em cada versão (`t17_antes_*` e `t17_depois_*`): rolando, ollie no ar, kickflip no ar, shove-it no ar e depois de pousar. Nas fotos de antes, a câmera desce e se recentraliza no kickflip; nas de depois, o enquadramento é igual ao de quando ele está rolando.

**Save do Eduardo:** devolvido sem alteração. `cmp` deu igual e o md5 é 5e2f9d401ff689a8586e90df1911060b. As travas foram soltas.

## O que sobrou
Nada deste pedido. Como a prova roda sobre o save real, que está no Cap. 1, a fala da missão do cachorro aparecia por cima do jogador. Por isso a prova fecha esse diálogo durante o teste; isso não mexe no jogo.
