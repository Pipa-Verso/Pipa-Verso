# t08 — "O cara voando. Normal a pipa, né?" (12/11/2026)

## O que o Eduardo pediu
- Vídeo: `C:\Users\Usuário\Desktop\Npcs voando.mp4`, gravado às 10:40 com a build b7.
- Quadros: `tools/agentes_12-11/videos/npcs_voando/quadros/`, 19 quadros, vi todos. Fala: "O cara voando. Normal a pipa, né?" (é ironia).
- O que aparece: o jogador está de bike no campão da Praça do Vento, com a molecada empinando. No céu, entre as pipas, a umas
  dezenas de metros, tem um homem adulto sem camisa e de calça verde, **na pose sentada** (joelhos dobrados), parado no ar o vídeo inteiro.
- Ele não está preso à pipa nem à linha. Nenhuma linha chega nele e ele não acompanha nenhuma pipa.
- É um **morador sentado na cadeira**, e não um empinador. Missao, EspacoPipas, Rival e CombateLinha não têm culpa.

## Quem é e onde (procurei na evidência das builds de hoje, `production/qa/evidence/build-final-2026-11-12/`)
- `praca3/conferir.txt`, das 10:43 (b7, 3 min depois do vídeo):
  - `Mãe no piquenique 2`: malha a **44,5 m** de altura em (767;46).
  - `Pai no piquenique 2`: malha a **15,0 m** em (769;48).
  - A raiz (motor) dos dois está no chão, a y=0,5.
- Os dois são o casal sentado nas cadeiras do piquenique 2, na Praça do Vento, ao lado do campão das pipas. É exatamente o ponto do vídeo.
- `b8/conferir/conferir.txt`, das 14:00 (b8, já com a 1ª correção de outra sessão, a "marca do quadril" no `PesNoChaoNpc`):
  - O pai **continua subindo**, só que mais devagar: 2,9 → 4,2 → 5,6 m, depois volta a 1,3 m.
  - A mãe aparece a 3,0 m.
  - **Conclusão: o defeito ainda está no jogo.**

## Causa (arquivo:linha)
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs`, no `Ajustar()`, no ramo do **sentado na cadeira** (`suspenso`, linhas 172–179):
- O quadril recebe `+= ajuste` (o congelado) e, no `Elevar()`, `+= elevacao` (a altura da cadeira, ~8,7 cm).
- Essas duas somas não olham o chão. Elas supõem que o Animator reescreveu a pose naquele quadro.
- O caminho em pé se corrige sozinho, porque mede o pé contra o chão a cada quadro. O sentado não mede nada.
- Num quadro em que o Animator não reescreve o quadril, a soma entra de novo. Isso acontece com a animação por distância do
  `LodPersonagens` (Animator a cada 2–4 quadros, culling) e com quem mexe no osso depois.
- Assim o corpo sobe ~9 cm a cada quadro perdido, sem limite: foram 44 m na b7.
- A marca do quadril (`quadrilDeixado`, linhas 140–150) deixou a subida mais lenta, mas não acabou com ela, como mostra a b8.

## O que fiz (edição mínima, só no `PesNoChaoNpc.cs`; o arquivo de antes está em `antes/`)
- Fiz um método novo, `LimitarSentado()`, chamado logo depois do `Elevar()`, só no ramo do sentado.
  - Ele mede a sola mais baixa contra o chão de verdade. Usa o mesmo `Folga`, com cache e o raio que ignora banco/mesa (t16).
  - Se a sola estiver mais que `elevacao + SENTADO_FOLGA_MAX (0,05 m)` acima do chão, o corpo desce até esse limite.
- Num quadro normal nada muda. O congelado pôs o pé da pose sentada no chão, então a sola fica exatamente na altura da elevação da
  cadeira, e as medidas da cadeira (t16, item 4 de 11/11) continuam iguais.
- Num quadro perdido, a soma extra é desfeita no mesmo quadro. **O sentado não sai mais de perto da cadeira**: no pior caso fica
  5 cm acima do assento, nunca no céu.
- Para a prova, o código conta as correções em `PesNoChaoNpc.SentadosCorrigidos` e `CorrecaoSentado`.
- A pipa nunca puxa o corpo de ninguém. Procurei em `Pipa.cs`, `EmpinarComoJogador.cs`, `Rival.cs`, `CombateLinha.cs`, `Missao.cs`
  e `PipaRealista.cs` e nenhum aplica força nem posição no empinador a partir da pipa ou da linha. O vídeo não tinha relação com a pipa.

Edição preparada em `patch_pes.py`: ele relê o arquivo do disco, só insere e é idempotente. Quem aplica é o `fase_a.sh`, na vez da fila.

## Prova (FASE B): `bash rs.sh t08_prova.cs 60`, dentro do Play com a cidade carregada
- Roda ~3 min numa corrotina.
- Põe 15h e leva o jogador ao campão, de frente para o piquenique 2 (como no vídeo), e tira foto.
- Depois fica 60 s de costas, que é a situação em que a b8 subia, amostrando a cada 0,5 s a altura do quadril de todos os moradores.
- Volta, fotografa o céu em cima do piquenique e o piquenique de perto.
- Censo da cidade: quem passa de 1,9 m acima da base, os sentados, a sola, a elevação e quanto o `LimitarSentado` desceu.
- Resultado em `tools/agentes_12-11/t08_npcs_voando/prova_resultado.txt` (termina com `FIM`, mais a linha `OK`/`FALHA`).
- Fotos em `tools/agentes_12-11/t08_npcs_voando/fotos/t08_*.png`.
- Não entra nem sai do Play, não grava nada e não mexe no save. Teleporta o jogador, então rode só na vez do t08.
- Também serve como "antes": rodando sem a correção, a 1ª linha diz `LimitarSentado compilada: False`.

## Status
APLICADO → ver a linha "APLICADO" abaixo. **AGUARDA A PROVA NO PLAY DO COORDENADOR.**

## Arquivos
- Alterado: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs`
- Antes: `tools/agentes_12-11/t08_npcs_voando/antes/PesNoChaoNpc.cs` (16:40) e `antes/PesNoChaoNpc_na_hora.cs` (no momento de aplicar)
- Scripts: `tools/agentes_12-11/t08_npcs_voando/patch_pes.py`, `fase_a.sh`, `tools/ue/rs/t08_prova.cs`

APLICADO 19:44. O meu laço (`fase_a.sh`) morreu antes da minha vez, com exit 255 e o log parado em "esperando a vez".
A edição já está no disco: `LimitarSentado` aparece nas linhas 178/210 do `PesNoChaoNpc.cs`, gravado às 19:44.
Quem gravou foi outra mão, provavelmente o coordenador com o `patch_pes.py`.
- Compilação: o editor reabriu às 20:36 e recompilou os scripts. O `Editor.log` diz `Tundra build success`, com **0 `error CS`** (conferido às 21:38).
- Tirei o t08 da `fila_trava.txt`, porque não falta aplicar nada.
- Falta só a prova da Fase B: `t08_prova.cs`.

## Fase B (22:00) — veredito: PASSOU (avaliado 12/11 ~23:30)
- Prova: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t08_npcs_voando/prova_resultado.txt`. Censos às 22:30–22:32: 175 amostras, incluindo 60 s de costas, que é a situação em que a b8 subia.
  - Maior altura de corpo acima da base: **1,70 m** (cabeça de um adulto em pé).
  - Quadros com alguém acima de 1,9 m: **0**.
  - O `LimitarSentado` agiu 257 vezes.
  - Os sentados do piquenique 2 e 3 ficaram com o quadril entre 0,46 e 0,57 m da base o tempo todo. Na b7 eram 15 m e 44,5 m.
- Fotos:
  - `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t08_npcs_voando/fotos/t08_ceu_acima_piquenique.png`: o céu em cima do piquenique só tem pipas e linhas, nenhuma pessoa.
  - `t08_piquenique2_inicio.png`: as famílias aparecem no chão, à esquerda.
  - O cartão "Clique para jogar" cobre o centro das fotos, mas não esconde o céu.
- Observação, fora do pedido: a sola dos sentados fica de 0,11 a 0,19 m do chão (osso do pé).
  - É a medida da cadeira do t16/11-11 (sola na altura da elevação da cadeira), e não um corpo voando.
  - Se o Eduardo apontar pé no ar com o morador sentado na cadeira, o lugar de corrigir é esse.
- O diálogo aberto e a missão não mexem no PesNoChaoNpc, então o resultado vale.
- Rodada 2: não precisa.
