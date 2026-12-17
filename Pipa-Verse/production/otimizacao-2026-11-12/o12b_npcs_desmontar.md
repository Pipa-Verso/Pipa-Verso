# O12B — NPCs que nunca descarregam (crianças empinadoras)

Data: 12/11/2026, agente o12b. **Situação: código pronto e revisado, mas AINDA NÃO APLICADO em Assets e SEM prova no Play.**
Das 14:05 às 16:45 a trava do Unity ficou com outros agentes: t35, t06, t20, t14, o12d e por último o12c. O o12c segurou a
trava de 15:48 em diante, e o dono.txt dele diz "editor sem responder desde ~15:56". Pela regra, não gravei .cs em Assets
sem a trava, com o editor em Play ou travado. Também não forcei nada. Não fiz build, não fiz commit e não mexi no save.

## 1. O que o código faz hoje (confirmado lendo o código)

| Grupo | Monta | Desmonta | Onde |
|---|---|---|---|
| Moradores (23 da cena + 136 extras) | a `Raio` = 180 m (45 m no perfil mínimo) | além de Raio + 30 m, depois de 10 s, 1 por passada de 0,5 s | `Avatar/NpcsGenies.cs` `Carregar`/`DesmontarLonge` |
| **Crianças empinadoras** (`Empinador_*`, criadas pelo `Demo/Missao.cs` `CriarEmpinador`: Praça do Vento, Pracinha da Vila, Arena, Laje Nova e os soltos) | a `RaioEmpinadores` = 180 m (100 m em máquina fraca, 45 m no perfil mínimo) | **nunca** | `NpcsGenies.Update`: o callback é só `() => rodando--`, a criança não entra em `montados`, e o `Desmontavel` exclui quem tem `EmpinarComoJogador` e `CarretelNaMao` |
| Marreco (`Empinador_Marreco`, `JogoCapitulo1.CriarMarreco`) | igual às crianças | nunca (vale a mesma regra delas) | `JogoCapitulo1.cs:460` |
| Moradores com `Telefonando`, `Varredor`, `VarredorPraca`, `Bebendo`, `CarretelNaMao`, `CorpoNpcBasquete`, `TocadorPES`, `CorpoAtivo` ou `ChuvaNoNpc` | a 180 m | **nunca** (`Desmontavel`) | `NpcsGenies.Desmontavel`. São poucos (gari, dono da oficina ao telefone, rapaz bebendo…). Falta contar no Play |
| Multidão (`MultidaoGenies`) | pool fixo: 1 avatar por ficha + 34 extras, montados no começo | nunca (é pool: dá e tira avatar por distância, 55/62 m) | `Mundo/MultidaoGenies.cs` |
| Motoristas (`PoolMotoristas`) | pool fixo de 24 | nunca (é pool) | `Trafego/PoolMotoristas.cs` |
| Crianças do Cap. 2 (Bruninho, Vila_1..4) | corpo próprio da missão (`raizFixa`) | só existem durante a missão | `JogoCapitulo2Desafio.cs:137` |

`Rival.cs` e `EspacoPipas.cs` não montam corpo. O Rival só usa o `Personagem` (`PosicaoMaoDireita`, `Tocar`), e o
EspacoPipas só planeja o lugar de cada pipa no céu.

## 2. A mudança (pronta em `tools/agentes_2026-11-12/o12b_novo/`)

As cópias de antes estão em `tools/agentes_2026-11-12/o12b_antes/`, tiradas às 14:10. **Atenção:** `NpcsGenies.cs` e
`CarretelNaMao.cs` já tinham mudanças de outros agentes, ainda sem commit. Antes de aplicar, conferir com
`cmp o12b_antes/X.cs Assets/.../X.cs`. Se o arquivo mudou de novo, reaplicar os trechos abaixo sobre a versão nova, sem
copiar o arquivo inteiro.

1. **`Avatar/NpcsGenies.cs`**
   - As crianças passam a ser registradas quando montam (`empMontados`, com a mesma ficha e o mesmo visual). Ficam marcadas
     em `empMontando` durante a carga e em `empDesmontados` depois de desmontar.
   - Nova passada `DesmontarEmpinadoresLonge(olho)`. Ela roda no mesmo laço de 0,5 s do `Carregar`, logo depois do
     `DesmontarLonge`, e usa as **mesmas regras** dos moradores:
     - desmonta além de `RaioEmpinadores + HISTERESE_M` (30 m), depois de `ESPERA_DESMONTAR_S` (10 s) seguidos;
     - no máximo `DESMONTAR_POR_PASSADA` (1) por passada;
     - nunca desmonta quem está `EmUso`: protegida, conversando, em briga ou reação, com balão, ou na tela a menos de 40 m;
     - nunca desmonta quem está escondida pela chuva (`!activeInHierarchy`);
     - mantém as exceções do `Desmontavel` (telefone, vassoura, lata, basquete, pelada, corpo ativo, chuva), **menos**
       carretel e EmpinarComoJogador, que agora voltam ao motor;
     - respeita o `-sem-desmontar` (`Desmontar = false`).
   - No `Update`, a criança desmontada volta a montar quando o jogador chega a `RaioEmpinadores`, com a mesma ficha. Quem
     tem `AvatarJogador` por outro caminho, ou cuja primeira carga falhou, continua como antes: nunca é montado de novo.
   - `EmUso` passou a aceitar `GameObject`. A versão para `Morador` chama a nova e se comporta igual.
   - Contadores para diagnóstico: `EmpDesmontados` e `EmpRemontados`. O log mostra `[Empinadores] desmontado …` nas 10
     primeiras e depois a cada 25.
2. **`CarretelNaMao.cs`**: guarda a mão do motor (`maoMotor`, medida no `Configurar`) e ganha `VoltarAoMotor()`. Na
   remontagem, o `UsarVisual` de sempre põe o carretel na mão nova.
3. **`Avatar/AvatarJogador.cs`**: o `DesmontarNpc` chama `CarretelNaMao.VoltarAoMotor()`. Uma linha, logo depois do
   `Morador.VoltarAoMotor()`.
4. **`EmpinarComoJogador.cs`**
   - Quando o corpo some, a fonte de pose é solta na hora (`pose`, `raizPose`, `souFonte`, `clipe` e `peso` zerados). Assim
     o IK dos ombros não roda 0,15 s sobre o motor invisível, e o `AssumirFonte` pega o corpo novo na remontagem.
   - O carretel só aparece com o corpo montado (`raizFixa != null`, ou `av.Raiz != null`), para não ficar boiando no ar
     sem a criança. O ponto da linha não muda: o `LateUpdate` do carretel continua seguindo a mão do motor mesmo com o
     modelo escondido.

**O que continua:**
- a pipa, a linha e a rabiola no céu;
- o `Rival` (IA de empinar, cortes, `esperarCeu`);
- o corte de linha da Missao (`PassoCorte`, `CorrerAtras`, perseguição);
- o `PlanejarCeu`, o passeio e a turma.

A linha sai da mão do motor, igual ao estado que já existe hoje para toda criança antes da primeira montagem.

**Missões:**
- `JogoCapitulo1.FalarComCrianca` acha a criança pelo nome a 40 m da Pracinha, com o jogador perto, e o balão protege.
- O `Dialogo` acha os oradores pelo nome.
- Nenhum dos dois guarda ossos ou o `AvatarJogador`.

Um sistema que precise da criança montada longe pode chamar `NpcsGenies.Proteger(go, true)`.

## 3. Animação de NPC longe ou fora da tela (só leitura, nada aplicado)

- **cullingMode:** todos os Animators de personagem ficam em `AlwaysAnimate`. O `Personagem.Preparar` (linha 202) e o
  `AvatarJogador` (linha 594) forçam isso, e o `DigoNovoVisual` também.
- **Já existe atualização reduzida por distância:** `Mundo/LodPersonagens.cs` (`DecidirAnimacao`/`AnimarPorDistancia`)
  desliga o Animator e o avança à mão:
  - todo quadro até 35 m;
  - a cada 2 quadros de 35 a 90 m na tela;
  - a cada 3 quadros além de 90 m na tela;
  - a cada 4 quadros fora da tela.

  O personagem de roteiro andando fica sempre a cada quadro. Também desliga rosto, correção de braço, tingir, cópia de
  pose e sombra (além de 35 m).
- **Proposta (medir antes de aplicar):** o "motor" invisível, ou seja, um morador ou criança **sem corpo montado** (sem
  SkinnedMeshRenderer ligado), continua sendo animado a cada 3–4 quadros, sem ninguém ver. A proposta tem duas partes:
  - o `LodPersonagens` pularia o `Animator.Update` desses motores (ou a cada 16 quadros) quando estão além do raio de
    montagem. Só a raiz anda (NavMesh), e a linha da pipa ficaria saindo de uma mão parada, invisível a mais de 210 m;
  - nos corpos montados, `CullUpdateTransforms` em vez de `AlwaysAnimate` só vale se o `PesNoChaoNpc`, o
    `PoseCalculadaGenies` e o carretel aguentarem ossos sem atualização fora da tela. Precisa de teste.

  Para medir, fiz `o12b_medir.cs`, que conta Animators "sem malha visível" e quantos estão ligados, e
  `o12b_prof_ini.cs`/`o12b_prof_ler.cs`, que leem `PV.Lod.AnimarPorDistancia` e os marcadores de Animator/Director pelo
  ProfilerRecorder.

## 4. Prova no Play — PENDENTE

Scripts prontos em `tools/ue/rs/`:
- `o12b_medir.cs`: avatares montados por grupo, crianças montadas além do raio, estado das pipas, a menos de 60 m (montadas,
  com pose de empinar, pipa voando), SMR (na cena, ativos, visíveis), malha dos avatares em MB, Animators e cullingMode,
  contadores e memória (`GetTotalAllocatedMemoryLong`, reservada, mono, gfx, processo);
- `o12b_ir_vila.cs`, para (110, ?, −190), longe das praças: ~213 m da Pracinha, ~370 m da Arena e ~700 m da Praça do Vento;
- `o12b_ir_vento.cs`, para (760, ?, 20);
- `o12b_foto.cs` (ScreenCapture da Game view, sem câmera extra), `o12b_prof_ini.cs` e `o12b_prof_ler.cs`.

Roteiro, para cada etapa pegar a trava, entrar com o save de teste + `sem_gravar.cs` e no fim devolver o save do Eduardo com
`cmp`:
1. **ANTES** (código atual): Vila → medir A1. Praça do Vento por 60 s → medir e foto. Vila por 60 s → medir A2. Hoje se
   espera A2 ≈ A1 + as crianças da Praça (todas continuam montadas).
2. Parar o Play, copiar os 4 arquivos de `o12b_novo/` (depois do `cmp` com `o12b_antes/`) e rodar o `compilar.py`, que tem
   de dar "errors 0".
3. **DEPOIS:**
   - Vila → A1;
   - Praça → as crianças montam e empinam (montadas a <60 m, `pose_empinar`, pipa `Voando`, foto);
   - Vila por ~60 s → A2 ≈ A1, com `EmpDesmontados` > 0 e as linhas/pipas ainda no céu;
   - Praça de novo → `EmpRemontados` > 0, empinando normal;
   - Vila → A3.

**Observação sobre o save:** às 14:10 o `jogador.json` instalado já era o save de teste (md5 7a9c10aa…), posto por outro
agente. A cópia `.bak` tem outro md5 (62928e1b…). Cópias com o md5 do Eduardo (5e2f9d40…) existem em
`tools/agentes_12-11/*/` (ex.: `t14_sombra_V/antes/jogador.json`). Quem fizer o Play deve conferir qual save está instalado
e devolver o dele (5e2f9d40…).

## 5. Arquivos

- Alterados no projeto: **nenhum** (o código ainda não foi aplicado).
- Novos: `tools/ue/rs/o12b_{medir,ir_vila,ir_vento,foto,prof_ini,prof_ler}.cs`, `tools/agentes_2026-11-12/o12b_antes/`
  (cópias), `tools/agentes_2026-11-12/o12b_novo/` (versão nova dos 4 .cs) e este relatório.

## 6. O que falta

1. Rodar o roteiro do §4: medir ANTES, aplicar, compilar, medir DEPOIS e fotos. Sem isso, nada está dado como pronto.
2. Contar no Play os moradores fixos (telefone, varredor, bebendo, carretel…), que também nunca desmontam. Se forem
   muitos, estender o mesmo `VoltarAoMotor` ao `Telefonando` e ao `Bebendo`, que guardam ossos do corpo visível no
   `UsarVisual`. Antes, conferir onde fica o objeto da mão (celular, lata): se for filho do osso do Genies, ele é
   destruído junto com o corpo.
3. Pools fixos (24 motoristas e ~34+ da multidão): estão sempre carregados por projeto. Reduzir o pool por perfil é outra
   tarefa.
4. Proposta do §3 (motor sem corpo sem `Animator.Update`): medir com `o12b_prof_*` antes de aplicar.

## 7. Retomada (12/11, 20:33–20:58)

- **20:33:** peguei a trava. Os 4 arquivos em Assets estavam iguais aos de `o12b_antes` (cmp). O save do Eduardo estava instalado
  e conferia (5e2f9d40…). Copiei para `tools/agentes_2026-11-12/o12b_antes/save_eduardo_jogador.json`.
- **Comparação ANTES/DEPOIS num Play só:** acrescentei `NpcsGenies.DesmontarEmpinadores` (padrão true).
  - Com false, o comportamento é o antigo: criança montada fica montada.
  - Os scripts `tools/ue/rs/o12b_emp_false.cs` e `o12b_emp_true.cs` trocam o valor em Play.
  - Roteiro, no modo padrão (Automático, sem forçar a cidade inteira):
    1. `emp_false`, Vila A1, Praça por 60 s, Vila por 60 s, A2: o ANTES, crianças ficam montadas.
    2. `emp_true`, Vila por 60 s, A3: elas desmontam.
    3. Praça por 60 s, remontam e empinam, foto.
    4. Vila por 60 s, A4.
- **20:48:** apliquei os 4 arquivos em Assets. O editor ainda carregava depois da queda das 20:23.
- **20:55:** o editor reaberto (pid 59060, aberto às 20:36) está parado na janela **"Recovering Scene Backups"**, que espera alguém
  clicar. O Editor.log não anda desde 20:36. O UnityBugReporter da queda também continua aberto. Não consigo clicar na
  janela (o windows-mcp não conecta).
- Para não deixar código sem compilar entrar quando o editor carregar, **desfiz a aplicação**: Assets ficou igual a
  `o12b_antes` (cmp). **Soltei a trava.** Não houve Play e o save não foi mexido (5e2f9d40…).
- **Para retomar:**
  1. Responder a janela de recuperação do editor.
  2. Esperar o `so_play.cs` responder.
  3. Com a trava pegada, fazer o `cmp` com `o12b_antes` e copiar os 4 arquivos de `o12b_novo/`.
  4. Compilar com o `compilar.py` (tem de dar "errors 0").
  5. Rodar o roteiro acima.

## 8. Tentativa de 13/11 (09:04–09:20), com a trava passada pelo coordenador

1. **Conferência:** os 4 arquivos de Assets davam `cmp` igual a `o12b_antes`. Copiei os de `o12b_novo` às 09:05.
2. **Compilação:**
   - `compilar.py` deu "errors 0".
   - O Unity recompilou depois do `refresh_simples.cs`: compilando=False e 0 "error CS" no log.
3. **Play:**
   - O save do Eduardo (5e2f9d40…) foi copiado para `o12b_antes/save_eduardo_13-11.json`; o save de teste (7a9c…) foi instalado e rodei o `sem_gravar.cs`.
   - Entrei com `play_on.cs` e `db_entrar_cidade.cs`, no modo padrão (Automático, por setores). O jogo ficou "jogo=True" às 09:13:38.
4. **09:13:47 — o editor caiu**, cerca de 10 s depois de chegar na cidade e antes de qualquer teleporte ou medição. O Editor.log mostra:
   - `Vulkan - Suboptimal memory type used for image because of low memory`;
   - `Vulkan - Out of memory! (allocating memory for buffer)`;
   - `Crash!!!`;
   - pilha `vk::ImageManager::Upload / GfxDeviceVK::UploadTexture2D`.

   É falta de memória de vídeo na carga da cidade, igual às quedas de 12/11 às 20:23 e 23:23 (relatório em `Temp/Unity/Editor/Crashes/Crash_2026-11-13_121347290`). Não há nenhuma linha `[Empinadores]` no log: a desmontagem nova não chegou a rodar, porque precisa de 10 s seguidos fora do raio. A queda não veio desta mudança.
5. **Depois da queda:**
   - O save do Eduardo foi devolvido; `cmp` com a cópia confere e o md5 é 5e2f9d40….
   - Assets voltou para `o12b_antes`, conferido com `cmp` nos 4 arquivos. Três arquivos deram "Permission denied" logo depois da queda; peguei a trava de novo por 1 minuto e terminei a reversão.
   - A trava foi solta às 09:20.
6. **Situação:** o código compila (Roslyn e Unity), mas **continua sem prova no Play**. O que impede é a memória de vídeo do editor, que cai ao carregar a cidade (este é o 3º crash Vulkan OOM seguido). Enquanto isso não for resolvido pela fila de otimização (texturas/streaming), o roteiro não roda.

## 9. Tentativa de 13/11 (09:22–09:40), editor em D3D11 (-force-d3d11)

- **Antes do Play:**
  - Os 4 arquivos foram aplicados depois do `cmp` com `o12b_antes`. Houve "Permission denied" passageiro, resolvido tentando de novo.
  - `compilar.py` deu "errors 0"; o Unity recompilou depois do refresh, sem erros.
  - Save: o do Eduardo foi conferido e copiado, o save de teste foi instalado e rodei o `sem_gravar`.
- **Play:** entrei com `play_on` e `db_entrar_cidade` (jogo=True às 09:27:32). Rodei `emp_false` e o teleporte para a Vila (110, 15, −190).
- **Medição A1** (`tools/agentes_2026-11-12/o12b_medidas.txt`), feita ainda durante a carga: só o jogador montado, 0 crianças criadas,
  78 SkinnedMeshRenderer, 221 Animators (187 AlwaysAnimate, 34 CullUpdateTransforms; 185 deles sem malha visível),
  alocada 15.161 MB, gfx 15.557 MB.
- **O Play ficou praticamente parado:**
  - Time.time ficou em 33,6 → 33,7 s enquanto o tempo real passou de 698 → 783 s;
  - o frameCount passou de 8273 para 8274 em ~85 s;
  - o editor estava com 35 GB de memória privada.
- **Causa no log:** `[Carga] ReeloCity inteira (editor: Pipa Verse › Cidade › Play com a cidade inteira, ou derivados ausentes/desatualizados)`,
  em `CargaCidade.cs:60` (`Enderecavel`). A `SessionState "PipaVerse.Cidade.UsarSetores"` estava false, então o Play carregou a
  **cidade inteira** em vez dos setores. Não fui eu que pedi isso: o roteiro usa só o modo padrão.
- **Para não derrubar o editor**, parei o Play às 09:38:
  - save do Eduardo devolvido, `cmp` OK, md5 5e2f9d40…;
  - os 4 arquivos de Assets voltaram para `o12b_antes` (cmp);
  - trava solta.
- **Situação:** o código continua sem prova no Play. Para retomar, primeiro alguém precisa confirmar que o Play abre **por setores**: o log tem
  de mostrar o núcleo gerado e não "ReeloCity inteira". Isso é com o O12F (derivados em Assets/PipaVerse/Gerado/Cidade e o menu
  Pipa Verse › Cidade).

## 10. PROVA NO PLAY — 13/11 (11:21–11:40), editor D3D11, Play pelo núcleo gerado (setores)

O log confirmou `[Cidade] Play pelo núcleo gerado (cidade em pedaços) — derivados em dia (gerados 13/11/2026 11:13, 1085 cenas)`
e não houve nenhuma "ReeloCity inteira".

**Preparação**
- Os 4 arquivos de `o12b_novo` foram aplicados depois do `cmp` com `o12b_antes`.
- `compilar.py` deu "errors 0"; o Unity recompilou sem erro.
- Save: o do Eduardo foi conferido; o save de teste foi instalado e rodei o `sem_gravar`.
- A ReeloCity.unity **não** foi gravada (o arquivo em disco é das 10:45, de antes desta sessão).
- Todos os números estão em `tools/agentes_2026-11-12/o12b_medidas.txt`.

O mundo livre criou **121 crianças** (Missao: criadas=121) com **119 pipas no ar**.

| Momento (jogador) | Regra | Crianças montadas (total / além de 210 m) | Avatares montados (todos) | SMR ativos | SMR dos avatares | Malhas únicas dos avatares | Mem. alocada |
|---|---|---|---|---|---|---|---|
| A1 Vila (110, −190), começo | antiga | 5 / 0 | 35 | 284 | 462 | 80,0 MB | 3.562 MB |
| P1 Praça do Vento | antiga | 34 / 5 — a menos de 60 m: 21 crianças, **21 montadas**, 20 pipas voando | 81 | 884 | 1.062 | 118,9 MB | 3.743 MB |
| **A2 Vila depois da Praça (ANTES)** | antiga | **34 / 29** (as da Praça ficam montadas) | 64 | 701 | 840 | 82,1 MB | 3.652 MB |
| **A3 Vila, 45 s depois de ligar a regra nova** | nova | **5 / 0** (EmpDesmontados=29) | 37 | 363 | 489 | 88,9 MB | 3.651 MB |
| P2 Praça do Vento de novo | nova | 29 / 0 — a menos de 60 m: 20 crianças, **20 montadas**, 19 pipas voando (EmpRemontados=29) | 76 | 858 | 997 | 118,9 MB | 3.797 MB |
| A4 Vila de novo | nova | 5 / 0 (EmpDesmontados=63, EmpRemontados=34) | 35 | 310 | 462 | 79,2 MB | 3.645 MB |

**O que isso mostra**
- **Antes:** depois de passar pela Praça, 29 crianças a 640–720 m continuavam com o corpo montado.
- **Depois:** todas desmontaram em ~15 s (1 a cada 0,5 s, depois dos 10 s de espera). Voltando à Praça, montaram de novo com a mesma ficha
  e empinando: clipe `pipa_parado`, pipa `Voando`.
- Na Vila, os SkinnedMeshRenderer ativos caem de 701 para 363 (−48 %), e os SMR dos avatares de 840 para 489.
- As pipas e as linhas continuaram no céu o tempo todo: 119 linhas visíveis em todas as medições.
- Nenhuma exceção ligada a NpcsGenies, AvatarJogador, CarretelNaMao ou EmpinarComoJogador no log deste Play. As linhas `AvatarJogador.cs:582` do log são
  só a pilha do `Debug.Log` normal do MotoristaVeiculo.

**O que não muda:** a memória alocada total fica praticamente igual (3.652 → 3.651 MB). Os materiais e malhas próprios de cada criança
saem, mas as peças lidas do catálogo continuam presas no `NpcsGeniesPreCarga`. A limpeza periódica (`StreamingSetores.SoltarAvataresSemUso`,
`CatalogoAvatar.SoltarNaoUsadas`) é outro item da auditoria (§5.3). Agora que o Play abre por setores, vale medir se ela já roda no editor.

**Fotos** (`production/qa/evidence/o12b_112947.png`, `o12b_112952.png`, `o12b_113024.png`, `o12b_113501.png`, `o12b_113504.png`): **não servem de
prova visual.**
- Nas duas primeiras aparece o menu "Bem-vindo de volta" por cima.
- Nas outras, com o canvas Menus desligado só durante a captura e religado logo depois, a Game view mostra uma vista fixa da rua da
  Reelo Auto Mecânica e não a Praça do Vento.

O `ScreenCapture` pegou uma imagem que não é a câmera do jogador naquele momento. A prova é numérica: crianças montadas a menos de 60 m,
clipe e estado das pipas. A conferência visual da Praça, com o jogador perto das crianças, fica para o Play do Eduardo.

**Estado final**
- O código **fica aplicado** em Assets (os 4 arquivos de `o12b_novo`), porque compilou e passou no Play.
- Play parado; save do Eduardo devolvido, `cmp` OK, md5 5e2f9d40…; trava solta.
- A comparação continua disponível em Play pelos scripts `o12b_emp_false.cs` e `o12b_emp_true.cs`.

**Arquivos alterados:** `Assets/PipaVerse/Scripts/Avatar/NpcsGenies.cs`, `Avatar/AvatarJogador.cs` (1 linha), `CarretelNaMao.cs` e
`EmpinarComoJogador.cs`. As cópias de antes estão em `tools/agentes_2026-11-12/o12b_antes/`.

**Pendências**
1. Conferência visual na Praça, com o Eduardo jogando.
2. Proposta do §3 (motor sem corpo sem `Animator.Update`). Nesta medição: 419–465 Animators, dos quais **~330 sem malha visível**, e ainda
   344–390 em AlwaysAnimate. Ainda não foi medida a parte de CPU (scripts `o12b_prof_*`).
3. Moradores fixos (telefone, vassoura, lata…) e os pools fixos de 24 motoristas e da multidão continuam sempre montados. Nesta medição
   os motoristas foram 24/24 o tempo todo.
