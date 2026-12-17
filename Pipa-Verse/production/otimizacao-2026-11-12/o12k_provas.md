# O12K — Provas no Play: portas das casas da Vila (O12I) e prédios low poly (O12G) — 15/11/2026

Dois Plays (18:50–19:15 e 19:22–19:28), os dois pelo núcleo gerado. O log de cada um diz `[Cidade] Play pelo núcleo gerado (cidade em pedaços) — derivados em dia (gerados 13/11/2026 16:52, 1085 cenas)`.
- Cena fonte: md5 `8f38cea1…`, a mesma antes e depois. **A cena não foi gravada** e os setores não precisaram ser gerados de novo.
- Save do Eduardo copiado para `tools/agentes_2026-11-12/o12k/save_eduardo/`. Nos Plays usei o save de teste com `sem_gravar.cs`. No fim o save dele foi devolvido e conferido com `cmp`: md5 `5e2f9d40…`.
- Trava pega às 18:48 e solta às 19:29. Nenhum .cs foi gravado em Assets durante o Play: o Play foi parado antes da 2ª versão.
- ProjectSettings: nenhuma mudou nesta sessão (as datas são de 11–13/11).

## 1. Casas da Vila: os NPCs entram nas portas

**Defeito achado.** Na Praça, o `LugaresCidade` achava **0 portas** nas 278 casas da Vila. Também havia 0 portas de qualquer outro objeto a menos de 25 m delas, e 0 com "Praca_Casa1" no nome (a Praca_Casa1 também não tinha nó de porta).
- Os .glb Vila_Casa1 e Vila_Casa2 não têm nó `_porta`.
- O `Vila_Casa3_portao_casa` entra como candidato no pacote dos setores (252 cópias), mas a caixa dele tem 6,2 m de altura e o teste de porta recusa acima de 3,2 m.
- Resultado: os moradores nunca entravam nas casas novas.

**Correção** (sem gravar a cena e sem gerar os setores de novo):
1. `tools/ue/rs/o12k_portas_json.cs`, rodado fora do Play e só lendo a cena, acha a porta **pela malha** de cada uma das 278 casas:
   - Vila_Casa1: filho `Materiais.005`, porta de 1,1 × 2,4 m;
   - Vila_Casa2: filho `Materiais.009`, porta de aço de 2,9 m;
   - Vila_Casa3: o quadro do portão dentro de `portao_casa`.

   Grava o pé da porta e o lado de fora em `Assets/PipaVerse/Resources/portas_casas_vila.json`. Achou **278 de 278** (111 / 111 / 56).
2. `Assets/PipaVerse/Scripts/Mundo/LugaresCidade.cs` lê esse json na carga e aplica o mesmo teste de sempre (chão do lado, NavMesh, nada no caminho). As portas que já existiam continuam com o teste de antes: o código só foi separado em `PortaNoLado`.
3. **2ª correção, depois de ver no Play.** 68 das 189 portas aceitas ficavam num **bolsão** de NavMesh: o pátio murado do portão da Vila_Casa3, ou um recuo entre muro e poste. Um morador (o 89) ficou trocando de porta a cada 1 s, parado, porque o caminho nunca fechava.
   - Agora, para as portas do json, o ponto de chegada fica a 0,9 m da porta. Se ali for bolsão, tenta 2,0 m e depois 3,2 m para fora (frente do lote).
   - O ponto só é aceito se tiver caminho completo até algum ponto a 18–30 m (`IlhaGrande`).
   - Cópia de antes: `tools/agentes_2026-11-12/o12k_antes/LugaresCidade.cs`. Versão nova também em `tools/agentes_2026-11-12/o12k_novo/`.
   - `compilar.py` deu errors 0, e o Unity compilou sem erro.

**Números no Play:**

| | Antes | 1ª versão | 2ª versão (final) |
|---|---|---|---|
| Portas das casas da Vila (Praça) | **0** | 189 de 278 | **179 de 278** (Vila_Casa1 70, Vila_Casa2 73, Vila_Casa3 36) |
| Portas em bolsão (sem caminho a 18–30 m) | — | 68 | 4 |
| Portas no total da cidade | 754 | 943 | 933 |

As 99 casas que ficam sem porta:
- 47 **não têm NavMesh nenhum a 12 m**. São lotes fora do NavMesh assado, como x 577–642 / z 505–541 e z ≈ −113, e nenhum morador anda ali.
- As outras estão de frente para lote sem calçada andável ou continuam em bolsão.

Isso é do NavMesh do bairro, não da porta. Se o Eduardo quiser moradores nessas quadras, o próximo passo é assar o NavMesh delas.

**Moradores entrando (vigia `o12k_vigia.cs`, que segue todos os moradores com agenda):**
- 1º Play:
  - mandei 4 moradores com a atividade Casa (`o12k_portas.cs forcar`), do mesmo jeito que a agenda faz;
  - **o 93 entrou na porta 0150 e o 92 na 0101** (escondidos, 0 renderers ligados), e depois saíram;
  - o "Moço com o cachorro" escolheu sozinho a porta 0225, **entrou** (t = 660 s) e **saiu** 107 s depois.
- 2º Play (versão final), em 350 s:
  - **10 moradores foram para portas da Vila e 4 entradas aconteceram**;
  - pela agenda deles, sem eu mandar: o 31 entrou na 0222 (ficou 84 s), o 92 entrou na 0093 (155 s) e depois na 0101;
  - mandado por mim: o 92, de novo, entrou na 0093;
  - ninguém ficou trocando de porta sem parar.
- Os "com o cachorro" largam a porta no meio do caminho. Outro sistema conduz o passeio do cachorro; não mexi nisso.

**Fotos** (`production/qa/evidence/`):
- `o12k_portas2_0093_a.png` → `o12k_portas2_0093_b_chegando.png` → `o12k_portas2_0093_c_entrou.png`: a moradora chega no portão da Vila_Casa3 e some ao entrar;
- `o12k_portas_0149_a_chegando.png` (porta de aço da Vila_Casa2) e `o12k_portas_0149_b_na_porta.png`;
- `o12k_portas2_0137_a_vazia.png`, `o12k_portas_senhor_indo.png`.

**Triângulos e ms no ponto da Praça** (jogador em 930, 16, perto da antiga CasaNova_Praca_0527; `o12i_quadro.cs`, 120 quadros):
- **820.807 triângulos**, 998.869 vértices, 1.747 desenhos/batches, 147 setpass;
- **main 20,3 ms**, render 2,7 ms, GPU 7,2 ms; lodBias 2.
- Fotos: `o12k_praca_jogador.png`, `o12k_praca_alto.png`.
- Não há "antes" no Play no mesmo ponto: a troca das casas foi feita antes de existirem os setores.

## 2. Prédios 117_kelowna e 93_mega: o visual bate com o colisor

`o12k_predios.cs encostar` põe o jogador a 3 m da face, no chão, e empurra a cápsula contra a parede por 2,5 s. Depois mede a folga entre a cápsula e a **malha visível** (raio contra os triângulos do LOD0 do setor) e o colisor, a 0,3, 1,0 e 1,6 m de altura, e também pé × chão.

| Prédio (cena) | Face | Folga até a malha visível | Folga até o colisor | Pé × chão |
|---|---|---|---|---|
| 117_kelowna (`Perto_4_5`, visível 25,77 × 14,50 m, LOD1 do setor certo) | frente −z (3 pontos) | **2 cm** | 2 cm | 2 cm, no chão |
| | fundo +z (3 pontos) | **2 cm** na parede; 14 cm só onde há janela ou porta recuada | 2 cm | 2 cm |
| | −x (2 pontos) e +x (2 pontos) | **2 cm** | 2 cm | 2 cm |
| 93_mega (`Perto_8_7`, visível 29,10 × 8,13 m) | frente −z, fundo +z (2 + 2 pontos) | **2 cm** | 2 cm | 2 cm |
| | oeste −x (2 pontos fora da escada) | **2 cm** | 2 cm | 2 cm |
| | leste +x | **2 cm** (14 cm na janela) | 2 cm | 2 cm |

Os 2 cm são o `skinWidth` da cápsula. **Nenhum ponto atravessa e nenhum fica longe da parede.** A caixa visível é maior que o colisor só por causa de sacadas e marquises acima de 2 m, e o jogador passa por baixo delas.

No meio da face oeste do 93, o jogador para na escada do Terraco_07, que fica a 0,2 m do prédio, como planejado no O12G.

**Fotos em zoom:**
- `o12k_predio117_lado_zoom.png`, `o12k_predio117_frente_zoom.png`, `o12k_predio117_geral.png`;
- `o12k_predio93_frente_zoom.png`, `o12k_predio93_oeste_zoom.png`, `o12k_predio93_geral.png`.

## 3. Varredura "nada dentro" dos prédios LP_*

`o12k_predios.cs dentro`, no Play, em 17 paradas que cobrem os 82 prédios. Em cada uma: renderers ligados com o centro dentro da caixa do prédio (30 cm para dentro de cada face) e colisores pegos por `OverlapBox`.
- **82 de 82 prédios varridos.**
- Nenhum prédio tem peça interna (o modelo low poly é só casca).
- 82 achados são a cópia LOD1 do próprio prédio no anel médio (`LOD1_medio`): falso positivo.

O que sobra, de outros sistemas (lista completa: `tools/agentes_2026-11-12/o12k/dentro_total.txt`):

| Prédio | O que está dentro | Dono |
|---|---|---|
| LP_Predio_Q4_041 | `Arvore_Rua_Centro_Praca_042_colisor` e `_043_colisor` (CapsuleCollider no núcleo; a árvore visível já foi apagada) | colisores órfãos das árvores apagadas no O12G |
| LP_Predio_Q26_083 | `Arvore_Rua_Centro_Parque_N_050_colisor` (idem) | idem |
| LP_residencial_a_beira-mar | `Fios_RE_0005_0006` (perto + médio) atravessando o prédio | rede elétrica |
| LP_99_tower | `Fios_RE_0500_0501` (3 malhas + médio) | rede elétrica |
| LP_248_classic_argentine | `Ramal_RE_0419` | rede elétrica |
| LP_72_high_rise | carro do tráfego `Trafego_Hatch95_183`, cerca de 1,2 m dentro da quina (z 309,0–310,9) | tráfego (O12C) |
| LP_B58_apartamento | `Trafego_Kia_117` e `Trafego_Hatch95_66`, 1,2–1,8 m dentro da face norte (z 437–441) | tráfego (O12C) |
| LP_52_residential | `Trafego_Sedan94_164`, cerca de 0,7 m dentro da quina | tráfego (O12C) |

Não corrigi nada disso. São de outros agentes, e apagar os colisores órfãos exige gravar a cena e gerar os setores de novo. Propostas:
- apagar os 3 colisores órfãos das árvores;
- refazer os vãos de fio que cruzam os 3 prédios;
- afastar das quinas dos prédios 72, B58 e 52 as faixas do tráfego onde os carros entram.

## Arquivos

**Alterados:**
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/LugaresCidade.cs` (cópia de antes em `tools/agentes_2026-11-12/o12k_antes/`)

**Novos:**
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/portas_casas_vila.json` (278 portas, 41 KB)
- scripts `tools/ue/rs/o12k_*.cs`:
  - `o12k_portas_json`, `o12k_listar_lp` (fora do Play, só leitura);
  - `o12k_portas`, `o12k_portas_diag`, `o12k_ilhas`, `o12k_vigia`, `o12k_predios`, `o12k_foto`, `o12k_estado`, `o12k_refresh`;
- `tools/agentes_2026-11-12/o12k/` (`lp.json`, `dentro_total.txt`, save do Eduardo)

**Atenção:** se as casas da Vila forem mexidas de lugar, rode de novo `o12k_portas_json.cs` (fora do Play) para refazer o json.

## Falta
- Mostrar ao Eduardo as fotos dos moradores entrando nas casas da Vila e as do 117/93 encostado.
- Decidir sobre os itens da tabela 3 (outros agentes).
- NavMesh das quadras sem nenhum NavMesh: 47 casas da Vila sem morador por perto.
