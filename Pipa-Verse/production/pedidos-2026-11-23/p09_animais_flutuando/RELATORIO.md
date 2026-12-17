# P09: animais flutuando (física única de apoio no chão)

## CORREÇÃO S E PLAYS EM SEQUÊNCIA (25/11 21:15; commit `eb79913a4`)

### S: o Cachorro_Mandado não para em degrau (`aplicar_s.py`, só `Demo/Cachorro.cs`)
Ordem do coordenador, opção (c): sem pose nova e sem IK, ele só pausa fora de colisor `Escada*`.
- **Degrau:** um raio para baixo no centro, a ±0,3 m à frente e atrás e a ±0,12 m dos lados acha um colisor cujo nome começa com "Escada".
- **Fuga:**
  - "Cansado" em degrau → ele segue, cansado, até o ponto do NavMesh mais perto fora de degrau e pausa lá;
  - "Provocando" só começa fora de degrau.
- **IrPara:** chegando com alguma pata em degrau, segue até fora dele e só então para (o `aoChegar` é chamado lá).
- **Passeio:** o ponto sorteado nunca é degrau.
- **Compilação a seco:** 0 erros, junto com a H.
- **Juiz do Play 9** (`play9.sh`): cão mandado para a Escada_1461, 30 s de rastro quadro a quadro.
  - Nos últimos 2/3 do rastro, nenhum quadro parado (vel < 0,15) com o contato sobre `Escada*`.
  - Onde ele pausa, pata de apoio entre −1 e +8 mm.
  - Se reprovar, a S é desfeita (fora do Play).

### Sequência (`entrar_play8.sh` e `cadeia.sh`)
Um Play por vez. Cada passo espera só a trava ficar livre (a cada 20 s), pega à mão com o dono P09 e solta na hora.
| Passo | O que é | Prazo |
|---|---|---|
| Play 8 | H + H/R, gato da diária pelo nome, capivara sobre Pedras_lago | 21:35 |
| Play 9 | S | 22:25 |
| Censo Praça do Vento/Campão | (771; 40) | 22:40 |
| Censo Laje Nova | (−10; 323) | 22:55 |
| Censo Centro | (371; 371,5) | 23:10 |

Nos três censos (`play_setor.sh`):
- todos os bichos a até 60 m, às 12 h;
- pata de apoio mín/máx por tipo na régua −1…+8 mm;
- lista de quem está fora;
- fotos de câmera livre do cão, do gato e da galinha mais perto do jogador.

### Ainda pendente
- **Pessoas** (moradores, empinadores, multidão, `PesNoChaoNpc`): fora da física única, por ordem do coordenador ("só animais"). Os arquivos são do P04.
- **Fotos dos setores:** vêm com os censos.
- **team-qa:** depois de um Play sem nenhum bicho fora da régua.
- **Cachorro parado na escada:** depende do Play 9.

## PLAY 7 (19:45–19:56, `play7.sh`, commit `49b198160`) — régua −1…+8 mm. A F reprovou e foi desfeita junto com a C.

| Bicho | Antes, Play 6 (mm) | Play 7 (mm) | Régua |
|---|---|---|---|
| Cachorro_Mandado (censo) | 0 / −4 | +18 / −257 | FORA |
| Galinhas | +18 / −24 | +9 / −43 | FORA |
| Gato da diária com a C | +57 / −1 (sem a C) | +3 / −7 | FORA |
| Cão de rua | 0 / −5 | +1 / −5 | FORA |
| Gato | +4 / 0 | +7 / 0 | dentro |
| Cão que persegue | 0 / −3 | 0 / 0 | dentro |
| Capivara | sem medida | +5 / +1, deitada em Chao_lago_margem | **dentro** |

- **Cachorro_Mandado a −257 mm** (`p7_mandado_livre.txt`, QUADRO DO MÍNIMO): Correndo na Escada_1462, raiz e NavMesh a 4,500.
  - O raio do centro achou 4,313 (o degrau de baixo, sob o meio do corpo). A D2 prendeu o visual ali.
  - A HindPaw.R, sobre o degrau de cima (4,500), ficou 257 mm dentro.
  - O ajuste das patas, que subiria o corpo, desiste acima de 0,20 m (`ApoioNoChao.cs:63`, PATA_CORRECAO_MAX; ajustePatas 0,000 no quadro).
- **Galinhas a −43 mm** (`p7_*`): o vértice da ponta do pé está a 3,001, sobre o caminho de pedra (3,000), mas a terra embaixo dele está a 3,044. O pé fica na borda de 4 cm entre o caminho e a terra.
  - A F usava um ponto FIXO no osso, que não é o vértice mais baixo da malha a cada quadro.
- **Gato da diária a −7 mm:** a mesma causa (ponto fixo).
- **Fotos:** a `p7_gato.png` não é do gato da diária. É o Gato_Laranjado_LajeNova_9, fotografado com o jogador na Vila; o chão bege liso é o setor da Laje Nova não carregado de perto. A `foto2` pegava "o 1º gato da lista".

**Correção nova, H** (`aplicar_h.py`, 0 erros a seco; substitui a F):
- a sola de cada pata é, a cada quadro, o vértice mais baixo da MALHA daquela pata (BakeMesh); o chão é medido embaixo desse vértice;
- o Cachorro_Mandado pode subir o corpo até 0,35 m pelas patas (`CorrecaoMax`), para nenhuma pata entrar no degrau;
- D2 mantida;
- ligada só no Cachorro_Mandado, nas galinhas e no gato da diária (com a C).

**`play8.sh`:**
- gato da diária pelo NOME, no ponto da missão (`JogoDiarias.cs:366`: casa da Dona Cida + (14, 0, −9)), ao meio-dia;
- `foto2` com tipo exato e "o mais perto do jogador", e o chão sob o bicho no resultado;
- capivara posta em cima de uma Pedras_lago (normal ≥ 0,75, 4 cantos sobre Pedras_lago por raio) antes do censo;
- revezamento: entra só depois do P01 e do P04, ou com a trava livre há mais de 2 min.

**Escada parado (Cachorro_Mandado):** a pata fica até 12 cm no ar sobre o degrau de baixo. Não sei corrigir dentro da régua: só o corpo inclinado com a escada mais IK além de 35° (o limite de junta) levariam a pata ao degrau. Com a H, nenhuma pata entra (o corpo sobe), mas a de trás fica no ar.

## PLAY ÚNICO DE 19:29–19:40 (`play6.sh`, commit `d6a4915e8`) — RÉGUA PATA×CHÃO −1…+8 mm
| Bicho | Antes, Play de 19:07 (mm) | Play 19:29 (mm) | Régua |
|---|---|---|---|
| Cachorro_Mandado solto | máx +781, pior passada +374 | máx +26, pior passada 0, mín −12 | FORA |
| Cachorro_Mandado descendo | +43 | +1 / −2 | FORA (−2) |
| Cachorro_Mandado parado na escada | +121 / −158 | +124 / −81, pior passada +59 | FORA |
| Cachorro_Mandado no censo da Vila | +14 / −29 | 0 / −4 | FORA |
| Galinhas | +7 / −33 | +18 / −24 | FORA |
| Gato da diária (sem a C) | −18 (com a C) | +57 (sobre Pedras_lago) | FORA |
| Cão de rua | +1 / −6 | 0 / −5 | FORA |
| Gato | +4 / 0 | +4 / 0 | dentro |
| Cão que persegue | 0 / 0 | 0 / −3 | FORA |

- **D2, E e G foram desfeitas pelo juiz** (fora da régua). Juntas fora da faixa: 0.
- **C:** desfeita antes do Play.
- **Fotos** (`p6_*`, em `production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/`):
  - gato e capivara: bons;
  - Cachorro_Mandado: com o farol amarelo na frente.

**Causas encontradas (sem Unity):**
- **Farol amarelo.** É o `Beacon` de `Jogo.cs:328-335`, um cilindro de 0,44 × 30 m na cor (1; 0,82; 0,4). Não é o `Marcador_` de `JogoMarcadores.cs:113`. A `foto2` agora esconde o "Beacon" também.
- **Capivara fora do censo.**
  - O censo é centrado no JOGADOR, com raio de 25 m (`p09_censo.cs`, laço do `Tick`).
  - O jogador estava em (−195; −248); a capivara (Capivara_Margem, `BichoMata`, tipo mata_Capivara) estava mais longe e não entrou.
  - A `foto2` pega a capivara em qualquer distância, e por isso a foto saiu.
  - O `play7` leva o jogador a 3 m da capivara antes do censo.
- **Afundar com o ajuste das patas** (Cachorro_Mandado −12 mm correndo com ajustePatas −0,020, `p6_mandado_livre.txt`; gato da diária −18 mm com −0,033; galinhas −19…−24 mm no caminho de pedra plano, clipe Andar):
  - o ApoioNoChao guarda a sola como UMA altura, medida no 1º quadro;
  - com a pata girada na passada, o ponto de baixo da malha fica abaixo dela.
  - **F** (`aplicar_f.py`): a sola vira um ponto no espaço do osso, ligado só em Cachorro_Mandado, galinhas e gato da diária. Inclui a D2.
- **Cachorro_Mandado parado na escada:** nenhuma correção nova. O IK da E, limitado pela biomecânica, não chegou à régua (pata 12 cm no ar sobre o degrau de baixo).

**Próximo Play (`play7.sh`):**
- aplica de novo a C e a F (N, M, G, C2), com 0 erros a seco;
- juízes na régua: cada chave que reprovar é desfeita.

## PLAY ÚNICO DE 19:07 (`play5.sh`, commit `ef5677f22`) — CAUSAS (lidas nos arquivos, sem Unity) E PRÓXIMO PLAY (`play6.sh`)

### Cachorro_Mandado com a D
- **Solto, correndo: +781 mm** (`medidas/p5_mandado_livre.txt`, QUADRO DO MÁXIMO).
  - A 6,1 m/s escada abaixo (Escada_1462), o visual ficou 0,46 m acima da raiz (yVis 4,960 × raiz 4,500), caindo pela gravidade (vy −3,33).
  - **Causa:** o `ChaoMundo.Passo` só desce colado ao chão até 0,25 m por quadro (`ChaoMundo.cs:35,72`). Acima disso vira queda livre, mais lenta que a raiz, que segue o NavMesh.
  - **D2** (`aplicar_mandado2.py`, só para quem tem `RaioDaRaiz`, ou seja, só ele): o visual fica preso ao chão sob a raiz, sem queda livre. Compilação a seco: 0 erros.
- **Parado na Escada_1461: +121/−158 mm.**
  - O corpo está certo (chaoY = raiz = 1,313), mas a pata traseira HindPaw.R fica no ar sobre o degrau de baixo e outra pata entra no degrau.
  - Precisa de IK por pata só para ele. Hoje o IK existe só na B (≈200 linhas, `novo/Scripts/Mundo/ApoioNoChao.cs`).
  - **Ainda não está corrigido.** É o próximo passo depois de medir a D2.

### Gato da diária (C): −18 mm
- Quadro (`medidas/p5_cao_atras.txt`): contato em (33,19; 3,016; 4,93), grama a 3,034, **ajustePatas −0,033**.
- O ajuste das patas baixou o corpo 33 mm porque as patas rastreadas estavam a +33 mm. Outro ponto da malha, fora das solas calibradas (raio de 0,079 m em volta do osso, `ApoioNoChao.cs`, `CalibrarSolas`), ficou 18 mm dentro.
- **Pelo meu critério (só fica em ±8 mm), a C sai:** o `play6.sh` desfaz a C pela cópia em `antes/` e mede o gato da diária sem ela.

### Galinhas: −31/−33 mm
- Galinha_Vila_2 e Galinha_Vila_0, clipe Andar (`medidas/p5_gato_foge.txt`).
- O ponto mais baixo está a 3,001–3,009, em cima do caminho de pedra (inst24…, chão 3,000). Sob esse ponto, o raio acha a terra (terra_obj13/14), 3–4 cm mais alta: a ponta do pé entra na borda do monte de terra.
- **Não é efeito de correção minha:** nada nas galinhas mudou desde a linha de base (+4/−1 mm, que caiu longe dessa borda).
- O conserto seria um raio na ponta de cada pata, como na B, que foi reprovada por piorar o Bicar. **Ainda não está corrigido.**

### Capivara
- Nenhuma das 153 Pedras_lago é seca e plana para as patas dela.
- O `play6.sh` mede a capivara onde ela está, na margem do lago, às 12 h, e tira a foto de câmera livre.

### Fotos
- A foto do Cachorro_Mandado saiu com o cilindro do marcador da missão na frente.
- O `foto2` agora esconde os `Marcador_*` (JogoMarcadores) no quadro da foto. Compilação a seco: 0 erros.

## CAUSA E PLANO — 25/11 15:00 (fora do Unity; V5 na fila: `P09_V5`)
**Respostas às perguntas do coordenador (14:46 e 14:5x):**

1. **Galinhas.** Sem correção estão DENTRO: +4/−1 mm (`medidas/v4_base_vila.txt`, 6 galinhas). Hoje não há defeito de galinha no jogo.
   - A regressão para +42/−23 mm foi da B. No clipe **Bicar**, o ajuste das patas da B subiu o corpo +29 a +41 mm: `v4_vila.txt` (Galinha_Vila_5 "Bicar … ajustePatas 0,041", Galinha_Vila_3 0,029) e `v4_cao_atras.txt` (Galinha_Vila_3 0,040).
   - Causa provável: o bico, que desce até o chão, entrou como "ponto mais baixo" do corpo, e a B levantou a galinha.
   - **A B fica de fora.** Nenhuma correção nova toca em galinhas ou gatos.

2. **Cachorro_Mandado, +437 mm na base.** O que o censo `v4_base_vila.txt` registra:
   - uma amostra (1 por segundo), estado **Correndo**, a 86 m da câmera;
   - ponto de contato (o vértice mais perto do chão sob ele) em (1,54; 1,183; 46,68), sobre a **Escada_1461**, com chão em 0,746 embaixo;
   - **ajustePatas 0,000**.

   Leitura do código (hipótese):
   - o raio do centro do apoio parte de max(raiz, visual) + **1,0 m** (`ApoioNoChao.cs:163-164`, `ChaoMundo.cs:25`) e fica com o colisor **mais alto** (`ChaoMundo.cs:50-57`). Na escada isso pode pegar o degrau de cima ou a lateral;
   - como o raio seguinte parte do visual, que já subiu, o visual não volta a descer;
   - com a pata a mais de 0,20 m do chão, o ajuste fino desiste (`ApoioNoChao.cs:59` PATA_CORRECAO_MAX = 0,20 e `:199`). Isso bate com o ajustePatas 0,000.

   **Ainda não está provado.**
   - O censo não grava o osso, nem quadro a quadro, nem a passada.
   - A V5 roda o `rastro` quadro a quadro: folga, clipe, raiz × NavMesh (inclusive se ele está num link do NavMesh), o que o apoio leu no centro e com qual colisor, e o osso do contato.
   - São três situações: solto na Vila, subindo/parado na escada e descendo correndo.

   O cachorro tem `Personagem` (`Demo/Cachorro.cs:73`) e por isso entra no `LodPersonagens`. **Não usa PesNoChaoNpc, NavegacaoNpc, Morador, LugaresCidade nem AssentoNpc**: o único que põe PesNoChaoNpc em alguém é `MultidaoGenies.cs:68`, nos avatares Genies.

3. **Cão pug.** Na V3 deu +19 mm (`v3_gato_foge.txt`, Cao_pug_1 "Corrida" sobre pedra, +21 mm). Esse censo foi feito COM a B daquela vaga. Na linha de base ele está dentro (cão de rua 0/+1 mm), então o +19 mm era efeito da correção.

4. **C.** Está em Assets e commitada em `06de35dcf`.
   - O juiz da V4 deu "sim" só pelo depois (±8 mm). Não havia antes, porque gato da diária e cão que persegue só existem quando o teste os cria.
   - Faltou a linha de base.
   - **Na V5:** desfazer a C com play=False, medir, reaplicar e medir de novo. Fica só se o depois estiver em ±8 mm e não for pior que o antes. Gato em −8 mm ou pior → o log traz o quadro do mínimo.

5. **Capivara × pedra sem medida.** O comando `pedra` (`p09_censo.cs`) leva a capivara pelo NavMesh (`SamplePosition`/`SetDestination`). As Pedras_lago não são andáveis, então ela só passa ao lado delas, e entrou na água.
   - **V5:** o comando `pedra_seca` procura um colisor Pedras_lago seco (acima da malha de água) e plano para o tamanho da capivara.
   - Põe a capivara EM CIMA, fora do NavMesh, e confere por raio que os 4 cantos das patas estão sobre a pedra antes de medir.
   - Hora 12 h, só em memória.

6. **Commit.** O da V4 é `06de35dcf`.
   - O log citou `7df3e608d` porque o commit com caminho de arquivo novo não fazia `git add`.
   - Corrigido na V5: `git add` + commit por caminho, e o hash vem do log dos meus caminhos.

7. **QualitySettings.** Eu restaurei antes de fechar o Unity, e o Unity regravou ao fechar. Na V5 restaura DEPOIS de fechar (`fechar_editor; qs`) e também a cada reinício.

8. **Gato.fbx/.controller/.meta e NavMeshBairros.cs não são do P09.**
   - Foram modificados em 28/10 17:17–17:19 e 11/11 11:25, antes do pedido 9 (23/11).
   - A A refaz o `Resources/NavMeshBairros/Vila.asset` pelo `tools/ue/rs/p09_nav_vila.cs` e não toca no `Editor/NavMeshBairros.cs`.

**Fotos da V4, abertas em tamanho real:**
- `v4_galinha_perto.png`: boa;
- `v4_cao_perto.png`: o cão ocupa ~10 % da largura. O medidor usava a caixa (bounds) do objeto, que é maior que o cão;
- `v4_gato_perto.png`: o gato está atrás da mochila do jogador;
- `v4_capivara_pedra.png`: a capivara está na água, de noite.

**Fotos na V5 (`foto2`):**
- câmera livre ao lado do bicho (direita, esquerda, diagonais, frente), a 1,2 / 1,6 / 2,0 m;
- as malhas do jogador ficam escondidas no quadro da foto;
- raio confirma que nada tapa o bicho (centro e extremos);
- a fração é medida pelos VÉRTICES da malha projetados;
- de dia (12 h);
- a câmera é segurada por gancho no `beginCameraRendering`: sem câmera temporária e sem RenderTexture.

**Correção D (preparada, NÃO aplicada; `aplicar_mandado.py`), só para o Cachorro_Mandado:**
- `ApoioNoChao` ganha `RaioAcima` e `RaioDaRaiz`. O padrão é o comportamento de hoje, então os outros bichos não mudam.
- O `Cachorro.cs:85` passa a usar raio de 0,35 m a partir da raiz.
- Juiz próprio:
  - ele em ±8 mm na pior passada e no mínimo, nos três rastros e no censo;
  - cães de rua, gatos e galinhas da Vila sem piorar em relação ao antes;
  - senão, a D se desfaz.

**Compilação a seco (0 erros nas três):**
- Assets de agora + D;
- Assets sem a C (ensaio da V5);
- `p09_censo` com os comandos novos.

**Juiz da V5 ensaiado com as medidas da V4:**
- C = "nao" (antes 0/0 × depois −8);
- D = "nao" (galinha piorou com a B);
- capivara × pedra = SEM MEDIDA.
- É o esperado para aqueles números.

**Fora do escopo (ordem do coordenador de 25/11: "só animais"):**
- pessoas e outros setores no censo;
- religar a física única nas pessoas.
- O CQ pediu essas duas coisas. Ficam com o coordenador.

## FECHAMENTO DA V4 — 25/11 14:24–14:44 (`vaga4.sh`, log em `medidas/vaga4.log`)
**Ressalva (coordenador 14:3x):** a linha de base e a prova foram medidas com mudanças NÃO provadas do agente dos NPCs em vigor no Assets (`PesNoChaoNpc`, `NavegacaoNpc`, `Morador`, `LugaresCidade`, `AssentoNpc`).
- **Nenhum bicho usa esses arquivos.** A busca em `ApoioNoChao`, `ChaoMundo`, `AnimaisCidade`, `BichoMata`, `FaunaMata`, `GalinhasMundo`, `GatosMundo`, `Demo/Cachorro`, `CaoDoDono`, `GatoMissao` e `CaoAtras` só acha COMENTÁRIOS (`ApoioNoChao.cs:17,53`; `ChaoMundo.cs:12,22`) e a camada `Tri.CamadaMoradores`.
- O `CaoDoDono` segue a POSIÇÃO do dono (um morador), não usa o código dele para o chão. **As medidas dos bichos valem como estão.**

**Tabela POR BICHO** (folga máx / mín, em mm). "Antes" = Vila SEM correção (linha de base); "depois" = com A+B+C (Vila, gato da diária, cão que persegue, lago, cachorro parado na escada):

| Bicho | Antes | Depois |
|---|---|---|
| Cão de rua | +1 / 0 | +1 / 0; 0 / 0 (×3) |
| Gato | +5 / −3 | +3 / −5; +2 / −7; +3 / −4; +2 / −14 |
| Galinha | +4 / −1 | **+42 / −23**; +2 / −22; +41 / −16; +37 / −22 |
| Cachorro_Mandado | **+437 / −30** | +666 / −19 (Vila); **+41 / +40 parado na Escada_1461** |
| Gato da diária (C) | — | 0 / 0; +1 / −8; +1 / 0 |
| Cão que persegue (C) | — | 0 / 0 |
| Capivara | — | +5 / −10 (lago) |

- **Juntas fora da faixa: 0** (205 juntas com IK conferidas nos censos; 0 quadros fora no `ApoioNoChao`).
- **Cão de rua na `Escada_1462`:** andando e correndo, instantâneo 0 / 0 e pior passada 0,000 m → **sim**.
- **Cachorro_Mandado descendo a escada correndo:** mínimo −17 mm → **não**.

**Juízes e decisão:**
- **B reprovada COM medida:** as galinhas PIORARAM (de +4/−1 para até +42/−23 mm), e o Cachorro_Mandado continuou no ar parado na escada (+40 mm) e −17 mm correndo. **A (NavMesh) e B (ApoioNoChao) foram DESFEITAS** (compilado, 0 erros).
- **C aprovada COM medida** (gato da diária entre +1 e −8 mm, cão que persegue 0 / 0) → **fica em vigor**: `GatoMissao.cs` e `CaoAtras.cs`.
- **Capivara × pedra: SEM MEDIDA.** O comando `pedra` levou a capivara para o NavMesh junto do lago, mas ela ficou NA ÁGUA (foto `v4_capivara_pedra.png`), nunca numa `Pedras_lago` ("SOBRE PEDRA" vazio). Não aprova nem desfaz.

**Fotos** (as 4 abertas em tamanho real; o roteiro mediu 35–58 % do maior lado):
- `v4_galinha_perto.png` — boa: galinha no chão, com sombra.
- `v4_cao_perto.png` — o cão está no chão, com sombra, mas ocupa ~10 % da largura. **A fração de 35 % do roteiro está errada** (a caixa da tela pega a caixa inteira do objeto, maior que o cão).
- `v4_gato_perto.png` — **ruim**: o gato está escondido atrás da mochila do jogador (1ª pessoa mostra o corpo).
- `v4_capivara_pedra.png` — a capivara na água, de noite, escura.

**O que está provado hoje no pedido 9:**
- capivara sem flutuar (`fe025aeaa`, medidas de 24/11 e de hoje: +5/−10 mm);
- cães DE RUA (0/+1 mm), gatos (+5/−3 mm) e galinhas (+4/−1 mm) em ±8 mm com o apoio de `fe025aeaa`, sem correção nova (linha de base de hoje). **O Cachorro_Mandado (também cão) NÃO: +437 mm na mesma linha de base**;
- cão de rua na escada sem flutuar.
- (CORRIGIDO 25/11 15:00) a C (gato da diária e cão que persegue) está em vigor e commitada em `06de35dcf`, mas **sem linha de base**, e com o gato da diária em −8 mm, no limite. **Não está aprovada**: entra na V5 com antes × depois; se não aprovar, sai.

**Não provado:**
- **Cachorro_Mandado:** +437 mm na linha de base de hoje. É o defeito aberto que ainda reprova o pedido 9 ("nada pode flutuar"); a B nova não resolveu.
- **Capivara × pedra** (nunca medida sobre pedra).
- **Fotos de gato e cão** fora da regra.

**Observado fora do pedido e não corrigido:** a função de commit do roteiro falhou de novo (git commit com pathspec de arquivo novo sem `git add`). O log citou `7df3e608d`, que é de outra sessão (episódios). O commit desta vaga foi feito à mão.

## CORREÇÃO DO FECHAMENTO DA VAGA 3 + V4 PRONTA (25/11 ~13:50, fora do Unity)
**A verdade sobre a vaga 3 (corrige o que eu escrevi antes):**
- **Nada está em vigor.** A, B e C foram aplicadas às 13:18, medidas e desfeitas às 13:39. **Todos os censos da vaga 3 foram tirados COM A+B+C aplicadas**; não houve linha de base de hoje sem as correções. Onde eu escrevi "sem os patches da vaga", estava errado.
- **A capivara × pedra NÃO foi medida.** A capivara ficou sempre em `Chao_lago_margem` (a 49–50 m do jogador), nunca numa pedra. O "não" veio do meu critério de −1 mm (`vaga3.sh:138`, mais rígido que os ±8 mm da lei) aplicado a −2 mm num chão comum. **O certo é SEM MEDIDA, e A e B foram desfeitas à toa.**
- **A C foi reprovada COM medida, pelo próprio bicho:** `gato_missao` mín −11 mm (`medidas/v3_cao_atras.txt`; −0,011 < −0,008). O cão que persegue ficou em ±1 mm.
- **Fora de ±8 mm na Vila (com A+B+C):**
  - `Cachorro_Mandado`: +59 mm "Provocando" (chão de pedra plano, `ajustePatas` 0), +186 mm "Correndo" e −71 mm "Cansado" na `Escada_1461`.
  - `Cao_pug_1`: +19/+21 mm "Parado"/"Passeio".
  - Galinhas: −26 mm (Galinha_Vila_2, "Andar", borda da terra 4 cm acima da pedra) e −21 mm.
  - Gatos: 0 a 5 mm. Cão de rua na `Escada_1462`: −99 mm num quadro.
- **Comparado com ontem** (`final_S3_vila`, 24/11 ~15h, sem a B): cachorro da missão 0/−29 mm, cães 0/0, galinhas +2/−3 mm.
  - Os **+59 e +21 mm parado** vêm da regra "parado, a pata só sobe" (ApoioNoChao de 24/11): já era assim ontem, mas o censo não pegou ninguém parado.
  - Os **+186 mm na escada** vêm do limite da barriga (B de 24/11), que travava a descida quando o centro caía num degrau mais alto: **efeito da B**.
- O `Cachorro_Mandado` USA `ApoioNoChao` (`Demo/Cachorro.cs:85`, `Configurar`, chamado em `JogoCapitulo1.cs:424`). Não é bicho fora da física única; o defeito é da regra do apoio.
- **Os commits** `07d8891dc` e `0cda66a65` que o log mostrou **não são meus** (P04 e episódios): a função de commit do roteiro falhou. O meu é `8970a5c90`. Isso foi corrigido no `vaga4.sh` (commit com `-m`, por caminho, e o log mostra hash e assunto).

**O que mudou para a V4 (compilado a seco com 0 erros contra o disco de agora):**
- **ApoioNoChao** (`tools/.../novo/Scripts/Mundo/ApoioNoChao.cs`; cópia antes `antes/ApoioNoChao_novo_2026-11-25_1350.cs`):
  - **Folga do CORPO osso a osso** (raio de cada osso medido na malha): baixar pelas patas nunca passa dela; folga negativa (rabo, peito, barriga dentro de pedra ou degrau) SOBE. Substitui e APAGA a regra "parado só sobe" e a barriga em pé.
  - **Raio na PONTA da pata** (os dedos sobre o degrau seguinte).
  - **IK de 2 ossos (`Pegada.cs` `IK.DoisOssos`)** que desce até 12 cm a pata APOIADA no clipe que ficou acima do degrau dela; a pata no ar não é puxada.
- **GatoMissao:** o raio do passo parte de 0,5 m, como era, para não subir em banco ou mesa.
- **Censo:**
  - fração da foto pelo maior lado do bicho no quadro (não pela área);
  - "SOBRE PEDRA" (amostras com o contato numa `Pedras_lago`);
  - comando `pedra`, que leva a capivara rente às pedras;
  - teleporte DEPOIS do modo livre (o `IniciarLivre` reposicionava o jogador; por isso o teleporte da vaga 3 não pegou).
- **`vaga4.sh`:**
  - linha de base na Vila SEM correção;
  - aplicar A+B+C e compilar;
  - Play de prova: Vila, escada, gato da diária, cão que persegue, capivara levada às pedras;
  - fotos em 1ª pessoa a 1,2/0,9/0,7 m até ≥ 15 %;
  - **juiz por correção só com os bichos dela, ±8 mm** (pedra: + DENTRO DE OBJETO = 0 e capivara SOBRE PEDRA > 0, senão SEM MEDIDA); desfaz só se reprovado com medida e pior que a base.
  - Ensaio a seco do juiz com os arquivos da vaga 3: deu "pedra = SEM MEDIDA", "C = não (gato −11 mm)" e "escada = não (−99 mm)", como deve.
- **Fila:** linha `P09_V4` no fim de `tools/.fila_unity.txt`.

**Galinhas e Cachorro_Mandado (coordenador 25/11 ~13:55), na mesma B (física única de todos os bichos):**
- **Galinhas** (−26 mm `v3_vila_a.txt:7`, −21 mm `v3_cao_atras.txt:7`): já usam o `ApoioNoChao` (`GalinhasMundo.cs:81`).
  - O ponto enterrado era o dedo sobre a borda da terra (4 cm acima da pedra), com o osso da pata ainda sobre a pedra: o raio único da pata pegava a pedra.
  - Na V4 cada pata mede também a PONTA (o vértice mais baixo dela), e o chão da pata é o mais alto dos dois. Não mexi no mapa.
- **Cachorro_Mandado "Cansado" −71 mm na `Escada_1461`** (`v3_vila_b.txt:44`; ontem −29 mm, `final_S3_vila.txt`):
  - "Cansado" é só a fase de pausa da fuga (`Demo/Cachorro.cs:245`): o cão PARADO na escada.
  - No apoio que estava em vigor (`fe025aeaa`; o mesmo da cópia `vaga3_antes/ApoioNoChao.cs:198`), o corpo só se ajustava pelas patas, e parado "a pata só sobe". Nada media o PEITO, que fica sobre o degrau de cima e entrou 7 cm nele.
  - **Correção:** a folga do corpo, osso a osso, com raio de verdade nos 6 ossos mais baixos (`ChaoMundo.Medir` no x,z deles); folga negativa SOBE o corpo.
- **Juízes próprios na `vaga4.sh`:**
  - galinhas: só galinhas, ±8 mm;
  - Cachorro_Mandado: levado à `Escada_1461` pelo `IrPara` do jogo (comando `mandado`), parado no meio da escada (censo) e descendo correndo (`seguir`: mínimo por passada e mínimo instantâneo ±8 mm), sem vértice DENTRO do degrau.
  - Reprovado com medida → desfaz a B (e o A). Como é o MESMO código para todos os bichos, não dá para desfazer só para uma espécie sem partir a física única.
- **Ensaio a seco do juiz:**
  - galinha −26 mm + cachorro +186/−71 → "galinhas = não, cachorro = não, desfazer A+B = 1";
  - galinha −4 mm + cachorro +3/−2 mm → "sim, sim, desfazer = 0".
- **Compilação a seco:** 0 erros. **Tempo da V4: ~24–25 min.**

**Juntas do IK das patas (CQ 25/11, LEI "nunca torcer membro" + biomecânica):**
- O `tools/animacao/biomecanica.py` só tem limites HUMANOS. Para os bichos uso goniometria publicada, no ângulo interno da junta do meio da perna (180° = reta):
  - **cão** 42–162° (Jaegger, Marcellin-Little & Levine 2002, *Am J Vet Res* 63:979: cotovelo 36–165°, joelho 42–162°, tarso 39–164°);
  - **gato** 24–163° (Jaegger et al. 2007, *Am J Vet Res* 68:822);
  - **galinha** 30–165°;
  - **capivara, quati, tatu, gambá e onça:** a do cão (conservadora).
- **No `ApoioNoChao`** (cópia de antes em `antes/ApoioNoChao_novo_2026-11-25_*_antes_juntas.cs`), depois do `IK.DoisOssos`, a pose só fica se:
  - a junta está na faixa;
  - dobra no MESMO sentido que o clipe (nada ao contrário);
  - não fica mais reta que o clipe ou a calibração (sem hiperextensão);
  - muda no máximo 35° em relação ao clipe;
  - o osso de cima gira no máximo 25°.
- Senão tenta descer ½ e depois ¼. Se nem assim cabe, devolve a pose do clipe e **não desce a pata**. Subir o corpo não ajuda uma pata que está ACIMA do chão (afastaria mais); a folga que sobra aparece no censo.
- **Medida:** o censo confere em cada amostra as juntas das patas que o IK mexeu (`ApoioNoChao.ConferirJuntas`) e lê o contador próprio do `ApoioNoChao`, que confere em TODO quadro (`JuntasForaQuadros`). A linha do censo é "JUNTAS fora da faixa: N".
- **Juiz da `vaga4.sh`:** N > 0 reprova a B COM medida e desfaz A+B.
- Ensaio a seco do juiz com as medidas da V3 e uma linha de juntas injetada (N = 3): deu "desfazer A+B = 1".
- Compilação a seco (Assembly-CSharp + os 4 scripts de editor): 0 erros.

## FECHAMENTO DA VAGA 25/11 13:16–13:40 (`vaga3.sh`, log em `medidas/vaga3.log`)
**Assets no fim = igual ao começo:** as 3 correções (A: NavMesh da Vila sem as `Pedras_lago`; B: `ApoioNoChao` com a barriga; C: `GatoMissao`/`CaoAtras` na física única) foram aplicadas, compiladas (0 `error CS`), medidas e DESFEITAS pelo próprio roteiro, que as julgou reprovadas. Save 5e2f; `QualitySettings.asset` restaurado; Unity fechado.

**1ª tentativa (13:23):** o roteiro abortou porque contou como "aberta" a tela de carga, que fica no menu mesmo fechada. Corrigido (`TelaCarregando.Aberta`) e repetido.

**Medido no Play** (MEDIU 61–63 seres em cada censo da Vila; 2 na margem):
- **Provado:**
  - Gatos 0,0…0,5 cm, galinhas −0,4…+0,3 cm, cão de rua −0,2…+0,2 cm (censo b); o mesmo em 4 de 5 censos.
  - Cão de rua na `Escada_1462`: andando e correndo, mínimo por passada **0,000 m** (sem flutuar).
  - Capivara junto das pedras: **DENTRO DE OBJETO = 0**, contato +0,1…+0,5 cm e −0,2…+0,3 cm.
  - Gato da diária (`GatoMissao`): fugindo +0,3, seguindo 0,0…+0,3 cm. Cão que persegue (`CaoAtras`): ±0,1 cm.
- **Não provado / defeitos medidos:**
  - O **cachorro da missão** (`Demo.Cachorro`) **na escada `Escada_1461`**: +5,9 a +18,6 cm no ar e −3,1 a −7,1 cm enterrado ("Cansado" / "Correndo").
  - O cão de rua, andando na escada, teve um quadro com −9,9 cm (pata no degrau).
  - Gato da diária com −1,1 cm num quadro, com o jogador correndo.
  - Cão de rua com picos de +1,9 e +2,1 cm em 2 censos (um quadro cada).
- **Erro MEU no critério:** a capivara × pedra foi julgada "não" por −0,2 cm (eu tinha posto −1 mm para "nada entra em nada", mas a medida de dentro de objeto deu 0). Isso DESFEZ A e B, que tinham passado: **a pedra está corrigida na medida, mas a correção não ficou aplicada.**
  - Do mesmo jeito, o "não" da regressão veio só do cachorro da missão na escada, que já era assim antes. O roteiro desfez também C, que mediu dentro de ±1,1 cm.
- **Fotos:** as 5 foram tiradas a 3,8–4,6 m com o bicho em **0–2 % do quadro** (regra: ≥ 15 %). Ficam FORA da regra: o enquadramento do `olhar` (jogador entre a câmera e o bicho, câmera a 1,4 m atrás) não chega perto o bastante de bichos de 0,3–0,6 m.
- **Observado fora do pedido e não corrigido:** o teleporte para (36; 4; 5) no início do Play não pegou. O jogador ficou em (4,0; 0,2; 56,5), e os censos da "Vila" foram em volta desse ponto. Isso não mudou os bichos medidos (os mesmos 61–63).

**Para fechar o pedido 9 falta (na próxima vaga, ~15 min):**
- reaplicar A+B+C com o critério certo (pedra: dentro de objeto = 0 e contato ≥ −8 mm), porque a medida deles passou;
- corrigir o `Demo.Cachorro` na escada (degrau sob as patas);
- tirar as fotos com a câmera junto do bicho.

## VAGA 25/11 (≤ 20 min, só o pedido 9: bichos): `tools/pedidos_2026-11-23/p09_animais_flutuando/vaga3.sh`
**Física única hoje, só os animais (3 linhas):**
1. **Usam `ChaoMundo`/`ApoioNoChao`:** capivara, quati, tatu, gambá, onça (`BichoMata`), cão de rua (`CaoDeRua`), gato (`Gato`), galinha (`Galinha`), cachorro da missão (`Demo.Cachorro`) e cão do dono (`CaoDoDono`). Commit `fe025aeaa`.
2. **Os dois que faltavam já estão preparados** (`aplicar_bichos_extra.py`, 25/11 13:0x). O controle de qualidade reprovou deixá-los de fora.
   - **`GatoMissao`:** passa a ter `ApoioNoChao` no modelo, e o raio próprio do passo (0,5/0,7 m) vira `ChaoMundo.Medir`. O movimento não muda.
   - **`CaoAtras`:** o `LateUpdate` de assentar e os campos dele foram APAGADOS. O `ApoioNoChao` do cão já mandava no visual; o código estava morto.
   - O aplicador tem âncora única, confere o md5 da fonte, guarda cópia em `antes/*_2026-11-25_1301.cs` e tem `--desfazer`.
   - A compilação a seco do disco de agora + o patch2 do P04 + todos os patches do P09 deu **0 erros**.
   - P01 (`aplicar_causa`/`aplicar_pes`) e os patches 3 e 4 do P04 já estão no disco ou mudaram de âncora desde ontem: reaplicá-los duplicava membros. Por isso a combinação válida hoje é o disco + o patch2 do P04 + P09.
3. **Com isso, TODOS os animais do código usam a física única.** A medida é o setor curto **S7** da `rodada2.sh`:
   - o gato da diária posto como o `JogoDiarias.MontarGato` põe, fugindo e depois seguindo o jogador;
   - o cão de rua mais perto em `CaoAtras.PerseguirJogador`, com o jogador correndo;
   - censo ±8 mm e fotos de perto;
   - reprovado COM medida, desfaz sozinho.

**A vaga aplica:**
- (A) NavMesh da Vila refeito no modo leve com as `Pedras_lago` NÃO andáveis;
- (B) `ApoioNoChao` com a barriga que não entra no que está embaixo do corpo.
- Cada uma tem cópia em `vaga3_antes/` e se desfaz sozinha se a compilação der erro ou se a pedra for reprovada COM medida.

**A vaga prova, num Play só** (editor recém-aberto; ≥ 9 GB livres; guarda aos 6,5 GB, 1 nova tentativa):
- `[Cidade] derivados em dia`; setor pronto (chão por raio até 150 s, tela de carga fora, diálogo fechado, cartão fora); conferência nos primeiros 60 s (há bicho a 90 m).
- **Vila:** 2 censos de regressão de cães, gatos e galinhas (±8 mm); o cão na `Escada_1462` andando e correndo (mínimo por passada ≤ 8 mm).
- **Margem do lago:** 2 censos de capivara × pedra (DENTRO DE OBJETO = 0; contato ≥ −1 mm e ≤ 8 mm).
- **Fotos de perto** de cão, gato, galinha e capivara junto das pedras, a 2–4 m, com o bicho em ≥ 15% do quadro (medido na foto).
- "MEDIU n" em cada item. Item sem medida não aprova nem desfaz. Commit só pelos meus caminhos; `QualitySettings.asset` restaurado.

## ORDEM 24/11 17:20 (sem Unity): rodada à prova de queda, combinação com o P04, física única
**O que mudou:**
- `rodada2.sh` novo, com:
  - retomada por `estado/*.ok`;
  - save e QualitySettings devolvidos ao começar;
  - vigia da memória LIVRE a cada 5 s, que sai do Play abaixo de 6,5 GB;
  - editor reiniciado entre setores, setores de ≤ 10 min e commit por caminho no fim de cada setor;
  - modo leve `p09_play_leve.cs`: o trânsito sai sempre; a multidão sai só no setor de bichos.
- **Combinação com o P04:** apliquei numa cópia, em sequência, os patches 2, 3 e 4 do P04 e depois o `aplicar_volta2.py` do P09. O Assembly-CSharp inteiro compilou a seco com **0 erros**; os 4 scripts de editor também.
  - O patch2 do P04 já mede a sola das pessoas na malha (`MedirSolaNaMalha`).
  - A minha versão (`ChaoMundo.SolaNaMalha` + o trecho no `PesNoChaoNpc`) foi RETIRADA para não duplicar. O P09 aplica só o `ApoioNoChao` (barriga × pedra) e o NavMesh.
- Plano: `tools/pedidos_2026-11-23/p09_animais_flutuando/PLANO_RODADA_2.md`. São 5 setores de Play + 1 passo fora, ~50 min.

**Física única (pedido do Eduardo): quem usa e quem ainda tem o próprio chão**
1. **Usam `ChaoMundo` + `ApoioNoChao`:** capivara, quati, tatu, gambá, onça (`BichoMata`), cão de rua (`CaoDeRua`), gato, galinha, cachorro da missão (`Demo.Cachorro`) e cão do dono (`CaoDoDono`).
2. **Pessoas** (moradores, empinadores, multidão Genies, `PesNoChaoNpc`): usam a MESMA máscara de chão (`ChaoMundo.Mascara`), mas o raio é o deles (`ChaoSemMovel`, que pula banco, mesa e lixeira) e a sola agora é medida na malha pelo patch2 do P04.
3. **Jogador** (`Jogador.cs`, 3 raios para baixo + CharacterController; `PesNoChao.cs` nos pés): chão próprio, máscara `Tri.MascaraCenario`.
4. **Skate e bike** (`Skate.cs` 2 raios, `Bicicleta.cs` 1 raio): chão próprio, com regras de roda e rampa.
5. **Trânsito** (`TrafegoCidade`: raios de 200 m na faixa e de 6 m e 1,6 m por roda/carro): chão próprio.
6. **Para unificar:** passar os raios do jogador, do skate, da bike e do trânsito para `ChaoMundo.Medir` (mesma máscara, mesmo "colisor mais alto", mesma tolerância de 8 mm). Cada um mantém a sua física de movimento (CharacterController, rodas); só a pergunta "onde está o chão" vira uma só.
7. **Donos desses arquivos:** jogador e pés (P04/T21), skate e bike (P01), trânsito (P06). Não mexi agora. A troca é 1 linha por raio, e eu faço quando cada um liberar o arquivo pela `.trava_codigo`.
8. **Pessoas, para fechar:** o `PesNoChaoNpc` pode chamar `ChaoMundo.Medir(p, transform, out y, …, acima)` dentro do `ChaoSemMovel`, mantendo o filtro de móvel. Combinado no `API_CHAOMUNDO.md`; o arquivo é do P04.

## PÓS-QUEDA 24/11 15:40 (sem Unity; ordem `ORDEM_POS_QUEDA_24-11_1550.md`)
**Integridade: ok.**
- Os 14 arquivos do P09 no Assets têm tamanho normal e terminam inteiros (`}` / dados).
- `ChaoMundo.cs`, `ApoioNoChao.cs` e os 2 NavMesh são idênticos (`cmp`) às cópias em `tools/.../novo` e `nav_novo`. Os `.meta` estão presentes.
- A compilação a seco do Assembly-CSharp inteiro deu 0 erros. Os 3 scripts de editor (`p09_censo`, `p09_nav_vila`, `p09_pontos_bichos`) também.

**Commit `fe025aeaa`** (sem push): só o que é do P09 e já foi provado com os bichos.
- `ChaoMundo`, `ApoioNoChao`, `BichoMata`, `AnimaisCidade`, `GalinhasMundo`, `GatosMundo`, `Cachorro`, `PovoarCidade`, os NavMesh da Vila e da Praça do Vento, os pontos de gatos e galinhas, as ferramentas, as medidas e as fotos.
- `PesNoChaoNpc.cs` e `CaoDoDono.cs` entraram só com as linhas do P09: foi montada a versão do commit + o meu patch, sem pegar o resto.
  - As mudanças do P04/T29 nesses dois arquivos (150 linhas no `PesNoChaoNpc`, o `vReal` no `CaoDoDono`) **continuam fora do commit**, como " M" no disco.

**Adiantado e compilado a seco (0 erros), sem gravar no Assets:**
1. **Pessoas:** separei pelo censo gravado o que é erro de medida e o que é defeito.
   - **Erro de medida (raio do censo partindo de 1 m):**
     - "Vendedor da Reelo Skate" Vila −0,910 e Laje −0,907: o raio pegou o tampo do balcão (`Collider_Loja_Balcao_Caixa`, 1,08 m) acima do pé.
     - Agora o censo parte de 0,30 m e TESTA se o pé está DENTRO do colisor (caixa, convexo). Se estiver, é objeto sólido e se corrige.
   - **Sentado com os pés pendurados:** "Morador sentado" +0,22. O contato agora é o corpo todo (o quadril no assento).
   - **Defeito real e constante:** empinadores e moradores com o calçado 1,1–1,8 cm DENTRO do chão (em todos os setores). A sola anatômica (3,5 % da perna) é menor que a do calçado do Genies.
     - Correção: `ChaoMundo.SolaNaMalha`, a sola medida na malha vestida, ligada no `PesNoChaoNpc.Calibrar` por `aplicar_volta2.py`, em 2 trechos pontuais combinados no `API_CHAOMUNDO.md`.
   - **Só o Play decide:** os picos de +2,5 a +7 cm de pedestres andando (Morador 04, Jovem descolado, Pedestre apressado) e o +15 cm na `Escada_1461`.
     - O censo agora grava o clipe, a agenda, o assento, o `Residuo` dos pés e se o Animator está desligado (LOD).
2. **Capivara × pedra:**
   - NavMesh: as `Pedras_lago` ficam NÃO andáveis. O refazer foi reescrito em modo leve: só o bairro, voxel 0,15, sem malha de altura (25 min → 5 s), em uma chamada que volta para a Abertura.
   - `ApoioNoChao`: baixar o corpo pelas patas nunca põe a barriga dentro do que estiver mais alto embaixo do corpo. A folga da barriga é medida na pose de repouso.
3. **Cão em escada e rampa:** comando `seguir` (em todo quadro, mínimo por passada de 0,5 s) e o lugar exato (`Escada_1462`, −2,7; 5,5; 9,1).
4. **"Antes" de Laje Nova e Arena:** medidos pelo NavMesh deles, na mesma chamada do refazer da Vila (`rodada Vila LajeNova Arena`).

**Só o Play resolve:** os pés das pessoas (tirar a prova e corrigir os casos de andar e escada), a capivara junto da pedra, o cão na escada, as fotos das pessoas e dos setores, e o team-qa.
**Plano da rodada:** `tools/pedidos_2026-11-23/p09_animais_flutuando/PLANO_RODADA_2.md`. São 6 setores, um por vez, ~50 min de Unity, reiniciando aos 7 GB.

## ESTADO 24/11 ~14:10 — REPROVADO pelo controle de qualidade; 2ª volta na fila (última linha)
O que a 1ª rodada (10:20–13:50) NÃO fechou, e vai na 2ª volta:
1. **Pessoas** (moradores, empinadores, pedestres, multidão) na mesma física de chão. Na S3 final ainda há picos de +19,6 cm e enterrados até −91 cm.
   - Antes de mexer, a medida foi corrigida. O raio do censo partia de 1 m acima do ponto e pegava o ASSENTO por cima do pé de quem senta: falso "enterrado" de −0,4 a −0,9 m. Agora parte de 0,30 m.
   - O contato também passou a olhar o corpo todo: quem senta no muro apoia o quadril, não o pé.
   - O censo agora registra o clipe, a agenda, se a pessoa está suspensa no assento, o `Residuo` do `PesNoChaoNpc` e se o Animator está desligado pelo LOD.
   - Com isso dá para separar o defeito real (corrigir a altura no `PesNoChaoNpc`/`ChaoMundo`, junto com o P04 pela `.trava_codigo`) do que é sentar ou subir em escada.
2. **Capivara × pedra da margem** (um caso a −17,5 cm, dentro da pedra). Conserto pronto: `p09_nav_vila.cs assar Vila` marca as `Pedras_lago` como NÃO andáveis no NavMesh. Prova: várias medidas na margem com ≤ 1 mm.
3. **Cão na escada (15 cm, correndo):** o novo comando `seguir` mede um bicho em todo quadro e o leva por escada ou rampa andando e correndo.
   - Separa o voo do galope do flutuar: o mínimo da folga em cada janela de 0,5 s (uma passada) tem de ficar ≤ 8 mm.
4. **"Antes" de Laje Nova, Arena e Praça do Vento:** medir o NavMesh velho (`medir LajeNova|Arena recursos`; o da Praça do Vento de 13/11 já foi medido: 4.744 triângulos acima de 10 cm). Os pontos velhos de gatos e galinhas também já foram medidos: 4 de 16 dentro de colisor ou embaixo de teto.
5. Fotos das pessoas e dos outros setores. Depois, `team-qa` de novo só sem defeito aberto.

**Correção do que eu disse:** não é verdade que "todos ficaram a ≤ 10 mm em todos os setores".
- Os **bichos** ficaram a ≤ 10 mm nas medidas finais de S1 a S6, menos a capivara na pedra (−17,5 cm, 1 vez) e o cão correndo na escada (15 cm).
- As **pessoas** não foram corrigidas: S3 final com folga máxima de 0,196 m.

**Gravação sem trava das 11:11 (não foi minha; informada pelo coordenador):**
- A outra sessão (pipa-verse-74) gravou por engano, sem a trava, entre ~11:11 e 11:12, `Scripts/Pipa.cs`, `Scripts/CaudaFisica.cs` e `Scripts/PipaParede.cs`, e desfez 1 minuto depois.
- Prova de que voltou: o md5 no disco agora é `0ba02eacba5d93877cc348c128f3c556`, `f93e3085d8fc8dc0fdf36a1a0d1e83a5` e `c0c8a6af70e77946194fe64cfb4081a5`, igual aos de antes informados.
- O meu Play não recarregou: o `Editor.log` não tem `ReloadAssembly` nem `error CS` entre 11:11 e 11:13, e `so_play` deu `play=True`. As medidas e fotos desse intervalo valem.
- Ao sair do Play, o Unity recompilou esses scripts com 0 erros, antes de eu aplicar o patch.

## RESULTADO DA 1ª RODADA 24/11 (10:20–13:50) — bichos

### Causa
- **Capivara e os outros bichos da mata, e o cachorro da missão:** a altura vinha só do NavMesh, sem nenhum raio no chão.
  - Medi o NavMesh da Vila carregado no Play (Recursos, de 11/11, antes da O12) na altura que o agente usa:
    - 2.387 triângulos ficam mais de 10 cm acima do chão real;
    - na mata e na margem do lago, 725 de 1.313 (55%), com até 48 cm.
  - O NavMesh da Praça do Vento (13/11) tem 4.744 triângulos acima de 10 cm; na pista de skate chega a 2,1 m.
  - Mesmo refeito hoje, o NavMesh da Vila ainda tem 23% dos triângulos da mata acima de 10 cm (pedras e margem).
  - Conclusão: o NavMesh não pode dar a altura de ninguém.
- **Cães de rua, gatos e galinhas:** raios curtos (até 0,8 m), e o gato e a galinha só conferiam o chão andando.
- **Na Vila e na Praça do Vento ficavam dois NavMesh sobrepostos.** O `PovoarCidade` procurava o nome `NavMesh_Vila`, mas o arquivo grava o nome `Vila`.
- **4 dos 16 pontos de gatos e galinhas** (de 08/10) caíam dentro de um colisor ou embaixo de teto, por causa da troca das casas.

### Conserto (uma física de chão para todos)
- **`ChaoMundo`:** a regra única.
  - Chão real = o colisor mais alto do cenário, de 1 m acima a 40 m abaixo.
  - Gravidade de 9,81 m/s², tolerância de 8 mm, inclinação de até 30°.
- **`ApoioNoChao`:** um componente em cada bicho.
  - Põe o corpo visível no chão real e o inclina com a rampa.
  - A **pata mais baixa** encosta na malha do chão embaixo dela.
  - A sola de cada pata é medida uma vez na própria malha. Ficam só as pontas (dedos); o osso da canela, pai dos dedos, sai.
  - Parado, a pata só pode subir o corpo, nunca baixar. Assim o bicho deitado não entra no chão.
  - Funciona parado e em LOD, e espera o setor carregar quando não há chão embaixo.
- **Ligado a todos os bichos:**
  - capivara, quati, tatu, gambá e onça (`BichoMata`);
  - cão de rua (`CaoDeRua`; o raio antigo foi APAGADO);
  - gato, galinha, cachorro da missão e cão do dono.
  - As pessoas usam a mesma máscara de chão no `PesNoChaoNpc`.
- **NavMesh:**
  - `Vila.asset` e `PracaVento.asset` foram refeitos com a cena de hoje: voxel 0,12, malha de altura, pista, faixa, prédios e casas.
    - Vila: mata acima de 10 cm caiu de 725 para 337 triângulos;
    - Praça do Vento: acima de 10 cm caiu de 4.744 para 734.
  - O `PovoarCidade` agora aceita o nome `Vila`/`PracaVento` e tira o NavMesh da cena: fica um só.
- **Pontos:** `gatos_pontos.json` e `galinhas_pontos.json` refeitos. Os 4 pontos ruins foram para o lugar aberto mais perto (0,5–1,5 m).

### Medidas: censo no Play
- **Antes:** pelo ponto mais baixo da malha.
- **Final:** pelo ponto da malha mais perto do chão embaixo dele. Assim, no morro, a pata de baixo no ar não conta como a pata apoiada.
- Tudo a até 90 m do jogador.

| Setor | Antes (folga máx; quantos > 2 cm) | Final (máx / mín) |
|---|---|---|
| S1 margem do lago (capivara, tatu, gambá) | capivaras 9,2 cm (2/2), tatu 10,4 cm | capivara 0,9 / 0,0 cm; tatu 0,0; gambá 0,0 |
| S2 mata (quati, capivara, gambá) | quatis até 38,9 cm (5/5), tatu 28,6 cm | quatis 0,4 / −0,2 cm; capivara 0,1; gambá 0,3 / −0,3 |
| S3 lajes da Vila (gatos, galinhas, cães) | cachorro da missão 11,7 cm; cães de rua 6,9 cm; galinhas 3,0 cm | galinhas 0,2 / −0,5 cm; gatos 0,5 / 0,0; cão de rua 0,0 |
| S4 Laje Nova (galinhas, gato) | (não medido antes: memória) | galinhas 0,3 / 0,0; gato 0,0 |
| S5 Arena (cão do dono, cão de rua) | (não medido antes: memória) | 0,0 / 0,0 |
| S6 Praça do Vento (cão do dono, cão de rua) | (não medido antes: memória) | 0,2 / −0,7 cm |

- A medida de antes também traz `raiz − chão` = 5–20 cm, que é o bicho inteiro no ar.
- Arquivos: `tools/pedidos_2026-11-23/p09_animais_flutuando/medidas/antes_*.txt`, `final_*.txt` e `fim_*.txt`.

**O que ainda passou de 10 mm (relato honesto):**
1. Uma vez, uma capivara **andando** passou por dentro de uma pedra da margem (`Pedras_lago`): um vértice ficou 17,5 cm dentro da pedra.
   - É colisão (objeto sólido), não chão: o NavMesh deixa o bicho passar por cima e por dentro das pedras baixas.
   - Não se repetiu nas 3 medidas seguintes do mesmo lugar. Fica como próximo passo: pedras da margem não andáveis para bicho.
2. **Cão correndo (galope):** há quadros com as quatro patas no ar, que é a fase de voo natural do galope. Numa escada houve 15 cm entre degraus.
   - Andando e parado, todos os cães ficaram em 0.
3. **Pessoas** (moradores/empinadores, P04): a mesma medida mostra 5–9 em 26 moradores com picos de 6–22 cm e enterrados até −17 cm (S3).
   - Isso fica com o P04 (PesNoChaoNpc). Ele já usa a mesma máscara do `ChaoMundo`.

### Fotos
Pasta `production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/`. Câmera do jogo, com as telas de teste escondidas.
- `capivara_antes_longe.png` / `capivara_antes_perto.png`: o mesmo lugar e o mesmo enquadramento da foto dele (muro marrom, rua com postes). Capivara 9 cm no ar, sombra solta.
- `capivara_depois_longe.png` / `capivara_depois_perto.png`: a mesma capivara no mesmo ponto, com a pata e a sombra no chão.
- `galinha_depois_perto.png`, `gato_depois_perto.png`, `cao_rua_depois_perto.png`.

### Arquivos alterados (Assets, com as travas)
- **Novos:** `Scripts/Mundo/ChaoMundo.cs`, `Scripts/Mundo/ApoioNoChao.cs`.
- **Editados (pontuais, marca `23/11/2026 (P09)`):**
  - `Animais/BichoMata.cs`, `Animais/AnimaisCidade.cs` (o `LateUpdate` antigo do cão foi apagado), `Animais/GalinhasMundo.cs`, `Animais/GatosMundo.cs`;
  - `Demo/Cachorro.cs`, `Mundo/PovoarArena/CaoDoDono.cs`, `Avatar/PesNoChaoNpc.cs` (só a máscara), `Mundo/PovoarCidade.cs` (o nome do NavMesh).
- **Dados:**
  - `Resources/NavMeshBairros/Vila.asset` e `PracaVento.asset` (refeitos);
  - `Resources/Animais/gatos_pontos.json` e `galinhas_pontos.json`.
- **Cópias de antes:** `tools/pedidos_2026-11-23/p09_animais_flutuando/antes/`. Ali estão:
  - os NavMesh originais `Vila_original_11-11.asset` (recuperado de `PipaVerse-Web`, porque **o Vila.asset nunca foi commitado**) e `PracaVento_original_13-11.asset`;
  - os JSON originais.
- Compilado sem nenhum `error CS`.
- Save do Eduardo devolvido idêntico (`cmp`, md5 5e2f…).
- `QualitySettings.asset` voltou com `git checkout`.
- Outras mudanças no ProjectSettings (NavMeshAreas, ProjectSettings, Timeline, VersionControl) já estavam lá antes da minha rodada; não mexi.

### Conferência `team-qa`
Modo solo, `team.size` individual. Nenhum agente foi chamado; apliquei as regras de veredito da skill.
- Toda a entrega teve evidência executada: censo e fotos no Play.
- O defeito pedido (bicho flutuando) passou em todos os setores.
- Ficam abertos, como S3:
  - a colisão de bicho com pedra baixa da margem (1 caso);
  - os pés das pessoas (P04).
- Veredito da 1ª rodada: "aprovado com condições". **REVOGADO:** o pedido proíbe qualquer coisa flutuando, e o controle de qualidade reprovou. O `team-qa` roda de novo só sem defeito aberto.

**Estado: PARCIAL. Estou parado na fila do Unity, em 10º lugar** (às 23/11, depois da P05 e antes da P08).
Tudo o que dava para fazer sem o Unity está pronto: a causa no código, o serviço único, o script de aplicação já conferido em ensaio, o censo e a rodada.
Ainda **não houve Play, nem aplicação em Assets, nem medida, nem foto**. Nada foi gravado em `PipaVerse-Unity63/Assets`.

## Registro do defeito (skill `bug-report`)
- **Título:** bichos parados flutuando acima do chão (capivara na grama, com a sombra longe embaixo).
- **Severidade:** S2-Major. **Prioridade:** P1. **Regressão:** sim (veja a causa). **Frequência:** sempre que o bicho nasce ou para onde o chão não bate com a altura que ele usa.
- **Onde:** ReeloCity, na Vila (margem do lago e mata do morro sul, onde nascem capivara, quati, tatu, gambá e onça), nas lajes da Vila e da Laje Nova (gatos e galinhas) e nas ruas (cães).
- **Esperado:** pata ou pé na malha do chão a no máximo 8 mm, parado ou andando, perto ou longe.
- **Atual:** o corpo fica na altura do NavMesh ou do ponto de nascimento, e não na do chão real.

## Quem move bichos e pessoas, e como cada um acha o chão (skill `engineering:debug`: isolar)
| Sistema | Arquivo | Como acha a altura | Defeito |
|---|---|---|---|
| Bichos da mata: capivara, quati, tatu, gambá, onça | `Animais/BichoMata.cs`, `FaunaMata.cs` | **Só o NavMesh** (`NavMeshAgent`, `baseOffset 0`). Não há raio nenhum. | Fica onde o NavMesh está. Se o NavMesh está acima da grama, flutua. **Este é o da foto.** |
| Cachorro da missão | `Demo/Cachorro.cs` | **Só o NavMesh**. Fora dele (`AndarSemNavMesh`), anda com o Y congelado. | Igual ao de cima. |
| Cães de rua | `Animais/AnimaisCidade.cs` (`CaoDeRua`) | NavMesh na raiz e o visual ajustado por raio, de **0,6 m acima a 0,8 m abaixo**. | Se o chão estiver a mais de 0,8 m do NavMesh, ou o colisor ainda não tiver carregado, o raio erra e o cão fica na altura do NavMesh. |
| Gatos | `Animais/GatosMundo.cs` | Ponto do JSON de 08/10 e raio de **0,5 m acima a 0,7 m abaixo**, **só andando**. | **Parado, nunca confere o chão.** Os pontos da Vila (y 3,03, em lajes) são de antes da troca das casas da Vila (O12I). |
| Galinhas | `Animais/GalinhasMundo.cs` | Igual aos gatos. | Igual aos gatos. |
| Moradores, empinadores, multidão Genies | `Avatar/PesNoChaoNpc.cs` (motor: NavMesh/CharacterController) | Raio por pé, de 1,2 m acima a 60 m abaixo, no chão real e em todo quadro. | É o único que já seguia o chão real. Continua independente do LOD desde 08/10. |
| Multidão VAT | `Mundo/MultidaoCidade.cs` | — | Desligada (`Ativo = false`). |
| FaunaCidade (boids) | — | — | Não existe mais no código (busca por `class FaunaCidade`, boid e pássaro: nada). |

## Causa
**A altura de cada bicho vinha de uma fonte diferente, e nenhuma delas era o chão real conferido sempre.**
1. **Capivara e os outros bichos da mata, e o cachorro da missão: só o NavMesh.**
   - O NavMesh da Vila (`Resources/NavMeshBairros/Vila.asset`) foi assado em **11/11 às 11:27**.
   - Depois disso a O12 mexeu no cenário da Vila: O12A colisores (13/11), O12H árvores e arbustos low poly com 50 árvores tiradas (13/11), O12I com 278 casas da Vila trocadas (13/11) e O12J colisão de ruas e calçadas (15–16/11).
   - Os outros bairros foram reassados em 16/11 às 06:27, depois da O12J. **A Vila e a Praça do Vento (13/11) não foram.**
   - O NavMesh passa por cima de objeto baixo (subida de até 0,4 m). Onde havia arbusto, pedra ou caixa de colisão em 11/11, o NavMesh guarda esse "degrau fantasma".
   - O bicho, que só usa o NavMesh, fica em cima do que não existe mais. A mata e a margem do lago, onde nascem os bichos, ficam inteiras dentro da Vila (x −200..200, z −280..−140).
2. **Gatos e galinhas parados nunca reconferem o chão**, e o raio deles só alcança 0,7 m para baixo.
   - Os pontos da Vila, a y 3,03 nas lajes, são de 08/10. As casas da Vila foram trocadas pela O12I.
   - Onde a laje nova está mais baixa, ou não existe, o raio erra e o bicho fica parado no ar.
3. **Setores (O12F).** O colisor das peças pequenas do chão só existe com a célula perto carregada.
   - Um bicho que nasce ou para antes de a célula carregar não acha chão.
   - Nenhum desses sistemas tentava de novo.

O código dos bichos não mudou na O12 (`git log -p`: só o cão que sai do NavMesh e a velocidade do cachorro). **O que mudou foi o chão, e os bichos não o conferiam.**
Os números (NavMesh × chão real × malha de cada bicho) só o censo no Play confirma. A rodada está pronta (veja abaixo).

## Conserto: uma física de apoio no chão para o mundo todo (skill `3d-games`: filtro por camada, raio no chão real, LOD nunca congela)
Preparado em `tools/pedidos_2026-11-23/p09_animais_flutuando/novo/`. Entra em Assets só na minha vez.
- **`Scripts/Mundo/ChaoMundo.cs`** (classe estática): a regra única.
  - **Chão** = o colisor mais alto do cenário, de 1 m acima a 40 m abaixo. Ficam de fora moradores, jogador, pipa, panorama, a malha só da câmera, o corpo físico do GTA4 (camada 13), os gatilhos e o próprio corpo.
  - **Gravidade** 9,81 m/s² para quem está no ar. Apoiado, desce colado em rampa e meio-fio (até 0,25 m por quadro). Abaixo do chão, sobe na hora.
  - **Tolerância** 8 mm (LEI) e inclinação de no máximo 20°.
  - **Contadores** de raios e de pontos sem chão, para o censo.
- **`Scripts/Mundo/ApoioNoChao.cs`** (um MonoBehaviour no arquivo):
  - Põe o modelo visível do bicho no chão real e o inclina com a rampa, com raios na frente e atrás.
  - Roda **também parado**: refaz o raio a cada 15 quadros ou quando o bicho anda 1 cm. **Não depende do Animator nem do LOD.**
  - Sem colisor embaixo (setor não carregado), espera e tenta de novo.
  - A raiz continua com quem a move (NavMesh ou o passeio próprio do bicho). A altura passa a vir sempre do chão.
- **`aplicar.py`**: edições pontuais que releem cada arquivo do disco e exigem exatamente 1 ocorrência de cada trecho. Se algum trecho não bater, não grava nada. **O ensaio (`--ensaio`) passou nos 6 arquivos.**
  - `BichoMata`: liga o ApoioNoChao, com o comprimento do corpo medido pelos renderizadores.
  - `CaoDeRua`: liga o ApoioNoChao e **apaga** o `LateUpdate` antigo do raio de 0,6/0,8 m e os campos dele (LEI: o que foi substituído é apagado).
  - `Galinha` e `Gato`: o `Assentar` passa a usar `ChaoMundo.Medir` (raio longo), e o ApoioNoChao segura o visual também parado.
  - `Demo.Cachorro`: liga o ApoioNoChao.
  - `PesNoChaoNpc`: a máscara do chão dos pés passa a ser `ChaoMundo.Mascara`. É o mesmo valor, agora vindo da física única.
- **Pessoas:** já tinham o pé no chão real (PesNoChaoNpc). Passam a usar a mesma máscara.
  - O censo mede pessoas e bichos juntos. Se aparecer pessoa acima de 2 cm, o conserto entra no mesmo serviço.
- **Coordenação com a P04:** `Cachorro.cs`, `AnimaisCidade.cs` e `PesNoChaoNpc.cs` também estão na lista de cópias da P04.
  - Minhas edições são pontuais e não tocam no que a P04 investiga (animação, LOD, assentos).
  - Na minha vez, pego a `.trava_codigo`, rodo o `aplicar.py` de novo (ele relê o disco) e só gravo se todos os trechos baterem.
- **NavMesh da Vila:** se o censo mostrar a raiz do NavMesh muito longe do chão (raiz − chão alto), o caminho também está errado (o bicho anda por onde não há chão).
  - Nesse caso, reasso a Vila e a Praça do Vento com `NavMeshBairros.Assar("Vila,PracaVento")`, que é o mesmo gerador de 16/11 dos outros bairros.
  - Gatos e galinhas: se o censo mostrar pontos da Vila sem laje embaixo, regenero os pontos pela cena de hoje, em vez de deixá-los cair para dentro de casa.

## Pronto para a minha vez no Unity
- **Censo** `tools/ue/rs/p09_censo.cs` (só leitura). A cada 0,25 s mede até 40 seres a até 90 m, cada um no máximo 1 vez por segundo:
  - `FOLGA` = o ponto mais baixo da **malha** (BakeMesh) menos o **chão real** logo embaixo dele;
  - `raiz − chão`, `raiz − NavMesh`, o nome do colisor do chão e a fase (parado, deitado...);
  - por tipo: folga máxima e mínima, quantos ficam acima de 2 cm e de 8 mm, quantos estão enterrados e quantos estão sem chão; e os 25 piores.
  - Comandos: `medir`, `ler`, `tp`, `hora`, `foto`, `lista`.
- **Rodada** `tools/pedidos_2026-11-23/p09_animais_flutuando/rodada.sh` (`entrar`, `censo <tag> <seg>`, `arg`, `sair`). Copia o save do Eduardo antes e confere o md5 depois.
- **Roteiro (por setores, nunca a cidade inteira):**
  1. Censo ANTES:
     - margem do lago às 18h30 (capivaras), por volta de (−60, 0, −200);
     - mata às 10h (quati) e às 21h (tatu, gambá, onça), por volta de (80, 8, −210);
     - lajes da Vila (gatos e galinhas), por volta de (36, 3, 5);
     - Laje Nova, por volta de (0, 0, 330);
     - ruas da Vila (cães);
     - Praça do Vento (pessoas).
  2. Aplicar com as travas, fora do Play, e compilar.
  3. O mesmo censo DEPOIS.
  4. Fotos de perto e como o jogador vê, a partir de terceira pessoa, em `production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/`.
- **Cópias de antes:** `tools/pedidos_2026-11-23/p09_animais_flutuando/antes/` (7 arquivos e `md5.txt`).

## Atualização (pedido do coordenador, sem Unity): causa nova do NavMesh, conferida nos arquivos
**No Play, a Vila e a Praça do Vento têm DOIS NavMesh sobrepostos.**
- O `PovoarCidade.CarregarNavMesh` carrega `Resources/NavMeshBairros/*` e só tira o NavMesh da cena quando acha `nomes.Contains("NavMesh_Vila")` ou `nomes.Contains("NavMesh_PracaVento")`.
- Só que o `AssetDatabase.CreateAsset` dá ao NavMeshData o **nome do arquivo**. Li o nome dentro dos `.asset` no offset 6156: `Vila`, `PracaVento`, `Centro`. Já o da cena se chama `NavMesh_ReeloCity_Novo`.
- A condição nunca vale. Ficam ativos ao mesmo tempo:
  - o NavMesh da **cena**, refeito em 16/11 pelo o12l_nav2, com as casas não andáveis e já com a O12;
  - o dos **Recursos**: **Vila de 11/11 e PracaVento de 13/11, de antes da O12**.
- O bicho nasce no `NavMesh.SamplePosition(ponto + 0,5 m)`, que escolhe o ponto **mais perto do ponto erguido**, ou seja, a superfície de cima. Onde o NavMesh velho passa por cima do que a O12 tirou (arbusto, pedra, caixa de colisão, miolo de casa), o bicho fica no ar.
  - O o12l já tinha medido 635 construções da Vila com NavMesh por dentro no NavMesh velho.

**Pronto para a vez do P09** (nada em Assets):
- `tools/ue/rs/p09_nav_vila.cs`:
  - `medir <Vila|PracaVento> <cena|recursos>`: só lê, fora do Play. Carrega só aquele NavMesh e mede triângulo por triângulo a altura acima do chão real. Dá o resumo da região dos bichos e os 40 piores.
  - `assar <Vila|PracaVento>`: refaz o `.asset` dos Recursos com a cena de hoje. Junta as duas receitas que valem:
    - de `NavMeshBairros.Assar`: áreas Rua e Faixa, cobertura fora, voxel 0,15 na Vila e 0,2 na PracaVento, tile 256;
    - do o12l_nav2 de 16/11: prédios LP_ e miolo das casas não andáveis.
  - Guarda cópia de antes em `antes/nav/` e exige a trava.
- `aplicar.py --nav`: corrige a condição do `PovoarCidade` para aceitar `Vila` e `PracaVento`. Assim só fica o NavMesh dos Recursos refeito. **Só se aplica DEPOIS do `assar`.**
- Ordem na vez:
  1. `medir` cena e recursos (antes);
  2. `assar` Vila e PracaVento;
  3. `medir` recursos (depois);
  4. `aplicar.py` + `aplicar.py --nav`;
  5. compilar;
  6. censo no Play.

**Conferências sem Unity:**
- `aplicar.py --ensaio` passa contra o disco de agora. O `PesNoChaoNpc.cs` mudou às 11:00 (T29); a âncora continua igual e a cópia de antes foi renovada.
- `compilar_seco.py` compila **o Assembly-CSharp inteiro** com o patch e o `--nav`, pelo csc do Unity 6000.3.25f1 e o .rsp do Bee de hoje (14:54): **0 erros**. O único aviso (CS0219, `nd`) já existia no PovoarCidade.
- `p09_censo.cs` e `p09_nav_vila.cs` compilam a seco contra essa dll: 0 erros.
- O `aplicar.py` agora:
  - corta só o método `LateUpdate` do cão, pelas chaves casadas, sem levar o que a P04 puser depois;
  - não aplica duas vezes (marca `23/11/2026 (P09)`);
  - aceita `--fonte` parcial, para testar por cima do patch da P04: ensaio com o `Cachorro.cs` alterado passou;
  - aceita `--copia`, e recusa gravar no Assets sem a trava.
- Interface para a P04: `tools/pedidos_2026-11-23/p09_animais_flutuando/API_CHAOMUNDO.md`.

## Atualização 2 (coordenador, sem Unity)
**(1) Falha do nome nos outros bairros, conferida pelo disco.** O nome guardado fica nos bytes do `.asset`, offset 6156. O código espera `NavMesh_<bairro>`.

| NavMesh | Nome guardado | Nome esperado | Data | Superfície da cena por cima? |
|---|---|---|---|---|
| Resources/Vila | `Vila` | `NavMesh_Vila` | 11/11 | **Sim**: `Navegacao` (16/11). Ficam os dois. |
| Resources/PracaVento | `PracaVento` | `NavMesh_PracaVento` | 13/11 | **Sim**: `Navegacao_PracaVento` (16/11). Ficam os dois. |
| Resources/LajeNova, Centro, Arena, Parque, Praca | `LajeNova`, `Centro`, `Arena`, `Parque`, `Praca` | `NavMesh_<bairro>` (só usado na condição da Vila e da PracaVento) | 16/11 | Não |

- Das 356 cenas fora dos setores, só a `ReeloCity` (e a cópia `Gerado/Cidade/ReeloCity`, além de 4 `_Recovery`) tem `NavMeshSurface`. A Escalar Laje e as outras não têm, então a falha do nome só atinge a Vila e a Praça do Vento.
- **Outra sobreposição** (os limites dos bairros se cruzam e cada um assa a sua caixa inteira):
  - Praça (16/11) × PracaVento (13/11): 351 × 154 m = 54 mil m²;
  - Parque (16/11) × PracaVento: 28 mil m²;
  - Arena × Vila e Arena × PracaVento: faixas de 2–3 m.
- Nessas áreas também há dois NavMesh de datas diferentes. O `assar PracaVento` deixa o de lá com a cena de hoje; o `medir` mostra o que sobrar.

**(2) Pontos de gatos e galinhas.**
- Script pronto: `tools/ue/rs/p09_pontos_bichos.cs`, fora do Play, compila a seco.
  - `medir`: para cada ponto, a superfície mais perto, a folga, se há teto em cima e se o ponto está dentro de algum colisor.
  - `gerar`: leva cada ponto para a superfície aberta mais perto da altura antiga, no mesmo lugar ou num anel de até 3 m. Escreve `medidas/*_pontos_novo.json` no mesmo formato. O Resources só é trocado na minha vez.
- Medida pelo disco: os 16 pontos contra as 1.402 casas do levantamento da O12I → `medidas/pontos_x_casas_disco.txt`.
  - **2 pontos da Laje Nova ficam DENTRO da pegada de uma casa da favela, 0,40 m acima da base** (no térreo, dentro da casa): o gato preto em (−82; 12,25; 417) na CasaFavela_LN_125 e as galinhas em (44; 12,25; 373) na CasaFavela_LN_080.
  - Os 8 pontos da Vila central, a y 3,03, não caem em nenhuma CasaNova. Ficam sobre as casas originais da Vila, que não estão no levantamento; a altura da laje real delas só o `medir` no editor dá.

**(3) Por cima do patch real do P04 (`p04_npcs/patch_assentos`):**
- Apliquei o P04 numa cópia e depois o P09 por cima (`--fonte`). As âncoras conferem nos 9 arquivos.
- A compilação a seco do Assembly-CSharp inteiro, com P04 + P09 + `--nav`, deu **0 erros**.
- Entrou também o **CaoDoDono** (Arena), que tinha raio próprio de 0,8/1,2 m e o NavMesh puro:
  - o raio passou a ser `ChaoMundo.Medir`, e o cão ganhou o `ApoioNoChao`;
  - a conciliação do P04 já previa que ele usaria o `ApoioNoChao`, então ele não precisa mais mexer nisso;
  - a cópia de antes está em `antes/`.
- O censo mede também o `cao_do_dono`.

**(4) Roteiro de fotos** no enquadramento da foto dele: câmera do jogo, a ~6 m, um pouco acima, bicho parado na grama, rua com postes ao fundo. Pasta `production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando/`.
1. Hora 18:30. Ir para a margem do lago (por volta de −60, 0, −200) e rodar `lista mata_Capivara`.
2. `olhar mata_Capivara 0 6 25`: o bicho fica parado com a IA desligada, a câmera do jogo aponta para ele, e o jogador fica fora dos 4 m da fuga. Tirar a `foto capivara_antes_longe`.
3. `olhar mata_Capivara 0 2.5 25` e a `foto capivara_antes_perto` (pata × grama).
4. Repetir 2 e 3 para quati (10:00), tatu e gambá (21:00), gato e galinha (lajes da Vila e da Laje Nova), `cao_rua`, `cao_do_dono` e `cachorro_missao`.
5. Depois do conserto, as mesmas fotos com o mesmo índice e o mesmo lugar: `*_depois_longe` e `*_depois_perto`.
6. Ao lado de cada foto, a linha do censo daquele bicho (folga em mm).

## Atualização 3 (24/11 09:30, depois da queda do PC às 00:07)
**Arquivos inteiros e ainda aplicáveis.**
- Na pasta `tools/pedidos_2026-11-23/p09_animais_flutuando/` estão os dois fontes novos, os dois scripts Python (o analisador do Python abre os dois) e as medidas.
- Contra o disco de hoje:
  - `aplicar.py --ensaio` confere os 9 arquivos;
  - `--nav` confere o `PovoarCidade`;
  - `compilar_seco.py` compila o Assembly-CSharp inteiro, pelo .rsp do Bee de 23/11 às 23:08: **0 erros**;
  - `rs_seco.sh` compila os 3 scripts de editor: 0 erros.
- O que mudou no disco desde a minha cópia:
  - `CaoDoDono.cs`: o P04 trocou o passo pela velocidade real. Não toca nas minhas âncoras.
  - `PesNoChaoNpc.cs`: P04/T29. A linha `MascaraChao` está igual.
  - As cópias de antes foram renovadas hoje; as de ontem ficaram como `*_23-11*.cs`.
- Os arquivos do P01 (`Skate.cs`, `Pedalar.cs`, `RampaSuperficie.cs`, `Bicicleta.cs`) não estão no patch do P09.
- Ninguém no Assets usa `ChaoMundo` ou `ApoioNoChao` ainda (busca vazia). Não há conflito.

### Interface para o P04 usar nos pés dos NPCs (sem duplicar; o detalhe está em `API_CHAOMUNDO.md`)
- **Chão:** `ChaoMundo.Medir(ponto, donoDoCorpo, out float y, out Vector3 normal, out Collider col, acima = 1 m)`.
  - Devolve o colisor mais alto do cenário entre `ponto + acima` e `ponto − 40 m`, sem gatilhos e sem o corpo do dono.
  - A camada é `ChaoMundo.Mascara` = `Tri.MascaraCenario` sem o corpo físico (13). Devolve `false` sem colisor carregado.
  - Forma curta: `ChaoMundo.Medir(ponto, dono, out y)`.
- **Gravidade e apoio:** `ChaoMundo.Passo(ref y, ref vy, chao, dt)` cai a 9,81 m/s², desce colado até 0,25 m por quadro e sobe na hora se estiver abaixo.
- **Tolerância da LEI:** `ChaoMundo.TOLERANCIA = 0,008 m`. **Rampa:** `ChaoMundo.Limitar(normal)` limita a 20°.
- **Pés de gente:** o `PesNoChaoNpc` passa a usar `MascaraChao = ChaoMundo.Mascara`. O P04 mede o chão do pé pelo `Folga()`/`ChaoSemMovel()` que já existem (eles pulam banco e mesa) e **não** liga o `ApoioNoChao` em humanoide.
- **Bicho:** `AddComponent<ApoioNoChao>().Usar(modeloFilho, quadrupede, comprimento)`. Para o censo: `Folga`, `TemChao`, `ChaoY`.
- **Ordem na fila:** o P09 aplica antes do P04. Se o P04 quiser chamar o `ChaoMundo` no patch dele, basta aplicar depois do P09.

### Roteiro da rodada do P09 (na minha vez)
**Antes de abrir qualquer coisa:**
- RAM livre ≥ 6 GB e sem `tools/.PARAR_MEMORIA`;
- pegar a `.trava_unity` e a `.trava_codigo`, e copiar o save do Eduardo (`rodada.sh entrar` faz a cópia e o md5);
- reiniciar o Unity se passar de 8 GB.

**A. Fora do Play: NavMesh e pontos.**
1. `p09_nav_vila.cs` com `medir Vila cena`, `medir Vila recursos`, `medir PracaVento cena` e `medir PracaVento recursos`: altura do NavMesh × chão real, antes.
2. `p09_pontos_bichos.cs` `medir`: pontos de gatos e galinhas × laje real.

**B. Play ANTES, por setores, sem .cs no Assets.** Censo `p09_censo.cs` (`medir <tag> 40 90`): folga **malha × chão real** de cada bicho a até 90 m.
- **S1** Margem do lago (−60, 0, −200) às 18:30: capivaras.
- **S2** Mata (80, 8, −210) às 10:00 (quatis) e às 21:00 (tatus, gambás, onça).
- **S3** Lajes da Vila (36, 3, 5): gatos, galinhas e cães de rua.
- **S4** Laje Nova (0, 0, 330) e (−82, 12, 417): gatos, galinhas e os 2 pontos dentro de casa.
- **S5** Arena (371, 0, 49): cão do dono e moradores.
- **S6** Praça do Vento (736, 0, 151): pessoas e cães.
- Em cada setor, fotos com `olhar <tipo> 0 6 25` e `foto <bicho>_antes_longe` (como o jogador vê), depois `olhar <tipo> 0 2.5 25` e `foto <bicho>_antes_perto` (pata × chão).

**C. Sair do Play e aplicar.**
1. `p09_nav_vila.cs` `assar Vila` e `assar PracaVento`, depois `medir ... recursos` de novo.
2. `p09_pontos_bichos.cs` `gerar`, e copiar os 2 JSON para `Resources/Animais/`.
3. `python -I aplicar.py`, depois `python -I aplicar.py --nav`, e compilar.

**D. Play DEPOIS:** os mesmos setores, a mesma hora, o mesmo censo e as mesmas fotos (`*_depois_*`).
- Critério: **|pata × chão| ≤ 10 mm em todos**, sem ninguém sem chão perto do jogador.
- Defeito achado se corrige no mesmo Play: sai do Play, corrige e repete o setor.

**E. Ao sair:**
- devolver o save (`cmp` com o md5 5e2f…);
- `git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset`;
- atualizar este relatório com os números antes × depois e as fotos;
- chamar `team-qa` na conferência final;
- soltar as travas e apagar a linha P09 da fila.

## Medidas
Medidas na régua do Eduardo: pata×chão na malha, de −1 a +8 mm.
- Folga máx / mín por tipo, em mm. Os "seres > 2 cm" vêm das tabelas dos censos `medidas/p5_*`, `p6_*` e `p7_*`.
- Linha de base sem correção: `medidas/v4_base_vila.txt`.

| Tipo | Linha de base, V4 sem correção | Play 19:07 (D) | Play 19:29 (C fora; D2/E/G medidas) | Play 19:45 (C+F) | Régua hoje |
|---|---|---|---|---|---|
| Cão de rua | +1 / 0 | +1 / −6 | 0 / −5 | +1 / −5 | FORA (−5) |
| Gato | +5 / −3 | +4 / 0 | +4 / 0 | +7 / 0 | dentro |
| Galinha | +4 / −1 | +7 / −33 | +18 / −24 | +9 / −43 | FORA |
| Cachorro_Mandado (censo) | **+437** / −30 | +14 / −29 | 0 / −4 | +18 / −257 | FORA |
| Cachorro_Mandado solto (rastro) | — | +781, pior passada +374 | +26, pior passada 0 | +46 / −257 | FORA |
| Cachorro_Mandado parado na escada | — | +121 / −158 | +124 / −81 | +107 / −128 | FORA |
| Gato da diária | — | +3 / −18 (C) | +57 / −1 (sem a C) | +3 / −7 (C+F) | FORA |
| Cão que persegue | — | 0 / 0 | 0 / −3 | 0 / 0 | dentro |
| Capivara | flutuava (pedido) | sem medida | sem medida | **+5 / +1**, margem do lago | dentro |

- **Seres acima de 2 cm (só bichos):**
  - Play 19:07: Cachorro_Mandado; galinhas não.
  - Play 19:45: nenhum acima de +2 cm; Cachorro_Mandado e galinhas abaixo de −2 cm.
- **Cão de rua, −5 mm** (`p7_gato_segue.txt`, Cao_germanshepherd_1 "Corrida" sobre o caminho de pedra): é a mesma causa das galinhas e do gato. A sola de cada pata é uma altura medida uma vez, e não o vértice mais baixo da malha a cada quadro.
  - Correção **H/R** (`aplicar_h.py R`): liga a sola na malha no cão de rua (`AnimaisCidade.cs:213`).
  - Compilação a seco com H (N, M, G, C2, R) e a C: 0 erros. **Entra no Play 8**, com juiz próprio na régua −1…+8 mm (desfaz o R se reprovar).

### O que ainda falta (itens 2 e 3 do pedido)
- **Item 2, pessoas** (VidaNpc/moradores, empinadores, multidão, `PesNoChaoNpc`): **não estão ligadas à física única pelo P09.**
  - Ordem do coordenador de 25/11: "só animais".
  - O código das pessoas é do P04 (NPCs). Não mexo nos arquivos dele (`PesNoChaoNpc`, `NavegacaoNpc`, `Morador`, `LugaresCidade`, `AssentoNpc`).
  - Fica com o P04/coordenador.
- **Item 2, bichos fora da régua:**
  - Cachorro_Mandado: escada e corrida;
  - galinhas;
  - gato da diária;
  - cão de rua.
  - O Play 8 testa a H no Cachorro_Mandado, nas galinhas e no gato da diária, e a H/R no cão de rua.
- **Cachorro_Mandado parado na escada:** a pata fica até 12 cm no ar sobre o degrau de baixo. Não sei corrigir dentro da régua: só com o corpo inclinado com a escada e IK além do limite de 35° da junta.
- **Item 3, censo por setores com pessoas:** não feito; só a Vila e o lago, só bichos. Pessoas fora do juiz por ordem do coordenador.
- **Item 3, fotos dos setores:** só fotos de bichos (`p5_*`, `p6_*`, `p7_*`).
- **Item 3, team-qa:** depois de um Play limpo, com nenhum bicho fora da régua.

## Skills
- **`engineering:debug`:** reproduzir, isolar e diagnosticar. Ela levou à tabela de sistemas, a descartar mudança no código dos bichos (`git log -p`) e à causa: o chão mudou depois do NavMesh da Vila, e não havia conferência de chão nos bichos.
- **`bug-report`:** o registro acima. S2-Major, P1, regressão.
- **`3d-games`:** filtro por camada, raio no chão real e LOD reduzindo o custo sem congelar.
  - Aplicado assim: o raio fica mais espaçado quando o bicho está parado (a cada 15 quadros), mas nunca para.
- **`team-qa`:** fica para a conferência final, depois do Play.

## PLAY 8, PLAY 9 E CENSOS POR SETOR (25/11 21:28–22:5x) — régua −1…+8 mm (vale para BICHOS)
**Play 8** (`11b78f8e7`):
- **Cão de rua com a H/R:** de +1/−5 para 0/0. **Ficou no jogo.**
- **Desfeitos:**
  - galinhas: +2/−28;
  - gato da diária com C+H: +16/+3;
  - Cachorro_Mandado: +47/−15 (correndo na Escada_1461, ajustePatas +0,065).
- **Capivara na margem do lago:** +5/+1.
- **Capivara × pedra, ITEM FECHADO:** não há pedra seca onde caibam as 4 patas da capivara (0,38 × 0,12 m) nas **153** Pedras_lago, mesmo aceitando normal ≥ 0,75 (`play8.log` 21:36:23).

**Play 9** (`fd500f194`): a S reprovou e foi desfeita. Foram 465 quadros do Cachorro_Mandado parado em degrau na Escada_1461, de 711 (`p9_mandado_escada.txt`).
- Causa provável: o ponto "fora de degrau" saía sem caminho completo no NavMesh, ou além dos 4,5 m da busca, e o cão não andava.
- **S2:** exige caminho completo, busca até 9 m e troca o destino do IrPara já na chamada.

**Censos por setor** (bichos a 60 m, às 12 h):
- **Praça do Vento** (`p10_praca_censo.txt`):
  - cão do dono: 0…+1 (dentro);
  - **"Cachorro" do Campão** (Demo.Cachorro, não é o mandado): −45 mm CORRENDO em Campao_grama_terra, com ajustePatas −0,063. FORA.
- **Laje Nova:** 8 de 8 dentro. Galinhas +2/−1, gato +3/0.
- **Centro:** cães de rua 0…+1 (dentro).
- **Pessoas:** a régua dos meus censos vale só para bichos. O medidor pega o ponto mais baixo da malha, não o pé de apoio. O que se viu (repassado ao coordenador):
  - sentados da Praça com a sola 11,5–17,2 cm ACIMA da cadeira;
  - moradores 94 e 31 −300 mm dentro do Banco_passeio_007;
  - vendedores das Reelo Bikes/Skate Centro −147/−148 mm contra o Collider_Loja_Balcao_Caixa;
  - Morador 123 −56 mm na calçada;
  - moradores andando +10…+40 mm.

**Causas e correções novas** (0 erros a seco, junto com a C):
- **Galinhas da Vila** (−28…−43) × galinhas da Laje (−1): na Vila a ponta do pé fica na borda da terra, 3–4 cm acima do caminho de pedra.
  - **G2** (`aplicar_g2.py`): o caminho da galinha recusa ponto onde o chão a ±12 cm muda mais de 1 cm. Ela anda num nível só.
- **Cachorros correndo** (Campão −45 com ajuste −0,063; mandado −15 com −0,041) e **gato da diária** (−7/−18 com −0,033): na passada as patas ficam no ar, e o ajuste baixa o corpo até a pata mais baixa tocar o chão, enfiando outra parte da malha.
  - **K** (`aplicar_k.py`): acima de VelSemBaixar o ajuste só SOBE. Vale 1,0 m/s nos dois Demo.Cachorro e 0,3 m/s no gato da diária; os outros bichos não mudam.
- **Gato da diária:** com a C está mais perto da régua (−7) do que com C+H (+16). O Play 10 mede C+K.

**Play 10** (`play10.sh`): C + S2 + G2 + K, um Play pela trava, juízes na régua e desfaz o que reprovar.
- O "Cachorro" do Campão (K/D) fica para o próximo censo da Praça (um setor por Play).

## PLAY 10 (23:29–23:40, `155ab9bb6`) E CORREÇÕES T (régua −1…+8 mm, bichos)
- **Números** (antes, Play 8 → agora, Play 10):
  - cão de rua: 0/0 → 0/0;
  - gato: +4/−2 → +4/−1;
  - galinhas: +2/−28 → +2/−14 (G2);
  - Cachorro_Mandado no censo: +47/−15 → +72/0 (K);
  - gato da diária: +16/+3 → +19/+2 (C+K);
  - cão que persegue: 0/0.
  - **Tudo desfeito.** O desfazer saiu fora de ordem: a S foi desfeita antes da K/D, e a S2 reprovada ficou no `Cachorro.cs` (md5 447fa7d7). O Play 11 devolve a versão com a D antes de tudo; o `devolver_cachorro.sh` foi parado para não disputar a trava.
- **Fotos, abertas:**
  - `q10_mandado.png`: o cachorro em pé na grama, as 4 patas no chão, com sombra. **OK.**
  - `q10_gato_diaria.png`: **só um muro.** O gato não aparece, porque a `foto2` não parava o gato da diária e ele fugiu do quadro. Corrigido: agora ele para na foto.
  - `q10_galinha.png`: **a galinha está NO AR.** As patas não tocam a grama e a sombra está separada, enquanto o censo dizia +2 mm.
- **Causa achada pela foto da galinha:**
  - o censo (`p09_censo.cs` MaisBaixo) e o ApoioNoChao (`CalibrarSolas` e a sola na malha) usavam `BakeMesh(…, true)` × `localToWorldMatrix`;
  - isso aplica a escala DUAS vezes, como o `CaudaFisica.cs:154` já tinha registrado;
  - em bicho com escala ≠ 1, o medidor e a sola calibrada viam a pata noutro lugar.
  - **T/A:** escala uma vez só (`Matrix4x4.TRS(posição, rotação, 1)`), no ApoioNoChao (todos os bichos) e no censo.
- **Cachorro parado fora do degrau a +10…+17 mm** (Play 10): a regra "parado, o ajuste só sobe" (feita para quem deita) não deixava o cão de pé baixar.
  - **T/D:** `BaixarParado` só no Demo.Cachorro.
- **Galope:** o censo media o ponto mais baixo, inclusive na fase de voo. O rastro agora separa a **PATA DE APOIO**: o contato parado no chão (mesmo osso, deslocamento < 0,25 m/s), com o máximo, o mínimo e quantos quadros ficam fora da régua. O juiz do cachorro usa só ela.
- **Galinha −14 mm** (Galinha_Vila_0, Andar, ponta do pé a 3,014 sobre terra a 3,028): a borda ainda pegava com a conferência de ±12 cm.
  - **G2** agora confere ±20 cm em 8 direções.
- **K** (só subir na passada) **saiu do plano:** fazia flutuar (+72, +19).
- **Compilação a seco:** C + S2 + G2 + T com 0 erros; censo com 0 erros.
- **Play 11** (`play11.sh`):
  - devolve o `Cachorro.cs`;
  - aplica C, S2, G2 e T;
  - juízes na régua: cachorro pela pata de apoio, escada sem parar em degrau, galinhas, gato da diária, e regressão de cães e gatos pela T/A;
  - desfaz na ordem certa (o último aplicado no mesmo arquivo sai primeiro).
- **team-qa:** depois de um Play sem nenhum bicho fora da régua.

## 26/11 — GALINHA NO AR (foto q10_galinha.png) E O PLAY 11 COM RODADAS DE CORREÇÃO
**Escala da malha assada: a "correção" de 25/11 23:55 estava ERRADA e saiu.**
- `BakeMesh(…, true)` × `localToWorldMatrix` já aplica a escala UMA vez. O P04 mediu em `a518aadfb` (o TRS sem escala errava 5–18 mm nos avatares).
- O `CaudaFisica.cs:154` é o par equivalente: `BakeMesh(false)` com TRS sem escala.
- A troca para TRS sem escala tirava a escala de vez. O censo e o ApoioNoChao voltaram ao original; a T ficou só com o BaixarParado.

**Causa investigada da galinha no ar.**
- A galinha da foto é a Galinha_Vila_4: (51,3; 3,03; −7,4), clipe Andar.
- O censo mediu +2 mm contra **grama_obj12_dfc8bc_0_0_colisor** (`q10_vila.txt`): um colisor SEPARADO da malha de grama que aparece na tela (o nome termina em "_colisor").
- Se esse colisor estiver acima da grama desenhada, o bicho fica certo no colisor e no ar para quem olha. É o que a foto mostra: as patas sem tocar a grama e a sombra separada.
- O censo não tinha como ver isso, porque só media contra colisores.
- **O censo agora mede também contra a MALHA DESENHADA do chão:**
  - raio vertical contra os triângulos das MeshRenderer do cenário, sem colisor;
  - linhas `VISUAL <tipo> | seres | máx | mín | quem está fora`;
  - o juiz do Play 11 usa a VISUAL. A diferença colisor × malha desenhada sai em números.

**Play 11 (`play11.sh`): até 3 rodadas no MESMO editor.**
- **Rodada 1:** C + S2 + G2 + T, medindo por setor:
  - Vila;
  - casa da Dona Cida;
  - lago (capivara);
  - Praça do Vento (cão do dono, Cachorro do Campão).
- **Fotos:** de corpo e em zoom das patas (`foto2 … pes`), pelo nome.
- **Rodadas 2 e 3:** cada bicho fora da régua com a folga toda de um lado (faixa ≤ 9 mm) recebe um deslocamento medido, **só para ele** (`aplicar_o.py`: galinhas G, cachorros D, gato da diária C, cães de rua R, cão do dono P).
  - O deslocamento leva o meio da faixa a +3,5 mm.
  - Sai do Play, recompila e mede de novo.
- **No fim:** desfaz o que continuar fora, na ordem certa. Se a S sair, a T/D e a O/D saem antes, porque o `Cachorro.cs` foi mexido depois. Cada um tem cópia datada.
- **Ensaio a seco** (C, S2, G2, T e as O de todos, com troca de valor): 0 erros.
- **Juiz e correção ensaiados com as medidas da V10:** a galinha a +31…+40 mm na malha desenhada recebe O/G −32 mm. O gato da diária com faixa de 17 mm não se corrige por deslocamento, e isso fica escrito.

## PLAY 11 (26/11 02:53–03:07, `a6bca27b6`)
**Rodada 1** (C + S2 + G2 + T), régua −1…+8 mm:

| Bicho | Medida (mm) | Régua | Onde |
|---|---|---|---|
| Gato da diária (pelo nome, ponto da missão) | +3/+3 | dentro | `q11r1_gato_foge/segue/cao_atras.txt` |
| Cão do dono (3) | +2/0 | dentro | `q11r1_praca.txt` |
| Cão de rua (Dona Cida) | 0/0 | dentro | |
| Cachorro do Campão | 0/−3 | fora | |
| Cachorro_Mandado solto | 0/0 na pata de apoio | dentro | rastro de 11 quadros |
| Cachorro_Mandado na Escada_1461 | máx +22 / mín 0 na pata de apoio | fora | |
| Capivara (margem) | +9/0 | fora | |

- **Escada:** nenhum quadro parado em degrau; pata de apoio fora da régua em **1 de 303** quadros.
- **Juntas fora:** 0.
- **Galinhas, gatos e cães de rua da Vila: SEM MEDIDA.** O censo para em 40 seres por quadro e as pessoas vinham primeiro na lista, então na Vila mediu 40 pessoas e nenhum bicho.
  - Corrigido no `p09_censo.cs`: bichos primeiro.
- **Fotos das patas: falharam ("nenhum lado livre").** A esfera de 15 cm a 5 cm do chão sempre batia no chão.
  - Corrigido: câmera a 8 cm do chão, esfera de 3 cm.
- **Malha desenhada × colisor: sem resposta ainda.** A linha VISUAL só saiu para pessoas: para os bichos, a malha de grama sob eles não é legível (`isReadable` falso).
  - A causa "colisor da grama acima da grama vista" segue **NÃO MEDIDA**.

**Rodada 2: abortou antes de medir** (memória 8,51 GB < 9 GB no mesmo editor).
- O roteiro decidia pela última rodada e desfez tudo: O/D, T/D, S, G2, C.
- Isso foi um erro do roteiro: aborto por memória não é reprovação.
- **Correção no `play11.sh`:**
  - aborto por memória → fecha, reabre o editor e repete a MESMA rodada, até 3 vezes;
  - confere o `.PARAR_MEMORIA`;
  - editor novo a cada rodada;
  - rodada sem medida não apaga o que uma rodada válida mediu, então correção que passou não é desfeita.
- Hoje o Assets está sem C, S2, G2 e T: o `Cachorro.cs` aprovado com a D, e cão de rua com a sola na malha.

**Pessoas (moradores, empinadores, multidão, PesNoChaoNpc) FORA do P09 por ordem escrita do coordenador:**
- 25/11: "só animais", "fazer exatamente o pedido e nada além";
- 25/11 21:xx: "pessoas continuam fora do seu juiz";
- 25/11 23:xx: "não mexa nisso — só deixe claro no relatório que a régua dos seus censos vale para BICHOS".
- Os arquivos são do P04.

**Skills:** `engineering:debug`, `bug-report` e `3d-games` foram usadas na causa (seção Skills acima). A `team-qa` fica para a conferência final, depois de um Play com todos os bichos dentro da régua.
- **26/11 03:15, `play11.sh` revisto:**
  - **Rodada 1 já com o deslocamento medido em q11r1** (`aplicar_o.py`, só para quem estava fora):
    - capivara 0…+9 mm → −1,0 mm (`BichoMata.cs`, chave B);
    - Demo.Cachorro (mandado 0/0 ∪ Campão 0/−3 mm) → +5,0 mm (chave D).
  - **A S2 é julgada pelo que faz** (nenhum quadro parado em degrau).
    - Sozinha ela passou: 0 quadros parados.
    - A pata de apoio na escada (+22 mm em 1 de 303 quadros) sai à parte. **Não sei corrigir** esse quadro por deslocamento: a faixa da escada (0…+22) é maior que a régua; precisaria de IK por pata, além do limite de 35° da junta.
  - **Grama desenhada sob os bichos: não sei medir no Play**, porque a malha não é legível (`isReadable` falso). A prova visual fica pelas fotos em zoom das patas, abertas antes de citar.
  - **Ensaio com as medidas q11r1:**
    - escada = sim (pata de apoio à parte);
    - capivara recebe O/B;
    - cachorros recebem O/D.
  - **Compilação a seco:** 0 erros.

## 26/11 03:30 — causas do SEM MEDIDA, foto das patas, escada, grama, cão do dono (sem Unity)
- **Rodada 2 SEM MEDIDA:** o `entrar` abortou com 8,51 GB livres e não mediu nada.
  - Correção: o editor é reaberto e a rodada se repete, até 3x. O `.PARAR_MEMORIA` é conferido.
- **Galinhas, cães de rua e gato SEM MEDIDA na rodada 1:** o censo mede até 40 seres por quadro, e as pessoas vinham primeiro na lista (40 pessoas medidas na Vila).
  - Correção: bichos primeiro.
- **Fotos das patas, 6 de 6 fora da regra:**
  - 3 falharam com "nenhum lado livre": a esfera de 15 cm a 5 cm do chão batia no chão.
  - 2 foram salvas, mas o juiz pedia ≥ 15 % do bicho no quadro.
  - Correção:
    - câmera a 8 cm do chão, esfera de 3 cm;
    - a foto só é salva com a faixa de baixo da malha (≤ 15 % da altura, as 4 patas) INTEIRA no quadro ("patas=sim");
    - o juiz aceita por "patas=sim".
- **Escada, +22 mm** (`q11r1_mandado_escada.txt`, 2,16 s, Provocando, andando a 1,2 m/s, raiz/NavMesh 1,125 na Escada_1461):
  - o raio do centro achou 0,938 (degrau de baixo);
  - o ajuste das patas subiu o corpo 92 mm, por uma pata que entrava no degrau de cima;
  - a FrontPaw.L ficou a 0,951 sobre chão 0,929 (+22 mm).
  - **Causa:** a escada tem ~34° (degrau 0,1875 / 0,28), e o corpo só inclina até `ChaoMundo.INCLINACAO_MAX` = 30°, então as patas da frente e de trás não acompanham os dois degraus.
  - **Correção (T, só no Demo.Cachorro, com cópia datada):** `InclinacaoMax = 40°`.
  - O juiz da escada voltou a reprovar qualquer quadro fora da régua (ensaio com q11r1: "nao … 1 quadro").
- **Grama desenhada × colisor.** Onde procurei:
  - `CidadeSetoresCenas.cs:1233-1258` (`Separar`): o "_colisor" é cópia do colisor do objeto;
  - `ReeloCity.unity`: `grama_obj12_dfc8bc_0_0_colisor`, MeshCollider, malha guid cfe35e60…, y 0,02;
  - `Setores/Perto_0_0.unity`: `grama_obj12_dfc8bc_0_0` (a que se vê), MeshFilter guid 2fc844ea…, y 0,02.
  - **São DUAS malhas diferentes na mesma posição.**
  - A malha vista não é legível no Play (`isReadable` falso; a linha VISUAL só saiu para pessoas).
  - Por isso a frase "régua na malha desenhada" sai do juiz: **o juiz mede contra o colisor**. A diferença entre as duas malhas fica a medir no Blender/importação, e a prova visual vem das fotos das patas.
- **CaoDoDono.cs:** a mudança de 23/11 do P04 (passo pela velocidade real, teto 2,4 → 3,6) entrou no meu commit `a6bca27b6` sem medida.
  - O próximo Play põe uma chave estática temporária (`aplicar_teto.py`, cópia datada) e mede o deslize da pata de apoio do cão do dono com 2,4 e com 3,6 (mediana em m/s, `DESLIZE DA PATA DE APOIO` no rastro).
  - Fica o 3,6 só se for melhor; senão volta a versão de antes de `a6bca27b6`. A chave sai no fim.
- **Compilação a seco desta rodada de mudanças: PENDENTE.** O Unity está aberto (trava com outro agente) e, por ordem do coordenador, não compilo a seco com o Unity aberto. O censo (`rs_seco`) e o resto só são conferidos com o Unity fechado.

## PLAY 11, 2ª vaga (26/11 05:45–05:48): PAROU SEM MEDIR, por memória
- **O que aconteceu:**
  - o editor abriu com **19,4 GB** livres; a regra pede ≥ 20 GB, e o roteiro só avisava;
  - a compilação deu **0 error CS**;
  - logo antes do play_on havia **11,85 GB** livres, quando o mínimo é 12 GB → ABORTA;
  - na 1ª nova tentativa o editor reabriu com **19,7 GB**.
- **Parei o roteiro**, porque a regra de 20 GB não era aplicada e cada nova tentativa ficaria igual.
- **O que fiz depois** (`devolver_play11.sh`):
  - fechei o editor;
  - devolvi tudo o que tinha aplicado sem medir (O/DA, O/B, O/A, a chave do teto, T/A2, T/A, G2, C);
  - conferi que nenhum arquivo meu ficou mudado e que o `Cachorro.cs` aprovado continua com o md5 fd8ff924;
  - QualitySettings sem modificação, travas soltas às 05:48.
- **Regra corrigida no `play11.sh`:** com menos de 20 GB livres antes de abrir, o editor NÃO abre. O roteiro encerra o VBCSCompiler, os AssetImportWorker e outros processos ociosos, espera 30 s e confere de novo, até 3 vezes; se continuar abaixo, aborta e avisa.
- **Observado:** com o editor aberto e recém-compilado sobram ~11,8 GB, abaixo dos 12 GB pedidos antes do play_on. Sem liberar memória na máquina (fora do Unity), a regra de 12 GB não fecha. Fica com o coordenador.
- **26/11 05:50, inventário de memória** (`medidas/memoria_0550.txt`): 16,74 GB livres, com o Unity de outro agente aberto (P05).
  - Maiores processos: Unity 1241 MB, dotnet 1166 MB, MsMpEng 815 MB, 6 sessões "claude" (~2,1 GB juntas), git 440 MB, node 332 MB, Orca ~770 MB.
  - Não há Blender, player do jogo nem Python/bash meus abertos. O dotnet de 1,2 GB é o servidor de compilação de outra sessão; não é meu e não fecho.
- **Os ~7,5 GB entre abrir e o play_on** são do próprio editor, carregando a cena e compilando. Para medir isso e liberar o que der, o `play11.sh` agora:
  - registra a memória (livre e os 6 maiores processos) antes e depois de liberar;
  - roda `tools/ue/rs/p09_liberar.cs` (`EditorUtility.UnloadUnusedAssetsImmediate`, `Resources.UnloadUnusedAssets`, GC) logo antes do play_on;
  - deixa as 3 novas tentativas do roteiro acontecerem, sem interromper.
- **A vez:** a trava está com o P05, e o P09 é a 5ª linha da fila oficial. Espero a minha vez, sem laço.

## PLAY 11, 3ª vaga (26/11 07:20–07:47, `1bbdb4ca2`)
- **07:20: abortou antes de abrir o editor** (19,98 GB), mas DEPOIS de aplicar as correções, e saiu sem devolver.
  - Devolvi à mão (`devolver_play11.sh`, 07:20:51).
  - O roteiro agora confere a memória antes de aplicar (`648c73372`).
- **07:21–07:47, duas rodadas** (Play com 15,8 / 15,7 GB livres, depois de encerrar VBCSCompiler/ILPP/AssetImportWorker):

| Bicho | Rodada 1 (mm) | Rodada 2 (mm) |
|---|---|---|
| Galinhas | +1/−18 | +2/−15 |
| Cães de rua | −14/−16 | dentro (O/R +18,5 mm) |
| Gato | +4/−14 | +4/−16 |
| Gato da diária | dentro | +118…+129 |
| Cão que persegue | dentro | +6/−71 |
| Cão do dono | dentro | dentro |
| Cachorros (pata de apoio) | dentro | dentro |
| Escada | parado em degrau 150; pata fora 2 de 636 | parado em degrau 155; pata fora 0 de 649 |

- **Causas das duas pioras da rodada 2** (não vêm do deslocamento O/R):
  - **Gato da diária +118…+129 mm:** é a linha VISUAL de `q11r2_capivara.txt`. O gato seguiu o jogador até o lago. Contra o colisor `Chao_lago_margem` ele está a +3 mm; contra a malha DESENHADA da margem, +12 cm.
    - **É a 1ª medida que confirma a causa "colisor acima do chão visto"**: na margem do lago o colisor fica ~12 cm acima da malha desenhada (que lá é legível).
  - **Cão que persegue −71 mm** (`q11r2_cao_atras.txt`, no mín): pata em (−22,34; 0,189; 46,22) com o chão em 0,260, num **crate_1_crate_1_0** (caixote), ajustePatas −0,044.
    - O cão passou correndo junto a um caixote, e a pata entrou na borda dele.
    - O deslocamento O/R SOBE o cão (+18,5), então não causa entrar. É colisão com objeto, fora do apoio no chão.
- **Cão do dono, teto 2,4 × 3,6:** mediana do deslize 0,000 × 0,000 m/s, igual. Fica o 3,6, a versão de 23/11 que já está no HEAD.
- **Ficaram no HEAD (commitados em `1bbdb4ca2`):**
  - O/R +18,5 mm nos cães de rua (`AnimaisCidade.cs:214`);
  - O/DA +5 mm nos Demo.Cachorro (`ApoioNoChao.cs:61`);
  - A2 (BaixarParado + InclinacaoMax 40 nos Demo.Cachorro, `ApoioNoChao.cs:62`).
  - A A2 estava marcada para sair (escada reprovada por parar em degrau), mas o desfazer falhou ("ApoioNoChao.cs mudou depois do P09": a O/DA mexeu no mesmo arquivo depois).
  - As medidas com ela estão dentro: cachorros dentro; pata de apoio na escada 0 de 649 fora.
  - O `Cachorro.cs` aprovado continua com o md5 fd8ff924.
- **Medidas copiadas com data** em `medidas/copias_26-11/` (20 arquivos q11r*).
- **Play 12 pronto** (`play12.sh`; compilação a seco com S3 + PP sobre o HEAD: 0 erros; censo 0 erros):
  - **S3**, chave `Demo.Cachorro.NAO_PARA_EM_DEGRAU`: degrau = chão sob as patas difere > 3 cm.
  - **PP**, chave `ApoioNoChao.PLANO_PATAS_LIGADO`: galinhas e gatos inclinam pelo plano das patas de apoio.
  - Cada chave é medida desligada × ligada no mesmo Play.
  - Fotos de lado das patas: galinha, gato, cão de rua e cachorro na escada.

## 26/11 08:xx: CORREÇÃO DO FECHAMENTO DO PLAY 11, e o Play 12 revisto
**Erro meu:** soltei a trava com O/R, O/DA e A2 commitados (`1bbdb4ca2`), com duas pioras medidas.
- A regra do coordenador era: "o deslocamento só fica se ninguém que estava dentro sair; nunca soltar com piora aplicada".
- O desfazer da A2 FALHOU ("ApoioNoChao.cs mudou depois do P09", porque o O/DA mexeu no mesmo arquivo depois), e eu não tratei a falha.
- **As três saem.** O Play 12 começa voltando `ApoioNoChao.cs` e `AnimaisCidade.cs` à versão de antes do Play 11 (`1bbdb4ca2^`), com cópia datada da versão de agora.
- **Desfazer à prova de falha:** um "FALHA" devolve o arquivo inteiro pela cópia BASE do começo do Play. Se nem isso der, a trava FICA com o P09 e o roteiro avisa. O `devolver_play11.sh` também não solta mais com arquivo meu diferente do HEAD.

**Causas das pioras, com o lugar:**
- **Gato da diária a +12 cm do "chão visto" na margem do lago:**
  - o colisor é `ReeloCityBairros/Chao_lago_margem` (`Gerado/Cidade/ReeloCity.unity`: MeshCollider, malha guid 48df7da6…, y 0,006);
  - a malha medida como "vista" foi a `Chao_lago_margem_c_*_medio` (`Gerado/Cidade/Setores/Medio_-1_-3.unity`: MeshFilter + **LODGroup**, outra malha, simplificada).
  - **Provável artefato do meu medidor:** ele comparou com a versão MÉDIA (LOD) da margem, que de perto não é desenhada.
  - Correção do medidor: só conta malha que está sendo desenhada (`isVisible`).
  - O Play 12 mede de novo o gato na margem. Se a margem desenhada de perto continuar abaixo do colisor, a correção é a malha do colisor igual à desenhada (`importar_lago_v3.cs`, que monta a margem).
- **Cão que persegue −71 mm no caixote:**
  - o ApoioNoChao aceita qualquer colisor da `ChaoMundo.Mascara` como chão (`ChaoMundo.cs:23`, Mascara = cenário sem o corpo físico; `ChaoMundo.cs:50-57`, fica com o colisor MAIS ALTO);
  - o `crate_1_crate_1_0` é MeshCollider na camada 0 (`ReeloCity.unity`);
  - o cão, correndo atrás do jogador pelo NavMesh, passou com a pata dentro da borda do caixote. O NavMesh da Vila (`Resources/NavMeshBairros/Vila.asset`) não exclui caixotes.
  - **Não sei corrigir sem refazer o NavMesh da Vila** com os caixotes não andáveis, o que é a correção A, refeita no editor. Fica medido e registrado. O O/R não vale mais no cão que persegue, só nos cães de rua soltos (`ApoioNoChao`: `GetComponent("CaoAtras")` ligado = sem deslocamento).

**Play 12** (`play12.sh`, 0 erros a seco sobre o HEAD com a volta):
- volta ao estado de antes do Play 11;
- S3 e PP com chave ligada × desligada;
- O/R só nos soltos: fica se nenhum que estava dentro sair (gato da diária, cão que persegue, cão do dono);
- **fotos das patas pelo nome:** galinha, gato, cão de rua, cachorro na escada, gato da diária, cão que persegue.

## 26/11 07:56 — tentativa de desfazer na hora; INCIDENTE: arquivos escritos sem a trava (16 s)
- **Ordem do CQ:** desfazer já O/R, O/DA e A2 (são só 2 arquivos, sem Play).
- **Às 07:56 a trava estava livre e o Unity fechado.** O `mkdir` da trava falhou, porque o ANDAR9 a pegou às 07:56:26, mas o meu comando seguiu com `;` e escreveu os dois arquivos às ~07:56:30 **sem a trava**.
- **Devolvi ao HEAD às 07:56:46** (`git checkout` dos dois; git status limpo). O editor do ANDAR9 estava abrindo e viu os arquivos com o mesmo conteúdo do HEAD.
- **Lição:** comando que grava no Assets só roda depois de conferir que a trava ficou comigo (`&&`, nunca `;`). O `devolver_1bbdb.sh` confere a trava e o Unity fechado antes de gravar.
- **Desfazer pendente:** linha `P09_DEVOLVER` (sem Play, 1 min) na fila oficial; o roteiro é o `devolver_1bbdb.sh`.
- **Caixote → correção K2 preparada:**
  - `novo/Scripts/Mundo/CaixotesNoNavMesh.cs`: cada caixote carregado ganha um NavMeshObstacle que recorta o NavMesh (carve, parado), e os agentes desviam. Tem chave `LIGADO`.
  - Entra no Play 12 e fica só se o cão que persegue ficar dentro da régua.
  - Compilação a seco pendente: o Unity do ANDAR9 está aberto.
- **08:0x, correção M (margem do lago) preparada:**
  - `aplicar_margem.py` grava na cena (`Gerado/Cidade/ReeloCity.unity`) o novo y do Transform de `Chao_lago_margem`, com cópia datada e `--desfazer`.
  - No Play 12 o gato da diária é posto na margem, junto da capivara, e medido duas vezes contra a malha DESENHADA de perto (`isVisible`):
    - com o colisor como está (desligada);
    - com o colisor descido em memória (`mover_y`, ligada).
  - Grava na cena só se, ligada, o gato ficar dentro da régua.
- **Compilação a seco do Play 12 com o K2 e do censo novo: NÃO FEITA.** Às 08:0x havia 10,58 GB livres com o editor do ANDAR9 em Play. O coordenador proibiu processo pesado e compilação a seco com o Unity aberto (a guarda corta abaixo de 6 GB). Faço assim que o editor fechar, antes de qualquer Play do P09.
- **Gravação no Assets só com a trava:** `play12.sh`, `devolver_1bbdb.sh` e `aplicar_margem.py` saem sem gravar nada se o `dono.txt` das duas travas não for do P09 (conferência antes de qualquer cópia).
- **08:02, as pioras saíram:** o vigia autorizado (`vigia_devolver.sh`) pegou as travas assim que ficaram livres e rodou o `devolver_1bbdb.sh`. Commit `a101e616d`:
  - ApoioNoChao.cs = 48fd34b9 (versão de antes do Play 11);
  - busca "P09 O|(A2)" = 0 nos dois arquivos;
  - git status limpo;
  - Cachorro.cs = fd8ff924;
  - travas soltas e linha P09_DEVOLVER fora da fila.
- **08:0x, compilação a seco do Play 12** (HEAD limpo + S3 + PP A/G/T + O A/R + CaixotesNoNavMesh.cs), feita com o Unity fechado e 21,4 GB livres: **0 erros**. Censo (`rs_seco`): 0 erros.
