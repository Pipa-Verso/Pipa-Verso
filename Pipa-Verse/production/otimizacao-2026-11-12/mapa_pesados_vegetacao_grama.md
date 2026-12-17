# Mapa dos pesados: VEGETAÇÃO e GRAMA (ReeloCity) — 12/11/2026

Tarefa SÓ DE LEITURA (nada foi alterado no projeto). Meta: Celeron 5ª ger. / 4 GB RAM / 512 MB vídeo, como GTA San Andreas.

**Como medi.** Li o `ReeloCity.unity` do disco (180 MB, YAML) com Python puro. Contei MeshFilter, PrefabInstance, LODGroup e GameObject
inativo, e resolvi cada malha pelo GUID: `.asset` = `indexCount/3` de `m_SubMeshes`; `.glb/.gltf` = accessors. Os quatro componentes que
desenham vegetação **por código** (`Graphics.RenderMeshInstanced`) foram lidos direto do `.bytes` de instâncias. Unity não foi aberto.
Scripts e saídas intermediárias: `C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\0dc3cc47-62cc-461a-a86b-bb97af942136\scratchpad\`
(`scan.py`, `veg.py`, `inst.py`, `dens.py`, `plw.py`, `rank.py`, `rank.json`, `veg_grp.json`, `inst.json`).

> **Aviso de LEI:** `tools/AGENTES_REGRAS_2026-11-12.md` e a memória têm "Proibido low poly (LEI)". Este mapa segue o pedido de hoje
> do dono (trocar o pesado por versões leves estilo San Andreas). As metas abaixo são de **polígonos otimizados**: cartões com textura de
> folha boa, sem visual de "lego". Antes de aplicar, vale confirmar com o Eduardo que a meta vale para o PC fraco (ou para todos).
>
> **Em andamento por outro agente:** `tools/agentes_12-11/t10_campo_grama/` está mexendo na GramaLamina do Campão. Os números dela podem mudar.

---

## 0. Resumo (o que pesa de verdade)

| Sistema (onde está) | Instâncias | Tri por instância (perto) | Tri "se tudo perto" | Pior ponto medido* |
|---|---:|---:|---:|---:|
| **FlorestaReelo** — `Floresta` (filho de `ReeloCityBairros`), script `Assets/PipaVerse/Scripts/FlorestaReelo.cs` | **70.242 árvores** | 3.511–3.569 | **247,7 M** | **10.459 árvores = 36,9 M tri** (mediana 14,8 M) |
| **PlantasInstanciadas** — `Plantas_Instanciadas`, `Scripts/Mundo/PlantasInstanciadas.cs` | 1.625 plantas | **101–126 mil** (arbustos/vincas LOD0) | 129,8 M | **14,1 M tri** (lodBias 2) / 3,2 M (lodBias 0,7 do PC fraco) |
| **VegetacaoChao G1** (capim/grama da Laje Nova) — `Bairro_LajeNova/Vegetacao_Chao_G1`, `Scripts/Mundo/VegetacaoChao.cs` | **284.600** tufos | 60–256 | 53,9 M | 24.443 tufos = **2,23 M tri** (PC fraco: 0,59 M) |
| **VegetacaoChao GramaLamina** (Campão) — `Bairro_Praca/GramaCurta_Campao` | 43.417 placas | **525** | 22,8 M | 849 placas = 0,45 M tri (PC fraco: 0,12 M) |
| Malhas soltas na cena (MeshFilter: árvores de rua, palmeiras, vasos, plantas do lago…) | 2.491 | 8–245.926 | 4,54 M (3,98 M ativos) | — (sem LOD quase todas) |

\* "Pior ponto" = câmera parada num ponto, contando tudo o que o script manda desenhar **nos 360°** (sem o corte pela visão da câmera).
O teste foi feito numa grade de 60 m. Com o corte da câmera (FOV 60°, 16:9), conte grosso modo **1/3 desses números**. Mesmo assim, só a
floresta põe **~5–12 milhões de triângulos por quadro** (sem contar a sombra) quando o jogador está perto da mata. San Andreas desenhava a
cena inteira com ~100–200 mil.

**Os 3 maiores culpados, em ordem:**
1. **Árvores da FlorestaReelo**. Todas usam a malha cheia de 3,5 mil tri até 160 m. O `Longe` decimado (567–717 tri) existe mas **nunca é
   usado**, porque `DistanciaPerto = DistanciaImpostor = 160` na cena. Os 3 modelos de **sub-bosque** (27.680 instâncias) também usam
   árvores inteiras de 3,5 mil tri, só até 160 m e sem cartão. O script **não tem regime de PC fraco**.
2. **Arbustos e vincas da praça/parque** (`Cenario/PlantasPraca/*.glb`): LOD0 de **101 a 126 mil tri por planta**. Com o lodBias 2 o LOD0
   vale até 15–20 m e o LOD1 (48–82 mil) até 33–42 m. Vinte plantas na tela já passam de 2 milhões.
3. **Grama/capim por instância**. Na Laje Nova são 284,6 mil tufos modelados lâmina por lâmina (≈1.086 tri/m² com densidade cheia). No
   Campão, placas de 525 tri (≈1.391 tri/m²).

---

## 1. Árvores, arbustos, palmeiras, plantas, flores, vasos

### 1a. FlorestaReelo (morro em volta e matas entre bairros), desenhada por instância
- **Dados:** `Assets/PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes` (4,5 MB, 70.242 matrizes). Área −552…1100 (x) × −480…752 (z);
  120 células de 120 m; média de 585 árvores por célula (máx. 967).
- **Parâmetros na cena:** `DistanciaPerto 160`, `DistanciaImpostor 160`, `DistanciaSombra 90`, `DistanciaMaxima 2500`, `TamanhoCelula 120`,
  `RaioColisores 150`. A distância é medida até a **caixa da célula**, não até a árvore. Na prática, entram células com até ~280 m de
  centro.
- **Colisores:** 42.562 árvores com tronco (modelos 0–8). Ao chegar perto, cada uma vira um GameObject com CapsuleCollider (custo de CPU e
  memória). Os modelos 9–11 não têm colisor.
- **Sombra:** até 90 m, as árvores perto entram de novo no passe de sombra (dobra os triângulos delas).
- **Longe:** além de 160 m vira cartão (`Impostor`, 4 tri, `URP/Unlit` cutout de 2 lados, PNG 512²). São ~36–42 mil cartões alpha-test na
  tela ao mesmo tempo: pouco triângulo, mas muito overdraw.

| # | Modelo (malha "Perto") | Arquivo | Inst. | Tri perto | Longe (não usado) | Cartão | Tri totais (perto) | Materiais (todos `URP/Lit`, 2 lados) |
|---|---|---|---:|---:|---:|---:|---:|---|
| 0 | LIB_ArvoreGLB_3 | `Cenario/ReeloCity/Malhas/Bosque.asset` (7,2 MB) | 1.961 | 3.569 | 567 | 4 | 7,0 M | Tronco `u_Image_0.005.png` 512²; Folhas **cutout** `u_Image_1.002.png` 512² |
| 1 | LIB_ArvoreGLB_4 | `…/Malhas/LajeNova_v2_LN_Vegetacao.asset` (6,0 MB) | 2.010 | 3.569 | 574 | 4 | 7,2 M | Tronco 128²; Folhas cutout 512² |
| 2 | LIB_Arvore_media2_escuro | `…/Malhas/Vegetacao.asset` (10,7 MB) | 7.147 | 3.513 | 717 | 4 | 25,1 M | Tronco 128²; `Copa_verde_escuro` cutout 512² |
| 3 | LIB_Arvore_media2_claro | `…/Vegetacao.asset` | 4.957 | 3.513 | 717 | 4 | 17,4 M | Tronco 128²; `Copa_verde_claro` cutout 512² |
| 4 | LIB_Arvore_media_escuro | `…/Vegetacao.asset` | 7.243 | 3.511 | 680 | 4 | 25,4 M | Tronco **2048²** (`u_Image_0.008.png`); Copa cutout 512² |
| 5 | LIB_Arvore_media_claro | `…/Vegetacao.asset` | 4.797 | 3.511 | 680 | 4 | 16,8 M | Tronco 2048²; Copa cutout 512² |
| 6 | LIB_ArvoreGLB_4 | `…/LajeNova_v2_LN_Vegetacao.asset` | 4.798 | 3.569 | 574 | 4 | 17,1 M | idem 1 |
| 7 | LIB_ArvoreGLB_3 | `…/Bosque.asset` | 4.807 | 3.569 | 567 | 4 | 17,2 M | idem 0 |
| 8 | LajeNova_v2_LN_Vegetacao | `…/LajeNova_v2_LN_Vegetacao.asset` | 4.842 | 3.569 | 567 | 4 | 17,3 M | Tronco 2048²; Folhas cutout 512² |
| 9 | **sub-bosque** LIB_Arvore_media_escuro | `…/Vegetacao.asset` | 11.025 | 3.511 | — | 4 (não entra: SoPerto) | **38,7 M** | idem 4 |
| 10 | **sub-bosque** LIB_Arvore_media2_escuro | `…/Vegetacao.asset` | 11.069 | 3.513 | — | — | **38,9 M** | idem 2 |
| 11 | **sub-bosque** LIB_Arvore_media_claro | `…/Vegetacao.asset` | 5.586 | 3.511 | — | — | 19,6 M | idem 5 |
| | **Total** | | **70.242** | | | | **247,7 M** | |

Cartões: `Cenario/ReeloCity/Floresta/Impostores/*_imp.png` (512²) e materiais `*_impostor.mat`. As texturas são leves (512²), com exceção
do tronco 2048² (`u_Image_0.008.png`).

### 1b. PlantasInstanciadas (arbustos e vincas da praça/parque, plantas das frentes de pedra da Vila)
- **Dados:** `Assets/PipaVerse/Cenario/PlantasPraca/II_plantas_instancias.bytes` (150 KB). Na build, o
  `WebSetoresCenas` (`tools/agentes_2026-11-06/QQ_streaming/…`) divide as plantas por célula de 50 m: a cena PERTO leva todos os níveis e a
  cena MÉDIO só o último.
- **Troca de LOD:** é a do LODGroup original (altura na tela × `QualitySettings.lodBias`). O PC fraco força `lodBias ≤ 0,7`
  (`Scripts/Mundo/PcFraco.cs:31`). Distâncias calculadas com FOV 60° e lodBias 2.

| Tipo | Arquivo fonte (tamanho) | Inst. | LOD0 / LOD1 / LOD2 / LOD3 (tri) | Troca (m) com lodBias 2 | Tri totais em LOD0 | Materiais / texturas |
|---|---|---:|---|---|---:|---|
| **Arbusto_A** | `Cenario/PlantasPraca/Arbusto_A.glb` (9,1 MB) + `malhas/Arbusto_A_LOD0..2_normal_fora.asset` (8,5/4,0/1,5 MB) | 517 | **100.992** / 48.586 / 9.546 / 8 | 20 / 42 / 75 / 250 | **52,2 M** | `Arbusto_folha` (Lit, **cutout, 2 lados**, diff+normal **2048²**); `Arbusto_casca` (Lit, Bark012 1024²); cartão `Arbusto_A_LOD3_atlas.png` 2048×1024 |
| **Arbusto_B** | `…/Arbusto_B.glb` (11,5 MB) + `malhas/Arbusto_B_LOD*_normal_fora.asset` | 141 | **126.048** / 57.268 / 11.988 / 8 | 16 / 33 / 60 / 200 | 17,8 M | idem, atlas `Arbusto_B_LOD3_atlas.png` |
| **Vinca_vermelha** | `…/Vinca_vermelha.glb` (10,0 MB) | 182 | **111.818** / 78.594 / 12.980 / 8 | 15 / 34 / 65 / 149 | 20,4 M | `Vinca_vermelha` (Lit, cutout, 2 lados, diff 2048² + `vinca_nor.png` 2048²); atlas 2048×1024 |
| **Vinca_rosa** | `…/Vinca_rosa.glb` (10,0 MB) | 172 | 112.450 / 79.224 / 13.066 / 8 | 15 / 34 / 67 / 153 | 19,3 M | idem (rosa) |
| **Vinca_branca** | `…/Vinca_branca.glb` (10,9 MB) | 160 | 116.554 / 82.368 / 13.572 / 8 | 15 / 34 / 66 / 152 | 18,6 M | idem (branca) |
| Planta_monstera | `Cenario/FrentesPedra/Malhas/R3_planta_monstera.asset` | 344 | 3.110 (1 nível) | some a ~21 m | 1,07 M | `SimplygonCastMaterial.003` (Lit, 2 lados) `u_Image_0.004.png` 2048² |
| Planta_strelitzia | `…/R3_planta_strelitzia.asset` | 76 | 4.800 | ~23 m | 0,36 M | `SimplygonCastMaterial.001` 1024² |
| Planta_dypsis | `…/R3_planta_dypsis.asset` | 33 | 2.129 | ~24 m | 0,07 M | `material_0.002` 128² |

O pior ponto medido fica perto de (885; 1), na praça: **14,1 M tri** nos 360° com lodBias 2 e **3,2 M** com lodBias 0,7. A mediana, com o
jogador em cima de qualquer planta, é 7,0 M / 1,4 M.

### 1c. Malhas soltas na cena (MeshFilter), agrupadas por modelo
Quase nenhuma tem LODGroup. Todas fazem sombra, exceto as do fundo do lago. "Inativos" = GameObject desligado: ocupa memória mas não
desenha.

| Modelo | Arquivo | Inst. | Tri/inst | Tri totais | LOD | Observação |
|---|---|---:|---:|---:|---|---|
| Árvores LIB_ArvoreGLB_3/4 (`Arvore_*`, `Arvore_bosque_*`) | `Cenario/ReeloCity/Malhas/Bosque.asset` | 400 | 3.569 | 1,43 M (107 mil inativos) | não | Bairro_Praca/Parque; mesmos materiais da floresta |
| Elodea (planta do fundo do lago) | `…/Malhas/FundoLago.asset` (**173 MB**) | 90 | ~5.109 (3,5–8 mil) | 0,46 M | sim | shader `Agua/Shaders/PlantaAquatica.shader`, sem sombra |
| FitaDagua (fundo do lago) | `…/FundoLago.asset` | 650 | ~560 | 0,36 M | sim | idem |
| Árvores `Arvore_209.*` (malha `Ruas_ligacao`) | `…/Malhas/Ruas_ligacao.asset` | 98 | 3.569 | 0,35 M (182 mil inativos) | não | Bairro_Centro |
| Árvores de rua LIB_Arvore_media / media2 (+ claro/escuro) | `…/Malhas/Vegetacao.asset` | 244 | 3.511–3.513 | 0,86 M (49 mil inativos) | não | Bairro_Praca |
| Chão de grama da cidade | `Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset` (21,8 MB) | 1 | 245.926 | 0,25 M | não | é CHÃO (`TerrenoMistura.shader`, 9 texturas 2048²); fica com o agente de terreno |
| Arbusto_muro (Laje Nova) | `…/Malhas/LajeNova_v2_LN_Vegetacao.asset` | 50 | 3.569 | 0,18 M | não | é a árvore inteira usada como "arbusto de muro" |
| Palmeira_bosque | `…/Malhas/Arvores.asset` | 518 | 320 | 0,17 M (47 mil inativos) | não | já está no nível SA; textura `u_Image_0.049.png` **2048²** |
| Palmeira (Arena) | `…/Malhas/09_Paisagismo.asset` | 85 | 320 | 27 mil | não | textura 2048² |
| Canteiro_palma (Arena) | `Cenario/ReeloCity/Muros_T04/Canteiros_Arena_T04.asset` | 42 | 988 | 41 mil | não | |
| Canteiros da praça | `…/Malhas/Canteiros.asset` + `Recortes/Bairro_Praca_Canteiro_*.asset` | ~50 | 127–2.791 | ~45 mil | não | canteiro com terra/borda |
| Folhas do prédio genipabu | `Cenario/ReeloCity/PrediosCentro/LOD/203_genipabu_build_LOD1.asset` | 17 | 742–6.553 | 90 mil | (LOD1) | faz parte do prédio: agente de prédios |
| Vasos/plantas PlantaGLB_* (monstera/yucca/strelitzia/dypsis/fejka "lite") | `…/09_Paisagismo.asset`, `…/Quadra_10.asset`, `…/LajeNova_v2_LN_Vasos.asset` | 30 | 2.817–7.000 | 0,18 M (**quase todos inativos**) | não | texturas 512²–2048² |
| arvore_grande | `Cenario/arvore_grande/arvore_grande.gltf` (6,2 MB com texturas) | 3 | 13.007 | 39 mil | não | Folhas MASK 2 lados, 3 texturas 1024² |
| arvore_media / arvore_media2 | `Cenario/arvore_media*/…gltf` (7,4 MB cada) | 2 | 3.511 | 7 mil | não | texturas 1024²/2048² |
| palmeira.gltf | `Cenario/palmeira/palmeira.gltf` (5,6 MB) | 8 | 192 | 1,5 mil | não | textura 2048² |
| grama da Vila (chão irregular) | `…/Malhas/Vila_Mapa_ChaoIrregular.asset` | 1 | 15.652 | 16 mil | não | chão com `Triplanar.shader` |
| Folhas_Secas (PrefabInstance) | `Cenario/Vila/Folhas_Secas.glb` | 1 | 360 | — | não | animadas por `Scripts/Historia/FolhasNoVento.cs` (pracinha) |

Fora da cena, sem uso na ReeloCity: `Resources/Visuals/foliage_{bush,palm,shrub}[_plano].fbx` (sem referência nos scripts),
`BluBlu Games/Low Poly Forest Mini Pack/*` (nenhuma malha dele na cena). `Nature - Essentials` é pack de áudio, não de malhas. A cena `Quarto.unity` não tem vegetação:
as "folhas" de lá são portas e cadernos.

---

## 2. GRAMA — como é feita

Não existe Terrain nem detail. **Toda a grama é malha 3D desenhada por instância** pelo `VegetacaoChao.cs`: `Graphics.RenderMeshInstanced`
em lotes de 1.023, células com corte por câmera e distância, densidade caindo com a distância, malha "longe" e `[ExecuteAlways]`. O vento
vem do shader. Há dois componentes na cena.

### 2a. `Vegetacao_Chao_G1` (Laje Nova, "capim alto nas partes vazias, grama baixa nas casas")
- **Dados:** `Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes` (5,98 MB, **284.600 tufos**). Área x −180…160,
  z 208…439. Ocupa 556 células de 12 m e ~49.700 m² cobertos (contados em quadrados de 2×2 m).
- **Densidade:** média de **5,7 tufos/m²** (até 28,5/m²) e **≈1.086 tri/m²** com densidade cheia.
- **Distâncias na cena:** capim 60 m, grama 30 m, cartões 10 m. `InicioRalear 0,2`, `DensidadeNoFim 0,15`. A malha longe entra a partir de
  `FracaoLonge 0,117` (7 m no capim, 3,5 m na grama). `DistanciaSombra 0` = sem sombra.
- **PC fraco** (`MenuInicial.MaquinaFraca`): distâncias ×0,7, densidade ×0,45, sem sombra.
- **Shaders:** `Assets/PipaVerse/Shaders/CapimVento.shader` (opaco, **Cull Off**, lâminas modeladas, sem textura).
  `CapimCartao.shader` (alpha-test, Cull Off, atlas `G1_Atlas_Touceira.png` 2048×768).

| Tipo | Malha perto / longe (`Vegetacao_G1/Malhas/`) | Tufos | Tri perto / longe | Tri se tudo perto | Material |
|---|---|---:|---|---:|---|
| Grama baixa C | `G1_GramaC_perto` / `_longe` | 76.087 | 228 / 56 | 17,3 M | `G1_Grama_Baixa.mat` (CapimVento) |
| Capim A (com semente) | `G1_CapimA_perto` / `_longe` | 63.192 | 256 / 86 | 16,2 M | `G1_Capim_Alto.mat` |
| Grama baixa D | `G1_GramaD_perto` / `_longe` | 61.876 | 168 / 40 | 10,4 M | `G1_Grama_Baixa.mat` |
| Capim B (folha larga) | `G1_CapimB_perto` / `_longe` | 42.082 | 144 / 60 | 6,1 M | `G1_Capim_Alto.mat` |
| Capim baixo | `G1_CapimBaixo_perto` / `_longe` | 18.094 | 140 / 42 | 2,5 M | `G1_Capim_Alto.mat` |
| Cartões de cobertura A | `G1_Cartoes_A` | 11.641 | 60 | 0,70 M | `G1_Cartao_Cobertura.mat` (cutout) |
| Cartões de cobertura B | `G1_Cartoes_B` | 11.628 | 60 | 0,70 M | idem |

Pior ponto (−156; 336), nos 360°: **24.443 tufos e 2,23 M tri**. No PC fraco: 7.692 tufos e 0,59 M tri.

### 2b. `GramaCurta_Campao` (Campão, Bairro_Praca) — GramaLamina (t10 mexendo hoje)
- **Dados:** `Assets/PipaVerse/Cenario/ReeloCity/GramaCurta/GramaLamina_Campao_instancias.bytes` (0,9 MB, **43.417 placas**). Área x
  674…876, z −18…90, ~16.400 m².
- **Densidade:** 2,65 placas/m² = **≈1.391 tri/m²** com densidade cheia.
- **Desenho:** placa de lâminas `GramaLamina_Placa_Perto.asset` com **525 tri**; `…_Longe.asset` com 117 tri a partir de 4,5 m.
  `DistanciaMax 7,5 m`, célula de 6 m.
- **Material:** `GramaLamina_Campao.mat` (`Shaders/GramaLamina.shader`, opaco, Cull Off, `Grass005_Cor.jpg` 2048²). Grama baixa nunca faz
  sombra.
- Pior ponto (780; 54): 849 placas = 0,45 M tri nos 360° (PC fraco: 0,12 M).
- Na mesma pasta ficaram sobras da versão anterior, que nenhum componente referencia: `GramaCurta_Tufo_*.asset`,
  `GramaCurta_Campao_instancias.bytes` (1,7 MB) e `GramaCurta_Atlas.png`.

**Por que o dono "vê" a grama pesada:** são centenas de milhares de lâminas modeladas, opacas e de 2 lados (Cull Off). No editor o
componente roda também na SceneView (`ExecuteAlways`). Cada câmera faz o laço de células na CPU (`PV.Vegetacao.Desenhar`). Num GPU
integrado, 1–2 M tri só de grama (antes da floresta) já derruba o quadro.

---

## 3. Terreno (Terrain/TerrainData)
- **Não há Terrain na ReeloCity**: 0 componentes Terrain (classe 218) e 0 TerrainCollider (154) no `ReeloCity.unity`. Nenhum script em
  `Assets/PipaVerse/Scripts` usa `Terrain`/`TerrainData`. Por isso não há heightmap, splat nem detail resolution para medir.
- O chão é malha: `MalhaViaria/Chao_grama_cidade_subestacao.asset` (246 mil tri, `TerrenoMistura.shader` com 9 texturas 2048²),
  `Malhas/Vila_Mapa_ChaoIrregular.asset`, `Recortes/Campao_sobre_piso.asset`, `Malhas/Campo.asset`/`00_Chao.asset`
  (`Gramado_campo`/`Campo_grama`, 380–556 tri). Isso é da auditoria de terreno (`auditoria_malhas_poligonos.md`, item 10).

---

## 4. Ranking top 50 por triângulos totais (instâncias × tri do nível mais detalhado) + meta low poly

Referência SA: árvore de 300–1.500 tri com folhas em cartões; arbusto de 50–300; grama = textura no chão + poucos cartões perto.
"Tri totais" é a soma bruta do que existe. O custo por quadro está na seção 0.

| # | Item (fonte) | Arquivo | Inst. | Tri/inst | Tri totais | LOD hoje | Meta low poly (por instância) |
|---|---|---|---:|---:|---:|---|---|
| 1 | Arbusto_A (Plantas) | `Cenario/PlantasPraca/Arbusto_A.glb` | 517 | 100.992 | 52,2 M | LOD0–3 | **300–600** (galhos simples + 8–12 cartões de folha; atlas 512–1024²); LOD1 = cartão cruzado 8 tri já existe |
| 2 | Sub-bosque modelo 10 (Floresta) | `ReeloCity/Malhas/Vegetacao.asset` (LIB_Arvore_media2_escuro) | 11.069 | 3.513 | 38,9 M | perto até 160 m, sem cartão | **24–60** (2–3 cartões cruzados de moita) ou desligar no PC fraco |
| 3 | Sub-bosque modelo 9 | idem (LIB_Arvore_media_escuro) | 11.025 | 3.511 | 38,7 M | idem | **24–60** |
| 4 | Floresta modelo 4 | `Vegetacao.asset` (LIB_Arvore_media_escuro) | 7.243 | 3.511 | 25,4 M | perto/cartão 160 m | **600–900**; usar já o `Longe` (680) e cartão a 60–80 m |
| 5 | Floresta modelo 2 | `Vegetacao.asset` (LIB_Arvore_media2_escuro) | 7.147 | 3.513 | 25,1 M | idem | **600–900** (Longe = 717) |
| 6 | GramaLamina (Campão) | `ReeloCity/GramaCurta/GramaLamina_Placa_Perto.asset` | 43.417 | 525 | 22,8 M | perto/longe 7,5 m | **textura no chão** + 0–1 cartão de 4–8 tri/m² só até 8–10 m |
| 7 | Vinca_vermelha | `PlantasPraca/Vinca_vermelha.glb` | 182 | 111.818 | 20,4 M | LOD0–3 | **150–300** (canteiro de flores em cartões) |
| 8 | Sub-bosque modelo 11 | `Vegetacao.asset` (LIB_Arvore_media_claro) | 5.586 | 3.511 | 19,6 M | só perto | **24–60** |
| 9 | Vinca_rosa | `PlantasPraca/Vinca_rosa.glb` | 172 | 112.450 | 19,3 M | LOD0–3 | **150–300** |
| 10 | Vinca_branca | `PlantasPraca/Vinca_branca.glb` | 160 | 116.554 | 18,6 M | LOD0–3 | **150–300** |
| 11 | Arbusto_B | `PlantasPraca/Arbusto_B.glb` | 141 | 126.048 | 17,8 M | LOD0–3 | **300–600** |
| 12 | Floresta modelo 3 | `Vegetacao.asset` (LIB_Arvore_media2_claro) | 4.957 | 3.513 | 17,4 M | perto/cartão | **600–900** |
| 13 | Grama baixa C (G1) | `ReeloCity/Vegetacao_G1/Malhas/G1_GramaC_perto.asset` | 76.087 | 228 | 17,3 M | perto/longe | **textura no chão**; ≤ 1 cartão 4 tri a cada 2–4 m², só até 15 m |
| 14 | Floresta modelo 8 | `ReeloCity/Malhas/LajeNova_v2_LN_Vegetacao.asset` | 4.842 | 3.569 | 17,3 M | perto/cartão | **600–900** (Longe = 567) |
| 15 | Floresta modelo 7 | `ReeloCity/Malhas/Bosque.asset` (LIB_ArvoreGLB_3) | 4.807 | 3.569 | 17,2 M | perto/cartão | **600–900** |
| 16 | Floresta modelo 6 | `LajeNova_v2_LN_Vegetacao.asset` (LIB_ArvoreGLB_4) | 4.798 | 3.569 | 17,1 M | perto/cartão | **600–900** |
| 17 | Floresta modelo 5 | `Vegetacao.asset` (LIB_Arvore_media_claro) | 4.797 | 3.511 | 16,8 M | perto/cartão | **600–900** |
| 18 | Capim A (G1) | `Vegetacao_G1/Malhas/G1_CapimA_perto.asset` | 63.192 | 256 | 16,2 M | perto/longe | **8–16** (2–4 cartões cruzados com atlas de touceira); densidade ÷4 |
| 19 | Grama baixa D (G1) | `Vegetacao_G1/Malhas/G1_GramaD_perto.asset` | 61.876 | 168 | 10,4 M | perto/longe | **textura no chão** (+ cartões só até 15 m) |
| 20 | Floresta modelo 1 | `LajeNova_v2_LN_Vegetacao.asset` (LIB_ArvoreGLB_4) | 2.010 | 3.569 | 7,2 M | perto/cartão | **600–900** |
| 21 | Floresta modelo 0 | `Bosque.asset` (LIB_ArvoreGLB_3) | 1.961 | 3.569 | 7,0 M | perto/cartão | **600–900** |
| 22 | Capim B (G1) | `Vegetacao_G1/Malhas/G1_CapimB_perto.asset` | 42.082 | 144 | 6,1 M | perto/longe | **8–16** cartões |
| 23 | Capim baixo (G1) | `Vegetacao_G1/Malhas/G1_CapimBaixo_perto.asset` | 18.094 | 140 | 2,5 M | perto/longe | **8** ou só textura |
| 24 | Árvores soltas Bosque (`Arvore_*`) | `ReeloCity/Malhas/Bosque.asset` | 400 | 3.569 | 1,43 M | **sem LOD** | **600–900** + LODGroup com cartão |
| 25 | Planta_monstera (Vila) | `Cenario/FrentesPedra/Malhas/R3_planta_monstera.asset` | 344 | 3.110 | 1,07 M | 1 nível | **150–300** (folhas em cartões) |
| 26 | Cartões cobertura A (G1) | `Vegetacao_G1/Malhas/G1_Cartoes_A.asset` | 11.641 | 60 | 0,70 M | 10 m | 16–24 (já é cartão; reduzir) |
| 27 | Cartões cobertura B (G1) | `Vegetacao_G1/Malhas/G1_Cartoes_B.asset` | 11.628 | 60 | 0,70 M | 10 m | 16–24 |
| 28 | Elodea (fundo do lago) | `ReeloCity/Malhas/FundoLago.asset` | 90 | ~5.109 | 0,46 M | LODGroup | **100–300** ou desligar no PC fraco (debaixo d'água) |
| 29 | Planta_strelitzia (Vila) | `FrentesPedra/Malhas/R3_planta_strelitzia.asset` | 76 | 4.800 | 0,36 M | 1 nível | **150–300** |
| 30 | FitaDagua (fundo do lago) | `ReeloCity/Malhas/FundoLago.asset` | 650 | ~560 | 0,36 M | LODGroup | **30–80** |
| 31 | Árvores `Arvore_209.*` | `ReeloCity/Malhas/Ruas_ligacao.asset` | 98 | 3.569 | 0,35 M | sem LOD | **600–900** + LOD |
| 32 | Árvore de rua LIB_Arvore_media | `ReeloCity/Malhas/Vegetacao.asset` | 88 | 3.512 | 0,31 M | sem LOD | **600–900** + LOD |
| 33 | Chão de grama da cidade | `MalhaViaria/Chao_grama_cidade_subestacao.asset` | 1 | 245.926 | 0,25 M | sem LOD | 20–40 mil (agente de terreno) |
| 34 | Arbusto_muro (Laje Nova) | `ReeloCity/Malhas/LajeNova_v2_LN_Vegetacao.asset` | 50 | 3.569 | 0,18 M | sem LOD | **150–300** (é árvore usada como arbusto) |
| 35 | Palmeira_bosque | `ReeloCity/Malhas/Arvores.asset` | 518 | 320 | 0,17 M | sem LOD | manter 320; textura 2048² → 512² |
| 36 | LIB_Arvore_media2_escuro (cena) | `Vegetacao.asset` | 42 | 3.513 | 0,15 M | sem LOD | **600–900** |
| 37 | LIB_Arvore_media2_claro (cena) | `Vegetacao.asset` | 40 | 3.513 | 0,14 M | sem LOD | **600–900** |
| 38 | LIB_Arvore_media_escuro (cena) | `Vegetacao.asset` | 38 | 3.511 | 0,13 M | sem LOD | **600–900** |
| 39 | LIB_Arvore_media_claro (cena) | `Vegetacao.asset` | 36 | 3.511 | 0,13 M | sem LOD | **600–900** |
| 40 | Planta_dypsis (Vila) | `FrentesPedra/Malhas/R3_planta_dypsis.asset` | 33 | 2.129 | 70 mil | 1 nível | **100–200** |
| 41 | Folhas genipabu (prédio) | `PrediosCentro/LOD/203_genipabu_build_LOD1.asset` | 9 | ~5.823 | 52 mil | LOD1 | agente de prédios (≤ 300 em cartão) |
| 42 | Canteiro_palma (Arena) | `Muros_T04/Canteiros_Arena_T04.asset` | 42 | 988 | 41 mil | sem LOD | **150–300** |
| 43 | arvore_grande | `Cenario/arvore_grande/arvore_grande.gltf` | 3 | 13.007 | 39 mil | sem LOD | **800–1.500** |
| 44 | Folhas genipabu (2) | `203_genipabu_build_LOD1.asset` | 6 | ~6.047 | 36 mil | LOD1 | agente de prédios |
| 45 | PlantaGLB_monstera_lite (vaso, inativo) | `ReeloCity/Malhas/09_Paisagismo.asset` | 5 | 6.998 | 35 mil | sem LOD | **150–300** (ou apagar, se o objeto estiver desligado de propósito) |
| 46 | Canteiros da praça | `ReeloCity/Malhas/Canteiros.asset` | 39 | ~891 | 35 mil | sem LOD | 100–300 |
| 47 | PlantaGLB_yucca_lite (vaso, inativo) | `ReeloCity/Malhas/Quadra_10.asset` | 4 | 6.999 | 28 mil | sem LOD | **150–300** |
| 48 | Palmeira (Arena) | `ReeloCity/Malhas/09_Paisagismo.asset` | 85 | 320 | 27 mil | sem LOD | manter; textura 2048² → 512² |
| 49 | Movel_varetas_bambu (loja de pipas) | `ReeloCity/Malhas/Interior_LojaPipas.asset` | 5 | 4.768 | 24 mil | sem LOD | 300–600 (é prop, não planta) |
| 50 | Canteiros centrais (grama + meio-fio) | `MalhaViaria/LN_R1/R1_MalhaViaria_Canteiros_centrais.asset` | 1 | 22.634 | 23 mil | sem LOD | 2–5 mil (agente de ruas) |

### Quanto cai se as metas forem cumpridas (pior ponto, 360°)
- **Floresta.** Árvores a 750 tri e sub-bosque a 40 tri: 10.459 árvores passam de 36,9 M para ~5,5 M. Com cartão a 70 m, o raio
  "perto" cai e fica **~1–1,5 M**. Depois do corte da câmera: **~0,4–0,5 M**.
- **Plantas.** Arbusto a 450 e vinca a 250: 14,1 M → **~0,02 M**.
- **Grama G1.** Só textura e cartões de 8 tri até 15 m, com densidade ÷4: 2,23 M → **~0,05 M**.
- **GramaLamina.** Textura e nenhum (ou poucos) cartões: 0,45 M → **~0**.

---

## 5. Observações para quem for trocar (sem mexer em nada agora)
1. **`FlorestaReelo` (cena, objeto `Floresta`).** O ganho imediato e sem modelagem é baixar `DistanciaPerto` (ex.: 50–60 m) mantendo
   `DistanciaImpostor` 160. Assim o `Longe` de 567–717 tri (já pronto; confirmar com o Eduardo se o visual dele foi aprovado) passa a ser usado entre 60 e 160 m. O script também
   precisa de um regime de PC fraco, como `VegetacaoChao`: distâncias ×0,5, sub-bosque desligado, sombra só até 30 m.
2. **Sub-bosque (modelos 9–11).** São 27.680 árvores inteiras de 3,5 mil tri usadas como "moita". Trocar por cartões é o maior corte de
   triângulos do jogo inteiro (~97 M tri brutos).
3. **Arbustos e vincas** (`Cenario/PlantasPraca`): os LODs foram feitos por decimação de um modelo de 100–126 mil tri. Até o LOD2 (9,5–13,6
   mil) passa da meta de árvore do SA. O LOD3 (cartão de 8 tri com atlas 2048×1024) é o candidato natural a "LOD0 do PC fraco".
4. **Árvores soltas na cena** (~750 com 3,5 mil tri, sem LOD e com sombra): mesmo modelo da floresta. Ao trocar a malha em `Bosque.asset`,
   `Vegetacao.asset` e `LajeNova_v2_LN_Vegetacao.asset`, a floresta e as árvores soltas mudam juntas, porque são as mesmas malhas.
5. **Texturas:** folhas e cartões já estão em 512², bom. Os pesos estão nas texturas 2048² de arbustos e vincas (diff + normal, 5 modelos),
   no tronco `u_Image_0.008.png` 2048², nas palmeiras 2048² e no `Grass005_Cor.jpg` 2048². Para 512 MB de vídeo: 512–1024².
6. **`FundoLago.asset` tem 173 MB no disco**, num arquivo só. Elodea e FitaDagua têm LOD e não fazem sombra, mas a malha é carregada
   inteira.
7. **Sobras não referenciadas** (memória "substituído = apagado"; só com cópia e autorização): `Floresta/arvores_antes_malha_0710.bytes`,
   `GramaCurta/GramaCurta_*` (versão anterior), `Resources/Visuals/foliage_*.fbx`, o pack `BluBlu Games/Low Poly Forest Mini Pack` (sem uso
   na cidade).
