# t20 — "Malha em cima da outra parecendo sombra bugada no chão" (12/11/2026)

Pedido do Eduardo (vídeo `C:\Users\Usuário\Desktop\Malha em cima da outra parecendo sombra bugada no chão.mp4`):
"As sombras tão bugadas ali, não sei do que é essa sombra que está contornando ali, né? Olha ali."
Lugar: Alameda das barracas do Parque (`ReeloCityBairros/Bairro_Parque`, piso `Alameda_piso`, barracas `Barraca_01..11`).

## Causa (medida no disco, sem Unity — `py/cobertura.py`, `py/normais.py`, `mapa_sobreposicao.png`)
1. **Malhas ao avesso.** Em `Assets/PipaVerse/Cenario/ReeloCity/Malhas/Caminhos.asset` as 11 malhas de trilha/ligação/contorno
   (`Trilha_Alameda_1`, `Trilha_bosque_circuito`, `Trilha_Oeste`, `Trilha_Sul`, `Trilha_Palco`, `Passeio_lago`, `Contorno_campo`,
   `Ligacao_lago_contorno`, `Ligacao_pavilhao`, `Ligacao_portao_lago`, `Ligacao_portao_norte`) e `Recortes/Trilha_Alameda_2.001_zf.asset`
   estão viradas do avesso: 100% dos triângulos do topo têm a face e a normal **para baixo** (ex.: Trilha_bosque_circuito 176/176,
   Contorno_campo 840/840) e as paredes da guia apontam para dentro (300/300). Os materiais `Piso_pedra_creme`/`Piso_borda_terracota`
   são de dupla face (`_Cull: 0`) e o Lit do URP não vira a normal da face de trás, então o topo aparece aceso "por baixo" = escuro,
   igual a uma sombra. (`Alameda_piso` e `Praca_palco` estão certas: topo para cima.)
2. **Malha em cima da outra (mesma altura).** O topo dessas trilhas está em y = 0,08, exatamente na altura do `Alameda_piso`.
   Onde a trilha entra na Alameda as duas brigam pela profundidade: a parte escura aparece e some em manchas que mudam com a
   câmera — a "sombra contornando" do vídeo. Áreas sobrepostas no mesmo plano: Trilha_Alameda_1 × Alameda 170 m²,
   Trilha_bosque_circuito × Alameda 108 m², Trilha_Alameda_2_zf × Alameda 10,8 m², e emendas trilha × trilha (Trilha_Alameda_1,
   Trilha_Sul, Trilha_Palco, Trilha_Alameda_2 × circuito do bosque 5–6 m² cada; Ligacao_lago_contorno × Contorno_campo 18 m²;
   Ligacao_pavilhao × Ligacao_portao_lago 3,75 m²). A Trilha_Alameda_2 já tinha passado pelo zfight_fix2 em 07/10, mas ficou sobra.

## Conserto (`tools/ue/rs/t20s_aplicar.cs`, só malhas, nenhuma mudança de cena)
- Desvirar as 12 malhas (ordem dos triângulos invertida, normal × −1, tangente.w × −1).
- Separar as alturas: a de cima fica; o topo da que está por baixo desce: circuito do bosque 0,07; Trilha_Alameda_1/2, Trilha_Sul,
  Trilha_Palco, Ligacao_lago_contorno 0,06; Ligacao_portao_lago 0,065; Ligacao_pavilhao 0,055 (Alameda_piso, Contorno_campo,
  Praca_palco 0,10 e a base `Caminhos` 0,04 não mudam). Degraus de 1–2,5 cm, escondidos sob a malha de cima.
- Antes: `antes/Caminhos.asset(.meta)`, `antes/Trilha_Alameda_2.001_zf.asset(.meta)` (desfazer = copiar de volta).

## Status: aguardando a vez na fila (FASE A) e a prova do coordenador (FASE B)
- 14:35 peguei a trava antes de ver a regra da fila justa. Devolvi às 14:40: parei o Play (a cidade nem carregou), o save voltou
  igual (era o 7a9c de teste que já estava no disco; não troquei save nenhum) e apaguei minha cópia dele. ProjectSettings
  modificados no git são de antes (09:33/14:21).
- FASE A (`agentes_12-11/t20_sombra_chao/aplicar.sh`, roda sozinho quando o t20 vira a 1ª linha da fila): sem Play, confere que
  Caminhos.asset ainda está igual ao `antes/`, roda `t20s_aplicar.cs` (só malhas; nenhum .cs do jogo e nenhuma cena mudam),
  confere a compilação, solta a trava e escreve "APLICADO <hora>" aqui embaixo.
- FASE B: `tools/ue/rs/t20_prova.cs` (dentro do Play já aberto, ~35 s): mede os triângulos de topo virados para baixo nas 12 malhas
  (antes 1376, tem que dar 0) e a altura do topo, e tira 4 fotos às 10h → `fotos/depois_*.png` + `fotos/prova.txt`.
  A malha é estática (static batching): o conserto só aparece num Play aberto DEPOIS do APLICADO.
- ANTES no Play: não houve (o método novo não abre Play antes de aplicar). A referência do antes são os quadros do vídeo
  (`videos/malha_em_cima_da_outra_parecendo_sombra_bugada_no_chao/quadros/`, ex. q_0008 e q_0015) e as medidas do disco acima.

- APLICADO 21:27 (t20s_aplicar.cs): "result":"Contorno_campo.001: topo p/ baixo 840->0, topo y 0.08 (igual) (0 vért.) | Ligacao_lago_contorno.001: topo p/ baixo 16->0, topo y 0,060 (36 vért.) | Ligacao_pavilhao.001: topo p/ baixo 16->0, topo y 0,055 (54 vért.) | Ligacao_portao_lago.001: topo p/ baixo 24->0, topo y 0,065 (84 vért.) | Ligacao_portao_norte.001: topo p/ baixo 16->0, topo y 0.08 (igual) (0 vért.) | Passeio_lago.001: topo p/ baixo 176->0, topo y 0.08 (igual) (0 vért.) | Trilha_Alameda_1.001: topo p/ baixo 24->0, topo y 0,060 (84 vért.) | Trilha_bosque_circuito.001: topo p/ baixo 176->0, topo y 0,070 (584 vért.) | Trilha_Oeste.001: topo p/ baixo 32->0, topo y 0.08 (igual) (0 vért.) | Trilha_Palco.001: topo p/ baixo 24->0, topo y 0,060 (82 vért.) | Trilha_Sul.001: topo p/ baixo 24->0, topo y 0,060 (82 vért.) | Trilha_Alameda_2.001_zf: topo p/ baixo 8->0, topo y 0,060 (78 vért.) | "
- Conferido no disco às 21:38: Caminhos.asset (md5 404d…, antes 9dcf…) com 0 triângulos de topo virados para baixo nas 12 malhas
  (antes 1376) e 0 pares de malha de chão no mesmo plano (< 5 mm) no Parque inteiro (antes eram 13 pares; o maior, Trilha_Alameda_1
  × Alameda, tinha 170 m²). Saí da fila.
- FALTA (FASE B, coordenador): rodar `bash rs.sh t20_prova.cs 60` dentro de um Play aberto DEPOIS das 21:27 → `fotos/depois_*.png` + `fotos/prova.txt`.

## Fase B (22:00) — veredito: **PROVA INVÁLIDA (só as fotos; os números passaram)** (avaliação 12/11, 23:xx)
- Números PASSARAM (fotos/prova.txt 22:05): 12/12 malhas lidas, triângulos de topo para baixo 0 (antes 1376); trilhas que entram na
  Alameda (y 0,080) ficaram em 0,055–0,070 → nada mais no mesmo plano.
- FOTOS: TODAS as fotos da fase B deste tópico mostram o rosto do Digo ("Esse é o Marreco..."), não o alvo: o Dialogo.LateUpdate (Scripts/Demo/Dialogo.cs:326-367) toma a Camera.main enquanto a fala está aberta, por cima do ConferirOlhar/CameraCinema. As 4 fotos depois_*.png não mostram o chão da Alameda — o efeito visual (a "sombra contornando") NÃO foi visto.
- Rodada 2: `tools/ue/rs/t20_prova2.cs` (mesma prova). A prova2 aborta se a fala continuar aberta, ainda desliga o Dialogo (e esconde o cartão) só durante as fotos, anota em cada foto onde a câmera estava e o ângulo do alvo ("FORA DO QUADRO" = foto não vale) e devolve o jogador em chão seco. Sem correção. `rodada2/ORDEM.txt`, `rodada2/prova.sh`.

## Fase C (00:00) — veredito: **PASSOU** (avaliação 13/11)
- Números (fotos/prova2.txt 00:23): 12/12 malhas, triângulos de topo virados para baixo 0 (antes 1376); trilhas que entram na Alameda em
  0,055–0,070 (Alameda 0,080) → nada no mesmo plano.
- Fotos válidas (alvo a 2–3° do centro): `fotos/r2_A_alameda_trilha1.png` e `r2_C_perto_curva.png` mostram o piso da Alameda e a trilha
  entrando nele uniformes, sem a mancha escura/alaranjada recortada que aparece no vídeo (quadro q_0008). Sem rodada 3.

## Fase D (01:45) — veredito: **PASSOU (veredito da fase C mantido)** (avaliação 13/11)
- Sem mudança desde a fase C (0/1376 topo virado, fotos `fotos/r2_A_alameda_trilha1.png`, `r2_C_perto_curva.png`).
