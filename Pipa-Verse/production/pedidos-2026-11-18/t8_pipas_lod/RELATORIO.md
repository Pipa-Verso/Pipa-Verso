# T8: LOD das 44 pipas-modelo (18/11/2026)

## Causa
- **As pipas-modelo já tinham LOD1 e LOD2** desde 28/10, gerados no Blender (`tools/historia/cap2/pipa/modelos_ref/exportar_unity.py`, decimate com proteção de borda e UV). Os 44 prefabs também já tinham LODGroup.
  - LOD1: 657 mil triângulos no total, **35 %** do LOD0. LOD2: 145 mil, **7,6 %**, sem as linhas da armação.
  - Os números já ficam dentro do alvo do pedido (25–35 % e 5–10 %). Por isso **não refiz os modelos no Blender**. O LOD0 aprovado ficou intacto.
- **O peso real estava no limiar do LOD0.** O LOD0 aparecia até a pipa ocupar 25 % da altura da tela.
  - Com o lodBias 2 (qualidade alta, a do editor), a quadrada (Raia_*/Plastico_*, 85 % das crianças) ficava no **LOD0 até ~40 m**, com **62–68 mil triângulos cada**.
  - Na Vila e na Praça do Vento, a turma voa a 20–40 m. Medido: 13 a 15 pipas de 21 estavam no LOD0.
- **O "2 M" da T1 mediu outra coisa.** Ele somava os renderizadores visíveis (o `isVisible` conta também a câmera da Scene view). O peso real das pipas na tela é medido apagando os renderizadores delas (tabela abaixo).
- **No PC fraco (lodBias ≤ 0,7, PcFraco)** o LOD0 já só aparecia até ~13 m. Lá a mudança quase não muda nada.

## O que mudou
- **44 prefabs** em `Assets/PipaVerse/Resources/PipasModelos/*.prefab`: o LOD0 agora vai só até **50 % da tela** (antes 25 %). O LOD1 → LOD2 continua em 8 % e o corte em 0,2 %.
  - Na quadrada isso dá: LOD0 até ~20 m com lodBias 2, ~10 m com 1 e ~7 m com 0,7.
  - LOD2 a partir de ~125 m com lodBias 2, ~63 m com 1 e ~44 m com 0,7.
  - O corte do LOD continua bem além do raio da T1 (140/180/200 m). Quem tira a pipa longe é a T1, então não precisei mexer no corte.
  - Malhas, materiais, ossos da cauda (`CaudaFisica`) e vitrine estão iguais.
  - A vitrine apaga o LODGroup e mostra só o LOD0 (`VitrinePrevia.cs:609`), então a loja não muda.
  - Conferido no editor: os 44 prefabs têm LODGroup com 3 níveis, o limiar novo e nenhum renderizador faltando (`t8_aplicar.cs`: "prefabs 44, certos 44").
- **`tools/ue/rs/importar_pipas_modelos.cs`**: os mesmos limiares (0,5 / 0,08 / 0,002), para uma reimportação não voltar o 0,25.
- **Nenhum `.cs` em Assets mudou.** Missao.cs e Pipa.cs não precisaram: o prefab inteiro, com o LODGroup, é instanciado em `PipasModelos.Construir`.
- **Nenhum glb novo**, então não houve o que passar no otimiza_glb.
- **Cópias de antes:** `tools/pedidos_2026-11-18/t8_pipas_lod/antes/prefabs/` (os 44) e `antes/importar_pipas_modelos.cs`.

## Prova no Play (por setores, 18/11 14:00–14:12)
- **Condições:**
  - As pipas da cidade subiram antes (`decolar`, como numa sessão longa).
  - O "antes" é o limiar 0,25 posto nas mesmas pipas no mesmo Play. O "depois" é o 0,5.
  - O "sem pipas" tem os renderizadores das pipas-modelo apagados e serve para medir o peso delas na tela.
- **Arquivos:** log em `tools/pedidos_2026-11-18/t8_pipas_lod/prova_final.log` e linhas completas em `medidas.txt` (distância, nível e triângulos de cada pipa).

| Ponto | lodBias | Pipas no LOD0/1/2 | Triângulos das pipas montadas | Triângulos da tela | Peso das pipas na tela* | Quadro (editor) |
|---|---|---|---|---|---|---|
| Vila antes | 2 | 13 / 8 / 0 | 975 mil | 4,48 M | ~230 mil | 29,5 ms |
| Vila depois | 2 | 3 / 18 / 0 | **553 mil (−43 %)** | 4,41 M | ~160 mil | 29,2 ms |
| Praça antes | 2 | 15 / 4 / 1 | 1,03 M | 1,32 M | **392 mil** | 29,7 ms |
| Praça depois | 2 | 0 / 19 / 1 | **400 mil (−61 %)** | **1,03 M (−22 %)** | **100 mil (−75 %)** | 30,0 ms |
| Vila antes | 0,7 | 1 / 14 / 5 | 378 mil | 3,99 M | — | 31,6 ms |
| Vila depois | 0,7 | 0 / 15 / 5 | 333 mil | 3,94 M | — | 29,0 ms |
| Praça antes/depois | 0,7 | 1 / 17 / 2 | 406 mil | 1,22–1,28 M | ~350 mil | 30,6 ms |

\* O peso das pipas na tela é a tela menos a tela "sem pipas". Na Vila, metade da turma estava fora do enquadramento.

- **Leitura:**
  - Na qualidade alta e média, as pipas perto passaram a custar de um quarto a metade.
  - O ms do editor oscila ±2 ms e não mostra diferença: a GPU do PC de desenvolvimento sobra.
  - No lodBias 0,7 (PC fraco) quase nada muda, porque o LOD0 já não aparecia.
- **Save do Eduardo:** devolvido depois de cada Play (`cmp` ok, md5 5e2f9d401ff689a8586e90df1911060b).
- **ProjectSettings:** igual a antes (o lodBias de teste voltou a 2 antes de sair do Play).
- **Editor:** fora do Play, sem compilar, 0 erros. Trava solta.

### Fotos
Todas em `production/qa/evidence/pedidos_2026-11-18/`.
- **Lado a lado**: `t8_Vila_comparacao_lado_a_lado.png` e `t8_PracaDoVento_comparacao_lado_a_lado.png`.
  - Mostram a mesma pipa a 6/12/20/40/80/120 m. À esquerda, o LOD0 forçado (como era); à direita, o depois.
  - **Até 40 m a pipa fica igual**: silhueta, cores, rabiola e laços. A diferença que aparece é a pipa se mexendo no vento entre as duas fotos.
  - As fotos originais são `t8_<setor>_<d>m_lod0.png` e `t8_<setor>_<d>m_depois.png`.
- **Zoom a ~6 m com LOD0, LOD1 e LOD2 forçados**: `t8_Vila_6m_LOD0_LOD1_LOD2_zoom.png` (delta Sereia) e `t8_PracaDoVento_6m_LOD0_LOD1_LOD2_zoom.png` (quadrada de plástico tingida).
  - Nenhuma pipa ficou quebrada ou sem cor, e a rabiola existe nos 3 níveis.
  - O LOD2 tem a rabiola mais rala. Ele só aparece a partir de 44–125 m, conforme a qualidade.
  - Nas fotos da Praça, a armação de cima da quadrada fica cortada no alto do quadro.
- **Fotos que não servem:**
  - Vila a 120 m e Praça a 80 e 120 m: a câmera de foto atravessou um telhado ou o morro. Ficaram nas folhas só como registro.
  - As da 1ª rodada (script com erro) estão em `tools/pedidos_2026-11-18/t8_pipas_lod/descartadas/`.

## 2ª parte (18/11 14:15–14:36): LOD1 mais leve das 16 quadradas
O coordenador abriu o Blender com o MCP e mandou fazer o que tinha sobrado.

- **Qual .blend:** o `exportar_unity.py` exporta do arquivo aberto, sem salvar. `Pipas_Modelos_Referencia.blend` e `Pipas_Modelos_Referencia_APROVADO_2026-11-11.blend` são **idênticos** (md5 7c42d308…), e os glb do jogo saíram dele em 11/11 16:45. Nenhum dos dois foi salvo; o md5 foi conferido depois de fechar o Blender.
- **Exportação no Blender pelo MCP:**
  - Script: `tools/pedidos_2026-11-18/t8_pipas_lod/exportar_lod1_quadradas.py`. É uma cópia do `exportar_unity.py` que exporta **só o `_LOD1`** das 16 quadradas da `npc_distribuicao.json`.
  - Razões do decimate: vela 12 %, rabiola (Cauda) 20 %, varetas 20 %, linha 20 %.
  - Os ossos da cauda saem do mesmo `cauda_ossos.py` (as mesmas cadeias). Os glb novos estão em `cenarios/pipa_realista/modelos_ref/export_t8/`.
- **Teste mais leve descartado:** vela 10 % e rabiola 15 % davam 8,8 mil triângulos, mas os laços da rabiola ficavam ralos e tortos. Escolhi 12 %/20 %, que fica igual ao LOD0 no Blender. O teste está em `descartadas/teste_lod1_vela10_cauda15/`.
- **Resultado:** o LOD1 das quadradas passou de **20,7–23,1 mil para 9,9–10,8 mil triângulos (−52 %)**.
  - Cores, UV, contorno, armação e laços ficaram iguais, conferido no Blender lado a lado.
  - Arquivo de conferência: `cenarios/Pipas/Pipas_LOD_APROVAR_2026-11-18.blend`, cena `T8_LOD1_comparar`. Para cada uma das 16 pipas: LOD0, LOD1 antigo e LOD1 novo.
  - Foto: `production/qa/evidence/pedidos_2026-11-18/t8_blender_quadradas_LOD0_LOD1antigo_LOD1novo.png`.
- **Ficou ~10 mil por pipa, não ~8 mil.** O que falta para 8 mil só sai da rabiola, e foi aí que o teste de 15 % estragou os laços.
- **Defeito achado e corrigido:** a exportação levou junto uma cena vazia do Blender (a de conferência), e o glTFast quebrava ao importar (NullReferenceException em `BeginScene`).
  - `limpar_cenas_glb.py` tira essa cena do JSON dos glb. A geometria não muda.
- **No Unity** (com a trava, sem Play):
  - Os 16 `FonteGlb/<nome>_LOD1.glb` foram trocados, mantendo o mesmo `.meta`.
  - `t8_lod1.cs` troca **só o filho LOD1** dos 16 prefabs, montado como no importador: "Vela" vira "VelaRef", bambu e linha usam os materiais da pipa aprovada, sem sombra, ossos 60 → 60.
  - LOD0, LOD2, materiais e LODGroup (limiares e tamanho) ficaram iguais.
  - Por que não rodei o `importar_pipas_modelos.cs` inteiro: ele apaga e recria todos os materiais das pipas (GUID novo) e regrava os 44 prefabs. Seria um risco sem ganho.
  - O `otimiza_glb` não tem o que fazer: os glb não têm nenhuma imagem embutida e os materiais deles não são usados (o prefab usa os do projeto).
  - Conferido depois: LOD0 igual ao de antes nas 16; os 44 prefabs têm LODGroup certo; 0 erros de compilação.
  - Cópias de antes (glb + `.meta` + prefabs): `tools/pedidos_2026-11-18/t8_pipas_lod/antes/lod1_quadradas/`.
- **Prova no Play, Praça do Vento** (log `prova_lod1.log`; save do Eduardo devolvido com `cmp` e md5 5e2f9d40…; ProjectSettings igual):

| lodBias | Pipas no LOD0/1/2 | Triângulos das pipas montadas: antes (só o limiar) | Depois (+ LOD1 leve) |
|---|---|---|---|
| 2 | 0 / 19 / 1 | 400 mil | **205 mil (−49 %)** |
| 0,7 | 0 / 0–2 / 18–20 | 406 mil com 17 no LOD1 (outra posição das pipas) | 87–99 mil |

- **Leitura da tabela:**
  - Desde a 1ª parte, na Praça com lodBias 2 o total das pipas montadas caiu de 1,03 M para **205 mil (−80 %)**.
  - No lodBias 0,7, nesta rodada as pipas estavam mais longe e quase todas no LOD2, então a linha não compara direto com a anterior.
  - Pela mesma conta, as 17 pipas no LOD1 da rodada anterior dariam ~215 mil em vez de 406 mil.
  - Os triângulos da tela variam entre as rodadas com a posição das pipas e o resto do cenário, por isso comparo os das pipas.
- **Foto em zoom do LOD1 novo:** `t8_PracaDoVento_LOD0_x_LOD1novo_zoom.png`, com 3 quadradas a ~6 m. À esquerda o LOD0 forçado, à direita o LOD1 novo forçado.
  - Sem buraco, sem cor errada, com a rabiola inteira. A pipa se mexe no vento entre uma foto e outra.
  - Mais fotos: `t8_PracaDoVento_p{0,1,2}_{6,20,40}m_*.png`.
- **Blender fechado** ao terminar, com o aprovado intacto. **Trava do Unity solta.**

## O que sobrou
- **A loja não foi aberta no Play.** A vitrine não usa o LODGroup (fica só o LOD0) e os 44 prefabs foram conferidos no editor.
- **Os 16 glb LOD1 novos** em `PipasModelos/FonteGlb` e os prefabs precisam ir no commit.
- **Os 44 prefabs não estão no git** (são untracked desde 28/10): o coordenador precisa incluí-los no commit.
- **Ferramentas:** `tools/pedidos_2026-11-18/t8_pipas_lod/`, com `t8_medir.cs`, `t8_foto.cs`, `t8_aplicar.cs`, `prova.sh` e `comparar.py`; na 2ª parte, `exportar_lod1_quadradas.py`, `limpar_cenas_glb.py`, `conferir_glb.py`, `t8_lod1.cs` e `prova_lod1.sh`. Também os scripts gerados `tools/ue/rs/t8_m.cs`, `t8_mx.cs`, `t8_f.cs`, `t8_aplicar.cs`, `t8_lod1.cs`, `t8_lod1_medir.cs` e `t8_ver.cs`.
