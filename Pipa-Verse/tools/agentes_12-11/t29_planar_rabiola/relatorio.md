# t29 — Planar sem rabiola (12/11/2026)

## O que o Eduardo pediu
Vídeo `C:\Users\Usuário\Desktop\Planar rabiola.mp4`. A fala dele: "Quando a gente está planando, vamos tirar essa rabiola, porque ela buga lá.
Então, aquela mais bugada, eu acho que não é necessário ter ela nesse modo de planar aqui. Pode crer? Ficou da hora."
O pedido: no planar, a pipa grande não mostra mais a rabiola. O resto do planar fica como está.

## Causa (onde procurei)
- No vídeo, em `videos/planar_rabiola/quadros/q_0002.jpg` (cópia em `fotos/antes_video_q0002_rabiola_esticada.jpg`), os laços da rabiola
  aparecem esticados na horizontal, uns 6 m para trás da pipa do planador.
- Essa rabiola vem do `Planador.cs`: `AtualizarRabiola()` (linha 282) cria uma `Rabiola` (classe em `Pipa.cs:1621`) presa no objeto
  `PipaPlanador`. Ela foi colocada em 17/10. A função é chamada em um único lugar, `PipaNoQuadro` (linha 320).
- Procurei "rabiola"/"Rabiola" em todos os Scripts. Nenhum outro código põe rabiola na pipa do planador. A pipa normal (`Pipa.cs`, campo
  `rabiola`, linha 149) é um objeto à parte e já fica guardada durante o planar, porque `podePlanar` exige `!pipa.InWorld`.

## O que fiz (1 linha, Planador.cs)
- Troquei a chamada `AtualizarRabiola();` (Planador.cs:320) por um comentário com a fala dele. Com isso, a pipa do planador nunca cria
  a rabiola: ela deixa de existir, não fica só escondida.
- A rabiola da pipa normal (Pipa.cs) não mudou e volta com a pipa ao soltar de novo (F).
- Não mexi em mais nada do planar: voo, poses, pegar/guardar, textura e mãos ficaram iguais.
- Antes de mexer: `antes/Planador.cs` (md5 4272311bf16ea15e0b31e430c2de3294). O `aplicar.sh` também guarda uma cópia
  `antes/Planador_na_hora_HHMM.cs` na hora de aplicar.
- `aplicar.py` relê o arquivo do disco, troca só aquela linha (mantém BOM/CRLF) e aceita `desfazer`. Testei numa cópia: aplica, a
  segunda vez não faz nada e o desfazer volta ao arquivo idêntico.

## Comandos (coordenador)
- FASE A (sem Play, < 2 min, só compila): `bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t29_planar_rabiola/aplicar.sh"`
  Ele usa a trava `travas/Planador.cs` e desfaz sozinho se aparecer error CS no Planador.cs. Com 0 erros, escreve "APLICADO <hora>" aqui.
- FASE B (Play já aberto, com a cidade): `cd "D:/Pipa Verse/Pipa-Verse/tools"; bash rs.sh t29_prova.cs 60`. Leva cerca de 40 s.
  O resultado sai em `fotos/prova_log.txt` (procure as linhas `PLANAR: ... → OK`, `PIPA NORMAL: ... → OK` e `FIM`).
  Passos da prova:
  1. Põe o jogador 28 m acima de onde ele está, e o planador começa sozinho pela queda.
  2. A cada 0,25 s, mede a rabiola na pipa do planador (esperado: 0).
  3. Tira as fotos `depois_1_pegando_sem_rabiola.png`, `depois_2_planando_sem_rabiola.png` e `depois_3_planando_sem_rabiola.png`.
  4. Depois do pouso, solta a pipa normal e tira `depois_4_pipa_normal_com_rabiola.png`. Se a pipa equipada for uma das pipas-modelo,
     a cauda é a do próprio modelo (CaudaFisica), como antes.
  5. Guarda a pipa e devolve o jogador ao lugar. Não mexe no save.
  Se o jogador estiver embaixo de uma laje ou teto, teleporte antes para a rua (`bash tel.sh ...`).

## Status
APLICAR + PROVAR (coordenador). Medição ANTES pelo vídeo: rabiola presente e esticada no planar. DEPOIS: falta rodar a prova acima.
- APLICADO 19:13 (Planador.cs: chamada AtualizarRabiola() trocada por comentário; 0 error CS)
- APLICADO 19:43 (Planador.cs: chamada AtualizarRabiola() trocada por comentário; 0 error CS)
- APLICADO 19:51 (Planador.cs: chamada AtualizarRabiola() trocada por comentário; 0 error CS)

## Fase B (22:00) — veredito: PROVA INVÁLIDA
A prova `t29_prova.cs` rodou às 22:03 (`fotos/prova_log.txt`).
- Resultado: "FALHOU: o planador não começou em 4 s (podePlanar=True)". A posição inicial era **−112,0; −1,4; −252,9, dentro do lago**
  (herança do t04/t11), com o diálogo do Digo aberto. Subir 28 m acima da água não iniciou o planador. Não houve nenhuma amostra da
  rabiola e nenhuma foto. A prova não mediu o pedido.
- Código: o patch continua em Assets. No `Planador.cs`, a chamada `AtualizarRabiola();` na `PipaNoQuadro` virou comentário; só sobra a
  definição da função, na linha 282.
- **Rodada 2:** `tools/ue/rs/t29_prova2.cs` (0 erros):
  - fecha o diálogo e põe 11 h;
  - leva o jogador à praça seca e aberta (385,8; 65,3) e confere que ele não está nadando e que não há teto até 40 m;
  - só então sobe 28 m e espera até 6 s pelo planador;
  - log `fotos/prova2_log.txt`, fotos `fotos/prova2_depois_*.png`.

  Comandos: `rodada2/ORDEM.txt`.

## Fase C (00:00) — veredito: PASSOU
A prova `t29_prova2.cs` rodou às 00:44 (`fotos/prova2_log.txt`), da praça seca (385,8; 65,3), com o diálogo fechado.
- **Planar:** o planador começou na hora (pose_pegar_pipa → pose_planar) e planou 7,3 s, descendo de 30,6 m a 3,6 m. Foram 26 amostras
  com **0 rabiolas na pipa do planador** (`rabiolaCampo=null`, `rabiolasAtivas=0`) → OK.
- **Pipa normal de volta:** estado Voando, `rabiolaDeLacosVisivel=True` → OK (rabiola de volta).
- Fotos:
  - `fotos/prova2_depois_2_planando_sem_rabiola.png`: planando sob a pipa grande, sem rabiola;
  - `fotos/prova2_depois_4_pipa_normal_com_rabiola.png`: pipa normal no ar com a rabiola de laços.
- **Status: FEITO E VISTO NO PLAY.** Sem rodada 3.
