# t33 — Duração do dia e da noite (12/11/2026)

## Pedido
Eduardo: "O dia tem que durar muito mais que a noite, o dia dura 30 minutos e a noite 5 minutos."

## Definição usada (decidida, conforme o pedido)
- **DIA = 05h00 → 19h00 do jogo (14 h)** — inclui o amanhecer (05h–07h30) e o entardecer (16h30–19h), que são exatamente
  as faixas de transição do visual em `CicloDiaNoite.Agora()`.
- **NOITE = 19h00 → 05h00 (10 h)** — visual 100% noturno (`Agora()` devolve `Noturno()` para h < 5 e h ≥ 19).
- 30 min reais de dia → 1 h do jogo = 128,57 s reais; 5 min reais de noite → 1 h do jogo = 30 s reais. Ciclo inteiro = 35 min.
- A troca de ritmo acontece em 05h/19h, quando o visual está todo noturno (nada salta na tela; só o relógio passa a andar no outro ritmo).

## Causa (antes)
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CicloDiaNoite.cs:25-28,151`:
`MINUTOS_REAIS_POR_DIA = 20` e `FATOR_RELOGIO_NOITE = 3`, com `Hora += 24/(20·60)·dt·Lerp(1, 3, Noite)`.
Medido (simulação da fórmula antiga, passos de 1/60 s): dia 05h→19h = **10,56 min**, noite 19h→05h = **2,78 min**, ciclo 13,34 min.

## O que foi feito
1. `CicloDiaNoite.cs`: as duas constantes foram APAGADAS e trocadas por `AjustesCiclo` (dados):
   `minutosReaisDia = 30`, `minutosReaisNoite = 5`, `horaInicioDia = 5`, `horaFimDia = 19`, sobrescritos por
   `Assets/PipaVerse/Resources/ciclo_dia_noite.json` (mesmo padrão do `ajustes_corte_linha.json`).
   Novos: `CicloDiaNoite.Ajustes`, `EhPeriodoDia(h)`, `SegundosReaisPorHora(h)`. `PassarHora` anda no ritmo do período e,
   se um quadro cruza 05h/19h, o resto do quadro anda no ritmo novo (duração exata).
2. `GTA4/Mundo/ChuvaClima.cs:50`: `SegundosPorHora` (usava a constante apagada) = `CicloDiaNoite.SegundosReaisPorHora(Hora)`.

## O que depende da hora (conferido no código — nada usa tempo real fixo do ciclo)
- Postes, céu, sol/lua, `_PV_Noite` (shader do céu, t32), faróis (`LuzesVeiculo`), `LuzesDistantes`, sons (`SonsCidade`),
  `NoiteCidade` (carros/cães/gatos), `AgendaNpc`, `HorarioAnimais`, `FaunaMata`, `DiretorPopulacao`/`PopCiclo`,
  `PontoCenario`, `ReguladorTransito`, basquete/pelada (dia/noite): todos leem `CicloDiaNoite.Hora`/`Noite`, que continuam
  sendo função da HORA do jogo — a curva hora→visual não mudou; só a velocidade do relógio.
- Janelas acesas (t06): ainda não existe código no disco; quando existir, se ler `Noite`/`Hora`, segue igual.
- Missões diárias: usam a data real UTC−3 (`RegrasDiarias.DiaDe`), independentes do ciclo.
- Relógio do HUD: lê `Hora`, passa de 10 em 10 min do jogo (21 s reais de dia, 5 s de noite).
- `AgendaNpc`: "em casa" à noite 150–450 s reais; a noite visual (Noite > 0,5 ≈ 18h–05h50) agora dura ≈ 9 min, cabe.
- `ChuvaClima`: converte segundos reais ↔ horas pelo ritmo atual (corrigido acima).

## Medição no Play (relógio real)
NÃO FEITA — a trava do Unity não chegou ao t33 entre 11:14 e 15:50 (t14 11:05–11:58 com o editor travado/reiniciado, editor
caiu de novo 12:59 e 14:51, depois a fila justa com 25 tópicos e as sessões o12c/o12d fora da fila). Saí da fila e soltei as
travas de arquivo para não bloquear t32/t27/t06.

## Status: APLICADO, AGUARDA A PROVA NO PLAY ÚNICO DO COORDENADOR (FASE B)
- FASE A (aplicar + compilar, sem Play): laço `t33_vez.sh` na fila (`fila_trava.txt`); na vez ele pega a trava e as travas de
  arquivo, roda `t33_aplicar.py` (edição pontual em blocos sobre o disco atual; aborta se algum bloco não for achado), compila, confere `error CS` (desfaz sozinho se o erro for
  meu), confere ProjectSettings e solta. Registro em `vez.log`. → **APLICADO 20:02** (rodado pelo `lote3.sh` do coordenador, depois do t32; compilou, 0 `error CS` no Editor.log depois da compilação; o t27 falhou antes, não mexeu no arquivo). Conferido no disco: `AjustesCiclo`/`SegundosReaisPorHora`/`EhPeriodoDia` em CicloDiaNoite.cs, ChuvaClima.cs:50 trocada, `Resources/ciclo_dia_noite.json` criado, nenhuma referência às constantes antigas. Antes de aplicar, simulei o patch do t32 + o meu sobre o mesmo arquivo: os 3 blocos batem 1 vez cada.
- FASE B (Play do coordenador, cidade já carregada): `bash rs.sh t33_prova.cs 60` (~4 min). Mede 60 s reais de dia (esperado
  0,467 h = 28 min do jogo), cruzamento 18h45→19h (32,1 s), 30 s depois das 19h (1,0 h), 60 s de noite às 22h (2,0 h),
  cruzamento 04h45→05h (7,5 s) e 30 s de amanhecer (0,233 h); prints `t33_dia_10h`, `t33_entardecer_1845`, `t33_noite_1930`,
  `t33_noite_22h`, `t33_amanhecer_0515` em `tools/historia/cap2/missao/fotos/`; no fim roda o PassarHora real um ciclo inteiro
  (esperado 30,00 min de dia e 5,00 de noite) e devolve a hora. Resultado em `t33_duracao_dia/medicao_play.txt`.
  Não entra/sai do Play, não grava nada, não troca o save. Vale num Play já aberto depois de compilar (não precisa Play novo).

Esperado depois (calculado com a fórmula nova): dia 05h→19h = 30,00 min reais; noite 19h→05h = 5,00 min; ciclo 35,00 min.
Tabela hora do jogo × tempo real (desde 05h00): 07h = 4,3 min · 12h = 15,0 · 16h = 23,6 · 19h = 30,0 · 22h = 31,5 · 00h = 32,5 ·
05h = 35,0.

## Arquivos
- Antes: `antes/CicloDiaNoite_1545.cs` (disco às 15:45, já com a mudança do o12d nas sombras dos postes), `antes/ChuvaClima.cs`
  (`antes/CicloDiaNoite.cs` = 11:08, sem o o12d)
- Prontos para aplicar: `CicloDiaNoite.cs`, `ChuvaClima.cs`, `ciclo_dia_noite.json`, `t33_aplicar.py`, `t33_vez.sh`
- Script de prova: `tools/ue/rs/t33_prova.cs` (resultado em `t33_duracao_dia/medicao_play.txt`, prints em `t33_duracao_dia/fotos/`)

## Fase B (22:00) — veredito: PASSOU
A resposta do rs.sh foi só "ok", mas a medição real está em `t33_duracao_dia/medicao_play.txt` (22:51–22:55, relógio real do Play):
- Dia 10h00: 60,05 s reais → 0,4577 h = 131,2 s/h (esperado 128,57; +2 %, perda de ~1,2 s no quadro do print tirado no início) → dia de 14 h = 30,6 min.
- Amanhecer depois das 05h: 129,9 s/h (+1 %). Cruzou 05h: 0,2319 h em 6,99 s (esperado 6,9).
- Noite depois das 19h: 30,16 s/h (esperado 30). Cruzou 19h: 0,2470 h em 32,17 s (esperado 31,6).
- Noite 22h→00h: o texto diz "−22,01 h / −0,45 min" por erro de conta da PROVA na virada da meia-noite; o valor real é
  22,0642→24,0499 = 1,986 h em 60,06 s = 30,2 s/h (certo).
- Ciclo inteiro com o PassarHora real: dia 05h→19h = 29,98 min, noite 19h→05h = 5,00 min, total 34,99 min.
- Fotos olhadas (`tools/historia/cap2/missao/fotos/t33_dia_10h.png`, `t33_noite_22h.png`, …): rua do Centro, de dia e de noite
  com postes acesos; sem diálogo na tela. Relógio do HUD batendo com a hora.
Nada falta (sem rodada2).
