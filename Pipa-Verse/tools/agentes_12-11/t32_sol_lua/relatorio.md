# t32 — Sol e lua fixos no céu (12/11/2026)

**Pedido do Eduardo:** "O sol e a lua precisam ser fixos no céu e só ir sumindo conforme passa o dia e a noite."

## Causa (antes)
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CicloDiaNoite.cs`, `Aplicar()` (linhas 260–279 do original):
o sol cruzava o céu de leste a oeste (elevação `sin(f·π)·62°`, giro `solYaw0 + (f−0,5)·150°`, um passo de 0,3° a cada ~3–4 s)
e de noite a mesma luz fazia o caminho da lua (até 38°). O céu `Shaders/CeuNublado.shader` desenhava sol e lua na direção dessa
mesma luz (`_PV_AstroDir`), então os dois andavam juntos com a luz, e a sombra mudava de ângulo o dia todo (150° de giro + 62° de altura).

## O que foi feito (edição mínima, 2 arquivos)
- **CicloDiaNoite.cs**: constantes `SOL_ELEVACAO = 50°, SOL_GIRO = −20°, LUA_ELEVACAO = 38°, LUA_GIRO = +28°` (giro somado ao do sol
  original da cena) e `VisSol(h)` / `VisLua(h)`:
  - sol nasce (aparece) 06h00–07h30, some 16h30–18h00;
  - lua aparece 18h00–19h30, some 04h30–06h00.
  - A luz direcional fica PARADA: de dia aponta do sol, de noite da lua. Só troca de direção às 06h00 e 18h00, quando as duas
    visibilidades são 0 (força 0) → nenhuma sombra pula. Força = força da hora × visibilidade; cor continua a da hora
    (dourado/lua azulada). Sombra = 0,4–1 pela noite (tirado o termo da altura, que não muda mais).
  - Novos globais para o céu: `_PV_SolDir`, `_PV_LuaDir` (w = 1), `_PV_SolVis`, `_PV_LuaVis`. `_PV_AstroDir`/`_PV_Noite` continuam.
- **CeuNublado.shader**: sol desenhado em `_PV_SolDir` com `_PV_SolVis`, lua em `_PV_LuaDir` com `_PV_LuaVis`. Sem os globais
  (w = 0) o shader faz exatamente o de antes.
- Não mexi em duração do dia (t33), noite/exposição (t27) nem postes/janelas (t06).

Cópias de antes: `tools/agentes_12-11/t32_sol_lua/antes/CicloDiaNoite.cs`, `antes/CeuNublado.shader`.
Aplicação/desfazer: `python tools/agentes_12-11/t32_sol_lua/aplicar_t32.py [--desfazer]` (troca só os trechos, confere tudo antes de gravar).

## Prova (FASE B, Play do coordenador)
`bash rs.sh t32_prova.cs 60` (pasta tools) com a cidade carregada → `t32_sol_lua/varredura.txt`, `medidas_depois.txt` (termina em FIM),
fotos `t32_sol_lua/fotos/depois_1_meio_dia_12h00.png`, `depois_2_entardecer_17h15.png`, `depois_3_noite_22h00.png`,
`depois_4_amanhecer_06h45.png` — mesma câmera (mira o meio entre o sol e a lua, pitch 0,55). Devolve hora e câmera no fim.

## Status

## Fase B (22:00) — veredito: FIXO = PASSOU · "ir sumindo" = FALHOU (correção pronta em rodada2/)
Evidência (`varredura.txt`, `medidas_depois.txt`, fotos `fotos/depois_*.png`, 22:45, céu sem diálogo):
- Sol andou 0,00° e lua 0,00° em 24 h. Nas 3 fotos de dia (06h40, 12h00, 17h10) o disco está no MESMO pixel (556,135); à noite
  a lua aparece em outro lugar fixo (908,272). PASSOU.
- Troca de direção da luz (49,4°) só às 06h00 e 18h00, com a força 0,0003→0 e 0,0004→0: a luz está apagada no instante da troca,
  a sombra não pula (some aos poucos de 16h30 a 18h00 e volta com a lua de 18h00 a 19h30). Sem pulo visível. PASSOU.
- "Ir sumindo": FALHOU. Medi as fotos: o centro do disco vale 225 (branco) às 12h00 (solVis 1,00), às 17h15 (0,50) e às 06h45 (0,50):
  idêntico. Causa: `Shaders/CeuNublado.shader:138` soma `visSol × disco × 9` em HDR — com vis 0,5 ainda é 4,5, e o tonemapping
  deixa branco igual. O disco só apaga quando vis < ~0,1 (os últimos ~18 min do jogo = ~40 s reais antes das 18h): some quase de uma vez.
  Lua igual (`:135`, ×1,8).
- Correção (rodada2, 2 linhas): disco misturado por cima do céu com opacidade = vis e força 9·vis² (lua 1,8·vis). Com vis 1 fica
  igual a hoje; 0,5 = meio transparente; 0,26 = quase sumido; 0 = some. `rodada2/patch_ceu.py` (testado numa cópia: troca só as
  2 linhas; segunda vez responde "já aplicado"), `rodada2/aplicar.sh`, `rodada2/CeuNublado_rodada2.shader` (resultado),
  `rodada2/antes_CeuNublado.shader`. Prova: `tools/ue/rs/t32_prova2.cs` (10 horas, mede o brilho do disco NA FOTO), `rodada2/prova.sh`, `rodada2/ORDEM.txt`.

## Fase C (00:00) — veredito: FIXO = PASSOU · "ir sumindo" = FALHOU (melhorou, mas não basta) → rodada3 pronta
Rodada2 aplicada (CeuNublado.shader, 2 linhas). Prova2 00:37 (`rodada2/prova2.txt`, fotos `rodada2/fotos/`), sem diálogo:
- Fixo: luz em (50,0; 199,4) de 12h00 a 17h55 e (38,0; 247,4) à noite; o sol no mesmo pixel em todas as fotos de dia. PASSOU.
- Disco do sol medido NA FOTO (conferi na mão: o ponto (549,637) é o sol na `17h15.png`): 12h00 225 · 16h45 225 · 17h15 225 ·
  17h30 167 · 17h45 128 (céu 123) · 17h55 109 (céu 112). Com vis 0,50 ainda igual ao meio-dia; some só entre 17h15 e 17h45
  (~64 s reais). Melhor que antes (pela simulação, antes ainda dava ~219 às 17h30 e ~199 às 17h45), mas não "vai sumindo" a
  tarde toda. FALHOU.
- Lua: NÃO medida — o jogador estava na rua do Centro (deixado pelo t27) e a lua ficou atrás do prédio (`22h00.png`, só o brilho
  na quina). Os "disco=25" da lua são céu.
- Rodada3 (definitiva, simulada fora do Unity com ACES + sRGB e o céu tirado dos próprios pixels; o modelo previu 157 onde a foto deu 167):
  força do disco 0,5 + 0,6·vis + 7,9·vis¹² (vis 1 = 9, igual a hoje, o bloom do meio-dia fica), opacidade = vis e `max(…, foto)`
  para o disco nunca ficar mais escuro que o céu (a rodada2 dava 128 com o céu 131 na simulação). Previsto: 16h45 222 · 17h00 200 ·
  17h15 179 · 17h30 157 · 17h45 138 · 18h00 = céu. Lua: 0,35 + 1,45·vis² (vis 1 = 1,8 como antes).
  `rodada3/patch_ceu3.py` (testado em cópia: aceita o arquivo da rodada2 e o original, dá o mesmo resultado; segunda vez "já aplicado"),
  `rodada3/CeuNublado_rodada3.shader`, `rodada3/aplicar.sh`, `tools/ue/rs/t32_prova3.cs` (12 horas, no Campão da Praça, céu aberto),
  `rodada3/prova.sh`, `rodada3/ORDEM.txt`.

## Fase D (01:45) — veredito: SOL = PASSOU (fixo + some aos poucos) · LUA = PROVA INVÁLIDA (não apareceu na foto) → rodada4 só prova
Shader v3 aplicado (0 erro). Prova3 02:03 (`rodada3/prova3.txt`, fotos `rodada3/fotos/`):
- Fixo: luz (50,0; 199,4) de dia, (38,0; 247,4) à noite, sol no mesmo pixel (550,633) em todas as fotos. PASSOU.
- Disco do sol na foto: 12h00 225 · 16h45 225 · 17h00 225 · 17h15 213 · 17h30 177 · 17h45 146 · 17h55 123 (céu 126) — cai em degraus
  desde 17h00 até sumir às 17h55 (~2 min reais); na `17h30.png` o sol já está meio apagado/transparente. Antes (Fase B) ficava 225 até
  ~17h40 e sumia de uma vez. A simulação previa ~10 % abaixo (200/179/157/138), a forma bateu. PASSOU.
- Lua: o jogador NÃO foi para o Campão — erro meu no prova.sh: `bash tel.sh pos "771;0.3;40"` passa "pos" sozinho (o tel.sh lê só $1),
  então só leu o estado. Ficou no Centro e a lua ficou atrás do prédio (`22h00.png`). Os "disco=25" são céu. PROVA INVÁLIDA para a lua.
- Rodada4: `tools/ue/rs/t32_prova4.cs` (= prova3, saída rodada4/), `rodada4/prova.sh` com `bash tel.sh "pos 771;0.3;40"` (um argumento),
  fechar_dialogo depois do teleporte e conferência do estado. Nada a aplicar.

## Fase E (08:37) — veredito: PROVADO NO PLAY (sol E lua fixos, os dois somem aos poucos)
Prova4 08:49 no Campão da Praça do Vento (jogador em (771; 0,5; 40), céu aberto, sem diálogo) — `rodada4/prova4.txt`, fotos `rodada4/fotos/*.png`.
- Fixo: luz em (50,0; 199,4) de dia e (38,0; 247,4) à noite; o SOL no mesmo pixel (550,633) em todas as fotos de dia e a LUA no mesmo
  pixel (911,487) em todas as fotos de noite (conferido nas fotos: a lua está no mesmo lugar às 18h45, 22h00 e 05h15).
- LUA (o que faltava), contraste disco − céu medido na foto: 18h15 **12** · 18h45 **101** · 22h00 **174** · 05h15 **101** · 05h45 **10**.
  Aparece aos poucos (18h15 só um vulto, 18h45 meio transparente), cheia às 22h e some do mesmo jeito de madrugada. Bate com o esperado
  (> 0 às 22h, menor às 18h45/05h15, ≈ 0 às 18h15/05h45). Fotos: `rodada4/fotos/18h15.png`, `18h45.png`, `22h00.png`, `05h15.png`, `05h45.png`.
- SOL: 225 · 225 · 225 · 206 · 163 · 123 · 98 (12h00 → 17h55; céu em volta 162 → 103), contraste 63 → −5: cai aos poucos de 17h00 a 17h55
  e some. Os números são um pouco menores que os da Fase D (213/177/146/123) porque a Fase D mediu com o céu do Centro (o teleporte falhou);
  a forma é a mesma. Foto `rodada4/fotos/17h30.png`: sol meio apagado sobre o céu do entardecer.
- Nada a aplicar; rodada5 não precisa. (Obs.: o cartão "Clique para jogar" aparece no meio das fotos, sem tapar o sol nem a lua.)
