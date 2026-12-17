# T24 — Grafite bugado na pista de skate (23/11/2026)

Pedido: "Esse graffite ta errado, pode remover ele." No vídeo: "Olha esse bug aqui".

## Qual grafite é e onde fica
- Arte "Junk the Funk" (vermelha com contorno verde): `Environment/Shops/Shared/Textures/Rodas/Pixacoes_7.png`, material `MAT_Pix_7.png`.
- É uma peça (submalha 2, um quadrado de 1,6 × 1,2 m) do objeto `SM_Pix_PISTA_SkateReelo`, dentro do FBX `Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx`. Esse objeto também tem as pixações 3, 5 e 9, que **ficaram**.
- Ele está colado na face do caixote (ledge), e as três pistas usam o mesmo FBX. Por isso o defeito estava nas três:
  - Laje Nova (a do vídeo, com as casas coloridas ao fundo): `Lojas_Rodas/PF_pista_skate_laje`, face em x = -67, z = 236,2 a 237,8.
  - Vila: `PF_pista_skate_vila`, face em z = -85, x = 65,2 a 66,8.
  - Centro: `PF_pista_skate_centro`, face em z = 384, x = 412,2 a 413,8.

## Causa
O quadrado do grafite veio assim do modelo da pista (FBX de 17/10). Ele vai de 0,4 m abaixo do chão até 0,8 m de altura, mais alto que o caixote. Por isso a parte de cima ficava solta no ar, para fora da quina. Não foi a otimização O12: o FBX e o `SM_Pix` nunca mudaram. Em 12/11 o t01 trocou só as malhas do concreto (`_lateral`).

## O que foi feito (tirar = apagar)
- A geometria do grafite foi apagada; nenhum material foi trocado. Foi criada `Models/SM_Pix_PISTA_SkateReelo_sem7.asset`, uma cópia da malha sem a submalha do MAT_Pix_7 e sem os 4 vértices dela (16 vértices passaram a 12; 4 submalhas passaram a 3). As 3 instâncias usam essa malha, com a lista de materiais sem o MAT_Pix_7.
- O concreto (a parede do caixote), o metal, os postes e o FBX não foram tocados.
- Isso foi feito na fonte `Cenas/ReeloCity.unity` e no núcleo `Gerado/Cidade/ReeloCity.unity`. A pista fica no núcleo e não está em nenhuma das 1085 cenas de setor.
- A marca `Gerado/Cidade/geracao.json` foi acertada para a fonte nova, porque os setores estavam em dia antes. Não foi preciso regerar. Isso ficou registrado em `tools/agentes_2026-11-12/regerar_pendente.txt`.
- Ferramentas: `tools/ue/rs/t24g_apagar.cs` (modos seco/aplicar), `t24g_inspecionar.cs`, `tools/pedidos_2026-11-22/t24_grafite/t24g_play.cs` e `play.sh`.
- Cópias de antes: `tools/pedidos_2026-11-22/t24_grafite/antes/` (fonte, núcleo e geracao.json).

## Prova no Play por setores (save de teste; original devolvido com md5 5e2f9d40… e cmp ok)
- `achar` no Play: a pista carrega `SM_Pix_PISTA_SkateReelo_sem7` com os materiais `MAT_Pix_9, MAT_Pix_5, MAT_Pix_3`.
- Fotos em `production/qa/evidence/pedidos_2026-11-22/t24_grafite/`:
  - `t24_depois_laje_a.png`: a pista do vídeo, com o caixote sem grafite e a face inteira.
  - `t24_depois_vila_b.png` e `t24_depois_vila_perto.png`: Vila, de frente e de perto, no ângulo do vídeo.
  - `t24_depois_centro_a.png`: Centro.
  - `t24_depois_vila_a.png`: o lado de trás.

## Observações
- Quando as cenas foram salvas (00:43), o editor regravou `ProjectSettings/QualitySettings.asset`: `antiAliasing` passou de 4 para 0 em relação ao HEAD. Não mexi nisso por causa da regra do ProjectSettings. O coordenador deve conferir antes do commit.
- Sem commit e sem build.
