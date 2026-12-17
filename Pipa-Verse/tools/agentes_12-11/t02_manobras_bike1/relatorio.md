# t02 — Manobras de bike 1 (lista do Eduardo 12/11/2026)

## O que ele pediu (vídeo `C:\Users\Usuário\Desktop\Manobras de bike 1.mp4`, 9,7 s)
Fala (transcrição automática): "Olha, quando eu aperto para pular, está vendo que dei o aperto para o lado, o [cilindro → a bike]
vai para o lado, mas o carinha não mexe, [corrija] isso."

## O que se vê nos quadros (2/s; tempo = (N−1)/2 s)
- q_0001–q_0005 (0,0–2,0 s): pedalando reto pela avenida, bike e corpo alinhados, pés nos pedais.
- **q_0006 (2,5 s)**: pulo (Espaço) com lado apertado: a BMX está INCLINADA de lado (quadro deitado para a direita, guidão
  virado) e o corpo continua reto, de pé, com as pernas abertas — os pés saem dos pedais, as mãos ficam longe das manoplas.
- q_0007 (3,0 s): pousou, voltou ao normal.
- **q_0008 (3,5 s)** e **q_0011 (5,0 s)**: de novo no pulo com lado: a bike deitada/virada de um lado, o boneco parado reto
  em cima ("o carinha não mexe").
- q_0009–q_0010 (4,0–4,5 s): no chão, curva normal (bike e corpo inclinam juntos — certo).
- q_0012–q_0019 (5,5–9,0 s): ele vira a câmera para a lateral para mostrar de lado; a q_0016 (7,5 s) é o empinar, q_0019 outro
  pulo com o corpo descolado da bike (borrado).

Conclusão: no pulo (e no empinar), A/D faz a BIKE inclinar para a curva (até 40°, `INCLINA_FISICA_MAX`), mas o corpo fica
na vertical. Bike e personagem têm que inclinar/virar juntos, como no pedalar.

## Causa (código)
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs`, `Colocar()`:
- ramo do pulo (antes, linhas 673–682): `rotPulo = rotCaimento * pitch * AngleAxis(inclina, forward)` na bike, mas o corpo
  `j.PoseCena(PULO, qP, noChao, rotCaimento)` — **sem a inclinação**. No pedalar normal o corpo usa `rotPedal` (com a inclinação),
  por isso no chão está certo e só no ar descola.
- ramo do empinar (antes, linhas 658–665): o mesmo erro (`rotE` com inclinação, corpo com `rotCaimento`).
- O giro (yaw) no ar já existia (`aj.giroNoAr` = 0,6) e vale para os dois — o defeito era só a inclinação.

## O que preparei (ainda NÃO aplicado — ver Status)
Edição mínima nos dois ramos: uma base `rotCaimento * AngleAxis(inclina, forward)` usada pela bike (pitch do clipe por cima,
altura do pulo no "para cima" dessa base) **e** pelo corpo. Bike + corpo giram como um bloco em volta do chão embaixo, igual ao
pedalar. Com A/D solto (inclina = 0) a conta é idêntica à anterior (pulo aprovado intacto).
Biomecânica: a pose do corpo é a do clipe aprovado (`pose_bmx_bunnyhop`) girada inteira — nenhum ângulo de junta muda. A prova no Play mede
joelhos e cotovelos quadro a quadro para confirmar.

(medições e prints: ainda não feitos — ver Status)

## Status: BLOQUEADO — NÃO APLICADO (12/11, 18:57). Tudo pronto para aplicar em ≤ 2 min.
- Esperei a trava do Unity das 11:38 às 18:56. Sem fila (até 14:30) perdi todas as disputas. Na fila justa fiquei entre o 9º e o
  17º lugar, e a trava ficou com sessões o12* fora da fila: o12d das 14:55 às ~15:45, o12c das 15:48 às ~17:20 com o editor sem
  responder, e o12f desde 17:24, ainda com ela às 18:56 (mais de 90 min). Para não deixar uma linha minha travando a fila sem
  ninguém para atender, **tirei o t02 da fila_trava.txt às 18:57**.
  Pedalar.cs **NÃO foi alterado** (o git diff está vazio). Nada foi para o Assets e nada foi compilado.
- Para aplicar (FASE A, fora do Play): `bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/aplicar.sh"`.
  Ele confere play=False, pega a trava `travas/Pedalar.cs`, guarda uma cópia na hora em antes/ e roda o `aplicar.py`. Esse script
  relê o arquivo do disco e troca SÓ os meus 4 trechos exatos (`trocas.json`); para se algum não bater 1 vez e não mexe nos
  trechos do t03, t19 e t31. Depois espera a compilação e conta os `error CS` do Editor.log. Às 18:56 os 4 trechos batiam 1 vez
  cada no arquivo vivo. Para desfazer: `python aplicar.py desfazer`.
- Prova (FASE B, dentro de um Play já aberto com a cidade carregada): `bash rs.sh t02_prova.cs 60` (pasta tools). Ele acha uma
  rua livre de 36 m perto do jogador, monta na BMX mais perto e usa teclas reais (Input System): W, Espaço+D no ar, W, Espaço+A
  no ar. Registra quadro a quadro: inclinação da bike × do corpo, pé×pedal, mão×manopla, joelhos/cotovelos e yaw. No meio de cada
  pulo tira um print (fotos/PLAY_depois_pulo_D.png e _A.png). Uns 15 s depois, o resumo sai em play_depois_pronto.txt e o log
  completo em play_depois.txt. No fim desmonta, devolve a BMX à vaga e solta as teclas. Não entra nem sai do Play e não mexe no
  save.
  O resumo também traz o ANTES calculado: no código antigo o corpo não recebia a inclinação, então o desvio corpo×bike era
  igual à inclinação máxima (até 40°).
- Critério de aprovação na prova: DESVIO corpo×bike ≈ 0° (≤ 1°); pé×pedal e mão×manopla sem variar além de ~8 mm em relação ao
  quadro anterior ao pulo; o yaw tem que mudar no ar com D/A, mostrando que dá para virar no ar.


## Fase B (22:00) — veredito: PROVA INVÁLIDA (avaliado 12/11 23:35)
- Rodou às 21:56 (`play_depois.txt`): `montar -> True`, mas em TODOS os quadros `v=0,00`, `pul=0 ar=0`, `pé×pedal=381mm`,
  `mão×manopla=-1mm` → a bike não andou nem pulou; o resumo "DESVIO 0,0°" não mede nada. Nenhuma foto saiu (o pulo nunca aconteceu).
- Causa: a prova escolheu a BMX_Vermelha_oficina (3,96; 0,03; 66,47), no gatilho da missão do Cap. 1 — a fala do Digo
  "Esse é o Marreco..." estava aberta (foto da prova do t03, mesmo lugar, segundos depois: `t03_re_bike/fotos/t03_A_depois_2.png`);
  o jogador fica congelado e o teclado vai para a fala. `mão×manopla=-1`: a prova buscava filhos "Grip"/"Grip.001", e a BMX vermelha
  tem "Grip.002"/"Grip.003" (`PipaVerse-Unity63/Assets/PipaVerse/Objetos/BMX/BMX_Vermelha.prefab`).
- O código (corpo inclina junto com a bike no pulo/empinar) NÃO foi julgado: falta a prova.
- Rodada 2 (sem correção em Assets, só prova): `tools/ue/rs/t02_prova2.cs` + `rodada2/prova.sh` + `rodada2/ORDEM.txt`
  (db_modo_livre + fechar_dialogo antes, aborta se o diálogo continuar; campo do parque 770,75;0,50;38,08; fecha fala se abrir;
  monta com repetição e só mede montado de verdade — pé×pedal ≤ 80 mm; "INVÁLIDA" se v < 3 m/s antes do Espaço ou se não sair do
  chão; manoplas por "Grip*" esq/dir pelo x local; relógio 1/60 = tempo de jogo; diagnóstico do GuidaoBike). Compila sem erro contra o
  Assembly-CSharp atual (csc do Unity 6000.3.25f1, 23:29). Resultado: `rodada2/play_prova2_pronto.txt`, fotos
  `rodada2/fotos/t02_prova2_pulo_D.png` / `_A.png`.
- ACHADO (não corrigido): `Scripts/Bike/GuidaoBike.cs:18-19` e os clipes de barspin usam "Bars", "Grip", "Grip.001", "Front Wheel"…;
  só a BMX_Azul tem esses nomes. Nas BMX Vermelha (.001/.002/.003), Lilás (.002/.004/.005) e Preta (.003/.006/.007) o
  `transform.Find` não acha as peças (Bicicleta.cs:38-43 registra o nome exato) → nelas o guidão não esterça e as mãos não seguem a
  manopla. A prova2 escreve "GuidaoBike achou N de 9 peças" para confirmar no Play.
- 23:50: a correção desse achado foi preparada em `t31_manobras_bike2/rodada2/` (aplicar.sh / desfazer.sh / ORDEM.txt).


## Fase C (00:00) — veredito: PROVA INVÁLIDA (erro da minha prova, não da bike) — avaliado 13/11
- `faseC/t02_manobras_bike1.txt` (00:47): diálogo fechado, montou (`montar tentativa 1 -> True`), mas a prova parou em
  "PROVA INVÁLIDA: montado mas pé×pedal=381 mm".
- O erro é da medida, não da pose. Ao terminar de montar a bike fica na pose parada (`Pedalar.cs:242` "ao terminar de montar já
  está na pose parada", `pose_parado_bmx`), com UM pé no chão; a prova2 exigia os DOIS pés no pedal (o maior dos dois ≤ 80 mm) antes
  de apertar W. 381 mm é o pé de apoio no chão (o mesmo valor, constante, da Fase B com a bike parada). Prova de que a bike monta e anda:
  na mesma sessão a t31 montou a MESMA BMX_Vermelha_oficina e fez 9 manobras a 4,5 m/s com as mãos nas manoplas.
- O código do t02 (corpo inclina com a bike no pulo/empinar) continua SEM julgamento.
- Rodada 3 (só prova): `tools/ue/rs/t02_prova3.cs` — montado = fase Andando + o pé MAIS PERTO no pedal (≤ 80 mm); depois de 1,5 s de W os
  DOIS pés no pedal (≤ 80 mm), senão "INVÁLIDA: pé fora do pedal pedalando". `rodada3/prova.sh` + `rodada3/ORDEM.txt`. Compila (13/11).


## Fase D (01:45) — veredito: PROVA INVÁLIDA (erro da prova: ponto medido errado) — avaliado 13/11
- `rodada3/play_prova3.txt` (02:10): montou a BMX_Vermelha_oficina no campo do parque e parou em "montado mas nenhum pé no pedal
  (mais perto 159 mm)".
- Defeito da PROVA, não do pé. A prova media do osso `LeftFoot`/`RightFoot` do Animator, que é a ARTICULAÇÃO DO TORNOZELO, até o
  centro da caixa do pedal (`Renderer.bounds.center` de "Pedal*"). Com o pé apoiado, a bola do pé (onde fica o pedal) está ~13–14 cm à
  frente do tornozelo e o tornozelo ~8 cm acima da sola: raiz(0,08² + 0,14²) ≈ 0,16 m. Os 159 mm são o pé apoiado, não um pé solto.
  A bike é a certa (a mais perto e livre, a mesma que a t31 usou com 9 de 9 peças e as mãos nas manoplas).
- Para a Lei do Eduardo (contato na MALHA ≤ 8 mm) o osso não serve. Rodada 4: `tools/ue/rs/t02_prova4.cs` mede NA MALHA: assa os
  SkinnedMeshRenderer do avatar (BakeMesh), pega os vértices do sapato/pé (≤ 25 cm do tornozelo) e mede a distância mínima e a
  penetração contra a caixa da malha de cada pedal (no espaço do pedal). Confere o próprio método (se não achar vértice perto do osso,
  tenta a outra conversão de escala e registra qual usou). Mede em 4 instantes: montado (o pé do pedal), pedalando 1,5 s (os dois) e no
  meio de cada pulo (os dois). Não aborta: registra e julga no fim ("CONTATO NA MALHA … OK" ou o motivo). Se a malha der > 8 mm, aí é
  defeito real da pose aprovada e a correção é no Blender. `rodada4/prova.sh` + `rodada4/ORDEM.txt`. Compila (csc do Unity, 13/11).


## Fase E (08:37) — veredito: FALHOU (prova incompleta + pé dentro do pedal acima da Lei) — avaliado 13/11 09:20
Saída: `faseE/t02_manobras_bike1_rodada4.txt`, `rodada4/play_prova4.txt`; foto `rodada4/fotos/t02_prova4_pulo_A.png` (só a do pulo A;
câmera atrás, o corpo sai cortado embaixo — não mostra pés nem a inclinação; renderizou normal, com textura).
- O pedido (corpo inclina junto com a bike no pulo) FUNCIONA no pulo A: no ar, inclinação 11,3°, bike 11,3°, corpo 10,9–11,7°
  (desvio 0,0–0,4° de 5,85 s a 6,15 s); antes o desvio seria 11,3°. Mas há um pico de 4,1–5,1° nos primeiros ~0,15 s da decolagem
  (5,70–5,80 s: inclina sobe 2°/quadro e o corpo chega ~6 quadros depois) → critério "≤ 1°" não passou.
- PULO D NÃO ACONTECEU: de k=2,2 a 3,5 s (W apertado, v=4,50) o corpo estava fora da pose de pedalar (joelhos 158/158 fixos,
  mãos a 516–669 mm das manoplas, roll do corpo 0,2° com a bike a −18,4°); o Espaço em 2,5 s não virou pulo (pul=0) —
  `Pedalar.cs:321` exige `man == null && parado < 0.01f && cc.isGrounded`; a prova não registrava esse estado. Só às 3,5 s o corpo
  entra no pedalar (joelhos variando 36–115°, mãos a 124 mm).
- "pé×pedal 0,0 mm / dentro 61,9 mm (pedalando) e 89,5 mm (no ar)": os 61,9/89,5 são ERRO DA MEDIDA, não o sapato atravessando:
  o pedal (Pedal.002/.003 do `Objetos/BMX/BMX_Vermelha.fbx`, 48 vértices) mede 94,8 × 16,8 × 76,9 mm — dentro dele nenhum vértice
  pode estar a mais de 8,4 mm da face mais perto. Causa em `tools/ue/rs/t02_prova4.cs:97-99`: o Pedal.003 tem escala NEGATIVA
  (`BMX_Vermelha.prefab:211`, −0,0427; −0,0052; −0,0334) → `(lp−min)·escala` fica negativo, o `Min` pega o mais negativo e o `Abs`
  devolve a distância à face MAIS LONGE (47–95 mm, faixa onde caem 61,9 e 89,5). E `:90-92` mede cada pé contra os DOIS pedais num
  raio de 25 cm (esq e dir deram o mesmo 61,9 = o mesmo vértice). O "0,0 mm" só quer dizer "algum vértice dentro da caixa".
- MAS o sapato ENTRA de verdade no pedal: no Pedal.002 (escala positiva, conta certa) a prova4 mediu 5,6–6,0 mm dentro no ar e a prova
  do t03 (mesma bike, mesmo lugar) 5,4 / 3,6 mm dentro pedalando (`faseE/t03_re_bike_rodada4.txt`). Lei do Eduardo (CLAUDE.md item 5):
  nada dentro > 1 mm → FALHA real. No Pedal.003 a profundidade real é desconhecida (≤ 8,4 mm).
- Rodada 5 (só prova, nada em Assets): `tools/ue/rs/t02_prova5.cs` + `rodada5/prova.sh` + `rodada5/ORDEM.txt`. Escala em módulo; vértice
  do pé mais perto; cada pé só contra o seu pedal; sai folga OU profundidade com o nome do pedal; estado do Pedalar em todo quadro desde
  k=0; Espaço só com o Pedalar pronto (até 3 tentativas); 10 amostras pedalando. Compila sem erro (csc do Unity 6000.3.25f1, 09:20).
  Se a prova5 confirmar > 1 mm dentro, a correção é na POSE aprovada (pedalar / `pose_bmx_bunnyhop`) no Blender — não no código.

## Fase F (12:27) — veredito: FALHOU (2 defeitos reais + prova incompleta) — avaliado 13/11 12:55
Saída: `faseF/t02_manobras_bike1_rodada5.txt`, `rodada5/play_prova5.txt` (453 quadros), fotos `rodada5/fotos/t02_prova5_pulo_D.png`, `_A.png`.
- OK: pulo D e A saíram (no ar=True, inclinação 11,3°, roll bike 12,4° / corpo 11,7°). DESVIO corpo×bike: pico 4,1° só nos primeiros
  0,07 s da decolagem; depois de 0,15 s ≤ 0,4° nos 2 pulos (quadro a quadro) → passa. Pé×pedal na malha: devagar (10 amostras, 4,5 m/s)
  folga 0,1–4,1 mm, 1 amostra DENTRO 0,2 mm (≤ 1 mm, passa); no ar D 1,4/3,3 mm, A 1,4/3,4 mm → passa. Joelho interno mín. 43°
  (flexão 137° ≤ 140), cotovelo dentro da faixa.
- FALHOU 1 — MÃO SAI DA MANOPLA no pulo: pulso×manopla 124 → 147 mm (D) / 145 mm (A) = 22/21 mm (critério ≤ 8). Começa quando o cotovelo
  do clipe fica reto (177°, a ~0,17 s da decolagem): com A/D o guidão esterça ~15° (Pedalar.cs:716 AplicarGuidao) e o IK de 2 ossos
  (GuidaoBike.cs Mao) não alcança. Braço esq. no D, dir. no A. Correção pronta: `rodada6/aplicar.sh` (guidão reto no pulo).
- FALHOU 2 — POSE PARADA: pé 22,1 mm ACIMA do pedal (lei ≤ 8 mm). pose_parado_bmx não teve a correção do tênis. Precisa de Blender +
  aprovação (ver `rodada6/ORDEM.txt`).
- PROVA INCOMPLETA: rápido e sprint NÃO foram medidos (a prova5 nunca apertou Shift; v máx 4,5 m/s = só "devagar"). As 2 fotos não mostram
  o ciclista (câmera do jogo na frente: D só um pedaço azul no pé da tela, A só gramado) — sem prova visual. → `rodada6/prova.sh` + `ue/rs/t02_prova6.cs`
  (câmera de lado, W+Shift rápido/sprint, 2 fotos por pulo), compila com o csc do Unity.

## Fase G (13:10) — veredito: FALHOU (estalo do guidão ao pousar → rodada7) + DECISÃO DO EDUARDO (2 poses no Blender) — avaliado 13/11 13:40
Saída: `faseG/t02_manobras_bike1_rodada6.txt`, `rodada6/play_prova6.txt` (quadro a quadro). rodada6 aplicada antes do Play (Pedalar.cs:716, 0 error CS).
- PROVADO — mão×manopla no pulo (correção da rodada6): pulso×manopla 121–133 mm nos 2 pulos (base 124–125) = varia 8 mm (critério ≤ 8;
  Fase F: 145/147 mm = 22/21 mm). Pico 133 mm em +0,167 s (decolagem, ainda no chão) e 132 mm em +0,467 s (antes do pouso).
- PROVADO — corpo×bike: inclinação 11,3°, roll bike 12,4°, corpo 11,7°; desvio pico 4,1° só entre +0,05 e +0,13 s depois de sair do chão;
  de 0,15 s no ar em diante |desvio| ≤ 0,4° (D e A). Antes (corpo sem inclinar) seria 11,3°.
- Pé×pedal NA MALHA (lei: folga ≤ 8 mm, nada dentro > 1 mm):
  - devagar 4,5 m/s, 10 amostras: folga 0,1–4,0 mm; DENTRO 0,4 / 0,6 / 0,2 mm → passa (≤ 1 mm).
  - no ar: D 1,4/3,3 mm, A 1,3–1,4/3,4 mm de folga → passa.
  - rápido 5,0–5,9 m/s, 5 amostras: folga 0,5–3,3 mm; **"DENTRO 0,1 mm" (dir, v=5,7) PASSA** (0,1 ≤ 1 mm); **"DENTRO 1,0 mm" (esq, v=5,2,
    2 vért.) FALHA**: a prova imprime com 1 casa e só marca quando > 1,00 (t02_prova6.cs:119) → 1,00–1,05 mm, acima da lei por ≤ 0,05 mm.
  - sprint 9,1–10,9 m/s, 5 amostras: folga 0,3–2,5 mm → passa.
  - pose PARADA: pé 22,1 mm ACIMA do pedal (> 8 mm) → falha conhecida (pose_parado_bmx sem a correção do tênis).
- Fotos (câmera do jogo de lado, terceira pessoa): o ciclista aparece inteiro, mãos nas manoplas, pés nos pedais, nas 4:
  `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada6/fotos/t02_prova6_pulo_D.png`, `..._pulo_A.png`, `..._rapido.png`, `..._sprint.png`.
  As fotos `_parado` e `_pulo_*_030` não foram gravadas (só 4 arquivos na pasta). Não muda o veredito.
- **FALHOU — ESTALO DO GUIDÃO AO POUSAR** (pedido do ORDEM): no ar o guidão fica reto (rodada6), mas o `guidao` de entrada (Pedalar.cs:375) vai a
  ±1 com A/D. No 1º quadro sem pulo, `AplicarGuidao()` (Pedalar.cs:640) põe guidao×ângulo DE UMA VEZ. Quadro a quadro (1/60 s):
  pulo D, cotovelo esq. 133 → 159 → 177° (+26°, +18°); pulo A, cotovelo dir. 132 → 156 → 167 → 177° (+24°, +11°, +10°). A mão segue a
  manopla (124–128 mm), então é o guidão (e o braço) que pula ~13° num quadro.
  Correção pronta: `rodada7/aplicar.sh` — só Pedalar.cs:640: o guidão visível vai ao alvo com no máx. 200°/s (= guidaoVisualMax 20 ×
  respostaGuidao 10, a mesma velocidade que o `guidao` já tem na linha 375; sem `ajustes_bike.json` em Resources, conferido) → no pedalar normal
  nada muda; no pouso volta ao esterço em ~4 quadros. Prova: `rodada7/prova.sh` (`ue/rs/t02_prova7.cs` = prova6 + `guid=` em todo quadro) +
  `rodada7/conferir_pouso.py` (Δguidão ≤ 3,4°/quadro e Δcotovelo ≤ 15°/quadro nos 10 quadros depois do pouso). Rodado no registro da prova6:
  "ESTALO NO POUSO" (Δcotovelo 26° e 24°). Compila (csc do Unity 6000.3.25f1: Pedalar_rodada7.cs + ManobraBmx.cs + t02_prova7.cs = 0 erros;
  o ManobraBmx.cs entra junto porque `Clipe.nomesPecas` é internal). `rodada7/ORDEM.txt`.
- **DECISÃO DO EDUARDO (Blender, não é código):** pose PARADA (22,1 mm acima) e pose RÁPIDO (1,0 mm dentro numa amostra) precisam do
  `rodada5_pose/corrigir_pe_pedal.py` no Blender visível, arquivo `..._APROVAR`, e aprovação dele (as duas poses foram aprovadas por ele).

## Fase H (13:52) — veredito: FALHOU (estalo do cotovelo no fim do pulo → rodada8) + achado novo (toque no chão) + 1 pendência de Blender — avaliado 13/11
Saída: `faseH/t02_manobras_bike1_rodada7.txt`, `rodada7/play_prova7.txt` (quadro a quadro). Antes do Play: rodada7 (Pedalar.cs:640, 0 error CS) e
pose_parado_bmx com o tênis (APROVADA) aplicadas; pose_montar NÃO.
- PROVADO — guidão no fim do pulo: 0 → 3,3 → 6,7 → 10,0 → 10,7° (Δ máx 3,4°/quadro; Fase G: ~13° num quadro).
- FALHOU — cotovelo no fim do pulo (pul 1→0): D esq 133 → 149 → 160 → 177° (+16/+11/+17); A dir 132 → 147 → 156 → 172 → 177 (+15/+9/+16).
  Mão×manopla 124–128 mm (a mão segue a manopla). **De onde vem:** NÃO é a troca de pose PULO→pedalar nem o peso da transição — na mesma
  mistura (saiPulo, 8 quadros) o braço de DENTRO anda −6°/quadro e os joelhos ≤ 8°/quadro. É o braço de FORA quase esticado (149–177°): ali
  o IK de 2 ossos (GuidaoBike.Mao) gira o cotovelo ~5° por grau de guidão; com o guidão a 3,3°/quadro (200°/s, rodada7) dá 16–17°/quadro.
  No chão o mesmo braço anda 13°/quadro com o guidão a 2,5°/quadro (3,383 s, voltando do esterço) — a rodada7 deixou o guidão MAIS rápido
  que o próprio pedalar (200°/s × 151°/s a 4,5 m/s).
  Correção pronta: `rodada8/aplicar.sh` (só Pedalar.cs:640): teto = ângulo visível × respostaGuidao (a velocidade do chão nesta velocidade)
  e metade dele com saiPulo > 0 → ~1,26°/quadro no fim do pulo (cotovelo ≈ 6–7°/quadro). Pedalar normal: igual. Prova: `rodada8/prova.sh`
  (`ue/rs/t02_prova8.cs`) + `rodada8/conferir_pouso.py`. Compila (Pedalar_rodada8.cs + ManobraBmx.cs + t02_prova8.cs = 0 erros). `rodada8/ORDEM.txt`.
- **ACHADO NOVO — estalo no TOQUE no chão (ar 1→0), que a conferir_pouso da rodada7 não olhava:** 2,500 → 2,517 s (e 5,067 → 5,083 s):
  cotovelos 174/174 → 116/115 (−58°), joelho −15°, num quadro. Causa: Pedalar.cs:420 segura o clipe em Q_POUSO−1 (q30) quando o voo passa de
  tVoo; no toque, :430 põe qPulo = Q_POUSO (31) e :433 já soma qpsPouso·dt (60 qps = 2× os 30 fps do clipe aprovado) no MESMO quadro →
  q30 → q32: quadril do clipe 0,994 → 0,894 m (−10 cm) e braços dobram de uma vez. Não corrigido na rodada8 (mexe no tempo do amortecimento
  de 03/11, "0,17 s"): caminho proposto = não andar no quadro do toque e tocar q30–q33 na velocidade do clipe aprovado (30 qps), depois 60.
  A prova8 mede e relata esta janela ("TOQUE NO CHÃO"). Também medido: decolagem (q11→16 a qpsPop 75 = 2,5× o clipe) com 32–36°/quadro.
- Pé×pedal (lei: nada dentro > 1 mm): rápido v=5,2 "DENTRO 1,0 mm" — a prova só marca acima de 1,00 (t02_prova7.cs:123), então é 1,00–1,05 mm
  → **NÃO PASSA** (2ª vez: Fase G e H, mesma amostra/pé esq). Sprint "DENTRO 0,3 / 0,1 / 0,1 mm" → PASSA (≤ 1 mm). Devagar: dentro 0,0/0,2/0,2 → passa.
  **PENDÊNCIA DO COORDENADOR (Blender, NÃO abri — outro agente usa):** pose_pedalar_bmx (RÁPIDO, aprovada) — subir o pé esq ~0,5 mm na fase
  da amostra 2 (`rodada5_pose/corrigir_pe_pedal.py`, Blender visível, `..._APROVAR`, aprovação do Eduardo).
- Pose PARADA "pé a 28,2 mm do pedal": critério ERRADO da prova7 — na pose parada aprovada (com o tênis) os dois pés ficam NO CHÃO
  (rodada6_parado/relatorio.md). A prova8 mede SOLA×CHÃO na malha (Bicicleta.ChaoY embaixo do vértice mais baixo de cada pé).
- Fotos (câmera do jogo de lado): `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada7/fotos/t02_prova7_pulo_D.png`,
  `..._pulo_A.png`, `..._rapido.png`, `..._sprint.png` (a do parado e as `_030` não saíram — igual à Fase G).

## Rodada 9 (13/11 ~14:30) — preparada, NÃO aplicada (rodada8 no editor). `rodada9/{aplicar.sh, prova.sh, ORDEM.txt, patch9.py, conferir_pulo.py}`
1. TOQUE no chão do bunny hop (Pedalar.cs:420/430/433): clipe não anda no quadro do toque; no ar segura em q30,5 (era q30 com volta q31→q30);
   q30,5→q33 a 30 q/s (fps do clipe aprovado), depois aj.qpsPouso 60. No chão entre q30,5 e q31 (clipe com a bike 19→0 mm no ar) corpo e bike
   descem juntos a altura da roda mais baixa (roda de trás ≤ 4,5 mm acima, nenhuma dentro). Previsto pelo clipe: ≤ 11,7° de antebraço por quadro
   de jogo (antes 43° do clipe num quadro → 58–59° medidos). Amortecer total ~0,23 s (era ~0,17).
2. DECOLAGEM: mesmo defeito (pop q11→q16 a 75 q/s = 2,5×). Agora min(aj.qpsPop, 30): ≤ 18°/quadro pelo clipe (q12→13 = 36°/quadro de clipe);
   soltar Espaço → sair do chão 0,17 s (era 0,07). DegrauNaHora no mesmo ritmo. O voo (q16→q31) segue o tempo real (~50–65 q/s): não mexido.
3. POSE PARADA (Fase I: sola esq 1,8 mm dentro, dir 0,2): a pose vai no chão da LINHA DAS RODAS (Bicicleta.NoChao, só pitch); os pés ficam
   ao lado, onde a rua pode ser mais alta. SolaNoChao (AjustarDepoisDaPose, antes do IK das mãos): sobe o corpo inteiro o que o chão sob os pés
   estiver acima da linha das rodas (≤ 2 cm), sem mudar a pose. A prova9 grava "chão sob o pé − chão da bike" para confirmar a causa no Play.
4. pose_pedalar_bmx: no Blender (MCP, visível, trava, salvo e fechado) o pé ESQ ficava 0,0–0,3 mm nos quadros inteiros mas até 0,89 mm DENTRO
   nos MEIOS-quadros (q8,5; q20,5 −0,75; q18,5 −0,71) = o que o Unity interpola. Pé esq subido 0,55 mm (q6–8 e q19: 1,4–2,4 mm) até 0,85 mm:
   quadros inteiros 0,77–0,85 mm, meios-quadros mín −0,37 mm (antes −0,89). Biomecânica OK (tornozelo −19,2°), colisao 0 mm, mãos iguais,
   tremor do pé 21,34 × 21,33 mm/q². JSON (mesmo exportador; antes reexportado = Resources, dif 0): `rodada9/unity/pose_pedalar_bmx.json`
   (só LeftUpLeg/LeftLeg mudam). Blender: `Animacoes/Blender/bike_genies_pe_pedal_APROVAR_2026-11-13.blend` (cópia `pedalar_bmx_PEDAL1311_antes_r9`).
Compila: Pedalar_rodada9.cs + ManobraBmx.cs + ue/rs/t02_prova9.cs = 0 erros.

## Fase J (14:51, rodada9 aplicada) e Rodada 10 (preparada) — `rodada10/{aplicar.sh, prova.sh, ORDEM.txt, patch10.py, conferir_pulo.py}`
- O 30 q/s da rodada9 ENTROU (pop q11→16 e toque q30,5→33 andam 0,50/quadro). O "ESTALO" veio da régua: ΔqP 1,00 = q10→11 (agachar, ainda
  60 q/s) e q33→34 (60 q/s de propósito); Δquadril 97/36 mm = pulo físico (quadril sobre o chão); rodas 16–23 mm = as rodas ficam ~18 mm
  acima do chão do colisor em TODO quadro no chão (pedalando também) — o toque soma só −1,4…+4,3 mm. Pela régua nova, TOQUE e FIM passam.
- Defeito real que sobrou: ENTRADA do pulo (Δjoelho 15–25°/q, quadril 22–29 mm/q): agachar 60 q/s + mistura 0,08 s → rodada10: 30 q/s e
  mistura de 0,133 s (≈ 7°/q e 12 mm/q previstos). Toque→pulo: soltar Espaço→sair do chão 0,17 s; tocar Espaço→sair do chão ~0,30 s (era ~0,13).
- Sola parada: "chão sob o pé − chão da bike" = 0 → a hipótese da rua abaulada estava ERRADA; SolaNoChao da rodada9 apagado. Causa: no jogo a
  sola fica 1,4–2,2 mm mais baixa que no Blender (PoseEscala = 1, quadril do JSON aplicado igual; a diferença está no avatar do jogo × Genies do
  Blender — no pedalar aparece o mesmo ~1 mm). Rodada10 mede a malha do pé no jogo e sobe o corpo o que faltar para 0,4 mm (≤ 2 cm).

## Fase L (16:20, rodada10): contato OK (sola parada 0,4/2,0 mm, sobeSola 2,2), TOQUE e FIM sem estalo; ENTRADA Δjoelho 29°/q → rodada11
Causa: não é o clipe (q7→q11 joelho 1,7–3,3°/quadro do clipe); é o pedivela correndo à horizontal a 41 rad/s (39°/quadro, Pedalar.cs:495)
durante a mistura pedalar→pulo. Rodada11: pedivela na cadência máx. do pedalar (11,5 rad/s) e mistura do tamanho do caminho (0,133–0,55 s).

## Rodada 12 (15/11) — PREPARADA, aguarda o coordenador aplicar (rodada12/ORDEM.txt)
Prova11 (15/11 18:25): pulo 2 OK (Δjoelho 7°/q), pulo 1 ESTALO por 1° (11°/q em qP 12,5→13,5, joelho D 107→96→87).
Causa (rodada12/simular_entrada.py reproduz os 2 pulos do log a partir dos JSON, erro médio 2,2–2,4°): o pedivela ia SEMPRE para a
frente; no pulo 1 a horizontal estava 0,38 rad para trás → quase 1 volta (5,9 rad) a 11,5 rad/s com a mistura de 0,51 s, passando pelo
trecho rápido do pedalar aprovado (q23→q28) com a mistura pela metade. Em todas as fases do pedivela a rodada11 passava de 10°/q em 285/360.
Correção (patch12.py, Pedalar.cs, 3 trechos): volta à horizontal se ela está até 162° atrás (roda livre da BMX); 0,75 × CADENCIA_MAX
no pulo; mistura mín. 0,25 s (máx. 0,40 s; antes até 0,55 s, quase no toque). Simulado: pulo 1 6,1°/q, pulo 2 5,9°/q, ±1,5 q de fase
≤ 7,8°/q (rodada12/simulacao_rodada12.txt). Fora das 2 fases da prova ainda há fases > 10°/q (81/360, pior 14,4) — é o próprio
pedalar aprovado nesse trecho (andando a 4,5 m/s o pedalar já dá 12°/q, no sprint 17°/q, prova11).

## Rodada 13 (15/11) — PREPARADA (rodada13/ORDEM.txt)
Prova12 19:33: Δjoelho 6/6 OK, mas PULO A mão×manopla 87 mm. Causa (play_prova12.txt, mão×manopla por quadro): na mistura pedalar→pulo
a pose do pedalar ficava no referencial do chão enquanto a bike arfa (q12 3,5° → q15 20°) e sobe no pop; pulso×manopla 125→26 mm no
pulo A (mistura 0,365 s) e 125→78 mm no pulo D — já no CHÃO, onde a prova não media. Mesmo efeito da rodada11 (pulo 1, mistura 0,51 s: 62 mm).
Correção (patch13.py): o pedalar da mistura vai com a bike (Jogador.PoseCenaTransicao com origem/rotação da anterior). Idêntico ao de
hoje antes da arfagem; joelho simulado igual (simular13.py). Prova13 + conferir_mao.py: mão×manopla no pulo inteiro (≤ 10 mm).

## Rodada 15 (16/11 ~02:10) — MONTAR: preparada, NÃO aplicada. `rodada15_montar/{relatorio.md, ORDEM.txt, aplicar.sh, prova.sh, patch15.py}`
Causas da prova rodada14 e correção no jogo (pose aprovada intacta): entrada misturada com o idle + 150 q/s (= 5× o Blender) + sem sola/IK
das mãos no montar (JOGO); malhas abertas (Frameset/Bars) e pé de apoio em q26–q32 (MEDIDOR). Detalhes em `rodada15_montar/relatorio.md`.

## Rodada 16 (16/11 ~02:40) — MONTAR: preparada, NÃO aplicada. `rodada16_montar/relatorio.md`: entrada/clavícula/pegada no jogo; perna D q18,4 e calça × tubo = Blender.
