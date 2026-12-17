# Auditoria: o que a ReeloCity carrega (editor x build) e como levar o streaming da build para o Play do editor

Data: 12/11/2026. Trabalho só de leitura: nenhum arquivo do projeto foi alterado, o Unity não foi aberto e o Play não foi rodado.
Os números vêm de três fontes: a contagem direta do YAML de `ReeloCity.unity`, os relatórios do pipeline em `tools/web/` e as medições da
build b12 em `tools/agentes_2026-11-06/QQ_streaming/medicoes/b12/`. Quando um valor é **estimado** e não medido, o texto diz isso.

Abreviações: **PP** = projeto principal `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63`; **Web** = cópia de build `D:\Pipa Verse\PipaVerse-Web`;
**Scripts** = `Assets/PipaVerse/Scripts`.

---

## 0. Resumo em 10 linhas

1. **No editor, a ReeloCity é UMA cena de 180,5 MB** (`Assets/PipaVerse/Cenas/ReeloCity.unity`) com a cidade inteira: 76.933 MeshRenderers,
   40.873 MeshFilters, 24.456 MeshColliders, 5.137 BoxColliders, 2.221 CapsuleColliders, 5.625 LODGroups e 900 instâncias de prefab/.glb
   (casas, lojas). Tudo isso entra na memória de uma vez, junto com os interiores (`Interiores`, `Lojas_Rodas`).
2. **O código de streaming já existe no PP** (`Scripts/Mundo/StreamingSetores.cs`, `CenasSetores.cs`, `SetorCidade.cs`, `SetorConteudo.cs`,
   `IndiceCenasSetores.cs`, `ObjetosSetor.cs`, `DadosSetoresCidade.cs`). Ele só não faz nada no editor, porque a cena do PP não tem nenhum
   `SetorCidade` nem `IndiceCenasSetores` (0 ocorrências da GUID no YAML). Quem cria as células e as cenas é o pipeline, que só roda na cópia Web.
3. **Na build**, o pipeline `WebOtimizar.Windows` divide o cenário em células de **50 m**. Cada célula tem até 3 cenas Addressables:
   958 `Perto_x_y` (detalhe + colisores), 299 `Medio_bx_by` (o LOD mais simples, em blocos de 2×2 células) e 299 `Longe_bx_by` (versão
   distante/HLOD, também em 2×2). São **1.556 cenas**. Saíram para elas 13.916 subárvores, com 88.227 renderizadores e 28.052 colisores.
   No núcleo ficaram 906 renderizadores e 3.691 colisores.
4. **NPCs (editor e build):** todos os GameObjects de morador ficam sempre na memória. São 23 MoradorInfo da cena e mais 136 extras do
   PovoarCidade, com Personagem, Animator, NavMeshAgent e o esqueleto antigo. Só o **avatar visível** monta e desmonta: monta a 180 m
   (45 m no perfil mínimo) e desmonta a mais de 210 m depois de 10 s. As crianças empinadoras (até ~180) **montam e nunca desmontam**.
5. **Carros:** os **200** veículos do trânsito (`TrafegoCidade.Quantidade`) são instanciados todos de uma vez e nunca saem, mesmo longe.
   Longe eles só "dormem" (calculam menos vezes) ou são reciclados para outro ponto. O PovoarCidade instancia mais **76** estacionados, que
   ficam inativos, mas continuam na memória. O pool tem 24 avatares de motorista, sempre carregados. Na build o número cai: 90 carros em PC
   fraco, 30 no perfil mínimo e 60 na Web.
6. **Medido na build b12, perfil mínimo emulado** (`-vram 512 -ram 4096`): RAM do processo de **~2,1–2,2 GB** (working set), commit de
   **~3,0 GB** e vídeo dedicado de **0,6–1,1 GB**. **Ainda não cabe** num PC de 4 GB de RAM e 512 MB de vídeo, porque o Windows sozinho já usa
   1,5–2 GB.
7. **Proposta:** fazer o PP gerar as **mesmas** cenas de setor que a build gera, como "derivados" de uma cena-fonte que continua sendo
   editada como hoje. O Play do editor passa a abrir o núcleo gerado e a carregar os setores por Addressables no modo "Use Asset Database",
   sem montar bundles. Nenhum trabalho é feito à mão em dobro: o mesmo código (portado de `tools/web/WebSetores*.cs`) serve às duas cópias.
8. **Estimativa:** no editor, o cenário em memória cai de **~2,6 GB ou mais** (malhas e texturas da cidade inteira; no PP é mais, porque as
   texturas não são reduzidas) para **~0,5–1,0 GB** perto do jogador. A cena ativa cai de ~270 mil objetos serializados para ~5–10 mil.
9. **Trabalho:** de 6 a 10 dias de um agente, mais uma rodada de Play com o Eduardo. **Risco:** médio. O runtime já foi testado nas builds
   b6–b12. O que muda é o fluxo de edição e as ferramentas que abrem `ReeloCity.unity` (142 arquivos em tools/ e Assets citam esse caminho).
10. **Para chegar a 4 GB / 512 MB não basta o streaming do cenário.** Também é preciso: NPCs em pool de verdade (destruir o GameObject longe),
    carros em pool por raio, interiores em cena própria e o fim das cargas inteiras de Resources (veja o §5).

---

## 1. O que é carregado ao entrar na ReeloCity

### 1.1 Editor (Play com a ReeloCity aberta)

**A cena inteira, num arquivo só.** Contagem por tipo no YAML (`grep '^--- !u!'`) de `PP/Assets/PipaVerse/Cenas/ReeloCity.unity`
(180.544.602 bytes, 11/11 22:26):

| Tipo (classID) | Quantidade | Observação |
|---|---:|---|
| GameObject (1) | 64.710 | não conta o conteúdo das 900 instâncias de prefab/.glb |
| Transform (4) | 48.683 | |
| MeshRenderer (23) | 76.933 | o doc de arquitetura mediu ~98 mil, contando o que vem de dentro dos .glb |
| MeshFilter (33) | 40.873 | |
| **MeshCollider (64)** | **24.456** | malhas de colisão: 566 MB, medido na Web (`diag_nucleo.txt`) |
| BoxCollider (65) | 5.137 | |
| CapsuleCollider (136) | 2.221 | |
| LODGroup (205) | 5.625 | |
| PrefabInstance (1001) | 900 | 240× Vila_Casa1.glb, 165× Vila_Casa2.glb, 107× Praca_Casa1.glb, 69× CasaFavela_B.glb, 68× CasaFavela_D.glb, 59× Vila_Casa3.glb, 26× CasaFavela_A.glb… |
| Light (108) | 95 | |
| MonoBehaviour (114) | 222 | os sistemas quase todos nascem por código (`RuntimeInitializeOnLoadMethod`) |

Raízes da cena, com o número de Transforms escritos no YAML (sem o conteúdo dos prefabs):

`ReeloCityBairros` 29.914 · `EscadasLaje` 1.524 · `EscadasFerro` 371 · `EscadasMao` 349 · `Interiores` 292 · `Lojas_Rodas` 218 ·
`Moradores` 188 · `Grind_Cidade` 95 · `FaunaCidade` 63 · `ModelosCenario` 62 · `PovoarArena` 53 · `Pontos` 32 · `Sol`, `Skates`,
`PosProcessamento`, `Navegacao`, `Navegacao_PracaVento`, `Jogo`, `Jogador`, `CameraPrincipal`, `Bicicletas` (1 cada; com filhos de prefab).

**Memória do cenário (estimativa a partir de medições):** o `diag_nucleo.txt` do agente QQ, medido na cópia Web com as texturas já em 1024,
dá **2.638 MB de malhas e texturas únicas na cena inteira**:
- estático pesado: 1.142 MB de malhas e 312 MB de texturas;
- detalhe: 159 + 70 MB;
- colisores: 566 MB;
- interiores: 45 + 40 MB, e mais 12 + 85 MB dos Interiores_Antigos, que já foram apagados;
- Lojas_Rodas: 63 + 62 MB;
- personagens com skin: 60 MB.

**No PP é maior.** As texturas não passam pelo `WebOtimizar.Texturas` (limite de 1024/2048) e várias malhas ficam legíveis (Read/Write),
com cópia na CPU. Além disso, o editor guarda os objetos do Inspector, o Undo e a serialização da cena para restaurá-la ao sair do Play
(`ProjectSettings/EditorSettings.asset`: `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 0`, ou seja, recarrega o domínio e a
cena). **Não há medição de memória do processo do editor no Play.** A única referência é a anotação de 12/11 13:17 no `active.md` ("editor
caiu 12:59 (VRAM)") e a regra de reiniciar o editor quando ele passa de 8 GB **fora** do Play. Antes de mudar qualquer coisa, a primeira
providência é medir (§4.3, passo 0).

**Por que o streaming não age no editor:** `StreamingSetores.AoCarregar` (StreamingSetores.cs:164–199) procura `SetorCidade`. Se não acha
nenhum, sai sem criar nada (`if (setores.Length == 0) return;`). A GUID de `SetorCidade` (9be1647…) aparece **0 vezes** na cena do PP, e o
mesmo vale para `IndiceCenasSetores`, `StreamingSetores` e `DadosSetoresCidade`. `ObjetosSetor` e `DadosSetoresCidade` são escritos para
funcionar dos dois jeitos ("Sem cenas de setor (projeto do editor) nada chega: os sistemas acham o objeto no núcleo como antes").

**Interiores no editor:** todos são carregados com a cidade:
- `Interiores/Interior_casa`, `Interior_prologo_adulto` e as salas `Interior_*`;
- as lojas de `Lojas_Rodas`: 3 bicicletarias de 13,88 MB e 3 lojas de skate de 10,29 MB cada (só malhas), que ficam no núcleo também na build.

### 1.2 O que os sistemas criam ao entrar (editor e build)

Cada sistema que monta coisas na partida se registra em `CargaCidade.Sempre` (`Scripts/Mundo/CargaCidade.cs`), que roda uma vez por carga
da cidade, ou no `Jogo.Start` (`Scripts/Jogo.cs:74–232`).

| O quê | Onde | Quantidade | Fica na memória longe do jogador? |
|---|---|---|---|
| Moradores da cena (MoradorInfo) | cena, raiz `Moradores` | 23 (e 26 Personagem) | **sim**, o GameObject sempre |
| Moradores extras | `PovoarCidade.Moradores` (PovoarCidade.cs:626–700): `Instantiate` de um morador-base | `NpcsGenies.QtdExtras` = **136** (6×6 + 4+5+7+32+6+6 + 40 no núcleo do Centro); 30 no perfil mínimo | **sim** (GameObject, Personagem, Animator, NavMeshAgent, esqueleto Meshy sem malha) |
| Avatar visível (corpo AvatarProprio) | `NpcsGenies.Carregar` (NpcsGenies.cs:537–587) | quem está a ≤ 180 m | não: desmonta a > 210 m (veja o §3) |
| Crianças empinadoras | `Demo/Missao.cs:232–236, 395–420` | 20–30 por lugar × 4 lugares + 10 soltas por bairro; na máquina fraca 10–14 e 4 | **sim**, com pipa, rabiola e IA; o avatar **nunca** desmonta (§3.1) |
| Carros estacionados | `PovoarCidade.Carros` (PovoarCidade.cs:548–586) | 10+10+14+18+12+12 = **76** | **sim**; o `TrafegoCidade.SoOndeCabe` desliga quase todos (`SetActive(false)`), mas eles continuam instanciados |
| Carros do trânsito | `TrafegoCidade.Povoar` (TrafegoCidade.cs:586–640) | **200** (90 em PC fraco, 30 no perfil mínimo, 60 na Web) | **sim**, sempre; longe só "dormem" (DORMIR 130 m) ou são reciclados |
| Avatares de motorista | `Trafego/PoolMotoristas.cs` | 24 fixos (`Tamanho`), entregues aos carros a ≤ 110 m e devolvidos a > 140 m | **sim**, os 24 sempre carregados |
| Cães | `PovoarCidade.Caes` + `AnimaisCidade` | 4 por bairro (20) + os da cena | sim |
| NavMesh | `NavMesh_ReeloCity_Blender.asset` (18,7 MB) + `NavMesh_ReeloCity_Novo.asset` (5,0 MB) + `Resources/NavMeshBairros` (7,7 MB, `LoadAll`) | cidade inteira | sim |

### 1.3 Cargas inteiras de Resources no início

Toda a pasta `PP/Assets/PipaVerse/Resources` (388 MB) entra na build em `resources.assets`. Só o que é pedido vai para a memória. Os pontos
que trazem a pasta inteira de uma vez:

| Chamada | Arquivo:linha | O que traz |
|---|---|---|
| `Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies")` | `Avatar/AvatarJogador.cs:39, 173, 229` | os **58 clipes (36 MB)**; chamada em **toda** montagem de NPC (depois da 1ª, o Unity devolve os já carregados, mas a chamada aloca o array e faz a busca) |
| `Resources.LoadAll<GameObject>("Povoamento/Carros")` | `Mundo/PovoarCidade.cs:510` | os **13 modelos de carro estacionado**. O agente TT mediu **706 MB sempre vivos**. Na máquina fraca carrega só 5, pelo nome. **No editor de 32 GB a máquina não é fraca: carrega os 13** |
| `Resources.LoadAll<NavMeshData>("NavMeshBairros")` | `Mundo/PovoarCidade.cs:471` | o NavMesh de todos os bairros |
| `Resources.LoadAll<TextAsset>("Historia/capitulos")` | `Historia/MotorHistoria.cs:79` | os textos da história (leves) |
| `Resources.LoadAll<TextAsset>("Multidao")` | `Mundo/MultidaoCidade.cs:256` | 31 MB de VAT (a MultidaoCidade está **desligada**, comentário da linha 34) |
| `Resources.LoadAll<Texture2D>("IconesMapa")` | `UI/GpsMapa.cs:143` | os ícones do mapa |
| catálogos `AvatarProprio/Catalogo` + `Baixo/Catalogo` | `Trafego/PoolMotoristas.cs` (LoadAsync no Start) | ~355 texturas das peças de roupa (comentário do arquivo) |
| `Resources.Load` dos 15 veículos | `Trafego/TrafegoCidade.cs:629` | um prefab por modelo, com as texturas, mantido enquanto houver carro desse modelo (sempre) |
| campos serializados do `Jogo` (`jogaveis`, `acessorios`, `roupasGenies`, `cachorro`) | `Scripts/Jogo.cs:22–28` | os modelos Meshy antigos (char1, jogador_menina, digo2…), carregados com a cena. Na build, `StreamingSetores.SoltarModelosDoJogo` devolve ao disco a malha e a textura que nada usa; **no editor isso não roda** (`#if !UNITY_EDITOR`, StreamingSetores.cs:470) |

### 1.4 Build otimizada (cópia Web → Build/Windows)

- A **ReeloCity vira cena Addressables** (grupo `CidadeNucleo`, endereço "ReeloCity") e sai das cenas do build
  (`BuildWindows.CidadeEnderecavel = true`). `CargaCidade.Carga` carrega a cidade por Addressables quando o catálogo tem o endereço
  (CargaCidade.cs:43–120).
- O **núcleo** fica com 906 renderizadores e 3.691 colisores. Na b12 ele somava 114–138 MB de malhas e 71–92 MB de texturas no PC fraco, e
  109–123 MB de malhas e 24–37 MB de texturas no perfil mínimo.
- **Medido na b12** (`b12/minimo_percurso.txt`, `-pc-fraco -vram 512 -ram 4096`, numa RTX 3060 Ti):

| Momento | RAM ws | Commit | Vídeo dedicado |
|---|---:|---:|---:|
| Menu leve | 342 MB | 415 MB | 69 MB |
| Ativação da cidade | 1.755 MB | 2.468 MB | 727 MB |
| Indo da Vila ao Centro | 2.097 MB | 3.077–3.090 MB | 1.048–1.085 MB |
| Parado depois do menu | 2.197 MB | 2.934–2.998 MB | 585–611 MB |

  - Cenas carregadas ao mesmo tempo: 17–24 perto, 6–12 médio, **0 longe** (no perfil mínimo não há anel longe).
  - Tempo de carga de uma cena: média de 0,11–0,14 s e máximo de 1,15 s.
  - O jogador foi "segurado" esperando o chão 1 vez por carga.
- Mesmo no perfil mínimo emulado, **o commit fica em ~3 GB e o vídeo passa de 512 MB**. A meta de 4 GB / 512 MB ainda não foi atingida.

---

## 2. Como a build faz o streaming por setores

Código do pipeline: `Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs` (1.364 linhas), `WebSetores.cs` (524), `WebSetoresV6.cs` (604) e
`WebSetoresHlod.cs`. As fontes ficam em `PP/../tools/web/`. A ordem está em `WebOtimizar.Windows()` (WebOtimizar.cs:505–530):

1. `WebSetoresCenas.RestaurarCena()`: copia a `ReeloCity.unity` do PP por cima da cópia, porque a divisão anterior a esvaziou.
2. Passos destrutivos que só existem na cópia:
   - `ReimportarGltf`;
   - `Texturas` (limite de 1024/2048, DXT/BC5);
   - `TexturasAvatar`;
   - `SemCorteDeMip`;
   - `GlbCompr`;
   - `WebMalhasIguais`;
   - `WebCirurgia` (redução de polígonos);
   - `WebCorte`;
   - `WebLod` (gera LOD2 = 20%);
   - `WebTexturasGpu.AntesDaDivisao`.
3. `WebSetores.PESADO = ∞`, `CELULA = 50`, `REF_DIST = 150`.
4. `WebSetoresCenas.Planejar()` escolhe as subárvores que podem sair do núcleo (sempre sobe até o dono do LODGroup).
5. `WebSetores.GerarV6(false)` gera a versão distante (HLOD) de cada célula: atlas de 4096², uma malha e um desenho por célula, com o
   shader `SetorDistante`.
6. `WebSetoresCenas.Dividir(true)` cria as cenas e registra tudo no Addressables. Só ele levou **1.360 s** na última rodada.
7. `BuildWindows.CidadeEnderecavel = true`, depois `WebTexturasGpu.DepoisDaDivisao`, `WebMalhasLegiveis`, `BuildWindows.Gerar()`.

### 2.1 Tamanho da célula e anéis

| Anel | Cena | Conteúdo | Quando carrega (runtime, `StreamingSetores.Cenas`, StreamingSetores.cs:406–450) |
|---|---|---|---|
| núcleo | `ReeloCity` (Addressables `CidadeNucleo`) | scripts, dados, MalhaViaria, colisores de chão e cobertura, o que tem script ou referência | sempre |
| 0 perto | `Perto_x_y`, **1 célula de 50 m** (958 cenas) | detalhe + **colisores** da célula | a célula do jogador e as vizinhas (caixa a < `Anel` = 50 m), e as que estão no campo de visão aberto em 25° até `Visao` = **50/60/75 m** (Baixa/Média/Alta); pinos (`Fixar`) |
| 1 médio | `Medio_bx_by`, blocos de 2×2 (299) | cópia do LOD mais simples **que o próprio modelo já tem**, sem colisor e sem sombra (31.771 cópias) | até `MEDIO_VOLTA` = 80 m em volta, e no campo de visão aberto em 35° até `Medio` = **110/150/170 m** |
| 2 longe | `Longe_bx_by`, blocos de 2×2 (299) | versão distante da célula (HLOD V6) | em volta, até o fim da névoa (`Alcance` = corte do Horizonte × FRACAO_FIM). **Desligado na Baixa e no perfil mínimo** (`SemLonge`) |

Regras do runtime:
- **Carga**: no máximo 2 cargas ao mesmo tempo (`CenasSetores.MAX_CARGAS`) e 1 descarga (`MAX_SIMULTANEAS`), por
  `Addressables.LoadSceneAsync(Additive)`. A prioridade é 200 para perto, 100 para médio e 50 para longe.
- **Descarga**: `SEGURA_S` = **4 s** depois de a cena sair da regra (`UnloadSceneAsync` com o mesmo handle; o bundle sai).
- **Antecipação**: `ANTECIPA` = 2,5 s pela velocidade (de bike, carrega antes de chegar). Um salto maior que 60 m/s conta como teleporte.
- **Chão antes de pisar**: se o jogador está a menos de 6 m (`FOLGA_CHAO`) da caixa de uma cena perto **com colisores** que ainda não
  chegou, `SegurarJogador` o mantém parado no lugar.
- **Limpeza**: `Resources.UnloadUnusedAssets` a cada 45 s com 20 descargas (20 s com 6 descargas no perfil mínimo), sem carga em
  andamento. Logo na carga também roda `LimparNaCarga`; o agente TT mediu o commit caindo de 9,0 GB para 5,0 GB.
- **Cada célula mostra só o anel mais detalhado que já chegou** (`SetorCidade.Atualizar`), então nada some enquanto o próximo carrega.

### 2.2 O que fica sempre no núcleo, e por quê (`WebSetoresCenas.PorqueFica`, WebSetoresCenas.cs:429–482)

Relatório `tools/web/relatorio_setores_cenas.txt` ("ficaram no núcleo por"):

| Motivo | Renderizadores | Por quê |
|---|---:|---|
| maior que 160 m (`GRANDE`) | 121 | um chão de 2 km não cabe numa célula (Preenchimento_frestas, Pedras_lago, Lago_agua…). 40 pisos foram **recortados** em 2.764 pedaços por célula |
| script no pai: ElevadorTorre | 72 | o elevador move as peças: 12 torres |
| objeto de rua (tabela) que o instalador pula | 51 | o `InstaladorObjetosRua` põe física em Play pelo nome |
| componente extra | 28 | qualquer componente além de Transform/MeshFilter/MeshRenderer/LODGroup/Collider |
| script entre a peça e o dono do LOD | 14 | o LODGroup não atravessa cenas |
| nome procurado por script: `crate_1`, `Quadra_piso` | 2 | `WebSetoresCenas.Nucleo` (JogoTrabalhoPipa, Basquete) |
| `Interiores/Interior_*` (salas fora do mapa) | todas as salas | `GameObject.Find("Interiores").transform.Find("Interior_…")` em JogoPrologo, JogoEquipamento e JogoGuardaRoupa |
| referência de script (campo serializado) | — | `Referidos()` varre todo MonoBehaviour da cena; uma referência não atravessa cenas |
| inativo/renderizador desligado, água, panorama | — | `GameObject.Find` não acha objeto inativo; a água precisa do shader |

Também ficam no núcleo, **separados do visual**, os colisores de chão, rua e cobertura (`ColisorFica`: calcada, asfalto, rua, beco, viela,
grama, chao, piso, passeio, meio_fio, toldo, marquise, cobertura, placa, banco). Esses colisores são sondados na partida pelo PovoarCidade,
LugaresCidade, AnimaisCidade, TrafegoCidade e AbrigosChuva, e servem a NPCs e carros que andam longe do jogador. Foram 1.166 colisores.

**Dados leves no lugar do objeto** (`DadosSetoresCidade`, medidos antes de mover o visual): 1.444 lâmpadas de poste, 1.190 candidatos de
lugar, 836 pisos dos cães, 1.076 marcos e 2 águas. Os sistemas que procuravam esses objetos pelo nome passaram a ler o dado. Quem precisa do
**objeto** usa `ObjetosSetor.Observar(prefixo, chegou, saiu)` (ObjetosSetor.cs). O CicloDiaNoite usa isso com `Interior_`.

**Addressables** (`WebSetoresCenas.Registrar`):
- um bundle por cena (grupo `SetoresCidade`);
- o que o núcleo compartilha com algum setor vai para `CidadeCompartilhado`: 324 assets, 279 MB de fonte;
- o que só é compartilhado entre setores vai para `SetoresCompartilhados`, um bundle por conjunto de setores (`sset_<hash>`): 10.545
  assets em 1.307 bundles, 2.456 MB de fonte;
- os .glb/.fbx compartilhados ficam implícitos (19), porque, se fossem explícitos, pré-carregariam o modelo inteiro (+2,5 GB, medido por TT).

---

## 3. NPCs e carros por distância

### 3.1 Moradores (`Scripts/Avatar/NpcsGenies.cs`)

- **Fila:** `Carregar()` (linhas 537–587) junta **todos** os `Morador`, remove o corpo Meshy (`RemoverMeshy` destrói só as
  SkinnedMeshRenderers; ossos, Animator e Personagem ficam) e, a cada 0,5 s, monta o mais perto ainda pendente dentro de `Raio`.
  São 2 ao mesmo tempo (`simultaneos`) e, por causa do `NpcsGeniesPreCarga.Vez`, 1 por quadro.
- **Raios:**
  - `RAIO` = **180 m**;
  - `Raio` = `OrcamentoVideo.RaioMoradores(180)`, que cai para **45 m** no perfil mínimo (`RAIO_MORADORES_MINIMO = 45`, OrcamentoVideo.cs:102;
    o comentário do NpcsGenies ainda diz 70);
  - empinadores: `RaioEmpinadores` = 100 m na máquina fraca, senão 180 m.
- **Desmontagem** (`DesmontarLonge`, linhas 653–676):
  - o avatar desmonta além de Raio + `HISTERESE_M` (30 m), depois de `ESPERA_DESMONTAR_S` = 10 s seguidos fora;
  - no máximo 1 por passada;
  - nunca desmonta quem está "em uso": protegido por missão, conversando, revidando, reagindo, em briga, com balão, ou visível a menos de
    40 m da câmera;
  - nunca desmonta quem tem Telefonando, Varredor, VarredorPraca, Bebendo, CarretelNaMao, EmpinarComoJogador, CorpoNpcBasquete,
    TocadorPES, CorpoAtivo ou ChuvaNoNpc (`Desmontavel`).
- **O que a desmontagem solta** (`AvatarJogador.DesmontarNpc`, AvatarJogador.cs:81–110): destrói a raiz do avatar e os materiais
  "(Instance)" e solta as tingidas exclusivas. O **GameObject do morador continua**: ele segue andando pelo NavMesh, sem corpo visível.
- **Empinadores não desmontam.** Em `NpcsGenies.Update` (linhas 708–726), a montagem deles usa o callback `() => rodando--` e **não** entra
  em `montados`, então `DesmontarLonge` nunca os vê. Além disso, o `EmpinarComoJogador` os deixa fora de `Desmontavel`. Resultado: quem foi
  montado uma vez fica montado até sair da cidade. Com 20–30 por lugar, são algumas dezenas de avatares completos residentes depois de
  passar pelas praças.
- **Peças carregadas:** `NpcsGeniesPreCarga` guarda a referência de toda peça já lida. A cada limpeza, `StreamingSetores.SoltarAvataresSemUso`
  solta essas referências e `CatalogoAvatar.SoltarNaoUsadas` / `FormaCorpo.SoltarNaoUsadas` devolvem ao disco o que ninguém veste. Isso **só
  roda quando o StreamingSetores existe, ou seja, não roda no editor**.
- **LOD de simulação** (sem apagar ninguém):
  - `LodPersonagens.cs`: perto até 35 m, médio até 90 m; longe ou fora da tela, sem rosto, sem cópia de pose e com `CullCompletely`;
  - `GTA4/Populacao/LodIaNpc.cs`: IA "dummy" longe;
  - `ReguladorPedestres.cs`: recolhe fora da vista a mais de 77 m e faz renascer a 40–75 m (o "pool" do GTA, mas o objeto continua existindo);
  - `GerenteCenarios.cs`: pontos de cenário a até 75 m.

**Fica na memória mesmo longe:** os 159 GameObjects de morador (23 da cena + 136 extras), cada um com Personagem, Animator e esqueleto
antigo, NavMeshAgent, AgendaNpc, VidaNpc e GestosNpc. Ficam também os empinadores já montados, os 24 motoristas e os clipes de
`AnimacoesJogadorGenies`.

### 3.2 Carros (`Scripts/Trafego/TrafegoCidade.cs`, 2.052 linhas)

- `Quantidade` = **200** (linha 50) e `alvoPerto` = 60. Os cortes estão nas linhas 594–608: máquina fraca 90/30, perfil mínimo 30/12, Web
  60/25, build otimizada em PC fraco 60/25.
- **Todos nascem de uma vez** na montagem (`Povoar`, linhas 586–640): `Resources.Load` do prefab do modelo, depois `Instantiate`, depois
  `Motorista`, e `MotoristaVeiculo` quando o modelo tem pose de motorista. A montagem é fatiada em 12 ms por quadro, por baixo da tela de
  carregamento.
- **Nunca são destruídos.** Longe:
  - além de `LONGE` = 160 m, decidem a cada 3 quadros;
  - além de `DORMIR` = 130 m, dormem;
  - **reciclagem** (`Reciclar`): o carro travado há mais de 25 s ou a mais de 380 m reaparece no anel de 130–280 m em volta da câmera, fora do
    quadro e nunca a menos de 50 m;
  - à noite, o `NoiteCidade` desliga (`SetActive(false)`) os carros fora da vista.
- **Motoristas visíveis:** `PoolMotoristas` com 24 avatares carregados um a um no começo; o carro fica com um até 110 m e devolve a 140 m.
- **Estacionados:** 76 do PovoarCidade, mais os `carro_*` de `ModelosCenario`. Na build, estes chegam com a cena perto e são arrumados por
  `TrafegoCidade.CarrosProntos` (via `StreamingSetores.CenaMudou`).

---

## 4. Proposta: o mesmo streaming no Play do editor

### 4.1 Princípio

**Não dividir a cena-fonte à mão e não manter duas cidades.** A `ReeloCity.unity` continua sendo a cena que se edita: tools/ue/rs, os
integradores do Blender, `sincronizar.py` e `WebSetoresCenas.RestaurarCena` dependem dela. Ela vira **fonte**. Um gerador do editor (o
mesmo código do pipeline Web, portado para o PP) produz os **derivados**:

```
Assets/PipaVerse/Cenas/ReeloCity.unity                  ← fonte (como hoje; só abre para editar o mapa)
Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity          ← núcleo gerado (MESMO nome de cena "ReeloCity": o código compara o nome)
Assets/PipaVerse/Gerado/Cidade/Setores/Perto_x_y.unity  ← 958
Assets/PipaVerse/Gerado/Cidade/Setores/Medio_bx_by.unity← 299
Assets/PipaVerse/Gerado/Cidade/Setores/Longe_bx_by.unity← 299 (opcional no editor)
Assets/PipaVerse/Gerado/Cidade/Interiores/Interior_*.unity ← fase 3
Assets/PipaVerse/Gerado/{MalhasSetor,PisosCelula,ColisorSo,PlantasCelula}/  ← assets que a divisão cria
```

O nome de cena "ReeloCity" é comparado literalmente em 33 pontos dos Scripts (por exemplo `CargaCidade.CENA`, `StreamingSetores.AoCarregar`
`s.name != "ReeloCity"`, `PovoarCidade.Povoar`, `TrafegoCidade.IniciarNaCarga`). Por isso o núcleo gerado precisa se chamar
`ReeloCity.unity`, numa pasta diferente da fonte. A fonte **não** entra no Addressables. O núcleo gerado entra com o endereço "ReeloCity",
exatamente como na Web, e `CargaCidade.Enderecavel` passa a valer também no editor.

**Play no editor:**
- O Play mode script do Addressables fica em **"Use Asset Database (fastest)"**. As cenas vêm direto do AssetDatabase, sem montar bundles.
  É o padrão; conferir em *Window › Asset Management › Addressables › Groups › Play Mode Script*.
- Um gancho de editor (`[InitializeOnLoad]` + `EditorSceneManager.playModeStartScene`) faz o Play começar pela `Abertura.unity`, ou direto
  pelo núcleo gerado com um argumento de teste, quando a cena aberta é a fonte e os derivados estão em dia. A fonte é descarregada ao
  entrar no Play e reaberta ao sair: o Unity faz isso sozinho com `playModeStartScene`.
- Os derivados desatualizados (hash da fonte diferente do hash gravado na geração) mostram um aviso: *"derivados da cidade desatualizados:
  gerar (X min) ou Play com a cidade inteira como hoje"*. Fica sempre disponível o Play "como antes", para não travar quem está editando.

### 4.2 Por que é o mesmo streaming

O runtime **já está no PP e é o mesmo da build**: `StreamingSetores`, `CenasSetores` (Addressables), `SetorCidade`, `SetorConteudo`,
`IndiceCenasSetores`, `ObjetosSetor`, `DadosSetoresCidade`, `ColisorSetor`, `ObjetoRuaNoSetor`, `TrafegoCidade.CarrosProntos` e
`CicloDiaNoite` via `CenaMudou`. A cópia Web recebe os scripts pelo `sincronizar.py`. O que falta no PP é só o **gerador** e o **registro
no Addressables**. O pipeline Web passaria a chamar o mesmo gerador depois dos passos de textura e polígono, que são só dela. O código não se
duplica, e a b12 continua sendo a prova de que o runtime funciona.

### 4.3 Passos, em ordem

| # | Passo | Detalhe | Como conferir | Risco |
|---|---|---|---|---|
| 0 | **Medir o "antes" no editor** | Play na ReeloCity: Memory Profiler (snapshot), a RAM privada do processo Unity.exe e a VRAM (Gerenciador de Tarefas › GPU dedicada), parado no spawn e depois de andar até o Centro. Repetir com a janela Scene fechada. | tabela antes/depois em `production/otimizacao-2026-11-12/` | nenhum |
| 1 | **Portar o gerador para o PP** como `Assets/PipaVerse/Editor/Cidade/GerarSetores.cs` | Copiar de `tools/web/WebSetores.cs`, `WebSetoresV6.cs`, `WebSetoresHlod.cs` e `WebSetoresCenas.cs` com três mudanças: (a) **não destruir a fonte**: abrir a fonte, `SaveScene(cena, "Gerado/Cidade/ReeloCity.unity")` **antes** de dividir e dividir a cópia; (b) pastas de saída em `Assets/PipaVerse/Gerado/…`; (c) sem os passos de textura e polígono (a qualidade no editor é a original) | a fonte continua com o mesmo hash depois da geração (`git diff` vazio); o relatório tem os mesmos totais da Web (958/299/299, ~88 mil renderizadores movidos) | médio: a divisão leva ~23 min (1.360 s) mais o GerarV6 |
| 2 | **Addressables no PP** | Grupos `CidadeNucleo`, `SetoresCidade`, `CidadeCompartilhado` e `SetoresCompartilhados` (o mesmo `Registrar`). O núcleo gerado recebe o endereço "ReeloCity" e as cenas de setor o próprio nome. A fonte e o núcleo gerado ficam **fora** do EditorBuildSettings (o `BuildWindows.CidadeEnderecavel` já faz isso na build) | no Play, o log mostra `[Carga] ReeloCity por Addressables` e `[Setores] N células, 1556 cenas de setor (anéis…)` | baixo |
| 3 | **Gancho de Play** (`Editor/Cidade/PlayCidade.cs`) | `playModeStartScene` = Abertura, ou o núcleo com `-direto-cidade`, quando os derivados estão em dia; menu *Pipa Verse › Cidade › Play com a cidade inteira (como antes)* | Play a partir da fonte aberta: a hierarquia mostra o núcleo e as cenas `Perto_*` entrando e saindo | baixo |
| 4 | **Geração incremental** | Gravar, por célula, o hash das subárvores que vão para ela (nome, transformações, GUIDs das malhas e materiais). Na regeração, só refazer as cenas das células que mudaram, e o núcleo. Isso permite regerar em 1–3 min em vez de 25+ | mudar uma casa e conferir que só as cenas daquela célula mudam de data | **médio-alto** (é a parte nova de verdade) |
| 5 | **Raios do editor** | No editor de 32 GB, `Nivel` = Alta (75/170 m mais o longe). Opcional: um modo "editor generoso" com perto a 150 m, para ver mais sem o HLOD | fotos do mesmo ponto: fonte inteira × derivados, com diferença < 3% de pixels (o mesmo critério do V6) | baixo |
| 6 | **Limpezas que hoje só rodam na build** | `SoltarAvataresSemUso` já roda com o StreamingSetores; deixar `SoltarModelosDoJogo` também no editor? **Não**: no editor ele mexeria em assets do projeto (o comentário da linha 471 avisa). Fica como está | — | — |
| 7 | **NPCs: pool de verdade** | (a) os **empinadores** entram em `montados` e desmontam como os moradores; (b) o morador longe (> Raio + 60 m e fora da vista) vira um **registro** (ficha, posição, rota, estado da agenda) e o GameObject volta para um pool de ~40–60 "corpos" (Personagem + Animator + NavMeshAgent), reusados perto. É o que o ReguladorPedestres já faz de forma lógica (recolher/soltar fora da vista), mas sem destruir | contagem de `Morador` vivos ≤ pool; nenhum NPC de missão some (lista `NpcsGenies.Proteger`); 1 Play pelo roteiro dos capítulos 1 e 2 | **alto**: VidaNpc, AgendaNpc, GrupoNpc, missões e diárias guardam referência ao GameObject |
| 8 | **Carros: pool por raio** | `Quantidade` instanciada vira **o pool** (por exemplo 60, ou 30 no mínimo). Os 200 "lógicos" seguem como dados na rede de faixas (posição s, faixa, velocidade), e só os que estão a menos de ANEL_MAX (280 m) têm GameObject. A reciclagem já move carros para o anel: reaproveitar. `LoadAll` dos estacionados no editor: 5 modelos, como na máquina fraca, ou por cena de setor | `TrafegoCidade.Motoristas.Count` ≤ pool; `MedidorFluxoTransito` com o mesmo fluxo de antes; nada aparece na frente da câmera | médio |
| 9 | **Interiores em cena própria** | `Interior_casa`, `Interior_prologo_adulto` e as demais salas fora do mapa viram `Gerado/Cidade/Interiores/Interior_<id>.unity`, carregadas no `EntrarInterior` (o escurecimento já cobre a carga) e descarregadas no `SairInterior`. As lojas de vitrine (Lojas_Rodas, 6 × 10–14 MB) entram no anel perto da célula delas, sem as peças com script, que ficam no núcleo. Trocar os `GameObject.Find("Interiores")` por um registro que espera a cena (`ObjetosSetor.Observar("Interior_", …)`, que o CicloDiaNoite já usa) | entrar e sair de cada interior; Prólogo do começo ao fim; guarda-roupa e baú da casa | médio |
| 10 | **Levar a mesma coisa para a Web** | `WebOtimizar.Windows` passa a chamar `GerarSetores` do PP, em vez da própria cópia do `WebSetoresCenas` | b13 com o mesmo relatório da b12 ou melhor | baixo |

### 4.4 O que pode quebrar e como conferir

| Risco | Onde | Como conferir / mitigar |
|---|---|---|
| **Referência serializada entre objetos de cenas diferentes** (o Unity não grava) | qualquer campo de MonoBehaviour do núcleo apontando para o visual que foi para um setor | o gerador já trata: `Referidos()` mantém no núcleo tudo o que algum script referencia. Conferência: depois de gerar, o núcleo não pode ter nenhuma referência `missing` (varrer com `SerializedObject` e contar `objectReferenceInstanceIDValue != 0 && objectReferenceValue == null`) |
| **`GameObject.Find` por nome** | **63** chamadas nos Scripts. As de risco: `"Interiores"` (6×), `"EscadasLaje"` (4×), `"ReeloCityBairros"` (3×), `"Vasos"`, `"Trave_1/2"`, `"Quadra_piso_tabelas"`, `"Oficina_Quintal_G125"`, `"Campinho_Interior"`, `"DegrausPedra"`, `"ChaoIrregular"`, `"EscadasPredios"`, `"EscadasLaterais"`, `"Cap1_PistasVento"`, `"PlacasTransito_GTA4"` | todas essas são **raízes** ou objetos com script, que ficam no núcleo pela regra do `PorqueFica`. Conferência: no Play com os derivados, logar todo `GameObject.Find` que devolve null (um `Find` com wrapper só no editor) e comparar com o Play da fonte. As 31 varreduras `FindObjectsByType<MeshRenderer/Collider>` / `GetComponentsInChildren<MeshRenderer>` só veem o que está carregado; a maioria já lê `DadosSetoresCidade` (postes, lugares, pisos dos cães) |
| **Missão que precisa de objeto longe** | marcadores do GPS, alvos de missão (Cap. 1/2: `Cap1_PistasVento`, `Cap2_*`, `Empinador_Marreco`, `Cachorro_Mandado`), diárias | os marcos (posição e caixa) já estão em `DadosSetoresCidade.marcos` (1.076). Destino do GPS ou de missão: `StreamingSetores.Fixar(dono, ponto, raio)` e `ProntoEm` antes de teleportar. Conferência: rodar o roteiro das missões 1, 2.4, 2.5 e 2.R e das diárias de 7 dias (como em 28/10) com os derivados |
| **Colisão longe do jogador** | NPCs e carros andando longe sondam o chão (`Physics.Raycast` em `TrafegoCidade.AlturaChao`, PovoarCidade) | o chão de rua, calçada e MalhaViaria fica no núcleo (`ColisorFica`). Conferência: nenhum NPC ou carro com `y` < chão − 1 m depois de 5 min de Play (contar no log) |
| **Teleporte, interior, cutscene, câmera de conversa** | o jogador aparece onde a cena perto ainda não chegou | `SegurarJogador` já segura. Conferência: contar `[Setores] esperando o chão` (na b12 foi 1× por carga) |
| **sceneLoaded disparando para cada setor** | sistemas inscritos em `SceneManager.sceneLoaded` | `CenasSetores.EhSetor(nome)` já existe: quem escuta precisa ignorar. Conferência: grep de `sceneLoaded +=` e checagem de que cada um ignora `Perto_/Medio_/Longe_` |
| **Ferramentas que abrem `ReeloCity.unity` pelo caminho** | **142** arquivos em `tools/` e `Assets/PipaVerse` citam esse caminho | a fonte **não muda de caminho** (é o ponto do §4.1). Só o que **testa em Play** precisa saber dos derivados: os scripts de foto, percurso e teste em `tools/ue/rs`. Conferência: rodar `tools/web/percurso_rodar.sh` no editor |
| **Static batching, GPU Resident Drawer, oclusão** | o batching é por cena; o GRD guarda cena velha no editor (memória de 07/10) | o static batching já está desligado (Forward+ e GRD ligados). Conferência: fotos com o GRD desligado/religado (`grd_off.cs`/`grd_on.cs`) |
| **NavMesh** | os NavMesh da cidade são assets à parte (não estão dentro das cenas de setor) | ficam no núcleo; nada muda |
| **Luz e sombras de prédios que estão em setores** | sombras longas de prédio fora do anel perto | o anel médio já não faz sombra; o mesmo comportamento da build (aprovado na b12) |
| **Disco e git** | 1.556 cenas e milhares de malhas `.asset` geradas (a pasta `PipaVerse-Web/Assets/WebGerado` inteira tem **8,9 GB**, medido em 12/11) | pôr `Assets/PipaVerse/Gerado/` no `.gitignore` (é regerável) e avisar sobre o espaço antes de gerar (a regra de ≥ 30 GB livres vale) |
| **Sessões paralelas / Play do Eduardo** | gerar trava o editor por ~25 min | gerar só com a trava `tools/.trava_unity`, fora do Play e em horário combinado |

### 4.5 Estimativa de memória resultante (editor)

**Estimativa, não medição.** Ela parte dos números da b12 e do `diag_nucleo.txt`, escalados para as texturas originais do PP (cerca de 2× a
4× as da Web). O passo 0 mede o "antes" de verdade.

| Parte | Hoje no editor (fonte inteira) | Com os derivados (perto do jogador) |
|---|---|---|
| Malhas do cenário | ~1,4–1,6 GB (1.142 + 159 + 69 + interiores; mais as cópias legíveis) | núcleo ~0,12–0,14 GB + 17–24 cenas perto ~0,1–0,26 GB + médio ~0,05–0,12 GB ≈ **0,3–0,5 GB** |
| Colisores (malha) | ~0,57 GB (23,6 mil MeshColliders) | núcleo (chão) ~0,05 GB + perto ≈ **0,1 GB** |
| Texturas do cenário | ~0,5 GB na Web; **no PP, estimado em 1–2 GB** | núcleo + anéis: 0,1–0,2 GB na Web; **no PP, estimado em 0,3–0,6 GB** |
| Objetos de cena (GameObject/Component nativos e do editor) | ~270 mil documentos YAML + o conteúdo de 900 .glb | núcleo ~5–8 mil + ~25 cenas × ~100 ≈ **< 15 mil** |
| Carros (13 estacionados + 15 do trânsito, 200 instâncias) | ~0,7 GB (TT: 706 MB só dos 13 modelos) | com o passo 8: 5–8 modelos e 60 instâncias ≈ **0,2–0,3 GB** |
| Moradores e empinadores com avatar | até ~180 avatares completos se tudo estiver perto | com o passo 7: ≤ 40–60 avatares |
| **Total do jogo dentro do editor** | **~4–6 GB ou mais**, só de conteúdo | **~1,5–2,5 GB** de conteúdo |

O editor também tem um custo fixo seu (UI, AssetDatabase, compilação, Undo) de vários GB que não muda com isto. O ganho está no conteúdo
e no número de objetos. **Na VRAM do editor**, a janela Scene aberta durante o Play desenha a cidade de novo. Recomendação de uso: fechar a
Scene ou deixá-la em outra aba durante o Play.

**Para a build chegar a 4 GB / 512 MB**, além do que a b12 já faz, os passos 7, 8 e 9 e o fim dos `LoadAll` em massa (§1.3) atacam o que o
streaming do cenário não pega. Na b12 do perfil mínimo, o núcleo mais os anéis eram só ~0,4 GB de malhas e texturas; o resto do commit de
~3 GB está em código, personagens, carros, áudio e driver ("não rastreado" ~1,0–1,1 GB, medido por TT).

### 4.6 Trabalho e risco

| Fase | Passos | Esforço (estimado) | Risco |
|---|---|---|---|
| A: o mesmo streaming no editor | 0–5 | 3–4 dias (o código existe; o trabalho é portar sem destruir a fonte, registrar e fazer o gancho de Play) + 1 dia de incremental básico | médio |
| B: NPCs e carros em pool | 7–8 | 2–3 dias + o roteiro de missões no Play | alto nos NPCs, médio nos carros |
| C: interiores em cena | 9 | 1–2 dias | médio |
| D: a Web chama o gerador do PP | 10 | 0,5 dia | baixo |

Ordem sugerida: **A → D → C → B**. A fase A já resolve a queda do editor e não muda nada do jogo (o runtime é o mesmo da build). A fase B mexe
em comportamento que o Eduardo aprovou (NPCs vivos, trânsito) e precisa de uma correção por vez, cada uma validada em Play.

---

## 5. Achados que valem correção independente da proposta

1. **Empinadores nunca desmontam** (`NpcsGenies.Update`, NpcsGenies.cs:708–726): o callback da montagem não põe a criança em `montados`.
2. **No editor, o `PovoarCidade.CarregarCarros` faz `LoadAll` dos 13 modelos** (706 MB), porque `MaquinaFraca` é falso num PC de 32 GB
   (PovoarCidade.cs:504–510). Os 76 estacionados que ele instancia acabam quase todos desligados pelo `SoOndeCabe` (memória de 12/10: "0 ficam").
   Ou seja, quase 0,7 GB para carros que não aparecem.
3. **No editor, a limpeza periódica de peças de avatar não roda** (só existe dentro do `StreamingSetores`, que não é criado sem células):
   `NpcsGeniesPreCarga` acumula toda peça já lida até sair da cidade.
4. O comentário de `NpcsGenies.Raio` diz que o perfil mínimo monta "só até 70 m", mas a constante é `RAIO_MORADORES_MINIMO = 45f`
   (OrcamentoVideo.cs:102).
5. `Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies")` é chamado a cada montagem de NPC (AvatarJogador.cs:39, 229). Não duplica
   memória, mas aloca um array de 58 itens e faz uma busca por montagem. Um cache estático resolve.

---

## 6. Arquivos lidos

- PP:
  - `Scripts/Mundo/{StreamingSetores,CenasSetores,SetorCidade,SetorConteudo,IndiceCenasSetores,ObjetosSetor,DadosSetoresCidade,CargaCidade,PovoarCidade,LodPersonagens,MultidaoCidade,OrcamentoVideo}.cs`;
  - `Scripts/Avatar/{NpcsGenies,NpcsGeniesPreCarga,AvatarJogador}.cs`;
  - `Scripts/Trafego/{TrafegoCidade,PoolMotoristas,MotoristaVeiculo}.cs`;
  - `Scripts/GTA4/Populacao/{DiretorPopulacao,ReguladorPedestres,ControleMorador,LodIaNpc,GerenteCenarios}.cs`;
  - `Scripts/Jogo.cs`, `Scripts/JogoInteriores.cs`, `Scripts/Demo/Missao.cs`;
  - `Cenas/ReeloCity.unity` (contagem do YAML);
  - `ProjectSettings/{EditorSettings,QualitySettings,EditorBuildSettings}.asset`;
  - `Assets/AddressableAssetsData`.
- Web: `Assets/WebOtimizar/Editor/{WebOtimizar,WebSetoresCenas,WebSetores}.cs`; `Assets/WebGerado/Setores/Cenas` (1.556 cenas).
- Relatórios e medições:
  - `tools/web/relatorio_setores_cenas.txt`;
  - `tools/agentes_2026-11-06/QQ_streaming/medicoes/{diag_nucleo.txt, memoria_resumo.txt, b12/*}`;
  - `docs/architecture/setores-cidade-streaming.md`;
  - `tools/web/sincronizar.py`.
