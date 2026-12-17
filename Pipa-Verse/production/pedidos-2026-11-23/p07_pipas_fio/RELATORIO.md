# P07 — pipas de NPC presas nos fios (23/11/2026)

Pedido do Eduardo: "se um NPC deixa a pipa grudar no fio ele precisa tirar ela de lá e voltar a empinar a pipa, e não tirar uma pipa
do nada e voltar a empinar e deixar a que ficou presa no fio; isso gera um looping infinito de perder a pipa no fio, empinar outra e
perder de novo; um monte de pipa fica presa no fio e trava o jogo".

## Situação (24/11, 10:20): correção APLICADA e compilando com 0 erros. Antes × depois medido no Play. Falta a pose/fotos de perto.
- **Aplicado no Assets** (trava do Unity + trava de código; cópias em `tools/pedidos_2026-11-23/p07_pipas_fio/antes/`):
  - `aplicar.py`, 1ª passada, 23/11 23:08;
  - `aplicar2.py`, 24/11 09:21;
  - correção de `Rival.Desenroscando`, 24/11 09:45.
  Depois da queda do PC (00:07), conferi cada arquivo contra a cópia de antes + o patch: todos iguais e inteiros.
- **Pendente:** as fotos de perto do NPC puxando e a medida da pose em todos os quadros (com o corpo Genies posado, Perto()).
  - A rodada `provocado3` de 24/11 não rodou: o Play da cidade leva o Unity a ~11 GB.
  - Com o Blender de outro agente aberto (3,3 GB), a RAM livre cai a 4,2 GB e a vigia cria `.PARAR_MEMORIA`. O meu script de medida se recusa a rodar com esse arquivo.
- O teste "provocado" tem um viés: o enrosco é forçado em cabos de `obstaculos_pipa.bytes` (30/10, anterior à rede do P05). O roteiro de reteste está em `reteste_pos_p05.sh`.

## Medidas no Play (cidade por setores, save de teste, mundo livre, mesmo ponto: turma em (-114; 0,2; 46,6))
| Rodada | Tempo | Enroscos | Presas ao mesmo tempo (máx) | Maior maço num ponto | Presas no fim | Quadro médio / p95 (editor) | PipasEnroscadas.Update |
|---|---|---|---|---|---|---|---|
| **antes** (código antigo, 23/11) | 300 s | 3 (1 no mesmo fio do anterior) | **5** | **4** (mesmo ponto do fio) | **5** (nunca saem) | 36,9 / 50,8 ms | 0,10 → 0,32 ms (cresce com o maço) |
| **depois** (1ª passada, 23/11) | 300 s | 0 no período; 1 (João 2) antes do script começar, **tirada por ele (Soltas=1)** | 0 | 0 | 0 | 39,3 / 56,5 ms | 0,02 ms |
| **depois2** (patch completo, 24/11) | 300 s | **0** | 0 | 0 | 0 | 60,0 / 91,9 ms (*) | 0,000 ms |
(*) Máquina mais carregada nessa hora (Blender de outro agente e Chrome abertos); a própria parte das pipas (`PV.Missao.Pipas`) ficou igual: 0,4–1,6 ms.

**Causa medida dos 3 enroscos "antes":** todos aconteceram em CORTE (`corte=True`): o cortador caçava a linha da vítima pelo céu sem olhar o fio. O corte continuava depois do enrosco, e ele prendia de novo no mesmo fio (2º e 3º enrosco a 1,4 m um do outro).
- Não foi passeio: `passeando=False`, mão a 0,8–1,1 m do posto.
- O gancho ficou a 1,6–22 m da linha planejada.
- Correção: a caçada não vai por cima de poste/fio, e quem está tirando a pipa do fio sai do corte.

**Rodadas provocadas** (enrosco forçado pelo teste em 6 crianças de uma vez, `tools/ue/rs/p07_provocar.cs`):
- **Limite duro:** no máximo **4** de NPC presas ao mesmo tempo. As 2 a mais saíram pelo limite (`TiradasPeloLimite=2`), e em todas as rodadas o fio terminou com **0** presas.
- **Mesma pipa:** o ID do objeto da pipa de cada criança na volta é o mesmo do enrosco (Biel 2 −1864124888, Manu −1186558464, Samuel −543938048, Mel 2 −2026827736, Vitor −1035268016, João −529691096, Alice 462505984, Lívia 2 1384359936). Todas voltaram a `Voando`. Nenhuma pipa nova foi criada.
- **Ciclo:** lamento de 1,2 s com o clipe "frustrado", depois o clipe "recolher" puxando (diag: `anim=recolher`, `PuxadaEm` avança a cada passo). A pipa chega à mão (`Soltas`) ou escapa no caminho e cai, e a criança corre buscar (`SoltasCaindo`, Alice). Depois empina de novo.
- **Defeitos achados no Play e corrigidos:**
  - (a) Descendo pela linha, a pipa batia nos fios de baixo e soltava. Agora engancha no fio de baixo e segue puxando.
  - (b) 2 de 7 crianças ficavam sem lugar no céu para sempre. Agora o lugar é replanejado a 10 m → 6 m → céu livre, de 15 em 15 s.
  - (c) A criança que corria atrás da pipa caída fora do NavMesh ficava presa para sempre (Vitor, > 3 min). Agora vale a desistência de 45 s.
  - (d) Criança fora da tela e longe não recebia o primeiro passo depois do enrosco: ninguém puxava e a cópia saía só pelo abandono de 45 s (`provocado2`: Abandonadas=4). Agora `Desenroscando` já conta antes do 1º passo. Depois da correção (d), Biel 2 (75 m) e Alice (112 m, fora da tela) puxaram em 1,2 s.
- **Pose (23/11, Vitor):** 22 amostras com ombro −32…29°, abdução ≤ 24°, cotovelo ≤ 86°, punho ≤ 51°, todos dentro dos limites de `biomecanica.py`.
  - Na malha deu braço×tronco 10–18 mm e mão×carretel 15,9 mm. **Essas amostras não valem**: o NPC estava fora da tela/longe (Perto()=False, Animator parado: valores idênticos por 9 s), então não era a pose calculada.
  - O script agora só mede com Perto()=True. **FALTA medir de perto** (bloqueado pela memória, acima).

**Por NPC: quantas vezes prendeu e soltou** (contadores do `Rival`, lidos no Play, 23/11 23:10–23:27 e 24/11 09:45–10:00).
- *prendeu* = Enroscos
- *tirou até a mão* = Soltas
- *escapou no caminho e caiu, foi buscar* = SoltasCaindo
- *tirada por fora* = limite de 4 ou abandono de 45 s, antes da correção (d)

| NPC | Rodada | Prendeu | Tirou até a mão | Escapou e caiu | Tirada por fora | Mesma pipa (ID) | Voltou a voar |
|---|---|---|---|---|---|---|---|
| João 2 | natural, 23/11 | 1 | 1 | 0 | 0 | 1550853672 | sim |
| Biel 2 | provocado, 23/11 | 1 | 1 | 0 | 0 | −1864124888 | sim |
| Biel 2 | 2º provocado, 23/11 | 1 | 1 | 0 | 0 | −1864124888 | sim (replanejado) |
| Manu | provocado, 23/11 | 1 | 0 | 1 | 0 | −1186558464 | sim |
| Samuel | provocado, 23/11 | 1 | 0 | 1 | 0 | −543938048 | sim |
| Vitor | provocado, 23/11 | 1 | 0 | 1 | 0 | 2118605864 | preso correndo → defeito (c), corrigido |
| Caio 2 | provocado, 23/11 | 1 | 0 | 0 | 1 (limite) | 1816870400 | não → defeito (b), corrigido |
| Mel 2 | provocado, 23/11 | 1 | 0 | 0 | 1 (limite) | −2026827736 | sim |
| Lívia 2, Vitor, João, Arthur, Miguel, Alice | provocado2, 24/11 | 1 cada | 0 | 0 | 1 cada (2 limite + 4 abandono) | mesmos IDs | sim → defeito (d), corrigido |
| Biel 2 | depois de (d), 24/11 | 1 | 1 | 0 | 0 | 1117908048 | sim |
| Alice | depois de (d), 24/11 | 1 | 0 | 1 | 0 | 462505984 | correndo buscar |
A contagem final, com o código completo e 6 crianças perto do jogador, sai na rodada A (`provocado3`).

**Pipa presa onde não há fio visível (pedido do coordenador, 24/11):**
- A minha correção não depende do conteúdo de `Resources/obstaculos_pipa.bytes`. Ela usa o mesmo `ObstaculosPipa` que o jogo usa para decidir o enrosco (ponto e eixo do gancho, desvio do fio, caçada, passeio, reengate na descida).
- Com o arquivo novo do P05 tudo segue sozinho, sem mudar código.
- A distância de cada gancho ao fio VISÍVEL mais perto fica em `tools/ue/rs/p07_fio_visivel.cs` (roda no Play; resultado em `medidas/fio_visivel.txt`).
- **Ainda não rodou** (memória). Já entra no `reteste_pos_p05.sh`. Os ganchos "antes" a medir: (-70,1; 10,7; 39,5), (29,1; 9,3; 71,6), (28,0; 9,3; 72,5).

## Causa (achada no código)
1. `Pipa.Enroscar` (Pipa.cs): quando a pipa ou a linha encosta num poste/cabo, nasce uma **cópia** pendurada no fio
   (`PipasEnroscadas.Adicionar`) e a pipa original volta **invisível para a mão** do dono (Guardada).
2. `Rival.Update` (Rival.cs): o NPC lamenta `ESPERA_ENROSCOU = 15 s` e faz `k.Lancar(hand)` — solta a pipa "de novo" (para quem vê,
   uma pipa nova saindo do nada) com o **mesmo** alcance/altura/desvio. A linha volta pelo mesmo caminho e prende no **mesmo fio**.
3. `PipasEnroscadas.MAXIMO = 40`: nada tira a cópia de NPC do fio; ela só some quando passam de 40. Daí o maço da foto (dezenas
   no mesmo ponto), cada uma com corpo, rabiola/cauda com física e linha calculados todo quadro perto da câmera.
4. Por que prende mesmo num lugar "conferido": o lugar no céu é conferido (`EspacoPipas.CeuLivre`) uma vez, da mão **do posto**, com
   um tubo de 0,25 m junto da mão (até 2,5 m na ponta). Depois a criança passeia até 1,5 m em volta do posto (`PassearEmpinadores`)
   e a pipa faz vaivém de ±5 m — **hipótese** (a medir na rodada "antes", que registra em cada enrosco se estava passeando, a que
   distância a mão estava do posto e a que distância o gancho ficou da linha planejada).

Não é regressão das otimizações O12: `ESPERA_ENROSCOU` e `MAXIMO = 40` entraram no git em `ec0e29d3b` (04/11, código de 30/10);
a única mudança depois em `PipasEnroscadas.cs` foi `8c8f431d0` (18/11, T1: descarregar longe), que não mexe no laço.

## Correção (preparada; aplicar com a trava)
`tools/pedidos_2026-11-23/p07_pipas_fio/aplicar.py` — edições pontuais com âncora única, cópia datada em `antes/`.
- **`Scripts/PipaDesenroscar.cs` (NOVO, `partial class Pipa`, nenhum MonoBehaviour):** `PuxarPeloDono(mao, dt, vel)`.
  Pendurada pela linha: puxando, a linha encurta e a pipa sobe até o cabo; depois a linha passa por cima do cabo e o nó vem descendo
  pela linha até a mão. Presa pela rabiola: a rabiola desenrola e a pipa vem. A linha desenhada vai da mão do NPC até o nó.
- **`Rival.cs`:** no lugar dos 15 s + pipa nova, `PassoDesenroscar`: 1,2 s de lamento ("frustrado"), depois puxa (trancos no ritmo do
  braço, até 4 m/s, clipe "recolher") a **mesma** pipa. Chegou na mão: a cópia sai do fio e a pipa dele (o mesmo objeto, mesmo
  modelo/cor) volta a voar. Se em 40 s não sair, a cópia sai do fio antes de ele empinar de novo (desistência). Contadores por NPC:
  `Enroscos`, `Soltas`, `Desistencias`, `TiradasPorFora`, `DesviosDeFio`.
  Desvio do fio: a cada 0,25 s, linha ou pipa a menos de 1,5 m de poste/cabo = a pipa vai 6 m para o lado contrário ao fio (e um
  pouco para cima) por 3 s.
- **`EmpinarComoJogador.cs`:** puxando do fio, o carretel aparece e a pose calculada é a de recolher (a mesma do jogador).
- **`Demo/Missao.cs`:** depois de tirar a pipa do fio, lugar novo no céu (`EspacoPipas.EscolherAosPoucos`, aos poucos, com a folga das
  vizinhas) com a linha a ≥ 10 m do ponto em que prendeu e livre de prédio/árvore/poste/fio; sem lugar assim ele não solta (fica
  olhando, contado em `SemCeuDepoisDoFio`). O passeio não escolhe ponto em que a linha da mão nova até a pipa passe a < 0,9 m de fio.
  Quem está tirando a pipa do fio não é descarregado nem parado fora da tela.
- **`Demo/EspacoPipas.cs`:** `EscolherAosPoucos(..., evitar)` e `LONGE_DO_FIO_PRESO = 10 m`.
- **`PipasEnroscadas.cs`:** limite duro **MAXIMO_NPC = 4** pipas de NPC no fio ao mesmo tempo (passou, a mais velha sai e o dono volta
  a empinar) e **MAXIMO = 8** no total (era 40); a de NPC sem ninguém puxando há 45 s sai do fio (dono longe, chuva, foi para casa);
  marcador de perfil `PV.PipasEnroscadas`; contadores `TotalPresas`, `MaiorNumero`, `TiradasPeloLimite`, `TiradasAbandonadas`.
- **`Pipa.cs`:** 3 linhas (a cópia herda `donoNpc`; a linha da enroscada vai até a mão de quem puxa).

**Por que N = 4 de NPC (8 no total):** com a correção a pipa de NPC só fica no fio enquanto o dono a puxa (~5–15 s). Quatro ao mesmo
tempo já é mais do que o jogador vê junto numa turma; o custo de cada uma (corpo + rabiola/cauda com física + linha) será medido na
rodada e posto aqui. As 4 do jogador cobrem as que esperam resgate no pé do poste / réu.

Compilação a seco (csc do Unity 6000.3.25f1 com o mesmo `Assembly-CSharp.rsp` do projeto e os 6 arquivos alterados + o novo):
**0 erros, 0 avisos nos arquivos do P07**.

**Reconferido às 15:08 (pedido do coordenador):** os 6 arquivos no disco têm data anterior ao preparo (Pipa.cs 12:19,
PipasEnroscadas 11:50, EmpinarComoJogador 11:22, EspacoPipas 10:34, Missao/Rival 05:55). O ensaio numa cópia fora do Assets
(`seco/`, gerada do disco de agora) casou as 20 âncoras, cada uma uma vez só. A recompilação a seco usou o `Assembly-CSharp.rsp`
mais novo do projeto (14:54, já com o código do P06 e das outras sessões): **0 erros, nenhum aviso nos arquivos do P07**.
O patch continua valendo sem mudança.

**15:30 (pedido do coordenador, sem Unity):**
- **Caminho da descida:** a cada passo, o nó e o corpo da pipa pendurada (raio de 0,35 m) são conferidos contra o cenário
  (`Linecast`/`CheckSphere`) e contra os outros fios e postes (`ObstaculosPipa`). O cabo de onde ela saiu só deixa de ser ignorado
  depois de 1 m. Se algo bloquear, nada atravessa: a pipa escapa da linha ali e cai solta, a MESMA pipa
  (`Pipa.SoltarDoFioPara`, pousando sem entrar em nada). O NPC corre e pega como a pipa cortada. Isso conta em `SoltasCaindo`.
- **Pose:** o código não cria pose nova. Quem puxa usa a pose calculada de recolher do jogador (`pose_recolher_pipa`) e o clipe
  "recolher". Os trancos mudam só a velocidade da linha, não o braço. O `p07_medir.cs` mede, a cada 0,25 s da puxada fotografada:
  - ombro (flexão/abdução), cotovelo e punho dos dois lados, com os limites de `biomecanica.py`;
  - a torção dos ossos *Twist* contra a bindpose (≤ 36°);
  - na MALHA, braço dentro do tronco e mão dentro do carretel (≤ 8 mm).
  `biomecanica.py` só roda no Blender, por isso a conta é a mesma geometria, refeita em C#.
- **Fotos:** no enquadramento da foto dele, da rua/calçada, olhando o fio de baixo (~50°), sem nada na frente
  (`PontoDaRua`).
- Recompilado a seco: jogo **0 erros**; `p07_medir.cs` contra a dll de teste: **0 erros**.

## Prova no Play (A FAZER na vaga)
Roteiro, com `tools/.PARAR_MEMORIA` conferido antes de cada passo e RAM ≥ 6 GB:
1. `bash save.sh guardar` (save do Eduardo, md5 5e2f9d40…).
2. Play por setores, `db_entrar_cidade.cs`, `db_modo_livre.cs`.
3. **Antes** (código atual): `bash rodar.sh "antes|300"` — 5 min no ponto com mais linhas planejadas perto de fio (gravado em
   `medidas/ponto.txt`). Série a cada 10 s: presas no fio, de NPC, maior maço, enroscos, ms do quadro e p95, ms da PipasEnroscadas,
   ms de `PV.Missao.Pipas`; cada enrosco com o diagnóstico da causa. Foto do maço como o jogador vê.
4. Sair do Play, `python aplicar.py`, compilar com 0 erros.
5. **Depois**: Play de novo, mesmo ponto, `bash rodar.sh "depois|300"`. Fotos do NPC puxando a pipa do fio (2 fases) e dela voltando
   a voar; foto do fio no fim.
6. `bash save.sh devolver` (cmp + md5), sair do Play, soltar a trava, tirar P07 da fila.

## Skills usadas
- `engineering:debug`: roteiro reproduzir → isolar → diagnosticar → corrigir. Isolou o caminho `Pipa.Enroscar` → `PipasEnroscadas` →
  `Rival` (15 s + `Lancar` no mesmo lugar) como causa raiz; o "por que prende de novo" fica como hipótese até a medição.
- `bug-report`: registro em `production/qa/bugs/BUG-P07-2026-11-23.md` (S2, P1).
- `3d-games`: formas simples para colisão e consultas baratas — o desvio usa o mesmo teste segmento × trechos de cabo em grade de 8 m
  (`ObstaculosPipa.Toca`), 4 vezes por segundo por NPC, sem colisor novo.
- `perf-profile`: o `project.yaml` não tem orçamento de quadro (`performance.*` vazio) → contra orçamento é **NOT ASSESSED**; a meta
  de 60 fps da memória do projeto é só referência. A medida será ms do quadro e ms da `PipasEnroscadas` antes × depois, no mesmo ponto.
- `team-qa` (24/11 10:40, sem agentes extras: `team.size` individual e `review_mode` solo):
  - **Smoke check UNKNOWN**: não há `production/qa/smoke-*.md`.
  - **Veredito: NOT ASSESSED — NO EVIDENCE** para 3 itens do P07 sem evidência executada:
    - (1) pose de puxar/recolher medida de perto em todos os quadros (Perto()=True);
    - (2) fotos do NPC puxando a mesma pipa e do fio limpo, sem o cartão "Clique para jogar";
    - (3) distância de cada gancho ao fio visível (`p07_fio_visivel.cs`).
  - Os demais itens têm evidência executada no Play: antes × depois 5 min, limite 4/8, mesmo ID de pipa, sem acúmulo e custo em ms.
  - Bug aberto: `production/qa/bugs/BUG-P07-2026-11-23.md` (S2). Fica **aberto** até os 3 itens acima.

## Pose de puxar/recolher (CLAUDE.md, itens 4 e 5)
- O código do P07 **não cria pose nova**. Puxando do fio, a criança usa a pose calculada de recolher do jogador
  (`Resources/pose_recolher_pipa.json`, gerada por `tools/animacao/recolher_pipa.py` e **APROVADA pelo Eduardo** no Blender em 05/10).
  O gerador já confere "nada de mão/antebraço dentro do corpo" em todos os quadros (`checar_colisao_corpo.py`).
- Os 10–18 mm (braço × tronco) e 15,9 mm (mão × carretel) de 23/11 **não são dessa pose**. O NPC estava a > 100 m e fora da tela:
  - `Perto()=False`, então a pose calculada estava desligada;
  - o Animator estava parado (valores idênticos por 9 s);
  - foi medido o último quadro de outro clipe.
- Não mexi numa animação aprovada com base numa medida inválida (LEIS "não piorar o que ficou bom" e "aprovado por ele não se refaz").
- O `p07_medir.cs` agora mede a pose **em todos os quadros** da puxada fotografada, e só com o NPC perto e na tela. Dá:
  - Biomecânica: ombro, cotovelo, punho e torção dos ossos Twist;
  - malha: braço × tronco e mão × carretel.
- Se a medida válida der algo > 1 mm ou fora dos limites, a correção é no gerador `recolher_pipa.py`, no Blender (LEI "Blender primeiro"), com a remada fechada. Não fiz agora: só pode haver um Blender aberto e o atual é o da remada.

## Memória na rodada final (pedido do coordenador)
- **Pico medido** no Play da cidade por setores: Unity 10,8–11,0 GB (23/11 e 24/11), com o editor recém-reaberto a 4,2 GB.
- **Com o Blender da remada fechado** (3,4 GB a menos), a RAM livre prevista é de ~8 GB durante o Play. Fica acima dos 6 GB da vigia, mas o editor passa do limite de 8 GB. Isso é do Play da cidade inteira por setores, não das pipas: a parte das pipas custa ≤ 0,3 ms e alguns KB.
- **Plano:** duas rodadas curtas, com o editor reiniciado entre elas.
  - Rodada A: `provocado3`, 6 enroscos perto do jogador, fotos, pose em todos os quadros e `p07_fio_visivel`. ~4 min de Play.
  - Rodada B: `reteste_pos_p05.sh`, depois do arquivo novo do P05.
  - Cada rodada começa com < 8 GB e sem `.PARAR_MEMORIA`, e sai do Play logo depois.
- As fotos agora saem sem o cartão "Clique para jogar" (`HudUI.EsconderInicio` durante a rodada) e de um ponto no mesmo nível do NPC, a 5–12 m dele.

## Pós-queda de 24/11 15:40 (ordem do coordenador 15:50), sem Unity
- **Integridade: ok.**
  - Os 6 .cs alterados têm, no disco, exatamente HEAD + `aplicar.py` + `aplicar2.py` + a correção de `Rival.Desenroscando`. Prova:
    a reconstrução a partir das cópias `antes/*_2308.cs`, iguais ao HEAD, bate byte a byte.
  - `PipaDesenroscar.cs` = `novo/` + `aplicar2`, e o `.meta` tem 59 bytes. Nenhum arquivo truncado.
  - `Pipa.cs` md5 0ba02eacba5d93877cc348c128f3c556.
  - Compilação a seco do disco atual (csc do Unity, `Assembly-CSharp.rsp` de 22:00): **0 erros**. `p07_medir`, `p07_provocar` e `p07_fio_visivel`: 0 erros.
- **Patches da pipa-verse-74** (`t26_pipa_parede/b19/aplicar.py`, `b19_corpo/aplicar.py`): nenhuma âncora toca as minhas linhas 1354, 1431 ou 1466,
  nem `Enroscar`/`VisualEnroscada`. O `PROVA.txt` da b18 registra que os meus trechos casam.
- **Rodada A, um setor por vez:** `rodada_A.sh S1|S2`.
  - Streaming na Baixa (célula do jogador + vizinhas), 3 enroscos provocados perto do jogador e 150 s por setor (~6 min com a entrada no Play).
  - O editor é medido a cada 10 s: a medida grava e para aos 7 GB.
  - Ao fim de cada setor: sai do Play, devolve o save e reinicia o editor se passou de 7 GB.
  - S1 = Rua da Vila (prolongada) (-114; 46); S2 = Pracinha da Vila (-56; -28).
  - Total: 2 setores, ~12–15 min de Unity.

## Vaga de 24/11 17:13–18:15: reteste pós-P05 + rodada A por setor (Unity fechado no fim, trava solta, save devolvido)
Arquivo de obstáculos novo do P05 conferido: `obstaculos_pipa.bytes` md5 882abe1b… = `p05_postes_fios/obstaculos_pipa_P05.bytes` (1.360 postes, 5.142 cabos).
Play leve (`tools/ue/rs/p07_play_leve.cs`, cópia do T26 b20): streaming nível 0 + `TrafegoCidade` desligado. Empinadores, NPCs e fios
não são tocados. A guarda de memória livre (≤ 6,5 GB a cada 5 s, `guarda_livre.sh` + no `p07_medir.cs`) nunca disparou: menor livre 11,6–15,3 GB.
O editor foi reiniciado entre setores (7,8–8,2 GB ao sair do Play). Commits por setor: c1ebff878, 4f0bd5cc5, b524b187d e os seguintes.

| Rodada | Enroscos | Máx. presas juntas | Presas no fim | Mesma pipa volta | Quadro médio / p95 |
|---|---|---|---|---|---|
| reteste natural, 2 min | 0 | 0 | 0 | — | 47,2 / 79,4 ms |
| reteste provocado (6 de uma vez) | 6 | **4** (2 pelo limite) | **0** | Manu −1409742336→1409742336 voltou a voar | 44,5 / 71,0 ms |
| S2 Pracinha da Vila (3 provocados), 4 vezes | 3–4 por vez | 3 | **0** | Vitor 194902568 volta a voar (89,8 s); Yasmin 2, João 2, Vitor 2, Manu idem | 30–44 / 40–71 ms |
| Praça do Vento | 0: nenhum cabo a 35 m das linhas (campo aberto) | — | — | — | — |

**Por NPC (vaga de 24/11)** (Enroscos / Soltas até a mão / SoltasCaindo / Tirada por fora):
- reteste: Manu 1/1/0/0, Caio 2 1/1/0/0, Samuel 1/0/1/0, Igor 2 1/0/1/0, João 2 1/0/0/1 (limite), Vitor 2 1/0/0/1 (limite);
- S2 Avenida: Yasmin 2 1/1/0/0, João 2 1/1/0/0, Vitor 2 1/1/0/0, Caio 2 1/0/1/0;
- S2 Pracinha: Vitor 1/0/1/0, Manu 1/0/1/0 (na 2ª: 1/1/0/0), Samuel 1/0/1/0; Mel 2 desviou de um fio sem prender (DesviosDeFio=1).

Toda criança que prendeu voltou a voar com o mesmo ID de pipa. Nenhuma ficou sem empinar no fim. Nenhuma pipa ficou no fio no fim.

**Pose de puxar (todos os quadros, só com a criança perto e na tela):**
- 1ª versão (pose calculada de recolher), 197 quadros:
  - ângulos dentro dos limites de `biomecanica.py` (ombro ≤ 34°/27°, cotovelo ≤ 97°, punho ≤ 51°);
  - **pele × pele 0,0 mm**, **mão × carretel 0,0 mm**;
  - mas a **manga do moletom entrava 35–39 mm no tronco do moletom**, no meio do braço (ArmTwist3, 13 cm do ombro).
    A mesma criança empinando (pose aprovada): **0,0 mm**.
  - → **Corrigido no Unity** (`f5f838b54`): puxando do fio, a criança usa a pose de EMPINAR com as puxadas e o clipe `puxar_linha`.
- 2ª versão (pose de empinar com puxadas), 76 quadros:
  - pele × pele 0,0 mm, mão × carretel 0,0 mm;
  - roupa: **9,7 mm na maior parte dos quadros, pico 20,9 mm**, sempre em `LeftArmTwist1`, 8–10 cm do ombro.
    É a costura da axila do moletom, onde a manga nasce do tronco: a medida de vértice-mais-perto + normal lê a dobra da costura como "dentro".
    O pico de 20,9 mm foi num quadro com o braço direito subindo (ombro 82°).
  - **NÃO está ≤ 1 mm na camada da roupa.** Pendente: medir de novo com a costura da axila excluída e conferir em zoom a axila do moletom.
    Se for real, a correção é abrir 5–10° o braço na puxada (no Unity, não no Blender).
- Nas medições "BASE" (empinando), os valores de ângulo (ombro até 108°/130° ao subir o braço) não são da puxada.

**Ganchos × fio visível (LOD0 carregado; arquivo novo do P05):**
- Bons:
  - 0,5 cm `Ramal_Casa_G40_01`;
  - 2,7 cm `Ramal_Casa_G68_01`;
  - 4,7 cm `Ramal_Casa_G115_09`.
- **Fora (> 5 cm):**
  - 15,9 cm `Ramal_Casa_G133_01`;
  - 25,5 cm `Fios_RE_0372_0373`;
  - 28,9–51,7 cm `Fios_21_01`;
  - 36,9 cm `Fios_RE_0371_0372`;
  - 40,3 cm `Fios_33_01`;
  - 46,4–76,2 cm `Fios_01_01.001`;
  - 57,0 cm `Fios_06_01.001`.
- Em vários cabos da Fiação o arquivo de obstáculos não passa pelo meio do cabo desenhado. É dado do P05 (`p05_obstaculos_gerar` pelo disco): a pipa prende 15–76 cm ao lado desses fios. Passado ao coordenador/P05 com a lista acima.

**Fotos** (sem o cartão "Clique para jogar", `production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/`):
- `A_S2_puxando_Vitor_1_1.png` e `_1_2.png`: a criança de camiseta verde puxando a linha, a 2,7 m;
- `A_S2_voltou_Vitor_1.png`: a mesma pipa voando de novo (26 m);
- `A_S2_fio_limpo_rua.png`: da rua, olhando o fio de baixo, sem pipa presa;
- `reteste_prov_*`;
- `antesfoto_fio_fim.png`: o maço de antes.
- `A_S2_fio_fim.png` saiu de cima de um telhado; vale a `A_S2_fio_limpo_rua.png`.

## 5ª passada (24/11, preparada, sem Play)
Status: preparada e compilada a seco com 0 erros. **Não aplicada no Assets nem provada no Play.** Espera a vaga `P07_RETESTE` (3ª da fila às 18:50).
- **`AbrirBracoPuxando.cs`** (novo, um MonoBehaviour, ordem 20500, entre a pose calculada e o carretel): enquanto a criança puxa a pipa do fio,
  gira cada braço 15° em volta do eixo ombro→punho.
  - O cotovelo sai para fora e a axila abre. A mão fica no mesmo lugar e com a mesma rotação, então carretel e linha não mudam.
  - Entra e sai em 0,3 s. O `Rival` põe o componente na criança na primeira puxada.
- **Gancho no fio desenhado** (`Pipa.PrenderNoFioDesenhado`, chamado em `PipasEnroscadas.Adicionar`): a cópia presa vai para o vértice mais perto da malha do
  cabo visível, até 1,2 m. Usa o LOD0 quando está carregado e o proxy de longe só sem ele. A pipa pendurada vai junto.
  Isso corrige os 7 cabos que ficavam 15–76 cm fora, mesmo antes de o P05 corrigir os dados.
- **Medida nova da roupa** (`p07_medir.cs`): manga × tronco da mesma peça por número de voltas (winding), não mais por vértice-mais-perto + normal.
  - Fora da conta: a costura da axila (vértices que dividem triângulo braço/tronco) e os vizinhos de 1 aresta.
  - Resultado: quantos vértices ficam dentro e a profundidade, em todos os quadros da puxada. O primeiro quadro é gravado em `.obj`.
  - Também tira fotos em zoom da axila e do punho/cotovelo.
- **`reteste_P07.sh`:** ≤ 10 min, um setor (Pracinha da Vila), guarda de 6,5 GB livres.
  - Aplica `aplicar5.py` (com a trava de código) e só segue com a compilação em 0 erros.
  - Roda a `rodada_A.sh S2`, devolve o save (cmp), restaura o QualitySettings, fecha o Unity, commita, solta a trava e apaga a linha `P07_RETESTE`.
- Commits: `648a034cc` (passada 5 pronta), `f54023682` (roteiro aceita a linha da fila com descrição).
- **Falta, até a vaga:** roupa manga×tronco ≤ 1 mm em todos os quadros (pele×pele e mão×carretel continuando em 0,0 mm, Biomecânica dentro) e ganchos ≤ 5 cm do fio visível.

### Custo (ms por quadro no editor, mesmo PC)
| Rodada | Quadro médio | Quadro p95 | Atualização das pipas presas (`PipasEnroscadas`) |
|---|---|---|---|
| antes (código velho, 5 min, 23/11) | 36,9 ms | 50,8 ms | 0,10 → 0,32 ms (cresce com o maço) |
| depois (5 min, 23/11) | 39,3 ms | 56,5 ms | 0,00–0,02 ms |
| depois, reteste e setores (24/11) | 30,4–47,2 ms | 39,9–79,4 ms | 0,00–0,02 ms |

O quadro total da rodada "depois" de 23/11 ficou **~2,4 ms mais lento na média** (36,9 → 39,3 ms). Não é custo das pipas:
- a parte das pipas caiu de 0,10–0,32 ms para 0,00–0,02 ms;
- o `PV.Missao.Pipas` ficou na mesma faixa (0,4–1,6 ms).

A diferença é da carga da máquina e do editor naquela hora (Blender de outro agente, Chrome e o próprio editor). Em 24/11, com a máquina mais livre, o mesmo código deu de 30,4 a 47,2 ms.

### Ajuste da 5ª passada (24/11 19:10, pedido do coordenador)
- **A medida gancho × fio estava errada:** media até o vértice mais perto do cabo, e os anéis do tubo do cabo ficam a 1–2 m um do outro. Daí vieram os 15–76 cm.
  O P05 reproduziu os 7 números e, até a superfície, eles dão 0,2–4,0 cm. O `p07_fio_visivel.cs` agora mede ponto × triângulo.
- O gerador de obstáculos do P05 tinha defeitos de verdade, já corrigidos. Com o arquivo novo (md5 612ee7de…), obstáculo × fio visível ≤ 1,7 cm.
- **Tirei o salto da cópia presa para o fio desenhado (até 1,2 m):** com o arquivo novo ele seria remendo, porque o gancho já cai no fio.
  A 5ª passada fica só com o braço que abre na puxada.
- **O `reteste_P07.sh` começa copiando o arquivo novo para o Resources** (linha P05_RESOURCES juntada): guarda a cópia de antes, confere o md5, commita e é retomável.
- Compila a seco com 0 erros (jogo, `p07_medir`, `p07_fio_visivel`).

## Reteste P07_RETESTE (24/11 19:53–20:08; Unity fechado, trava solta, linha apagada, save cmp ok)
- **Arquivo novo do P05 no Resources:** `obstaculos_pipa.bytes` md5 612ee7de… (commit 9a140d412). A 5ª passada foi aplicada: braço abre 15° na puxada (f716f8467).
- **Ganchos × superfície do fio visível: TODOS ≤ 5 cm.**
  - 0,5 cm `Ramal_Casa_G40_01`;
  - 3,4 cm `Fios_01_01.001` (antes eram 46–76 cm medidos até o vértice);
  - 1,3 cm `Fios_21_01` (antes 29–52 cm).
  - 0 enroscos longe de fio desenhado.
- **Pracinha da Vila, 3 enroscos provocados:**
  - no máximo 3 presas e 0 no fim;
  - Manu tirou até a mão; Vitor e Samuel deixaram escapar e foram buscar;
  - Vitor voltou a voar com a mesma pipa (−1635196416) aos 90,4 s;
  - João 2 desviou de um fio sem prender.
  - Quadro médio 36,1 ms, p95 46,3 ms (editor).
- **Pose de puxar:**
  - pele × pele 0,0 mm; mão × carretel 0,0 mm;
  - ângulos dentro dos limites: ombro direito até 112° de flexão e 132° de abdução quando sobe a mão da linha (limite 180°); cotovelo ≤ 86°; punho ≤ 45°.
- **Roupa manga × tronco, por número de voltas e sem a costura: AINDA FORA.**
  - 199 de 153.714 vértices-quadro dentro (3–4 vértices por quadro), profundidade 13,9–15,5 mm;
  - sempre na manga esquerda da camiseta `WardrobeGear_9e0747…`, osso `LeftArmTwist1Bind`, 8–10 cm do ombro.
  - Com o braço aberto 15° não chegou a ≤ 1 mm. A mesma criança empinando: 0,0 mm.
  - O roteiro saiu da vaga sem refazer com outro ângulo, porque o `reteste_P07.sh` fecha a vaga sozinho no fim. Isso foi erro de roteiro meu.
- **Fotos:**
  - `A_S2_puxando_Vitor_1_1.png`, `A_S2_zoom_axila_Vitor_1.png` e `A_S2_zoom_punho_cotovelo_Vitor_1.png`;
  - os "zoom" saíram a ~5 m, não de perto: o `rig.distancia` reduzido não segurou a câmera.
- **Próxima vaga (curta):**
  - `ANG=25 bash rodada_A.sh S2`, já com o `p07_angulo.cs`, e medir de novo;
  - se ainda passar, 30–35°, sempre dentro dos limites de ombro.
  - Os zooms precisam de câmera mais perto (a ajustar no `p07_medir`).

### Preparado para a vaga P07_ANG (24/11, sem Unity)
- **Estado do jogo hoje:** o braço que abre 15° está aplicado (f716f8467). A manga da camiseta ainda fica **13,9–15,5 mm dentro do tronco** na puxada.
- **`varredura_P07_ANG.sh`:** num Play só, varre 25 → 30 → 35 → 40°, com 2 enroscos provocados perto do jogador em cada ângulo.
  - Para no primeiro ângulo com roupa ≤ 1 mm em todos os quadros, pele×pele e mão×carretel em 0,0 mm.
  - Grava cada ângulo em disco: `medidas/V<ang>_resumo.txt` e `varredura.txt`.
  - Só depois do critério sai do Play e grava o ângulo como padrão no `AbrirBracoPuxando.cs`.
  - Se nenhum ângulo resolver, não muda o padrão e registra.
- **`p07_medir.cs`:**
  - teste em **REPOUSO** da peça (malha em bind pose, mesmo teste de voltas sem a costura), com os índices dos vértices: diz se o defeito é da roupa ou da pose;
  - quantos corpos carregados usam a mesma peça;
  - zoom da axila e do punho em **primeira pessoa, a ~0,9 m** da criança, do lado esquerdo.
- **Pelo disco:** o LOD0 da camiseta (`WardrobeGear_9e0747efefb53aac_0`) não está no Assets; só o `_10` (LOD baixo, 830 vértices) em `AvatarProprio/Baixo/Malhas`. O teste em repouso da peça de verdade sai no Play.

## Vaga P07_ANG (24/11 21:00–21:25): roupa NÃO chegou a ≤ 1 mm; braço que abre DESFEITO
- **Repouso:** o moletom `WardrobeGear_rec7sgn6TKR4EGZHs` (_m_10 e _10, 2.182 vértices, 25 ossos) tem **0 vértices do braço dentro do tronco em repouso**.
  - Medido pelo disco, `repouso_disco.py`, com o mesmo teste de voltas sem a costura.
  - Conclusão: não é defeito da malha da peça. É a pele (skinning) da axila quando o braço desce na puxada. A peça está em 9 corpos carregados.
- **Varredura** (braço girado em volta do eixo ombro→punho; manga×tronco por voltas, sem a costura; pele×pele 0,0 mm em todos):

  | Ângulo | Roupa manga×tronco | Amostras | Observação |
  |---|---|---|---|
  | 15° | 13,9–15,5 mm | — | do reteste das 19:53 |
  | 25° | 20,4 mm | 194 | moletom rec7sgn6, 966 de 529.232 vértices-quadro |
  | 30° | 13,5 mm | 68 | — |
  | 35° | sem número | — | a medida parou com erro de script (`V35_erro.txt`) |
  | 40° | não rodou | — | teto de 10 min de Play da vaga |

  - O resultado não melhora com o ângulo, e cada ângulo pegou outra criança e outra peça. Girar o braço não resolve: não é a correção.
- **Correção na peça (empurrar vértices):** não aplicada. Em repouso não há vértice dentro, então não há o que empurrar.
- **Desfeito o que não provou:** `AbrirBracoPuxando.cs` (+ .meta) apagado, linha do `Rival` e `RaizVisivelParaPose` removidos (`desfazer_abrir_braco.py`, cópias em `antes/`).
  - Compila com 0 erros. O jogo volta à pose de empinar com puxadas (f5f838b54).
  - Nessa pose a roupa dá 9,7 mm (pico 20,9). **Pendente, fora de ≤ 1 mm.**
- **Próximo passo proposto**, numa vez curta com o Play por setores: medir a puxada sem as puxadas (`toque`) e com o clipe `pipa_parado`, que deu 0,0 mm na mesma criança.
  Se der ≤ 1 mm, a puxada do fio usa só a pose de empinar parada, com o puxão aparecendo na linha.

## P07_ROUPA (24/11 22:30, 312 s; Rival voltou ao de antes) e análise pelos dados gravados
- Puxada parada (pipa_parado, sem toques), Manu, moletom rec7sgn6: **37,5 mm** (122 amostras).
- Puxada com toques, Vitor, camiseta 9e0747: **22,9 mm** (65 amostras).
- Nos dois: pele×pele 0,0 mm e mão×carretel 0,0 mm.
- **Correção do que eu disse antes:** a "linha de base empinando 0,0 mm" era o valor inicial, sem nenhuma amostra.
  - `base_amostras = 0` em A_S2, V25, V30, R_parado e R_toques. **Não existe linha de base medida.**
  - A conclusão "a pose de empinar dá 0,0" estava errada.

| Criança × peça | Rodada | Roupa manga×tronco |
|---|---|---|
| Vitor × camiseta 9e0747 (17 corpos) | 15° (A_S2) | 15,5 mm |
| Vitor × camiseta 9e0747 | 30° | 13,5 mm |
| Vitor × camiseta 9e0747 | toques, sem abrir | 22,9 mm |
| Manu × moletom rec7sgn6 (9 corpos) | 25° | 20,4 mm |
| Manu × moletom rec7sgn6 | parado | 37,5 mm |
| Vitor e Manu | só empinando (base) | **FALTA** |

- **Onde estão os vértices** (`R_parado_vertices_dentro.png`, `R_toques_vertices_dentro.png`): todos na axila esquerda, na face de baixo/de dentro da manga encostada no tronco.
  - Pesos: LeftArmTwist1/2/3 (sem Spine).
  - É região que a câmera não vê. Os zooms da axila (V25, R_toques) não mostram nada atravessando.
- **Repouso, no Play:** a peça rec7sgn6 já tem 2 vértices dentro (1985 e 2041, 3,9 mm). Pelo disco (_m_10), 0 vértices.
- **Leitura honesta:** o número muda com a criança e a peça mais do que com a pose. Os vértices estão na dobra interna da manga, escondida na axila.
  Sem linha de base não dá para dizer se a puxada piora. Pode ser defeito da peça/skinning, que existe sempre (então é do guarda-roupa dos NPCs, não do pedido 7).
- **Preparado:** o `p07_medir.cs` tem o modo LINHA DE BASE (rótulo `BASE_*`).
  - Mede 30 s a criança empinando mais perto do jogador, sem enrosco, com o mesmo teste.
  - Medir Vitor e Manu antes de qualquer correção. Compila a seco com 0 erros.

## P07_BASE (24/11 23:53, 250 s de Play, sem correção): linha de base × puxando, mesma criança e peça
| Criança × peça | Estado | Amostras | Máx. manga×tronco | Mediana | Quadros com vértice dentro |
|---|---|---|---|---|---|
| Vitor × camiseta 9e0747 | só empinando (base) | 284 | 34,3 mm | 20,1 mm | 284 (todos) |
| Vitor × camiseta 9e0747 | puxando do fio | 66 | 23,3 mm | 22,9 mm | 66 (todos) |
| Manu × moletom rec7sgn6 | só empinando (base) | 176 | 41,2 mm | 34,1 mm | 176 (todos) |
| Manu × moletom rec7sgn6 | puxando do fio | 161 | 37,5 mm | 37,5 mm | 161 (todos) |

- Todas as medidas têm amostras (284/66/176/161). Pele×pele e mão×carretel seguem em 0,0 mm.
- **Puxar piora mais de 1 mm em relação à base?**
  - Pelo **máximo, não**: a puxada fica abaixo da base (Vitor 23,3 × 34,3; Manu 37,5 × 41,2).
  - Pela **mediana, sim**: +2,8 mm (Vitor) e +3,4 mm (Manu).
  - Nos dois estados, **100 % dos quadros** têm vértice da manga dentro do tronco.
- **Leitura:** a manga dentro do tronco existe sempre nessas peças, empinando ou puxando. Fica na dobra interna da axila e não aparece nos zooms
  (`BASE_Vitor_zoom_axila_Vitor.png`, `PUX_Manu_zoom_axila_Manu_1.png`).
  - É defeito das peças/skinning do guarda-roupa dos NPCs (camiseta 9e0747 em 17 corpos, moletom rec7sgn6 em 9), não criado pelo pedido 7.
  - A puxada só desloca a mediana em ~3 mm.

## FECHAMENTO do pedido 7 (25/11)
| Item | Resultado | Prova |
|---|---|---|
| Causa achada no código | cópia presa no fio + NPC soltava "outra" em 15 s no mesmo lugar; até 40 no fio | seção "Causa"; BUG-P07 |
| Enroscos naturais, 5 min por rodada | antes **3** (maço de 4, 5 presas no fim); depois **0** (2 × 5 min e 2 min) | `medidas/antes_*`, `depois_*`, `depois2_*`, `reteste_nat_*` |
| Provocados (6 de uma vez) | **máx. 4** presas (limite: 2 tiradas), **0 no fim** | `medidas/reteste_prov_resumo.txt`, `provocado*_resumo.txt` |
| A MESMA pipa volta | Manu 1409742336, Vitor −1635196416, Biel 2 −1864124888 etc. | eventos nos resumos ("VOLTOU A EMPINAR … pipa_id") |
| Ganchos × superfície do fio (arquivo novo do P05) | **0,5 / 3,4 / 1,3 cm** (≤ 5 cm) | `medidas/fio_visivel.txt`, reteste das 19:53 |
| Enroscos longe de fio desenhado | **0** | idem |
| Pele × pele | **ABERTO.** Método vértice + normal: 0,0 mm; pelo número de voltas, **1 vértice da pele do braço (v1705/v1719, LeftArmTwist1 ≈ 0,7) dentro do tronco em 3 quadros puxando (R_toques, PUX_Vitor), profundidade NÃO medida**. A malha da pele não foi gravada, então não dá para medir pelo disco. Medida preparada (`pele_P07.sh`, linha P07_PELE) | `R_toques_resumo.txt`, `PUX_Vitor_resumo.txt` |
| Mão × carretel | **0,0 mm** | idem |
| Biomecânica | ombro até 115°/134°, cotovelo ≤ 97°, punho ≤ 51°, dentro dos limites | idem |
| Fotos | de perto: `A_S2_puxando_Vitor_1_1/_1_2.png`, `PUX_Manu_zoom_axila_Manu_1.png`; fio limpo: `A_S2_fio_limpo_rua.png`; maço antes: `antesfoto_fio_fim.png` | `production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/` |
| Custo por quadro | quadro 36,9 → 39,3 ms (carga da máquina; 30–47 ms no dia seguinte); PipasEnroscadas 0,10–0,32 → 0,00–0,02 ms | tabela "Custo" acima |
| Tentado e desfeito | braço que abre na puxada (15/25/30°: 13,5–20,4 mm, não resolveu; apagado, 3169acaa9); puxada parada (37,5 mm; Rival voltou) | `varredura.txt`, `roupa.txt` |
| Roupa na axila | → **BUG-ROUPA-NPC-AXILA-2026-11-24, fora do pedido 7** (existe só de empinar, em 100% dos quadros) | `production/qa/bugs/BUG-ROUPA-NPC-AXILA-2026-11-24.md` |

**O que mais sobra aberto do pedido 7:**
- A mediana da roupa sobe +2,8 mm (Vitor) e +3,4 mm (Manu) puxando, em relação à base.
  **Proposta: não tratar na puxada.** É o mesmo defeito da peça. A puxada usa a pose de empinar já aprovada (não é pose nova), e qualquer ajuste só na puxada seria remendo sobre a peça.
  Corrigindo os pesos da manga (BUG-ROUPA), cai junto nos dois estados.
- **Pele do braço dentro do tronco: ABERTO e do pedido 7, não do bug da roupa.**
  - Pelo número de voltas: 1 vértice (v1705/v1719 de `AvatarBase_recmdZ4c4ENEO817_6`, LeftArmTwist1 ≈ 0,7) em 3 quadros puxando. Sem profundidade.
  - A base (só empinando) não pode ser comparada: o diagnóstico tinha limite de 12 linhas por rodada e a malha da pele não foi gravada.
  - O `p07_medir.cs` agora mede a pele separada da roupa em todos os quadros (`PELE voltas: n dentro, prof X mm`) e grava a malha da pele no 1º quadro com vértice dentro.
  - O `pele_P07.sh` mede Vitor e Manu só empinando × puxando (6 min).
  - Desfecho: se for só na puxada, a correção entra no pedido 7; se existir só de empinar, vira bug próprio da pele; se for borda do recorte ou costura, a prova vai com imagem.
- **Pedido 7 não está fechado** enquanto isso não for medido.

### Conferência depois da rabiola da outra sessão (31d0aac58, 25/11)
- `Pipa.cs` tem md5 novo, 04a0b93b… As 3 linhas do P07 continuam nas linhas 1354, 1431 e 1466.
  A mudança dela fica nas linhas 1779 em diante (classe da rabiola), sem tocar `Enroscar`, `VisualEnroscada`, `PipaDesenroscar`, `PipasEnroscadas` nem `Rival`.
  Nenhum roteiro meu conferia o md5 antigo, então nada aborta.
- O `pele_P07.sh` agora tem a regressão curta: 2 enroscos provocados → mesma pipa volta, 0 presas no fim, gancho × superfície do fio ≤ 5 cm. Ensaio a seco ok.
- **Molduras com MeshCollider (16 cenas da Vila):** o enrosco da pipa não usa colisores. Ele usa só postes e cabos do `obstaculos_pipa.bytes`, então uma janela não pode prender pipa.
  As molduras só entram na colisão de corpo/rabiola com o cenário (T26).
  Na regressão, um gancho a mais de 5 cm de fio desenhado acusaria um enrosco fora de fio.

### Roupa da axila: preparado para a vaga P07_PELE (25/11)
- Correção (BUG-ROUPA-NPC-AXILA): `AxilaRoupa` no passo único `FormaCorpo.Malha`, validada pelos .obj (0 dentro nas duas peças).
- **Critério na vaga:**
  - roupa ≤ 1 mm nas duas crianças, base e puxando;
  - **deslocamento visível ≤ 10 mm** (vértice corrigido fora da dobra, todos os quadros);
  - **zoom da axila antes × depois**: lado e frente empinando e braço esquerdo mais alto na puxada, até ~37°. O NPC não ergue o braço esquerdo além disso.
  - Faltou o zoom depois ou passou do limite: desfaz sozinho.

## Vaga P07_PELE (25/11 01:06–01:22): pele + roupa da axila
Unity fechado, trava solta, linha apagada, save cmp ok, QualitySettings limpo; commit c74ff5a86. **O AxilaRoupa foi DESFEITO** (não passou no critério).

**Pele × tronco** (número de voltas, malhas sem roupa, todos os quadros perto e na tela; `medidas/pele_tabela.txt`)
| Criança | Estado | Quadros | Quadros com pele dentro | Máx. | Mediana |
|---|---|---|---|---|---|
| Vitor | só empinando | 68 | 0 | 0,0 mm | 0,0 mm |
| Vitor | puxando | 71 | **1** | **11,6 mm** | 0,0 mm |
| Manu | só empinando | 164 | 0 | 0,0 mm | 0,0 mm |
| Manu | puxando | 6 | 0 | 0,0 mm | 0,0 mm |
- A pele só entrou **puxando**: 1 quadro de 71 (Vitor) e, na 2ª rodada, 1 quadro de 194 (Manu, 11,1 mm). Empinando: 0 em 232 quadros.
- **É da puxada, então é do pedido 7, e está ABERTO.** É um pico de 1 quadro, provavelmente na troca de clipe/peso da pose ao começar a puxar.
  A malha da pele desse quadro foi gravada (`medidas/PUX2_Vitor_PELE_*_quadro.obj`).
- **Regressão pós-rabiola:**
  - 2 enroscos, 0 presas no fim;
  - ganchos a 2,7 e 2,9 cm do fio visível;
  - "mesma pipa voltou" não apareceu nos 60 s da medida, mas o jogo mostrou "Vitor pegou a pipa de volta!" e "Samuel pegou a pipa de volta!" nas fotos.

**Roupa manga × tronco, antes × depois do AxilaRoupa** (`medidas/roupa7_tabela.txt`)
| Criança | Estado | Antes: máx. (vaga P07_BASE / pele) | Depois: quadros com vértice dentro | Depois: máx. | Deslocamento "visível" |
|---|---|---|---|---|---|
| Vitor × camiseta | só empinando | 34,1–34,3 mm | 0 de 239 | **0,0 mm** | 72,4 mm |
| Vitor × camiseta | puxando | 22,9–23,3 mm | 0 de 68 | **0,0 mm** | 64,6 mm |
| Manu × moletom | só empinando | 41,2–45,4 mm | 0 de 145 | **0,0 mm** | 90,5 mm |
| Manu × moletom | puxando | 35,4–37,5 mm | 1 de 194 | 13,1 mm | 80,6 mm |
- Repouso: 96 malhas de roupa vistas, todas as peças de tronco com manga com 0 vértice dentro. O AxilaRoupa mexeu em 20 malhas e 5.705 vértices.
- **Não passou.** O deslocamento dos vértices corrigidos fora da dobra passou do limite de 10 mm (64–90 mm), e sobrou 1 quadro dentro (Manu puxando).
- **Zooms antes × depois:** axila e ombro iguais a olho, sem dobra estranha, sem buraco e sem face interna aparecendo.
  - Exemplos: `BASE2_Manu_zoom_axila_LADO_Manu.png` × `BASE3_Manu_zoom_axila_LADO_Manu.png`; `BASE3_Vitor_zoom_axila_FRENTE_Vitor.png`.
  - Os 64–90 mm não aparecem nas fotos: a régua de "visível" (vértice a mais de 2 cm do vértice de tronco mais perto) provavelmente conta vértices da própria axila. Pela regra, desfeito.
- Zooms (pasta `production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/`):
  - antes: `BASE2_*_zoom_axila_{LADO,FRENTE,BRACO_ALTO_*}` e `PUX2_*_zoom_axila_*`;
  - depois: `BASE3_*` e `PUX3_*`.
  - Braço alto: 25–29° de flexão do ombro esquerdo, o máximo do NPC.

## Depois da vaga P07_PELE: análise fora do Unity e preparo da V2 (25/11 ~01:25–01:45). NADA FECHADO.
**Pele do braço na puxada: causa achada; correção preparada, ainda sem Play.**
- Os 2 quadros com pele dentro são a ENTRADA da pose:
  - Vitor: 8,0 s (1º quadro a 7,8 s, ombro esq. flex −2°, abd 22°, cotovelo 62°);
  - Manu: 7,6 s (o 1º quadro, flex −20°, abd 16°, cotovelo 43°);
  - o quadro de antes, nos dois, é "longe/fora da tela (pose calculada desligada)".
- O que aparece nesse instante é o clipe do Animator **`Rival.cs:325` `model.Tocar("puxar_linha")`**. A pose calculada cresce por
  cima dele em 0,25 s (`EmpinarComoJogador.cs:188`, ENTRADA). O mesmo clipe aparece sozinho em toda criança puxando a mais de 40 m.
- Vértices: v1705/v1719 da pele (LeftArmTwist1 0,69–0,75, LeftArmTwist2 0,16–0,17).
  - Voltas GLOBAIS no .obj gravado: +0,96 a +1,01. É real, não é efeito da medida local (`medidas/pele_voltas_obj.txt`).
  - O antebraço do moletom (v1840/v1862, 13,1 mm) entra no MESMO quadro da Manu: a mesma causa.
- `pele_abrir_obj.py`, simulação no .obj sem a costura (`medidas/pele_abrir_obj.txt`):
  - com o braço +2° mais aberto, Vitor fica com 0 vértice dentro; com +4°, a Manu também;
  - o clipe "pipa_parado" (o de baixo de quem empina) tem o braço a abd 27–28°, +11°;
  - o "pipa_parado" deu 0 pele em 232 quadros de base, entradas incluídas.
- **Correção preparada:** `aplicar8.py`. Puxando do fio, o clipe por baixo vira "pipa_parado"; a pose por cima já é a de empinar.
  Troca de 1 literal, chaves intactas. Testado com `--seco`: acha a âncora. A compilação de verdade fica para a vaga (0 "error CS").
- **Não verificado:** o "puxar_linha" de quem empina normalmente com puxada (`Rival.cs:269` e `EmpinarComoJogador.cs:119`) tem o
  mesmo braço. Fica fora desta correção, porque o pedido é a puxada do fio. Avisado ao coordenador.

**Roupa: AxilaRoupa continua desfeita.** A régua nova (`regua_visivel.py`) mostra que a medida estava certa: a parte visível anda de
verdade, até 59 mm, e as fotos não mostraram. Nenhuma variação cabe no critério. Tudo em `BUG-ROUPA-NPC-AXILA-2026-11-24.md`, com as
opções (a), (b) e (c) para o coordenador decidir.

**Regressão "mesma pipa volta": NÃO PROVADA na vaga P07_PELE. Foi uma FALHA da rodada.**
- Por quê: nas medidas de 45–60 s, o Vitor (2×) e a Manu (1×) deixaram a pipa escapar caindo (SoltasCaindo=1) e foram buscar. Isso
  passa da janela; em 24/11 o Vitor levou 90,4 s.
- Quando a criança tirou na mão (Manu, PUX3), voltou com o MESMO pipa_id 56802344 aos 42,2 s (`medidas/PUX3_Manu_resumo.txt`).
- A tabela antiga só lia os resumos PUX2, por isso deu False.
- **Roteiro corrigido:** a medida da puxada dura 100 s (90 s depois do enrosco); um 2º enrosco é provocado se der < 150 quadros
  puxando; `v2_tabela.py` lê todos os resumos PUX4*.

**Falta rodar no Play (vaga P07_PELE_V2, 2ª da fila, depois do P04_V3), com `vaga_P07_PELE_V2.sh`:**
- aplicar8 e compilar com 0 erros;
- Vitor e Manu: 25 s de base + puxada de 100 s (+60 s se < 150 quadros);
- pele e roupa em todos os quadros perto;
- zooms;
- mesma pipa_id e gancho ≤ 5 cm;
- pele com 0 em todos os quadros, senão aplicar8 desfeito;
- fechamento: QualitySettings, Unity fechado, commit, trava e linha.

## 25/11 ~02:40: correções antes da V2 (NADA FECHADO; falta o Play)
- **aplicar8 saiu.** Ele não mudaria nada: `pipa_parado.anim` e `puxar_linha.anim` têm as mesmas curvas (só o nome difere). O braço
  é o mesmo do idle (Left Arm Down-Up −0,49, abd ≈ 16–17° medido). A causa da pele é esse braço no clipe puro, que aparece longe e
  nos 0,25 s da entrada da pose calculada (`EmpinarComoJogador.cs:188`).
- **Pergunta do coordenador:** os 232 quadros de base não registravam o clipe; não dá para saber qual tocava. Como o braço é o
  mesmo nos dois clipes, isso não muda a conclusão. Agora o `p07_medir` grava `clipe=` e `peso_pose=` em cada quadro.
- **aplicar8b (aprovado para a V2, só se a medida acusar):** +5° no músculo "Left Arm Down-Up" dos 2 clipes de empinar
  (`aplicar8b.py`, mais `p07_reimportar.cs`). O braço direito e o idle não mudam.
- **`p07_medir` ganhou:**
  - o modo CRU: pose calculada desligada na criança medida, para ver o clipe puro;
  - a gravação do .obj do PIOR quadro de cada peça, com a pele do mesmo quadro (`<rot>_PIOR_<peça>_quadro.obj`), pedido para o P11.
- **Compilação a seco** com o Roslyn do Unity 6000.3 (`compila_seco.sh`): `p07_medir` e `p07_reimportar` com 0 erros. Testei que
  ela acusa um erro posto de propósito.
- **Roupa:** saiu do P07. As vias no Unity se esgotaram com números (BUG-ROUPA-NPC-AXILA); a remodelagem da manga ficou com o P11.
- **V2** (`vaga_P07_PELE_V2.sh`, 12 min), para Vitor e Manu:
  - CRU4 20 s, BASE4 20 s, PUX4 130 s;
  - aplicar8b e rodada 5 se a pele acusar; pele com 0 em todos os quadros, senão desfaz;
  - mesma pipa_id até 120 s;
  - gancho ≤ 5 cm;
  - .obj do pior quadro da camiseta do Vitor.

## FECHAMENTO do pedido 7 (vaga P07_PELE_V2, 25/11 02:51–03:10, escopo reduzido pelo coordenador às 02:5x)
O pedido 7 é: pipa presa no fio é tirada pelo NPC e não acumula. Tabela em `tools/pedidos_2026-11-23/p07_pipas_fio/medidas/v2_pedido7.txt`.

| # | Item | Resultado | Prova |
|---|---|---|---|
| 1 | O NPC tira a MESMA pipa (mesmo pipa_id) e ela volta ao ar em ≤ 120 s | **SIM, 3 de 3** | Vitor 1818733648: enroscou 6,3 s, voltou em 82 s (deixou cair e foi buscar). Manu −1874596864: voltou em 47 s. Samuel 457288232: voltou em 47 s. `medidas/PUX4_Vitor_resumo.txt`, `medidas/NAT5_resumo.txt` |
| 2 | 0 pipas presas no fim | **SIM** | "presas agora 0" nas duas medidas; PeloLimite=0, Abandonadas=0 |
| 3 | Nenhum maço crescendo no jogo normal | **SIM, 270 s + 130 s** | Série a cada 10 s: presas e maior maço ≤ 1 só durante cada puxada; 0 no resto (`NAT5_serie.csv`, 28 amostras; `PUX4_Vitor_serie.csv`, 14). Antes do P07 eram 3 enroscos em 5 min, maço de 4 e 5 presas no fim |
| 4 | Gancho ≤ 5 cm da superfície do fio visível | **SIM, 3 de 3** | Pior 0,5 cm do Ramal_Casa_G40_01; 0 de 3 ganchos a mais de 5 cm (`medidas/v2_regressao_fio.txt`) |
| 5 | Fotos de perto (3–5 m) do NPC tirando a pipa, da mesma pipa de volta e do fio limpo | **PARCIAL** | Ver o detalhe abaixo |
| 6 | Custo | Medido | PipasEnroscadas 0,00–0,02 ms (medida anterior); quadro no editor 46–48 ms de média, com 2 medidas pesadas por quadro ligadas |

Detalhe do item 5 (`production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/`):
- **Mesma pipa de volta no ar:** `PUX4_Vitor_voltou_Vitor_1.png`, `NAT5_voltou_Manu_1.png` e `NAT5_voltou_Samuel_2.png` mostram a
  pipa a 24–25 m, conferido olhando cada foto.
- **Fio limpo:** `NAT5_fio_fim.png` mostra os fios do maço da Manu sem pipa presa.
- **Falta (honestamente):** nas fotos "puxando" (`PUX4_Vitor_puxando_Vitor_1_1.png`, `NAT5_puxando_Manu_1_1.png`, a ~4,7 m) a
  criança aparece puxando, mas a pipa presa no fio não está no quadro. Em `NAT5_puxando_Samuel_2_2.png` a criança ficou atrás de
  um muro. A foto com a pipa presa e o NPC juntos não saiu.

**Pendências registradas para o Eduardo decidir. Fora do pedido 7 e sem trabalho no P07:**
- `production/qa/bugs/BUG-PELE-PUXADA-2026-11-25.md`:
  - a pele do braço entra no tronco com o braço do clipe de empinar original (11,6 mm em 1 quadro da puxada; 4,1 mm em 123 de 126
    quadros do clipe puro);
  - a correção `aplicar8b.py` está preparada e NÃO foi aplicada (suspensa por `NAO_APLICAR_8B`; clipes com o md5 original).
- `production/qa/bugs/BUG-ROUPA-NPC-AXILA-2026-11-24.md`: a manga do moletom e da camiseta dentro do tronco. As vias no Unity se
  esgotaram com números.

Nada mudou no jogo nesta vaga. Os scripts do P07 estão como no commit c61f63fc7 e seguintes, e os clipes estão intactos.

### Correção (25/11 ~04:05): item 5 continua PARCIAL
- **A foto-chave não existe.** O commit 4429d1329 diz "criança puxando e pipa presa no mesmo quadro", mas isso é FALSO. A mensagem
  era fixa no roteiro e foi gravada sem conferir o resultado.
- Nas duas tentativas da vaga P07_FOTO (Manu e Vitor), o resultado foi "0 pontos de foto… raio até o gancho TAPADO", e nenhuma foto
  `FOTO_*_puxando_perto_*` saiu. A `FOTO_Manu_soltou_Manu_1.png` mostra um muro com a criança cortada no canto e nenhuma pipa.
- O pedido 7 de novo: as duas pipas voltaram com o mesmo pipa_id (Manu −598987224 em 47,6 s; Vitor 1099925504 em 60,3 s), com
  0 presas no fim (`medidas/foto_resumo.txt`).
- **Causa da foto:** o teste de "tapado" (Linecast até 0,6 m do gancho) achava o colisor do próprio cabo/poste do gancho. Além disso,
  com o gancho a 13–14 m de altura, os pontos de 6–10 m no chão não bastavam.
- **Corrigido fora do Unity** (`p07_medir.cs`, compilado a seco com 0 erros):
  - o raio ignora o que está a menos de 2 m do gancho (0,6 m da mão);
  - os pontos vão de 6 a 25 m, no chão ou num telhado/laje até 12 m acima;
  - o campo de visão é conferido pela conta antes e pela projeção na câmera de verdade antes de salvar.
- A foto vai ser refeita no início da vaga P04_PELE_BRACO.

### Atualização do FECHAMENTO (25/11 06:10)
- **Item 5 (foto de perto do NPC tirando a pipa presa): SIM.**
  - `production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/FOTO8_Vitor_puxando_perto_Arthur_2_2.png`: o Arthur na escada puxando e a
    pipa presa junto ao poste no MESMO quadro. A criança ocupa **17%** da altura do quadro e a pipa 6% (projeção na câmera, campo 60°).
  - Também `..._2_1.png`: 19% e 4%. A criança aparece em parte atrás do muro da escada.
- **NOVO item 7 — enrosco em laço: FALHA do pedido 7, aberta.**
  - Na mesma vaga (FOTO8_Vitor, 05:47–05:49) o Arthur (grupo 1, a 30 m do posto, linha de 9,7 m, fase de subir) enroscou **11 vezes no
    MESMO gancho** (−9,9; 13,0; 5,0), uma a cada ~10 s, do 1º enrosco (4,6 s) até o fim da medida (~103 s): **~99 s observados**.
  - Contadores do Rival desde o início do Play: Enroscos=50, Soltas=49. Ele tira a MESMA pipa na mão, relança no mesmo lugar, embaixo
    do fio, e ela prende de novo antes de passar de 15 m de linha. Nunca voltou a empinar de verdade.
  - Isso é "voltar a prender em laço", proibido pelo pedido. Não é "só registro".
  - Causa provável: o replanejar longe do fio (Missao) só vale no posto. Quem relança fora do posto (Rival: !InWorld → `k.Lancar(hand)`)
    relança onde está. Correção a fazer: relançar a ≥ 12 m do último gancho, ou voltar ao posto, antes de soltar de novo.
  - A tabela nova (`braco_tabela3.py`) mostra 1 linha por criança, o tempo observado e "EM LAÇO" a partir de 3 enroscos. Enrosco natural
    sem volta em ≥ 120 s conta como FALHA.

### Pedido 7: ABERTO até o laço passar no Play (25/11 06:40)
- **Causa do laço, pelo código e pelo log:**
  - o lugar da pipa no céu é planejado a partir da mão do POSTO: `Missao.cs` cria `pipasNoCeu[i].mao = posto + 1,3 m` e
    `Rival.ancoraCeu = maoPlano`, com o comentário "passeando, a pipa fica no lugar";
  - o `ReplanejarLongeDoFio` testa céu livre e distância ao gancho DESSA mão (`Missao.cs:1028`, `mao = pipasNoCeu[i].mao`);
  - o relançamento (`Rival.cs`, ramo `!k.InWorld` → `k.Lancar(hand)`) solta a pipa da MÃO ATUAL.
  - O Arthur estava a 30,2 m do posto (log: `mao_fora_do_posto=30,24m`, `fase=0`, linha de 9,7 m, gancho 13 m acima). A linha real,
    da mão atual ao céu planejado para o posto, passa pelo fio que o planejamento nunca testou: prende subindo, ele tira, o
    replanejamento passa (testado do posto), ele relança do mesmo lugar e prende de novo, a cada ~10 s.
  - Quem está no posto não entra em laço, porque a linha testada é a real. Por isso as outras crianças não entram.
- **Por que agora e não no NAT5 (0 enrosco natural em 5 min):**
  - o laço só apareceu na sessão B9, a única com o `aplicar10`, o tempo-limite da volta ao posto. Ele termina a volta ONDE a criança
    está e relança dali;
  - nas sessões sem o `aplicar10` (NAT5, B8) o Arthur não aparece com enroscos;
  - na B9 ele chegou a Enroscos=50/Soltas=49 em ~9 min de Play, e 56/55 no fim.
  - Conclusão: o `aplicar10` abriu o caminho, e o `aplicar10` só entra junto com a correção do laço.
- **Correção `aplicar12.py`** (Rival.PodeLancarAqui + Missao.LevarAoLugar, só NPC, desfazer próprio). A criança NÃO relança:
  - a mais de 6 m do posto;
  - a menos de 12 m (no chão) do último gancho, nos 60 s seguintes;
  - com a linha reta até o céu planejado a menos de 2 m de fio/poste (ObstaculosPipa.Toca);
  - depois de 2 enroscos no mesmo gancho em 60 s.
  Nesses casos ela ANDA (PersonagemMovel.Ir, com animação, sem teleporte) até o posto. Se o posto está a menos de 12 m do gancho, ou
  depois de 2 enroscos seguidos, o posto MUDA para a malha a 15 m do gancho, do lado oposto, e a âncora do céu vai junto. Chegando, o
  céu é replanejado.
  - Sem malha ou sem chegar em 40 s: o lugar passa a ser onde ela está, se estiver a 12 m ou mais do gancho.
  - Compilado a seco com 9+10+11+12: 0 erro novo.
- **Na vaga P04_PELE_BRACO_3 (item 0, antes do braço):** o Arthur posto a 6 m do gancho do laço, contra o vento, 300 s vigiado.
  - Critério: ≤ 1 enrosco nesse gancho; nenhuma criança com mais de 2 no mesmo gancho; a MESMA pipa_id de volta e ficando 60 s ou
    mais no ar; contadores Enroscos/Soltas do Play inteiro.
  - Antes (B9, sem a correção): 11 enroscos no mesmo gancho em ~99 s.

### Pedido 7: criança fora da malha de navegação (25/11 07:10) — ABERTO até a vaga
- **Causa pelo código:**
  - `PersonagemMovel.Configurar` só põe o agente na malha se houver malha a 3 m (`SamplePosition(..., 3f)` e `Warp`). Quem nasce
    mais longe (laje, telhado, quintal) fica com `isOnNavMesh = false`.
  - Daí, `Ir` chama `SetDestination` num agente fora da malha (não anda) e o `Update` sai cedo (PersonagemMovel.cs:93:
    `if (agente == null || !agente.isOnNavMesh) { ... return; }`). O `aoChegar` nunca dispara: a perseguição desiste em 45 s, a volta
    ao posto nunca termina e, com o tempo-limite (aplicar10), ela fica tentando o lugar sem sair dele.
  - Destino inalcançável numa malha que existe: o caminho parcial para no ponto mais perto. Quando o caminho é inválido, o agente
    fica parado "a caminho" para sempre (o ramo `indo && speedNow <= 0.3f` não tem prazo).
  - **Pelo log:** ainda não há prova de qual criança estava fora da malha na sessão B9; o `p07_corpos` não registrava isso. Agora ele
    grava `naMalha=` e `doPosto=` para cada criança, e a vaga mostra.
- **Correção (no `aplicar12.py`; fica ou desfaz junto com o 10 e o 12):**
  - **Fora da malha:** a criança ANDA, com a animação de andar, até o ponto da malha mais perto (até 20 m), entra nela ali (Warp no
    mesmo lugar, sem salto) e segue até o destino. Sem malha a 20 m, anda reto rente ao chão.
  - **Destino inalcançável:** vai até o fim do caminho parcial, o ponto alcançável mais perto, e chega lá.
  - **Parada a caminho:** depois de 6 s parada, "chegou".
  - **Lugar para relançar:** busca em anel (15/20/25 m do gancho, 12 direções) por um ponto da malha a 12 m ou mais do gancho, com a
    linha livre de fio a 2 m e caminho até ele. Até 3 tentativas andando; na 3ª, o lugar dela passa a ser onde está e o próximo
    lance é liberado. Nenhuma espera fica sem prazo e nunca há teleporte.
  - Compilado a seco com 9+10+11+12: 0 erro novo.
- **Prova na vaga (item 0b):**
  - `p07_fora_malha.cs` põe a criança num ponto SEM malha, a menos de 12 m de um cabo, com a pipa presa nele, e a vigia por 180 s.
    Critério: a mesma pipa_id de volta ao ar em até 120 s e ficando 60 s ou mais.
  - Varredura no fim: nenhuma criança a até 80 m do jogador sem pipa no ar por mais de 120 s seguidos.
  - A vaga passa a ter 20 min.

### Vaga P04_PELE_BRACO_3 (25/11 06:55–07:16): o que ACONTECEU, por item — tudo desfeito
- **Escolha das crianças vazia na 1ª passada:** o filtro de ≤ 35 m usava a distância ao jogador, que ainda não estava na Pracinha.
  Parei o roteiro depois do laço e rodei a continuação (`vaga_B10_cont.sh`). Na continuação, o `tr -d '\r'` virou `tr -d ''` (escape
  dentro do Python que gerou o roteiro): os nomes foram com CR, o `p07_medir` não compilou ("Invalid expression term '|'") e NENHUMA
  medida da continuação rodou. Corrigido no roteiro depois da vaga.
- **(0) Laço:** o TESTE RODOU e o resultado foi bom (`medidas/LACO9_Arthur_resumo.txt`).
  - O Arthur, posto a 6 m do gancho do laço e a 30,9 m do posto: **0 enrosco em 300 s**.
  - A MESMA pipa (689833040) voltou ao ar em 132 s (andou até o posto) e **ficou 172 s no ar** até o fim.
  - Varredura: 0 criança a até 80 m sem pipa no ar por mais de 120 s.
  - Contador do Play inteiro do Arthur: Enroscos=1, SoltasCaindo=1 (antes: 50/49).
  - Mesmo assim o 10+12 foi DESFEITO: a tabela junta o item 0b ao laço e o 0b não mediu.
- **(0b) Fora da malha:** NÃO MEDIDO (nome com CR). Nenhuma criança estava fora da malha nesta sessão (`corpos.txt`: naMalha=True em todas).
- **(1) Braço:** NÃO MEDIDO (mesma causa). O aplicar9 foi desfeito.
- **(2) Pegada:** NÃO MEDIDA. O aplicar11 foi desfeito.
- **Estado:**
  - Personagem, PoseCalculadaGenies, Rival, Missao, PersonagemMovel e CarretelNaMao IGUAIS às cópias de antes desta vaga; ClipesPipaNpc apagado.
  - Compila com falhou=False e erros_console=0.
  - md5 dos originais e do jogador intacto; save 5e2f.
- **Correção da mensagem do commit 7f8f1aa2f:** "laço NÃO passou" saiu do gatilho que junta o 0b. O teste do laço PASSOU e foi
  desfeito só porque o 0b não mediu.
- **Pedido 7: continua ABERTO** (falta a prova do 0b e a correção ficar no jogo).

### Volta do Arthur (132 s) — decomposição e corte (25/11 07:50, fora do Unity)
- **O log da B10 NÃO tem a hora de cada fase:** só VIGIANDO 1,1 s e VOLTOU 132,8 s, mais o contador `SemCeuDepoisDoFio=5`
  (replanejamentos sem lugar no Play inteiro). A decomposição abaixo é pelo CÓDIGO, com esse contador; os números são estimativa.
  - Andar até o posto: 30,9 m a 1,8 m/s ≈ 17–22 s.
  - Replanejar o céu: cada tentativa sem lugar ficava PARADA 15 s (`Missao.cs` ReplanejarLongeDoFioAosPoucos). Com 1–3 tentativas,
    15–45 s.
  - Relançar e a linha passar de 15 m: o resto, ≈ 65–95 s, sem medida.
- **O que mudou (no `aplicar12.py`):**
  - ela CORRE até o lugar (4,5 m/s; o PersonagemMovel toca "correr" acima de 3,2 m/s): ≈ 7 s;
  - a volta do chão ao posto depois de pegar a pipa caída também é correndo (era 2,4 m/s);
  - o relançamento no posto, com a mesma pipa na mão, sai em 3 s (eram 7 s);
  - sem lugar no céu, tenta de novo em 2 s (eram 15 s parada).
  - Estimativa: 132 → ~80–95 s. Ainda não garante folga sob 90 s, porque a subida até 15 m de linha não foi medida.
- **Medição nova:** o `p07_medir` grava `FASE` da criança vigiada (andando, esperarCeu, estado da pipa, linha > 15 m, correndo,
  voltando, levando, distância ao posto) a cada mudança. A vaga _4 vai dar a decomposição real.
- Compilado a seco com 9+10+11+12: 0 erro novo. Simulador (caminho feliz): os 4 itens passam.

### Volta do Arthur — decomposição completa pelo código e corte (25/11 08:20, substitui a anterior)
- **Subida (lançar até a linha passar de 15 m): ≈ 2 s, não 65–95 s.**
  - `Pipa.cs:453-463` (`Lancar`): a pipa nasce 5 m a favor do vento e 4 m acima da mão, linha 6,4 m.
  - `Rival.cs:161`: na fase 0 ela dá linha enquanto lineLength < L.
  - `Pipa.cs:584-590`: a linha cresce até releaseSpeed 8 m/s (`Pipa.cs:50`), presa à distância + 1,2 m.
  - `Rival.cs:159`: a pipa é puxada para um alvo 4 m à frente da linha.
  - `Pipa.cs:697`: velocidade mín(assistSpeed 9 m/s (`Missao.cs:443`), 1,2 × distância) ≈ 4,8 m/s.
  - Resultado: 6,4 → 15 m em ≈ 1,8 s.
- **Logo, os 132 s foram quase todos ANTES de soltar a pipa, em esperas do roteiro da volta:**

  | Fase | Fonte no código | Antes |
  |---|---|---|
  | 1º bloqueio | `relaunchAt` + `PodeLancarAqui` | ≈ 2 s |
  | Andar até o posto | ≥ 31 m a 1,8 m/s | 17–28 s |
  | Replanejar o céu sem lugar | `Missao.cs:1047`, PARADA 15 s por tentativa (`SemCeuDepoisDoFio=5` no Play) | até 30 s |
  | Teste de fio de 2 m no posto (aplicar12) | reprovava o céu já aprovado → andar de novo para um posto novo | +20–40 s por volta |
  | Prazo de chegada sem callback | `levando` | 40 s |
  | Relançar | `relaunchAt` | 0,5 s |
  | Subir até 15 m | ver acima | ≈ 2 s |

- **O que mudou (aplicar12, cópias datadas em `antes/`):**
  - corre a 4,5 m/s (clipe correr);
  - replanejar tenta de novo em 2 s (eram 15 s);
  - o teste de fio repetido no posto saiu: o céu já é aprovado pelo `EspacoPipas.CeuLivre` da mão do posto, com folga;
  - prazo de chegada de 20 s (eram 40 s);
  - relançamento depois de voltar com a pipa caída em 3 s (eram 7 s).
- **Novo total estimado para o caso do Arthur:** 2 + 7–11 (correndo 31–50 m) + ≤ 5 (replanejar) + 0,5 + 2 ≈ **17–21 s**. Pior caso,
  com o prazo de 20 s e 2 replanejamentos: ≈ 40 s. Folga larga sob 90 s.
- Compilado a seco com 9+10+11+12: 0 erro novo.
- Simulador: caminho feliz com os 4 itens passando; laco_lento (132 s, o dado real da B10) com o laço reprovado, como deve.
- A vaga mede as FASES reais da criança vigiada.

### Vaga P04_PELE_BRACO_4 (25/11 08:30–08:38): ABORTADA duas vezes, nada aplicado, nenhuma fase medida
- **1ª passada:** memória livre antes do Play 14,2 GB. A conferência abortou em 43 s com "0 quadros em 10 s com Samuel".
  - É defeito MEU no roteiro: a medida da conferência usava o rótulo `CONF9_`, que cai no modo NORMAL do `p07_medir` (só mede quem
    puxa a pipa do fio), e deu 0 quadros.
  - O simulador não pegou porque mapeava `CONF9` para a resposta do modo base.
  - Corrigido: a conferência mede no modo BASE (`BASE9C_`).
- **Retomada com o Unity aberto (08:37):** a checagem de memória antes do Play deu 7,8 GB livres (exige ≥ 12 GB) e abortou. O Unity,
  aberto desde a 1ª passada, já ocupava a diferença.
- **Estado:**
  - aplicar9/10/11/12 desfeitos; Rival, Missao, CarretelNaMao e PoseCalculadaGenies sem diferença do HEAD; ClipesPipaNpc apagado;
  - compila com falhou=False e erros_console=0;
  - Unity fechado; save 5e2f; QualitySettings limpo;
  - a trava foi solta (já está com a B30); commit 236feec33.
- **Tempos reais das fases da volta do Arthur:** NÃO MEDIDOS (o laço não rodou).
- Linha P04_PELE_BRACO_4 de volta no fim da fila.

## FECHAMENTO FINAL do pedido 7 — FECHADO (25/11, ordem do Eduardo repassada pelo coordenador)
O pedido 7 é "pipas presas nos fios": o NPC tira a MESMA pipa do fio e volta a empinar, sem pipa nova e sem acumular. O que está no
jogo é o provado em 24–25/11. Os 6 arquivos (Rival, Missao, PersonagemMovel, PoseCalculadaGenies, CarretelNaMao, Personagem) estão
iguais ao HEAD (md5 sem CRLF conferido 25/11): Rival 94b86624…, Missao 099e1487…, PersonagemMovel bb0cbfb8…, PoseCalculadaGenies
cbc58a88…, CarretelNaMao ac028d20…, Personagem d1f97227…. Não há ClipesPipaNpc nem clipes/pose `_npc`. As vagas P04_PELE_BRACO_5/_6
foram CANCELADAS; aplicar9/10/11/12 NÃO foram aplicados.

| Prova | Número | Onde |
|---|---|---|
| Enroscos naturais em 5 min | antes **3** (maço de 4, 5 presas no fim) → depois **0** (2 × 5 min e 2 min; NAT5 270 s + 130 s, maço ≤ 1 só durante cada puxada) | `tools/pedidos_2026-11-23/p07_pipas_fio/medidas/antes_*`, `depois_*`, `NAT5_serie.csv`, `PUX4_Vitor_serie.csv` |
| A MESMA pipa (mesmo pipa_id) volta ao ar | Vitor 82 s, Manu 47 s, Samuel 47 s (V2); Manu 47,6 s, Vitor 60,3 s (FOTO); Samuel 31 e 33 s, Vitor 76 s (B14) | `medidas/v2_pedido7.txt`, `medidas/foto_resumo.txt`, `medidas/rodada_*/PUX9_*_resumo.txt` |
| Pipas acumuladas | **0 presas no fim** em todas as medidas; PeloLimite=0, Abandonadas=0; limite 4 por NPC / 8 no total; provocadas 6 de uma vez → máx. 4, 0 no fim | `medidas/reteste_prov_resumo.txt` |
| Gancho no fio desenhado | pior **0,5 cm** da superfície do fio (≤ 5 cm); 0 enroscos longe de fio | `medidas/v2_regressao_fio.txt`, `medidas/fio_visivel.txt` |
| Foto da criança puxando com a pipa presa no quadro | **`production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/FOTO8_Vitor_puxando_perto_Arthur_2_2.png`** (criança 17% da altura do quadro, pipa 6%); também `_2_1.png` | pasta de evidência |
| Mesma pipa de volta / fio limpo | `PUX4_Vitor_voltou_Vitor_1.png`, `NAT5_voltou_Manu_1.png`, `NAT5_voltou_Samuel_2.png`; `NAT5_fio_fim.png` | pasta de evidência |
| Custo | PipasEnroscadas 0,10–0,32 → **0,00–0,02 ms** | tabela "Custo" acima |

### Observado, fora do pedido, NÃO corrigido
- Pele do braço no clipe de empinar original: entra no tronco até 11,6 mm (1 quadro da puxada); 4,1 mm em 123 de 126 quadros do clipe
  puro (`production/qa/bugs/BUG-PELE-PUXADA-2026-11-25.md`).
- Mão × carretel no clipe puro (sem a pose calculada): **15,9 mm** dentro (Vitor e Mel 2, `medidas/b8_tabela.txt`); com a pose do jogo, 0,0 mm.
- Criança fora da malha de navegação: o `PersonagemMovel` não anda nem chama `aoChegar` se o agente nasce a mais de 3 m da malha
  (PersonagemMovel.cs:93). Não foi visto em nenhuma sessão medida (naMalha=True em todas).
- Correções preparadas e NÃO aplicadas (só em `tools/pedidos_2026-11-23/p07_pipas_fio/`): aplicar9 (braço do NPC), aplicar10 (40 s na volta ao
  posto; com ele apareceu o laço do Arthur, 11 enroscos no mesmo gancho — sem ele, não visto), aplicar11 (pegada), aplicar12 (laço e fora da malha).
  Roupa na axila: `BUG-ROUPA-NPC-AXILA-2026-11-24.md` (P11/Eduardo).
