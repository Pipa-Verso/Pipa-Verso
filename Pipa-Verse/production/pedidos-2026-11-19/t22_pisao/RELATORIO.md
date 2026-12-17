# T22: pisão no chão (`kb_pisao_chao`), AGUARDANDO APROVAÇÃO (22/11/2026)

Pedido do Eduardo: "O chute ta aprovado, agora faz um pisando também pra gente fazer uma sequencia de chutes no chao".

## O que foi feito
- **Animação nova:** `kb_pisao_chao`, com 26 quadros a 30 fps (0,87 s). O chute de bico aprovado tem 24 quadros.
  - Foi feita no mesmo gerador `tools/animacao/kb/golpe_chao.py`, como `GOLPE="pisao_chao"`.
- **O chute aprovado continua idêntico.**
  - O `kb_chute_chao` gerado pelo gerador novo e pela cópia datada (`antes/`) é igual número por número: diferença 0,000000.
  - Comparado com o `pose_kb_chute_chao.json` aprovado, só há diferença de arredondamento no 6º decimal (183 de 5568 números, ±0,000001).
- **Fases**, saindo da guarda aprovada (`kb_guarda_APROVADA` q0) e voltando para ela:
  - **q0–q7, armar:** perna de trás (direita). O joelho sobe alto e a coxa chega a 115° de flexão (quase horizontal). O pé vai à frente por cima do alvo; esse é o passo curto da perna do pisão. O peso passa para o pé de apoio.
  - **q7–q9, pisão:** em 2 quadros a sola desce chapada no alvo. O quadril cai 7,5 cm e vai 12 cm à frente. O tronco inclina e o quadril abre (estilo GTA).
  - **q9–q12, peso em cima:** a sola fica parada em cima do alvo, sem deslizar.
  - **q12–q15, sobe:** a perna sobe de novo.
  - **q15–q25, volta:** a perna volta e pousa na guarda.
  - **Braços:** em guarda (punhos no queixo) o golpe inteiro, e os olhos ficam em quem está no chão.
- **Alvo:** o tronco de quem está deitado, com o topo a 0,18 m do chão. O tornozelo para a 0,50 m à frente e a sola cobre de 0,46 a 0,71 m à frente.
- **Pé de apoio:** fica plantado. Não dei passo com ele porque a ponta do pé esquerdo já fica em 0,40 m e entraria no alvo. O "passo à frente" é a própria perna do pisão.

## Medidas (todos os quadros, `medidas/medidas.txt`)
| Conferência | Resultado |
|---|---|
| Biomecânica (`biomecanica.py`) | **0 juntas fora**: pisão, chute e guarda |
| Tornozelo D (canela × pé) | −18,0° (no q23, que já é a própria guarda) … +5,0°. **No impacto: +0,5°**, sola chapada |
| Tornozelo E (apoio) | −17,9° (q12, limite −20°) … +1,5° |
| Joelho D / E | 120,7° (q5) / 86,8° (q11); limite 140° |
| Quadril D: flexão / abdução / rotação | 114,6° (q7, limite 125°) / 41,9° (q9, limite 60°) / 29,1° (q20, limite ±60°) |
| Joelho D: rotação (pé fora do plano da perna) | −15,2° (limite ±45°) |
| Coluna: flexão / lateral / rotação | 14,0° / 17,4° / −13,6° |
| Pescoço: flexão / rotação | 26,2° / −27,6° |
| Cotovelos E / D | 101,0° / 110,8°; punhos ≤ 8,4° |
| Dedos do pé (dobra no metatarso, limite 40°) | E 13,8°, D 38,0° |
| Membro × corpo (malha + rosto) | **0,0 cm** nos 4 membros |
| PÉ × CHÃO (malha) | E +1,7 mm, D **−1,0 mm**. A guarda aprovada dá −0,8 mm e o chute aprovado também −0,8 mm |
| PÉ × ALVO | **0 mm de penetração** (nenhum vértice do corpo entra no alvo) |
| Folga sola × topo do alvo no apoio (q9–q12) | **0,3 mm** (contato) |
| Deslize | pé de apoio 0,0 mm; pé do pisão em cima do alvo 0,0 mm |
| Tremor | **0** |
| Distorção da malha nas juntas | arestas 0,67…1,60 da guarda. No chute aprovado é 0,47…2,17 |
| Volta à guarda | q0 **0,0 mm**, q25 **0,0 mm** |

- **Fotos em zoom** de corpo, tornozelos, joelhos e mãos nos quadros 4, 7, 9, 11, 14, 17 e 20: `tools/pedidos_2026-11-19/t22_pisao/fotos/` (63 fotos).
  - Conferi as do impacto, do apoio e do pouso.

## Correções feitas no caminho
- **Pé no chão:** na saída e no pouso, a base desfaz a dobra dos dedos da guarda proporcionalmente ao peso do chute, e a ponta entrava 20,6 mm no chão.
  - Correção, só no pisão: perto do chão os dedos ficam no máximo na horizontal, com a dobra limitada a 38°.
- **Dedos:** a primeira versão dessa correção levava a dobra a 49,5°. Agora a dobra é limitada a 38° (a lei pede ≤ 40°).

## Arquivos
- **Gerador:** `tools/animacao/kb/golpe_chao.py` (ramo `pisao_chao`, mais as funções `achatar_pe` e `dedos_no_chao`).
  - Cópia datada de antes: `tools/pedidos_2026-11-19/t22_pisao/antes/golpe_chao_2026-11-22.py`.
- **Medidor:** `tools/pedidos_2026-11-19/t22_pisao/medir_pisao.py`. A config fica em `medidas/cfg.json`.
- **Exibição:** `tools/pedidos_2026-11-19/t22_pisao/mostrar_sequencia.py`.
- **.blend de aprovação:** `tools/pedidos_2026-11-19/t22_pisao/APROVAR_2026-11-22_pisao_chao.blend`.
  - O arquivo-base aprovado não foi tocado.
- **Export:** `tools/pedidos_2026-11-19/t22_pisao/aguardando_aprovacao/pose_kb_pisao_chao.json`.
  - 26 quadros, 58 ossos, no mesmo formato do `pose_kb_chute_chao.json`.

## Para o Eduardo aprovar
- **O Blender 5.2 está aberto e tocando em laço** numa faixa NLA `mostrar_kb`: guarda (60 q) → chute no chão → pisão → guarda (60 q).
  - O chute emenda direto no pisão, porque os dois começam e terminam no q0 da guarda.
- **Nada foi para o Unity.** Depois do aprovado: copiar o JSON para `Assets/PipaVerse/Resources/` e ligar o pisão na sequência de golpes no chão.
- Sem commit e sem build.
