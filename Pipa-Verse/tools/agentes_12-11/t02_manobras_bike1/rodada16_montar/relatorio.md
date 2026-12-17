# t02 rodada16 — MONTAR: o que sobrou da prova15 (16/11 02:23) e a correção (em cima da rodada15)

Prova15: `sola −8,3 | apoio 6,9 (ok) | dentro 21,3 | mão×manopla 18,1 | Δjunta 28,8° | joelho 129 | cotovelo 140`.
Ossos do avatar medidos no Play × Genies do Blender: **clavícula 154,8 × 123,3 mm**, braço 204,4 × 206,5, antebraço 202,1 × 202,0,
coxa/canela iguais. O avatar do jogo não tem o esqueleto em que a pose foi feita (braços diferentes).

| O que sobrou | Quadros | De quem | Correção |
|---|---|---|---|
| Sola −1,7…−8,3, mãos 7,5–10,1 mm dentro das manoplas, cotovelo 27–28°/quadro | q0 (entrada, peso 0,14–0,97) | JOGO | entrada 0,25 s em smoothstep; sola medida a cada quadro na entrada; mão chega por cima (5 cm × (1−peso)) |
| Mão E 9–18 mm fora da manopla (cotovelo E 3°, esticado) | q12–q23 | JOGO (avatar ≠ Blender) | clavícula gira o mínimo, ≤ 12°, quando o braço não alcança. Alternativa no Blender: quadril 18 mm mais perto da bike em q12–q23 |
| Mão × Bars 1,3–4,1 mm (2–6 vért.) + × Grip 1,0–1,2 mm (as duas medidas concordam) | todo o montar **e o parado** (fim+20: 4,1 mm) | JOGO/pegada | pegada 6 mm para fora da ponta interna da manopla e 1,5 mm para fora da superfície, no montar e no parado |
| Perna D 21,3 mm + tênis D 14,8 mm DENTRO do Frameset | **só no meio-quadro q18,4–q18,7** (q18,2 e q19,0 limpos) | **POSE (Blender)** | a coxa D gira 65° de q18 para q19 (é a correção da rodada6 "q19 = 90% entre q18 e q20"). No meio do caminho, o pé passa por dentro do tubo. O Blender só conferia quadros inteiros. Nada no jogo resolve sem estalo |
| Calça (WardrobeGear) 7,5–11,3 mm dentro do tubo; a pele não entra | q31–q45 **e o parado** (8,9 mm) | **POSE + ROUPA (Blender)** | a pose foi feita sem roupa; a coxa E fica a ~2 mm do tubo com a calça larga do jogo |
| Pé de apoio | ok (6,9 ≤ 8) | — | — |

## Decisão do coordenador (Blender)
1. **montar q17–q20, perna D:** refazer a passagem com mais quadros entre q18 e q19, ou subir o pé, para o tênis e a perna ficarem ≥ 2 mm acima do Frameset **também nos meios-quadros** (conferir em passo 0,1 quadro). Hoje: tênis 14,8 mm e perna 21,3 mm dentro em q18,4.
2. **parado (todos os quadros) e montar q31–q45:** afastar a coxa E do tubo ≥ 12 mm, com abdução da coxa E de ~2° (ou quadril 12 mm para a esquerda), medindo com a calça do jogo (WardrobeGear_d506d6266ee70d95). Pior caso de hoje: 11,3 mm dentro.
3. (opcional, em vez da clavícula no jogo) montar q12–q23: quadril 18 mm mais perto da bike (QUAD_MUNDO x 0,61/0,64/0,60 → 0,59/0,62/0,58) e conferir no esqueleto do avatar do jogo.

## Arquivos
`patch16.py` (Pedalar.cs, AjustesBike.cs; compilado, 0 erros), `aplicar.sh` (desfazer volta à rodada15), `prova.sh` (`ue/rs/t02_prova_montar16.cs`
= prova15 + clavícula no log), `simulacao16.txt` (montar 0,98 s, Δjunta ≤ 18°), `teste/`, `antes/`.
Status: PREPARADO, NÃO APLICADO. Mesmo com a rodada16, os itens de POSE acima continuam falhando na prova até o Blender.
