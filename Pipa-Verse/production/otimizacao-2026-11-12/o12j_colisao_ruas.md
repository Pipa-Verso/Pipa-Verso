# O12J — Colisão nova e leve das ruas, calçadas e meio-fio (15/11/2026)

## Situação: APLICADO na ReeloCity, setores gerados de novo e provado no Play por setores

- **Cena:** `ReeloCity.unity` md5 `b206e8e9…` (a do O12L, gravada às 20:02) → **`b059755d…`** (gravada às 20:05).
- **Cópia de antes:** `tools/agentes_2026-11-12/o12j_antes/2026-11-15/ReeloCity.unity` (+ .meta), md5 `b206e8e9…`.
- **Setores:** gerados de novo com `o12f_gerar_cidade.cs`, das 20:06 às 20:28 (21,1 min, 1.085 cenas). Gerei porque gravei por último, depois
  do O12L. Apaguei o `regerar_pendente.txt`.
- **Play:** o log diz `[Cidade] Play pelo núcleo gerado (cidade em pedaços) — derivados em dia (gerados 15/11/2026 20:27, 1085 cenas)`.
- **Save do Eduardo:** copiado antes do Play e devolvido depois, conferido com `cmp` (md5 `5e2f9d40…`). O save de teste não mudou.
- **Trava:** peguei por etapas e soltei entre elas:
  - 19:36–19:40, exportar;
  - 20:05–20:47, gravar as malhas, aplicar, gerar e Play.
- **Blender:** abri pelo MCP (PID 27000) só para conferir as malhas e tirar a foto. Fechei no fim.
- O visual não mudou: troquei só o `sharedMesh` dos MeshColliders. Nome, camada, material físico, MeshFilter e Renderer ficaram iguais.

## O que havia para fazer

As 305 malhas recusadas pelo O12A estão em `o12a/simplificar.tsv` (res=fica, 6,1 M tri). Quando li a cena atual, **só 86 delas ainda eram
usadas** (2,77 M tri). As outras 219 eram, quase todas, dos prédios Sketchfab do Centro e da Laje Nova. Os agentes de low poly (O12G/O12I)
trocaram esses prédios depois do O12A, então as malhas antigas saíram da cena.

## Como as malhas novas são feitas

O código está em `tools/agentes_2026-11-12/o12j/codigo/`, principalmente `remesh2.py`. O trabalho roda fora do Unity, com numpy, shapely e GEOS.

1. **Solda:** junta vértices a menos de 0,5 mm. Nas malhas de face dupla (T14/T30), trabalha um lado só e no fim devolve o verso, para
   continuar sem atravessar por trás.
2. **Regiões quase planas:** junta faces vizinhas enquanto todos os vértices ficam a ≤ 6 mm (ou 4 mm) do plano ajustado.
3. **Contorno de cada região:**
   - une os triângulos da região no plano dela;
   - simplifica o contorno a ≤ 6 mm (uma faixa estreita que sumiria fica como está);
   - aumenta o contorno 6 mm para fora (uma aba que cobre a fresta junto da região vizinha; um raio não passa entre elas);
   - triangula de novo com Delaunay restrita, com o contorno dividido a cada ≤ 4 m, para não sair lasca comprida, que o PhysX trata mal.
4. **Modo "chão" (2,5D)**, para ruas e calçadas:
   - as faces de cima viram regiões;
   - as **paredes do meio-fio e dos muros de arrimo** são refeitas a partir do contorno de cima, só onde a original tinha parede, até o
     pé da parede original;
   - o fundo enterrado embaixo do chão sai.

   Se a malha tem piso sobre piso, ela vai para o modo "planos", que é o mesmo processo em qualquer direção e mantém todas as faces.
5. **Garantias, medidas antes de gravar:**
   - triângulo novo com algum ponto a mais de 1,8 cm da original sai;
   - face exposta da original que ficou a mais de 1,5 cm da nova volta como era (os triângulos originais).
6. **Decisão por malha:**
   - **aceita** se passa na conferência (≤ 2 cm) **e** fica com ≤ 85% dos triângulos;
   - se não, fica a original.

### Conferência (medida, no mundo)
- **No Blender, pelo MCP** (`o12j/verificar_blender.py`, BVHTree), em todas as 86. Resultado em `o12j/conferencia.jsonl`:
  - **chão:** raios de cima numa grade de 10 cm (até 1 M de raios). A diferença de altura do 1º toque, onde a original tem chão, tem de
    ser ≤ 2 cm, e não pode haver nenhum buraco;
  - **original → nova** e **nova → original:** até 400 mil pontos sorteados nas superfícies.
- **Conta exata** (ponto-triângulo, Ericson; `codigo/exato.py`), nas 5 em que o BVH do Blender errava a distância. As malhas originais
  delas têm lascas de centenas de metros. A conta exata deu ≤ 1,34 cm nas 5; o raio de chão do Blender deu ≤ 0,44 cm nelas. Resultado em
  `o12j/exato.jsonl`.
- Decisão de cada malha, com todos os números: `o12j/decisoes.tsv`.

## Números

| | Antes | Depois |
|---|---:|---:|
| Malhas trocadas (distintas) | 39 malhas, **1.625.674 tri** | **598.161 tri** (−63%) |
| Somando os usos (188 MeshColliders) | 3.017.091 tri | **1.547.531 tri** (−49%) |
| **Erro máximo nas 39 aceitas** | | chão **2,0 cm**; original→nova **0,8 cm**; nova→original **1,87 cm** |

Principais trocas:

| Malha | Antes → depois |
|---|---|
| R1_MalhaViaria_Calcadas (face dupla) | 277.730 → 176.590 |
| Pedras_lago_v3 | 359.040 → 211.284 |
| LN_R1_Q0_4 | 93.432 → 7.673 |
| LN_R1_Q-1_5 | 88.055 → 12.234 |
| LN_R1_Q0_5 | 78.222 → 9.554 |
| LN_R1_Q1_4 | 76.476 → 10.888 |
| Object_0.001 (Vila) | 73.529 → 9.053 |
| LN_R1_Q-2_4 | 65.903 → 9.082 |
| Patamar_Alto | 35.152 → 6.104 |
| Chao_Nivel_Baixo | 20.674 → 5.148 |

Também foram trocadas:
- as outras ruas LN_R1_Q*;
- as calçadas e o asfalto da Arena;
- os canteiros centrais;
- as portas de loja;
- a grade de ferro das CasasNovas;
- os muros de guarda.

**Ficaram como estavam (46 malhas, 440 mil tri):** a malha nova não ficava abaixo de 85% dos triângulos. São formas curvas ou já leves:
- os 15 meios-fios curvos R2_*_Guia (~5 mil cada);
- guarda-corpos e postes ornamentais da Laje Nova;
- torres e subestação da rede elétrica;
- arquibancadas;
- janelas;
- os corpos B1–B6;
- ferro;
- as 3 pedras do fundo do lago;
- a escada de ferro da Vila.

Todas passaram na conferência de erro; só não valia a troca.

Malhas novas: `Assets/PipaVerse/Otimizado/ColisaoO12J/<guid>_<localId>.asset`, 39 arquivos, 24 MB, só posições e triângulos, não legíveis.
O gerador de setores copia essas malhas para `Gerado/ColisorSo/<guid>_4300000_col.asset`, como já fazia com as do O12A.

## Prova no Play por setores (`tools/ue/rs/o12j_andar.cs`)

Em cada bairro, a prova acha os colisores novos que estão carregados. Em cada um, põe o jogador num ponto de chão e anda 3 s em 4 direções.
Depois procura um meio-fio (degrau de 8–30 cm) e atravessa descendo e subindo. Conta como falha:
- **queda:** ficou 0,5 m abaixo do chão de partida, ou sem chão embaixo;
- **preso:** andou menos de 0,3 m sem parede na frente.

| Bairro | Resultado | Colisores novos carregados no bairro | Meios-fios atravessados |
|---|---|---:|---|
| Laje Nova, calçadas | **6/6 OK** | 53 | −23 cm |
| Laje Nova, ruas LN_R1 (Q-2_4, Q1_4, Q0_4, Q-2_5, Q-2_6) | **29/30 OK** (ver abaixo) | 28 | 9, 15, −15, −12 e 13 cm, ida e volta |
| Centro (calçadas e canteiros) | **12/12 OK** | 11 | −13 cm (calçada e canteiro), ida e volta |
| Arena (calçadas e calçada externa) | **12/12 OK** | 9 | −13 e −23 cm, ida e volta |

Em todas as provas o jogador terminou com o chão a 0,02–0,10 m embaixo. Ninguém ficou preso; quando parou, havia parede na frente.

**A única marcada como "queda" não é queda.** Foi a `LN_R1_Q-2_4 andar (0,0,−1)`: o jogador desceu 0,62 m pela rua em rampa da Laje Nova
(y de 2,98 para 2,36) e terminou em pé no mesmo colisor, com o chão a 0,02 m. O critério de 0,5 m pegou a descida da ladeira.

Resultados em `tools/agentes_2026-11-12/o12j/andar_LajeNova.txt`, `andar_LajeNova_LN_R1.txt`, `andar_Centro.txt` e `andar_Arena.txt`.

**Fotos** em `production/qa/evidence/`:
- `o12j_lajenova_ruaLN_R1_Q0_4.png`: jogador na calçada com meio-fio da rua LN_R1 da Laje Nova;
- `o12j_centro_calcada_parado.png`: canteiro e asfalto do Centro;
- `o12j_arena_parado.png` e `o12j_arena_andando.png`: calçada da Arena;
- `o12j_blender_LN_R1_Q-1_5_original_x_nova.png`: Blender, original de 88 mil tri à esquerda e nova de 12 mil tri à direita. O meio-fio
  e as paredes de arrimo ficaram iguais.

Nas fotos do Play aparece o cartão "Clique para jogar", que já é conhecido (relatório do O12A).

## Arquivos

| Arquivo | Para quê |
|---|---|
| `tools/ue/rs/o12j_exportar.cs` | Só lê: exporta as malhas recusadas que a cena ainda usa e os usos (matriz) para `o12j/malhas/` e `o12j/usos.tsv`. |
| `tools/ue/rs/o12j_aplicar.cs` | `modo.txt=malhas` cria os .asset; `modo.txt=aplicar` troca o `sharedMesh` e grava a cena. Recusa rodar em Play e sobre cena suja. |
| `tools/ue/rs/o12j_gravar_reelo.cs` | Grava de novo a ReeloCity. Logo depois de gravar, ela ficou marcada como suja sem mudança; gravei de novo e o md5 continuou igual (`b059755d`). |
| `tools/ue/rs/o12j_andar.cs`, `o12j_ir.cs`, `o12j_foto.cs`, `o12j_continuar.cs`, `o12j_sonda.cs`, `o12j_tela.cs`, `o12j_estado.cs` | Prova e fotos no Play, e leituras. |
| `tools/agentes_2026-11-12/o12j/` | `aceitas.txt`, `decisoes.tsv`, `processar.jsonl`, `conferencia.jsonl`, `exato.jsonl`, `aplicadas.tsv` (188 trocas) e `verificar_blender.py`. |

**Para desfazer:**
1. voltar `o12j_antes/2026-11-15/ReeloCity.unity`;
2. apagar `Assets/PipaVerse/Otimizado/ColisaoO12J/`;
3. gerar os setores de novo.

## 15/11 22:40–23:08 — Estatua_Digo: base exata + corpo simplificado (APLICADO, setores gerados, provado no Play)

**Como foi feita** (no Blender pelo MCP, ao vivo; Blender aberto por mim, PID 25104, e fechado antes do Unity):
1. A estátua foi carregada no mundo (escala ≈ 22, 37 × 42 m de planta, 42 m de altura). Vértices soldados a 0,5 mm.
2. Dividi em duas zonas, com 0,5 m de sobreposição para não abrir fresta na emenda:
   - **zona de toque:** faces com centro até 11,0 m. Inclui a base em degraus (5,5 / 6,5 / 7,5 m), os pés e a barra da roupa, até ~2,6 m
     acima do degrau de cima;
   - **corpo:** faces com centro a partir de 10,5 m.
3. Decimate (Collapse, triangulado) em cada zona:
   - zona de toque: 137.001 → razão 0,18;
   - corpo: 573.158 → razão 0,13.

   As razões foram escolhidas medindo: no corpo, 0,03 / 0,06 / 0,10 davam 5,5 / 3,8 / 1,8 cm.
4. Juntei as duas e gravei a malha `ColisaoO12J/adfa04…_1050908021570271116.asset`.

**Números**

| | Antes | Depois |
|---|---:|---:|
| Estatua_Digo | **701.732 tri** | **99.170 tri** (−86%) |

| Conferência | Original → nova | Nova → original |
|---|---:|---:|
| BVH do Blender, zona de toque (z ≤ 10,5 m, 300 mil pontos) | 1,10 cm | 1,04 cm |
| BVH do Blender, corpo (400 mil pontos) | 1,45 cm | 1,88 cm |
| Conta exata (Ericson, ~1,3 M pontos) | **1,96 cm** | **1,40 cm** |

- Raios de chão (grade de 10 cm) nos degraus da base: **1,52 cm**, 0 buracos.
- **A estátua inteira ficou a ≤ 2 cm, não só a parte onde se encosta.**
- A 1ª versão (razões 0,15 / 0,10, com 77.865 tri) deu 2,09 cm num ponto em 1 milhão. Refiz mais fina.

**Unity**
- Cópia da cena antes: `tools/agentes_2026-11-12/o12j_antes/2026-11-15_estatua/` (md5 b059755d).
- Troquei só o `sharedMesh` do MeshCollider `ReeloCityBairros/Bairro_Arena/Estatua_Digo`. A cena gravada ficou com md5 **83886191**.
- Combinei pelo `regerar_pendente.txt`: o O12L gerou às 20:48 e depois ficou com a trava em Play até 22:40. Eu gravei por último, gerei
  (1.085 cenas em 17,7 min, das 22:41 às 22:59) e apaguei o arquivo.
- Listas: `o12j/aplicadas_estatua.tsv`. A lista das 188 trocas da tarde foi refeita em `o12j/aplicadas_lote1.tsv`.

**Prova no Play por setores** (`tools/ue/rs/o12j_estatua_prova.cs`; o log diz `Play pelo núcleo gerado … gerados 15/11/2026 22:59`). No
setor, a estátua carregou com a malha nova: `Gerado/ColisorSo/75b66636…_col.asset`, 99.170 tri. Resultado: **14/15 OK**.

| Prova | Resultado |
|---|---|
| **Subir na base:** do chão da praça (y 3,15), andando e pulando, em 7 direções | **7/7 subiu**. Terminou no degrau (y 6,59–6,60), em pé, com chão a 0,02 m; nenhum entrou na estátua |
| **Encostar no corpo:** do degrau de cima (y 7,72), andando contra o corpo, em 8 direções | **7/8 encostou**. Parou a 0,33–0,76 m do pé ou da roupa (raio a 1 m de altura); ninguém caiu do degrau nem entrou |
| A 8ª (10°) | Parou depois de 2,8 m, sem entrar e sem cair. O raio de medida, a 1 m de altura, achou o corpo a 2,7 m: ele foi segurado por outra parte (o pé, mais baixo). Fica marcada como "não encostou" pelo critério, mas não é defeito de colisão |

Na 1ª rodada da prova havia um erro no próprio teste: o raio que procurava o degrau começava dentro do corpo, que é uma malha oca, e punha
o jogador lá dentro. Corrigi o teste para lançar o raio de 60 m de altura e rodei de novo.

**Fotos** em `production/qa/evidence/`:
- `o12j_estatua_base_encostando_corpo.png`: jogador no degrau de cima, encostado no pé da estátua;
- `o12j_estatua_chao_subiu_base.png`: jogador subindo na base;
- `o12j_blender_estatua_original_x_nova.png`: Blender, original de 702 mil tri à esquerda e nova de 99 mil tri à direita;
- `o12j_blender_estatua_base_zoom.png`: os degraus da base, original × nova.

Save do Eduardo devolvido e conferido com `cmp` (5e2f9d40). Play parado, trava solta às 23:08.

## O que falta

- ~~Estatua_Digo~~: feita em 15/11 à noite (seção acima). Texto antigo: **não foi feita.** Ela continua com a colisão original.
  - A primeira tentativa estourou a memória na conta de distância. Corrigi a grade.
  - A segunda passou de 50 min no crescimento de regiões (Python puro, 700 mil faces) e eu parei o processo.
  - A malha é curva, então o método por planos rende pouco nela (as Pedras_lago, também curvas, caíram só 41%).
  - Para a estátua, o caminho é outro: base exata por planos + corpo em casca simplificada (o corpo não é onde se pisa). Isso precisa de uma
    nova gravação da cena e de gerar os setores de novo (≈ 21 min).
- A `git status` mostra ProjectSettings modificados (NavMeshAreas, ProjectSettings, QualitySettings…). Não fui eu que mudei: eles já
  estavam modificados no começo da sessão. O editor regrava esses arquivos.
