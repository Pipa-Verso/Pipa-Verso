# t04 — Nado lento (12/11/2026)

**Pedido** (vídeo `C:\Users\Usuário\Desktop\Nado lento.mp4`): "Para nadar, está muito lento. Nossa senhora, muito lento."

## Causa (medida no código)
- `Scripts/Jogador.cs:441` `const float NADO_VEL = 1.3f, NADO_VEL_RAPIDO = 1.9f;` → superfície 1,3 m/s (Shift 1,9). Andar a pé é 2,0 e correr 5,2 (`Jogador.cs:231`): nadar era mais lento que andar.
- `Scripts/Jogador.cs:460` aceleração na água 2,5 m/s² (frenagem 1,8).
- `Scripts/Jogador.cs:721` ritmo do crawl = speed/1,3 limitado a 0,7..1,5.
- `Scripts/Mergulho.cs:26` `VEL_SUB = 0.9f` × fator da braçada (média 0,897) = **0,81 m/s** submerso, sem Shift; `Mergulho.cs:217` braçada sempre a 30 q/s.

## Decisão (números)
| | antes | depois |
|---|---|---|
| superfície | 1,3 m/s | **2,6 m/s** |
| superfície + Shift | 1,9 m/s | **3,5 m/s** |
| aceleração / frenagem na água | 2,5 / 1,8 m/s² | 4,5 / 2,6 m/s² |
| submerso | 0,81 m/s | **1,6 m/s** |
| submerso + Shift | 0,81 m/s (Shift não fazia nada) | **2,2 m/s** |

Sem deslizar: as animações aprovadas não mudam (nenhuma junta nova → biomecânica igual à aprovada); só o RITMO acompanha a velocidade.
- Crawl `nadar_APROVADA` (42 q, 1,4 s; `tools/animacao/natacao/nadar_aprovada_fonte.py`): a mão vai de 0,46 m à frente do ombro
  a 0,38 m atrás = 0,84 m por braçada, 2 por ciclo → mão parada na água = 1,2 m/s no ritmo 1 (× escala do corpo). Ritmo = velocidade/(1,2·k):
  2,6 m/s ≈ 2,2× (ciclo ~0,65 s); 3,5 m/s ≈ 2,9× (ciclo ~0,48 s). Limite 3,2×.
- Peito submerso `nadar_submerso_APROVADA` (36 q, 1,2 s): 1,3 m por ciclo (antes 0,97 m); 1,6 m/s → ciclo 0,81 s; 2,2 m/s → 0,59 s.
  O empurrão segue a mesma forma da braçada (puxada/pernada), normalizado para a média dar a velocidade pedida.

Data-driven: `Resources/ajustes_nado.json` + `Scripts/AjustesNado.cs` (classe simples, não é MonoBehaviour).

## Arquivos
- `Scripts/Jogador.cs` (3 trechos: const, PassoAgua, Animar) — cópia antes em `tools/agentes_12-11/t04_nado/antes/Jogador.cs`
- `Scripts/Mergulho.cs` (3 trechos: const, ritmo da braçada, empurrão) — cópia antes em `antes/Mergulho.cs`
- novo `Scripts/AjustesNado.cs`, novo `Resources/ajustes_nado.json`
- patch: `t04_nado/patch_nado.py`; aplicar: `t04_nado/aplicar.sh`; desfazer: `t04_nado/desfazer.sh`

## Prova (FASE B, Play do coordenador)
`bash rs.sh t04_prova.cs 60` com a cidade carregada → roda ~110 s sozinho; resultado em `tools/agentes_12-11/t04_nado/prova.txt`
(espere a linha FIM) e fotos `tools/agentes_12-11/t04_nado/fotos/t04_{antes,depois}_{sup,supS,sub,subS}.png`.
Mede no mesmo Play o ANTES (põe os valores antigos no AjustesNado por reflexão — reproduz exatamente o código antigo) e o DEPOIS
(valores do JSON), no lago (-112,-232): velocidade média real e "mão na puxada" (velocidade da mão no mundo debaixo d'água; ≈ 0 = sem
deslizar). Desliga CorpoAtivo/QuedaAltura/SensorImpactoMundo do jogador (armadilha do teleporte na água) — não religa (fim do teste = sair do Play).
No fim devolve os valores do JSON.

## Status
(preenchido abaixo)

## Fase B (22:00) — veredito: PROVA INVÁLIDA (números bons, fotos inválidas)
Avaliado em 12/11 (agente de avaliação, sem Unity). A prova `t04_prova.cs` rodou às 21:57 (`prova.txt`, linha FIM).
- **Números (valem):** mesmo Play, mesmo lago, ANTES × DEPOIS:
  superfície 0,88 → 1,81 m/s (×2,06) · Shift 1,32 → 2,37 (×1,80) · submerso 0,81 → 1,60 (×1,98) · submerso+Shift 0,81 → 2,22 (×2,74).
  O submerso bate o alvo exato (1,60/2,20). A superfície ficou em ~0,69× do alvo **antes e depois** (0,88/1,3 = 0,68; 1,81/2,6 = 0,70;
  2,37/3,5 = 0,68). Causa: `Jogo.cs:15-16`, passo fixo de 1/60 s com `MAX_STEPS = 3` → no máximo 50 ms de jogo por quadro. O editor
  estava a ~11–14 fps (vigia do t36 no mesmo Play), então o mundo andou a ~0,7× do relógio. O Mergulho usa o dt do quadro, por isso o
  submerso não sofre. Em tempo de jogo a superfície fica em 1,81/0,69 ≈ 2,6 m/s, como pedido. (O mesmo vale para andar/correr com
  fps < 20; isso fica fora do t04.)
- Mão na puxada: superfície −0,51 m/s (antes −0,48: não piorou; o resto é a câmera lenta de 0,7× do mundo contra a animação em tempo
  real). Submerso −0,08/−0,07 (antes −0,40/−0,43): **sem deslizar**.
- **Fotos inválidas:** as 8 fotos (`fotos/t04_{antes,depois}_*.png`) mostram a câmera presa no diálogo do Digo ("Esse é o Marreco…"),
  e não o nado. No `sub` só se vê o filtro de embaixo d'água. Além disso, a prova deixou o jogador no lago, e o t11, o t13 e o t29
  herdaram isso.
- **A pasta antes/ estava errada (corrigido agora):** `antes/Jogador.cs` e `antes/Mergulho.cs` já tinham o patch do t04 (o aplicar.sh
  copiou o "antes" depois de um 1º patch). Reconstruí com `reverter_antes.py`, que inverte só os 3+3 trechos do `patch_nado.py` no
  arquivo atual de Assets e preserva o t17/item 10:
  - `antes/Mergulho.cs` = git HEAD (conferido);
  - `antes/Jogador.cs` = Assets sem o t04 (o diff está só nos 3 trechos).

  As cópias contaminadas ficaram em `antes/contaminado_com_patch_t04/`. O `desfazer.sh` agora inverte os trechos no disco e não copia
  mais o antes/ inteiro por cima. Não toquei em Assets.
- **Rodada 2:** `tools/ue/rs/t04_prova2.cs` (0 erros compilando fora do editor, `rodada2/compilar_prova.py`):
  - fecha o diálogo;
  - mede também VEL_JOGO (Jogador.speed = tempo de jogo) e o fps;
  - tira as fotos `fotos/t04_r2_*.png`;
  - devolve o jogador ao ponto inicial.

  Comandos: `rodada2/ORDEM.txt`.

## Fase C (00:00) — veredito: PASSOU
A prova `t04_prova2.cs` rodou às 00:37 (`prova2.txt`, `faseC/t04_nado.txt`), com o diálogo fechado e o editor a 9–10 fps.
- **Velocidade em tempo de jogo (VEL_JOGO = Jogador.speed), superfície:** antes 1,30 / Shift 1,90 → **depois 2,60 / Shift 3,50 m/s**,
  exatamente os valores pedidos (`ajustes_nado.json`).
- **Submerso** (o Mergulho anda com o dt do quadro, então a medida real é a do jogo): antes 0,81 / 0,81 → **depois 1,61 / 2,19 m/s**
  (alvo 1,60 / 2,20). O Shift submerso agora funciona.
- **"VEL_JOGO = NaN" não é erro:** a prova2 só soma `Jogador.speed` na superfície (no submerso quem move é o Mergulho e o
  `Jogador.speed` não é atualizado). Nas 4 linhas submersas o NaN é esperado; nelas vale a VELOCIDADE_MEDIA real.
- **Sem deslizar:**
  - Submerso: mão na puxada −0,12 / +0,02 m/s (antes −0,38 / −0,39).
  - Superfície: mão −0,91 / −1,35 com o mundo em câmera lenta (fator f = real/jogo = 1,46/2,60 = 0,56). Com a animação em tempo real e
    o corpo a f×v, o esperado é (f−1)·v = −1,14 / −1,54. O medido fica ~20 % acima disso, ou seja, com o jogo a 1× a mão fica parada na
    água. Antes dava o mesmo padrão: −0,65 medido, −0,59 esperado.
- **Fotos válidas:** `fotos/t04_r2_depois_sup.png` mostra o jogador nadando no lago, sem diálogo. A `t04_r2_depois_sub.png` está com a
  câmera embaixo d'água (filtro verde).
- Observação fora do t04: com fps < 20 o jogo inteiro anda em câmera lenta (`Jogo.cs:16`, `MAX_STEPS = 3`). Em fps normal isso não
  acontece.
- **Status: FEITO E VISTO NO PLAY.** Sem rodada 3.
