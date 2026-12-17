# O12F — cidade em pedaços também no Play do editor (12/11/2026)

**Situação:** os passos 1 a 3 estão feitos e provados no Play com o **teste só da Vila**. A cidade inteira **ainda não foi gerada**, porque o
O12A não terminou (o `o12a_colisores.md` não existe). Não houve build nem commit. A fonte `Assets/PipaVerse/Cenas/ReeloCity.unity` tem o mesmo
md5 antes e depois da geração (`068690a2…`).

## O que foi feito
| Arquivo | O quê |
|---|---|
| `Assets/PipaVerse/Editor/Cidade/CidadeSetores.cs`, `CidadeSetoresV6.cs`, `CidadeSetoresHlod.cs`, `CidadeSetoresCenas.cs` (novos) | Porte de `tools/web/WebSetores*.cs` (o mesmo algoritmo da build), gerado por `tools/agentes_2026-11-12/o12f_novo/portar.py`. Muda só isto: o namespace `PipaVerse.EditorTools.Cidade`, as pastas em `Assets/PipaVerse/Gerado/`, a cena trabalhada (a **cópia**, nunca a fonte), uma área de teste por bairro e, no Addressables, só as entradas de cena. |
| `Assets/PipaVerse/Editor/Cidade/GeradorCidade.cs` (novo) | `Gerar(bairro ou null, longe)`: copia a fonte para `Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity` (mesmo nome de cena), divide essa cópia em `Gerado/Cidade/Setores/Perto_x_y` e `Medio_bx_by`, registra no Addressables (`CidadeNucleo` com endereço "ReeloCity", e `SetoresCidade`) e põe o Play Mode Script em **Use Asset Database**. Grava `geracao.json` com o tamanho e a data da fonte. Recusa rodar em Play, com cena suja aberta ou com menos de 30 GB livres, e reabre as cenas que estavam abertas. Também tem `Apagar()`. |
| `Assets/PipaVerse/Editor/Cidade/PlayCidade.cs` (novo) | Gancho do Play. Com a ReeloCity aberta, o Play começa pelo núcleo gerado. Com a Abertura aberta, o "Continuar" carrega o núcleo pelo Addressables (o log mostra `[Carga] ReeloCity por Addressables`). |
| `Assets/PipaVerse/Scripts/Mundo/CargaCidade.cs` | Só no editor (`#if UNITY_EDITOR`): `Enderecavel` respeita o modo escolhido no menu. O original está em `tools/agentes_2026-11-12/o12f_antes/`. |
| `.gitignore` | `Assets/PipaVerse/Gerado/` fica fora do git (é regerável). |
| Addressables | Entraram os grupos `CidadeNucleo` e `SetoresCidade`, e o `AddressableAssetSettings.asset` mudou (cópia de antes em `o12f_antes/`). O `link.xml` aparece como apagado no git; **não fui eu** e não mexi nele. |

**Menu Pipa Verse › Cidade:**
- **Play:** automático (usa os setores só se os derivados estão em dia com a fonte; senão a cidade inteira, com aviso), sempre setores, ou **Play com a cidade inteira (como antes)**.
- **Gerar derivados:** a cidade inteira (com ou sem anel longe) ou o teste só da Vila.
- **Apagar derivados** e **Estado**.

## Números no Play (save de teste; o mesmo ponto nos dois casos)
Teste: só a Vila foi para cenas de setor (54 perto + 20 médio, 17.517 renderizadores e 5.318 colisores movidos). O resto da cidade continua no
núcleo, então **o ganho abaixo é só o da Vila**.

| Medida | ANTES (cidade inteira), spawn na Vila | DEPOIS (Vila em setores), spawn na Vila | ANTES, no Centro | DEPOIS, no Centro |
|---|---:|---:|---:|---:|
| Profiler alocado | 5.515 MB | 5.088 MB (−427) | 6.292 MB | 5.921 MB (−371) |
| Profiler reservado | 9.804 MB | 9.719 MB | 9.887 MB | 9.918 MB |
| Memória gráfica | 3.941 MB | 3.514 MB (−427) | 4.800 MB | 4.491 MB (−309) |
| Objetos nas cenas | 128.687 | 109.888 (−15%) | 158.584 | 155.092 |
| Renderizadores carregados | 91.946 | 81.094 (−12%) | 98.475 | 85.057 (−14%) |
| Colisores carregados | 33.688 | 30.332 | 34.093 | 32.263 |
| Malhas na memória | 24.545 | 26.556 | 25.041 | 24.890 |
| Unity.exe (working set / privado) | 6,4 / 21,2 GB | 6,2 / 22,1 GB | 7,7 / 21,6 GB | 8,3 / 23,0 GB |

- **Cenas de setor carregadas:** 11 a 19 perto e 4 a 7 médio na Vila; 0 no Centro e na Praça, porque estão fora da área de teste. As cenas da Vila descarregaram todas ao sair dela: 77 cargas e 77 descargas.
- **O working set do processo não serve para comparar:** durante a carga da cidade inteira o Unity.exe chegou a 15 GB de working set e 42 GB de privado, e o editor carrega Inspector/Undo/AssetDatabase. Os números do Profiler são a medida de conteúdo.
- **No editor as malhas ficam na memória depois que a cena sai** (24.890 malhas no Centro, contra 25.041 antes). No modo Use Asset Database o editor guarda os assets carregados. O ganho na cidade inteira vai depender disso; só a medição com tudo gerado responde.

## Percurso Vila → Centro → Praça do Vento (teleportes em passos; `o12f_vivo.cs`)
- 7 pontos da Vila, Centro (371, 330) e Praça (771, 40): **sempre havia chão** embaixo do jogador, a 0,00–0,02 m (Calcadas, Chao_lago, Quadras_novas_lotes, Asfalto, Campao_grama_terra), e ninguém ficou abaixo de −5 m.
- O jogador foi "segurado" esperando o chão 5 vezes, uma por teleporte. É o comportamento da build.
- **NPCs e carros andando** em cada medição: cerca de 160–170 de 290 NPCs com NavMeshAgent e cerca de 195–200 de 200 carros se moveram entre uma medição e a seguinte.
- **Cap. 1** (`cap1_ini` + `cap1_passo`, log em `o12f_novo/cap1_log.txt`): de 1.1 a 1.3 sem travar. Digo levando pela escadaria, conversa com a Luna e com o Lucas, o cachorro pegou o mandado (1.2, Marreco), o atalho do beco e a pracinha (folhas, sacola, varal).
- **Lojas:** a de pipas entrou e saiu (o cartão abriu); roupas e barbearia, que ficam na Vila, com chão dentro.
- Não houve nenhum erro de carga de cena. Os únicos avisos foram de "carga lenta".

## O que quebrou / ficou ruim
1. **No editor, a carga de uma cena de setor é lenta**: média de 3,9–9 s e máximo de 22,8 s (`Perto_0_1`), contra 0,11–0,14 s na build. O modo Use Asset Database abre a cena pelo AssetDatabase. Com a cidade inteira gerada, o jogador vai ser segurado mais tempo em teleportes; andando, a antecipação de 2,5 s pode não bastar. Não corrigi: precisa de uma decisão (passar a 3–4 cargas ao mesmo tempo só no editor, ou aumentar o anel perto no editor).
2. **Derivados desatualizados:** toda edição na fonte faz o modo automático voltar à cidade inteira até alguém gerar de novo. A geração incremental (passo 4 da auditoria) não foi feita. O teste da Vila levou 9,7 min; a cidade inteira deve levar de 25 a 40 min.
3. Disco: o teste ocupa 0,86 GB. A estimativa para a cidade inteira é de 6–10 GB.

## Falta
- **Gerar a cidade inteira** depois do O12A. Rodar `GeradorCidade.Gerar(null, false)` (ou pelo menu) com a trava e fora do Play, e medir de novo com o `tools/ue/rs/o12f_medir.cs`.
- Decidir o item 1 (carga lenta no editor).

## Estado ao terminar
- Play parado.
- Save do Eduardo devolvido e conferido com `cmp` (md5 5e2f9d40…).
- Trava solta.
- Os derivados do teste da Vila **continuam ativos**: o próximo Play abre o núcleo com a Vila em setores. Para voltar a como era, use o menu Pipa Verse › Cidade › Play com a cidade inteira, ou › Apagar derivados.
- Scripts de teste em `tools/ue/rs/o12f_*.cs`.

---

## 13/11/2026: cidade inteira gerada

Fonte usada: a ReeloCity final, com o O12A (colisores), o O12G (82 prédios + 4 mansões low poly) e o O12I (278 casas da Vila); md5
`129d897c…`, igual antes e depois da geração.

- **Geração:** de 10:49:49 a 11:13:31, **23,5 min** numa chamada só (`tools/ue/rs/o12f_gerar_cidade.cs`), fora do Play. **1.085 cenas**:
  863 perto (células de 50 m) e 222 médio (blocos de 2×2, 27.199 cópias do LOD mais simples), sem anel longe. Foram movidas 14.242 subárvores,
  com 69.689 renderizadores e 18.883 colisores. **O núcleo ficou com 805 renderizadores e 3.434 colisores.** O que ficou no núcleo: maior que
  160 m (86), ElevadorTorre (72), objeto de rua da tabela (51), componente extra (34), Quadra_piso e crate_1.
- **Memória do editor durante a geração** (Unity.exe, a cada 30 s em `o12f_novo/mem_geracao.txt`): pico de working set de 10,7 GB e de
  privado de 18,1 GB, que foi o valor de partida (durante a geração ficou entre 14 e 16 GB). Ficou longe do limite de 25 GB.
- **Disco:** `Assets/PipaVerse/Gerado` = 1,5 GB.
- **Modo automático:** "cidade em pedaços (núcleo + setores) — derivados em dia (gerados 13/11/2026 11:13, 1085 cenas)". No log do Play
  aparece `[Cidade] Play pelo núcleo gerado` e `[Setores] 863 células, 1085 cenas de setor (anéis: perto 863, médio 222, longe 0)`, com a
  cena ativa `Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity`. A linha "[Carga] ReeloCity inteira" que também está no log é de antes
  da geração (linha 8316 do Editor.log, de outra sessão; a deste Play é a 100446).
- **Entrada curta no Play** (save de teste, sem_gravar; depois o save do Eduardo foi devolvido e conferido com `cmp`, 5e2f9d40…), no spawn da Vila (4; 56,5),
  cerca de 2,5 min depois de entrar:

| Spawn da Vila | Cidade inteira (12/11) | Só a Vila em setores (12/11) | **Cidade inteira em setores (13/11)** |
|---|---:|---:|---:|
| Profiler alocado | 5.515 MB | 5.088 MB | **3.117 MB (−43%)** |
| Profiler reservado | 9.804 MB | 9.719 MB | **6.251 MB** |
| Memória gráfica | 3.941 MB | 3.514 MB | **1.793 MB (−55%)** |
| Objetos nas cenas | 128.687 | 109.888 | **51.996** |
| Renderizadores carregados | 91.946 | 81.094 | **25.572** |
| Colisores carregados | 33.688 | 30.332 | **7.600** |
| Malhas / texturas / materiais na memória | 24.545 / 2.785 / 3.903 | 26.556 / 2.619 / 3.574 | **5.235 / 2.138 / 1.700** |
| Cenário (malhas+texturas, StreamingSetores) | — | núcleo 2.226+657 | **núcleo 166+538, perto 336+237, médio 22+2** |

  Na entrada vieram 14 cenas perto e 7 médio (21 cargas, média de 6,6 s, máximo de 35,6 s em `Perto_-1_2`). O jogador foi segurado 1 vez e
  depois ficou com chão embaixo (Calcadas, 0,00 m). Os NPCs (152 de 169) e os carros (187 de 188) estavam andando. O Unity.exe estava com 11,3 GB
  de working set e 15,6 GB privados (o editor já partia de cerca de 9 GB).
  - A comparação não é exata: a cena-fonte de 13/11 já está mais leve (low poly e colisores do O12A/O12G/O12I), então parte da queda vem dessas tarefas.
  - O "antes" de 13/11 com a cidade inteira não foi medido de novo (seria preciso um Play da cidade inteira, que derruba o editor).

**Ainda em aberto:**
- A carga de cada cena no editor é lenta: média de 6,6 s, máximo de 35,6 s.
- Não há geração incremental: toda edição na fonte faz o modo automático voltar à cidade inteira até gerar de novo (cerca de 24 min).
- Nesta entrada não refiz o percurso, o Cap. 1 nem as lojas; isso foi provado em 12/11 com a Vila.

Ao terminar: Play parado, save devolvido, trava solta.

## 13/11/2026, 2ª geração (a fonte mudou: sessão f7 + O12G divisas)

- **Fonte:** md5 `c6f95043…`, igual antes e depois. **Tempo:** de 13:22:11 a 13:46:41, **23,7 min**, fora do Play.
- **1.085 cenas:** 863 perto e 222 médio. Foram 14.193 subárvores, com 69.640 renderizadores e 18.834 colisores movidos. O núcleo ficou com 805
  renderizadores e 3.434 colisores.
- **Memória do editor na geração:** pico de 9,9 GB de working set e 17,4 GB privados.
- **Modo automático:** "derivados em dia (gerados 13/11/2026 13:45, 1085 cenas)". O log deste Play, lido a partir da linha gravada antes de
  entrar, mostra só `[Cidade] Play pelo núcleo gerado (cidade em pedaços)` e `[Setores] 863 células, 1085 cenas de setor`; nenhum
  "ReeloCity inteira".
- **Spawn da Vila, cerca de 3 min depois de entrar:**
  - Profiler: **alocado 3.684 MB**, reservado 6.913 MB, **gráfico 2.021 MB**.
  - Carregado: 65.604 objetos, 29.275 renderizadores e 7.825 colisores; 14 cenas perto e 7 médio.
  - Cargas: média de 5,9 s, máximo de 34,8 s. O jogador foi segurado 1 vez e depois teve chão embaixo (Calcadas, 0,00 m).
  - NPCs (151 de 164) e carros (185 de 189) andando.
  - Unity.exe: 9,9 GB de working set e 16,0 GB privados.
  - Pela manhã o mesmo ponto deu 3.117 MB alocados e 1.793 MB gráficos. A diferença é a hora em que medi (mais NPCs e roupas montados aos 3 min) e a cena de hoje.
- Ao terminar: Play parado, save do Eduardo devolvido e conferido com `cmp` (5e2f9d40…), trava solta.

## 13/11/2026 (tarde): correção do cache de malhas, preparada fora do Assets (ainda não aplicada)

**Defeito, achado pelo coordenador:** `Gerado/MalhasSetor/<guid>_<fileID>.asset` era reaproveitado sem conferir se o modelo de origem tinha mudado. Por isso os 9 prédios
encolhidos ficaram com o LOD1 velho nos setores (o 117_kelowna aparecia com 24,5 m de fundo em vez da caixa de 12 m).

**Correção** (em `CidadeSetoresCenas.ExtrairMalhasDeModelo`, feita pelo `portar.py` para continuar reaplicável):
- O nome do cache agora leva a versão do artefato importado: `<guid>_<fileID>_v<AssetDatabase.GetAssetDependencyHash(modelo), 16 hex>.asset`.
  Esse hash muda quando muda o arquivo .glb/.fbx, o .meta ou o importador.
- Modelo mudou → o nome não existe → a cópia é refeita a partir da malha atual.
- As versões velhas da mesma malha são apagadas: tanto o nome antigo sem versão quanto qualquer `_v` diferente.
- O relatório da geração passa a dizer quantas cópias foram reaproveitadas na mesma versão e quantas versões velhas foram apagadas.
- Na primeira geração depois da correção, todas as malhas são refeitas, porque os nomes antigos não têm versão. A geração deve levar alguns minutos a mais.

O ColisorSo, o PisosCelula, o PlantasCelula e o Distante já eram refeitos a cada geração; não há outro cache que se reaproveite sem conferir a versão.

**Situação dos arquivos:**
- Cópia datada dos arquivos de antes: `tools/agentes_2026-11-12/o12f_antes/2026-11-13/`.
- Arquivo novo: `tools/agentes_2026-11-12/o12f_novo/Cidade/CidadeSetoresCenas.cs`. É o único que muda; os outros 5 são iguais aos do Assets.
- Compilação fora do editor, com o Assembly-CSharp-Editor no lugar do arquivo do Assets: **errors 0**.
- **Falta:** com a trava, copiar o arquivo para `Assets/PipaVerse/Editor/Cidade/`, compilar no Unity e gerar a cidade inteira depois da troca final do O12G.

## 13/11/2026, 3ª geração, com a correção do cache aplicada

- `CidadeSetoresCenas.cs` novo copiado para o Assets e compilado no Unity (a DLL do editor já tem o código novo).
- **Fonte:** md5 `8f38cea1…` (com a troca final do O12G), igual antes e depois.
- **Geração:** de 16:27:55 a 16:53:06, **25,0 min**, **1.085 cenas** (863 perto, 222 médio). O núcleo ficou com 805 renderizadores e 3.434 colisores.
- **Cache de malhas:** 5.619 malhas, **5.619 refeitas e 0 reaproveitadas** (como esperado, porque os nomes antigos não tinham versão). Foram apagadas **5.545 versões velhas**.
  Sobraram 35 arquivos sem versão em `Gerado/MalhasSetor`, de malhas que nenhuma subárvore usa mais. Nenhuma cena os referencia e eles são apagados
  junto com "Apagar derivados".
- **117_kelowna nos setores:** visual com **14,5 m de fundo** (25,8 × 44,9 × 14,5 m em `Perto_4_5`). O LOD1 também está certo: 25,0 × 42,3 × 14,5 m
  e 25,0 × 42,8 × 12,0 m, nas cenas `Perto_4_5` e `Medio_2_2`. Antes ele dava 24,5 m de fundo. As malhas são as novas `_v…`.
- **Memória do editor na geração:** pico de 13,0 GB de working set e 17,0 GB privados.
- **Play:** o log deste Play mostra só `[Cidade] Play pelo núcleo gerado (cidade em pedaços)` e `[Setores] 863 células, 1085 cenas`. No spawn da Vila,
  cerca de 2,5 min depois de entrar:
  - Profiler: **alocado 3.618 MB**, reservado 5.229 MB, **gráfico 2.226 MB**.
  - Carregado: 65.480 objetos, 29.190 renderizadores e 7.726 colisores; 14 cenas perto e 7 médio.
  - Cargas mais rápidas desta vez: média de 2,85 s e máximo de 6,2 s. O jogador foi segurado 1 vez e depois teve chão embaixo (Calcadas).
  - NPCs (152 de 164) e carros (178 de 189) andando.
  - Unity.exe: 14,1 GB de working set e 17,3 GB privados.
- Ao terminar: Play parado, save do Eduardo devolvido e conferido com `cmp` (5e2f9d40…), trava solta.
