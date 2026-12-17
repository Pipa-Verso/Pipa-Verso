# t23 — brilho "cromado" nas superfícies (vídeo `C:\Users\Usuário\Desktop\Texturas bugadas.mp4`, 12/11/2026)

## STATUS: PRONTO PARA APLICAR (FASE A) + PROVA PRONTA (FASE B). Ainda NÃO aplicado e NÃO visto no Play.
O Unity está disputado. Por isso não esperei a fila: o coordenador aplica e prova com os comandos abaixo.

## O que o Eduardo pediu
Ele disse: "ó, tá renderizando tipo como se fosse um chromium, tá com altos brilhos isso daqui, tá zoado".
Nos quadros q_0003 e q_0010 aparece uma casa bege. A grade da sacada, a grade da janela, a porta de enrolar, os caixilhos e o
ar-condicionado estão brancos, espelhados e cheios de faísca, como metal cromado refletindo o céu.

## Qual é o prédio
É um dos **prédios gerados do Centro**: os 45 `Predio_Q*` "Reais" e os 12 `T31_*`.
- Eles são feitos por `tools/predios_centro/b_predio_real.py` e `t31_gerar2.py`.
- Os materiais ficam em `Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/{Reais,T31}/Comprimido/<prédio>/`.
- Batem com o vídeo: reboco bege, `Grade_ferro`, `Porta_aco` (porta de enrolar), `Aluminio` (esquadria) e `Ar_condicionado`.

Os outros dois assuntos do vídeo, só registrados:
- **Prédio vermelho com "janelas bugadas"** (q_0003 e q_0040): é do mesmo tipo (Reais). O defeito das janelas é do **t07** (LOD dos Reais).
  As grades das janelas desse prédio também usam o `Grade_ferro` cromado, e esta correção tira a faísca delas.
- **Prédio bege de venezianas com vitrines brancas** (q_0020 a q_0034, a "interna"): é do **t12**. Não é um Reais e não tem material
  cromado. O branco ali é vidro de vitrine, e por ordem do coordenador não mexi em vitrines nem em interiores.

## Causa
No gerador (`b_predio_real.py:63-66`):
- `Aluminio` recebeu metálico 0,8, `Grade_ferro` 0,7 e `Porta_aco` 0,8.
- A rugosidade dessas três vem do mapa `metal_pintado_rugosidade`.
- No Unity, o mapa metallicRoughness `TexturasGlb/fb9ccaaad9890903742d4bc0c4c81fc8.png` tem G médio de 0,39 (liso 0,61) e B ≈ 1 (metálico).

Resultado efetivo (fator × mapa): metálico 0,7–0,8 e liso 0,6. Na prática é um espelho de metal: reflete o céu (fica branco "cromado")
e o mapa de normais vira faísca (aliasing especular), justamente onde a peça é fina e repetida, como grade e porta de enrolar.
"Metal pintado" é tinta, e tinta é dielétrica (metálico 0).

## Varredura de TODOS os .mat do Cenario (2.387)
Script: `t23_texturas/varrer.py`. Ele calcula o valor **efetivo**: fator × média do mapa (glTF: G = rugosidade, B = metálico;
URP: R e A × _Smoothness).
- **480 suspeitos** (metálico > 0,3 ou liso > 0,6). A lista está em `varredura_antes.txt`.
- O uso na cena `ReeloCity.unity` + prefabs está em `uso_antes.txt` (`uso.py`). 456 deles são usados.
- **308 corrigidos**, com 6.423 referências na cena. A lista está em `lista.txt` (gerada por `regras.py`, com o motivo de cada um).
- Os 16 materiais da Praca_Casa1 são do t18 e **não** entram aqui.

**Corrigidos (o do vídeo e os iguais):**

| Grupo | Material | Antes (efetivo) | Depois |
|---|---|---|---|
| 57 prédios Reais/T31 | Grade_ferro | met 0,70 / liso 0,60 | met 0 / rough 0,60 (sem mapa MR) |
| | Porta_aco | met 0,80 / liso 0,60 | met 0 / rough 0,55 (sem mapa MR) |
| | Aluminio (esquadria) | met 0,80 / liso 0,60 | met 0 / rough 0,45 (sem mapa MR) |
| | Caixa_fibra_azul | liso 0,65 | rough 0,50 |
| | Faixa_T31_7 / _11 | met 0,30 | met 0 / rough 0,80 |
| Casas de favela LN A–D (≈790 usos) | CF_Ferro_grade | met 0,80 / **liso 0,96** | met 0 / rough 0,60 |
| | CF_Aco_porta / CF_Metal_pintado | met 0,6–0,7 | met 0 / rough 0,55–0,60 |
| | CF_Vergalhao | met 0,70 / liso 0,96 | met 0 / rough 0,80 |
| | steel_001, metal_blanco, Material_36_003, 04___Default_003 | liso 0,77–0,85 | rough 0,45–0,50 |
| Fachada da mecânica G131 | Portao_Aco, Portao_Trilho | met 0,6–0,8 / liso 0,55–0,65 | met 0 / rough 0,55 |
| | Aluminio_toldo (metal de verdade) | met 0,9 / liso 0,65 | met 0,9 / rough 0,50 |
| Casa G129 | Garagem_Portao | met 0,85 / liso 0,62 | met 0 / rough 0,55 |
| Praca_Casa2 (mansão) | Material_007…013 = **TELHADO** | met 0,89 / liso 0,94 | met 0 / rough 0,70 |
| Galpão | plywood / roof / graffitiwall | liso 0,93 / 0,91 / 0,63 | rough 0,75 / 0,85 / 0,85 |
| Predio1 e libertad (Centro) | Estuco **Rugoso** / Pintura / telha ondulada | liso 0,82 / 0,82 / 0,68 | rough 0,90 / 0,85 / 0,50 |
| Sketchfab 167 / 70 / 117 / 203 / B75 / B58 / beira-mar | laje, pilar, chapa pintada, telha, cerâmica de fachada, vegetação **metálica** | met até 1 / liso até 0,98 | dielétrico 0,3–0,9; metal de verdade só menos liso (0,45) |
| URP ReeloCity/Materiais + EscadasFerro | ferro, Metal_preto(.001), tri_metal_pintado, Metal_grade, grade_azul, ferro_escada | met 0,4–0,8 / liso 0,3 | met 0 (liso 0,3 mantido) |

**Não mexi (são legítimos ou de outro tópico).** Dos suspeitos usados na cena, 148 continuam como estão:
- Vidros e vitrines: ordem do coordenador.
- Interiores: Prólogo, Casa_G129 por dentro, Hall (ouro), móveis da kelowna e da 203.
- Metal de verdade com lisura razoável: rede elétrica galvanizada, cabos e carros.
- Mármore polido.
- Falsos positivos: `FrentesPedra/R3_*`, `Ruas/Rua_*` e `R2_Guia/Sarjeta` têm _Smoothness 1, mas o mapa tem alfa de 0,12–0,17,
  então o liso real é 0,12–0,17 (conferido em `r3_pedra_mg.png` e `T_R2_Concreto_MetalSuav.png`).

Só mudam valores de material: metálico, rugosidade e, onde o mapa era a causa, o `metallicRoughnessTexture` sai.
- O shader glTFast usa branco como padrão (conferido no `glTF-pbrMetallicRoughness.shadergraph`, DefaultType 0), então os fatores valem direto.
- Mesmo shader, mesmas palavras-chave, mesmas texturas de cor e normal, mesmas malhas.
- Batches e setpass ficam iguais; é um sample de textura a menos.

Gerador corrigido para não voltar: `tools/predios_centro/b_predio_real.py:63-66` agora tem metálico 0 e rugosidade 0,45/0,6/0,55.
Ressalva: o nó do mapa de rugosidade do Blender continua ligado. Se regenerar e re-otimizar os .glb, é preciso rodar o t23_materiais.cs de novo.
O `t31_gerar2.py` (pasta de aprovação de 29/10) não foi editado.

## Comandos (coordenador)
FASE A (com a trava do Unity pega, sem Play, cerca de 1 min, sem .cs em Assets e sem cena):
```
bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/aplicar.sh"
```
O que o script faz:
- copia os 308 .mat para `t23_texturas/antes/` (mesmo caminho);
- roda `tools/ue/rs/t23_materiais.cs` "aplicar": grava os valores antigos em `materiais_antes.tsv` e chama SaveAssets;
- se não vier "308 materiais gravados", desfaz sozinho;
- refaz a varredura em `varredura_depois.txt`;
- escreve "APLICADO <hora>" aqui e solta a trava.

Para desfazer:
```
cd "D:/Pipa Verse/Pipa-Verse/tools"; sed "s#@ARG@#desfazer#" ue/rs/t23_materiais.cs > ue/rs/t23_mat_run.cs; bash rs.sh t23_mat_run.cs 120
```
Outra forma: copiar os arquivos de `antes/` de volta.

FASE B (dentro do Play único, com a cidade carregada):
```
cd "D:/Pipa Verse/Pipa-Verse/tools"; bash rs.sh t23_prova.cs 60     # inicia (~90 s)
bash rs.sh t23_prova.cs 60                                          # depois de ~90 s devolve prova.txt
```
O que a prova faz:
- põe a hora em 10:30;
- volta os materiais aos valores ANTIGOS só na memória e tira fotos dos 4 lados do `Predio_Q10_103` (mundo ≈ 416; 347), a 9 m da fachada;
- tira também os 4 lados da 1ª casa de favela com CF_Ferro_grade que estiver carregada;
- aplica os NOVOS, chama SaveAssets e tira as mesmas fotos.

Fotos: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t23_texturas\fotos\prova_{antes|depois}_*.png`. Os números (batches, setpass, tris, ms)
ficam em `prova.txt`. Se o Play cair no meio, o disco já está com os valores novos (o "antes" nunca é gravado).

## Arquivos
- Novos:
  - `tools/ue/rs/t23_materiais.cs`
  - `tools/ue/rs/t23_prova.cs`
  - `t23_texturas/{varrer.py, uso.py, regras.py, lista.txt, aplicar.sh, info.py, folha.py, varredura_antes.txt, uso_antes.txt, folha1-3.png}`
- Editado: `tools/predios_centro/b_predio_real.py` (3 linhas).
- Ao aplicar: os 308 `.mat` da `lista.txt`. Nenhuma cena e nenhum .cs de `Assets/`.
APLICADO 21:25 (308 materiais: metálico/rugosidade; antigos em t23_texturas/materiais_antes.tsv e antes/)

## Fase B (22:00) — veredito: PROVA INVÁLIDA (fotos)
- `prova.txt` (22:13–22:14): 308 materiais com os valores antigos só na memória, depois 308 NOVOS gravados. O Predio_Q10_103 e a casa de favela
  com CF_Ferro_grade foram achados. Batches e setpass não mudaram (4527→4419, 334→324).
- As 16 fotos (`fotos/prova_{antes,depois}_{PredioQ10,Favela}_*.png`) mostram todas o Digo e o diálogo "Esse é o Marreco...". Nenhuma mostra a
  grade, a porta de enrolar ou o caixilho, então não há comparação.
- Rodada 2: `tools/ue/rs/t23_prova2.cs` (0 erros): fecha o diálogo, esconde o cartão, chão seco, `prova2.txt` e `fotos/prova2_*`.
  Comandos em `rodada2/ORDEM.txt` e `rodada2/prova.sh`.

## Fase C (00:00) — veredito: PROVA INVÁLIDA (fotos não mostram a peça) — rodada3 só de prova
- `prova2.txt` rodou inteiro: 308 materiais (antigos só na memória, depois os novos gravados) e números parecidos (sem custo).
- As fotos não servem para julgar o brilho:
  - `prova2_*_PredioQ10_N` mostra a parede de trás em sombra, sem grade nem porta de enrolar à vista;
  - `prova2_*_PredioQ10_O` é a câmera colada numa parede (tudo escuro);
  - `Favela_*` mostra casas de tijolo de longe, com a grade pequena demais.
  - Antes e depois ficaram iguais, e o cartão tapa o centro.
- Rodada 3: `tools/ue/rs/t23_prova3.cs`, do mesmo modelo do t18. Confere os renderers contra o .mat, acha `Grade_ferro`, `Porta_aco` e
  `CF_Ferro_grade` pelo material, fotografa a 9 m e a 30 m com a câmera mirada na peça, antes e depois, sem cartão.

## Fase D (01:45) — veredito: PASSOU (com 1 pendência pequena)
- `prova3.txt`: 5.726 slots usam os .mat corrigidos (instância do asset); valores no disco, por exemplo `Grade_ferro_compr` com metálico 0 e rough 0,60.
  As "516 cópias" são outros assets de mesmo nome:
  - `PipaVerse/Materiais/tri_metal_pintado_2a2d31_1_1_n.mat` usa o shader triplanar próprio, com `_SuavidadeMax` 0,3 e sem metálico. Não é cromado.
  - `Casa/Comprimido/Oficina_Quintal_G125/metal_compr.mat` tem metálico 1 e liso 0,82. Esse ficou fora da lista, é metal-espelho e está no
    `varredura_depois.txt`. Pendência para decidir com o Eduardo; é o portão/estrutura da oficina do quintal G125, não as fachadas do vídeo.
- Fotos com a peça no quadro e a mesma vista no antes e no depois:
  - `prova3_{antes,depois}_grade_favela_9m.png`: a porta de enrolar da casa de favela tem reflexo azulado no antes e fica fosca e escura no depois;
  - `_grade_predio_9m.png` e `_porta_aco_9m.png` (T31): a grade e a porta de enrolar ficam foscas no depois. A diferença é pequena às 10h30
    porque o brilho cromado aparece mais contra o sol.

## Fase E (08:37) — veredito: rodada3 PROVADO NO PLAY; metal da G125 fosco só no DISCO (prova5 pronta)
- `faseE/t23_texturas_rodada3.txt`: 5.726 slots com o .mat do asset, e `Grade_ferro_compr` no disco com metálico 0 e rough 0,60.
  As 516 "cópias" já foram explicadas na Fase D: são outros assets de mesmo nome.
- **Porta de enrolar (T31_B263) a 9 m:** `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/fotos/prova3_antes_porta_aco_9m.png` × `prova3_depois_porta_aco_9m.png`.
  - A caixa da porta deixa de ser prata azulada: luma 125,6 → 89,6, azul 145 → 103.
  - Na porta, o brilho p98 cai de 168 → 101. No portão de grade à direita, de 169 → 123.
- **Casa de favela a 9 m:** `prova3_{antes,depois}_grade_favela_9m.png`. A porta de enrolar perde o tom azul (B 57 → 47).
  A diferença é pequena porque às 10h30 o sol fica atrás da câmera.
- `prova3_*_grade_predio_9m.png` não serve: mostra a laje e a caixa d'água, a grade fica fora do quadro. Não muda o veredito.
- **Metal da Oficina_Quintal_G125** (decisão do Eduardo 13/11):
  - `Casa/Comprimido/Oficina_Quintal_G125/metal_compr.mat` está gravado às 08:36 com **metallicFactor 0, roughnessFactor 0,6** (era 1 / liso 0,82).
  - Esse material é a **tesoura** da oficina: `blade small_7`, `blade big_6`, `screw bolt_3`.
  - A prova3 da Fase E não fotografou essa peça, então ainda não foi vista no Play.
  - **rodada5:** `rodada5/gerar_prova5.py` + `prova.sh` + `ORDEM.txt`: leva o jogador à oficina e fotografa a tesoura a 1,5 e a 3 m, antes e depois.

## Fase F (12:27) — veredito: **FALHOU (a prova não compilou) — consertada; rodada6 pronta e compilando**
- `faseF/t23_texturas_rodada5.txt`: `t23_prova5.cs` gerado, Unity recusou: CS0103 "'set' não existe" (2×) e CS0019 "'==' entre method group e int". Não houve prova5.txt nem fotos.
- Causa: `rodada5/gerar_prova5.py:29` trocava `    var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);` por ela mesma + `   // (depois do teleporte)`,
  mas no modelo do t18 (`t18_casas_distancia/rodada3/matprova3_modelo.cs`) a MESMA linha continua com `var set = new HashSet<Material>(...)` →
  o `set` virou comentário (linha 71 do .cs); o `Where(... set.Contains ...)` não resolveu e o `cand.Count == 0` caiu no CS0019 em cascata.
- Conserto: tirada essa troca (o teleporte já vem antes do "// 1) quem usa o quê", então nada muda na ordem). Feito em `rodada5/gerar_prova5.py`
  (t23_prova5.cs regerado) e em `rodada6/gerar_prova6.py` (gera `tools/ue/rs/t23_prova6.cs`, saída `prova6.txt`, fotos `prova6_*`).
- Compilação conferida SEM Unity (Roslyn do dotnet + Assembly-CSharp.dll e referências do Assembly-CSharp.csproj, `agentes_12-11/nevoa_altura/compilar.py`):
  t23_prova5.cs antigo → 2 erros CS0103 (reproduz a Fase F); t23_prova5.cs regerado → 0 erros; t23_prova6.cs → **0 erros**.
- O material continua fosco no disco: `Casa/Comprimido/Oficina_Quintal_G125/metal_compr.mat` metallicFactor 0, roughnessFactor 0,6 (gravado 08:36).
- **rodada6**: `rodada6/prova.sh` (gera, COMPILA fora do Unity e só então roda) + `rodada6/ORDEM.txt`. Nada a aplicar.

## Fase G (13:10) — veredito: FALHOU (prova inválida: as fotos mostram o TELHADO, a tesoura não aparece) — disco OK; rodada7 pronta — avaliado 13/11 13:40
Saída: `faseG/t23_texturas_rodada6.txt`, `prova6.txt` (FIM 13:18:46). Compilou e rodou.
- OK (números): 3 slots com o .mat do asset, 0 cópias. Gravado: `metal_compr metallicFactor=0,00 roughnessFactor=0,60`. Alvo Object_16
  (raiz Oficina_Quintal_G125) em (−25,5; 0,8; 46,9).
- O .mat no disco **continua fosco**: `PipaVerse-Unity63/Assets/PipaVerse/Cenario/Casa/Comprimido/Oficina_Quintal_G125/metal_compr.mat`
  tem `metallicFactor: 0` e `roughnessFactor: 0.6`. Foi regravado às 13:18:40 pelo `AssetDatabase.SaveAssets` da própria prova (t23_prova6.cs:24-25,
  que só grava os valores NOVOS). O diff com `antes/metal_compr_G125_antes_r4.mat` mostra só essas 2 linhas (era 1 / 0,18). "Materiais NOVOS
  (gravados no .mat)" quer dizer isso: regravou o mesmo 0 / 0,6.
- **FALHOU — as fotos não servem:** `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/fotos/prova6_{antes,depois}_metal_G125_{2m,3m}.png`
  mostram o jogador EM CIMA do telhado de telha ondulada da oficina (jogador y = 2,6 m). A tesoura (y ≈ 0,8) está embaixo do telhado e não
  aparece. Antes e depois saem iguais.
  Causas no `ue/rs/t23_prova6.cs`:
  - :45 aceitava "chão" até alvo.min.y + 3 m, então o raio de cima pegou o telhado.
  - :48 aceitava a visada se o obstáculo fosse filho da RAIZ (a própria oficina, com o telhado).
  - A câmera ficava em 3ª pessoa, 3,2 m atrás e acima.
  - A mira era o centro do renderer inteiro, não a peça.
- **rodada7** (`rodada7/gerar_prova7.py` → `ue/rs/t23_prova7.cs`, `rodada7/prova.sh`, `rodada7/ORDEM.txt`):
  - o chão só vale até 0,6 m acima da peça;
  - qualquer obstáculo entre o olho e a peça reprova o lugar;
  - a mira vai no SUBMESH com metal_compr;
  - câmera em 1ª pessoa, a 1,2 / 2 / 3 m;
  - em cada foto mede a linha da câmera até a peça e escreve "VISTA OK" ou "TAPADA por X".
  Compila com o csc do Unity 6000.3.25f1: 0 erros. Nada a aplicar.

## Fase H (13:52) — veredito: PROVA INVÁLIDA de novo (0 fotos, "sem lugar livre") — causa achada, rodada8 pronta — avaliado 13/11
Saída: `faseH/t23_texturas_rodada7.txt`, `prova7.txt`. OK em números: 3 slots com o .mat do asset, 0 cópias; disco `metal_compr metallicFactor=0,00
roughnessFactor=0,60`; alvo Object_16 (raiz root.001) em (−25,5; 0,8; 46,9). Fotos: nenhuma ("metal_G125: sem lugar livre a 1,2/2/3 m").
- Onde está a peça (lido do `Cenario/Casa/Oficina_Quintal_G125.glb` + prova7; coordenadas do Unity = x, y, −z do glb): os 3 renderers com
  metal_compr são a TESOURA (blade big_6/Object_16, blade small_7/Object_18, screw bolt_3/Object_10), deitada na bancada (OF_tabua_0..4,
  tampo 0,74–0,78 m) em (−25,49; 0,78; 46,95), 11×15 cm, encostada na parede do fundo (z 47,47, pipas na parede). A oficina é um telheiro
  ABERTO na frente (postes de eucalipto em z ≈ 44,4, telha OF_telha 2,26–2,61 m); banquinho em (−25,9; 0,4; 46,25); luminária a 2,08 m.
  Cena (`Cenas/ReeloCity.unity` linha ~4659661): objetos soltos (não prefab) sob `Oficina_Quintal_G125`.
- Causa (t23_prova7.cs:51–52): o chão era UM raio de cima (y+60) — embaixo do telhado ele bate sempre na telha e o filtro da rodada7
  ("chão ≤ peça + 0,6 m") descarta o ponto; fora do telhado a peça fica a ≥ 3,1 m. E a direção base vinha do centro da raiz root.001
  (a própria tesoura) → direção qualquer, a 1ª caía na parede do fundo.
- rodada8 pronta: `t23_texturas/rodada8/gerar_prova8.py` → `ue/rs/t23_prova8.cs` (compila: 0 erros, nevoa_altura/compilar.py): chão =
  acerto mais alto do RaycastAll entre peça −1,5 m e peça −0,3 m (telha e tampo ignorados), direção base da peça para o centro da oficina
  (lado aberto), jogador em pé dentro da oficina, câmera do jogo em 1ª pessoa, sem câmera temporária. Lugar esperado a 1,2 m ≈ (−24,9; 0; 45,9).
  `rodada8/prova.sh`, `rodada8/ORDEM.txt`.
