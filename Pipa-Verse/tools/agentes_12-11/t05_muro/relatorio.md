# t05 — Muro do bloco alto da Vila (12/11/2026)

**Pedido do Eduardo:** "Precisa fechar o muro desse bloco, esse muro é onde fica a parte mais alta da vila, precisa só fechar esse buraco ai."
Foto: `tools/agentes_12-11/imagens/t05_muro.png`. É de noite, ele está de bike na avenida do norte (a que tem canteiro) e à esquerda aparece o muro alto com o buraco.

## Onde fica e qual era a causa
- **Lugar.** É a avenida do norte da Vila (z ≈ −125, canteiro em z ≈ −126). A "parte mais alta da Vila" é o **patamar 13**: um bloco com x −40..40, z −110..−79,4 e 13 m de altura.
  Achei o lugar pelo minimapa e pela foto aérea `Resources/Mapa/foto_aerea.png` (FotoAerea.ParaPixel).
- **Objeto.** `ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n`.
  A malha é `Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset` e o mesmo arquivo serve de MeshCollider.
- **Causa (medida na malha lida do disco, com `malha.py` e `simular.py`).** O bloco do patamar 13 tem topo (y 13), as laterais x=±40 e o fundo z=−79,4.
  **Falta a face da frente, em z=−110**, que é a que dá para a avenida. São 80 × 13 m sem nenhum triângulo.
  Quem está na avenida vê por dentro do bloco até a face do patamar 9 (z=−79,5), 30 m atrás: é o "vazio de dentro do bloco" da foto.
  A face também não existe no HEAD do git, então ela nunca foi feita.

## O que foi feito
- **Script único** `tools/ue/rs/t05_muro_apl.cs`, com ARG simular ou aplicar. Ele acrescenta só essa face na mesma malha:
  - x −40..40, y 0..13, z −110, normal −z;
  - o mesmo material de pedra, porque é o mesmo renderer;
  - o mesmo mapeamento das outras faces voltadas para −z: UV u=x, v=y, tangente (1,0,0,−1);
  - corte em x=38,456 para casar com o vértice que já existe na aresta do topo, então não fica fresta em T.
- **Colisão.** O MeshCollider usa a mesma malha e é reatribuído. O bloco fica fechado: topo, 4 lados e base.
- **Segurança do script.**
  - Aborta se a malha, o colisor ou o transform não forem os esperados, ou se a cena estiver com mudança de outro.
  - Pode rodar de novo sem estragar nada: se a face já existir, ele não faz nada.
  - Termina com SaveScene.
- **Cópias de antes** em `tools/agentes_12-11/t05_muro/antes/`: `Vila_Patamares_pedra.asset`, o `.meta` e `Vila_Patamares_pedra_HEAD.asset`.
- **O resto não muda.** Nenhum outro objeto e nenhuma outra face é alterado.

## Medição ANTES e DEPOIS (simulada fora do Unity, lendo a malha do disco)
Fiz uma volta inteira em volta da Vila com raios horizontais de 0,5 em 0,5 m em todas as alturas de cada face externa e de cada degrau dos patamares, contando só as faces da frente, como o PhysX.
O resultado está em `simulacao.txt`.

| Lado | ANTES | DEPOIS |
|---|---|---|
| NORTE, bloco 13 (o buraco) | **0/4160** | **4160/4160** |
| Norte patamar 9, laterais ±85, laterais do bloco ±40, sul, degraus 3/9/13, degrau x=12 | todos 100 % | sem mudança |
| Total | 19626/23816 | 23786/23816 |

Os 30 raios que sobram (SUL_degrau6) são uma abertura **de propósito** na frente do patamar 6 (z=8, x −66..−58, até y 5,7).
Ela fica do lado de dentro da Vila, e não na avenida. Parece ser a passagem de uma escada. Não mexi nela. Se o Eduardo quiser fechar também, o coordenador deve avisar.

O mesmo script mede de novo dentro do Unity, com Collider.Raycast, antes e depois, e grava em `apl_aplicar.txt`.

## Prova no Play (fase B, Play único do coordenador)
- `bash rs.sh t05_prova.cs 60`, e depois esperar a linha FIM em `tools/agentes_12-11/t05_muro/prova.txt` (cerca de 50 s). A prova:
  - lança raios de física da avenida contra o muro (x −39,5..39,5, y 0,5..12,5), que têm que parar em z=−110;
  - lança a cápsula do jogador contra o muro em 9 pontos, e ela tem que ser barrada;
  - tira 10 fotos em `tools/agentes_12-11/t05_muro/fotos/`: a vista do Eduardo de noite e de dia, de frente, do outro lado da avenida, as duas laterais do bloco, o fundo do bloco e a volta da Vila (laterais ±85 e sul);
  - devolve a hora e a posição do jogador no fim.
- **Precisa de um Play novo depois de aplicar.** A malha é estática e entra no static batching ao carregar a cidade.
- **Sem print ANTES no Play.** A trava estava com outros, e no método novo a aplicação vem antes do Play único.
  O ANTES está provado pela medição da malha (0/4160) e pela foto do próprio Eduardo.

## Observações
- A trava do Unity ficou com o t14 por mais de 25 min (11:05 → depois de 11:36). Não quebrei a trava.
- Não abri o Unity para gravar nada. Tudo foi preparado e simulado lendo do disco.

## Status
PRONTO PARA O LOTE: o comando está em `LOTE_status.txt` (linha t05). Ainda falta aplicar e falta a prova no Play único.

## Fase B (22:00) — veredito: **PROVA INVÁLIDA (só as fotos; os números passaram)** (avaliação 12/11, 23:xx)
- Números PASSARAM (prova.txt 22:07): raios da avenida contra o muro 1040/1040 param no muro (z −110) ou antes (10 numa picape do
  trânsito), furos 0; cápsula do jogador barrada 9/9. Como o raio de física não acerta face de trás, a face nova está virada para a avenida.
- FOTOS: TODAS as fotos da fase B deste tópico mostram o rosto do Digo ("Esse é o Marreco..."), não o alvo: o Dialogo.LateUpdate (Scripts/Demo/Dialogo.cs:326-367) toma a Camera.main enquanto a fala está aberta, por cima do ConferirOlhar/CameraCinema. As 10 fotos (t05_depois_*/t05_volta_*) não mostram o muro.
- Rodada 2: `tools/ue/rs/t05_prova2.cs` (mesma prova). A prova2 aborta se a fala continuar aberta, ainda desliga o Dialogo (e esconde o cartão) só durante as fotos, anota em cada foto onde a câmera estava e o ângulo do alvo ("FORA DO QUADRO" = foto não vale) e devolve o jogador em chão seco. Sem correção. `rodada2/ORDEM.txt`, `rodada2/prova.sh`.

## Fase C (00:00) — veredito: **PASSOU** (avaliação 13/11)
- Números (t05_muro/prova2.txt 00:21): raios avenida→muro 1040/1040 param em z −110, furos 0; cápsula do jogador barrada 9/9.
- Fotos válidas (alvo a 2–4° do centro em todas): `fotos/t05_r2_depois_frente.png` mostra o muro de 80 × 13 m inteiro e fechado (sem ver
  por dentro do bloco); `t05_r2_depois_vista_eduardo_noite.png` (mesma vista do print, de noite) mostra a face fechada à direita da avenida.
  O cartão "Clique para jogar" cobre o centro, mas o muro aparece inteiro em volta dele. Sem rodada 3.

## Fase D (01:45) — veredito: **PASSOU (veredito da fase C mantido)** (avaliação 13/11)
- Sem mudança desde a fase C (raios 1040/1040, cápsula 9/9, foto `fotos/t05_r2_depois_frente.png`).
