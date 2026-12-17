# Item 09 — 180 no skate (lote 02/12/2026)

## Pedido (frase do Eduardo)
"quando eu faço a manobra de 180 ele nao termina a animaçao e fico bugado, meu persongem ta pra um lado mas quando aperto pra ir
pra frente ele ta andando de costas"

Aprovado: a manobra termina sempre com o corpo de frente para a direção em que o skate anda; se depois do 180 o skate seguir
para trás (fakie), o personagem gira o corpo junto. As animações aprovadas não mudam.

## O que vi no material (`videos/180_no_skate/folha_1.jpg`, `folha_2.jpg`, `zoom_jogador.jpg`)
- Antes do pulo ele anda de costas para a câmera, de frente para o rumo (folha 1, quadros 0–8).
- Durante o 180 o corpo gira pouco e de um jeito estranho (zoom, linha 1, 4º quadro).
- Depois do pouso o corpo fica virado PARA a câmera e não volta mais (folha 1, quadros 9–19; folha 2, 20–23). Com W o skate
  vai para a frente e o corpo continua virado para trás.

## Causa (procurei em `Scripts/Skate.cs` e nos clipes `Resources/skate_mn_*` e `pose_skate_mn_*`)
1. **O giro é contado duas vezes** — `Skate.cs:1138` na HEAD (hoje :1149). `if (Mathf.Abs(gv.w) > 1f) rotCorpo = AngleAxis(gv.w*e)…`
   gira a raiz do corpo 180° (GIROS: fs_180 −180, bs_180 +180, bigspin +180). Mas desde 18/10 os clipes `fs_180`, `bs_180` e
   `bigspin` são ASSADOS e APROVADOS (`vm_*_APROVADA`) e já giram o corpo no quadril (fs_180: quadril de 56,6° → −126,8° = +176,6°;
   bs_180/bigspin: 74,7° → −101,6° = −176,3°). O código já pulava o giro do SHAPE no clipe assado ("assada: o giro já vem no
   clipe", :1120 HEAD), mas esqueceu o giro do CORPO. Somados, os dois se anulam: no ar o corpo quase não gira e o fim do pouso
   fica sem a meia-volta ("não termina a animação").
2. **Fim do pouso deixava em fakie** — `Skate.cs:1105-1113` na HEAD (hoje :1105-1120). Depois do 180 o código alternava `fakie`.
   Em fakie, `YawCorpo = yaw + π`: o corpo fica 180° contra o rumo e pula de uma vez para essa pose (quadril 53,2° → −116,8°, um
   salto de 170°). W continua levando o skate para `Tri.Frente(yaw)`, então ele anda "de costas". É o que aparece no vídeo.

## O que mudei (só `Skate.cs`, edição mínima com a trava; reaproveita o `giroVis`/`MeiaVolta` do item 01, sem sistema paralelo)
- `Skate.cs:1146-1149` (ramo Pop/Ar/Pouso): `if (!c.assado && Mathf.Abs(gv.w) > 1f) rotCorpo = …`. O giro calculado do corpo
  agora só vale para clipe NÃO assado (o pulo de reserva com o corpo do ollie, quando falta o clipe da manobra).
- `Skate.cs:1106-1120` (case `Anim.Pouso`, marca `VIRA_CORPO_180`): `viraCorpo` substitui o `fakie = !fakie`.
  - Vinha **de fakie**: o 180 já o deixa de frente, então fica `fakie = false`.
  - Vinha **de frente**: fica `fakie = false` e chama `MeiaVolta(viraCorpo180Tempo)`. Corpo e shape começam exatamente na pose
    em que o clipe terminou (180° contra o rumo) e giram juntos até ficarem de frente para o rumo.
  - O shove-it (`shapeVirado`) segue como estava.
- `Skate.cs:852-854`: o campo `public float viraCorpo180Tempo = 0.45f` (duração da meia-volta, ajustável no Inspector).
- O rumo físico (`yaw`, `v`) NÃO é invertido. Diferente da rampa do item 01 (lá o skate passa a descer para o outro lado,
  `yaw += π`), aqui o skate continua andando para o mesmo lado e só o corpo estava virado. Inverter o `yaw` faria o skate andar
  para trás. A conta abaixo mostra que, sem inverter, `Rot(yaw)·AngleAxis(giroVis=180)` é exatamente a pose do fim do clipe e que,
  com o giroVis indo a 0, a pose chega ao "de frente".
- As animações aprovadas não foram mexidas: os sha1 dos 6 clipes (fs_180, bs_180, bigspin; shape e pose) estão conferidos em
  `conferir_180.py`. Nenhum osso foi tocado, só a rotação da raiz (sem risco de membro torcido).

## Conta (prova pelo código) — `python tools/pedidos_2026-12-02/09_skate_180/conta_180.py`
Valores lidos dos clipes aprovados e passados pelas fórmulas do Skate.cs. Rumo = 0°, e "de frente" = quadril 63,2° com shape 0°
(o clipe Andar):

| manobra | caso | ANTES: quadril no Andar | DEPOIS: 1º quadro do Andar (salto do quadril / shape) | DEPOIS: fim |
|---|---|---|---|---|
| fs_180 | vindo de frente | −116,8° (180° = DE COSTAS) | −116,8° (10° / 25°), giroVis 180→0 | 63,2°, shape 0°, rumo 0° = DE FRENTE |
| fs_180 | vindo de fakie | 63,2° | 63,2° (10° / 25°) | DE FRENTE |
| bs_180 | vindo de frente | −116,8° (DE COSTAS) | −116,8° (15° / 38,5°) | DE FRENTE |
| bs_180 | vindo de fakie | 63,2° | 63,2° (15° / 38,5°) | DE FRENTE |
| bigspin | vindo de frente | −116,8° (DE COSTAS) | −116,8° (15° / 38,5°) | DE FRENTE |
| bigspin | vindo de fakie | 63,2° | 63,2° (15° / 38,5°) | DE FRENTE |

Fica um salto pequeno (10–15° no quadril, 25–38° no shape) na emenda do último quadro do clipe aprovado com o Andar. Ele já
existia antes da correção na mesma emenda: o clipe aprovado termina antes de completar 180°. Não mexi nisso porque não foi
pedido e porque mudaria a animação aprovada.

## Conferência contra regressão — `python tools/pedidos_2026-12-02/09_skate_180/conferir_180.py`
Reprova se (1) `gv.w` voltar a girar o corpo do clipe assado, (2) o fim do pouso perder a `VIRA_CORPO_180` ou voltar a
alternar `fakie` depois do 180, ou (3) o sha1 de algum clipe aprovado mudar.
- No código novo: `CONFERENCIA 180: OK`
- Na cópia da HEAD (antes): reprova (sem `!c.assado`, sem `VIRA_CORPO_180` e alternando `fakie` — conferido).

## Compilação (Unity, sem Play)
- Não consegui pegar a trava do Unity: o item 16 está com ela desde 16:07 (`dono.txt` = "item 16 (grafites) 02/12 16:07").
  Tentei em primeiro plano das 16:21 às 16:36 e parei. Não deixei espera nenhuma em segundo plano e não gravei dono.txt.
  Por isso o `item09_compilar.cs` NÃO foi rodado por mim.
- Mesmo assim, o editor compilou o Skate.cs com a minha correção. O Unity foi aberto às 16:20 (Editor.log:
  `Successfully connected … 2026-12-02T19:20:19Z`). O Skate.cs mudou pela última vez às 16:15:15, antes da abertura, e as marcas
  `VIRA_CORPO_180` e `!c.assado && Mathf.Abs(gv.w)` estão no arquivo. A compilação da abertura (`CompileScripts: 110817 ms`,
  `Asset Pipeline Refresh … InitialRefreshV2`) não deu nenhum `error CS` no Skate.cs. Nele só aparece o aviso antigo
  `Skate.cs(487,55): warning CS0414: The field 'Skate.tRemada' is assigned but its value is never used`.
- Os únicos `error CS` do Editor.log (6 linhas, 2 erros repetidos 3 vezes) são de OUTRO arquivo, que não toquei:
  `Pipa.cs(570,13): error CS0103: The name 'SegurarAvoadaNaCidade' does not exist` e
  `Pipa.cs(573,62): error CS0103: The name 'PousoNaCidade' does not exist`. Devem ser do item que mexe na pipa (05/07). O Pipa.cs
  foi gravado de novo às 16:23. Enquanto esse erro existir, o Unity não troca o assembly, então o Play ainda não tem a correção.
- `git status PipaVerse-Unity63/ProjectSettings`: limpo (nada mudou).

## Arquivos (para o commit)
- alterado: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs` (só as 3 partes acima do item 09; o resto do diff é do item 01)
- alterado: `tools/pedidos_2026-12-02/COMBINADO.md`
- criado: `tools/pedidos_2026-12-02/09_skate_180/RELATORIO.md`
- criado: `tools/pedidos_2026-12-02/09_skate_180/conferir_180.py`
- criado: `tools/pedidos_2026-12-02/09_skate_180/conta_180.py`
- criado: `tools/pedidos_2026-12-02/09_skate_180/antes/Skate_2026-12-02_HEAD.cs` (cópia de antes)
- criado: `tools/ue/rs/item09_compilar.cs`
- apagado: nenhum

## Status
APLICADO no código. Conta e conferência OK, e 0 `error CS` no Skate.cs na compilação do editor das 16:20.
BLOQUEADO só na recompilação com a minha trava: a trava do Unity está com o item 16 desde 16:07. Falta o coordenador (ou o
próximo da fila) rodar `bash tools/rs.sh item09_compilar.cs 60` com a trava, fora do Play, depois que o erro do Pipa.cs (outro
item) for corrigido. Quem testa no Play é o Eduardo.

## Resumo para o coordenador (≤ 12 linhas)
1. Causa A: Skate.cs:1149 girava a raiz do corpo 180° (GIROS gv.w), e os clipes assados aprovados fs_180, bs_180 e bigspin já giram ~177° no quadril. Os dois se anulavam.
2. Causa B: Skate.cs:1105-1120 deixava em fakie depois do 180. O corpo pulava 170° e ficava de costas para o rumo, e W andava "de costas".
3. Correção: gv.w só no clipe NÃO assado; no fim do pouso, `VIRA_CORPO_180` deixa fakie=false e, vindo de frente, gira o corpo e o shape com o `MeiaVolta` (giroVis) do item 01 em 0,45 s (`viraCorpo180Tempo`).
4. O rumo (yaw/v) não é invertido: o skate segue para o mesmo lado (conta em conta_180.py, 6 casos, fim a 0° do "de frente").
5. Animações aprovadas intactas (sha1 conferidos); nenhum osso tocado.
6. Contra regressão: conferir_180.py dá OK agora e reprova a HEAD.
7. Compilação: 0 erros no Skate.cs na compilação de abertura do editor (16:20). Recompilar com a trava ficou BLOQUEADO (item 16 com a trava desde 16:07).
8. ATENÇÃO: o Editor.log tem error CS0103 no Pipa.cs:570/573 (SegurarAvoadaNaCidade/PousoNaCidade), de outro item. Isso segura o assembly.
9. Arquivos: Skate.cs, COMBINADO.md, 09_skate_180/{RELATORIO.md, conferir_180.py, conta_180.py, antes/Skate_2026-12-02_HEAD.cs}, tools/ue/rs/item09_compilar.cs.
10. Trava do Skate.cs solta; não gravei nada na trava do Unity; nenhuma espera aberta.
