# t14 — formas pretas em "V" na calçada do campo (12/11/2026)

Pedido do Eduardo: "Isso ai nem devia existir." (imagem `tools/agentes_12-11/imagens/t14_sombra_V.png`, fim de tarde, calçada
rosada do campo, ao lado de um poste de globo branco).

## Status: BLOQUEADO — a entrada na cidade em Play trava o editor (2 vezes seguidas)

Não apaguei nada: ainda não foi possível ver a origem no Play.

### O que travou
O travamento vem do roteiro padrão de teste das regras: `sem_gravar` → `play_on` → `fundo_on` → `db_entrar_cidade.cs`
(Continuar → `TelaAbertura.Carregar` → `CargaCidade.Carga`). Meus scripts não chegaram a rodar. O mesmo padrão nas 2 vezes:
- Última linha do Editor.log: `[Carga] ReeloCity nas cenas do build (2 catálogos Addressables)` (CargaCidade.cs:74 ←
  CargaCidade.cs:99 ← TelaAbertura.cs:271). Depois só aparecem os "Main thread operation timed out" do pipeline.
- O editor fica "Não respondendo" (IsHungAppWindow=True), sem janela modal, com CPU perto de 0 (0,15–0,19 s de CPU a cada 5 s).
  Isso é uma espera travada, não uma carga lenta. Nas cargas anteriores do mesmo log, a cidade passou dessa linha em cerca de 1 min.
- 1ª vez: PID 25900, das 11:13 às 11:40 (fechado e reaberto por outra sessão). 2ª vez: PID 34776, Play às 12:01, cidade pedida
  às 12:02, ainda travado às 12:07 (5,8 GB).
- Nas duas vezes havia uma build rodando em outro Unity (PID 28548, PipaVerse-Web WindowsSoBuild), com cerca de 5–6 GB de RAM livre.
  Isso pode ter relação, mas não está provado.
- **O editor PID 34776 está travado em Play neste momento.** Precisa ser reiniciado. Soltei a `.trava_unity` às 12:07:54, como o
  coordenador mandou.
- Save do Eduardo conferido com `cmp`: intacto (cópia em `antes/`). Os ProjectSettings modificados no git são de antes
  (09:33/00:27) e não foram mexidos por mim.

### Procurei sem Unity (leitura do disco, leve)
- `scripts/cena_idx.py` + `perto.py` + `filhos.py` leem `ReeloCity.unity` em texto. O campo é `ReeloCityBairros/Bairro_Parque`
  (`Gramado_campo`, `Contorno_campo` = calçada rosada, 21 `Poste_contorno_*` de globo, por exemplo o _05 em (830.7, 0, 448.5)).
  Não há objeto estranho com pivô a até 4 m dos postes. Só cerca, palmeira e o próprio poste. Mas as peças vindas de .glb têm o
  pivô longe da malha, então a busca por pivô não é conclusiva.
- Pássaros/borboletas (FaunaCidade/NVBoids): `Bird Pref B.prefab` e `Butterfly.prefab` têm `m_CastShadows: 0`, então NÃO são eles.
- Suspeita principal, ainda não medida: sombra de pipa de NPC no ar. Com o sol baixo, a vela curvada vista de lado faz uma
  sombra em "V". São 2 V lado a lado, como 2 pipas próximas.

### Pronto para quando o editor voltar (uma sessão de Play ≤ 10 min)
`tools/ue/rs/t14_sonda.cs` (leve, só bounds, sem câmera/RenderTexture):
- `sed "s#@ARG@#sonda 17.5#"`: põe a hora 17,5 e, numa grade de 0,5 m num raio de 5 m em volta dos 21 `Poste_contorno`, lança
  um raio de cada ponto do chão na direção do sol e lista os renderers com sombra ligada que ele cruza. O resultado é gravado em
  `t14_sombra_V/sonda.txt`.
- `ir N dx dz`: põe o jogador a 4 m do poste N, olhando para ele, para os prints ANTES/DEPOIS (`cap_tela.cs`).
- `lista NOME`: renderers ativos com NOME, com caminho, bounds e modo de sombra.

O próximo passo é: achar a origem → apagar (objeto da cena: `t14_*.cs` com SaveScene; se nascer em runtime, a edição mínima no
.cs que o cria) → repetir a sonda até não sobrar nenhum → print DEPOIS no mesmo poste e hora.

## Atualização 14:55
- 12:02–12:40: a cidade CARREGOU no Play do PID 34776 (~38 min, disco D: disputado com a build do PipaVerse-Web). O coordenador
  confirmou que era carga lenta, não travamento. A trava passou por t09/t22/t28/t18/t35/t06/t20 antes de chegar a mim.
- 14:40:51 peguei a trava (1º da fila_trava.txt) → Play 14:42:45 → cidade pedida 14:42:52 → "carregando" até 14:48:42 →
  **14:51:12 o editor CAIU**: "Vulkan - Out of memory! (allocating memory for buffer)" / "Crash!!!"
  (`%LOCALAPPDATA%/Temp/Unity/Editor/Crashes/Crash_2026-11-12_175027113`). Não fechei nem matei o Unity. Trava solta às 14:53:51.
- SAVE: `jogador.json` foi regravado às 14:39:53, ANTES da minha trava (missão 1.2→1.1, passo 8, coins 2000→2020, posição).
  Não foi meu teste. NÃO sobrescrevi com a minha cópia das 11:05 (`antes/`), para não desfazer o que outro fez. O coordenador decide.
- Continua BLOQUEADO: falta 1 Play com a cidade carregada para rodar `t14_sonda.cs`, apagar a origem e tirar os prints.

## Método novo (15:55)
- Nada para aplicar antes de medir. Saí da fila e o coordenador foi avisado. Prova pronta: `tools/ue/rs/t14_prova.cs` (substitui o
  t14_sonda.cs). Comandos: `sonda 17.5` | `ir N dx dz` | `foto nome` | `hora H` | `lista NOME`. Os prints vão para `t14_sombra_V/fotos/`.
- Save: não devolvo nada. O válido é o do Eduardo (md5 5e2f…, Backups/save_eduardo_2026-11-12); minha cópia das 11:05 em antes/ é de teste.
- Fase B: rodar a sonda → origem → apagar (cena: t14_*.cs + SaveScene na fila; runtime: edição mínima do .cs) → foto depois.

## Fase B (22:00) — veredito: PROVA INVÁLIDA (objeto NÃO identificado — não apaguei nada no escuro)
- A sonda das 21:44 (`sonda.txt`) rodou com o sol NOVO do t32 (fixo a 50°, dir (−0,21; −0,77; −0,61)), não com o sol de fim de
  tarde da foto do Eduardo: no ciclo antigo, às 17h30 o sol estava a 8,1° (giro 288°) — a sombra cai em outro lugar, 7× mais longa.
  Não houve foto. A lista só tem árvore, palmeira, cerca, barraca, fio, poste e portão (as próprias peças do campo).
- Olhando a foto do Eduardo em zoom: os 2 "V" ficam em cima da sombra fina do próprio poste (a linha cinza que sai da base) e são
  bem mais escuros que ela; a luz vem da frente, por cima do campo (o céu claro no alto). Quem faz o V está entre o poste e o sol.
- Descartados (procurei no código, prefabs e na cena em disco): pássaros do FaunaCidade (sombra desligada nos prefabs Bird B/W e
  Butterfly; os bandos voam a ≥ ~21 m — `Passaros_bairro_4` fica em (736; 30,6; 439), em cima do campo, mas não faz sombra nem desce);
  pegadas (`PegadasMaterial` sem material = não cria decalque); multidão VAT (`MultidaoCidade.Ativo = false`); pipas no céu
  (sombra só no LOD0, > 25 % da tela) e linhas (LineRenderer com sombra Off em Pipa.cs/CarretelNaMao.cs/ReuPipa.cs).
- Rodada2 (nada aplicado; só preparado):
  - `tools/ue/rs/t14_prova2.cs`: sonda com o sol ANTIGO das 17h00 e 17h30 e com o atual, raio 6 m dos 21 postes, sem limite de
    tamanho, lista OUTROS separada das famílias; lista ShadowsOnly, camada fora da câmera e dinâmicos perto dos postes; fotos no
    enquadramento do Eduardo (sol antigo × atual) em até 6 postes; aborta com diálogo aberto; termina com o jogador na calçada.
  - `tools/ue/rs/t14_apagar.cs`: apaga SÓ os caminhos passados em ARG (vindos da lista da prova2), aborta sem apagar nada se um
    caminho não existir exatamente 1 vez ou for peça de dentro de prefab, registra o que apagou em `rodada2/apagados.txt`, SaveScene e conta `!u!115`.
  - `rodada2/prova.sh` e `rodada2/ORDEM.txt` (passos e o que fazer se o culpado nascer em tempo de jogo).
- Observação: com o sol fixo a 50° do t32 a sombra fica curta; se nenhuma foto com o sol antigo repetir o V, o V pode ter deixado de
  existir junto com o sol baixo — mesmo assim precisa da foto `_sol_atual` no mesmo poste para fechar.

## Fase C (00:00) — veredito: PROVA INVÁLIDA (lugar errado) → prova3 pronta no Campão certo; nada a apagar ainda
- A prova2 rodou (o pipeline deu timeout de 120 s na sonda, mas ela terminou: `prova2.txt` 00:20, FIM). Só que foi no lugar ERRADO:
  os `Poste_contorno_*` do Bairro_Parque são lanternas (fotos `t14_v2_P03/P05_*`). O poste de GLOBO da foto do Eduardo é o
  `LIB_Poste_globo` (`tools/praca_vento/gerar_praca.py:227`: base cônica 0,5 m, haste, globo de 0,27 m), instanciado como
  `ReeloCityBairros/Bairro_Praca/Poste_praca_001..036` em volta de `Campao_grama_terra` (771; 0; 40) — o Campão da Praça do Vento
  (achado no índice da cena em disco, `scripts/perto.py`). O primeiro avaliador também tinha olhado o Bairro_Parque.
- O que vale da prova2: nas fotos com o jogador no lugar (P03, P05), nem com o sol antigo (8,1°) nem com o atual há V. As de P07–P13
  saíram com o jogador em (81;−85), (63;−99), (−67;222) — fora do lugar (o setor não tinha carregado: teleporte caiu), inválidas.
  Sondas no Bairro_Parque: só prédios do Bairro_Parque, escadas de mão, placas, cães/gato — nada em V. Nenhum ShadowsOnly nem camada escondida.
- Em volta dos Poste_praca (4 m, cena em disco): só bancos, lixeiras, canteiros, 2 árvores, 1 palmeira e 1 poste de rua.
- Prova3: `tools/ue/rs/t14_prova3.cs` = prova2 nos Poste_praca, campo `Campao_grama_terra`, sonda mais leve (grade 1 m, só até 450 m do
  Campão), teleporte em 2 tempos e cada foto marcada LUGAR_OK/FORA_DO_LUGAR. `rodada3/prova.sh` (teleporta para o meio do Campão antes),
  `rodada3/ORDEM.txt`. `t14_apagar.cs` continua pronto para os caminhos que a prova3 apontar; sem caminho provado não há aplicar.sh.

## Fase D (01:45) — veredito: PROVA NÃO RODOU (inválida) → rodada4 só corrige o prova.sh; nada a apagar
- `faseD/t14_sombra_V.txt`: db_modo_livre ok, fechar_dialogo "aberto=False", mas o teleporte não aconteceu — erro meu no
  `rodada3/prova.sh`: `bash tel.sh pos "771;0.3;40"` passa só "pos" ao tel.sh (ele lê $1), que então só devolveu o estado:
  `dialogo=True pos=(4.00, 0.16, 56.50)` (perto do Digo, o diálogo reabriu). A `t14_prova3.cs` abortou como devia ("DIÁLOGO ATIVO").
  Não há prova3.txt nem fotos t14_v3_*.
- Rodada4: `rodada4/prova.sh` com `bash tel.sh "pos 771;0.3;40"` (um argumento), espera 12 s, fechar_dialogo DEPOIS do teleporte,
  confere o estado (aborta se dialogo=True) e roda a mesma `t14_prova3.cs`. `rodada4/ORDEM.txt`. Sem culpado provado → sem aplicar.sh
  (o `t14_apagar.cs` segue pronto para os caminhos que a prova apontar).

## Fase E (08:37) — veredito: FALHOU (prova inconclusiva) — culpado NÃO provado, nada a apagar; rodada5 pronta
- A prova rodou no lugar certo: 6 Poste_praca, todos LUGAR_OK, sol antigo de 17h30 (8,1°) e sol atual (50°). Fotos:
  `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/fotos/t14_v3_P03/P05/P08/P11/P14/P17_sol_{antigo,atual}.png`.
- **Mas o cartão "Clique para jogar" está no CENTRO das 12 fotos, bem em cima da base do poste.** É ali que fica o V da foto do Eduardo.
  - Na parte descoberta (calçada entre o poste e o jogador, gramado) não há nenhum V, nem com o sol antigo nem com o atual.
  - As fotos não estão pretas nem sem textura, apesar da memória baixa.
  - Mesmo assim, sem a base do poste no quadro a prova não fecha.
- Sonda (`faseE/t14_sombra_V_rodada4.txt`): **0 ShadowsOnly**, 0 em camada fora da câmera.
  - Os únicos "OUTROS" dinâmicos e altos são as **pipas no ar**: raiz `Pipa` (Pipa.cs:137), `Corpo/Modelo/LOD0/{Linha, Varetas, VelaRef, Ossos/Cauda}`,
    todos com sombra On, a 22–60 m de altura, cruzando o raio do sol em 92–168 m (sol antigo) e 22–69 m (sol atual).
  - O `Linha` do LOD0 é o cabresto, que tem forma de V (VitrinePrevia.cs:547, "o triângulo do cabresto").
  - É o suspeito mais forte, mas a contagem é por caixa (bounds) e não está provado.
- **Comando t14_apagar: NÃO há.** Não existe culpado provado.
  - Se for a pipa, apagar não serve: ela nasce em tempo de jogo, então a correção seria a sombra das peças da pipa, no código da pipa.
- **rodada5:** `rodada5/t14_prova5.cs` + `prova.sh` + `ORDEM.txt`:
  - mesma prova, com o cartão escondido a cada quadro;
  - um bloco novo que projeta a sombra de cada peça de pipa no chão e diz a que poste ela cai perto (CANDIDATO ≤ 15 m);
  - uma foto `t14_v5_PIPA_sol_*` mirando essa sombra.

## Fase F (12:27) — veredito: **FALHOU (ainda inconclusivo) — sem V em nenhuma das 12 fotos, mas o suspeito "sombra da pipa com o sol atual" não foi fotografado; rodada6 pronta**
- Prova5 rodou (`faseF/t14_sombra_V_rodada5.txt`, `prova5.txt`, FIM 12:35): 6 Poste_praca (003/005/008/011/014/017), todos LUGAR_OK, cartão escondido,
  base do poste no quadro, sol antigo 17h30 (8,1°/288°) e atual (50°/199°). **Nenhum V** — contato das 12 fotos olhado:
  `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/fotos/t14_v5_P03…P17_sol_{antigo,atual}.png`. Só as sombras normais do poste, bancos e lixeira.
- Sonda: 0 ShadowsOnly fora o próprio jogador, 0 em camada fora da câmera; "OUTROS" = Hall da Fama, quadra, canteiros, casas da Vila, ramais — nada em V.
- Falha da prova: a foto `t14_v5_PIPA` NÃO saiu. Causa: `rodada5/t14_prova5.cs` (SombraPipas) só guardava o melhor candidato com o sol ANTIGO, e com ele a
  pipa mais perto caiu a 57 m de um poste. Com o sol ATUAL — o do jogo hoje — a mesma prova listou CANDIDATOS de pipa a 4,8–12 m dos
  Poste_praca_017/018/026/028/029 (`Pipa/Corpo/Modelo/LOD0/Varetas`, `Linha` = cabresto em V, `VelaRef`), e esses postes não foram fotografados.
- Descartado nesta avaliação: borboletas da FaunaCidade (`Borboletas_3` em (779; 1,28; −28) e `_5` em (736; 1,28; −37), perto do Campão) —
  malha `#NVJOB Boids/Simple Boids/Mesh/Butterfly.fbx` com 220 cm × escala 0,035–0,045 = ~9 cm de asa, laranja (monarca), sem sombra: não faz o V de ~0,5 m da foto.
- **rodada6** (`rodada6/t14_prova6.cs` + `prova.sh` + `ORDEM.txt`): candidato e 2 fotos `t14_v6_PIPA1/2_sol_*` com o sol ATUAL (refaz a projeção na hora da foto,
  porque a pipa anda) + os mesmos 6 postes. Compila fora do Unity (Roslyn + Assembly-CSharp, `nevoa_altura/compilar.py`): **0 erros**; o prova.sh compila antes de chamar o Unity.
  Sem culpado provado continua sem `t14_apagar`.

## Fase G (13:10) — veredito: PROVADO NO PLAY — a sombra da pipa NÃO é o V; nenhum V em 16 fotos; nada a apagar, sem rodada7 — avaliado 13/11 13:40
Saída: `faseG/t14_sombra_V_rodada6.txt`, `prova6.txt` (FIM 13:17). Câmera em terceira pessoa (terceira_pessoa.cs antes), 8 lugares LUGAR_OK.
- PIPA: com o sol ATUAL das 17h30 (50,0° / 199,4°) a projeção da sombra das pipas no ar foi refeita na hora de cada foto. A mais perto de um
  poste caiu em (739,3; 0,1; −20,2) e (740,8; 0,1; −21,9), a 3,7 e 3,5 m do Poste_praca_018. Fotos:
  `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/fotos/t14_v6_PIPA1_sol_atual.png`, `t14_v6_PIPA2_sol_atual.png` (+ `_sol_antigo`).
  Olhei com zoom: só a sombra do poste, das moitas e da árvore, que é mole e larga. **Nenhum V.** As pipas estão a 30–64 m de altura, e as
  peças finas (Varetas/Linha ≈ 1 cm) ficam abaixo de 1 texel do mapa de sombra, então não chegam ao chão como forma.
- 6 postes (P03/05/08/11/14/17), sol antigo (8,1°) e atual (50°), 12 fotos `t14_v6_P*_sol_*.png`: sem V. Só sombras normais. Na P11 aparece
  uma linha fina de sombra de linha de pipa cruzando a calçada, que é normal.
- Conclusão: o critério da rodada6 era "V na foto da PIPA → código da pipa; sem V → PROVADO". Deu **sem V** → nada a desligar, nada a
  apagar, **sem rodada7**.
- Ressalva honesta: o V da foto do Eduardo (`imagens/t14_sombra_V.png`) **não foi reproduzido em 6 rodadas**. Ele tinha duas formas pretas
  nítidas em cima de uma linha fina de sombra, com sol baixo e um empinador ao lado. Por isso só ficou provado que **hoje** ele não aparece
  (sol do t32, pipas no alto). A hipótese que sobra, sem prova, é uma pipa **baixa** (subindo, sendo recolhida ou caindo cortada) com o sol
  rasante do fim de tarde. Se o Eduardo vir de novo: print com a hora do jogo.
