# Basquete do Pipa Verse — movimentos, física e jogabilidade (plano de 15/10/2026)

Caminho escolhido pelo Eduardo (opção 2): tudo feito do zero por nós. Animações à mão no Blender, no esqueleto
Genies, pelos ângulos de estudos e vídeos reais. Física com números medidos da bola, do aro e da tabela. Jogabilidade
desenhada para o Pipa Verse. Nada é copiado de outro jogo.

Base que já existe: `design/research/biomecanica_basquete.md` (pesquisa de 5 movimentos), gerador
`tools/animacao/basquete/basquete.py`, Blender `Animacoes/Blender/quadras_genies.blend`, fila `tools/animacao/bl_quadras.sh`.
Parou em 13/10 com o **punho torcido no drible**: o giro da mão foi para o osso Hand em vez dos ForeArmTwist.

Leis que valem em cada animação: biomecânica conferida pelo `biomecanica.py`, postura atlética, pé humano, torção
≤ 36°, membros nunca dentro do corpo, Blender ao vivo, uma por vez e aprovada antes de ir para o Unity.

---

## 1. Lista de movimentos (49)

Prioridade A = o mínimo para jogar 1×1 e 3×3 na quadra. B = completa o jogo. C = enfeite e torcida.
Para cada família, a biomecânica é pesquisada antes de animar e registrada neste arquivo.

### Com a bola: drible (9)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 1 | `bq_drible_parado` (laço, mão direita) | A | gerado, punho torcido; refazer |
| 2 | `bq_drible_andando` (laço) | A | gerado, não mostrado |
| 3 | `bq_drible_correndo` (laço, bola mais à frente e mais alta) | A | novo |
| 4 | `bq_drible_protegido` (base baixa, braço livre, de lado para o marcador) | A | novo |
| 5 | `bq_crossover` (troca de mão pela frente) | A | novo |
| 6 | `bq_entre_pernas` | B | novo |
| 7 | `bq_por_tras` (pelas costas) | B | novo |
| 8 | `bq_giro_spin` (giro de 360° com a bola) | B | novo |
| 9 | `bq_hesitacao` (para e arranca) | B | novo |

### Com a bola: arremesso e finalização (11)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 10 | `bq_arremesso` (jump shot, meia distância) | A | gerado, não mostrado |
| 11 | `bq_lance_livre` (sem salto, rotina de 2 batidas) | A | novo |
| 12 | `bq_bandeja` (2 passos, impulsão esquerda) | A | gerado, não mostrado |
| 13 | `bq_arremesso_3` (mais força das pernas, salto menor) | A | novo |
| 14 | `bq_enterrada_1mao` | B | novo (depende da altura do salto; ver física) |
| 15 | `bq_enterrada_2maos` | B | novo |
| 16 | `bq_gancho` (hook) | B | novo |
| 17 | `bq_fadeaway` (salto para trás) | B | novo |
| 18 | `bq_step_back` | B | novo |
| 19 | `bq_euro_step` (2 passos em zigue-zague) | B | novo |
| 20 | `bq_finta_arremesso` (pump fake) | B | novo |

### Passe e recepção (6)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 21 | `bq_passe_peito` | A | gerado, não mostrado |
| 22 | `bq_passe_quicado` | A | novo |
| 23 | `bq_passe_cima` (por cima da cabeça) | B | novo |
| 24 | `bq_passe_uma_mao` (de lado, rápido) | B | novo |
| 25 | `bq_receber` (mãos em alvo, amortece) | A | novo |
| 26 | `bq_pegar_do_chao` (bola solta) | A | novo |

### Sem a bola: ataque e movimentação (5)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 27 | `bq_base_atacante` (parado pronto, laço) | A | novo |
| 28 | `bq_correr_quadra` (laço) | A | novo (pode sair do correr do jogo + braços) |
| 29 | `bq_parada_brusca` (jump stop, 2 pés) | A | novo |
| 30 | `bq_pedir_bola` (mão erguida) | B | novo |
| 31 | `bq_corta_luz` (screen, parado firme) | B | novo |

### Defesa (8)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 32 | `bq_base_defesa` (laço: joelhos 40–50°, braços abertos) | A | novo |
| 33 | `bq_deslize_lateral` (esq./dir., laço) | A | novo |
| 34 | `bq_recuar_defesa` (corrida de costas) | A | novo |
| 35 | `bq_roubo` (mão na bola do drible) | A | novo |
| 36 | `bq_toco` (salto de 2 pés, braço estendido) | A | novo |
| 37 | `bq_contestar` (mão na cara do arremesso, sem falta) | A | novo |
| 38 | `bq_rebote` (salto, 2 mãos, pouso protegendo) | A | novo |
| 39 | `bq_box_out` (bloqueio de rebote, costas no oponente) | B | novo |

### Contato e reações (5)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 40 | `bq_sofrer_contato` (tranco leve no ombro) | B | novo |
| 41 | `bq_cair_falta` (desequilíbrio e cai sentado) | B | novo |
| 42 | `bq_levantar` | B | novo |
| 43 | `bq_perder_bola` (bola escapa) | B | novo |
| 44 | `bq_disputa_salto` (bola ao alto) | C | novo |

### Comemoração e torcida (5)
| # | Ação | Prior. | Estado |
|---|------|--------|--------|
| 45 | `bq_comemorar_cesta` | C | novo |
| 46 | `bq_lamentar` (mãos na cabeça) | C | novo |
| 47 | `bq_bate_mao` (high five, 2 pessoas) | C | novo |
| 48 | `bq_torcer_sentado` | C | novo (NPC na arquibancada) |
| 49 | `bq_torcer_em_pe` | C | novo |

Prioridade A = 27 animações. Ordem de execução: famílias inteiras, uma animação aprovada por vez, começando por
**drible parado** (corrigir o punho), depois base atacante e defesa, arremesso, bandeja, passe, recepção.

---

## 2. Física (números reais; o que foi medido e o que é estimativa)

### Medidas oficiais (FIBA / NBA)
- Aro a **3,05 m** do chão, diâmetro interno **45 cm**, ferro de ~1,6–2 cm. Tabela **1,80 × 1,05 m**. O aro fica
  ~15 cm à frente da tabela; a tabela fica 1,20 m dentro da quadra a partir da linha de fundo.
- Quadra FIBA 28 × 15 m. Linha de 3 a 6,75 m (NBA 7,24 m). Lance livre a 4,60 m da tabela (linha a 5,80 m do fundo).
  **Bola tamanho 7: circunferência 749–780 mm (Ø ≈ 24 cm), massa 567–650 g** (usar 0,62 kg).
- Quique oficial: solta de **1,80 m** (base da bola) deve subir **1,20–1,40 m** → restituição bola–piso
  e = √(h₂/h₁) = **0,82–0,88** (usar 0,85). Piso de cimento da quadra do bairro: ~0,80.

### Bola no ar
- Gravidade 9,81 m/s² (o jogo usa g = 22 para o personagem; a **bola usa 9,81 real**, senão o arco fica errado).
- Arrasto: Cd ≈ 0,54 (Okubo & Hubbard), área π·0,12² → F = ½·ρ·Cd·A·v² (ρ = 1,2). Num arremesso de 7 m/s isso dá
  ~0,3 m/s², pequeno mas mexe no alcance de 3 pontos.
- Rotação: backspin ideal ≈ **3 voltas/s** (Tran & Silverberg, simulação); jogadores reais medidos: 0,35–1,08 voltas/s.
  Usar 1,5–3 voltas/s. Efeito Magnus pequeno; o backspin importa sobretudo no **choque com o aro** (a bola "morre" e cai).
- Arremesso: ângulo de soltura **~52°** (simulação; folga de ±1° sem perder muito); NBA mede ~54,6° em média.
  Velocidade de soltura no lance livre ≈ 7,0–7,3 m/s; erro de velocidade é o que mais erra o arremesso.
  Mirar um pouco atrás do centro do aro; soltar o mais alto possível.

### Choques com aro e tabela
- Atrito bola–aro **μ = 0,5** (medido por Okubo & Hubbard). Bola–tabela de policarbonato: usar 0,4 (estimativa).
- Restituição bola–aro: **estimativa 0,6** (o aro é firme, mas a bola amassa e perde energia; estudos usam
  rigidez/amortecimento, não um número só). Bola–tabela: **0,75** (o mesmo valor do modelo de Monte Carlo do arXiv).
  Calibrar no Unity soltando a bola de 3 m sobre o aro e comparando com vídeo em câmera lenta.
- Modelo: o aro é um **toro** (círculo de raio 22,5 cm + tubo de 0,8 cm). Colisão esfera × toro exata (ponto mais
  próximo do círculo), com impulso normal (restituição) + impulso tangencial limitado por μ, que troca rotação ↔
  velocidade (é isso que faz a bola "rolar no aro" e cair ou sair).
- Rede: só visual (cloth leve ou animação), freia a bola em ~40% ao passar.

### Corpo do jogador
- Salto vertical parado de jogador amador: 40–55 cm; bandeja medida 2,39 m/s de saída ≈ **29 cm** de pico.
  Para enterrar, a mão precisa passar de 3,15 m: alcance em pé (≈ 1,33 × estatura) + salto. Com o Genies do jogo
  (1,70 m, alcance ≈ 2,26 m) seria preciso ~90 cm de salto → **enterrada só em cesta baixa da quadra do bairro ou
  como habilidade especial**. Decisão do Eduardo (ver seção 4).
- Velocidades: andar 1,4 m/s, trote com drible 3–4 m/s, sprint com drible 5,5–6,5 m/s (sem bola 7–8). Deslize
  defensivo 2–3 m/s. Troca de direção com drible: perde 30–50% da velocidade.
- Drible: ciclo 0,5–0,6 s parado (1,6–2 batidas/s); bola desce a 1,5–2 m/s; mão recebe a 40% da estatura e solta
  a 32% (dados da pesquisa de 13/10).

---

## 3. Jogabilidade (proposta para o Pipa Verse)

Modos: **1×1** (quadra do bairro, até 11 pontos), **3×3** (meia quadra, até 21, regras FIBA 3x3: 12 s de posse,
bola volta além do arco depois de rebote defensivo) e **treino de arremesso**. Partida com NPCs do bairro
(VidaNpc), que vão até a quadra no horário da agenda.

### Controles (propostos; conferir conflitos com o Jogo.cs)
| Ação | Teclado/mouse |
|------|---------------|
| Andar/correr | WASD + Shift (sprint gasta fôlego) |
| Arremessar | segurar **clique esquerdo** e soltar no topo da barra de tempo |
| Passar | **clique direito** (para o colega mais perto da mira); Q = passe quicado |
| Crossover / entre pernas / pelas costas | **A/D rápido** + Ctrl (tipo do drible pela direção) |
| Giro (spin) | **E** com bola (E é "interagir" fora da quadra; dentro da partida vira giro) |
| Finta | toque rápido no clique esquerdo |
| Defesa: roubo / toco-rebote | clique esquerdo = roubo; **Espaço** = toco/rebote |
| Proteger a bola / box out | **C** |

### Arremesso (sistema nosso)
1. Ao segurar o clique, o jogador faz a preparação (animação) e aparece uma **barra de tempo** (estilo da UI Pipaverso).
2. Soltar o clique define a velocidade de soltura: no centro da janela verde = velocidade ideal calculada pela física
   (resolve o ângulo de 52° até o alvo atrás do centro do aro). Fora da janela, erro proporcional (curto/longo).
3. Tamanho da janela verde depende de: distância (diminui), marcação (marcador a < 1,2 m com mão erguida = −40%),
   fôlego, equilíbrio (arremesso andando de lado = menor) e atributo do jogador (NPCs com ficha: arremesso 1–10).
4. Erro lateral pequeno aleatório pelo mesmo fator. A bola **sempre voa pela física** (não há "cesta garantida");
   o resultado vem do choque real com aro/tabela.

### Drible e posse
- A bola é física de verdade só fora da mão. No drible, a mão segue a animação e a bola faz a trajetória
  mão → chão → mão com o quique de 0,85 (ajustado para cair na mão no quadro de pegada).
- Roubo: se o defensor acerta a janela de quando a bola está no chão/subindo, perto da mão dele (< 0,6 m), chance
  pelo atributo. Errar o roubo = 0,5 s de recuperação (o atacante passa).
- Crossover tira o defensor do lugar se ele estiver deslizando para o lado oposto (ele trava 0,3 s).

### Defesa e contato
- Contato por cápsulas: atacante que bate em defensor parado com os pés no chão = falta de ataque; defensor em
  movimento lateral que bate = falta de defesa. Na pelada do bairro (sem juiz) falta é só "chamar" a bola de volta.
- Toco: se a mão do defensor alcança a bola na subida (antes do pico), desvia; depois do pico = goaltending (cesta vale).
- Rebote: posição mais perto do ponto de queda + box out ganha; quem pula primeiro na hora certa pega.

### IA dos NPCs (3×3)
Estados: atacar com a bola (decidir arremesso/drible/passe pela vantagem de espaço), sem bola (abrir espaço no arco,
cortar para a cesta, corta-luz), defesa individual (ficar entre o atacante e a cesta, a ~1 m), rebote, transição.
Cada NPC usa os atributos da ficha (altura, arremesso, drible, defesa, fôlego).

---

## 4. Decisões do Eduardo
1. Aprovar a lista de 49 (ou cortar/acrescentar) e a ordem (Prioridade A primeiro, drible parado na frente).
2. Enterrada: só em cesta baixa, só como habilidade especial ou altura realista (sem enterrada)?
3. Controles da tabela acima.
4. Onde ficam as quadras de basquete no mapa (quais bairros) e se existem aro/tabela modelados ou fazemos.

## Fontes
- Restituição pela altura do quique (FIBA 1,80 m → 1,20–1,40 m): https://www.topendsports.com/biomechanics/coefficient-of-restitution.htm
- Bola tamanho 7, massa e circunferência: https://www.decathlon.it/tutti-gli-sport/basket/marche-palloni-da-basket
- Okubo & Hubbard, parâmetros da bola (arrasto, atrito bola–aro 0,5, rigidez): https://www.sciencedirect.com/science/article/pii/S1877705810003991
- Okubo & Hubbard, dinâmica bola–aro: https://www.researchgate.net/publication/225423738_Dynamics_of_basketball-rim_interactions
- Monte Carlo do arremesso (restituição 0,75, Cd 0,54): https://arxiv.org/pdf/1606.08145
- Tran & Silverberg, ângulo de 52° e 3 voltas/s: https://www.scientificamerican.com/article/the-math-behind-the-perfect-free-throw/ e https://arxiv.org/pdf/1702.07234.pdf
- Curvatura do arremesso na NBA (54,6°): https://arxiv.org/html/2506.13779v1
- Medidas da quadra e do aro: https://www.dunkest.com/en/nba/news/58065/rim-height-and-court-dimensions
- Salto/arremesso (cinemática): https://www.ncbi.nlm.nih.gov/pmc/articles/PMC4234772/
