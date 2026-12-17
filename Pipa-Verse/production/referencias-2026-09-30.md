# Referências analisadas (30/09/2026) — o que aproveitar no Pipa Verse

Pasta: `D:\Pipa Verse\referencia\`. Análise feita por leitura do código; nada foi copiado ainda.
Destino: Unity 6000.3.25f1, URP, jogador Genies Humanoid com CharacterController + PlayableGraph, NPCs Meshy com NavMeshAgent.

| Projeto | Unity | Licença | Uso comercial | Valor para o Pipa Verse |
|---|---|---|---|---|
| Dynamic Parkour System (knela96) | 2019.4 | MIT | sim (manter aviso) | alto: catálogo de técnicas de detecção/alinhamento/IK para a travessia |
| MotionMatching (JLPM) | 6000.2 | MIT | sim | alto, mas grande: locomoção "calculada" de jogador e NPCs |
| active-ragdolls (Sergio Abreu) | 2020.1 | Apache 2.0 | sim (manter aviso + indicar mudanças) | médio: seguir animação com física, acessórios (mochila/boné/capa), reação a impactos |
| Open Project 1 "Chop Chop" (Unity) | 2020.3 | Apache 2.0 | sim | médio: arquitetura (eventos SO, InputReader, estados, save, missões/diálogo, NPC NavMesh) |
| Rope physics (workshop) | 2021.3 | **sem licença** | reimplementar a técnica | alto: linha da pipa e rabiola por Verlet/PBD |
| Unity-City-Generator (OSM) | 2017.3 | **sem licença** | reimplementar | baixo: só a junta em miter e o "drape" por raycast |

## 1. Travessia / parkour (já em uso parcial)
O que o Pipa Verse já faz melhor que a referência: clipes por faixa de altura + motion warping da raiz + IK absoluta de mãos e pés + regra "sola nunca abaixo da superfície" (medido hoje: 0 penetração no chão, ≤1 cm no muro, mãos 1–3 cm do topo, distorção de osso 0,05 mm).
A trazer do Dynamic Parkour System:
- **Detecção em dois estágios com rejeição** (`VaultReach.CheckAction`): ray na face + ray no topo; rejeita se topo e face são colliders diferentes ou se o collider sob o pé é o mesmo do topo (evita "escalar" rampa/laje contínua). Essencial para carros e lajes.
- **Scan vertical empilhado** (7 raios a cada 0,15 m) para achar a borda sem altura fixa (`DetectionCharacterController.FindLedgeCollision`).
- **Braced vs free** pelo teste de parede na altura dos pés (`FindFootCollision`): decide se o pé apoia no muro (muro) ou pendura livre (carro, grade).
- **IK que substitui só o eixo de profundidade** (`CalculateIKPositions`): pé/mão encostam no muro sem puxar o membro de lado.
- **Anti-queda de borda com projeção na tangente + "descer" com input sustentado 0,15 s** (`CheckSurfaceBoundary` + `VaultDown`) para lajes e telhados.
- **Peso de IK por curva do clipe** e **janelas de match por osso** (mão 0–0,56; pé 0,7–1,0): já reproduzido pelos pesos de apoio medidos na trajetória.
- Não copiar: lerp linear da raiz, dependência de `localScale`/tags, igualdade exata de normais, `Animator.MatchTarget` literal (não vale com PlayableGraph).

## 2. Locomoção realista: Motion Matching (decisão do Eduardo)
- Pacote `com.jlpm.motionmatching` (MIT): base de poses em BVH, busca por features (trajetória + pose) com Burst, blending por inertialization, foot lock com IK de duas juntas, retarget por T-pose para Humanoid, máscara para misturar com Animator (braços no Animator empinando pipa, pernas no motion matching).
- Bloqueios a corrigir antes do build: `asmdef` referencia `Sperlich.SDraw` inexistente; `using UnityEditor` sem `#if UNITY_EDITOR` em `MotionMatchingController.cs` e `GizmosExtensions.cs`; `LockFPS` força `targetFrameRate` global; base lida de StreamingAssets por `File.ReadAllBytes` (ok no Windows).
- Limitação principal: precisa de um banco de locomoção grande (andar/correr em todas as direções, curvas, partidas, paradas — o exemplo tem ~5 min a 60 fps). Nossas ~11 capturas CMU não bastam; o banco de exemplo `jl_motionMatching_hd.txt` (MIT) serve para validar no Genies.
- Integração: jogador = subclasse de `MotionMatchingCharacterController` movendo com `cc.Move`; NPCs = `agent.updatePosition=false`, trajetória prevista pelos `path.corners`. Falta IK de terreno pós-retarget (o pacote assume piso plano).
- Mesmo sem adotar o motion matching, valem: `Spring.cs` (molas críticas para trajetória/câmera/ajuste cápsula↔animação), `Inertialization.cs` (troca de pose sem crossfade), `TwoJointIK.Solve`, ajuste e limite de distância cápsula↔animação.

## 3. Física de corpo e acessórios: active ragdoll
- Estrutura de 2 corpos (animado invisível + físico com ConfigurableJoint por osso seguindo `targetRotation`), `ConfigurableJointExtensions.SetTargetRotationLocal` é a peça central. Estabilizador cinemático (drive 1000/50/800) mantém o tronco em pé; `SetStrengthScale` amolece nos impactos.
- Custo: 500 Hz e 16 rigidbodies por personagem — não serve para todos os NPCs. Usar como LOD perto/impacto, com timestep 0,01–0,0167 e solver 12–20 só nos ragdolls.
- Acessórios: **boné** filho do osso Head com `Physics.IgnoreCollision` com a cabeça (o "estouro" era depenetração) e malha justa; **mochila** = Rigidbody 1–3 kg com ConfigurableJoint no UpperChest (linear Limited 0,02, rotação 10–20°), alças como skinned mesh no mesmo esqueleto ou Cloth; **capa** = 3–5 corpos leves em cadeia ou Cloth com cápsulas do tronco.
- Impacto: `OnCollisionEnter` com `impulse.magnitude` acima do limiar → força 0,1 e estabilizador off, recuperando por Lerp.

## 4. Arquitetura de jogo: Open Project 1
- Copiar quase igual: canais de eventos em ScriptableObject (`VoidEventChannelSO` etc.), `InputReader` como SO com troca de mapas (gameplay/diálogo/menu — resolve "o jogador anda durante o diálogo/loja"), `TransformAnchor`, `GameStateSO`.
- Adaptar: `DialogueManager` + `QuestManagerSO/StepSO` (missão da demo), `SaveSystem` com GUID de SO e `.bak`, máquina de estados em SO para NPCs (Pathway/Roaming/Chasing/FaceProtagonist), `InteractionManager` com interface `IInteractable` para lojas e NPCs, Timeline pausável para cutscenes.
- Movimento: `verticalPull` no chão, pulo variável, slide pela normal (`OrthoNormalize`), `HasHitHead`; corrigir a dependência de framerate do `AscendAction`.
- Porte: Cinemachine 3, `FindObjectsByType`, regerar input actions.

## 5. Linha da pipa e rabiola: Verlet/PBD (reimplementar)
- Núcleo: `pos += pos - prev; pos += g·dt²` + restrição de distância ponderada por massa inversa, 10–20 iterações, âncoras com massa 0 (mão/carretel e pipa).
- Acrescentar: damping (`(pos-prev)*0.99`), arrasto de vento por segmento, restrição unilateral (só puxa) para a linha afrouxar, comprimento variável (soltar/recolher inserindo/removendo pontos), colisão por `SphereCast` contra telhados e fios.
- **Corte de linha**: na interseção de segmentos de duas linhas, dividir o array e soltar a âncora da pipa; o trecho solto cai por Verlet. Rabiola = segunda cadeia curta (10–20 pontos) presa à base da pipa, com arrasto alto, renderizada como fita.
- 50–150 m de linha → 40–80 pontos; se pesar, Jobs/Burst.

## 6. Cidade
- OSM generator é protótipo acadêmico (2017, sem meio-fio, sem tráfego). Aproveitar só a junta em miter para offset de polilinha (rua/calçada/meio-fio) e o "drape" por raycast por vértice; ancorar prédios pelos cantos (base no mínimo, embasamento até o máximo) — padrão certo para encosta.
- Veículos e tráfego: nenhuma referência da pasta cobre. Falta buscar outra fonte.

## Ordem sugerida
1. Linha da pipa por Verlet (corte real, rabiola) — impacto direto na jogabilidade, esforço médio.
2. Detecção em dois estágios + braced/free + anti-queda de borda na travessia — esforço baixo.
3. Acessórios com joint/IgnoreCollision (boné, mochila, capa) — esforço médio.
4. InputReader + canais de eventos (trava andar em diálogo/loja) — esforço baixo.
5. Motion matching para jogador e NPCs — esforço alto; começa validando o retarget no Genies com o banco de exemplo.
6. Active ragdoll como LOD de impacto — depois do 5.
