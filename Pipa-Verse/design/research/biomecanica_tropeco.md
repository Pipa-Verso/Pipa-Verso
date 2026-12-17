# Biomecânica do tropeço e da queda para a frente (pesquisa para `digo_tropecar`, 17/10/2026)

Animação: o Digo corre segurando a pipa, o pé direito engancha, ele dá passos desequilibrados, cai apoiando nas duas mãos e no joelho esquerdo, fica no chão e levanta.

## O que a literatura diz
- **Estratégias de recuperação.** Fonte: Eng, Winter e Patla, 1994, *Exp Brain Res*, "Strategies for recovery from a trip in early and late swing during human walking".
  - Se o tropeço acontece no começo do balanço, o corpo usa a estratégia de **elevação**: o pé obstruído sobe e passa por cima.
  - Se acontece no final do balanço, usa a estratégia de **abaixamento**: o pé obstruído é posto no chão logo ali, e a outra perna dá o passo de recuperação à frente do corpo.
  - Pijnappels et al., 2004, chamam essa outra perna de "recovery limb". Pôr essa perna à frente do corpo é o que freia a rotação para a frente.
- **Quando a recuperação falha.**
  - O passo de recuperação fica curto ou lento.
  - Quanto mais o tronco já está inclinado para a frente, menos provável é se recuperar com um passo só.
  - Quem não cai dá um passo mais longo e mais rápido e segura o tronco com o quadril e o joelho.
- **Freios em quem não cai.** Debelle et al., 2020, *Front. Sports Act. Living*, sobre escorregões para a frente: os extensores do quadril freiam primeiro, depois o extensor do joelho levanta o centro de massa no passo seguinte.
- **Apoio nas mãos (FOOSH, a queda sobre a mão estendida).**
  - No impacto, o cotovelo está quase estendido, com cerca de 166 a 169° (180° = esticado), e logo depois **flexiona** para absorver.
  - Cotovelo dobrado diminui e atrasa o pico de força. Fontes: ISB 2005 e estudo de 2021 com 15 homens.
  - O antebraço chega a cerca de **75° com o chão** no impacto (estudo de queda no snowboard, 2012).
  - A estratégia de absorver pelo cotovelo é a melhor nas quedas baixas, de 5 cm.
- **Punho.**
  - Com 60° de extensão a pessoa faz todas as tarefas do dia a dia (estudo de 1991 com 40 adultos).
  - Com a palma no chão, a extensão do punho é 90° menos a inclinação do antebraço em relação à vertical.
  - Com o antebraço a 70–75° do chão, a extensão fica em 65–75°, dentro do limite de 80° da lei.

## Como isso vira a animação (30 fps)
| Fase | Quadros | O que acontece |
|---|---|---|
| Corrida | 0–27 | A corrida aprovada (`digo_correr_APROVADA`, 1,9 m/s), avançando de verdade, com a pipa segura à frente nas duas mãos |
| Engancha | 27 | O pé direito no final do balanço (cerca de 76% do balanço): a ponta pega no chão e o pé é posto ali mesmo (abaixamento) |
| Desequilíbrio | 27–42 | O tronco gira para a frente; a perna esquerda dá o passo de recuperação, mas curto (só 14 cm à frente do quadril) |
| Queda | 42–55 | O joelho esquerdo cede e os braços se esticam à frente. A palma chega com os dedos para cima, a cabeça erguida e o olhar no chão à frente |
| Impacto | 55–62 | As mãos tocam primeiro (q55) e o joelho esquerdo logo depois (q58). Os cotovelos dobram de quase esticados até uns 30° para absorver |
| No chão | 62–76 | Apoio em mãos, joelho esquerdo (dedos dobrados no chão) e ponta do pé direito atrás |
| Levantar | 76–100 | Empurra com as mãos, traz o pé direito à frente (meio ajoelhado), endireita o tronco e levanta pela perna direita |
| Olhar | 104–122 | Olha para trás e para cima, procurando a pipa |
| Volta | 122–134 | Volta para o primeiro quadro de `digo_parado_APROVADA` |

## Limites usados
- **Lei do Eduardo:** tornozelo de −20 a +35°; joelho só dobra para trás; punho ±80/±30°; torção nos ossos Twist ≤ 36°; coluna −30 a +60°; pescoço −90 a +50°; quadril −20 a +125°.
- **Ajoelhar:** ajoelhado com os dedos dobrados, o tornozelo fica perto do neutro. Com o peito do pé no chão, a flexão para baixo passaria dos 35° da lei. Por isso o joelho esquerdo apoia com os dedos dobrados.

## Fontes
- [Eng, Winter & Patla 1994, Exp Brain Res](https://link.springer.com/doi/10.1007/BF00227520)
- [Pijnappels et al. 2004, J Biomech](https://research.vu.nl/ws/files/43522915/Pijnappels_JoB_2004a.pdf)
- [Roos et al., estratégia, força e posição da perna na recuperação](https://researchportal.bath.ac.uk/en/publications/the-role-of-strategy-selection-limb-force-capacity-and-limb-posit/)
- [Debelle et al. 2020, Front. Sports Act. Living](https://frontiersin.org/articles/10.3389/fspor.2020.00082/full)
- [ISB 2005, cotovelo no impacto em mulheres](https://media.isbweb.org/images/conf/2005/abstracts/0451.pdf)
- [Queda sobre a mão estendida, estratégia do cotovelo (Springer 2017)](https://link.springer.com/article/10.1007%2Fs40846-017-0342-1)
- [Quedas no snowboard (SPONET)](https://www.sponet.de/sponet/Record/4024622?lng=en)
- [Amplitude funcional do punho (Mayo)](https://mayoclinic.elsevierpure.com/en/publications/functional-ranges-of-motion-of-the-wrist-joint/)
