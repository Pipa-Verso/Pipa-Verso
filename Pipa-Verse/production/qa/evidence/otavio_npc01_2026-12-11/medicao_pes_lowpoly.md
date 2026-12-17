# Otávio low poly — pés × chinelo × tira (11/12/2026 22:48)
Fonte: OBJ exportado pela GUI de Avatar/Otavio_NPC01_lowpoly_2026-12-11.blend (modificadores aplicados), medir_penetracao.py (mm).

| Par | mín | DENTRO | obs |
|---|---|---|---|
| Chinelo_D × pele | 0,815 | 0 | |
| Chinelo_E × pele | 0,806 | 0 | |
| TiraV_D × pele | -0,041 (1 vértice) | 1 | 0,04 mm = contato, abaixo do erro de faceta (0,22 mm) da ferramenta |
| TiraV_E × pele | 0,030 | 0 | |
| TiraV_D × Chinelo_D | 0,603 | 0 | |
| TiraV_E × Chinelo_E | -5,478 (1 vértice) | sinal FALSO | teste de raio (paridade): ponto FORA, 1,48 mm acima da sola (malha esparsa engana a pseudonormal) |
| Sola × chão (y mín) | D 0,105 / E 0,023 | — | nada abaixo de z=0 |

Dobra da ponta externa da TiraV_E (lowpoly_tiraE_lado.png): idêntica com Decimate 0,05 (764 tri) e 0,15 (2294 tri) → vem do modelo aprovado, não da redução; não mexido (só o que ele mandou).
