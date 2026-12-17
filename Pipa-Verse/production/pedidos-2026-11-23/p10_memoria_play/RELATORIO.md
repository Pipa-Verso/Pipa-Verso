# P10 — Por que o Play no editor ocupa 6,5–11 GB (diagnóstico, 24/11/2026)

Feito **sem Unity, sem Play, sem trava, sem gravar em Assets**: leitura de código, dos arquivos no disco e dos logs do editor
(`Editor-prev.log` = Play da Vila da RODADA_b19 às 16:2x; `Editor.log` = lote de cenas do P05 às 16:3x).

Marcas usadas: **MEDIDO** = log do editor ou arquivo no disco; **LIDO** = código (arquivo:linha); **ESTIMADO** = conta minha.
**Nenhuma causa foi provada em Play** e o script `p10_mem.cs` nunca rodou no Unity — a prova é a rodada da seção 6.

**Correção da 1ª versão deste relatório:** eu tinha escrito que as roupas tingidas dos NPCs são RGBA32 sem compressão (5,3 MB
cada). Errado: esse é o caminho de reserva (`TingirRoupas.cs:577`). O caminho normal comprime em DXT1/DXT5 e solta a cópia da CPU
(`TingirRoupas.cs:862`, `:1006`, `:1009`), ~0,7–1,3 MB por textura de 1024². A causa "roupas sem compressão" saiu da lista.

## 1. Para onde vai a memória (medido)

Linhas `[Memoria]` do `MemoriaVigia` no Play das 16:2x (`PipaVerse-Unity63/memoria_resumo.txt`), em MB:

| momento | processo (privado) | Unity nativo alocado / reservado | heap gerenciado (usado) | texturas | não rastreado |
|---|---|---|---|---|---|
| Play na Abertura (menu, sem cidade), t=14 s | 4.157 | 622 / 1.175 | 1.576 (1.137) | 0 | 1.406 |
| ReeloCity (núcleo) carregada, t=59 s | 6.734 | 2.036 / 2.451 | 1.592 (1.316) | 590 | 2.690 |
| +3 s | 7.093 | 2.212 / 2.605 | 1.592 (1.408) | 666 | 2.896 |

O `MemoriaVigia` só grava na carga da cena e +3 s (`Scripts/Mundo/MemoriaVigia.cs:51`, `:67`). O resto do mesmo Play, pelo log:

- memória rastreada pelo Unity: 2,63 → 2,74 → 3,41 → **3,76 GB**;
- objetos carregados: 118.390 → 144.086 → 250.130 → **308.185**; ao sair do Play, 31.329;
- 28 cargas de `Perto_*` (25 células diferentes) e 7 de `Medio_*`.

Leitura: 4,2 GB são do editor antes da cidade; a entrada custa +2,6 a +2,9 GB; do núcleo (7,1 GB) ao pico (10,5 GB) o rastreado
sobe só ~1,1 GB — os outros ~2,3 GB estão fora do que o Unity rastreia e **não sei dizer onde sem medir** (driver de vídeo,
física, arquivos do editor, heap que não devolve).

## 2. O que cada cena puxa do disco (medido pelo arquivo, sem carregar nada)

`tools/pedidos_2026-11-23/p10_memoria_play/medir_setor.py` → `medidas/setores_disco.txt`. Segue os GUIDs do YAML da cena até
material e textura. Disco = MEDIDO; "na memória" = ESTIMADO pela dimensão do arquivo, pelo `maxTextureSize` e pela compressão do
`.meta` (1 byte/pixel com alfa, 0,5 sem, ×1,33 de mips). **Não é o artefato de `Library/Artifacts`**: achar o artefato de um GUID
exige o banco do editor, que está aberto pelo Unity. Com streaming de mip ativo o número real pode ser menor; é um teto.

| Cena | Objetos / renderizadores / MeshCollider | Malhas `.asset` (binário ~) | Legíveis (cópia na CPU ~) | Texturas (arquivos → memória ~) | Novas em relação ao núcleo |
|---|---|---|---|---|---|
| Núcleo `ReeloCity.unity` (11,6 MB) | 5.260 / 580 / 830 (+2.358 BoxCollider, 95 luzes) | 1.000 → 148 MB | 370 → 124 MB | 262 → **350 MB** | — |
| `Perto_13_1` praça (0,15 MB) | 37 / 34 / 16 | 14 → 20 MB | 9 → 19 MB | 114 → **275 MB** | 65 |
| `Medio_6_0` (0,56 MB) | 180 / 171 / 0 | 63 → 27 MB | 38 → 27 MB | 139 → 309 MB | 84 |
| `Perto_0_1` Vila (2,7 MB) | 866 / 851 / 136 | 528 → **123 MB** | 489 → **121 MB** | 222 → **426 MB** | 160 |
| `Medio_0_0` (3,9 MB) | 1.276 / 1.271 / 0 | 455 → 102 MB | 394 → 96 MB | 214 → 420 MB | 154 |

Outros tamanhos no disco: 863 `Perto_*` = 217 MB (média 0,25 MB, maior 4,1 MB); 222 `Medio_*` = 85 MB; `Gerado/MalhasSetor`
674 MB; `Gerado/ColisorSo` 148 MB; cena fonte 150,8 MB.

O que isto mostra:

- **Textura é o maior peso do cenário**, e até a célula "leve" da praça referencia 114 texturas (~275 MB). As maiores são mapas
  `*_MetalSuave` de rua em 2048² (5,3 MB cada), repetidos em toda célula que tem rua.
- **Quase toda malha gerada é legível** (489 de 528 na Vila): cópia na CPU do mesmo tamanho da que vai para a placa.
- Uma célula da Vila pesa ~6× a da praça em malha (123 × 20 MB). Com 9 células perto + médio, bate com 10 GB na Vila × 6,5 GB
  na praça. As células dividem texturas, então 9 células **não** são 9 × 426 MB; quanto dividem só o Play mede.

## 3. Tabela: sistema → memória → evidência

| Sistema | Quantos / regra | Memória | Evidência |
|---|---|---|---|
| Editor parado | — | **4,2 GB** MEDIDO | `memoria_resumo.txt` |
| Núcleo + sistemas da cidade | 5.260 objetos | **+2,6–2,9 GB** MEDIDO; cenário do núcleo ~350 MB textura + 148 MB malha + 124 MB cópia CPU ESTIMADO | seção 1 e 2 |
| Setores (streaming) | célula do jogador + 8 vizinhas sempre; médio 80 m em volta; visão 50/60/75 m e médio 110/150/170 m por nível; sem anel longe só no nível 0; 2 cargas por vez; sai 4 s depois | por célula: seção 2 | `StreamingSetores.cs:75`, `:47`, `:35`, `:37`, `:43`, `:51`; `CenasSetores.cs:21` |
| Moradores Genies (`NpcsGenies`) | 136 extras + fixos; corpo montado a **180 m** do jogador (45 m no perfil mínimo), 2 por vez; desmonta além de 210 m após 10 s, 1 a cada 0,5 s | MB não medido; textura por peça 0,7–1,3 MB (DXT) ESTIMADO | `NpcsGenies.cs:180`, `:450`, `:733–737`, `:594–600`; `OrcamentoVideo.cs:106` |
| Moradores na rua (`PopCiclo` / `ReguladorPedestres`) | não cria objeto: recolhe e devolve os mesmos moradores por bairro e hora, 1 a cada 2–4 s, entre 40 e 75 m | sem custo próprio LIDO | `ReguladorPedestres.cs:8–14`; `PopCiclo.cs:14–22` |
| Multidão VAT (`MultidaoCidade`) | 5.000 agentes previstos, mas **desligada**: `Ativo = false` e nenhum script liga | 0 se continua desligada (LIDO); 31 MB em `Resources/Multidao` não são lidos | `MultidaoCidade.cs:36–38`; busca por `MultidaoCidade.Ativo =` sem resultado |
| Pedestres Genies da multidão (`MultidaoGenies`) | 1 avatar por ficha + 34 extras, raio 55 m | só existe com a multidão ligada | `MultidaoGenies.cs:22–24`, `:44` |
| Empinadores (`Missao`) | 20–30 por lugar + 10 soltos por bairro; no log: **48** (28 + 10 Vila + 10 Laje Nova). O objeto nasce na entrada para a cidade toda; o corpo Genies só monta a 180 m | objetos leves; corpo como morador | `Missao.cs:234–238`, `:400–411`; `NpcsGenies.cs:735`; log "[Missao] 28 empinadores no lugar 3" |
| Motoristas | 24 avatares montados para 3 carros | não medido | log "[Motorista] grupo pronto: 24 avatares para 3 carros" |
| Trânsito (`TrafegoCidade`) | `Quantidade = 28` no código (a cena não sobrescreve), 14 perto; cria de `Resources/Trafego/Veiculos` e recicla (não cresce) | não medido; 2 MB em `Resources/Trafego` | `TrafegoCidade.cs:53`, `:75`, `:640–641`, `:679` |
| Estacionados (`EstacionadosPerto`) | 2 por volta, 2 livres por modelo; solta em 20 s, limpa a cada 60 s; colisor convexo calculado em Play | não medido | `EstacionadosPerto.cs:24–25`, `:206` |
| Animais | cães, gatos, galinhas e fauna da mata criados na entrada para a cidade toda, de `Resources/Animais`, sem olhar setor | cães: 3 texturas 4096² = **107 MB** MEDIDO em 04/11 | `AnimaisCidade.cs:59`, `:100`; `GatosMundo.cs:31–34`; `GalinhasMundo.cs:25–38`; `FaunaMata.cs:148–150`; `memoria_cidade2.txt` |
| Áudio (`SonsCidade` / `BancoSons`) | fontes fixas (ambiente, chuva, 6 motores, trovões); banco único em `Resources/BancoSons` | **8,6 MB** (870 clipes) MEDIDO em 04/11; 9 MB em disco | `SonsCidade.cs:10–39`, `BancoSons.cs:52`; `memoria_cidade2.txt` |
| AnimationClip | 416 clipes | **312 MB** MEDIDO em 04/11 (cidade inteira) | `memoria_cidade2.txt` |
| Pinos do streaming | pipa no ar e destino do GPS seguram 40 m de detalhe | 1 a 4 células cada | `Jogo.cs:516–517` |
| Limpeza de assets sem dono | só após 20 descargas de cena (6 no mínimo), no máximo a cada 45 s (20 s) | — | `StreamingSetores.cs:444–449` |
| Perfil mínimo | placa ≤ 1 GB, RAM ≤ 6 GB ou editor aberto com `-vram N`; textura a 1/4, roupas a 512²; no editor o teto adaptativo não existe | — | `OrcamentoVideo.cs:34`, `:58–59`, `:70–71`; `TingirRoupas.cs:53–57` |

## 4. As 5 causas mais prováveis, em ordem

**1. Cenário pesado por célula: texturas de 2048² e malhas com cópia dupla.**
Uma célula da Vila referencia ~426 MB de textura e ~123 MB de malha mais ~121 MB de cópia na CPU (seção 2); o anel são 9
células + médio. Explica a diferença praça × Vila.
*Correção pequena:* (a) baixar para 1024 o `maxTextureSize` dos mapas `*_MetalSuave` de rua (9 arquivos, ~4 MB cada de ganho) —
é `.meta`, reversível, mas muda o visual e **precisa do aval do Eduardo**; (b) o gerador gravar `m_IsReadable: 0` nas malhas que
nenhum script lê, depois de listar quem lê malha de cenário em Play.
*Como medir:* `p10_mem.cs` parado na Vila — colunas `Texture2D_MB`, `Mesh_MB`, `Mesh_legiveis`.

**2. A entrada da cidade custa +2,6–2,9 GB qualquer que seja o setor.**
Núcleo (~620 MB de cenário estimado) mais tudo o que nasce para a cidade toda: 48 empinadores, 24 avatares de motorista,
animais (107 MB só nas texturas dos cães), 312 MB de clipes.
*Correção pequena:* interruptor estático de teste lido por `Missao`, `AnimaisCidade` e `MotoristaVeiculo` que limita a criação
ao raio do jogador; desligado = igual a hoje.
*Como medir:* `p10_mem.cs` logo depois da entrada, antes × depois; censo de raízes e `AnimationClip_MB`.

**3. O editor parte de 4,2 GB e não devolve memória entre Plays.**
Heap gerenciado de 1,6 GB que não encolhe; o processo ficou em 8,5 GB depois de sair do Play (ANDAMENTO 12:57). Não é o jogo.
*Correção:* higiene de teste (seção 7). *Como medir:* `p10_mem.cs "parado|60|5|editor"` antes e depois de um Play.

**4. Corpos Genies montados num raio de 180 m e limpeza que não roda com o jogador parado.**
Moradores e empinadores montam 2 por vez até 180 m: o crescimento do primeiro minuto na Vila combina com isso (38 empinadores
num lugar só), mas **não está provado**. E a limpeza só dispara com 20 descargas de cena: teste parado não descarrega nada.
*Correção pequena:* em `StreamingSetores.cs:444` aceitar também tempo (60 s) e a cadência do mínimo quando `Application.isEditor`;
para teste, raio de montagem de 45 m (o do perfil mínimo).
*Como medir:* `SkinnedMeshRenderer`, `Texture2D_n` e MB por minuto em 300 s parado.

**5. Setores longe do jogador carregados na entrada.**
7 cenas `Perto_*` a 100–800 m (`2_4`, `6_3`, `10_1`, `10_4`, `10_8`, `10_9`, `16_5`) com o jogador na célula `0_1`
(`Editor-prev.log` 3620–4044). Quem pede não está confirmado: pinos (`Jogo.cs:516–517`) ou a câmera da tela de carregamento
(`StreamingSetores.cs:422`).
*Correção pequena:* registrar no log o motivo de toda carga a mais de 150 m e não aplicar a regra do campo de visão com a tela
de carregamento na frente.
*Como medir:* coluna `nomes_cenas` desde a Abertura (`…|editor` antes do "Continuar").

Descartados por evidência: áudio (8,6 MB), multidão VAT (desligada), trânsito e estacionados (reciclam, não crescem).

## 5. Editor do P05 a 9,5 GB sem Play — ele acumula?

Pelo `Editor.log` do lote (334 cenas abertas): **o que o Unity rastreia não acumula** — depois de cada lote os objetos voltam a
~16.560 e a memória rastreada fica entre 0,6 e 1,4 GB. Os 9,5 GB estão fora do rastreado. Suspeitos LIDOS em
`tools/ue/rs/p05_patch_setores.cs`: `Undo.RecordObject` sem `Undo.ClearAll` (`:79`, `:92`), `Resources.UnloadUnusedAssets()` sem
esperar (`:111`) e o heap gerenciado que não encolhe. Qual pesa mais **não está provado**. Proposta: tirar o `Undo.RecordObject`
(há cópia de antes), `EditorUtility.UnloadUnusedAssetsImmediate()` e reiniciar o editor a cada 3 lotes; medir com `…|editor`.

## 6. Script de medida

`tools/ue/rs/p10_mem.cs` — só lê. **Compilado a seco: 0 erros** (`compilar_seco.py`, Roslyn do Unity 6000.3.25f1).
**Nunca rodou no Unity.**

```
bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p10_mem.cs" "vila_normal|300|5"
bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p10_mem.cs" "ler"
```

A cada 5 s grava em `tools/pedidos_2026-11-23/p10_memoria_play/medidas/<rotulo>_serie.csv`: processo (privado e working set),
Unity alocado/reservado, gerenciado, driver de vídeo, não rastreado, texturas, quantidade e MB de Texture2D, RenderTexture, Mesh
(e legíveis), AnimationClip, AudioClip, Material, TextAsset; GameObjects; Animator, SkinnedMeshRenderer, MeshCollider,
AudioSource, Rigidbody; cenas carregadas com nomes; posição do jogador. Censo no início e no fim (25 maiores, duplicatas, raízes
com mais objetos) e resumo com MB por minuto. Para com `tools/.PARAR_MEMORIA`. Se o quadro engasgar, usar passo 10.

Rodada (≤ 10 min, um setor): editor recém-aberto → `"parado|30|5|editor"` → Play → cidade → `"vila_normal|300|5"` parado.

## 7. Modo de teste leve

Reaproveitar `tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_play_leve.cs` (nível 0 do streaming; desliga `MultidaoCidade`,
`MultidaoGenies`, `TrafegoCidade`). Limites: roda **depois** de entrar (não baixa o pico da entrada), não destrói o que já foi
criado, e a multidão já está desligada no jogo — desligá-la não muda nada.

| Medida | Como | O que pode invalidar |
|---|---|---|
| Reiniciar o editor antes de cada rodada | fechar e abrir | nada |
| Play pela `Abertura.unity`, não pela ReeloCity fonte (150 MB) | cena aberta no editor | nada |
| Só a janela Game; fechar Scene view, Inspector, Profiler | layout | fotos pela Scene view |
| Perfil mínimo desde o início: editor com `-vram 1024` | `OrcamentoVideo.cs:58` → nível 0, textura a 1/4, moradores a 45 m | **fotos "como o jogador vê" de P08, P02, P03, P05**. `AplicarUrp` altera o asset URP (`:83–95`): conferir `git diff` de `Assets/Settings` ao sair |
| `t26_play_leve.cs` | rs.sh depois de entrar | **P06** (não desligar `TrafegoCidade`); P02/P05 fotos de longe |
| Pipa guardada e GPS sem destino | tira os pinos de 40 m | **P07** e rabiola |
| Sair aos 10 min e reiniciar | regra de 24/11 | nada |

Por tarefa: P01, P09 e P03 usam tudo menos o perfil mínimo nas fotos finais. P04 (NPCs) não usa o perfil mínimo quando mede
NPC a mais de 45 m. P06 só nível 0. P07 não guarda a pipa. P08/P02/P05 medem no leve e fotografam no normal.

## 8. Skills usadas

A ferramenta Skill **não está disponível para este agente**; li os arquivos das skills no disco e segui os passos à mão.

- **`perf-profile`** (`.claude/skills/perf-profile/SKILL.md`): manda registrar entrada por entrada e marcar "não avaliado" o que
  não tem dado. Dado de profiler ao vivo: AUSENTE (por isso nada aqui é veredito). Orçamento de memória em `project.yaml`:
  AUSENTE (sem chave `performance`) → **comparação com orçamento NÃO AVALIADA**; a única meta escrita é o comentário "4 GB de
  RAM e 512 MB de vídeo" em `OrcamentoVideo.cs:7–8`. Estrutura pedida (pontos quentes, recomendações por prioridade, "precisa de
  investigação") = seções 3, 4 e 6. A skill pede o arquivo em `production/polish/`; fica neste, que é o caminho dado na tarefa.
- **`engineering:debug`** (reproduzir → isolar → diagnosticar → corrigir): reproduzir = medidas de hoje do ANDAMENTO; isolar =
  seção 1 (editor × entrada × crescimento); diagnosticar = hipóteses da seção 4, nenhuma testada; corrigir = só propostas. A
  skill pede testar a hipótese antes do conserto — é o que falta.
- **`bug-report`** (`.claude/skills/bug-report/SKILL.md`): registro em `production/qa/bugs/BUG-P10-2026-11-23.md`.
- **`team-polish` / `team-qa`**: não executadas (montam equipe de agentes para conferência final; não há correção para conferir).

## 9. Patches prontos (não aplicados) e rodada de medida

Tudo em `tools/pedidos_2026-11-23/p10_memoria_play/`. **Nada gravado em Assets.** Prova fora do Unity em `prova.txt`
(`provar.py`, 24/11 17:18): cada parte sozinha e as três juntas — aplicar na cópia, compilar o jogo inteiro (527 fontes, Roslyn
do Unity) com **0 erros**, 2ª aplicação recusada, desfazer devolve md5 igual ao do disco. `p10_mem.cs` e `p10_leve.cs`: 0 erros.
**Nenhum patch rodou no Unity.**

| Parte | Arquivo | O que muda | Padrão |
|---|---|---|---|
| **A** | `Mundo/StreamingSetores.cs` (`:444`, `:446`, `:452`) | a limpeza (soltar avatares sem uso + `UnloadUnusedAssets`) roda também por tempo: `LimpezaPorTempoS = 60` s desde a última; 0 = só por descargas, como hoje | **ligado** (60 s) |
| **B** | `Demo/Missao.cs` (1 linha em `CriarEmpinador`) + `Mundo/TesteLeve.cs` novo | empinador além de `TesteLeve.RaioCriacao` m do jogador não é criado na entrada | **desligado** (raio 0 = cria todos) |
| **C** | `Mundo/StreamingSetores.cs` (`:412`, `:434`, `:437`) | `DiagCargaLonge`: linha no log com jogador, "frente", câmera e pinos de toda cena pedida a mais de 150 m | **desligado** |

`python aplicar.py --conferir | --aplicar | --desfazer [--partes A,B,C] [--copia PASTA]`. Sem `--copia` exige a trava com "P10",
recusa com `.PARAR_MEMORIA` e guarda a cópia de antes em `antes/`. Interruptores sem gravar arquivo: `tools/ue/rs/p10_leve.cs`.

Riscos, ditos antes de aplicar:

- **A** muda o jogo de todos: uma limpeza a cada 60 s custa um quadro longo (95–112 ms medidos no `Editor-prev.log` nas limpezas
  de hoje). Se o Eduardo sentir o engasgo, subir o intervalo ou voltar a 0. O ganho de memória **não está medido**.
- **B** é só interruptor de teste. Ligado, pula a criação dentro de `CriarEmpinador`: a contagem do log e os índices das turmas
  mudam, e o céu planejado das pipas (P07) fica com menos crianças. **Não usar em teste do P07 nem de empinar.** Depende de o
  jogador já existir quando a `Missao` cria as crianças; se não existir, cria todos (sem efeito) — só o Play diz.
- **C** só escreve no log.

**Condições do P06 (trânsito), registradas e respeitadas — o patch B não toca em motorista nem em estacionado:**

1. Motoristas: é um grupo fixo de avatares (`MotoristaVeiculo.cs:21`, `PoolMotoristas`), não uma criação por posição. O P06
   permite baixar `PoolMotoristas.Tamanho` para `OrcamentoVistaCarros.Maximo + 2` (8 avatares em vez de 24), entregues aos carros
   mais perto como já é; **nunca** tirar carro do trânsito por falta de avatar. **Não escrito** (não li o código do grupo).
2. Estacionados: **não** apagar nem deixar de criar os lugares (`CarroEstacionado`) — `TrafegoCidade`, `ReguladorTransito` e
   `OrcamentoVistaCarros` (por `EstacionadosPerto.LugaresAtuais`) dependem deles. Permitido só baixar `EstacionadosPerto.Limite`
   de 30 para 12 modelos; não mexer em `LugaresAtuais` nem na regra de não pôr modelo dentro do quadro. **Não escrito.**

**Pergunta C — quem pede as 7 cenas `Perto_*` distantes na entrada.** Confirmado pelo código: o único lugar que carrega cena de
setor é `StreamingSetores.Cenas` (`:437`; a outra chamada, `:539`, é o pipeline antigo). Nenhum outro script chama
`CenasSetores.Carregar` nem `Addressables.LoadSceneAsync` de setor. Uma cena perto só é pedida por três regras: caixa a menos de
50 m do jogador ou da "frente" (`:421`), a menos de 60 m da câmera e dentro do campo de visão (`:422`), ou dentro de um pino
(`:423`; pinos só da pipa e do GPS, `Jogo.cs:516–517`, 40 m). As 7 células estão em duas linhas (x≈500 m com z de 50 a 450 m;
z≈150–250 m com x de 100 a 800 m), longe demais umas das outras para dois pinos de 40 m ou uma câmera parada. Logo **o jogador ou
a câmera andou por esses pontos durante a tela de carregamento**. Quem moveu **não está confirmado**: pode ser o jogo ou o
próprio roteiro de teste da RODADA_b19 (o log é dela). O patch C existe para responder isso em uma rodada (`bash rodada.sh C`).

**Rodada de medida** — `rodada.sh` (nunca rodou; sintaxe conferida com `bash -n`). Um setor (onde o save põe o jogador: Vila,
célula `0_1`), ≤ 10 min cada, guarda a cada 5 s que sai do Play a 6,5 GB livres ou com `.PARAR_MEMORIA`, amostras gravadas na
hora, retomada por `medidas/feito.txt`, save copiado antes e md5 conferido ao sair. Reiniciar o editor entre rodadas.

```
bash rodada.sh base        # editor parado, 30 s
bash rodada.sh A           # um Play: 240 s sem limpeza por tempo + 240 s com (patch A aplicado)
bash rodada.sh B antes     # entrada com todos os empinadores, 120 s
bash rodada.sh B depois    # entrada com raio de 150 m (patch B aplicado), 120 s
bash rodada.sh C           # diagnóstico ligado antes de entrar na cidade (patch C aplicado)
```

Limite da rodada A: "antes" e "depois" no mesmo Play — o segundo trecho herda o que o primeiro acumulou. O que se compara é a
inclinação (MB por minuto) de cada trecho, não o total.

## 10. Arquivos

- `production/pedidos-2026-11-23/p10_memoria_play/RELATORIO.md`
- `production/qa/bugs/BUG-P10-2026-11-23.md`
- `tools/ue/rs/p10_mem.cs`, `tools/ue/rs/p10_leve.cs`
- `tools/pedidos_2026-11-23/p10_memoria_play/`: `aplicar.py`, `provar.py`, `prova.txt`, `patches/TesteLeve.cs`, `rodada.sh`,
  `compilar_seco.py`, `medir_setor.py`, `medidas/setores_disco.txt`, `.gitignore` (ignora `seco/`, `ensaio/` e o índice de GUIDs)

Nada aplicado no jogo.
