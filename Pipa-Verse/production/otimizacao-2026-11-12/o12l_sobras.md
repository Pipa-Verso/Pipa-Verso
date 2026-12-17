# O12L — Sobras do "nada dentro" dos prédios low poly (15/11/2026)

Os três defeitos que o O12K achou (`o12k_provas.md`, seção 3) foram consertados. As varreduras acharam mais coisas, que também foram consertadas.

- **Cena fonte:** `ReeloCity.unity`, md5 `8f38cea1…` antes. Gravei às 20:02 (md5 `b206e8e9…`); o O12J gravou por cima às 20:05, e o md5 final é **`b059755d…`**.
- **Cópias de antes:** `tools/agentes_2026-11-12/o12l_antes/2026-11-15/`, com `ReeloCity.unity`, `rede_trafego.json` e `CidadeSetoresCenas.cs`.
- **Trava:** só peguei para ler (19:35, 19:52) e para aplicar e gravar (20:00–20:02). Não houve Play nesse intervalo.

## 1. Colisores órfãos de árvores

**Causa.** As três árvores `Arvore_Rua_Centro_Praca_042`, `_043` e `Arvore_Rua_Centro_Parque_N_050` **não estão** entre as 50 que o O12G apagou. Elas continuavam na fonte, **desligadas**, dentro do Q4_041 e do Q26_083.

O gerador de setores (`CidadeSetoresCenas.Separar`) cria o objeto `<nome>_colisor` sempre **ligado**, mesmo quando o original está desligado. O resultado é uma parede invisível no núcleo.

Na cidade inteira, **134** colisores do núcleo gerado vêm de objetos desligados na fonte:
- 54 árvores `Arvore_Rua_*`;
- toldos `ANTIGA_Toldo_Casa_G131_*`;
- outros objetos.

Esta é a contagem da comparação entre o `Gerado/Cidade/ReeloCity.unity` de 13/11 e os 620 nomes desligados da fonte.

As 50 árvores apagadas pelo O12G não deixaram órfão: na fonte há **0** objetos `_colisor`, e as 50 foram apagadas inteiras.

**Conserto.**
- `o12l_arvores_apagar.cs` apagou da fonte as 3 árvores desligadas que estavam dentro dos prédios. Era o único objeto desligado com colisor dentro de algum LP_.
- `CidadeSetoresCenas.Separar` agora pula o colisor de objeto desligado e o colisor desligado. Ele continua desligado, junto do visual. Isso conserta os 134 casos na próxima geração.

## 2. Fios atravessando prédios

A conferência (`o12l_fios_listar.cs`) passa os 3.370 fios e ramais contra os 82 LP_ e as casas CasaNova_*. São 2.710 colisores de caixa e 8.595 de malha, incluídas as 278 casas da Vila.

**Antes:** 4 fios dentro de prédio.

| Fio | Prédio | O que era |
|---|---|---|
| `Fios_RE_0005_0006` | beira-mar | até 3,86 m dentro |
| `Fios_RE_0500_0501` | 99_tower | até 2,33 m dentro |
| `Ramal_RE_0419` | 248 | a ponta ia até o meio do prédio |
| `Fios_RE_0461_0542` | B58 | 0,69 m na quina; o O12K não tinha visto este |

**Achado a mais.** O script do O12G ligava o ramal ao poste pelo número, mas o número do ramal não é o do poste. Por isso o `Ramal_RE_0416`, do Poste_RE_0576 que o O12G moveu 11 m, ficou **pendurado no ar** no lugar antigo. Os 4 ramais que o O12G deformou "pelo número" (0480/0509/0565/0576) estão presos a outros postes, a 0,15 m: não estragaram.

**Conserto** (`o12l_fios_postes.cs`, mesmo método do O12G):
- O poste vai para a calçada livre mais perto. A busca confere a calçada por raio, a cápsula livre e que nenhum vão dele passe por prédio.
- Cada vértice do vão anda o deslocamento da ponta, proporcional à posição ao longo do vão.
- As malhas novas vão para `Assets/PipaVerse/Cenario/LowPoly_Predios/Fios/`.

| Poste | De | Para | Por quê |
|---|---|---|---|
| Poste_RE_0005 / 0006 | canteiro da avenida (x −205) | calçada oeste (x −219), 14 m | o beira-mar está em cima do canteiro e das 2 faixas da descida |
| Poste_RE_0500 / 0501 | calçada leste (x 215,6) | calçada oeste (x 206), 9,4–9,6 m | o 99 ocupa a calçada leste |
| Poste_RE_0542 | (469,7; 440,5) | (466,0; 440,5), 3,7 m | o vão 0461_0542 raspava a quina do B58 |

- **40 malhas refeitas:** 31 vãos e 9 ramais.
- **Ramais pelo desenho:** o dono de cada ramal é o poste cuja posição antiga fica a ≤ 2 m da ponta alta do ramal.
  - Se a reta poste→casa entra num LP_, a ponta da casa vem até a fachada, 5 cm para fora.
  - Foi o caso do `Ramal_RE_0419` (248, encurtado 6,7 m), do `Ramal_RE_0416` (93, preso de novo ao 0576) e do `Ramal_RE_0432` (0,2 m).
- **Depois:** **0** fios dentro de prédio ou casa e **0** ramais soltos (a mais de 2 m de poste), entre 581 ramais.

## 3. Carros do trânsito entrando nos prédios

**Causa.** Não é a curva. **Sete prédios do Centro estão em cima do asfalto.** O raio no editor acha `Asfalto` embaixo deles, e já era assim com os prédios antigos, nas mesmas posições.

A varredura (`varre.py`) passa um carro de 4,9 × 2,1 m a cada 0,5 m de todas as 620 faixas e 1.372 conversões. Ela confere contra os colisores dos 82 LP_ e de 1.348 casas CasaNova_ (278 da Vila), num total de 4.813 caixas na altura do carro.

**Antes: 17 trechos dentro de prédio.** Nenhum entra em casa.

| Prédio | Faixas | Situação |
|---|---|---|
| 72_high_rise | 418 (entra 1,3 m) e 419 (toda dentro) | o prédio cobre 5,5 m da rua de 7 m |
| B58 | 381 e 382 | o prédio fecha a rua inteira |
| 52_residential | 346 (toda) e 345 (0,8 m) | sobram 1,97 m de asfalto, o carro tem 2,1 m |
| beira-mar | 14 e 15 (as 2 da descida) e 12 (0,4 m) | o prédio fica em cima da pista sul da avenida |
| 93_mega | 405, 406, 414, 415 e as conversões 1353/1356 | a esquina inteira |
| 15_nine | 315 (1,5 m) | não cabe deslocar sem encostar na 316 |
| 99_tower | 335 (0,12 m) | |

**Conserto** (`tools/agentes_2026-11-12/o12l/rede_o12l.py`, pós-processo do `rede_trafego.json`):
- Faixa que entra pouco (≤ 0,8 m) e cabe deslocar é deslocada só no trecho do prédio, com rampas de 3 a 6 m. As pontas ficam iguais, então as conversões continuam ligadas. A faixa fica ≥ 0,35 m longe do prédio, dentro do asfalto e ≥ 0,4 m do carro da faixa vizinha.
  - Faixa 12: deslocada 0,76 m.
  - Faixa 335: deslocada 0,47 m.
- Onde o prédio fecha a rua, a faixa sai. Saem também as conversões ligadas a ela e, repetindo, as faixas que ficaram sem saída.
  - Faixas 19, 23, 27, 31 e 35: faixa externa da avenida antes da descida do beira-mar.
  - Faixa 430: chegava na esquina do 93.
- **Faixas:** 620 → **601**.
- **Conversões:** 1.372 → **1.305**.
- A rede continua com 1 componente só, o que o GPS do `RotaRuas` exige. Há 0 faixas sem saída.
- **Depois: 0 trechos dentro de prédio ou casa**, também com 0,3 m de folga em volta do carro.
- Mapas antes/depois: `tools/agentes_2026-11-12/o12l/mapa_antes.png` e `mapa_depois.png`.
- Se o `tools/malha/rede_trafego.py` gerar o json de novo, rode `python rede_o12l.py <json> <json>` dentro de `tools/agentes_2026-11-12/o12l`. Se algum prédio ou casa mudar de lugar, rode antes `o12l_exportar_caixas.cs`.

## Gravação e geração dos setores
- **20:02:** gravei a cena (md5 `b206e8e9…`) e escrevi `regerar_pendente.txt`.
- **20:05:** o O12J gravou por cima, com as minhas mudanças dentro. Conferi pela cena: as 3 árvores sumiram e os GUIDs das malhas novas dos fios estão lá. Fonte final: md5 **`b059755d…`**. O O12J gerou os setores das 20:05 às 20:27.
- **A geração do O12J ainda saiu com 131 colisores órfãos.** O editor só compilou a correção do gerador às 20:28: a dll do Editor é dessa hora.
- **20:48–21:09:** gerei de novo (`o12f_gerar_cidade.cs`, 21 min, 1.085 cenas) e apaguei o `regerar_pendente.txt`.
  - Colisores "_colisor" no núcleo: de **907** para **774**.
  - Vindos de objeto desligado: de **134** para **1**. O que sobra é um nome genérico, "Piso", que também existe ligado.

## Prova no Play (21:12–22:40, save de teste + sem_gravar)
- O log diz `[Cidade] Play pelo núcleo gerado (cidade em pedaços) — derivados em dia (gerados 15/11/2026 21:09, 1085 cenas)` e `[Setores] 863 células, 1085 cenas de setor`.
- O trânsito carregou a rede nova: `[Trafego] 200 veículos circulando em 601 faixas e 1305 conversões`.
- **Varredura "nada dentro"** (`o12k_predios.cs dentro`, 14 paradas com os setores prontos, `varredura_play.txt` / `dentro_total.txt`):
  - **82 de 82 prédios varridos**, com **0 colisores, 0 fios e 0 carros dentro**.
  - O único item foi **1 pássaro voando** do bando `Passaros_mata_9` (NVBoids), a 15 m de altura dentro do beira-mar, de passagem. Na volta ao lugar, 6 leituras deram 0 pássaros dentro. É de outro sistema (ver sobras).
- **Carros × prédios e casas** (`o12l_carros.cs`, ComputePenetration):
  - foram 42 medições ao longo de ~25 min, com 6.789 leituras de carro contra 56.887 de prédio ou casa;
  - deu **0 carro dentro**, e antes eram 3 carros no momento da varredura do O12K.
- **Fotos** em `production/qa/evidence/`:
  - beira-mar: `o12l_beira_fios_postes.png` e `o12l_beira_fios_zoom.png`;
  - 99_tower: `o12l_99_fios_postes.png` e `o12l_99_fios_zoom.png`;
  - 248: `o12l_248_ramal_zoom.png` (o ramal termina na fachada);
  - B58: `o12l_B58_fio_quina.png`;
  - 93: `o12l_93_ramal_0416.png`;
  - árvores tiradas: `o12l_Q4_041_arvores_tiradas.png`;
  - trânsito: `o12l_72_transito.png`, `o12l_B58_transito.png`, `o12l_52_transito.png` e `o12l_beira_transito.png`.
- **No fim:**
  - Play parado;
  - save do Eduardo devolvido e conferido com `cmp` (md5 `5e2f9d40…`);
  - trava solta às 22:40;
  - nenhum .cs gravado em Assets durante o Play;
  - ProjectSettings sem mudança minha (a mais nova é de 19:30, antes de eu começar).
- No Play, o canvas "Menus" (menu de pausa) cobria as fotos. O `o12l_foto.cs` desliga esse canvas só na foto e liga de novo no `fim`.

## Arquivos
- **Alterados:**
  - `Assets/PipaVerse/Cenas/ReeloCity.unity`: 3 árvores apagadas e 5 postes movidos;
  - `Assets/PipaVerse/Resources/Trafego/rede_trafego.json`;
  - `Assets/PipaVerse/Editor/Cidade/CidadeSetoresCenas.cs`: uma linha em `Separar`.
- **Novos:**
  - 40 malhas em `Assets/PipaVerse/Cenario/LowPoly_Predios/Fios/`;
  - scripts `tools/ue/rs/o12l_*.cs` e `o12l_rs.sh`;
  - pasta `tools/agentes_2026-11-12/o12l/`, com `rede_o12l.py`, `varre.py`, `mapa.py`, `caixas.json`, mapas, logs e o save do Eduardo.

## O que sobra
- **Os 7 prédios continuam em cima do asfalto** (72, B58, 52, beira-mar, 93, 15 e 99). A rua aparece passando por baixo deles, e agora o trânsito não passa ali. O conserto de verdade é mover ou encolher esses prédios para dentro da quadra. Isso é uma mudança visual que precisa da aprovação do Eduardo, e não fiz.
  - Por isso saíram 19 faixas, e a avenida da beira-mar ficou só com a subida naquele trecho.
- **Pássaros dos bandos (NVBoids, `FaunaCidade`) atravessam prédios voando.** Não desviam de nada. É de outro sistema e não mexi.
- **O `tools/malha/rede_trafego.py` não sabe destes prédios.** Se gerar a rede de novo, rode o `rede_o12l.py` depois (instruções acima).
- **O script `o12g_div_postes_aplicar.cs` liga o ramal ao poste pelo número**, o que está errado. Não usar de novo. O `o12l_fios_postes.cs` liga pelo desenho.

---

# 15–16/11 (noite) — ordem do Eduardo: "nenhuma construção pode ficar na rua"

## Varredura "construção na rua" (cidade inteira)
`o12l_rua_varrer.cs` faz uma grade de 1 m sobre todo o asfalto (168.616 pontos com asfalto em cima; não conta quarteirão, lote ou
calçada por cima do asfalto). Em cada ponto procura um colisor de construção apoiado no asfalto. Entram prédios LP_, casas
CasaNova/Vila, muros, lojas, quiosques e mansões; postes, árvores, placas e carros ficam de fora.

**Antes: 10 construções na rua** (504 m²):

| Construção | m² na rua |
|---|---:|
| beira-mar | 152 |
| 72 | 85 |
| B58 | 84 |
| 52 | 66 |
| 93 | 50 |
| 15 | 24 |
| sanzio | 17 (a mais) |
| 99 | 15 |
| T8_Recepcao | 9 |
| Q21_050 | 2 (a mais) |

Nenhuma casa da Vila, CasaNova, muro ou loja está na rua.

## Como foi consertado (mesmo jeito da divisa do O12G)
**Para onde mover.** `o12l_raster.cs` faz o mapa do chão em volta de cada prédio (grade de 0,25 m). Cada célula é asfalto, calçada
pública, lote, outra construção ou objeto pequeno. Com esse mapa, `mover.py` acha o menor deslocamento que deixa:
- o corpo (colisor) só em lote, sem calçada pública e sem outra construção;
- a caixa visível fora do asfalto, com 0,3 m de folga.

**Deslocamentos** (`o12l_predios_mover.cs`). A raiz anda inteira, com LOD0, LOD1 e colisor juntos:

| Prédio | Deslocamento |
|---|---|
| 72 | z +10 m |
| B58 | x +10 m |
| 52 | x −8,5 m |
| 15 | z −5,25 m |
| 99 | x +5,25 m |
| beira-mar | x −17,25 m, para o gramado a oeste; o canteiro e a avenida inteira ficaram livres |
| sanzio | (−1; +3,5) m |
| Q21_050 | (+2,5; +1,25) m |

**93_mega: não cabia em lugar nenhum, então foi encolhido no Blender.**
- Feito ao vivo pelo MCP, com o gerador do O12G e os mesmos tipo J, cor e semente.
- Largura de 29,1 m para 16,43 m; tri de 1.696 para 984.
- A fachada oeste continua em x 402,6, a 0,2 m da escada do Terraco_07. O centro passou para x 410,815.
- Exportado com `exportar_o12g.py`, reimportado e refeito como no `o12g_div_predios_semimport.cs` (LOD0, LOD1, colisor do _COL, LODGroup).
  As 7 malhas velhas do 93 saíram do cache dos setores.
- O `.blend` de aprovação foi salvo com uma cópia `ANTES_O12L_LP_93…` ao lado, e o Blender foi fechado.
- Foto do Blender: `o12l_93_blender_antes_depois.png`.

**Dentro dos prédios movidos.**
- Arvore_289 apagada, porque ficou dentro do 52.
- Poste_046 (iluminação) foi para a calçada, a 1,8 m.
- No beira-mar só fica o próprio gramado em declive, até ~1,3 m.

**Postes e fios de volta.**
- Os 5 postes que eu tinha mudado (0005, 0006, 0500, 0501 e 0542) voltaram ao lugar original.
- As 36 malhas voltaram à original do .glb, e os .asset deles foram apagados.
- O `Ramal_RE_0419` (248) fica encurtado, porque o 248 não se mexeu.
- O `Ramal_RE_0416` agora termina no LP_Predio_Q10_103, a 11,9 m do poste 0576: o 93 encolheu e a fachada saiu de perto.
- Conferência: **0 fios dentro de prédio ou casa**.
- Pontas de ramal sem construção a 0,7 m: 190 antes e **190 depois**, nenhuma nova. Essas 190 já existiam: ramais que terminam em casas
  sem colisor.

**NavMesh do Centro** refeito (`o12g_nav_Centro2.cs`, 951 fontes). Atenção: esse script copia o NavMesh atual por cima da cópia
`o12g_antes/2026-11-13_divisas/NavMeshBairros/Centro.asset`. A minha cópia de antes está em `o12l_antes/2026-11-16_predios/`.

**Depois: 1 construção na rua, 9 m².** É a `T8_Recepcao`: o volume de entrada da torre T8, que avança 8 m sobre a calçada e entra
~0,9 m no asfalto, com a porta de vidro em z 363,6. Faz parte do modelo `SM_Torre_T8`, aprovado. A LEI "torres ficam como estão"
proíbe mexer nas torres, então não mexi. **Precisa da palavra do Eduardo** (recuar a entrada da T8 ~1 m ou deixar como está).

## Trânsito
- A rede voltou à original: **620 faixas e 1.372 conversões**, o `rede_trafego.json` igual ao de antes (md5 b5b4ef6d…).
- O `rede_o12l.py` contra os prédios na posição nova: **0 trechos dentro de prédio ou casa**, também com 0,3 m de folga.
- A rede é 1 bloco só, com 0 faixas sem saída.

## Cena
- **Cópias de antes:** `tools/agentes_2026-11-12/o12l_antes/2026-11-16_predios/`, com a cena (md5 83886191, gravada pelo O12J), o
  rede_trafego, os .glb do 93 e o NavMesh do Centro.
- **Gravada às 23:32:** md5 0d63c7a3…; `compilar.py` errors 0.

## Achados na prova, consertados
1. **Beira-mar no morro.** O gramado a oeste sobe até 2,9 m dentro da pegada, e a varredura acusava o chão dentro do prédio.
   - `o12l_grama_aplainar.cs` aplainou só a pegada (x −236,5…−216, z 220…248) em y −0,08, na malha visível
     (`Chao_grama_cidade_subestacao.asset`, 32 vértices) e na de colisão do O12A (30 vértices).
   - O morro ficou atrás como barranco cortado, e o prédio desceu para y −0,10.
   - Os 1.738 pedaços do gramado foram apagados do cache dos setores (`Gerado/PisosCelula`), para a geração refazer.
   - Fotos: `o12l_beira_DEPOIS_fundo_barranco.png` e `o12l_beira_DEPOIS_frente.png`.
2. **Carro estacionado dentro de prédio.** O `carro_Centro_1` (picape) entrava 0,38 m no LP_Predio_Q25_101.
   - **Causa:** o `VagasEstacionados` escolheu a vaga antes de o prédio da célula chegar com a cena de setor (log:
     `(272,1; 485,8) → (242,1; 484,2)`).
   - **Conserto** em `Scripts/Mundo/EstacionadosPerto.cs` (cópia em `o12l_antes/2026-11-16_predios/`): perto do jogador, com nenhuma
     carga de setor em andamento, cada lugar é conferido de 2 em 2 s. Se a caixa do carro (+10 cm) encosta em algo sólido do cenário,
     o lugar volta a procurar vaga.
   - Resultado no Play final: `carro_Centro_1 … foi para a vaga: (242,1; 484,2) → (239,1; 474,5)`.
3. **Morador parado dentro do sanzio.** Era um ponto de calçada fixo (`Resources/povoar_pontos_calcada.json`).
   - Os 16 pontos (de 2.400) que caíam dentro de prédio ou casa, ou a menos de 0,6 m de um, foram empurrados para fora pela face mais
     perto. Cópia de antes em `o12l_antes/2026-11-16_predios/`.

## Setores
- A geração das 23:50 foi refeita às **01:12** depois do gramado (fonte md5 **51ed6f3c…**), com 1.085 cenas.
- O `regerar_pendente.txt` foi apagado.

## Prova final no Play (01:13–01:30; save de teste + sem_gravar)
- O log diz `[Cidade] Play pelo núcleo gerado … (gerados 16/11/2026 01:12)` e `[Trafego] 200 veículos circulando em 620 faixas e 1372 conversões`.
- **Construção na rua:** de 10 para **1**, a T8_Recepcao (LEI das torres, ver acima). Varredura na fonte, grade de 1 m sobre 168.616 pontos de asfalto.
- **Carros dentro de prédio ou casa: 0.** Foram 28 medições em ~25 min, com 5.531 leituras de carro.
- **"Nada dentro"** (duas voltas de 14 paradas, 28/28 com os setores prontos, 82/82 prédios):
  - **0 colisores, 0 carros, 0 moradores, 0 fios.**
  - O único item é o pedaço de gramado `Chao_grama_cidade_c_-5_4`. É falso positivo do critério "centro da caixa do renderer dentro do
    prédio": o pedaço tem 52 × 52 m e o centro dele (−226; 226) cai dentro da pegada. O colisor do chão não aparece mais dentro, e a foto
    mostra o chão plano.
- **Achado de outro sistema, que aparece às vezes:** o cachorro `Cao_chihuahua_1` (AnimaisCidade) entrou 0,48 m no LP_Predio_Q20_113 nos
  Plays anteriores, e no final não. Esse prédio não foi mexido.
- **Fotos antes/depois em zoom de cada prédio**, vistas de cima, na mesma câmera: `o12l_rua_ANTES_<prédio>.png` e
  `o12l_rua_DEPOIS_<prédio>.png`, com a folha `o12l_rua_ANTES_DEPOIS_folha.png`.
- **No fim:**
  - Play parado;
  - save do Eduardo devolvido e conferido com `cmp` (5e2f9d40);
  - trava solta às 01:31;
  - nenhum .cs gravado em Assets durante o Play;
  - ProjectSettings sem mudança minha.

## Sobra
- **T8_Recepcao:** a entrada da torre T8 fica ~0,9 m no asfalto. Precisa da decisão do Eduardo, por causa da LEI das torres.
- **O cachorro AnimaisCidade às vezes entra na quina de prédio.** É de outro sistema.
- **As 190 pontas de ramal sem construção a 0,7 m já existiam antes** (casas sem colisor). Nenhuma nova.

---

# 16/11 (madrugada) — T8_Recepcao fora da rua (ordem do Eduardo: "só faz")
- **Recuo:** `o12l_t8_recuar.cs` recuou só a frente do volume de entrada da T8. Foram 5.207 dos 9.116 vértices, da faixa z < 364,6;
  entre 364,33 e 365,67 não há nenhum vértice. Eles andaram **+1,10 m**: a frente foi de z 363,23 para **364,33**, ou seja, a borda do
  asfalto (364,03) mais 0,3 m de folga.
  - A torre não se mexeu.
  - A malha nova está em `Cenario/LowPoly_Predios/T8/T8_Recepcao_recuada_o12l.asset`, no MeshFilter e no MeshCollider. A do FBX ficou
    intacta.
  - As 2 portas de vidro (T8_Porta_Vidro_0/1) andaram junto.
- NavMesh do Centro refeito. Os pontos de calçada não precisaram mudar, porque a pegada nova fica dentro da antiga.
- Cena gravada às 02:00 (md5 **175ea27a**), `compilar.py` errors 0. Setores gerados de novo às **02:08** (1.085 cenas).
  O `regerar_pendente.txt` foi apagado.
- **Prova no Play (02:09–02:18):**
  - log `[Cidade] Play pelo núcleo gerado … gerados 16/11/2026 02:08` e `[Trafego] 200 veículos circulando em 620 faixas e 1372 conversões`;
  - **construção na rua: 0** (na fonte, grade de 1 m sobre 168.616 pontos);
  - **carros dentro de prédio ou casa: 0** (15 medições, 2.933 leituras);
  - "nada dentro": 82/82 prédios, 15/15 paradas prontas. Sobraram o falso positivo do gramado do beira-mar (já explicado) e **um pastor
    alemão do AnimaisCidade parado dentro do 93**.
- **Cão:** fora do NavMesh, o cão ficava parado onde nasceu, às vezes dentro de prédio (o pastor no 93, o chihuahua no Q20_113).
  - Conserto em `Scripts/Animais/AnimaisCidade.cs` (cópia em `o12l_antes/2026-11-16_T8/`): fora do NavMesh, vai para o ponto de NavMesh
    mais perto, até 3 m. Se não houver, some depois de 3 tentativas.
  - Compilou (dll 02:31, sem erro). **Ainda não foi provado no Play:** a sessão parou por falta de memória do sistema, antes do Play.
- **Fotos:** `o12l_T8_ANTES_rua.png`, `o12l_T8_ANTES_cima.png`, `o12l_T8_DEPOIS_rua.png` e `o12l_T8_DEPOIS_cima.png`.
- No fim: save do Eduardo devolvido e conferido com `cmp` (5e2f9d40), Play parado, trava solta às 02:32.

## 16/11 (02:40–04:19) — cães e pássaros (Unity reiniciado pelo coordenador às 02:37)
- **Causa real dos cães:** o NavMesh do Centro passava por DENTRO das caixas dos prédios LP_. Com o NavMesh carregado, havia NavMesh dentro
  do 93, do Q20_113 e do sanzio, mesmo com as caixas entre as fontes.
  - `tools/ue/rs/o12l_nav_bairro.cs` (receita do O12G) agora marca prédios LP_ e casas CasaNova_ como **não andáveis** (NavMeshBuildMarkup,
    área 1), num total de 1.430 marcados.
  - NavMesh do Centro refeito. Conferência: **0 dos 82 prédios** têm NavMesh por dentro (18.200 pontos testados).
  - A cópia de antes está em `o12l_antes/2026-11-16_nav/`. O `AnimaisCidade.cs` também ganhou a volta ao NavMesh (fora dele, vai para o
    ponto mais perto até 3 m ou some).
- **Pássaros e borboletas** (`o12l_bandos.cs`):
  - Passaros_mata_9 subiu para y 43,5 (passava pelo beira-mar) e Passaros_bairro_3 para y 55.
  - Borboletas_9 andou 4 m e Borboletas_11 3 m, para longe dos prédios.
  - Depois: nenhum bando cruza prédio LP_.
  - Cena gravada (md5 3e62480b), cópia de antes em `o12l_antes/2026-11-16_bandos/`. Setores gerados às **04:00**.
- **Prova no Play (log "gerados 16/11/2026 04:00"):** duas voltas, 28 de 28 paradas prontas, 82 de 82 prédios.
  - **0 cães, 0 pássaros, 0 moradores, 0 colisores e 0 carros dentro.**
  - Carros: 28 medições, 5.526 leituras, 0 dentro.
  - Item restante da varredura: o pedaço de gramado de 52 × 52 m cujo centro cai no beira-mar (falso positivo, chão plano).
  - Fotos: `o12l_caes_93_cima.png` e `o12l_caes_Q20_113_cima.png`.
  - Save do Eduardo conferido com `cmp` (5e2f9d40), trava solta às 04:19.
- **Achado para outro agente:** os NavMesh dos outros bairros (Praça, Vila, PraçaVento, Arena, Parque, LajeNova) também devem passar por
  dentro das casas CasaNova_. A conta saiu misturada porque os NavMeshSurface da cena ficam sempre carregados. Refazer com
  `o12l_nav_bairro.cs <bairro>`, menos Vila e PraçaVento, que são NavMeshSurface da cena.

## 16/11 (04:30–07:29) — NavMesh de todos os bairros: casas e prédios não andáveis por dentro
- **Script `tools/ue/rs/o12l_nav2.cs <bairro>`:**
  - prédios LP_: markup área 1;
  - cada casa (CasaNova_* e as casas de Bairro_Vila/Vila_Casas): uma **caixa maciça não andável** no volume da casa, 0,6 m para dentro de
    cada lado.
- Serve para Centro, Praça, Parque, Arena e LajeNova (Resources/NavMeshBairros), e para os dois NavMeshSurface da cena: `Navegacao` (Vila) e
  `Navegacao_PracaVento`. Cópias de antes em `o12l_antes/2026-11-16_nav*/`.
- **Duas tentativas que não serviram:**
  - **v1:** marcar os colisores da casa deixava a chegada da porta numa ilha, e os moradores desistiam a 1,5 m da porta.
  - **ModifierBox:** não pegava nos bairros grandes.
- **Medição bairro por bairro** (`o12l_nav_medir.cs`, tira todo NavMesh e carrega só o do bairro), em construções com NavMesh por dentro:

| Bairro | Antes | Depois |
|---|---:|---:|
| Praça | 174 | **0** |
| LajeNova | 52 | **0** |
| Vila | 635 | **0** |
| PraçaVento | 185 | **0** |
| Parque | 1 | **0** |
| Centro | 0 | 0 |
| Arena | 0 | 0 |

- A cena foi gravada (md5 3e62480b; os NavMeshData mantêm o mesmo GUID). Setores gerados às **07:11**. O Unity foi reiniciado antes do Play
  por memória (10,5 GB).
- **Prova no Play** (log "gerados 16/11/2026 07:11"):
  - **Portas das casas da Vila:** 188 de 278 aceitas (eram 179 no O12K). 188 de 188 com caminho completo no NavMesh.
  - **Moradores entrando, pelo vigia:** o 32 entrou na 0217 (escondido, 107 s) e depois na 0216.
  - **Cães:** 38, e 29–36 andando em cada medida; **0 dentro de casa ou prédio** em 5 pontos (Praça, Vila, LajeNova, Parque, PraçaVento).
  - **"Nada dentro":** 82/82 prédios, 0. Só aparece o pedaço de gramado de 52 m do beira-mar (falso positivo, chão plano).
  - Save do Eduardo conferido com `cmp` (5e2f9d40), trava solta às 07:29.

## 16/11 07:45 — os 24 "Morador" parados não são regressão
- São moradores de ambiente (`Morador.cs`, `Moradores/Morador da cidade N`) com **atividade parada**: varrer, beber, telefone, sentado.
  - Só esses ganham CapsuleCollider (`Parado`); os andarilhos usam CharacterController. A varredura `o12l_bichos.cs` contava só os
    CapsuleCollider, ou seja, só os parados.
  - Eles **não usam NavMesh**: não têm NavMeshAgent nem agenda; andam por rota própria. O NavMesh novo não os afeta.
- **No Play** (`o12l_moradores2.cs`): 185 moradores de ambiente, sendo 61 parados por atividade e 124 andarilhos, dos quais
  **112–113 andaram** em 25 s. Moradores com agenda andando: 4 de 6, e depois 15 de 24.
- Nada mudou na cena (md5 3e62480b) e os setores continuam em dia (07:11). Save conferido com `cmp`, trava solta.
