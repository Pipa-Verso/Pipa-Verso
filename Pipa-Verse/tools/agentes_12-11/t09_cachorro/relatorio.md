# t09 — "Textura do cachorro ta bugada." (12/11/2026)

**Pedido do Eduardo:** "Textura do cachorro ta bugada." A foto (`tools/agentes_12-11/imagens/t09_cachorro.png`) mostra um cachorro
correndo no campo da Praça do Vento, preto e cheio de manchas prateadas/azuladas picotadas.

## Qual cachorro é
É o **cachorro_animado** (`Assets/PipaVerse/Personagens/cachorro_animado/cachorro_animado.gltf`), o modelo do campo `Jogo.cachorro`.
Dele nascem o cão da Praça do Vento (`Missao.cs:213`), o do mandado (Cap. 1, `JogoCapitulo1.cs:423`) e o da Dona Cida
(Diárias, quinta-feira, `JogoDiarias.cs:411`). Os 5 cães de rua do kit Bublisher (chihuahua, corgi, cur, germanshepherd, pug:
AnimaisCidade, PovoarCidade, PovoarArena/CaoDoDono, NoiteCidade, CaoAtras) **não** tinham defeito.

Onde procurei: os scripts dos cães (AnimaisCidade, PovoarCidade, CaesPovoar, NoiteCidade, Perseguicao/*, Demo/Cachorro),
o `Caes_URP.mat`, as texturas do kit e do cachorro_animado no projeto e na cópia `PipaVerse-Web`, e **dentro da build**
(UnityPy em `resources.assets` e no pacote `cidadenucleo_scenes_reelocity`). Material, texturas e malha da build estão
íntegros. O defeito acontece em tempo de execução.

## Causa
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/StreamingSetores.cs:489`, em `SoltarModelosDoJogo()`. Esse código só roda na
build (`#if !UNITY_EDITOR`). Na limpeza de memória ele colocava o prefab `Jogo.cachorro` na lista de "moldes" e dava
`Resources.UnloadAsset` na malha e nas 3 texturas dele quando nenhum cão estava em cena. O log da build mostra a ordem:
`[Memoria] modelos do Jogo ... de volta ao disco` vem **antes** de a missão criar o cão (`Player-prev.log:438` e depois `:443`).
O cão criado depois disso usa a malha e as texturas relidas, e elas saem erradas: corpo preto com manchas prateadas, igual à foto.

**Reproduzi no Play do editor:** repeti a mesma descarga (`tools/ue/rs/t09_soltar.cs`) e criei o cão em seguida. Ele ficou
idêntico ao da foto do Eduardo.

## O que fiz
Uma edição mínima em `StreamingSetores.cs`: o `Jogo.cachorro` saiu da lista. Ficou um comentário no lugar da linha
`prefabs.Add(jogo.cachorro.prefab)`. Os `jogaveis` e `acessorios` continuam sendo soltos como antes. O custo de memória é
desprezível: 3 texturas de 1024 em BC7 mais 1 malha de 16 mil vértices.

- Antes de editar: trava `travas/StreamingSetores`, cópia em `antes/StreamingSetores.cs`, editor fora do Play.
- Depois: compilou com **0 `error CS`** no Editor.log. Versão nova copiada em `StreamingSetores_novo.cs`.

## Medição (região do cachorro_animado na foto da vitrine, sem a grama)
| situação | RGB médio | pixels azulados/prateados (B>R) |
|---|---|---|
| antes, sem descarga (editor) | 123/88/48 | 0,5 % |
| **com a descarga da build** (defeito) | 86/91/77 | **33,9 %** |
| **depois**, com a limpeza corrigida | 132/91/49 | **0,3 %** |

## Prints no Play (vitrine com os 6 cães: 5 raças do kit + cachorro_animado, Praça do Vento, 3 m e 1,6 m)
- Antes, sem descarga, todos os cães certos no editor: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t09_cachorro\fotos\t09_antes_vitrine_3m.png`
- **Defeito reproduzido**, cão preto e prateado: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t09_cachorro\fotos\t09_teste_soltar_editor.png`
- O defeito de perto: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t09_cachorro\fotos\t09_antes_cachorro_animado_perto.png`
- **Depois**, limpeza corrigida rodada no Play (soltou 11 malhas e 16 texturas; textura do cachorro solta = False), os 6 cães certos:
  `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t09_cachorro\fotos\t09_depois_vitrine_3m.png`
- Depois, de perto:
  - `...\fotos\t09_depois_cachorro_animado_perto.png`
  - `...\fotos\t09_depois_cur_perto.png` (pug, pastor, cur, corgi e chihuahua)
  - `...\fotos\t09_depois_chihuahua_perto.png`

No editor, o código original não compila (`#if !UNITY_EDITOR`). Por isso a prova "depois" usa uma cópia fiel da função já
corrigida (`tools/ue/rs/t09_soltar_novo.cs`), rodada no Play antes de criar os cães. Na build, a correção vale a partir da
próxima build: a cópia `PipaVerse-Web` recebe o .cs pelo `sincronizar`.

## Arquivos alterados
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/StreamingSetores.cs`, linha 489 (backup em `antes/StreamingSetores.cs`).
- Scripts de teste, só leitura ou só objetos de Play, nada gravado na cena:
  - `tools/ue/rs/t09_caes_info.cs`, `t09_ler_mats.cs`, `t09_vitrine.cs`, `t09_perto_tpl.cs`, `t09_olhar_tpl.cs`
  - `t09_soltar.cs`, `t09_soltar_novo.cs`, `t09_mouse.cs`, `t09_mat_vitrine.cs`
- O save foi devolvido e conferido com `cmp`: `jogador.json` e `.bak` iguais.

## Avisos ao coordenador
- **Mesmo risco em outros itens:** `jogaveis` e `acessorios` (mochila, boné, chapéu) continuam na limpeza. Se algum deles for
  instanciado depois dela (vestir mochila ou boné na build), pode sair com o mesmo defeito. Vale conferir na próxima build.
- ProjectSettings já estava modificado no working tree e não fui eu:
  - QualitySettings `antiAliasing 4→0`
  - VersionControlSettings `m_Mode`
  - ProjectSettings.asset (+227 linhas), NavMeshAreas, TimelineSettings
  Não reverti porque pode ser de outro agente (t36?). Confira antes de commitar.
- A trava do Unity:
  - ficou com o t14 de 11:05 a cerca de 12:00 (editor travado e reiniciado);
  - peguei às 12:18, mas a cidade levou 12 min para carregar por causa da build rodando no mesmo disco;
  - soltei às 12:55.

**Status: FEITO E VISTO NO PLAY.** O defeito foi reproduzido e a correção confirmada no editor. Na build, vale a partir da próxima build.

## Fase B (22:00) — veredito: PASSOU (já visto no Play antes; evidência e relatório conferidos)
- Código: o `StreamingSetores.cs` em Assets é idêntico ao `StreamingSetores_novo.cs` (`diff` vazio). A linha 489 é o comentário do t09:
  o `Jogo.cachorro` não entra mais na descarga.
- Fotos conferidas:
  - `fotos/t09_teste_soltar_editor.png`: defeito reproduzido (cachorro_animado preto/prateado, igual à foto dele);
  - `fotos/t09_depois_vitrine_3m.png`: os 6 cães com a textura certa (cachorro_animado marrom, com coleira);
  - `t09_depois_cachorro_animado_perto.png`: fica meio tapada pela mochila do jogador, mas a cor está certa.

  Medida dos pixels azulados: 33,9 % com o defeito → 0,3 % depois.
- Ressalva: a correção só atua na build (`#if !UNITY_EDITOR`). No editor ela foi provada com a cópia fiel `t09_soltar_novo.cs`. Falta
  confirmar na próxima build que o Eduardo pedir. Sem rodada 2.
