# Checklist para o Eduardo aprovar — 9 itens de 06/12 (~20:10)

Nada foi corrigido ainda. Detalhes técnicos: resultado_pipa_jogador.md, resultado_npc.md, resultado_visual.md.

| # | Defeito | Causa achada | Correção proposta | Prova no jogo compilado |
|---|---|---|---|---|
| 1 | Pipa some em 3ª pessoa | Confirmado na sua foto (linha 44 m, altura 38,6 m = pipa a 61° acima de você). Não some: a câmera de 3ª pessoa só olha até 20° para cima (CameraRig.cs:177), a pipa alta fica acima da borda da tela | Câmera sobe o quanto precisar para a pipa ficar sempre dentro do quadro | Log "pipa dentro da tela" 100% num voo de 60 s + fotos em 10/30/56 m |
| 2 | Recolher: não enrola, câmera trava | (a) a câmera perde o alvo no estado "Recolhendo" (Jogo.cs:472) e congela; (b) toca a pose "mão sobre mão" em vez da pose de girar o carretel (Jogo.cs:723); (c) recolhe a 15 m/s, rápido demais para a mão enrolar | Câmera segue a pipa até a mão; tocar a pose de girar já aprovada, com o giro preso à linha; recolher a 3 m/s (decidido) | Rajada de fotos 3ª e 1ª pessoa no recolher, zoom nas mãos; Biomecânica nos quadros |
| 3 | Tirar o jogar bola | Painel "Bora entrar? Jogar com eles" (PeladaPES.cs:337) | Não abrir mais o painel; NPCs seguem jogando | Foto no campinho sem o painel, NPCs jogando |
| 4 | Disputa: corta ao soltar, ciclo corta/pega, pipa voa longe, rótulo sem pipa, linhas invisíveis, poucas pipas | Em 29/11 o limite de altura do corte foi desligado: toda linha que cruza corta em 4 s, mesmo a 3 m do chão (CombateLinha.cs). A pipa enroscada é jogada para 35% da linha do NPC (Pipa.cs:1084). A cortada vai no vento inteiro. Rótulo de metros não testa se a pipa está escondida atrás de casa (MetrosPipa.cs:130). Linha a 22% de opacidade | Sua regra: só corta acima de 30 m (jogador e NPCs). Pipa cortada cai perto (distância ∝ altura × vento). Sem pulo ao enroscar. Rótulo só com a pipa visível. Linha mais visível (mesma grossura) | Log de cada corte com altura (0 abaixo de 30 m); rajada soltando no meio da turma da Arena; contagem de pipas no ar (meta ≥20 de 26) |
| 5 | Calçada com espinhos | CONFIRMADO (fotos no jogo compilado em provas_item5/, mesmo lugar da sua foto: calçada da Arena nas ruas das esquinas sudoeste e noroeste). É a borda da malha da calçada da Arena (Bairro_Arena/Calcada_externa.001, malha Calcada_externa_T1) feita em degraus nas diagonais: em cada degrau fica uma pequena parede escura de 23 cm (do piso a 0,15 m até −0,08 m) aparecendo como triângulo escuro. Achados ~100 degraus (ex.: x 207–309, z −81 a −99; x 210–273, z 66–127). Não são os pinos de ferro (balizadores), que aparecem inteiros em outra rua | Refazer a borda dessa calçada lisa (sem degraus) e tirar as paredinhas internas que ficam viradas para dentro da calçada, sem mudar o tamanho da calçada | Fotos no mesmo lugar (e5_sudoeste_a, e5_sudoeste_zoom) sem nenhum triângulo |
| 6 | Manchas na camisa | Manchas escuras nas costas e na manga (sua foto). Causa mais provável: a pele do corpo atravessa a camisa na pose da bike (o recorte da pele embaixo da roupa foi medido com o corpo parado; folga de só 2,5 cm atrás). Única causa ainda não fotografada no jogo: 1º passo da correção é foto na bike com essa camisa para confirmar | Recortar a pele coberta pela camisa com folga maior, conferindo na pose da bike | Fotos de trás e de lado na bike, zoom |
| 7 | Cenário some na bike | Não é o streaming: é o "horizonte de silhuetas" (29/11). Uma face enorme da caixa de uma arquibancada passa colada na câmera e cobre tudo | Mesmo conserto do item 8 | Fotos pedalando o mesmo trecho, nenhum quadro chapado |
| 8/9 | Paredão azul | Mesmo "horizonte de silhuetas": cada prédio grande vira uma caixa opaca cor de névoa. A estátua do Digo e as arquibancadas da Arena viraram caixas gigantes | Consertar o horizonte (é recurso nosso, não se desliga): caixa transparente e leve, sumindo de perto, sem faces coladas na câmera, sem a estátua, as arquibancadas e as coberturas | Fotos no gramado da Arena olhando a estátua e a arquibancada; pedalar a rua da Arena sem nenhum quadro chapado |
| 10 | Muro invisível em volta da cidade (pedido 06/12) | Hoje nada impede o jogador de andar até a borda do mapa e cair | Paredes invisíveis (só colisão, sem malha visível) contornando a cidade inteira por fora, altas o bastante para bike/carro/pulo/escalada não passarem, sem cortar rua, praia ou lugar jogável; e, por segurança, se o jogador cair abaixo do chão volta para o último ponto seguro | Fotos/log no jogo compilado: jogador andando e de bike contra o muro em 4 lados, não passa; log de quantas paredes e o contorno |

## Decisões do Eduardo (06/12)
1. Regra do corte: só corta acima de 30 m de LINHA (o número em cima da pipa), para jogador e NPCs.
2. Recolher: nem tão rápido nem tão devagar → 3 m/s (16 m em ~5 s; 50 m em ~17 s), carretel girando visível com a pose de girar.

## Depois de aprovado
Corrigir 1–10 (autorizado 06/12), fora do Play e com a trava; provas no jogo compilado; compilar uma vez só com tudo (postes/fios zerados, Hall, malhas vazias, Addressables) e vigia até o fim.

## Teste no Play do Unity63 — 06/12, 21h50–22h40 (antes de compilar)

| Item | Medida no Play | Resultado |
|---|---|---|
| 1 | `[CAM3P]` voando e recolhendo em 3ª pessoa: 50 amostras, telaY entre −0,02 e 0,58 (limite 0,80) | passou: 100% dentro |
| 2 | `[RECOLHER]`: pose `pose_i14_girar`, 3,00 m/s, 5,43 voltas/s (= 3 ÷ 2π·0,088 m). Câmera 1ª pessoa: antes saía pelo topo (vp.y 1,04, pipa chegando por cima da cabeça a ~38°/s); corrigido em CameraRig (pipa presa a 0,8 do meio-campo) → vp.y máx. 0,87 | passou depois da correção |
| 3 | `[Pelada] jogador no campinho: modo jogar desligado`; painel não abre; moradores jogando | passou |
| 4 | 95 cortes no Play, 0 com linha abaixo de 30 m. Arena: antes 7–11 de 26 no ar (0,23 corte/s × ciclo 83 s = 19 sem pipa); com o limite criança×criança (1 a cada 40 s por 120 m, lei de Little) → **25 de 26** no ar. Avoada: queda refeita pela conta (T = H/queda + τ·(1+v0/queda)); 30 m: T 8,8 s × medido 8,6 s, D 23,8 × 22,9 m | passou depois da correção |
| 5 | 4 malhas sem buraco/parede interna (conferir.py: 0 buracos abertos, área +0,17/+0,32 %, contorno igual); setores refeitos na compilação | fotos no .exe |
| 6 | A mochila do jogador (MochilasGenies) vinha encaixada no corpo nu: 117 vértices dentro do moletom, até −11,2 mm. MochilaSobreRoupa (camada de fora, 8 mm, 4 passes) → parado 0; na bike (parada e 4 fases pedalando) no máx. 2 a menos de 1 mm | passou depois da correção |
| 7/8 | `[Horizonte] prismas=1766 excluidos=56` (estátua do Digo e arquibancadas fora), transparente | fotos no .exe |
| 10 | `[Muro] paredes=32 perimetro=5672m`; raios batem no muro em x=1088, x=−540, z=740, z=−468 e a 250 m de altura; jogador posto fora → `[Muro] resgate … pontoSeguro=sim` | passou |

Save do Eduardo copiado antes de cada Play e conferido com cmp depois (4 arquivos idênticos).

## Provas pedidas pelo CQ — 06/12, 22h50–23h40 (Play do Unity63)

| Item | Prova | Resultado |
|---|---|---|
| 1 | Pipa a 61° (±4°, balançando) com 10, 30, 44 e 50 m de linha (50 = linha máxima), começando por um salto de 5°→61° num quadro. Antes: 2 amostras fora (telaY 1,21 e 1,25) porque a suavização (4/s) atrasava; e nas fotos a pipa ficava embaixo do painel "Réelo Rubi" (HUD vai até 0,83 do meio-campo). Corrigido em CameraRig: trava dura depois da suavização (0,78) e margem 0,65 | **116/116 dentro**, telaY −0,40…0,74; fotos `i1_3p_10/30/44/50m.png`, pipa e rótulo abaixo do HUD |
| 2 | Biomecânica (porta da `biomecanica.py`) ao vivo no avatar do jogador, só nos quadros com `pose_i14_girar` | **738 quadros, 23 616 medidas, 0 fora** |
| 2 | Rajada do recolher (3 m/s, pose de girar): de frente (câmera de retrato do jogo) com zoom nas mãos, e em 1ª pessoa | mão de baixo apoia o carretel, indicador gira o tambor (muda de lugar quadro a quadro); 1ª pessoa mostra mão + carretel embaixo e a pipa no céu (`i2_maos_*`) |
| 4 | Rótulo: pipa da turma presa atrás do palco da Arena + outra no céu aberto | `Ocultos=1`; a de trás **sem rótulo**, a do céu com "60 m" (`i4_rotulo_atras_de_casa.png`) |
| 4 | Linhas: 40 s na Arena | 24–26/26 no ar; 18 899 amostras de pipa no ar, **0 sem linha**, alfa 1,00 |
| 4 | Enrosco (Pipa.Embolar, a 0,5–2,9 m do nó) | antes **73–163 cm de pulo num quadro**; corrigido (a corda começa na distância real e encurta a 4 m/s): **0 cm** nos 5 casos |
| 5 | Guias da quadra_8 e da beira do Parque | o agente mediu de novo: **não são serrilhadas** (a contagem antiga contava pedaços de lado reto cortados pela grade de 4 m); os 11 recuos da beira do Parque são de projeto (entradas e cantos simétricos). Fotos no .exe |

Erros de sonda encontrados e descartados (não são do jogo): `FindFirstObjectByType<AvatarJogador>` pegava um morador (há ~100 na cena; o do jogador é o campo `avatarJogador` do Jogo); teleporte para y=0 na Arena caía embaixo do gramado (campo a 3,1 m).
