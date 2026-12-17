# Biomecânica — andar rápido a 2,6 m/s (t17, 13/11/2026)

Pedido do Eduardo (12/11): andar do jogador = metade do correr antigo = 2,6 m/s. Autorizou (13/11) um ciclo de andar NOVO para essa
velocidade, sem o pé escorregar. O ciclo antigo (`andar_natural`, varredor_genies.blend → `andar.anim`) foi feito para ~1,2 m/s.

## O que a literatura dá (adulto; escalar pela perna do avatar)
- A transição andar→correr natural fica em ~2,0–2,2 m/s (Froude v²/(g·L) ≈ 0,5). 2,6 m/s com perna de ~0,85 m dá Froude ≈ 0,8:
  é uma **caminhada acelerada/"power walking"**, ainda andar (sempre um pé no chão, sem fase de voo), entre a marcha rápida e a
  marcha atlética (Hanley, *Biomechanics of elite race walking*, Leeds Beckett; marchadores de elite: 3,5–4 m/s, passo 1,1–1,2 m,
  cadência 3,2–3,4 passos/s).
- Com a velocidade sobem primeiro o passo e depois a cadência; o passo satura em ~0,55–0,6 × altura (Fukuchi et al. 2019,
  meta-análise de velocidade de marcha; Frontiers in Medicine 2017, "Kinematic changes during prolonged fast-walking").
  → para 2,6 m/s: **cadência ≈ 2,7–2,9 passos/s (160–175 por min), passo ≈ 0,90–0,96 m**.
- Apoio ≈ 57–60 % da passada; duplo apoio ≈ 8–10 % em cada troca (cai com a velocidade; nunca 0 no andar).
- Quadril: flexão ~35–40° no contato do calcanhar; extensão ~15–20° na saída do pé (limite da lei: 20°).
- Joelho: ~5° no contato, 15–25° na resposta à carga, quase reto no fim do apoio, pico de 60–70° no balanço.
- Tornozelo: neutro (0–5° de dorsiflexão) no contato, rola sobre o calcanhar até o pé chapado, dorsiflexão máx. 10–15° no fim do
  apoio, flexão plantar 15–25° na saída (dedos dobram na base, ≤ 40°). Lei: −20°/+35°.
- Pé no chão: calcanhar → pé chapado → rola na bola do pé (dedos chapados) → sai. O ponto de contato fica PARADO no chão (sem deslize).
- Folga do pé no balanço: ~1,5–2,5 cm na ponta.
- Pelve: rotação ±8–10° (o lado da perna que vai à frente gira para a frente), queda lateral ±4–6° do lado do balanço, anteversão
  fixa leve. Tronco gira ao contrário da pelve (±5–8°) e inclina ~5° à frente na velocidade alta. Cabeça estável, olhando à frente.
- Centro de massa: sobe/desce ~4–5 cm (mais alto no meio do apoio, mais baixo no duplo apoio), balanço lateral ~2 cm para o pé de apoio.
- Braços em oposição às pernas: ombro ~+30° à frente / −25° atrás na caminhada rápida; cotovelo mais dobrado que no andar normal
  (~40–75°), mão solta, braço afastado o bastante do quadril para não roçar.

## Valores usados no gerador (`tools/agentes_12-11/t17_andar/rodada6_andar/andar_2m6.py`)
Ver o cabeçalho do gerador (PARAMETROS) e o relatório `tools/agentes_12-11/t17_andar/relatorio.md`, Rodada 6.
