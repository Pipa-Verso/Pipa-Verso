# Natureza, lago e bordas de Reelo City

> Cérebro do mapa de Reelo City · arquivo 08. Descreve o que EXISTE HOJE na cena do Unity (`ReeloCity.unity`, extraída em 03/12/2026).
> Coordenadas do Unity: x = leste, z = norte, em metros. O jogador nasce em (4, 56,5), na Vila.

## Resumo

Reelo City é uma cidade plana de grama (`Chao_grama_cidade`) cercada por **morro com mata tropical densa** do lado de fora da Avenida Perimetral.
Ao **sul da Vila**, depois do anel da Vila (z = −124), fica o **Lago da cidade**: um lago natural de ~185 × 120 m, até ~4 m de fundo, com praia
em rampa, pedras na margem, peixes, plantas aquáticas e um **riacho** que desce do morro sul e entra nele. É o único lugar da cidade para **nadar
e mergulhar até o fundo** (missões de pegar coisas no lago). A natureza é viva: bandos de pássaros sobre as matas e os bairros, borboletas nas
matas e no bosque do Parque, cães, gatos e galinhas pelas ruas, e capivara, quati, tatu e gambá na mata (de noite alguns entram na cidade).
O céu tem ciclo de dia e noite de 1 hora real.

## Como chegar

- **Lago**: saindo da Vila pelo sul (atrás do Mirante, patamar de 13 m) ou pela **Avenida do Carretel** (`Av_Anel_Vila`, z = −124). A água começa em z ≈ −137. No GPS: "Lago da cidade", ponto (−95, −236).
- **Riacho**: ao sul do lago, subindo o morro de (−116, −290) até (−150, −478).
- **Mata/morro da borda**: atravessar a Avenida Perimetral em qualquer ponto (x −205 a 999, z −130 a 559); a mata começa 17 m depois da pista.
- Vizinhos: o lago encosta nas quadras ao sudoeste/sul da Vila; a mata envolve todos os bairros pelo lado de fora.

---

## 1. Chão da cidade — `Chao_grama_cidade`

- **Objeto**: `ReeloCityBairros/Chao_grama_cidade` (malha única de grama; MeshCollider).
- **Como é**: chão ÚNICO e plano de grama para todos os bairros (pedido do Eduardo em 05/10: um só chão de grama, sem os chãos antigos de cada bairro). Fica a −0,02 m; afunda a −0,9 m só sob o piso baixo da Laje Nova. Em 07/10 foi rebaixado (−0,08 m na faixa da cidade, talude de 0,35 fora) porque o morro cobria a Perimetral leste/sul (`terreno_rebaixar.cs`, malha `Chao_grama_cidade_rebaixado.asset`). Em 19/10 foi aplainado sob a subestação (`Chao_grama_cidade_subestacao.asset`).
- **Material**: o mesmo `Terreno_mistura` do lago (shader `PipaVerse/TerrenoMistura`: grama, terra, areia e cascalho misturados por cor de vértice), então perto do lago e do riacho a grama vira terra/barranco, areia úmida e cascalho em manchas irregulares.
- **Para que serve**: chão de tudo que não é rua/calçada/bairro; colisão = a própria malha do visual (lei do Eduardo de 02/12: colisão do chão é a malha visível, nunca simplificada).
- **Fonte**: memórias `pipa-verse-reelo-city-unida.md`, `pipa-verse-malha-viaria.md`, `pipa-verse-rede-eletrica.md`; `tools/lago/lago_v3.py`.

## 2. O Lago da cidade

| Item | Objeto na cena | Descrição |
|---|---|---|
| Água | `ReeloCityBairros/Lago_agua` | Disco de água irregular (96 lados, contorno ondulado) com centro em (−112, −232), semi-eixos 92 × 58 m girados −8°, alargado 1,32× para a margem esconder a borda. Nível da água a **−0,42 m**. Shader `PipaVerse/AguaLago` (água densa, azul-esverdeada escura; clareada em 06/10 para ver os peixes; passe "AguaPorBaixo" com janela de Snell para quem olha de dentro d'água). Sem static batching (o `AguaMundo.cs` lê o nível da água por esta malha). |
| Leito | `ReeloCityBairros/Chao_lago` | Fundo do lago: raso na margem, ~4 m no meio (medido em Play: 3,85 m). Não tem quina — o fundo sobe em rampa até a praia (por isso o mergulho de cabeça "da borda" não dispara no lago; existe o mergulho a partir de dentro d'água). Lodo no leito. |
| Margem | `ReeloCityBairros/Chao_lago_margem` | Margem "polar lisa" (lago v2/v3, aprovado 05/10: "melhorou, pode manter assim"), com faixa de areia úmida, terra e cascalho (TerrenoMistura). |
| Pedras da margem | `ReeloCityBairros/Pedras_lago` | Rochas meio enterradas na margem e no campo em volta (gerador: 170 pedras de 6 formatos, 0,5–2,4 m; textura ambientCG **Rock030**). |
| Fundo do lago | `ReeloCityBairros/Fundo_lago` → `Pedras_fundo` (310: 220 `Pedra_fundo` + 90 `Seixos_fundo`) e `Plantas_fundo` (740: 650 `FitaDagua` + 90 `Elodea`) | Aprovado no Blender em 18/10 ("Aprovado") e integrado. Pedras submersas (material Pedra_submersa; as maiores que 0,2 m têm colisor), grupos de seixos, fitas-d'água e elódeas que balançam (shader `PlantaAquatica`, balanço pela cor do vértice). Espalhados de x −186 a −19, z −323 a −175, de 0,8 a 4,4 m abaixo do zero. |
| Peixes | `FaunaCidade/Peixes/Peixes_0…5` | 6 cardumes (~80 peixes, 17–28 cm), centro 1,75 m abaixo d'água, só onde o fundo tem ≥ 2,9 m; nenhum peixe sai da água. Posições: (−107, −223), (−121, −244), (−88, −238), (−136, −236), (−105, −240), (−122, −230). |

**O que dá para fazer no lago (código do jogo)**:
- **Nadar** (`AguaMundo.cs` + `Jogador.cs`): entra nadando com a água acima de ~1,10 × a altura de referência; boiar e nadar crawl com a cabeça sempre fora d'água; na água rasa anda mais devagar.
- **Mergulhar até o fundo** (`Mergulho.cs`): clique esquerdo nadando afunda; nado submerso pela direção da câmera, pairar parado, Espaço sobe; fôlego de 30 s com barrinha. Mergulho em pé a partir de dentro d'água (água na cintura).
- **Embaixo d'água** (`EmbaixoDagua.cs`): cáusticas, absorção de cor, neblina, linha d'água, gotas na lente ao sair, bolhas, som abafado.
- A bike para na beira da água funda (0,25 m).
- Pontos do GPS: "Lago da cidade" (−95, −236). Há outro lago, o **Lago do Parque** (876, 276), dentro do Parque Solto (ver o arquivo do Parque Solto).
- **Fonte**: `tools/uniao/lago_floresta.py` (LAGO_C, LAGO_R, AGUA_Z), `tools/lago/lago_v3.py`, `tools/lago/fundo_lago.py`; memórias `pipa-verse-reelo-unity-integracao.md`, `pipa-verse-embaixo-dagua.md`, `pipa-verse-natacao.md`, `pipa-verse-fauna.md`.

## 3. O Riacho

- **Objetos**: `ReeloCityBairros/Riacho_agua` (água) e `ReeloCityBairros/Chao_riacho` (leito e barrancos).
- **Por onde passa**: nasce no morro sul e desce sempre (nunca sobe) pelos pontos (−150, −478) → (−162, −430) → (−146, −385) → (−128, −345) → (−118, −312) → (−116, −290), entrando ~14 m dentro do lago pela margem sul.
- **Como é**: riacho sinuoso com meandros irregulares, escavado no próprio terreno (malha de 0,5 m costurada, corredor de 28 m), fundo e barrancos de largura variável, lâmina d'água de ~2,4 a 3,6 m de largura, pedras e seixos nas margens e no leito; na foz a água emenda no nível do lago. Material da água `AguaRiacho.mat`. Feito porque o Eduardo achou o córrego antigo "completamente não natural" (lago v3, 05/10).
- **Fonte**: `tools/lago/lago_v3.py`, `tools/uniao/lago_floresta.py`; memória `pipa-verse-reelo-unity-integracao.md`.

## 4. Floresta e morro da borda — `Floresta`

- **Objeto**: `ReeloCityBairros/Floresta` (componente `FlorestaReelo`; as árvores não são objetos da cena — são desenhadas por instância a partir de `Floresta/arvores.bytes`).
- **Quantas árvores**: 31.711 na integração de 05/10 (recuperadas do Reelo_City.blend). Em 07/10 a mata foi refeita como **floresta tropical** (`tools/ue/rs/floresta_tropical.cs`, pedido do Eduardo: "árvores invadindo a cidade, quer mata densa"): ~42 mil árvores (emergentes + dossel, modelos `LIB_Arvore_*`) e ~27 mil mudas de sub-bosque, **só fora da Perimetral (a partir de 17 m da pista)**. Em 19/10 saíram 619 árvores da faixa da linha de transmissão e da subestação; em 02/12 mais 28 que estavam dentro de prédio. **Hoje: 70.214 registros** em `arvores.bytes`. Palmeiras e arbustos da biblioteca foram tirados da mata (pareciam tábuas marrons).
- **Morro**: em volta da cidade tudo é morro com mata (até ~67 m de altura); a leste o terreno acaba em x ≈ 1.100. A mata ao fundo também aparece na foto do céu (`Ceu/ceu_referencia`); à noite o morro vira silhueta.
- **Desempenho**: colisores das árvores só perto do jogador (raio 150 m), árvores além de 320 m viram cartões (impostores).
- **Para que serve**: borda natural do mapa (o jogador não vê "fim de mundo"), casa dos bichos da mata e dos pássaros/borboletas; lugar de pipa perdida.
- **Fonte**: memórias `pipa-verse-reelo-unity-integracao.md`, `pipa-verse-malha-viaria.md`, `pipa-verse-desempenho-realismo.md`, `pipa-verse-rede-eletrica.md`; `tools/pedidos_2026-12-02/CHECKLIST_LOTE_02-12.md` (item 17).

## 5. Árvores e plantas dentro da cidade

- **`Arvores_canteiros`** (9 objetos, `Arvore_canteiro_0…8`): árvores dos canteiros da praça de entrada da Arena, entre (332, −75) e (410, −56), a 0,6–2,5 m de altura (sobre os canteiros). As árvores dos canteiros centrais das avenidas são as 355 posições `_arvores` da malha viária (ver arquivo 07).
- **`ModelosCenario`** (13 árvores do cenário original da Vila, cada uma com um filho `giro`):
  - 8 **palmeiras** enfileiradas na calçada norte da Rua da Vila, z = 73,2, em x = −76, −56, −36, −16, 32, 52 e 72, e mais uma no patamar de 13 m em (−24,5, −88,4) perto do Mirante;
  - 3 **árvores grandes**: (−8, −20) e (−43, −34) no patamar de 6 m (Pracinha da Vila), e (22,6, −91,3) no patamar de 13 m;
  - 2 **árvores médias**: (12,2, 22,7) e (−6, 28,5) no patamar de 3 m (perto da escadaria e do Digo).
- **`Plantas_Instanciadas`** (componente `PlantasInstanciadas`, 05/11): as plantas repetidas sem colisor da cidade desenhadas por instância — arbustos e vincas das praças (`PlantasPraca`) e as monsteras, estrelícias e dypsis das frentes de pedra das casas da Vila. Mesmas malhas e LOD de antes, só agrupadas para pesar menos. Dados em `Cenario/PlantasPraca/II_plantas_instancias.bytes`.
- Vasos de planta das calçadas da Vila (IKEA fejka/monstera/yucca/dypsis/strelitzia) fazem parte da Vila (ver o arquivo da Vila).
- **Fonte**: cena (`cena.json`); `tools/ue/rs/II_aplicar.cs`; memória `pipa-verse-mapa-novo.md`.

## 6. Fauna livre — `FaunaCidade` (bandos)

Criada por `tools/ue/rs/fauna_cidade.cs` com o pacote #NVJOB Simple Boids (shaders portados para URP). Tamanhos reais (pássaro 30–45 cm, borboleta pequena, peixe 17–28 cm).

- **Pássaros** (`FaunaCidade/Passaros`, 22 bandos, ~390 pássaros):
  - 16 bandos **sobre as matas**, a 18–35 m do chão (alguns mais altos, até ~87 m sobre o morro): `Passaros_mata_0…15`, por exemplo (−248, 224) e (−256, 412) a oeste, (318, −261), (436, −364) e (121, −341) ao sul, (959, 348) e (964, −201) a leste, (425, 632) e (871, 726) ao norte.
  - 6 bandos **sobre os bairros**, a 30–55 m: Vila (0, 0), Laje Nova (−10, 290), Arena (371, 49), Centro (340, 343), Praça do Vento (736, 151) e Parque Solto (736, 439).
- **Borboletas** (`FaunaCidade/Insetos`, 31 bandos, ~250): a ~1–3 m do chão nas matas até 220 m dos bairros e no bosque do Parque Solto (6 bandos em (592–694, 398–470)); outros em volta do lago (−112, −142), na mata sul da Vila (−20, −159), perto da Praça do Vento (736, −37), (779, −28), entre as quadras (93, 161), (6, 165), (−39, 449) etc.
- **Peixes**: 6 cardumes no lago (ver item 2).
- **Fonte**: cena; memória `pipa-verse-fauna.md`.

## 7. Animais

- **Cães** (kit Bublisher: chihuahua, corgi, vira-lata, pastor-alemão, pug; tamanho real): 18 do `AnimaisCidade.cs` (pontos nas calçadas, asfalto e grama, andam pelo NavMesh) + 20 do `PovoarCidade.cs` nos outros bairros. À noite `NoiteCidade.cs` põe **+22 cães**. Há também **cachorros com dono** passeando: na Arena (menino e moradora com o cachorro, perto do chafariz em (426, −12) e (433, −1)) e na Praça do Vento (menina (766, 23), moço (736, 30) e senhor (748, 14) com o cachorro) — pontos em `PovoarArena`. Cães também correm atrás do jogador na perseguição da pipa caída (`pipa-verse-quadrada-reu-perseguicao`).
- **Gatos** (modelo `Gato 1.glb`, 4 pelagens: laranjado, branco, preto, siamês; animados à mão — andar, parado, sentar, deitar, correr em galope): **10 de dia** (`GatosMundo.cs`, `Resources/Animais/gatos_pontos.json`):
  - Vila (patamar de 3 m): laranjado (34, −9), branco (46, 21), preto (22,4, 13,4), siamês (50, 1), laranjado (36, 7);
  - Laje Nova: laranjado (−136, 227) e siamês (56, 227) no chão, laranjado (16, 345) a 6,25 m, preto (−81,6, 417,9) a 12,25 m, branco (116, 409).
  - Fogem do jogador (a < 2,5 m levantam e correm). À noite **+18 gatos** pela cidade.
- **Galinhas** (modelo `galinha.glb`, 0,46 m; parada, bicar, andar): **12**, 2 por terreiro (`GalinhasMundo.cs`, `galinhas_pontos.json`): Vila (44, 27), (20, −9), (51,6, −5,4) nos quintais de terra/grama do patamar de 3 m; Laje Nova (0, 305) no nível baixo, (−8, 329) no nível médio (6,25 m) e (42,6, 372,4) no nível alto (12,25 m). Andam até 4,5 m do terreiro e fogem do jogador e de gente/cães.
- **Bichos da mata** (`FaunaMata.cs`, prefabs `Resources/Animais/Mata/`): **capivara** (anda, come, deita), **quati** (anda, fuça), **tatu** (anda, cava), **gambá** (anda, cheira) — fauna brasileira escolhida pelo Eduardo no lugar de raposa/lobo. De dia ~15 na mata; à noite ~53, dos quais ~23 entram na cidade. Fogem a menos de 4 m. Existe também o prefab `Onca.prefab` (onça-pintada; animações feitas no Blender — andar, parado, deitar, rolar), mas a memória do dia/noite diz que a onça "fica para depois" — sem confirmação nas fontes de que ela já apareça no jogo.
- **Fonte**: `Resources/Animais/*.json`; cena (`PovoarArena`); memórias `pipa-verse-animais.md`, `pipa-verse-gatos.md`, `pipa-verse-galinhas.md`, `pipa-verse-fauna-brasileira.md`, `pipa-verse-dia-noite.md`.

## 8. Céu, dia e noite (resumo)

- **Ciclo** (`Scripts/Mundo/CicloDiaNoite.cs`): 1 hora do jogo = 2,5 min reais; o dia inteiro dura ~1 hora real (30 min de dia + 30 de noite, com amanhecer e entardecer). Começa às 8h. O sol (objeto `Sol`) vira lua; mudam a cor e a exposição do céu, a luz ambiente, os reflexos e o pós-processamento (`PosProcessamento`). Relógio na tela.
- **Noite** (`NoiteCidade.cs`): carros caem de ~200 para ~24; moradores vão para casa (62 → 22 na rua); +22 cães, +18 gatos; bichos da mata entram na cidade. Postes acendem: as luminárias LED da rede elétrica (`LuzLED`) brilham e ~32 luzes reais acompanham a câmera.
- **Chuva**: plano aprovado em 18/10 (20 % dos dias, 5–12 min reais, pipa impermeável na loja, guarda-chuva); existem `Resources/Clima` (céu nublado, gota de chuva) e `ChuvaChao.cs` (molha o asfalto pelo nome do material). Sem confirmação nas fontes que li de que a chuva já esteja ligada no jogo hoje.
- **Fonte**: memórias `pipa-verse-dia-noite.md`, `pipa-verse-chuva.md`, `pipa-verse-ruas-texturas.md`.

## Fontes consultadas

- C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\d65b26cd-65d9-4517-8167-c597bfb7a556\scratchpad\mapa\cena.json e arvore.txt (cena atual: FaunaCidade, Fundo_lago, ModelosCenario, Arvores_canteiros, PovoarArena, objetos de chão e água)
- D:\Pipa Verse\Pipa-Verse\tools\uniao\lago_floresta.py (centro, tamanho e nível do lago, riacho, pedras, floresta)
- D:\Pipa Verse\Pipa-Verse\tools\lago\lago_v3.py (riacho natural, chão misturado)
- D:\Pipa Verse\Pipa-Verse\tools\ue\rs\II_aplicar.cs (Plantas_Instanciadas)
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Animais\gatos_pontos.json e galinhas_pontos.json; pasta Resources\Animais\Mata
- D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Mundo\reelo_city.json (pontos do GPS: lagos)
- D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-02\CHECKLIST_LOTE_02-12.md (item 17: floresta 70.214)
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-reelo-unity-integracao.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-reelo-city-unida.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-malha-viaria.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-embaixo-dagua.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-natacao.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-fauna.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-fauna-brasileira.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-animais.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-gatos.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-galinhas.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-dia-noite.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-chuva.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-desempenho-realismo.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-rede-eletrica.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\pipa-verse-mapa-novo.md
- C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\feedback-chao-colisao-exata.md (lei citada no índice MEMORY.md)
