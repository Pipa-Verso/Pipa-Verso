# t02 rodada6-parado — parado/montar da BMX com o tênis do jogo (13/11/2026)

## Pedido
Fase F (Play 13/11): na pose_parado_bmx "o pé fica 22,1 mm ACIMA do pedal". O Eduardo autorizou corrigir as poses da bike
("t02 pode"). Conferir também o pé no CHÃO (z = 0) no parado e no montar, porque com o tênis a sola pode ficar uns 21 mm dentro do chão.

## O que a medição mostrou (no Blender, na malha, todos os quadros)
- **Os 22,1 mm não são defeito de contato.** No parado_bmx_APROVADA e no montar_bmx_APROVADA nenhum pé vai no pedal: os dois
  ficam no chão, porque a versão com um pé no pedal foi descartada em 05/10. A prova do Play mediu o pé esquerdo ao lado do
  Pedal.002, mas ele não pisa ali. Folga até o pedal: aprovada 72,6 mm, corrigida 62,2 mm. No montar, a menor é 23,2 mm (q32,
  passinho). Nada entra no pedal.
- **O defeito real é o tênis dentro do chão:** sola do Tenis_T2_M_unity a **−21,0 mm** (pé descalço a +0,4 mm) no parado inteiro
  e em todos os quadros de apoio do montar. A aprovada também pisava 2,4 mm dentro do chão já descalça (montar q31, tênis −33,5 mm).
- **O montar aprovado já tinha 5 juntas fora da lei:** punho_lat E +31…32° (q0–3), joelho D 153° (q19), joelho_rot D −54°
  (q20–29), quadril_abd D 62° (q22–23) e punho D −93° (q24–29). Além disso, a mão E entrava até 3,8 mm na manopla (q14–21).

## O que foi feito (`corrigir_tenis_chao.py`, `corrigir_bio_montar.py`; ações novas `*_TENIS1311`, as `_APROVADA` ficaram intactas)
1. O corpo inteiro sobe 21,39 mm. As pernas ficam com a mesma geometria (o pé mantém a mesma rotação no mundo) e as mãos ficam
   exatamente nas manoplas (braço refeito por IK, cotovelo do mesmo lado).
2. Pé a pé: onde ainda ficava abaixo de +0,3 mm (montar q31), o pé sobe por IK até +0,4 mm.
3. Montar, mão E × manopla (q14–21): a mão sai 1,3–4,1 mm pela face mais perto, e o braço é refeito por IK.
4. Montar, biomecânica (cada correção é a menor que resolve, com envelope suave no tempo):
   - q19: a perna D vai a 90% do caminho entre q18 e q20 (antes o joelho dobrava a 153° num quadro só).
     Abrir só o joelho batia o pé no quadro, por isso a interpolação.
   - pé D: gira em volta da canela até 18,8° (q15–34).
   - coxa D: aduz até 2,7° (q17–28).
   - cotovelos: giram em volta do eixo ombro–mão com a mão fixa, o D até 16,2° (q19–34) e o E até 11,2° (q0–8).

## Números DEPOIS (todos os quadros)
| | parado_bmx_TENIS1311 (61 q) | montar_bmx_TENIS1311 (46 q) |
|---|---|---|
| sola × chão z=0 (pé de apoio) | 0,40–0,41 mm | 0,35–0,41 mm (nenhum abaixo) |
| pé × pedal | não pisa; folga 62,2 mm | não pisa; folga ≥ 23,2 mm |
| mão × manopla | folga ≤ 3,66 mm, 0 dentro | folga ≤ 3,66 mm, 0 dentro (antes 3,8 dentro) |
| biomecanica.py | OK (0 fora) | OK (0 fora; antes 23 violações) |
| colisao.py membro×corpo | 0 mm | 0 mm |
| corpo × BMX (corpo_x_obj, por peça) | 0 pares; tubo 21,1 mm, selim 23,9 mm | 0 pares |
| tornozelo | +0,9° | −19,6…(lei −20) |

Quadril no JSON: parado 0,720 → 0,7414; montar 0,735 → 0,7564. O exportador reproduz as JSON de Resources com diferença 0.
Tremor (2ª diferença das juntas por quadro): igual ao da aprovada. A maior mudança é a perna D em q18, 339 contra 275 mm/q², porque
a passada fica um pouco mais rápida.

## Arquivos
- Blender (ABERTO, tocando `parado_bmx_TENIS1311` em laço por timer de 30 fps; trava do Blender solta):
  `D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\bike_genies_parado_tenis_APROVAR_2026-11-13.blend`.
  Também tem `montar_bmx_TENIS1311` (bike: `montar_bmx_bike_APROVADA`). O chão de referência `Chao_z0_ref` está na coleção Ref_Unity_t02.
- Fotos em zoom: `rodada6_parado/fotos/`. Parado: cada pé ANTES/DEPOIS, mãos, joelhos, tornozelos, pescoço/cotovelos, virilha×selim.
  Montar: fases q0, 6, 12, 19, 23, 28, 31, 36 e 40, pés no chão, mãos q2/q20/q26, perna q19, pé q23 e pescoço.
  Folhas de contato: `folha_parado.png`, `folha_montar.png`, `folha_zoom.png`.
- Unity (NÃO copiado): `rodada6_parado/unity/pose_parado_bmx.json`, `pose_montar_bmx.json`. Cópia das atuais em `antes/`.
- `aplicar.sh`: só depois do "aprovado" e com a trava do Unity. Confere so_play com play=False, copia, confere com cmp, faz Refresh
  e conta os error CS. Desfazer: `bash aplicar.sh desfazer`.

## Status
AGUARDA APROVAÇÃO DO EDUARDO no Blender. Sem Unity, sem Assets, sem commit.
Observação para a prova do Play: o critério "pé ≤ 8 mm do pedal" não vale no parado, porque os dois pés ficam no chão. O que se mede
ali é a sola × chão.
