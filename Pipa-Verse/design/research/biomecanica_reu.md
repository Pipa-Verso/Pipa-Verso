# Biomecânica — jogar o réu (linha com pedra) para soltar a pipa presa no fio

2B-reu-animacao, 11/11/2026. Usado para roteirizar `tools/reu/gerar_reu.py`.

## Fontes consultadas
- Arremesso acima da cabeça (beisebol/handebol/dardo): seis fases — preparação, passada, armar, aceleração, desaceleração e acompanhamento. Cadeia cinética aberta: a força nasce nas pernas e passa pelo quadril, pelo tronco e pela escápula até o braço. A rotação do tronco, a rotação interna do ombro, a extensão do cotovelo e a flexão do punho são os quatro motores da velocidade.
  Fontes: [JSSM 07-47](https://www.jssm.org/jssm-07-47.xml-Fulltext), [Physiopedia — pitching](https://www.physio-pedia.com/Biomechancis_of_baseball_pitching), [Roach & Lieberman, J Exp Biol 2014 (doi 10.1242/jeb.103275)](https://dash.harvard.edu/server/api/core/bitstreams/7312037e-05c9-6bd4-e053-0100007fdf3b/content), [Frontiers 2022](https://www.frontiersin.org/articles/10.3389/fspor.2022.868263/endNote).
- Funda e laço: a velocidade de saída é a velocidade tangencial da pedra no círculo, e a direção de saída é a tangente no ponto em que a linha é solta. O giro feito ao lado do corpo é tocado pelo punho e pelo antebraço, com a mão descrevendo um círculo pequeno adiantado em relação à pedra.
  Fonte: [Denny, "Internal ballistics of the sling", Am. J. Phys. 2025 (doi 10.1119/5.0226263)](https://www.aip.org/scilights/how-far-will-the-sling-bullet-go).

## O que vale para o réu
- **Giro.** É feito ao lado do corpo, num plano vertical frente–cima, com a mão um pouco acima do ombro.
  - A pedra sobe pela frente: embaixo → frente → em cima → atrás.
  - A linha tem cerca de 0,40 m e roda a 2,5 voltas/s (2 voltas a cada 24 quadros a 30 fps).
  - O círculo da mão tem 3–4 cm de raio, adiantado cerca de 90° em relação à pedra.
  - Ombro abduzido cerca de 100°, cotovelo dobrado de 70–90° e punho solto.
  - O tronco inclina cerca de 4° para o lado oposto (contrapeso) e oscila ±2° a cada volta.
  - O olhar fica no alvo, como quem mira.
- **Arremesso.** A cadeia é proximal → distal, com 1–2 quadros de atraso entre os elos.
  - Armar: o peso vai para trás e para baixo, sobre a perna de trás. O quadril desce cerca de 3 cm e o tronco gira cerca de 18° para o lado do braço.
  - Aceleração: os joelhos estendem e o quadril vai para a frente e para cima. O tronco gira para o outro lado e estende cerca de 10° (o arremesso é para o alto).
  - O ombro flexiona e o braço estica para a frente e para cima. O giro acelera até cerca de 1,6× na saída.
  - Soltar: a pedra sai com a direção da tangente. Para passar por cima de um fio a cerca de 7 m de altura e 2,8 m à frente, a saída fica perto de 75–80° acima da horizontal, a cerca de 11 m/s. Com o giro "subindo pela frente", isso acontece com a pedra à frente da mão, um pouco abaixo dela.
  - Acompanhamento: o braço continua para cima, na direção do alvo, e a mão abre (a linha corre).
- **Puxar.** É mão sobre mão, numa linha que desce do fio (cerca de 66° de elevação).
  - A mão de cima agarra a linha com o braço quase esticado à frente e para o alto, e puxa cerca de 0,40 m até a altura do umbigo. A outra mão sobe pelo lado e agarra acima.
  - Em cada puxada o quadril vai 1,5–2 cm para trás, o tronco inclina para trás de 6 a 9° e gira cerca de 5° para o lado da mão que puxa.
  - O olhar fica na pipa.
- **Pés.** Ficam plantados durante toda a ação: o esquerdo cerca de 5 cm à frente e o direito cerca de 5 cm atrás, com 19 cm entre eles. O tornozelo fica dentro de +20/−35°; o calcanhar sobe só se passar de 17°.
