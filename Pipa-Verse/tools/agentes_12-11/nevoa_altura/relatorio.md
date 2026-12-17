# nevoa_altura — névoa/corte que não sobe com a altura no perfil Baixa (13/11/2026)

**Pedido do Eduardo (13/11):** "pode fazer esse negocio da nevoa sim" — no perfil gráfico Baixa/mínimo, de qualquer telhado acima de
~60 m o jogador não vê a cidade, só névoa (achado pelo avaliador do t27, `t27_noite/relatorio.md`, Fase E).

## Causa (procurado em todo `Assets/PipaVerse/Scripts` por `farClipPlane`, `fogStartDistance`, `fogEndDistance`, `RenderSettings.fog`)
- `Scripts/Mundo/Horizonte.cs:38-39`: Baixa `CORTE[0] = 115 m`, `MULT_ALTURA[0] = 1,0` → o `VisaoPorAltura` (`GTA4/Camera/VisaoPorAltura.cs:45-47`)
  põe `farClip = Corte × FatorCorte = 115 m` em qualquer altura; a névoa (`ClimaHorario.cs:336` e `VisaoPorAltura.cs:52`, via
  `Horizonte.LimitarFim`) acaba em 115 × 0,94 = 108 m. Da câmera a 109,9 m (telhado do T3_Recepcao + 9,6 m) todo o chão está a > 110 m.
- Achado a mais (sem isso a correção só mostraria chão vazio): `Scripts/Mundo/StreamingSetores.cs:409` — na Baixa não há anel longe e o
  anel médio só carrega células a < 110 m da câmera em 3D. De 110 m de altura só entram as células a ≤ 63 m na horizontal (topo de 20 m).
  O Play do editor também usa esse streaming (`CargaCidade.cs:55`, `PipaVerse.Cidade.UsarSetores` padrão true).
- Outros que mexem no corte/névoa, conferidos e sem briga: `CameraInterior.cs:108-127` (põe o corte dele dentro de interior e devolve
  o do VisaoPorAltura), `VisualSubmerso.cs` (troca a névoa embaixo d'água e devolve), `UI/FotoAerea.cs` (câmera própria do mapa),
  `JanelasNoite.cs:240` (só lê o fim da névoa), câmeras de prévia (CriacaoGenies/CriacaoPersonagem/VitrinePrevia/OficinaUI/JogoVida).

## O que fiz (proposta; nada gravado em Assets — o coordenador aplica)
- `Horizonte.NaAltura(d, yCamera)`: **só na Baixa/mínimo** (N == 0) e só com a câmera acima de `ALTURA_LIVRE = 25 m` da rua (Y_RUA = 0,
  o mesmo `yReferencia` do VisaoPorAltura):
  `d(h) = d + √(d² + h²) − √(d² + 25²)`, teto `d × 1,5`. Mantém o alcance HORIZONTAL que se tem na rua; contínuo em 25 m (sem salto).
- `Horizonte.Corte` passa a ser `NaAltura(CORTE[N], y da Camera.main)` → o corte da câmera (VisaoPorAltura) e o fim da névoa
  (LimitarFim, ClimaHorario/VisaoPorAltura) sobem juntos. `CorteRua` = o valor antigo. `AlturaLigada` = chave A/B (padrão true).
- `StreamingSetores.cs:409`: `medio = Horizonte.NaAltura(Medio, pc.y)` (uma linha) — o anel médio sobe junto com o corte.
- Média/Alta: nada muda (NaAltura devolve o mesmo; elas já sobem por MULT_ALTURA 1,5/1,6).

### Por que o teto é 1,5 (Celeron / 4 GB / 512 MB)
- 1,5 é o mesmo multiplicador que a Média já usa; cobre a câmera até ~130 m (torre mais alta 100,2 m + 9,6 m de câmera = 109,9 m).
- A conta foi feita para o alcance horizontal não passar o da rua: na rua o médio vai a 110 m; do telhado ele chega a 123 m na horizontal
  (topo de prédio de 20 m) e a névoa a 98 m no chão. As células carregadas ficam no mesmo número das da rua (área ≤ (123/110)² = 1,25×
  no pior caso, com a câmera virada para baixo) — no anel médio, que já é o LOD mais simples do modelo. Não abre o anel longe (Baixa não tem).
- O corte maior não desenha nada que não esteja carregado: além do médio só existe o núcleo (chão/ruas/colisores).
- Até 25 m (todo o chão da cidade: patamares 0–13 m, laje 15, circuito de telhados 18 + câmera) o resultado é bit a bit o de antes.

### Medição (conta, por altura da câmera acima da rua)
| câmera | ANTES corte / névoa / alcance horiz. da névoa no chão / médio horiz. (topo 20 m) | DEPOIS corte / névoa / horiz. névoa / médio horiz. |
|---|---|---|
| 2,6 m (rua) | 115 / 108,1 / 108 / 109 | **115 / 108,1 / 108 / 109 (igual)** |
| 25 m | 115 / 108,1 / 105 / 110 | 115 / 108,1 / 105 / 110 (igual) |
| 60 m | 115 / 108,1 / 90 / 103 | 127,0 / 119,4 / 103 / 116 |
| 80 m | 115 / 108,1 / 73 / 92 | 137,4 / 129,2 / 101 / 119 |
| 109,9 m (T3_Recepcao) | 115 / 108,1 / **0 (só névoa)** / 63 | 156,4 / 147,0 / 98 / 123 |
| 130 m | 115 / 108,1 / 0 / 0 | 170,9 / 160,6 / 94 / 123 |
| 150 m | 115 / 108,1 / 0 / 0 | 172,5 (teto) / 162,1 / 62 / 102 |

Compilação fora do Unity (Roslyn + Assembly-CSharp atual, `compilar.py`): Horizonte.cs + StreamingSetores.cs + `ue/rs/nevoa_prova.cs`
juntos: **0 erros**. `patch.py` testado numa cópia: resultado idêntico à proposta, e recusa quando já aplicado.

## Arquivos (todos em `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\nevoa_altura\`)
- `antes\Horizonte.cs`, `antes\StreamingSetores.cs` (cópias de 13/11, base da proposta; md5 5bf008f6… / 3a55a4ed…)
- `Horizonte.cs`, `StreamingSetores.cs` (propostas), `patch.py` (aplica só os trechos mudados, no arquivo atual do disco)
- `aplicar.sh` (so_play play=False/compilando=False, travas dos 2 .cs, cópia `antes\*_no_aplicar.cs`, patch, Refresh, espera
  compilando=False, `error CS` no Editor.log; desfaz sozinho se o erro for destes arquivos)
- `prova.sh` + `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\nevoa_prova.cs` (Play já aberto: força Baixa nos estáticos — sem tocar no asset URP —,
  esconde o cartão, 12h, A/B pela chave AlturaLigada na rua e no telhado do T3_Recepcao (borda 423,66; 100,22; 464,40 da prova4 do t27);
  mede farClip, névoa, médio, estado do streaming, triângulos/batches, raio +8° "VISTA OK"/"SÓ NÉVOA", fotos `fotos\nevoa_*.png`;
  devolve nível/hora/câmera/cartão e deixa o jogador na rua (431,10; 0,20; 464,40), chão seco) → `prova_resumo.txt`
- `ORDEM.txt`, `compilar.py`

## Status
AGUARDA O COORDENADOR: FASE A (`aplicar.sh`) e FASE B (`prova.sh`) ainda não rodados — não usei Unity/rs.sh/Play, como pedido.
Fotos ANTES/DEPOIS e medição no Play saem da prova (`fotos\nevoa_topo_antes.png` × `nevoa_topo_depois.png`, `nevoa_rua_antes/depois.png`).

## Fase F (12:27) — veredito: FALHOU (aplicado 12:26, prova 12:39 "TELHADO DEPOIS: SEM CIDADE") → correção definitiva em rodada6/
Prova (`prova_resumo.txt`, `faseF/nevoa_altura_..txt`, fotos `fotos/nevoa_*.png`). A rodada 1 está em Assets e funciona como foi escrita
(rua: farClip 115 / névoa 43–108 antes e depois, IGUAL; telhado: farClip 115 → 150,7, névoa 108 → 56,7–141,7, médio 110 → 146,9), mas a foto do
telhado não mostrou cidade por DUAS causas:
1. **Câmera em primeira pessoa** no Play inteiro da Fase F: `distCamJog 1,3 m`, câmera em y 101,5 com o pé em 100,22 (altura do olho) — o mesmo
   em t14 (12:33) e t27 (12:38). `nevoa_prova.cs` não forçava a terceira pessoa (`CameraRig.primeiraPessoa`, alternado em `Jogo.cs:784`).
   Do olho, a 1,5 m da borda, olhando −43°: `fotos/nevoa_topo_antes.png` e `nevoa_topo_depois.png` são iguais — chão bege do telhado, peito/alças
   da mochila e o PARAPEITO cinza-escuro ocupando toda a metade de cima (o "raio +8°" bateu em Corpo_elev.001, o próprio telhado, a 2 m).
2. **A conta da rodada 1 não bastava, mesmo com a câmera certa** (geometria): ela mantinha o alcance HORIZONTAL da rua (~110 m). Da câmera do
   jogo no telhado do T3_Recepcao (~110 m: 100,2 + ~9 m da câmera 11 m/−0,75) o corte ia a 156 m → o chão só entrava no corte a mais de
   asen(110/156) = **45°** abaixo do horizonte — e o parapeito tapa tudo abaixo de ~44° (prova4 do t27). Ou seja: abria exatamente a parte
   escondida; acima do parapeito (15°–44°) o chão está a 152–420 m, fora do corte → só céu/cor da névoa. A tabela da própria rodada 1 já
   mostrava: a 109,9 m a névoa alcançava só 98 m na horizontal.
- Procurei quem mais mexe em corte/névoa/streaming no Play do editor (Scripts/: `farClipPlane =`, `fogStart/EndDistance =`, `SemLonge`,
  `Horizonte.Corte/NaAltura`): VisaoPorAltura.cs:47/60, ClimaHorario.cs:336-338, CameraInterior.cs:114/127 (só em interior), VisualSubmerso.cs
  (só embaixo d'água), StreamingSetores.cs:82-85/409, **JanelasNoite.cs:241** (na Baixa as janelas acesas iam só até Medio+20 = 130 m — de
  telhado à noite a cidade ficaria apagada), FotoAerea.cs/JogoVida.cs (câmeras próprias). No Play do editor: "streaming: sem setores" = a
  ReeloCity inteira carregada (CargaCidade.cs:55; nada além do corte/névoa limitava). Na build: o anel médio (LOD mais simples, só no campo
  de visão) é o que sobe; o anel longe não existe na geração atual (`Gerado/Cidade/geracao.json` 13/11 11:13: "longe": false, 863 perto,
  222 médio, 0 longe) e pesava 437–673 MB de malhas nas medições b4/b5 — por isso NÃO liguei o longe na Baixa.

### Correção definitiva (rodada6/, parte do arquivo ATUAL em Assets; nada gravado em Assets por mim)
- `Horizonte.cs` NaAltura (só Baixa/mínimo, só câmera acima de 25 m): `extra = (h − 25) / sen(ANGULO_CHAO = 16°)` ≈ 3,6 m de corte por metro
  de altura, teto `TETO_ALTURA = 420/115` (do telhado mais alto a Baixa vê o que a Média vê na rua: corte 420, névoa até 395). Contínuo em 25 m.
  Como antes, o corte da câmera (VisaoPorAltura), o fim da névoa (LimitarFim → ClimaHorario/VisaoPorAltura) e o anel médio
  (StreamingSetores.cs:409, já chama NaAltura) sobem juntos.
- `JanelasNoite.cs:241` (1 linha): `Medio + 20` → `Horizonte.NaAltura(Medio, y da câmera) + 20` (na rua idêntico).

| câmera acima da rua | ANTES (Assets hoje, rodada 1) corte → chão no corte a partir de | DEPOIS (rodada6) corte / médio / névoa → chão no corte / nítido (névoa < 60%) a partir de |
|---|---|---|
| 1,5–25 m (todo o chão) | 115 | **115 / 110 / 43–108 — IDÊNTICO** |
| 40 m | 119 → 20° | 169 / 164 / 64–159 → 13,7° / 19,3° |
| 60 m | 127 → 28° | 242 / 237 / 91–227 → 14,4° / 20,3° |
| 80 m | 137 → 36° | 315 / 310 / 118–296 → 14,7° / 20,9° |
| 110 m (câmera no T3_Recepcao) | 156 → **45° (tapado pelo parapeito)** | 420 / 402 / 158–395 → 15,2° / 21,5° |
| 130 m | 171 → 49° | 420 / 402 / 158–395 → 18,0° / 25,7° |

- Custo: na rua nada muda. Do telhado, a Baixa passa a desenhar até 420 m (o que a Média já desenha na rua); no editor a prova anota
  triângulos/batches A/B no mesmo ponto. Na build o anel médio vai a ~400 m só no campo de visão (b12 mínimo, na rua: médio 4–6 MB) — o
  coordenador mede a linha "médio" da memória do cenário com a câmera num telhado na próxima build.
- Arquivos: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\nevoa_altura\rodada6\` — `Horizonte.cs`, `JanelasNoite.cs` (propostas), `antes\` (cópias de
  Assets 13/11 ~13h, base), `patch.py` (testado numa cópia: resultado idêntico à proposta; recusa se já aplicado), `aplicar.sh` (so_play, travas
  dos 2 .cs, cópia `antes\*_no_aplicar.cs`, patch, Refresh, error CS, desfaz sozinho), `prova.sh` + `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\nevoa_prova6.cs`
  (força TERCEIRA pessoa e devolve; aborta se a rodada6 não estiver aplicada; tabela NaAltura do código vivo "ATÉ 25 m IGUAL À RUA"; A/B rua e
  telhado; vista por 100 raios: telhado / cidade nítida / na névoa / além do corte; CAMERA_COLADA/PRIMEIRA_PESSOA = inválida), `ORDEM.txt`,
  `compilar_unity.py`. Compila com o csc do Unity 6000.3.25f1 + Assembly-CSharp atual: Horizonte + JanelasNoite + nevoa_prova6 = **0 erros**
  (o compilador acusa erro de verdade: testado com um arquivo quebrado).
- Status: FALHOU na Fase F; correção pronta para FASE A (`rodada6/aplicar.sh`) e FASE B (`rodada6/prova.sh`).

## Fase G (13:10) — veredito: PROVADO NO PLAY — do telhado a cidade aparece; na rua nada mudou — avaliado 13/11 13:40
Saída: `faseG/nevoa_altura_rodada6.txt`, `rodada6/prova6_resumo.txt`. Rodada6 aplicada antes do Play (Horizonte.cs + JanelasNoite.cs, 0 error CS).
Perfil forçado Baixa (Horizonte.Nivel 0, devolvido 0/0), câmera em terceira pessoa (distCamJog 6,0 m na rua e 12,2 m no telhado), 0 fotos com câmera inválida.
- **Rua (2,6 m): igual.** Antes e depois deram farClip 115,0 m, névoa Linear 43,2–108,1 m, médio do streaming 110 m. Foto: luminância 60,4 = 60,4,
  desvio 18,0 = 18,0, |Lap| 8,48 × 8,47. Render 2,90 × 2,89 mi triângulos, 1456 × 1437 batches. A tabela NaAltura dá **0–25 m → 115/110 (igual à
  rua)**, 40 m → 169, 60 m → 242, 80 m → 315, 102 m → 393, 110+ m → 420 (teto).
  A foto da rua (`rodada6/fotos/nevoa6_rua_{antes,depois}.png`) mostra uma fachada de vidro de perto: serve só para a medida, não para a vista.
- **Telhado (110,2 m): ANTES "SEM CIDADE"** (farClip 115, 78 de 100 raios no céu/corte) → **DEPOIS "VISTA OK"** (farClip 420, névoa 157,9–394,8 m,
  81 raios em cidade nítida até 291 m, 0 no céu, |Lap| 1,85 → 25,95).
  Fotos `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/nevoa_altura/rodada6/fotos/nevoa6_topo_antes.png`: só bege de névoa por cima do parapeito.
  `nevoa6_topo_depois.png`: ruas, rotatória, quarteirões, morro com árvores e prédios até o fundo, com névoa leve só no horizonte.
- **Custo (para o coordenador, não reprova):** no MESMO ponto do telhado, no perfil Baixa, os números sobem:
  - render: 2,66 → 6,46 mi triângulos, 832 → 6982 batches (8,4×), 117 → 303 setpass;
  - isto é no editor ("streaming: sem setores"); na build o anel médio sobe até ~400 m.
  - Pelas leis "otimizar antes de compilar" e "carregar por partes", na próxima build (perfil mínimo) é preciso medir fps e memória "médio"
    com a câmera no telhado, antes de dizer que o Celeron aguenta.
  - Pode reduzir isso sem perder a vista: por exemplo, o teto de 420 m mais baixo, ou o anel médio com LOD mais simples acima de 25 m.
