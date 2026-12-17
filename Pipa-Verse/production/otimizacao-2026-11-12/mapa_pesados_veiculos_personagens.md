# Mapa dos objetos pesados: veículos, personagens e props móveis (12/11/2026)

Tarefa **só de leitura**: nenhum arquivo do projeto foi alterado, o Unity não foi aberto e nada rodou em Play. Os números foram tirados
dos arquivos de origem com Python, só biblioteca padrão:
- **.glb/.gltf**: soma dos índices dos accessors ÷ 3, multiplicada pelas instâncias de cada malha nos nós;
- **.fbx binário**: polígonos de `PolygonVertexIndex` convertidos em triângulos, mais as contagens de `LimbNode` (ossos) e `Cluster`;
- **.asset de malha**: `indexCount/3` dos `m_SubMeshes` com topologia 0.

As contagens "ao mesmo tempo" vêm de três fontes: os scripts (`Quantidade`, `alvoPerto`, raios), os logs de Play guardados no
projeto (`[Trafego]`, `[Povoar]`, `[Animais]`, `[Missao]`, `montados agora N`) e o censo de render de 06/11
(`production/qa/evidence/render-2026-11-06/censo_*.txt`).

Público alvo: Celeron de 5ª geração, 4 GB de RAM, 512 MB de vídeo. Nessa máquina vale o **perfil mínimo**
(`Scripts/Mundo/OrcamentoVideo.cs`, `Minimo`), que já corta várias quantidades.

> Atenção (LEIs na memória do projeto: "Proibido low poly", "Polígonos otimizados... nem facetado"): a troca por low poly foi pedida
> agora pelo Eduardo para a máquina fraca. Cada modelo novo continua precisando da aprovação dele no Blender (arquivo …_APROVAR) antes
> de ir para o Unity, conforme `REGRAS_AGENTES.md`.

Caminhos relativos a `PipaVerse-Unity63/Assets/PipaVerse/`; os que começam com `../` ficam direto em `Assets/`.

---

## 1. Veículos

### 1.1 Como entram no jogo
| Origem | Script | Quantos | Observação |
|---|---|---|---|
| Trânsito | `Scripts/Trafego/TrafegoCidade.cs` (`Quantidade = 200`, `alvoPerto = 60` num anel de 280 m) | **200** circulando (log `[Trafego] 200 veículos circulando`) | PC fraco 90/30. Build PV_OTIMIZADO no PC fraco: 60/25 (log `[Trafego] 60 veículos circulando`, 74 vezes). **Perfil mínimo: 30 no total e 12 perto.** Todos ficam instanciados; além de 130 m só "dormem" (`DORMIR`, cálculo mais espaçado); à noite os fora da vista são desligados. |
| Estacionados | `Scripts/Mundo/PovoarCidade.cs` → `Resources/Povoamento/Carros/*.prefab` | 76 previstos (10+10+14+18+12+12 nos 6 bairros); **66 postos** (log `[Povoar] … 66 carros`) | Todos instanciados na carga, na cidade inteira. 10% são grandes (ônibus/caminhão). Máquina fraca: só 5 modelos (fusca, chevette, kia, hatch95, onibus). |
| Carros da cena | `Cenas/ReeloCity.unity`, `ModelosCenario/carro_*` | 6 (`carro_chevette`, `carro_fusca`, `carro_onibus`, `carro_suv`, `carro_voyage`, `carro_caminhao`) | Instâncias dos glb Chevette, Fusca, Onibus, Kia, Sedan86 e CaminhaoGas |
| Motoristas | `Scripts/Trafego/MotoristaVeiculo.cs` + `PoolMotoristas.cs` (`Tamanho = 24`, raio 110 m) | até 24 avatares | Só Chevette e Ônibus têm pose de dirigir (`Resources/Motorista/pose_dirigir_*.json`). Cada motorista é um avatar completo (ver §2). |

Modelo sorteado: `Resources/GTA4/GeracaoTrafego.asset`. Pesos: Chevette 100, Fusca 100, Kia 100, Sedan86 100, Sedan94 100, Hatch95 100,
Compacto67 60, Perua68 60, Picape89 40, Furgao92 10 (máx. 8), Onibus 10 (máx. 25, só em via larga), CaminhaoGas 10 (máx. 4),
CaminhaoBau 10 (máx. 6). **Kombi e Moto estão na tabela, mas não têm prefab em `Resources/Trafego/Veiculos`: nunca nascem.**
A Viatura tem peso 0 (`Scripts/GTA4/Transito/CatalogoVeiculosTransito.cs`).

**Nenhum veículo tem LOD.** Os 14 prefabs de `Resources/Trafego/Veiculos/` e os 13 de `Resources/Povoamento/Carros/` não têm LODGroup
e usam o glb inteiro. Cada carro tem de **24 a 41 malhas separadas, ou seja 24–41 renderers** (não há static batching porque o carro anda).
200 + 66 + 6 = 272 veículos × ~29 = **cerca de 7.900 renderers só de veículos**. No perfil mínimo são 30 + 66 + 6 ≈ 100 veículos, ou
~2.900 renderers.

### 1.2 Triângulos por modelo (`Veiculos/<Modelo>/<Modelo>.glb`)
Lataria = carroceria, capô, portas e para-choque externo. Chassi = Bottom, Suspension, para-choques internos e Trim (fica quase todo
embaixo do carro, fora da vista). Rodas = as 4 juntas. Emblema = `Emblema_Pipa.002`, 2.528 triângulos instanciados **2 vezes** em cada carro.

| Modelo | Arquivo | **Total tri** | Lataria | Chassi | Interior | Rodas (4) | Vidros+luzes | Placas | **Emblema** | Malhas | Materiais | Imagens no glb |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| CaminhaoGas | 7,8 MB | **42.736** | 16.960 (tanque 14.000) | 11.160 | 4.490 | 4.088 | 822 | 160 | 5.056 | 29 | 12 | 11×1024² + 1×512² |
| Onibus | 2,2 MB | **28.101** | 24.773 (nomes Object_N, sem separar) | — | 800 (volante/pedais) | — | — | — | 2.528 (1×) | 41 | **20** | 1×1024² (+34 png em `Onibus/Comprimido`) |
| Furgao92 | 6,9 MB | **28.057** | 7.780 | 6.543 | 4.410 | 3.280 | 828 | 160 | 5.056 | 25 | 8 | 11×1024² + 1×512² |
| Picape89 | 6,6 MB | **26.149** | 6.266 | 7.617 | 2.399 | 3.721 | 930 | 160 | 5.056 | 29 | 8 | 11×1024² + 1×512² |
| Compacto67 | 6,5 MB | **26.078** | 5.628 | 8.218 | 1.740 | 4.404 | 872 | 160 | 5.056 | 30 | 8 | 10×1024² + 1×512² |
| Sedan86 | 6,4 MB | **25.318** | 5.002 | 6.200 | 3.168 | 4.892 | 840 | 160 | 5.056 | 31 | 8 | 10×1024² + 1×512² |
| Chevette | 6,9 MB | **24.695** | 5.602 | 6.368 | 3.311 | 3.668 | 530 | 160 | 5.056 | 36 | 8 | 10×1024² + 1×512² |
| Viatura | 5,8 MB | **24.523** | 5.280 | 6.060 (quebra-mato 1.472) | 1.481 | 4.176 | 2.310 (giroflex 1.146) | 160 | 5.056 | 30 | 8 | 9×1024² + 5×512² |
| CaminhaoBau | 6,5 MB | **23.969** | 2.962 | 7.952 | 3.253 | 3.932 | 654 | 160 | 5.056 | 28 | 8 | 11×1024² + 1×512² |
| Hatch95 | 6,4 MB | **23.081** | 4.488 | 5.014 | 3.744 | 3.957 | 662 | 160 | 5.056 | 31 | 8 | 11×1024² + 1×512² |
| Perua68 | 6,4 MB | **23.015** | 4.006 | 7.181 | 2.714 | 3.490 | 408 | 160 | 5.056 | 27 | 8 | 11×1024² + 1×512² |
| Kia | 6,2 MB | **21.521** | 5.280 | 4.588 | 1.481 | 3.792 | 1.164 | 160 | 5.056 | 28 | 8 | 11×1024² + 1×512² |
| Sedan94 | 6,3 MB | **19.626** | 4.542 | 3.181 | 2.158 | 3.877 | 652 | 160 | 5.056 | 30 | 8 | 11×1024² + 1×512² |
| Fusca | 6,4 MB | **18.794** | 3.848 | 3.908 | 1.848 | 3.372 | 602 | 160 | 5.056 | 27 | 8 | 11×1024² + 1×512² |
| Semáforo (`Veiculos/Semaforo/Semaforo.glb`) | 0,04 MB | 1.640 | | | | | | | | 5 | 5 | — |

Texturas: as imagens dentro dos glb são 1024², assim como as de `Chevette/Comprimido` e `Onibus/Comprimido`. A importação máxima é
1024 em todos os 57 .meta de `Veiculos/`. São ~11 texturas de 1024² por carro, porque o kit de origem (UCB) traz um material por parte:
BOTTOM, Interiors, Lights_and_Glass, Lights_and_Glass_Transperent, Numberplates, Tire_1k, Bodymat e o emblema.

**Onde está o peso de um carro comum (média de 12 modelos, ~23,5 mil tri):** chassi/fundo ~6,1 mil (26%), lataria ~5,2 mil (22%),
**emblema 5.056 (21%, sozinho mais que toda a meta do carro)**, rodas ~3,9 mil (17%), interior ~2,6 mil (11%), vidros e luzes ~0,8 mil.

### 1.3 Bikes, skates e outros com rodas
| Item | Caminho | Tri | Renderers | Ossos | Texturas | Na cena / ao mesmo tempo |
|---|---|---:|---:|---:|---|---|
| BMX (4 cores) | `Objetos/BMX/BMX_{Azul,Lilas,Preta,Vermelha}.fbx` + `.prefab` | **6.894** (2 pneus Torus de 1.848 cada) | **22 MeshRenderers**, 7 materiais | 0 | `Objetos/BMX/bike.png` 2048² (import 1024) + `Resources/Bike/bike_pneu_claro.png` (2,2 MB) | 8 na cena (2 de cada cor, nas lojas) + a do jogador (`BMX_do_jogador`) |
| Skate | `../SkateBoard/Meshes/SkateBoard_V1.fbx` (prefabs `Objetos/Skate/Skate_01/03/07.prefab`) + `Objetos/Skate/Malhas/Skating_Board_3partes.asset` (2.564) | **5.604** | 1 SMR (19 ossos) + 4 MeshRenderers | 19 | `Resources/Skate/estampa_*.png` (até 766 KB), `../SkateBoard/Textures/Base/*` (até 2,6 MB) | 3 na cena + o do jogador |
| Patinete ElectricScooter | `../ElectricScooter/Models/ElectricScooter.FBX` | 2.356 | — | — | 2 MaskMap png de **19,9 MB**, Normal 13 MB, BaseColor 10 MB | **Nenhum script usa** (só ocupa espaço no projeto) |
| SimpleBikeControl (kit) | `../SimpleBikeControl/Models/BikeTest.fbx`, `AJ.fbx` | 7.013 / 8.050 | — | AJ 102 | `AJ.png` 3,2 MB | Nenhum script usa |
| Motos | — | — | — | — | — | **Não existem** (a linha "Moto" da tabela nunca nasce) |

---

## 2. Personagens

### 2.1 NPCs humanos (avatar próprio no padrão Genies, sem o pacote Genies)
- Montagem: `Scripts/AvatarProprio/AvatarMontado.cs` e `MontadorAvatar.cs`. NPCs e motoristas usam o **catálogo Baixo**
  (`Resources/AvatarProprio/Baixo/Catalogo.asset`, 124 peças em `Resources/AvatarProprio/Baixo/Pecas`, malhas em
  `AvatarProprio/Baixo/Malhas`: 284 .asset, 274 MB). O jogador usa o catálogo alto (`Resources/AvatarProprio/Catalogo.asset`, 722
  peças, malhas em `AvatarProprio/Malhas`: 1.192 .asset, 604 MB; mais `AvatarProprio/ReeloWear` 1,6 GB e `AvatarProprio/Texturas` 4,8 GB).
- Esqueleto: `Resources/AvatarProprio/EsqueletoAvatar.prefab`, ~138 transforms (o censo de 06/11 conta "Ossos=171" SMRs de osso).
  O corpo usa até 67 ossos por SMR; cada peça de roupa usa 11–22.
- **Corpo base**: `AvatarBase_recmDqoKYpEG1TQV` é o feminino e `AvatarBase_recmdZ4c4ENEO817` o masculino (quem é masculino usa só o
  masculino). São **15.338 tri em 11 SMRs**: pele do corpo 6.224, cabeça 3.610, roupa de baixo 2.422 + 988, olhos 2×480,
  boca 234+188+188, sobrancelha 272, cílios 252. O `escondeBase` corta os triângulos que ficam sob a roupa.
- **Peças**: cada uma tem a versão F e a M, e o NPC usa só uma. Por gênero, no catálogo alto: calça 2,3–14,5 mil, cabelo 0,7–14,4 mil,
  saia 0,7–14,6 mil, camisa 1,4–10 mil, tênis 4,1–9,9 mil, vestido 1,7–9,6 mil. No catálogo Baixo ("npc"): 0,6–9,9 mil, média ~5 mil.
- **NPC típico** (66 fichas em `Resources/GeniesNpcs/*.json`, peças do catálogo Baixo): **média 37.160 tri, mediana 37.019,
  mínimo 25.263 (`rapaz_bebendo_refrigerante`), máximo 52.073 (`vendedor_da_loja_de_pipas`); 15–18 SkinnedMeshRenderers por NPC.**
- Texturas do Baixo (`AvatarProprio/Baixo`): 12 arquivos, com origem de 4096²/2048² e importação a 1024/512.
- **Nenhum LOD de malha.** `Scripts/Mundo/LodPersonagens.cs` só desliga o acabamento (rosto, correção de braço, tingir) a 35 m e a
  90 m. Os triângulos ficam os mesmos.

Quantos existem e quantos ficam montados:
| Grupo | Script | Quantos | Montado (malha) |
|---|---|---|---|
| Moradores extras | `Scripts/Avatar/NpcsGenies.cs` (`QtdExtras = 136`), criados em `Scripts/Mundo/PovoarCidade.cs` | 136 (log `[Povoar] 136 moradores`); **perfil mínimo: 30** (`OrcamentoVideo.MoradoresExtras`) | Montados num raio de **180 m** (`RAIO`), **70 m no perfil mínimo**; desmontados 10 s depois de sair (+30 m de histerese) |
| Empinadores | `Scripts/Demo/Missao.cs` (20–30 por lugar × 3, mais 10 soltos × 3 bairros) | ~105–120 (logs: 22 + 28 + … + 3×10); PC fraco 10–14 por lugar + 4 soltos; perfil mínimo 6–8 por lugar | `RaioEmpinadores`: 180 m (100 m no PC fraco) |
| Moradores da cena com nome, vendedores, `hist_*` | cena + fichas | ~20–30 | igual aos extras |
| Motoristas | `PoolMotoristas` | até 24 | raio 110 m |
| Multidão VAT de 5.000 | `Scripts/Mundo/MultidaoCidade.cs` (L1 ≈ 3.500 / L2 ≈ 600 tri, `Resources/Multidao/*_l1/_l2.bytes`, 31 MB) | **desligada** (`Ativo = false`, `DesenharCopias = false`) | — |
| MultidaoGenies | `Scripts/Mundo/MultidaoGenies.cs` (`Extras = 34`, raio 55 m) | não conferi se está ligada | — |

**Medido** (`production/qa/evidence/render-2026-11-06/censo_depois2.txt`): **872 a 1.016 SkinnedMeshRenderers de `AvatarJogador`**,
ou seja ~58–68 avatares montados ao mesmo tempo, num total de 1.292–1.435 SMRs ligados (só 67–102 visíveis). Os logs de Play mostram
"montados agora" até 84. A 37 mil tri por avatar, são **~2,5 milhões de triângulos skinned montados** no perfil padrão.

Motores ocultos: cada morador antigo ainda guarda por baixo o modelo Meshy, que serve de "motor" de animação
(`Personagens/Npcs/<nome>/<nome>.gltf`, 17 na cena, renderer desligado). Cada um tem **10–22,6 mil tri** e textura de **4096²**
(as de `dona_lucia` e `seu_carlos` são **8192²**), importada a 2048 (override de PC). Não aparecem na tela, mas a malha e a textura
ocupam memória, e os moradores extras são cópias deles.

### 2.2 Digo
| Peça | Caminho | Tri |
|---|---|---:|
| **Cabeça** | `Personagens/digo_genies2/Malhas/Digo2_cabeca.asset` (13,1 MB, 173.021 vértices, 4 submalhas, ~10 canais de expressão) | **98.753** |
| Corpo (4 partes) | `Personagens/digo_genies2/Malhas/Digo_corpo_0..3.asset` | 13.666 |
| Camiseta / Moletom / Bermuda / Calça | `Camiseta_*_Digo`, `Moletom_M5_Digo`, `Bermuda_*_Digo`, `Calca_C*_Digo` | ~7.273–7.488 cada |
| Tênis / Meia / Boné | `Tenis_Digo`, `Meia_Digo`, `Bone_N1/N3_Digo` | 7.275 / 1.832 / 2.100 |
| **Visível (1 conjunto)** | `Resources/DigoGenies2/Digo_genies2.prefab` (17 SMRs no prefab; o censo mostra `Digo_visual_novo=7` ligados) | **~138.000** |
| Texturas | `Personagens/digo_genies2` | 39 de 2048² (86 MB de origem, importadas a 2048) |
| **Motor oculto** | `Personagens/digo_novo/digo_novo.glb` (33,5 MB, na cena, renderer desligado por `Scripts/Avatar/DigoNovoVisual.cs`) | **773.740** (424 mil vértices, 56 ossos, 3×2048²) |
| Motor antigo | `Personagens/digo2/digo2.gltf` (na cena) e `Resources/DigoGenies/digo_genies.fbx` | 20.860 cada |

### 2.3 Animais
| Animal | Modelo (prefab) | Tri | Ossos | Texturas (origem → importação) | Quantos ao mesmo tempo |
|---|---|---:|---:|---|---|
| Galinha | `Animais/Galinha/Galinha.fbx` (`Resources/Animais/Galinha.prefab`) | **28.000** | 13 | 2×2048² → 2048, 8 materiais | 12 (`Resources/Animais/galinhas_pontos.json`) |
| Capivara | `Animais/Capivara/Capivara.fbx` (`Resources/Animais/Mata/Capivara.prefab`) | **27.998** | 24 | 4×2048² → 2048 | ~8 (margem) |
| Onça | `Animais/Onca/Onca.fbx` (**40,1 MB**) | 25.878 | **301** (1.204 clusters) | 4 materiais | 1 |
| Quati | `Animais/Quati/Quati.fbx` | 23.998 | 30 | 2048 | ~8 (o censo mostra `Quati_Mata=8`) |
| Tatu | `Animais/Tatu/Tatu.fbx` | 23.812 | 30 | 2048 | ~7 |
| Gato (4 cores) | `Animais/Gato/Gato.fbx` (`Resources/Animais/Gatos/Gato_*.prefab`) | 7.368 (corpo 6.328 + olhos 2×520) | 32 | 5×2048² → 2048 | 10 (log `[Gatos] 10 gatos`) |
| Cães (5 raças) | `../Bublisher/3D Stylized Animated Dogs Kit/Models/{cur,germanshepherd,pug,chihuahua,corgi}.fbx` (~15 MB cada) | 5.726–7.186 (média 6.504) | **207–208** | **4096² → 4096** (3 texturas) | 18 em `Scripts/Animais/AnimaisCidade.cs` (6 cur, 4 pastor, 3 pug, 3 chihuahua, 2 corgi) + ~20 dos bairros (`PovoarCidade.CaesDosBairros`) ≈ 38; um log mostra 75–76 |
| Gambá | `Animais/Gamba/Gamba.fbx` | 4.782 | 30 | — | ~14 (mata 4 + margem 2 + cidade 8, `Scripts/Animais/FaunaMata.cs`) |
| Pássaros (boids) | `../MaekoFlock/Starling/Starling.fbx` | 200 | 10 | — | bando (barato) |

---

## 3. Props móveis
| Item | Caminho | Tri | LOD | Texturas | Ao mesmo tempo |
|---|---|---:|---|---|---|
| **Pipas dos NPCs** (44 modelos) | `PipasModelos/FonteGlb/<modelo>_LOD0/1/2.glb` → `Resources/PipasModelos/<modelo>.prefab` | **LOD0 média 43.198** (20.704–68.516; as mais pesadas são Raia_raios_rosa 68.516, Raia_estrela_laranja 68.396 e Raia_faixas_azul 67.116); **LOD1 média 14.945** (7.564–23.085); **LOD2 média 3.303** (1.732–4.686) | sim (LODGroup) | 99 png, até 2048 (88 a 1024, 11 a 2048) | 1 por empinador: ~114 (PC fraco ~48, perfil mínimo ~30). O censo mostra 573 MeshRenderers visíveis na camada Pipa, porque cada pipa tem vela, varetas, linha, enfeite e cauda |
| **Pipa do jogador** (PipaRealista) | `Resources/PipaRealista/Pipa_quadrada_{fina,grossa}_LOD0/1/2.glb` | **LOD0 140.896**, LOD1 23.032, LOD2 4.586 | sim | 21 arquivos, 14 de 2048² | 1 |
| Pipa rasgada / montagem | `Resources/PipaRealista/Pipa_quadrada_Rasgada.glb` (180.536), `Pipa_quadrada_*_Montagem.glb` (160.712), `FonteGlb/PipaRealista/Pipa_Rasgada.glb` (138.936, 21 MB, 3×2048²) | ver ao lado | não | | só nas cenas de oficina/rasgo |
| Pipas decorativas | `Scripts/PipaDecorativa.cs` (monta a PipaRealista no Awake) | LOD0 140.896 / LOD1 23.032 | sim | | ~40 na cena (Hall da Fama, lojas e oficina: objetos `PipaRealista_*`) |
| Carretel com manivela | `Otimizado/carretel_manivela/carretel_manivela_exp_0.asset` (`Resources/CarretelManivela/carretel_manivela.prefab`) | 4.044 | não | | o jogador e, provavelmente, os empinadores (não conferi) |
| Carretel vazio | `Otimizado/Carretel_Vazio/*` | 5.148 | não | | cenário |
| Mochilas | `Resources/MochilasGenies/*.prefab` → `Otimizado/mochila_*` | bat 6.148, converse 8.483, kawaii 7.105, liderpapel 9.262, montblank 7.308, azul_laranja 8.118 | não | 1024² | 2–4 SMRs cada, skin de 143 ossos; o jogador e qualquer NPC que usar |
| Tira de rabiola | `Otimizado/Pipa_Tira/*` (`Resources/PipaRealista/Pipa_Tira.prefab`) | 448 | | a fonte tem textura de 2048² (10,5 MB) | |

---

## 4. Ranking (triângulos × quantos ao mesmo tempo) e meta low poly
"Ao mesmo tempo (padrão)" = instanciados ou montados no PC forte. Todos os veículos ficam instanciados, mas só ~60 dos 200 ficam perto
do jogador, e os que entram no quadro são ainda menos. As contagens por modelo de veículo são estimativas: o peso da tabela de
geração, mais a divisão dos 66 estacionados, mais os 6 da cena. A coluna "perfil mínimo" também é estimativa (30 no trânsito e só 5
modelos estacionados). Os personagens usam o valor medido (68 avatares montados). Semáforos (~40) e pipas decorativas (~40) são
estimativas. As metas seguem a referência de San Andreas pedida: carro 3–5 mil, NPC 1–2 mil, cabeça de protagonista 2–4 mil.
Meu escopo tem só 43 itens distintos, não 50: 35 desenhados ao mesmo tempo e 8 carregados ou ocultos.

| # | Item | Caminho | tri por unidade hoje | ao mesmo tempo (padrão) | tri × simult. | ao mesmo tempo (perfil mínimo) | meta low poly | tri × simult. com a meta |
|---:|---|---|---:|---:|---:|---:|---:|---:|
| 1 | Moradores/NPCs (avatar próprio, média de 66 fichas, catálogo Baixo; ~15 SMR cada) | `Resources/AvatarProprio/Baixo/Pecas` + `Resources/GeniesNpcs/*.json` | 37.160 | 68 (medido) | **2.526.880** | ~20 | 2.000 | 136.000 |
| 2 | Pipas dos NPCs no céu (44 modelos, LOD1 médio) | `PipasModelos/FonteGlb/*_LOD1.glb` | 14.945 | 114 | **1.703.730** | 30 | 800 | 91.200 |
| 3 | Pipas decorativas PipaRealista (LOD1) | `Scripts/PipaDecorativa.cs` → `Resources/PipaRealista` | 23.032 | ~40 | **921.280** | ~40 | 800 | 32.000 |
| 4 | Sedan86 (trânsito + estacionado + cena) | `Veiculos/Sedan86/Sedan86.glb` | 25.318 | 29 | **734.222** | 6 | 3.500 | 101.500 |
| 5 | Chevette | `Veiculos/Chevette/Chevette.glb` | 24.695 | 29 | **716.155** | 21 | 3.500 | 101.500 |
| 6 | Hatch95 | `Veiculos/Hatch95/Hatch95.glb` | 23.081 | 28 | **646.268** | 20 | 3.500 | 98.000 |
| 7 | Kia | `Veiculos/Kia/Kia.glb` | 21.521 | 29 | **624.109** | 21 | 3.500 | 101.500 |
| 8 | Sedan94 | `Veiculos/Sedan94/Sedan94.glb` | 19.626 | 28 | **549.528** | 5 | 3.500 | 98.000 |
| 9 | Fusca | `Veiculos/Fusca/Fusca.glb` | 18.794 | 29 | **545.026** | 21 | 3.500 | 101.500 |
| 10 | Compacto67 | `Veiculos/Compacto67/Compacto67.glb` | 26.078 | 19 | **495.482** | 3 | 3.500 | 66.500 |
| 11 | Carretel na mão dos empinadores (provável, 1 por empinador) | `Otimizado/carretel_manivela/carretel_manivela_exp_0.asset` | 4.044 | 114 | **461.016** | 30 | 600 | 68.400 |
| 12 | Perua68 | `Veiculos/Perua68/Perua68.glb` | 23.015 | 19 | **437.285** | 3 | 3.500 | 66.500 |
| 13 | Picape89 | `Veiculos/Picape89/Picape89.glb` | 26.149 | 15 | **392.235** | 2 | 3.500 | 52.500 |
| 14 | Galinha | `Animais/Galinha/Galinha.fbx` | 28.000 | 12 | **336.000** | 12 | 1.000 | 12.000 |
| 15 | Motores Meshy ocultos dos moradores (17 na cena, textura 4096/8192) | `Personagens/Npcs/*/*.gltf` | 16.900 | 17 | **287.300** | 17 | remover (só esqueleto) | 0 |
| 16 | Cães (5 raças Bublisher, média; 208 ossos) | `../Bublisher/3D Stylized Animated Dogs Kit/Models/*.fbx` | 6.504 | 38 | **247.152** | 38 | 1.800 | 68.400 |
| 17 | Furgao92 | `Veiculos/Furgao92/Furgao92.glb` | 28.057 | 8 | **224.456** | 1 | 3.500 | 28.000 |
| 18 | Capivara | `Animais/Capivara/Capivara.fbx` | 27.998 | 8 | **223.984** | 8 | 2.000 | 16.000 |
| 19 | CaminhaoGas | `Veiculos/CaminhaoGas/CaminhaoGas.glb` | 42.736 | 5 | **213.680** | 1 | 5.000 | 25.000 |
| 20 | Quati | `Animais/Quati/Quati.fbx` | 23.998 | 8 | **191.984** | 8 | 2.000 | 16.000 |
| 21 | Tatu | `Animais/Tatu/Tatu.fbx` | 23.812 | 7 | **166.684** | 7 | 1.500 | 10.500 |
| 22 | Pipa do jogador (PipaRealista LOD0) | `Resources/PipaRealista/Pipa_quadrada_*_LOD0.glb` | 140.896 | 1 | **140.896** | 1 | 8.000 | 8.000 |
| 23 | Ônibus | `Veiculos/Onibus/Onibus.glb` | 28.101 | 5 | **140.505** | 7 | 5.000 | 25.000 |
| 24 | Digo visível (cabeça 98.753 + corpo e roupa; 17 SMRs) | `Resources/DigoGenies2/Digo_genies2.prefab` | 138.000 | 1 | **138.000** | 1 | 9.000 | 9.000 |
| 25 | CaminhaoBau | `Veiculos/CaminhaoBau/CaminhaoBau.glb` | 23.969 | 4 | **95.876** | 1 | 5.000 | 20.000 |
| 26 | Gatos (4 cores) | `Animais/Gato/Gato.fbx` | 7.368 | 10 | **73.680** | 10 | 1.500 | 15.000 |
| 27 | Gambá | `Animais/Gamba/Gamba.fbx` | 4.782 | 14 | **66.948** | 14 | 1.500 | 21.000 |
| 28 | Semáforo | `Veiculos/Semaforo/Semaforo.glb` | 1.640 | ~40 | **65.600** | ~40 | 400 | 16.000 |
| 29 | BMX (8 nas lojas + a do jogador; 22 MeshRenderers cada) | `Objetos/BMX/BMX_*.fbx` | 6.894 | 9 | **62.046** | 9 | 3.000 | 27.000 |
| 30 | Jogador (catálogo alto, estimado pela mediana das peças) | `Resources/AvatarProprio/Pecas` | 45.000 | 1 | **45.000** | 1 | 9.000 | 9.000 |
| 31 | Onça (301 ossos) | `Animais/Onca/Onca.fbx` | 25.878 | 1 | **25.878** | 1 | 3.000 | 3.000 |
| 32 | Viatura (peso 0 na tabela hoje) | `Veiculos/Viatura/Viatura.glb` | 24.523 | 0–1 | **24.523** | 0 | 3.500 | 3.500 |
| 33 | Skate (3 na cena + o do jogador) | `../SkateBoard/Meshes/SkateBoard_V1.fbx` | 5.604 | 4 | **22.416** | 4 | 1.000 | 4.000 |
| 34 | Mochila (média dos 5 modelos) | `Otimizado/mochila_*/` | 7.660 | 2 | **15.320** | 2 | 1.500 | 3.000 |
| 35 | Carretel vazio (cenário/oficina) | `Otimizado/Carretel_Vazio/` | 5.148 | 2 | **10.296** | 2 | 600 | 1.200 |
| 36 | **Motor oculto do Digo** (só carregado, renderer desligado) | `Personagens/digo_novo/digo_novo.glb` | 773.740 | 1 (carregado) | 773.740 | 1 | trocar por esqueleto sem malha | 0 |
| 37 | Pipa quadrada Rasgada | `Resources/PipaRealista/Pipa_quadrada_Rasgada.glb` | 180.536 | 1 (cenas de oficina) | 180.536 | 1 | 8.000 | 8.000 |
| 38 | Pipa quadrada Montagem (fina/grossa) | `Resources/PipaRealista/Pipa_quadrada_*_Montagem.glb` | 160.712 | 1 (cenas de oficina) | 160.712 | 1 | 8.000 | 8.000 |
| 39 | Pipa_Rasgada (fonte) | `FonteGlb/PipaRealista/Pipa_Rasgada.glb` | 138.936 | 1 | 138.936 | 1 | 8.000 | 8.000 |
| 40 | Pipas de NPC LOD0 (de perto, média; máx. 68.516 em Raia_raios_rosa) | `PipasModelos/FonteGlb/*_LOD0.glb` | 43.198 | só as que estão perto | — | — | 2.500 | — |
| 41 | Motor antigo do Digo | `Personagens/digo2/digo2.gltf` | 20.860 | 1 (carregado) | 20.860 | 1 | remover se não for usado | 0 |
| 42 | Digo Genies fbx antigo | `Resources/DigoGenies/digo_genies.fbx` | 20.860 | 0–1 | 20.860 | — | remover se não for usado | 0 |
| 43 | Peças mais pesadas do jogador: saia 14.639 / calça 14.549 / cabelo 14.400 (por gênero) | `Resources/AvatarProprio/Pecas` | 14.600 | 1 | 14.600 | 1 | 2.000–3.000 | — |

**Soma dos itens 1–35: hoje ~13,6 milhões de triângulos instanciados ou montados; com as metas, ~1,46 milhão (−89%).**
Só os veículos dão ~6,4 milhões hoje (≈ 272 × 23,5 mil) e ~0,95 milhão com a meta; no perfil mínimo (~100 veículos) seriam ~2,3
milhões hoje e ~0,35 milhão com a meta.

---

## 5. Meta low poly por tipo (o que fazer em cada modelo)
| Tipo | Hoje | Meta LOD0 | LOD1 / LOD2 | Renderers / materiais / textura | Observações |
|---|---|---|---|---|---|
| Carro comum (11 modelos + Viatura) | 18,8–28 mil tri, 24–36 renderers, 8 materiais, ~11×1024² | **3.000–4.000**: lataria 2.000–2.500; 1 malha de roda de 150–250 tri usada 4 vezes; interior só a silhueta, 200–400; vidros 80–150; chassi = 1 plano escuro | 1.200 / 300 (caixa texturizada) | **2 a 5 renderers** (corpo + 4 rodas, ou corpo + 1 malha de rodas por eixo), **1 material com atlas de 512² (1024² no máximo)** | **Tirar o Emblema_Pipa (2×2.528)** e pintá-lo na textura. Não modelar chassi, suspensão nem para-choque interno. Pedais, alavanca e volante só no Chevette e no Ônibus (por causa dos motoristas), e simplificados. Manter os nomes dos pivôs de roda que `VeiculoRodas` usa. |
| Ônibus | 28.101 tri, 41 malhas, **20 materiais** | **5.000** | 1.800 / 400 | corpo + rodas + vidros; 1–2 materiais | Volante e pedais separados para o `MotoristaVeiculo` |
| Caminhão Gás / Baú | 42.736 / 23.969 | **4.500–5.000** (hoje só o tanque de gás tem 14.000) | 1.500 / 400 | igual ao carro | |
| Semáforo | 1.640 | 400 | — | 1 material | |
| BMX | 6.894 tri, 22 renderers | **2.500–3.000** (300–400 por pneu) | 900 | **3 renderers** (quadro + 2 rodas), 1 material | Raios em textura com alfa |
| Skate | 5.604 + 4 MR + SMR de 19 ossos | **800–1.200** | 300 | 1–2 renderers | |
| NPC humano | 37 mil tri, 15–18 SMRs, ~138 ossos | **1.500–2.500 numa única SMR** (corpo e roupa juntos, sem pele embaixo da roupa) | 800 / 300 | **1 SMR, 1 material, atlas 512²**; 30–45 ossos de influência; dedos fundidos em 2–3 grupos | Manter o esqueleto humanoide (nomes e hierarquia) para não quebrar as animações e a `Biomecanica`. Os ossos *Twist* do antebraço continuam existindo (LEI do Eduardo: torção ≤ 36°). As roupas trocáveis viram variações de textura do atlas. |
| Motoristas | iguais aos NPCs | usar o mesmo NPC low | — | — | Do carro só aparecem tronco e cabeça: pode ser um busto |
| Digo | cabeça 98.753 + ~39 mil de corpo e roupa; 17 SMRs; 39×2048² | **cabeça 3.000–4.000; total 8.000–10.000** | 3.000 / 1.000 | 2–3 SMRs (cabeça, corpo, roupa), 1024² | Manter os blendshapes de piscar e olhar (EYES_*) na cabeça nova. **Trocar o motor oculto `digo_novo.glb` (773.740 tri, 33,5 MB) por um esqueleto sem malha**, já que ele só serve de motor de animação. |
| Jogador | ~45 mil (peças de até 14,5 mil por gênero) | 8.000–10.000 com a roupa | 3.000 | ≤ 4 SMRs | No catálogo alto o que pesa é a roupa e o cabelo |
| Cão | 5,7–7,2 mil tri, **208 ossos**, 4096² | **1.500–2.000** | 600 | **≤ 40 ossos**, 512² | É o pior em ossos por triângulo (o kit traz ossos de rosto e de orelha), e são ~38 cães |
| Gato | 7.368, 32 ossos, 2048² | 1.200–1.500 | 500 | 512² | |
| Galinha | 28.000 | **800–1.000** | 300 | 256–512² | 28 mil tri numa galinha é o pior caso entre os animais |
| Capivara / Quati / Tatu | 24–28 mil | 1.500–2.000 | 600 | 512² | |
| Gambá | 4.782 | 1.200 | 400 | 512² | |
| Onça | 25.878, **301 ossos**, FBX de 40 MB | 3.000 | 1.000 | ≤ 60 ossos | |
| Pipa de NPC (44 modelos) | 43 / 15 / 3,3 mil (LOD0/1/2) | **LOD0 2.000–3.000** | **LOD1 600–800; LOD2 = 1 quad com alfa (2–8 tri)** | 1 renderer para vela + varetas; atlas 256–512² | No céu ela fica em LOD1/LOD2, e é isso que mais pesa no total |
| Pipa do jogador | 140.896 / 23.032 / 4.586 | 6.000–8.000 | 2.000 / 300 | | A Rasgada (180 mil) e a Montagem (160 mil) seguem a mesma meta |
| Pipas decorativas | PipaRealista (141 mil de perto) | usar a pipa NPC low | quad | | ~40 na cena |
| Carretel | 4.044 / 5.148 | 400–600 | 150 | | |
| Mochila | 6,1–9,3 mil, 143 ossos | 1.000–1.500 | 500 | ≤ 10 ossos (tronco e ombros) | |

## 6. Resumo do que mais pesa
1. **NPCs: 2,5 milhões de tri skinned montados e ~1.000 SMRs.** É o maior peso de CPU e de GPU. São 15–18 SMRs por pessoa (só o corpo
   base tem 11) e nenhum LOD de malha. Trocar por 1 SMR de ~2 mil tri por NPC tira ~95% disso e também milhares de draw calls.
2. **Veículos: ~6,4 milhões de tri instanciados no padrão (~2,3 milhões no perfil mínimo) e ~7.900 renderers.** Não há LOD. Em cada
   carro, 21% é o emblema e 26% é chassi que não se vê. Os 66 estacionados ficam sempre instanciados na cidade inteira.
3. **Pipas no céu: ~1,7 milhão de tri em LOD1 com 114 empinadores**, mais ~40 decorativas que usam a malha de 141 mil de perto.
4. **Animais** com triângulos (galinha 28 mil × 12) e ossos (cão 208, onça 301) fora de escala, e texturas de 4096² nos cães.
5. **Memória ocupada sem nada aparecer**: `digo_novo.glb` (773 mil tri, 33,5 MB), os 17 motores Meshy com textura 4096²/8192², o
   patinete ElectricScooter (texturas de 10–20 MB, sem uso) e o kit SimpleBikeControl (sem uso).

## 7. Como a medição foi feita
Os scripts de leitura (`glb.py`, `fbx.py`, `meshasset.py`, `npcs.py`, `pecas.py`, `cena.py`, `texmeta.py`, `dims.py`) e o índice
`guids.tsv` (22.778 GUIDs → caminho) ficaram no scratchpad desta sessão
(`C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\0dc3cc47-62cc-461a-a86b-bb97af942136\scratchpad\`). Para medir o
"depois" do low poly, é só rodá-los de novo nos arquivos novos. Não conferi: se o `MultidaoGenies` está ligado e se cada empinador
segura um carretel; a quantidade de semáforos e de pipas decorativas é estimada.
