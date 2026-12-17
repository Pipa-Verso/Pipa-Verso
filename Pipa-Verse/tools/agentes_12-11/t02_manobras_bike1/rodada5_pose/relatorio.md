# t02 rodada5-pose — pé dentro do pedal da BMX (13/11/2026)

## Pedido
Fase E (Play): o sapato entrava 5,4–6,0 mm no Pedal.002 pedalando e no bunny hop. Lei do Eduardo (CLAUDE.md item 5): nada entra
em nada (≤ 1 mm). Eduardo autorizou corrigir a pose aprovada no Blender ("t02 pode").

## AVISO sobre o "Pedal aprovado"
O coordenador repassou "Pedal aprovado" quando o arquivo de aprovação estava aberto. Nessa hora o arquivo tinha só as ações
aprovadas ANTIGAS, mais o tênis do jogador ligado ao esqueleto. **Nenhuma correção estava pronta ainda.** As ações corrigidas
(`*_PEDAL1311`) foram feitas depois, e o Eduardo **ainda não as viu**. Diferenças que ele vai notar: o corpo inteiro fica 2,8 cm
mais alto, e no sprint e no bunny hop os joelhos abrem até 19,5° quando a coxa passa pelo selim.

## Causa (medida no Blender, a mesma geometria do Unity)
- Os geradores aprovados (`pedalar_bmx_APROVADA_fonte.py`, `pedalar_sentado_…`, `…_sprint_…`, `bmx_bunnyhop_APROVADA_fonte.py`,
  função `folga_sola`) encostavam a sola do pé DESCALÇO do corpo `Default` num topo ESTIMADO do pedal (centro + 11,5 mm).
- No jogo, o jogador usa o tênis `ReeloWear/Tenis_T2` (save 5e2f: `Tenis_T2_M`, `Assets/PipaVerse/AvatarProprio/ReeloWear/Malhas/Tenis_T2_M.asset`).
  A sola dele fica **21 mm abaixo** da sola do pé descalço (AABB do asset: y mín −0,021; no Blender, z mín do tênis −21,0 mm contra
  +0,5 mm do pé). Por isso o pedal ficava **inteiro dentro da sola**: 20–37 mm de sobreposição vertical em todos os quadros das 4 poses.
- A prova do Unity marcou só 5,4–6,0 mm porque mede a distância até a face do pedal mais perto, e isso tem teto na metade da
  espessura do pedal (8,4 mm). Com essa mesma medida, o Blender dá os mesmos números do Unity (sentado 3,9–5,3 mm, bunny 7,3 mm), o
  que confirma que a geometria é a mesma.
- Para medir no Blender, o tênis `Tenis_T2_M` foi trazido de `Roupas/Quebrada/Tenis_QuebradaStore.blend` e ligado ao `Genies`. O
  esqueleto `Esq_M` é idêntico ao `Genies` (cabeças dos ossos iguais até 0,1 mm).

## Como medi (`medir_pe_pedal.py`)
PÉ×PEDAL na MALHA (tênis + pé do corpo) contra o SEU pedal (E = `Pedal`, D = `Pedal.001`), em todos os quadros, por dois métodos:
(1) vértice do tênis dentro do casco convexo do pedal; (2) grade de 4 mm sobre o topo do pedal, com raio de cima para baixo até a
face mais baixa do tênis. O método 2 pega a face da sola atravessada pelo pedal, que o método 1 não pega.
Resultado em mm: + = folga, − = dentro. Mão×manopla = menor distância da malha da mão até `Grip`/`Grip.001`, mais a profundidade.
Biomecânica: `tools/animacao/biomecanica.py`, todas as juntas em todos os quadros. Colisão membro×corpo: `tools/animacao/colisao.py`.
Corpo×bike: `colisao.corpo_x_obj`, mais a profundidade vértice a vértice nos dois sentidos (coxa no selim e selim na coxa).

## O que foi feito (`corrigir_pe_pedal.py`, cópias `<ação>_PEDAL1311`; as `_APROVADA` ficaram intactas no arquivo)
1. Em cada quadro, o **corpo inteiro sobe** o quanto os pés precisam: média dos dois pés, suavizada no tempo, 26–37 mm. Assim as
   pernas ficam com a mesma geometria da aprovada. As mãos ficam exatamente onde estavam nas manoplas (braço refeito por IK, cotovelo
   do mesmo lado) e os dedos não mudam.
2. Cada pé é acertado na malha (laço sobe/desce) até ficar 0–1 mm acima do topo do pedal, com a mesma rotação no mundo.
3. **Sprint** (a bike balança ±6°) e **bunny hop** (agachamento): a coxa ou a bunda já entravam no selim na aprovada (sprint 6,5 mm,
   selim dentro da coxa 34 mm; bunny 20 mm na bunda). Correção: o joelho abre suavemente para fora (sprint até 19,5°, bunny até
   3,8°), o quadril vai 6–10 mm para o lado oposto ao selim no sprint, e sobe mais 4–9,5 mm no agachamento do bunny.
4. **Bunny hop**: o pescoço já vinha −95° na aprovada (q10–11; lei −90°). Foi levado a −89,5° com transição suave (q5–16).
Primeira tentativa, descartada: subir só o pé. O joelho foi a 150° e o tornozelo a −23° (fora da lei).

## Números (todos os quadros; detalhe quadro a quadro em `pe_pedal_por_quadro.json`)
| ação (arquivo do Unity) | PÉ×PEDAL ANTES (mm) | PÉ×PEDAL DEPOIS (mm) | tornozelo depois | joelho máx | mão×manopla | corpo×selim | biomecânica |
|---|---|---|---|---|---|---|---|
| em pé `pose_pedalar_bmx` | −20,2 a −34,9 (dentro) | **0,0 a 0,8** | −19,1…(+) ✔ | 134,8° | folga ≤ 3,65, dentro 0 | 0 | OK |
| sprint `pose_pedalar_bmx_sprint` | −20,2 a −36,5 | **0,0 a 0,8** | −18,7° ✔ | 134,1° | ≤ 3,65 / 0 | ≤ 0,26 mm | OK |
| bunny hop `pose_bmx_bunnyhop` | −21,8 a −35,2 | **0,3 a 1,0** | −19,6° ✔ | 124,5° | ≤ 3,65 / 0 | ≤ 0,2 mm | OK (pescoço corrigido) |
| sentado `pose_pedalar_sentado_bmx` | −21,9 a −34,5 | **NÃO corrigida** (ver abaixo) | — | (144° já na aprovada) | ≤ 3,65 / 0 | bunda 6,6 mm dentro já na aprovada | FORA já na aprovada |
Colisão membro×corpo (`colisao.py`): 0 mm em todos os quadros das 3 corrigidas.
Corpo×bike: em pé 0 pares. Sprint e bunny ficam com alguns pares de triângulos que se cruzam só de raspão no selim (sprint q4–5 e
q22–23, bunny q11), profundidade ≤ 0,26 mm. Na aprovada eram 626 e 1342 pares, com até 34 mm.

## Pedalar SENTADO: BLOQUEADO (decisão do Eduardo). É a pose do Unity a 4,5 m/s (W normal).
- Com a bunda no selim, subir os pés 22–35 mm leva o joelho a 150° e o tornozelo a −23° (lei: 140° e −20°).
- Subir o corpo junto deixa a bunda flutuando 9–28 mm acima do selim.
- A aprovada já estava fora da lei: joelho 144° em q0–36 e bunda 6,6 mm dentro do selim.
- Opções para o Eduardo:
  - **(a)** subir o selim/canote pelo tubo ≈ 2,8 cm, do mesmo jeito do `selim_pelo_tubo_bmx.py`. Isso mexe no modelo da BMX (4 FBX)
    e precisa conferir parado e montar (o selim fica a 27,5 mm do corpo no parado).
  - **(b)** usar o pedalar em pé também devagar.
- Até ele decidir, `pose_pedalar_sentado_bmx.json` fica como está.
- **A prova do Play "pedalando a 4,5 m/s" vai continuar mostrando o pé dentro**, porque essa velocidade usa a sentado.

## Outro achado (fora desta tarefa, para o coordenador)
Toda pose feita no `Default` descalço com o pé no chão (parado/montar da BMX, andar etc.) deixa o tênis do jogador **21 mm abaixo do
chão**, a não ser que algum código suba o corpo. Procurei em `AvatarProprio/*.cs`, `Avatar/*.cs` e `Pedalar.cs` e não achei
ajuste de sola para o jogador; o `PesNoChaoNpc` é só dos NPCs.

## Arquivos
- Blender de aprovação (salvo; Blender fechado e trava solta): `D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\bike_genies_pe_pedal_APROVAR_2026-11-13.blend`.
  Abre tocando `pedalar_bmx_PEDAL1311`. Tem também `pedalar_bmx_sprint_PEDAL1311` (bike: `bmx_balanco_sprint_APROVADA`) e
  `bmx_bunnyhop_PEDAL1311` (bike: `bmx_bunnyhop_bike_APROVADA`; pedais parados = quadro 9 do ciclo). O tênis do jogo está na
  coleção `Ref_Unity_t02` (`Tenis_T2_M_unity`, material cinza só para ver).
- Fotos em zoom do pé no pedal, ANTES e DEPOIS, cada pé: `rodada5_pose/fotos/`
  - em pé e sprint: q0, q9, q18, q27 (`empe_q09_E_depois.png` …);
  - bunny hop: q0, q11 agachado, q15 decolando, q19 no ar, q24, q31 pouso (`bunny_q19_E_depois.png` …).
- Unity (NÃO copiado para Assets): `rodada5_pose/unity/pose_pedalar_bmx.json`, `pose_pedalar_bmx_sprint.json`, `pose_bmx_bunnyhop.json`.
  Feitos com o MESMO exportador das aprovadas (`Animacoes/CMU/exportar_pose_json.py`, que tinha sumido do disco e foi recuperado do
  git 77bf09ba4 → `exportar_pose_json_original.py`, + dedos). Prova do exportador: as aprovadas reexportadas batem com as de
  Resources (diferença máx. 0,000001; `teste_exportador/`). `bmx_bunnyhop_bike.json` não muda.
- `rodada5_pose/aplicar.sh`: só com a trava do Unity. Confere `so_play` play=False, guarda a cópia do antes em `antes/`, copia os 3
  JSON e confere com `cmp`, faz Refresh (`estado.cs`), espera `compilando=False` e conta os `error CS` (deve dar 0). Desfazer:
  `bash aplicar.sh desfazer`.
- `rodada5_pose/prova.sh` (cópia da `rodada5/prova.sh`, mede pé×pedal na malha no Play): rodar num Play NOVO depois do aplicar.
  Nos pulos deve dar dentro ≤ 1 mm. Cuidado: essa prova mede até a face mais perto, que tem teto de 8,4 mm.
- Scripts: `medir_pe_pedal.py`, `corrigir_pe_pedal.py`, `conferir.py`, `fotos.py`, `exportar_unity.py`.

## Status
- em pé, sprint e bunny hop: **corrigidas e conferidas no Blender**. Aguardam o Eduardo VER a versão corrigida (o "aprovado" foi
  dado antes dela existir). Prontas para o coordenador aplicar.
- sentado: **BLOQUEADO** (decisão do selim, ver acima).
- Sem Unity, sem Assets, sem commit.
