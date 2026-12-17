# Item 4: o save sempre começa no quarto, o quarto fica acessível com marcador e o baú vira o inventário completo (só leitura)

Agente L04, lote 01/12/2026. Fase **só de leitura**: não abri o Unity nem o Blender e não corrigi nada. Só escrevi esta pasta.

## 1. O que ele pediu (frase dele)

> "Sempre que o jogador sair do jogo e abrir ele de novo em vez do save dele começar onde ele tava quero que ele comece no quarto
> dele, todo save vai levar ele ao quarto dele e não onde ele tava no mapa antes de fechar o jogo, o quarto deve sempre estar
> acessivel no jogo e com a marcação no mapa e no gps. No quarto dele precisa ter um báu também que vai ser o inventario completo
> onde ele vai poder guardar itens lá quando o inventario da mochila estiver cheio ou simplesmente ele querer guardar qualquer item lá."

O item 4 não tem vídeo. O pedido tem quatro partes:
- **4a.** "Continuar", ou abrir qualquer save, põe o jogador **dentro do quarto dele**.
- **4b.** O quarto pode ser visitado a qualquer momento depois disso.
- **4c.** O quarto tem marcador no mapa grande, no minimapa e na rota do GPS.
- **4d.** No quarto há um **baú** que é o **inventário completo**: guarda qualquer item, quando a mochila está cheia ou quando ele quiser.

## 2. Onde procurei

- O código em `PipaVerse-Unity63/Assets/PipaVerse/Scripts`:
  - save: `Demo/EstadoDemo.cs`, `Historia/EstadoCampanha.cs`
  - fluxo de abertura: `Demo/TelaAbertura.cs`, `JogoDemo.cs`, `Jogo.cs`
  - quarto do Prólogo: `JogoPrologo.cs`
  - casa: `JogoEquipamento.cs`, `JogoInteriores.cs`, `JogoGuardaRoupa.cs`, `Mundo/PecasDaSala.cs`
  - bag e baú: `Demo/Inventario.cs`, `Demo/InventarioManobrasBag.cs`, `Demo/InventarioRodas.cs`, `Historia/Equipamento.cs`
  - GPS: `UI/GpsMapa.cs`
  - missões: `Historia/MotorHistoria.cs`, `Demo/Missao.cs`
- O texto das cenas, sem abrir o Unity:
  - `Cenas/ReeloCity.unity` tem `Interior_casa`.
  - `Cenas/Quarto.unity` tem `Interior_prologo_adulto` e `Interior_prologo_crianca`.
  - Nenhuma cena tem um baú com nome próprio.
- Os dados: `Mundo/reelo_city.json` (pontos `spawn` etc.), `Resources/Icones/minha_casa.png` e `Resources/Lojas/Bau_Loja.prefab`.
- O histórico: `tools/agentes_2026-11-06/PP_quarto` (o quarto virou cena própria e `Interior_casa` ficou na cidade) e o git log dos arquivos acima.
- O item 5: os quadros que o agente dele já extraiu, em `tools/pedidos_2026-12-01/05_quarto_unico/quadros_depois`. "Quarto depois" é o **quarto da criança** do Prólogo, com a legenda "Você abre os olhos no seu antigo quarto" e o guarda-roupa com espelho, a mesa com o caderno, a janela, a cama e a pipa na parede. O ANALISE do item 5 ainda não existia quando escrevi.
- A memória: as leis citadas em REGRAS_AGENTES, mais `pipa-verse-mapa-gps`, `pipa-verse-lojas-vitrine`, `feedback-teste-nao-apaga-save` e `feedback-carregar-por-partes`.

## 3. Como está hoje (o que já existe)

### 3a. Save e carregamento: a posição NÃO é gravada

- O save é `EstadoDemo`, em `Persistencia` no arquivo `%USERPROFILE%/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json`. A história usa a chave `"jogador"` e o online usa `"jogador_online"`, separados desde 01/12.
- **O save não tem nenhum campo com a posição do jogador.** Procurei `posicao`, `ultimaPos`, `OnApplicationQuit` e gravações com `jogador.Posicao`. Só se gravam:
  - a posição da bike e do skate largados: `estado.bike.x/y/z/onde` e `estado.skate`, em `JogoBike.cs:219-243` e `JogoEquipamento.cs:140`;
  - o ponto de início da missão em andamento (`campanha.inicioMissao`, em `MotorHistoria.cs:150-154`). Ele só serve para voltar quando a vida zera.
- O carregamento vai por `TelaAbertura.CenaDaEscolha` (`Demo/TelaAbertura.cs:136-146`):
  - Prólogo por fazer: abre a cena `Quarto`.
  - Prólogo feito: abre a `ReeloCity`.
  - Online: sempre abre a `ReeloCity`.
- Na cidade, `JogoDemo.cs:247` chama `menu.aoContinuar()`, que leva a **`ContinuarExplorando()`** (`JogoDemo.cs:699-714`):
  ```csharp
  if (!estado.campanha.prologoConcluido) { IniciarPrologo(); return; }
  jogador.Teleportar(spawn);      // <- AQUI: ponto fixo na rua
  if (!string.IsNullOrEmpty(estado.campanha.missao)) { missao.SairDoConvite(); historia.Continuar(); }
  else if (!estado.introConcluida && ...) missao.PerguntarTutorialAposPrologo();
  else missao.IniciarLivre();
  ```
  `spawn` vem de `reelo_city.json` → `"spawn": [-4, 0.16, 56.5]`, e `Jogo.cs:237` inverte o x, então em Unity fica (4; 0,16; 56,5). É a rua da Vila do Alto, a uns 44 m do portão da casa G131.
- O Modo Online faz o mesmo em `EntrarOnline()` (`JogoDemo.cs:722-736`): também `jogador.Teleportar(spawn)`.
- **O que ele vê:** abriu o save e aparece na rua, e não no quarto. Ou seja, o jogo não volta "onde ele tava", mas também não começa no quarto. Ninguém precisa apagar código que grave a posição, porque esse código não existe. O conserto é **trocar o destino do Continuar**.

### 3b. O quarto do jogador na cidade já existe: a casa G131

O código atual da casa está em `JogoEquipamento.cs:23-60` e `151-200`, e em `JogoInteriores.cs:57-140`:
- A casa do jogador é a `Casa_G131` (Vila do Alto). Tem um interior "fora do mapa", `Interiores/Interior_casa`, a uns 300 m de altura: **garagem + quarto + baú + guarda-roupa com espelho**, aprovado no Blender em 16/10.
- A entrada é o ponto de E `casa_entrar`, no portão da garagem (`PORTAO_CASA_FORA = (-39,69; 0,3; 55,4)`), que chama `EntrarInterior("casa")`.
- **A casa está sempre aberta.** `EntrarInterior` libera `"casa"` mesmo antes da introdução (`JogoInteriores.cs:62`: "a própria casa abre sempre"). `ConfigurarEquipamento()` é chamado sempre (`JogoDemo.cs:143`), também no online.
- Dentro há os pontos de E `casa_porta_garagem` ("entrar no quarto"), `casa_porta_quarto`, `casa_portao` ("sair para a rua") e `casa_sair_bike`. No quarto há o guarda-roupa (`PrepararGuardaRoupaCasa`) e o **baú** (`casa_bau`, em `CasaBau = (-1,27; 0,3; -0,75)`), que chama `inventario.Abrir("bau")`.
- Desde 06/11 os móveis da casa (piso, paredes, guarda-roupa, baú, lâmpadas) **não estão dentro de `Interior_casa`**. Eles chegam com as cenas de setor `Perto_-17_-15` e `Perto_-16_-15` e ligam junto com a sala (`Mundo/PecasDaSala.cs`, T14 de 18/11).

### 3c. O marcador no mapa e no GPS já existe, com o nome "Minha casa"

- `JogoEquipamento.cs:59`:
  ```csharp
  gps.Marcador(MARCA_CASA, "Minha casa", "ponto", PORTAO_CASA_FORA, MARCA_CASA, fixoNoAro: true, ancorado: true)
  ```
  Usa o ícone `Resources/Icones/minha_casa.png`, fica preso na borda do minimapa quando está longe e nunca é empurrado pelos ícones vizinhos (03/11).
- O marcador entra na lista "Lugares · clique para ir" (`GpsMapa.cs:402-450`, tipo `"ponto"`). Clicar nele chama `IrPara()`, e a rota sai pelas ruas (`RotaRuas.cs`).
- Falta só que ele diga **"quarto"**. Hoje ele aponta o portão da garagem e diz "Minha casa".

### 3d. A bag e o baú de hoje

As regras estão em `Historia/Equipamento.cs` e a tela em `Demo/Inventario.cs`.
- **O que vai na bag e no baú:** só o **equipamento de pipa** (`EstadoEquipamento.itens`, `ItemEq` com `local = "bag" | "bau" | "loja" | "poste"`). São as pipas, as peças, as linhas e os carretéis.
- **O limite da bag:** a única regra é "uma pipa além da equipada" (`CabeNaBag`, `Equipamento.cs:258-259`). O próprio código anota que a **capacidade total da bag é pendência da Bíblia** (`Equipamento.cs:86-88`).
- **A capacidade do baú:** por nível do baú da casa, `capacidadeBau = {19, 26, 33, 47}` (Bíblia P1, `Equipamento.cs:98`), com `nivelBau` no save.
- **A tela do baú:** `Inventario.Abrir("bau")` tem o título "Baú da casa + bag". Só lista os cartões de equipamento da bag e do baú (`Inventario.cs:213-218`) e tem um botão "Para o baú" / "Para a bag" (`Inventario.cs:943-950`). O saldo mostra "Baú N/19".
- **O que não entra no baú:** as roupas, os bonés, as bags, os visuais e os colecionáveis (`estado.itens`, lista de ids). Eles não têm "local": estão sempre "na bag" (`Inventario.cs:224-231`). As manobras e as skins são coleção, não item físico. A bike e o skate têm a garagem.
- **Não confundir:** os "baús" à venda na Reelo Pipas (aba `baus`, `ofertasBau`) são **caixas de equipamento**, um outro sistema.
- **O baú aprovado:** `Resources/Lojas/Bau_Loja.prefab`, de `cenarios/Lojas/Bau_Loja_APROVADO_2026-10-19.blend`, gerado em `tools/loja/bau`. Na loja, ele rejeitou usar o baú do quarto da casa ("para de pegar atalhos"). O baú que existe hoje no quarto da casa é um móvel antigo de setor, não o aprovado.

### 3e. Dois quartos diferentes e o item 5

- **Quarto do Prólogo:** a cena `Quarto.unity`, com `Interior_prologo_adulto` e `Interior_prologo_crianca`. Só se chega nele pelo Prólogo. Depois que se sai pela porta, ele não volta mais.
- **Quarto da casa:** `Interior_casa`, na `ReeloCity`. É **outro modelo** de quarto.
- O **item 5** deixa o quarto em **UM só**, o do "Quarto depois.mp4", desde a primeira cena. Pelos quadros, é o quarto da criança.
- Para o item 4 isto quer dizer que o "quarto dele", onde todo save começa e onde fica o baú, tem que ser **esse mesmo quarto único**. Não pode ser um terceiro quarto, nem o quarto antigo de `Interior_casa`.

## 4. Causa

Não é regressão. O jogo **nunca** teve "começar no quarto":
- O Continuar sempre teleporta para o ponto fixo `spawn`, na rua (`JogoDemo.cs:707` e, no online, `JogoDemo.cs:734`).
- O baú da casa só aceita equipamento de pipa.
- Falta a regra de mochila cheia, porque a capacidade da bag é pendência da Bíblia.

## 5. O que corrigir, exato

A regra é alterar o que já existe e apagar o que for substituído. Nada de sistema novo em paralelo.

### 5.1 Qual é "o quarto dele" (junto com o item 5)

- O quarto único do item 5 (o do "Quarto depois") passa a ser **o quarto da casa G131**.
- O quarto antigo de `Interior_casa` (a malha do quarto e os móveis de setor do lado do quarto em `Perto_-17_-15` e `Perto_-16_-15`, inclusive o baú antigo) é **substituído pelo quarto do item 5 e APAGADO**.
- A **garagem fica**: é onde a bike é guardada (P1) e é por onde se entra da rua.
- A porta garagem↔quarto continua com os mesmos pontos de E.
- Assim existe **um só quarto**, o mesmo da primeira cena do Prólogo e da casa. Ele vira um prefab único, usado na cena `Quarto` (Prólogo, que carrega só o quarto, como manda a LEI de 06/11) e em `Interior_casa` (cidade).
- **Combinar com o item 5:**
  - O item 5 decide o modelo e a cena do Prólogo.
  - O item 4 usa o mesmo prefab dentro de `Interior_casa`.
  - As duas mudanças têm que ir **juntas, na mesma vaga do Unity**, para nunca existir uma build com dois quartos.
  - As medidas da sala, a porta e as posições de E (`CasaPortaLadoQuarto`, `CasaChegaQuarto`, `CasaBau`) são recalculadas pelo prefab novo. Hoje elas estão fixas em código (`JogoEquipamento.cs:154-159`) e passam a ser marcadores no prefab: `entrada_quarto`, `bau`, `porta`.

### 5.2 Todo save começa no quarto (4a)

Arquivo `JogoDemo.cs`:
1. **`ContinuarExplorando()`** (`JogoDemo.cs:707`): trocar `jogador.Teleportar(spawn)` por `ComecarNoQuarto()`.
   - Prólogo por fazer: fica como está e vai para a cena `Quarto`.
   - O resto (missão em andamento, pergunta do Digo, mundo livre) continua a mesma lógica, com o jogador partindo do quarto.
2. **`EntrarOnline()`** (`JogoDemo.cs:734`): fazer a mesma troca, porque o pedido diz "todo save" e o online tem save próprio. A criação de personagem nova (`ConfirmarCriacao*`) não é abrir um save e pode continuar indo para a rua. Se ele quiser que vá para o quarto, é uma linha.
3. **`ComecarNoQuarto()`** (novo método, ao lado de `PorNaCasa` em `JogoEquipamento.cs`): reaproveita `EntrarInterior("casa")` sem duplicar código. É preciso separar o miolo da transição em `EntrarSala(loja, semEscurecer)`, chamado pelos dois:
   - liga `Interior_casa`, prende a câmera (`CameraInterior.Entrar`), desliga o sol e põe o ambiente de dentro, guarda a pipa e esconde o minimapa;
   - `voltaPes` = calçada do portão, para "sair para a rua" funcionar;
   - põe o jogador em `CasaChegaQuarto` olhando para dentro do quarto (`PorNaCasa`).
4. **A tela de carregamento só fecha com o quarto montado.** Os móveis chegam com as cenas de setor perto (`PecasDaSala.AoLigar`). O `ComCarregamento(ContinuarExplorando)` tem que esperar `PecasDaSala` avisar que a casa ligou, ou um tempo máximo com log, **antes** de soltar o jogador. Sem isso ele cai no vão (o defeito do T14 de 18/11).
5. **A pergunta do Digo depois do Prólogo** (`Missao.PerguntarTutorialAposPrologo`) hoje teleporta o Digo para perto do jogador (`Missao.cs:147-151`). Dentro do quarto, a 300 m de altura, isso poria o Digo dentro do quarto. No estado "Prólogo feito, pergunta pendente", a pergunta passa a disparar **ao sair da casa** pelo portão (`SairInterior` com `interiorAtual == "casa"`). Só nesse caso.
6. **Missão em andamento** (`historia.Continuar()`): retoma do passo salvo, como hoje. O GPS da missão aparece ao sair do quarto, porque dentro da casa o minimapa fica escondido, como já acontece. A vida zerada continua voltando para `inicioMissao`, sem mudança.
7. **Tirar o que fica obsoleto.** Depois da troca, o `spawn` do manifesto só fica para quem precisa dele: menu da cidade, `-medir` e `-revisao`, câmera cênica (`JogoDemo.cs:292`), criação. **Não apagar o ponto.** Apagar só a linha do Continuar.
8. **Gravar ao fechar não é preciso.** Como o destino é sempre o quarto, nada de posição entra no save. Não criar campo novo.

### 5.3 O quarto sempre acessível (4b)

- **Já está.** A casa abre sempre, também antes da intro e no online.
- Conferir só que a troca do quarto (5.1) mantém:
  - o portão da garagem, a porta garagem↔quarto, "sair para a rua" e "sair com a bike";
  - a colisão: nada entra em nada e o chão é sólido.

### 5.4 O marcador no mapa e no GPS (4c)

- `JogoEquipamento.cs:59`: renomear o marcador de "Minha casa" para **"Meu quarto"**, ou "Minha casa (quarto)". Mesmo id `minha_casa`, mesmo ícone, mesmo ponto (o portão, que é a entrada).
- Ele já está no minimapa (preso no aro), no mapa grande, na lista e na rota do GPS. **Não criar um 2º marcador.**
- Também mudam:
  - o toast `NomeDaLoja("casa")` (`JogoInteriores.cs:147`), de "Sua casa" para "Seu quarto";
  - os rótulos dos pontos de E da casa, se ele quiser. Hoje é "entrar em casa (garagem)", que pode virar "entrar em casa (ir para o quarto)".

  Isto é texto. Se ele preferir manter "Minha casa", fica.

### 5.5 O baú do quarto = inventário completo (4d)

Reaproveitar `inventario.Abrir("bau")` e o `Equip`. Nada de tela nova.

1. **Modelo:** no quarto único, instanciar `Resources/Lojas/Bau_Loja.prefab` (o aprovado em 19/10), num canto livre do quarto do item 5. O ponto de E `casa_bau` passa a ficar na frente dele. Em todos os quadros, a malha não pode encostar na cama, no guarda-roupa ou na parede (LEI dos objetos sólidos). O baú antigo de setor do quarto velho é apagado junto com o quarto (5.1).
2. **Qualquer item dentro do baú:**
   - Hoje só o equipamento tem `local`. Os itens de `estado.itens` (roupas, peças, bonés, bags, colecionáveis) precisam ganhar um lugar.
   - A proposta mais simples, que não quebra o save: em `EstadoDemo`, uma lista `noBau` com os ids de `estado.itens` guardados no baú. O padrão (lista vazia) é "na bag", então os saves antigos continuam iguais.
   - A regra fica em `Equip`/`EstadoDemo`, sem Unity: `MoverItem(id, "bau" | "bag")`.
   - **O que vestido/equipado faz:** a roupa ou a bag que está vestida não vai para o baú. O guarda-roupa do quarto continua vendo tudo (bag + baú), porque fica no mesmo quarto.
   - **O que não entra no baú, porque não ocupa espaço:** manobras, skins de pipa e cores do carretel (são coleção), e bike/skate (têm a garagem). Isto é o que o jogo já trata como coleção, não é inventado.
3. **Tela** (`Inventario.cs`, modo `"bau"`):
   - título "Baú do quarto";
   - **abas por categoria**, iguais às da loja: Pipas · Peças e linhas · Roupas · Bonés · Bags · Colecionáveis;
   - cada cartão mostra "no baú" ou "na bag", e o botão "Para o baú" / "Para a bag" vale para **todos** os tipos;
   - o saldo continua "Baú N/capacidade", contando todos os tipos.
4. **Mochila cheia:**
   - Hoje "cheia" só existe para a 2ª pipa extra. Quando acontece, a compra ou o resgate já mandam para o baú quando cabe (`Equipamento.cs:451`).
   - Generalizar: todo item novo (compra, prêmio, diária, resgate) que não cabe na bag vai **direto para o baú do quarto**, com o aviso "Mochila cheia: o item foi para o baú do seu quarto".
   - Se o baú também estiver cheio, a compra é recusada com uma mensagem, como já acontece com o resgate.
5. **Duas decisões que são dele (números que a Bíblia não fixa, não vou inventar):**
   - **(a) Capacidade total da bag:** quantos itens cabem. Hoje só existe "1 pipa além da equipada". Sem um número, "mochila cheia" só acontece com pipas.
   - **(b) O baú "inventário completo":** mantém os níveis da Bíblia P1 (19/26/33/47 espaços, `nivelBau`) ou fica **sem limite**? "Inventário completo" pode querer dizer sem limite.

   O valor que ele der vai para uma constante em `Equipamento.cs` (dado, não espalhado no código).

## 6. Como provar e como garantir que nunca volta

**A prova vem depois da autorização dele.** Unity e Play só com ordem dele.

Antes de qualquer teste:
1. Copiar `save/jogador.json` e `jogador_online.json` para `Backups/save_eduardo_<data>`.
2. Ligar `sem_gravar.cs` antes do `play_on.cs`.
3. No fim, devolver o save e conferir com `cmp` o nome, as Coins e o `prologoConcluido` (LEI `feedback-teste-nao-apaga-save`).

Testes:
1. **Continuar** com save de Prólogo feito, em três casos: (1) mundo livre, (2) missão em andamento, (3) pergunta do Digo pendente. Nos três, o jogador aparece **no quarto único**, de pé no chão, com o baú, o guarda-roupa e a porta. Os prints de cada caso ficam em `production/qa/evidence/`.
2. **Sair:** quarto → garagem → portão → calçada da G131. No caso 3 a pergunta do Digo aparece na calçada. No caso 2 o GPS da missão aparece.
3. **Modo Online com personagem:** começa no mesmo quarto. O save da história não muda (comparar o md5).
4. **Mapa (M):** "Meu quarto" na lista, rota até o portão, ícone no aro do minimapa quando longe.
5. **Baú:** passar e voltar um item de cada categoria (pipa, peça, linha, carretel, roupa, boné, bag, colecionável). Fechar e reabrir o jogo e conferir que continua no baú. Encher a bag até o limite decidido, comprar mais um, ver o item ir para o baú com o aviso. Encher o baú e ver a compra recusada.
6. **Abrir com save antigo** (cópia do save real): nada some e tudo continua "na bag".
7. **Memória** (LEI de 06/11): RAM e vídeo do processo medidos no Continuar já dentro do quarto, comparados com o Continuar de hoje (na rua).

**Como garantir que nunca volta** (LEI de 01/12, sem regressão):
- Pôr um log fixo no Continuar: `[Save] continuar: no quarto (casa G131)`.
- Na conferência antes de toda build, abrir o save de teste e exigir esse log no `Player.log`. Sem ele, a build não sai.
- A lista de correções fixadas da build ganha:
  - "Continuar = quarto";
  - "um só quarto" (a cena `Quarto` e `Interior_casa` usam o mesmo prefab; uma busca pelo nome do quarto antigo de `Interior_casa` tem que dar 0 nas cenas);
  - "baú aceita todos os tipos".
- As regras do baú e da bag são C# puro (`Equip`) e ganham um teste de unidade (passar e voltar, mochila cheia vai para o baú, baú cheio recusa, save antigo carrega).

## 7. Riscos e o que mais o conserto toca

- **Os móveis da casa vêm por setor** (`PecasDaSala`). Se a tela de carregamento fechar antes de a casa ligar, o jogador cai no vão. O conserto tem que esperar (5.2-4).
- **Depende do item 5.** Trocar o quarto de `Interior_casa` antes de o item 5 definir o quarto único cria um terceiro quarto. Os dois itens têm que ir juntos.
- **A garagem fica.** A vaga da bike (`CasaVagaBike`) e a entrada a pé ficam no referencial da sala. Se o prefab novo mudar a origem da sala, é preciso reposicionar as duas.
- **Missões que retomam no meio** podem esperar NPCs perto de onde o jogador estava. Agora ele sai do quarto e anda até lá. Conferir a retomada dos capítulos 1 e 2 (`JogoCapitulo1/2*`).
- **O Digo dentro do quarto:** evitado pela regra da pergunta ao sair (5.2-5).
- **O save:** o campo novo (`noBau`) tem que ser opcional e ter padrão vazio, para que um save antigo nunca perca item. Testar com a cópia do save real.
- **A memória:** o Continuar continua carregando a cidade, como hoje. Só muda o lugar onde o jogador aparece. A outra opção é Continuar abrir a cena `Quarto`, mais leve, e a cidade carregar ao sair pela porta, como no Prólogo. Ela poupa memória, mas troca de cena a cada entrada e saída de casa e fica para depois, se ele pedir.
- **Arquivos tocados:**
  - código: `JogoDemo.cs`, `JogoEquipamento.cs`, `JogoInteriores.cs`, `Demo/Missao.cs` (gatilho da pergunta), `Demo/Inventario.cs`, `Demo/EstadoDemo.cs`, `Historia/Equipamento.cs`;
  - cenas: `Interior_casa` em `ReeloCity.unity` e as cenas de setor `Perto_-17_-15` e `Perto_-16_-15` (quarto antigo apagado);
  - o prefab do quarto único, junto com o item 5.
