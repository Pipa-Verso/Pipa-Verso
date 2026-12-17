# CQ do pedido de 11/12/2026: Etapa 1 (fotos + código, sem Unity)

Feito pelo CONTROLE DE QUALIDADE. Só conferi: nada foi corrigido e nenhum `.cs` foi tocado.
Comparei as fotos do Eduardo (`fotos/imgNN.png`) com as provas do corretor (`production/qa/evidence/pedido-2026-12-11/`) e li o diff dos commits `fa229b950`, `85060f71e` e `04cd6eab6`.
Os vereditos abaixo são **preliminares**. O veredito final sai depois do Play (Etapa 2).

## A. Defeitos de código (confirmados lendo o código)

### A0. O commit `fa229b950` não compila (todos os itens de código)
- **Arquivo**: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoEquipamento.cs`, linhas 267–276, na versão do commit (`git show fa229b950:.../JogoEquipamento.cs`).
- **Trecho gravado**:
  ```
  Color CorPipaEquipada()
  /// <summary>11/12/2026 (item 3): laços da corrente da rabiola ...
  static int LacosRabiola(ItemEq p) => p == null ? 21 : ...;

  {
      var p = Equip.PipaEquipada(estado.equip);
  ```
  O método `LacosRabiola` ficou entre a assinatura de `CorPipaEquipada()` e o `{` dela.
- **Erro**: são estes os erros que o compilador C# dá para esse trecho. Não rodei o compilador nesse commit.
  - `error CS1002: ; expected`, na linha de `Color CorPipaEquipada()`.
  - `error CS0501: 'Jogo.CorPipaEquipada()' must declare a body because it is not marked abstract, extern, or partial`.
  - `error CS1519: Invalid token '{' in class, record, struct, or interface member declaration`. É o `{` órfão que vem depois de `LacosRabiola`.
- **Situação**: a cópia de trabalho (não gravada) já corrige isso. Mas ela está misturada com mudanças de 07/12 que também não foram gravadas: `PerderLinha`, `CobrarPerdaDoCorte`, `nivelLinha`. Quem fizer checkout do commit leva um projeto que não compila.
- **O que mudar**: gravar `LacosRabiola` fora de `CorPipaEquipada()` (antes da assinatura ou depois do `}` dela) e fazer um commit que compile sozinho. Conferir com `git stash` / checkout limpo e 0 `error CS` no Editor.log.

### A0b. Item 18 no commit gravado
- **Arquivo**: `JogoEquipamento.cs`, linha 324, no commit.
- **Erro**: `AtualizarMarcasPoste()` é chamado depois de `if (!pipaCaida) return;`. Com isso o marcador da pipa presa só é refeito quando há uma pipa caída no chão. A cópia de trabalho põe a chamada antes do `return`, mas isso não foi gravado.
- **O que mudar**: chamar `AtualizarMarcasPoste()` antes de `if (!pipaCaida) return;` e gravar.

### A1. Item 3: rabiola na loja → REPROVADO
1. **A rabiola comprada não vai para a pipa.**
   - Em `Demo/Inventario.cs` (~377, `Novos(l,"rabiola")`), a compra cria uma peça solta na bag.
   - Para pôr na pipa é preciso equipar outra pipa (`Historia/Equipamento.cs:443`), desmontar e montar de novo (`Montar`, `Equipamento.cs:422`).
   - Ao remontar nasce uma pipa com `uid` novo (`Equipamento.cs:432`) e se perdem a skin e o tamanho comprado.
   - **Mudar**: comprar a rabiola deve trocar/pôr a rabiola na pipa equipada (ou oferecer "pôr na pipa"), mantendo uid, skin e tamanho.
2. **"Aumentar" não muda nada nas pipas-modelo que têm cauda própria.**
   - Em `JogoEquipamento.cs:218`, `pipa.tail = !PipasModelos.TemCauda(...)`.
   - O bônus de firmeza no vento só existe em `AplicarPipaConstruida` (`JogoEquipamento.cs:262`).
   - O jogador paga 50 RC sem efeito.
   - **Mudar**: o tamanho tem de valer em toda pipa (ou a opção não aparece para a pipa em que não vale).
3. **Só vale para a pipa equipada.** Depois de "longa", o cartão some sem aviso (`RabiolaMaior("longa") == null`).
   - **Mudar**: mostrar "rabiola já no tamanho máximo".
4. **A aba sai do painel.**
   - Agora são 7 abas: `InventarioRodas.cs:27` e `:107`, com `20 + i*96`.
   - "Manobras" fica em x 596–684 num painel de 620 de largura. O comentário ainda diz "seis abas".
   - **Mudar**: caber as 7 abas no painel. Isto será conferido no Play.
5. **No online não fica salvo.**
   - O `ItemEq` do servidor (`tools/online/servidor/modulo/src/equip.ts:4-17`) não tem o campo `rabiola`, e a compra não tem rota no servidor.
   - **Mudar**: rota e campo no servidor.

### A2. Item 4: tem que jogar o réu → REPROVADO
- **Arquivo**: `JogoAparar.cs`, linhas 62–83, na cópia de trabalho.
  ```
  public void RecriarResgatesPoste() { ... CriarResgatePoste(item, null); }
  ...
  resgatesPoste[uid] = Interativos.Criar(..., presa != null ? "jogar o réu na pipa" : "resgatar a pipa", ..., () => {
      if (presa != null && presa.Enroscada && presa.PontoPreso.HasValue) { ... JogarReu(...); return; }
      ResgatarDoPoste(uid, presa); });
  ```
- **Erro**: depois de carregar o save, ir ao quarto e voltar, ou reabrir a cidade, `RecriarResgatesPoste` (chamado em `JogoDemo.cs:111`) cria o interativo com `presa == null`.
  - Aparece "E resgatar a pipa", que devolve a pipa **sem jogar o réu**.
  - O mesmo acontece se a pipa saiu do fio por outro motivo (`!presa.Enroscada`).
  - Se a pipa foi destruída pelo limite `PipasEnroscadas.MAXIMO = 8` (`PipasEnroscadas.cs:56`), o E joga o réu numa pipa invisível.
- **Mudar**:
  - Ao recarregar, recriar a pipa pendurada no fio (posição salva) para que o único resgate seja jogar o réu.
  - Apagar o caminho `ResgatarDoPoste` direto.

### A3. Item 17a: ícone de "Completar linha" → REPROVADO (parcial)
- O cartão e a prévia mostram a linha solta (`Demo/VitrinePrevia.cs:260` e `:327`).
- **Erro**: na cena 3D da loja, o avatar segura um **ROLINHO** quando o item é "completar".
  - `RolinhosLinha.EhRolinho(it)` também vale para "completar", então `PegadaNova` devolve "rolinho" e cria `RolinhosLinha.Criar(it.nivel)` (`JogoCenasLoja.cs:1030-1033` e `:1184-1189`).
  - A rotação de vista do rolinho também é aplicada (`VitrinePrevia.cs:699`).
- **Mudar**: "completar" usa a linha solta também na mão do avatar e na rotação.

### A4. Item 17b: sem limite por nível e rolinhos somam → REPROVADO
- **Correto**:
  - `InstalarLinha` soma os metros (`Historia/Equipamento.cs:399-405`);
  - `pipa.maxLine` vem dos metros reais (`JogoEquipamento.cs:207`);
  - o HUD usa `maxLine`.
- **Limites que ainda restam**:
  - `Historia/Equipamento.cs:481`: `CompletarLinha(...) { linha.metros = Capacidade(linha.nivel); }`. Uma linha somada de 150 m (nível 1) gasta até 30 m é "completada" para só 50 m.
  - `Demo/Inventario.cs:370-371`: "Completar linha (x/Capacidade m)" só aparece se `metros < Capacidade(nivel)`.
  - `Historia/Equipamento.cs:627`: a venda bloqueia por `metros < Capacidade(nivel)`.
  - `Historia/Equipamento.cs:403`: a soma rebaixa o nível da linha para o mais baixo. Isso não foi pedido.
  - Online (servidor com a regra antiga):
    - `tools/online/servidor/modulo/src/equip_montar.ts:87-88` recusa com "não cabe no carretel" (`EQ_CAPACIDADE`) e troca em vez de somar;
    - `equip_servicos.ts:217` completa pela capacidade.
  - `JogoRodaVila.cs:184` (`kite.maxLine = 50f`) e `JogoRodaVilaDuelo.cs:49`: 50 m fixos na roda da Vila.
- **Mudar**:
  - "Completar" volta ao total que o carretel tinha (soma dos rolinhos instalados), não à capacidade do nível.
  - Tirar `Capacidade` como teto.
  - Não rebaixar o nível.
  - Servidor com a mesma regra.

### A5. Item 18: pipa presa no mapa e no minimapa → preliminar OK no código da cópia de trabalho, mas REPROVADO no commit (A0/A0b)
- Funciona na cópia de trabalho:
  - aparece ao enroscar (`JogoAparar.cs:84`, `MarcarPipaNoPoste`);
  - fica presa no aro do minimapa (`fixoNoAro`);
  - some no resgate (`JogoAparar.cs:131`, `JogoReu.cs:296`).
- Ressalvas:
  - vale só para a pipa do **jogador**;
  - o marcador fica no pé do poste, não no lugar de jogar o réu.
- Depende do commit gravado correto (A0b). Será conferido no Play.

### A6. Item 7: placas → JSON corrigido; fontes fora
- Na cena não há placa de trânsito solta, e as placas vêm só de `Resources/GTA4/placas_transito.json` (`GTA4/Mundo/InstaladorPlacas.cs:38`). **Isso vale para a cidade inteira.**
- **Riscos**:
  - O gerador de origem não foi corrigido (`tools/sinalizacao/montar_json_unity.py` e `placas_plano.json`). Gerar de novo põe as placas de volta na rua.
  - A medição do corretor (`corretor/cen_placas.cs:33`) só chama de rua o que tem "asfalto"/"faixa" no nome do material. Rua de outro material (ex.: `R1_Concreto_aparente` na Laje Nova) passa como "não é rua".
- **Mudar**: corrigir o gerador (ou marcar o JSON como fonte). Vou medir de novo no Play/editor.
- **Prova do corretor**: `item07_depois` **não é o lugar da img05**. A img05 mostra uma curva junto do muro alto, com faixa de pedestre e uma placa na ponta do canteiro. A foto do corretor mostra um cruzamento junto de um gramado.

## B. Itens de cenário: veredito preliminar pelas fotos

| # | Foto do Eduardo | Prova do corretor | Mesmo lugar/ângulo? | Erro sumiu? | Defeito novo visto | Preliminar |
|---|---|---|---|---|---|---|
| 1 | img01 | item01_depois | lugar sim, ângulo mais de frente | sim: "E entrar em casa" na porta | skate solto na calçada, NPC na porta | provável OK (Play) |
| 2 | img02 | item02_depois_quarto / _entrou_pela_porta | quarto sim, ângulo outro | avatar aparece (com o avatar do save do editor; o do Eduardo é outro) | — | provável OK (Play com a entrada pela porta) |
| 5 | img03 (terraço da Laje Nova) | item05_depois | **NÃO**: foto num matagal, sem o terraço | não dá para ver; a correção não move a criança que está dentro do prédio (só replaneja a pipa / não solta) | — | **pendente / prova insuficiente** |
| 6 | img04 | item06_depois*, _escada_perto | parecido, não idêntico | escada reta, com paredes | pé do muro de arrimo serrilhado ao lado da calçada (item06_depois_escada, à esquerda) | provável OK; conferir serrilhado |
| 7 | img05 | item07_antes/_depois | **NÃO** é o mesmo lugar | não se vê o lugar da img05 | — | **REPROVADO como prova** (refazer no lugar da img05) |
| 8 | img06 | — | — | o corretor diz NÃO RESOLVIDO | — | **REPROVADO** (aguardar a 2ª volta) |
| 9 | img07 | item09_depois | lugar sim, câmera mais perto (a mancha da esquerda fica fora do quadro) | placa e faixa sumiram | entalhe/serrilhado na guia (x≈490–530 y≈340) e faixa cinza na base da porta de enrolar | pendente (Play no ângulo da img07) |
| 10 | img08 | item10_depois | **NÃO** (de frente; a do Eduardo é pela avenida, de lado) | não dá para afirmar que não pisca | o vidro virou painel bege opaco (não parece vidro) | **pendente / suspeito** |
| 11 | img09 | item11_depois | **NÃO** (outro cruzamento, outros prédios) | não se vê o lugar da img09 | — | pendente (medir árvores/postes) |
| 12 | img10 | item12_depois | câmera mais à frente | linha preta sumiu | rua sem calçada (asfalto direto na grama); triângulo escuro no canto inferior esquerdo | **pendente / suspeito** |
| 13 | img11 | item13_depois_como_img11 | perto | o corretor diz "não confirmado" | — | **REPROVADO** (aguardar a 2ª volta) |
| 14 | img12 | item14_depois / _aberta | **NÃO** é o ângulo da img12 | foto mostra 1 NPC ao longe; não dá para ver 4 afastados tirando relô | — | **pendente / prova insuficiente** |
| 15 | img13 | item15_depois | ângulo de fora da cerca, não da img13 | água presente | bordinhas claras na borda interna do lago (x≈380 e x≈1590) | provável OK; conferir a borda |
| 16 | img14 | item16_depois_saida_oeste | parecido | calçadas retas | cunha/triângulo escuro entre a calçada esquerda e o gramado (x≈460–800, y≈270–365) | **pendente / suspeito** |
| 18 | img15 | item18_* | — | ícone azul no aro do minimapa e no mapa grande (perto da borda) | — | código REPROVADO no commit (A0/A0b); Play |
| 19 | img16 | item19_depois / _contra_o_sol | — | fitas finas em 2 pipas; a foto "contra o sol" não mostra nenhuma pipa | — | pendente (Play com várias pipas, contra o sol) |

**Itens só de código (3, 4, 17a, 17b)**: REPROVADOS (seção A). Mesmo assim, vou repetir a ação no Play.

Próximo passo: esperar a trava "CQ pedido 11/12" em `tools/.trava_unity/dono.txt` para fazer a Etapa 2.
