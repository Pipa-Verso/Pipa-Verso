# Item 04 — lote 02/12/2026 — "porra azul que parece calçada" — RELATÓRIO (rodada 4, refeito depois da 3ª reprovação do CQ)

## Pedido (frase dele)
"Cara eu já mandei voce remover essa porra azul ai que parece calcada que ta espalhada pelo mapa, o mapa todo ta cheio dessa
merda ai, isso não deveria nem existir, remove essa porra"

## O que vi no material
- `imagens/item04_azul_1.png`: faixas azul-acinzentadas largas entre a rua e os prédios (cor no jogo ≈ 100/112/132; a calçada ao lado
  ≈ 170/140/105), também no minimapa.
- `imagens/item04_azul_2.png`: frente do parque: faixa azul colada na cerca e, entre ela e a rua, uma faixa bege; pontas bege por
  cima do azul (as emendas entre as duas peças).
- Foto aérea do mapa do jogo (`Resources/Mapa/foto_aerea.png`, 04/11; recorte `aerea_parque.png`): o azul é a faixa dos prédios em volta
  do quarteirão do **Bairro_Parque** e o anel junto da cerca.

## Histórico (procurei antes)
- 26/11 T06b "chão azul" (`tools/pedidos_2026-11-26/t06b_chao_azul/`, commits 407ae6d50 e bba17b0b5): tirou o material azul
  `Rua_Calcada_Centro` (Concrete014) das calçadas do Centro. O item 7b (30/11, c0d499665) **colocou de volta 1.871 triângulos** desse
  azul em 14 calçadas do Centro — regressão, agora corrigida (abaixo).
- 12/11 t20 (`tools/agentes_12-11/t20_sombra_chao/relatorio.md`): as trilhas do mesmo gerador do Parque saíam "ao avesso" e
  apareciam escuras — mesmo defeito.

## CAUSA REAL (provada nos arquivos)
1. **Piso de cabeça para baixo.** As malhas `Bairro_Parque_Piso_quarteiroes` (faixa dos prédios) e `Bairro_Parque_Calcada_interna`
   (anel da cerca), como o gerador do Parque as criou (`Malha.faixa`, item 4), têm o tampo virado para baixo (versões de antes do 7b,
   git `c0d499665^`). A `Calcada_externa` da beira-rua estava certa (bege).
2. **Material de dupla face.** `Rua_Calcada.mat` (e o antigo `calcada.mat`) têm `_Cull: 0`: a face virada não some, aparece pelo verso
   e o URP Lit a acende com a normal para baixo → só a luz ambiente de baixo = **mancha azul-acinzentada**. (O editor hoje mostra bege
   porque o 7b desvirou essas malhas em 30/11; ver 3.)
3. **É o que o jogo dele mostra:** a cópia de build `D:/Pipa Verse/PipaVerse-Web` (a que vira o .exe) ainda tem os pedaços do Parque
   virados (WebGerado/PisosCelula gerados antes do 7b).
4. **Origem no gerador (arquivo:linha):**
   - `tools/parque/gerar_parque.py` `Malha.faixa` (linha ~264 antes da correção): o quad `(b+i, b+i+1, b+k+i+1, b+k+i)` com o contorno
     anti-horário e o lado de fora por último sai com a face para baixo.
   - `tools/arena/arena_lib.py:148` `bm_faixa`: mesmo quad → `Bairro_Arena/Rua_asfalto` virado (em uso no jogo).
5. **No mapa inteiro, pelo código dos geradores:** o mesmo quad sem orientação está em `bm_faixa` (Arena) → `Bairro_Arena/Rua_asfalto`
   também saía virado. O material azul do T06b voltou só nas 14 calçadas do Centro, pelo `gerar_b.py` do 7b (escolhia a submalha do topo
   pela maior área e podia cair no slot azul).

## O que fiz
### Parque (a faixa azul das fotos)
1. Rodada 1: APAGUEI da cena fonte `ReeloCityBairros/Bairro_Parque/Piso_quarteiroes` e `.../Calcada_interna` e as 2 malhas.
2. **As calçadas boas que o 7b tinha fundido continuam, como RECORTE do chão que já existia** (`recortar_calcadas_parque.py`):
   - Fonte: as próprias malhas que estavam na cena antes do item 04 (o piso aprovado do 7b; cópias em
     `antes/Bairro_Parque_Piso_quarteiroes.asset` e `antes/Bairro_Parque_Calcada_interna.asset`).
   - Pelo código: o buffer de vértices é copiado byte a byte (`t06b.regravar` só regrava o índice e os descritores de submalha,
     `tools/pedidos_2026-11-26/t06b_chao_azul/aplicar.py`, função `regravar`). Nenhum vértice novo, nenhum movido, nenhum triângulo
     novo. Ficam os triângulos (topo e parede) cujo centro está FORA da faixa dos prédios / anel da cerca originais (polígono das malhas
     de antes do 7b, `git show c0d499665^`, que são as viradas = o azul); saem os de dentro. Beira-rua: 2.977 de 6.909 triângulos de topo
     + 190 de 206 de parede; anel da rua: 938 de 1.439 + 8 de 8. `conferir_item04.py` reprova se o buffer de vértices deixar de ser o do 7b.
   - Objetos na cena fonte: `ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua` (ReeloCity.unity, linha ~1679475) e
     `.../Calcadas_Parque_anel_rua` (linha ~3486751); malhas `Recortes/Bairro_Parque_Calcada_beirarua.asset` / `_anel_rua.asset`; materiais
     Rua_Calcada + Meio_fio.001. O prefixo "Calcadas" faz o sistema que já existe, `Scripts/Mundo/CorrecaoCalcadas.cs` (`Prefixos`, linha 28),
     pôr em runtime a saia de meio-fio na borda aberta (calçada → grama). Nenhuma peça inventada.
   - É a calçada da beira-rua (`Calcada_externa` + `Calcada_saida_*`, objetos próprios até o 7b de 30/11 fundi-las) e a calçada da
     MalhaViaria que o 7b fundiu no anel. Prints do editor fora do Play, mesma câmera antes × depois: `prova_parque_antes_depois.png`;
     nível da rua: `depois_parque_predios.png`; de cima: `depois_parque_cima.png`. Apagar também isso deixaria a rua do Parque sem calçada
     e desfaria a correção aprovada do 7b (lei sem regressão).
3. **Fresta fechada no chão certo:** onde a faixa saiu o chão é a grama da cidade (`Chao_grama_cidade`, y −0,08, com colisor). Os
   57 `Bairro_Parque/Predio_*` desceram 0,10 (base 2 cm na grama; as escadas de agarrar, filhas, junto) e as 311 peças da cerca +
   12 pilares de portão desceram 0,08 (mesma folga de antes). `Resources/escadas_mao.json`: as 104 escadas desses prédios −0,10 (topo e
   chão) para a subida casar. Aplicador `tools/ue/rs/item04_aplicar2.cs` (simular → aplicar, trava, fora do Play, cópia
   `antes/ReeloCity_antes_item04_r2.unity`); log `aplicar2_log.txt` ("não achados 0", "MOVIDOS 380", cena salva).
### Centro (regressão do T06b) — APAGADO, nada trocado de material
4. A troca de material feita na rodada 2 foi DESFEITA (as 15 malhas voltaram aos originais). `item04_centro_apagar.py` APAGOU os
   2.556 triângulos do slot Rua_Calcada_Centro: pelo código só a submalha 0 fica vazia (`t06b.regravar`); vértices, UV e as outras
   submalhas ficam byte a byte (ex.: calçada 7, submalhas [372, 610] → [0, 610]). Arquivos: 14 `Recortes/Bairro_Centro_Calcada_quadra_N.asset`
   (4, 7, 8, 9, 12, 15, 16, 17, 18, 20, 21, 22, 23, 25 — a 15 é a malha do colisor) e `MalhasCortadas/Calcada_quadra_15_t18.asset` (visual da 15).
   Chão que já existe embaixo, pelos objetos da cena fonte (ReeloCity.unity): `ReeloCityBairros/MalhaViaria/Asfalto_base` (linha ~382556,
   base de asfalto sob as quadras do Centro — é o que fica à mostra na quadra 15), `MalhaViaria/Calcadas` (~2105929; quadras 16, 17, 18,
   20, 21, 22, 23), as calçadas vizinhas `Bairro_Centro/Calcada_quadra_7` / `_12` / `_20` / `_21` / `_25` (~1082137, ~3619308, ~2585823,
   ~2732170, ~1963144 — as quadras 7/12, 20/21, 21/25 se sobrepõem na divisa), `MalhaViaria/Lotes_predios_removidos` (~1215364),
   `MalhaViaria/Calcada_encosto_T1` (~1139715), `Rua_SO_h3_1` (~1403712) e os pisos térreos dos prédios (Torre_T6_SO_torre_bulevar ~2926580,
   Torre_T7_SO_torre_azul ~3252424; quadras 4, 7, 9, 21). Print do editor fora do Play: `depois_centro_cima.png` (Centro sem azul).
   Cópias: `antes/centro_apagar/`, `antes/centro_original_git/`; desfazer: `item04_centro_apagar.py --desfazer`.
### Arena
5. `desvirar_arena_asfalto.py`: `Recortes/Bairro_Arena_Rua_asfalto.asset` desvirado (ordem dos triângulos, normal × −1, tangente.w × −1):
   tampo para cima (mesmo conserto do t20 de 12/11).
### Geradores (para nada disso voltar)
6. `tools/parque/gerar_parque.py`: não cria mais `Calcada_interna` nem `Piso_quarteiroes`; `Malha.faixa` sempre orienta o tampo para cima;
   prédios `DZ_PREDIO_SEM_PISO = −0,10`, cerca/portões `DZ_CERCA_SEM_ANEL = −0,08`.
7. `tools/arena/arena_lib.py` `bm_faixa`: tampo sempre para cima (`normal_flip` se z < 0).
8. `tools/pedidos_2026-11-29/i07b_calcadas/gerar_b.py`: não lista mais as 2 peças do Parque; topo e parede NUNCA no slot do
   Rua_Calcada_Centro (`AZUL_T06B`). `gerar_c.py`: Rua_Calcada_Centro não vai mais para a submalha 2 da Calcadas.
   Setores/PisosCelula/O12 copiam da cena fonte → saem certos na regeração.

## Fotos do editor (fora do Play)
Antes × depois do Parque (mesma câmera): `prova_parque_antes_depois.png`. Antes: `editor_parque_com.png`. Depois: `depois_parque_cima.png` (de cima), `depois_parque_lado.png` (de lado), `depois_parque_predios.png`
(nível da rua: calçada bege da beira-rua, prédios assentados na grama), `depois_parque_cerca.png` (cerca na grama, calçada bege
até a rua), `depois_centro_cima.png` (Centro sem azul, depois de apagar).

## Conferência contra regressão
`python tools/pedidos_2026-12-02/04_mancha_azul/conferir_item04.py` → **OK**. Reprova se: a cena voltar a usar as malhas viradas; as calçadas
boas do Parque sumirem ou tiverem topo virado; qualquer calçada do Centro tiver triângulo no slot azul ou se as outras submalhas mudarem em relação ao original (= azul trocado de material em vez de apagado); o asfalto da Arena virar de novo;
os geradores perderem qualquer uma das correções acima. `--derivados` (depois da regeração) reprova se algum setor/núcleo ainda tiver
pedaço das malhas viradas do Parque. Unity: 0 `error CS`; ProjectSettings revertido (o editor tinha regravado ícones vazios, não era meu).

## Arquivos (para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (só a parte do item 04: 2 objetos apagados, 2 calçadas recortadas Calcadas_Parque_*, 380 movidos; outros itens mexeram na mesma cena)
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_{4,7,8,9,12,15,16,17,18,20,21,22,23,25}.asset`
- `PipaVerse-Unity63/Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset`
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Arena_Rua_asfalto.asset`
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/escadas_mao.json`
- `tools/parque/gerar_parque.py`, `tools/arena/arena_lib.py`, `tools/pedidos_2026-11-29/i07b_calcadas/gerar_b.py`, `tools/pedidos_2026-11-29/i07b_calcadas/gerar_c.py`
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção Item 04)
(os outros `tools/arena/*` e `tools/parque/*` que o git mostra como M não são meus)
Criados:
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_beirarua.asset` + `.meta` (recorte do piso do 7b)
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_anel_rua.asset` + `.meta` (recorte do piso do 7b)
- `tools/ue/rs/item04_foto.cs`, `item04_foto2.cs` (só fotos), `item04_aplicar.cs`, `item04_aplicar2.cs`, `item04_renomear.cs`
- em `tools/pedidos_2026-12-02/04_mancha_azul/`: RELATORIO.md, conferir_item04.py, item04_centro_apagar.py, recortar_calcadas_parque.py, prova_parque_antes_depois.png, desvirar_arena_asfalto.py,
  escadas_parque.py, regioes_parque.py, apoiados_parque.py, mover_parque.tsv, apoiados_parque.tsv, leitor.py,
  escrever_malha.py, normais_celula.py, normais_discordam.py, invertidos.py, invertidos_usados.py, censo_azul_jogo.py, pisos_virados_cena.py,
  azul_submalhas.py, mats_azulados.py, onde_azul.py, normais.py, normais2.py, tangentes.py, uv_grupos.py, uv_celula.py, rodar_foto.sh,
  rodar_aplicar.sh, rodar_r2.sh, modo.txt, modo2.txt, *.tsv/*.txt de medição (pisoscelula_normais.tsv, normais_discordam.tsv,
  invertidos_projeto.txt, invertidos_usados_projeto.txt, fontes_normais.tsv, pisos_virados_cena.txt, censo_azul_jogo.tsv, velhos.tsv,
  web.tsv, web_parque_celulas.tsv, novos.tsv, arena_depois.tsv, teste.tsv, azul_hoje.txt, outros_azuis.txt, mats_azulados.txt, onde_*.txt,
  aplicar_log.txt, aplicar_saida.txt, aplicar2_log.txt, foto_saida.txt, r2_saida.txt), regioes_parque.pkl, regioes_parque.png,
  aerea_parque.png, foto_aerea_reduzida.png, editor_*.png (4), depois_*.png (5), `novos/` (as 2 malhas recortadas)
Removidos por mim (lei: sem medição por script para provar): `tools/ue/rs/item04_centro_chao.cs`, `tools/ue/rs/item04_foto3.cs`,
`04_mancha_azul/prova_calcadas_parque.py`, `centro_chao.txt`, `centro_chao_saida.txt`, `gerar_calcadas_parque.py` (substituído pelo recorte)
e o bloco de sonda do `item04_foto2.cs`.
Apagados:
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Piso_quarteiroes.asset` + `.meta`
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_interna.asset` + `.meta`
NÃO commitar: `antes/` (cópias de segurança, ~150 MB).

## Derivados (combinado no COMBINADO.md)
A regeração de Gerado/PisosCelula + Gerado/Cidade/Setores + núcleo Gerado/Cidade/ReeloCity.unity, seguida de
`python tools/pedidos_2026-12-02/04_mancha_azul/conferir_item04.py --derivados`, fica com o COORDENADOR, uma vez, no fim das tarefas de cena
(itens 02, 03, 04, 11, 13, 15, 16, 17) — está escrito no COMBINADO.md. A cópia de build PipaVerse-Web recebe na próxima sincronização da build.

Status: **APLICADO** na fonte, nas malhas, no JSON e nos geradores (derivados: com o coordenador, combinado no COMBINADO.md)

---
Resumo para o coordenador (≤ 12 linhas):
- CAUSA: faixa dos prédios e anel da cerca do Parque eram pisos DE CABEÇA PARA BAIXO (gerador `Malha.faixa`; mesmo bug no `bm_faixa` da Arena) com material de dupla face (`_Cull: 0`) → aceso por baixo = azul. A PipaVerse-Web ainda tem os pedaços antigos.
- Parque: faixa e anel virados APAGADOS (grama da cidade embaixo); a calçada da beira-rua que o 7b fundiu ficou como recorte das malhas do 7b (mesmos vértices, só índice), objetos Calcadas_Parque_* (saia pelo CorrecaoCalcadas).
- Sem fresta: 57 prédios −0,10 e 323 peças de cerca/portão −0,08 na grama; 104 escadas do escadas_mao.json −0,10.
- Centro: 2.556 triângulos do azul do T06b APAGADOS (só índice; nada trocado de material); embaixo: Asfalto_base, Calcadas, calçadas vizinhas, pisos dos prédios.
- Arena: `Bairro_Arena_Rua_asfalto` desvirado. Geradores corrigidos: gerar_parque.py, arena_lib.py, gerar_b.py, gerar_c.py.
- Prova: código + prints do editor fora do Play; scripts de medição removidos (lei). `conferir_item04.py` = OK.
- 0 error CS; ProjectSettings limpo; travas soltas.
- COORDENADOR (COMBINADO.md): no fim das tarefas de cena, regerar PisosCelula/Setores/núcleo e rodar `conferir_item04.py --derivados`.
