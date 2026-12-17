# API da física única de apoio no chão (P09): ChaoMundo e ApoioNoChao

## PARA P01 (skate/bike) e P06 (trânsito): como trocar um raio de roda ou de pé (24/11 17:30)
```csharp
// antes:  Physics.Raycast(origem, Vector3.down, out var h, distancia, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
// depois: ChaoMundo.Raio(origem, distancia, out var h, transform)           // transform = o seu corpo (pula os seus colisores)
//         ChaoMundo.Raio(origem, distancia, out var h, transform, true)     // + a malha VISÍVEL (camada SoCamera), se o seu era Tri.MascaraCamera
```
- **Máscara:** `ChaoMundo.Mascara` = `Tri.MascaraCenario` sem a camada 13 (corpo físico do GTA4). Com `visual: true`, é `ChaoMundo.MascaraVisual` = `Tri.MascaraCamera` sem a 13.
- **Gatilhos:** sempre ignorados.
- **Origem e distância:** exatamente as que você passa. O raio é só para BAIXO (`Vector3.down`).
- **Devolve:** `true` e o `RaycastHit` do **1º colisor abaixo da origem** (o mais perto, igual ao `Physics.Raycast`), sem os colisores de `dono` e filhos. `false` quando não há chão carregado (o setor não carregou).
- **Custo:** 1 `Physics.RaycastNonAlloc` (buffer de 12, sem alocação) + um laço de até 12 acertos. É o mesmo custo de um `Physics.Raycast` com 1–3 acertos. Os contadores `ChaoMundo.Raios` e `ChaoMundo.SemChao` sobem.
- **Para "o chão embaixo de um ponto"** (o mais ALTO entre `p + acima` e `p − 40 m`, para bicho e visual), use `ChaoMundo.Medir(p, dono, out y, out normal, out col, acima)`. **Para roda e pé, use `Raio`:** a roda não deve subir num objeto que está acima da origem dela.
- **Raio vertical de outra direção** (o `-bt.up` do shape no vert): continue com o `Physics.RaycastNonAlloc` próprio, mas use `ChaoMundo.Mascara` na máscara. A física única é a mesma regra de "o que é chão".
- **Disponível no Assets** depois que o P09 aplicar `aplicar_fisica_unica.py`, na rodada dele (hoje está em `tools/.../novo/Scripts/Mundo/ChaoMundo.cs` e compila a seco com 0 erros junto com os patches do P01 e do P04). Até lá, compile o seu patch a seco por cima dessa cópia.

## Todos os ANIMAIS (25/11)
Usam `ApoioNoChao` + `ChaoMundo`:
- `BichoMata`, `CaoDeRua`, `Gato`, `Galinha`, `Demo.Cachorro` e `CaoDoDono` (commit `fe025aeaa`);
- `GatoMissao` e `CaoAtras` (`aplicar_bichos_extra.py`, aplicado e medido no setor S7). O `CaoAtras` não tem mais assentar próprio: quem manda no visual do cão é o `ApoioNoChao` posto pelo `CaoDeRua`.

## JOGADOR e PESSOAS (P09): o que a troca faz e o risco
- **Jogador** (`Jogador.cs`): os 3 raios para baixo (fundo da água, folga do corpo visível ao chão, topo da laje na escalada) viram `ChaoMundo.Raio`, com a mesma origem e distância. Os pés (`PesNoChao.cs`) usam `ChaoMundo.MascaraVisual`, a mesma máscara de antes sem a camada 13.
- **Risco de trocar o CharacterController** (não feito): a cápsula anda por varredura de física (`Move`, `stepOffset`, `slopeLimit`), não por raio. Pôr a altura dela num raio de chão faria o jogador subir em degrau, meio-fio e banco sem o limite de passo, tremer onde o raio e a cápsula discordam (quina, rampa) e mudaria a sensação de controle. **Por isso só a consulta de chão e a máscara mudam; a movimentação é a mesma.**
- **Pessoas** (`PesNoChaoNpc.ChaoSemMovel`, o raio que pula banco, mesa e lixeira): vira `ChaoMundo.Raio(de, falta, out h, transform)`, no mesmo laço. A sola medida na malha é do patch2 do P04 e não é duplicada.

Para a P04 e para quem mais precisar do chão. **Use estas chamadas em vez de escrever outro raio de chão.**
- Os fontes estão em `tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Mundo/`.
- Vão para `Assets/PipaVerse/Scripts/Mundo/` na vez do P09, pelo `aplicar.py`.
- O namespace é `PipaVerse` e os dois já compilam a seco com o Assembly-CSharp de hoje: 0 erros.

## ChaoMundo (classe estática): a regra
| Membro | O que é |
|---|---|
| `ChaoMundo.Mascara` | O que conta como chão: `Tri.MascaraCenario & ~(1 << 13)`. Ficam de fora moradores (8), jogador (9), pipa (10), panorama (11), malha só da câmera (12) e corpo físico do GTA4 (13). É o mesmo valor do `PesNoChaoNpc.MascaraChao` desde 19/11. |
| `ChaoMundo.Medir(Vector3 p, Transform dono, out float y, out Vector3 normal, out Collider col, float acima = -1)` | Devolve o chão real embaixo de `p`: o colisor **mais alto** entre `p + acima` e `p − ALCANCE`, sem gatilhos e **sem o corpo de `dono`** (nem os filhos). Devolve `false` quando não há colisor carregado ali (setor longe), e aí `y = p.y`. |
| `ChaoMundo.Medir(Vector3 p, Transform dono, out float y)` | A mesma coisa, mais curta. |
| `ChaoMundo.Passo(ref float y, ref float vy, float chao, float dt)` | Um passo da física: no ar, cai com a gravidade; apoiado, desce colado em rampa ou degrau até `DESCIDA_COLADA`; abaixo do chão, sobe na hora. |
| `ChaoMundo.Limitar(Vector3 normal)` | Limita a normal a `INCLINACAO_MAX`° da vertical, para o corpo inclinar com a rampa. |
| `ChaoMundo.Raios`, `ChaoMundo.SemChao` | Contadores para o censo. |

**Valores** (estáticos e ajustáveis, nada fixo no código de quem chama):

| Valor | Padrão | Para quê |
|---|---|---|
| `ACIMA` | 1,0 m | Altura acima do ponto de onde o raio parte (degrau, meio-fio). |
| `ALCANCE` | 40 m | Até onde o raio procura abaixo do ponto. |
| `GRAVIDADE` | 9,81 m/s² | Queda de quem está no ar. |
| `TOLERANCIA` | **0,008 m** (constante, LEI) | Folga máxima do apoio. |
| `INCLINACAO_MAX` | 20° | Inclinação máxima do corpo na rampa. |
| `DESCIDA_COLADA` | 0,25 m por quadro | Quanto quem está apoiado desce colado ao chão. |

**Atenção:** o `Medir` devolve o colisor **mais alto** abaixo de `p + ACIMA`, como banco, mesa ou muro. Para pé de gente que não pode subir em móvel, siga usando o `ChaoSemMovel` do `PesNoChaoNpc` (regra `MOVEL_ACIMA` de 12/11). Ele já usa a mesma máscara.
Para medir o chão "debaixo do assento", passe um `p` abaixo do assento e `acima = 0`.

### (retirado 17:20) `ChaoMundo.SolaNaMalha` — a sola das pessoas na malha é o patch2 do P04 (`MedirSolaNaMalha`); não duplicar.
- Devolve, para cada osso de apoio (pé, dedos), a sola medida NA MALHA vestida: `osso.y` − o vértice mais baixo entre os que ficam mais perto desse osso, a até `raio` m no plano.
- Custo: um BakeMesh por malha. Use só na calibração.
- O P09 liga isso no `PesNoChaoNpc.Calibrar` (2 trechos pontuais, `aplicar_volta2.py`): depois da sola anatômica de 11 % / 3,5 % da perna.
  - O censo mostrou o calçado das pessoas 1,1–1,8 cm DENTRO do chão.
  - **P04: não mexa nas linhas `solaPe = 0.11f * perna;` / `solaDedo = 0.035f * perna;` nem no `return true;` seguinte.** São as âncoras.

## ApoioNoChao (MonoBehaviour, `[DefaultExecutionOrder(10040)]`, antes do PesNoChaoNpc em 10050)
```csharp
gameObject.AddComponent<ApoioNoChao>().Usar(modeloFilho, quadrupede: true, comprimento: 0.6f);
```
- Ponha **na raiz** que a IA ou o NavMeshAgent move. `modeloFilho` é o filho com o modelo ou Animator. O componente mexe **só na `localPosition.y` e na `localRotation` do filho**; a raiz não muda.
- Roda todo quadro, também **parado**: refaz o raio a cada 15 quadros (`ApoioNoChao.QUADROS_PARADO`) ou quando a raiz anda 1 cm.
  - Não depende do Animator nem do LOD.
  - Sem colisor embaixo, espera e tenta de novo.
- `quadrupede: true` inclina o corpo pela frente e por trás (raios a ±comprimento/2) e de lado pela normal, até 20°.
- Para o censo: `Folga` (raiz do modelo − chão, NaN sem chão), `TemChao`, `ChaoY`, `Visual`.
- **Não use em humanoide com PesNoChaoNpc.** Lá o quadril já é ajustado por pé, e os dois brigariam.

## Onde o P09 liga, e o que a P04 não deve duplicar
| Arquivo | Edição do P09 (pontual; todas levam o texto `23/11/2026 (P09)`) |
|---|---|
| `Animais/BichoMata.cs` | No `Configurar`, depois de `anim = GetComponentInChildren<Animator>();`, entra o `ApoioNoChao` no `anim.transform`. |
| `Animais/AnimaisCidade.cs` (`CaoDeRua`) | No `Configurar`, depois de `ySuave = transform.position.y;` (logo após o CapsuleCollider), entra o `ApoioNoChao` no `visual`. **São APAGADOS** o método `LateUpdate()` do assentar (achado pelo começo "assenta o visual no chão de verdade"; só esse método, pelas chaves) e a linha dos campos `inclinacao` e `raioDe/chaoNormal/chaoY/temChao/raioQuadro`. |
| `Animais/GalinhasMundo.cs`, `Animais/GatosMundo.cs` | Entra o `ApoioNoChao` depois do `Assentar(true)` do `Configurar`. O raio do `Assentar` vira `ChaoMundo.Medir`. |
| `Demo/Cachorro.cs` | No `Configurar`, depois do `agente.Warp(hit.position)`, entra o `ApoioNoChao` no `inst.transform`. |
| `Mundo/PovoarArena/CaoDoDono.cs` (acréscimo, 23/11 15:30) | Entra o `ApoioNoChao` no `a.transform` (só se `a != null`) depois de `angulo = Random.value * 360f; donoAntes = d.position;`. O raio de 0,8/1,2 m do andar sem agente vira `ChaoMundo.Medir`. **O P04 não precisa ligar o ApoioNoChao aqui.** |
| `Avatar/PesNoChaoNpc.cs` | Só a linha `static readonly int MascaraChao = Tri.MascaraCenario & ~(1 << 13);` vira `= ChaoMundo.Mascara;`. |
| `Mundo/PovoarCidade.cs` (só com `--nav`, depois de refazer o NavMesh) | Só a condição `nomes.Contains("NavMesh_Vila")` / `("NavMesh_PracaVento")`, que passa a aceitar também `"Vila"` / `"PracaVento"`. |

**Para o `aplicar.py` do P09 funcionar por cima do patch da P04:**
- Não altere estas linhas-âncora (elas precisam aparecer **exatamente 1 vez**):
  - `Cachorro.cs`: `if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas)) agente.Warp(hit.position);` seguida de `casa = transform.position;`
  - `AnimaisCidade.cs`: as 3 linhas do CapsuleCollider + `ySuave = ...`; a linha dos campos; e o começo do `LateUpdate()`.
  - `PesNoChaoNpc.cs`: a linha `MascaraChao`.
- Se precisar mexer em alguma delas, me avise no `CONCILIACAO_P09.md`: troco a âncora antes de aplicar.
- Pode **acrescentar** métodos e linhas em qualquer outro lugar, inclusive no CaoDeRua depois do `LateUpdate`. O corte é só desse método, pelas chaves casadas.
- Não use o texto `23/11/2026 (P09)` nesses arquivos. Ele é a marca de "já aplicado".
- **Teste por cima do seu patch:** grave a sua árvore `Scripts` com o patch numa pasta fora do Assets e rode:
  - `python -I aplicar.py --ensaio --fonte <pasta>` confere as âncoras;
  - `python -I compilar_seco.py --fonte <pasta>` compila a seco o Assembly-CSharp inteiro com os dois patches.

## Ferramentas prontas
- `tools/ue/rs/p09_censo.cs`: censo no Play da folga **malha − chão real** de pessoas e bichos. Compila a seco.
- `tools/ue/rs/p09_nav_vila.cs`: fora do Play. Compila a seco.
  - `medir <Vila|PracaVento> <cena|recursos>`: NavMesh × chão real, triângulo por triângulo;
  - `assar <Vila|PracaVento>`: refaz o NavMesh dos Recursos.
