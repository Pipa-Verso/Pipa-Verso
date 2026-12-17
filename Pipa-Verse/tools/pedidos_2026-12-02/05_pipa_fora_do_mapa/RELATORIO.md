# Item 05 — pipa cortada cai fora do mapa — RELATÓRIO (agente 05, 02/12/2026)

## Pedido (frase dele)
"Toda vez que alguém corta a minha pipa ela vai parar fora do mapa ... isso já havia sido corrigido antes e voce reintroduziu esse
erro em alguma das correções".

## O que vi no material
`imagens/item05_pipa_fora_do_mapa.png`: mapa aberto com o jogador na Vila (seta branca) e a dica "Sua pipa caiu por aí. Vá
buscar!" (estado `Perdida`, `UI/HudUI.cs:427`). A linha azul "sua pipa" (`GpsMapa.fullLinhaPipa`, que liga o jogador a
`pipa.position`, `Jogo.cs:911`) atravessa o Centro e sai pela borda de baixo da foto aérea. A foto vai até z = 615
(`Jogo.cs:219`, `FotoAerea(-1030, 235, -330, 615)`) e o último bairro com chão acaba em z = 534. Ou seja, a pipa estava no
gramado fora da cidade, num lugar sem chão aonde se chega a pé.

## Onde procurei a correção antiga (git)
- `git log -L` do `Pipa.PassoCortada` desde 29/09 (77bf09ba4): só mudou em 03/11 (ec0e29d3b). Nenhuma versão tinha limite de cidade.
- `git log -S/-G` em todos os Scripts, em todos os ramos, procurando: "fora do mapa", "dentro da cidade", "fora da cidade",
  `Clamp(position.x/z`, limites de cidade/mapa, `PontoAPe`, `MoverPara`, "escorrega para a rua". Também li o histórico de
  `JogoDemo.cs`, `PipaParede.cs`, `Vento.cs`, `Perseguicao/*` e `ChaoAlcancavel.cs`.
- Procurei também em mensagens de commit, na memória, nos RELATORIO.md de `tools/pedidos_*` e nas transcrições das sessões.

**Resultado:** nenhum commit prendeu a pipa cortada do jogador dentro da cidade. Não existe uma correção antiga para desfazer.
O que havia antes era:
1. **O "escorrega do telhado para a rua"** do `JogoDemo.cs`, existente desde 29/09 (77bf09ba4). Só agia no instante do pouso e
   só quando não havia NavMesh a 1,2 m mas havia a 40 m. Fora da cidade não há NavMesh a 40 m, então ele não fazia nada.
2. **`ChaoAlcancavel`** (21/10, entrou no git em ec0e29d3b). É a regra de "ponto alcançável a pé", mas só era usada no mandado do
   Cap. 1 e nas diárias. A cortada do mundo livre nunca passou por ela.

**O que fez o defeito aparecer "toda vez"** (por isso parece que voltou):
- **03/11, ec0e29d3b** ("avoada", item 10 de 03/11): a cortada passou a descer devagar (`quedaMaxCortada` = 2,5 m/s) e a ser
  levada pelo vento (`ventoCortada`). Cortada a 60–100 m de altura, ela fica 30–40 s no ar e anda centenas de metros.
  A cidade tem 1.176 × 814 m, então de quase qualquer lugar ela passa da borda.
- **22–23/11, 403eb2fcb / 31d0aac58** (T26, `PipaParede.ConferirPouso`): uma pipa pousada que fica "sem chão" volta a ser
  avoada e cai de novo. Sem nenhum colisor embaixo (fora da cidade), ela nunca pousa e continua indo com o vento.

## Causa
`Pipa.cs`, `PassoCortada` (antiga linha 571): `position += velocity * dt; ... if (Colidir(true)) state = EstadoPipa.Perdida;`.
Nada segura a avoada dentro da cidade e nada confere se o lugar do pouso é alcançável. O único conserto do pouso
(JogoDemo, NavMesh a 40 m) não alcança quem caiu fora da cidade.

## O que fiz (alterando o que já existe, sem sistema paralelo)
- **`Scripts/PipaNaCidade.cs` (NOVO, `partial class Pipa`, sem MonoBehaviour).** Vale só para a pipa do jogador
  (`owner == "Você"`). Isso inclui a cópia que fica no mundo quando ele ignora a cortada, porque o `LargarCaida` do item 07 copia
  o dono.
  - **Bairros da cidade:** os 7 retângulos do `Editor/NavMeshBairros.cs`, onde o NavMesh é assado. A união vai de x −200 a 976 e
    de z −280 a 534.
  - **`SegurarAvoadaNaCidade()`:** a avoada não passa da caixa da cidade menos 20 m. Na borda, a velocidade para fora é zerada e
    ela segue descendo rente à borda. Se foi cortada já além da borda (pipa longe), ela volta para dentro a 4 m/s
    (`CidadeVolta`) enquanto desce, sem salto na tela. Se cair abaixo de y −20 (passou do chão), pousa no chão alcançável.
  - **`PousoNaCidade()`:** chamado no instante do pouso. A pipa fica onde caiu só se o lugar cumprir as quatro condições:
    - está dentro de um bairro;
    - está fora d'água;
    - está no NavMesh daquele andar;
    - tem caminho a pé completo desde o jogador.

    Se falhar alguma, ela vai para o NavMesh a até 40 m do ponto (trazido para dentro da cidade), exigindo chão de verdade e
    caminho completo. Se ainda não achar, usa o `ChaoAlcancavel.PontoAPe` (a regra única de ponto alcançável a pé, que leva
    para perto de quem anda).
- **`Pipa.cs`, só no `PassoCortada`:** depois de mover chama `SegurarAvoadaNaCidade()`. No pouso faz
  `{ state = Perdida; PousoNaCidade(); }`. Quem pousou por ter passado do chão sai do passo.
- **`JogoDemo.cs`:** APAGUEI o bloco do "escorrega 40 m" e o campo `estadoPipaAnterior` (lei: substituído = apagado). O
  `PousoNaCidade` faz tudo o que ele fazia e mais.
- **`Pipa.MoverPara` fica.** O item 07 usa esse método no `JogoEquipamento.cs`, num bloco que copiou o do JogoDemo. Avisei no
  COMBINADO que esse bloco ficou redundante e é dele apagar.
- **Pipas de NPC:** não mudam (só o que ele mandou).

## Combinado com o item 07
O combinado está no `COMBINADO.md` (seção "Item 05").
- Usei trava de arquivo no `Pipa.cs` e no `JogoDemo.cs`, uma de cada vez, relendo o arquivo do disco antes de editar.
  Soltei as duas.
- Não toquei em `LargarCaida`, `PousarCaida`, `Cortar`, nem em nada do 07.
- A cópia do 07 cai pelo mesmo `PassoCortada`, então também fica dentro da cidade.

## Arquivos (para o commit)
- CRIADO `PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaNaCidade.cs` (+ `.meta`, gerado pelo Unity ao compilar)
- ALTERADO `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pipa.cs`. As minhas linhas são só as 3 do `PassoCortada`. As mudanças
  do `LargarCaida`/`PousarCaida` no mesmo arquivo são do item 07.
- ALTERADO `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoDemo.cs` (bloco antigo e campo apagados)
- CRIADO `tools/pedidos_2026-12-02/05_pipa_fora_do_mapa/conferir_pipa_na_cidade.py`
- CRIADO `tools/pedidos_2026-12-02/05_pipa_fora_do_mapa/RELATORIO.md`
- CRIADO `tools/pedidos_2026-12-02/05_pipa_fora_do_mapa/antes/` (cópias datadas `Pipa.cs.2026-12-02` e `JogoDemo.cs.2026-12-02`)
- ALTERADO `tools/pedidos_2026-12-02/COMBINADO.md` (seção do item 05)

## Conferência contra regressão
`python tools/pedidos_2026-12-02/05_pipa_fora_do_mapa/conferir_pipa_na_cidade.py` (lê só o código). Ela reprova, com saída 1, em
qualquer um destes casos:
- o `PassoCortada` deixar de chamar a trava ou o pouso;
- as funções perderem a caixa, a água, o NavMesh ou o caminho a pé;
- os bairros saírem de sincronia com o `NavMeshBairros.cs`;
- a pipa do jogador ou a cópia do 07 perder o dono "Você";
- o escorrega antigo voltar no JogoDemo.

Resultados:
- Hoje: **OK** (7 bairros iguais).
- Rodada sobre as cópias de antes (`CONF05_SCRIPTS=<pasta com antes/>`): **REPROVADO**, com 20 motivos.

## Compilação
- **Às ~16:23 houve uma compilação com erro.** O editor aberto (com o item 16) compilou o `Pipa.cs` novo antes de enxergar o
  `PipaNaCidade.cs` e deu 2 `error CS0103`. Não era código errado, faltava recompilar. Avisei no COMBINADO.
- **Às 16:50 o coordenador reabriu o Unity por memória.** O editor importou `PipaNaCidade.cs` e `Pipa.cs` (Editor.log linha
  ~20600) e compilou: `CompileScripts: 50618.358ms` na linha 40365. O Editor.log inteiro dessa sessão tem **0 `error CS`**.
- **O código compilado tem as funções novas.** O `Library/ScriptAssemblies/Assembly-CSharp.dll` das 16:54 contém
  `SegurarAvoadaNaCidade`, `PousoNaCidade`, `BairrosCidade` e `CidadeVolta`.
- **Não usei o editor:** não peguei a trava do Unity e não dei Play. Os meus laços de espera da trava foram parados (TaskStop)
  e nada ficou rodando. ProjectSettings não foi tocado por mim.
- **Sem Play e sem prints:** o teste em Play é do Eduardo.

## Status
**APLICADO** (compilado, 0 error CS; conferência OK).
Falta o Eduardo testar: deixar cortarem a pipa perto da borda da cidade (ex.: Vila, ou Laje Nova/Centro ao sul). Ela tem de
descer rente à borda e pousar num chão aonde ele chega a pé.

## Resumo para o coordenador
- Item 05 APLICADO. Compilado com 0 error CS (Unity reaberto às 16:50, Assembly-CSharp 16:54 já com o código).
- Pelo git, nenhum commit prendia a cortada na cidade. O que a mandou para longe foi a avoada de 03/11 (ec0e29d3b, desce a
  2,5 m/s com o vento) e o T26 de 22–23/11 (403eb2fcb/31d0aac58: pousada sem chão volta a cair). O "escorrega 40 m" do
  JogoDemo nunca alcançou quem caía fora da cidade.
- Novo `Scripts/PipaNaCidade.cs` (partial da Pipa, só para a pipa do jogador). A avoada fica presa nos 7 bairros do
  NavMeshBairros e o pouso só vale em chão alcançável a pé (bairro + fora d'água + NavMesh + caminho desde o jogador).
  Se o lugar não serve, ela vai para o mais perto.
- `Pipa.cs`: 3 linhas no PassoCortada. `JogoDemo.cs`: bloco antigo de 40 m e o campo `estadoPipaAnterior` apagados.
- A cópia do item 07 ("Você") também é protegida. Avisei o 07 de que o bloco de 40 m dele no JogoEquipamento ficou redundante.
- Conferência: `05_pipa_fora_do_mapa/conferir_pipa_na_cidade.py`, OK hoje e REPROVA sobre o código de antes.
- Arquivos: PipaNaCidade.cs(+.meta), Pipa.cs (só PassoCortada), JogoDemo.cs, pasta 05_pipa_fora_do_mapa/, COMBINADO.md.
