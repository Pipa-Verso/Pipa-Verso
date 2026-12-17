# P01c — Remada e andar do skate refeitos no Blender, com o TÊNIS do jogo e EMENDAS sem tranco (23–24/11/2026) — AGUARDA APROVAÇÃO DO EDUARDO

**Estado (24/11, 13:50):** as quatro ações `_v2` passam no conferidor (`conferir.py`): `xl_remar PASSA`, `xl_remar_entra PASSA`,
`xl_remar_sai PASSA`, `xl_andar PASSA`. Nada foi ao Unity, nada gravado em `PipaVerse-Unity63/Assets`, sem commit, sem build.
**Falta levar a saída final ao arquivo de aprovação**: ela está pronta e medida na cópia de trabalho leve
(`APROVAR_skate_remada_2026-11-23_trabalho_leve.blend`, gravada às 13:50); o arquivo de aprovação ainda tem a saída das 10:19
(gravado às 10:19:56). Isso se faz na janela de memória que o coordenador abrir (cerca de 10 minutos: `leve_devolver_3.py`,
`finalizar.py`, medir as 4 ações no arquivo de aprovação, fotos, tabelas, print). Só depois disso se pede a aprovação do Eduardo.
O Blender está FECHADO (decisão do coordenador por causa da memória); para ver: `ABRIR_PARA_APROVAR.bat`.

## Histórico curto de 24/11
- 00:07: o PC desligou no meio da medição; nada se perdeu (arquivo de aprovação das 23:14 e cópia leve das 00:06 abriram inteiros).
- 09:25–10:19: emendas levadas ao arquivo de aprovação e remedidas; corrigido o tranco laço → saída.
- 10:30–11:10: duas tentativas na saída que foram DESCARTADAS: pouso do pé direito no q9 (o pé esquerdo passava a arrastar até
  18 mm por quadro) e pés cravados por IK (tornozelo −21,8°, torção 84,7°, tênis 12,4 mm dentro do shape).
- 11:20–13:50: decisão final do coordenador (a saída não pode ser PIOR que a aprovada em arrasto e aceleração; não se refaz a
  coreografia) e ajuste mínimo da saída, descrito na seção 7.
- A vigia de memória criou `tools/.PARAR_MEMORIA` várias vezes (09:52, 10:01, 10:08, 10:26, 11:30, 13:26); em todas salvei e
  fechei o meu Blender e só reabri com o alerta apagado e memória livre suficiente. Nenhum trabalho se perdeu.

## O que abrir
`Animacoes/Blender/APROVAR_skate_remada_2026-11-23.blend` (cópia de `skate_genies.blend`; os dois originais não foram tocados).

| Clipe do jogo | Aprovada (intacta: 0,007–0,008 mm de diferença para a 1ª medição) | Nova, ao lado |
|---|---|---|
| laço da remada (`pose_skate_remar.json`) | `xl_remar_APROVADA` | `xl_remar_v2` (+ `xl_remar_v2_skate`) |
| entrada da remada | `xl_remar_entra_APROVADA` | `xl_remar_entra_v2` (+ `_skate`) |
| saída da remada | `xl_remar_sai_APROVADA` | `xl_remar_sai_v2` (+ `_skate`) |
| andar no skate | `xl_andar_APROVADA` | `xl_andar_v2` (+ `_skate`) |

Cada `_v2` tem a ação do corpo e a do shape (`_skate`); as duas andam juntas. No arquivo também existem `xl_ollie_v2` e
`xl_nollie_v2` (+ `_skate`), começo do P01d de ontem, interrompido pela mudança de ordem: são rascunho, não fazem parte desta
entrega e nenhuma ação `_APROVADA` foi alterada.

{SEC1}

## 2. Resultado com tênis (todos os quadros, na malha) — as quatro ações passam
Laço e andar: medidos no arquivo de aprovação às 10:15. Entrada e saída: medidas na cópia leve às 13:49 (a entrada é a mesma do
arquivo de aprovação; a saída é a final). `conferir.py` → `conferir.json`.

{CRITERIOS}
"Antes" = ação aprovada com o mesmo tênis. "Tênis × shape" = a menor entre a folga vertical sobre o tampo e a distância real
malha × malha. O tornozelo mais dobrado da saída é −19,95° (quadro 6, pé esquerdo), dentro do limite de 20°.

Sobre o tremor da saída: no clipe aprovado a saída começava com o pé direito já parado, 21–25 cm longe de onde o laço o
deixava, e a freada inteira era o salto da emenda (35,3 cm/q²). Agora a pose é contínua e o pé direito freia NO AR nos cinco
primeiros quadros da saída; a maior aceleração de qualquer osso dentro da saída é 4,8 cm/q² (ponta do pé direito), abaixo do
pico do próprio laço (5,4). O joelho direito da entrada tem 8,1 (era 7,9 no aprovado): é o joelho subindo para tirar o pé do shape.

{SEC3}

{SEC4}
- **Emendas (24/11):** perto de cada emenda todos os ossos e a altura do quadril são misturados com o clipe vizinho, e o shape
  passa a seguir o tornozelo de apoio (seção 6). Por isso quadril, tronco e cabeça mudam nos quadros de emenda; fora deles
  ficam como no aprovado.

Skill `3d-games`: o que ela traz de aplicável é o princípio de colisão ("formas simples para a física, malha só onde precisa").
Aqui a lei do projeto pede medida na malha: conferência por BVH da malha deformada e correção por cinemática, com suavização
no tempo para não criar tremor.

## 5. Andar no skate (`xl_andar_v2`) — o que foi corrigido, e só isso
| Defeito do aprovado (com tênis) | Antes | Depois |
|---|---|---|
| Mão/braço esquerdo dentro do tronco | 92 vértices somados, até 3,5 mm | **0** |
| Mãos/braços dentro das coxas | 3.840 vértices somados, até 13,8 mm | **0** (pior folga +3,2 mm) |
| Tênis dentro do shape | até 28,3 mm | **0** |
| Tênis × shape (os dois são apoio) | dentro | **0,3–0,7 mm** nos 300 quadros |
| Triângulos cruzando shape/rodas | 92.378 | **0** |
| Biomecânica / torção | 0 fora / 10,3° | 0 fora / 11,0° |
| Tremor / laço | nenhum / 0,01 mm | nenhum (maior aceleração 0,4 cm/q², na mão esquerda, igual ao aprovado) / 0,01 mm |

Como: tornozelos sobem a sola e assentam no shape; braços giram no ombro em curva suave. As pernas não foram abertas (folga
141,6 mm). O tornozelo esquerdo fica parado no ponto (−39, −176) mm do shape nos 300 quadros. O andar não foi refeito hoje:
é o mesmo da cadeia de ontem (gravado no arquivo de aprovação às 09:25 de hoje) e foi remedido às 10:15.

## 6. Emendas entre os clipes — pose igual nos dois lados, sem tranco, sem pé escorregando
**Como o jogo emenda:** o `Skate.cs` encaixa cada clipe pelo SHAPE (`skate_<nome>.json`). Por isso a medida é em relação ao
shape: posição de cada osso no último quadro de um clipe contra o primeiro do seguinte (salto de pose) e a aceleração
quadro anterior → quadro da emenda → quadro seguinte (tranco de velocidade), comparada com o maior pico que o mesmo osso já tem
dentro dos dois clipes. `emendas_medir.py` → `emendas_medidas.json`. Emendas medidas: andar q299 → entrada q0; entrada q14 →
laço q0; laço q25 → saída q0 (`Q_SAI_REMADA = 25` no `Skate.cs`); saída q20 → andar q0; laço q41 → laço q0.

{EMENDAS}
**Metas do pedido:** pés ≤ 2 mm → **0,0 mm**; joelhos e quadril ≤ 5 mm → **0,0 mm**; sem tranco de velocidade → em nenhuma
das cinco emendas algum osso acelera mais do que já acelera dentro dos próprios clipes; no aprovado a emenda acelerava 12 a
35 cm/q².

**Pé de apoio no mesmo lugar do shape** (tornozelo sobre o shape, mm; x = de lado, y = ao longo do shape):

| Clipe | Tornozelo esquerdo, aprovado | Tornozelo esquerdo, v2 |
|---|---|---|
| andar | x −40…−39, y −179…−168 | **x −39, y −176 nos 300 quadros** |
| entrada | x −113…−82, y −145…−82 | **x −39, y −176 nos 15 quadros** |
| laço | x −57…−40, y −3…40 | **x −39, y −176 nos 42 quadros** |
| saída | x −135…−85, y −252…−147 | x −39, y −176 nos q0–1; do q10 em diante o apoio é o tornozelo direito, parado em (−38, 90), o ponto dele no andar; o pé esquerdo sai de cima do shape, pisa e termina na pose do andar |

No aprovado o pé de apoio estava em quatro lugares diferentes do shape (de −252 a +40 mm ao longo dele): era isso que fazia o
corpo pular 4–28 cm na troca de clipe. Agora é o mesmo ponto, o do andar, e o pé de apoio não escorrega em nenhum quadro.

**Como foi feito** (`emendas_lib.py`, `e1_fontes_trilhas.py`, `e2_exato.py`, `limite_final.py`, `reparo.py`):
1. O shape segue o tornozelo de apoio: a ação `_skate` de cada clipe tem a posição do shape por quadro.
2. Perto de cada emenda a pose de partida é misturada com a do clipe vizinho (rotações de todos os ossos e altura do quadril);
   depois de gerado, o quadro da emenda recebe exatamente a pose do vizinho e a diferença é diluída nos quadros ao lado.
3. **Laço → saída:** no laço o pé direito passa por cima do shape a 10 cm/quadro; na saída ele assenta. A perna direita da
   saída continua o movimento do laço freando, com o pé NO AR nos quadros 1–5 (3–6,5 mm acima do shape) e pouso no q6.
   Aceleração na emenda, tornozelo / ponta / joelho direitos: 8,0 / 10,0 / 8,2 (23/11) → **4,3 / 5,3 / 4,5 cm/q²** (picos de
   dentro dos clipes: 6,2 / 5,4 / 6,9).
4. O limite do tornozelo é reaplicado de forma contínua no tempo (`limite_suave_sai.py`) e `reparo.py` confere quadro a quadro
   tênis × shape (sobe o que cruzou, desce o apoio que ficou acima de 1 mm).

**Nada regrediu nas quatro ações:** a tabela da seção 2 foi medida depois das emendas, no arquivo de aprovação.

## 7. Saída: arrasto dos pés não pior que no clipe aprovado
**Critério (coordenador, 24/11):** a troca de base da saída (os dois pés andando encostados no shape) existe no clipe que o
Eduardo aprovou e não se refaz. A `xl_remar_sai_v2` não pode ser PIOR que a `_APROVADA`: em cada quadro em que o tênis está em
contato (≤ 1 mm do shape neste quadro e no anterior), o tornozelo e a bola do pé andam em relação ao shape no máximo o que
andam no aprovado + 1 mm, e no total no máximo o total do aprovado + 3 mm; aceleração de cada osso ≤ o maior entre o pico do
aprovado e 5,4 cm/q². O `conferir.py` reprova a saída sozinho se isso estourar.

**Como estava a saída das 10:19 por esse critério:** pior que o aprovado em 30 medidas de quadro — pé direito freando encostado
no shape nos q1–5 (até 60 mm por quadro contra 8,6), pé esquerdo nos q2–10 (até 15,7 contra 4,4), bola do pé direito nos
q13–19 e pé esquerdo nos q17–19. Causa: o shape passou a seguir um pé de cada vez, o que concentrava a troca de base em menos quadros.

**Ajuste mínimo aplicado** (sem refazer a coreografia; `trilha_otima.py` calcula fora do Blender, `saida_ajuste.py` aplica):
- o pé direito freia no ar nos q1–5 (arco de 6 mm) e pousa no q6;
- a posição do shape por quadro é corrigida em até 25 mm, em curva suave, zero no q0 e no q20 (as emendas não mudam);
- o tornozelo de cada pé é deslocado no plano do shape por IK: até 26 mm no esquerdo (q4–18) e até 19 mm no direito (só
  até o q8), e o pé gira em volta da normal do shape até 3,4° (esquerdo) e 16,9° (direito, q9–16), com o joelho acompanhando;
- acerto fino: shape até 2 mm (`saida_ajuste_p2.py`) e calcanhar 0,05–0,3° em 9 quadros (`pitch_fino_sai.py`, `pitch_fino_e.py`).

**Resultado, quadro a quadro (mm por quadro em relação ao shape; "no ar" = tênis a mais de 1 mm do shape):**

{DESLIZE}
Maior diferença v2 − aprovado em um quadro: tornozelo E +0,7, bola E +0,6, tornozelo D +0,8, bola D +0,9 mm (tolerância +1).
Somas em contato: todas menores que as do aprovado. Demais critérios da saída depois do ajuste: seção 2.

**As outras três ações pelo mesmo critério (informado; o critério foi posto para a saída):**
- **Laço:** tornozelo esquerdo parado (0,0 mm; aprovado 106,5 no total); a bola do pé esquerdo gira sobre o shape 87,3 mm no
  total (aprovado 122,3), mas em 7 quadros (q1–3, 30, 37, 38, 41) anda mais que o aprovado, até +5,7 mm.
- **Entrada:** tornozelo esquerdo parado; a bola do pé esquerdo anda 102,9 mm no total (aprovado 65,5) e até +15,8 mm num
  quadro (q2–5, 8, 9); o pé direito no q1 anda 19,7 contra 9,3. Joelho direito 8,1 cm/q² (aprovado 7,9).
- **Andar:** nenhum quadro pior; a bola do pé direito soma 49,1 mm contra 44,1 (5 mm a mais em 300 quadros, 2 acima da tolerância do total).
Nessas três o shape segue o tornozelo esquerdo, e o giro do pé fica todo na bola. O mesmo ajuste da saída serve para elas
(`trilha_otima.py` + `saida_ajuste.py`); não foi feito porque o critério valia para a saída.

{SEC7}

## 8. P01d — só preparado, nada executado no Blender
Por ordem do coordenador o P01d ficou parado; o que existe é só script e medida de leitura, em `tools/pedidos_2026-11-23/p01d_manobras/`:
- `medir_38.py` e `medidas/antes_*.json`: as 38 ações `_APROVADA` de skate medidas com o tênis (só leitura).
- `resumo_38.py` → `resumo_38.md` / `resumo_38.json`: as 38 precisam de versão nova (a sola de 21 mm fica dentro do shape em
  todas); torção acima de 36° em `vm_impossible` (41,0°), `xl_ollie_ar` (39,0°) e `xl_ollie_pop` (55,2°); `xl_frear` com perna
  dentro da outra (11,3 mm).
- `gerar_p01d.py` e `rodar_p01d.py`: gerador derivado do `gerar_v2.py` (sola a partir do quadril, normal do shape por quadro,
  assento automático, braço só onde há vértice dentro). **Ainda não foi rodado.**
- Nenhuma `_v2` das 20 ações foi entregue. Executa-se depois que o Eduardo vir a remada.

## 9. Fotos com tênis (viewport, `view_context=True`), refeitas em 24/11 às 10:16 no arquivo de aprovação
Pasta `production/qa/evidence/pedidos_2026-11-23/p01c_remada/`: 442 fotos soltas (`antes_*` / `depois_*`), **42 folhas**
"antes em cima, depois embaixo", `tela_final_blender.png` e `janela_blender_parada.png`.
**As 42 folhas desta versão foram abertas e olhadas**, mais os dois prints da tela. Das 42, 19 saíram byte a byte iguais às
das 09:27 (11 delas eu já tinha olhado naquela geração; as outras 8 olhei agora) e 23 mudaram (as 11 da saída, as 7 da entrada
e 5 do laço) e foram olhadas de novo.
Versões anteriores, guardadas para comparação: `antes_das_emendas/` (23/11, 23:14), `antes_do_ajuste_laco_saida/` (24/11,
09:27) e `descalco_versao_anterior/`.
- Laço (13): `folha_remar_lado_a/b`, `_frente_a/b`, `_cima_a/b`; pés `folha_remar_zfrente`, `_zlado`, `_ztras`, `_zbaixo`
  (q1, 3, 26, 30, 32, 35, 39); quadril, joelhos e mãos `folha_remar_juntas_zfrente`, `_zlado`, `_ztras` (q6, 26, 33, 35, 38).
- Entrada (7): `folha_entra_lado`, `_frente`, `_cima`, `_zfrente`, `_zlado`, `_ztras`, `_zbaixo`.
- Saída (11): `folha_sai_lado`, `_frente`, `_cima`, `_zfrente`, `_zlado`, `_ztras`, `_zbaixo` (q0, 1, 2: os quadros da emenda
  com o laço) e `folha_sai_pes_zfrente`, `_zlado`, `_ztras`, `_zbaixo` (pés no shape, q5, 12, 13, 16, 18, 20).
- Andar (11): `folha_andar_lado`, `_frente`, `_cima`; pés `folha_andar_pes_zfrente`, `_zlado`, `_ztras`, `_zbaixo`
  (q0, 100, 200); mãos `folha_andar_maos_zfrente`, `_zlado`, `_zladoE`, `_ztras` (q0, 112, 150, 299).
- O que se vê: antes, tênis um dentro do outro (q1, 3, 30, 32, 39 do laço), sola afundada no shape e no chão, pernas cruzadas
  no q35 e mão afundada na coxa; depois, vão visível entre os tênis, pé de empurrar passando por fora do shape, sola em cima
  do shape e do chão, mãos por fora. Na saída q0–2 o pé direito chega de ponta sobre o shape (é a pose do laço no q25) e
  assenta. Postura de lado igual à aprovada. Não vi malha distorcida em quadril, joelhos, tornozelos, punhos nem ombros.
  A vista de cima mostra pouco (a cabeça cobre os pés); a que mostra o vão é a `zfrente`.

## 10. Limitações reais
- O tênis medido é o padrão do guarda-roupa (`Tenis_T2`). Os outros calçados da loja têm outra forma; a folga de 22 mm do
  gerador é a margem para eles, mas não foram medidos um a um.
- O servidor MCP do Blender não conectou nesta sessão; o código foi mandado direto ao add-on MCP do Blender aberto (porta
  9876; o protocolo real do add-on 1.0.3 é `{"type":"execute","code":...}` terminado em `\0`).
- As emendas dependem de o jogo usar as ações `_skate` novas (o shape segue o pé). No Unity o `Skate.cs` também assenta o pé
  pela sola em tempo de execução; depois de exportar é preciso medir no Play.
- A cópia de trabalho leve tem laço, entrada e saída iguais aos do arquivo de aprovação; o andar dela recebeu um retoque de
  0,2° em 2 quadros que não foi adotado. O arquivo de aprovação é o que vale; `leve_andar.py` iguala a cópia se ela for usada de novo.

## 11. Scripts (`tools/pedidos_2026-11-23/p01c_remada/`)
- `calcar.py` (tênis), `gerar_v2.py` (gerador), `rodar_remar.py`, `rodar_entra_sai.py`, `rodar_andar.py` (parâmetros).
- Emendas: `emendas_lib.py`, `e1_fontes_trilhas.py`, `e2_exato.py`, `limite_final.py`, `reparo.py`, `emendas_medir.py`,
  `emendas_diag.py`, `diag_ls.py`, `torn_exato.py`. `suave_ls.py` foi uma tentativa de hoje que estourou o limite do tornozelo
  (21–28°) e a torção (40°); não foi usada e nada dela ficou gravado.
- Ordem completa no arquivo leve: `sh cadeia4.sh e1_fontes_trilhas.py rodar_andar.py rodar_remar.py rodar_entra_sai.py
  e2_exato.py limite_final.py reparo.py` (para se existir `tools/.PARAR_MEMORIA`; grava a cópia leve a cada passo); depois, com
  o arquivo de aprovação aberto, `leve_devolver.py` (ou `leve_devolver_3.py`) e `finalizar.py`.
- Medidas: `medir_lib.py`, `medir_antes.py`, `medir_depois.py`, `medir_depois_es.py`, `medir_andar.py`, `medir_andar_v2.py`,
  `conferir.py`, `pente_fino.py`, `tabelas.py`, `rel_partes.py`; saídas em `medidas/*.json`, `conferir.json`,
  `emendas_medidas.json`, `pente_fino.json`, `pente_fino.md`, `tabelas.md`, `cadeia_*.txt`.
- Fotos e tela: `fotos_lib.py`, `fotos_remar.py`, `fotos_es.py`, `fotos_sai_pes.py`, `fotos_andar.py`, `folha.py`,
  `folhas_todas.py`, `finalizar.py`, `tela.py`, `janela.ps1`, `estado.py`, `fechar.py`, `mcp_send.py`.

## 12. Próximos passos (fora desta tarefa)
1. **Aprovação do Eduardo** das quatro ações `_v2` no Blender (aberto e parado, PID 1592).
2. Depois do "aprovado" (outra tarefa, com a trava do Unity): renomear para `_APROVADA`, exportar corpo e shape com
   `tools/skate_anim/exportar_xl_unity.py`, tirar o remendo `AfastarPes()` do `Skate.cs` (`aplicar_pes.py`) e medir no Play.
3. P01d: rodar o que está preparado (seção 8).

## 13. Tabelas por quadro (avatar calçado, antes → depois, medidas de 24/11 às 10:15)
"Folga pernas" = menor distância entre a malha de um tênis/canela e a da outra perna (negativo = dentro).
"Braço×perna" = menor distância de braços e mãos às pernas e tênis (negativo = dentro).
"Tênis × shape" = menor entre a folga vertical e a distância real (valores negativos no "antes" = sola abaixo do tampo);
"fora" = o tênis não está sobre nem perto do shape.

