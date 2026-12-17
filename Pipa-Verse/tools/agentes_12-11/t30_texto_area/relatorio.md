# t30 — Nome da área por cima do HUD

**Pedido (Eduardo, itens 30 e 31):** "A escrita da área ali tá ficando por cima das outras coisas e não pode ficar assim, tá bugado."
Imagem: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\imagens\t30_texto_area_hud.png`. Nela, "Centro Reelo / Torre T11 (elevador)" aparece em
cima dos botões de manobra I/K/L e do minimapa (canto inferior direito).

## Causa
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/GTA4/Mundo/LayoutHud.cs`, classe `NomeAreaHud` (linhas 84–132 do original):
- posição copiada do `hud.dat` do GTA IV: texto alinhado à direita em x = 0,929·largura, y = 0,872/0,912·altura. É o mesmo canto
  onde ficam a barra de manobras (`BarraManobras`), o minimapa (`GpsMapa`) e o aviso "Para trocar as manobras…";
- desenhado em IMGUI (`OnGUI`), que sai **por cima de todos os Canvas**: também cobriria o inventário, o mapa e a pausa.

Onde procurei: `Scripts/GTA4/Mundo/LayoutHud.cs`, `InstaladorZonasArea.cs` (quem cria as zonas), `Resources/GTA4/zonas_nome_area.json`
(32 zonas, o nome mais comprido é "Torre T3 (a mais alta — elevador)") e todos os elementos de HUD no topo e nos cantos:
`UI/HudUI.cs` (retrato/vida/Réelo Coin no alto à esquerda até y≈100; Réelo Rubi no alto ao centro; vento no alto à direita; dica,
prompt, objetivo e aviso embaixo ao centro), `UI/RotulosMundo.cs` ("Sua pipa" no alto ao centro, y 69–95), `UI/ObjetivoPassos.cs`,
`UI/InstrucaoEnredo.cs`, `UI/InstrucaoLoja.cs` (cartões no alto ao centro, 540–600 de largura, até y≈272), `Mundo/CicloDiaNoite.cs`
(relógio no alto à direita), `GTA4/Transito/PlacaRua.cs` (placa da rua no alto à direita), `UI/BarraManobras.cs`, `UI/GpsMapa.cs`,
`UI/BalaoCartoon.cs` (balões na cabeça dos NPCs), `Demo/Dialogo.cs`.

## Decisão (o objetivo decide)
O alto do meio NÃO está livre (Réelo Rubi, "Sua pipa", cartões de passo/enredo/loja), o alto da direita tem vento/relógio/placa da rua e
embaixo ficam dica/prompt/manobras/minimapa. O único canto livre em qualquer proporção é o **alto à esquerda, logo abaixo do
retrato/vida/Réelo Coin**. O nome foi para lá:
- uGUI num Canvas próprio, ordem 10 (a mesma da HUD) → inventário/mapa/pausa (ordem 30) ficam por cima dele;
- mesma escala da HUD (`EscalaResponsiva`, referência 1280×720), canto do bloco em (22, −110) — o status termina em y≈100;
- bairro em Lilita One 30 (papel `Pv.Papel`), lugar em 19 (creme `Pv.Creme`), contorno tinta `Pv.Tinta` — o mesmo visual de antes;
- largura máxima 318 (termina em x = 340, antes de qualquer cartão centrado, que começa em x ≥ 340); nome comprido encolhe até 60 %;
- some durante conversa (`Dialogo.EmConversa`), para não ficar junto de balão/diálogo;
- mesmo tempo de antes (entra 0,4 s, fica 3,5 s, sai 1 s); a API `NomeAreaHud.Mostrar(bairro, lugar)` não mudou.

## Arquivos
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/GTA4/Mundo/LayoutHud.cs` — só a classe `NomeAreaHud` (+ `using UnityEngine.UI;`).
  Cópia do original: `tools/agentes_12-11/t30_texto_area/antes/LayoutHud.cs`; versão nova preparada: `LayoutHud_novo.cs`.
- Prova: `tools/ue/rs/t30_prova.cs`.

## Medição ANTES (pela foto do Eduardo e pelo código)
Nome em x ≈ 0,62–0,93·L, y ≈ 0,83–0,93·A (de cima): é a mesma faixa das vagas I/K/L, do minimapa e do aviso de manobras. Por ser IMGUI,
também ficaria por cima de inventário, mapa e pausa. A prova (abaixo) mede de novo, no Play, onde o nome ANTIGO ficaria contra o HUD real.

## Conferências feitas (sem editor)
- `LayoutHud_novo.cs` compilado fora do editor com o Roslyn do Unity 6000.3.25f1, contra `Library/ScriptAssemblies`: **0 erros**.
- `tools/ue/rs/t30_prova.cs` compilado do mesmo jeito: **0 erros**.

## Como aplicar (FASE A, sem Play, ≤ 5 min, com a trava)
`r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || exit 1; python "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t30_texto_area/aplicar.py"`
→ relê o `LayoutHud.cs` do disco e troca SÓ a classe `NomeAreaHud` (mais o `using UnityEngine.UI;`). Depois `bash rs.sh estado.cs 50`
até `compilando=False` e conferir `error CS` no Editor.log. Para desfazer, copie `antes/LayoutHud.cs` de volta (o arquivo do disco ainda é
igual ao original, conferido com `cmp` às 19:00).

## Prova (FASE B, dentro do Play com a cidade já carregada)
`bash rs.sh t30_prova.cs 60` e, uns 25 s depois, ler `tools/agentes_12-11/t30_texto_area/prova_resumo.txt`. Para cada resolução,
1920×1080 (16:9), 1920×1200 (16:10), 2560×1080 (21:9) e 1280×720, o script:
1. coloca a Game view na resolução;
2. tira o jogador da zona e entra na Torre T11; na 1280×720 entra também na Torre T3, que tem o nome mais comprido;
3. espera 1,6 s;
4. mede o retângulo real do texto contra cada gráfico visível de HUD (overlay) e anota onde o nome ANTIGO ficaria;
5. tira a foto `fotos/t30_depois_<W>x<H>_<zona>.png`.

No fim ele devolve a Game view ao tamanho original e o jogador à posição de antes. Não entra nem sai do Play, não grava .cs e não mexe no save.

## Status
**BLOQUEADO (trava do Unity), código pronto e não aplicado.** Esperei a trava das 11:08 às 19:00:
- 11:05–11:50: o t14 segurou a trava e o editor travou, depois reiniciou;
- 12:07: peguei a trava, mas o editor estava sem responder (cidade carregando no Play, disco lento por causa da build). Soltei sem mexer em nada;
- 12:59 e 14:51: o editor caiu;
- depois disso, os agentes o12c (15:48–16:5x) e o12f (17:24 até agora, mais de 1h30) pegaram a trava fora da fila.

O `LayoutHud.cs` em Assets continua o original. Saí da fila às 19:00 para não segurar os próximos (a 1ª linha agora é `coord`).
Faltam a FASE A (aplicar.py + compilar) e a FASE B (t30_prova.cs no Play conjunto).

## Fase B (22:00) — veredito: PROVA INVÁLIDA (geometria boa, nome invisível nas fotos)
A prova `t30_prova.cs` rodou às 22:04 (`prova_resumo.txt`, `medida_*.txt`, `fotos/t30_depois_*.png`).
- **Geometria (vale):** nas 5 medidas (1920×1080, 1920×1200, 2560×1080, 1280×720 T11 e T3), o nome NOVO tem **0 sobreposições** com os
  44–45 gráficos de HUD visíveis. Na posição ANTIGA seriam 6–7 (minimapa, aro, marcas, seta do jogador). O lugar novo é o alto à
  esquerda, abaixo do Réelo Coin (em 1080p: x 33..277, de 165 a 262 px do topo). O nome mais comprido, "Torre T3 (a mais alta ·
  elevador)", cabe em 264 px.
- **Inválido:** todas as medidas saíram com **"alfa 0,00"**. O diálogo do Digo estava aberto, e a correção esconde o nome em conversa
  (`LayoutHud.cs:154`, como desenhado). A foto `fotos/t30_depois_1920x1080_T11.png` mostra a caixa do Digo e **nenhum nome de área**.
  Não há foto do nome visível no lugar novo.
- Código: o `LayoutHud.cs` em Assets é idêntico ao `LayoutHud_novo.cs` (conferido).
- **Rodada 2:** `tools/ue/rs/t30_prova2.cs` (0 erros):
  - fecha o diálogo no início e durante a espera;
  - só mede com alfa ≥ 0,9 (espera até 4 s) e anota o alfa;
  - saída `prova2_resumo.txt`, `medida2_*.txt`, fotos `fotos/t30_r2_*.png`.

  Comandos: `rodada2/ORDEM.txt`.

## Fase C (00:00) — veredito: PASSOU
A prova `t30_prova2.cs` rodou às 00:45 (`prova2_resumo.txt`, `medida2_*.txt`), com o diálogo fechado.
- Nas 5 medidas (1920×1080, 1920×1200, 2560×1080, 1280×720 T11 e T3):
  - **alfa do nome = 1,00**;
  - **0 sobreposições** do nome NOVO com 45–50 gráficos de HUD;
  - na posição ANTIGA seriam 6–7 (minimapa, aro, marcas, seta do jogador).
- Fotos:
  - `fotos/t30_r2_1920x1080_T11.png`: "Centro Reelo / Torre T11 (elevador)" no alto à esquerda, abaixo do Réelo Coin, sem encostar em
    nada;
  - `fotos/t30_r2_1280x720_T3.png`: o nome mais comprido, "Torre T3 (a mais alta · elevador)", cabe sem cortar e não toca na placa da
    rua nem no minimapa.
- **Status: FEITO E VISTO NO PLAY.** Sem rodada 3.
