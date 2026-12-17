# t03 — Ré / arrancada / freio da bike (lista do Eduardo 12/11/2026)

## O que ele pediu
Vídeo `C:\Users\Usuário\Desktop\Ré da bike.mp4` (11,7 s, skatepark):
- 0–6 s: "A arrancada dele da bike está muito devagar, tem que chegar um pouco mais rápido."
- 6–11 s: "E quando eu vou dar a ré para trás, muito devagar, tem que ser mais rápido."
- Texto da lista: "Pra freiar a bike também tá demorando demais."

## Causa (código)
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs` (antes, linhas 51 e 339–340):
- `acelera = 3f` m/s² → W de 0 a 4,5 m/s em 1,5 s; Shift de 0 a 11 m/s em 3,7 s.
- `velRe = 1.5f` m/s → a ré não passava de 1,5 m/s (mais devagar que andar a pé, 2,0 m/s em `ParametrosMovimento.andar`).
- `freia = 6f` m/s² → de 4,5 m/s para em 0,75 s; de 11 m/s em 1,8 s.
- Números fixos no código (não estavam no `AjustesBike`, o arquivo de afinação da bike).

## O que fiz (edição mínima, data-driven)
- `Scripts/Bike/AjustesBike.cs`: seção nova "arrancada / ré / freio" (depois de `taxaInclinar`) com
  `aceleraArrancada = 6` (0→4,5 m/s em 0,75 s), `aceleraAlta = 4,5` (acima da normal, com Shift: 0→11 m/s em 2,2 s),
  `velRe = 3,0` (entre andar 2,0 e trotar 3,4 a pé), `aceleraRe = 6` (0→3 m/s em 0,5 s),
  `freia = 10` (4,5 m/s → 0 em 0,45 s; 11 m/s → 0 em 1,1 s; 0,45 g da gravidade do jogo de 22 m/s²: não capota —
  a QuedaBicicleta só derruba por batida, nunca por desaceleração). Todos ajustáveis pelo `Resources/Bike/ajustes_bike.json` opcional.
- `Scripts/Pedalar.cs`: só as 2 linhas do alvo/taxa de velocidade passam a ler o `aj.*`; W andando de ré agora freia a `aj.freia`
  (antes acelerava a 3 m/s² a partir da ré). Os campos públicos antigos (`acelera`, `freia`, `velRe`) continuam e só as manobras
  (fakie, track stand) os usam — o t31 mexe nelas, não toquei.
- Animação: o pedivela/pedais e o corpo seguem o ângulo θ, que sai da velocidade real da roda (`giro = v/R/RELACAO`, limitado a
  110 rpm); a pose do pedalar/ré é a dos clipes aprovados no Blender — nenhuma junta muda de ângulo. Com aceleração maior o θ
  só anda mais rápido; o pé fica no pedal (medido abaixo).

## Prova no Play
(pendente — FASE B do coordenador)

### Como provar (FASE B, Play já aberto com a cidade carregada)
`cd tools; bash rs.sh t03_prova.cs 60` → roda sozinho ~50 s (não entra/sai do Play, não grava nada, não mexe no save):
escolhe entre o jogador e as BMX livres o ponto com mais rua reta livre, monta, e com TECLAS REAIS (Input System) faz
A = W 3,5 s → S 5 s (arrancada até 4,5 m/s, freio, ré) e B = Shift+W 4,5 s → S 3 s (arrancada até 11 m/s, freio de 11),
cada uma com os números de ANTES (postos por reflexão: 3 m/s², ré 1,5, freio 6) e de DEPOIS (padrões novos); registro quadro a
quadro (v interna, velocidade medida pelo deslocamento, θ do pedivela, pé→pedal) em `log_A_antes.txt` … `log_B_depois.txt`,
10 fotos em `fotos/t03_*.png`, estado em `prova_estado.txt` (`FIM: 4 provas prontas`). Depois:
`python tools/agentes_12-11/t03_re_bike/curvas.py "Arrancada+freio+ré (W):A_antes:A_depois" "Shift + freio de 11 m/s:B_antes:B_depois"`
→ `medidas.txt` (tempos 0→4,5 / 0→11, freio até parar em s e m, ré máx, pé–pedal mín–máx) e `fotos/curvas.png`.

### Esperado pela conta (a prova confirma)
| | antes | depois |
|---|---|---|
| W: 0 → 4,5 m/s | 1,50 s | 0,75 s |
| Shift: 0 → 11 m/s | 3,67 s | 2,19 s |
| freio 4,5 → 0 | 0,75 s (1,7 m) | 0,45 s (1,0 m) |
| freio 11 → 0 | 1,83 s (10,1 m) | 1,10 s (6,1 m) |
| ré máx / 0 → ré máx | 1,5 m/s / 0,25 s | 3,0 m/s / 0,50 s |

## Arquivos
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs` (2 linhas do alvo/taxa; antes em `antes/Pedalar.cs`)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Bike/AjustesBike.cs` (5 campos novos; antes em `antes/AjustesBike.cs`)
- Aplicação: `aplicar.py` (substituições exatas, idempotente, `--desfazer`), `fase_a.sh` (fila → aplicar → compilar → erro meu = desfaz)
- Prova: `tools/ue/rs/t03_prova.cs`, `curvas.py`
- ATENÇÃO t02/t19/t31: as cópias inteiras de Pedalar.cs/AjustesBike.cs nas pastas de vocês NÃO têm a minha mudança — apliquem por
  Edit pontual, nunca copiando o arquivo inteiro por cima.

## Status
**APLICADO 19:44** pelo lote do coordenador (Pedalar.cs + Bike/AjustesBike.cs; compilou com 0 erros — tools/agentes_12-11/lote.log). Meus laços de fila parados. Prova no Play: FASE B do coordenador (`t03_prova.cs` + `curvas.py`).


## Fase B (22:00) — veredito: PROVA INVÁLIDA (avaliado 12/11 23:35)
- `prova_estado.txt`: "montar=True" nas 4 e "FIM: 4 provas prontas", mas os 4 logs têm `v=0,00` e `x,z` parados em (3,96; 67,07)
  do começo ao fim, com W/S/Shift apertados; `peE_cm=17441` (174 m: o Animator lido — AvatarJogador.AnimatorVisivel — não era o do
  corpo na bike). `curvas.py` (rodado 23:10) não achou arrancada/freio/ré: não há curva.
- Fotos (`fotos/t03_A_depois_2.png` e as outras): a fala do Digo "Esse é o Marreco. Não tem caidouro nessa Vila que ele não conheça."
  aberta, câmera no Digo — o alvo (bike) não aparece. Lugar: BMX_Vermelha_oficina, no gatilho da missão do Cap. 1.
- O código (aceleraArrancada 6, aceleraAlta 4,5, velRe 3, aceleraRe 6, freia 10) NÃO foi julgado.
- Rodada 2 (só prova): `tools/ue/rs/t03_prova2.cs` + `rodada2/prova.sh` + `rodada2/ORDEM.txt`: db_modo_livre + fechar_dialogo antes;
  campo do parque (770,75;0,50;38,08 — 80 m livres); fecha fala se abrir; monta com repetição e só mede com pé×pedal ≤ 8 cm (Animator
  humano do jogador); "INVÁLIDA" se v < 1 m/s com W há 1 s; relógio 1/60 (tempo de jogo, 60 pontos/s). Logs `log_A2_*.txt`/
  `log_B2_*.txt`; o prova.sh roda `curvas.py "...:A2_antes:A2_depois" "...:B2_antes:B2_depois"` → `medidas.txt` + `fotos/curvas.png`.
  Compila sem erro (csc do Unity, 23:29). Esperado (conta): W 0→4,5 em 0,75 s (antes 1,50); Shift 0→11 em 2,19 s (antes 3,67);
  freio 4,5→0 em 0,45 s (antes 0,75); 11→0 em 1,10 s (antes 1,83); ré máx 3,0 m/s (antes 1,5).


## Fase C (00:00) — veredito: PROVA INVÁLIDA (erro da minha prova, não da bike) — avaliado 13/11
- `rodada2/prova2_estado.txt`: ponto certo (campo do parque, 80 m livres), diálogo fechado, montou, e parou em
  "PROVA INVÁLIDA: A2_antes montado mas pé×pedal 38,1 cm" — nenhuma curva medida.
- Mesma causa do t02: montado, a bike fica na pose parada (`Pedalar.cs:242`, `pose_parado_bmx`) com um pé no chão; a prova2 exigia os
  dois no pedal antes do W. 38,1 cm = o pé de apoio (igual aos 381 mm do t02). A bike anda (t31, mesma BMX, mesma sessão).
- O código do t03 (arrancada 6, Shift 4,5, ré 3, freio 10) continua SEM julgamento.
- Rodada 3 (só prova): `tools/ue/rs/t03_prova3.cs` — montado = fase Andando + pé mais perto no pedal (≤ 8 cm); com W há 1 s, os dois pés
  ≤ 8 cm. Logs `log_A3_*`/`log_B3_*`, `curvas.py` A3_/B3_. `rodada3/prova.sh` + `rodada3/ORDEM.txt`. Compila (13/11).


## Fase D (01:45) — veredito: PROVA INVÁLIDA (não chegou a medir; mesmo erro de ponto do t02) — avaliado 13/11
- `rodada3/prova3_estado.txt`: montou às 02:10:20 e ficou até 02:11:13 sem passar do portão "montado", até o Play cair (memória).
- O portão "pé mais perto ≤ 8 cm" media do osso do tornozelo ao centro do pedal; com o pé certo no pedal isso dá ~16 cm (o t02 mediu
  159 mm), então nunca passaria. A prova3 está ERRADA e não deve ser rodada de novo.
- Rodada 4: `tools/ue/rs/t03_prova4.cs` — montado = fase Andando; contato pé×pedal NA MALHA só registrado (quem julga o contato é o
  t02); as curvas de arrancada/freio/ré não dependem dele. Logs `log_A4_*`/`log_B4_*`, `rodada4/prova4_estado.txt`, `curvas.py`
  A4_/B4_. `rodada4/prova.sh` + `rodada4/ORDEM.txt`. Compila (13/11). O código do t03 continua sem julgamento.


## Fase E (08:37) — veredito: PROVADO NO PLAY — avaliado 13/11 09:20
`curvas.py` rodado com A4_/B4_ (como o `rodada4/prova.sh` pede). Ele não media nada (medidas.txt vazio, gráfico sem curvas): o log sai
com vírgula decimal e o `float()` falhava; e o "S" de "WLeftShift" era lido como freio. Corrigido no próprio `curvas.py` (linhas 11 e 30).
Resultado (`medidas.txt`, `fotos/curvas.png`), ANTES → DEPOIS, BMX_Vermelha_oficina no campo do parque, relógio 1/60:
- W 0→4,5 m/s: 1,50 s → 0,77 s (esperado 0,75)       - Shift 0→11 m/s: 3,67 s → 2,20 s (esperado 1,8–2,2)
- freio 4,5→0: 0,77 s (1,76 m) → 0,47 s (1,09 m) (esperado 0,45)   - freio 11→0: 1,85 s (10,3 m) → 1,12 s (6,2 m) (esperado 1,10)
- ré máx: −1,50 → −3,00 m/s (esperado 3,0), 0→3 m/s em 0,50 s
Fotos (com textura, ok): `fotos/t03_A4_depois_1..3.png`, `fotos/t03_B4_depois_1..2.png`, `fotos/curvas.png`.
Observação (não é deste tópico): o registro de contato desta prova viu o sapato 5,4/3,6 mm DENTRO do Pedal.002 pedalando (A4_antes,
B4_antes) e 1,9 mm (B4_depois); montado, pé do pedal a 22,2 mm (folga > 8 mm). É a pose aprovada do pedalar — vai para o t02 (rodada5).
