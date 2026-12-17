# NPCs da Reelo City — sistema de vida urbana

Versão 1 — 08/10/2026. Pedido do Eduardo: "quero os avatares genies completo aparecendo o tempo todo … cada rota, cada objeto, cada
animação precisa ser mapeada e aparecer no tempo certo, tudo deve ser extremamente realista e sem bugs."

## 1. Visão geral
A cidade tem uma população fixa de moradores, todos avatares Genies completos (o Digo é o único Meshy). Nenhum aparece ou some
perto da câmera: cada um existe o tempo todo, num lugar do mapa, fazendo uma atividade com sentido para aquele lugar e aquela hora.
O comportamento vem de dados (mapa de NPCs + pontos de interesse), não de sorteio no código.

## 2. Fantasia do jogador
Andar pela Reelo City e ver uma quebrada viva: o vendedor atrás do balcão, o gari varrendo a sarjeta, a senhora sentada no banco da
praça, crianças no campinho, gente esperando o ônibus, gente atravessando na faixa quando o sinal abre, desviando da bike parada e
de quem vem na direção contrária. Ninguém atravessa objeto, anda no meio da pista, flutua ou afunda.

## 3. Regras detalhadas
### 3.1 População
- Cada morador = 1 avatar Genies completo, persistente (carregado no carregamento do jogo, nunca destruído/trocado).
- Quantidade: a maior que o orçamento medido permite (VRAM 8 GB, ~2 GB de outros apps; meta ≥ 30 fps no jogo compilado).
  Distribuição por bairro proporcional à área de calçada × densidade (Centro ×3).
- O sistema "MultidaoCidade" (5 mil abstratos + cópias leves) sai.

### 3.2 Papéis (cada morador tem um)
| Papel | Lugar | Atividades (ordem) |
|---|---|---|
| comerciante | balcão/porta da loja | atender (parado no balcão), arrumar, olhar a rua |
| gari | sarjeta/calçada de um trecho | varrer andando devagar pela sarjeta, parar, esvaziar |
| pedestre | casa ↔ destinos | sair da porta, andar pela calçada até um destino (loja, ponto, praça), ficar, voltar |
| passageiro | ponto de ônibus | andar até o ponto, esperar em pé/sentado, embarcar quando o ônibus para |
| sentado | banco/escada/murinho | sentar, conversar/olhar, levantar, ir embora |
| conversa | praça/esquina | 2–3 em roda, de frente uns para os outros |
| criança | campinho/praça | brincar (bola, amarelinha, pipa) |
| idoso | praça/banco | andar devagar, sentar |

### 3.3 Pontos de interesse (POI)
Gerados da cena e revisados: bancos (lugar de sentar com altura do assento), balcões das lojas, portas das casas, pontos de ônibus,
esquinas com faixa de pedestre (lado de espera), centros de praça (rodas de conversa), campinho, mirante. Cada POI tem posição,
direção para onde a pessoa olha, capacidade e quais atividades aceita.

### 3.4 Navegação
- NavMesh dos bairros com ÁREAS: calçada/praça (andável), faixa de pedestre (andável, só com sinal/brecha), pista (proibida a pé).
- Cada morador anda com NavMeshAgent (raio 0,3 m), desvio entre pessoas, desvia de obstáculos.
- Obstáculos que mudam de lugar entram como NavMeshObstacle (recorte): bikes paradas, carros estacionados, o jogador.
- Atravessar rua só na faixa: espera no meio-fio, olha, atravessa quando o semáforo de pedestre abre ou quando não vem carro.

### 3.5 Animações (só as aprovadas no esqueleto Genies)
| Atividade | Animação | Situação |
|---|---|---|
| andar | andar | aprovada |
| correr | correr | aprovada |
| parado/esperar/olhar | idle_peso | aprovada |
| sentar/sentado/levantar (banco) | sentar, sentado, levantar | aprovadas |
| sentar/sentado/levantar (cadeira) | cadeira_* | aprovadas |
| apanhar/cair/levantar | reacao_* | aprovadas |
| pegar do chão | pegar_chao | aprovada |
| pipa | pipa_parado, puxar_linha, recolher | aprovadas |
| varrer, telefone, conversar (gestos), beber, amarelinha, atender no balcão | — | FALTAM: fazer à mão no Blender, uma por vez, aprovação do Eduardo |
Enquanto uma atividade não tem animação aprovada, o morador com essa atividade fica no papel mais próximo que tem (ex.: gari anda
devagar pela sarjeta com a vassoura; comerciante fica parado no balcão), nunca com animação de outra coisa.

## 4. Fórmulas
- Velocidade de andar: adulto 1,25–1,45 m/s; idoso 0,7–0,9; criança 1,1–1,6; a animação toca em velocidade/velocidade natural do clipe.
- Distância de conforto entre pessoas: 0,6 m; desvio começa a 2 m.
- Quantidade por bairro: N_b = N × (área de calçada_b × densidade_b) / Σ(área × densidade).

## 5. Casos extremos
- Destino ocupado (banco cheio): escolhe o próximo POI do mesmo tipo.
- Caminho bloqueado (bike largada pelo jogador na calçada): o recorte do NavMesh desvia; se não houver caminho, espera e escolhe outro destino.
- Jogador na frente: desvia; se o jogador ficar parado na frente, espera e contorna.
- Briga: o morador que apanha sai da agenda (ReacaoNpc/RevideNpc) e volta para ela depois.

## 6. Dependências
NpcsGenies (avatares), Personagem (animações no rig Genies), PesNoChaoNpc (sola no chão), LodPersonagens, ReacaoNpc/RevideNpc,
TrafegoCidade/Semaforos (travessia), malha viária (áreas da calçada/faixa), NavMeshBairros.

## 7. Ajustes
Quantidade total, densidade por bairro, velocidades, raio do agente, tempos das atividades, horário (manhã/tarde/noite) por papel.

## 8. Critérios de aceitação (medidos em Play, com relatório e fotos)
1. 0 morador visível que apareça/suma enquanto a câmera olha.
2. 0 morador com a cápsula dentro de colisor de objeto (bike, carro, banco, poste, parede) por mais de 1 quadro.
3. 0 morador a pé na pista fora da faixa.
4. Pés: sola entre −2 e +3 cm do chão (malha assada), em todos os visíveis.
5. 0 animação fora de contexto (sentado só em POI de sentar, etc.).
6. Distribuição: cada bairro com a quantidade calculada; Centro o mais cheio.
7. ≥ 30 fps no jogo compilado com a população inteira.
