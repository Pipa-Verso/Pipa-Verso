# t02 rodada15 — MONTAR na BMX: causas da prova rodada14 e correção no jogo (16/11/2026)

Pose aprovada (Eduardo, Blender): `montar_bmx_TENIS1311` = `Resources/pose_montar_bmx.json` (igual a `rodada6_parado/unity/`, cmp ok). **Não muda.**
Prova rodada14 (16/11 01:38): `T02_MONTAR=FALHOU | sola mín −11,2 | apoio 36,9 | dentro 16,3 | mão×manopla 17,6 | Δjunta 68,9°`.

## Causa de cada falha (defeito real × erro do medidor)
| Falha | De quem | Por quê (prova) |
|---|---|---|
| Sola −5,9…−11,2 mm (q7,5–q17,5) | **JOGO** | `Pedalar.Colocar`: o peso da pose sobe em 0,12 s (`aj.tempoMontar×0,4`) com o clipe já andando a 150 q/s → q0–q18 nunca aparecem inteiros; idle × montar misturados (peso 0,28–0,97 no log) afundam o pé. |
| Sola −2,0…−2,7 mm (peso 1) | **JOGO** (avatar) | a malha do pé do jogo fica 1,4–2,2 mm abaixo da do Blender (achado da rodada10); o `SolaNoChao` só rodava no Andando. Fim do montar −1,8 → Andando +0,4 (com SolaNoChao). |
| Pé de apoio 36,9 / 9,1 mm (q27,5 / q30) | **MEDIDOR** | a pose aprovada não tem pé no chão em q26–q32: passinho do pé E 26→32 sobe até 9 cm e o pé D vai suspenso na bike de q24 a q39 (`tools/bike_anim/montar_bmx_APROVADA_fonte.py`: `passo(PE_E, sobe_ate=0.09)`, `PD_BIKE`); o corpo fica no tubo (perna×tubo 1,4–2,0 mm). O Blender só conferiu "nada abaixo de z=0" (`chao_min_mm`), nunca o apoio. |
| perna×Frameset 7–16 mm, mão×Bars 2,8–10 mm | **MEDIDOR** | Frameset (100 arestas de borda), Bars (72), Stem, Forks, Iron Bar, Crankset, rodas são malhas **ABERTAS** (`fbx_aberto.py` no `BMX_Vermelha.fbx`); "dentro" por paridade de raios dá falso positivo. Prova: no parado (Andando) "pernaE dentro do Frameset 8,9 mm" com a menor folga até o tubo 3,5 mm; no Blender o tubo fica a 21,1 mm. Grip, Pedal, Seat, Peg são fechadas (medida certa). |
| perna D × quadro em q5–q15 | **JOGO** (mistura) + medidor | mesma mistura idle×montar da 1ª linha. |
| mão D DENTRO da manopla 7,3–9,1 mm (q20–q27,5); mão E 8,1–17,6 mm fora (q20–q22,5) | **JOGO** | Grip.002/.003 são fechadas: é real. No Blender as mãos ficam na pegada do parado presa à bike nos 46 quadros (fonte: "mãos fechadas nas manoplas (a pegada do parado, girando com a bike)"); no jogo o montar não tem IK nenhum (`AjustarDepoisDaPose` saía fora do Andando). Bike igual (Vermelha = Azul ±0,5 mm no FBX, inclinação com as mesmas chaves em smoothstep, giro pela raiz no chão), então a diferença está no avatar do jogo × Genies do Blender (o mesmo que dá os 2 mm da sola); com o braço E esticado (cotovelo 3–7° em q13–q23) qualquer diferença tira a mão do alcance. |
| Estalo 68,9° (joelho D q17,5), 67°, 43°, 36° | **JOGO** | 45 quadros em `aj.tempoMontar` 0,30 s = 150 q/s = 5× os 30 q/s do Blender. O clipe aprovado tem 43° (q16→17), 42° (q17→18), 65° (q18→19, coxa D), 41° (q20→21) por quadro de 30 q/s; a 150 q/s isso vira 100–160°/quadro de jogo. |
| Joelho 120°, cotovelo 133°, pé×pedal ≥ 26,5, selim ≥ 30 | ok | dentro da lei. |

## Mudança (`patch15.py`, relê do disco, trechos únicos; compilado: 0 erros)
1. `Pedalar.Update`: o clipe espera no q0 até `PesoEntrada` = 1 (0,12 s) e anda por `AvancarClipe`: até 150 q/s, mas em cada intervalo
   no máximo `aj.velJuntaMontar / Δjunta` (Δ = maior giro de junta relativo ao pai, calculado do próprio JSON ao carregar). O descer usa o mesmo.
2. `AjustesBike.velJuntaMontar = 1080 °/s` (18°/quadro a 60 q/s, 10 % abaixo do limite de estalo da prova).
3. `Pedalar.AjustarDepoisDaPose`: no clipe do montar/descer, `SolaNoChao` (mede só com peso 1 e não desce durante o clipe) e `MaosNaPegada`
   (IK de dois ossos, cotovelo no plano da pose, até a mão do próprio clipe no q45 = parado q0 neste avatar, no referencial da bike).
4. `PoseCalculadaGenies.OssosNoQuadro` (método novo, igual ao `PontaDoGolpe`).

Previsto fora do Unity (`simular15.py` → `simulacao15.txt`, relógio 1/60): montar 0,87 s (era 0,30 s com a mistura por cima; antes de 03/11
era 0,80 s), Δjunta máx 18,0°/quadro (era 68,9° medido), joelho máx 129°. Sola, mãos e "dentro" só o Play mede.

## Medidor (`gerar_prova15.py` → `tools/ue/rs/t02_prova_montar15.cs`; mesmos limites)
Malha aberta pela face mais perto (a paridade antiga continua no log para comparar); pé de apoio fora de q26–q32; roupa do vértice dentro,
ossos do avatar × Blender e correção do IK das mãos no log; inválida se o Play não tem a rodada15.

## Arquivos
`aplicar.sh` (desfazer: `aplicar.sh desfazer`), `prova.sh`, `ORDEM.txt`, `patch15.py`, `gerar_prova15.py`, `simular15.py`, `simulacao15.txt`,
`compilar_teste.rsp`, `teste/` (os 3 .cs já com o patch), `antes/` (cópias de 16/11 02:00).

## Status
PREPARADO, NÃO APLICADO (nada em Assets, nada no Unity). Falta o coordenador: aplicar.sh → Play novo → prova.sh.
Risco declarado: se o braço E do avatar não alcança a manopla em q13–q23 (cotovelo já esticado na pose), o IK leva a mão só até o alcance;
se a prova ainda mostrar mão E > 8 mm ali, o resto é da pose (quadril 1–2 cm mais perto da bike nesses quadros) e volta ao Blender.
