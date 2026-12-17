# t31 — Manobras de bike 2 (lista do Eduardo 12/11/2026)

## O que ele pediu
Texto: "Todas as manobras tem que dar pra fazer com o personagem andando, e dá pra controlar pra qual lado vai, tem que dar pra
guiar mesmo fazendo a manobra. Ela não pode ser como se fosse uma cena e daí corta o controle do jogador."
Vídeo `C:\Users\Usuário\Desktop\Manobras bike 2.mp4` (45,9 s): "Quando eu vou fazer uma manobra, ele faz aquilo ali e daí... está
apertando para ir para frente, ele faz tudo um negócio para depois começar a ir para frente; tem que ser na mesma hora, mudou a rota,
ele já sai para frente na hora... fiz, ele caiu no chão, ele já muda a rota para acelerar para frente... estou apertando para ir para
frente e não para trás, está muito demorado; quando eu clico para fazer a manobra, aí ele joga as mãozinhas para lá, tem que arrumar
isso também, está errado."

## O que se vê nos quadros (2/s, `tools/agentes_12-11/videos/manobras_bike_2/quadros`)
- q_0006 (2,5 s), q_0054 (26,5 s), q_0071 (35,0 s): BMX de lado no ar = **Bunny Hop 180** (o clipe gira a bike 180°).
- q_0007–q_0022 e q_0055–q_0059: depois do 180 ele segue **de ré** (o 180 "aterrissa em fakie") e só bem depois anda para a frente.
- q_0021, q_0055–q_0059, q_0087–q_0088: um braço aberto para o lado, longe da manopla ("joga as mãozinhas para lá").
- Zoom dos quadros: `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\2b315d0d-c6a7-4716-b971-0ecd21fe97d9\scratchpad\zoom1.jpg / zoom2.jpg / zoom3.jpg`.

## Causas (código, `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs`, linhas do arquivo ANTES = `antes/Pedalar.cs`)
1. **Controle cortado na manobra**: `Manobra()` linha 545 — manobra de uma vez fazia `fr = 0f; ld = 0f;` → A/D não valiam do
   começo ao fim do clipe (era uma "cena").
2. **Manobras que paravam a bike**: linha 346 — `track_stand` e `endo` freavam `MoveTowards(v, 0, freia·dt)` até 0 m/s.
3. **Demora para ir para a frente depois do 180**: `TerminarManobra()` linha 556 — virou 180° → `v = -v` (segue de ré na mesma
   velocidade); com W apertado a volta para a frente era a arrancada normal `acelera = 3 m/s²` (linha 340/342): de −4,5 m/s até
   +4,5 m/s ≈ 3 s, sendo ~1,5 s ainda de ré ("faz tudo um negócio para depois começar a ir para frente").
4. **Mãos fora das manoplas ao acionar**: na manobra o guidão ficava parado no ângulo da curva da entrada (o `AplicarGuidao` não roda
   no ramo da manobra e as mãos do clipe são do guidão reto); `AjustarDepoisDaPose` (linha 174) também desligava as mãos na manobra.
   (Hipótese extra em prova: o `Avatares/SemPenetracao` do avatar abre o braço no ombro quando acha a mão "dentro" do perfil do
   corpo — a prova roda o hop_180 também com ele desligado para comparar.)

## O que fiz (edição mínima no Pedalar.cs; cópia preparada `t31_manobras_bike2/Pedalar.cs`)
- Manobra de uma vez: não pedala (segue na velocidade da entrada) mas **vira** com A/D (`ld *= aj.giroNoAr`, igual ao pulo do t02).
  Laço continua virando pela metade (já era assim).
- `track_stand` perde velocidade devagar como os outros laços; `endo` segue na velocidade da entrada — nenhuma manobra para a bike.
  (O `fakie` continua sendo andar de ré — é a definição da manobra.)
- Saída de manobra andando de ré (180, half cab, fakie) + W: volta para a frente a `REVERTE_MANOBRA = 25 m/s²` até a velocidade
  que tinha (`retomaV`): ~0,18 s de ré e ~0,36 s até a velocidade da entrada (era ~3 s).
- Entrada do clipe: o guidão volta a reto junto com a mistura de entrada (6 quadros) e as mãos acompanham as manoplas (`GuidaoBike`,
  mesmo IK de 2 ossos aprovado de 03/11, ≤ 20°). Nenhuma pose nova; biomecânica = a dos clipes aprovados.
- Skate: sistema diferente (`Skate.cs`, física do Skater XL; manobras são pulos com a física do ollie, sem corte de controle no chão;
  no ar os trucks não viram, como no skate de verdade) — não mexi.
- Não desfiz t02 (inclinação no pulo/empinar, ainda não aplicada por ele: são outras linhas), t03, t19, t28.

## Prova
Script `tools/ue/rs/t31_prova.cs` (roda dentro do Play com a cidade carregada): acha uma reta, monta com E de verdade, e para as
22 manobras + hop_180 sem SemPenetracao: W de verdade, J de verdade (vaga J), D e depois A durante a manobra, W depois.
Resumo em `tools/agentes_12-11/t31_manobras_bike2/prova/resumo.txt` (ler: rs.sh com ARG "ler"); fotos e logs quadro a quadro na
mesma pasta. Uso: `sed "s#@ARG@##g" ue/rs/t31_prova.cs > ue/rs/t31_prova_r.cs; bash rs.sh t31_prova_r.cs 60` e depois
`sed "s#@ARG@#ler#g" ...` (~3,5 min de jogo).

## APLICADO 19:55 (lote3 do coordenador)
`patch.py` (7 trechos pontuais, relendo o disco, falha se algum trecho não bater) aplicado em
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs` às 19:55:52 — "aplicado 7 trechos", compilou, rc=0 (agentes_12-11/lote.log).
Conferido às 21:40: o arquivo do disco = minha versão + só as mudanças do t02 (pulo/empinar), t03 (arrancada/ré/freio) e t19
(parede); nada deles foi desfeito. Cópia de antes: `antes/Pedalar.cs`.
Obs.: com a arrancada nova do t03, "W andando de ré" já freia a aj.freia; o meu REVERTE_MANOBRA (25 m/s², só na saída de manobra
de ré) roda por cima e devolve a velocidade da entrada.

## Prova (Play único do coordenador)
`bash rs.sh t31_prova_todas.cs 60` → ~3,5 min → `bash rs.sh t31_prova_ler.cs 60` até "FIM".

## Status
CÓDIGO APLICADO E COMPILADO; prova no Play ainda NÃO rodada (aguarda o Play único do coordenador). Sem números do Play ainda.


## Fase B (22:00) — veredito: PASSOU em controle/velocidade/saída para a frente; PROVA INVÁLIDA nas mãos (avaliado 12/11 23:35)
Prova 22:36 (`prova/resumo.txt`, 23 voltas, BMX_Vermelha_bicicletario_laje_2, campo do parque; fotos sem diálogo, bike no ar):
- Guiar na manobra: as 23 começaram (OK) e viraram 23,6°–35,0° DURANTE a manobra com D/A → o controle não é cortado. PASSOU.
- Não parar: as de uma vez saem a 4,50 m/s (= entrada); as de laço têm mínima 2,63–2,66 e saem a 3,06–3,25 m/s. PASSOU.
- "vSaida negativa" (hop_180 −2,56, half_cab −2,54, hop_180#semPen −2,65): é o 1º quadro depois do giro de 180° (a bike aterrissa de
  costas); com W vira para a frente em 0,17–0,20 s e chega a 90 % em 0,28–0,36 s (`prova/log_hop_180.txt`: v −2,56 → −0,06 → 2,44 →
  4,50 em 3 quadros; recuo de ~4 cm). Antes eram ~3 s. PASSOU. fakie sai a 0,01 (ré por definição) e volta em 0,39 s.
- MÃOS: `maos(cm): antes=-1,0 entrada=0,0 manobra=0,0 1s_depois=0,0` em todas = NÃO MEDIU (o `Mao()` buscava "Grip"/"Grip.001" como
  filhos diretos; esta BMX tem "Grip.002"/"Grip.003" — `Objetos/BMX/BMX_Vermelha.prefab`). PROVA INVÁLIDA neste item.
- ACHADO (provável causa ainda viva das "mãozinhas"): `Scripts/Bike/GuidaoBike.cs:18-19` (e os clipes de barspin em
  `Resources/BMX/*_bike.json`) usam "Bars","Grip","Grip.001","Front Wheel","Stem"…; só a BMX_Azul tem esses nomes. Nas BMX
  Vermelha/Lilás/Preta o `transform.Find` não acha nada → a correção 4 (mãos acompanham as manoplas) e o esterço do guidão não agem
  nelas, e o barspin não gira o guidão. NÃO corrigi às cegas: a prova2 mede "GuidaoBike achou N de 9 peças" e mão×manopla.
- Rodada 2 (só prova): `tools/ue/rs/t31_prova2.cs` + `rodada2/prova.sh` + `rodada2/ORDEM.txt` (db_modo_livre + fechar_dialogo antes;
  9 voltas: hop_180, half_cab, one_hander, endo, track_stand, fakie, hop_barspin, superman_seat_grab, hop_180#semPen; manoplas "Grip*"
  esq/dir pelo x local; Animator humano do jogador; teleporta ao campo do parque). Resultado `prova2/resumo.txt`. Compila (23:29).
  Critério: mão×manopla ≤ 3 cm antes/entrada/1 s depois (one_hander/superman/seat_grab soltam a mão por definição durante a manobra).
  Se der "achou 0 de 9": correção da rodada 3 = mapear as peças pelo nome-base (sem ".NNN") + lado (x local) no `GuidaoBike.Capturar`
  e no `Bicicleta.Awake`.

### Rodada 2 — correção do GuidaoBike/Bicicleta (preparada 23:50, NÃO aplicada; aplica o coordenador)
- Confirmado no disco (só leitura): filhos diretos dos prefabs `Objetos/BMX/BMX_<cor>.prefab` — Azul: Bars, Forks, Front Wheel, Grip
  (x −0,165), Grip.001 (x +0,161), Peg/.001/.002/.003, Silver iron, Stem; Vermelha: .001 / Grip.002–.003 / Peg.004–.007; Lilás: .002 /
  Grip.004–.005 / Peg.008–.011; Preta: .003 / Grip.006–.007 / Peg.012–.015. A cena ReeloCity não renomeia filhos (0 overrides "Grip/
  Bars/Peg"; 8 BMX: Azul_inicio, Azul_bicicletario_laje_1, Vermelha_oficina, Vermelha_bicicletario_laje_2, Lilas_campinho,
  Lilas_bicicletario_laje_3, Preta_mirante, Preta_bicicletario_laje_4). Não há .glb de BMX; a bike do jogador é cópia da Azul.
- Correção (`rodada2/patch_pecas.py`, 3 trechos): `Bicicleta.Awake` → `ApelidosDaAzul()`: para cada nome da Azul que falta, a peça de
  mesmo nome-base (sem ".NNN") mais perto (≤ 6 cm) da posição dela na Azul; `Bicicleta.PecaPorNome()`; `GuidaoBike.Capturar` usa
  `b.PecaPorNome` em vez de `transform.Find`. Os clipes (`ManobraBmx` → `PorPeca`) passam a achar as peças pelo mesmo dicionário.
- Medida antes de aplicar (simulação com os 4 prefabs): 11/11 nomes resolvidos nas 4 cores, desvio 0–2 mm, Grip=esquerda e
  Grip.001=direita como na Azul. Compila sem erro (csc do Unity, cópia `rodada2/copia/`). `desfazer` testado: volta byte a byte.
- Arquivos: `rodada2/patch_pecas.py`, `rodada2/aplicar.sh`, `rodada2/desfazer.sh`, `rodada2/copia/` (resultado esperado),
  `rodada2/ORDEM.txt`; a prova `tools/ue/rs/t31_prova2.cs` lista "GuidaoBike achou N de 9" de cada BMX do mapa.


## Fase C (00:00) — veredito: PASSOU — avaliado 13/11
`prova2/resumo.txt` (00:52, patch Bicicleta/GuidaoBike aplicado):
- Peças: **9 de 9 (temE=True temD=True) nas 9 BMX** do mapa — Azul ×2 e BMX_do_jogador (nomes exatos), Lilás (Grip→Grip.004,
  Grip.001→Grip.005), Preta (Grip.006/.007), Vermelha (Grip.002/.003). Antes do patch eram 0 de 9 nas Lilás/Preta/Vermelha.
- Guiar na manobra: 24,4°–33,5° de giro com D/A durante as 9 manobras. Velocidade: as de uma vez saem a 4,50 m/s; as de laço ficam em
  2,63 m/s ou mais. Depois do 180 vai para a frente em 0,10 s (90 % em 0,30 s).
- Mãos: "12–15 cm" não é a mão longe da manopla. É a distância fixa do osso da MÃO (punho) ao centro da manopla na pose aprovada:
  12,4 cm nas duas mãos, igual com a bike parada, pedalando, durante hop_180/half_cab/endo/fakie (12,4–13,3) e 1 s depois (12,5).
  O que importa é a variação em relação a esse repouso: **0,0–0,9 cm**. Na entrada do clipe sobe por 1 quadro (15,4; track_stand 19,2:
  a mistura de 0,25 s, com a prova a ~10 fps). 50–60 cm só onde o clipe aprovado solta a mão de propósito: one_hander (uma mão),
  superman_seat_grab (mão no selim), hop_barspin (gira o guidão). Fotos: `prova2/t31_hop_180_2.png` e `_3.png` (mãos no guidão
  durante e depois do 180), `prova2/t31_hop_barspin_2.png` (barspin com os dois braços abertos, como no clipe).
- O sintoma do vídeo (braço aberto andando de ré depois do 180, q_0055–q_0059) não aparece mais: a ré depois do 180 dura 0,1 s e
  1 s depois as duas mãos estão a 12,5 cm (repouso).
- Observação para o Eduardo (não muda o veredito): no hop_barspin os dois braços abrem na altura do ombro enquanto o guidão gira
  (é o clipe aprovado). Se "joga as mãozinhas para lá" for ESSE movimento, a correção é no clipe, no Blender.
- Rodada 3: não precisa.


## Fase D (01:45) — veredito: PASSOU (sem mudança desde a Fase C) — avaliado 13/11
- Nada do t31 rodou na Fase D, e nada que ele usa mudou (o t19 mexeu só na Batida do Pedalar). Vale a Fase C: 9 de 9 peças nas 9 BMX,
  guia 24–34° na manobra, as mãos ficam no repouso da pose aprovada (12,4 cm do osso da mão ao centro da manopla, variação de 0,0 a
  0,9 cm). Rodada 4: não precisa.
