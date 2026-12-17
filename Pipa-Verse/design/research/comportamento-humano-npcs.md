# Comportamento humano para NPCs críveis — Reelo City

> Referência de pesquisa para o sistema de NPCs do Pipa Verse. Data: 08/10/2026.
> Objetivo: NPCs que andam, param, olham, cumprimentam, puxam papo, reclamam, xingam e às vezes partem pra briga, sem parecer robô.
> Convenção: **[fonte]** = número medido em estudo citado; **[design]** = valor proposto por nós a partir das fontes (ajustar em Play).

---

## 1. Locomoção humana real

### 1.1 Velocidade de caminhada (ritmo "normal", em linha reta)

Meta-análise de Bohannon & Andrews (23.111 pessoas, 41 estudos), por década de idade, em m/s **[fonte]** — [Normal walking speed: a descriptive meta-analysis](https://bacpar.csp.org.uk/node/338279), tabela reproduzida em [U. Toronto – Walking speed age- and sex-specific normative values](https://www.physicaltherapy.utoronto.ca/sites/default/files/assets/files/11walking-speed-age-and-sex-specific-normative-values-final.pdf):

| Idade | Homens | Mulheres |
|---|---|---|
| 20–29 | 1,36 | 1,34 |
| 30–39 | 1,43 | 1,34 |
| 40–49 | 1,43 | 1,39 |
| 50–59 | 1,43 | 1,31 |
| 60–69 | 1,34 | 1,24 |
| 70–79 | 1,26 | 1,13 |
| 80–99 | 0,97 | 0,94 |

**Dado brasileiro importante:** no estudo SABE (São Paulo, 1.191 idosos ≥ 60 anos), a média foi **2,7 km/h ≈ 0,75 m/s**, e 97,8% não conseguem andar a 1,2 m/s (o padrão dos semáforos da CET) — [Exame: 97,8% dos idosos não atravessam no tempo do semáforo](https://exame.com/brasil/em-sp-978-dos-idosos-nao-atravessam-a-rua-no-tempo-do-semaforo). Ou seja: **idoso de periferia brasileira anda bem mais devagar que a tabela internacional** (tabela mede gente saudável em laboratório). Em Macapá, 76,4% dos idosos ficaram abaixo de 1,2 m/s ([TCC UNIFAP](https://repositorio.unifap.br/items/1d3b9fa2-6764-4ef9-a0f5-83ec44fffd82)).

Ritmo cultural: no estudo de "ritmo de vida" de 31 países (velocidade em 60 pés no centro da maior cidade), **as cidades latino-americanas ficaram entre as mais lentas**, Japão e Europa Ocidental as mais rápidas — [Levine & Norenzayan 1999, PDF](https://deepblue.lib.umich.edu/bitstream/handle/2027.42/67419/10.1177_0022022199030002003.pdf). Na periferia, fora do horário de ida ao trabalho, o "passeio" é lento.

**Faixas propostas para Reelo City [design]** (média ± desvio, sortear por NPC e manter fixo):

| Perfil / contexto | Velocidade (m/s) |
|---|---|
| Criança 6–10 andando com adulto | 1,0–1,2 (com corridinhas de 2–3 m/s) |
| Criança/adolescente solto (pipa, bola) | anda 1,2–1,4; corre 3–5 |
| Adulto indo ao trabalho (5h30–8h) | 1,40–1,60 |
| Adulto em passeio / fim de tarde | 1,00–1,20 |
| Grupo de 2–4 conversando | 0,95–1,15 (ver abaixo) |
| Idoso(a) | 0,60–0,90 (com bengala 0,45–0,65) |
| Pessoa com sacola de feira / carregando botijão | 0,8–1,1 |
| Pessoa olhando o celular | −10 a −15% da sua velocidade normal |
| Ladeira/escadaria do morro subindo | −25 a −40% |

Desvio-padrão entre indivíduos: **0,2 m/s** (valor usado no modelo calibrado de Moussaïd et al., média 1,3 m/s) — [Moussaïd et al. 2010, arXiv](https://arxiv.org/pdf/1003.3894).

### 1.2 Grupos andando juntos

Mesmo estudo ([PLoS ONE, PMC2850937](https://www.ncbi.nlm.nih.gov/pmc/articles/PMC2850937/)) **[fonte]**:
- **55% (dia útil) a 70% (sábado em rua comercial)** dos pedestres andam em grupo; só ~1/3 anda sozinho.
- Grupos de 2–4 são os comuns; ≥5 é raro (se dividem em subgrupos de 2–4).
- Velocidade cai linearmente com o tamanho do grupo: **v ≈ 1,26 − 0,04·n** (baixa densidade) e **1,24 − 0,08·n** (densidade moderada). Ex.: dupla 1,18 m/s; quarteto 1,10 m/s (baixa densidade).
- Em baixa densidade andam **lado a lado** (linha perpendicular ao caminho). Ao apertar, a linha vira **V** (aberto para a frente, pra se verem) e quartetos viram **U**. Em viela estreita, viram **fila indiana**.
- A interação social reduz a velocidade do grupo em ~17% na simulação.

**Para o jogo:** no sábado e fim de tarde, gerar 60–70% dos pedestres em grupos (duplas majoritárias). Grupos viram a cabeça uns para os outros ao falar.

### 1.3 Passo, cadência, aceleração e parada

- Cadência típica adulta: **~100–120 passos/min**; 100 passos/min ≈ intensidade moderada — [Tudor-Locke et al. 2018, revisão](https://pmc.ncbi.nlm.nih.gov/articles/PMC6029645). Velocidade = cadência × comprimento do passo, logo 1,33 m/s ≈ 110 passos/min × 0,73 m **[design, derivado]**. Idosos: passo mais curto (0,50–0,60 m), cadência parecida ou menor.
- **Regra para animação:** ao mudar velocidade, mude principalmente o **comprimento do passo** em velocidades baixas e a **cadência** perto do limite; nunca só acelerar a animação (efeito "patinação").
- **Partida:** a velocidade de regime é alcançada **no 3º passo**, em ~2,5–3,7 m — [estudo em rampas, Konstanz](https://ojs.ub.uni-konstanz.de/cpa/article/view/1909/1778); idosos da comunidade precisam de ~2,5 m ([World Physio](https://www.world.physio/congress-proceeding/distance-achieve-steady-state-walking-speed-comfortable-walking-community)).
- **Parada planejada:** ~2 passos de frenagem, com queda de velocidade nos 3 últimos passos ([revisão de gait termination, Deakin](https://dro.deakin.edu.au/articles/journal_contribution/Gait_termination_a_review_of_experimental_methods_and_the_effects_of_aging_and_gait_pathologies/20539698)). No modelo de força social, tempo de relaxação para a velocidade desejada **τ = 0,5 s** ([Moussaïd 2010](https://arxiv.org/pdf/1003.3894)).
- [design]: aceleração de saída 0,8–1,2 m/s², frenagem 1,0–1,5 m/s²; parada sempre com pé de apoio plantado (sem deslizar).

### 1.4 Como as pessoas desviam umas das outras

**[fonte]**
- Desvio começa por antecipação: desvio inicial de trajetória a **~4,5 m** do obstáculo (Gérin-Lajoie); "zona de segurança" média **~3,7 m** (Cinelli & Patla); olhar mais intenso no outro pedestre a **~4 m** (Kitazawa) — compilado em [Ecological data… collision avoidance, arXiv 2406.06084](https://arxiv.org/pdf/2406.06084).
- Pares de pedestres só corrigem a rota quando a **distância mínima prevista (MPD) < ~1 m**; ajustam o mínimo necessário e terminam a manobra **antes** de se cruzarem — [Olivier et al., Minimal predicted distance](https://hal-univ-rennes1.archives-ouvertes.fr/hal-00759480).
- Encontro perpendicular gera distância de desvio maior que frente a frente ([Parisi et al., CONICET](https://ri.conicet.gov.ar/handle/11336/46565)).
- Pedestres olham **muito mais o chão** que os outros pedestres; pedestres que se aproximam recebem menos atenção que obstáculos fixos — [Kitazawa & Fujiyama, UCL](https://discovery.ucl.ac.uk/id/eprint/19121/).
- Lado: em países de mão de direção à direita (Brasil), a convenção informal é **manter a direita** e desviar para a direita; não achei estudo específico do Brasil (fontes são fóruns: [ex.](https://boards.straightdope.com/t/traffic-rules-for-the-sidewalk-yes-or-no/547507)). **[design]**: 70–80% desviam pela direita; o resto escolhe o lado com mais espaço.

**Regras para o jogo [design]:**
1. Prever a trajetória do outro 3–4 s à frente; se MPD < 1,0 m, iniciar desvio a 3,5–4,5 m.
2. Desvio pequeno e suave (deslocamento lateral 0,4–0,7 m), retorno à linha depois de passar.
3. Quem tem "prioridade social" (idoso, mulher com criança, quem carrega peso) desvia menos; jovem desvia mais — e um jovem "marrento" pode **não** desviar (gatilho de esbarrão, seção 5).
4. Último 1,5 m: rotação de ombro (girar o tronco 20–40°) em vez de mudar a rota — é o que se vê em viela.

### 1.5 Calçada estreita e viela

- Viela de 1,0–1,5 m: só cabe uma pessoa passando por outra de lado. Comportamento real: **um para e encosta na parede** (normalmente o mais novo ou quem está mais perto de uma reentrância/porta), o outro passa com ombro virado e um "com licença" / "dá licença, tia" / aceno de mão.
- Escadaria do morro: quem desce cede para quem sobe carregando peso.
- Calçada com obstáculo (carro em cima da calçada, entulho, cadeira de quem está na porta): pedestre **vai para a rua** e volta, olhando para trás 1 vez por cima do ombro se houver ruído de moto/carro.
- **[design]** Pontos de "espera para passar" marcados no navmesh das vielas (reentrâncias, portas) para o NPC encostar; tempo de espera 0,5–2 s.

### 1.6 Atravessar fora da faixa (jaywalking)

**[fonte]**
- Fortaleza, 540 pedestres em 11 cruzamentos com semáforo: ~70% usaram a faixa, 15% parcialmente, **17% não usaram** — [UFC/BDTD](https://bdtd.ibict.br/vufind/Record/UFC-7_88e0aee35b1e6f2afccf7743b515fc75).
- França, 8.000 pedestres: **64% desrespeitam o vermelho mesmo com espera curta, 80% com espera longa** (90–300 s); limite de aceitação < 90 s — [Speisser et al.](https://www.scipedia.com/public/Speisser_et_al_2018a).
- Tempo máximo tolerável de espera (85º percentil) **~90 s**, só ~50 s em ilha central ([SWOV](https://swov.nl/en/publicatie/survival-analysis-pedestrians-maximum-waiting-time-signalized-intersections)); em Katmandu, ~35% nem consideram esperar ([estudo](https://doaj.org/article/7682a156c97b4a1f92e6900ee5bad4d1)).
- Motoristas em SP **não cederam a vez em 75,7%** dos encontros na faixa ([CET NT 265](https://www.cetsp.com.br/media/1079496/NT265.pdf)) — o pedestre brasileiro aprende a não confiar na faixa.
- A presença de outro infrator aumenta a chance de atravessar (efeito "manada").

**Para Reelo City [design]:** em rua de bairro sem semáforo, 60–80% atravessam onde estiverem (no meio da quadra), escolhendo a brecha: olham **esquerda-direita-esquerda** (2–3 viradas de cabeça, 0,4–0,8 s cada), aceitam brecha de **≥ 4–6 s** até o carro chegar (idoso exige 7–10 s), atravessam **acelerando ~20–30%** (adulto dá corridinha de 2–3 passos se o carro estiver a < 5 s). Se um atravessa, outros do grupo/ponto o seguem com probabilidade 0,6.

---

## 2. Proxêmica e olhar

### 2.1 Distâncias (Hall) e o Brasil

Zonas de Hall (1966) — [Proxemics, resumo](https://en.wikipedia.org/wiki/Proxemics): **íntima 0–45 cm; pessoal 45–120 cm; social 1,2–3,6 m; pública > 3,6 m**.

Estudo com 8.943 pessoas de 42 países (Sorokowska et al. 2017) — [BPS Research Digest](https://www.bps.org.uk/research-digest/youre-my-space-how-preferred-interpersonal-distance-varies-across-world), [registro do artigo](https://digilab.uwr.edu.pl/en/dlibra/publication/58266/preferred-interpersonal-distances-a-global-comparison-sorokowska-agnieszka-sorokowski-piotr-frackowiak-tomasz-blazejewska-marta-molodovskaya-natalya):
- Distância com **estranho** numa conversa: de **~80 cm (Argentina, Peru)** a **~140 cm (Romênia)**; Reino Unido ~1 m.
- Quanto **mais quente o país, menor a distância** com estranhos. Mulheres e idosos preferem um pouco mais de distância (diferença pequena).
- O valor exato do Brasil não estava acessível nas fontes que abri; pela vizinhança cultural e o clima, **usar 0,75–0,95 m com estranho, 0,55–0,75 m com conhecido, 0,30–0,50 m com amigo próximo [design]**.

Brasil é **cultura de contato**: tapinha no ombro, mão no braço durante a conversa, abraço, "toca aqui". NPC amigável deve encostar (mão no ombro do jogador) em 10–20% das conversas com conhecidos **[design]**.

### 2.2 Formação de grupos de conversa (F-formation)

Kendon — [EMCA wiki](https://emcawiki.net/F-formation), [survey arXiv 2108.06181](https://arxiv.org/pdf/2108.06181):
- **o-space**: o espaço vazio no meio, que todos alcançam; **p-space**: anel onde os participantes ficam; **r-space**: o entorno que o grupo monitora.
- Duplas: **frente a frente**, **em L** (90°) ou **lado a lado**. Três ou mais: **semicírculo/círculo**.
- A formação é **mantida ativamente**: quando alguém chega, os outros dão meio passo para abrir espaço; quando alguém sai, o círculo se fecha.

**Para o jogo [design]:** grupo de conversa como smart object dinâmico com centro (o-space) de raio 0,4–0,8 m (2–3 pessoas) ou 0,8–1,2 m (4–6). Quando o jogador para a ≤ 1,5 m e de frente para o centro por > 2 s, o grupo "abre": 1–2 NPCs giram 30–60° e dão meio passo (é o convite natural para entrar na roda). Em esquina, grupo de jovens costuma ser **semicírculo encostado num muro/moto**, com o lado aberto para a rua (vigiam quem passa).

### 2.3 Olhar

**[fonte]**
- **Desatenção civil (Goffman):** estranhos se olham brevemente até **~2,4 m (8 pés)** e baixam o olhar ao passar; olhar fixo prolongado ("encarar") é quebra de norma lida como ameaça ou hostilidade — [revisão PMC10508291](https://www.ncbi.nlm.nih.gov/pmc/articles/PMC10508291/).
- Em elevador: ~metade dá uma olhada inicial e não olha mais; 35% dão 1–2 olhadas extras (mesma revisão).
- **Contato visual mútuo preferido: média 3,3 s; a grande maioria prefere entre 2 e 5 s** (≈500 pessoas de 56 países), sem depender de sexo ou personalidade — [Binetti et al. 2016, BPS](https://www.bps.org.uk/research-digest/psychologists-have-identified-length-eye-contact-people-find-most-comfortable).
- Ao andar, a maior parte das fixações vai para o **chão à frente** e numa região em cone; pedestres que se aproximam são fixados com mais intensidade a ~4 m ([Kitazawa & Fujiyama](https://discovery.ucl.ac.uk/id/eprint/19121/); [arXiv 2406.06084](https://arxiv.org/pdf/2406.06084)).
- **Celular andando** (Elche, Espanha, 3.301 pedestres): **29,7% usam o celular andando** — 10,9% interagindo com a tela, 11,5% só segurando, 4,3% falando, 3% de fone. Por idade: **18–35 anos 45,1%** (19,3% olhando a tela), 10–18 anos 39,6%, 35–65 anos 22,5%, >65 anos 8,8% — [Fernández et al. 2020, JMIR](https://pmc.ncbi.nlm.nih.gov/articles/PMC7455880/). Quem digita/lê dá passos mais curtos e é menos estável; quem fala ao telefone anda mais devagar ([UBC/Kamloops](https://www.wellbeing.com.au/body/health/smartphone-walking-affects-behaviour.html)).

**Parâmetros [design]:**
- Pedestre andando: olha para o jogador **uma vez** quando ele entra a 4–8 m (duração 0,4–1,0 s), desvia; 30% dão uma segunda olhada a ~2 m. Conhecidos (memória positiva) sustentam 1,5–3 s e cumprimentam.
- Encarar: se o jogador olha (câmera mirando) um NPC a < 6 m por **> 3 s**, o NPC percebe; **> 5 s** vira provocação (seção 5). Ninguém deve sustentar olhar no jogador > 5 s sem motivo (senão é o "NPC robô").
- Movimento de olhos/cabeça: olhar vai na frente (olhos 0,05–0,1 s antes da cabeça, cabeça antes do tronco); cabeça gira no máximo ~60–70° antes de girar o tronco.
- Celular: sortear por idade conforme a tabela de Elche (ajustar para cima no Brasil, de uso intenso de WhatsApp: **[design]** jovens 45–55%).

---

## 3. Micro-comportamentos de quem está parado (idle)

O "NPC olhando para o nada" acontece por três motivos: corpo congelado, olhar fixo sem alvo e ausência de **motivo** para estar parado. Gente real parada sempre está **esperando algo, vigiando algo ou fazendo algo**.

**[fonte]**
- Oscilação postural em pé: o centro de pressão oscila continuamente com pico < 0,3 Hz ([J. Physiol. Anthropol.](https://jphysiolanthropol.biomedcentral.com/articles/10.1186/1880-6805-33-25/figures/2)) — corpo nunca fica parado; e a oscilação muda ao longo do tempo (não é estacionária).
- **Tocar o rosto: 23 vezes/hora** (estudantes filmados, [Kwok et al. 2015](https://pubmed.ncbi.nlm.nih.gov/25637115/)); revisão de 10 estudos dá média **~50/hora** ([PMC7350942](https://www.ncbi.nlm.nih.gov/pmc/articles/PMC7350942/)). Ou seja: **uma mão no rosto/cabelo a cada 1–3 min** é realista.
- Celular: ver 2.3 (jovens parados usam ainda mais que andando).

Não achei estudo com "trocas de peso por minuto" contáveis; os valores abaixo são **[design]**, calibrados por observação e pelos dados acima:

| Micro-ação | Frequência / duração |
|---|---|
| Respiração (peito/ombro) | contínua, 12–20 ciclos/min (sempre ligada, aditiva) |
| Oscilação postural leve | contínua, 0,1–0,3 Hz, amplitude 1–2 cm |
| Troca de perna de apoio | a cada 8–30 s (cansado/idoso: mais frequente) |
| Olhar em volta (virar a cabeça para um ponto de interesse) | a cada 3–10 s, duração 0,5–2 s |
| Seguir com o olhar quem passa a < 6 m | 40–70% das vezes, 0,5–1,5 s |
| Mão no rosto/cabelo/nariz/barba | a cada 1–3 min |
| Coçar (braço, nuca, costas) | a cada 2–5 min |
| Ajeitar roupa/boné/bermuda | a cada 2–4 min |
| Cruzar/descruzar braços, mão no bolso, mão na cintura | trocar postura de braço a cada 30–90 s |
| Tirar o celular, olhar, guardar | ciclo de 20 s a 3 min; ~30–50% do tempo parado em jovens |
| Bocejar / espreguiçar | 1 a cada 10–20 min (mais de manhã cedo e à noite) |
| Cuspir de lado, limpar suor (calor) | raro, 1 a cada 10–20 min, só certos perfis |
| Olhar o "relógio"/celular para ver a hora (quem espera ônibus/mototáxi) | a cada 1–2 min |
| Olhar na direção de onde vem o que espera (ônibus, amigo) | a cada 10–30 s |

**Regras anti-robô [design]:**
1. **Camadas aditivas**: base (pose) + respiração + oscilação + cabeça/olhar procedural + gestos ocasionais. Nunca um loop único de 5 s repetido.
2. **Alvo de olhar sempre definido**: pessoa passando, moto, pipa no céu, porta de loja, celular, o próprio companheiro de conversa. Se não houver alvo, olhar baixo/médio-distante e trocar a cada 3–10 s.
3. **Dessincronizar**: cada NPC começa o idle em fase aleatória e com velocidade de animação 0,9–1,1×.
4. **Motivo de estar parado**: todo NPC parado está num smart object (ponto de ônibus, porta de casa, balcão, esquina, campinho, laje) que define a pose e as micro-ações.
5. Sentados idem: trocar perna cruzada a cada 1–4 min, apoiar cotovelo no joelho, mexer no celular.

---

## 4. Rotina e vida de periferia brasileira

Contexto: o Censo 2022 contou **16.390.815 pessoas (8,1% do Brasil) em 12.348 favelas e comunidades urbanas**; Rocinha 72 mil moradores, Paraisópolis 58,5 mil — [Agência IBGE](https://agenciadenoticias.ibge.gov.br/en/agencia-news/2184-news-agency/news/41813-2022-census-16-4-million-persons-in-brazil-lived-in-favelas-and-urban-communities). A maioria é **gente trabalhadora**: em 2015, 53% dos trabalhadores de favela tinham carteira assinada; em 2020, o trabalho era a principal renda de ~71% e a economia das favelas movimentava R$ 119,8 bi/ano — [Agência Brasil / Data Favela + Locomotiva](https://agenciabrasil.ebc.com.br/geral/noticia/2020-01/moradores-de-favelas-movimentam-r-1198-bilhoes-por-ano). Na Rocinha, a associação estima ~2.000 mototáxis, cada um levando ~60 passageiros/dia ([EFE/ABC](https://www.abc.com.py/internacionales/2026/08/05/las-mototaxis-el-motor-que-mantiene-en-movimiento-a-la-mayor-favela-de-rio-de-janeiro/)); no Alemão o serviço roda 24 h ([RioOnWatch](https://rioonwatch.org/?p=26518)).

**Princípio de roteiro:** retratar a comunidade como ela é vista por quem mora — gente indo trabalhar cedo, comércio forte, criança na rua, vizinho que se conhece pelo nome, festa, igreja, pipa no céu. **Sem tráfico, sem armas, sem estereótipo de violência** no ambiente ambiente; conflito no jogo é briga de mão, de rua, e tem consequência social (vizinhos reclamam, comerciante te barra).

### 4.1 Agenda típica de um dia útil [design, baseado em rotina conhecida]

| Hora | O que acontece nas ruas |
|---|---|
| 4h30–6h | Primeiros trabalhadores descendo o morro rápido (1,5–1,6 m/s), mochila, marmita; padaria abrindo; mototáxi no ponto da entrada; gari começando |
| 6h–7h30 | Pico de descida para ônibus/trem; crianças do turno da manhã com uniforme e mães; cheiro de café, pão na chapa |
| 7h30–11h | Comércio abre (mercadinho, açougue, salão, barbearia, loja de pipa/linha); idosos na porta/janela; tias varrendo calçada; obra de laje (pedreiro) |
| 11h–13h | Tia da quentinha vendendo/entregando; crianças do turno da tarde saindo; almoço no bar/“PF” |
| 13h–17h | Calor: menos gente andando; jovens na sombra, na esquina, na laje; **pipa no céu** (tarde e fim de semana, principalmente com vento — julho/agosto é a temporada); campinho com pelada |
| 17h–19h | Volta do trabalho (subida lenta, cansada, sacola); crianças da tarde voltando; movimento máximo no comércio; culto/igreja (19h–21h em dias de semana) |
| 19h–23h | Bar/boteco com TV do jogo, sinuca; famílias na calçada em cadeira de plástico; jovens na esquina e na praça; lanchonete/espetinho |
| Sex/sáb noite | Baile/pagode/churrasco na laje, som alto; mais gente na rua até tarde |
| Domingo | Manhã: igreja, feira, futebol de várzea; tarde: churrasco, pipa, praia (RJ) |

Escolas brasileiras em periferia funcionam por turnos (manhã ~7h–11h30/12h; tarde ~13h–17h30); escolas de tempo integral existem mas não são a regra.

### 4.2 Papéis sociais (arquetipos jogáveis) [design]

| Papel | Onde/quando | Comportamento-chave |
|---|---|---|
| Comerciante (mercadinho, bar, barbeiro, dono da loja de pipa) | balcão/porta, 7h–22h | Conhece todo mundo, cumprimenta pelo nome, fiado, reclama de quem atrapalha a porta, é o "jornal" do bairro |
| Mototaxista | ponto (cadeira/encosto na moto), 24h com turnos | Chama cliente: "Moto, moto? Vai?"; conversa entre si; olha quem passa; buzina leve |
| Gari / agente de limpeza | rua, 5h–14h | Varre, conversa curta, reclama de lixo jogado: "Pô, acabei de varrer aí!" |
| Vendedor ambulante | ponto de ônibus, entrada do morro | Pregão: "Olha a água, o mate, o biscoito!" |
| Tia da quentinha | rota fixa 11h–13h | Simpática, "meu filho", "meu amor"; cobra quem deve |
| Idosos | porta, janela, banco da praça, cadeira na calçada | Observam tudo, conversam longo, dão conselho, reclamam de barulho/bola/moto |
| Crianças | rua, campinho, laje | Correm, gritam, soltam pipa, jogam bola na parede, pedem coisa ao jogador, "tio/tia" |
| Jovens na esquina/praça | 15h–23h | Grupo em semicírculo, celular, música, zoação, comentam quem passa |
| Pedreiro/obra de laje | manhã e sábado | Carrega saco, bate massa, pede ajuda |
| Pessoas de igreja | fim de tarde, domingo | Roupa social, Bíblia, cumprimentam com "A paz do Senhor"/"Fica com Deus" |
| Mães com criança | escola, mercado | Pressa, mão dada, chamam a criança: "Vem cá, menino!" |

### 4.3 Relações e códigos de convivência

- **Todo mundo se conhece** por apelido; o estranho é notado rápido (olhares e comentário baixo).
- **Respeito ao mais velho**: jovem fala "senhor/senhora", "tia/tio"; xingar idoso é mal visto por todos (os outros NPCs reagem contra o jogador).
- **Cumprimentar é obrigação**: passar por conhecido sem cumprimentar gera estranhamento ("Tá metido agora?").
- **Mexer com pipa alheia** (cortar com linha é parte do jogo; pegar pipa caída é "regra do aparou, é meu" — pipa voada é de quem pegar), mas **pegar pipa da mão de criança/roubar a lata de linha** é ofensa grave.
- **Bola no telhado / vidro quebrado**: gera bronca de adulto.
- **Porta da loja / ponto do mototáxi** são "território" de quem está ali; ficar parado na frente atrapalhando gera reclamação.
- Comunidade se protege: se o jogador bate em alguém sem motivo, comerciantes passam a negar atendimento e vizinhos chamam a atenção (memória coletiva, seção 7).

---

## 5. Interação com estranhos e com o jogador

### 5.1 Cumprimentos (por distância e familiaridade) [design]

| Situação | Gesto | Fala |
|---|---|---|
| Estranho cruzando a 3–6 m | aceno de cabeça para cima (queixo), 0,3 s | (nada) ou "E aí." |
| Conhecido a 5–10 m | mão levantada / joinha | "Fala, Digo!", "Coé, meu parceiro!" (RJ), "Salve, mano!" (SP) |
| Conhecido ao lado | toca aqui / soquinho / tapinha no ombro | "Fala tu, tranquilo?", "Firmeza?", "Suave?" |
| Idoso | aceno com a mão, sorriso | "Bom dia, meu filho.", "Boa tarde, Deus abençoe." |
| Comerciante | do balcão | "Fala, campeão! Vai querer o quê hoje?", "Opa, chega aí." |
| Criança | aceno animado | "Ô tio! Tio, me dá uma pipa?", "Tio, chuta a bola aqui!" |
| Gente de igreja | | "A paz do Senhor.", "Fica com Deus." |

Resposta do NPC quando o jogador cumprimenta: "Tranquilo, e tu?", "Na luta, né.", "Tudo nos conformes.", "Graças a Deus."

### 5.2 Chamar alguém

"Ô, psiu!", "Ô, moço!", "Chega aí rapidinho.", "Ô, mano, cola aqui!", "Ô, garoto!", "Vem cá, deixa eu te falar." — sempre acompanhado de gesto (mão chamando com a palma para baixo, ou levantando o queixo).

### 5.3 Conversa casual (barks de ambiente)

- Clima: "Calor do cão hoje, hein.", "Vai chover, olha o céu."
- Pipa: "Tá dando vento bom hoje!", "Viu aquela rabiola? Tá voando bonito.", "Ih, cortaram! Corre lá!"
- Futebol: "Viu o jogo ontem? Que vergonha.", "Pelada no campinho às cinco, vai?"
- Bairro: "Já tá sabendo da festa da laje sábado?", "A tia da quentinha passou já?"
- Reclamação de vida: "Ônibus atrasou de novo.", "Tá tudo caro, mercado tá um absurdo."

### 5.4 Reclamações e xingamentos leves (sem palavrão pesado, sem ofensa a grupos)

| Gatilho | Exemplo de fala |
|---|---|
| Esbarrão | "Ô, olha por onde anda!", "Tá cego, é?", "Qual foi, mermão?" (RJ), "Qual é, mano?" (SP) |
| Atrapalhar a passagem/porta | "Dá licença aí, pô.", "Sai da frente da loja, rapaz!" |
| Correr/bike perto | "Devagar aí, maluco!", "Vai atropelar alguém!" |
| Encarar | "Tá olhando o quê?", "Perdeu alguma coisa aqui?", "Tem algum problema?" |
| Mexer na pipa/bike | "Ô, larga isso aí que não é teu!", "Mexe não, irmão." |
| Bola/barulho (idoso) | "Vão quebrar minha janela, seus pestinhas!", "Que barulheira é essa?" |
| Lixo (gari) | "Pô, acabei de varrer, parceiro!" |
| Insultos leves | "Mané", "otário", "bobão", "palhaço", "folgado", "marrento", "sem noção", "vacilão" |

### 5.5 Como uma discussão escala até briga

Estudos de violência interpessoal descrevem a briga como **"transação situada"**: uma sequência de lances em que cada lado tenta não perder a moral na frente dos outros, e a **plateia** empurra a escalada (Luckenbill 1977, resumo em [estudyando](https://estudyando.com/explicaciones-para-delitos-personales-precipitacion-de-victimas-y-transacciones-situadas/)). Isso casa com o que se vê na rua e vira o modelo de níveis abaixo **[design]**:

| Nível | Nome | Sinais do NPC | O que leva ao próximo | Desescalada |
|---|---|---|---|---|
| 0 | Neutro | idle normal | ofensa (esbarrão, encarar > 5 s, mexer em pertence) | — |
| 1 | Incomodado | olhar de lado, bufar, "Ô…" | repetir em < 30 s, ou plateia ≥ 2 amigos | jogador pede desculpa ("Foi mal") ou se afasta > 5 m |
| 2 | Reclamando | vira de frente, braços abertos, "Qual foi?" | resposta atrevida, encarar de volta, aproximação < 1 m | "Foi mal, irmão, tranquilo" → volta ao 1; amigo puxa pelo braço |
| 3 | Confronto | peito estufado, aproxima a 0,5–0,8 m, aponta o dedo, "Vai fazer o quê?" | empurrão do jogador ou insulto; 10–40% chance espontânea se personalidade agressiva | jogador recua de mãos abertas; terceiro (idoso/comerciante) intervém: "Aqui não, rapaziada!" |
| 4 | Empurrão / chamada pra briga | empurra, tira o boné, "Vem!" | golpe | separação pela turma, fuga |
| 5 | Briga | modo luta (golpes já aprovados) | — | um cai/foge; outros NPCs separam após 5–15 s |

**Fatores que mudam a escalada [design]:**
- **Personalidade**: traço *agressividade* e *orgulho* aumentam a probabilidade de subir de nível; *amabilidade* e *medo* diminuem.
- **Idade/sexo**: jovens homens 16–30 sobem mais rápido; idosos e mulheres raramente passam do nível 2 (reclamam alto, chamam alguém, xingam). Crianças **nunca** brigam com o jogador — correm e "vou contar pra minha mãe!".
- **Plateia**: ≥ 2 conhecidos olhando = +1 chance de subir (a moral está em jogo); plateia de idosos/comerciantes = mais chance de intervenção.
- **Relação**: amigo do jogador desce um nível ("Ô, mó vacilo, mas tranquilo"); quem já brigou com o jogador começa no nível 1.
- **Desescalada sempre possível**: até o nível 3, um pedido de desculpa tem 60–90% de sucesso conforme a personalidade.

### 5.6 Falas por tipo de pessoa (amostra)

- **Idoso:** "Bom dia, meu filho, como vai a sua mãe?"; "No meu tempo pipa era de bambu e papel de seda."; "Ô, rapaz, isso lá é jeito de andar?"; "Vou chamar teu pai, hein!"
- **Jovem:** "Coé, tá de bike nova?"; "Bora no campinho?"; "Qual foi, tá me tirando?"; "Tá maluco, mané?"
- **Criança:** "Tio, tio, pega minha pipa ali!"; "Ô, tio, passa a bola!"; "Aparou, é minha!"; "Vou contar pra minha mãe!"
- **Comerciante:** "Fala, freguês!"; "Hoje tem promoção de linha."; "Ô, sai da frente da porta que eu tenho cliente."; "Fiado só amanhã, hein."
- **Gari:** "Bom dia! Cuidado que tá molhado."; "Joga no lixo, parceiro, custa nada."
- **Malandro boa-praça (não criminoso):** "E aí, meu consagrado!"; "Vou te dar um papo reto…"; "Relaxa, aqui é tudo família."; "Tá achando que é quem, o dono do morro?"
- **Mototaxista:** "Moto, moto? Lá em cima, cinco conto."; "Segura firme aí."

---

## 6. Como os jogos de referência fazem

### GTA V
- **Mecanismo:** pedestres de dezenas de arquétipos (estimativa de fãs: ~80 arquétipos, dezenas de milhares de falas — [ExpertBeacon, não oficial](https://expertbeacon.com/can-you-talk-to-npcs-in-gta-5-story-mode/)); **scenario points** espalhados no mapa onde o pedestre "faz uma coisa" (beber, fumar, vigiar, ginástica, celular). Nomes vistos por modders: `WORLD_HUMAN_DRINKING`, `WORLD_HUMAN_GUARD_PATROL`, `WORLD_HUMAN_AA_SMOKE` ([lista de cenários, pastebin](https://pastebin.com/wSXf3B6b)); alguns cenários só servem para certos modelos. Falas de ambiente são "contextos" (cumprimento, insulto, esbarrão, susto) tocados por gatilho.
- **O que copiar:** pontos de cenário com filtro por tipo de NPC; contextos de fala por gatilho; reação a esbarrão sempre com fala + olhar para trás.
- **O que evitar:** cenário em que o NPC fica "congelado" (crítica comum ao fumar estático — [mod page](https://www.gta5-mods.com/zh/scripts/smoking-mod)).

### Red Dead Redemption 2
- **Mecanismo:** sistema de interação **Cumprimentar / Antagonizar / Desarmar** com qualquer NPC; respostas contextuais ao tipo de pessoa e à situação; postura do jogador (arma na mão ou não) muda a reação; alguns imploram, outros sacam a arma — [GamingBolt](https://gamingbolt.com/red-dead-redemption-2s-npc-interactions-are-a-huge-leap-forward-says-rockstar), [Mein-MMO](https://mein-mmo.de/en/in-red-dead-redemption-2-npcs-respond-directly-to-your-actions,231087/). Memória forte nos membros do bando (sabem o que você fez; cumprimentar/contribuir melhora a relação) — [TweakTown](https://www.tweaktown.com/news/63303/red-dead-redemption-2-npc-system-explained-rockstar-devs/index.html). NPCs de cidade com **rotina de horário** (trabalhador sai às 8h, cuida das ovelhas 8h30–12h, bebe no saloon e volta 23h30) — [Business Insider](https://www.businessinsider.nl/red-dead-redemption-2-following-npcs-for-full-day-video-2018-11/), [Mein-MMO](https://mein-mmo.de/en/3-npcs-red-dead-redemption-2-einen-tag,286499).
- **O que copiar:** os **dois botões sociais** (Cumprimentar / Provocar) + "Pedir desculpa" (nosso diferencial para desescalar); memória por NPC; agenda por horário com lojas que abrem e fecham.

### Hitman (Absolution / WoA)
- **Mecanismo:** multidão de até **1.200 personagens a 30 fps** em console de 2012 — [GDC Vault "Crowds in Hitman"](https://gdcvault.com/play/1016518/Crowds-in-Hitman); reações **em camadas** (suspeita leve = olhar/comentário; alta = alertar/atacar) e "enforcers" que veem através do disfarce — [Steam guia](https://steamcommunity.com/app/236870/discussions/0/2333276539608306806), [AI and Games: The AI of Hitman](https://www.gamedeveloper.com/design/the-ai-of-hitman-2016-).
- **O que copiar:** **barra de suspeita/irritação gradual com estados visíveis** (o jogador lê o NPC antes da explosão); multidão barata (LOD de IA) + poucos NPCs "completos" perto do jogador.

### Watch Dogs 2
- **Mecanismo:** IA de multidão emergente para criar "anedotas não roteirizadas" quando o jogador mexe no mundo — [GDC 2017 "Helping It All Emerge"](https://gamedeveloper.com/design/video-how-i-watch-dogs-2-i-created-a-reactive-crowd-of-npcs). No primeiro Watch Dogs, pedestres com perfis/backstories gerados ([Softpedia](https://games.softpedia.com/blog/Watch-Dogs-Creates-Random-Pedestrians-with-Various-Backstories-365601.shtml)).
- **O que copiar:** NPCs reagem **uns aos outros** (não só ao jogador): discussão entre dois NPCs atrai plateia, alguém filma com o celular.

### Cyberpunk 2077 (o que **não** fazer)
- **Críticas:** despawn ao virar a esquina, caminhos uniformes e monótonos, "fluxo infinito de NPCs", NPCs flutuando/andando sobre carros em alta densidade, pouca reação ao jogador — [PCGamesN sobre mod](https://www.pcgamesn.com/cyberpunk-2077/mod-npc-the-matrix), [GameRevolution](https://www.gamerevolution.com/?p=670612), [Benchmark.pl](https://www.benchmark.pl/cyberpunk-2077-w-grze-brakuje-sporo-obiecanych-elementow-7264978625053249a).
- **Lição:** NPC precisa de **destino e motivo**; nunca sumir na frente da câmera; menos NPCs com vida > muitos zumbis.

### Assassin's Creed Unity
- **Mecanismo:** multidões de centenas de NPCs com **"eventos de multidão" sistêmicos** (briga de rua para apartar, batedor de carteira para perseguir) — [GDC 2015, Christine Blondeau](https://gdconf.com/article/learn-about-assassin-s-creed-unity-s-dynamic-crowds-at-gdc-2015/).
- **O que copiar:** eventos de bairro gerados pelo sistema (discussão no bar, criança que perdeu a pipa, briga de vizinhos por som alto) que o jogador pode presenciar ou intervir.

### The Sims
- **Mecanismo:** **necessidades** (fome, social, diversão…) + **objetos que "anunciam"** quanto satisfazem cada necessidade; o Sim soma e escolhe — utility AI pioneira ([Utility system](https://en.wikipedia.org/wiki/Utility_system)). Sims 3: escolha probabilística (Boltzmann) e **traços de personalidade** que mudam a pontuação.
- **O que copiar:** smart objects anunciando ações; personalidade como multiplicador de pontuação; escolha **aleatória ponderada** (não sempre a melhor) para variedade.

### Valve (Left 4 Dead) — sistema de falas
- **Mecanismo:** **centenas de fatos** do mundo + memória do personagem comparados por "casamento difuso" com **milhares de falas**; a regra **mais específica** vence, com fallback para genéricas; falas interrompíveis — [GDC 2012, Elan Ruskin](https://www.gdcvault.com/play/1015528/AI-driven-Dynamic-Dialog-through), [resumo Emily Short](https://emshort.blog/2012/03/16/gdc-2012-talk-on-dynamic-dialogue/).
- **O que copiar:** é **o** modelo para os nossos barks: tabela de regras (quem fala, contexto, fatos, memória) → fala; o roteirista adiciona casos especiais sem programador.

### Arquiteturas: utility × behavior tree × GOAP
- **Behavior tree:** ótima para a **execução** (sequência de ir até o ponto → sentar → animar), previsível e fácil de depurar.
- **Utility AI** (Sims; Dave Mark/IAUS, com NPCs configurados em minutos — [Utility system](https://en.wikipedia.org/wiki/Utility_system)): ótima para **decidir o que fazer agora** a partir de necessidades, horário e personalidade — é o que dá "vida".
- **GOAP** (F.E.A.R., só 3 estados: Ir, Animar, Usar Smart Object, com planejador A* — [Orkin GDC 2006](https://pages.cs.wisc.edu/~dyer/cs540/handouts/gdc2006_orkin_jeff_fear.pdf)): bom para combate/objetivos encadeados; caro e desnecessário para pedestre.
- **Recomendação:** **Utility para escolher + BT/máquina simples para executar + smart objects** (a lição do F.E.A.R. de que quase tudo vira "ir até um objeto e usá-lo").

---

## 7. Recomendações concretas para Unity

### 7.1 Arquitetura (camadas)

1. **Ficha de personalidade (ScriptableObject por arquétipo + variação por NPC)** — traços 0–1:
   - *sociabilidade* (cumprimenta/puxa papo), *amabilidade*, *agressividade*, *orgulho/moral*, *medo*, *curiosidade* (olha mais), *pressa base*, *uso de celular*, *religiosidade* (falas), *humor/zoeira*.
   - Variar cada traço ±0,15 em torno do arquétipo, com semente fixa por NPC (o mesmo NPC é sempre o mesmo).
2. **Agenda por horário** (blocos de 30–60 min): "trabalhar no balcão", "ir ao trabalho", "porta de casa", "igreja", "bar", "campinho", "dormir/sumir dentro de casa". Desvio de ±10–20 min por NPC para não sair todo mundo junto.
3. **Necessidades leves** (utility): social, descanso, fome/sede, diversão; sobem com o tempo e são satisfeitas por smart objects. A agenda tem peso maior que as necessidades no horário de trabalho.
4. **Smart objects / pontos de cena:** banco, cadeira de plástico, balcão, ponto de mototáxi, esquina (grupo), parede para encostar, janela, laje para pipa, campinho, ponto de ônibus, carrinho de ambulante. Cada um define: pose de entrada/saída, slots (quantas pessoas), micro-ações permitidas, falas típicas, tipos de NPC aceitos, horário.
5. **Percepção:** cone de visão + audição (esbarrão, gritos, moto, briga).
6. **Sistema de barks** baseado em regras (modelo Valve): contexto + fatos + memória → fala, com cooldowns.
7. **Memória do jogador por NPC** + **reputação de bairro** (memória coletiva).
8. **Máquina de escalada** (níveis 0–5 da seção 5.5).
9. **LOD de IA:** completo < 25 m; simplificado 25–60 m (agenda e rota, sem olhar/micro-ações); > 60 m só "existe" na agenda. Nunca despawnar no campo de visão.

### 7.2 Parâmetros iniciais [design — ajustar em Play]

| Parâmetro | Valor |
|---|---|
| Raio de percepção visual | 15–25 m, cone 120–140° (periférico até 180° só para movimento brusco) |
| Raio de "notar o jogador" | 8 m (olhada), 4 m (decide cumprimentar) |
| Raio de audição (grito/briga/batida) | 20–40 m |
| Distância de início de desvio | 3,5–4,5 m, só se MPD < 1,0 m |
| Distância de conversa com o jogador | 0,8–1,0 m (estranho), 0,6–0,8 m (conhecido) |
| Contato visual sustentado | 2–4 s, depois desviar 1–3 s |
| Encarar vira provocação | > 5 s a < 6 m |
| Probabilidade de cumprimentar estranho | 10–25% (idoso/comerciante 40–60%) |
| Probabilidade de cumprimentar conhecido | 80–100% |
| Cooldown de bark por NPC | 8–20 s (mesma categoria 45–90 s) |
| Cooldown da **mesma fala** pelo mesmo NPC | ≥ 5 min (ideal: não repetir na sessão) |
| Cooldown global (todos os NPCs) | 1 bark de ambiente a cada 2–4 s num raio de 15 m; nunca 2 NPCs falando ao mesmo tempo perto do jogador, exceto em diálogo entre eles |
| Variações por categoria de fala | mínimo 6–10 por arquétipo × voz |
| Memória por NPC | lista dos últimos 5–10 eventos com o jogador, cada um com peso (+/−) e decaimento: leve 1–3 dias de jogo, grave (agressão) 7–30 dias |
| Reputação de bairro | média ponderada dos NPCs que viram; espalha por "fofoca" a 1–3 NPCs/hora de jogo |
| Esbarrão → nível 1 | 100%; → nível 2 se repetir em < 30 s ou agressividade > 0,6 |
| Chance de partir pra briga espontânea (nível 3→4) | 0% criança/idoso; 2–5% adulto médio; 15–40% jovem agressivo com plateia |
| Desculpa aceita (nível ≤ 3) | 60–90% conforme amabilidade |
| Tempo para "esfriar" um nível | 10–30 s sem nova provocação |
| Densidade de pedestres | rua comercial 0,05–0,25 pessoa/m² (valores de Moussaïd: 0,03 calmo, 0,25 sábado); viela 0,01–0,05 |
| % em grupo | 40–55% dia útil, 60–70% sábado/noite |
| Celular | ver tabela de Elche, +10 p.p. para jovens |

### 7.3 Animações mínimas para não parecer robótico

Lembrando as leis do projeto: animação feita à mão no Blender, sem Mixamo, aprovada ao vivo, contato na malha e pé dentro dos limites.

**Locomoção (com variações por perfil: jovem, adulto, idoso, criança, com pressa, cansado):**
1. Andar normal, andar rápido/pressa, passeio lento, idoso (+ bengala), criança saltitando, correr.
2. Partida (start) e parada (stop) com pé plantado; virar no lugar 90°/180°.
3. Desvio de ombro (girar tronco ao passar), encostar na parede para dar passagem.
4. Andar olhando o celular; andar falando ao telefone; andar carregando sacola/botijão/mochila.
5. Subir/descer escadaria e ladeira (já existem escadas aprovadas — reaproveitar).

**Parado / idle (base + aditivas):**
6. Idle em pé com 3–4 bases (peso na esquerda, peso na direita, braços cruzados, mão no bolso) + transições entre elas.
7. Aditivas: respiração, olhar em volta (cabeça procedural), coçar nuca/braço, mão no rosto, ajeitar boné/roupa, bocejar/espreguiçar, limpar suor.
8. Celular: tirar do bolso, olhar/digitar, rir do celular, guardar; falar ao telefone.
9. Encostado na parede / na moto; sentado em cadeira de plástico, banco, meio-fio e degrau (entrar/sair de cada um); debruçado na janela/balcão.
10. Olhar para o céu acompanhando pipa.

**Sociais:**
11. Acenar (mão), aceno de cabeça (queixo), joinha, toca aqui/soquinho, tapinha no ombro, abraço curto.
12. Conversar gesticulando (3–4 variações), ouvir concordando com a cabeça, rir (leve e gargalhada), dar de ombros.
13. Chamar com a mão, apontar (direção e para alguém).
14. Reclamar (braços abertos "qual foi?"), mão na cintura, bufar/negar com a cabeça, xingar apontando o dedo.
15. Encarar/peito estufado, empurrão, tirar o boné/camisa (preparar pra briga), recuar de mãos abertas (desculpa), segurar/puxar amigo pelo braço (apartar).
16. Susto/assustar-se (esbarrão, moto), olhar para trás por cima do ombro.

**Trabalho/vida (por smart object):**
17. Varrer, atender no balcão (entregar/receber), cortar cabelo (já existe barbearia), bater massa/carregar saco (obra), pendurar roupa no varal, vender (oferecer produto), mototaxista chamando/subindo na moto.
18. Crianças: soltar pipa (já existe), correr atrás de pipa voada, chutar bola na parede, comemorar gol, pedir algo puxando a roupa.

**Prioridade de produção sugerida:** (1) idle com aditivas + olhar procedural; (2) andar com 3 perfis + start/stop; (3) acenar/cumprimentar/conversar; (4) celular; (5) reclamar/encarar/empurrar/desculpa; (6) sentar/encostar; (7) trabalhos dos smart objects.

---

### Observações sobre as fontes
- Números marcados **[fonte]** vêm de estudos citados; vários são de outros países (Europa, Espanha, Canadá) e foram adaptados.
- Faltam dados abertos sobre: distância interpessoal exata do Brasil no estudo de 42 países, frequência medida de trocas de peso em pé, porcentagem de travessia fora da faixa em ruas de bairro (só achei Fortaleza com semáforo). Os valores para esses pontos são **[design]** e devem ser validados em Play.
- Falas são exemplos de registro informal carioca/paulista, para o roteirista expandir; evitar palavrões pesados e qualquer ofensa a grupos (raça, religião, gênero, orientação, deficiência).
