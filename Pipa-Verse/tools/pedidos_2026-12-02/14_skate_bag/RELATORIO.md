# Item 14 — skate na bag + roda a pé (02/12/2026)

## Pedido (frase dele)
"depois q pega o skate quero q ele fique na bag ou ficar ali tipo na rodinha de skil quando to ape pra eu selecionar ele pra poder equipar"

## O que vi no material
`imagens/item08_habilidades_ape.png`: a pé, ao lado do skate, com o aviso "E  subir no skate · Z  pegar o skate". O círculo verde
fica em cima/à esquerda do minimapa: é o lugar do arco de 4 círculos das manobras (`UI/BarraManobras.cs`), que hoje só aparece de
bike, de skate ou empinando.

## Causa (onde estava)
- `SkateCarregar.cs` (Update, estado Pegando): no fim do clipe aprovado de pegar o skate ia SEMPRE para a mão (estado Carregando).
  Não havia "skate na bag" (`EstadoSkate.onde` só tinha casa/rua/loja).
- `JogoManobras.ModoManobras()`: a barra só tinha os modos bike/skate/pipa; a pé devolvia null (barra escondida).
- Procurei: `Scripts/JogoDemo.cs` (aviso do Z e do E), `SkateCarregar.cs`, `JogoSkate.cs`, `JogoEquipamento.cs` (marcador do mapa),
  `JogoManobras.cs`, `UI/BarraManobras.cs`, `Demo/Inventario*.cs`, `Historia/LojaSkate.cs`, `Demo/EstadoDemo.cs`, `Entrada.cs`,
  `Mundo/VidaNpc.cs` (Q falar), memória pipa-verse-manobras-hud / esportes-rodas.

## O que fiz (alterando o que já existe, sem sistema paralelo)
1. **Pegou (Z) o SEU skate = ele vai para a bag.** O clipe de pegar aprovado toca inteiro; no último quadro o skate some da mão
   (`SkateCarregar.GuardarNaBag`) e o save marca `estado.skate.onde = "bag"`. O skate fica desativado (fora de `Skateboard.Todos`:
   ninguém sobe nem pega) e o ícone "Meu skate" sai do mapa. Aviso: "Skate guardado na bag. Para equipar: tecla R ou a bag (Enter)."
   Skates públicos do mapa continuam indo para a mão, como antes (não são do jogador; não podem duplicar).
2. **Bag:** nos Itens aparece o cartão **"Meu skate"** (prévia com a estampa/cores/peças dele) com o botão **Equipar**.
3. **Roda a pé:** a MESMA barra das manobras ganhou o modo `"ape"`. A pé, com o skate na bag, aparece o arco em cima do minimapa
   com o ícone do skate (novo `Resources/Manobras/ape_skate.png`, mesmo estilo dos ícones das manobras). O skate entra sozinho na 1ª
   vaga livre na ordem **R, T, Q, E** (R e T não têm uso a pé). Aviso do arco a pé: "Roda a pé: itens da sua bag (Enter)".
4. **Equipar** (tecla da roda ou botão da bag): o skate sai da bag no chão embaixo do jogador, virado para onde ele olha, e o jogador
   já sobe (o mesmo `Skate.AlternarMontar` do E). Só a pé no chão, na rua (dentro de loja/casa, de bike, com pipa no ar ou com algo na
   mão diz o motivo e não equipa).
5. Cuidados: a pé `EsporteTeclas.Manobras` continua falso (o "Q falar" dos moradores e o J/K da luta não mudam); perto de um
   interativo/skate/bike o E continua sendo "ação" e não a vaga; vaga vazia a pé sem nada para pôr não abre nada; Enter a pé abre a
   bag normal (Itens); "Retirar meu skate" da Reelo Skate responde "Seu skate está na sua bag."; save antigo carrega normal
   (`vagasApe` nasce com 4 vagas vazias). Ao carregar um save com o skate na bag, ele continua na bag.
6. **Item 08 (provocações):** combinado em `COMBINADO.md` — usa a mesma lista `estado.vagasApe` e as funções `ColecaoApe /
   DadosNaRoda / ExecutarNaRoda` (região "roda a pé" de JogoManobras.cs), ícones `Resources/Manobras/ape_<id>.png`.

## Arquivos (para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/SkateCarregar.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoSkate.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoManobras.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoEquipamento.cs` (só a linha `skateVisivel`; o arquivo tem também mudança do item 07)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/UI/BarraManobras.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Inventario.cs` (2 linhas)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/InventarioManobrasBag.cs` (1 linha)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/EstadoDemo.cs` (campo `vagasApe`)
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção do item 14)
Criados:
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/InventarioSkateBag.cs` (+ `.meta` gerado pelo Unity)
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/Manobras/ape_skate.png` + `.meta`
- `tools/pedidos_2026-12-02/14_skate_bag/` (RELATORIO.md, icone_ape_skate.py, conferir_item14.py, antes/*.cs)
Apagados: nenhum. Skate.cs NÃO foi tocado.

## Conferência contra regressão
- `python -I tools/pedidos_2026-12-02/14_skate_bag/conferir_item14.py` → APROVADO (14 ganchos); reprova se algum sumir.
- `git log` dos arquivos: correções antigas preservadas (T28 E/F das vagas, 20/10 vagas por tecla, 03/11 marcadores do mapa,
  16/10 animações de pegar/carregar/largar aprovadas — nenhuma animação mudou).
- Cópias de antes: `antes/*_antes_0212.cs`.

## Compilação
- O editor aberto (o do item 16) fez um refresh com TODAS as mudanças do item 14 já gravadas: o Editor.log lista
  `Assets/PipaVerse/Scripts/Demo/InventarioSkateBag.cs` entre os arquivos compilados, importou `Resources/Manobras/ape_skate.png`
  (Guid dcf6623f…) e mostra "Asset File Changes: new=2, changed=10". Nessa compilação **0 error CS nos arquivos do item 14**.
  Os únicos erros foram 2 em `Pipa.cs(570,13)` e `Pipa.cs(573,62)` (`SegurarAvoadaNaCidade` / `PousoNaCidade`), código do item 07
  que estava no meio do trabalho (as duas funções agora estão no `PipaNaCidade.cs` novo dele).
- `InventarioSkateBag.cs.meta` foi gerado pelo Unity.
- Peguei a trava do Unity às 16:38: `rs.sh so_play.cs` → `play=False compilando=False`. Mas `tools/.PARAR_MEMORIA` estava
  ligado (16:24, livre 7,3 GB, commit 87%): soltei a trava na hora, como mandam as regras, sem forçar recompilação. Esperei até
  16:45 e ele continuava ligado. Nada foi para o Play. `git status ProjectSettings`: nada alterado.
- Para o coordenador: o item 16 ficou com a trava do Unity das 16:07 às ~16:38 (mais que os 10 min das regras). Falta uma
  recompilação geral limpa depois que o item 07 fechar o Pipa.cs e a memória liberar.

## Status
APLICADO. O código está gravado e conferido (conferir_item14.py APROVADO). Na compilação do editor: 0 error CS nos arquivos do item 14.
Recompilação geral limpa ainda PENDENTE: tem 2 erros do item 07 no Pipa.cs e o .PARAR_MEMORIA está ligado. Quem testa no Play é o Eduardo.

## Resumo para o coordenador (≤ 12 linhas)
1. Z no skate do jogador: toca o clipe de pegar já aprovado e o skate vai para a bag (save `skate.onde="bag"`, some do mapa).
2. Skate público continua indo para a mão, como antes (não duplica).
3. Bag › Itens: cartão "Meu skate" com o botão Equipar. O skate sai no chão sob o jogador e ele já sobe.
4. Roda a pé = a MESMA BarraManobras (modo "ape"). O skate entra sozinho na tecla R (ordem R, T, Q, E). Ícone novo `ape_skate.png`.
5. A pé o Q falar e o J/K da luta continuam. Perto de interativo/skate/bike o E continua sendo ação.
6. Item 08 combinado no COMBINADO.md: mesma lista `estado.vagasApe` e ColecaoApe/DadosNaRoda/ExecutarNaRoda.
7. Arquivos: SkateCarregar, JogoSkate, JogoManobras, JogoEquipamento (1 linha), UI/BarraManobras, Demo/Inventario (2 linhas),
   Demo/InventarioManobrasBag (1 linha), Demo/EstadoDemo; novos: Demo/InventarioSkateBag.cs(+meta), Resources/Manobras/ape_skate.png(+meta).
8. Skate.cs não foi tocado. Nenhuma animação mudou. Cópias de antes em 14_skate_bag/antes/.
9. Compilação do editor: 0 error CS meus. Faltam os 2 erros do Pipa.cs (item 07) e uma recompilação limpa (.PARAR_MEMORIA ligado).
10. O item 16 segurou a trava do Unity das 16:07 às ~16:38.
