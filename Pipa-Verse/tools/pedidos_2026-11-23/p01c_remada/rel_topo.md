# P01c — Remada e andar do skate refeitos no Blender, com o TÊNIS do jogo e EMENDAS sem tranco (23–24/11/2026) — AGUARDA APROVAÇÃO DO EDUARDO

**Estado (24/11, 10:20):** pronto para o Eduardo ver. Nada foi ao Unity, nada gravado em `PipaVerse-Unity63/Assets`, sem commit, sem build.
O Blender está **ABERTO e PARADO** (PID **1592**, janela visível, um só) no arquivo de aprovação, **salvo às 10:19:56**
(`is_dirty` falso), com o avatar **calçado**, ação `xl_remar_v2` ativa, linha do tempo 0–41 e a vista nos pés no quadro 32.
Print da janela inteira, conferido: `production/qa/evidence/pedidos_2026-11-23/p01c_remada/janela_blender_parada.png`.
Depois desse print não toquei mais no Blender nem no arquivo. Ele só fecha se a vigia criar `tools/.PARAR_MEMORIA`
(o arquivo ocupa 3,0 GB no Blender; com o Unity do P07 aberto a memória livre fica em 7–9 GB e o alerta dispara abaixo de 6 GB).

Esta é a 4ª versão do relatório. A 3ª (23/11, 23:14) tinha as quatro ações calçadas, mas com salto de pose de 4–28 cm nas
emendas. Esta traz as emendas corrigidas e tudo remedido no arquivo de aprovação depois da queda do PC.

## O que aconteceu em 24/11 (queda do PC e memória)
- O PC desligou à 00:07 no meio da medição. **O que estava gravado, conferido abrindo os arquivos:** o arquivo de aprovação
  estava na versão das 23:14 (abre inteiro, 211 objetos, as quatro `_v2` sem a correção das emendas); a cópia de trabalho leve
  `APROVAR_skate_remada_2026-11-23_trabalho_leve.blend` (6 MB, gravada às 00:06) abre inteira e tinha as emendas até o passo
  `reparo.py`. Nada corrompido, nada precisou ser refeito do zero; faltavam as medidas e levar ao arquivo de aprovação.
- Remedi tudo e achei um tranco que a medição de ontem não acusava: na emenda laço → saída o pé direito chegava a 10 cm/quadro e
  parava seco (aceleração na emenda 8,0 / 10,0 / 8,2 cm/q² em tornozelo / ponta / joelho, acima do pico de dentro dos clipes,
  6,2 / 5,4 / 6,9). Corrigido hoje (seção 6).
- A vigia criou `tools/.PARAR_MEMORIA` três vezes com o meu Blender aberto (09:52, 10:01 e 10:08, sempre com o Unity do P07
  crescendo). Nas três: salvei, fechei o meu Blender (conferindo o PID), esperei o alerta sumir e reabri. Nenhum trabalho se
  perdeu; o `.blend` foi salvo depois de cada etapa que passou (09:25, 09:28, 10:09, 10:16, 10:19).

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

## 2. Resultado com tênis (todos os quadros, na malha, medido no arquivo de aprovação em 24/11 às 10:15) — as quatro ações passam
`conferir.py` → `conferir.json`: `xl_remar PASSA`, `xl_remar_entra PASSA`, `xl_remar_sai PASSA`, `xl_andar PASSA`.

{CRITERIOS}
"Antes" = ação aprovada com o mesmo tênis. "Tênis × shape" = a menor entre a folga vertical sobre o tampo e a distância real
malha × malha. O tornozelo da saída chega a −19,99° (quadro 14), dentro do limite de 20°.

O que mudou no tremor em relação à versão de ontem, e por quê:
- **Laço:** o pico do pé direito caiu de 14,9 para 6,2 (ontem estava em 13,3): a descida do pé para o chão ficou linear nos 2
  quadros antes da batida e o shape passou a seguir o pé de apoio.
- **Saída:** pé direito 1,1 → 4,2, ponta 1,1 → 5,2, joelho direito 1,0 → 4,7. No clipe aprovado a saída começava com o pé
  direito já parado, 21–25 cm longe de onde o laço o deixava: a freada inteira era o salto da emenda (35,3 cm/q²). Agora a pose
  é contínua e a freada do pé acontece dentro dos 2 primeiros quadros da saída, com no máximo 5,2. Somando emenda e clipe, o
  pior passou de 35,3 para 5,2.
- **Entrada:** joelho direito 7,9 → 8,1 (é o joelho subindo para tirar o pé do shape, do movimento original).
- As mãos da saída (0,8 → 2,2 e 1,2 → 2,0) acompanham os primeiros quadros do laço para não haver salto na emenda.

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
3. **Laço → saída (corrigido em 24/11):** no laço o pé direito passa por cima do shape a 10 cm/quadro; na saída ele assenta.
   A perna direita da saída agora continua o movimento do laço freando (fases 25,58 / 26,02 / 26,10 / 26,08 / 26,0 do laço nos
   quadros 1–5) e a diluição da pose ficou mais lenta (0,93 / 0,75 / 0,5 / 0,27 / 0,1). Resultado na emenda, tornozelo /
   ponta / joelho direitos: 8,0 / 10,0 / 8,2 → **4,2 / 5,2 / 4,4 cm/q²** (picos de dentro dos clipes: 6,2 / 5,4 / 6,9).
   O pé assenta 3 cm mais à frente e recua até o ponto de apoio nos quadros 3–6, encostado no shape (0,4–0,8 mm).
4. No fim, `limite_final.py` traz de volta ao limite os 2 quadros da saída em que a emenda exata tinha deixado o tornozelo
   direito 0,01–0,05° além de 20° (q14 e q16) e `reparo.py` confere quadro a quadro tênis × shape (sobe o que cruzou, e nos
   quadros 1–6 da saída desce o que ficou acima de 1 mm): 5 retoques de 0,3 a 0,9 mm, todos na saída.

**Nada regrediu nas quatro ações:** a tabela da seção 2 foi medida depois das emendas, no arquivo de aprovação.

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

