# Auditoria de malhas e polígonos — ReeloCity (12/11/2026)

> Somente leitura. Nada foi alterado no projeto: não abri o Unity nem rodei Play, e não usei `tools/rs.sh`.
> Fonte medida: `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (180 MB, 269.950 objetos YAML), com os GUIDs seguidos até os
> `.glb/.gltf` (accessors do glTF), `.asset` (YAML do Unity: `indexCount`/`m_VertexCount`) e `.fbx` (binário lido nó a nó, `PolygonVertexIndex`).
> Os scripts de medição ficaram no scratchpad da sessão (`cena.py`, `malhas.py`, `agg.py`, `rank.py`). Este arquivo não é o projeto.

## 0. Resumo em 10 linhas

* **A cidade tem 98,5 milhões de triângulos instanciados** (todas as cópias, todos os níveis de LOD). **68,0 M estão no nível "de perto"** (LOD0 ou objeto sem LOD), 30,6 M estão em LOD1+ e **14,0 M não têm LOD nenhum**.
* Para comparar: o **GTA San Andreas inteiro desenhava ~50–150 mil triângulos por quadro** com o mapa todo em streaming. Uma casa do SA tem 1–3 mil tri. **Uma casa nossa da Praça tem 105 mil, e uma casa da favela da Laje Nova tem 82–130 mil, ou seja 35 a 60 vezes mais.**
* **Só as casas somam 59 M de triângulos instanciados (38,8 M de perto).** Quatro modelos sozinhos dão 37 M: `Praca_Casa1.glb`, `CasaFavela_B/D/A.glb`. É o maior alvo da troca por low poly.
* **Prédios do Centro**: 81 modelos únicos (Sketchfab), mediana de **18,4 mil tri por prédio**. 80 dos 81 passam de 6 mil, e 18 passam de 50 mil (o maior tem 911 mil). Em memória são **10,3 M de tri distintos, os mais caros em MB** (2,2 GB de arquivos-fonte).
* **Malhas distintas na memória**: 27,3 M tri / 31,8 M vértices, **≈ 1,5–1,6 GB de malha** (estimativa a 44 B/vértice + índices). Isso **não cabe em 512 MB de vídeo nem em 4 GB de RAM**, mesmo antes das texturas.
* **Colisores**: 24.456 MeshColliders apontando para 13.603 malhas distintas, com **15,8 M tri / 22 M vértices só de colisão**. É memória de CPU (PhysX), e trocar não muda nada visual.
* **LOD**: 5.625 LODGroups. 1.113 deles têm 1 nível só (servem só para sumir de longe). **308 malhas pesadas (≥ 3 mil tri) estão sem LOD**, em 1.422 usos que somam 10,8 M tri.
* **NPC (avatar próprio, padrão Genies)**: ≈ 28–35 mil tri cada (corpo em 11 partes ≈ 15,3 mil + 3–4 peças de roupa de ~4,2 mil), até 67 ossos por SkinnedMeshRenderer, esqueleto de 139 transforms e blend shapes de até 70–84 formas. O SA usava 1–2 mil por NPC, então estamos ~20× acima. **Digo: 184 mil tri no prefab, ≈ 135 mil visíveis** (só a cabeça tem 98,7 mil).
* **Interiores e coisas escondidas ficam carregados o tempo todo**: as lojas de bike/skate (3+3 cópias de `SM_Interior_Detalhes` com 223–245 mil tri cada), a barbearia T22 (1,21 M) e a loja de pipas (534 mil) somam ≈ 4 M tri. Há também 1,6 M tri em objetos desativados que continuam na memória.
* **Os 10 maiores ganhos (seção 7) tiram ≈ 55–60 M dos 68 M de tri de perto e ≈ 1,0–1,3 GB de malha e colisão.** O visual de perto fica igual se seguir o método de cada item.

## 1. Números brutos da cena

| Item | Quantidade |
|---|---:|
| GameObjects | 64.710 (499 desativados; 17.889 são "stripped" de prefab) |
| MeshRenderer | 76.933 (36.060 vêm de dentro de PrefabInstances) |
| MeshFilter na cena | 40.873 (1.383 GUIDs de arquivo diferentes) |
| PrefabInstance | 900 (157 modelos-fonte: 846 glb, 21 fbx, 19 gltf, 14 prefab) |
| MeshCollider | 24.456 (13.603 malhas distintas, 15,76 M tri, 21,96 M vértices) |
| LODGroup | 5.625 (1.686 deles postos sobre instâncias de prefab) |
| SkinnedMeshRenderer salvo na cena | 6 (`Personagens/Npcs/seu_carlos/seu_carlos.gltf`, 24 ossos) + o Digo antigo (`digo_novo.glb`) |
| Malhas embutidas na cena (`!u!43`) | 51 (6,8 mil tri) |
| **Triângulos instanciados (todos os níveis)** | **98,55 M** |
| **Triângulos de perto (LOD0 + sem LOD)** | **67,98 M** |
| Triângulos em LOD1/2/3 | 30,57 M |
| Triângulos sem LOD nenhum | 14,0 M |
| Triângulos / vértices **distintos** (o que ocupa memória) | 27,33 M / 31,81 M |

Para conferir a ordem de grandeza, a cópia da build (`D:\Pipa Verse\Pipa-Verse\tools\web\relatorio_lod.txt`) mediu na cena dela
"86,57 M triângulos em 81.985 renderizadores", e `relatorio_malhas.txt` mediu "26.837 malhas, 34,8 M vértices, 2.820 MB (editor)". Os números batem com os meus.

**O que a build otimizada já faz** (`D:\Pipa Verse\PipaVerse-Web\Assets\WebOtimizar\Editor\`):
* `WebLod.cs`: malhas médias (2–15 mil tri) a 60%; todo objeto com 500+ tri sem LOD ganha LODGroup (LOD1 50%, LOD2 20%, some a 0,6% da tela). Chão e personagens ficam de fora.
* `WebMalhas.cs`: simplificação por vértices (16–50%) e Skinned gigante a 16%.
* `WebMalhasIguais.cs`: junta malhas duplicadas (5.307 cópias, −92 MB).
* `WebCirurgia.cs`: 266 de 272 "vilões" simplificados, 10,04 M → 6,57 M tri. **As pipas falharam** (`Pipa_*_LOD0` continuam com 113–171 mil tri: o alvo era 800 e ficou igual).
* `WebSetoresV6.cs`: 956 células e versão distante com 18,1 M tri / ≈ 1.388 MB de malha só na GPU.
* `WebMalhasLegiveis.cs`: 3.474 malhas continuam legíveis (Read/Write), **772 MB de cópia na CPU** (1.201 delas por ossos/blend shapes).

Conclusão: a build **reduz** os polígonos, mas parte de modelos 30–60× acima do alvo. Simplificar 105 mil para 50% ainda deixa 52 mil numa casa. **Por isso a troca por low poly de verdade é o caminho certo para as casas e os prédios.**

## 2. Subtotais por categoria (malhas da cena, por instância)

| Categoria | Malhas distintas | Instâncias | Tri distintos (memória) | Vért. distintos | Tri totais (todas instâncias, todos LOD) | Tri de perto (LOD0 + sem LOD) | Tri em LOD1+ | Tri SEM LOD | MB malha (est.) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| casas | 2407 | 48983 | 2.46 M | 3.31 M | 59.32 M | 38.77 M | 20.55 M | 1.14 M | 168 |
| predios | 10998 | 15666 | 10.26 M | 17.12 M | 15.58 M | 8.08 M | 7.50 M | 2.24 M | 846 |
| terreno/ruas/lago | 637 | 843 | 5.44 M | 3.75 M | 5.88 M | 4.58 M | 1.30 M | 1.96 M | 214 |
| postes/fios | 1838 | 3899 | 1.34 M | 1.11 M | 5.51 M | 4.39 M | 1.12 M | 1.53 M | 61 |
| arvores/vegetacao | 800 | 2215 | 0.95 M | 1.19 M | 4.05 M | 4.05 M | 0 mil | 3.18 M | 61 |
| props/outros | 1192 | 1263 | 2.82 M | 2.22 M | 2.84 M | 2.84 M | 0 mil | 2.14 M | 123 |
| interiores | 207 | 278 | 1.42 M | 1.19 M | 2.42 M | 2.42 M | 0 mil | 0.93 M | 65 |
| lojas (fachada+balcao) | 296 | 368 | 1.43 M | 1.04 M | 1.69 M | 1.60 M | 96 mil | 16 mil | 59 |
| personagens/animais | 19 | 20 | 1.08 M | 0.73 M | 1.10 M | 1.10 M | 0 mil | 1.10 M | 42 |
| veiculos | 176 | 181 | 0.13 M | 0.14 M | 0.15 M | 0.15 M | 0 mil | 0.15 M | 7 |
| TOTAL | 18570 | 73716 | 27.33 M | 31.81 M | 98.55 M | 67.98 M | 30.57 M | 14.39 M | 1645 |

Legenda: **Tri totais** = triângulos × cópias, somando todos os níveis de LOD (o que fica carregado e entra em sombra/culling). **De perto** = LOD0 + objetos sem LOD (o pior caso, com a câmera encostada). **Distintos** = cada malha contada uma vez (o que ocupa memória). MB estimado a 44 B por vértice + 9 B por triângulo (GPU; dobra se a malha for Read/Write).

## 3. RANKING dos modelos (arquivos-fonte) que mais pesam — foco casas/prédios/props/interiores/terreno (sem vegetação, veículos e personagens)

Top 80 por triângulos totais. "Instâncias (cópias equiv.)" = triângulos de perto ÷ modelo completo (casa com LODGroup ou espalhada em vários objetos conta como cópia inteira). "por peça" = arquivo que reúne muitas peças (postes, fios). "biblioteca" = `.asset` com várias malhas diferentes (valor médio). Materiais lidos do glTF (— = .asset/.fbx).

| # | Modelo (arquivo fonte) | Categoria | Tri por instância (modelo LOD0 completo) | Instâncias (cópias equiv.) | Tri totais (todas as cópias, todos os LOD) | Tri de perto (LOD0+sem LOD) | Malhas / submalhas | Materiais | MB arquivo | Tem LOD? | Meta low poly |
|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---|---|
| 1 | `Cenario/CasasNovas/Praca_Casa1.glb` | casas | 105.2 mil | 129 | 13.85 M | 13.54 M | 23 / 23 | 12 | 6.6 | sim | 1–3 mil tri/casa |
| 2 | `Cenario/CasasFavelaLN/CasaFavela_B.glb` | casas | 88.9 mil | 69 | 10.08 M | 6.14 M | 91 / 91 | 34 | 14.1 | sim | 1–3 mil tri/casa |
| 3 | `Cenario/CasasFavelaLN/CasaFavela_D.glb` | casas | 82.3 mil | 68 | 8.86 M | 5.60 M | 82 / 82 | 31 | 16.9 | sim | 1–3 mil tri/casa |
| 4 | `Cenario/CasasNovas/LOD_T30/lod_t30.asset` | casas | 73.2 mil | 86 | 8.42 M | 2.13 M | 3 / 3 | — | 31.8 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 5 | `Cenario/CasasFavelaLN/CasaFavela_A.glb` | casas | 129.8 mil | 26 | 5.32 M | 3.37 M | 99 / 99 | 37 | 24.0 | sim | 1–3 mil tri/casa |
| 6 | `Cenario/RedeEletrica/RE_Postes.glb` | postes/fios | 3.3 mil (por peça; arquivo é um conjunto) | 857 | 2.84 M | 2.84 M | 4 / 30 | 8 | 1.3 | sim | poste 150–300 tri; fio 8–24 tri por vão |
| 7 | `Cenario/FrentesPedra/Modulos/floreira_190_105.asset` | casas | 16.7 mil | 107 | 2.09 M | 1.78 M | 3 / 17 | — | 1.6 | sim | 1–3 mil tri/casa |
| 8 | `Cenario/CasasNovas/Praca_Casa1_LOD1.glb` | casas | 21.5 mil | 85 | 1.83 M | 0.0 mil | 12 / 11 | 12 | 1.6 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 9 | `Cenario/CasasNovas/LOD_T30/cidade_lod_t30.asset` | postes/fios | 283.9 mil | 5 | 1.40 M | 0.0 mil | 6 / 28 | — | 25.4 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 10 | `Cenario/Vila/Varal_Vento.glb` | props/outros | 1.33 M | 1 | 1.33 M | 1.33 M | 67 / 67 | 44 | 38.4 | não | prop comum 100–800 tri; destaque até 2–3 mil |
| 11 | `Environment/Shops/BarbeariaDaQuebrada/Models/T22/T22_Barbearia_LOD0.glb` | lojas (fachada+balcao) | 1.21 M | 1 | 1.26 M | 1.26 M | 255 / 261 | 51 | 94.6 | sim | fachada 2–4 mil; interior 5–8 mil |
| 12 | `Cenario/CasasNovas/Praca_Casa2.glb` | casas | 304.5 mil | 4 | 1.22 M | 1.22 M | 42 / 42 | 42 | 31.3 | sim | 1–3 mil tri/casa |
| 13 | `Cenario/ReeloCity/PrediosCentro/203_genipabu_build.glb` | predios | 911.4 mil | 1 | 990.0 mil | 911.4 mil | 2619 / 2618 | 89 | 94.2 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 14 | `Cenario/ReeloCity/PrediosCentro/libertad_-_edificio_c.glb` | predios | 783.5 mil | 1 | 904.0 mil | 783.5 mil | 40 / 39 | 32 | 40.8 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 15 | `Cenario/CasasFavelaLN/CasaFavela_C.glb` | casas | 110.8 mil | 5 | 883.2 mil | 553.9 mil | 96 / 96 | 36 | 23.2 | sim | 1–3 mil tri/casa |
| 16 | `Cenario/RedeEletrica/RE_Fiacao.glb` | postes/fios | 0.8 mil (por peça; arquivo é um conjunto) | 1007 | 846.9 mil | 846.9 mil | 1007 / 2235 | 3 | 12.1 | não | poste 150–300 tri; fio 8–24 tri por vão |
| 17 | `Cenario/CasasNovas/LOD_T30/favela_lod3_t30.asset` | casas | 19.4 mil (biblioteca, média) | 42 | 814.0 mil | 0.0 mil | 4 / 88 | — | 2.6 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 18 | `Cenario/ReeloCity/Estatuas/EstatuaDigo.glb` | props/outros | 701.7 mil | 1 | 701.7 mil | 701.7 mil | 1 / 1 | 1 | 24.6 | sim | prop comum 100–800 tri; destaque até 2–3 mil |
| 19 | `Cenario/ReeloCity/Malhas/LajeNova_v2_LN_Predios.asset` | predios | 58.5 mil | 12 | 687.8 mil | 687.8 mil | 20 / 128 | — | 41.7 | não | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 20 | `Environment/Shops/ReeloBikes/Models/SM_Shop_ReeloBikes.fbx` | interiores | 321.6 mil | 2 | 643.1 mil | 643.1 mil | 9 / ? | — | 10.6 | sim | 3–8 mil tri por cômodo inteiro |
| 21 | `Environment/Shops/ReeloSkate/Models/SM_Shop_ReeloSkate.fbx` | interiores | 293.7 mil | 2 | 587.5 mil | 587.5 mil | 9 / ? | — | 10.9 | sim | 3–8 mil tri por cômodo inteiro |
| 22 | `Cenario/ReeloCity/Malhas/Interior_LojaPipas.asset` | interiores | 163.4 mil (biblioteca, média) | 3 | 533.9 mil | 533.9 mil | 15 / 49 | — | 16.4 | não | 3–8 mil tri por cômodo inteiro |
| 23 | `Cenario/ReeloCity/Malhas/Lago_v3.asset` | terreno/ruas/lago | 505.7 mil (biblioteca, média) | 1 | 505.7 mil | 505.7 mil | 5 / 5 | — | 77.0 | não | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 24 | `Cenario/ReeloCity/PrediosCentro/117_kelowna_3d_residential_tower_demo_okn3d.glb` | predios | 405.1 mil | 1 | 504.3 mil | 405.1 mil | 348 / 347 | 14 | 27.7 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 25 | `Cenario/ReeloCity/Malhas/LN_Predios.asset` | predios | 4.0 mil | 114 | 456.7 mil | 456.7 mil | 1 / 1 | — | 42.2 | não | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 26 | `Cenario/CasasNovas/Vila_Casa2.glb` | casas | 0.9 mil | 459 | 436.1 mil | 436.1 mil | 28 / 28 | 14 | 2.4 | sim | 1–3 mil tri/casa |
| 27 | `Cenario/ReeloCity/PrediosCentro/LOD/libertad_-_edificio_c_LOD1.asset` | predios | 429.7 mil (biblioteca, média) | 1 | 429.7 mil | 0.0 mil | 33 / 33 | — | 43.6 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 28 | `Cenario/CasasNovas/Vila_Casa1.glb` | casas | 0.8 mil | 534 | 416.5 mil | 416.5 mil | 14 / 14 | 7 | 1.3 | sim | 1–3 mil tri/casa |
| 29 | `Cenario/CasasNovas/Predio1.glb` | predios | 383.2 mil | 1 | 383.2 mil | 383.2 mil | 32 / 32 | 32 | 23.7 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 30 | `Cenario/ReeloCity/PrediosCentro/93_mega_moduler_apartment_building.glb` | predios | 364.4 mil | 1 | 383.1 mil | 364.4 mil | 273 / 272 | 7 | 33.7 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 31 | `Cenario/ReeloCity/Malhas/Vila_Casas.asset` | casas | 307.0 mil (biblioteca, média) | 1 | 363.0 mil | 363.0 mil | 1037 / 1041 | — | 42.8 | não | 1–3 mil tri/casa |
| 32 | `Cenario/FrentesPedra/Modulos/ponta_esq_105.asset` | casas | 3.2 mil | 94 | 354.6 mil | 303.2 mil | 3 / 14 | — | 0.3 | sim | 1–3 mil tri/casa |
| 33 | `Cenario/ReeloCity/PrediosCentro/52_residential_complex_modern_apartment_bui.glb` | predios | 328.6 mil | 1 | 353.5 mil | 328.6 mil | 67 / 66 | 24 | 19.5 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 34 | `Cenario/Casa/Oficina_Quintal_G125.glb` | casas | 318.0 mil | 1 | 350.0 mil | 350.0 mil | 71 / 175 | 47 | 16.9 | não | 1–3 mil tri/casa |
| 35 | `Cenario/FrentesPedra/Modulos/painel_50_105_a.asset` | casas | 2.4 mil | 124 | 344.6 mil | 304.0 mil | 3 / 11 | — | 0.3 | sim | 1–3 mil tri/casa |
| 36 | `Cenario/FrentesPedra/Modulos/floreira_160_105.asset` | casas | 13.4 mil | 21 | 335.9 mil | 284.8 mil | 3 / 17 | — | 1.3 | sim | 1–3 mil tri/casa |
| 37 | `Environment/Shops/ReeloBikes_Centro/Models/SM_Shop_ReeloBikes_Centro.fbx` | interiores | 321.2 mil | 1 | 321.2 mil | 321.2 mil | 9 / ? | — | 10.6 | sim | 3–8 mil tri por cômodo inteiro |
| 38 | `Cenario/ReeloCity/PrediosCentro/LOD/52_residential_complex_modern_apartment_bui_LOD1.asset` | predios | 307.4 mil (biblioteca, média) | 1 | 307.4 mil | 0.0 mil | 54 / 54 | — | 36.2 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 39 | `Environment/Shops/ReeloSkate_Centro/Models/SM_Shop_ReeloSkate_Centro.fbx` | interiores | 293.3 mil | 1 | 293.3 mil | 293.3 mil | 9 / ? | — | 10.9 | sim | 3–8 mil tri por cômodo inteiro |
| 40 | `Cenario/ReeloCity/PrediosCentro/15_nine_story_building_of_the_post_soviet.glb` | predios | 216.7 mil | 1 | 286.9 mil | 216.7 mil | 35 / 34 | 18 | 131.4 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 41 | `Cenario/FrentesPedra/Modulos/ponta_dir_105.asset` | casas | 2.5 mil | 96 | 283.6 mil | 239.4 mil | 3 / 14 | — | 0.3 | sim | 1–3 mil tri/casa |
| 42 | `Cenario/CasasNovas/Vila_Casa2_LOD1.glb` | casas | 0.6 mil | 459 | 283.2 mil | 0.0 mil | 14 / 14 | 14 | 2.4 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 43 | `Cenario/ReeloCity/PrediosCentro/LOD/203_genipabu_build_LOD1.asset` | predios | 268.4 mil (biblioteca, média) | 1 | 268.4 mil | 0.0 mil | 37 / 37 | — | 33.5 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 44 | `Cenario/FrentesPedra/Modulos/canto_esq_105.asset` | casas | 5.5 mil | 41 | 265.0 mil | 225.2 mil | 3 / 14 | — | 0.6 | sim | 1–3 mil tri/casa |
| 45 | `Cenario/FrentesPedra/Modulos/canto_dir_105.asset` | casas | 5.9 mil | 38 | 259.1 mil | 220.9 mil | 3 / 14 | — | 0.6 | sim | 1–3 mil tri/casa |
| 46 | `Cenario/Cap2/Resenha_Lanche.glb` | props/outros | 223.1 mil | 1 | 250.2 mil | 250.2 mil | 21 / 27 | 9 | 10.2 | não | prop comum 100–800 tri; destaque até 2–3 mil |
| 47 | `Cenario/CasasNovas/Praca_Casa2_LOD1.glb` | casas | 61.6 mil | 4 | 246.3 mil | 0.0 mil | 42 / 42 | 42 | 13.5 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 48 | `Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset` | terreno/ruas/lago | 245.9 mil | 1 | 245.9 mil | 245.9 mil | 1 / 1 | — | 21.8 | não | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 49 | `Cenario/ReeloCity/PrediosCentro/99_tower_residential_modern_apartment_build.glb` | predios | 148.3 mil | 1 | 238.0 mil | 148.3 mil | 1080 / 1079 | 21 | 26.8 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 50 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q0_4_LOD0.asset` | terreno/ruas/lago | 236.8 mil | 1 | 236.8 mil | 236.8 mil | 1 / 6 | — | 18.4 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 51 | `Cenario/ReeloCity/PrediosCentro/167_a_bim_solution_residential_building_mode.glb` | predios | 145.5 mil | 1 | 234.2 mil | 145.5 mil | 137 / 136 | 25 | 6.6 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 52 | `Cenario/FrentesPedra/Modulos/painel_25_105_a.asset` | casas | 1.5 mil | 134 | 233.5 mil | 204.4 mil | 3 / 11 | — | 0.2 | sim | 1–3 mil tri/casa |
| 53 | `Cenario/ReeloCity/PrediosCentro/B75_one_facade_building.glb` | predios | 175.9 mil | 1 | 227.6 mil | 175.9 mil | 18 / 17 | 12 | 37.5 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 54 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q-1_5_LOD0.asset` | terreno/ruas/lago | 225.5 mil | 1 | 225.5 mil | 225.5 mil | 1 / 5 | — | 17.8 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 55 | `Cenario/ReeloCity/PrediosCentro/LOD/117_kelowna_3d_residential_tower_demo_okn3d_LOD1.asset` | predios | 223.2 mil (biblioteca, média) | 1 | 223.2 mil | 0.0 mil | 16 / 16 | — | 24.8 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 56 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q0_5_LOD0.asset` | terreno/ruas/lago | 209.8 mil | 1 | 209.8 mil | 209.8 mil | 1 / 5 | — | 16.7 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 57 | `Cenario/ReeloCity/Malhas/Cidade_borda.asset` | predios | 161.5 mil (biblioteca, média) | 1 | 208.8 mil | 208.8 mil | 106 / 106 | — | 55.5 | não | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 58 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q1_4_LOD0.asset` | terreno/ruas/lago | 208.0 mil | 1 | 208.0 mil | 208.0 mil | 1 / 6 | — | 16.5 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 59 | `Cenario/ReeloCity/PrediosCentro/B58_apartamento_residencial.glb` | predios | 130.7 mil | 1 | 204.1 mil | 130.7 mil | 452 / 451 | 30 | 17.4 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 60 | `Cenario/RedeEletrica/RE_Tenis.glb` | postes/fios | 195.2 mil | 1 | 195.2 mil | 195.2 mil | 6 / 6 | 2 | 1.7 | não | poste 150–300 tri; fio 8–24 tri por vão |
| 61 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q-2_4_LOD0.asset` | terreno/ruas/lago | 179.6 mil | 1 | 179.6 mil | 179.6 mil | 1 / 6 | — | 14.1 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 62 | `Cenario/ReeloCity/PrediosCentro/LOD/B75_one_facade_building_LOD1.asset` | predios | 175.2 mil (biblioteca, média) | 1 | 175.2 mil | 0.0 mil | 10 / 10 | — | 29.0 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 63 | `Cenario/ReeloCity/Malhas/Quadra_10.asset` | predios | 41.0 mil (biblioteca, média) | 4 | 174.2 mil | 174.2 mil | 12 / 21 | — | 17.5 | não | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 64 | `Cenario/ReeloCity/PrediosCentro/70_commercial_building.glb` | predios | 135.6 mil | 1 | 169.5 mil | 135.6 mil | 21 / 20 | 17 | 17.2 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 65 | `Cenario/ReeloCity/PrediosCentro/LOD/93_mega_moduler_apartment_building_LOD1.asset` | predios | 167.4 mil (biblioteca, média) | 1 | 167.4 mil | 0.0 mil | 254 / 254 | — | 32.2 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 66 | `Cenario/ReeloCity/Malhas/Interior_SedeLinhaFrente.asset` | interiores | 37.8 mil (biblioteca, média) | 4 | 163.7 mil | 163.7 mil | 9 / 16 | — | 3.4 | não | 3–8 mil tri por cômodo inteiro |
| 67 | `Cenario/ReeloCity/PrediosCentro/LOD/15_nine_story_building_of_the_post_soviet_LOD1.asset` | predios | 144.3 mil (biblioteca, média) | 1 | 144.3 mil | 0.0 mil | 19 / 19 | — | 20.7 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 68 | `Cenario/ReeloCity/PrediosCentro/96_background_residential_building_03.glb` | predios | 85.9 mil | 1 | 141.8 mil | 85.9 mil | 409 / 408 | 9 | 3.7 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 69 | `Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset` | terreno/ruas/lago | 139.1 mil | 1 | 139.1 mil | 139.1 mil | 1 / 5 | — | 23.0 | não | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 70 | `Cenario/ReeloCity/Recortes/Chao_lago_margem_v3_zf.asset` | terreno/ruas/lago | 138.9 mil | 1 | 138.9 mil | 138.9 mil | 1 / 1 | — | 12.9 | não | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 71 | `Cenario/CasasNovas/Vila_Casa1_LOD1.glb` | casas | 0.3 mil | 534 | 135.1 mil | 0.0 mil | 7 / 7 | 7 | 1.3 | é LOD (nível distante) | regerar do novo LOD0: 15–25% dele (casa 300–600 tri, prédio 500–1.500) |
| 72 | `Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset` | terreno/ruas/lago | 134.8 mil | 1 | 134.8 mil | 134.8 mil | 1 / 38 | — | 19.9 | não | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 73 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q-2_6_LOD0.asset` | terreno/ruas/lago | 131.1 mil | 1 | 131.1 mil | 131.1 mil | 1 / 6 | — | 10.5 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 74 | `Cenario/ReeloCity/PrediosCentro/Reais/Predio_Q3_106.glb` | predios | 30.1 mil | 3 | 126.5 mil | 30.1 mil | 6 / 25 | 11 | 11.3 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 75 | `Cenario/RedeEletrica/RE_Ramais.glb` | postes/fios | 0.2 mil (por peça; arquivo é um conjunto) | 640 | 124.6 mil | 124.6 mil | 640 / 1299 | 5 | 2.6 | não | poste 150–300 tri; fio 8–24 tri por vão |
| 76 | `Cenario/ReeloCity/PrediosCentro/Reais/Predio_Q21_050.glb` | predios | 29.1 mil | 3 | 123.6 mil | 29.1 mil | 5 / 23 | 11 | 11.2 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 77 | `Cenario/ReeloCity/PrediosCentro/248_classic_argentine_corner_building_3d_iso.glb` | predios | 120.0 mil | 1 | 120.0 mil | 120.0 mil | 3 / 3 | 1 | 10.1 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 78 | `Cenario/ReeloCity/PrediosCentro/sanzio_-_predio.glb` | predios | 76.1 mil | 1 | 119.2 mil | 76.1 mil | 1292 / 1291 | 30 | 9.9 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |
| 79 | `Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q1_6_LOD0.asset` | terreno/ruas/lago | 119.0 mil | 1 | 119.0 mil | 119.0 mil | 1 / 6 | — | 9.5 | sim | ≤ 20–40 mil tri por quadra/setor de 100 m |
| 80 | `Cenario/ReeloCity/PrediosCentro/Reais/Predio_Q3_034.glb` | predios | 28.2 mil | 3 | 118.3 mil | 28.2 mil | 6 / 25 | 11 | 11.2 | sim | 2–6 mil tri/prédio (torre grande até 8 mil) |

### Subtotais por categoria (todos os arquivos-fonte)

| Categoria | Arquivos-fonte | Tri totais | Tri de perto | Tri em LOD1+ | Tri de perto SEM LOD | Tri distintos (memória) | MB dos arquivos |
|---|---:|---:|---:|---:|---:|---:|---:|
| casas | 329 | 59.08 M | 38.81 M | 20.28 M | 1.18 M | 2.20 M | 351 |
| predios | 299 | 15.62 M | 8.13 M | 7.50 M | 2.29 M | 10.28 M | 2173 |
| postes/fios | 13 | 5.73 M | 4.34 M | 1.40 M | 1.49 M | 1.60 M | 64 |
| terreno/ruas/lago | 501 | 5.04 M | 3.74 M | 1.30 M | 1.54 M | 5.04 M | 480 |
| arvores/vegetacao (outro agente) | 12 | 4.74 M | 4.74 M | 0.0 mil | 3.12 M | 1.26 M | 205 |
| props/outros | 215 | 2.85 M | 2.85 M | 0.0 mil | 2.15 M | 2.82 M | 162 |
| interiores | 24 | 2.76 M | 2.76 M | 0.0 mil | 912.8 mil | 1.61 M | 84 |
| lojas (fachada+balcao) | 26 | 1.45 M | 1.35 M | 95.7 mil | 16.1 mil | 1.29 M | 236 |
| personagens/animais (outro agente) | 19 | 1.10 M | 1.10 M | 0.0 mil | 1.10 M | 1.08 M | 40 |
| veiculos (outro agente) | 6 | 161.2 mil | 161.2 mil | 0.0 mil | 161.2 mil | 148.5 mil | 38 |
| **TOTAL** | 1444 | 98.55 M | 67.98 M | 30.57 M | 13.96 M | 27.33 M | 3832 |

### Top 60 malhas individuais por (triângulos × instâncias)

| # | Malha | Arquivo | Categoria | Tri | Vért | Inst. | Tri × inst. | LOD (L0/L1+/sem) | Onde na cena |
|---:|---|---|---|---:|---:|---:|---:|---|---|
| 1 | Praca_Casa1_Fer_forgé | Cenario/CasasNovas/Praca_Casa1.glb | casas | 61.877 | 116.647 | 107 | 6.62 M | 107/0/0 | CasasNovas / Praca |
| 2 | Praca_Casa1_Concrete | Cenario/CasasNovas/Praca_Casa1.glb | casas | 38.100 | 46.583 | 107 | 4.08 M | 107/0/0 | CasasNovas / Praca |
| 3 | Praca_Casa1_Concrete_T30meio | Cenario/CasasNovas/LOD_T30/lod_t30.asset | casas | 19.049 | 25.764 | 167 | 3.18 M | 0/167/0 | CasasNovas / Quadras_T07 |
| 4 | Praca_Casa1_Fer_forgé_T30meio | Cenario/CasasNovas/LOD_T30/lod_t30.asset | casas | 18.563 | 35.378 | 167 | 3.10 M | 0/167/0 | CasasNovas / Quadras_T07 |
| 5 | Praca_Casa1_Concrete | Cenario/CasasNovas/Praca_Casa1.glb | casas | 38.100 | 46.583 | 60 | 2.29 M | 60/0/0 | CasasNovas / Quadras_T07 |
| 6 | Praca_Casa1_Fer_forgé_T30sp | Cenario/CasasNovas/LOD_T30/lod_t30.asset | casas | 35.564 | 65.812 | 60 | 2.13 M | 60/0/0 | CasasNovas / Quadras_T07 |
| 7 | floreira_190_105 | Cenario/FrentesPedra/Modulos/floreira_190_105.asset | casas | 14.252 | 11.500 | 125 | 1.78 M | 125/0/0 | Bairro_Vila / Vila_FrentesPedra |
| 8 | PosteRE_simples_lum | Cenario/RedeEletrica/RE_Postes.glb | postes/fios | 2.784 | 5.352 | 546 | 1.52 M | 546/0/0 | RedeEletrica / RE_Postes |
| 9 | Praca_Casa1_Concrete | Cenario/CasasNovas/Praca_Casa1_LOD1.glb | casas | 7.620 | 12.490 | 167 | 1.27 M | 0/167/0 | CasasNovas / Quadras_T07 |
| 10 | LOD0_Generic.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 17.520 | 22.446 | 69 | 1.21 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 11 | PosteRE_simples_canteiro | Cenario/RedeEletrica/RE_Postes.glb | postes/fios | 4.608 | 9.048 | 211 | 0.97 M | 211/0/0 | RedeEletrica / RE_Postes |
| 12 | LOD0_CF_Fibrocimento.011 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 12.956 | 7.816 | 68 | 0.88 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 13 | LOD0_Generic.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 11.680 | 14.964 | 68 | 0.79 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 14 | Mesh_0.001 | Personagens/digo_novo/digo_novo.glb | personagens/animais | 773.740 | 424.060 | 1 | 0.77 M | 0/0/1 | Moradores / Digo / digo_novo |
| 15 | LIB_ArvoreGLB_3 | Cenario/ReeloCity/Malhas/Bosque.asset | arvores/vegetacao | 3.569 | 5.324 | 209 | 0.75 M | 0/0/209 | Bairro_Praca / Arvore_005 |
| 16 | LOD0_CF_Ferro_grade.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 10.912 | 10.400 | 68 | 0.74 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 17 | LOD1_CF_Ferro_grade.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 10.634 | 11.654 | 68 | 0.72 M | 0/68/0 | CasasNovas / LajeNova_Favela |
| 18 | LOD0_CF_Ferro_grade.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 10.404 | 10.000 | 69 | 0.72 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 19 | LOD0_metal_blanco.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 10.362 | 16.595 | 69 | 0.71 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 20 | (sem nome) | Cenario/ReeloCity/Estatuas/EstatuaDigo.glb | props/outros | 701.732 | 379.428 | 1 | 0.70 M | 1/0/0 | Bairro_Arena / Estatua_Digo |
| 21 | LOD1_CF_Ferro_grade.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 10.126 | 11.254 | 69 | 0.70 M | 0/69/0 | CasasNovas / LajeNova_Favela |
| 22 | LIB_ArvoreGLB_4 | Cenario/ReeloCity/Malhas/Bosque.asset | arvores/vegetacao | 3.569 | 5.360 | 191 | 0.68 M | 0/0/191 | Bairro_Parque / Arvore_bosque_073 |
| 23 | LOD0_Material_23.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 10.000 | 18.670 | 68 | 0.68 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 24 | LOD0_Material_36.011 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 9.717 | 13.502 | 69 | 0.67 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 25 | LOD0_Generic.012 | Cenario/CasasFavelaLN/CasaFavela_A.glb | casas | 23.360 | 29.928 | 26 | 0.61 M | 26/0/0 | CasasNovas / LajeNova_Favela |
| 26 | Poste_LOD1_T30_1 | Cenario/CasasNovas/LOD_T30/cidade_lod_t30.asset | postes/fios | 1.094 | 1.585 | 546 | 0.60 M | 0/546/0 | RedeEletrica / [PI]RE_Postes |
| 27 | LajeNova_v2_LN_Predios | Cenario/ReeloCity/Malhas/LajeNova_v2_LN_Predios.asset | predios | 2.500 | 4.553 | 210 | 0.53 M | 0/0/210 | Bairro_LajeNova / Predio_B6 |
| 28 | LOD0_Material_23.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 7.500 | 14.005 | 69 | 0.52 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 29 | SM_Interior_Detalhes_ReeloBikes | Environment/Shops/ReeloBikes/Models/SM_Shop_ReeloBikes.fbx | interiores | 244.515 | 183.190 | 2 | 0.49 M | 2/0/0 | Lojas_Rodas / PF_loja_bikes_vila / SM_Shop_ReeloBikes |
| 30 | LOD1_Generic.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 7.008 | 10.432 | 69 | 0.48 M | 0/69/0 | CasasNovas / LajeNova_Favela |
| 31 | LOD0_SimplygonCastMaterial.008 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 6.998 | 7.545 | 68 | 0.48 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 32 | LOD0_metal_blanco.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 6.908 | 11.061 | 68 | 0.47 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 33 | CaixaGLB | Cenario/ReeloCity/Malhas/LN_Predios.asset | predios | 4.006 | 2.448 | 114 | 0.46 M | 0/0/114 | Bairro_Vila / Vila_Casas |
| 34 | SM_Interior_Detalhes_ReeloSkate | Environment/Shops/ReeloSkate/Models/SM_Shop_ReeloSkate.fbx | interiores | 223.045 | 165.813 | 2 | 0.45 M | 2/0/0 | Lojas_Rodas / PF_loja_skate_laje / SM_Shop_ReeloSkate |
| 35 | LOD0_CF_Fibrocimento.009 | Cenario/CasasFavelaLN/CasaFavela_A.glb | casas | 15.676 | 9.448 | 26 | 0.41 M | 26/0/0 | CasasNovas / LajeNova_Favela |
| 36 | Line1789534131.002 | /Shops/BarbeariaDaQuebrada/Models/T22/T22_Barbearia_LOD0.glb | lojas (fachada+balcao) | 393.696 | 274.109 | 1 | 0.39 M | 1/0/0 | Bairro_Vila / Lojas_Reelo |
| 37 | cidade_lod_t30 | Cenario/CasasNovas/LOD_T30/cidade_lod_t30.asset | postes/fios | 1.824 | 2.521 | 211 | 0.38 M | 0/211/0 | RedeEletrica / [PI]RE_Postes |
| 38 | LOD0_metal_blanco.012 | Cenario/CasasFavelaLN/CasaFavela_A.glb | casas | 13.816 | 22.116 | 26 | 0.36 M | 26/0/0 | CasasNovas / LajeNova_Favela |
| 39 | Pedras_lago_v3 | Cenario/ReeloCity/Malhas/Lago_v3.asset | terreno/ruas/lago | 359.040 | 236.765 | 1 | 0.36 M | 0/0/1 | Pedras_lago |
| 40 | Ruas_ligacao | Cenario/ReeloCity/Malhas/Ruas_ligacao.asset | arvores/vegetacao | 3.569 | 5.320 | 98 | 0.35 M | 0/0/98 | Bairro_Centro / Arvore_209.001 |
| 41 | favela_lod3_t30 | Cenario/CasasNovas/LOD_T30/favela_lod3_t30.asset | casas | 4.969 | 5.735 | 69 | 0.34 M | 0/69/0 | CasasNovas / LajeNova_Favela |
| 42 | Praca_Casa2_Material.023 | Cenario/CasasNovas/Praca_Casa2.glb | casas | 82.410 | 49.512 | 4 | 0.33 M | 4/0/0 | CasasNovas / Quadras |
| 43 | PosteRE_trafo_lum | Cenario/RedeEletrica/RE_Postes.glb | postes/fios | 3.420 | 6.468 | 96 | 0.33 M | 96/0/0 | RedeEletrica / RE_Postes |
| 44 | LOD1_Generic.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 4.672 | 6.956 | 68 | 0.32 M | 0/68/0 | CasasNovas / LajeNova_Favela |
| 45 | painel_50_105_a | Cenario/FrentesPedra/Modulos/painel_50_105_a.asset | casas | 2.156 | 1.758 | 141 | 0.30 M | 141/0/0 | Bairro_Vila / Vila_FrentesPedra |
| 46 | ponta_esq_105 | Cenario/FrentesPedra/Modulos/ponta_esq_105.asset | casas | 2.756 | 2.250 | 110 | 0.30 M | 110/0/0 | Bairro_Vila / Vila_FrentesPedra |
| 47 | floreira_190_105_LOD1 | Cenario/FrentesPedra/Modulos/floreira_190_105.asset | casas | 2.414 | 3.022 | 125 | 0.30 M | 0/125/0 | Bairro_Vila / Vila_FrentesPedra |
| 48 | LOD0_CF_Ferro_grade.012 | Cenario/CasasFavelaLN/CasaFavela_A.glb | casas | 11.568 | 11.080 | 26 | 0.30 M | 26/0/0 | CasasNovas / LajeNova_Favela |
| 49 | ?media | Cenario/CasasNovas/Praca_Casa1_LOD1.glb | casas | 1.793 | 3.370 | 167 | 0.30 M | 0/167/0 | CasasNovas / Quadras_T07 |
| 50 | LOD1_CF_Ferro_grade.012 | Cenario/CasasFavelaLN/CasaFavela_A.glb | casas | 11.346 | 12.388 | 26 | 0.29 M | 0/26/0 | CasasNovas / LajeNova_Favela |
| 51 | LOD1_metal_blanco.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 4.144 | 8.307 | 69 | 0.29 M | 0/69/0 | CasasNovas / LajeNova_Favela |
| 52 | floreira_160_105 | Cenario/FrentesPedra/Modulos/floreira_160_105.asset | casas | 11.392 | 9.214 | 25 | 0.28 M | 25/0/0 | Bairro_Vila / Vila_FrentesPedra |
| 53 | LOD0_Caixa D´água.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 4.006 | 2.448 | 69 | 0.28 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 54 | LOD0_Caixa D´água.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 4.006 | 2.448 | 68 | 0.27 M | 68/0/0 | CasasNovas / LajeNova_Favela |
| 55 | LOD1_Material_23.015 | Cenario/CasasFavelaLN/CasaFavela_D.glb | casas | 4.000 | 8.328 | 68 | 0.27 M | 0/68/0 | CasasNovas / LajeNova_Favela |
| 56 | LOD0_CF_Cortina_bege.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 3.928 | 4.704 | 69 | 0.27 M | 69/0/0 | CasasNovas / LajeNova_Favela |
| 57 | LOD1_Material_36.011 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 3.886 | 5.803 | 69 | 0.27 M | 0/69/0 | CasasNovas / LajeNova_Favela |
| 58 | LOD0_Material_23.012 | Cenario/CasasFavelaLN/CasaFavela_A.glb | casas | 10.000 | 18.670 | 26 | 0.26 M | 26/0/0 | CasasNovas / LajeNova_Favela |
| 59 | Favela_LOD3_T30_2 | Cenario/CasasNovas/LOD_T30/favela_lod3_t30.asset | casas | 3.741 | 4.282 | 68 | 0.25 M | 0/68/0 | CasasNovas / LajeNova_Favela |
| 60 | LOD0_CF_Concreto.013 | Cenario/CasasFavelaLN/CasaFavela_B.glb | casas | 3.672 | 3.264 | 69 | 0.25 M | 69/0/0 | CasasNovas / LajeNova_Favela |

## 4. LOD

| Item | Valor |
|---|---|
| LODGroups | 5.625 (nenhum desligado) |
| Nº de níveis | 1 nível: 1.113 (só corte por distância) · 2 níveis: 2.009 · 3 níveis: 2.335 · 4 níveis: 168 |
| Transição LOD0→LOD1 (altura na tela) | ≤ 10%: 1.607 · 10–20%: 1.371 · 20–40%: 1.178 · > 40%: 356 |
| Corte final (some) | ≤ 0,5%: 1.339 · 0,5–1%: 1.035 · 1–2%: 2.353 · 2–5%: 897 |
| Padrões mais comuns | (22% → some 1,2%) ×1.071 · (12% → 4%) ×857 · (só some a 1,2%) ×750 · (6,6/2,7/0,4%) ×373 · (45/15/6/1,2%) ×168 casas favela · (45/22/1,2%) ×167 Praça T07 |
| lodBias (`ProjectSettings/QualitySettings.asset`) | Very Low 0,3 · Low 0,4 · Medium 0,7 · High 1 · Very High 1,5 · Ultra 2. `Scripts/Mundo/PcFraco.cs` limita a 0,7–0,85 em placa fraca |

**O problema não é falta de LODGroup nas casas. É que o LOD1 delas continua pesado:**
* `Praca_Casa1`: LOD0 105 mil → "LOD1" `LOD_T30/lod_t30.asset` (T30meio) **37,6 mil** → `Praca_Casa1_LOD1.glb` 21,5 mil. O primeiro degrau distante ainda equivale a ~12 casas do SA.
* `CasaFavela_A/B/C/D`: LOD0 82–130 mil → LOD1 39–59 mil → LOD2 8,7–15,8 mil (`favela_lod3_t30.asset` ~5 mil). **Até o último nível tem 3–5× uma casa inteira do SA.**
* Prédios do Centro: LOD1 em `Cenario/ReeloCity/PrediosCentro/LOD/*_LOD1.asset` com 50–80% do LOD0 (ex.: `libertad_-_edificio_c` 783 mil → 430 mil).


### Malhas pesadas (≥ 3 mil tri) SEM LOD — top 30 de 308 (10,76 M tri em 1.422 usos)

Por categoria: vegetação 2,96 M · props 1,80 M · terreno 1,68 M · prédios 1,40 M · personagens 1,10 M · interiores 0,85 M · casas 0,54 M · postes 0,38 M.

| Malha | Arquivo | Categoria | Tri | Inst. sem LOD | Tri × inst |
|---|---|---|---:|---:|---:|
| Mesh_0.001 | Personagens/digo_novo/digo_novo.glb | personagens/animais | 773.740 | 1 | 0.77 M |
| LIB_ArvoreGLB_3 | Cenario/ReeloCity/Malhas/Bosque.asset | arvores/vegetacao | 3.569 | 209 | 0.75 M |
| LIB_ArvoreGLB_4 | Cenario/ReeloCity/Malhas/Bosque.asset | arvores/vegetacao | 3.569 | 191 | 0.68 M |
| CaixaGLB | Cenario/ReeloCity/Malhas/LN_Predios.asset | predios | 4.006 | 114 | 0.46 M |
| Pedras_lago_v3 | Cenario/ReeloCity/Malhas/Lago_v3.asset | terreno/ruas/lago | 359.040 | 1 | 0.36 M |
| Ruas_ligacao | Cenario/ReeloCity/Malhas/Ruas_ligacao.asset | arvores/vegetacao | 3.569 | 98 | 0.35 M |
| Chao_grama_cidade_subestacao | o/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset | terreno/ruas/lago | 245.926 | 1 | 0.25 M |
| LajeNova_v2_LN_Vegetacao | Cenario/ReeloCity/Malhas/LajeNova_v2_LN_Vegetacao.asset | arvores/vegetacao | 3.569 | 50 | 0.18 M |
| LIB_Arvore_media2 | Cenario/ReeloCity/Malhas/Vegetacao.asset | arvores/vegetacao | 3.513 | 44 | 0.15 M |
| LIB_Arvore_media | Cenario/ReeloCity/Malhas/Vegetacao.asset | arvores/vegetacao | 3.511 | 44 | 0.15 M |
| LIB_Arvore_media2_escuro | Cenario/ReeloCity/Malhas/Vegetacao.asset | arvores/vegetacao | 3.513 | 42 | 0.15 M |
| LIB_Arvore_media2_claro | Cenario/ReeloCity/Malhas/Vegetacao.asset | arvores/vegetacao | 3.513 | 40 | 0.14 M |
| Calcadas_t18 | Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset | terreno/ruas/lago | 139.088 | 1 | 0.14 M |
| Chao_lago_margem_v3_zf | Cenario/ReeloCity/Recortes/Chao_lago_margem_v3_zf.asset | terreno/ruas/lago | 138.870 | 1 | 0.14 M |
| Preenchimento_frestas_t18 | hops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset | terreno/ruas/lago | 134.837 | 1 | 0.13 M |
| LIB_Arvore_media_escuro | Cenario/ReeloCity/Malhas/Vegetacao.asset | arvores/vegetacao | 3.511 | 38 | 0.13 M |
| LIB_Arvore_media_claro | Cenario/ReeloCity/Malhas/Vegetacao.asset | arvores/vegetacao | 3.511 | 36 | 0.13 M |
| Movel_relogio | Cenario/ReeloCity/Malhas/Interior_LojaPipas.asset | interiores | 23.999 | 5 | 0.12 M |
| MDCNRCTUP740_LOD0_lambert1_0 | Cenario/Casa/Oficina_Quintal_G125.glb | casas | 119.986 | 1 | 0.12 M |
| StitchMatShape_127574_Material1094 | Cenario/Vila/Varal_Vento.glb | props/outros | 112.508 | 1 | 0.11 M |
| StitchMatShape_128590_Material1094 | Cenario/Vila/Varal_Vento.glb | props/outros | 112.508 | 1 | 0.11 M |
| StitchMatShape_130377_Material1094 | Cenario/Vila/Varal_Vento.glb | props/outros | 112.508 | 1 | 0.11 M |
| StitchMatShape_132157_Material1094 | Cenario/Vila/Varal_Vento.glb | props/outros | 112.508 | 1 | 0.11 M |
| Saco_Pao_Kraft | Cenario/Cap2/Resenha_Lanche.glb | props/outros | 97.904 | 1 | 0.10 M |
| Tenis_Direito | Cenario/RedeEletrica/RE_Tenis.glb | postes/fios | 24.034 | 4 | 0.10 M |
| Tenis_Esquerdo | Cenario/RedeEletrica/RE_Tenis.glb | postes/fios | 24.034 | 4 | 0.10 M |
| Movel_painel_perfurado | Cenario/ReeloCity/Malhas/Interior_LojaPipas.asset | interiores | 24.000 | 4 | 0.10 M |
| Movel_engradado_plastico | Cenario/ReeloCity/Malhas/Interior_SedeLinhaFrente.asset | interiores | 19.054 | 5 | 0.10 M |
| Quadra_10 | Cenario/ReeloCity/Malhas/Quadra_10.asset | predios | 4.006 | 22 | 0.09 M |
| AbGLB_porta_loja | Cenario/ReeloCity/Malhas/06_Apoio.asset | casas | 4.000 | 20 | 0.08 M |

## 5. Personagens

| Personagem | Tri | Ossos / SMR | Observação |
|---|---:|---|---|
| NPC (avatar próprio, `AvatarProprio/Malhas`) – corpo | ≈ 15,3 mil (11 partes, ex.: `AvatarBase_recmDqoKYpEG1TQV_0..10.asset`; maior parte `_6` 6.224 tri) | até 67 ossos por SMR; esqueleto `Resources/AvatarProprio/EsqueletoAvatar.prefab` 139 transforms | `_3` (cabeça) tem 70 blend shapes = 5,5 MB por arquivo para 3,6 mil tri |
| NPC – roupas (574 arquivos) | mediana 4,2 mil, máx 14,4 mil (`WardrobeGear_recVNl1nfSXQgkd9P_11`) | até 37 ossos | blend shapes até 84 (8,6 MB num arquivo de 2,4 mil tri); 611 MB de arquivos |
| NPC – versão `AvatarProprio/Baixo/Malhas` | **corpo igual (mesmos 15,3 mil)**, roupa mediana 3,7 mil | até 31 | o "Baixo" só reduz textura/roupa: **o corpo não tem LOD de malha** |
| **NPC montado (corpo + 3–4 peças)** | **≈ 28–35 mil** | 4–6 SMR por NPC | SA: 1–2 mil, ou seja **~20× acima** |
| Digo (`Resources/DigoGenies2/Digo_genies2.prefab`) | 184 mil no prefab; **≈ 135 mil visíveis** | 17 SMR, 156 transforms | **`Digo2_cabeca.asset` 98.753 tri / 64.466 vért.**; corpo 4 partes 13,7 mil; cada roupa ≈ 7,3 mil (10 roupas alternativas carregadas juntas) |
| Digo antigo na cena (`Personagens/digo_novo/digo_novo.glb`) | **773.740 tri / 424 mil vért.**, ativo em `Moradores/Digo/digo_novo` | – | 41 MB legível (`tools/web/relatorio_malhas_legiveis.txt`); confirmar se ainda é usado |
| Estátua do Digo (`Cenario/ReeloCity/Estatuas/EstatuaDigo.glb`) | 701.732 tri, 1 malha | – | é um objeto parado; o SA usaria 2–5 mil |
| `seu_carlos.gltf` (6 SMR salvos na cena) | – | 24 ossos | NPC antigo em glTF |

**Quantos NPCs**: `Scripts/Avatar/NpcsGenies.cs` tem ~24 NPCs nomeados (Specs) + `QtdExtras = 136` moradores extras, ≈ 160 no total. No perfil mínimo,
`Scripts/Mundo/OrcamentoVideo.cs` (`MoradoresExtras` → 30, raio 45 m) deixa ≈ 54.
* **Custo com todos carregados**: 160 × ~32 mil ≈ **5,1 M tri skinned**, refeitos todo quadro, mais o Digo (135 mil). No perfil mínimo: 54 × 32 mil ≈ 1,7 M.
* O GTA SA tinha ~20–40 pedestres × 1–2 mil ≈ 40–80 mil tri.
* Animais (cães Bublisher, galinhas, gatos em `Resources/Animais`) **não foram medidos aqui** (são FBX/prefab fora da cena). O kit de cães tem texturas 4096² (21 MB cada em `tools/web/medida_antes.txt`). Veículos e vegetação ficam com os outros agentes.

## 6. Interiores e coisas escondidas que ficam carregadas

Nada disto é trocado por distância: tudo vive na cena o tempo inteiro.

| O que | Onde | Tri |
|---|---|---:|
| Interior da Reelo Bikes (Vila ×2 + Centro ×1) | `Environment/Shops/ReeloBikes*/Models/SM_Shop_ReeloBikes*.fbx` → `SM_Interior_Detalhes_*` 244.515 tri cada | 0,96 M |
| Interior da Reelo Skate (×2 + Centro) | `Environment/Shops/ReeloSkate*/Models/SM_Shop_ReeloSkate*.fbx` → `SM_Interior_Detalhes_*` 223.045 tri cada | 0,88 M |
| Barbearia T22 | `Environment/Shops/BarbeariaDaQuebrada/Models/T22/T22_Barbearia_LOD0.glb` (255 malhas, 51 materiais, 94,6 MB) | 1,26 M |
| Loja de pipas (móveis de 24 mil tri: relógio ×5, painel ×4) | `Cenario/ReeloCity/Malhas/Interior_LojaPipas.asset` | 0,53 M |
| Sede Linha de Frente (engradado 19 mil ×5) | `Cenario/ReeloCity/Malhas/Interior_SedeLinhaFrente.asset` | 0,16 M |
| Interiores em prédios do Centro | `Predio_Q21_045` 238 mil, `Q4_018` 200 mil, `Q7_024` 187 mil, `Q9_013` 135 mil | 0,8 M |
| Raiz `Interiores` (barbearia, casa, roupas) | cena | 0,2 M |
| **Objetos desativados (499 GO)** | `Cap2_Resenha_Lanche` 250 mil, `Arvore_209.001` 182 mil, `Paisagismo` Arena 101 mil, `cadeira_barbeiro` 83 mil, `Cap2_Cartaz_Campeonato` 81 mil, `Interior_casa/cena` 62 mil… | **1,6 M** (na memória, sem desenhar) |
| Colisores de malha | 13.603 malhas | 15,8 M (CPU) |


## 7. Comparação com o GTA San Andreas

| Tipo | GTA SA (referência) | Pipa Verse hoje (LOD0) | Quanto acima |
|---|---:|---:|---:|
| Casa comum | 1–3 mil | Vila_Casa1/2/3: 0,8–1,5 mil ✅ (mas a fachada `FrentesPedra` põe 2–17 mil por módulo); **Praca_Casa1 105 mil; CasaFavela 82–130 mil; Praca_Casa2 305 mil** | **35–100×** (Praça/Favela) |
| Prédio comum | 2–5 mil | Centro: mediana 18,4 mil, 18 prédios > 50 mil, máx 911 mil (`203_genipabu_build.glb`); `Predio1.glb` 383 mil; Laje Nova `LajeNova_v2_LN_Predios` ≈ 3,3 mil por peça ✅ | **4–180×** |
| NPC | 1–2 mil | 28–35 mil; Digo 135 mil | **20×**; Digo 70× |
| Carro | 3–5 mil | 0,15 M no total da cena (outro agente) | – |
| Poste | 100–300 | `RE_Postes.glb` 3,3 mil por poste (857 postes) | **11–30×** |
| Fio | 8–24 por vão | `RE_Fiacao.glb` ≈ 840 por vão (1.007 vãos) | **35–100×** |
| Árvore | 300–800 | 3,5 mil (`Bosque.asset`, `Vegetacao.asset`), sem LOD (outro agente) | **5–10×** |
| Tri por quadro | ~50–150 mil | de perto, sem corte: 68 M; ver o que a câmera alcança em `WebSetoresV6` (versão distante 18,1 M) | – |
| Distância de visão | curta, névoa + LOD baixíssimo | névoa linear 200–650 m (`RenderSettings` da cena) | – |

## 8. Os 10 maiores ganhos

Valores em triângulos **de perto** (LOD0 + sem LOD). Os de LOD1+ entram entre parênteses. Os MB contam malha distinta na GPU, e o arquivo-fonte vem à parte.

| # | Alvo | Hoje | Meta | Ganho estimado | Como fazer sem mudar o visual de perto |
|---:|---|---:|---:|---|---|
| 1 | **Casas da favela** `CasasFavelaLN/CasaFavela_A/B/C/D.glb` (168 casas) | 15,7 M (+8,6 M LOD1/2) | 168 × 3 mil = 0,5 M | **−15,2 M** (−8,4 M LOD); arquivos 78 MB → ~10 MB | Refazer a casa low poly no Blender **com a mesma silhueta e o mesmo tamanho** (LEI das medidas). Grades, cortinas, fiação e caixa d'água viram **plano com textura alfa assada** (bake normal/AO do high poly no low). Esconder o que fica atrás da laje/parede. LOD1 a ~800, LOD2 a ~250. |
| 2 | **Casas da Praça** `CasasNovas/Praca_Casa1.glb` (≈129 cópias) + `LOD_T30/lod_t30.asset` + `Praca_Casa1_LOD1.glb` | 13,5 M (+10,3 M) | 129 × 2,5 mil = 0,3 M | **−13,2 M** (−10 M LOD) | 59% da casa é **`Fer_forgé` (ferro forjado) com 61,9 mil tri**: trocar por cartão com textura alfa. `Concrete` 38,1 mil vira 1–2 mil com bake de normal. Regerar os LODs a partir do novo LOD0. |
| 3 | **Prédios do Centro** `Cenario/ReeloCity/PrediosCentro/*.glb` (81 modelos) | 5,45 M (+3,1 M) · **10,3 M tri distintos** | 81 × 5 mil = 0,4 M | **−5 M de perto; −8,5 M distintos ≈ −550 MB de malha**; 1,8 GB de arquivos | Prédio de fundo = caixa com fachada assada (bake). Destaque (ex.: `203_genipabu_build`, `libertad_-_edificio_c`, `117_kelowna`, `93_mega_moduler`, `52_residential`) com 6–8 mil. Interior dos prédios `Q21_045/Q4_018/Q7_024/Q9_013` apagado (não se entra). |
| 4 | **Colisores de malha** (24.456 → 13.603 malhas) | 15,8 M tri de colisão, 22 M vért. | 1–2 M | **−14 M; ≈ −0,7–1 GB de RAM** (PhysX + cópia legível) | **Zero mudança visual.** Prédio/casa vira BoxCollider ou malha de colisão de 50–300 tri. Chão segue exato só onde se pisa. A build já trocou 5.321 colisores de prédio (`relatorio_malhas_reduzidas.txt`); levar isso para o projeto. |
| 5 | **Fachadas `FrentesPedra/Modulos`** (floreira_190 14–17 mil × 107, floreira_160, cantos, pontas, painéis: 51 arquivos) | 4,16 M | ≤ 500 tri por módulo ≈ 0,4 M | **−3,8 M** | A pedra é relevo: bake de normal do módulo high poly sobre uma placa de 20–100 tri. Floreira = vaso de ~300 + cartões de planta. |
| 6 | **Rede elétrica** `RedeEletrica/RE_Postes.glb` (857), `RE_Fiacao.glb` (1.007 vãos), `RE_Ramais.glb`, `RE_Tenis.glb` (195 mil!) | 4,0 M | 0,35 M | **−3,6 M**; 12 MB de fiação | Poste em 200–300 tri (cruzeta e isolador com normal map). Fio = tubo de 3 lados × 8 segmentos (24 tri/vão), ou uma linha só no shader. Tênis no fio: 400 tri por par. |
| 7 | **Interiores de loja sempre carregados** (Bikes ×3, Skate ×3, Barbearia T22, Loja de Pipas, Sede) | ≈ 3,8 M | 5–8 mil por loja ≈ 0,07 M | **−3,7 M; ≈ −250 MB de malha** (os `SM_Interior_Detalhes` têm 28 MB cada no editor) | Interior só carrega ao entrar (cena aditiva, como o `Quarto.unity`). Detalhe miúdo da prateleira vira cartão; rodas e peças repetidas viram instâncias de uma malha leve. |
| 8 | **NPCs** (≈ 160 × 32 mil) + **Digo** (cabeça 98,7 mil) | 5,1 M skinned (perfil mín. 1,7 M) | NPC 8 mil de perto, 2 mil a 10 m, 500 a 30 m | **−4 M skinned**; menos CPU de skinning | LOD de malha por peça (corpo e roupa juntos em 1 SMR por nível); blend shapes só no LOD0 e só na cabeça. Cabeça do Digo de 98,7 mil para 12–15 mil com bake de normal (o rosto fica igual de perto). |
| 9 | **Props únicos gigantes**: `Vila/Varal_Vento.glb` 1,33 M (67 peças, 38 MB), `digo_novo.glb` 0,77 M (Digo antigo ativo na cena), `EstatuaDigo.glb` 0,70 M, `Casa/Oficina_Quintal_G125.glb` 0,35 M, `Cap2/Resenha_Lanche.glb` 0,25 M (desativado), `Predio1.glb` 0,38 M, `Praca_Casa2.glb` 1,22 M | ≈ 5 M | ≈ 0,1 M | **−4,9 M; ≈ −150 MB** | Roupa no varal = tecido de 200–500 tri (simulação assada). Estátua com 5 mil + normal map. Digo antigo: confirmar com o Eduardo e **apagar** (LEI "substituído = apagado"). Saco de pão / garrafa PET: 200–300 tri. |
| 10 | **Chão / ruas / lago**: `MalhaViaria/LN_R1/LN_R1_Q*_LOD0.asset` (6 quadras, 119–237 mil cada), `Chao_grama_cidade_subestacao` 246 mil, `Lago_v3` (pedras 359 mil), `Calcadas_t18` 139 mil, `Preenchimento_frestas_t18` 135 mil, `Chao_lago_margem_v3_zf` 139 mil | 3,7 M | 1,0 M | **−2,7 M; ≈ −180 MB** | Área plana não precisa de densidade: decimar com bordas e UV travadas (o que se pisa fica no mesmo lugar, colisão exata). Pedras do lago com LOD e bake. |

**Soma**: ≈ −56 M tri de perto (de 68 M) e −30 M em LOD1+, mais −14 M de colisão. Em memória: ≈ −1,0 a −1,3 GB entre malha e colisão.

Mesmo assim, para caber em **512 MB de vídeo / 4 GB de RAM** também é preciso carregar por partes (LEI "carregar por partes"; `WebSetoresV6`/Addressables já existe na cópia) e cuidar das texturas (outro relatório).

## 9. Como medir de novo

* `PYTHONIOENCODING=utf-8 python cena.py <ReeloCity.unity> cena.json` → `agg.py` → `cat.py` / `rank.py` / `lod.py` (scratchpad da sessão).
* **Limites da medição**:
  * 84 malhas (4.675 usos, 4,8 M tri) de `.glb` cujo nome do objeto não casou com o nó do glTF entraram com a média do arquivo.
  * As 14 PrefabInstances de `.prefab` (BMX, skates, 3 lojas `PF_Shop_*`) não foram abertas.
  * Overrides de `m_IsActive` dentro de prefab foram aproximados.
  * MB é estimativa (44 B/vértice); o real depende do formato de vértice.
  * Animais e o tráfego gerado em runtime não estão na cena e não foram medidos.
