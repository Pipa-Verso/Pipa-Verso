# Item 08 — Provocações a pé (roda a pé) — 02/12/2026

**Pedido do Eduardo (verbatim):** "cade as habilidade de quando ta ape? tinha q ter as cenas de provocaçao e nao tem nehuma, como as
dancinhas, mostrar lingua e tal que nem tem em outros jogos."

**Decisão do coordenador (02/12):**
- Entra o lote 1: língua de fora com "orelhas de burro", passinho, "Vem!", rir apontando, bater no peito, tô nem aí, sambinha e "Cadê?".
- Teclas Q/E/R/T na roda a pé. Q e E só viram provocação quando não há morador nem interação perto.
- A roda é a mesma do item 14 (modo "ape", `estado.vagasApe`, skate na R).
- Com mais de 4 provocações, a escolha é na bag. São de graça.
- As animações são do coordenador, feitas à mão no Blender. Eu fiz SÓ o código. Não usei o Blender e não entrei em Play.

## Material e causa
- `imagens/item08_habilidades_ape.png`: a pé, não aparece o arco Q/E/R/T sobre o minimapa (de skate, bike ou pipa ele aparece).
- **Causa 1:** `JogoManobras.ModoManobras()` não tinha modo a pé. O item 14 criou o modo "ape" hoje, mas só para o skate da bag.
- **Causa 2 ("não tem nenhuma"):** o `Jogo.cs` (linhas 805–809 antes) tinha gestos nas teclas 1–9: acenar, falar, comemorar, frustrado,
  olhar, duvida, cumprimentar, espreguicar e indicar.
  - Nenhum desses clipes existe no avatar do jogador. Ele só carrega `Resources/AnimacoesJogadorGenies/` (`Avatar/AvatarJogador.cs:39`).
  - Sem o clipe, o `Personagem.Resolver` → `Classificar` devolvia `idle_peso`. Não aparecia nada, e o HUD também não mostrava essas teclas.
  - Esse bloco existia desde o commit 77bf09ba4 (importação).

## O que fiz (mesmo sistema de manobras/roda; nada paralelo)
1. **APAGADO** o bloco dos gestos 1–9 em `Jogo.cs` (o array `emotes`, o array de `Digit1–9` e o laço).
   - O campo `Jogador.emote` ficou, porque agora é ele que toca a provocação.
   - `JogoCenasLoja.cs:38` continua limpando esse campo.
2. **`Historia/RodaApe.cs` (novo, classe estática)** — o catálogo da roda a pé:
   - O skate da bag (`SkateNaRoda`, o mesmo do item 14, que saiu do JogoManobras).
   - As 8 provocações, com id = nome do clipe.
   - `Disponivel(id)` só é verdade se existir `Resources/AnimacoesJogadorGenies/<id>` (AnimationClip).
   - **Sem o clipe, a provocação não aparece na roda, nem no seletor, nem na bag.** A aba "Provocações" da bag também fica escondida.
     Hoje há 0 de 8 clipes, então o jogo fica exatamente como o item 14 deixou.
3. **`JogoManobras.cs`** (região "roda a pé" do item 14):
   - `ColecaoApe` recebe as provocações que já têm clipe.
   - `DadosNaRoda => RodaApe.De`.
   - `ExecutarNaRoda` chama `Provocar(id)`, que é novo:
     - põe `jogador.emote = id`;
     - a mesma tecla de novo interrompe;
     - andando ou no ar, mostra o aviso "Pare para provocar.".
   - O aro da vaga enche com o progresso do clipe.
   - **Q:** a pé, perto de um morador que ouve o "Q falar", a roda não usa o Q. Para isso li o aviso novo `VidaNpc.MoradorOuveQ`.
   - **E:** perto de skate, bike ou interação, o E continua sendo "interagir". É a regra `EDaInteracao("ape")` do item 14, que não mudei.
   - A pé, `EsporteTeclas.Manobras` continua falso.
4. **`Mundo/VidaNpc.cs`:** só a leitura estática `MoradorOuveQ`. A regra do "Q falar" não mudou.
5. **`Jogador.cs`** (bloco `emote`, 1 linha): a provocação toca UMA vez e acaba no fim do clipe, mesmo que o clipe esteja marcado como laço.
   - Sem clipe de verdade, acaba na hora.
   - Continua parando se o jogador andar, pular ou soltar a pipa, como antes.
6. **Bag:**
   - `Demo/InventarioManobrasBag.cs`: aba nova "Provocações" (`m_ape`), só quando há provocação pronta.
     - Os cartões dão "Pôr na tecla", "Trocar" e "Tirar", grátis.
     - Gravam em `estado.vagasApe` e ficam locais (sem rota de servidor).
   - `Demo/Inventario.cs`: 4 lugares para o cartão `ape_prov`:
     - ícone da roda;
     - etiqueta "tecla X";
     - detalhe;
     - prévia vazia (não tem modelo 3D, assim não sobra a foto do cartão anterior).
7. **Ícones** `Resources/Manobras/ape_prov_<id>.png` (8 arquivos, com `.meta` sem compressão como o `ape_skate`):
   - mesmo estilo dos ícones de manobra: silhueta branca, 128 px;
   - gerador `08_provocacoes/icones_provocacoes.py`;
   - folha para conferir em `08_provocacoes/previa_icones/folha.png`.

## CLIPES QUE O COORDENADOR TEM DE EXPORTAR
Cada um vai como **AnimationClip Humanoid** (como os outros de `AnimacoesJogadorGenies`, rig Genies do jogador), com o nome exato:
| id / nome do clipe | Arquivo | Provocação |
|---|---|---|
| `prov_lingua` | `Assets/PipaVerse/Resources/AnimacoesJogadorGenies/prov_lingua.anim` | Língua de fora + orelhas de burro (a língua precisa de forma no rosto) |
| `prov_passinho` | `.../AnimacoesJogadorGenies/prov_passinho.anim` | Passinho |
| `prov_vem` | `.../AnimacoesJogadorGenies/prov_vem.anim` | "Vem!" |
| `prov_rir_apontando` | `.../AnimacoesJogadorGenies/prov_rir_apontando.anim` | Rir apontando |
| `prov_bater_peito` | `.../AnimacoesJogadorGenies/prov_bater_peito.anim` | Bater no peito |
| `prov_nem_ai` | `.../AnimacoesJogadorGenies/prov_nem_ai.anim` | Tô nem aí |
| `prov_sambinha` | `.../AnimacoesJogadorGenies/prov_sambinha.anim` | Sambinha |
| `prov_cade` | `.../AnimacoesJogadorGenies/prov_cade.anim` | "Cadê?" |

- A duração do clipe é a duração da provocação. Ela toca uma vez e volta ao parado.
- Basta o arquivo existir para a provocação aparecer na roda e na bag. Não é preciso mexer em código.

**Por que não `Jogador.PoseCena`:**
- O `PoseCena` só lê poses calculadas `pose_*.json` (TextAsset, `PoseCalculadaGenies`).
- A pasta que o coordenador indicou, `AnimacoesJogadorGenies`, guarda AnimationClips. Esses clipes o avatar do jogador já toca pelo
  `Personagem.Tocar`, que é o caminho dos clipes aprovados dele (andar, idle, pular, pipa…).
- Por isso a provocação toca pelo `Jogador.emote` → `Personagem.Tocar`.

## Arquivos (para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs` (só o bloco 1–9 apagado; o arquivo tem também mudanças dos itens 07/10)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogador.cs` (1 linha no bloco `emote`; o arquivo tem também mudança do item 10)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoManobras.cs` (região "roda a pé"; o arquivo tem também a mudança do item 14)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/VidaNpc.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/InventarioManobrasBag.cs` (também tem 1 linha do item 14)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Inventario.cs` (também tem 2 linhas do item 14)
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção do item 08)

Criados:
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Historia/RodaApe.cs` (+ `.meta` gerado pelo Unity)
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/Manobras/ape_prov_{lingua,passinho,vem,rir_apontando,bater_peito,nem_ai,sambinha,cade}.png` + `.meta` (16 arquivos)
- `tools/ue/rs/item08_compilar.cs`
- `tools/pedidos_2026-12-02/08_provocacoes/`: RELATORIO.md, icones_provocacoes.py, conferir_item08.py, previa_icones/ e antes/*_antes_0212.cs

Apagados: nenhum arquivo. Apagado só o bloco de código dos gestos 1–9 no `Jogo.cs`.

## Conferência contra regressão
`python -I tools/pedidos_2026-12-02/08_provocacoes/conferir_item08.py` → **APROVADO**, com 25 verificações. Ele reprova se:
- o bloco dos gestos 1–9 voltar;
- uma provocação puder aparecer sem o clipe;
- a pé, perto de morador, o Q deixar de ser "falar";
- com "E ação" na tela, o E deixar de ser "interagir";
- `EsporteTeclas.Manobras` tirar o "Q falar" a pé;
- bike, skate ou pipa deixarem de ganhar da roda a pé;
- faltar algum ícone ou `.meta`;
- o skate do item 14 sair da roda.

`conferir_item14.py` continua **APROVADO**. Cópias de antes em `08_provocacoes/antes/`.

## Compilação
- Trava do Unity das 18:27 às ~18:31, fora do Play (`so_play.cs` → `play=False compilando=False`).
- Rodei `tools/ue/rs/item08_compilar.cs` (Refresh + ImportAsset dos 7 scripts).
  - CompileScripts levou 51,4 s.
  - Desde o pedido há **0 `error CS`** no Editor.log, e também no log inteiro.
  - O `Library/ScriptAssemblies/Assembly-CSharp.dll` das 18:29 já tem `RodaApe` e `MoradorOuveQ`.
- O `.meta` do `RodaApe.cs` foi gerado pelo Unity.
- `git status ProjectSettings`: nada mudou. Trava solta. Não fechei o Unity: o coordenador fecha.
- Não tirei prints: nada do item aparece no jogo até os clipes existirem.

## Status
**APLICADO (código).** As provocações aparecem sozinhas quando os clipes `prov_*.anim` forem exportados. Sem os clipes, nada muda no
jogo. Quem testa no Play é o Eduardo.

## Resumo para o coordenador (item 08 — APLICADO, código)
1. Gestos 1–9 sem clipe APAGADOS do `Jogo.cs`. Era por eles que o Eduardo via "nenhuma": todos caíam em idle_peso.
2. As 8 provocações (`Historia/RodaApe.cs`) estão na MESMA roda a pé do item 14 (modo "ape", `estado.vagasApe`) e na bag
   (aba "Provocações"). São grátis.
3. Cada provocação toca `Resources/AnimacoesJogadorGenies/prov_<id>.anim` (Humanoid) pelo `Personagem` do jogador (`Jogador.emote`), uma vez.
4. **Exportar:** `prov_lingua`, `prov_passinho`, `prov_vem`, `prov_rir_apontando`, `prov_bater_peito`, `prov_nem_ai`, `prov_sambinha`, `prov_cade`.
5. Sem o clipe, a provocação não aparece (hoje 0/8). Com o arquivo no lugar, ela aparece sozinha, sem mexer em código.
6. Q e E a pé: perto de morador o Q é "falar"; com "E ação" o E é "interagir". O skate continua na R.
7. Ícones `Resources/Manobras/ape_prov_*.png` (8 + .meta), gerador `icones_provocacoes.py`.
8. `conferir_item08.py` APROVADO (25 verificações). `conferir_item14.py` continua APROVADO.
9. Compilou com 0 error CS (dll das 18:29). ProjectSettings sem mudança. Travas soltas.
10. Desvio do pedido: não usei `PoseCena`, porque ele só lê `pose_*.json` e a pasta indicada guarda AnimationClips. Explicado acima.
