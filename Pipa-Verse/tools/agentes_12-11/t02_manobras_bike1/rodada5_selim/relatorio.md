# t02 rodada5-selim: selim mais alto e pedalar SENTADO da BMX com o tênis (13/11/2026)

## Pedido
`pose_pedalar_sentado_bmx` (pedalar devagar, ≤ 5 m/s). Com a bunda no selim, tirar o pé de dentro do pedal levava o joelho a 150° e
o tornozelo a −23°, fora da lei. Decisão do coordenador: opção (a), subir selim e canote pelo tubo nas 4 BMX.
**O Eduardo APROVOU às ~11:50 ("Ta aprovado o que ta aberto no blender agora").**

## Na hora do "aprovado" a versão na tela já era a final?
**Sim.** A ação final `pedalar_sentado_bmx_SELIM1311` foi gravada às 11:46 e conferida às 11:46. O selim estava em 13,5 cm desde o
começo dessa geração. Às 11:49 o canote passou a esticar pelo próprio eixo, e não mais pelo eixo do tubo. Os dois eixos diferem 0,52°,
e a ponta do canote mudou ≤ 1,3 mm, o que não se vê. Isso foi feito para o Unity receber uma escala exata, sem erro.
Entre 11:50 e 11:51 o viewport ficou em closes e, por alguns segundos, com o avatar escondido, por causa das fotos do canote.
O arquivo em si já estava final. Depois disso não mudou nada: só salvei e fechei.

## A medida certa NÃO era 2,8 cm (medido)
- Selim +2,8 cm (a 10,8 cm do original): o sentado volta ao estado da aprovada antiga, com o joelho a 144° (já fora da lei: 140°).
- Para o joelho ficar na lei com o tênis, o selim precisa ficar a **13,5 cm do original pelo tubo, ou seja, +5,5 cm sobre o atual**
  (a 13,0 cm ainda dava 140,4°).

## Feito (Blender: `Animacoes/Blender/bike_genies_selim_APROVAR_2026-11-13.blend`, salvo; Blender fechado; trava solta)
- **Selim e canote das 4 BMX** (`selim_tubo.py`): o selim desliza pelo eixo do tubo e fica 13,5 cm acima do original na vertical.
  O canote estica 2,82x no próprio eixo a partir da base, com a mesma grossura. A base fica 1,1 mm dentro do topo do tubo do quadro.
  A ponta encaixa no selim: 12 vértices dentro da fixação, 1,97 mm. Nada flutua e não há buraco. Ver as fotos `canote_*.png` (4 ângulos).
- **Ação `pedalar_sentado_bmx_SELIM1311`** (gerador `pedalar_sentado_selim.py`, que é o `pedalar_sentado_bmx_APROVADA_fonte.py` com
  estas mudanças, rodado em etapas por `passo.py`):
  - o quadril acompanha o selim;
  - o tronco inclina +2,5/+2/+2° (31,3/25,8/21,4) para as mãos alcançarem as manoplas com o cotovelo dobrado (antes faltavam 14–17 mm);
  - contato do pé feito com o tênis `Tenis_T2_M_unity` contra a malha real do pedal (`medir_pe_pedal.py`);
  - bunda × selim medida na malha (`bunda_selim.py`);
  - a bacia balança de lado (até 5,3 mm à esquerda e 7,9 mm à direita), suave, para a coxa não raspar no bico do selim. Abrir o joelho
    para fora foi descartado porque fazia o joelho girar 46–51° (joelho_rot);
  - altura da bunda suavizada no tempo (variação de 1,7 a 4,8 mm por volta, sem tranco).
  - A `_APROVADA` antiga continua intacta no arquivo.

## Números (todos os 37 quadros; `conferencia_sentado_SELIM1311.json`)
| item | ANTES (aprovada antiga, com o tênis) | DEPOIS (SELIM1311) |
|---|---|---|
| biomecânica (`biomecanica.py`) | FORA: joelho 142–144° | **OK**, joelho máx. 139,3°, tornozelo −18,0° |
| PÉ×PEDAL (malha do tênis) | −21,9 a −34,5 mm (dentro) | **0,0 a 0,85 mm** |
| bunda × selim | 0,2–5,7 mm, coxa 2,4 mm dentro | **0,16 a 0,95 mm, nada dentro** (bunda e coxas) |
| mão × manopla | ≤ 3,65 mm | **≤ 3,66 mm, 0 dentro** |
| membro × corpo (`colisao.py`) | 0 | **0** |
Pescoço, punho e cotovelo dentro dos limites. O pé no alto do ciclo fica com a ponta para baixo, no mesmo estilo das aprovadas (em pé/sprint).

## Parado e montar com o selim novo
- `parado_bmx_APROVADA`: folga do corpo ao selim 34,1 → **50,5 mm**. `montar_bmx_APROVADA`: 27,5 → **52,2 mm** (q39). Nada encosta.
  Fotos: `parado_q00_selim_E/tras.png`, `montar_q00/q39/q45_selim_E.png`.
- Em pé `pedalar_bmx_PEDAL1311`: folga 21,9 → 6,0 mm. Continua OK.

## ATENÇÃO, coordenador: o selim mais alto ENTRA no corpo em outras ações APROVADAS (`impacto_selim_*.json`)
Medi corpo × selim na malha, quadro sim quadro não, em todas as ações da BMX que estão no arquivo:
| ação | selim 8 cm (hoje) | +2,8 cm | +5,5 cm (aprovado agora) |
|---|---|---|---|
| sprint `pedalar_bmx_sprint_PEDAL1311` | 0,3 mm | 11,2 mm dentro | **20,4 mm dentro** |
| bunny hop `bmx_bunnyhop_PEDAL1311` | 0 | 16,8 | **38,2** |
| backflip, double/hop barspin, endo, half cab, hop 180/360, no/one footer, one hander, nose manual, tabletop, truckdriver | 0 (folga 1,8–4,9) | 14–19 | **35–43** |
| seat grab / superman seat grab (mão no selim) | 0 | 15 / 12 | **33 / 31** (a mão fica 3 cm abaixo do selim) |
| peg wheelie / wheelie andando | 0 | 3 / 8 | **14 / 13** |
| fakie, manual, track stand, hang five, hitchhiker, parado, montar, em pé | — | OK | OK |
Essas ações foram feitas com o selim a 8 cm. Se o selim do Unity subir, elas mostram a coxa ou a bunda dentro do selim.
Antes de aplicar, é preciso decidir com o Eduardo: refazer sprint, bunny hop e as 18 manobras com o selim novo, ou outra saída.
Obs.: as manobras também têm o pé descalço no pedal (o tênis entra ~2–3 cm), como na rodada5_pose.

## Unity: PREPARADO, NÃO aplicado (sem Assets, sem Unity)
- `unity/pose_pedalar_sentado_bmx.json`: mesmo exportador das aprovadas (`rodada5_pose/exportar_pose_json_original.py` + dedos).
  Prova: a `_APROVADA` reexportada bate com a de Resources (diferença 0,000001; `unity/teste_aprovada/`). 37 quadros, mesmos ossos.
- Modelo da bike: os prefabs `Objetos/BMX/BMX_<cor>.prefab` são desempacotados. Cada peça tem o próprio transform no prefab, e só a
  malha vem do FBX. Por isso **não precisa reexportar o FBX** (a malha não muda). Só mudam o localPosition/Rotation/Scale de Seat e
  Iron Bar nos 4 prefabs. As cenas (`Cenas/ReeloCity.unity`, `Gerado/Cidade/ReeloCity.unity`) não têm override dessas peças
  (procurei os fileIDs). `Bicicleta.PECAS_AZUL` não usa o selim.
  Valores em `unity/selim_unity.json`. Com os valores do selim atual, a conversão reproduz exatamente o prefab de hoje.
  Erro de TRS = 0 mm, porque agora o canote estica no próprio eixo.
- `t02_selim_aplicar.cs`: aplica nos 4 prefabs (LoadPrefabContents → SaveAsPrefabAsset). O aplicar.sh copia o script para `ue/rs` e
  roda pelo rs.sh.
- `aplicar.sh`: exige `.trava_unity` e `so_play` com play=False e compilando=False. Guarda a cópia do antes em `antes/unity/`
  (json + 4 prefabs), copia e confere com cmp, aplica e confere y 0.8052865 nos prefabs, faz o Refresh, espera compilando=False e
  conta os `error CS`. Desfazer: `bash aplicar.sh desfazer`.
- Não aplicar antes de decidir o impacto acima. Depois de aplicar, a prova no Play = `rodada5_pose/prova.sh` andando a 4,5 m/s.

## Arquivos
- Blender: `D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\bike_genies_selim_APROVAR_2026-11-13.blend`. Abre tocando
  `pedalar_sentado_bmx_SELIM1311`, quadros 0–35. As peças da BMX_Azul tocam as ações da sentada. As ações de peça da PEDAL1311
  ficaram desligadas, mas existem no arquivo (`<peça>Action.021`).
- Fotos (zoom, por fase q0/q9/q18/q27): `rodada5_selim/fotos/sentado_qNN_peE/peD/bunda_E/bunda_tras_baixo/geral.png`, mais `canote_*`,
  `parado_*` e `montar_*`.
- Scripts: `selim_tubo.py`, `pedalar_sentado_selim.py`, `passo.py`, `teste_e.py`, `bunda_selim.py`, `impacto_selim.py`, `fotos.py`.
  Parâmetros finais em `parametros_sentado.json`.
- Antes: `antes/pedalar_sentado_bmx_APROVADA_fonte.py`, `antes/selim_pelo_tubo_bmx.py`.

## Status
APROVADO pelo Eduardo no Blender (~11:50). Exportação preparada e NÃO aplicada. Bloqueio para aplicar: o selim +5,5 cm entra 20–43 mm
no sprint, no bunny hop e em 18 manobras aprovadas (decisão do coordenador/Eduardo). Sem Unity, sem Assets, sem commit.
