# Item 06 — Roupas do Aleatório (lote 02/12/2026)

## Pedido (frase do Eduardo)
"ta dando a impressao de que as roupas q ta tendo ali no modo aleatorio sao roupas q nao tem ali pra escolher ... tem peças q
depois eu vou procurar na loja quando to jogando e nao existe ate mesmo aqui no modo de criaçao nao tem"

Aprovado: o Aleatório sorteia SÓ peças que existem no catálogo do espelho E na loja (mesma fonte); listar as peças que o Aleatório
usava e que não estão no catálogo, para ele decidir.

## O que vi no material (`videos/roupas/`, folhas 1–3 e quadros q_0022, q_0044)
- Tela "O espelho" (menu único com Corpo/Pele/Cabelo/Rosto/Roupas). Cada clique no Aleatório veste um conjunto: moletom vermelho e
  branco + calça (q_0022, corpo Menino/Médio), blazer cinza + saia preta (q_0044, Menina/Forte), top amarelo + calça laranja, jaqueta
  verde/laranja + calça laranja-marrom etc.
- Na folha 3 ele abre Roupas › Calças depois de sortear corpos de menina: o botão **"Masculino" continua amarelo**, mas a grade já
  mostra as calças femininas (rosa/lilás) — a grade e o botão estavam dizendo coisas diferentes.
- Ele procurou nas abas Camisetas, Chapéus e Calças.

## Causa (onde procurei: `Scripts/Demo/CriacaoGenies.cs`, `Scripts/AvatarProprio/CatalogoAvatar.cs`, `Scripts/Demo/EstadoDemo.cs`,
`Scripts/Demo/Inventario.cs`, `Resources/AvatarProprio/Catalogo.asset`)
1. **Filtro diferente da grade** — `CriacaoGenies.cs` (antes, linha 1024): no espelho o Aleatório filtrava as roupas por
   `Publico.NaAba(x.publico, m.Masculino)` (corpo sorteado), enquanto a grade filtra por `NaAbaPublico` = a aba Masculino/Feminino
   *escolhida* (`abaPublicoEscolhida`). Com a aba escolhida diferente do corpo sorteado, ele vestia peça que a aba mostrada não tem.
2. **Sub-abas velhas depois do sorteio** — `Aleatorio()` terminava em `Preencher()` (só a grade); o botão Masculino/Feminino e as
   categorias (ex.: "Saias") ficavam os de ANTES do sorteio. É o "Masculino" amarelo com peças femininas do vídeo.
3. **Loja ≠ espelho** — a Reelo Wear vende só `precoLoja > 0` (`EstadoDemo.AdicionarPecasAvatar`, linha 359) e o espelho mostra só
   `noCatalogo = 1` (`CatalogoAvatar.Lista`, linha 95). Das 94 peças sorteáveis do espelho, **só 3 estão à venda na loja**. Por isso
   ele não acha na loja o que o Aleatório vestiu (decisão de 30/10 dele: peça por peça "loja, guarda-roupa ou os dois").

Conferi no catálogo: o Aleatório **nunca** usou peça fora do catálogo do espelho (`cat.Lista` já exigia `noCatalogo`); o que sumia
era por causa da aba (1 e 2). Peças de loja-só e de NPC não entram no sorteio.

## O que fiz — 1) Aleatório (`CriacaoGenies.cs`, edição mínima)
- Nova função `PecasDaGrade(cat, categoria)` = `cat.Lista(TipoPeca.Roupa, categoria).Where(NaAbaPublico)` — **fonte única**: a grade
  (PreencherAsync), as sub-abas (SubAbas) e o Aleatório usam ela. O Aleatório não tem mais filtro próprio.
- No espelho (corpo sorteado junto), o Aleatório põe a aba Masculino/Feminino de volta a seguir o corpo (`abaPublicoEscolhida = null`)
  antes de sortear — a grade abre exatamente na aba de onde as peças saíram. No guarda-roupa (só roupas) vale a aba que estiver aberta.
- No fim do sorteio `MudarAba(aba)` em vez de `Preencher()`: refaz botão Masculino/Feminino, categorias e grade.
- Corpo, cores, cabelo, vagas e guarda-roupa não mudaram.


## O que fiz — 2) Loja: toda peça do espelho/Aleatório à venda na Reelo Wear (decisão do coordenador, 02/12)
A primeira entrega deixou a loja para o Eduardo decidir, porque o critério "espelho E loja" ao pé da letra sobrava só 3 peças
(todas masculinas, nenhum sapato). O coordenador decidiu pela queixa dele ("vou procurar na loja e não existe"): **toda peça que o
espelho/Aleatório usa passa a ser vendida na Reelo Wear**, na mesma categoria e no mesmo gênero da grade. Feito:
- `Resources/AvatarProprio/Catalogo.asset`: só o campo `precoLoja` das **91** peças de roupa do espelho que estavam com 0
  (diff: 91 linhas `precoLoja: 0` → preço; nada mais no arquivo). A loja do jogo já monta a Reelo Wear desse campo
  (`EstadoDemo.AdicionarPecasAvatar`: `precoLoja > 0`, `parte = e.categoria`, `publico = e.publico`), então categoria e gênero são os
  mesmos da grade. Sem moeda nova, sem tela nova, sem código novo na loja.
- Preços = os níveis que a loja já cobra pela mesma categoria (moda dos preços atuais): camiseta **60**, moletom **90**, jaqueta **90**,
  calça **80**, bermuda/short **60**, saia **60**, tênis/bota **120**, chinelo/slide/pantufa **40** (como os chinelos Tenis_T5/T6).
  Contagem: 60 RC × 40, 80 RC × 17, 90 RC × 19, 120 RC × 13, 40 RC × 2.
- Servidor online `tools/online/servidor/modulo/dados/catalogo.json`: +91 itens com o mesmo id e o mesmo preço em Coins, no formato
  das peças da Reelo Wear que já estavam lá (`rubis 0, campo "", gratis false, trocavel true`).
  `bash testes/rodar_local.sh` → **530 de 530 conferências passaram**.
- Aplicador: `aplicar_loja.py` (simula sem `--aplicar`; cópias de antes em `antes/Catalogo_2026-12-02.asset` e
  `antes/catalogo_servidor_2026-12-02.json`).
- Lista completa peça por peça (nome · gênero · preço · arquivo): `lista_pecas.md` (gerada por `listar_pecas.py`):
  agora 94 de 94 sorteáveis estão no espelho E na loja; 0 de fora.
- Observação para o Eduardo (não mexi, só aviso): as peças antigas WardrobeGear_* têm nome em inglês no catálogo ("retro
  windbreaker", "vibe kicks"…) e é esse nome que aparece na loja.

## Arquivos (para o commit)
- Alterados: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/CriacaoGenies.cs`,
  `PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset` (só precoLoja; **o arquivo está fora do git
  (untracked)** — o coordenador decide se entra no commit), `tools/online/servidor/modulo/dados/catalogo.json`,
  `tools/pedidos_2026-12-02/COMBINADO.md` (anotação do item 06)
- Criados: `tools/pedidos_2026-12-02/06_roupas_aleatorio/` → `RELATORIO.md`, `listar_pecas.py`, `lista_pecas.md`,
  `conferir_aleatorio.py`, `aplicar_loja.py`, `antes/CriacaoGenies_2026-12-02.cs`, `antes/Catalogo_2026-12-02.asset`,
  `antes/catalogo_servidor_2026-12-02.json`; `tools/ue/rs/i06_conferir_loja.cs` (conferência no editor, só lê)
- Apagados: nenhum.

## Conferência contra regressão
- `git log` do CriacaoGenies.cs: correções de 03/11 (aviso quando o avatar carrega, passos isolados, sorteio respeita a etapa),
  31/10 (aba Masculino/Feminino) e 18/11 (menu único) — mantidas (não toquei nesse código).
- `python -I tools/pedidos_2026-12-02/06_roupas_aleatorio/conferir_aleatorio.py` prova **sorteáveis ⊆ grade e ⊆ loja**:
  código (Aleatório, grade e sub-abas usam `PecasDaGrade`; `MudarAba(aba)` após sortear; `CatalogoAvatar.Lista` = noCatalogo;
  `EstadoDemo.AdicionarPecasAvatar` com precoLoja/categoria/publico) + dados (cada uma das 94 peças sorteáveis com `precoLoja > 0`
  no Catalogo.asset e no catálogo do servidor com o mesmo preço). Resultado agora: APROVADO / APROVADO.
  Contra as cópias de antes (`PV06_CAT=antes/Catalogo_2026-12-02.asset PV06_SERV=antes/catalogo_servidor_2026-12-02.json`):
  REPROVADO, 182 falhas (91 fora da loja do jogo + 91 fora do servidor). Reprova se o defeito voltar.
- Compilação e editor (trava do Unity pega às 18:43 e solta às 18:43; editor já aberto por outro item, sem Play, não fechei):
  `so_play.cs` → `play=False compilando=False`; Editor.log desta sessão do editor: 14× "Tundra build success", 0× failed,
  **0 `error CS`** (última: `*** Tundra build success (5.15 seconds)`). Os erros do JogoSkate.cs das 16:16 (outro item) não
  existem mais. `tools/ue/rs/i06_conferir_loja.cs` (reimporta o Catalogo.asset e lê, sem gravar) →
  `sorteaveis=94 fora_da_loja=0 precos[40x2 60x42 80x18 90x19 120x13] dirty=False`.
  `git status PipaVerse-Unity63/ProjectSettings` = nada alterado.

## Status
**APLICADO.** Aleatório = mesma fonte e mesma aba da grade do espelho (sub-abas refeitas após sortear), e as 94 peças que ele
pode sortear estão à venda na Reelo Wear (jogo e servidor online), na mesma categoria e gênero. Nada aguarda o Eduardo nesta parte
(a decisão da loja foi do coordenador). Quem testa no Play é ele.

## Resumo para o coordenador
- Causa: Aleatório filtrava roupa pelo corpo sorteado e a grade pela aba escolhida; após sortear, botão Masculino/Feminino e
  categorias não eram refeitos; e 91 das 94 peças sorteáveis do espelho não eram vendidas na Reelo Wear.
- CriacaoGenies.cs: `PecasDaGrade` = fonte única (grade, sub-abas, Aleatório); aba segue o corpo no sorteio; `MudarAba(aba)` no fim.
- Catalogo.asset: precoLoja nas 91 peças (camiseta 60, moletom/jaqueta 90, calça 80, bermuda/saia 60, tênis 120, chinelo 40).
- Servidor: +91 itens no catalogo.json; rodar_local.sh 530/530.
- conferir_aleatorio.py: sorteáveis ⊆ grade ⊆ loja (jogo+servidor) APROVADO; contra antes/ REPROVADO (182).
- Compilação 0 error CS; editor: 94 sorteáveis, 0 fora da loja. Catalogo.asset é untracked no git (decidir no commit).
- Travas soltas (arquivos e Unity). Status: APLICADO.

