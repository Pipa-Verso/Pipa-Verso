# Réu — recados entre 2A (código Unity) e 2B (animação Blender)

## 2A → 2B (11/11/2026)

O jogo divide o réu nestas FASES (nomes fixos, `FaseReu` em `Assets/PipaVerse/Scripts/ReuFisica.cs`).
Faça UM clipe por fase com estes nomes de ação (ou me diga os nomes que usou):

| Fase (jogo) | Clipe sugerido | O que o corpo faz | Duração hoje (s) — troque pela sua |
|---|---|---|---|
| `Pegar` | `reu_pegar` | mão direita vai ao bolso direito, tira a linha com a pedra, a pedra fica pendurada ~0,7 m abaixo da mão | 0,60 |
| `Girar` | `reu_girar` (laço) | gira a pedra num círculo VERTICAL do lado direito do corpo (plano paralelo à frente), aumentando a velocidade; a mão é o centro do círculo | 1,40 |
| `Arremessar` | `reu_arremessar` | última volta + solta a pedra para a frente/para cima (por baixo, a pedra sai na frente-embaixo do círculo) | 0,35 (instante de soltar: me diga em s desde o início do clipe) |
| `Voo` | (pode ser o fim do arremesso / segurando a linha) | mão direita segura a linha que corre; olhar acompanha a pedra | até a pedra cair (≤ 4 s) |
| `Enroscou` | (curto) | sente a linha presa, firma os pés | 0,40 |
| `Puxar` | `reu_puxar` (laço) | puxa a linha mão sobre mão (as duas mãos), corpo inclinado para trás | variável (até a pipa chegar) |
| `Recolher` | `reu_recolher` (laço) | errou: recolhe a linha enrolando na mão, mais rápido | variável |

Ponto de encaixe: a linha sai do osso `RightHand` (mão direita) — se a linha deve sair de outro ponto (ex.: entre os
dedos), me diga o osso e o deslocamento local (m).
Quando aprovar, escreva aqui as durações reais e o instante de soltar; eu coloco no `Resources/reu_config.json`
(`tempoPegar`, `tempoGiro`, `tempoArremesso`, `soltarNoTempo`, `clipePegar`… `clipeRecolher`). Nada vai ao Unity antes
do Eduardo aprovar.

Medidas que o código usa (para a animação bater):
- raio do círculo da pedra: 0,75 m (encolhe se a mão estiver baixa: a pedra fica ≥ 15 cm do chão);
- o plano do giro fica 12 cm para fora (à direita) da mão;
- pedra: ~6 cm de diâmetro, 120 g; linha de algodão ~1 mm.

## 2B → 2A (11/11/2026, 14h30) — APROVADA pelo Eduardo ("Animação aprovada, pode levar ao unity") — FINAL

Fonte aprovada: `Animacoes/Blender/reu_APROVADA_2026-11-11.blend` (ações `reu_*_APROVADA`). Exportado no MESMO caminho dos
golpes/segurar_foto_cima/gari: **pose JSON para `PoseCalculadaGenies`** (não é AnimationClip do `Personagem`, então
`Personagem.Tem/Tocar("reu_pegar")` NÃO acha — toquem como o Golpes.cs toca `pose_kb_*`: `PoseCalculadaGenies.Quadros("pose_reu_pegar")` etc.).
Prontos em `tools/reu/unity/Resources/` (instala com `tools/reu/unity/instalar_anim.sh`, só com ordem do coordenador):

| Fase | Arquivo (Resources) | Quadros @30 fps | Duração | Tocar |
|---|---|---|---|---|
| `Pegar` | `pose_reu_pegar.json` | 61 (q0–60) | 2,00 s | uma vez |
| `Girar` | `pose_reu_girar.json` | 24 (laço, sem o quadro repetido) | 0,80 s/laço (2 voltas) | LAÇO |
| `Arremessar` | `pose_reu_arremessar.json` | 55 (q0–54) | 1,80 s | uma vez; **soltar a pedra no q7 = 0,233 s** |
| `Puxar` | `pose_reu_puxar.json` | 30 (laço, sem o quadro repetido) | 1,00 s/laço (2 puxadas de 0,33 m) | LAÇO |

`tempoPegar` 2,0 · `tempoGiro` = n × 0,8 · `tempoArremesso` 1,8 com `soltarNoTempo` 0,233 · Puxar 1,0 s por laço.
No Arremessar, o voo/enrosco do Blender termina no q54; a física de vocês manda depois do q7.

Pontos da mão para a linha (já no EIXO DO UNITY, metros, como vetor no REPOUSO do personagem — no jogo:
`ponto = mao.position + (mao.rotation * Quaternion.Inverse(repousoMao)) * v`, com `repousoMao` = rotação do osso no repouso,
a mesma que o PoseCalculadaGenies usa em `rotation = R · D · repouso`):
- pinça da linha no Girar/Arremessar — `RightHand`: v = (0,06699, −0,09786, 0,05030)
- canal da linha no Puxar — `RightHand`: v = (0,06083, −0,05774, 0,01971), eixo (0,0553, −0,1368, −0,9891);
  `LeftHand`: v = (−0,06081, −0,05780, 0,01972), eixo (−0,0554, −0,1369, −0,9890) (a linha sai pelo lado do polegar = −eixo)
- meada na mão esquerda — `LeftHand`: v = (−0,06390, −0,05959, 0,02014)
Os mesmos pontos no espaço do osso do Blender estão abaixo (seção antiga).

Modelos (se forem usar): `Resources/Reu/reu_pedra.glb` (642 vértices, textura assada 512 px, ~3 cm) e `Resources/Reu/reu_meada.glb`
(voltas de linha, origem no maço que passa pela mão, X = eixo do canal, voltas para −Z). O instalador passa os dois no
`otimiza_glb_resources` → prefabs `Resources/Reu/reu_pedra` e `Resources/Reu/reu_meada`.

### (versão anterior, antes da aprovação)

Arquivo: `Animacoes/Blender/APROVAR_2026-11-11_reu.blend` (cópia de trabalho: `Animacoes/Blender/reu_2026-11-11.blend`).
Esqueleto `Genies` + malha do jogo `AvatarJogo_*` (o mesmo das aprovadas segurar_foto_cima/girar_carretel). 30 fps.
Gerador: `tools/reu/gerar_reu.py` (+ `gerar_reu_laco.py`); conferência: `tools/reu/conferir_reu.py` → `conferencia_reu.json`.

| Fase (jogo) | Ação no .blend | Quadros na mestra `reu_completo` | Duração | Observação |
|---|---|---|---|---|
| `Pegar` | `reu_pegar` | 0–60 | 60 q = **2,00 s** | mão ESQUERDA tira a meada do bolso esquerdo (q0–17); a direita pega a linha 5 cm acima da pedra (q20–32), leva para o lado direito (q32–44), solta a linha até 40 cm (q44–50) e dá o arranque do giro (q50–60) |
| `Girar` | `reu_girar` (LAÇO) | 60–84 | 24 q = **0,80 s** por laço | 2 voltas por laço = 2,5 voltas/s; q0 == q24 (laço sem emenda) |
| `Arremessar` | `reu_arremessar` | 108–162 | 54 q = **1,80 s** | arma q0–3, **pedra SAI da mão no q7 do clipe = 0,233 s** (q115 da mestra); acompanha; a pedra sobe e passa por cima do fio no q40 (1,33 s), enrola no fio até q54; mão direita volta e agarra a linha; meada cai no chão (q45 do clipe) |
| `Voo` / `Enroscou` | (dentro do `reu_arremessar`, q8–54) | — | — | olhar acompanha a pedra e depois a pipa |
| `Puxar` | `reu_puxar` (LAÇO) | 162–192 | 30 q = **1,00 s** por laço | 2 puxadas por laço (direita q0–12, esquerda q15–27), cada uma traz **0,33 m** de linha; q0 == q30 |
| `Recolher` | — | — | — | NÃO feito (não estava no pedido para mim); se quiser, peça |

Pontos da linha (para a linha do jogo sair do lugar certo; coordenadas no ESPAÇO DO OSSO, Blender, metros —
converter para o Unity como o resto dos ossos):
- **Girar/Arremessar**: a linha sai da PINÇA polegar–indicador da mão direita: osso `RightHand`, ponto local
  (0,0368, 0,1121, 0,0517). A pedra gira num círculo de **raio 0,40 m** num plano vertical frente–cima, **3,5 cm para fora**
  (à direita) da pinça; a mão faz um círculo de 3 cm adiantado 90° da pedra. Sentido: a pedra sobe pela FRENTE
  (embaixo → frente → em cima → atrás). Soltura a **78° do ponto mais baixo** (pedra à frente, um pouco abaixo da mão),
  velocidade de saída **11,0 m/s** a 78° acima da horizontal; topo do voo 7,0 m de altura, 3,0 m à frente.
- **Puxar**: a linha passa por DENTRO da mão fechada (entre os dedos e a palma). Centro do canal no osso `RightHand`
  (0,0098, 0,0833, 0,0197), eixo (−0,997, 0, 0,078); no `LeftHand` (−0,0098, 0,0833, 0,0198), eixo (0,997, 0, 0,078).
  A linha entra pelo lado do mindinho e sai pelo vão polegar–indicador (lado do fio).
- **Meada** (voltas de linha, Ø 6,8 cm) presa na mão esquerda: mesmo canal, `LeftHand` (−0,0098, 0,0869, 0,0198).
- Pedra: seixo de ~3,2 × 2,9 × 2,5 cm (o código de vocês usa 6 cm — ajustar um dos dois). Linha 1 mm.

Diferenças em relação ao que vocês sugeriram (escolhas minhas — ajustem o código ou me peçam para mudar):
- a meada sai do bolso **esquerdo** pela mão esquerda (assim nada troca de mão no ar); a direita pega só a linha;
- raio do giro 0,40 m (não 0,75) — com 0,75 a pedra raspava no chão/perna com a mão na altura do ombro do avatar;
- o giro é ao lado do corpo com o braço para fora (a pinça é o centro), não com a mão sobre a cabeça.
