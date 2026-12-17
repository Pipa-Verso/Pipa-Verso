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
