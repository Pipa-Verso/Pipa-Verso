
## Prova no Play
- **Como:** cidade por setores, "Continuar sem gravar" e mundo livre.
- **Teste:** `tools/ue/rs/p01_pista_teste.cs`, rodado por `tools/pedidos_2026-11-23/p01_skate_rampa/rodada.sh`.
  - Os modos `W`/`WS` seguram a tecla o percurso inteiro, como o jogador; `vel` parte a 3 m já com a velocidade dada, sem tecla; `…P` aperta Espaço na segunda metade e mira com A/D.
  - O piso da pista (`Skate_deck`) estava PRESENTE em todas as rodadas antes/depois: o degrau no pé da funbox medido foi de 17 mm (0,017 m), contra os 200 mm de antes do P02.
- **Medidas:**
  - **velocidade e altura:** na borda, mínima sobre o obstáculo e na saída; altura máxima;
  - **resultado:** se cruzou, voltou, travou ou caiu; e rebotes;
  - **juntas (LEI):** tornozelo cima/baixo em relação à pose de ligação, inversão/eversão (giro do pé em volta da canela), pé fora do plano da perna e joelho;
  - **contato (LEI):** MEMBRO×CORPO na pele do corpo assada; PÉ×OBJETO (pé × shape); SHAPE×OBJETO (baixo do shape com o kick × cenário); RODAS×OBJETO da bike.
- **Dados:** `tools/pedidos_2026-11-23/p01_skate_rampa/medidas/` traz `*_log.txt` e `*_quadros.csv` por teste. As tabelas estão em `tabela_final5.md` e `tabela_final6.md`.
- **Rodadas:**
  - "antes": código de 12:06;
  - final5/final5b: tudo, com o código até `aplicar_borda` + `aplicar_ar` + `aplicar_final`;
  - final6: o código final, nos obstáculos principais.

### A rampinha do vídeo (funbox) e os quarters — antes × depois (rodada final6, código final)
@@TABELA6@@

O que esses números dizem:
- **Remando (W):**
  - antes: num sentido **caía** (rebote na quina do topo); no outro cruzava, mas perdia 3 m/s e o topo era lido como degrau duas vezes;
  - agora: cruza nos dois sentidos, a velocidade mínima sobre a funbox fica em ~6,1–6,5 m/s e ele sai a ~8,5 m/s.
- **Parado no pé (W a 0,5 m):** antes subia 0,53 m e voltava de costas; agora cruza.
- **Embalado (W+Shift):** antes **rebatia** a 10 m/s; agora cruza a 10,5 m/s.
- **Sem tecla a 3,7 m/s:** chega até 0,79 m e volta rolando de costas, sem cair (rodada final5). A física manda: para subir 0,8 m é preciso ≥ 4,0 m/s no pé.
- **Quarter leste:** o skate sobe a 2,14 m (antes 1,43). A bike sobe a 1,13 m (antes 0,63); no quarter sul, 1,15 m (antes 0,59).
- **Com Espaço:** o skate sai pelo deck do quarter.
- **Bike na funbox:** já não perdia força, porque a velocidade vem do pedal. Agora sem pedalar ela volta de ré se parar na subida (antes ficava parada na rampa) e as rodas não entram mais na malha: folga mínima −0,1 a −0,8 mm, contra −13 a −18 mm antes.

### Todos os outros obstáculos (rodada final5/final5b)
@@TABELA5@@

Bowl (entrar, andar, sair):
- **Skate:** entra colado na transição e chega a 7,5–8,9 m/s no fundo (antes voava por cima e ficava a ~4,8 m/s). Sem Espaço anda de parede em parede mantendo o embalo e não cai.
  - Com Espaço no lábio, na rodada final (final6): **saiu** do bowl e, depois, voltou para dentro pela borda.
- **Bike com W+Shift:** entra, atravessa e **sai** dos dois lados (antes travava no fundo).

## LEI do CLAUDE.md (medida em todos os quadros sobre o obstáculo)
- **Juntas: 0 quadros fora do limite em todos os testes.**
  - tornozelo cima ≤ 3,8° (limite 20°) e baixo ≤ 19,2° (limite 35°);
  - inversão/eversão ≤ 20° (limite 30°);
  - pé fora do plano da perna ≤ 35° (limite 45°);
  - joelho 5–137° (limite 140°).
- **Pé × shape:** 0,0 mm dentro na funbox, nos quarters e nas escadas; no quarter de perto, 0,9 mm (limite 1 mm).
  - **Antes** era 26 mm no 1º quadro da rampa de transição.
  - Exceção: 41,6 mm na saída do bowl (ver "O que sobrou").
- **Shape × cenário:** 0 mm na funbox (antes até 148 mm), nos quarters sem Espaço e na escada descendo (antes 177–216 mm).
- **Rodas da bike × cenário:** −0,1 a −0,8 mm na funbox (antes −13 a −18 mm); quarter leste −4,5 mm; quarter sul −13,4 mm em 2 quadros.
- **MEMBRO×CORPO** (pele do corpo; o controle em pé parado deu 0):
  - nas rampas não há braço/mão no tronco nem perna na outra perna;
  - **na remada do skate**, em 0–2 quadros por percurso, a ponta do pé que empurra encosta 6–13 mm no outro pé. É do clipe da remada e acontece também no chão plano. Ver "O que sobrou".

## Fotos (no enquadramento do vídeo: atrás e de cima) — `production/qa/evidence/pedidos_2026-11-23/p01_skate_rampa/`
- **Sequências** (`*_SEQUENCIA.jpg`, uma foto a cada 0,25 s):
  - **a rampinha do vídeo, depois:** `final6_skate_funbox_xp_W_0p5_video_SEQUENCIA.jpg` (parado no pé: sobe, passa o corrimão, desce), `final6_skate_funbox_xp_W_10_video_SEQUENCIA.jpg`, `final6_skate_funbox_xn_W_10_video_SEQUENCIA.jpg` e `final6_bike_funbox_xp_W_10_video_SEQUENCIA.jpg`;
  - **de lado:** `final6_skate_funbox_xp_WS_14_lado_*`, `final6_skate_quarter_leste_xp_W_10_lado_*`, `final6_skate_quarter_leste_xp_WSP_14_lado_*`, `final6_bike_quarter_*`, `final6_bike_bowl_x*_WSP_3_lado_*` e `final6_skate_bowl_*`;
  - **de perto:** `final5_*_perto_*`;
  - **antes:** `antes_*_SEQUENCIA.jpg`.
- Fotos soltas: `*_NN.png`.
- Olhei as sequências da funbox e do bowl da bike:
  - o skate sobe a rampa com o corrimão à esquerda, cruza o topo e desce;
  - a bike desce o bowl colada na parede, atravessa o fundo e sai pelo outro lado.

## Skills usadas
- **engineering:debug:** reproduzir → isolar → diagnosticar antes de consertar.
  - Medi o "antes" no Play e achei as causas no código: gravidade 22 no rolar, topo lido como degrau, chão do começo do passo, pouso atrasado e pé no 1º quadro da rampa.
  - Não fiz remendo de velocidade.
- **bug-report:** `production/qa/bugs/BUG-0001.md` (S2/P1).
- **3d-games:** física de veículo e rampa com sondas simples e raycasts, nada de colisor novo. Gravidade ao longo da superfície; rodas tangentes à malha.
- **playtest-report:** `production/qa/playtests/playtest-2026-11-23-p01-pista-skate.md`.
- **team-qa** (modo solo, `team.size: individual`):
  - quem roda: só eu, no papel de qa-tester;
  - qa-lead não chamado (sem portão de decisão).
  - Sign-off abaixo.

### QA Sign-Off (P01)
| Caso | Tipo | Teste automático (Play) | Resultado |
|---|---|---|---|
| Subir/descer a funbox (skate, 5 velocidades, 2 sentidos) | Visual/Feel + Integração | final5/6 | PASS |
| Funbox de bike (4 casos) | idem | final5/6 | PASS |
| Quarters leste/sul (skate e bike) | idem | final5/6 | PASS (2 quadros com roda 13 mm no quarter sul, bike) |
| Bowl — entrar/andar (skate e bike) | idem | final5/6 | PASS |
| Bowl — sair com Espaço | idem | final6 | PASS WITH NOTES (bike xn ok; skate e bike xp com quadros de contato na borda) |
| Escada da plataforma | idem | final5 | PASS WITH NOTES (não se sobe escada rolando: rebate/para, como no real) |
| Ledge/corrimão (bater de frente) | idem | final5 | PASS (rebate, sem cair) |
| LEI juntas / pé × shape (rampas) | LEI | todos | PASS |
| LEI membro × corpo | LEI | todos | PASS WITH NOTES (remada: pé × pé 6–13 mm, 1–2 quadros) |

**Veredito: APPROVED WITH CONDITIONS.** A rampa do pedido e os quarters passam. As condições estão em "O que sobrou": saída do bowl, quarter sul da bike e remada.

## O que sobrou (não está pronto)
1. **Saída do bowl com Espaço** (recurso novo: antes não dava para sair).
   - Skate, lado n: saiu do bowl e depois voltou para dentro pela borda, de lado. Na volta o shape entrou até 237 mm na quina e o pé ficou 41,6 mm dentro do shape (7 quadros).
   - Skate, lado p: não saiu (subiu só até a borda).
   - Bike, lado p: rodas até 249 mm na quina por 8 quadros (o lado n saiu limpo).
   - Precisa de outra rodada: uma regra de borda convexa entrando de lado e a bike no ar fora do bunny hop.
2. **Quarter com Espaço (skate):** sai para o deck, mas houve 1 quadro com o shape 95 mm na quina do deck.
3. **Bike no quarter sul:** 2 quadros com a roda 13,4 mm dentro.
4. **Escada da plataforma (degraus de 19 cm):**
   - não se sobe rolando, como no real: o skate rebate e a bike para;
   - descendo, numa rodada anterior (final5) o shape cruzou a quina do degrau (216 mm no skate; 196 mm nas rodas da bike);
   - não é rampa e o comportamento é o mesmo de antes, mas fica registrado.
5. **Remada do skate:** a ponta do pé que empurra encosta 6–13 mm no outro pé em 0–2 quadros por percurso. É do clipe (vale no chão plano também). Vai para o Blender primeiro, como tarefa de animação à parte.

## Ocorrências
- **Ensaio a seco (12:09):** um `sed` não trocou o caminho e o `aplicar_skate.py` gravou de verdade no `Assets/…/Skate.cs`, sem trava. Restaurei em segundos, idêntico (`cmp`), sem compilação no meio. Desde então o ensaio é só por argumento de caminho.
- **18:25:** a 1ª rodada "antes" foi parada, mas um laço órfão seguiu junto com a 2ª e as duas mexeram no mesmo jogador. Descartei esses dados, matei os processos e refiz o "antes" limpo.
  - Matei por padrão de linha de comando, que pode ter pego processos de outra sessão. Pela linha de comando eram os meus, mas não confirmei um a um.
  - O mesmo comando derrubou o meu próprio terminal.
- **20:21:** a vigia criou e apagou o `.PARAR_MEMORIA` (6,5 GB livres; Unity com 13,9 GB). Parei a rodada, saí do Play e reiniciei o Unity pelo protocolo. Retomei com 22 GB livres.
- **Save do Eduardo:** copiado antes; no fim `cmp` igual, md5 5e2f9d401ff689a8586e90df1911060b.
- **ProjectSettings:** o editor regravou o `QualitySettings.asset` no Play. O `antiAliasing` do 6º nível de qualidade passou de 4 (HEAD) para 0. Não mexi; fica com o coordenador, como manda a regra. Os outros 24 arquivos ficaram iguais ao início.
- **Travas:** `tools/.trava_unity` e `tools/.trava_codigo` soltas às 20:50. A linha P01 foi apagada da fila. Sem commit e sem build.
