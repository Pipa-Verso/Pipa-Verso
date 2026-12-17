# Biomecânica dos pulos de BMX (pesquisa, 13/10/2026)

Fontes: guias de instrutores (não há estudo com ângulos articulares medidos para BMX; os ângulos abaixo são os usados nos geradores, dentro dos limites humanos de `tools/animacao/biomecanica.py`).
- Bunny hop (fases posição → compressão → levantar a frente → nivelar → pousar): https://thebmxdude.com/how-to-bunny-hop-bmx/ ; https://biketips.com/how-to-bunny-hop-a-bike/ ; https://www.tour-magazin.de/en/training/off-road-riding-technique-the-bunny-hop/
- Pulo de rampa / drops (posição de ataque, "sugar" o lábio, braços e pernas nunca travados no pouso): https://www.saracen.co.uk/blogs/skills-hub/learn-how-to-jump-saracen-x-dan-bateson ; https://www.vitalmtb.com/features/How-To-Send-Jumps-and-Drops,2018 ; https://leelikesbikes.com/?p=4227 ; https://mbaction.com/how-to-ride-scary-drops/
- Meio-fio (subir: puxa o guidão e joga o peso para trás, depois peso para a frente para desencostar a traseira; descer: baixa o tronco, empurra o guidão para a frente e o quadril para trás, pousa as duas rodas juntas dobrando as pernas): https://www.bikeradar.com/advice/skills/spring-is-here-brush-up-on-these-6-essential-roadie-skills ; https://surlybikes.com/blog/the_rolling_curb_hop ; https://www.bicycling.co.za/skills/how-to-safely-ride-drops-on-your-mountain-bike/

## O que o corpo faz de verdade (e o que os geradores usam)

### Posição de ataque (todas)
- Em pé nos pedais nivelados, peso centrado sobre o movimento central; joelhos e cotovelos LEVEMENTE dobrados (joelho ~140–150°, cotovelo ~150°); calcanhares um pouco baixos; tronco inclinado para a frente, olhar adiante.
- Gerador: pose do pedalar em pé aprovado (quadril 0,88 m, INC 1,0); cotovelos nunca passam de reto (lei: cotovelo 0…145°, sem dobrar para trás).

### Bunny hop (aprovado) — referência para os demais
1. Compressão: quadril desce ~8 cm, tronco inclina mais (INC 1,25), joelhos a ~70°.
2. Levantar a frente: o que sobe a roda é o PESO indo para trás e para cima, não o puxão; braços ESTICAM (quase retos, sem hiperestender), quadril vai atrás do selim; o corpo fica mais ereto (INC 0,45).
3. Nivelar: empurra o guidão para a frente/baixo e "raspa" os pedais para cima; joelhos encolhem (~60°) com a bike nivelada.
4. Pouso: as duas rodas juntas; joelhos e cotovelos dobram para amortecer (quadril desce ~4–8 cm); tornozelo nunca passa de 20° para cima.

### Pulo de rampa
- Aproximação agachado e "pesado" na rampa (joelhos ~70–80°, tronco baixo); na borda ESTENDE pernas e braços (pop) sem travar; no ar relaxa e encolhe um pouco (joelhos ~60–70°), bike nivelando aos poucos (pitch 30° → ~5°); olhar na área de pouso.
- Gerador `bmx_pulo_rampa`: pitch 30° na rampa até o q20 (pop), 22° q26, 12° q32, 4° q44; quadril rel. à bike 0,80 → 0,99 (pop) → 0,86 (ar).

### Aterrissagem forte
- Antes do toque: braços e pernas um pouco dobrados, nunca travados ("neither arms nor legs locked"); as duas rodas tocam juntas; o corpo "afunda" amortecendo (quadril 10–14 cm para baixo, joelhos ~55–65°, cotovelos ~90–110°), depois volta ao ataque em ~0,5 s.
- Gerador `bmx_aterrissagem`: toque no q6, quadril 0,86 → 0,74 (q11) → 0,88 (q29); tronco INC 1,3 no fundo.

### Subir meio-fio (15 cm)
- Compressão leve, puxão no guidão com o peso para trás (frente sobe ~18 cm), roda da frente apoia no degrau; em seguida peso para a frente e puxada dos pedais para desencostar a traseira (mini hop de ~4 cm acima do degrau); joelhos amortecem a chegada.
- Gerador `bmx_subir_meio_fio`: frente 0 → 0,19 (q14) → 0,15; traseira 0 → 0,19 (q25) → 0,15; pitch pela geometria.

### Descer meio-fio
- Tronco baixa, cotovelos dobram; na borda empurra o guidão para a frente e o quadril para trás para a frente não "mergulhar"; a frente cai e os braços amortecem; a traseira cai em seguida e as pernas amortecem; termina em posição de ataque.
- Gerador `bmx_descer_meio_fio`: frente 0,15 → 0 (q10), traseira 0,15 → 0 (q16); quadril 0,88 → 0,81 nos dois amortecimentos.

## Limites checados em todos os quadros (biomecanica.py)
Quadril flex −20…125 / abd −25…60 / rot ±60; joelho 0…140 (hiperextensão ≤5°, valgo/torção ±45); tornozelo −20…35; coluna −30…60 / lat ±30 / rot ±45; pescoço −90…50; ombro flex −55…180 / abd −30…180; cotovelo 0…145 (nunca para trás); punho ±80.
