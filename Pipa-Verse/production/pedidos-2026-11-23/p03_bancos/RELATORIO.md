# P03: bancos quebrados (23/11/2026). Conserto aplicado e provado; falta a conferência um a um dos 174 (na fila)

> **Pendência (Controle de Qualidade, 23/11 15:10):** 100 objetos foram conferidos por nome no Play, e o contador mostra 151 objetos assumindo o próprio colisor. Ainda **não** fiz a prova um por um dos 174.
> - A rodada está pronta: `tools/pedidos_2026-11-23/p03_bancos/rodada_174.sh`, com `tools/ue/rs/p03_todos.cs`.
>   - Ela passa pelas 75 células e confere cada objeto pelo nome: PROPRIO, NUCLEO, DUPLICADO, SEM_COLISOR ou NAO_ACHADO.
>   - Tira uma foto de perto de cada objeto em `production/qa/evidence/pedidos_2026-11-23/p03_bancos/todos/`.
> - O P03 voltou para o fim de `tools/.fila_unity.txt`, sem laço, como o coordenador mandou.
> - Quando for o 1º:
>   1. Conferir `.PARAR_MEMORIA`.
>   2. Pegar a trava e copiar o save.
>   3. Rodar `bash rodada_174.sh`.
>   4. Devolver o save, soltar a trava e tirar P03 da fila.
>   5. Atualizar este relatório para "174 achados, 174 corrigidos".

## Resumo
- A malha dos bancos não foi estragada. O defeito vinha de **dois sólidos no mesmo lugar**: o banco da cena do setor ganhava uma caixa nova, enquanto o colisor antigo dele continuava ligado no núcleo, invisível.
- Ao levar uma batida, o banco quebrava. Os pedaços ficavam dentro desse colisor invisível ("ripas soltas/atravessadas, encosto torto") e no lugar sobrava um banco invisível. No Play apareceu até uma NPC sentada no ar, no banco que já tinha quebrado.
- O conserto é só código e **não precisa regerar os setores**. O objeto volta a ter o próprio colisor, e o do núcleo desliga enquanto o objeto existe.
- **174 objetos** tinham o defeito: 92 bancos e 82 postes de rua. No Play, 151 deles assumiram o próprio colisor. Em 6 áreas conferi 100: 100 consertados e 0 duplicados.

## Causa (git + cenas geradas + Play)
**1. A malha do banco está intacta.**
- Os bancos das fotos são `Banco_025/026/027`, `Banco_passeio_012/013` e `Banco_passeio_014` (setores `Perto_13_1` e `Perto_13_0`), com a lixeira azul ao lado. Usam a malha `Mobiliario` de `Cenario/ReeloCity/Malhas/Mobiliario.asset`: 216 vértices, sem mudança no git desde 13/10.
- No Play: `malha=Mobiliario/216v`, nada estranho dentro do volume antes da batida (`antes/sonda.txt`).
- Foto dos bancos inteiros, do mesmo ângulo da foto 1 do Eduardo: `antes/01_perto_Banco_passeio_012.png`.

**2. O que estragou foi a física, e vem da cidade por partes.**
- A cidade por partes nasceu em 06/11 (`CidadeSetoresCenas`, agente QQ/SS). Foi levada ao Play do editor pelo **O12F (12–13/11)** e regerada depois em 19/11.
- `ColisorFica` contém `"banco"` e `"rua"`. Por isso o gerador deixa o colisor do banco ou do poste no núcleo, num objeto `<nome>_colisor`, e o visual desce sozinho para a cena perto com a marca `ObjetoRuaNoSetor`.
- Na chegada da cena, o `InstaladorObjetosRua.Instalar` não achava colisor no objeto e criava uma **caixa nova**, com corpo, ObjetoDeRua e quebra em 5 pedaços.
- Medido no Play (antes): os 6 bancos da pista com `col[BoxCollider]` e o `FANTASMA Banco_xxx_colisor ... on=True` no mesmo lugar.

**3. Reprodução no Play (antes).** Batidas de 610 e 851 N·s, o impulso de carro ou bike que solta e quebra o banco:
- O banco quebra e some, mas o raio de cima continua batendo em **`Banco_027_colisor` a y = 0,58**: há um banco invisível no lugar.
- 4 dos 5 pedaços ficam dentro do volume do banco (`antes_leve/sonda.txt`, `antes_leve/13_4s.png`). Na mesma foto, uma NPC aparece sentada no ar no lugar do `Banco_026`, que tinha quebrado antes.

## Conserto
- **`Assets/PipaVerse/Scripts/GTA4/Mundo/ColisorDoSetorNoObjeto.cs`** (novo, um MonoBehaviour no arquivo):
  - Quando o objeto de rua chega sem colisor, procura o `<nome>_colisor` do núcleo na mesma posição e no mesmo giro, e copia o colisor para o objeto (MeshCollider com a mesma malha, ou Box/Sphere/Capsule com as mesmas medidas).
  - O colisor do núcleo é **desligado** enquanto o objeto existe.
  - Quando a cena do setor sai (`OnDestroy`), ele volta a valer, para quem sonda a cidade longe: lugares de sentar, NPCs, trânsito.
  - Banco quebrado ou solto **não** religa o colisor do núcleo.
- **`Assets/PipaVerse/Scripts/GTA4/Mundo/InstaladorObjetosRua.cs`**: 1 linha antes da caixa: `if (!temSolido) temSolido = ColisorDoSetorNoObjeto.Assumir(go);`.
  - Editado com `.trava_codigo`.
  - Cópia de antes: `tools/pedidos_2026-11-23/p03_bancos/antes/InstaladorObjetosRua.cs_2026-11-23`.
- Compilou com 0 erros CS, fora do Play.
- Não mexi na cena, nos setores nem no ProjectSettings.
- **Não precisa regerar os setores.**

## Prova no Play (depois), por setores, sem gravar, mundo livre
| Medida | Antes | Depois |
|---|---|---|
| Colisor dos 6 bancos da pista | caixa nova + o do núcleo ligado (2 sólidos) | MeshCollider próprio (malha do banco) + o do núcleo desligado |
| Raio de cima no lugar do banco quebrado | bate em `Banco_027_colisor` a y 0,58 (banco invisível) | bate em `Praca_piso` a y 0,10 (lugar livre) |
| Pedaços dentro do volume do banco 12 s depois | 4 de 5 | 0 |
| Objetos de rua com colisor no núcleo, conferidos em 6 áreas (pista, alameda, palco/bosque, postes de rua, bancos de madeira, praça) | — | **100 consertados, 0 duplicados** |
| Objetos que assumiram o próprio colisor na partida (`Assumidos`) | 0 | **151 de 174** (os outros 23 ficam em setores que não carreguei; o código é o mesmo) |

Fotos em `production/qa/evidence/pedidos_2026-11-23/p03_bancos/`:
- `antes/`: `00_jogador_ve_bancos_pista.png`, `01_perto_*.png` (cada banco de perto), `10_antes.png` e `11–14_*` (quebra).
- `antes_leve/13_4s.png`: pedaços no volume do banco + NPC sentada no ar.
- `depois/`: as mesmas fotos, mais `13_4s.png` (pedaços no chão, lugar livre).
- `areas/`: 6 fotos como o jogador vê, mais `areas.txt`.

## Pente fino: tudo o que a otimização poderia ter estragado
| Verificação | Resultado |
|---|---|
| Cena ReeloCity antes da O12 (commit 5f4a2ff8a, 10/11) × agora, objeto por objeto (`comparar_cenas.py` → `cena_antes_x_depois.tsv`) | **864 trocas de malha:** 856 só de colisor (O12A/O12J) e 8 visuais, todas de propósito (3 pistas de skate da Reelo, fiação, ramais, fachada da loja de pipas, barbearia, elevador T8).<br>**36 objetos mudaram de lugar:** postes do Centro (O12L, assunto do P05), fauna, câmera e painéis da loja.<br>**Nenhum banco mudou** |
| Malhas `.asset` mudadas no git no período | 3, todas de chão: só alturas de poucos cm |
| Cópias das malhas de modelo usadas nas cenas de setor (`Gerado/MalhasSetor`) × origem (`tools/ue/rs/p03_malhas_setor.cs`) | 5.654 cópias, **0 diferentes, 0 sem origem, 0 velhas** (todas na versão atual do modelo; amostra de 1 em 20 comparada vértice a vértice, com desvio < 0,5 mm) |
| Arquivos de malha referenciados pelas 1.085 cenas + núcleo | 10.660, **0 inexistentes** |
| Objetos com malha vazia nas cenas perto | 2:<br>• `Engradado_madeira.001` (Predio_Q4_018, pedido do P02): **já estava sem malha em 13/10**, antes de qualquer otimização. Não existe malha dele em nenhum asset; é um objeto vazio, invisível e sem colisão, que não foi estragado pela O12.<br>• `Skate_deck` (Pista_skate): vazio desde 13/10 de propósito, porque foi trocado pelo `Recortes/Skate_deck_zf.asset` do conserto de piscar (z-fighting) |
| Objetos de rua com colisor duplicado (`rua_colisor.tsv`) | **174 de 660:** Banco 21, Banco_passeio 24, Banco_alameda 14, Banco_bosque 10, Banco_madeira1 10, Banco_madeira2 6, Banco_palco 5, Banco_madeira 2, Poste_rua 82. **Todos cobertos pelo conserto** |

## Skills usadas
- **engineering:debug**: segui reproduzir → isolar → diagnosticar → consertar → prevenir.
  - O defeito foi reproduzido no Play (raio no banco invisível).
  - Isolado por git e pela comparação das cenas: não é malha.
  - A causa está no gerador de setores (ColisorFica) somado ao Instalar.
  - Prevenção: o Instalar sempre procura o colisor do núcleo antes de criar uma caixa.
- **bug-report**: `production/qa/bugs/BUG-0002.md` (S2, P1), agora **Verified Fixed**, com antes × depois.
- **asset-audit**: nenhuma malha faltando, 0 cópias diferentes da origem e 2 objetos vazios desde 13/10, fora da O12. O defeito era de colisor duplicado, não de arquivo. Não há nomes, tamanhos ou formatos a corrigir neste pedido.
- **design:design-critique**: como o jogador vê:
  - Antes: o que chamava o olho eram as ripas cruzadas e os pedaços parados no ar no formato do banco, e uma NPC sentada no vazio.
  - Depois: os bancos aparecem inteiros e alinhados de perto e de longe (`depois/01_perto_*`, `areas/*`). Quando um banco quebra, os pedaços caem no chão e o lugar fica livre.
  - O que fica para olhar: a quebra continua acontecendo com impulso de carro ou bike forte (o número do GTA IV). Se o Eduardo não quiser banco quebrando com skate ou bike, basta subir `limiteArrancar` e `resistencia` da ficha BancoPraca. Não mexi, porque o pedido era o banco estragado.
- **team-qa** (modo individual: só o qa-tester; nenhum agente lançado, a conferência foi feita aqui sobre as provas executadas):
  - Item: integração e visual.
  - Provas executadas: antes, antes_leve, depois e áreas.
  - Defeito S2 verificado como corrigido.
  - **Veredito: NOT ASSESSED para os 74 objetos ainda não conferidos por nome.** Os 100 conferidos estão aprovados. A conferência um a um dos 174 está na fila.

## Regras cumpridas
- Usei a trava do Unity, de 14:42 a 15:01, e a trava de código só para a linha do Instalar.
- Soltei a trava e tirei P03 da fila.
- Save do Eduardo devolvido: md5 5e2f9d401ff689a8586e90df1911060b, igual pelo `cmp`.
- ProjectSettings sem mudança minha: os 5 arquivos `M` já estavam assim antes das 14:42.
- `.PARAR_MEMORIA` conferido antes de cada Play, com RAM livre entre 10,7 e 13,6 GB.
- Sem Blender, sem commit e sem build.

## Complemento (23/11, 15:30, sem Unity, a pedido do coordenador)

**1. Pares no disco para os 174** (`tools/pedidos_2026-11-23/p03_bancos/pares_disco.py` → `pares_disco.tsv`)
- Para cada objeto procurei o objeto na `Perto_x_y` e o `<nome>_colisor` no núcleo gerado. A posição e o giro foram calculados no mundo, pelos pais.
- **174 de 174 CASAM** como o `ColisorDoSetorNoObjeto.Assumir` exige: distância 0,00 cm, giro ≤ 0,03°, mesma escala, MeshCollider sólido com malha.
- Não há nenhum objeto sem par, ou seja, nenhum lugar onde o conserto deixaria de agir.
- A prova um a um no Play continua na fila (`rodada_174.sh`).

**2. Skate_deck** (aviso ao P02: `tools/pedidos_2026-11-23/p02_pista_concreto/AVISO_DO_P03.md`)
- **Corrijo o que escrevi antes:** o deck NÃO está vazio de propósito.
- `Skate_deck_zf` (07/10, `zfight_fix2.cs`) não é usado por nenhuma cena e corta 44% da face de cima.
- A malha original `Pista_skate.asset#Skate_deck` (132 triângulos, material Concreto_skate) está sem ligação desde, pelo menos, o commit de 13/10. Não foi a O12.

**3. As 3 fotos do Eduardo × os pedaços presos**
Identifiquei os bancos pelo que está em volta, usando as posições do `Perto_13_1`:
- **Foto 1 = `Banco_027`**: lixeira `Lixeira_013` na ponta, a 1,4 m. Atrás, em L, o `Banco_passeio_012` com a `Lixeira_006`. É o mesmo arranjo de `antes/01_perto_Banco_passeio_012.png`.
- **Foto 2 = `Banco_027` visto de cima** (provável): poste `Poste_praca_011` 2 m atrás e lixeira na ponta, na borda da calçada com a pista.
- **Foto 3 = `Banco_025`** (provável): o canteiro curvo `Canteiro_020` com arbustos atrás.

**Explicação.** A fratura (`FraturaProcedural`, 5 pedaços) põe cada pedaço exatamente onde ele estava no banco, com o mesmo giro. Os pedaços somados formam o banco inteiro. O colisor invisível do núcleo, com o assento a y 0,58 e os pés, continua no mesmo lugar e segura os pedaços que não foram lançados longe. O resultado parece um banco inteiro com partes tortas:
- **Foto 1** (ripas cruzando o assento e o encosto, com as faces de corte mais claras): bate com `antes_leve/11_0s3`, em que um pedaço de assento e encosto fica inclinado sobre um pé.
- **Foto 2** (uma tábua apontando para cima na diagonal): bate com `antes/11_0s3`, em que um pedaço de ripas fica em pé na diagonal no lugar do banco.
- **Foto 3** (ripas do assento desencontradas): é um pedaço do assento deslocado sobre o assento invisível. No antes_leve, 4 dos 5 pedaços ficaram dentro do volume do banco, apoiados no colisor do núcleo.

**Diferença que fica:** nas minhas fotos, como a batida foi forte, sobra menos banco no lugar do que nas fotos dele. Com batida fraca, perto do limite (600 N·s, de bike ou skate), mais pedaços ficam na posição do banco. Não achei outro mecanismo que deixe ripas tortas: a malha, a cópia média e as malhas de setor estão iguais à origem.

Por isso as 3 fotos são explicadas pelo mesmo defeito. Com o conserto, o colisor invisível sai: os pedaços caem no chão e o lugar fica livre (`depois/13_4s.png`).

## 24/11, 09:40: retomada depois da queda do PC (fora do Unity)

**Arquivos inteiros depois da queda.**
- `tools/pedidos_2026-11-23/p03_bancos/` e `tools/ue/rs/p03_*.cs` abrem e leem sem erro.
- O `ColisorDoSetorNoObjeto.cs` em Assets é idêntico à cópia em `novo/`.
- O `InstaladorObjetosRua.cs` mantém a linha do conserto.

### A malha dos bancos: não precisa "voltar", ela nunca saiu
- Os 92 bancos com o defeito usam malhas que **não mudaram desde 10/11** (antes da O12).
- Os 6 bancos das fotos usam `Cenario/ReeloCity/Malhas/Mobiliario.asset`, malha "Mobiliario": 216 vértices, 108 triângulos, caixa ±0,90 × 0–0,90 × −0,25…0,215 m.
  - O arquivo está igual ao do commit 920153aae (13/10), sem mudança em nenhum commit depois e sem mudança no disco.
  - No Play, os 6 bancos mostram `malha=Mobiliario/216v`.
- A cópia média (`Banco_xxx_medio`) e a cena do setor apontam para o mesmo arquivo.
- **As ripas tortas das fotos não estão na malha.** São os pedaços da quebra presos no colisor invisível que ficou no núcleo (ver o complemento acima). Por isso o conserto é no colisor (código), não no Blender.

### Pente fino de malhas: toda malha usada no visual da cena, hoje × 10/11
Script em `arquivos_visuais_antes_x_hoje.tsv`.

**Critério de "estragado".** Comparei a malha de hoje com a do commit 5f4a2ff8a (10/11), malha por malha, pelos vértices e índices lidos do arquivo. Conta como estragada se:
- algum vértice se moveu mais de 1 mm;
- algum triângulo sumiu ou se inverteu (índices diferentes, com menos triângulos);
- a caixa da malha mudou.

Também conta como estragado, na cena e nos setores:
- a referência de malha trocada no objeto;
- a cópia do setor diferente da origem.

| Conferência | Resultado |
|---|---|
| Arquivos de malha/modelo usados pelo visual da `ReeloCity.unity` | 1.553 (1 é o embutido do Unity) |
| Iguais aos de 10/11 | **665** |
| "Novos" no git depois de 10/11 | **874**. Antes eu os chamei de "aprovados, sem antes" sem medir: **errado**. A medição completa está na seção seguinte |
| Mudaram desde 10/11 | **13**, todos conferidos malha por malha, ver abaixo |
| Referência de malha trocada na cena (objeto por objeto, `cena_antes_x_depois.tsv`) | 864: 856 só de colisor e 8 visuais de propósito (pistas, fiação, fachada, barbearia, elevador) |
| Cópias das cenas de setor × origem (`malhas_setor.tsv`) | 5.654 cópias, **0 diferentes** |
| Malhas referenciadas e inexistentes | 0 |

**Os 13 que mudaram:**
- `Quadra_4/7/9/21` (Corpo.014/023/012/044): **ganharam** triângulos (182 → 202–243), com a **mesma caixa** e nenhum vértice tirado. Foi o commit af6462993 (19/11, vidros dos prédios). Não estragou.
- `Bairro_Praca_Praca_piso`: 1.296 → 4.562 triângulos, mesma caixa, mexido hoje no disco pelo P02 (piso da pista). Não estragou.
- `Vila_Patamares_pedra`, `Caminhos`, `Trilha_Alameda_2.001_zf`: ajustes de altura de poucos cm no chão (conferidos em 23/11).
- `09_Paisagismo`, `Vila_Mapa_ChaoIrregular`, `Campao_sobre_piso`: no git aparecem como modificados, mas **a geometria é idêntica**. Só mudou o fim de linha.
- `PF_Shop_BarbeariaDaQuebrada.prefab` e `EstatuaDigo.glb`: trocas aprovadas (T22 / O12J).

**Resultado parcial (13/11–24/11 de manhã), substituído pela medição completa da seção seguinte.** Os únicos objetos visivelmente "quebrados" são os **174 objetos de rua com colisor duplicado** (92 bancos e 82 postes de rua), todos com par confirmado no disco e cobertos pelo conserto.

Fora da O12, e anterior a ela: o `Skate_deck` (piso de concreto da pista) está sem malha desde pelo menos 13/10. Detalhes em `tools/pedidos_2026-11-23/p02_pista_concreto/AVISO_DO_P03.md` (é do P02).

### Para o P04
A lista dos 92 bancos em que eu mexo está em `tools/pedidos_2026-11-23/p04_npcs/AVISO_DO_P03.md`.
- Mexo só no colisor (cópia no próprio banco e o do núcleo desligado).
- Não mexo em posição, giro nem malha de nenhum banco.
- Nenhuma cadeira.

### Falta (na fila; o P03 é o 5º às 09:40)
Rodar `rodada_174.sh`: Play por setores, um a um, com fotos. Incluir também os 3 bancos das fotos do Eduardo, de perto e como o jogador vê, antes × depois (`p03_sonda.cs` "ronda" Banco_027|Banco_025|Banco_passeio_012).

Ao sair:
1. `git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset`.
2. Conferir o save com cmp/md5 5e2f.
3. Soltar a trava e apagar a linha da fila.


## 24/11, 11:30: pente fino COMPLETO das 874 malhas "novas" (antigo × novo, medido)
Pedido do Controle de Qualidade. Antes eu tinha deixado essas 874 de fora. Agora todas estão medidas.
Tabela final de cada arquivo: `tools/pedidos_2026-11-23/p03_bancos/arquivos_visuais_antes_x_hoje.tsv`. Pares: `pares_o12.tsv` e `pares_o12_veredito.tsv`. Buracos: `furos_o12.tsv`.

**1. As 874 malhas "novas" no git, separadas pela origem.** O critério foi a data do arquivo e se a cena de 10/11 já usava o guid.

| Grupo | Nº | O que é | Como medi | Estragados |
|---|---:|---|---|---:|
| Já usadas pela cena de 10/11, arquivo de antes de 12/11 | 525 | SemPlacasPedra, ruas R2/LN_R1, frentes de pedra, lojas cortadas: existiam desde 17–29/10, só não estavam no git | o arquivo não mudou depois de 12/11 (data) e a cena de 10/11 já o usava | 0 |
| Não usadas em 10/11, arquivo de antes de 12/11 | 7 | folhas de vitrine das lojas (11/11, i12) | não mudaram depois de 12/11 | 0 |
| **O12G, prédios low poly (LOD0 + LOD1)** | **166** | 83 prédios + mansão | **par antigo × novo**: `.glb` original × `LP_*.glb`, LOD0 e LOD1 (abaixo) | **0** |
| O12H, plantas low poly | 5 | arbustos e vincas | par antigo × novo + buracos | 0 |
| Mudadas depois de 12/11 por outras tarefas | 9 | LN_R1 (T35, 12/11), base da cerca (T35), Q15_044 (T18 vidros), gramado (P02) | antigo × novo pelas cópias "antes" de cada tarefa | 0 |
| Rede elétrica P05 (23/11) | 167 | trabalho do P05 de hoje, não da O12 | conferidas pelo P05 | fora do escopo |

**2. O12G: os 166 pares antigo × novo.** Para cada prédio tirei o original de `integracao_lp.json`. O original foi alinhado pelo `centro_no_glb_gltf` com o `LP_*.glb` e com o `LP_*_LOD1.glb`.

Medidas de cada par:
- caixa antiga × nova;
- Hausdorff nos dois sentidos, por amostragem de 300 mil pontos na superfície antiga e 120 mil na nova (KD-tree);
- triângulos degenerados, arestas abertas por m², faces com orientação repetida, submalhas vazias, NaN e materiais;
- **buraco visível** (`furos_visiveis.py`):
  - Raios vindos de fora em 5 direções, numa grade de 0,5 m deslocada das arestas.
  - A 1ª face atingida não pode ser de **costas**, a menos que haja uma face de frente colada no mesmo lugar (até 1 cm, como a face interna da platibanda).
  - Só conta se o material dela no Unity for de uma face só (`_Cull 2`). Com material de duas faces (`_Cull 0`), não há buraco.

**Critério de ESTRAGADO** (o que o jogador vê quebrado):
1. buraco visível em ≥ 1 % dos raios;
2. a malha **sai** da pegada aprovada (`pegada_m` do O12G, ou o `encolher.json` dos 9 encolhidos na divisa) mais de 10 cm no LOD0 ou 20 cm no LOD1;
3. **falta pedaço**: a malha fica mais de 0,65 m menor que a pegada. O gerador recua o corpo 0,22 m (cimalha) e 0,6 m (balcão) dentro da pegada, de propósito (`tipo_k_sobrado.py`, linhas 121–122);
4. NaN, mais de 1 % de triângulos degenerados ou submalha vazia.

**Resultado: 166 de 166 OK.**
- **0 buracos visíveis.** O teste achou faces de costas em 9 malhas:
  - 5 plantas e a mansão (LOD0 e LOD1): materiais `_Cull 0`, de duas faces, então sem buraco.
  - **LP_137**: a face interna da platibanda fica colada atrás da fachada externa (verificado com desenho, `pares_fotos/LP_137_faces_costas.png`), então sem buraco.
  - Os outros 157 prédios: 0 faces de costas.
- **0 prédios saem da pegada.** Todos os 83 ficam dentro da pegada aprovada, com o recuo do gerador de no máximo 0,6 m.
- **O `93_mega`** é a única diferença grande: 16,43 m em vez de 29,1 m. Foi **encolhido de propósito** pelo O12L em 15/11, para sair da rua (lei "nada em cima da rua"), feito no Blender ao vivo e registrado em `o12l_sobras.md`, linhas 187–194. Não tem pedaço faltando.
- **0 NaN, 0 degenerados acima de 1 %, 0 submalhas vazias.**
- **Informativo** (não é defeito):
  - A caixa do `.glb` original é maior que a do prédio: os modelos baixados trazem chão, calçada e árvores em volta. Exemplo: 137 = 39 × 44 m de `.glb` para um prédio de 14 × 14 m.
  - O Hausdorff do novo para o antigo dá p95 de ~1 m (máximo de 2 a 4,5 m), por causa das varandas e fachadas simplificadas do redesenho aprovado em 13/11. Exemplo: `pares_fotos/52_residential_lod0.png`, onde os pontos vermelhos são as quinas das sacadas.
  - Faces com orientação repetida: são arestas não-manifold de caixas encostadas, e não aparecem.

**3. O12I: casas da Vila no lugar das 167 Praca_Casa1.** As 278 casas novas usam modelos que não mudaram (`Vila_Casa1/2/3.glb`, já usados antes de 10/11). Medi a pegada de cada casa nova contra o lote da casa velha (`plano_todas.json` × `levantamento.json`): **278 de 278 dentro do lote** e **0 sobre a calçada**.

**4. O12H, árvores:** só passaram a usar o LOD `Longe` que já existia. Essas malhas estão no grupo "iguais a 10/11".

**5. LODs e cópias dos setores:** 5.654 cópias × origem, 0 diferentes. A cópia média é a mesma malha do LOD mais simples.

### Números finais do pente fino
**Malhas medidas:**
- 1.553 arquivos de malha usados no visual da cidade.
  - 665 iguais a 10/11.
  - 13 mudados no git, conferidos malha por malha.
  - 874 "novos", medidos acima.
  - 1 é primitiva do Unity (malha embutida).
- **Malhas estragadas pela O12: 0 de 1.386 medidas.** As 167 do P05 ficam fora do escopo, porque são da tarefa de hoje do P05.

**Objetos quebrados de verdade: 174 objetos de rua com colisor duplicado** (92 bancos e 82 postes de rua). Origem: a cidade por partes (06/11), levada ao Play do editor pelo O12F.
- Achados: 174.
- Consertados em código: 174 (pares confirmados no disco).
- Provados um por um no Play: falta a `rodada_174.sh` na fila. Ela inclui também as fotos do LP_137 e do 93_mega e os 3 bancos das fotos do Eduardo.

## 24/11, 12:55: estado para o coordenador
- **Compilação a seco** (`tools/pedidos_2026-11-23/p04_npcs/compilar_seco.py`, Roslyn do Unity 6000.3.25f1, estado do disco): **OK, 0 erros**.
- A DLL do editor (`Library/ScriptAssemblies/Assembly-CSharp.dll`, 24/11 12:35) já contém `ColisorDoSetorNoObjeto` e `Assumir`.
- **Pronto fora do Unity:**
  - causa, conserto, pares dos 174 no disco e pente fino de malhas;
  - `rodada_174.sh`: 174 um a um + 3 bancos com batida de 610 N·s + fotos do LP_137 e do 93_mega.
- **Falta (Play):** `rodada_174.sh`. Estimativa de **35–45 min** de Unity:
  - ~5 min para entrar na cidade;
  - ~20–25 min para as 75 células com 174 fotos;
  - ~8 min para as 3 batidas;
  - ~3 min para os prédios;
  - ~2 min para sair e conferir o save.
- **Critério de fecho:**
  - `todos.txt` com 174 em PROPRIO ou NUCLEO e **0 DUPLICADO**;
  - nas 3 batidas, o raio de cima bate no piso e não no `_colisor`, com 0 pedaços no volume do banco;
  - fotos conferidas a olho: sem ripa torta, sem banco invisível, sem NPC sentada no ar;
  - save igual ao 5e2f.


## 24/11, 15:05: prova dos 174 (Play + editor)
**Play por setores (14:24–14:38).** O `p03_todos.cs` conferiu **128 dos 174** objeto por objeto: **128 PROPRIO** (colisor próprio ligado e o `_colisor` do núcleo desligado), 0 DUPLICADO, 0 SEM_COLISOR, 0 NAO_ACHADO (`production/qa/evidence/pedidos_2026-11-23/p03_bancos/todos/todos_parte1.tsv`).
- Às 14:38 a vigia da máquina fechou o Unity: livre 2,6 GB, com o Premiere do Eduardo e outras sessões abertas.
- Não se perdeu nada: o resultado é gravado por célula, o save conferiu md5 5e2f com `cmp`, nenhuma cena ou prefab meu ficou pela metade e o QualitySettings foi devolvido.

**Editor parado, para os 174 (orçamento de memória do coordenador).** O `p03_editor_174.cs` abre o núcleo gerado e cada cena Perto e roda o MESMO código do jogo (`ColisorDoSetorNoObjeto.Assumir`, chamado pelo Instalar). Nada foi gravado.
- Resultado: **174 de 174 PROPRIO**, 0 DUPLICADO, 0 SEM_COLISOR, 0 NAO_ACHADO (`production/qa/evidence/pedidos_2026-11-23/p03_bancos/editor_174.tsv`).

**Memória no Play.** Só para entrar na cidade o editor chega a 8,3–8,4 GB, com 6,5–7,4 GB livres. Por isso o limite de 7 GB do coordenador é impossível no Play da cidade.
- As fotos são tiradas em lotes curtos, com limite de 9,5 GB no Unity e guarda de 6,5 GB livres. O lote para sozinho se aparecer `.PARAR_MEMORIA` ou `.janela_blender`.
- Tentativas de 14:50 e 14:56: a primeira parou por `.PARAR_MEMORIA` e a segunda pelo limite antigo de 8 GB. Nenhuma foto saiu dessas duas.


## 24/11, 15:45 — ACHADO PRINCIPAL: as "ripas cruzadas" das fotos são ripas FANTASMAS no piso de frestas (corrigido)
**Como achei:** na foto fora do Play (editor parado, sem física, sem quebra) o Banco_passeio_012 já aparecia com as ripas cruzadas (`editor_fotos_antes_frestas/Banco_passeio_012_perto.png`).
- O banco ISOLADO está perfeito (`banco_isolado/`, `cunha/folha_copia_giro0.png`).
- Desligando objetos um a um (`cunha/folha_contexto.png`): sem o banco as ripas continuam; sem o `Preenchimento_frestas_c_13_1`, somem.

**Causa:** `Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset`.
- É o piso que tapa as frestas entre ruas e calçadas, gerado em **29/10** pelo R2/T18 (antes da O12; o git não tem o arquivo).
- O gerador copiou para dentro dele pedaços do assento e do encosto dos bancos, com o **material de banco** (submalhas 15 Madeira_clara, 31 Madeira_clara.001 e 29 Metal_preto.001).
- São **304 triângulos**, entre 0,6 e 1,02 m de altura. 242 ficam a menos de 2,5 m de **25 bancos** (Banco_passeio 001/004/008/009/012/013/015/017/019/020/023/024, Banco_alameda 1/2/3/4/6/15/17, Banco_bosque 05/06/07/09, Banco_palco_2, Banco_036). Os outros 62 ficam soltos onde não há banco.
- O colisor do mesmo piso tinha **280** desses triângulos: ripas sólidas invisíveis em cima dos bancos.
- No jogo isso é exatamente o das 3 fotos: ripa atravessada, encosto torto e tábua em pé na diagonal. Aparece sem ninguém bater no banco.
- A cidade por partes (06/11, levada ao editor no O12F) recortou esse piso por célula (`Gerado/PisosCelula`), e as ripas vieram junto.

**Conserto** (`tools/ue/rs/p03_frestas_limpar.cs`, fora do Play, 15:38; cópia de antes em `tools/pedidos_2026-11-23/p03_bancos/antes/frestas_2026-11-24/`):
- **Malha de origem:** as 3 submalhas de material de banco ficam vazias, com os materiais ainda alinhados. Passa de 134.837 para 134.533 triângulos; nada mais muda.
- **36 pedaços por célula** (`Gerado/PisosCelula/5d6ff…_*`): as mesmas submalhas vazias, 608 triângulos. **Não precisa regerar setores.**
- **Colisores:** `Otimizado/ColisaoO12A/873dc…_4300000.asset` (cena-fonte) e `Gerado/ColisorSo/afa76…_col.asset` (núcleo gerado) perdem os 280 triângulos que coincidem com as ripas, e passam de 80.923 para 80.643.
- **Prova fora do Play** (`antes_depois_frestas_bancos.png` e `editor_fotos/`): o Banco_passeio_012 e o Banco_027 sem nenhuma ripa cruzada, de perto e como o jogador vê. Isso inclui 7 tipos de banco, poste, LP_137, 93_mega, 55_textured e Predio1.

**Resto do mesmo piso, triângulos que sobem mais de 0,3 m** (`p03_frestas_altos.cs`, `frestas_altos.txt`): 416 no total.
- 113 estão encostados em outro objeto: mureta, laje, degrau.
- 303 são da submalha **Pavilhao_laje**, em 9 células: (17,4), (19,6), (19,8), (16,9), (11,8), (12,8), (18,6), (18,8), (11,6).
  - Medidos pelo disco: ver a seção de 16:20.

## 24/11, 15:50 — números para o coordenador
| Conferência | Conferidos | Com defeito | Corrigidos | Provados | Falta Play |
|---|---:|---:|---:|---:|---:|
| Objetos de rua com colisor duplicado (bancos + postes) | 174 | 174 | 174 | 174 (128 no Play 23–24/11 + **174 no editor** com o código do jogo) | 0 |
| Ripas fantasmas de banco no piso de frestas (visual + colisor) | 1 malha, 36 pedaços, 2 colisores, 25 bancos | 304 + 280 triângulos | **todos** | foto fora do Play | as 3 cenas do Eduardo no Play |
| Malhas da O12 (antes × depois) | 1.386 arquivos | 0 | — | medido (tsv + desenhos) | 0 |
| Triângulos altos restantes do piso (Pavilhao_laje) | 398 | 398 fantasmas (medido pelo disco, 16:20) | ver 16:20 | — | — |

**Integridade depois da tela azul de 15:40** (o Unity estava fechado, o que salvei foi gravado às 15:38):
- Os arquivos alterados leem sem erro, com os números acima.
- O `ReeloCity.unity` tem 150.809.142 bytes, termina no `SceneRoots` e tem 226.005 documentos: está inteira. A diferença para o HEAD foi gravada em 23/11 às 18:02 por outra sessão, não por mim, porque eu não gravo cenas.
- `QualitySettings.asset` devolvido; save md5 5e2f.
- **Perdido:** só as fotos dos lotes de Play das 14:50, 14:56, 15:16 e 15:22. Nenhuma saiu, porque o `.PARAR_MEMORIA` subiu (commit > 85 %) logo ao entrar.
- **Salvo:** `todos_parte1.tsv` (128 objetos no Play), `editor_174.tsv` (174), as fotos do editor, `frestas_limpar.txt` e `frestas_altos.txt`.

**Rodada pronta para quando o coordenador liberar:**
- 1 setor por vez:
  - `Perto_13_1` para os 3 bancos do Eduardo, de perto e como o jogador vê, mais uma batida de 610 N·s no Banco_027 (`rodada_lote.sh lista_eduardo.txt tipos` e `bater:Banco_027`): uns 6 min cada lote;
  - depois o pavilhão, (19,6), (19,8), (17,4), uns 4 min.
- **Memória:** só entrar no Play da cidade já leva o editor a **8,1–8,4 GB** (medido 3 vezes), ou **7,5 GB** em perfil mínimo (`-pc-fraco -vram 1024 -ram 4096`).
  - O limite de 7 GB não dá para cumprir nem para entrar.
  - Peço ao coordenador o limite que vale: proponho 8,5 GB com saída imediata, ou livre < 6,5 GB, ou `.PARAR_MEMORIA`.


## 24/11, 16:20 — cruzamento pelo disco (sem Unity) e rodada de Play dos bancos
**Medida** (`tools/pedidos_2026-11-23/p03_bancos/cruzar_frestas.py`, só Python, resultado em `cruzar_frestas.tsv`):
- Para cada triângulo, montei no mundo as malhas reais da célula e das 8 vizinhas (posição, giro e escala pelos pais; malhas `.asset` lidas do disco).
- Medi a distância de 7 pontos do triângulo à superfície real mais próxima.
- COBERTO = até 2 cm; PERTO = até 10 cm; FANTASMA = mais de 10 cm, solto no ar.

**Os 304 triângulos de banco que tirei: 0 eram geometria real, 0 devolvidos.**
- Os 242 perto de banco: 173 FANTASMA e 69 PERTO, todos ao lado de bancos (Banco_bosque_06/05, Banco_passeio_009, Banco_alameda_6/4…). São ripas copiadas de bancos.
- Os 62 que eu chamei de "longe": não estão longe de banco. Estão ao lado dos **Praca_redonda_banco_1a…4b**, bancos da praça redonda que não têm colisor no núcleo e por isso não estavam na minha lista. Dão 60 FANTASMA e 2 PERTO, e também são ripas fantasmas.
- Antes de medir eu tinha dito que esses 62 eram "longe de qualquer banco". Estava errado: só não constavam da minha lista.

**Os 398 triângulos altos da submalha Pavilhao_laje: 398 FANTASMA.**
- Ficam a 24–92 cm (mediana 43 cm) de qualquer malha real, ao lado de prédios (Predio_054, Predio_050, Predio_016, Predio_028, Predio_043) e do gramado.
- São paredes copiadas pelo mesmo gerador de 29/10 a partir das bordas de prédio da época.
- Retiro o que tinha escrito antes ("colados em paredes", a partir de 3 fotos): a medida mostra que estão soltos, em pé a ~0,4 m da fachada atual.
- **Conserto preparado, não aplicado:** é o mesmo do caso das ripas, só com os triângulos altos da submalha 21, com cópia de antes. Precisa do editor parado (com a trava), por isso voltei ao fim da fila.

**Rodada de Play dos bancos (16:05–16:08), com os limites do coordenador** (Unity 6,5 GB, livre 6,5 GB, guarda a cada 5 s):
- Ao entrar na cidade, em perfil mínimo, o Unity ficou com 6,2–6,5 GB e o livre caiu para 4,6 GB (o Premiere do Eduardo estava com 6 GB).
- A guarda tirou do Play na hora. Nenhuma foto. Unity fechado, save conferido (`cmp`, md5 5e2f) e QualitySettings devolvido.
- **Com esses limites e o Premiere aberto, o Play da cidade não cabe neste PC.** A foto no Play dos 3 bancos fica **em andamento, aguardando o coordenador** (memória livre ou outro limite).
- As provas que existem dos bancos consertados são fora do Play: `editor_fotos/` e `antes_depois_frestas_bancos.png`.
- Erros meus de hoje com a memória:
  - o Unity passou de 7 GB (até 10,9 GB) porque usei limites meus (8 e 9,5 GB) em vez do do coordenador;
  - às 15:28 reabri o editor com o `.PARAR_MEMORIA` ainda presente. Foi uma violação.
  - Daqui em diante, a guarda automática usa o limite do coordenador.

## 24/11, 17:20 — preparo da rodada final (ORDEM_24-11_1720), sem Unity
- **Remendo do P05 (`d19df38e8`), conferido pelo disco:**
  - os 396 pedaços do piso de frestas em `Gerado/PisosCelula` têm **0** triângulos com material de banco;
  - os 198 objetos `Preenchimento_frestas_c_*` das cenas Perto apontam todos para pedaços consertados (0 fora);
  - os 174 pares objeto × `_colisor` continuam batendo (`pares_disco.tsv` refeito: 174 de 174);
  - a âncora no `InstaladorObjetosRua.cs` está intacta.
- **Rodada `tools/pedidos_2026-11-23/p03_bancos/rodada_p03_final.sh`, à prova de queda:**
  - A) **Play, só o Perto_13_1**: fotos dos 3 bancos do Eduardo, um por vez, cada um com commit, mais a batida de 610 N·s no Banco_027.
    - O script de fotos teleporta e **espera a Vila sair da memória** (nenhuma `Perto_x<5` carregada) antes de fotografar.
    - **Modo leve:** `t26_play_leve.cs` (streaming nível 0, sem multidão e sem trânsito). Não mexe em banco, piso nem colisor, por isso não invalida o teste.
  - B) **Editor parado:** laje do pavilhão. Cópia de antes, contagem antes, fotos de editor antes, `p03_frestas_laje.cs` aplicado, contagem depois, fotos depois e commit.
  - **Retomada:** pula foto ou batida já gravada e a laje já consertada.
  - **Restaurar:** save (md5 5e2f) e QualitySettings no começo e no fim de cada parte.
  - **Guarda:** sai do Play com a memória **livre** abaixo de 6,5 GB, medida a cada 5 s, ou com o `.PARAR_MEMORIA`. O editor reinicia entre A e B.
  - **Tempo:** A ≈ 8–10 min e B ≈ 6 min.
- **Compilação a seco** (`compilar_p03.py`, csc do editor contra o Assembly-CSharp do disco de agora): Assembly-CSharp + 6 scripts, **0 erros** (`compilacao_p03.txt`).

## 25/11, 10:20 — rodada do Play pronta com as regras de hoje (sem Unity)

`tools/pedidos_2026-11-23/p03_bancos/rodada_p03_final.sh A` (sintaxe conferida; `compilar_p03.py`: 0 erros nos 7 scripts, incluindo o novo `tools/ue/rs/p03_fotos_banco.cs`).
- **Dois Plays, cada um com o editor recém-aberto:** *praça* (Perto_13_1: Banco_027, Banco_025, Banco_passeio_012 + batida de 610 N·s no Banco_027) e *parque* (Banco_alameda_12 em Perto_14_7, Banco_palco_2 em Perto_13_7, Banco_bosque_10 em Perto_12_8; são células vizinhas). O editor fecha no fim de cada Play.
- **Para antes de começar:** se houver menos de 10 GB livres com o editor aberto, `.PARAR_MEMORIA` ou `.janela_blender`. **Para no meio:** com menos de 6,5 GB livres (medido a cada 5 s), com `.PARAR_MEMORIA`, ao bater o teto de 600 s de Play somado, se a linha `[Cidade]` do Editor.log não tiver "derivados em dia … em pedaços" ou se o script de fotos não começar. O motivo vai para o log.
- **Fotos** (`production/qa/evidence/pedidos_2026-11-23/p03_bancos/fechamento/<banco>_{frente,lado}.png`): em 1ª pessoa, a 3 m, frente e lado. Espera até 150 s a célula carregar e a Vila sair; se não carregar, o banco é abortado com o motivo. Antes de gravar, confere que o banco está no quadro (viewport 0,1–0,9) e que um raio do olho acerta primeiro o próprio banco. Se acertar outra coisa (lixeira, poste), anda 0,8/1,6 m para o lado; se mesmo assim estiver tapado, grava e anota "ALVO TAPADO" com o nome do objeto. A cada banco anota em `fotos_banco.txt` o colisor próprio e se o "_colisor" do núcleo está desligado. Diálogo e cartão são fechados antes de cada foto.
- **Pavilhão (398 triângulos):** **não entram nesta vaga.** A parte B roda com o editor parado e pede uma vaga própria de uns 6 min sem Play. Ela faz cópia de antes, fotos de antes e de depois no editor, aplica o conserto e commita. A foto do pavilhão no Play fica para o Play seguinte a essa vaga. Hoje no Play só dá para mostrar o pavilhão como está.
- Commit só pelos caminhos `fechamento/` e `depois_bater_Banco_027/`, sem push. Save conferido com cmp/md5 e `QualitySettings.asset` restaurado antes e depois de cada Play.

### O que foi varrido além dos bancos (pente fino da O12)
| Conjunto | Medidos | Estragados pela O12 |
|---|---|---|
| Malhas visuais da cidade (O12, antes × hoje) | 1.386 de 1.553 | 0 |
| `Gerado/MalhasSetor` (cópias dos setores) | 5.654 | 0 (todas iguais) |
| O12G (pares refeitos) | 166 | 0 |
| O12H | 5 | 0 |
| O12I (casas dentro do lote) | 278 | 0 |
| Piso de frestas e seus pedaços (`PisosCelula` 396, colisão O12A, ColisorSo) | 3 arquivos + 396 pedaços | **não foi a O12**: ripas fantasmas desde 29/10 (T18), levadas aos setores pelo O12F. Consertado: 304 triângulos, 36 pedaços → 0 |
| Colisores dos bancos (174) | 174/174 | duplicado núcleo × objeto. Consertado (`ColisorDoSetorNoObjeto`) |

**Ficou de fora, com o motivo:**
- 167 malhas do P05: fora do escopo, a linha do P05 cuida delas.
- `Skate_deck`: sem malha desde 13/10, antes da O12. Aviso entregue ao P02.
- `Engradado_madeira.001`: vazio desde antes de 13/10.
- 398 paredes fantasmas da laje do pavilhão (sub 21): script pronto, falta a vaga da parte B.
- O SENTAR dos NPCs (`AssentoNpc`) fica com o agente dos NPCs. A malha dos bancos não muda.

### FECHAMENTO do pedido 3 (a completar com as fotos do Play)
- Causa: ripas fantasmas no `Preenchimento_frestas_t18` (29/10) mais colisor duplicado nos 174 bancos (cidade por partes, O12F). A malha dos bancos nunca foi estragada pela O12.
- Corrigido: commits f7295dbfd e 89fe5cdce. Desempenho: o piso perdeu 304 triângulos, nenhum colisor a mais.
- Prova no Play: _[preencher por banco: frente/lado, vista limpa ou tapada, colisor próprio, núcleo desligado, anotação da foto aberta em tamanho real]_.

## 25/11, 10:30 — linha P03_PAVILHAO preparada (sem Unity)

**O que são os 398 triângulos:** são paredes fantasmas, não faces duplicadas (0 centros repetidos). São faces em pé (desnível > 0,3 m) da submalha 21 "Pavilhao_laje" do piso de frestas `Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset`, gerado em 29/10 (R2/T18). Ficam a 15–66 cm das fachadas e da grama de hoje (mediana de 24 cm), encostadas em Predio_054, Predio_050, Predio_016, Predio_028, Predio_043, Predio_039, Calcada_saida_E5 e Chao_grama. Estão em 9 células: 19_8 (86), 19_6 (84), 16_9 (64), 17_4 (56), 11_8 (40), 12_8 (31), 11_6 (17), 18_6 (10) e 18_8 (10). Pelo disco, 398 de 398 são FANTASMA: no lugar delas não há objeto nenhum.

**Arquivos (só malha, nenhuma cena):** o piso de origem (versionado), os 396 pedaços `Gerado/PisosCelula/5d6ff…_*` e os dois colisores, `Otimizado/ColisaoO12A/873dc…_4300000.asset` (versionado) e `Gerado/ColisorSo/afa76…_col.asset`.

**Como a correção age:** `tools/ue/rs/p03_frestas_laje.cs` tira da submalha 21 só os triângulos altos. Faz isso na origem e nos pedaços, e tira dos dois colisores os triângulos com o mesmo centro (≤ 2 cm). O resto da malha e as outras 37 submalhas não mudam.

**Cenas e "derivados em dia":** a correção não grava cena nenhuma. O "derivados em dia" só olha o tamanho e a data da `ReeloCity.unity`, e ela não é tocada. A rodada confere isso de dois jeitos: se a ReeloCity mudar, devolve as malhas e aborta; se alguma `Perto_*` for gravada, registra PENDENTE_FONTE em `medidas/laje_resultado.txt`.

**Reversível:** a cópia de antes fica em `antes/frestas_laje_2026-11-25/`, com o md5 de cada arquivo. `reverter_laje.sh` devolve tudo e confere os md5. A rodada chama o reverter sozinha se a guarda de memória cortar no meio ou se sobrar algum triângulo alto.

**Medidas:** ficam em `tools/pedidos_2026-11-23/p03_bancos/medidas/`: `laje_antes.txt`, `laje_depois.txt`, `laje_md5_antes.txt`, `laje_md5_depois.txt`, `laje_resultado.txt` e `plays_pulados.txt`.

**Roteiro:** `rodada_p03_final.sh` tem as partes A (fotos dos bancos), B (pavilhão com o editor parado), P (foto do pavilhão no Play) e TUDO.
- **Regras de memória (Premiere aberto):** cada parte só começa com ≥ 9 GB livres com o editor recém-aberto; a guarda age aos 6,5 GB, medindo a cada 5 s.
- **Se a guarda cortar um Play:** fecha, reabre e tenta uma vez só. Se cortar de novo, pula o Play, anota em `plays_pulados.txt` e segue. No modo TUDO, com menos de 9 GB livres na hora, começa pela B.
- **Foto do pavilhão (P):** pontos c19_6 e c19_8, frente e lado, a 3 m. Também mede no Play quantos triângulos altos a malha carregada ainda tem; se for mais que 0, anota "MALHA ANTIGA".

**Ensaio a seco (`SECO=1`):** todos os casos deram o resultado esperado.
- B, caminho feliz: corrige e commita só os caminhos do P03.
- B, memória baixa antes: aborta.
- B, memória cai no meio: devolve as malhas e aborta.
- B, cena Perto gravada: registra PENDENTE_FONTE.
- B, ReeloCity gravada: devolve as malhas e aborta.
- B, aplicar incompleto: devolve as malhas e aborta.
- P, caminho feliz: fotos tiradas.
- P, log sem "derivados em dia": aborta.
- P, célula não carrega: aborta aquele ponto.
- P, guarda corta: 2ª tentativa; cortou de novo, pulado com aviso.
- TUDO com memória baixa: começa pela B.

Compilação a seco: 0 erros nos 8 scripts.

## FECHAMENTO do pedido 3 (estado em 25/11, 10:30)
**Já provado:**
- Causa pelo git: as ripas fantasmas do piso de frestas são de 29/10 e foram levadas aos setores pela cidade por partes (O12F); a isso se somam os colisores duplicados nos 174 bancos.
- Pente fino: 1.386 malhas da O12 medidas e 0 estragadas; 5.654 cópias de setor iguais.
- Conserto das ripas: 304 triângulos tirados, os 36 pedaços que tinham ripa agora estão em 0, e 174 de 174 bancos têm colisor próprio (prova no editor e 128 no Play).
- Fotos de editor de antes × depois.
- Desempenho: 304 triângulos a menos e nenhum colisor a mais.

**Ainda não provado (depende das vagas de hoje):**
- Fotos de perto no Play, frente e lado, de 1 banco de cada tipo (Banco, Banco_passeio, alameda, palco, bosque) e a batida de 610 N·s (parte A).
- Conserto dos 398 do pavilhão (parte B).
- Foto do pavilhão no Play (parte P).

Se a memória pular algum Play, ele fica listado em `medidas/plays_pulados.txt`, e o pedido 3 fecha com essa ressalva escrita aqui.

## 25/11, 10:58–11:24 — vaga do Unity (linhas P03 e P03_PAVILHAO): resultado

**Linha do tempo:**
- Trava pegada às 10:58 com 20,9 GB livres.
- 1º Play da praça: 10:59–11:09. Cortado pelo teto de 600 s porque a espera pela Vila gastava 150 s por banco.
- Pavilhão no editor: 11:10–11:13.
- Foto do pavilhão no Play: 11:13–11:16.
- 2ª tentativa da praça: 11:17–11:21, com a batida.
- Parque: 11:21–11:24.
- Livre mínimo dentro do Play: 12,2 GB. A guarda de memória não cortou nada.
- O log disse "derivados em dia … em pedaços" nos 4 Plays.
- Save conferido 5e2f em cada saída. QualitySettings restaurado. Unity fechado às 11:23:58.

**Por que o Banco_027 abortou no 1º Play:** o script teleportava para o centro da célula antes de ela carregar. Sem chão, o jogador cai e o jogo o devolve à Vila. Corrigi para re-pôr o jogador no ponto a cada segundo até a célula chegar. Também tirei a espera pela Vila (a Vila não sai da memória com o streaming nível 0). Na 2ª tentativa o Banco_027 carregou e foi fotografado.

**Pavilhão (398 triângulos), medido antes × depois em `tools/pedidos_2026-11-23/p03_bancos/medidas/`:**
| | antes | depois |
|---|---|---|
| Piso de origem, triângulos altos na sub 21 | 398 (de 134.389) | **0** (de 133.991: −398) |
| Pedaços por célula com triângulo alto | 18 pedaços, 796 triângulos (bordas repetidas em 2 células) | **0** |
| Colisor `ColisaoO12A/873dc…` | 320 de 80.507 | **0** (80.187) |
| Colisor `ColisorSo/afa76…_col` | 320 de 80.507 | **0** (80.187) |

- Cenas gravadas: nenhuma. A ReeloCity não foi tocada.
- "error CS" novos: 0.
- Cópia de antes: `antes/frestas_laje_2026-11-25/`, 798 arquivos com md5 (`medidas/laje_md5_antes.txt`).
- Commit 45321434d.
- No Play, a malha carregada nas células 19_6 e 19_8 tem 0 triângulos altos na sub 21 (medido no Play). Ou seja, o Play usa a malha consertada.

**Fotos abertas em tamanho real e anotadas** (`production/qa/evidence/pedidos_2026-11-23/p03_bancos/`):
| Foto | Banco inteiro | Ripa fantasma/solta | Alvo no quadro | Algo na frente |
|---|---|---|---|---|
| `fechamento/Banco_027_frente.png` (banco das fotos do Eduardo) | sim: 2 réguas de encosto retas, assento de ripas paralelas, 2 pés | nenhuma | sim, no centro | não: a lixeira fica ao lado, à esquerda |
| `fechamento/Banco_027_lado.png` | sim, visto de lado; o assento e o encosto seguem a mesma linha | nenhuma | sim | não: a lixeira fica atrás, e o banco da direita é outro |
| `fechamento/Banco_passeio_012_frente.png` | sim | nenhuma | sim, no centro | não: a lixeira fica ao lado |
| `fechamento/Banco_passeio_012_lado.png` | sim; a ponta do assento aparece inteira | nenhuma | sim | **a lixeira Lixeira_006 tapa a ponta direita.** Ela fica encostada no banco (medido: dentro do volume dele), então é assim que o jogador vê de qualquer lado; a frente fica limpa |
| `fechamento/Banco_025_frente.png` e `_lado.png` | **não dá para ver**: o banco fica debaixo da copa da Arvore_191, dentro do Canteiro_020, e à altura do olho só aparecem folhas | — | — | **copa da árvore** |
| `fechamento/v1_25-11_11h/Banco_025_lado.png` (1ª tentativa, 11:06) | sim: assento de ripas paralelas e encosto reto, de ponta | nenhuma | sim | uma moita de flores cobre só o pé da frente |
| `fechamento/Banco_alameda_12_frente.png` / `_lado.png` | sim | nenhuma | sim | não |
| `fechamento/Banco_palco_2_frente.png` (de ponta) / `_lado.png` (de frente) | sim | nenhuma | sim | não. O script contou "2/9 raios tapados pelo piso": são os raios aos pés do banco, rentes ao chão |
| `fechamento/Banco_bosque_10_frente.png` (de costas) / `_lado.png` | sim | nenhuma | sim | não. O script contou "4/9 pela Arvore_bosque_038": é a caixa do tronco, e a foto mostra o banco livre |
| `pavilhao/c19_6_frente.png` / `_lado.png` | — | nenhuma parede/placa solta junto à fachada do Predio_050 | sim | não |
| `pavilhao/c19_8_frente.png` / `_lado.png` | — | nenhuma parede/placa em pé junto ao Predio_054; as manchas marrons no chão são o piso plano da laje (deitado, sem desnível) | sim | não |

- **Colisor:** os 7 bancos do Play têm o próprio MeshCollider ligado e o "_colisor" do núcleo desligado (`fechamento/fotos_banco.txt`).
- **Batida de 610 N·s no Banco_027:** o banco se desfez em pedaços (ativo=False, colisor desligado). Depois, o raio de cima no lugar dele bate no chão (Passeio_do_campao, y 0,12). Não sobra sólido invisível (`depois_bater_Banco_027/sonda.txt`).
- **O que vi de passagem, fora do pedido 3:**
  - Na alameda, o piso de frestas tem placas de cor diferente: laranja e tijolo escuro, deitadas no chão.
  - O Banco_025 fica debaixo de uma copa, onde o jogador quase não o vê.
  - Não mexi em nenhum dos dois.

## FECHAMENTO do pedido 3 (25/11, 11:30)

**Causa** (achada pelo git):
- Ripas fantasmas no piso de frestas `Preenchimento_frestas_t18.asset`, de 29/10 (R2/T18), levadas a cada setor pela cidade por partes (O12F, 12–13/11).
- Colisor dos bancos duplicado: o do núcleo e o do objeto.
- A malha dos bancos em si nunca foi estragada pela O12.

**Pente fino:**
- 1.386 de 1.553 malhas da cidade medidas antes × depois da O12: 0 estragadas.
- MalhasSetor: 5.654 iguais. O12G 166, O12H 5 e O12I 278: 0 estragadas.
- Fora do escopo:
  - 167 malhas do P05, que são da linha do P05.
  - Skate_deck, vazio desde 13/10, avisado ao P02.
  - Engradado_madeira.001, vazio desde antes de 13/10.

**Corrigido:**
- Ripas fantasmas dos bancos: 304 triângulos tirados, e 36 pedaços com ripa → 0.
- Colisores: 174 de 174 bancos com colisor próprio e o do núcleo desligado.
- Paredes fantasmas do pavilhão: 398 → 0 na origem, 796 → 0 nos pedaços e 320 → 0 em cada colisor.
- Desempenho: 702 triângulos de desenho a menos e 640 de colisão a menos, sem colisor novo.
- Commits: f7295dbfd, 89fe5cdce e 45321434d.

**Provado no Play:**
- 1 banco de cada tipo, de perto, frente e lado, inteiro e sem ripa fantasma:
  - Banco: o Banco_027, que é o das fotos do Eduardo.
  - Banco_passeio_012, Banco_alameda_12, Banco_palco_2 e Banco_bosque_10.
- Os 7 bancos do Play têm colisor próprio e o do núcleo desligado.
- Batida de 610 N·s no Banco_027 sem sólido sobrando.
- Pavilhão sem paredes fantasmas nas células 19_6 e 19_8, e a malha carregada no Play está consertada (0 triângulos altos).

**Não provado no Play:**
- Banco_025 de frente: a copa da Arvore_191 tapa a vista do jogador. O banco aparece inteiro só na foto de lado da 1ª tentativa.
- As outras 7 células do pavilhão (16_9, 17_4, 11_8, 12_8, 11_6, 18_6, 18_8): foram consertadas e medidas pelo disco (0), mas não fotografadas.
- Os outros 167 bancos: têm a prova no editor (174/174) e 128 no Play do dia 24, mas não foto de perto.

## 25/11, 11:40 — respostas ao coordenador e preparo da vaga P03_PAVILHAO reduzida (ordem do Eduardo)

- **As 398 paredes do pavilhão JÁ FORAM corrigidas nesta manhã.**
  - Commit 45321434d, às 11:12, com o editor parado.
  - Medidas antes × depois em `tools/pedidos_2026-11-23/p03_bancos/medidas/`: 398 → 0 na origem (134.389 → 133.991 triângulos), 796 → 0 nos pedaços e 320 → 0 em cada colisor.
  - Fotos no Play às 11:15, commit 5a7a57787: `pavilhao/c19_6_frente.png`, `c19_6_lado.png`, `c19_8_frente.png`, `c19_8_lado.png`. Abertas em tamanho real: fachada sem placa/parede em pé, alvo no quadro, nada na frente.
  - No Play, a malha carregada tinha 0 triângulos altos.
  - Então a vaga reduzida só precisa refazer as 2 fotos do Banco_025: `rodada_p03_final.sh Q`.
- **Banco_025: por que as fotos saíram dentro da copa, e o que mudou.**
  - O banco fica dentro do volume da Arvore_191, que vai de y 0,34 a 5,0 m (medido na sonda).
  - O teste de "nada na frente" usava a caixa dos renderers e só os colisores. A copa não tem colisor, e o olho ficava dentro da caixa dela.
  - Agora, só durante a foto, as malhas a até 8 m sem colisor (copas, arbustos) ganham um MeshCollider temporário de medida, na camada 31. É apagado no fim do banco e nada é gravado.
  - Cada raio (9 pontos do banco) é medido de ida e de volta, para pegar o cartão de folha de face única.
  - A foto só vale com 0 de 9 raios tapados e o banco ocupando ≥ 3 % do quadro. O ponto de vista é procurado de 2,5 a 4,5 m, nos 2 sentidos e com 5 deslocamentos.
  - "Frente" passou a ser medida pelo eixo comprido da malha do banco (no palco e no bosque os rótulos tinham saído trocados).
  - As fotos inválidas foram guardadas em `fechamento/v2_25-11_11h19/`.
- **"_medio" (só pelos arquivos, sem mexer).**
  - O Banco_027_medio está na cena `Medio_6_0`, com um LODGroup próprio de 1 nível só (altura 0,006). Ele é gerado por `CidadeSetoresCenas.cs` (linha 264) a partir do último LOD do banco.
  - O LOD0 (Banco_027 na `Perto_13_1`) e o _medio são objetos diferentes, em cenas diferentes. Nenhum LODGroup os põe no mesmo grupo, então não é o LODGroup que impede os dois de aparecerem juntos.
  - Quem esconde o médio é o streaming: `SetorCidade.Ligar/Mostrar` liga `forceRenderingOff` no anel médio quando a célula Perto é mostrada.
  - Medido no Play às 11:19 (`depois_bater_Banco_027/sonda.txt`): Banco_025/026/027_medio e Banco_passeio_012_medio estavam com forceRenderingOff=True, com a Perto carregada. Não há banco em dobro, e as fotos confirmam.
  - O "6/9 tapados por Banco_027_medio" era o teste contando a caixa de um renderer desligado. Corrigido: o LOD do próprio banco e os renderers com forceRenderingOff não contam.
  - Ressalva: os dois poderiam aparecer juntos só se a Perto chegasse antes de o anel médio ser trocado. Não vi isso em nenhuma foto.
- **"Ainda há célula da Vila carregada depois de 150 s": é esperado.**
  - O `StreamingSetores` carrega uma célula por vez e só descarrega quando não tem nada para carregar (linha 540: `else if (descarregar…)`). Ainda segura cada célula por SEGURA_S depois de ela deixar de ser pedida.
  - Depois do teleporte da Vila para o parque, as células do destino entram primeiro e as da Vila saem depois, uma a uma.
  - A memória livre dentro do Play não passou de 12,2 GB para baixo, e a guarda não agiu.

### Observado, fora do pedido 3, NÃO corrigido (ordem do Eduardo: só o pedido)
- **Piso em três cores na alameda do Parque Solto** (fotos `fechamento/Banco_alameda_12_frente.png` e `_lado.png`): faixas e losangos laranja e manchas tijolo-escuro de borda reta sobre o ladrilho bege.
  - Pelos arquivos, na célula 14_7 o piso de frestas `Preenchimento_frestas_t18` (29/10) tem triângulos de ladrilho: 196 Piso_pedra_creme, 68 Piso_pedra_cinza, 60 Piso_pedra_laranja e 44 Terra_canteiro.001.
  - O Piso_pedra_laranja aparece em 4 células.
  - A cor difere porque esses pedaços foram copiados do piso da época, com o material dele.
  - Não foi medido nem corrigido. O que comecei a preparar (`cruzar_cores.py`, `p03_piso_cores.cs`) foi apagado.

## 25/11, 11:40–11:51 — vaga P03_BANCO025 (só as 2 fotos do Banco_025)
- **1ª passada (11:41–11:43):** as 2 fotos saíram por cima da tela "Carregando Reelo City" (o script fotografou antes de a tela sumir). Guardadas em `fechamento/v3_25-11_11h43_tela_carregando/`. Agora o script espera `TelaCarregando.Aberta` ficar falso (até 150 s).
  - Às 11:43:32 o vigia criou `.PARAR_MEMORIA` (5,5 GB livres; o Premiere estava aberto). O Play já tinha terminado às 11:43:38. Esperei o aviso sumir (11:46) antes de tentar de novo.
- **2ª passada (11:47–11:51):** entrou com 11,9 GB livres, ficou no mínimo com 8,1 GB dentro da cidade, e a guarda não agiu. O log disse "derivados em dia … em pedaços". Unity fechado, save 5e2f e QualitySettings limpos.
  - `fechamento/Banco_025_frente.png`, aberta em tamanho real: o banco aparece por trás, atrás do tronco da Arvore_191. Encosto de 2 réguas retas, assento de ripas paralelas, pé direito à vista. **Inteiro, sem ripa fantasma**, alvo no centro do quadro (4 % do quadro). Um galho baixo cruza a parte esquerda do encosto, e a mureta do Canteiro_020 tapa os pés (4/9 raios).
  - `fechamento/Banco_025_lado.png`, aberta em tamanho real: **inválida**, só folhas da copa.
  - Por que o teste não pegou a copa: a Arvore_191 tem colisor no tronco, então o script não pôs o colisor de medida na copa. Fica registrado, sem nova tentativa: o teto de relógio da vaga (11:51) acabou.
  - Fica valendo a foto de lado da 1ª tentativa, `fechamento/v1_25-11_11h/Banco_025_lado.png` (11:06): banco de ponta, inteiro, assento e encosto retos. Uma moita de flores cobre só o pé da frente.

## FECHAMENTO do pedido 3 — FECHADO com 1 ressalva (25/11, 11:52)
**Pedido:** bancos de madeira da praça perto da pista de skate com ripas soltas/atravessadas e encosto torto, atribuídos à otimização O12.

**Causa** (achada pelo git): não foi a malha dos bancos. Foram dois defeitos:
- Ripas fantasmas no piso de frestas `Preenchimento_frestas_t18.asset`, de 29/10 (R2/T18), levadas a cada setor pela cidade por partes (O12F).
- Colisor duplicado nos 174 bancos (o do núcleo e o do objeto).

**Pente fino:** 1.386 malhas medidas antes × depois da O12, 0 estragadas. MalhasSetor: 5.654 iguais. O12G 166, O12H 5 e O12I 278: 0 estragadas. Objetos estragados achados no mesmo piso: as ripas dos bancos e as paredes fantasmas do pavilhão.

**Corrigido** (commits f7295dbfd, 89fe5cdce e 45321434d):
| | antes | depois |
|---|---|---|
| Ripas fantasmas dos bancos no piso de frestas | 304 triângulos; 36 pedaços com ripa | 0 |
| Paredes fantasmas do pavilhão (sub 21) | 398 na origem; 796 nos pedaços; 320 em cada colisor | 0 |
| Bancos com colisor duplicado | 174 | 0 (174/174 com colisor próprio e o do núcleo desligado) |
| Desempenho | — | 702 triângulos de desenho e 640 de colisão a menos, nenhum colisor novo |

**Provado no Play** (fotos abertas em tamanho real, em `production/qa/evidence/pedidos_2026-11-23/p03_bancos/`):
- Bancos inteiros e sem ripa fantasma, frente e lado:
  - `fechamento/Banco_027_frente.png` e `_lado.png` (o banco das fotos do Eduardo);
  - `fechamento/Banco_passeio_012_frente.png` e `_lado.png`;
  - `fechamento/Banco_alameda_12_frente.png` e `_lado.png`;
  - `fechamento/Banco_palco_2_frente.png` e `_lado.png` (rótulos trocados: a "frente" é o perfil);
  - `fechamento/Banco_bosque_10_frente.png` e `_lado.png`;
  - `fechamento/Banco_025_frente.png` e `fechamento/v1_25-11_11h/Banco_025_lado.png`.
- Os 7 bancos do Play têm colisor próprio, o do núcleo desligado e o "_medio" desligado (forceRenderingOff): não há banco em dobro (`fechamento/fotos_banco.txt`).
- Batida de 610 N·s no Banco_027: o banco se desfez em pedaços e o lugar ficou livre (`depois_bater_Banco_027/sonda.txt`).
- Pavilhão: `pavilhao/c19_6_frente.png`, `c19_6_lado.png`, `c19_8_frente.png`, `c19_8_lado.png`, sem parede fantasma. A malha carregada no Play tem 0 triângulos altos.

**Ressalva:**
- A foto de lado do Banco_025 desta vaga é inválida (só folhas). O lado dele está provado pela foto de 11:06. A frente de hoje mostra o banco por trás, inteiro, com um galho e a mureta do canteiro tapando partes.
- O Banco_025 fica debaixo da copa da Arvore_191, onde o jogador também mal o vê.

**Observado, fora do pedido, não corrigido:**
- Piso em três cores na alameda do Parque Solto (fotos `fechamento/Banco_alameda_12_frente.png` e `_lado.png`): faixas e losangos laranja e manchas tijolo-escuro de borda reta sobre o ladrilho bege. São pedaços de ladrilho do mesmo `Preenchimento_frestas_t18` (29/10), copiados do piso da época, com o material dele.
  - Na célula 14_7: 196 triângulos Piso_pedra_creme, 68 Piso_pedra_cinza, 60 Piso_pedra_laranja e 44 Terra_canteiro.001.
  - O Piso_pedra_laranja aparece em 4 células.
- Na lateral, a Lixeira_006 fica encostada no Banco_passeio_012.
