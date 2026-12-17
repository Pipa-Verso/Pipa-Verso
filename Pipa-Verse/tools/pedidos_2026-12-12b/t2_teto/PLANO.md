# T2 — "teto de casa bugado" — PLANO do FAZEDOR (12/12/2026)

Pedido do Eduardo: "teto de casa bugado" + `foto_eduardo_teto.jpg` (laje bege com um triângulo laranja, mureta de pedra,
toldos azuis, vasos).

Só investigação feita (leitura do disco). Nada gravado no Unity. Análise em `t2_teto/analise/`.

## 1. Qual casa
**Casa_G130**, a fileira de lojas da avenida da Vila: `/ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G130_*`.
Coordenadas de mundo (Vila_Casas tem transform identidade): x 55,2…66,4; z 47,5…55,1; laje em y = 2,98.
- Tem 2 blocos: o amarelo (`Casa_G130_Paredes_fada75`, x 55,4…61,8, com janelas) e o verde-água (`Paredes_43d4c4`, x 62…66,2, com mureta e
  pedra em cima). Tem também 2 toldos azuis (`Toldo_Casa_G130_lona`/`.001` com a barra de alumínio `..._estrutura`, em x 58,8 e 64,0).
- A foto foi tirada da rua, a leste, olhando para oeste. Perto fica a laje do bloco verde-água, com mureta de concreto e pedra em cima.
  Mais longe fica a laje do bloco amarelo com o triângulo, e atrás dela o prédio de tijolo Casa_G104 com a escada de mão. Reproduzi o mesmo
  ângulo em `analise/r_g130.png` (renderização das malhas lidas do disco), e bate com a foto.
- O triângulo é a tampa (face de cima) da caixa de parede amarela `Casa_G130_Paredes_fada75` em y = 2,80, com o material
  `tri_reboco_fada75`. Ela aparece porque falta na laje um triângulo inteiro.

## 2. Causa (medida na malha)
Objeto: `Casa_G130_Laje` → malha `Casa_G130_Laje_s` (fileID -4451423479763151767) em
`PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Casas.asset`. O MeshCollider usa a MESMA malha.
- O topo do bloco amarelo (y 2,98) devia ter 2 triângulos (quadrado de 6,75 × 6,32 m). Só tem 1:
  (61,96; 54,75) (55,21; 48,43) (55,21; 54,75).
  Falta o triângulo (55,21; 48,43) (61,96; 48,43) (61,96; 54,75), com **20,3 m²**. Por esse vão aparece a tampa amarela da parede,
  18 cm abaixo. No jogo também se pisa 18 cm mais baixo ali, porque o chão é o colisor da parede.
- **Origem: o gerador `tools/cubos_blocos_blender.py` (linhas 66–75).** Ele apagava os "cubos coloridos de telhado" do protótipo
  pelo CENTRO de cada face: apagava a face inteira se o centro dela estivesse dentro do volume do cubo, com 0,15 m de folga.
  Na G130, o cubo `Cuboid_169` (2,07 × 2,33 m, em x 58,93, z 50,04, apoiado na laje em y 2,98; ver `tools/blocos_colisao.json`)
  tinha dentro dele o centro do triângulo grande da laje (59,7; 50,5). Por isso o gerador apagou o triângulo de 20 m² inteiro, e não
  só a parte embaixo do cubo. O apagar criou o nome `_s` (`manter_faces`).
- Já estava assim no arquivo de 05/10 (cópia em `tools/pedidos_2026-11-26/t03_faces_predios/antes/`). O T03/T03b de 26/11 não causou
  isso e não mudou essas faces.
- Não é z-fighting nem material errado: a laje tem um buraco e mostra a parede de baixo.
- O jogo usa essa malha na cena núcleo `Cenas/ReeloCity.unity` e nas cenas de setor `Gerado/Cidade/Setores/Perto_1_1.unity` e
  `Medio_0_0.unity` (`Casa_G130_Laje_medio`), todas pela mesma referência (guid f0a24576…, fid acima). Consertar a malha conserta as 3.

## 3. Quantas casas têm o mesmo defeito
Medi todas as 104 lajes/telhados da Vila (`analise/pecas.py`, `analise/cena_furos.py`, com as malhas que a cena usa de fato).
Conta: fundo da laje menos o topo da laje = vão. Depois cruzei cada vão com os cubos pequenos do `blocos_colisao.json`.
- **33 malhas em 31 casas** têm triângulo do topo apagado pelo mesmo gerador. São 35 pedaços, cerca de 610 m² (sem a G122,
  cuja malha não está em uso).
  Casas: G4, G5, G7, G10, G15, G33, G34, G37, G38, G39, G44, G50, G58, G59, G66, G67, G71, G72, G75, G78, G85, G96, G97, G101, G104,
  G105, G123, G124, G125, G130, G133.
  Malhas: `Casa_G<n>_Laje_s` e, em 5 casas, `Casa_G34/G39/G59/G67/G75_Telhado_s`. A G34 e a G75 têm as duas.
- Em 30 dessas casas o vão mostra a tampa colorida da parede embaixo, igual à foto. A **Casa_G123**, vizinha a leste da G130, tem 2 vãos:
  um laranja (fec350) e um azul (1f74e9). Na G10, o vão de 3,8 m² mostra o que estiver embaixo.
- **Ficam FORA** (não são esse defeito; não mexo):
  - os vãos pequenos de 0,41 m² (G36, G64): são a passagem da escada de mão;
  - os vãos de 1,8 m² que não estão embaixo de nenhum cubo (G4 ×2, G6, G38, G72, G104);
  - a faixa de 8 cm na G82;
  - o vão de 32 m² na G49, que não estava embaixo de nenhum cubo e não mostra parede na cena;
  - a G122, porque a malha `_s` dela não é usada; a cena usa outra.

## 4. Como corrige (na origem, uma vez, sem remendo por cima)
A. **Modelo (a malha que o jogo usa):** script Python FORA do Unity e FORA do Blender:
   `t2_teto/tampar_lajes.py`. Ele usa o leitor/gravador de `.asset` do T03b
   (`tools/pedidos_2026-11-26/t03b_parciais/malha.py`), que lê e grava as 1.847 malhas de volta com o texto idêntico.
   Para cada uma das 33 malhas:
   1. vão = (fundo da laje no nível yb) − (faces do topo em yt = yb + 0,18/0,22). Só entram os pedaços que um cubo do gerador cobre
      (a lista de 35 pedaços em `analise/pecas.json`, campo `cubo`);
   2. triangulação por Delaunay restrito (shapely 2.1). Os cantos são os mesmos vértices da laje, então o AABB não muda;
   3. vértices novos em y = yt, na mesma submalha e com o mesmo material (concreto da laje). Normal (0,1,0) e tangente copiadas de um
      vértice do topo que já existe. UV por ajuste afim dos vértices do topo; o shader é triplanar (`tri_concreto`), então a textura
      continua sem emenda;
   4. conferência automática antes de gravar, com o detector do T03b: 0 sobreposição com as faces do topo que já existem e com as
      faces de cima de todas as outras peças da casa (|Δy| < 12 mm), e 0 vão restante embaixo de cubo;
   5. grava só `Vila_Casas.asset`. Antes, copia esse arquivo para `t2_teto/antes/` e confere o md5 de partida, para não
      atropelar outro agente.
   **Colisão (LEIS l.694):** o MeshCollider de cada `Casa_G*_Laje`/`_Telhado` usa a mesma malha, então o chão andável passa a ser
   exatamente a malha do visual, em y = yt, sem degrau de 18 cm. Não existe colisor simplificado separado para essas lajes.
B. **Gerador:** em `tools/cubos_blocos_blender.py`, trocar o critério "centro da face dentro do cubo" por "TODOS os vértices da face
   dentro do volume do cubo". Assim, se alguém rodar o script de novo, ele não apaga a laje embaixo do cubo. É só editar o texto do .py;
   ele NÃO será rodado (script no Blender é proibido).
C. Aplicação no Unity, depois que o coordenador aprovar, com fila + trava (`fila_trava.txt`):
   `so_play.cs` → play=False → copiar o `.asset` → script `tools/ue/rs/t2_importar_lajes.cs`, que só faz
   `AssetDatabase.ImportAsset` de `Vila_Casas.asset` → `estado.cs` sem erro.
   Não mexe na cena, em material, em outro .asset ou em .cs do jogo.
   Depois: `git status PipaVerse-Unity63/ProjectSettings`; se mudou, `git checkout --` e aviso.

**O que NÃO muda:** paredes (as tampas ficam embaixo da laje, escondidas), toldos, mureta, pedras, vasos, caixas d'água,
vãos das escadas de mão, NavMesh, materiais, cena, setores e qualquer malha fora da lista dos 33.

## 5. Medição e prova
- Antes e depois em dados: rodar de novo `analise/pecas.py` e `analise/cena_furos.py`.
  Antes: 35 pedaços embaixo de cubo e 30 casas com parede aparecendo na laje (a 31ª, G82, é a faixa de 8 cm que fica fora). Depois: 0 e só a G82. Os pedaços que ficam fora continuam iguais.
  Ida e volta do gravador: as 1.272 malhas que não são alteradas ficam com o texto idêntico (md5 por bloco).
- **Play** (setor da avenida da Vila, nunca a cidade inteira; com fila, trava, `sem_gravar`/save copiado e devolvido):
  1. ANTES, mesmo ângulo da foto: `tel.sh pos "68;1;57.5"`, na rua a leste da G130. Câmera virada para oeste e para baixo, com
     `a9_zb.cs` (mouse/teclas). Print `cap_t2_antes_g130.png`, que tem de mostrar o triângulo, como na foto.
  2. Aplicar (item 4C), entrar de novo no Play, mesmo teleporte e mesmo ângulo → `cap_t2_depois_g130.png` sem o triângulo.
  3. Mesmo teste para a G123, a vizinha com os 2 vãos (laranja e azul) → `cap_t2_antes_g123`/`cap_t2_depois_g123`.
     E para a G125/G133, na mesma avenida.
  4. Colisão: `tel.sh pos "59.7;4;50.5"` em cima do antigo vão da G130 e registrar a altura do pé do jogador (`a9_vigia.cs`).
     Tem de ser 2,98 (antes: 2,80, o jogador afundava 18 cm). Andar do bloco verde-água até o amarelo sem degrau.
  Fotos em `production/qa/evidence/pedido-2026-12-12b/t2/` e cópia na pasta da tarefa; `relatorio.md` com ANTES/DEPOIS.
  As outras 27 casas ficam em outros setores: prova por dados (item acima). Fotos no Play delas só se o coordenador pedir um setor.

## 6. Leis que se aplicam
- l.46 certo de primeira: tudo foi medido antes, a aplicação é uma só e tem conferência automática.
- l.60–100: trava/fila do Unity, `so_play` antes de gravar, teste no Play com save copiado e devolvido, `tel.sh`, `cap_tela`,
  sem câmera temporária.
- l.694: colisão do piso = malha do visual. É a mesma malha no MeshCollider, refeita junto.
- l.1010–1012 sem remendo: conserto na origem (malha usada + gerador), uma vez para todas as 31 casas. Nada colado por cima.
- l.659 sem regressão: só as faces que faltam são acrescentadas; nada existente é apagado ou movido.
- LEIS "defeito de modelo": a exceção "fechar buraco de modelo já aprovado = correção de bug" permite aplicar direto no Unity
  depois de medir. Sem Blender, sem script no Blender.
- Commit só por caminho (`Vila_Casas.asset`, `tools/cubos_blocos_blender.py`, `tools/pedidos_2026-12-12b/t2_teto/`), sem push,
  sem ProjectSettings.

## Para o coordenador decidir
1. Aprovar consertar as **31 casas** com o mesmo defeito, e não só a G130 da foto. É a mesma causa e o mesmo arquivo.
2. Aprovar a correção do critério em `tools/cubos_blocos_blender.py` (item 4B). É só texto; o script não é rodado.

---------------------------------------------------------------------------------------------------------------------------------
# PLANO REVISTO (12/12, depois da ordem PARE do coordenador — LEIS l.143 de 08/12 e "Blender primeiro")

**Estado:** NADA foi gravado no Unity. `Vila_Casas.asset` está intacto (git status limpo nesse arquivo; nenhum script de malha rodou).
O `tools/ue/rs/t2_tampar_lajes.cs`, que estava escrito mas nunca foi rodado, foi APAGADO. O t2 saiu da `fila_trava.txt`.
A cópia em `antes/` não foi necessária, porque nada foi gravado.

## 1. De onde saem as casas da Vila (só busca por nome de arquivo, nada aberto)
- `cenarios/Mapa Relo City/Vila do Relo/01_chao_bairro_ok_0310_portas.blend` (03/10 15:43). É o mapa que o Eduardo mandou integrar
  (memória "Integração Blender→Unity"; `tools/exportar_unity_blender.py` linha 1).
- `cenarios/Mapa Relo City/Vila do Relo/Vila do Relo.blend` (03/10 17:27). É o mais novo da pasta e é provável que tenha as correções
  de 03/10 (cubos, z-fight).
- `cenarios/Mapa Relo City/Vila do Relo/01_chao_bairro.blend` (03/10 16:10).
- `cenarios/Mapa Relo City/Reelo_City.blend` (05/10 21:07, 3,8 GB): a cidade inteira.
- Os .blend são comprimidos (zstd). Não dá para saber por busca de texto qual deles tem `Casa_G130_Laje_s`/`Casa_G123_Laje_s`
  (o nome criado pelo `cubos_blocos_blender.py`). Só abrindo pela interface.

## 2. O que vou fazer no Blender, SÓ pela interface (windows-mcp: App, Click, Shortcut, Type, Screenshot; nunca execute_blender_code)
1. Pegar a trava `tools/.trava_blender` (dono.txt) e conferir a memória livre antes, porque o Reelo_City tem 3,8 GB.
2. Abrir `Vila do Relo.blend` pela interface (File > Open). No Outliner, buscar "Casa_G130_Laje" e conferir em Edit Mode, vista de cima,
   se o topo da laje está sem o triângulo.
   - Se não estiver nesse arquivo, ou se o triângulo estiver lá inteiro, conferir o `01_chao_bairro_ok_0310_portas.blend`
     e por último o `Reelo_City.blend`.
   - O arquivo certo é o que tiver o mesmo defeito do jogo.
3. Logo depois de abrir, **File > Save As** `cenarios/Mapa Relo City/Vila do Relo/APROVAR_teto_2026-12-12.blend`.
   O original não é salvo.
4. Em cada laje com defeito, começando pela G130 e pela G123 (as duas da foto):
   - Edit Mode, vista de cima (Numpad 7), seleção por vértice;
   - clicar nos 3 cantos do topo onde falta o triângulo (os pontos estão na tabela abaixo) e apertar **F** (preencher face);
   - conferir a normal para cima (Overlay > Face Orientation azul) e a régua (Measure) com a mesma altura do resto do topo;
   - foto em zoom antes e depois, com o Face Orientation ligado.
   A face nova fica no mesmo objeto e com o mesmo material da laje. Não mexo em parede, cor, altura nem em mais nada.
5. Depois, as outras 29 casas com o mesmo defeito, na mesma sequência:
   G4, G5, G7, G10, G15, G33, G34, G37, G38, G39, G44, G50, G58, G59, G66, G67, G71, G72, G75, G78, G85, G96, G97, G101, G104, G105,
   G124, G125, G133. Nas G34/G39/G59/G67/G75 a peça é o `Telhado_s`.
   As 31 casas são feitas de uma vez, no mesmo `APROVAR_teto_2026-12-12.blend`, como o coordenador mandou.
6. Salvar o `APROVAR_teto_2026-12-12.blend`, deixar o Blender ABERTO com a G130/G123 enquadradas, soltar a trava e devolver ao
   coordenador com os prints. NADA vai ao Unity antes do "aprovado".

Cantos do triângulo que falta (Unity x;z → Blender X;Y com Y = z, altura Z = topo):
- G130 (topo 2,98): (55,21; 48,43) (61,96; 48,43) (61,96; 54,75).
- G123 (topo 5,78): bloco laranja (66,51; 47,47) (73,2; 47,47) (73,2; 54,27); bloco azul, conferir na tela os cantos de x 73,1–78,76.
- As outras casas: centro de cada vão em `analise/pecas.json` (campo `c`) e nos pontos `tel.sh` do ACEITE.

## 3. Respostas às divergências do corretor (para o relatório)
- **(a) G123 × G130:** as duas são corrigidas. A renderização das malhas no ângulo da foto (`analise/r_g130.png`) bate com a G130.
  Na cena, só a G130 tem `Toldo_Casa_G130_lona` azul dentro de Vila_Casas. A prova final vem das fotos no Play dos dois ângulos,
  depois do "aprovado".
- **(b) 27 × 31:** a união é 31. As 4 casas a mais na minha lista são:
  - G39, G59 e G67: a peça sem o triângulo é o `Telhado_s`, não a `Laje`, e a auditoria do corretor só olhou `Laje`;
  - G10: vão de 3,8 m² embaixo de cubo sem parede colorida embaixo, que mostra o vazio.
  As 27 dele estão todas dentro das 31.
- **(c) Tampa da parede a +2 cm:** a face reposta fica no topo da laje (G123: 5,78). A tampa da parede (5,62) fica 16 cm abaixo,
  coberta pela laje opaca. Não há face a menos de 3 cm do topo, e a tampa não aparece nem pisca. Não subo nem desço nada.
- **(d) Setores:** conferido por grep. As 33 malhas são referenciadas pela mesma guid/fileID na ReeloCity.unity (70 objetos),
  nas 4 Medio (-1_-1, -1_0, 0_-1, 0_0) e nas 16 Perto (as 15 do ACEITE + Perto_1_-2).
- **Aviso para depois do aprovado:** levar a laje do .blend ao Unity sem desfazer o que foi corrigido no Unity depois de 05/10
  (T03/T03b 26/11, paredes +2 cm, MalhasCortadas). A forma de integrar será proposta ao coordenador antes, sem reexportar o bairro inteiro.

---------------------------------------------------------------------------------------------------------------------------------
# EXECUÇÃO NO BLENDER — situação em 12/12 22:40 (pausa pedida pelo Eduardo; retomada liberada depois)

Arquivo: `cenarios/Mapa Relo City/Vila do Relo/APROVAR_teto_2026-12-12.blend` (Save As do `Vila do Relo.blend`, que não foi salvo).
Conferência de cada peça pela interface: Local View, vista de cima, Face Orientation (vermelho = face de trás, ou seja, vão no topo).

## Números certos (33 malhas em 31 casas, lista do §3)
- **10 peças corrigidas e salvas** (3 cantos + F, Shade Flat, topo sem vermelho, altura = topo da peça):
  lajes G130 (Z 2,98), G123 (5,78), G5 (8,98), G96 (8,98), G101 (8,98); telhados G67, G39, G75 (11,82), G34 (6,02), G59 (12,02).
- **1 peça com o vão no .blend, em correção:** laje G133 (o vão aparece de cima, como no jogo).
- **22 peças sem vermelho de cima no .blend:** lajes G4, G7, G10, G15, G33, G34, G37, G38, G44, G50, G58, G66, G71, G72, G75, G78,
  G85, G97, G104, G105, G124, G125.
- 10 + 1 + 22 = 33. O relatório anterior dizia "13 corrigidas / 24 inteiras": foi erro de conta. Os números certos são estes.
- G122, G49, G64, G6, G82 e G36 NÃO entram: o §3 já os deixou fora (outro defeito, escada de mão ou malha que não é usada).

## Contradição com o §3 (medição do `Vila_Casas.asset`)
O §3 mediu o vão nas 33 malhas do `.asset` que o jogo usa. No `Vila do Relo.blend`, só 11 delas (10 + G133) mostram o vão, e 22 aparecem
inteiras vistas de cima. As coordenadas batem: Blender (X; Y; Z) = Unity (−x; −z; y), e a altura das faces repostas é igual ao `yt` do
`pecas.json`. As explicações possíveis são:
1. o `.asset` não foi gerado deste `.blend` (pode ter vindo do `01_chao_bairro_ok_0310_portas.blend`, que o Eduardo mandou integrar, ou de
   uma etapa anterior). Neste `.blend`, as 22 lajes já foram refeitas ou não passaram pelo apagar do gerador;
2. ou a vista de cima não basta como prova: uma face virada para cima, em outra altura, poderia cobrir o vão.
**Ainda não está provado qual das duas é.** A prova decisiva pela interface: em 1 ou 2 dessas 22 (ex.: G44, vão de 23,95 m² em
y 14,4 com centro no `pecas.json`), entrar em Edit Mode, clicar a face no centro do vão e ler a altura (Z) no painel N.
Se ela estiver em `yt` e for do mesmo bloco, o .blend está inteiro ali (explicação 1).
Uma contagem por script da malha do .blend NÃO foi feita: a lei de 08/12 (l.143) proíbe medir 3D por script.

## Risco para a integração (aviso ao coordenador ANTES de propor)
- Se só as 11 peças editadas forem levadas ao Unity, **as outras 22 casas continuam com o vão no jogo.**
- Se as 33 peças forem levadas do .blend, as 22 viriam numa versão do .blend que é DIFERENTE da que está no `.asset` (pelo menos no topo).
  Isso pode trazer outras diferenças: vértices, UV, material, e as correções feitas no Unity depois de 05/10 (T03/T03b 26/11,
  paredes +2 cm, MalhasCortadas). Antes de integrar é preciso comparar, peça por peça, o que muda entre o .blend e o .asset
  (contagem de triângulos e caixa de cada malha). E o coordenador/Eduardo precisa decidir qual versão vale.
- Proposta (ainda a aprovar): exportar só as 33 malhas Laje/Telhado (FBX pela interface, Selected Only) e trocar no Unity só essas malhas,
  sem reexportar o bairro. Mas só depois da comparação acima e com a decisão do Eduardo sobre as 22 diferentes.

## Falta fazer
1. Terminar a G133.
2. Prova decisiva das 22 (clique na face do centro do vão, Z no painel N) em pelo menos G44 e G104; registrar o resultado aqui.
3. Perspectiva + régua das peças corrigidas; enquadrar G130 e G123; salvar; soltar a trava.
4. Comparação .blend × .asset das 33 malhas antes de qualquer integração (o risco acima).

## União com o ACEITE do corretor (27 casas) — 12/12 22:45
- Corretor: Classe A, 21 casas (G4, G7, G15, G33, G34, G37, G38, G44, G50, G58, G66, G71, G72, G78, G85, G97, G104, G105, G123, G124, G125);
  Classe B, 7 casas (G5, G75, G96, G101, G123 parte azul, G130, G133). A G123 está nas duas classes, então são 27 casas.
- Todas as 27 estão na minha lista de 31. As 4 que só eu tenho: **G10** (vão de 3,8 m² embaixo de cubo, mostra o vazio) e **G39, G59, G67**
  (a peça sem triângulo é o `Telhado_s`, que a auditoria do corretor não olhou). **UNIÃO = 31 casas / 33 malhas** (a mesma lista do §3).
- O que o Blender mostrou bate com as classes:
  - a Classe B (G5, G75*, G96, G101, G123, G130, G133) tem o vão também no `.blend`. Corrigidas: G5, G96, G101, G123, G130; G133 em curso.
    (*na G75, a peça com vão no .blend é o Telhado, corrigido; a Laje da G75 está inteira no .blend.)
  - os Telhados G34, G39, G59, G67, G75 têm o vão no `.blend` e foram corrigidos.
  - TODA a Classe A (as 20 fora a G123) e a G10 aparecem inteiras no `.blend`. Classe A = "tampa da parede 2 cm acima da face de baixo".
    Esses +2 cm são a correção de z-fight feita no Unity (07/10). Isso reforça a explicação 1 acima: as lajes Classe A do `.asset`
    vieram de outra versão (provável `Reelo_City.blend` de 05/10, a cidade inteira) e não deste `Vila do Relo.blend` de 03/10.
    Prova pela interface ainda a fazer (Falta fazer, item 2).

## Critério do coordenador (vale para cada peça)
Laje inteira na cota de cima, sem degrau de 18 cm, sem esconder parede, sem trocar material, sem deslocar nada em cm,
≤ 5 % a mais de triângulos, nada mais alterado. A face nova é 1 triângulo por vão (por exemplo, G96: 15 → 16 triângulos; G59: 11 → 12).
Isso passa de 5 % só nas peças muito pequenas (G59/G96/G101 têm 11–15 triângulos: +1 dá 6,7–9 %). Aviso ao coordenador:
nessas peças não há como fechar o vão com menos de 1 triângulo. Peço aceitar o +1 por vão como mínimo possível.

## Setores (fase Unity, só depois do "aprovado" do Eduardo)
- **Perto (15 + Perto_1_-2) e a cena núcleo `ReeloCity.unity`:** apontam para a MESMA malha (mesmo guid/fileID do `Vila_Casas.asset`).
  Trocar a malha no `.asset` corrige todos de uma vez. Conferir por grep depois de importar: os mesmos guid/fid, 0 referência quebrada.
- **Medio (4: -1_-1, -1_0, 0_-1, 0_0):** usam malhas PRÓPRIAS `Casa_G*_Laje_medio`/`_Telhado_medio` (LOD gerado da malha cheia).
  Trocar só a malha cheia NÃO corrige o anel médio. As `_medio` têm de ser geradas de novo a partir da malha corrigida, pela MESMA
  ferramenta de LOD que as criou, e só para essas 33 peças. Ou então exportadas do Blender, com a mesma redução, pela interface.
  Conferir de longe no Play (ponto G123-5 do ACEITE).
- Prova: os pontos `tel.sh` do ACEITE (Perto) + G123-5 (Medio), foto do mesmo ângulo antes/depois.

## CORREÇÃO (12/12 22:45) — a prova decisiva DERRUBOU as "22 inteiras"
Prova pela interface na G44 (Edit Mode, seleção de face, painel N em Local):
- triângulo de cima que existe no bloco do vão: mediana (69,84; −26,66), **Z 14,58** (= yt). Foto `fotos/prova_G44_face_de_cima_Z14_58.png`;
- clique no MEIO do vão (dentro do triângulo (68,04;−31,96) (73,64;−24,2) (73,64;−31,96) do `furos_cena.json`): a face atingida é a de
  **Z 14,40 = o fundo da laje (yb)**. Foto `fotos/prova_G44_no_vao_so_fundo_Z14_40.png`.
**Conclusão: o vão EXISTE no .blend (o mesmo do jogo).** Ele não aparecia vermelho no Face Orientation porque, nessas lajes, a face de
baixo tem a normal virada PARA CIMA. Por isso, vista de cima, ela aparece "de frente", cinza. A vista de cima com Face Orientation NÃO é
prova suficiente (era a explicação 2). O `.blend` É a origem certa e cobre as 33 malhas, e a explicação 1 cai.
Consequência: as 22 peças da lista "sem vermelho" (= Classe A do corretor + G10) TÊM de ser corrigidas também, uma a uma, e conferidas
com este clique no meio do vão (Z tem de dar yt depois). O risco "integração traz versão diferente" do item acima fica menor. A
comparação de triângulos .blend × .asset continua no Falta fazer, antes de integrar.
Situação: 11 corrigidas (10 + G133 às 22:42, salva). Faltam 22: G4, G7, G10, G15, G33, G34 (Laje), G37, G38, G44, G50, G58, G66, G71,
G72, G75 (Laje), G78, G85, G97, G104, G105, G124, G125.

## Progresso 12/12 23:13 — PARADO pelo VIGIA de memória (.PARAR_MEMORIA 23:12, livre 7,5 GB, commit 86%)
- **G44** corrigida e salva (283 → 284 tri). Clique no meio do vão agora dá Z 14,58 (foto `fotos/depois_G44_no_vao_Z14_58.png`).
- **G4** (Casa_G4_Laje), 2 dos 4 vãos fechados e SALVOS às 23:12 (324 → 327 tri):
  - bloco 3, vão grande em 11,98: 1 triângulo (+1);
  - bloco 2, vão em 17,58: o contorno do vão tem 4 vértices (um vértice a 7 cm, na mesma reta da borda, o canto de um degrau).
    Por isso a face nova é 1 quad (+2 tri). Fechar só com 3 vértices deixaria uma junta em T.
  - Ainda faltam na G4 os 2 vãos pequenos de 1,8 m² em 11,98 (c = (−14,91; −46,26) e (−9,05; −46,15)) e a conferência por clique.
  - Visto ao lado do bloco 2: uma faixa vermelha (face com a normal para baixo) no degrau entre x≈−11,1 e x≈−10,4. Conferir se é vão
    da lista ou só a face de baixo vista pela abertura, antes de mexer.
- Faltam 20 peças: G7, G10, G15, G33, G34_Laje, G37, G38, G50, G58, G66, G71, G72, G75_Laje, G78, G85, G97, G104, G105, G124, G125.
- Blender continua aberto com o APROVAR_teto salvo (1,2 GB). Trava `tools/.trava_blender` mantida até retomar. Nada no Unity.

## Progresso 12/12 23:40 — retomado após o vigia (memória normal)
- G4: os 2 "vãos" de 1,8 m² (c sem cubo) são marquises fechadas (topo 11,80 e fundo 11,64 presentes) = falso positivo, NÃO mexidas
  (foto `G4_peca_1_8m2_fundo_Z11_64_fechada.png`). A faixa vermelha ao lado do bloco 2 é a face de baixo (Z 17,40, 6,34 × 0,15 m)
  vista por uma fresta do degrau; não é vão da lista, NÃO mexida (foto `G4_faixa_vermelha_fundo_Z17_40.png`). G4 fechada: 324 → 327 tri.
- G7 corrigida e salva (233 → 234 tri). Clique no vão: Z 17,58 (antes 17,40). Fotos `depois_G7_no_vao_Z17_58.png`, `depois_G7_laje_inteira_topo_salvo.png`.
- G10 corrigida e salva (167 → 168 tri). Antes: clique no vão = Z 17,40 (`antes_G10_no_vao_so_fundo_Z17_40.png`); depois Z 17,58
  (`depois_G10_no_vao_Z17_58.png`). Mediana dos 3 cantos (53,778; −77,102) = centro do `pecas.json` (53,78; −77,1).
- G15 em curso (23:48): clique no vão = Z 15,80 (fundo) em 2 triângulos de baixo (foto `antes_G15_no_vao_so_fundo_Z15_80.png`).
  Vão no topo = A (canto interno esq.-baixo), B (canto do degrau), C' e C na borda interna direita (4 vértices).
  Às 23:48 o vigia abriu outro aviso (.PARAR_MEMORIA, livre 5,9 GB, commit 85%; Unity da outra sessão 7 GB compilando;
  Blender 1,2 GB). Pela ordem do coordenador: esperar normalizar e continuar. Nada salvo pela metade (G15 ainda só seleção).
- 23:53 aviso do vigia retirado pelo coordenador; retomado. G15 corrigida e salva (85 → 86 tri). Os 3 cantos do vão em 15,98 têm
  mediana (35,637; −83,959) = centro do `pecas.json` (35,64; −83,96). Clique no vão depois: Z 15,98 (`depois_G15_no_vao_Z15_98.png`).
- Nota de método: caixas de seleção pequenas (< ~40 px) às vezes não registram pela interface; usar caixa maior e filtrar pela
  faixa de altura (Intersect na vista de frente) e conferir a mediana com o `pecas.json`.
- Feitas até agora: 10 + G133 + G44 + G4 + G7 + G10 + G15 = 16 de 33. Faltam 17: G33, G34_Laje, G37, G38 (2 vãos), G50, G58, G66,
  G71, G72 (2), G75_Laje, G78, G85, G97, G104 (2), G105, G124, G125.
- 00:09 G33 corrigida e salva (81 → 82 tri). Vão = triângulo (canto de fora inferior-esq., ponta Q, canto de fora inferior-dir.);
  os 3 cantos em 14,78 têm mediana (−70,591; −74,722) = c. Vigia avisou 2× (23:55 e 00:02): salvei, esperei 2 min, segui.
  Método que funcionou: caixas largas nos cantos + Intersect na faixa da cota de cima; conferir a mediana com o c antes de preencher.
- 00:12 G34_Laje corrigida e salva (141 → 142 tri), cantos em 14,58, mediana (−74,963; 0,813) = c.
  (G34_Telhado_s também está no pecas.json, mas fora das 33 malhas do escopo — não mexido.)
- 00:14 G37 corrigida e salva (81 → 82 tri), cantos em 14,58, mediana (−26,655; 1,813) = c.
- 00:18 G38 vão 1 corrigido (129 → 130 tri), cantos em 8,98, mediana (−50,261; 1,895) = c.
- 00:19 G38 vão 2 (−39,67; 6,36, área 1,81, cubo []) = FALSO POSITIVO: é uma placa solta de 1,90 × 0,95 m com face de cima em 8,80 e de baixo em 8,64 (sem nenhum vértice em 8,98, sem parede), metade debaixo do bloco de 11,78. Não é vão de laje. Não mexido.
- 00:33 G50 corrigida e salva (96 → 99 tri, +3,1 %). O vão não era triângulo: é um pentágono convexo abaixo da diagonal
  (ponta N na diagonal, canto TR, canto BR, canto BL e o canto do degrau à esquerda), todos em 11,98 (faixa Z 0,004).
  1ª tentativa (quad de 4 cantos) deixou uma cunha aberta perto do canto BL (clique ainda em 11,80) — desfeita.
  Merge by Distance tirou 9 vértices duplicados no topo (204 → 195). Face nova de 5 cantos; clique na cunha e no meio do vão
  agora seleciona a face nova em 11,979. Mediana dos 5 cantos (47,301; −50,432) ≠ c (48,42; −50,01) porque c é o centro de área
  do vão (mais puxado para o lado do triângulo grande); conferido na foto que a face cobre o vão inteiro.
  Fotos `antes_G50_no_vao_so_fundo_Z11_80.png`, `depois_G50_no_vao_Z11_98.png`.
- 00:36 vigia avisou de novo (livre 8,8 GB, commit 87%): salvei, esperei 2 min, segui.
- 00:41 G58 corrigida e salva (81 → 82 tri). Vão = triângulo (canto de fora inf.-esq., ponta P no alto à direita, canto de fora
  inf.-dir.), 3 cantos em 11,98, mediana (47,851; −75,241) = c (47,85; −75,24). Merge by Distance no topo: 173 → 155 vértices.
  Método: Selecionar tudo → faixa da cota de cima (Intersect, vista de frente) → Merge → vista de cima → Subtract nos cantos que não
  são do vão. Fotos `antes_G58_no_vao_so_fundo_Z11_80.png`, `depois_G58_no_vao_Z11_98.png`.
- 00:42 e 00:44 vigia avisou 2× (livre 9,5 GB / 8,6 GB "crítica" por causa do Unity da T6 de outra sessão): salvei, esperei 2 min, segui.
- 00:47 G66 corrigida e salva (81 → 82 tri). Mesmo desenho da G58: triângulo de 3 cantos em 11,78, mediana (−15,323; −8,961) = c
  (−15,32; −8,96). Merge no topo 173 → 155. Fotos `antes_G66_no_vao_so_fundo_Z11_60.png`, `depois_G66_no_vao_Z11_78.png`.
- 00:50 G71 corrigida e salva (141 → 142 tri). Bloco da direita (mesmo desenho da G58), triângulo de 3 cantos em 11,78, mediana
  (53,702; −19,535) = c (53,7; −19,54). Merge no topo 293 → 275 (só o bloco da direita, faixa da cota). Bloco da esquerda não mexido.
  Fotos `antes_G71_no_vao_so_fundo_Z11_60.png`, `depois_G71_no_vao_Z11_78.png`.
- 00:52 vigia avisou (livre 7,5 GB, commit 87%): salvei, esperei 2 min, segui.
- 00:58 G72 vão 1 corrigido e salvo (235 → 236 tri). O vão era a metade de baixo/direita do bloco do meio (triângulo BL–BR–TR,
  área 23,95, em 8,80); a metade de cima/esquerda já estava em 8,98. Merge no topo do bloco 491 → 484. Triângulo novo em 8,98,
  mediana (23,818; −19,736) = c. Fotos `antes_G72_vao1_tri_direito_Z8_80.png`, `depois_G72_vao1_Z8_98.png`.
- 00:58 G72 vão 2 (29,72; −13,91, área 1,81, cubo []) = FALSO POSITIVO, igual ao G38 vão 2: placa solta 1,90 × 0,95 m em 8,80,
  encostada na borda norte do bloco de 11,78. Não mexido. Foto `G72_vao2_peca_1_9x0_95_Z8_80_falso_positivo.png`.
- 01:07 G75 corrigida e salva (95 → 96 tri, +1,05%). Vão = cunha fina TR–A–B (área 3,62) em 11,60; triângulo novo em 11,78, mediana (68,638; −39,303) ≈ c (68,53; −39,38). Merge 203 → 184. No canto A havia 3 vértices empilhados (11,744–11,78): Hide Unselected + clique na aresta da laje para pegar só os de 11,78; Reveal Hidden; F; Shade Flat. Face Orientation ligada: sem vermelho (normal para cima). Foto depois_G75_no_vao_Z11_78.png.
- 01:14 G78 (objeto Casa_G78_Laje, malha Casa_G78_Laje_s) corrigida e salva (80 → 83 tri, +3,75%). Vão = metade de baixo/direita abaixo da diagonal (2 triângulos do fundo em 11,40, medianas (33,32; 37,74) e (35,61; 39,56) ≈ c (35,35; 37,81)). Laje de cima em 11,58 (as paredes vão a 12,18). Merge 170 → 154. Hide Unselected na camada 11,58; cantos conferidos um a um (todos 11,58 exatos): A (31,03; 36,837), TR (37,903; 41,376), BR (37,903; 35,927), BL (31,03; 35,927), N3 (32,178; 36,837) = ponta do recorte existente no canto de baixo/esquerda. Faces novas: quad N3–TR–BR–BL + triângulo A–TR–N3 (sem sobrepor o recorte nem o triângulo do canto, que já estavam em 11,58). Em A havia vértices empilhados → peguei pela aresta da laje (modo aresta). Shade Flat; Face Orientation sem vermelho. Fotos antes_G78_vao_tri_baixo_Z11_40.png, antes_G78_vao_tri_direito_Z11_40.png, depois_G78_vao_Z11_58.png.
- 13/12 01:20 G85 (Casa_G85_Laje): 163→165 tri (+1,2%). Vão = metade direita/baixo do bloco esquerdo a 11,40 (laje 11,58). Merge 345→328. Cantos conferidos a 11,58: TR (74,52; 5,962), BR (74,52; −1,888), BL (69,409; −1,888), N3 (70,197; −0,678). Novo quad N3–TR–BR–BL; o triângulo fino A–TR–N3 já existia a 11,58. Shade Flat; Face Orientation sem vermelho novo. Foto depois_G85_vao_Z11_58.png.
- 13/12 01:23 G97 (Casa_G97_Laje): 163→165 tri (+1,2%). Mesmo modelo da G85, vão = 2 triângulos do bloco esquerdo a 8,80 (medianas (71,17; −16,59) e (69,23; −18,48) ≈ c). Laje 8,98. Merge 345→328. 4 cantos TR/BR/BL/N3 selecionados: todos 8,98 (ΔZ 0,000001). Novo quad; triângulo fino A–TR–N3 já existia. Shade Flat; sem vermelho novo. Fotos antes_G97_vao_tri_direito_Z8_80.png, antes_G97_vao_tri_baixo_Z8_80.png, depois_G97_vao_Z8_98.png.
- 13/12 01:27 G104 (Casa_G104_Laje): 81→82 tri (+1,2%). Vão 1 = metade de baixo/direita do bloco do meio (2 triângulos a 5,80, medianas (64,09; 39,69) e (61,92; 37,68)). Laje 5,98; diagonal TR–BL ligada direto. Merge 163→152. Triângulo novo TR–BR–BL, mediana (64,091; 37,677) = c, 3 vértices em 5,98 (ΔZ 0). Shade Flat. Vão 2 (c 70,02; 41,97, área 1,8) = placa solta de 1,90×0,95 m a 5,80, isolada, sem parede nem laje vizinha → FALSO POSITIVO, não mexido. Fotos antes_G104_vao_tri_direito_Z5_80.png, antes_G104_vao_tri_baixo_Z5_80.png, depois_G104_vao_Z5_98.png.
- 13/12 01:31 G105 (Casa_G105_Laje): 71→72 tri (+1,4%). Vão = 2 triângulos do bloco esquerdo a 5,80 (medianas (42,32; 40,24) e (40,14; 38,34)). Laje 5,98. Merge 143→136; na camada 5,98 só 4 cantos (TL/TR/BL/BR). Triângulo novo TR–BR–BL, mediana (42,321; 38,343) = c, ΔZ 0. Shade Flat. Fotos antes_G105_vao_tri_direito_Z5_80.png, antes_G105_vao_tri_baixo_Z5_80.png, depois_G105_vao_Z5_98.png.
- 13/12 01:40 G124 (Casa_G124_Laje): 200→201 tri (+0,5%). Vão = 2 triângulos do bloco direito a 5,60 (medianas (52,02; 52,84) e (50,30; 50,57)). Laje 5,78 (triângulo TL–TR–BL + lasca na borda direita). Merge 412→391 (−21; vértices coincidentes no canto BL não fundidos antes). Triângulo novo BL–P–BR (P = ponta da lasca sobre a diagonal), mediana (51,788; 50,271) = c, ΔZ 0, sem sobrepor a lasca. Shade Flat. Aviso de memória do vigia às 01:34: salvo, 2 min, retomado. Fotos antes_G124_vao_tri_direito_Z5_60.png, antes_G124_vao_tri_baixo_Z5_60.png, depois_G124_vao_Z5_78.png.
- 13/12 01:43 G125 (Casa_G125_Laje): 71→72 tri (+1,4%). Vão = 2 triângulos do bloco direito a 2,80 (medianas (−20,29; 50,61) e (−18,30; 52,64)). Laje 2,98. Merge 143→136 (−7). Triângulo novo TR–BR–BL, mediana (−18,298; 50,606) = c, ΔZ 0. Shade Flat. Fotos antes_G125_vao_tri_direito_Z2_80.png, antes_G125_vao_tri_baixo_Z2_80.png, depois_G125_vao_Z2_98.png. FIM das 33 malhas (30 corrigidas + 3 falsos positivos G38/G72/G104 vão 2).

## Correção após o REPROVADO do corretor (cq.md, e9630f87e) — 13/12 02:06–02:41

Tudo só pela interface do Blender (windows-mcp), trava `tools/.trava_blender`, no `APROVAR_teto_2026-12-12.blend`
(original `Vila do Relo.blend` não salvo, mtime 12/12 17:27). Undo History conferido antes: nenhuma mudança de geometria do corretor.

- **R1 — G123 (casa da foto do Eduardo), bloco amarelo.** A face vista era a de baixo, em Z 5,60, virada para cima. Faixa da
  cota 5,78 + Merge by Distance (140→134, depois 134→131 vértices, faltava o canto BR/TR de fora). Triângulo novo em 5,78:
  BL (66,51; 47,466) – BR (73,198; 47,466) – TR (73,198; 54,266), mediana (70,969; 49,732). Tri 71→72 (+1,4%).
  Conferido em sólido de cima e em perspectiva no ângulo da foto: uma cor só. Fotos `R1_antes_*`, `R1_depois_*`.
  Bloco azul da G123: a minha face flat ao lado do triângulo smooth dava uma diagonal fraca → Shade Flat nas duas faces do topo.
- **R2 — G75.** Metade escura = diferença de sombreamento (minha face Shade Flat ao lado de faces Smooth com normais tortas nos
  cantos). Shade Smooth só na face nova piora (testado na G123). Correção: as 6 faces do topo do bloco do vão em **Shade Flat**
  juntas (todas horizontais → mesma cor). Forma não mudou (vértices/triângulos iguais). Fotos `R2_antes/depois_G75_*`.
  Honesto: o topo ficou *flat*, não *smooth*; como é plano, o resultado visual é uniforme.
- **R3 — mesma regressão em outras casas (achada na revisão em perspectiva).** Diagonal de dois tons nas G58, G66, G71, G72,
  G78, G85, G97, G104, G105, G124, G125. Correção igual em cada uma: modo face → clique numa face do topo → Select Similar →
  Normal (pega todas as faces viradas para cima) → Face → Shade Flat. Nenhum vértice movido, nenhuma face criada/apagada,
  nenhum material trocado; triângulos iguais. Fotos `R3_antes_*` / `R3_depois_*` de cada uma.
- **Revisão das 31 casas em sólido, perspectiva:** G4, G5, G7, G10, G15, G33, G34, G37, G38, G39 (Laje+Telhado), G44, G50,
  G59 (Laje+Telhado), G67 Telhado, G75 (Laje+Telhado), G96, G101, G123, G130, G133 sem defeito; as 11 da linha R3 corrigidas.
  Fotos `R3_revisao_*`. **De cima (ortográfica):** só G123 (`R1_*topo*`) e G133 (`R3_revisao_G133_topo.png`), mais duas vistas
  altas de vizinhança (`R3_revisao_vizinhanca_G59_G58_cima.png`, `R3_depois_G97_contexto_vizinhanca.png`); as demais não têm foto
  de topo ortográfica.
- Observado e NÃO mexido (fora do pedido): pequenas faces vermelhas (avesso) nas bordas laterais de G96/G101 e listras vermelhas
  nas paredes internas de várias lajes — já existiam no "antes"; uma aresta solta abaixo do bloco do meio da G72.
- Salvo 02:40:57. Blender aberto com a G123 enquadrada. Nada no Unity.

## 2ª conferência (b29e3fcce) — G123 reprovada por degradê — 13/12 02:51–02:53

- Causa: o bloco do antigo triângulo amarelo (o meu triângulo novo + o triângulo antigo, ambos em Z 5,78) ficou com
  sombreamento suave (degradê 178 → 80). Na 1ª correção eu só pus em Flat o bloco azul.
- Correção só pela interface, trava `.trava_blender`: Casa_G123_Laje em vista local → Edit → modo face → clique no topo do
  bloco → Select Similar → Normal (14 faces viradas para cima, os dois blocos) → Face → Shade Flat. Sem mover vértice, sem
  criar/apagar face, sem trocar material; 72 tri, 131 vértices (iguais).
- Fotos: `V2_antes_G123_topo_degrade.png`, `V2_depois_G123_topo_uniforme.png`, `V2_depois_G123_topo_contexto.png`,
  `V2_depois_G123_perspectiva_uniforme.png` (perspectiva alta vinda da rua, como a foto do corretor). Uma cor só, igual às vizinhas.
- APROVAR salvo; original intocado.
