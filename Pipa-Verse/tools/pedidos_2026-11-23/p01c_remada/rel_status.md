> **ESTADO REAL EM 24/11, 11:10 — A SAÍDA (`xl_remar_sai_v2`) ESTÁ REPROVADA; NÃO PEDIR A APROVAÇÃO DO EDUARDO AINDA.**
> O laço, a entrada e o andar passam. A saída falha no critério de arrasto posto pelo coordenador (pé em apoio: ≤ 2 mm por
> quadro e ≤ 3 mm no total depois do pouso, medido na bola do pé e no tornozelo de lado), que agora está no `conferir.py`.
>
> | Versão da saída | Onde está | Arrasto do pé direito (bola) | Arrasto do pé esquerdo (bola) | Maior aceleração na saída | Resto dos critérios |
> |---|---|---|---|---|---|
> | 10:19 (recuo do pé direito nos q3–6) | arquivo de aprovação | recua 3 cm encostado no shape | como o aprovado | 5,2 cm/q² | passa |
> | pouso do pé direito no q9 (`saida_pouso.py`) | cópia leve, 11:09 | até 9,1 mm/quadro, 72,7 mm depois do pouso (tornozelo 0,0) | até 22,6 mm/quadro (tornozelo até 18,0) nos q2–10: pior que o aprovado | 4,1 cm/q² (emenda laço→saída 4,2) | passa |
> | pés cravados por IK (`saida_cravada.py`), testada uma vez | descartada | 0,0 | 33,7 mm/quadro no passo, 89,2 no total | joelho direito 5,9 | **falha**: tornozelo esquerdo −21,8° em 12 quadros, torção 84,7°, 444 triângulos cruzando o shape, tênis até 12,4 mm dentro, apoio a 15,3 mm |
>
> Causa: nas poses da saída a distância entre os pés muda cerca de 13 cm entre o q1 e o q13 (é a troca de base do clipe
> aprovado, em que os dois pés andam 4–11 mm por quadro encostados no shape). Cravar os pés exige refazer as pernas da saída
> no gerador, resolvendo juntos a inclinação do pé, o limite do tornozelo e o assento no shape; o IK simples não resolve.
> As seções abaixo descrevem a versão das 10:19, que é a que está no arquivo de aprovação.

