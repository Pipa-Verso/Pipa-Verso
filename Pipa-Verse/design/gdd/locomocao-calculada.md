# Locomoção calculada (andar, correr, escadas, muros e lajes)

**Status:** em construção · **Dono:** sessão "Pipa Verse" (física/animação) · **Pedido:** Eduardo, 26/09/2026

## 1. Overview
Os movimentos do avatar deixam de ser clipes prontos encaixados no cenário. Cada passo, cada
degrau e cada escalada é **calculado** a partir de duas medidas reais: a geometria do cenário
visível (degraus, rampas, muros, lajes, medidos por raios na malha que o jogador vê) e o corpo
do avatar (comprimento de coxa, canela, braço, altura do quadril, largura do quadril, medidos no
esqueleto). A pose de cada osso é escrita a cada quadro por cinemática (IK/FK), no esqueleto
visível (Genies do jogador, Meshy dos NPCs).

## 2. Player Fantasy
Você anda, corre, sobe e desce a escadaria do morro e sobe numa laje, e o corpo se comporta
como o de uma criança de verdade: cada pé pisa num lugar exato e fica parado nele enquanto o
peso está ali, o outro pé passa por cima da quina do degrau, o corpo sobe e desce no ritmo do
passo, os braços balançam em oposição às pernas, e as mãos agarram a borda real do muro.

## 3. Detailed Rules
### 3.1 Leitura do terreno (a cada quadro)
- Perfil à frente do corpo: 1,6 m em 32 amostras (5 cm), raios de cima para baixo na malha
  visível (camada SoCamera). Cada amostra: altura do piso e normal.
- Classificação: plano / rampa (inclinação contínua) / degrau (salto de altura ≥ 6 cm em ≤ 3 cm
  de distância) / parede (altura > alcance do passo).
- Degrau: altura do espelho (h), profundidade do piso (p), posição da quina.

### 3.2 Planejador de passos
- Comprimento do passo: L = k · perna · f(velocidade) (andar k≈0,75, correr k≈1,3).
- Largura do passo: distância entre quadris × 0,5 para cada lado.
- Cada pouso tem de ser **válido**: piso com profundidade ≥ comprimento do pé × 0,6, a ≥ 4 cm da
  quina. Na escada: um pé por degrau (ou por dois, se a profundidade for rasa e a perna alcançar).
- O pé de apoio fica **travado** no ponto de pouso (deslizamento = 0) até sair do chão.

### 3.3 Ritmo
- Fase φ ∈ [0,1) por perna, defasadas em 0,5. Apoio: 62 % do ciclo andando, 38 % correndo.
- Cadência derivada da velocidade real do corpo e do comprimento do passo (sem patinar).

### 3.4 Trajetória do pé em balanço
- Horizontal: interpolação suave (curva cúbica) do ponto de saída ao ponto de pouso.
- Vertical: altura mínima = maior altura do perfil entre saída e pouso + folga de 4 cm
  (passa por cima da quina), em curva suave; pouso com velocidade vertical ~0.
- Orientação do pé: calcanhar primeiro no pouso (plano), ponta por último na saída.

### 3.5 Quadril e tronco
- Altura do quadril: resolvida pelas pernas de apoio (IK de dois ossos), com joelho em flexão
  alvo de 8–15° no meio do apoio; oscilação vertical do modelo de pêndulo invertido.
- Balanço lateral em direção ao pé de apoio; rotação do quadril acompanhando o passo.
- Inclinação do tronco: para a frente ao subir (proporcional à inclinação do trecho), para trás
  ao descer; torção do tronco contrária à do quadril.

### 3.6 Braços e cabeça
- Braços em oposição às pernas, amplitude proporcional à velocidade; cotovelo mais dobrado
  correndo. Cabeça estabilizada (olhar nivelado).

### 3.7 Muros e lajes (fase 2)
- Detecção: parede à frente com topo alcançável (h ≤ alcance das mãos + impulso).
- Pontos de mão: borda real do topo (raios), afastados na largura dos ombros.
- Sequência calculada: aproximação → mãos na borda → corpo sobe em arco pelo topo (trajetória do
  quadril calculada pela altura h e pelo comprimento dos braços) → pé/joelho no topo → de pé.

## 4. Formulas
- Comprimento de perna: `P = |coxa→joelho| + |joelho→tornozelo|` (medido no esqueleto).
- Passo: `L = k · P · clamp(v / v_ref, 0.6, 1.6)`; cadência `c = v / L` (passos/s).
- Altura do quadril no apoio: `y_q = y_pé + sqrt(P_ef² − d_h²)`, `P_ef = P · cos(θ_joelho/2)`.
- Folga do balanço: `y_min(x) = max(perfil[x₀..x₁]) + 0,04 m`.
- Pêndulo invertido (oscilação): `Δy = P · (1 − cos(asin(d_h / P)))`.

## 5. Edge Cases
- Degrau mais alto que o alcance do passo → vira escalada (fase 2) ou bloqueio.
- Piso estreito (profundidade < 60 % do pé) → pula para o próximo degrau válido.
- Parada no meio da escada → os dois pés em degraus válidos, peso distribuído.
- Terreno irregular de lado (um pé mais alto que o outro) → quadril inclina, cada pé no seu piso.
- Queda/pulo → IK desligado, pose de voo calculada; pouso absorve (joelhos) pela velocidade.

## 6. Dependencies
- Malha visível com colisão só de consulta (SoCamera), CharacterController (movimento da raiz),
  esqueleto humanoide (Genies) ou Mixamo (Meshy), `IK.DoisOssos`.

## 7. Tuning Knobs
- k andar/correr, fração de apoio, folga do balanço, flexão alvo do joelho, amplitude dos braços,
  inclinação do tronco por grau de rampa. Todos em um asset de configuração.

## 8. Acceptance Criteria (medidos automaticamente em cada cenário de teste)
| Métrica | Limite |
|---|---|
| Deslizamento do pé de apoio | ≤ 0,5 cm por apoio |
| Sola atravessando piso/degrau | 0 vértices |
| Sola do pé de apoio acima do piso | ≤ 0,5 cm |
| Folga do pé em balanço sobre quinas | ≥ 3 cm |
| Joelho: extensão (sem hiperextensão) | ≤ 180° |
| Mãos na borda (escalada) | ≤ 1 cm da borda medida |
Cenários: plano, rampa, escadaria (subir/descer, andando/correndo), parar no meio da escada,
calçada com meio-fio, muro de 1 m, laje de 1,5 m.
