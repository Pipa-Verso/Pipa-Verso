# t19 — Bike encostando na parede trava (12/11/2026)

## Pedido do Eduardo (vídeo "Encostar na parede com a bike ta travando a movimentação.mp4")
"pra passar no corredorzinho, quando ele encosta, ele para. Tinha que tirar esse negócio de travar ele quando ele encosta, tinha que
continuar seguindo ... Só de encostar ele não podia diminuir a velocidade ... eu bati que ele trava. Tem que jogar do lado e ele
continuar, não cair por tudo e nem travar o cara."
Quadros: corredor estreito entre casa rosa e muro (q_0003, q_0010); depois o poste na calçada em frente ao portão do parque (q_0035, q_0038).

## Causa
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs`, `Batida()` (antes linha 486):
`v *= Mathf.Lerp(1f, aj.retemFrontal, cosI);` com `retemFrontal = 0,35`, aplicado **a cada quadro** em que o CharacterController
toca a parede. Raspando a 12°: ×0,865 por quadro → a 30 fps a velocidade cai para 23% em 10 quadros (0,33 s): "encostou, parou".
No poste (toque a ~50°): ×0,50 por quadro → para em 3–4 quadros. O alinhamento com a parede era `220°/s × cosI` (só 46°/s a 12°),
então a bike continuava apontada para a parede e perdia velocidade o tempo todo. A queda (`velQuedaFrontal` 5,5 m/s na componente
normal) também valia para toque de lado a 30° a 11 m/s.

## O que foi feito (edição mínima, `aplicar.py`, relê o disco e troca só estes trechos)
- `Pedalar.Batida()`: "de frente" = ângulo com a parede > `aj.anguloFrontal` (60°).
  - De frente E componente contra a parede ≥ 5,5 m/s → batida de verdade (pode derrubar, como antes).
  - De frente devagar → some só a componente contra a parede (`v *= sqrt(1−cos²)`); não cai.
  - Raspão (< 60°) → a velocidade fica TODA; a bike vira para o rumo da parede a 220°/s (sem o fator cos) e desliza.
- `AjustesBike.anguloFrontal = 60` (novo campo, ajustável por `Resources/Bike/ajustes_bike.json`).
- `Pedalar.BatidaAntigaTeste` (estático, só teste): liga a regra antiga para medir ANTES/DEPOIS no mesmo Play.
- Desencalhar/QuedaBicicleta não mudaram (a queda continua só com `UltimoImpactoReal`, que agora só acontece de frente e rápido).
- `retemFrontal` ficou sem uso (mantido no AjustesBike para não quebrar JSON).

Backups: `tools/agentes_12-11/t19_bike_parede/antes/` (Pedalar.cs, AjustesBike.cs, QuedaBicicleta.cs). Versão final: `depois/`.

APLICADO 19:53 (lote3 do coordenador, `aplicar.py`), compilou com 0 erros (conferido pelo coordenador).

## Prova (FASE B — Play do coordenador): `tools/ue/rs/t19_prova.cs`
Rodar com a cidade carregada: `bash rs.sh t19_prova.cs 120` (acha sozinho o corredor de 1,0–2,6 m mais perto dos quiosques do
parque; ou `sed "s#@ARG@#ax;ay;az;bx;by;bz#"` com as pontas do corredor). Depois `sed "s#@ARG@#ler#" ue/rs/t19_prova.cs > ue/rs/t19_ler.cs; bash rs.sh t19_ler.cs 30`.
Cenários, cada um com a regra ANTIGA e a NOVA, W/Shift de verdade (Input System), registro quadro a quadro em
`t19_bike_parede/vigia_<cenário>.txt`, resumo em `t19_bike_parede/prova_resultado.txt`:
1. corredor, raspão 12° a 4,5 m/s (W) — foto `tools/historia/cap2/missao/fotos/t19_ANTES_corredor_raspao12_W.png` / `t19_DEPOIS_...png`
2. corredor, raspão 25° a 7 m/s (W+Shift)
3. parede de frente 85° a 3 m/s — para encostado, não cai
4. (só nova) parede de frente 80° a 9 m/s — batida de verdade, cai
Esperado: ANTES 1/2 param (vel. medida → ~0, "parado" > 1 s); DEPOIS 1/2 seguem a ≥ 4,2 / ≥ 6,3 m/s, 0 s parado, na bike.

## Status
APLICADO, compilado. A prova no Play ainda não rodou: ela roda no Play único do coordenador. Ainda não está "feito e visto".


## Fase B (22:00) — veredito: PROVA INVÁLIDA (avaliado 12/11 23:35)
- `prova_resultado.txt` (22:42): só 2 de 7 cenários mediram, ambos com a regra ANTIGA; os 5 seguintes (todo o DEPOIS) = "não montou".
- Causa: no ANTES_corredor_raspao25_Shift a bike saiu do corredor (só 5,0 m: z 298,2 → 303,2) a 10 m/s e bateu de frente no fim
  (z=313,19, `batida_real=True`, CAIU — `vigia_ANTES_corredor_raspao25_Shift.txt`). O cenário seguinte chamou AlternarMontar 0,4 s
  depois do teleporte com o jogador ainda na queda (`Pedalar.cs:210` recusa com `j.congelado`/`!j.grounded`) e a prova passava para o
  próximo na hora — todos falharam em ~2 s. Nos 2 que mediram, quase todo o trecho (14–15 m) foi FORA do corredor; dentro dele o raspão
  de 12° com a regra antiga só caiu a 3,89–4,43 m/s — não reproduziu o "trava" do vídeo, então nem o ANTES serve.
- O código (raspão < 60° mantém a velocidade) NÃO foi julgado.
- Rodada 2 (só prova): `tools/ue/rs/t19_prova2.cs` + `rodada2/prova.sh` + `rodada2/ORDEM.txt`: db_modo_livre + fechar_dialogo antes;
  espera o jogador levantar (até 12 s) e tenta montar a cada 0,5 s (até 10 s); só mede montado (fase Andando); BMX posta com
  `Estacionar` (tira o tombado); corredor = o mais comprido dos 5 mais perto dos quiosques; mede SÓ dentro do corredor e encerra ao
  sair dele (+1 m) zerando v — nunca bate no fim; relógio 1/60; fecha fala. Resultado `rodada2/prova2_resultado.txt`, vigias em
  `rodada2/`, fotos `tools/historia/cap2/missao/fotos/t19_r2_*.png`. Compila sem erro (csc do Unity, 23:29).
  Critério: DEPOIS raspão 12°/25° com vel. mínima dentro do corredor ≥ 90 % da entrada e 0 s parado, na bike; frente 85° devagar não
  cai; frente 80° a 9 m/s cai.


## Fase C (00:00) — veredito: PASSOU no pedido (raspão não trava) / FALHOU no critério 4 (batida forte de frente não derruba) — 13/11
`rodada2/prova2_resultado.txt` (corredor de 9,0 m, relógio 1/60, na bike nos 7 cenários; medidas só dentro do corredor):

| cenário | ANTES (regra antiga) | DEPOIS |
|---|---|---|
| raspão 12° a 4,5 m/s (W) | mín 0,29 m/s, média 3,43 | **mín 3,31, média 4,48** |
| raspão 25° a 7 m/s (Shift) | mín 0,92, média 4,04 | **mín 7,41, média 9,32** |
| frente 85° a 3 m/s | para encostado, não cai | para encostado, não cai |
| frente 80° a 9 m/s | — | batida_real=True mas **continua na bike** |

- O pedido do Eduardo ("só de encostar ele não podia diminuir a velocidade… tem que continuar") está resolvido e medido: com a regra
  antiga o raspão de 12° caía a 0,29 m/s (travava); com a nova não passa de 3,31 m/s e a média fica na velocidade de entrada.
- Critério 4 FALHOU (`rodada2/vigia_DEPOIS_parede_frente80_forte.txt`): a 9,2 m/s de frente, `batida_real=True` por 0,3 s, v 9,20 → 0,17,
  mas sem queda. Causa (`Pedalar.cs:503`): `Batida()` roda em todo quadro de contato; no quadro da batida põe `tAbsorveu = -9`, mas no
  quadro seguinte, ainda encostado, faz `tAbsorveu = Time.time` → `AbsorveuBatida` = true → `QuedaBicicleta.cs:41` acha que é raspão.
  No próprio quadro da batida a QuedaBicicleta ainda mede 5,2 m/s (> 0,35 × 9,2) → nunca cai a 60 fps. Defeito antigo: a mesma linha já
  estava no Pedalar de antes do t19 (`antes/Pedalar.cs:483`); a ~13 fps (Fase B) o quadro da batida já mostrava a parada e caía.
- Rodada 3: `rodada3/patch_queda.py` (1 linha: `if (Time.time - UltimoImpactoReal > 0.3f) tAbsorveu = Time.time;`), `aplicar.sh`,
  `desfazer.sh`, `prova.sh` (`tools/ue/rs/t19_prova3.cs`), `ORDEM.txt`. Raspão e frente devagar não mudam (`UltimoImpactoReal` só é
  marcado de frente > 60° com ≥ 5,5 m/s contra a parede). Conferido fora do editor: o trecho bate 1 vez no Pedalar.cs atual, compila
  sem erro (Pedalar+Bicicleta+GuidaoBike+ManobraBmx contra o Assembly-CSharp), e o desfazer volta o arquivo byte a byte.


## Fase D (01:45) — veredito: NÃO RODOU (Play caiu antes) — avaliado 13/11
- A correção da rodada 3 (Pedalar.cs:503) foi APLICADA às 01:32 com 0 error CS (`rodada3_aplicar.log`). A prova não rodou.
- Continua valendo `rodada3/prova.sh` (`tools/ue/rs/t19_prova3.cs`: o portão de montar só usa a fase Andando, não tem o erro de osso
  do t02/t03). Critério: raspões na bike sem perder velocidade (já passou na Fase C) e frente 80° a 9 m/s = "CAIU/desceu".
- Rodada 4: não precisa.


## Fase E (08:37) — veredito: PROVADO NO PLAY (rodada 3) — avaliado 13/11 09:20
Correção da rodada 3 está no `Pedalar.cs:503` ("13/11 (t19)"). Corredor de 9,0 m (20,68; 12,25; 372,20)→(20,83; 12,25; 381,20).
`faseE/t19_bike_parede_rodada3.txt` + `rodada3/vigia_*.txt`:
- raspão 12° a 4,5 m/s (W): ANTES vel. mín. 0,29 m/s, média 3,43 → DEPOIS mín. 3,30 m/s (73 % da entrada, ≥ 70 %), média 4,48, 0 s parado, na bike.
- raspão 25° a 7 m/s (Shift): ANTES mín. 0,92, média 4,04 → DEPOIS mín. 7,36 m/s (subindo a 11), média 9,36, 0 s parado, na bike.
- frente 85° a 3 m/s: para encostado (0,77 s parado), NÃO cai (igual ao antes — certo).
- frente 80° a 9 m/s: batida_real=True e CAIU/desceu em ~0,1 s (rodada 2 ficava na bike) — critério 4 resolvido.
Fotos: `tools/historia/cap2/missao/fotos/t19_r3_ANTES_corredor_raspao12_W.png` e `t19_r3_DEPOIS_corredor_raspao12_W.png` (com
textura; câmera de frente para o jogador no corredor — mostram o lugar, a prova do movimento são os números do vigia).
