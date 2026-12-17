# Item 01 — Skate na rampa: giro de 180° e remada no sentido do skate (lote 02/12/2026)

## Pedido (frase dele)
"a animaçao do skate na pista ali na rampa ta bugada nao ta tendo o giro ai ela rema pra frente mais ta indo pra tras"

## O que vi no material
`videos/animacao_do_skate_na_rampa_bugada/` (folha_1/folha_2, quadros q_0025–q_0029): pista de skate do Centro. O skatista sobe
o quarter pipe, para no alto (q_0027, de frente para o prédio) e desce de costas, sem nenhum giro (q_0029, ainda de frente
para a rampa enquanto desce). Depois, no chão, rema com o corpo virado para um lado e o skate anda para o outro.

## Causa (procurei em `Skate.cs`, `RampaSuperficie.cs`, `Pedalar.cs`)
- `Skate.cs` `AtualizarRampa` (antes linha 949): `if (inverteu) { fakie = !fakie; yaw += Mathf.PI; }`. Ao parar no alto o rumo
  virava, mas o `fakie` também alternava, e por isso o corpo e o shape ficavam exatamente como estavam: o skatista descia de costas.
  A volta do vert (antes linhas 935–936) fazia a mesma coisa, e `EntrarRampa` (antes linha 913) também, quando entrava de ré.
  Esse código veio no commit 403eb2fcb (23/11, T32). Foi escolha do agente daquela vez, não algo aprovado por ele.
- Em `fakie` o corpo fica girado 180° em relação ao rumo (`YawCorpo = yaw + π`). O clipe da remada empurra para a frente
  do corpo, que é o lado contrário ao que o skate anda, e por isso ele "rema pra frente mas tá indo pra trás"
  (`Animar`, `case Anim.Andar`, que entrava em `RemarEntra` sem olhar o fakie).
- A bike (`Pedalar.cs`, `giroVis`) já faz a meia-volta de 180° no alto da rampa. O skate não fazia.

## O que fiz (só em `Skate.cs`, as animações aprovadas não mudaram)
- Meia-volta visível `giroVis`/`MeiaVolta()`, igual à da bike: shape e corpo giram juntos 180° em volta da normal do shape
  em 0,3 s.
- Quando para no alto da rampa: meia-volta, e desce de frente. O `fakie` não alterna mais.
- No vert (passou do lábio): gira 180° no ar, no tempo do voo (`RotVert(-lipT, lipN, giroVis, rH)`), e volta à rampa de frente.
- Quando entra na rampa rolando de ré: meia-volta, e segue de frente.
- Na rampa, as rodas assentam no rumo em que o shape está durante o giro (`Assentar(rP, tVis, ...)`). Assim as rodas ficam
  na malha o tempo todo e nada entra na rampa. Ele só sai da rampa com o giro já completo.
- No chão: se está em fakie (manobra fakie, 180 ou bigspin) e aperta W/Shift, faz primeiro a meia-volta e só depois rema.
  Assim a remada sempre empurra no sentido em que o skate anda.
- `giroVis` volta a zero ao montar, ao descer, no grind, no `SairDoVert` e quando sai pela beirada.
- Combinado registrado em `COMBINADO.md`. A trava `travas/Skate.cs` foi pega e depois solta.

## Arquivos (para o commit)
- Alterado: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs`
- Criados: `tools/pedidos_2026-12-02/01_skate_rampa/RELATORIO.md`, `aplicar_item01.py` (aplicador), `conferir_item01.py`
  (conferência), `antes/Skate_2026-12-02_antes_item01.cs` (cópia de antes), e a seção do item 01 em
  `tools/pedidos_2026-12-02/COMBINADO.md`
- Apagados: nenhum

## Conferência contra regressão
`python -I tools/pedidos_2026-12-02/01_skate_rampa/conferir_item01.py` olha o código. Ela reprova se `AtualizarRampa` ou
`EntrarRampa` voltarem a mexer no `fakie`, se faltar a `MeiaVolta` no alto, no vert ou na entrada de ré, se o shape for
assentado sem o rumo visível, ou se a remada voltar a entrar direto em fakie.
- No arquivo novo: **OK**. Na cópia de antes: **REPROVADO** (9 falhas), ou seja, ela pega o defeito.

## Compilação
O editor (aberto às 16:20 pelo item 16, com a trava dele) compilou todos os scripts com o meu `Skate.cs` já gravado.
O meu arquivo é de 16:10–16:15 e a conferência acima continua OK nele. Trecho do Editor.log
(`%LOCALAPPDATA%/Unity/Editor/Editor.log`, perto da linha 12053):
- `Skate.cs`: **0 `error CS`**. Só aparece `Skate.cs(487,55): warning CS0414 'Skate.tRemada'`, aviso que já vinha antes
  (o campo existe no HEAD). O CS0414 só sai quando a análise do arquivo vai até o fim, então o meu código passou.
- Nessa mesma compilação há 2 erros que **não são do item 01**: `Pipa.cs(570,13)` `SegurarAvoadaNaCidade` e `Pipa.cs(573,62)`
  `PousoNaCidade` (CS0103, da frente da pipa cortada, itens 05/07). Enquanto existirem, o Unity não carrega nenhum script novo.
- Eu não abri outra compilação com a trava porque desde 16:24 existe `tools/.PARAR_MEMORIA` (livre=7,3 GB, commit 87%).
  A regra manda soltar a trava e esperar. Não peguei a trava do Unity em nenhum momento e não deixei nenhuma espera aberta.

## Status
**APLICADO** (código pronto, conferência OK, `Skate.cs` sem erro de compilação). Para o jogo carregar a mudança, o
coordenador precisa que os erros do `Pipa.cs` (itens 05/07) estejam corrigidos e recompilar uma vez quando o `.PARAR_MEMORIA` sair.
O teste em Play fica com ele, como mandam as regras.

## Resumo para o coordenador
- Item 01 APLICADO: só em `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs`.
- Causa: ao parar no alto, ao voltar do vert ou ao entrar de ré, o código alternava o `fakie` junto com o rumo (403eb2fcb, 23/11).
  O skatista descia de costas e, em fakie, a remada empurrava para o lado contrário ao que o skate andava.
- Correção: meia-volta de 180° (shape e corpo juntos, 0,3 s; no vert, no tempo do voo), igual à da bike. Desce de frente.
  Em fakie, W/Shift faz primeiro a meia-volta e depois rema. As animações aprovadas não mudaram.
- Conferência: `01_skate_rampa/conferir_item01.py` dá OK no arquivo novo e REPROVA a cópia de antes (9 falhas).
- Compilação: Skate.cs com 0 erros no Editor.log (compilação das 16:20). Há 2 erros em Pipa.cs:570/573 (itens 05/07),
  que bloqueiam o carregamento dos scripts.
- `.PARAR_MEMORIA` ativo desde 16:24: não peguei a trava do Unity e nenhuma trava ficou presa.
- Para o commit: Skate.cs, 01_skate_rampa/{RELATORIO.md, aplicar_item01.py, conferir_item01.py, antes/...}, COMBINADO.md.
