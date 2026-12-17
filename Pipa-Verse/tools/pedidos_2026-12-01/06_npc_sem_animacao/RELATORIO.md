# Item 6: relatório da correção (02/12/2026)

**Pedido do Eduardo (verbatim):** "npc andando sem animaçao so flutuando, e um deles pelo movimento da mao era pra ter um celular e nao existe."

**Status: A, B e C (NavegacaoNpc.cs, GrupoNpc.cs) APLICADOS E COMPILADOS (0 error CS); D (GestosNpc.cs) COPIADO PARA ASSETS com o Unity fechado (10:02), NÃO COMPILADO: compila na próxima abertura do editor.** Depois disso o `NavegacaoNpc.cs` passou a ser juntado com a versão b20 pelo agente "porte b20", e eu não mexo mais nele. A, B e C compilaram às 08:3x de 02/12 (Tundra build success, 0 `error CS` no Editor.log). Nada foi medido em Play (lei feedback-so-codigo-sem-medir).

> **Registro de regra:** antes da correção de regra do coordenador, eu cheguei a entrar no Play (sem gravar). Saí na hora, sem medir nada e sem tirar nenhum print.
> - O save do Eduardo foi conferido com `cmp`: `jogador.json` (md5 5e2f…) e `.bak` estão iguais à cópia.
> - Rodei `com_gravar.cs`.
> - O script de medição que eu tinha preparado (`tools/ue/rs/lote0112_06_medir.cs`) foi APAGADO, junto com a cópia do save.
> - `git status PipaVerse-Unity63/ProjectSettings` está limpo.

## Arquivos alterados (lista exata para o commit)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/NavegacaoNpc.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/GrupoNpc.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/GestosNpc.cs` (correção D: celular fora do corte de malha pequena — copiada para Assets, md5 33b86f72…, não compilada)
- `tools/pedidos_2026-12-01/06_npc_sem_animacao/RELATORIO.md` (este arquivo)
- Cópias de trabalho, opcionais no commit: `tools/pedidos_2026-12-01/06_npc_sem_animacao/antes/` (originais, md5 fb4833…/2dc783…) e `novo/`.

Não é meu: `Mundo/LugaresCidade.cs` também aparece modificado, mas foi outro agente.

## O que foi feito (correções A, B e C da análise)

**A. Animação pela velocidade real em todos os ramos (`NavegacaoNpc.cs`).**
- Criei um método único, `AnimarPelaVelocidade(info, dt)`. Ele é chamado nos ramos travessia (beira da pista), `pausado`, `esperaGrupo`, `espera`, "chegou" (agenda) e andando.
- Saíram os 5 `p.Tocar(idle)` fixos e o bloco de animação antigo do ramo normal. Nada ficou em paralelo.
- Histerese:
  - vai para a espera só depois de 0,3 s abaixo de 0,15 m/s;
  - volta ao andar só acima de 0,25 m/s.
- O ritmo do andar continua `vel / VelocidadeNatural`, com o mesmo piso e teto de 26/11.
- Com `AgendaAnima` (banco, vitrine, barraca), a agenda continua animando.

**B. Parar é parar (`NavegacaoNpc.cs`).**
- Criei `PararAgente()`, que faz `isStopped = true` e `velocity = 0`.
- Ele é usado em todos os lugares que paravam o agente: travessia, `Pausar(true)`, `pausado`, `esperaGrupo`, `espera` e "chegou".

**C. O acompanhante não "chega" enquanto o líder anda (`NavegacaoNpc.Seguindo` + `GrupoNpc.cs`).**
- O ramo "chegou" pula quando `Seguindo` está ligado.
- O GrupoNpc liga o `Seguindo` com o líder acima de 0,2 m/s. Ele continua ligado até o líder cair abaixo de 0,15 m/s.
- O GrupoNpc desliga o `Seguindo` em três casos: na visita (ir até a porta), quando está ocupado e no `Desfazer`.

## Conferência por código (a conta)

**Antes:**
- O alvo do acompanhante fica 0,45 s × v do líder à frente. A ~1,3 m/s isso dá ~0,58 m.
- O "chegou" disparava a 0,25 + 0,2 = 0,45 m.
- A cada tique de 0,2 s do GrupoNpc ele fazia `IrPara` (andar), depois "chegou" (`isStopped` + clipe de espera), e assim por diante.
- Isso dá até 2 trocas de clipe a cada 0,2 s, ou seja, até 10 por segundo.
- `Personagem.Tocar` só reaproveita o clipe se for o mesmo (`Personagem.cs:483`). Por isso cada volta ao andar criava um playable novo, começando no tempo 0 e misturado em 0,3 s. A passada nunca chegava ao meio.
- Enquanto isso, a raiz seguia por inércia, freando a 3,5 m/s². De 1,3 m/s até parar, isso é 1,3²/(2·3,5) ≈ 0,24 m a cada parada, deslizando com a pose parada.

**Depois, com o líder andando:**
- O acompanhante nunca entra no "chegou".
- O GrupoNpc limita a velocidade a pelo menos 0,25 m/s (`Clamp(…, 0,25, …)`) e o alvo está sempre à frente. Assim, a velocidade não fica 0,3 s abaixo de 0,15 m/s.
- Resultado: o andar segue sem trocar de clipe enquanto o líder anda (0 troca/s), no ritmo da velocidade real, que é a mesma conta do deslize de 26/11 (0,060 m/s).

**Depois, ao parar:**
- A velocidade vai a 0 na hora. O deslize por inércia de até 0,24 m passa a ser 0.
- O andar fica no máximo 0,3 s no ritmo mínimo (0,08 × 1,4 ≈ 0,11 m/s no pé, ≈ 3 cm) e passa para a espera em 0,4 s.
- É 1 troca de clipe por parada.

**Corpo de lado:**
- No ramo andando, o giro continua pela velocidade (como era).
- Nos ramos parados a velocidade agora é 0, então não existe mais "raiz andando com o corpo virado".

### O que conferi para não quebrar outras coisas
- **`IrParaExato` (banco, P04 SENTAR v3):** o `Seguindo` só é ligado pelo GrupoNpc. A chegada e o `stoppingDistance` dele estão intactos. Zerar a velocidade na chegada só remove o resto de frenagem, então o corpo para mais perto de onde o clipe começa.
- **`TarefasNpc.Chegou` / `AndarAte`:** a propriedade `Chegou` não mudou.
- **`DesvioNpc.Travado`:** só conta como travado quando `!isStopped`. A velocidade zerada só acontece com `isStopped`, então não dispara um falso travado.
- **`LodPersonagens.Deslocando`:** usa a velocidade da raiz, que agora é 0 de verdade quando parado.
- **Fuga:** não foi tocada, já animava pela velocidade.
- **Clipes:** nenhum clipe novo, nada no Blender, o clipe `andar` não foi mexido (pipa-verse-andar-npcs-fica).

## Celular: diagnóstico pela leitura do código e dos assets → H3 (não mexi no celular nem na pose)

**H1, o objeto não é criado ou fica desligado: NÃO.**
- O celular é criado e ligado pela mesma condição que toca a pose (`Atual == Celular && peso > 0,35`, `GestosNpc.cs:169`).
- `Resources/Gestos/Celular.prefab` existe, com os 3 MeshRenderer `m_Enabled: 1`. Ele aponta para `Objetos/celular/celular.gltf` (guid 1c21586c…), que tem o `.bin` ao lado.
- Ele não fica embaixo do `av.Raiz`, então os `Mostrar(false)` não o escondem.
- Está na camada Default, que não tem distância de corte (`DistanciaDeCorte` só corta as camadas 14, 15 e Moradores).
- O GPU Resident Drawer (que corta malha pequena desde 05/11) fica DESLIGADO no nível 0. É o nível em que o editor dele roda: os logs dizem "nível 0 (Automático, último nível estável)". O vídeo tem data de 01/12 15:35 e não há Player.log depois de 23/11, então foi gravado no editor.
- Mesmo nos níveis 1 e 2 do editor (lodBias 2, FOV 65°), o corte só aconteceria além de 0,115·2/(0,006·1,274) ≈ 30 m. No vídeo a distância é de 8 a 15 m.

**H2, mão errada ou longe da mão: NÃO.**
- A pose aprovada segura o celular na mão DIREITA (`gesto_celular_APROVADA_fonte.py:2-3`), e o código prende o celular na `RightHand`.
- O encaixe põe o centro do celular a 0,9 mão de comprimento ao longo da mão e 0,25 para fora da palma, ou seja, na palma.
- O modelo tem 2 unidades no eixo Y do prefab. A escala `comprimento_maos·Lm/2` resulta em 11,5 × 5,8 × 0,7 cm.

**H3, existe mas não se vê: SIM, pela conta.**
- A 9 m, em 1080p com FOV 65°, o celular ocupa 0,115/(9·1,274)·1080 ≈ 11 × 5 px.
- A textura é escura (cor média 57, 88, 81) e a tela fica virada para o rosto dele.
- Visto de trás e de lado, contra a camiseta preta e atrás dos dedos, some na imagem.
- Pela decisão já tomada (celular e pose aprovados), não mudei nada. A foto de prova ficou proibida pela regra nova. Fica para o Eduardo decidir se quer o celular maior ou mais claro.

**D. Celular na build (ordem do coordenador, 02/12: "está DENTRO do pedido") — COPIADO PARA ASSETS, NÃO COMPILADO:**
- Copiado às 10:02:59 de 02/12, com o Unity fechado (nenhum Unity.exe aberto) e com a trava do arquivo `travas/GestosNpc.cs`, que já foi solta.
- O arquivo em Assets era idêntico a `antes/GestosNpc.cs` (`cmp` ok, md5 50c7021c…). Depois da cópia o md5 é 33b86f72770441594411bfee32e5ed5a, igual a `novo/GestosNpc.cs`.
- Fica em `GestosNpc.cs:187`.
- Não foi compilado: pela regra nova, o Unity não é aberto por mim.
- Regra nova de 02/12 (feedback-esperar-quando-ele-manda): copiar para Assets só com o Unity FECHADO; não abrir, não compilar, não dar Play. Parei a espera pela trava do editor.
- O Unity (PID 27460) estava aberto por outro agente. Esperei ele fechar e só então copiei, como descrito acima.
- API conferida sem o editor:
  - `get_/set_smallMeshCulling` existe em `UnityEngine.CoreModule.dll` do 6000.3.25f1;
  - o próprio URP usa a propriedade num `MeshRenderer` (`com.unity.render-pipelines.core/Runtime/GPUDriven/Components/DisallowSmallMeshCulling.cs:45`, `renderer.smallMeshCulling = allow`);
  - por isso a linha é `if (r is MeshRenderer mr) mr.smallMeshCulling = false;`. Ela vale tanto se a propriedade estiver em `Renderer` quanto em `MeshRenderer`.
- Compilação: fica para a próxima abertura do Unity, que é do coordenador.
- Na build desta máquina, o Player.log de 23/11 traz "[PcFraco] … lodBias 0,7". Com `MaquinaFraca`, o `Horizonte` usa 1,0 % de tela mínima.
- Com o nível Média ou Alta escolhido à mão, o GPU Resident Drawer fica ligado. Ele corta malha pequena e o celular sumia além de 0,115·0,7/(0,01·1,274) ≈ 6,3 m. O corpo do morador é SkinnedMesh, fica fora do GRD e continua aparecendo.
- `GestosNpc.Criar`: em cada MeshRenderer do objeto criado (celular, lata), `smallMeshCulling = false`.
- O modelo, o encaixe, a escala e a pose do celular não mudaram (estão aprovados).
- Distância máxima: o celular só fica ativo durante o gesto. Além da distância de corte dos moradores (70/100/140 m), onde o corpo some, ele mede menos de 1,5 px.
