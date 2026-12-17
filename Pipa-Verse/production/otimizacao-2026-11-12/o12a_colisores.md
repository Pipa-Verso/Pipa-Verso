# O12A — Colisores (agente o12a, 12/11/2026)

## Situação: NÃO APLICADO. A cena ReeloCity.unity não foi tocada.

Não consegui pegar a trava do Unity de 13:43 às 16:52. Ela passou por t18, t35, t14, o12d e o12c. Às 16:52 o o12c segurava a
trava com o editor travado ("sem responder desde ~15:56"). A minha espera pela trava foi encerrada pelo Claude Code por
**falta de memória no PC** e não foi religada. Nenhum script rodou no editor, não houve Play e não fiz cópia da cena.
**O O12F pode gerar as cenas a partir da ReeloCity atual: ela está como estava.**

## O que ficou pronto (fora do Assets, nada compilado no projeto)

| Arquivo | Para quê |
|---|---|
| `tools/ue/rs/o12a_colisores.cs` | Script de editor (rs.sh). `MODO="listar"`: classifica cada MeshCollider e grava `tools/agentes_2026-11-12/o12a/lista_listar.tsv` e `resumo_listar.txt`, com a contagem por motivo e por categoria e os triângulos de colisão antes/depois. `MODO="aplicar"`: troca e grava a cena. Recusa rodar em Play e recusa aplicar se a cena tiver mudança não gravada (de outro agente). |
| `tools/ue/rs/o12a_medir_play.cs` | Medição no Play: nº de MeshCollider e BoxCollider, tri e MB das malhas de colisão (`Profiler.GetRuntimeMemorySizeLong`), memória alocada/reservada e contadores "Physics/Total Used Memory". |
| `tools/ue/rs/o12a_teste_paredes.cs` | Prova no Play. Em Vila, Laje Nova, Centro e Praça: põe o jogador diante de até 6 caixas trocadas e anda contra elas (`Jogo.DirTeste`). Confere que ele não entrou na caixa, não atravessou e não caiu. Depois anda 4 s em 4 direções e conta quedas. O resultado vai para `o12a/teste_paredes.txt`. |

### Regras do classificador (o que ele troca e o que mantém)
- **Mantém a malha exata quando o colisor é:**
  - trigger, convexo, ou tem Rigidbody acima;
  - de um objeto com script (no objeto, acima ou abaixo);
  - referenciado por campo de script (varre todos os MonoBehaviours, por exemplo `PortaAutomatica.folhaEsq`);
  - de um nome que os scripts procuram (Collider_Frente_Vidro, ColisorNav, Quadra_piso_tabelas, crate_1, EscadasLaje, DegrausPedra, ChaoIrregular, Trave_1/2, prateleira_*, …);
  - de um objeto de rua da `TabelaObjetosRua` (a `FraturaProcedural.MalhaOriginal` lê a malha do MeshCollider quando o objeto está no static batch);
  - "Combined Mesh";
  - de um nome de chão, rua, calçada, rampa, escada, telhado, laje, terreno, muro, porta ou vidro, ou de um interior ou loja;
  - de uma malha com piso abaixo do topo, com mais de 1 m² virado para cima (o box levantaria o piso);
  - de uma forma em L, vazada ou diagonal (cobertura projetada baixa: o box encheria o vazio);
  - de um objeto inclinado, com escala negativa ou com menos de 24 tri.
- **Troca por BoxCollider** (no mesmo GameObject: o nome, a camada e o material físico continuam iguais, então chuva, sons e câmera que leem o nome seguem iguais):
  - peça pequena (≤ 1,6 m);
  - parede ou placa fina com boa cobertura;
  - caixa cheia (cobertura ≥ 0,6 nos dois lados).
- **Remove sem trocar:**
  - colisor de LOD1+ quando o LOD0 do mesmo LODGroup já tem colisor;
  - malha repetida no mesmo objeto.
- O NavMesh é assado (`NavMeshBairros.cs`) e não é reassado. Os cabos e postes da pipa vêm de `Resources/obstaculos_pipa.bytes`, não dos colisores.

## O que falta (na ordem)
1. Com a trava livre e o editor estável: rodar `o12a_colisores.cs` em "listar" e conferir na lista os números e as amostras de cada categoria.
2. Copiar `ReeloCity.unity` (+ .meta) para `tools/agentes_2026-11-12/o12a_antes/`. Medir ANTES no Play com `o12a_medir_play.cs`, usando o save de teste, `sem_gravar.cs` e o save do Eduardo copiado e devolvido com `cmp`.
3. Trocar `MODO` para "aplicar" e rodar fora do Play. A lista sai em `lista_aplicar.tsv`.
4. Fazer a prova no Play:
   - `o12a_medir_play.cs` (DEPOIS) e `o12a_teste_paredes.cs`;
   - subir escada;
   - entrar na Reelo Pipas (`a9_ir_loja.cs`);
   - ver NPCs e carros andando.
5. Registrar os números aqui e avisar o O12F e a próxima sessão da fila.

Números antes/depois: ainda não medidos (nada rodou).

## Atualização 17:37
O coordenador mandou retomar. Às 17:37 a trava estava com o **o12f** (desde 17:24, "pôr scripts do gerador e compilar"). Fiquei
sondando a trava a cada 25 s com `mkdir`, mas a sessão me mandou entregar o relatório antes de a trava ficar livre. Parei a
sonda antes de sair, para não deixar uma trava presa no meu nome: a trava continua com o o12f.
**O roteiro 1→5 ainda não começou e a ReeloCity está intocada.** Para retomar basta religar o o12a; os três scripts estão prontos.

## Atualização 20:35 — listagem feita; o Unity caiu no Play ANTES (aplicação NÃO feita)

**Situação:** a cena **ReeloCity.unity continua intocada** (md5 068690a2…, igual à cópia em `tools/agentes_2026-11-12/o12a_antes/`).
O save do Eduardo foi devolvido e conferido com `cmp` (md5 5e2f9d40…). O modo de Play voltou a "Automático". A trava foi solta.

**O que aconteceu, em ordem:**
1. **Listar (feito, 4 versões do classificador).** Resultado final em `tools/agentes_2026-11-12/o12a/lista_listar.tsv` e `resumo_listar.txt`.
2. **Cópia da cena (feita):** `tools/agentes_2026-11-12/o12a_antes/ReeloCity.unity` e o `.meta`.
3. **Play ANTES com a cidade inteira:** às 20:23 o editor **caiu** durante a carga da cidade, logo depois de "PovoarCidade: 35528 ms".
   O despejo do crash está em `%LOCALAPPDATA%/Temp/Unity/Editor/Crashes/Crash_2026-11-12_232329468`. O mais provável é falta de
   memória: segundo o relatório do O12F, a cidade inteira passa de 15 GB de working set no editor.
   **O Unity está fechado agora.** Não o abri de novo por conta própria.
4. Aplicar e medir DEPOIS: não feitos (o editor não está aberto).

### Números da listagem (medidos no editor, cena aberta fora do Play)
| | Antes | Depois de aplicar (previsto) |
|---|---:|---:|
| MeshColliders | 24.456 | **19.049** (−5.407) |
| BoxColliders novos | – | 5.407 objetos, com 2.185 caixas únicas + 3.222 caixas em 895 objetos de várias peças |
| Malhas distintas de colisão | 13.603 (12,01 M tri) | **9.667 (10,70 M tri)**, −1,31 M tri (−11%) |
| Tri de colisão somando todos os usos | 38,4 M | 32,9 M |

**Trocados por categoria (objetos / tri somando os usos):**
| Categoria | Objetos | Tri |
|---|---:|---:|
| casa | 1.222 | 3,18 M |
| prédio | 3.732 | 2,14 M |
| prop | 183 | 0,23 M |
| fachada | 81 | 18 mil |
| grade/ferro | 177 | 8 mil |
| poste | 12 | 3 mil |

**Ficam exatos:**
| Motivo | Objetos |
|---|---:|
| malha < 24 tri | 7.338 |
| chão/rua/escada/porta/vidro (pelo nome) | 2.957 |
| malha com piso abaixo do topo | 2.628 |
| forma vazada/L | 2.507 |
| volume baixo com topo alcançável (casas, lajes, muros grossos) | 1.171 |
| convexo | 904 |
| objeto de rua (fratura) | 637 |
| escala negativa | 366 |
| grande/plataforma (> 8 × 8 m) | 218 |
| script | 105 |
| perto de escada (3 m) | 96 |
| interior | 48 |
| folhagem | 17 |
| caminho MalhaViaria/Patamar | 18 |

**O ganho real é menor que a estimativa da auditoria (−14 M tri).** O que pesa e não pode virar caixa sem quebrar o andar ou o subir:
- chão, ruas, calçadas, lago e pedras: Chao_grama 492 mil, Pedras_lago 359 mil, Calcadas 278 mil, LN_R1_Q* ≈ 50–94 mil cada;
- Estatua_Digo (702 mil, com base onde se pisa);
- os corpos dos prédios e casas com piso ou laje (Predio1, prédios Sketchfab do Centro);
- ferro forjado em volta da casa toda (Praca_Casa1_Fer_forgé 62 mil; CF_Ferro_grade ≈ 11 mil).

Para ganhar mais aqui, o caminho é uma **malha de colisão simplificada** (decimada), não caixas: o chão continua exato onde se
pisa e a estátua e os prédios ficam com 1–5 mil tri. Isso é outra etapa e precisa de decisão.

### Proteções que encontrei na listagem e corrigi antes de aplicar
- O "Patamar_Alto" da Laje Nova (plataforma de 230 × 82 m) ia virar uma caixa. Agora fica exato.
- Os meios-fios curvos (R2_*_Guia, 24 m) ficavam de fora só pelo caminho MalhaViaria. Agora o caminho é conferido.
- As paredes inteiras das casas da Vila (Vila_Casa1_Materiais 5,5 × 6,8 × 7 m) iam virar caixas. A caixa poria o piso da laje na altura
  da mureta, então agora ficam exatas.
- As copas de árvore (leaves 32 mil tri) iam virar cubos sólidos. Agora ficam exatas.
- O nome do pai "CasaNova_Quadras_…" casava com "quadra" e travava as casas inteiras; e a caixa d'água casava com "água". Corrigido.

## Para terminar (precisa do editor aberto, com memória livre)
1. Abrir o Unity. Rodar `tools/ue/rs/o12a_colisores.cs` com `MODO = "aplicar"` (linha 14), fora do Play: ≈ 2 min, abre e grava a
   ReeloCity e volta para a Abertura. A lista sai em `o12a/lista_aplicar.tsv`.
2. Medir no Play. **A cidade inteira no editor derruba o Unity.** Para comparar igual com igual, sugiro o modo do O12F, com os
   mesmos derivados ANTES e DEPOIS. Os derivados do O12F foram gerados da ReeloCity antiga e teriam de ser gerados de novo depois
   da aplicação, então a comparação justa é: ANTES = derivados atuais; DEPOIS = derivados gerados de novo; ou a build.
   Scripts: `o12a_medir_play.cs` (contagem e MB das malhas de colisão, memória) e `o12a_teste_paredes.cs` (anda contra 6 caixas
   trocadas por bairro e em 4 direções; resultado em `o12a/teste_paredes.txt`). Faltam também: escada, loja Reelo Pipas
   (`a9_ir_loja.cs`), NPCs e carros.
3. Avisar o O12F e o O12I: **depois da aplicação, as cenas derivadas têm de ser geradas de novo a partir da ReeloCity.**

Observação: entre 19:50 e 20:05, com a trava em meu nome, alguém gravou .cs no Assets (Jogador.cs, Missao.cs, CicloDiaNoite.cs,
ChuvaClima.cs, …). O editor recompilou várias vezes no meio dos meus comandos.

## 13/11 — Colisão simplificada (decisão do coordenador): PREPARADA, falta rodar com a trava

O que foi feito, todo fora do Assets e sem a trava: nada foi rodado no editor e a ReeloCity continua intocada.

### O que o script faz agora (`tools/ue/rs/o12a_colisores.cs`)
O modo é lido de `tools/agentes_2026-11-12/o12a/modo.txt`: `listar`, `simplificar` ou `aplicar`.
O script tem de rodar com **`tools/ue/rs/o12a_rs.sh`**, que acrescenta a referência ao UnityMeshSimplifier.

1. **Candidatas.** São as peças que ficam com a forma exata e têm ≥ 5.000 tri:
   - chão, rua, calçada, escada, laje e porta pelo nome;
   - malhas com piso;
   - formas vazadas;
   - volumes com topo alcançável;
   - plataformas;
   - peças perto de escada, folhagem, escala negativa e inclinadas.

   Ficam de fora, como antes: trigger, convexo, script, referência de script, nome procurado por script, objeto de rua (fratura) e
   interior de loja. Pela lista de 12/11 são **338 malhas distintas, com 7,83 M tri** dos 10,7 M que ficariam.
2. **Simplificação.** Para cada malha distinta:
   - solda os vértices a 0,5 mm;
   - simplifica com o UnityMeshSimplifier, sem UV, com as **bordas presas**;
   - tenta 8%, 15%, 25%, 40% e 60% dos triângulos, nessa ordem.
3. **Prova de que a superfície não saiu do lugar.** Raios paralelos aos 3 eixos (para baixo/cima e nos 4 lados) numa grade de
   ≤ 25 cm no mundo, com ≥ 40 raios por lado, cruzam a malha original e a simplificada. **Todo cruzamento de uma tem de ter um da
   outra a ≤ 2 cm.** Tolerância: até 0,3% de raios fora (quina em que o raio raspa) e no máximo 0,05% com mais de 6 cm.
   Se nenhuma razão passa, **a malha fica como está.**
4. **Gravação.** A malha nova vai para `Assets/PipaVerse/Otimizado/ColisaoO12A/<guid>_<localId>.asset` (só posições e triângulos,
   marcada como não legível). A decisão de cada malha vai para `o12a/simplificar.tsv`, então dá para retomar em várias chamadas
   (8 min cada).
5. **Aplicar.** Faz numa vez só as caixas (já prontas) e troca o `sharedMesh` dos MeshColliders pela malha simplificada, no mesmo
   objeto: o nome, a camada e o material físico não mudam. A lista sai em `o12a/simplificadas_aplicadas.tsv`.
   Se faltar algum arquivo, o script não grava a cena.

### Conferências feitas sem o Unity
- **Compilação:** compilei os 4 scripts contra as DLLs do Unity 6000.3.25f1 e do projeto, com `dotnet build`: 0 erros.
- **Teste do simplificador e da prova com malhas sintéticas** (rodado fora do Unity):

| Malha de teste | Tri antes → depois | Fora (amostras) | Pior altura num ponto sorteado |
|---|---|---:|---:|
| Chão com meio-fio de 15 cm (180 mil tri) | 180 mil → 72 mil (40%) | 0,14% | 0,02 cm |
| Escada 17 × 28 cm (80 mil) | 80 mil → 6,4 mil (8%) | 0% | 0,00 cm |
| Chão ondulado 2 cm (125 mil) | 125 mil → 10 mil (8%) | 0% | 0,56 cm |
| Chão áspero aleatório de 5 cm (80 mil) | 80 mil → 32 mil (40%) | 0,23% | 2,34 cm |

O pior caso é o chão áspero de 5 cm: um ponto ficou 0,34 cm além dos 2 cm. Isso fica abaixo da folga do CharacterController.

### Provas no Play (novas)
- `tools/ue/rs/o12a_teste_chao.cs`: até 15 colisores simplificados por bairro (Vila, Laje Nova, Centro e Praça). Uma cópia
  temporária com a malha original vai 5 km para baixo e é apagada no fim. Raios iguais nas duas (64 de cima para baixo e 72 na
  horizontal por colisor) medem a diferença; o alvo é ≤ 2 cm. O resultado sai em `o12a/teste_chao.txt`.
- `o12a_teste_paredes.cs` agora testa também as caixas dos objetos de várias peças.

### Roteiro com a trava (quando o coordenador passar a trava)
1. Rodar `echo simplificar > tools/agentes_2026-11-12/o12a/modo.txt` e depois
   `bash tools/ue/rs/o12a_rs.sh o12a_colisores.cs 900`, repetindo até "faltam 0". Estimativa: 1 a 3 chamadas de ~8–10 min;
   cada uma abre a ReeloCity (~1 min).
2. Rodar `listar` para ver os números finais previstos.
3. Play ANTES **por setores**, com o modo "sempre setores": `o12a_medir_play.cs`.
4. Gravar `aplicar` em modo.txt e rodar `o12a_colisores.cs`, fora do Play: grava a cena.
5. **Gerar os derivados de novo** (O12F, `GeradorCidade`). Sem isso o Play por setores ainda mostra os colisores antigos, e o
   modo automático cai na cidade inteira, que derruba o editor.
6. Play DEPOIS por setores: `o12a_medir_play.cs`, `o12a_teste_paredes.cs` e `o12a_teste_chao.cs` nos 4 bairros, mais escada e
   loja. Depois: devolver o save com `cmp`, voltar o modo, soltar a trava e registrar aqui.

Para desfazer: voltar `tools/agentes_2026-11-12/o12a_antes/ReeloCity.unity` e apagar `Assets/PipaVerse/Otimizado/ColisaoO12A/`.

## 13/11 10:20 — APLICADO na ReeloCity (fora do Play). Falta a prova no Play por setores

Por ordem do coordenador, não houve Play: sem os derivados da cidade inteira, o modo automático carrega a ReeloCity inteira e
derruba o editor.

**Cópias e estado do editor**
- A cena mudou desde 12/11 (md5 068690a2 → 7f301c8b; outra sessão gravou às 08:35). Por isso fiz uma cópia nova antes de mexer:
  `tools/agentes_2026-11-12/o12a_antes/2026-11-13/ReeloCity.unity` (+ .meta), md5 7f301c8b.
- Cena gravada: md5 42eb7591, 181,9 MB. Editor deixado fora do Play, na Abertura, sem mudança pendente, modo de Play "Automático".
  Trava solta às 10:20.

**Números, conferidos lendo de novo a cena gravada**

| | ANTES (13/11, cena 7f301c8b) | DEPOIS (gravada) |
|---|---:|---:|
| MeshColliders | 24.438 | **19.031** (−5.407) |
| BoxColliders novos | – | 5.407 objetos: 2.185 com uma caixa, 895 com várias (3.222 caixas) |
| Malhas distintas de colisão | 13.585 (**11,98 M tri**) | 9.649 (**9,89 M tri**), **−2,09 M (−17%)** |
| Tri de colisão somando todos os usos | 38,39 M | 31,66 M |
| Colisão simplificada | – | 40 malhas, 1,47 M → 0,69 M tri, em 155 MeshColliders |

Como referência, a listagem de 12/11 deu 24.456 MeshColliders e 12,01 M tri.
As malhas novas estão em `Assets/PipaVerse/Otimizado/ColisaoO12A/` (40 arquivos, 18 MB).
Listas: `o12a/lista_aplicar_2026-11-13.tsv`, `o12a/simplificadas_aplicadas.tsv` e `o12a/simplificar.tsv` (decisão de cada malha).

**Colisão simplificada: aceitas e recusadas**
- **Aceitas (40 malhas)**, entre elas:
  - Chao_grama_cidade: 492 mil → 197 mil;
  - Chao_lago_margem: 139 mil → 83 mil;
  - Preenchimento_frestas: 135 mil → 81 mil;
  - Chao_lago: 59 mil → 35 mil;
  - um prédio de esquina de 73 mil → 29 mil;
  - Patamar (4,5 mil).
- **Todas passaram a prova de raios dos 3 eixos:** superfície no mesmo lugar, a ≤ 2 cm na perpendicular, com ≤ 0,3% de raios de
  quina e ≤ 0,05% acima de 6 cm.
- **Recusadas (305 malhas, 6,1 M tri) ficaram como estavam**, porque a simplificação mudava a superfície além dos 2 cm ou não
  conseguia reduzir:
  - Estatua_Digo (702 mil);
  - Pedras_lago (359 mil);
  - as ruas LN_R1_Q*_COL;
  - R1_MalhaViaria_Calcadas (278 mil);
  - os prédios Sketchfab do Centro;
  - o ferro forjado.
- **Por que as ruas e calçadas não reduzem:** analisei duas fora do Unity (`o12a/LN_R1_Q-1_5_COL.bin` e `R1_MalhaViaria_Calcadas.bin`).
  - São feitas de milhares de pedaços soltos (bordas por todo lado). O simplificador para em ~66% e ainda erra 2,9% dos pontos.
  - Soldar a 1 cm ou soltar as bordas piora: até 12% fora.
  - Para estas, o caminho é refazer a malha de colisão do bairro no Blender (junto da tarefa de low poly), não decimar.
- **Duas correções que achei no caminho:**
  - As malhas "_T14dupla" (faces repetidas ao contrário) travavam o simplificador. Agora ele simplifica um lado só e devolve o
    verso no fim.
  - A prova passou a medir a distância na perpendicular da superfície; um raio rasante exagerava o erro.

**Falta (depois que o O12F gerar a cidade inteira em setores com esta cena):**
- Play por setores com `o12a_medir_play.cs` (memória e contagem), `o12a_teste_paredes.cs`, `o12a_teste_chao.cs`, escada e loja,
  sempre com o save de teste e o `cmp`.
- **O O12F e o O12I têm de gerar os derivados de novo a partir desta ReeloCity (md5 42eb7591).**

Para desfazer: voltar `o12a_antes/2026-11-13/ReeloCity.unity` e apagar `Assets/PipaVerse/Otimizado/ColisaoO12A/`.

## 13/11 15:00–15:27 — Prova combinada no Play por setores (O12A + O12I + O12G + O12H)

**Condições.** Um único Play, com a trava passada pelo coordenador. Cena ReeloCity md5 c6f95043, não gravada. Save do Eduardo
copiado; usado o save de teste, com `sem_gravar`. No fim o save foi devolvido e conferido com `cmp` (md5 5e2f9d40…); o de teste
não foi alterado. Log: "Play pelo núcleo gerado (cidade em pedaços) — derivados em dia (13/11 13:45, 1085 cenas)", sem "ReeloCity
inteira". O editor ficou em 9,2–9,7 GB do começo ao fim. Trava solta às 15:27.
Fotos em `production/qa/evidence/o12prova_*.png`. Medidas em `tools/agentes_2026-11-12/o12a/prova_*.txt` e `teste_*_<bairro>.txt`.

### O12A — colisores
| Prova | Vila | Centro | Laje Nova | Praça |
|---|---|---|---|---|
| Andar 4 direções (`o12a_teste_paredes`) | 4/4 OK, sem queda | 4/4 OK | 4/4 OK | 4/4 OK |
| Encostar em caixa trocada | sem caixa elegível (20 carregadas) | 0 caixas (prédios trocados pelo O12G) | **2/2 OK** (parou a 0,34 e 1,14 m da caixa) | 0 (casas trocadas pelo O12I) |
| Chão/parede simplificados × original (`o12a_teste_chao`) | 106/106 raios ≤ 2 cm, pior 0,0 cm | 16/19 (3 raios horizontais de 2–6 cm na quina do asfalto) | 40/40, pior 0,1 cm | nenhum carregado |
| Quadro / tris / batches (ponto do bairro) | 25,2 ms, 2,04 M tri, 3.914 batches | 28,5 ms, 1,22 M, 2.019 | 27,8 ms, 4,42 M, 3.022 | 27,2 ms, 0,76 M, 1.312 |

- **Asfalto simplificado do Centro:** conferido também numa grade de 0,5 m em 160 × 160 m. Em 26.796 pontos a altura é igual à
  da malha original (todos com diferença < 5 mm; pior 0,0 cm), sem ponto de borda.
- **Escada:** subiu a escada de laje da Vila (`Vila_Mapa_EscadasLaje/piso.004_colisor`): **OK, 3,01 m de 2,81 m**, terminou no
  chão.
- **Loja:** entrou na Reelo Pipas: chão firme (piso a 0,02 m), parou no balcão, vendedor presente. Foto `o12prova_loja_reelo_pipas`.
- **Colisores no Play** (`o12a_medir_play`):
  - Vila: 2.810 MeshCollider, 3.875 BoxCollider, 1.652 malhas com 2,19 M tri, **103 MB** de malha de colisão;
  - Praça: 1.235 MeshCollider, 794 malhas com 1,89 M tri, **59 MB**.
  - Physics Used Memory 83–84 MB. Total Used 7,1–7,2 GB no editor.
  - Não há um ANTES no Play por setores (os setores antigos não existem mais). O ANTES é o da cena: 24.438 MeshColliders e
    11,98 M tri distintos.

### O12I — casas novas da Praça
| Prova | Resultado |
|---|---|
| Casas novas perto de (937, 5): flutuando / enterradas | 6 conferidas: 0 / 0 (base a −0,02 m do chão) |
| Jogador andando entre as casas | andou 12,2 m, y fixo em 0,12, no chão. Foto `o12prova_o12i_andando_casas_novas` |
| Quadro (`o12i_quadro`, 120 quadros) | 0,999 M tri, 1.175 batches, 114 setPass; main 25,4 ms, render 2,4 ms, GPU 6,0 ms |
| NPC entrando em porta | **não visto**: 20 portas das casas novas a até 120 m, 45 s vigiando, 16 animados por perto; o mais perto ficou a 9,5 m (motorista). O registro tem 754 portas ("[Lugares] … portas 754"). |

### O12G — prédios do Centro
| Prova | Resultado |
|---|---|
| Encostar no 93_mega | **OK**: parou a 0,34 m da face |
| Encostar no 117_kelowna | Parou na caixa de colisão. **Porém a caixa (25 × 41,7 × **12** m, z 250–262) é metade da profundidade do visual (z 243,8–268,3)**: o jogador fica ~6 m "dentro" do volume desenhado, nas sacadas (foto `o12prova_117_kelowna_encostado`). **A conferir pelo O12G.** |
| Fotos | `o12prova_rua_predios_centro` (rua com prédios low poly e Reelo Bikes), `o12prova_93_mega_rua`, `o12prova_117_kelowna*` (as do 93_mega e do 117 saíram mal enquadradas: a tomada pegou telhado/sacada como chão) |

### O12H — arbustos (tomadas P1–P3, modo antigo × novo, mesmo ponto)
| Tomada | tris antes → depois | plantas tris antes → depois | quadro antes / depois |
|---|---|---|---|
| P1 (3 m) | 20,4 M → 1,77 M | 6,54 M → 39 mil | 28,1 / 27,7 ms |
| P2 (10 m) | 25,0 M → 1,04 M | 10,7 M → 64 mil | 27,2 / 27,5 ms |
| P3 (30 m) | 19,6 M → 1,59 M | 6,83 M → 58 mil | 28,2 / 27,5 ms |

- Contador de plantas: desenhadas 120 / 195 / 245, iguais antes e depois.
- Fotos `o12prova_o12h_P*_antes|depois.png`. A P1 mostra o arbusto florido e as flores vermelhas à direita.
- O tempo de quadro não muda (~27–28 ms em todas as tomadas, com 0,76 M ou 25 M tri): no editor o gargalo é a CPU (main ~25 ms), não os triângulos.

### Pendências e observações
- **"Clique para jogar":** some nas fotos do `o12prova_tour` e do O12H, mas não nas tiradas pela câmera de render
  (`o12prova_foto`: 93_mega_rua, kelowna_rua, loja, casas novas). Nessas a HUD repõe o cartão antes da captura.
- **NPC entrando em porta (O12I):** não observado em 45 s.
- **Caixa do 117_kelowna (O12G):** precisa ser conferida.
