# Auditoria de texturas, materiais e sombras — 12/11/2026

Somente leitura. Nenhum arquivo do projeto foi alterado; o Unity não foi aberto. Os números saíram de scripts Python que leem
os `.meta`, `.mat`, `.unity`, `.prefab`, `.glb` e as imagens (cabeçalho PIL), mais os relatórios que o pipeline otimizado já grava
em `tools/web/relatorio_*.txt`. Scripts: `auditoria.py`, `analise.py`, `mats2.py`, `mapas.py` (pasta de rascunho da sessão).

**Escopo do "usado pelo jogo"**: fechamento de dependências (GUIDs no texto YAML; `.fbx` pelo `.meta`; `.gltf` pelas URIs) a partir
das 3 cenas de `PipaVerse-Unity63/ProjectSettings/EditorBuildSettings.asset` (`Abertura`, `Quarto`, `ReeloCity`) **mais** tudo que
está em pastas `Resources` (fora de Genies/Editor). 13.673 assets: 5.960 vêm das cenas e 7.830 vêm de Resources (há interseção).

**Como a memória foi estimada**: lado efetivo = fonte limitada pelo `maxTextureSize` do `.meta` (Standalone se tiver override,
senão Default), NPOT levado à potência de 2. Formato pela regra do importador no PC: sem compressão = RGBA32 (4 B/px), DXT1 0,5 B/px,
DXT5/BC7/BC5 1 B/px, mipmaps ×4/3. Alfa = a imagem tem canal alfa (o Unity às vezes escolhe DXT1 quando o alfa é todo opaco: aqui
o DXT5 é **teto**). É a memória com tudo carregado na resolução de importação, **antes** do `globalTextureMipmapLimit` (½ do lado
= ¼ da memória no PC fraco; ¼ do lado = 1/16 no perfil mínimo) e do streaming.

> **Ponto importante para ler os números**: o jogo que o Eduardo testa é a build otimizada feita na cópia
> `D:\Pipa Verse\PipaVerse-Web` (ferramentas em `Assets/WebOtimizar/Editor`). Ela **já** limita textura de cenário/personagem a 1024
> (interface/céu/fotos 2048), comprime tudo em DXT1/DXT5/BC5/BC7, liga streaming no cenário, reduz o catálogo do avatar a 512 e
> tira o Read/Write das malhas de glb. Por isso os maiores ganhos que sobram **não são de textura**: são de **sombra, luz e
> material**, que o pipeline não toca (o `PipaVerse_URP.asset` das duas cópias é igual, só difere em `m_PrefilteringModeAdditionalLightShadows`).

---

## 1. Texturas

### 1.1 Totais (projeto-fonte `PipaVerse-Unity63`)

| grupo | qtd | MB na GPU (como está no .meta) | MB sem compressão (mesmo tamanho) | MB da fonte em RGBA32 |
|---|---|---|---|---|
| texturas importadas (.png/.jpg/.tga/.psd/.exr) usadas | **2.254** | **3.693** | 17.096 | 26.774 |
| … referenciadas pelas cenas da build | 1.229 | 1.166 (812 com streaming) | — | — |
| … só em Resources (carregadas por código, sob demanda) | 1.025 | 2.527 (1.975 = `PipaVerse/AvatarProprio`) | — | — |
| texturas `.asset` geradas (catálogo do avatar, `AvatarProprio/Texturas`) | 1.218 | 2.424 (BC7 1.711 · BC5 699 · RGBA32 13) | 9.656 | — |
| imagens **embutidas** em .glb/.gltf referenciados | 1.791 (em 346 arquivos) | 16.427 se fossem usadas (glTFast importa em RGBA32) | — | — |

Imagens embutidas nos glb: as cenas usam as cópias `*_compr.mat` que apontam para `PipaVerse/TexturasGlb` (665 PNG, 372 MB, todas
com streaming). O relatório da última build otimizada (`tools/web/relatorio_imagens_gltf.txt`, 10/11) confirma **0 imagens de glb
restantes** na build: os 16,4 GB são só o pior caso se algum renderer voltar a apontar para o material original do .glb.
Total medido pela build otimizada (mesmo relatório): **3.425 texturas, 2.025 MB** (avatar 998 MB · mundo 975 MB · dados 42 MB · UI 9 MB).

Avatar `.asset` no projeto-fonte: 582 de 2048 px com **1 mip só** (`m_MipCount: 1`) — nem o `globalTextureMipmapLimit` nem o streaming
conseguem reduzi-las. Na cópia otimizada já estão em 512, BC5/DXT, com 10 mips e `m_IgnoreMipmapLimit: 1` (conferido em
`PipaVerse-Web/Assets/PipaVerse/AvatarProprio/Texturas/*lennonStella*NormalAO.asset`).

### 1.2 Por resolução, tipo e formato (texturas importadas)

| lado | qtd (fonte) | qtd (efetiva, após maxTextureSize) | MB (efetiva) |
|---|---|---|---|
| 8K | 2 (`seu_carlos_tex0`, `dona_lucia_tex0`, limitadas a 2048) | 0 | 0 |
| 4K | 63 | **9** | 181 |
| 2K | 774 | **474** | 2.419 |
| 1K | 841 | 1.213 | 1.030 |
| 512 | 191 | 175 | 41 |
| < 512 | 383 | 383 | 22 |

- **Normal maps: 379 (1.210 MB = 33% da memória de textura importada)**; 154 deles nas cenas (222 MB).
- Formatos: DXT1 988 (613 MB) · DXT5 515 (1.418 MB) · BC5/DXT5nm 379 (1.210 MB) · BC7 231 (407 MB) · **RGBA32 sem compressão 138 (41 MB, quase tudo UI — LEI da UI)** · BC6H 2 · R16 1.
- Streaming ligado: 1.197 (1.043 MB). `ignoreMipmapLimit`: 61 (32 MB). Sem mipmap: 180. Read/Write: 1. Crunch: 22.
- `maxTextureSize`: 1024 → 1.277 · 2048 → 738 · 4096 → 3 · **8192 → 6** (os 6 `Personagens/Jogaveis/*_tex0.png`, 4096 BC7, 21,3 MB cada = 128 MB; na cópia otimizada caem para 1024).
- 56 texturas têm fonte ≥ 4K mas já estão limitadas pelo `maxTextureSize`.
- As 9 de 4K efetivas: os 6 jogáveis + `Assets/Bublisher/3D Stylized Animated Dogs Kit/Textures/*` (BaseColor, Normal, MetallicSmoothness, 4096, 53 MB).

### 1.3 Por pasta (texturas importadas usadas)

| pasta | qtd | MB atual | MB sem compressão | ≥ 2K efetivas |
|---|---|---|---|---|
| PipaVerse/AvatarProprio | 609 | 1.975,4 | 7.902,2 | 338 |
| PipaVerse/TexturasGlb | 665 | 371,7 | 2.867,8 | 0 |
| PipaVerse/Cenario/ReeloCity | 230 | 234,1 | 1.248,8 | 11 |
| PipaVerse/Personagens/digo_genies2 | 39 | 198,0 | 792,0 | 37 |
| PipaVerse/Personagens/Jogaveis | 6 | 128,0 | 512,0 | 6 |
| PipaVerse/Personagens/Npcs | 17 | 90,7 | 362,7 | 17 |
| PipaVerse/Environment/Shops | 89 | 71,8 | 353,4 | 0 |
| PipaVerse/PipasModelos | 99 | 71,0 | 378,7 | 0 |
| PipaVerse/Animais | 20 | 70,7 | 329,4 | 15 |
| PipaVerse/Resources/PipaRealista | 21 | 57,2 | 305,7 | 16 |
| Bublisher (cachorros) | 3 | 53,3 | 256,0 | 3 |
| PipaVerse/Cenario/PlantasPraca | 13 | 47,3 | 192,0 | 11 |
| PipaVerse/Texturas | 60 | 43,2 | 258,1 | 2 |
| PipaVerse/Cenario/FrentesPedra | 17 | 32,0 | 170,7 | 5 (sem streaming) |
| PipaVerse/Resources/TelaInicial | 2 | 21,3 | 21,3 | 2 (UI, RGBA32) |
| PipaVerse/Interiores/Modelos | 26 | 20,3 | 98,7 | 0 |
| #NVJOB Boids | 24 | 19,4 | 100,0 | 0 |
| PipaVerse/Acessorios | 25 | 18,7 | 116,3 | 0 |
| PipaVerse/Cenario/Hall | 7 | 18,7 | 149,3 | 7 (sem streaming) |
| PipaVerse/Cenario/CasasNovas | 15 | 16,7 | 66,7 | 0 |

Imagens embutidas nos glb, por pasta (pior caso RGBA32): Cenario/ReeloCity 933 imagens (11.420 MB) · Environment/Shops 108 (1.461) ·
CasasFavelaLN 170 (867) · CasasNovas 192 (783) · Veiculos 156 (764) · Cenario/Casa 102 (536) · Prologo 91 (368).
Maior .glb: `Cenario/ReeloCity/PrediosCentro/55_textured_3_story_plaster_building.glb` (51 imagens 2048, 1.088 MB RGBA32 / 171 MB em DXT).
75 glb têm imagem de 2048; nenhum de 4096.

Top 60 completo no **Anexo A** (fim do arquivo). Resumo: o topo é personagem (6 jogáveis 4K BC7) e cachorro Bublisher 4K; depois
~50 texturas de 2048 das roupas `AvatarProprio/ReeloWear/Texturas` (5,3 MB cada, carregadas só quando a peça é vestida/vista).

---

## 2. Materiais

3.378 `.mat` usados: `glTF-pbrMetallicRoughness` (shader graph do glTFast) **1.876** (+25 Clearcoat) · `URP/Lit` **1.232** ·
MegaHair 120 · `PipaVerse/Triplanar` 48 · outros 77. Os glTF ficam quase todos em `*/Comprimido/*_compr.mat`
(Cenario/ReeloCity 1.110, CasasFavelaLN 155, CasasNovas 144, Casa 97, Prologo 73, Shops 69, Veiculos 64, RedeEletrica 52).

| | URP/Lit (1.232) | glTF shader graph (1.901) | todos (3.378) |
|---|---|---|---|
| metallic > 0,3 (valor do material) | 140 | 390 | 530 |
| metallic ≥ 0,9 | 109 | 160 | 269 |
| smoothness > 0,6 (glTF: 1 − roughness) | 580 | 249 | 829 |
| smoothness > 0,8 | 507 | 91 | 598 |
| metal > 0,3 **e** smooth > 0,5 | 120 | 92 | 212 |
| com mapa de metal/rugosidade | 460 | 660 | 1.122 |
| `_EnvironmentReflections` ligado | 1.224 | sempre (sem opção) | 3.370 |
| `_SpecularHighlights` ligado | 1.210 | sempre | 3.356 |
| transparente | 27 | 65 | 105 |
| mapa de oclusão / height / emissão / normal | 8 / 0 / 58 / 653 | 55 / 0 / 10 / 656 | 67 / 0 / 68 / 1.319 |

**Atenção ao ler o "metallic 1,0"**: com mapa ligado o valor do material não vale (URP/Lit usa só o mapa; glTF multiplica).
Medi a média real dos mapas (`mapas.py`, 241 materiais mais usados): ex. `MAT_ReeloBikes_ParedeVerde_reboco.mat` tem metallic 1,0
mas o mapa dá metal 0,0 / lisura 0,12 — **reboco não é metálico de verdade**. Das lojas, 113 URP/Lit têm metallic > 0,3 mas só 25
não têm mapa. Os que **brilham de verdade** são os SEM mapa ou com mapa liso:

- **Sem mapa**: 2.202 materiais; **443 com smoothness > 0,6 (14.455 slots de material na cena)**, **157 com metal > 0,3 (9.640 slots)**,
  112 com os dois (8.444 slots).
- **Com mapa liso** (média do mapa): 42 com lisura > 0,6 (1.205 slots), 50 com metal > 0,3 (1.332 slots).

### 2.1 Os metálicos/espelhados mais usados (slots = ocorrências do GUID em `ReeloCity.unity`, ≈ renderers)

| material | GUID | metal | lisura | slots | onde |
|---|---|---|---|---|---|
| `Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Aco_Galvanizado_compr.mat` | 10ad48fa… | 0,90 | 0,62 | 1.714 | postes (toda a cidade) |
| `…/RE_Postes/EN_Ferragem_compr.mat` | df47f357… | 0,85 | 0,55 | 1.714 | postes |
| `…/RE_Postes/EN_Luminaria_Corpo_compr.mat` | 9f4faaee… | 0,60 | 0,55 | 1.714 | postes |
| `…/RE_Postes/EN_Luminaria_Lente_compr.mat` | c4dc4abe… | 0,0 | 0,85 | 1.714 | postes |
| `…/RE_Postes/EN_Porcelana_compr.mat` | 2fb8427e… | 0,0 | 0,75 | 1.714 | isoladores |
| `…/RE_Ramais/Cabo_MT_aluminio_compr.mat` + `RE_Fiacao/…` | 1292f540… / 3ec3acb1… | 0,70 | 0,55 | 621 + 515 | fios |
| `Cenario/ReeloCity/PrediosCentro/Comprimido/203_genipabu_build/Metal_Painted_Bumpy_Blue_5cm_compr.mat` | 8556f1af… | 1,00 | 0,84 | 623 | prédio 203 |
| `…/203_genipabu_build/CoolGray4_compr.mat` | 50547693… | 0,61 | 0,93 | 344 | prédio 203 |
| `…/203_genipabu_build/FrontColor_compr.mat` / `Color_000_6_compr.mat` | 1a942895… / c45545ec… | 0,11 / 0,24 | 0,86 / 0,61 | 399 / 324 | prédio 203 |
| `Cenario/CasasNovas/Comprimido/Praca_Casa1/Fer_forgé_compr.mat` | 22d3f67b… | 0,49 | 0,83 | 505 | grades |
| `…/Praca_Casa1/Wall_001_compr.mat`, `Tile_`, `Root_`, `Material_001/003/004_`, `material_`, `Tanque_001_` (lisura 0,71–0,8), `Roof_` (0,65) | 7c792b64… etc. | 0,0 | **0,80** | 334 cada | **paredes, piso e telhado** da casa da praça |
| `Cenario/CasasFavelaLN/Comprimido/CasaFavela_B/06___Default_003_compr.mat` | dca76acc… | 0,0 | **1,00** | 276 | casa favela B |
| `…/CasaFavela_B/steel_001_compr.mat`, `Material_36_003_`, `04___Default_003_`, `metal_blanco_` (B e D) | 9853eadd… etc. | 0–0,17 | 0,77–0,85 | 272–276 | casas favela |
| `…/CasaFavela_A/B/D/CF_Ferro_grade_compr.mat`, `CF_Vergalhao_compr.mat` (mapa) | f5847868… etc. | 0,8 / 0,7 | **0,96** (mapa) | 52–138 | grades e vergalhão |
| `…/CF_Aco_porta_compr.mat` (mapa) | 0b81507a… | 0,70 | 0,59 | 104–276 | portas de aço |
| `Cenario/ReeloCity/Materiais/Metal_preto.001.mat` (URP/Lit) | f4309c91… | 0,60 | 0,30 | 259 | grades/corrimãos |
| `Cenario/ReeloCity/Materiais/Metal_preto.mat`, `tri_metal_pintado_2a2d31_1_1_n.mat`, `ferro.mat`, `Metal_grade.mat` | 54d9f05f…, ed797efd…, 5dbb8184…, eb9f72ea… | 0,5–0,6 | (mapa) | 110 / 105 / 80 / 23 | metal pintado |
| `Materiais/vidro_2a3a4a_0.1_0.85.mat` | — | 0,85 (mapa) | 0,5 | 106 | vidros |
| `Environment/Centro/Elevadores/Materials/MAT_Loja_Aluminio`, `Elev_Inox`, `Elev_Botao_Inox`, `Elevator_t3_Material` | 2aaca05b… etc. | 0,8–1,0 | — | 12 torres (FBX) | elevadores |
| Barbearia T22 `ornate_mirror_01*_compr.mat` (LOD0/1/2) | — | 0,72 | 0,70 | 2 cada | espelhos (correto) |

Por pasta (materiais com metal > 0,3 / lisura > 0,6 · slots na cena desses brilhantes): RedeEletrica 13/9 · **9.937 slots**;
FrentesPedra 0/11 · 15.282 slots (mas os mapas dão lisura 0,08–0,53: **não** brilham); CasasFavelaLN 19/16 · 4.604; CasasNovas
12/17 · 4.082; Cenario/ReeloCity 233/117 · 5.161; Shops 148/265 · 300; Veiculos 39/36 · 162.

Nos próprios .glb (materiais originais, 2.927): 544 com metallicFactor > 0,3, 185 metal > 0,3 e roughness < 0,4, 558 com roughness
< 0,4; extensões `KHR_materials_sheen` 251, `clearcoat` 177, `specular` 159, `ior` 86, `transmission` 13. Mais metálicos:
Barbearia T22 (19 por LOD), `203_genipabu_build.glb` (17), `Casa_G129.glb` (13), `Veiculos/Onibus/Onibus.glb` (12).

### 2.2 Reflexos

- **Reflection Probes**: 3, todas em `ReeloCity.unity`, modo Realtime, refresh "Via Scripting", 128 px, HDR, box projection,
  time slicing 0. Só são renderizadas ao entrar numa sala (`JogoInteriores.cs:83/251`) — custo baixo.
- Reflexo padrão das 3 cenas: `m_DefaultReflectionMode 0` (céu), 128 px, intensidade 1,0 (o `CicloDiaNoite` escreve `RenderSettings.reflectionIntensity`;
  de noite ×0,25). **Todo material com lisura alta reflete o céu claro inteiro** — é o "espelhado" que o Eduardo vê nas paredes
  da casa da praça, grades, postes e prédio 203.
- `PipaVerse_URP.asset`: `m_ReflectionProbeBlending 0`, `m_ReflectionProbeBoxProjection 0`, atlas ligado.
- `EspelhoPlanar.cs`: RenderTexture ARGB32 de meia tela com MSAA 2× só quando o espelho aparece.

---

## 3. Sombras e qualidade

### 3.1 `Assets/PipaVerse/Config/PipaVerse_URP.asset` (o MESMO nos dois projetos; todos os 6 níveis de Quality apontam para ele, GUID 81397023…)

| item | valor no asset | o que o código põe em runtime (ver §4) |
|---|---|---|
| Rendering | Forward+ (`m_RenderingMode 2`), SRP Batcher ligado, GPU Resident Drawer ligado | GRD desligado só no perfil mínimo |
| Shadow map do sol | **4096**, 4 cascatas, **90 m**, borda 0,15 | Alta 4096/2 cascatas/70 m · Média 2048/2/50 m · Baixa 1024/1/35 m · Mínimo 512/1/25 m |
| Soft shadows | ligado, **qualidade 3 (Alta)** | **nunca muda** em nenhum perfil |
| Luzes adicionais | por pixel, 4 por objeto, sombras ligadas, **atlas 4096** (tiers 256/512/1024) | **nunca muda** |
| Bias | depth 0,25 / normal 0,3 | 0,8–1,0 / 0,7–1,0 |
| MSAA | 4× | 1× exceto Alta |
| HDR | ligado (32 bits B10G11R11) | desligado só no mínimo |
| Render scale | 1,0, FSR | Baixa ≤ 0,8 (0,7 na máquina fraca) e ≤ 720p; Mínimo ≤ 0,6 e ≤ 600p |
| Depth texture | obrigatória (`m_RequireDepthTexture 1`); opaque texture não | — |
| LOD cross-fade | ligado (dither) | — |
| Light cookies 2048, lens flare de tela ligados | | |

Renderers (`PipaVerse_Renderer.asset` / `PipaVerse_Renderer_SemAO.asset`): Forward+, `m_ShadowTransparentReceive 1`.
O renderer 0 tem **SSAO**: intensidade **1,6**, raio **0,6 m**, falloff 60, downsample ligado, Depth-Normals, blur 0 — usado na Média e Alta;
a Baixa usa o 1 (sem AO).

Pós-processamento `Assets/PipaVerse/Config/PosProcessamento.asset`: Bloom (intensidade 1,1, limiar 0,6…), **Tonemapping ACES**,
**ColorAdjustments: contraste +12**, saturação −6, pós-exposição 0,15; **ShadowsMidtonesHighlights: sombras (0,97; 0,98; 1,02; −0,03)**;
WhiteBalance +6; Vinheta 0,18.

### 3.2 `ProjectSettings/QualitySettings.asset` (iguais nos dois projetos, exceto o que está abaixo)

| nível | sombras | shadowRes | cascatas | dist. | mipLimit | MSAA | refl. tempo real | vSync | lodBias | streaming |
|---|---|---|---|---|---|---|---|---|---|---|
| Very Low | 0 | 0 | 1 | 15 | **1** | 0 | 0 | 0 | 0,3 | não (512) |
| Low | 0 | 0 | 1 | 20 | 0 | 0 | 0 | 0 | 0,4 | não |
| Medium | 1 | 0 | 1 | 20 | 0 | 0 | 0 | 1 | 0,7 | não |
| High | 2 | 1 | 2 | 40 | 0 | 0 | 1 | 1 | 1,0 | não |
| Very High | 2 | 2 | 2 | 70 | 0 | (Web: 2) | 1 | 1 | 1,5 | não |
| **Ultra (padrão do PC, `m_CurrentQuality 5`, Standalone 5)** | 2 | 2 | 2 (Web 4) | 150 | 0 | (Web: 4) | 1 | 1 | 2,0 | **sim, 2048 MB** |

No URP os campos de sombra/MSAA do QualitySettings não valem (vale o asset); valem `lodBias`, `globalTextureMipmapLimit`,
`vSync`, streaming. O jogo fica sempre no nível Ultra e troca a qualidade pelo próprio código (§4).

### 3.3 Luzes nas cenas

| cena | Directional | Point | Spot | com sombra |
|---|---|---|---|---|
| ReeloCity.unity | 1 (intensidade 1,655, **Soft**, força **1,0**, resolução "do asset", modo Realtime) | 86 | 8 | só o sol |
| Quarto.unity | 1 (idem: 1,655, Soft, 1,0) | 3 | 2 | só o sol |
| prefabs usados | — | 5 | — | nenhuma |

Em runtime: `CicloDiaNoite.cs` cria um pool das luzes dos postes (até 32, raio 120 m) e dá **sombra Soft a até 4 delas**
(`SOMBRAS_PERTO = 4`, `RAIO_SOMBRA = 45 m`, linhas 53 e 570) em **qualquer perfil**. Luz pontual com sombra = 6 renders da cena
cada → até **24 passes de sombra extras por quadro à noite**, no atlas de 4096.

Renderers nas cenas/prefabs: **77.825 MeshRenderer, 73.819 projetam sombra (95%)**, 4.009 não; SkinnedMeshRenderer 139 com / 178 sem;
77.825 recebem sombra. Nenhuma prefab instance sobrescreve `m_CastShadows`. Lightmap/GI: nenhum (sol em Realtime, sem light probes);
ambiente **Trilight** (`m_AmbientMode 1`), intensidade 1.

### 3.4 Por que a sombra fica "extremamente forte"

1. **`shadowStrength` = 1,0 de dia**: `CicloDiaNoite.cs:275` = `Lerp(0,4; 1; 1−Noite) × Lerp(0,6; 1; (elev−6)/14)` → 1,0 com o sol
   alto (o asset da cena também está em 1,0). A área na sombra recebe só o ambiente.
2. **Sem luz indireta**: sem lightmap nem light probe, o único preenchimento é o Trilight. Sol 1,655 contra ambiente 1,0 → contraste
   alto entre sol e sombra (no GTA SA a sombra é "lavada" porque o preenchimento é forte).
3. **Pós-processamento escurece os escuros**: ACES + contraste +12 + `ShadowsMidtonesHighlights` com sombras −0,03 (e sombras
   puxadas para o azul) → a sombra cai para quase preto.
4. **SSAO forte na Média/Alta**: intensidade 1,6 com raio 0,6 m soma uma auréola escura larga nos cantos e debaixo dos objetos.
5. Soft shadow Alta + bias 0,8–1,0 deixam a borda limpa e cheia: a sombra parece "carimbada".

---

## 4. Como o código escolhe a qualidade (`Assets/PipaVerse/Scripts`)

| arquivo | quando | o que faz |
|---|---|---|
| `Demo/MenuInicial.cs:131` `NivelDaMaquina()` | sempre | placa ≤ 2,5 GB ou vídeo integrado (ou `-pc-fraco`, ou Web) → **0 Baixa = `MaquinaFraca`**; ≤ 4,5 GB → 1 Média; acima → 2 Alta |
| `Demo/QualidadeAuto.cs` | antes da cena | Automático: 1ª abertura = `min(1, máquina)`; depois o último nível estável; se fechou travado → Baixa. Em jogo: desce se p95 > 36 ms (Média) / 28 ms (Alta) por 2 janelas de 4 s; sobe se p95 < 18 ms por 32 s |
| `Mundo/PerfilGrafico.cs` `AplicarUrp(q)` (BeforeSceneLoad e a cada troca) | sempre | render scale, FSR, sombra (35/50/70 m; 1/2 cascatas; 1024/2048/4096), bias, MSAA (4× só Alta) → chama `OrcamentoVideo.AplicarUrp` e `Horizonte.Aplicar` |
| `Mundo/PcFraco.cs` | `MaquinaFraca` | `globalTextureMipmapLimit = 1` (texturas a ½, ¼ da memória; UI e personagens com ignoreMipmapLimit ficam inteiros), anisotrópico off, `lodBias ≤ 0,7`, soft particles off |
| `Mundo/OrcamentoVideo.cs` | **Mínimo** = placa ≤ 1024 MB **ou RAM ≤ 6144 MB** (o Celeron de 4 GB cai aqui) | `globalTextureMipmapLimit = 2` (1/16), render ≤ 0,6 e ≤ 600 px de altura, sombra 512 / 25 m / 1 cascata, MSAA 1, **HDR off, GRD off**, moradores até 45 m e no máx. 30 extras; teto adaptativo do streaming lendo a placa (DXGI) a cada 2 s (placas ≤ 4,6 GB) |
| `Avatar/StreamingTexturas.cs` | sempre | streaming ligado; orçamento = texturas fixas + fatia de personagens (Mínimo 25% da placa, 96–256 MB; ≤ 2,6 GB 20%, 256–512 MB); redução máx. 3 mips (4 no mínimo) |
| `Mundo/Horizonte.cs` | por perfil | corte distante 115/420/550 m (máquina fraca e Mínimo travados no 115), névoa termina em 94% do corte, `smallMeshScreenPercentage` 1,0/0,6/0,4%, oclusão da GPU desligada, distância por camada (moradores 70/100/140 m; miúdos 45/55/60 m) |
| `JogoDemo.cs:290` `Qualidade(q)` | troca de nível | AA: SMAA (FXAA na Baixa da build normal); **renderer 0 com SSAO na Média/Alta, 1 sem AO na Baixa**; Bloom só ≥ Média; `SombrasPequenas(q ≤ 1)`: tira a sombra de MeshRenderer < 1,5 m **só debaixo de `ReeloCityBairros` e só uma vez** (o que chega depois por streaming de setor não passa por ela) |
| `Mundo/CicloDiaNoite.cs` | todo quadro | força e cor do sol, `shadowStrength` (1,0 de dia), ambiente, reflexo, exposição; pool de luzes de poste com até 4 sombras |
| `GTA4/Mundo/ClimaHorario.cs` | todo quadro | multiplica a luz do sol, reduz `shadowStrength` com nuvens (`reducaoSombra`), reflexo e sondas (busca `FindObjectsByType<ReflectionProbe>` a cada 5 s) |

Resultado prático: **Ryzen 5 3500U com 2 GB** = `MaquinaFraca` → Baixa (sombra 1024/35 m/1 cascata, **soft Alta**, sem SSAO, render ≤ 720p ×0,7, HDR **ligado**,
GRD **ligado**, mip limit 1, 4 sombras de poste à noite com atlas 4096). **Celeron 4 GB / 512 MB** = Mínimo (sombra 512/25 m, mip limit 2, 600p, HDR/GRD off) —
mas soft Alta, atlas de luzes 4096 e 4 sombras de poste continuam.

Contexto de memória (medição do editor em `PipaVerse-Unity63/desempenho.txt`, 04/11, Ultra): texturas 2.364 MB, **malhas 4.132 MB**,
8.345 draw calls, 16,6 milhões de triângulos. Na build otimizada as malhas legíveis somavam 1.452 MB de cópia na CPU
(`tools/web/relatorio_texturas_gpu.txt`). Para 512 MB de vídeo, depois do que já foi feito, a malha pesa mais do que a textura.

---

## 5. Os 10 maiores ganhos (ordem de impacto no PC fraco)

Estimativas: memória exata quando é buffer (shadow map D16 = 2 B/px); custo de GPU estimado para placa integrada a 600–720p
(precisa medir no `-pc-fraco` / `-vram 512 -ram 4096` antes e depois — uma mudança por vez, LEI).

| # | ganho | memória | custo poupado | como fazer sem mudar o que se vê |
|---|---|---|---|---|
| 1 | **Sombras de poste à noite fora dos perfis Baixa/Mínimo** (`CicloDiaNoite.cs:53` `SOMBRAS_PERTO = 4` em todo perfil) e **atlas de luzes adicionais 4096 → 1024** no Baixa/Mínimo (`m_AdditionalLightsShadowmapResolution`, nunca mexido pelo código) | 32 MB → 2 MB (**−30 MB** de vídeo) | até **24 renders de sombra por quadro** à noite (4 pontuais × 6 faces) | `SOMBRAS_PERTO` por perfil (Alta 4, Média 2, Baixa/Mínimo 0) e `urp.additionalLightsShadowmapResolution` em `PerfilGrafico.AplicarUrp`. A luz do poste continua acesa; só a sombra que o poste desenha no chão some, a mais de alguns metros mal se nota. |
| 2 | **Objetos pequenos sem sombra, gravado no conteúdo** (hoje 73.819 de 77.825 renderers projetam sombra; `SombrasPequenas` só pega `ReeloCityBairros` uma vez) | — | passe de sombra com **−30 a −50% dos draw calls** (estimativa; vasos, placas, grades, janelas, fios e ferragens de poste são milhares) | Ferramenta de editor (na cópia, fora do Play) que põe `Cast Shadows = Off` em MeshRenderer com bounds < 1–1,5 m e nos LOD ≥ 1 (o LOD0 continua projetando quando está perto). Ou rodar `SombrasPequenas` também quando um setor carrega (`StreamingSetores`). Recebem sombra igual. |
| 3 | **Soft shadow Alta → Baixa no Baixa/Mínimo, Média na Média** (`m_SoftShadowQuality 3` em todo perfil) | — | filtro de 7×7 → 4 amostras no pixel de toda superfície que recebe sombra: **~1–3 ms** de GPU numa integrada | `urp.softShadowQuality` (ou a luz do sol `softShadowQuality`) por perfil em `PerfilGrafico`. Com sombra de 512–1024 px a diferença de borda é pequena. |
| 4 | **Sombra "menos forte" (pedido dele)** | 0 | 0 | `CicloDiaNoite.cs:275`: teto de `shadowStrength` de dia ~0,75–0,8 em vez de 1,0; reduzir o contraste do `PosProcessamento.asset` (+12 → +4) e zerar o `w` das sombras do `ShadowsMidtonesHighlights` (−0,03 → 0); SSAO do `PipaVerse_Renderer.asset` intensidade 1,6 → 0,8–1,0 e raio 0,6 → 0,3 (o raio menor também é mais barato: **~0,5–1,5 ms** na Média). É mudança visual desejada — mostrar antes/depois ao Eduardo. |
| 5 | **Materiais espelhados que não deveriam ser** (443 sem mapa com lisura > 0,6 = 14.455 slots; 157 metal > 0,3 = 9.640 slots) | 0 | pouco em GPU; corrige o "metálico espelhado" | Ajustar só os listados em §2.1: paredes/piso/telhado `Praca_Casa1/*_compr.mat` lisura 0,8 → 0,25–0,35; `CasaFavela_B/06___Default_003` 1,0 → 0,3; `steel_001`/`metal_blanco`/`Material_36_003` 0,8 → 0,4; grades/vergalhão (mapa 0,96) → multiplicar por 0,4–0,5; postes galvanizados metal 0,9/0,62 → 0,6/0,35; cabos 0,7/0,55 → 0,4/0,3; `203_genipabu` `Metal_Painted…` 1,0/0,84 → 0,4/0,45 e `CoolGray4` 0,93 → 0,4. Espelho da barbearia, vidro e inox de elevador ficam. Fazer na cópia, conferir em foto lado a lado. |
| 6 | **Reflexo de ambiente e brilho especular desligados onde não aparece** (`_EnvironmentReflections` ligado em 1.224 de 1.232 URP/Lit; `_SpecularHighlights` em 1.210) | 0 | menos instruções por pixel (amostra de cubemap + BRDF especular): **~5–10%** do custo de fragmento do cenário (estimativa) | Em URP/Lit opaco não metálico e áspero (lisura < 0,3: tijolo, reboco, terra, asfalto, madeira) a contribuição é quase zero — desligar as duas caixas (keywords `_ENVIRONMENTREFLECTIONS_OFF` / `_SPECULARHIGHLIGHTS_OFF`). O glTF shader graph não tem essas opções (ver 7). |
| 7 | **1.901 materiais glTF shader graph → URP/Lit** (cenário `*_compr.mat`) | pouco (variantes de shader / RAM de shader) | shader graph do glTFast faz transformação/rotação de UV por textura e extensões; URP/Lit é mais leve e permite o item 6: **~10–20%** do fragmento nesses pixels (estimativa) | Conversão em lote na cópia: cor, normal e emissão iguais; o mapa glTF (G = rugosidade, B = metal) precisa ser reempacotado para R = metal, A = lisura (1 − G). Comparar foto pixel a pixel antes de aceitar. Risco médio — fazer um bairro por vez. |
| 8 | **Perfil da máquina fraca (2 GB) herdar o que o Mínimo já desliga**: HDR off e GPU Resident Drawer off | GRD: buffers de instância de toda a cidade carregada (o próprio comentário de `OrcamentoVideo.cs` cita isso); HDR: o buffer é 32 bits igual ao LDR, o ganho é banda no pós | banda de pós-processamento; memória do GRD (medir: `-grd-on` / `-hdr-on` já existem para A/B) | Em `OrcamentoVideo.AplicarUrp`, aplicar `supportsHDR = false` e `gpuResidentDrawerMode = Disabled` também quando `MaquinaFraca` (o 3500U). O ACES em LDR fica praticamente igual. |
| 9 | **Materiais duplicados**: 269 `.mat` idênticos a outro (215 usados na cena), ex. `Granito_peitoril_compr.mat` ×20, `Pedra_terreo_compr.mat` ×19, `Vidro_janela_real_compr.mat` ×17, `Grade_ferro_compr.mat` ×16 em `PrediosCentro/Reais/Comprimido` | pouco | menos SetPass/troca de material (editor: 848 setpass por quadro) — CPU do render | Apontar os renderers para um só material por grupo (mesmo shader, texturas e valores; o que muda é só o nome). Nada muda na tela. |
| 10 | **Texturas de personagem que o limite de mip não corta** (ignoreMipmapLimit em personagem/pipa/UI; 6 jogáveis 4096 BC7 = 128 MB no projeto-fonte; NPCs 2048; censo da b10 no mínimo: 104 MB de textura de personagem, 53 MB de quem está fora da tela — `WebStreamingMip.cs`) e normal maps (33% de toda a textura) | **~50–80 MB** no perfil mínimo | — | (a) No Mínimo, só o **jogador** fica com ignoreMipmapLimit; NPC entra no streaming (já feito para as peças importadas — estender às tingidas onde der). (b) Normal map de objeto pequeno/visto de longe (vasos, placas, plantas da praça 2048: `PlantasPraca/tex/*_nor.png`, `Vegetacao_G1/*_Normal.jpg`) a metade do lado da cor. (c) No projeto-fonte: os 6 `Personagens/Jogaveis/*_tex0.png` com max 8192 → 2048 (só um jogador aparece; 4096 BC7 = 21,3 MB cada) e o kit `Bublisher` 4096 → 1024 (cachorro pequeno). |

Itens que **não** valem a pena: reflection probes (só 3, renderizadas uma vez ao entrar na sala); texturas de cenário na build
otimizada (já 1024 + DXT + streaming + mip limit 2 = ~1/16 no Mínimo: os 975 MB do "mundo" viram ~61 MB se tudo estiver carregado);
imagens dos glb (já extraídas e comprimidas: 0 na build).

### Somas

- Vídeo poupado com segurança (1 + 10 + GRD do 8): **~80–110 MB** no perfil mínimo — muito para uma placa de 512 MB.
- GPU: os itens 1, 2, 3 e 6/7 somados atacam o passe de sombra e o custo por pixel, que é onde uma integrada trava; estimativa de
  **20–40%** do tempo de GPU de dia e mais à noite (item 1). Medir cada um isoladamente.

### O que eu não consegui medir só lendo arquivos

- Bounds reais dos renderers (quantos dos 73.819 são < 1,5 m) — precisa do editor ou de ler as malhas.
- Se o `GameObject.Find("ReeloCityBairros")` de `JogoDemo.SombrasPequenas` existe nas cenas de setor da build otimizada (603 setores
  via Addressables) — se não existir, a regra de "objeto pequeno sem sombra" não está agindo na build.
- Alfa real das PNG RGBA (o DXT5 aqui é teto; o pipeline otimizado já lê pixel a pixel e usa DXT1 quando o alfa é opaco).

---
### Anexo A � Top 60 texturas importadas por mem�ria de v�deo estimada (configura��o atual do .meta, Standalone)

| # | arquivo | fonte | efetiva | tipo | formato | max | mip | streaming | MB GPU | MB sem compress�o | usada por |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `Assets/Bublisher/3D Stylized Animated Dogs Kit/Textures/3D Stylized Animated Dogs Kit - MetallicSmoothness.png` | 4096�4096 | 4096�4096 | cor | DXT5 | 4096 | sim | n�o | 21,3 | 85,3 | 3D Stylized Animated Dogs Kit.mat |
| 2 | `PV/Personagens/Jogaveis/jogador_menino_4/jogador_menino_4_tex0.png` | 4096�4096 | 4096�4096 | cor | BC7 | 8192 | sim | n�o | 21,3 | 85,3 | jogador_menino_4.gltf |
| 3 | `PV/Personagens/Jogaveis/jogador_menina_2/jogador_menina_2_tex0.png` | 4096�4096 | 4096�4096 | cor | BC7 | 8192 | sim | n�o | 21,3 | 85,3 | jogador_menina_2.gltf |
| 4 | `PV/Personagens/Jogaveis/jogador_menino_2/jogador_menino_2_tex0.png` | 4096�4096 | 4096�4096 | cor | BC7 | 8192 | sim | n�o | 21,3 | 85,3 | jogador_menino_2.gltf |
| 5 | `PV/Personagens/Jogaveis/jogador_menino_1/jogador_menino_1_tex0.png` | 4096�4096 | 4096�4096 | cor | BC7 | 8192 | sim | n�o | 21,3 | 85,3 | jogador_menino_1.gltf |
| 6 | `PV/Personagens/Jogaveis/jogador_menina_3/jogador_menina_3_tex0.png` | 4096�4096 | 4096�4096 | cor | BC7 | 8192 | sim | n�o | 21,3 | 85,3 | jogador_menina_3.gltf |
| 7 | `Assets/Bublisher/3D Stylized Animated Dogs Kit/Textures/3D Stylized Animated Dogs Kit - Normal.png` | 4096�4096 | 4096�4096 | normal | BC5/DXT5nm | 4096 | sim | n�o | 21,3 | 85,3 | 3D Stylized Animated Dogs Kit.mat |
| 8 | `PV/Personagens/Jogaveis/jogador_menina_1/jogador_menina_1_tex0.png` | 4096�4096 | 4096�4096 | cor | BC7 | 8192 | sim | n�o | 21,3 | 85,3 | jogador_menina_1.gltf |
| 9 | `PV/Resources/TelaInicial/fundo.jpg` | 1600�900 | 2048�1024 | cor | RGBA32 | 2048 | sim | n�o | 10,7 | 10,7 | (Resources, carregada por c�digo) |
| 10 | `Assets/Bublisher/3D Stylized Animated Dogs Kit/Textures/3D Stylized Animated Dogs Kit - BaseColor.png` | 4096�4096 | 4096�4096 | cor | DXT1 | 4096 | sim | n�o | 10,7 | 85,3 | 3D Stylized Animated Dogs Kit.mat |
| 11 | `PV/Resources/TelaInicial/logo.png` | 1536�1024 | 2048�1024 | cor | RGBA32 | 2048 | sim | n�o | 10,7 | 10,7 | (Resources, carregada por c�digo) |
| 12 | `PV/Resources/Prologo/foto_equipe.png` | 1280�920 | 1280�920 | cor | RGBA32 | 2048 | sim | n�o | 6,0 | 6,0 | (Resources, carregada por c�digo) |
| 13 | `PV/AvatarProprio/ReeloWear/Texturas/A3_Polaina_rosa_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A3_Polaina_rosa.mat |
| 14 | `PV/AvatarProprio/ReeloWear/Texturas/A4_Calca_Azul_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A4_Calca_Azul.mat |
| 15 | `PV/AvatarProprio/ReeloWear/Texturas/Camiseta_J7_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Camiseta_J7.mat |
| 16 | `PV/AvatarProprio/ReeloWear/Texturas/A2_Munhequeira_azul_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A2_Munhequeira_azul.mat |
| 17 | `PV/Personagens/digo_genies2/Texturas/Camiseta_Q3_Digo_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | sim | 5,3 | 21,3 | Digo2_Camiseta_Q3_Digo.mat |
| 18 | `PV/Animais/Gato/Texturas/Gato_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Pelo_Preto.mat |
| 19 | `PV/AvatarProprio/ReeloWear/Texturas/Camiseta_Q1_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Camiseta_Q1.mat |
| 20 | `PV/AvatarProprio/ReeloWear/Texturas/Calca_C4_MetallicSmoothness.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Calca_C4.mat |
| 21 | `PV/AvatarProprio/ReeloWear/Texturas/Camiseta_Q2_MetallicSmoothness.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Camiseta_Q2.mat |
| 22 | `PV/Personagens/Npcs/menina_3/menina_3_tex0.png` | 4096�4096 | 2048�2048 | cor | BC7 | 2048 | sim | n�o | 5,3 | 21,3 | menina_3.gltf |
| 23 | `PV/AvatarProprio/ReeloWear/Texturas/A3_Polaina_branca_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A3_Polaina_branca.mat |
| 24 | `PV/AvatarProprio/ReeloWear/Texturas/Bone_N5_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Bone_N5.mat |
| 25 | `PV/Personagens/digo_genies2/Texturas/Camiseta_Digo_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | sim | 5,3 | 21,3 | Digo2_Camiseta_Digo.mat |
| 26 | `PV/AvatarProprio/ReeloWear/Texturas/A1_Jaqueta_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A1_Jaqueta.mat |
| 27 | `PV/AvatarProprio/ReeloWear/Texturas/A4_Calca_Azul_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A4_Calca_Azul.mat |
| 28 | `PV/AvatarProprio/ReeloWear/Texturas/Bone_N4_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Bone_N4.mat |
| 29 | `PV/AvatarProprio/ReeloWear/Texturas/A2_Munhequeira_dourado_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A2_Munhequeira_dourado.mat |
| 30 | `PV/AvatarProprio/ReeloWear/Texturas/A13_Saia_preto_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A13_Saia_preto.mat |
| 31 | `PV/AvatarProprio/ReeloWear/Texturas/Bermuda_B4_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Bermuda_B4.mat |
| 32 | `PV/AvatarProprio/ReeloWear/Texturas/Bermuda_B1_MetallicSmoothness.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Bermuda_B1.mat |
| 33 | `PV/AvatarProprio/ReeloWear/Texturas/A2_Vestido_rosa_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A2_Vestido_rosa.mat |
| 34 | `PV/AvatarProprio/ReeloWear/Texturas/Bone_N5_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Bone_N5.mat |
| 35 | `PV/AvatarProprio/ReeloWear/Texturas/A6_Jaqueta_Azul_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A6_Jaqueta_Azul.mat |
| 36 | `PV/AvatarProprio/ReeloWear/Texturas/A10_Saia_plissada_preto_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A10_Saia_plissada_preto.mat |
| 37 | `PV/AvatarProprio/ReeloWear/Texturas/A2_Munhequeira_azul_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A2_Munhequeira_azul.mat |
| 38 | `PV/AvatarProprio/ReeloWear/Texturas/A6_Top_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A6_Top.mat |
| 39 | `PV/AvatarProprio/ReeloWear/Texturas/Short_C3_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Short_C3.mat |
| 40 | `PV/Personagens/digo_genies2/Texturas/Bermuda_Digo_MetallicSmoothness.png` | 2048�2048 | 2048�2048 | cor | BC7 | 2048 | sim | sim | 5,3 | 21,3 | Digo2_Bermuda_Digo.mat |
| 41 | `PV/Personagens/digo_genies2/Texturas/Meia_Digo_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | BC7 | 2048 | sim | sim | 5,3 | 21,3 | Digo2_Meia_Digo.mat |
| 42 | `PV/AvatarProprio/ReeloWear/Texturas/A9_Calca_azul_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A9_Calca_azul.mat |
| 43 | `PV/Resources/PipaRealista/Impermeavel/tex/tecido_normal_quadrada.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Pipa_tecido_quadrada.mat |
| 44 | `PV/AvatarProprio/ReeloWear/Texturas/Short_C5_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Short_C5.mat |
| 45 | `PV/AvatarProprio/ReeloWear/Texturas/A5_Saia_Jeans_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A5_Saia_Jeans.mat |
| 46 | `PV/AvatarProprio/ReeloWear/Texturas/Blusa_C2_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Blusa_C2.mat |
| 47 | `PV/AvatarProprio/ReeloWear/Texturas/A6_Calca_Azul_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A6_Calca_Azul.mat |
| 48 | `PV/AvatarProprio/ReeloWear/Texturas/A2_Vestido_prata_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A2_Vestido_prata.mat |
| 49 | `PV/AvatarProprio/ReeloWear/Texturas/Short_C2_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Short_C2.mat |
| 50 | `PV/AvatarProprio/ReeloWear/Texturas/Moletom_M2_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Moletom_M2.mat |
| 51 | `PV/AvatarProprio/ReeloWear/Texturas/A11_Moletom_Amarelo_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A11_Moletom_Amarelo.mat |
| 52 | `PV/AvatarProprio/ReeloWear/Texturas/Tenis_T1_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Tenis_T1.mat |
| 53 | `PV/AvatarProprio/ReeloWear/Texturas/Moletom_M4_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | Moletom_M4.mat |
| 54 | `PV/AvatarProprio/ReeloWear/Texturas/A1_Jaqueta_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A1_Jaqueta.mat |
| 55 | `PV/Personagens/digo_genies2/Texturas/Calca_C4_Digo_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | sim | 5,3 | 21,3 | Digo2_Calca_C4_Digo.mat |
| 56 | `PV/Animais/Gamba/Texturas/Gamba_Material_001_Cor.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Gamba_Material_001.mat |
| 57 | `PV/AvatarProprio/ReeloWear/Texturas/A5_Polainas_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A5_Polainas.mat |
| 58 | `PV/AvatarProprio/ReeloWear/Texturas/Calca_C2_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | Calca_C2.mat |
| 59 | `PV/AvatarProprio/ReeloWear/Texturas/A9_Calca_cinza_Normal.png` | 2048�2048 | 2048�2048 | normal | BC5/DXT5nm | 2048 | sim | n�o | 5,3 | 21,3 | A9_Calca_cinza.mat |
| 60 | `PV/AvatarProprio/ReeloWear/Texturas/A2_Vestido_azul_AlbedoTransparency.png` | 2048�2048 | 2048�2048 | cor | DXT5 | 2048 | sim | n�o | 5,3 | 21,3 | A2_Vestido_azul.mat |
