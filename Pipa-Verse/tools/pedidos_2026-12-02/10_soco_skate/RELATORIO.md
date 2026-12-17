# Item 10: soco em cima do skate (lote 02/12/2026)

**Pedido do Eduardo:** "nao da de socar quando to em cima do skate e tinha que ser possivel fazer isso."
**O que foi aprovado:** liberar o soco no skate com o golpe já aprovado (pose_kb_*), só no tronco e nos braços. As pernas ficam na pose do skate e o corpo respeita a lei do corpo.

## Material
O item não tem foto nem vídeo em `imagens/` ou `videos/`. O pedido é só a frase dele.

## Causa (onde procurei: Jogo.cs, Jogador.cs, Golpes.cs, Skate.cs, PoseCalculadaGenies.cs)
1. **Jogo.cs:440-441** (antes da mudança, ver `antes/Jogo_2026-12-02.cs.txt:441`): a condição do clique esquerdo que chama
   `Golpes.Bater()` excluía o skate de propósito, com `!(skate != null && skate.Ativo)`, e ainda exigia `jogador.grounded`.
2. **Jogador.cs:605** (hoje é a linha 612, porque entraram 7 linhas acima): a tecla G / X do controle só socava pelo passo a pé
   (`intent.soco && grounded && ... gp.Socar()`). Em cima do skate esse passo não roda: o Skate deixa `j.congelado = true`
   (Skate.cs:555) e o passo sai cedo em `if (congelado)` (Jogador.cs:585).
3. Mesmo que o clique chegasse ao `Golpes`, a pose do skate e o golpe usam o mesmo lugar (`Jogador.PoseCena`). O golpe tomaria
   o corpo inteiro e tiraria os pés do shape. O `Golpes.Comecar` também muda `congelado`/`poseFixa`, vira `facing` (o que
   viraria o skate) e dá passo (`cc.Move`).

## O que fiz (alterei o que já existe, sem sistema paralelo e sem mexer em Skate.cs)
- **PoseCalculadaGenies.cs**:
  - interface `IFontePoseTronco`;
  - `AplicarTronco(c)` chamado logo antes de `DepoisDaPose(c)` nos dois ramos do `LateUpdate`, de modo que o ajuste da sola do
    Skate continua rodando depois.
  - Como funciona: o quadril e as pernas ficam com a pose do skate. Da coluna para cima, cada osso do golpe recebe
    "osso-pai já posado × rotação dele relativa ao pai NO GOLPE aprovado". Assim, entre dois ossos fica o mesmo ângulo do clipe
    aprovado, e a entrada/saída é misturada por slerp em 0,12 s.
  - Os ForeArmTwist*Bind não existem nos clipes do skate e o Animator não os move. Por isso guardo a rotação deles de antes do
    golpe e devolvo no fim (`RestaurarTronco`, também quando a pose de cena acaba). Sem isso, a torção do soco ficaria presa no
    antebraço.
- **Jogador.cs**: `Jogador` passou a implementar `IFontePoseTronco`, com `TroncoClipe/TroncoQuadro/TroncoPeso`,
  `PoseTronco()` e `FimPoseTronco()`.
- **Golpes.cs**: modo skate (`ProximoSkate`, `ComecarSkate`, `EscolherAlvoSkate`, `AtualizarSkate`, `TerminarSkate`).
  - Usa a sequência aprovada jab → direto → gancho → uppercut, com a mesma janela de combo e a fila de 1 golpe.
  - Não usa `PoseCena`, `congelado`, `poseFixa`, `facing`, passo ou guarda viva. Depois do soco, os braços voltam aos do skate.
  - Acerta só quando o osso que golpeia (nós dos dedos) encosta no morador (`CorpoLuta.Contato`).
  - Não começa durante manobra (`Skate.EmManobra`: ollie/grind/manual) e é cortado em 0,06 s se uma manobra começar ou se ele
    descer do skate.
  - O chute continua só a pé, porque precisa das pernas.
  - `Apanhar()` no skate corta o soco e não troca a pose do skate pelo cambalear (a barra de vida continua contando).
  - A guarda GTA4 (bloqueio) não liga no skate.
- **Jogo.cs**:
  - o clique esquerdo de soco aceita skate ativo fora de manobra: `(socoSkate ? !skate.EmManobra : jogador.grounded)`;
  - o G / X no skate chama `Golpes.Socar()`.

## Lei do corpo

### Juntas: mistura COMPLETA do jogo, depois de todas as correções
**Como foi conferido** (`tools/ue/rs/i10_juntas_soco.cs`, no editor, fora do Play, com a trava do Unity):
- Monta o avatar do jogador numa cena de prévia e chama o próprio `PoseCalculadaGenies.LateUpdate`, ou seja, `AplicarTronco` +
  `RepartirTorcao` + `AfastarPunhosDoRosto` (`LimitarAducaoOmbro` + `GiroUmeroECotovelo`), exatamente como no jogo.
- Mede com as fórmulas e os limites da classe `Biomecanica` (`tools/animacao/biomecanica.py`, `_bruto`/`medir`/`LIMITES`),
  portadas para C#, porque o Blender é proibido neste lote:
  - coluna e pescoço (flexão, lateral, rotação);
  - ombro (flexão −55…180°, abdução −30…180°);
  - cotovelo (0…145°, desconta o repouso);
  - punho (±80°, desvio ±30°, desconta o repouso);
  - torção de cada ForeArmTwist e da mão em relação ao anterior (≤ 36°).
- **Casos: 60.222.**
  - A pé: jab, direto, gancho, uppercut e guarda, todos os quadros.
  - No skate: cada `pose_skate_{andar,remar,remar_entra,remar_sai,curva_esq,curva_dir,frear}` a cada 3 quadros × cada soco em
    todos os quadros × pesos 0,25 / 0,5 / 0,75 / 1.
  - Cada caso é medido COM a correção (como no jogo) e SEM ela (só os clipes aprovados).

**O que a conferência achou e o que foi corrigido** (todas as correções em `PoseCalculadaGenies.cs`):
1. **Torção** (mão × último Twist): até 55° na mistura com peso baixo. Os clipes do skate não têm os ForeArmTwist, então a torção
   inteira ficava na mão. Agora `RepartirTorcao` reparte a torção real mão × antebraço em ¼, ½ e ¾ nos Twist, como os golpes aprovados.
2. **IK de dois ossos da 1ª versão do punho:** mudava a direção do braço e piorava a abdução do ombro. Foi trocado por
   `GiroUmeroECotovelo`, que gira o úmero no próprio eixo (≤ 45°) e dobra o cotovelo na dobradiça (0…145°). A direção do braço não
   muda, e a mão vai junto com o antebraço: punho e torção não mudam.
3. **Ombro no direto q6–q8:** o braço da guarda cruzava o corpo até −34,5° de abdução, já no clipe aprovado, por esta medida.
   `LimitarAducaoOmbro` gira o braço inteiro para fora até −30°.

**Resultado DEPOIS da correção: APROVADO.**
- 0 dos 60.222 casos com junta fora do limite. Sem a correção eram 612, todos do ombro no direto.
- 0 juntas que a correção tenha levado para fora.
- Pior valor de cada junta, com a correção (como no jogo), comparado ao valor sem a correção:

| junta | pior COM a correção | onde | pior SEM a correção | limite |
|---|---|---|---|---|
| coluna_flex | 30,0 | skate pose_skate_remar_entra q9 × pose_kb_uppercut q3 peso 0,25 | 30,0 | -30…60 |
| coluna_lat | 19,7 | skate pose_skate_curva_dir q33 × pose_kb_direto q6 peso 1,00 | 19,7 | -30…30 |
| coluna_rot | 33,7 | skate pose_skate_andar q18 × pose_kb_gancho q7 peso 1,00 | 33,7 | -45…45 |
| pescoco_flex | -32,2 | skate pose_skate_curva_dir q33 × pose_kb_uppercut q3 peso 1,00 | -32,2 | -90…50 |
| pescoco_lat | -25,6 | skate pose_skate_remar_sai q9 × pose_kb_direto q7 peso 1,00 | -25,6 | -40…40 |
| pescoco_rot | 67,2 | skate pose_skate_andar q51 × pose_kb_direto q7 peso 1,00 | 67,2 | -70…70 |
| Left_ombro_flex | 155,1 | skate pose_skate_remar q9 × pose_kb_gancho q5 peso 1,00 | 155,1 | -55…180 |
| Left_ombro_abd | 88,3 | skate pose_skate_curva_esq q9 × pose_kb_gancho q5 peso 0,75 | 88,3 | -30…180 |
| Left_cotovelo_flex | 109,5 | skate pose_skate_remar q9 × pose_kb_uppercut q5 peso 0,75 | 119,6 | 0…145 |
| Left_punho | -6,5 | skate pose_skate_curva_esq q66 × pose_kb_jab q9 peso 0,25 | -6,5 | -80…80 |
| Left_punho_lat | 16,5 | skate pose_skate_andar q297 × pose_kb_gancho q12 peso 0,25 | 16,5 | -30…30 |
| Right_ombro_flex | 160,0 | skate pose_skate_curva_dir q48 × pose_kb_direto q7 peso 1,00 | 160,0 | -55…180 |
| Right_ombro_abd | 80,1 | skate pose_skate_curva_dir q51 × pose_kb_direto q7 peso 0,50 | 80,1 | -30…180 |
| Right_cotovelo_flex | 122,4 | skate pose_skate_andar q255 × pose_kb_gancho q3 peso 1,00 | 126,2 | 0…145 |
| Right_punho | -10,8 | skate pose_skate_andar q105 × pose_kb_uppercut q8 peso 0,25 | -10,8 | -80…80 |
| Right_punho_lat | -7,1 | skate pose_skate_remar_sai q12 × pose_kb_uppercut q8 peso 0,25 | -7,1 | -30…30 |
| Left_torcao1 | 18,7 | skate pose_skate_andar q57 × pose_kb_gancho q12 peso 1,00 | 18,7 | -36…36 |
| Left_torcao2 | 18,7 | skate pose_skate_andar q30 × pose_kb_gancho q12 peso 1,00 | 18,7 | -36…36 |
| Left_torcao3 | 18,8 | a pé pose_kb_gancho q12 | 18,8 | -36…36 |
| Right_torcao1 | 35,6 | skate pose_skate_andar q81 × pose_kb_uppercut q8 peso 1,00 | 35,6 | -36…36 |
| Right_torcao2 | 35,6 | skate pose_skate_andar q111 × pose_kb_uppercut q8 peso 1,00 | 35,6 | -36…36 |
| Right_torcao3 | 35,7 | a pé pose_kb_uppercut q8 | 35,7 | -36…36 |

**Observação, fora deste pedido:** o skate SOZINHO, como já estava no jogo antes deste item, tem torção mão × último Twist de até
73,8° (esquerda) e 64,3° (direita) em todos os 203 quadros medidos, porque os clipes `pose_skate_*` não têm os ForeArmTwist. Não
mexi (só o que ele mandou); fica registrado para o coordenador.

### Punho da guarda fora do rosto (correção pedida pelo coordenador, 02/12 ~18:15)
Nos primeiros prints (antes da correção), o punho da guarda entrava no rosto do Digo. A guarda é a mesma a pé e no skate, e o
rosto do Digo é maior que o do corpo em que os golpes foram aprovados.

A correção está em `PoseCalculadaGenies.AfastarPunhosDoRosto()`. O clipe aprovado não mudou: é uma camada de código por cima.
- **Quando roda:** logo depois de `AplicarTronco`, nos dois ramos do `LateUpdate`, só para a fonte do jogador
  (`IFontePoseTronco`) e só em golpes `pose_kb_*`, a pé e no skate.
- **O que testa:** em cada braço, 14 pontos do punho (nós e falanges dos 4 dedos e o polegar) e 5 do antebraço contra um
  elipsoide que CONTÉM a cabeça inteira do Digo.
  - **Folga** (pedido do coordenador às 18:44, "uns 4–6 cm à frente do queixo"): cada ponto do punho fica a **5 cm FORA** do
    elipsoide (`FOLGA_PUNHO` = 0,05 m) e cada ponto do antebraço a 4,5 cm.
  - Como o elipsoide já passa da pele, a folga real até o rosto é maior que isso.
  - O empurrão sai pela normal do elipsoide somada à **direção do olhar** (+z do osso Head, `EMPURRA_FRENTE` = 0,8), até 8
    passadas. Assim a guarda fica à frente do queixo, não colada nele.
  - Elipsoide no referencial do osso Head: centro (0,001; 0,088; -0,015) m, semieixos (0,180; 0,204; 0,205) m.
  - Tirado da malha `Digo2_cabeca` (meia caixa x 1,15), medida por `tools/ue/rs/i10_cabeca_digo.cs`.
- **O que faz quando entra:** antes, `LimitarAducaoOmbro` (abdução ≥ −30°). Depois, `GiroUmeroECotovelo` leva o punho para fora
  sem mudar a direção do braço:
  - gira o úmero no próprio eixo (≤ 45°);
  - dobra o cotovelo só na dobradiça (0…145°, nunca passa de reto);
  - a mão vai junto com o antebraço, então punho e torção não mudam.
- **Valores ajustáveis** (campos estáticos): `ROSTO_CENTRO`, `ROSTO_SEMI`, `FOLGA_PUNHO`, `FOLGA_ANTEBRACO`,
  `PUNHO_LONGE_DO_ROSTO`.
- **Diagnóstico** no editor (guarda q0, mão esquerda, 1ª versão): o ponto Middle1 saiu de s = 1,13 para s = 1,32 (fora do elipsoide
  = s > 1). A mão direita já estava fora (s = 1,18).
- **Primeira tentativa:** com semieixos de 1,10 x a caixa, queixo e bochecha ainda passavam do elipsoide. Por isso subiu para 1,15.

### Nenhum membro entra no corpo (prints do editor, fora do Play)
**Como os prints foram feitos** (`tools/ue/rs/i10_prints_soco_skate.cs`):
- Avatar do jogador (Digo_genies2) numa cena de prévia isolada. A cena aberta não foi mexida e nada foi gravado no projeto.
- A pose sai do **próprio código do jogo**: `PoseCalculadaGenies.LateUpdate`, já com a correção do punho.
  - **Skate:** o skate parado (`pose_skate_andar` q0) é a pose de cena, e o soco entra por `IFontePoseTronco`.
  - **A pé:** o golpe é a pose inteira, e entra também a guarda viva `pose_kb_guarda` q0, q15 e q30.
- A pele é assada a cada print (BakeMesh).
- O que foi tirado:
  - por quadro, de frente, de lado e de cima;
  - **zoom de 30 cm em cada mão, de frente, de lado e de cima.** A vista de cima separa "na frente do rosto" de "dentro do rosto".
- **Vistas pelo referencial da cabeça** (`cab_*`), com o quadro entre a mão e o queixo:
  - perfil do lado da mão;
  - de frente para o rosto;
  - de cima da cabeça.
- Total: 416 PNG em `prints/` (com os 10 `manga_*`) e 28 folhas (com `folha_manga_com_sem`): `folha_<modo>_<golpe>`, `folha_zoom_<modo>_<golpe>` e `folha_cab_<modo>_<golpe>`.
- Refeitos às 18:53 com o código final. Abri todas as folhas `cab`, as de zoom e as de corpo, incluindo jab e direto.
- **No perfil:** em todos os golpes, quadros e nas duas mãos, há espaço claro entre o punho e o queixo/boca.
  - Exemplo: `cab_skate_jab_inicio_q1_maoE_perfil` e `..._maoD_perfil` mostram o punho cerca de 7–10 cm à frente do queixo.
- **Na vista de frente para o rosto** (`cab_*_rosto` e a antiga "lado" do skate), o punho da guarda cobre parte do queixo/bochecha.
  É só a linha da câmera: o punho está à FRENTE do rosto, e o perfil e a vista de cima da cabeça mostram o vão.
  - Uma guarda à frente do queixo, como foi pedido, sempre cobre o queixo quando vista de frente.

**Resultado.**
- Na vista de cima de cada zoom, o punho aparece livre, à frente da cabeça e sem nada por cima. Se estivesse dentro do rosto, a
  cabeça cobriria a mão nessa vista.
- Nas vistas de frente e de lado, o punho fica NA FRENTE da boca e do queixo (na linha da câmera), sem afundar.
- Em nenhum quadro a mão ou o antebraço chega ao peito, ao quadril ou às coxas. As mãos ficam do peito para cima, e os joelhos
  dobrados do skate não alcançam o caminho dos socos.

| modo | golpe | quadros | prints (corpo + zoom + cabeça: perfil/rosto/cima) | resultado |
|---|---|---|---|---|
| skate | jab | início q1 / meio q3 / auge q6 | skate_jab_*, zoom_skate_jab_*, cab_skate_jab_* (folha_cab_skate_jab) | fora do rosto (vão claro no perfil, punho ≥ 5 cm fora do elipsoide da cabeça), tronco, quadril e coxas |
| skate | direto | início q1 / meio q3 / auge q6 | skate_direto_*, zoom_skate_direto_*, cab_skate_direto_* (folha_cab_skate_direto) | fora |
| skate | gancho | início q1 / meio q3 / auge q6 | skate_gancho_*, zoom_skate_gancho_*, cab_skate_gancho_* (folha_cab_skate_gancho) | fora |
| skate | uppercut | início q1 / meio q4 / auge q7 | skate_uppercut_*, zoom_skate_uppercut_*, cab_skate_uppercut_* (folha_cab_skate_uppercut) | fora |
| a pé | jab | início q1 / meio q3 / auge q6 | ape_jab_*, zoom_ape_jab_*, cab_ape_jab_* (folha_cab_ape_jab) | fora |
| a pé | direto | início q1 / meio q3 / auge q6 | ape_direto_*, zoom_ape_direto_*, cab_ape_direto_* (folha_cab_ape_direto) | fora |
| a pé | gancho | início q1 / meio q3 / auge q6 | ape_gancho_*, zoom_ape_gancho_*, cab_ape_gancho_* (folha_cab_ape_gancho) | fora |
| a pé | uppercut | início q1 / meio q4 / auge q7 | ape_uppercut_*, zoom_ape_uppercut_*, cab_ape_uppercut_* (folha_cab_ape_uppercut) | fora |
| a pé | guarda | q0 / q15 / q30 | ape_guarda_*, zoom_ape_guarda_*, cab_ape_guarda_* (folha_cab_ape_guarda) | fora |

### Distância REAL punho × rosto, medida pela malha
**Como foi medido** (`tools/ue/rs/i10_malha_punho_manga.cs`, no editor, fora do Play, com a trava às 18:56–18:59):
- As malhas são assadas na pose do jogo.
- Para cada mão, mede a menor distância entre os 733 vértices da pele da mão (malha `Digo_corpo_0`, vértices presos à mão e aos
  dedos) e os vértices da malha `Digo2_cabeca`.
- Cobre todos os quadros dos 4 socos, no skate e a pé, COM e SEM a correção.
- Saída completa em `saida_malha_punho.txt`.

**Menor distância em todos os quadros:**
- **COM a correção: 55 mm** (skate, uppercut q3).
- **SEM a correção: 1 mm** (o punho encostava no rosto).

Quadros citados pelo coordenador (mm, com / sem a correção):

| quadro (skate) | mão E × rosto | mão D × rosto |
|---|---|---|
| jab início q1 | 106 / 1 | 67 / 33 |
| jab meio q3 | 106 / 1 | 67 / 33 |
| direto início q1 | 104 / 2 | 70 / 30 |
| direto meio q3 | 97 / 34 | 65 / 38 |
| direto auge q6 | 111 / 1 | 249 / 249 |
| gancho início q1 | 110 / 2 | 63 / 46 |
| gancho meio q3 | 75 / 56 | 63 / 46 |
| uppercut início q1 | 106 / 1 | 80 / 16 |
| uppercut meio q4 | 118 / 1 | 85 / 85 |
| uppercut auge q7 | 127 / 2 | 239 / 239 |

**O que isso mostra:**
- Em nenhum quadro o punho fica a menos de 5,5 cm da pele do rosto.
- Na vista de frente para o rosto, o punho aparece sobre o queixo só porque está À FRENTE dele, na linha da câmera; ele não
  encosta. O perfil e a vista de cima da cabeça mostram o vão.

### Manga da camiseta (anel em volta do braço): já existia no clipe aprovado, não vem da correção
Nos prints, a manga da camiseta do Digo aparece como um anel aberto em volta do braço quando o braço sobe. Exemplos:
- `zoom_*_jab_auge_q6_maoE_*`;
- `cab_skate_jab_inicio_q1_maoD_perfil`;
- direto auge, uppercut auge.

Para saber a causa, rendi os mesmos quadros COM e SEM a correção (`prints/manga_*_SEM_correcao.png` × `..._COM_correcao.png`,
folha `folha_manga_com_sem.png`):
- skate jab q1 (perfil direito);
- skate jab q6 e a pé jab q6 (de frente);
- a pé direto q6 (perfil direito);
- skate uppercut q7 (perfil direito).

**Resultado:** o anel da manga aparece IGUAL sem a correção. Ou seja, já acontece com o golpe aprovado puro, também no soco a pé,
que não passa por `AplicarTronco`. Não vem de `AfastarPunhosDoRosto`, `GiroUmeroECotovelo`, `LimitarAducaoOmbro` nem
`RepartirTorcao`.

A causa está na roupa do avatar novo (`Digo_genies2`): a borda da manga segue o ombro e o peito, não o braço. Quando o braço sobe,
a abertura da manga fica parada e o braço passa por dentro dela.

Corrigir isso é mudar os pesos da camiseta do Digo, o que exige o Blender. O Blender é proibido neste lote, e isso também não faz
parte do pedido (a camiseta não é deste item). **Não mexi.** Fica para o coordenador ou o Eduardo decidirem: seria repesar a manga
nos ossos do braço (ArmTwist) no Blender.

**O que está provado:**
- O punho e o antebraço ficam fora da cabeça **por construção** em todo quadro, porque o elipsoide contém 100% da malha da
  cabeça. Os prints mostram o quadro inicial, o do meio e o auge.
- As juntas estão dentro dos limites da Biomecanica em todos os 60.222 casos da mistura completa (seção acima).

## Conferência contra regressão
`python conferir_soco_skate.py` → `APROVADO — soco no skate: clique/G liberados fora de manobra, só tronco e braços, pernas e
referencial do skate intactos.`

Ele reprova se:
- o clique voltar a excluir o skate;
- G/X no skate parar de socar;
- a conferência de juntas da mistura completa (`saida_conferir_juntas.txt`, gerada por `tools/ue/rs/i10_juntas_soco.cs`) não estiver APROVADA com 0 casos fora, ou estiver mais velha que o `PoseCalculadaGenies.cs`;
- sumirem os limites da correção (`LimitarAducaoOmbro`, `GiroUmeroECotovelo`, `RepartirTorcao`, cotovelo 145°, úmero 45°);
- o modo skate passar a mexer em `PoseCena`, `congelado`, `poseFixa`, `facing`, `PesoPernas`, passo ou `cc.Move`;
- `Apanhar` voltar a trocar a pose do skate;
- `AplicarTronco` sair de antes do `DepoisDaPose` ou deixar de pular quadril e pernas;
- a torção não for devolvida no fim.

No golpe a pé, o caminho do soco só é desviado quando `Skate.Ativo` é verdadeiro. A pé muda só a correção do corpo (punho fora do rosto e ombro ≤ −30° de adução), pedida pelo coordenador.

## Compilação
- 1ª rodada: o editor reaberto às 16:50 compilou o `Assembly-CSharp.dll` às 16:54 com 0 `error CS`.
- Correções (trava do Unity em 18:17–18:22, 18:24–18:26, 18:31–18:43 e 18:46–18:53, sem Play): `recompilar.cs`.
  - Dlls às 18:21, 18:25, 18:34, 18:37, 18:39, 18:41, 18:48 e 18:52 (a final, com a folga de 5 cm e os 5 pontos do antebraço).
  - A conferência de juntas foi rodada de novo às 18:52 com esse código: 60.222 casos, 0 fora, APROVADO.
  - Depois de cada uma, `so_play.cs` deu `play=False compilando=False`, e há 0 `error CS` no Editor.log.
  - A conferência confirma que o código carregado é o novo: `GiroUmeroECotovelo=True LimitarAducaoOmbro=True RepartirTorcao=True`.
- `Jogo.cs` também tem uma linha do item 07 (16:52, `IgnorarPipaCaidaNoF()`). As minhas linhas continuam lá.
- `git status ProjectSettings`: às 18:26 o editor regravou o `ProjectSettings.asset` (ícones de iPhone, não é deste item) e voltei
  com `git checkout --`. Às 18:53 estava sem mudança.

## Arquivos (para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Golpes.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/PoseCalculadaGenies.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogador.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs`
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção "Item 10")

Criados:
- `tools/pedidos_2026-12-02/10_soco_skate/RELATORIO.md`
- `tools/pedidos_2026-12-02/10_soco_skate/conferir_soco_skate.py`
- `tools/pedidos_2026-12-02/10_soco_skate/saida_conferir_juntas.txt`
- `tools/pedidos_2026-12-02/10_soco_skate/prints/` (416 PNG, inclui os 10 `manga_*.png`) e `folha_*.png` (28 folhas, inclui `folha_manga_com_sem.png`)
- `tools/ue/rs/i10_prints_soco_skate.cs` (prints do editor fora do Play; só leitura)
- `tools/ue/rs/i10_juntas_soco.cs` (conferência de juntas da mistura completa no editor, fora do Play; só leitura)
- `tools/ue/rs/i10_malha_punho_manga.cs` (distância punho × rosto pela malha e prints da manga com/sem correção; só leitura)
- `tools/pedidos_2026-12-02/10_soco_skate/saida_malha_punho.txt`
- `tools/ue/rs/i10_cabeca_digo.cs` (leitura da malha da cabeça do Digo que deu `ROSTO_CENTRO`/`ROSTO_SEMI`)
- `tools/pedidos_2026-12-02/10_soco_skate/antes/PoseCalculadaGenies_antes_punho_2026-12-02.cs.txt` (cópia antes da correção do punho)
- `tools/pedidos_2026-12-02/10_soco_skate/antes/PoseCalculadaGenies_antes_folga_2026-12-02.cs.txt` (cópia antes da folga de 5 cm)
- `tools/pedidos_2026-12-02/10_soco_skate/antes/{Golpes,PoseCalculadaGenies,Jogo,Jogador}_2026-12-02.cs.txt` (cópias de antes)

Apagados: nenhum arquivo do projeto. Removi da minha pasta o `conferir_juntas_soco_skate.py` (só contava quatérnios, sem a correção), substituído pelo `i10_juntas_soco.cs`.

## Status
**APLICADO.**
- Soco no skate liberado, só no tronco e nos braços.
- Guarda fora do rosto, a pé e no skate: a pele do punho fica a pelo menos 55 mm da pele do rosto em todos os quadros, medido pela
  malha.
- Juntas da mistura completa dentro da Biomecanica em 60.222 de 60.222 casos.
- Compilado com 0 error CS; ProjectSettings sem mudança.
- Travas soltas (Unity às 18:59).

**Fora do item, para decidir:** o anel da manga da camiseta do Digo existe igual no golpe aprovado sem nenhuma correção (provado
pelos prints com e sem). É peso de roupa, e corrigir exige o Blender.

## Resumo para o coordenador
1. Pedido: socar em cima do skate. Causa: Jogo.cs:441 excluía o skate (e exigia `grounded`), e o G/X só socava pelo passo a pé
   (Jogador.cs:605, hoje 612), que não roda no skate.
2. Clique esquerdo e G/X no skate dão os socos aprovados só no tronco e nos braços; pernas, shape e direção ficam do skate; não
   soca em manobra; chute só a pé.
3. Código: Golpes.cs, Jogador.cs, Jogo.cs e PoseCalculadaGenies.cs (`AplicarTronco`, `RepartirTorcao`, `RestaurarTronco`,
   `AfastarPunhosDoRosto` = `LimitarAducaoOmbro` + `GiroUmeroECotovelo`). Skate.cs não foi tocado.
4. Lei do corpo: punho da guarda fora do rosto, a pé e no skate (elipsoide que contém a cabeça); a correção não muda a direção do
   braço, punho nem torção.
5. Juntas da mistura completa no editor (fórmulas e limites da Biomecanica): 60.222 casos, 0 fora. Sem as correções eram 612.
6. Compilado com a trava, sem Play: 0 error CS (dll final às 18:52); ProjectSettings sem mudança.
7. Prints: 416 PNG, inclui os 10 manga_* (4 socos no skate + 4 a pé + guarda; corpo, zoom nas mãos, vistas pela cabeça e manga com/sem correção; 28 folhas, com folha_manga_com_sem.png). Guarda 5 cm fora do rosto
   e à frente do queixo, com vão claro no perfil. Nenhuma mão ou
   antebraço no rosto, tronco, quadril ou coxas.
8. `conferir_soco_skate.py`: APROVADO. Reprova se a conferência de juntas não passar ou ficar mais velha que o código.
9. Distância punho × rosto pela malha: mínimo de 55 mm com a correção (eram 1 mm sem ela). De frente o punho só cobre o queixo
   na linha da câmera, sem encostar.
10. Fora do pedido: a manga da camiseta do Digo vira anel com o braço levantado, já no golpe aprovado sem correção (prints com/sem).
    Corrigir é peso de roupa no Blender. O skate sozinho já tinha torção de até 74° na mão.
