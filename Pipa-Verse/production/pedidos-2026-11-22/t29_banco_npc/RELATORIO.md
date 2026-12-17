# T29: NPCs ficavam de pé dentro do banco depois de levantar

## Pedido
Foto do Eduardo: um menino e uma moça em pé DENTRO de um banco de praça, com as pernas atravessando o assento. Eles tinham estado sentados ali e se levantaram.

## Causa (achada no código e medida no Play)
**`Mundo/AgendaNpc.cs`, linha 62, existe desde o 1º commit (13/10):**

```csharp
if (nav == null || !nav.Ativa && fase != Fase.Fazendo) return;
```

- Para levantar, a agenda toca "levantar" e passa para a fase `Saindo`. Enquanto isso a navegação continua suspensa (`Suspender(true)`), então `nav.Ativa` é falso.
- Com isso, essa linha saía do `Update` antes de contar o tempo. A fase `Saindo` nunca acabava.
- Resultado: o morador ficava **para sempre** de pé no lugar do assento, com as pernas dentro do banco.
- Mesmo que a fase acabasse, ninguém andava para a frente: o clipe "levantar" é no lugar. O `OcupanteCenario` (cenário SentarBanco do GTA4) tinha esse mesmo defeito, por 1,4 s, e depois o NPC "pulava" para o NavMesh mais perto.
- **Medido no Play (antes):** 3 de 3 moradores que levantaram ficaram travados em pé no banco por 129–132 s, até o fim da rodada. Ficaram com `tFase` = 0,00 e a navegação desligada. Pernas × banco no levantar: **até 1323 vértices dentro, 20 mm**.
- **T21 e otimizações:** não foram a causa.
  - A T21 de 19/11 só mudou a máscara do raio do pé (`PesNoChaoNpc`, sem a camada 13).
  - O O12/t16 de 12/11 tornou os bancos um obstáculo recortado do NavMesh. Isso está certo e continua.
  - O defeito já estava na linha de 13/10.

## O que mudou
Cópias de antes em `tools/pedidos_2026-11-22/t29_banco_npc/antes/`.

**`Mundo/AgendaNpc.cs`**
- A fase `Saindo` passa pelo `Update` mesmo com a navegação suspensa.
- Conversa ou irritação não interrompem o levantar. Se começar uma briga, a reação assume o corpo e a navegação volta depois dela.
- Ao levantar, o corpo vai do assento até a chegada, 0,45 m à frente do banco e no NavMesh. Ele vai junto com o clipe, na mesma curva já usada pelo `Morador` (STAND) e pelo `RecolherNoite`.
- Só depois disso ele volta ao NavMesh, já fora do recorte do banco, e anda sem passar pelo banco.
- O sentar agora desliza junto com o clipe (0,8 × a duração). Antes deslizava em 0,6 s e as canelas cruzavam o assento.
- `Sentado` inclui quem está levantando, e `PodeAgrupar` fica falso nessa hora. Assim nenhum grupo, partida ou tarefa tira o morador dali no meio.

**`GTA4/Populacao/OcupanteCenario.cs`** (cenário SentarBanco, inclusive quem já nasce sentado)
- Mesmo levantar até a chegada e mesmo sentar junto com o clipe.
- Quem é tirado no meio do sentar também levanta até a chegada.

## Prova no Play por setores
Save do Eduardo devolvido: `cmp` ok, md5 5e2f9d40… Os bancos testados são Banco_025 e Banco_026, na praça da pista de skate.
Script: `tools/ue/rs/t29_banco.cs` e `tools/pedidos_2026-11-22/t29_banco_npc/rodada.sh`. Logs a 10 Hz em `tools/pedidos_2026-11-22/t29_banco_npc/medidas/` (`antes_log.txt`, `depois_log.txt`, `foto_log.txt`).

| Pernas (malha) × banco (MeshCollider) | Antes | Depois |
|---|---|---|
| Terminou de levantar | **não: travado 130 s** | sim, em ~1,1 s (3 de 3) |
| Ao levantar | até 1323 vért. / 20 mm | cai a **0** em 0,2–0,3 s |
| De pé, fora do banco e andando | travado dentro | **0 vértices** |
| Em pé no lugar de um assento (contagem geral) | 3 | **0** |

**Fotos** em `production/qa/evidence/pedidos_2026-11-22/t29_banco_npc/`:
- antes: `antes_*`;
- depois: `depois_*`, `foto_0*` e `frente_guinada0.png` (moradores de pé à frente do Banco_025, fora dele).

O Banco_025 fica debaixo de uma árvore e as fotos ficaram fracas. As medidas acima são a prova principal.

## O que sobrou (achado na medida, ainda NÃO corrigido)
- **Sentado parado, as coxas e a panturrilha entram no assento.** Medi 14, 133 e 1011 vértices, até cerca de 20 mm, conforme o corpo do NPC.
- Isso é anterior a esta tarefa: a altura do "sentado" no banco é fixa e não é medida na malha do Genies, como a cadeira do `Morador` já faz. Suspeito também do `PesNoChaoNpc.LimitarSentado` (t08, 12/11), que segura o corpo para baixo.
- Próximo passo: medir na malha e subir o corpo o que falta, como o `Morador.ElevarNaCadeira`. Precisa de outra vez na fila do Unity.

## Etapa 2 (23/11, 10:15–10:25): pernas dentro do assento com o NPC sentado. Tentativa REPROVADA por mim e revertida.
O coordenador pediu 0 vértices dentro também sentado. Fiz e testei no Play por setores, com o save devolvido (md5 5e2f9d40…).
- **O que foi testado:** a malha do avatar sentado era medida contra o colisor de malha do banco (novo `Mundo/AssentoBanco.cs`). Com essa medida, o corpo subia o que faltava e ia um pouco para a frente. Os pés voltavam ao chão pelo IK da perna (`PesNoChaoNpc.PlantarSentado`).
- **Resultado medido** (`tools/pedidos_2026-11-22/t29_banco_npc/medidas/solido_log.txt`):
  - Morador 11: **0 vértices** sentado, levantando e andando. Mas o corpo subiu 10 cm, e os pés ficaram 9 cm no ar.
  - Morador 01: 8 vértices nas pernas (6 mm).
  - Malandro: a conta pediu 17 cm de subida e 9 cm para a frente, acima do limite. Ficou com 120 vértices nas pernas e 20 mm dentro, com os pés 13 cm no ar.
- **Por que reprovei:** isso troca uma falha da LEI (perna no banco) por outra (pé flutuando de 9 a 14 cm). Não deixei assim. Revertido para o estado que compila, com a 1ª correção (levantar) e a mudança do T23 no `PesNoChaoNpc` preservadas. As cópias da tentativa estão em `tools/pedidos_2026-11-22/t29_banco_npc/etapa2_reprovada/`.

**Achado para a próxima vez no Unity** (já voltei ao fim da fila):
- A subida que zerou o morador 11 foi de 10 cm. Isso mostra que o defeito não é de milímetros.
- A pose "sentado" do jogador, com os pés no chão, põe o quadril ~10 cm abaixo do assento de 0,46 m dos bancos. Põe também as costas atrás da frente do encosto, porque o assento fica no meio do banco, +5 cm.
- O caminho certo é ajustar o lugar do assento e a pose. Hipóteses a testar:
  - assento mais à frente, na borda do banco, como faz o `Objetos.MedirCadeira` (recuo/encosto);
  - quadril na altura medida do assento, com os joelhos dobrando pelo IK até os pés tocarem o chão;
  - em vez de subir o corpo inteiro com os pés no ar.
- O `PesNoChaoNpc.LimitarSentado` não age nos sentados de banco: ele só roda com `suspenso`, que só o `Morador` da cadeira liga. Portanto não é a causa.

**Estado do código agora:**
- `AgendaNpc.cs` e `OcupanteCenario.cs` estão com a correção do levantar (etapa 1, provada: 0 vértices de pé e andando).
- `PesNoChaoNpc.cs` está igual ao do T23.
- `AssentoBanco.cs` foi apagado.
- O código compila, o Play está parado, a trava foi solta e o T29 está no fim da fila.

## 23/11 12:28 — RODADA_FINAL, etapa 3 rodada e3 (aplicar.py gravou 15 edições em 4 arquivos; compilou com 0 erros) — **FALHA**
- Arquivos: `Mundo/LugaresCidade.cs`, `Avatar/PesNoChaoNpc.cs`, `Mundo/AgendaNpc.cs`, `GTA4/Populacao/OcupanteCenario.cs` (cópias de antes em `etapa3/antes/*_2026-11-23.cs`).
- **Morador da cidade 11** (Banco_025): não chegou a sentar no tempo da prova (sentou=False); fase "sentando" sem contato: pernas/corpo 0 vért — inconclusivo.
- **Morador da cidade 01**: NÃO ACHADO na cena (setor não carregado) — não medido.
- **Malandro da praça** (Banco_026): sentou e levantou (1,04 s), mas **pernas×banco 665/642/638 vértices dentro (fundo 20 mm) e corpo×banco 995/138/117** em sentando/sentado/levantando — FALHA. Sentado: pé×chão −16…−15 mm (pé 15 mm abaixo do chão) — FALHA. Joelho máx 81° — PASSA. Tornozelo não medido (NaN).
- Medidas: `tools/pedidos_2026-11-22/t29_banco_npc/medidas/e3_log.txt` (RESUMO na linha 2154). A prova não gravou fotos (0 linhas FOTO no log).
- **12:52 — DESFEITO por decisão do coordenador** (`python etapa3/aplicar.py --desfazer`, com o Unity fechado). Os 4 arquivos ficaram idênticos (`cmp`) às cópias `etapa3/antes/*_2026-11-23.cs`, ou seja, ao estado anterior à etapa 3. A compilação é conferida na reabertura do editor (ver abaixo).
- **13:05 — conferência da volta (estado anterior à etapa 3):** compila com 0 erros (Unity reaberto 12:59).
- Prova `volta` no Play por setores: `t29_banco3.cs` adaptado só na cópia temporária `tools/ue/rs/t29tmp_t29_banco3.cs`, sem os campos da etapa 3, que não existem mais.
- **Malandro da praça** (Banco_026) sentou e levantou (1,03 s). **Pernas × banco e corpo × banco deram 0 vértices** em sentando, sentado, levantando e andando: **PASSA**. Joelho máx 83°.
- O pé × chão ficou sem medida ("?" no log), então o "FALHA" de pé×chão na fase sentado é falta de medida, não prova de penetração.
- Os moradores 11 e 01 não foram encontrados neste Play.
- Log: `tools/pedidos_2026-11-22/t29_banco_npc/medidas/volta_log.txt`.

## 23/11 13:41–13:47 — RODADA_FINAL, etapa 4 rodada e4 — **FALHA, DESFEITA**
- `etapa4/aplicar.py` fez 15 edições em 4 arquivos. Compilou com 0 erros. A prova rodou no Play por setores e os 3 moradores foram achados.
- Bancos: 83 lugares na lista; o jogo rejeitou 31 (chegada fora do chão ou sem caminho).
  - **Bug:** o Banco_025 ainda tinha 1 lugar na lista (e 1 rejeitado), e o morador 11 voltou a ele (chegada 0,434 m, a mesma da e3).
- **Morador 11** (Banco_025): sentou=False. Não sentou de novo — FALHA.
- **Morador 01** (Banco_passeio_013): sentou e levantou (1,20 s). Mas **pernas × banco 878 / 71 / 40 / 981 vértices** e corpo 667 / 23 / 309 / 740, em sentando / sentado / levantando / andando — FALHA. Pé × chão no sentado: −914…56 mm.
- **Malandro** (Banco_026): sentou e levantou (1,10 s). **Pernas 647 / 342 / 304 vértices** (fundo 20 mm) em sentando / sentado / levantando — FALHA. Pé −16…−13 mm sentado. Andando: 0.
- Joelho máx 109° — passa. Tornozelo continua sem medida (NaN).
- **Desfeito** com `etapa4/aplicar.py --desfazer` (Play desligado). Os 4 arquivos voltaram a ser idênticos (`cmp`) ao estado da "volta", que passou na conferência das 13:05. Recompilado às 13:47 com 0 erros.
- Medidas: `tools/pedidos_2026-11-22/t29_banco_npc/medidas/e4_log.txt`. Esta prova não gravou fotos.
