# t02 rodada17-pose — montar/parado BMX: os 2 defeitos de POSE apontados pela prova do Unity (16/11/2026)

## Como medi (no Blender, na malha, com a calça do jogo)
- Calça do jogador importada: `WardrobeGear_d506d6266ee70d95_m_11` (masculina: a ficha tem AvatarBase/recmdZ4c4ENEO817 = IdMasculino),
  lida do .asset YAML (`ler_calca_unity.py` → `calca_unity.json`). Pesos do Unity nos ossos *Bind (`importar_calca.py`, objeto
  `Calca_jogo_d506_m` na coleção Ref_Unity_t02). Os bindposes do Unity batem com o repouso do Blender osso a osso (diferença 0).
- Meio-quadro igual ao Unity (`medir17.py`): slerp de cada osso entre q e q+1, quadril em lerp. Varredura de 0,1 em 0,1 quadro
  (`varrer17.py`): pele, tênis e calça das duas pernas × todas as peças da BMX.
- **A medida "dentro X mm" satura no raio do tubo** (é a distância até a superfície mais perto). Os 14,8/21,3/11,3 mm do Play
  escondem o tamanho real dos dois defeitos:
  1. Montar q18,4–q19,2: o pé D passa uns 90 mm abaixo de onde precisava. Com o quadril 90 mm mais alto e a mesma perna, ainda
     fura o tubo.
  2. Parado / montar q30–45: a calça é larga no gancho. O gancho fica uns 42 mm abaixo do topo do tubo, então o tubo atravessa a
     calça. Não é a coxa encostando no tubo.

## Defeito 1 — montar, perna D passando por cima do quadro (q17–q21): BLOQUEADO (não dá para resolver só com a perna)
Antes (1311): tênis D −16,5 mm (q18,5), pele D −11,6 mm (q18,7), calça D −14,8 mm (q18,3–18,9), Frameset + Stem.
Tentei refazer a passada de várias formas: IK com ápice, passada distribuída por esforço, ápice levantado, otimizador de pose com
conferência nos meios-quadros e passagem em duas etapas (joelho e pé). Nenhuma passa. A conta, com a coxa de 358 mm e o quadril em
z 919 mm no referencial da bike:
- O joelho tem que cruzar o plano do quadro (x = 0) em algum momento.
- Pela frente, o ponto mais alto que o joelho alcança em y −450…−520 é z 620–680. O tubo ali está em 646–655 e a calça precisa de
  +60 mm. Mais à frente ficam o Stem (y −567) e o guidão alto da BMX (até z 920), onde o joelho bate.
- Por trás (y ≈ −30, antes do selim), precisaria de extensão do quadril de −35…−40°. A lei é −20°.
- Subir o quadril também não dá: o braço E já está esticado (cotovelo 0° em q15–q21). Com 20 mm a mais, a mão E sai 19 mm da manopla.
Para resolver é preciso mudar a técnica aprovada. Opções para o Eduardo/coordenador:
(a) inclinar o tronco sobre o guidão e ficar na ponta do pé E, para subir o quadril uns 80–90 mm em q17–q20;
(b) passar a perna por trás do selim;
(c) mais inclinação da bike, o que exige dobrar os braços.
A passada aprovada ficou como estava.

## Defeito 2 — calça × tubo (parado inteiro e montar q30–45): BLOQUEADO pela pose
Antes: calça E −11,5 mm (parado, todos os quadros) e −14,7 mm (montar q29,8–45). Os vértices que entram ficam na costura do gancho
(x ≈ 3–7 mm, z 544–569). A pele passa a +21,1 mm.
- Abrir a coxa E não resolve: precisaria de 11,4–12°, o pé E sairia uns 130 mm, e o gancho continuaria no tubo.
- Subir o quadril 20 mm só chega a −10,2 mm (outros vértices do gancho entram).
- Para a calça sair do tubo, o quadril teria que subir uns 44 mm. Com as pernas retas (joelhos 3°) no parado, isso é ficar na ponta
  dos pés (calcanhar uns 20°) o tempo todo.
Sugestão: corrigir a ROUPA, não a pose. Subir o gancho dessa calça uns 45 mm no Blender, ou usar uma forma "de bike" quando monta.
Isso precisa da decisão do Eduardo.

## O que foi corrigido (achado na varredura, mesma lei: calça D × quadro) — montar_bmx_TENIS1611
| | antes (1311) | depois (1611) |
|---|---|---|
| calça D × Frameset q8,2–9,2 | −4,7 mm | ≥ 2 mm |
| calça D × Frameset q23,9–31,1 | −15,1 mm | ≥ 2 mm |
| como | — | perna D (pé no ar) aberta pelo quadril em volta do eixo da bike: q7–12 até 2,7°, q21–34 até 12,5° (envelope suave, 0 nos quadros de apoio, limitado para o quadril_abd ≤ 60) |
Conferência de todos os quadros (`conferir_tudo`): biomecanica OK (0 fora), colisão membro × corpo 0 mm, corpo × BMX 0 pares,
sola × chão ≥ 0,07 mm, pé × pedal ≥ 23,2 mm, mão × manopla com folga ≤ 3,66 mm e 0 dentro. Fora da passada, nenhum ponto das pernas
D fica abaixo de 2 mm em meio-quadro (q4–38).
Continua igual: a passada (q17,7–21,9) e a calça E (q29,4–45 e o parado). Parado: `parado_bmx_TENIS1611` = 1311 (sem mudança).

## Opcional (proporções)
O EsqueletoAvatar.prefab tem as mesmas medidas do rig do Blender: clavícula 123,3, braço 206,5, antebraço 202,0, coxa 358,3,
canela 309,5. O 154,8 do Play vem de `AvatarMontado.AplicarCorpo` → `FormaCorpo.DeltasLocais` (forma do menino, ombro largo),
aplicado no jogo depois do Animator. O rig do Blender NÃO tem a forma do menino. O quadril 18 mm mais perto não foi feito.

## Arquivos
- Blender (ABERTO na `montar_bmx_TENIS1611` + `montar_bmx_bike_APROVADA`, q18; trava solta):
  `D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\bike_genies_montar_tenis_APROVAR_2026-11-16.blend`
- JSON: `unity/pose_montar_bmx.json` (nova) e `unity/pose_parado_bmx.json` (dados iguais aos de Resources). Exportador conferido:
  reexportar a 1311 dá diferença 0 contra a rodada6.
- `aplicar.sh`: copia só a montar. Precisa do "aprovado" e da trava do Unity. Desfazer: `bash aplicar.sh desfazer`.
- Scripts: medir17.py, varrer17.py, ler_calca_unity.py, importar_calca.py, exportar_unity.py, passada17.py (tentativa de passada
  por IK, NÃO usada).
Status: PARCIAL. Os 2 defeitos pedidos estão BLOQUEADOS (precisam de decisão de design). A correção da calça D está pronta para
aprovar. Não mexi em Unity, Assets nem fiz commit.
