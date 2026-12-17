# t17 — Andar e correr mais rápidos (12/11/2026)

**APLICADO 19:53** (pelo lote do coordenador, `lote.log` "=== t17 19:53:29": 4 arquivos gravados, `compilou compilando=False`, rc=0; 0 `error CS` no Editor.log às 21:52).
**Status: APLICADO E COMPILADO. A prova no Play (Fase B) é do coordenador: `tools/ue/rs/t17_prova.cs`.** Não marcar FEITO até sair o `prova_resumo.txt`.

## O pedido (vídeo `C:\Users\Usuário\Desktop\Andar devagar.mp4`)
> "o andar dele está muito devagar, tem que ser mais rápido e o correr dele também ... tem que ser um pouco mais rápido que esse daqui ...
> o andar ser metade dessa velocidade que ele está correndo atualmente porque está muito devagar"

Decisão (o próprio pedido define os números): **andar novo = metade do correr antigo = 5,2 / 2 = 2,6 m/s** (antes 2,0, +30 %);
**correr novo = 6,2 m/s** (antes 5,2, +19 %, "um pouco mais rápido").

## Causa / onde ficam as velocidades (procurei em Scripts/, cenas/prefabs e Resources)
- `Scripts/GTA4/Jogador/ParametrosMovimento.cs`: na ReeloCity o `AplicadorMovimento` (posto pela MontagemJogadorMundo) **escreve a cada quadro**
  `Jogador.andar/correr` com estes padrões (não existe asset `.asset`; é `CreateInstance`) → andar 2,0 / correr 5,2.
- `Scripts/Jogador.cs:231` (padrões, valem no quarto): andar 2,0 / correr 5,2. Nenhuma cena/prefab serializa estes campos (o Jogador é posto em runtime).
- **Pé patinaria**: `Jogador.cs:746` tocava o ciclo a `speed / (VelocidadeNatural ?? andar|correr)`. O player Genies (`UsarHumanoide`) não tem
  meta → a "velocidade natural" era o próprio `andar/correr`. Subir a velocidade deixaria a animação a 1× com o corpo 30 % mais rápido = pé
  escorregando. Os ciclos aprovados (`Resources/AnimacoesJogadorGenies/andar.anim` 1,167 s, `correr.anim` 0,667 s) foram ajustados para 2,0 e 5,2.

## O que foi feito (edições pontuais, `aplicar.py` — reversível com `python aplicar.py desfazer`)
1. `Jogador.cs`: `andar = 2.6f, correr = 6.2f`; nova `const VEL_CLIPE_ANDAR = 2.0f, VEL_CLIPE_CORRER = 5.2f` (passada do clipe) e a linha do
   ritmo usa essas constantes → a passada acelera junto: andar toca a 1,30×, correr a 1,19×, **sem patinar**.
   Biomecânica: as poses são as mesmas aprovadas (só o tempo muda) → ângulos de junta idênticos aos já conferidos. Cadência: andar 2,2 passos/s
   com passo de 1,17 m (caminhada rápida real a 2,6 m/s ≈ 2,2–2,3 passos/s); correr 3,6 passos/s com passo de 1,73 m.
2. `ParametrosMovimento.cs`: andar 2,6 / correr 6,2 (trote 4,1 e sprint 7,8, desligados, na mesma proporção).
3. Dependências das velocidades antigas (mesma folga ×1,19 para não mudar a dificuldade aprovada):
   - `Resources/perseguicao_pipa.json` — ladrão: velAtePipa 4,6→5,5, velFuga 4,9→5,85, velCansado 3,6→4,3 (fase da corrida pela distância,
     não patina); cão com a pipa: velAtePipa 5,5→6,55, velFuga 5,8→6,9, velCansado 4,2→5,0 (galope aprovado de 8 m/s tocado na velocidade real).
   - `Scripts/Demo/Cachorro.cs` (cão do mandado do Cap. 1 / diárias): velFuga 5,8→6,9, velCansado 4,2→5,0 ("o cão ganha em reta com fôlego e
     perde cansado", como antes) e o teto do ritmo do galope 3,8→4,4 (o clipe de 1,6 m/s a 1× chega a 7 m/s sem patinar; antes parava em 6,08).
   Conferidos e **sem mudança** (relativos ou abaixo/acima dos limites): CaoJogador (velocidade do jogador + 0,4, ≤ 8), velCorrendoAPe 3,6,
   JogoDicaCorrer (andar + folga), animação "correr" acima de andar+0,5, pulo correndo, Atributos (>3 / >5), Golpes (>3), PegadasMaterial (>3,5),
   SonsCidade (>4; passo sonoro por distância → acompanha), câmera (CameraReage/Desfoque só veículos), Digo guiando no Cap. 1 a 3,0 m/s
   (espera o jogador), SeguidorJogador (1,6/4,5 por distância, igual antes), Cap. 2 sem corrida cronometrada.
   Observações: Rolamento limita a 5,2 m/s (rolar vindo a 6,2 perde 1 m/s — rolagem aprovada, não mexi); o corgi (sem galope novo) já patinava
   acima de 3,2 m/s antes desta mudança (limite do clipe do kit) — não é desta tarefa.

## Prova (Fase B, no Play do coordenador)
`bash rs.sh t17_prova.cs 60` com a cidade carregada (a pé, em lugar aberto) → ~35 s; depois `bash rs.sh t17_prova_ler.cs 30`.
Faz 4 retas a partir do mesmo ponto (direção com mais espaço livre): antes_andar 2,0 · antes_correr 5,2 · depois_andar 2,6 · depois_correr 6,2
("antes" = números antigos postos nos ParametrosMovimento do Play; com o código novo isso toca a 1×, igual ao jogo antigo). Mede velocidade real
(m/s), passos/s e deslize do pé no apoio (m/s, critério: depois ≈ antes); fotos `t17_andar/fotos/t17_<trecho>_1|2.png`; resumo
`t17_andar/prova_resumo.txt`; amostras `med_<trecho>.txt`. No fim devolve 2,6/6,2. Não entra/sai do Play nem grava nada.

## Arquivos
- Alterados: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogador.cs`, `.../Scripts/GTA4/Jogador/ParametrosMovimento.cs`,
  `.../Scripts/Demo/Cachorro.cs`, `.../Resources/perseguicao_pipa.json`
- Cópias de antes: `tools/agentes_12-11/t17_andar/antes/`
- Scripts: `tools/agentes_12-11/t17_andar/aplicar.py`, `tools/ue/rs/t17_prova.cs`, `tools/ue/rs/t17_prova_ler.cs`
  (`tools/ue/rs/t17_medir.cs` = rascunho da medição, substituído pela prova)


## Fase B (22:00) — veredito: PASSOU na proporção; PROVA INVÁLIDA no valor absoluto e no deslize do pé (avaliado 12/11 23:35)
`prova_resumo.txt` (22:40, campo do parque, fotos sem diálogo, jogador correndo no gramado):

| trecho | pedida | medida | medida/pedida |
|---|---|---|---|
| andar antes | 2,0 | 1,37 m/s | 0,69 |
| andar depois | 2,6 | 1,81 m/s | 0,70 |
| correr antes | 5,2 | 3,64 m/s | 0,70 |
| correr depois | 6,2 | 4,41 m/s | 0,71 |

- Depois/antes: andar 1,81/1,37 = **1,32** (pedido 1,30: andar = metade do correr antigo = 2,6); correr 4,41/3,64 = **1,21** (pedido
  1,19, "um pouco mais rápido"). `jog.speed` no log = 2,60 / 6,20 exatos. A mudança está certa e no tamanho pedido.
- Os 70 % são do editor, não do jogo: `Jogo.cs:16 MAX_STEPS = 3` passos de 1/60 s por quadro; a ~13 fps (dt ≈ 0,072 s) o corpo anda só
  0,05 s por quadro — `med_depois_andar.txt` mostra exatamente 0,130 m por amostra (= 2,6 × 0,05) com dt de 0,06–0,10 s. Num PC a 60
  fps a velocidade é a pedida. O deslize medido (1–4 m/s, até no ANTES aprovado) vem do mesmo efeito: o Animator anda 0,072 s por quadro
  e o corpo 0,05 s → animação 1,44× adiantada; essa medida não separa deslize real. Por unidade de velocidade ficou igual ao antes (não
  piorou), mas não prova "sem deslize".
- Rodada 2 (só prova): `tools/ue/rs/t17_prova2.cs` + `rodada2/prova.sh` + `rodada2/ORDEM.txt`: db_modo_livre + fechar_dialogo antes;
  relógio fixo 1/60 (Time.captureDeltaTime; volta a 0 no fim) → 1 passo por quadro, corpo e animação no mesmo tempo, amostra a 60 Hz;
  mesmo ponto. Resultado `rodada2/prova2_resumo.txt`. Compila (csc do Unity, 23:29).
  Critério: velocidade_real ≈ pedida (±5 %) e deslize no apoio do depois ≤ o do antes (+0,05 m/s) e ≤ 0,15 m/s.


## Fase C (00:00) — veredito: PASSOU na velocidade (o pedido) / deslize do pé: defeito ANTIGO dos clipes, não causado pelo t17 — 13/11
`rodada2/prova2_resumo.txt` (relógio 1/60 = tempo de jogo): velocidade real **2,00 / 5,14 / 2,60 / 6,20 m/s** para 2,0 / 5,2 / 2,6 / 6,2
pedidos. Andar novo = metade do correr antigo (2,6) e correr +19 % (6,2): FEITO e medido.

Deslize (o resumo dizia 1,1–6,2 m/s — medida errada: o apoio vinha só da altura da ponta do pé, que fica baixa também no balanço).
Refiz a conta fora do Unity com os mesmos `rodada2/med_*.txt`, comparando quanto o pé recua em relação ao corpo enquanto está no chão
com quanto o corpo anda nesse tempo (1,00 = sem deslize):

| trecho | pé esq. | pé dir. |
|---|---|---|
| andar ANTES (2,0, clipe a 1×) | 0,53 | 0,56 |
| andar DEPOIS (2,6, clipe a 1,30×) | 0,55 | 0,55 |
| correr ANTES (5,2, 1×) | 1,17 | 1,49 |
| correr DEPOIS (6,2, 1,19×) | 1,17 | 1,45 |

- O t17 não piorou nada: a razão ficou igual porque o ritmo do clipe sobe junto com a velocidade (VEL_CLIPE_ANDAR/CORRER).
- O deslize é ANTIGO. O clipe aprovado `Resources/AnimacoesJogadorGenies/andar.anim` tem movimento de raiz gravado de 1,41 m em 1,167 s
  = **1,21 m/s** (RootT.z): é um passo de quem anda a ~1,2 m/s, e o jogo o toca a 2,0 desde antes (o pé escorrega ~45 % para a frente).
  O `correr.anim` não tem raiz (no lugar); pelos dados a velocidade natural dele fica entre ~5,7 e 7 m/s (o pé escorrega para trás).
- Correção definitiva do ANDAR: não dá por código sem perder o realismo. Para o clipe atual não escorregar a 2,6 m/s ele teria que tocar
  a 2,15× (~3,9 passos/s, passo de criança apressada; quem anda a 2,6 m/s dá ~2,3 passos/s com passo de ~1,1 m). Precisa de um ciclo de
  andar NOVO no Blender com o passo de 2,6 m/s → animação nova = aprovação do Eduardo (Lei). Fica BLOQUEADO até a decisão dele.
- CORRER: dá para corrigir com 1 número (`Jogador.VEL_CLIPE_CORRER`, `Jogador.cs:238`) = velocidade natural do clipe. Os dados de hoje
  dão 5,7–7 m/s, largo demais para "certo de primeira". A prova3 mede direito: grava também o tornozelo (apoio = tornozelo E ponta no
  chão) e `rodada3/analisa_pe.py` dá o deslize real por pé e a velocidade natural de cada clipe (testado com dados sintéticos: devolve
  exatamente o deslize posto). Arquivos: `tools/ue/rs/t17_prova3.cs`, `rodada3/prova.sh`, `rodada3/analisa_pe.py`, `rodada3/ORDEM.txt`.


## Fase D (01:45) — veredito: NÃO RODOU (Play caiu antes) — avaliado 13/11
- Continua valendo `rodada3/prova.sh` (`t17_prova3.cs` + `rodada3/analisa_pe.py`): não usa bike nem osso de pé como portão.
- Situação: velocidade PASSOU (Fase C: 2,60/6,20 m/s em tempo de jogo). O deslize do ANDAR é do clipe aprovado (1,21 m/s gravado,
  tocado a 2,0 desde antes): precisa de ciclo novo no Blender com a aprovação do Eduardo, e fica BLOQUEADO até a decisão dele. O CORRER
  se corrige com 1 constante depois que a prova3 der a velocidade natural do clipe. Rodada 4: não precisa.


## Fase E (08:37) — veredito: velocidade PROVADA NO PLAY / deslize do ANDAR medido = DECISÃO DO EDUARDO (ciclo novo no Blender) — 13/11
Prova `t17_prova3.cs` rodou 08:56 (`faseE/t17_andar_rodada3.txt`, dados `rodada3/med3_*.txt`, 349 amostras a 60 Hz por trecho).
- Velocidade real: **2,00 / 5,20 / 2,60 / 6,20 m/s** para 2,0 / 5,2 / 2,6 / 6,2 pedidos (igual à Fase C). PROVADO.
- `analisa_pe.py` quebrou só no `print` (UnicodeEncodeError cp1252); rodado de novo com PYTHONIOENCODING=utf-8 — mas os números dele
  estão ERRADOS (+5,75 m/s de deslize a 2,6 m/s é impossível): o apoio "ponta e tornozelo a 3 cm do mínimo" pegava o balanço do pé.
  Analisador corrigido `rodada3/analisa_pe2.py` (apoio = tornozelo parado na altura mínima ±6 mm por ≥ 0,2 s; no andar o tornozelo
  fica cravado em 8,5 cm por ~0,45 s, fácil de ver na série) → `rodada3/deslize2.txt`:

| trecho | pé esq. (6 apoios, limpo) | pé dir. |
|---|---|---|
| andar ANTES 2,0 m/s (1×) | **+1,15 m/s = 73 cm por apoio** (58 % da velocidade) | +1,37 m/s, 53 cm |
| andar DEPOIS 2,6 m/s (1,30×) | **+1,51 m/s = 69 cm por apoio** (58 %) | +2,05 m/s, 45 cm |

  O pé que devia estar parado no chão anda para a FRENTE ~1,5 m/s (≈ 0,7 m em cada apoio). Em relação ao corpo o pé recua só
  ~0,85 m/s no clipe a 1× → para não escorregar a 2,6 m/s o clipe teria que tocar a ~3× (inviável, passo de desenho animado).
  Mesma conclusão da Fase C: precisa de ciclo de andar NOVO no Blender com passo de 2,6 m/s → **decisão/aprovação do Eduardo**.
  O t17 não piorou: a proporção (58 %) é a mesma antes e depois.
- CORRER: o apoio dura só ~0,1 s (6–8 quadros) e o tornozelo não fica parado; o deslize sai entre −1,7 e +1,0 m/s conforme o critério
  — não confiável para fixar `VEL_CLIPE_CORRER`. Não mexer nessa constante com estes dados.
- Indício (não medido na malha): o osso da ponta do pé (Toes) desce até 5–6 cm ABAIXO da base do jogador no andar e no correr (parado
  fica 3,5 cm acima), antes e depois — a ponta pode estar entrando no chão no fim do apoio. É do clipe; entra no mesmo ciclo novo.
- Fotos (08:56–08:57, renderizadas normais, sem tela preta): `rodada3/fotos/t17_{antes,depois}_{andar,correr}_{1,2}.png` — o pé fica
  parcialmente atrás da faixa de aviso; foto parada não mostra deslize (o número acima é a prova).
- Rodada 5: não há correção de código possível sem perder o realismo; aguarda o Eduardo decidir o ciclo novo.


## Rodada 5 (13/11) — PROVA VISUAL preparada (Eduardo: "t17 você não me mostrou") — NÃO RODOU AINDA
- `tools/ue/rs/t17_prova5.cs` + `rodada5/prova.sh` + `rodada5/ORDEM.txt` + `rodada5/monta.py`. Nada em Assets.
- No Play já aberto: acha calçada reta/plana/seca de 13 m perto do jogador, câmera DO JOGO parada de lado (CameraRig.retrato),
  cartão escondido, teclas reais (D / D+Shift, método do a9_zb), relógio 1/60; 42 fotos do ANDAR 2,6 (30/s) e 42 do CORRER 6,2 (60/s)
  + posição do pé no mundo em todo quadro + matriz da câmera por foto. Termina com o jogador parado na calçada seca.
- Depois: `monta.py` → `rodada5/t17_{andar,correr}_pe.gif`, `t17_{andar,correr}_apoio.png`, `t17_comparacao.png` (verde = onde o pé
  pisou, vermelho = onde está, cm por quadro). Testado com dados sintéticos dos med3 reais: andar +63 cm para a frente no apoio.

## Fase F (12:27) — veredito: PROVADO NO PLAY (prova visual pronta para o Eduardo) — avaliado 13/11 12:55
Saída: `faseF/t17_andar_rodada5.txt`, `rodada5/prova5_resumo.txt`, `rodada5/monta_resumo.txt`.
Os 3 critérios do ORDEM.txt: (1) velocidade real 2,60 m/s andar / 6,20 m/s correr = pedida → OK; (2) fotos com quadro trocado 0 e 0 → OK;
(3) GIF conferido quadro a quadro (1, 9, 17, 25, 33, 43) e montagens: a marca vermelha e o círculo amarelo ficam EM CIMA do tênis no apoio,
a linha verde "onde pisou" fica parada (câmera do jogo parada de lado, árvore/vitrine no mesmo lugar) → GIF CERTO, pode mostrar.
Lugar: calçada seca e plana do Centro (430,1; 0,15; 463,4). Obs.: no correr, com o pé no ar, a marca vermelha é desenhada no chão embaixo dele
(projeção) — normal. Noite (18:50), escuro mas legível; um pedaço do minimapa aparece no canto.
Para o Eduardo (3 linhas):
1. ANDAR (2,6 m/s): o pé esquerdo pisa na linha verde e, ainda no chão, ESCORREGA 63 cm para a frente em 0,42 s — devia ficar parado.
2. Causa: o ciclo andar.anim foi feito para 1,21 m/s e o jogo anda a 2,6 m/s; o corpo vai mais rápido que o passo (58% de deslize).
3. CORRER (6,2 m/s): escorrega pouco (8–17 cm para TRÁS em 0,07–0,1 s). Decisão dele: fazer o ciclo de andar novo no Blender para 2,6 m/s.
Arquivos: `rodada5/t17_andar_pe.gif`, `rodada5/t17_correr_pe.gif`, `rodada5/t17_comparacao.png`, `rodada5/t17_andar_apoio.png`, `rodada5/t17_correr_apoio.png`.


## Rodada 6 (13/11) — ANDAR NOVO de 2,6 m/s no Blender — APROVADO pelo Eduardo (~14:05: "O andar ficou bom, ta aprovado")
Autorização: "Sim, pode fazer o andar". Fonte do andar.anim antigo: ação `andar_natural` (varredor_genies.blend) → `Animacoes/Genies/genies_andar_natural.fbx`
→ `Editor/ImportarClipesGenies.cs` → `Resources/AnimacoesJogadorGenies/andar.anim` (1,21 m/s). Esse clipe também é o dos MORADORES
(AndarGenies, MultidaoGenies, Personagem.Classificar) — por isso NÃO é trocado: o novo entra como `andar_jogador.anim`, só do jogador.
- Arquivo novo: `Animacoes/Blender/genies_andar_2m6_APROVAR_2026-11-13.blend` (base: bike_genies_pe_pedal_APROVAR, Genies + Default +
  tênis do jogo `Tenis_T2_M_unity`), ação `andar_2m6` (a versão que estava na tela antes do último ajuste está guardada como
  `andar_2m6_visto_Eduardo_1405`). Gerador `rodada6_andar/andar_2m6.py`, conferência `rodada6_andar/medir_andar.py`,
  pesquisa `design/research/biomecanica_andar_rapido.md`.
- Ciclo calculado (sem Mixamo): pés pelo contato (calcanhar → chapado → rola na bola com os dedos chapados), pernas por IK no plano da
  perna, quadril pela perna de apoio (pêndulo invertido, Fourier, laço perfeito), pelve ±12° / queda 4,5° / anteversão 10°, tronco
  contra-gira, cabeça estável, braços em oposição (±28°, cotovelo 42±13°). 34 quadros a 60 fps = 0,567 s; passada 1,473 m; passo
  0,737 m; 3,53 passos/s. Limite físico: a perna do avatar (quadril–tornozelo 0,668 m) não fecha 2,6 m/s com passo maior sem o
  tornozelo/quadril saírem da lei (explorado com `explorar2()`); por isso a cadência é alta (andar bem acelerado, sem fase de voo).
- Medido em TODOS os quadros (sola = MALHA do tênis contra z=0; mundo = pose no lugar + 2,6 m/s·t):
  deslize por apoio E 0,4 mm / D 6,7 mm (≤ 10); sola×chão no apoio 0,45–0,99 mm (nunca < 0); folga no balanço ≥ 13 mm;
  biomecânica OK (tornozelo −19,8…, joelho máx 77,6°); membros×corpo 0 mm (braços e pernas × tronco e × outro membro);
  torção ≤ 5,7°; emenda do laço 0°; tremor máx 9,9°/q² (perna). Malha: razão de aresta 0,031–6,0 nas dobras de virilha/axila (o
  andar aprovado antigo dá 0,05–5,2 no mesmo teste); fotos de zoom de quadril, joelhos, tornozelos, mãos, cotovelos, pescoço e axila
  em 4 fases sem defeito: `rodada6_andar/fotos/folha_zoom_q00|09|17|26.png`, lado `rodada6_andar/fotos/folha_lado.png`.
- Depois do que o Eduardo viu: só TOE_MAX 39→40 (dedos ≤ 40°, lei) para o tornozelo do fim do apoio sair de −20,4° → −19,8°;
  diferença máx. 0,99° (pé esq., q16) e 3,8 mm — invisível.
- Exportado (sem Assets): `rodada6_andar/export/genies_andar_jogador.fbx` (`exportar_andar.py`, mesmo jeito das aprovadas).
- Unity (NÃO aplicado): `rodada6_andar/aplicar.sh` [desfazer] — so_play play=False, cópia do antes, FBX → Assets/Animacoes/Genies,
  `t17_andar_importar.cs` (mesmos ajustes do ImportarClipesGenies) → `andar_jogador.anim`, `aplicar_cs.py` no Jogador.cs (toca
  "andar_jogador" com VEL_CLIPE_ANDAR_NOVO = 2,6 → 1× a 2,6 m/s; o "andar" antigo fica para os moradores), refresh, 0 error CS ou
  desfaz. Prova: `rodada6_andar/prova.sh` (prova5 + montagem com o critério do andar novo).


## Rodada 7 (13/11) — causa do pé escorregando no Play (rodada 8 do coordenador: E 47 cm, D 11 cm) e correção pronta (NÃO aplicada)
- Tempo/velocidade estão certos: no Play o ciclo dura ~0,57 s e, no apoio, o tornozelo recua 0,043 m por quadro = 2,6 m/s (med5_andar.txt).
  O defeito é o LUGAR das pernas: a esquerda pisa com o pé 0,2 m mais atrás e ainda indo para a frente (encosta em u=+0,06 e vai a +0,23
  já no chão), a direita pisa certo (u=+0,35). Trajetória do pé esq. deslocada ~0,22 m em relação à dir.
- Causa (medida nos arquivos, sem Unity): o exportador FBX do Blender grava a pose padrão dos ossos com a pose do QUADRO ATUAL
  (`io_scene_fbx/export_fbx_bin.py: fbx_object_tx(rest=False)`); o exportar_andar.py rodou no quadro 0 → no FBX: Hips girado −12°,
  coxa esq. 44,8° × dir. 6,5°, joelho esq. 15° × dir. 54° (`rodada7_andar/verificar_fbx.py`). O Unity monta o avatar Humanoid do
  FBX (CreateFromThisModel, mapa automático) a partir dessa pose → músculos medidos contra uma "T-pose" no meio do passo. No .anim
  importado as pernas ficam assimétricas (`rodada7_andar/simetria.py`): E×D (meia passada) até 0,84 músculo (Upper Leg Front-Back
  E 0,09…1,16 × D −0,13…0,90; Foot Up-Down E + × D −). No avatar do jogador isso desloca cada perna → pé escorregando. O andar antigo
  (andar_natural) tem o mesmo defeito (exportado no meio do passo: coxas 34,8° × −16,2°) — explica parte dos 73/53 % de antes.
  Descartados: velocidade do clipe (60 fps, 0,5667 s, VEL_CLIPE_ANDAR_NOVO 2,6 → 1×), raiz (RootT.x/z ±1–2 cm, no lugar), mistura
  (só andar_jogador no trecho), IK de pé (os alvos LeftFootT/RightFootT do clipe são simétricos e recuam 2,6 m/s).
- Correção: `rodada7_andar/exportar_andar_repouso.py` — mesma ação aprovada, pose padrão = REPOUSO (chave de repouso fora do ciclo, no
  quadro −10; cozimento só de 0 a 34). FBX novo `rodada7_andar/export/genies_andar_jogador.fbx`: pose padrão simétrica (Hips 0° de giro,
  coxas 1,44°/1,44°, joelhos −2,36°/−2,36°). Movimento igual: reimportando os 2 FBX no Blender os ossos do corpo têm o MESMO desvio em
  relação à ação aprovada (103,26 × 103,27 mm, ambos no RightToeBaseBind — artefato da importação do Blender nos ossos de ponta).
  A animação visível NÃO muda (é a aprovada); muda só a referência do avatar no Unity → no jogo as pernas passam a fazer o que o
  Blender mostra.
- `rodada7_andar/aplicar.sh` [desfazer]: so_play play=False; confere o FBX (pose padrão simétrica); cópia do antes (FBX/.anim/.meta);
  copia o FBX; reimporta (`t17_andar_importar.cs`, compila com 0 erros no compilar.py do nevoa_altura); exige `simetria.py` OK no
  .anim (≤ 0,08) senão desfaz; refresh + 0 error CS senão desfaz. Sem .cs novo. `rodada7_andar/prova.sh` = a mesma da rodada 6.
- Observação (fora do t17): `genies_morador_correr_pipa.fbx` também tem pernas assimétricas no .anim (mesmo exportador) — vale
  reexportar do mesmo jeito.
- Rodada 9 (14:51) o aplicar.sh parou (exit 2) sem aplicar: o `python -I` ignora PYTHONIOENCODING → o "É" saía em cp1252 e o grep
  "SIMÉTRICAS…: OK" nunca casava (a pose padrão ESTAVA simétrica). A linha "CURVAS IGUAIS: NÃO / 24°" não era diferença real: o FBX
  guarda Euler e a mesma rotação sai com outro trio quando a pose padrão muda (o movimento foi conferido no Blender: ossos do corpo iguais).
  Corrigido: verificar_fbx.py/simetria.py imprimem em UTF-8 e marcadores ASCII (PERNAS_SIMETRICAS=OK, SIMETRIA_ANIM=OK) que o aplicar.sh
  procura; comparação de Euler tirada. Ensaio sem Unity: FBX novo passa; FBX antigo e .anim atual são barrados.
- Rodada 10 (15:28): a reimportação com a pose de repouso deu músculos IGUAIS aos de antes → a pose padrão do FBX não era a causa e a
  "assimetria" dos músculos E×D é só a convenção do esqueleto Genies (ossos E/D com o mesmo eixo local, não espelhados; o avatar do
  jogador `AvataresOffline/Jogador/Jogador_Avatar.asset` tem a MESMA T-pose e o mesmo mapa do FBX → a conversão é exata). O gate de
  simetria estava errado; o aplicar.sh desfez sozinho (saída 5) e Assets voltou igual (cmp do FBX e do .anim com antes/: iguais).
- CAUSA REAL: `Scripts/PesNoChao.cs` (IK de pés do Genies do jogador, `JogoDemo.PesNoAvatarGenies`) baixa o quadril até a perna de
  apoio ter no máximo 97 % do comprimento (`Alcance`, `perna * 0.97f`). O andar de 2,6 m/s pisa com o joelho a 1–5° (99,8 %) → no
  contato o quadril desce ~2 cm; o pé que termina o balanço (folga de 6–16 mm no Blender) fica abaixo do piso e o PesNoChao o prende NO
  piso enquanto ainda anda para a frente (med5: tornozelo esq. já na altura do apoio em u=+0,06 e indo a +0,23) → o "apoio" escorrega.
- Correção (v2, `rodada7_andar/aplicar.sh` + `aplicar_pes.py`): só com a animação "andar_jogador" a perna pode ir a 100 %; as outras
  continuam a 97 %. Edição de 3 linhas, compila com 0 erros (compilar.py do nevoa_altura), desfazer testado (volta o arquivo idêntico).
  Animação visível = a aprovada (nada no FBX/.anim). O aplicar.sh do FBX ficou como `aplicar_fbx_repouso_NAO_USAR.sh.txt`.
- Rodada 11 (16:18): o PesNoChao a 100 % não mudou nada (E 47 cm, D 11 cm) → NÃO era ele. Prova com os dados do Play (med5) × Blender
  (`rodada8_andar/blender_ref.json`, tornozelos/quadril por quadro): `analisa8.py` dá AMPLITUDE do vaivém de cada pé igual ao Blender
  (E 0,682 / D 0,716 m × Blender 0,692 / 0,698) → passada, fase e escala estão certas; o que difere é o CENTRO: no jogo o pé esq. vai e
  volta em torno de −0,113 m e o dir. de +0,110 m (Blender: os dois em −0,03) → cada perna girada no quadril para lados opostos
  (~±10°), constante. É o mesmo desvio que aparece nos músculos do .anim (Upper Leg Front-Back E×D 0,23 de diferença) → suspeita forte:
  a conversão músculo→osso do avatar do jogador não é a mesma do avatar montado do FBX. O PesNoChao não faz desvio oposto e constante.
- Rodada 8 (`rodada8_andar/`, só prova, nada aplicado): `tools/ue/rs/t17_prova8.cs` (compila 0 erros) faz 3 passadas — normal / sem
  PesNoChao / sem PesNoChao e sem ContatosJogadorGenies — e grava por quadro também o tempo do clipe, o quadril, o estado do PesNoChao
  e os MÚSCULOS do avatar do jogador (HumanPoseHandler); `analisa8.py` compara músculos jogo × clipe no mesmo tempo, o centro do vaivém
  × Blender e o deslize. Se os músculos batem e o centro continua deslocado sem IK → causa = avatar (correção: importar o clipe com o
  avatar do jogador, CopyFromOther = Jogador_Avatar). `prova.sh` roda tudo.


## Rodada 9 (15/11) — correção pela conversão músculo→osso do AVATAR REAL (preparada, NÃO aplicada)
- Avatar real do jogo: `Assets/PipaVerse/AvatarProprio/EsqueletoAvatar_Humanoide.asset` (guid 8d4c1d3a…), no Animator da raiz de
  `Resources/AvatarProprio/EsqueletoAvatar.prefab` = `esqueleto` do `Resources/AvatarProprio/Catalogo.asset`, instanciado por
  `Scripts/AvatarProprio/MontadorAvatar.cs:93` (Montar). Variante `Baixo/` (mesmo nome, `Resources/AvatarProprio/Baixo/…`) é byte a byte igual.
  Procurei: grep em Assets/ e Packages/ (.asset/.prefab/.meta/.cs, nome e guid), tools/ue/rs.
- `rodada9_andar/comparar_avatares.py` (só leitura, `comparar_avatares.txt`): EsqueletoAvatar_Humanoide × Jogador_Avatar = mesmo mapa
  (52 ossos), mesma T-pose (pernas 0,000°/0,00 mm; pior osso 0,022° num dedo), eixos músculo≤0,063°. Os dois avatares do jogador são iguais.
- O FBX em Assets (`Animacoes/Genies/genies_andar_jogador.fbx`) é o da rodada 6 (cmp igual): SÓ armature (286 LimbNode, sem malha, sem
  BindPose) com a pose padrão no meio do passo (coxa E 44,8° × D 6,5°, joelho 15° × 54°). O avatar que converteu o clipe em músculos é o
  sub-asset desse FBX (CreateFromThisModel, mapa/esqueleto vazios no .meta) — não o do jogo. Músculo certo + avatar diferente = perna girada.
- Correção: `tools/ue/rs/t17_andar_avatar_real.cs` (um script; compila 0 erros no compilar.py): rotações dos ossos do Blender (cópia
  generic temporária do FBX) → esqueleto real → HumanPoseHandler(avatar real) → músculos, ajuste fino das pernas até os pontos do pé
  ficarem ≤ 1 mm do Blender, toca o clipe pelo PlayableGraph no avatar real e só grava (mesmo GUID) se erro ≤ 10 mm, centros ≤ 1,5 cm do
  Blender, deslize ≤ 1 cm. Também mede o clipe ATUAL no avatar real e no do FBX (prova da causa sem Play). Saída `rodada9_andar/gerador9.txt`.
- `rodada9_andar/aplicar.sh` [desfazer] e `rodada9_andar/prova.sh` (prova8 + `analisa9.py`, linha T17_PROVA9=PASSOU/FALHOU; com os
  dados de hoje dá FALHOU: −0,113/+0,110 m, 46/11 cm).
- APLICADO e provado pelo coordenador 15/11 19:30/19:34 (`gerador9.txt`: T17_GERADOR=OK; T-pose do avatar do FBX × real 13–24° nas
  pernas; clipe antigo no avatar do FBX = Blender −0,030/−0,033, no real −0,113/+0,111 → causa provada). Play: sem PesNoChao deslize
  0,9/0,8 cm; centros pelo QUADRIL −0,029/−0,033 (= Blender; os −0,052/−0,056 eram em relação à base, corpo 2 cm à frente).
  Com PesNoChao: 28,4/24,7 cm por apoio.

## Rodada 10 (15/11) — PesNoChao relativo no andar_jogador (preparada, NÃO aplicada)
- Causa: `PesNoChao.cs` LateUpdate prende o tornozelo do pé "apoiado" (apoio por velocidade < 0,35 m/s) numa altura ABSOLUTA
  (`pisoE = chaoE + tornozeloE`); no fim do balanço e no rolamento sobre a ponta o pé anda devagar mas ainda se move → é puxado ao piso
  andando (o apoio medido vira 0,21 s em vez de 0,11 s e escorrega 25–28 cm).
- Correção (`rodada10_andar/aplicar_pes.py`, 3 trechos, compila 0 erros): só com "andar_jogador" o piso de cada pé = altura animada + (chão
  visual sob o pé − base). Plano: pés e quadril descem juntos o desnível (≈ 2 cm), perna intacta (IK pulado se o pé já está no alvo e o
  chão é plano). Degrau/rampa: cada pé soma o desnível do chão dele; quadril pela média/alcance como antes. Outras animações: iguais.
- `rodada10_andar/aplicar.sh` [desfazer] e `rodada10_andar/prova.sh` (+ `analisa10.py`: centro × quadril; com os dados de 19:34 dá
  centros OK e normal FALHOU 28,4/24,7 cm, como devia).

## Rodada 11 (15/11) — 2 conferências preparadas (NADA aplicado; nada em Assets/Unity; .cs compilados fora com o compilar.py: 0 erros)
### (A) PesNoChao relativo em ESCADA / MEIO-FIO / RAMPA — `rodada11_degraus/`
- Prova: `rodada11_degraus/prova.sh` + `tools/ue/rs/t17_prova_degraus.cs` (Play aberto com a cidade): acha pela cena o lance de
  `Escadas.Todas` mais perto (chão no pé e no topo), um meio-fio/degrau de 8–25 cm (perfil a cada 5 cm) e uma rampa reta de 3–12° (6 m);
  sobe e desce cada um com a tecla D real (relógio 1/60, câmera do jogo de lado). Por quadro: malha assada dos pés × malha VISÍVEL do chão
  (colisores sem renderer, como a rampa invisível da escadaria, não contam): nada dentro > 1 mm; apoio (tornozelo < 0,25 m/s) com sola
  −1…8 mm e deslize ≤ 1 cm; quadril |Δy| ≤ 3 cm/quadro; fotos. Saída `prova_degraus_resumo.txt`, linha `T17_DEGRAUS=PASSOU|FALHOU`.
- Observação: as 47 escadas são todas do degrau padrão (27/18,8 cm) → no lance o jogador usa a POSE CALCULADA (PoseCalculadaGenies; o
  PesNoChao fica desligado por `PoseAtiva`) e o motor toca "andar", não "andar_jogador"; o IK relativo só age antes/depois do lance. A
  prova separa os quadros (pose da escada × IK relativo).
- Pelo código já dá para ver 3 falhas do IK relativo fora do plano → correção pronta `rodada11_degraus/aplicar.sh` [desfazer] +
  `aplicar_pes.py` (4 trechos, só com "andar_jogador"; no plano as contas dão o mesmo de hoje; testado numa cópia: aplica, detecta
  já-aplicado, compila 0 erros):
  1. quadril pula no meio-fio: a cápsula sobe o degrau de uma vez (stepOffset 0,2) e o offQuadril (12/s) só corrige 18 %/quadro (~12 cm de
     pulo) → desconta o salto da base e anda ≤ 1,5 m/s;
  2. pé flutua na rampa subindo: o piso = MAIOR dos raios (tornozelo e ponta 13 cm à frente) → 0,13·tg θ no ar (1,1 cm a 5°) → pé apoiado
     com os 2 raios no mesmo plano usa o plano sob o tornozelo;
  3. ponta entra na face do degrau: pé em balanço a 13 mm do chão só vê o degrau quando o raio da ponta passa a quina (piso suavizado
     18/s) → pé em balanço olha até onde vai pisar (quadril + 0,4 m) e sobe/desce a ≤ 1,5 m/s (rampa não levanta).
  Ordem: prova.sh (hoje) → se FALHOU, aplicar.sh → prova.sh de novo + `rodada10_andar/prova.sh` (plano tem de continuar PASSOU).
### (B) Corrida do morador com a pipa e demais clipes FBX→.anim — `rodada11_correr_pipa/`
- Fora do Unity: `verificar_fbx_avatar.py` → `verificar_fbx_avatar.txt` (pose padrão de cada FBX × T-pose do EsqueletoAvatar_Humanoide,
  avatar do jogador E dos moradores). TODOS os 20 FBX que viram .anim pelo avatar do próprio FBX (ImportarClipesGenies, PrepararAnimacoes
  Genies, perseg_anim_morador_importar, t17_andar_importar) foram exportados no meio da animação (só armature, sem bind pose): pernas/braços
  13–145° fora da T-pose real. morador_correr_pipa: coxas 27,6/33,5°, joelho esq. 119°. (O andar_jogador já foi regerado na rodada 9.)
  Indício no avatar do jogo já medido pela perseguição (12/11, `tools/perseguicao/unity_anim/unity_morador_medir.txt`): passo 2,42 m ×
  Blender 2,30, pé apoiado 18 cm fora do chão, deslize 10 cm → mesmo defeito. Obs.: o Unity ainda ajusta parte da T-pose do avatar do FBX
  (andar: 2 de 6 ossos batem com a medida do Unity) — o número exato do efeito sai no Unity (`aplicar.sh medir`).
- Gerador parametrizado `tools/ue/rs/t17_clipe_avatar_real.cs` (FBX, .anim, modo; avatar real = EsqueletoAvatar.prefab; FPS do clipe,
  velocidade natural tirada do Blender, laço só em ciclo, mãos × Blender ≤ 15 mm além dos portões da rodada 9). `aplicar.sh` [gerar|medir|
  desfazer] [nomes] (padrão: gerar morador_correr_pipa; `medir` diagnostica os 20 sem gravar .anim). `prova.sh` + `tools/ue/rs/
  t17_prova_correr.cs`: morador foge com a pipa pelo CorredorPipa do jogo num trecho reto de 14–18 m (PesNoChaoNpc ligado), pipa do jogo na
  mão pela conta do PorNaMaoClipe; deslize por apoio ≤ 1 cm, centros tornozelo×quadril = Blender (≤ 2 cm), pipa × corpo na malha ≥ 0 →
  `T17_CORRER=PASSOU|FALHOU` em `prova_correr_resumo.txt`.
- Atenção: os maoPipaCima/Costas do `perseguicao_pipa.json` foram achados (12/11) com o clipe defeituoso; depois de regerar, a prova mede a
  folga pipa × corpo com os valores do jogo — se der < 0, o giro da pipa tem de ser refeito (perseg_anim_morador_medir.cs).

## Rodada 12 (16/11) — causas das falhas da rodada 11 (fase P 01:34–01:40) e correções preparadas (NADA aplicado; nada em Assets/Unity; .cs compilados fora com o compilar.py: 0 erros)
### (A) Degraus — `rodada12_degraus/` (aplicar.sh [desfazer] + aplicar_pes.py + prova.sh; prova `tools/ue/rs/t17_prova_degraus12.cs`)
- ESCADA "não achado": as 47 de `Escadas.Todas` (Resources/escadas_novas.json) estão em x 0–80 / z −75…48, a ~695 m da calçada da prova
  (770, 82); o raio era 225 m. Agora procura TODAS, da mais perto à mais longe; se o chão do pé/topo não está carregado (cidade por partes),
  leva o jogador até a candidata (6), segura no lugar e espera até 12 s de relógio real; no fim devolve o jogador ao começo.
- RAMPA "não achado": pedia 6 m retos; as da cena têm 3,5 m (`Rampas_LajeNova`: Rampa_LN_Sul/Leste_Asfalto, 4°) e lances de 9 m
  (`Entrada_Rampa_L/O` da arena, 1:12). Agora ≥ 3 m (6/4,5/3), perto e, se não houver, nas rampas da cena pelo nome (mesmo esquema da escada).
- DEGRAU (degrau_desce FALHOU) — duas causas, nenhuma do código da rodada 11:
  1. MEDIDOR/LUGAR: a procura achou a borda de um CANTEIRO (`Canteiro_014 → Praca_piso`), não um meio-fio: a terra do canteiro não tem
     malha visível (até 381 vértices do pé "sem malha embaixo"), e a mureta VISÍVEL (camada só da câmera, que a procura não olhava) fica
     ~4 cm acima do piso e ~12 cm mais larga que o colisor → os 247 mm / 54 mm "dentro" são o pé atravessando a mureta do canteiro, e a
     cápsula subindo nela (pos y 0,36 → 0,42) deu o Δy 3,8 cm do quadril. Agora o perfil exige colisor = malha visível (±1 cm) nos 5,5 m,
     nada de canteiro/grama/terra/jardim/vaso/mureta, e prefere o meio-fio rua → calçada.
  2. PesNoChao (real): no patamar PLANO todo apoio do `andar_jogador` ficou com a sola 19–22 mm DENTRO do chão (med_degrau_desce/sobe:
     tornozelo no apoio = base + 0,058 m; parado, IK absoluto, = base + 0,085 m e sola +4,6 mm). O IK relativo (rodada 10) confia que o
     clipe já pisa no plano (no Blender 0,5–1 mm), mas no avatar do jogo o tornozelo do clipe no apoio fica ~2,7 cm abaixo do que a sola do
     calçado precisa. A prova do plano (rodada 10) não media a sola, por isso passou. Correção (`aplicar_pes.py`, 6 trechos, só no IK
     relativo): o PesNoChao aprende no plano a menor altura do tornozelo do clipe no apoio (pé apoiado ≥ 0,9, chão ±1,5 cm, sem salto da
     cápsula) e sobe o CORPO TODO (quadril + alvo dos pés) o que falta para a sola encostar como parado (tornozelo medido na malha + 4 mm):
     corr = clamp(tornozelo − mín., 0, 3,5 cm). Translação vertical → passada, joelhos, centros e deslize da prova 10 iguais. Testado numa
     cópia: aplica, detecta já-aplicado, compila 0 erros.
- Ordem: `bash rodada12_degraus/aplicar.sh` (trava, fora do Play) → Play da cidade → `bash rodada12_degraus/prova.sh` (degraus12 + a do
  plano da rodada 10) → linha `T17_R12_DEGRAUS=PASSOU|FALHOU`.
### (B) Gerador dos clipes — `rodada12_clipes/` (aplicar.sh [gerar|medir|desfazer] só para os 8; gerador `tools/ue/rs/t17_clipe_avatar_real12.cs`)
- QUADRIL 2300/1077/657 mm (morador_correr_pipa, andar, subir/descer_escada): o Blender ANDA (fbx2json: Hips Lcl Translation −2,30 m no
  morador, −1,08 m no andar, escada 0,54 m + 0,37 m de queda) e os clipes são laço com raiz assada na pose (m_LoopBlendPositionXZ/Y = 1,
  .anim lidos). O gerador comparava o quadril ABSOLUTO e montava o clipe novo com o quadril andando 2,3 m e voltando no último quadro
  (o morador iria pular 2,3 m para trás a cada ciclo — o portão segurou). Agora a deriva do ciclo sai linearmente das séries do Blender
  (clipe no lugar, como o antigo) e o portão ≤ 1 cm compara sem a deriva; o deslize também é medido sem a deriva.
- PERNAS/MÃOS 14–287 mm com SetHumanPose a 0,3 mm e o erro "SetHumanPose" crescendo 24→48→72→96 mm: em laço o último quadro do clipe é
  forçado = o primeiro (mus[N] = mus[0]) mas era comparado com o último quadro do Blender (costura do laço; 287 mm na captura CMU da
  escada) e a correção acumulava sem efeito. Agora os quadros 0…N−1 entram (o N é o 0 no jogo), a costura vai para o relatório e a
  correção de cada volta = (SetHumanPose − clipe tocado), sem acumular.
- TRAVESSIA_085/135 "eixos ≠" (92/122 mm): o FBX tem TRANSLAÇÃO animada no osso RightLeg (joelho sai do lugar: Lcl Translation Z
  −0,092…+0,055 / −0,120…+0,028 m); o humanoide não tem isso. Agora o alvo das pernas vira o PÉ do Blender (tornozelo, ponta, orientação)
  com o joelho livre (fora do portão, no relatório) e músculos das pernas em ±1.
- Ajuste com peso no contato (tornozelo/ponta 4×) e nos braços (9 músculos/braço). Portões: contato ≤ 10 mm; pernas ≤ max(10, alcance do
  humanoide + 3) mm e alcance ≤ 30 mm; mãos ≤ max(15, alcance + 3) mm; quadril ≤ 1 cm; laço: centros ≤ 1,5 cm, deslize ≤ max(1 cm,
  Blender + 3 mm). BIOMECÂNICA: porte C# das juntas do `tools/animacao/biomecanica.py` (quadril, joelho, tornozelo, ombro, cotovelo, punho;
  mesmos LIMITES) em todos os quadros do clipe tocado no avatar real — nenhuma junta fora (a não ser onde o Blender aprovado já está, +3°).
- Ordem: `bash rodada12_clipes/aplicar.sh` (trava, fora do Play; regera os 8; cada um só grava se passar) → Play da cidade →
  `bash rodada12_clipes/prova.sh`.
### (C) Provas no Play — `rodada12_clipes/prova.sh`
- `t17_prova_correr12.cs` (corrida com a pipa; base rodada 11): centros do Blender lidos do gerador da rodada 12; chão sob a ponta do pé
  agora ignora a pipa da prova (a rodada 11 deu "ponta 453 mm abaixo do chão" porque o raio pegava a pipa). Atenção mantida: se a folga
  pipa × corpo der < 0 com o clipe novo, os maoPipaCima/Costas (achados com o clipe defeituoso) têm de ser refeitos.
- `t17_prova_clipes12.cs` (NOVO): os regerados na rodada 11 no jogador — pular_correndo pelas teclas reais (D+Shift 1,3 s + Espaço),
  recolher, cadeira_sentar/sentado/levantar, reacao_cambalear/cair/levantar e pegar_chao pelo `Jogador.poseFixa` (como Golpes/EscadasMao)
  num chão plano de 14 m com malha visível = colisor: corpo inteiro (≤ 2500 vért.) e pés × malha visível do chão: nada dentro > 1 mm,
  apoio −1…8 mm, deslize ≤ 1 cm → `T17_CLIPES`. travessia_045/200 ficam fora (escalada: pés não pisam). Linha final `T17_R12_CLIPES`.
- Status: PREPARADO, aguardando a vez na fila (fase A: aplicar.sh dos dois; fase B: as duas prova.sh).

## Rodada 13 (16/11) — depois da fase Q (02:20–02:28). NADA aplicado; .cs compilados fora (0 erros)
- DEGRAUS "nada achado": o jogador começou em (770,98; 0,50; 38,63) e o degrau só olhava 400 pontos (~34 m) → 0 perfis; as 6 escadas
  visitadas foram recusadas por "sem chão 2 m antes" e "chão 3,00 × lance 3,16" (tolerância 12 cm); as rampas pelo nome não existem no
  Play (cidade por partes). `rodada13_degraus/prova.sh` + `t17_prova_degraus13.cs`: 3000 pontos com motivo de cada recusa; escada 1,0/0,8 m,
  20 cm, as 47 (sem esperar 12 s quando a área já carregou); rampa também pelas coordenadas do rampas_criar.cs. Nada a aplicar.
- CLIPES: indícios (não provado ainda): (1) os regerados têm o quadril 3,3–6,7 cm MAIS BAIXO que os antigos (= o do Blender; ex.
  cadeira_sentar 0,761 → 0,724 m, pegar_chao 0,599 → 0,532, reacao_cair 0,352 → 0,319, recolher 0,768 → 0,733) e o calçado do jogo tem
  a sola ~2,2–2,7 cm mais funda que a do Blender (mesmo achado do andar_jogador) → onde o PesNoChao não age (pegar_chao: bloqueado) a sola
  fica 12–22 mm dentro; (2) cadeira_*: o PesNoChao segura o TORNOZELO na altura de pé chapado (0,402 m, igual a parado) enquanto o pé do
  clipe está de ponta (calcanhar alto) → a ponta afunda 47–50 mm (IK supõe pé chapado — defeito do IK, (c)); (3) reacao_cair/levantar:
  corpo 171 mm dentro deitado. A prova `rodada13_clipes/prova.sh` (`t17_prova_clipes13.cs`) decide: cada clipe NOVO × NOVO sem IK × ANTES
  no mesmo lugar (fora do Hall/tapete) → `T17_COMPARA` e `T17_PIORES` (desfazer com `aplicar.sh desfazer <nome>`).
- CORRIDA: centros já batem (−0,015/−0,003 × −0,008); o deslize de 34–43 cm é o `correrPipaApoio` (0–0,2) do clipe antigo: o CorredorPipa
  mede a passada 2,62 m × 2,30 m do Blender. `aplicar.sh` regrava só essa janela (t17_correr_apoio13.cs, só grava se a passada nova ficar
  a ±10 cm de 3,018 m/s × 0,767 s). Folga pipa × corpo −6,6 mm continua: o giro da pipa (maoPipaCima/Costas) tem de ser medido de novo
  com o clipe novo (perseg_anim_morador_medir.cs) — pendente, não feito aqui.
- TRAVESSIAS 085/135 (Blender, arquivo da T32 escalar, ações travessia_085/135_TORNOZELO_APROVADA, armaduras trav_085/trav_135): o osso
  RightLeg tem chave de POSIÇÃO (location) nos quadros 25–53 (de 0–74, 30/s; +1 se a ação começa no 1): local Z −9,2…+5,5 cm (085) /
  −12,0…+2,8 cm (135) e Y até −2,4 cm (canela encurta). Mudar: apagar os F-curves location do RightLeg (pose.bones["RightLeg"].location
  = 0 em todos os quadros) e refazer a posição do pé direito nesses quadros SÓ com rotação (RightUpLeg/RightLeg/RightFoot — ex. IK no pé
  com o alvo no apoio atual, bake visual só rotação, tirar o IK), conferir biomecanica.py + colisão em todos os quadros, aprovar e exportar
  o FBX; depois `bash rodada12_clipes/aplicar.sh gerar travessia_085 travessia_135`.

## Rodada 14 (16/11) — depois da fase R (03:02). NADA aplicado; .cs compilados fora (0 erros; aplicar_r14.py testado numa cópia)
- −20 mm sistemático: no apoio o tornozelo fica em base + 0,058 m em TODA prova (r11, r13: degrau na Casa_G125, IK relativo), e a sola
  do calçado medida na malha fica 0,080 m abaixo do osso → sola −22 mm; no Blender o mesmo clipe pisa a 0,5–1 mm → o calçado do jogo é
  ~2,2 cm mais fundo que o do Blender (REAL, comum a clipes e pose calculada). A correção "aprender" da rodada 12 não agiu (tornozelo no
  apoio continuou 0,058). Dúvida de medidor ainda aberta: (a) havia 2 PesNoChao com raiz = jogador (motor escondido e Genies) e as provas
  pegavam o 1º — podiam medir o avatar errado; (b) o comentário do PesNoChaoNpc diz que as malhas Genies têm vértices abaixo da sola
  visível. A prova10 do plano NÃO mede sola (só centros e deslize) — por isso passa.
- `rodada14_sola/prova.sh` (t17_prova_sola14.cs, diagnóstico, rodar ANTES do aplicar e sem escada antes): avatar VISÍVEL escolhido pelo
  Animator com malha que a câmera vê; parado / andando com IK / andando SEM IK / parado; sola de cada malha (nome, ligada, visível,
  material) × malha visível e × colisor; PesNoChao por reflexão (peso, tornozelo, minRel, offQuadril, ativo); PoseAtiva; fotos na altura do
  pé → T17_SOLA=MEDIDOR|REAL_CLIPE|REAL_IK_DESLIGADO|OK e TORNOZELO_APOIO_CLIPE.
- `rodada14_sola/aplicar.sh` (só se REAL_CLIPE; usa o TORNOZELO_APOIO_CLIPE medido): UMA correção — PesNoChao.ExtraSola = sola do
  calçado do avatar (malha) − sola do Blender + 1 mm, usada no IK relativo (no lugar do "aprender") e somada ao quadril da pose calculada
  (PoseCalculadaGenies: escada, golpes). + PesNoChaoNpc: correndo (> 2,5 m/s) a menor folga dos últimos 0,45 s em vez de pôr o pé mais
  baixo no chão a cada quadro — o voo sumia e a ponta arrastava (med_correr: ponta presa a 0,1839 m andando 25 cm a 5 m/s = os 32–40 cm
  de "deslize"; o correrPipaApoio já estava certo: passada 2,30 m).
- `rodada14_sola/prova_depois.sh`: sola de novo + corrida + degraus14 (avatar visível; rampa pela malha da câmera) + plano → T17_R14.
- `rodada14_clipes/prova.sh` (t17_prova_clipes14.cs): a comparação só pede o círculo de 1,5 m (tenta o jogador, (4,00; 0,16; 74,50), a
  calçada da prova 8, a grade) e mede o avatar visível; usa a pasta t17_comparar que ficou (limpar depois com rodada13_clipes/aplicar.sh limpar).
- Pendente: pipa × corpo −1,2 mm (giro da pipa a medir de novo com o clipe novo); quadril Δy 4,7 cm na entrada da escada (andar → pose
  calculada) — a ver na prova_depois.

## Rodada 15 (16/11) — `rodada15/` (prova1.sh → aplicar.sh → prova2.sh). NADA aplicado; .cs compilados fora (0 erros); aplicar_r15.py testado em cópia
- Toda prova começa em `t17_ir_calcada15.cs`: jogador na calçada da prova 8 (816,93; 0,12; −12,89; dir 0,94/0/0,34), segura até o chão
  carregar (12 s); a busca de cada prova parte dali. A sola15 aceita malha visível × colisor até 3 cm (a calçada tem colisor próprio) e
  relata a diferença (a rodada 14 recusou até a calçada da corrida por esse 1 cm).
- IK em cadeira_*/reacao_*: medido NOVO × NOVO sem IK no mesmo lugar (rodada 14) — o IK piora todos (cadeira_sentar 79→0 mm, cambalear
  38→0, cadeira_sentado 79→24, cadeira_levantar 79→26, cair 173→148, levantar 173→149) → PesNoChao.Bloqueadas += os 6 (como pegar_chao).
  Sem IK ainda ficam dentro: cadeira_sentado/levantar 24–26 mm, reacao_cair/levantar ~148 mm (corpo deitado) → defeito do CLIPE (Blender).
- Veredito errado da rodada 14: pegar_chao e reacao_cair foram marcados "(b) pior" só por +0,5/+0,9 cm de deslize, mas o novo afunda
  MENOS (32 × 135 mm; 173 × 188 mm) → `aplicar.sh reaplicar` devolve os novos (de rodada13_clipes/antes/*_rodada11.anim).
- aplicar.sh: sempre IK bloqueado + corrida com voo (PesNoChaoNpc); ExtraSola (PesNoChao + PoseCalculadaGenies) só se o PLAY 1 der
  T17_SOLA=REAL_CLIPE, com o TORNOZELO_APOIO_CLIPE medido. prova2.sh: sola, corrida, clipes15 (como no jogo), degraus14, plano → T17_R15.

## Rodada 16 (16/11) — `rodada16/` (aplicar.sh preparar → prova.sh no Play único → aplicar.sh escolher). NADA aplicado; .cs compilados fora (0 erros)
- Clipes da rodada 15 medidos numa Jardineira_mureta (y 0,58) — a lista de proibidos não pegava "jardin"; números não confiáveis.
  `t17_prova_clipes16.cs`: lugar = a calçada conhecida (físico plano ±1 cm, visível ≤ 3 cm; jardineira/mureta/muro/banco/canteiro fora),
  cada clipe NOVO × ANTES como no jogo de hoje (IK bloqueado) → T17_ESCOLHA (o que afunda menos) e `aplicar.sh escolher` põe essa versão.
  Assim nenhum fica pior que o de antes da rodada 11.
- Corrida: `t17_prova_correr16.cs` tenta os 8 moradores mais perto (≤ 60 m) e usa o 1º cujo CorredorPipa mede a passada (> 0,8 m).
- Escada: `t17_prova_degraus16.cs` roda cada trecho de escada COM e SEM o t17 (PesNoChao.SolaBlender = 1 por reflexão → ExtraSola 0 =
  PoseCalculadaGenies como antes; no lance o PesNoChao já fica desligado pela pose) → T17_ESCADA_COMPARA (REGRESSÃO / IGUAL / MELHOROU),
  e o PERFIL do lance (topo visível de cada degrau × escadas_novas.json e onde começa o 2º degrau visível × json): se o lance do json
  estiver deslocado da escada que se vê, a pose põe a ponta dentro do espelho (real, mas do dado do lance).
- Observação: o Play 1 da rodada 15 mostrou SEM IK −0,9 mm e COM IK −20,6 mm → os −20 mm eram do IK relativo, não do clipe; a sola
  aplicada (0,0781 → ExtraSola ≈ 3 mm) resolveu (T17_SOLA=OK).
- Blender (medidas da rodada 14, chão bom, SEM IK = o clipe puro; deslize limite 1 cm, nada dentro > 1 mm):
  cadeira_sentar: 0 mm, pés apoiados escorregam 1,2–1,3 cm (0,37–0,77 s e 1,83–1,92 s) → prender os pés no chão nesses quadros.
  cadeira_sentado: 24 mm — ponta do pé direito apontada −37° entra no chão → girar o pé para cima/subir o pé até a ponta ficar em z ≥ 0.
  cadeira_levantar: 26 mm na fase de empurrar (~1,05–1,45 s) → subir os pés para z ≥ 0 nesses quadros; deslize 1,7–2,0 cm → prender.
  reacao_cambalear: 0 mm; pé direito escorrega 3,2 cm (0,37–0,97 s) → prender o pé ou fazer virar passo.
  reacao_cair / reacao_levantar: corpo deitado 148–149 mm dentro do chão (quadril a ~0,08–0,11 m) → no Blender rodar colisao.py corpo ×
  chão (z = 0) em todos os quadros deitados e subir/girar o tronco até nada passar de 0; levantar também escorrega 3,9 cm (0,52–1,98 s).
  pegar_chao: pés 11–22 mm dentro o clipe inteiro (o IK fica bloqueado nele) e escorregam 6,4 cm → subir os pés para z ≥ 0 e prender.

## Rodada 17 (16/11) — `rodada17/` (só prova.sh; nada a aplicar). .cs compilados fora (0 erros)
- Escadas do json × o que se vê (FORA do Unity, `escadas_malha.py` → `escadas_malha.txt`): as 47 têm malha de escada no lugar (caixas
  das malhas de Cenario/ReeloCity/Malhas/Vila_Mapa_EscadasLaje/Ferro/Blender.asset, pivô 0, Bairro_Vila em 0) → ÓRFÃS: 0. O 1765 cai
  em Vila_Mapa_EscadasFerro: piso.022/ferro.022. Os grupos antigos EscadasLaje/EscadaLaje_20NN e EscadasFerro/… da ReeloCity têm o
  visual DESLIGADO (só o colisão/c fica) — por isso nomes "Escada" perto do lance são só colisores; o visual é o Vila_Mapa_*. O
  "degraus sem malha visível 5 de 5" da prova é do MEDIDOR (raio no meio do degrau numa escada de ferro vazada e/ou camada fora da máscara
  da câmera) — a prova 17 diz o que o raio acha em todas as camadas. `escadas_orfas.py` (por nome/posição) fica como apoio.
- Degrau: perfil com colisor × malha visível ≤ 3 cm (7573 perfis recusados por 1 cm).
- Corrida: `t17_prova_correr17.cs` — sem morador pronto até 60 m, o jogador vai até o morador que pode correr mais perto, espera até 30 s
  o avatar montar, procura o trecho ali e dispara a fuga.

## Rodada 18 (16/11) — `rodada18/` (aplicar.sh → Play novo → prova.sh). NADA aplicado; .cs compilados fora (0 erros); aplicar_r18.py testado em cópia
- Deslize da corrida com a pipa (1,6–3,5 cm): med_correr da rodada 17 — no apoio a ponta fica no chão e anda 3,1 cm de LADO (≈0,5 cm
  para trás). O CorredorPipa punha o corpo do clipe exatamente no plano do motor, tirando o balanço lateral do quadril da corrida
  aprovada → o pé apoiado balançava. `aplicar_r18.py` (CorredorPipa.cs, 3 trechos, só com a pipa): soma o balanço do clipe em volta da
  média do ciclo (16 amostras no Montar), girado pela guinada; média 0 → o caminho é o mesmo.
- Pipa × corpo −124,7 mm: o giro de 30° do JSON foi achado em 12/11 com o clipe ANTIGO. `t17_pipa_giro18.cs` (fora do Play): mede a
  folga com o JSON de hoje e procura o menor giro a partir da pega do Blender com folga ≥ 5 mm em TODOS os quadros; grava só
  maoPipaCima/Costas (só se achar). Pipa do jogo ≈ 2× a do Blender (0,86×1,14 m × 0,52×0,62).
- Blender NaN na prova: o gerador gravou em rodada12_clipes/ — `t17_prova_correr18.cs` lê de lá.
- Degrau/escada: o "visível" da prova não aceitava colisor separado do visual (cidade por partes: "<nome>_colisor" com ColisorSetor e a
  mesma malha) → meio-fio (…_Calcada_colisor) e a escada de ferro (piso.022_colisor) nunca eram "visíveis". `t17_prova_degraus18.cs`
  aceita; 3 exemplos de perfil recusado no relatório.

## Rodada 17 (16/11) — 7 clipes corrigidos NO BLENDER (contato/deslize/penetração) — AGUARDA APROVAÇÃO DO EDUARDO. Nada em Assets/Unity.
- Arquivo: `Animacoes/Blender/clipes_chao_APROVAR_2026-11-16.blend` (base: genies_andar_2m6_APROVAR, esqueleto Genies + corpo Default +
  **tênis do jogo `Tenis_T2_M_unity`**). Ações `<clipe>_ANTES` = cópia exata dos FBX do jogo (0,001 mm, todos os ossos/quadros) e
  `<clipe>_CHAO1611` = corrigidas. Blender aberto (o MEU, porta MCP 9877 — o 9876 é o do Eduardo com bike_genies_montar_tenis_APROVAR, não mexido)
  tocando as 7 em laço com o nome no topo.
- Causa comum: os clipes foram feitos com o pé do Blender no chão; o tênis do jogo fica 21 mm mais fundo → em todo apoio a sola do jogo
  entrava 21–52 mm; além disso os pés apoiados deslizavam (cadeira 11 cm, levantar 28 cm, cair 6–7 cm, pegar 5 cm, cambalear 3 cm).
- Correção (`rodada17_blender/corrigir.py`, mínimo necessário): corpo todo sobe (em pé/agachado; juntas = aprovado), deitado o corpo
  encosta (+0,5…7,5 mm) e o calcanhar sobe pelo joelho; pé apoiado PRESO no ponto de contato (IK 2 ossos, joelho no plano aprovado, pé
  com a orientação aprovada); onde o aprovado escorregava muito vira PASSO (cadeira: E e D alternados; levantar: passo rasteiro 12 mm;
  cair: E q20–23); tornozelo travado no limite (pivô na borda da sola quando preso); mão do pegar desce/sobe por IK até +0,5 mm.
- Medido no Blender, TODOS os quadros (tênis do jogo/corpo/mão × z=0; deslize = soma do movimento do ponto de contato com sola ≤ 8 mm):
  | clipe | dentro ANTES → DEPOIS | deslize E/D ANTES → DEPOIS | sola no apoio DEPOIS |
  | cadeira_sentar | 21,0 → 0,1 mm | 140/140 → 3,8/2,4 mm | −0,1…7,8 mm |
  | cadeira_sentado | 0 → 0 (pés 175 mm no ar no Blender: nada a corrigir, ação igual) | 0 | — |
  | cadeira_levantar | 21,0 → 0,1 mm | 140/140 → 9,4/8,7 mm | −0,1…7,9 mm |
  | pegar_chao | tênis 52,0 / mão 50,2 → 0 | 146/130 → 3,1/5,1 mm | +0,5…4,1 mm |
  | reacao_cambalear | 35,0 → 0 | 72/74 → 0/0 | +0,5 mm |
  | reacao_cair | 36,3 (corpo 1,2) → 0 | 238/238 → 0/0 | +0,5 mm |
  | reacao_levantar | 32,9 (corpo 0,9) → 0 | 294/241 → 0/0 | +0,5…3,5 mm |
- Biomecânica (biomecanica.py, todos os quadros): nenhuma junta nova fora; as que já estavam fora no aprovado ficaram iguais (cadeira:
  punho +122, tornozelo −24/+49; pegar: tornozelo −45, joelho 141, coluna 74; cambalear/levantar: ombro −66/−76), exceto reacao_levantar
  quadril_flex +135 → +137 (q24–29, +2°). Colisão membro×corpo: pegar perna D 8,4 → 8,9 mm (q50, já existia); levantar pernas 1,4 → 1,7 mm.
  Emendas: cair[45]→levantar[0] 6,1 → 6,6 mm (já existia); sentar→sentado→levantar 0,0 mm.
- ATENÇÃO (não confere com o Unity): no Blender o corpo deitado entra só 1 mm (não 148) e o cadeira_sentado tem os pés 175 mm acima
  do chão (assento do clipe ≈ 0,61 m; no jogo quem põe a altura é o offset do assento/OcupanteCenario) → os 148 mm e os 24 mm do Unity
  não vêm do clipe; medir de novo no Play depois do aplicar (rodada16/prova.sh).
- FBX: `rodada17_blender/export/genies_*.fbx` (mesmas opções do original: 143 ossos, take 'Scene', 30/s, mesmos quadros; reimportado =
  ação a 0,003 mm). `rodada17_blender/aplicar.sh` (SÓ depois do aprovado; trava do Unity; padrão: os 6 que mudaram) copia para
  Assets/PipaVerse/Animacoes/Genies (original → antes/) e regera o .anim com o gerador da rodada 12 (saída nesta pasta); `aplicar.sh desfazer`.
- Folhas antes/depois: `rodada17_blender/fotos/folha_<clipe>.png` (câmera na altura do chão, linha vermelha = z 0).

## Rodada 19 (16/11) — `rodada19/` (aplicar.sh → Play novo → prova.sh). NADA aplicado; .cs compilados fora (0 erros); aplicar_r19.py testado em cópia
- Balanço do quadril (r18) PIOROU o deslize (4,3–8,6 cm): o bodyPosition do HumanPose não fica num referencial fixo do ciclo (o quadril
  foi escorregando 3→14 cm de lado do morador). `aplicar_r19.py` desfaz só ele (CorredorPipa.cs volta igual ao antes/ da r18; a pipa fica).
- Deslize: pé travado no apoio correndo (PesNoChaoNpc, > 2,5 m/s): ponta encostou (folga ≤ 1,5 cm) → a posição no plano fica e a perna
  volta a ela pelo IK de dois ossos (o pé guarda o giro); solta ao subir ou se passar de 10 cm.
- Degrau/rampa: andando passam; as falhas eram PARADO (idle_peso no fim: 40,6 / 22,8 mm) e o 1º quadro (8,7 mm). O idle usa o IK
  absoluto, que o t17 não mudou (as mudanças do t17 no PesNoChao só agem com o andar_jogador ou nos clipes bloqueados). A prova 19 roda
  degrau e rampa COM × SEM t17 e separa os quadros parados (com o chão onde parou: plano ou borda) do veredito.
- ESCADA (registro, sem corrigir; igual COM e SEM t17): a escada que se vê bate com o json (degraus +0 mm, quina −5 mm), então os
  170–220 mm vêm da POSE CALCULADA da escada: no lance curto 1765 (5 degraus) o ciclo de 2 degraus do Blender põe o pé de apoio ~1 espelho
  (≈17–19 cm de 18,75) abaixo do degrau que se vê ao descer, e o quadril salta 13–21 cm/quadro na saída do lance — fase/origem do ciclo
  desalinhada do lance curto, não sola nem IK.

## Rodada 20 (16/11) — `rodada20/` (aplicar.sh → Play novo → prova.sh). NADA aplicado; .cs compilados fora (0 erros); aplicar_r20.py testado em cópia
- Corrida: o apoio de 11,4 cm (pé E, 1,95–2,00 s) — a ponta travou em 1,9167 s já com folga ≤ 1,5 cm mas ainda andando (−5,9 cm no
  quadro); o clipe seguiu 10 cm além, a trava soltou pelo limite de 10 cm e o pé pulou 10,9 cm. Agora (PesNoChaoNpc) só trava com a
  ponta do clipe quase parada no mundo (< 1,2 m/s).
- Degrau (andar_jogador): no balanço também um raio a 22 cm (ponta do tênis); chão sob a ponta acima do piso → sobe na hora; senão
  4 m/s (descer 1,5 m/s). Entrada parado→andando: nos primeiros 0,35 s do IK relativo o pé apoiado não fica abaixo do piso absoluto.

## Rodada 21 (16/11) — `rodada21/` (PLAY 1 prova.sh → aplicar.sh → PLAY 2 prova.sh). NADA aplicado; .cs compilados fora (0 erros); aplicar_r21.py testado em cópia
- Pipa × corpo +6,6 (r19) → −63,3 mm (r20), mesmo morador (Pedrinho) e mesmo JSON: a prova media a pipa só 1 quadro em cada 4 — os
  quadros caíam em fases diferentes do ciclo (a medida de 12/11 e a do editor da r18 usam o Genies_Jogador, não o corpo do morador). O IK
  das pernas não mexe na mão. `t17_prova_correr21.cs`: mede TODO quadro, em 3 moradores, diz a parte do corpo (osso mais perto) e procura
  no Play o menor giro a partir do JSON de hoje com folga ≥ 5 mm em todos os quadros dos 3 → pipa_giro_play.json → aplicar.sh grava.
- Degrau (quadro a quadro, med_degrau_sobe r20): os 18,8 mm são o pé E POUSANDO no alto 20 cm depois da quina (base 0,132→0,169), 18,8 →
  1,6 mm em 5 quadros: o piso do pé que pousa vinha do balanço e subia a 18/s → no IK relativo o pé apoiado sobe na hora. 1º quadro: o pé
  que sai do chão (apoio < 0,5) ficava fora da regra da r20 → os 2 pés. A prova 21 diz em qual malha cada vértice entrou (degrau_desce 43 mm).

## Rodada 22 (16/11) — `rodada22/` (aplicar.sh → Play novo → prova.sh). NADA aplicado; .cs compilados fora (0 erros); aplicar_r22.py testado em cópia
- Pipa: os −119,6 mm são SÓ o quadro 1 (a prova cria a pipa na mão com o morador ainda na pose anterior — a prova pula a fase "pegando").
  Fora ele, os outros 200 quadros davam −3,0/−3,1 mm em quase todo quadro = a vareta dentro dos dedos que a seguram (a prova só tirava 10 cm
  em volta do osso da mão). `t17_prova_correr22.cs`: 3 primeiros quadros e a pega (≤ 6 cm da ponta presa) à parte; 3 moradores (vai até eles).
- Degrau: a rodada 21 ("pé apoiado sobe na hora") piorou 18,8 → 36,8 mm → desfeita. Quadro a quadro (r21): o pé E que pousa no alto desce
  3,8 cm abaixo da altura de apoio exatamente nos 6 quadros em que a cápsula sobe o meio-fio (base 0,04 → 0,17) e volta a ~0,8 cm/quadro
  (ritmo do offQuadril). Suspeita: a compensação do salto da cápsula (r11). Chave T17CompensaSalto (padrão = hoje) e prova COM × SEM no
  mesmo Play + o IK por quadro. degrau_desce 43,2 mm: o vértice (pé D no ar, y 0,35) entra em "Preenchimento_frestas" — malha de
  preenchimento de fresta 4 cm acima do pé no começo do trecho (medidor/cenário, não a sola).
- LIMITE técnico se não fechar: a cápsula (CharacterController, stepOffset) sobe o meio-fio em ~6 quadros e o corpo visível é filho dela;
  o IK relativo precisa da base para saber o chão — o pé que pousa no alto durante a subida da cápsula fica entre as duas alturas. A
  correção de verdade é suavizar a base visual (o corpo deixa de ser filho direto da cápsula no degrau) — mexe no Jogador/AvatarJogador.
