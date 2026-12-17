# Conciliação P04 (NPCs) × P09 (animais flutuando) — 23/11/2026 15:30

## Quem edita o quê
| Arquivo | P04 | P09 | Conflito? |
|---|---|---|---|
| `Avatar/PesNoChaoNpc.cs` | Liga `PlantarNaCadeira()` depois de `LimitarSentado()` e acrescenta o bloco da cadeira (campos `plantarSentado`, `CADEIRA_*`, `Cadeira*`, `MedirNeutroCadeira`) antes do comentário `t08: m acima da elevação…` | Muda só a linha `MascaraChao = …` para `ChaoMundo.Mascara` | **Não.** Os trechos são diferentes e cada um aparece 1 vez antes e depois do outro (conferido nas duas ordens) |
| `Morador.cs` | 1 linha a mais em `ElevarNaCadeira`: `pes.plantarSentado = …` | — | Não |
| `Demo/Cachorro.cs` | Nada por enquanto (só cópia de antes) | Liga o `ApoioNoChao` no `Configurar` | Não |
| `Animais/AnimaisCidade.cs` (`CaoDeRua`) | Nada por enquanto | Liga o `ApoioNoChao` e apaga o `LateUpdate` antigo | Não |
| `Mundo/ChaoMundo.cs`, `Mundo/ApoioNoChao.cs` (novos) | Não edito | Cria | — |
| `Mundo/PovoarArena/CaoDoDono.cs` | Não edito o chão dele. Se o censo achar animação errada do cão, a edição fica longe dos trechos do P09 | **O P09 passou a editar (15:4x)**: liga o `ApoioNoChao` | Não |

## Ordem de aplicação
- A ordem não importa.
  - Testei P04 e depois P09 em cópia: os 8 arquivos conferem e a compilação a seco deu **0 erros** (`ensaio_p04_p09/`).
  - Testei P09 e depois P04: os 2 trechos do P04 continuam aparecendo 1 vez cada (`ensaio_p09_so/`).
- Pela fila, o P04 vem antes (3º) e o P09 depois (6º).
- Os dois `aplicar.py` releem o disco e só gravam se todos os trechos baterem. Nenhum sobrescreve o arquivo inteiro.

## O que o P04 passa a usar do ChaoMundo em vez de duplicar
- **Chão dos pés das pessoas:** o P04 não cria raio novo. A cadeira usa o `Folga()`/`ChaoSemMovel()` do `PesNoChaoNpc`, que já usa `MascaraChao`. Depois do P09 essa máscara é `ChaoMundo.Mascara`, então a física é a mesma.
- **Cachorro do dono (`CaoDoDono`)**, se o censo mostrar que ele flutua ou desliza:
  - não refaço o raio próprio (`Raycast(+0,8, 2 m, Tri.MascaraCenario)`) que existe lá hoje;
  - ligo o `ApoioNoChao` do P09 do mesmo jeito do `CaoDeRua`: `AddComponent<ApoioNoChao>().Usar(visual, true, 0.6f)`;
  - isso só depois que o P09 aplicar, ou em combinação com ele na mesma vaga.
- **Animais no censo do P04:** só meço animação (pata girando × velocidade). Folga pata × chão é do censo do P09 (`p09_censo.cs`). Não duplico essa medida.

## Combinado
- O P04 não edita `ChaoMundo.cs`, `ApoioNoChao.cs`, `BichoMata.cs`, `GatosMundo.cs` nem `GalinhasMundo.cs`.
- Se o P04 precisar mexer em `Cachorro.cs` ou `AnimaisCidade.cs` (animação do cão), as edições ficam longe dos trechos do P09: `Configurar`/`Warp` e `LateUpdate`. Antes de gravar, rodo o `aplicar.py --ensaio` do P09 para provar que os trechos dele continuam batendo.

## Atualização 16:10
- Ensaio com os 3 patches juntos em `ensaio3/`: P04 (cadeira, bancos e `AssentoNpc` novo), etapa 5 do T29 (`LugaresCidade.cs`) e P09 (8 arquivos, `CaoDoDono.cs` incluído). A **compilação a seco deu 0 erros**.
- A ordem continua livre: os trechos não se cruzam.
