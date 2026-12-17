# Biomecânica do basquete (rodada 1 das animações dos NPCs)

Pesquisa de 13/10/2026 para roteirizar `bq_drible_parado`, `bq_drible_andando`, `bq_arremesso`, `bq_bandeja` e
`bq_passe_peito` pelos ângulos reais, com cadeia proximal→distal e timing medido. Limites humanos de cada junta:
`tools/animacao/biomecanica.py` (AAOS/Kapandji). Esqueleto Genies aqui tem 1,29 m; tudo é escalado por ESC = 1,29/1,70.

## Limites humanos usados (graus)
quadril flexão ≤125 / extensão ≤20 / abdução ≤45 / adução ≤25; joelho flexão ≤140, sem hiperextensão (>5°), valgo ≤8°;
tornozelo −20 (ponta para cima) … +35 (ponta para baixo); coluna flexão ≤60 / extensão ≤30 / rotação ≤45;
pescoço ±50/60; ombro flexão ≤180 / extensão ≤55; cotovelo flexão ≤145, sem hiperextensão; punho flexão ≤75 / extensão ≤70.

## Drible (parado e andando)
Fontes: Katsuhara et al. 2010; ISBS 2011 "Comparison of the hand-dribbling motion between skilled and unskilled"
(VICON 250 Hz, 10 hábeis × 30 não hábeis); estudo de corte com drible (joelho inicial 40,2 ± 9,5°).
- Hábeis **mantêm a mão mais tempo na bola** e pegam/soltam mais baixo: altura de pegada 40,3 ± 2,9 % da estatura,
  altura de soltura 32,5 ± 2,2 % (não hábeis: 56 % e 42 %). O contato é longo (≈40 % do ciclo da batida): a mão
  recebe a bola subindo, acompanha e **empurra** (não bate) até soltar.
- O controle vem de rotação interna/externa + adução/abdução do **ombro** e pronação/supinação do **antebraço**,
  com flexão/extensão do cotovelo; o punho faz flexão palmar no empurrão, dedos abertos sobre a bola.
- Frequência de batida parado ≈ 1,6–2 Hz (ciclo 0,5–0,6 s). Bola empurrada para baixo a ~1,5–2 m/s; quica (restituição ≈0,8).
- Postura: joelhos ≈ 35–45° de flexão, quadril ≈ 30–40°, tronco inclinado 15–20° à frente, cabeça erguida (olha o jogo,
  não a bola), braço livre à frente protegendo. Andando: a bola fica à frente-direita, uma batida por passo, o centro de
  gravidade mais baixo no instante da pegada.
- Roteiro adotado (adulto 1,70): pegada da bola a 0,68 m (40 %), soltura a 0,55 m (32 %), ciclo 18 q (0,6 s), contato
  q0–7 (recebe, acompanha 4 cm para cima, empurra), queda livre + quique q7–11, subida q11–18 até a mão.

## Arremesso (jump shot)
Fontes: "Kinematic analysis of the basketball jump shoot with a backward take-off" (joelho dir. 115° / esq. 102° de ângulo
interno antes do salto = ~65–78° de flexão; cotovelo 72–88° de ângulo interno no início = ~95–108° de flexão; **164° na
soltura** = 16° de flexão); PeerJ 2025 (12 universitários): tempo do arremesso 0,58 ± 0,10 s (meia distância),
**ângulo de soltura 54 ± 7°**, entrada 39 ± 4°; velocidades angulares de pico: punho 1.733°/s, cotovelo 1.658°/s,
joelho 743°/s, quadril 387°/s (cadeia: joelho → cotovelo → punho, do lento para o rápido); soltura **logo após o pico
do salto**; a maior flexão de joelho é na fase preparatória; salto o mais vertical possível.
- Roteiro adotado: preparação 0,30 s (joelhos 65°, quadril 55°, tronco 10°, bola no "bolso" na altura do peito, cotovelo
  100°); propulsão 0,20 s (extensão joelho/quadril, bola sobe à testa, cotovelo ≈ 90°); salto de ~25 cm (0,45 s no ar);
  soltura 0,05 s depois do pico com cotovelo 164°, ombro 150° de flexão, punho em flexão palmar de 60° (dedos para o
  aro); mão-guia esquerda sai da bola 2 q antes; aterrissagem amortecida (joelhos 40°); bola em parábola de 52°.

## Bandeja (lay-up)
Fontes: ISBS 2012 "Effects of fatigue during the take-off phase of basketball lay-up" (7 homens, 3D): no contato do pé de
impulsão **quadril 29 ± 9°, joelho 21 ± 5°, tornozelo 31 ± 4° plantar**; amplitude na impulsão quadril 21°, joelho 25°,
tornozelo 11°; **velocidade de saída 2,39 ± 0,19 m/s** (≈ 29 cm de salto); estudo de captura: joelho ≈ 99° de ângulo
interno pouco antes da saída; velocidade angular do tornozelo é o maior preditor da altura.
- Dois passos (direito, esquerdo), impulsão no esquerdo, **joelho direito sobe** (quadril ≈ 90°, joelho ≈ 90°), a bola
  vai das duas mãos no peito para a mão direita acima da cabeça; soltura no pico com cotovelo ≈ 160°, punho estende e
  "quebra" para a tabela; pouso nos dois pés com joelhos ≈ 40°.
- Roteiro adotado: passo 1 q0–8, passo 2 q8–16 (contato do esquerdo com joelho 21°→46° na impulsão), saída q18 a 2,4 m/s
  vertical + 1,4 m/s à frente, pico q25 (29 cm), soltura q26, pouso q33, amortece até q38.

## Passe de peito
Fontes: EMG 2026 (tríceps é o motor principal, atletas experientes ativam antes e mais curto); passe em cadeira de rodas
(3D): extensão do cotovelo e **flexão palmar do punho** com pico perto da soltura, velocidade inicial 5,3 m/s sentado
(≈ 7–8 m/s em pé com o passo); revisão: participam ombro, tronco e pernas (passo à frente).
- Roteiro adotado: bola no peito com cotovelos ≈ 95° apontando para baixo e um pouco para fora; passo do pé esquerdo
  (0,35 m) junto com a extensão dos cotovelos até 170° (sem hiperextensão) em 0,25 s; na soltura os antebraços pronam
  e os punhos flexionam (polegares para baixo, palmas para fora); bola sai a 7,5 m/s quase reta, altura do peito.

## Como entra no gerador
`tools/animacao/basquete/basquete.py`: cada movimento é roteirizado nesses ângulos/tempos; a cada quadro a classe
`Biomecanica` mede todas as juntas e qualquer violação bloqueia a entrega (nada é mostrado com junta fora dos limites).

## Defesa: base e deslize lateral (pesquisa de 15/10/2026)
Fontes: Miyazaki Univ. 2015 ("Evaluation of Movement Speed and Reaction Time in the Various Posture at the Defense in
Basketball", 19 jogadoras): de 4 combinações de quadril/joelho, a de **quadril 30° e joelho 30°** deu a maior velocidade
inicial do tronco e a maior força no chão no passo lateral. J. Med. Biol. Eng. 2009 (13 jogadoras de elite, passo lateral
de corte): joelho inicial 34,5° sem bola e 40,2° com drible. Sensors 2024 (24 jogadoras, deslize lateral): situações não
previstas aumentam a flexão do joelho. Não há estudo com o ângulo do tronco na defesa → lei da postura atlética (tronco 20–30°).
- Base de defesa adotada: pés afastados ~1,5× a largura dos ombros, ponta dos pés virada levemente para fora, peso na frente
  do pé (calcanhar leve, 4–6°), joelhos 32–38°, quadril 30–35°, tronco 25°, cabeça erguida olhando o atacante; um braço
  alto (contestar o passe/arremesso) e o outro aberto baixo (linha de passe), palmas para a frente; troca de peso lenta.
- Deslize lateral adotado: passo do pé da frente para o lado, pé de trás acompanha deslizando baixo (2–3 cm do chão), pés
  NUNCA se cruzam nem chegam mais perto que a largura dos ombros, quadril na mesma altura (sem pular), tronco fixo,
  braços abertos. Ciclo de 16 q (0,53 s, 2 passos), 0,8 m/s em escala de adulto. Desvio do pé (inversão/eversão) ≤ 30°:
  largura limitada para a canela não inclinar mais de ~20°.
- Fontes: https://cir.nii.ac.jp/crid/1050288789739773952 , https://doaj.org/article/94ea47a29dee42fc9857f3f17629a909 ,
  https://scholar.lib.ntnu.edu.tw/en/publications/kinematics-and-kinetics-of-knee-and-hip-position-of-female-basket-2/

## Contestar, toco e rebote (pesquisa de 15/10/2026)
Fontes: Jamkrajang et al. 2022 (J. Hum. Kinet., 14 jogadoras, pouso do toco): o defensor ERGUE o braço e depois salta; o
pouso com o lado do braço dominante tem mais força e mais flexão/abdução do joelho. J. Appl. Biomech. 2025 (32 jogadores):
esticar um ou os dois braços no ar para pegar a bola deixa o pouso mais DURO (menos flexão de quadril e joelho) → recomendam
pouso macio. Clin. Biomech. 2012 (pegada acima da cabeça + pouso, 25 atletas).
- Contestar adotado: sem salto (sem falta), sobe na ponta dos pés (calcanhar 20–22°), joelhos 38 → 15°, braço do lado da bola
  na vertical (ombro ~165°, cotovelo ~10°), palma virada para o arremessador; o outro braço aberto; volta à base.
- Toco adotado: preparação (joelhos 50°), salto de 2 pés (parábola real, ~0,25 m na escala), braço sobe esticado e a palma toca
  a bola no pico (contato na malha ≤ 1 mm), punho "bate" para baixo; pouso MACIO (joelhos ~50°) e volta à base.
- Rebote (próxima rodada): salto de 2 pés, braços esticados, pega com as duas mãos no pico e traz a bola ao peito com os
  cotovelos abertos durante o pouso macio.
- Fontes: https://figshare.cardiffmet.ac.uk/articles/journal_contribution/The_effect_of_arm_dominance_on_knee_joint_biomechanics_during_basketball_block_shot_single-leg_landing/21206111 ,
  https://pure.jbnu.ac.kr/en/publications/evaluation-of-leg-joint-injury-risk-following-aerial-basketball-c/ ,
  https://ro.uow.edu.au/hbspapers/3019

## Passe quicado, receber e pegar do chão (pesquisa de 15/10/2026)
- Passe quicado (guias de treino: Human Kinetics "Stationary Partner Passing", basketballforcoaches.com): é o passe de peito
  empurrado PARA BAIXO; cotovelos estendem, polegares giram para baixo (giro para trás na bola); quica a ~2/3 do caminho
  (uma fonte diz 3/4) e chega ao recebedor entre o joelho e a cintura. Adotado: soltura um pouco mais baixa que o passe de
  peito, braços terminam à frente e para baixo, quique a 2/3 de 3 m (e = 0,80).
- Receber: mãos como alvo à frente do peito (palmas para a frente/lados, polegares para dentro), braços quase esticados; na
  chegada a bola é "amortecida" trazendo as mãos ao peito (cotovelos dobram), base atlética (joelhos ~30°, tronco ~20°).
- Pegar do chão (agachamento x "stoop", estudo coreano de 26 homens; revisão de Schoenfeld sobre agachamento): agachar usando
  quadril, joelho e tornozelo; com o limite de 20° de dorsiflexão da lei, o agachamento tem calcanhar levemente erguido
  (15–20°), joelhos ~70–80°, quadril ~80°, tronco ~45–55° com as costas retas; as duas mãos pegam a bola dos lados e
  ela sobe ao peito enquanto ele levanta.
- Fontes: https://uk.humankinetics.com/blogs/excerpt/stationary-partner-passing , https://www.basketballforcoaches.com/bounce-pass/ ,
  https://koreascience.or.kr/journal/JMGHBV/v25n11.page?lang=ko , https://www.lookgreatnaked.com/articles/squatting_kinematics_and_kinetics.pdf

## Crossover e drible protegido (pesquisa de 15/10/2026)
Fontes: Hashizume, Ae & Takenaka (ISBS 2014, crossover e inside-out entre cones, 3D): nos HÁBEIS o centro de massa segue
acelerando durante a troca de direção (difícil de antecipar); Hashizume, Ae & Otsu (ISBS 2011/12, finta com drible): passo
grande SEM balançar o centro de massa é fácil de defender — "sacudir" o corpo é o que engana; Hirata et al. (ISBS 2011): contato
da mão, alturas de pegada/soltura (já usados no drible parado); corte com drible: joelho inicial ~40°.
- Crossover adotado (laço 36 q = D→E→D): a mão pega do lado (0,30 m), empurra para baixo e para o centro (contato 39 % do ciclo),
  a bola quica entre os pés e sobe à outra mão; o peso/tronco/quadril balançam junto com a bola; a mão que soltou volta à guarda.
  Bola mais baixa que no drible parado (pegada 42 %, soltura 36 % da altura).
- Drible protegido adotado: corpo de lado para o defensor (ombro esquerdo à frente), bola baixa (pegada 36 %, soltura 30 % da altura)
  do lado de trás, batida mais rápida (0,5 s), braço da frente dobrado protegendo (sem empurrar), joelhos ~50°, tronco ~30°.
- Fontes: https://ojs.ub.uni-konstanz.de/cpa/article/view/6030 , https://ojs.ub.uni-konstanz.de/cpa/article/view/6896 ,
  https://ojs.ub.uni-konstanz.de/cpa/article/view/4779/4419

## Base de ataque (ameaça tripla) e parada brusca (pesquisa de 15/10/2026)
- Ameaça tripla (guias: mojo.sport "What Is the Triple-Threat Position?", hoopsbeast.com): pés na largura dos ombros, joelhos
  dobrados, peso na frente do pé (calcanhar leve), bola BAIXA e protegida junto ao quadril, cabeça erguida olhando a cesta;
  dali arremessa, passa ou dribla. Adotado: bola no quadril direito com as duas mãos, joelhos ~35°, tronco ~20°, troca de peso viva.
- Parada brusca de 2 pés (JSSM "stop-jump" de 1 e 2 pés, 10 sujeitos): 2 pés → joelho ~38° no contato e ~85° de pico no
  pouso (1 pé dobra menos = mais risco). Frontiers 2022 (181 universitários): pousar com pouca flexão do joelho antecede
  tendinopatia. Adotado: chega correndo, pequeno salto, pousa com os DOIS pés ao mesmo tempo, joelho 38° → ~70° (limite do
  tornozelo da lei) e volta à base, bola no peito.
- Fontes: https://mojo.sport/coachs-corner/what-is-the-triple-threat-position/ , https://jssm.org/jssm-10-151.xml-Fulltext ,
  https://www.frontiersin.org/articles/10.3389/fspor.2022.847945/pdf

## Correr (pesquisa de 16/10/2026)
- Adolescentes (53, 16 anos, vídeo 2D, Weill Cornell): joelho 13,2° ± 3,8° no contato e 44,5° ± 3,6° de pico no apoio.
  Crianças de ~9 anos (Auckland): comprimento da passada e tempo de contato ligados ao desempenho; oscilação do centro de massa não.
- Adotado: laço de 20 q (cadência 180 passos/min), apoio 34 % por pé, fase de voo real (quadril em parábola com g), joelho ~13° no
  contato, balanço com joelho dobrado ~90°, braços a ~90° balançando ao contrário das pernas, tronco 10° (14° driblando).
- Drible correndo: 1 quique por passada, bola à frente e à direita (0,46 m), altura de cintura (pegada 50 %, soltura 44 %).
- Fontes: https://vivo.weill.cornell.edu/display/pubid39108456 , https://researchspace.auckland.ac.nz/handle/2292/59822
