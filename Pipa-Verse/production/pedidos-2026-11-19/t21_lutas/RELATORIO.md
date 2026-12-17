# T21: lutas (NPC caindo rápido, sem reação, flutuando e sem chute no chão)

## Pedido
Vídeo "Lutas erradas":
- O NPC cai rápido demais e não reage.
- Ao levantar, ele "fica flutuando" e "começa a voar".
- Ele não briga de volta.
- Não dá para chutar quem está no chão: precisa de uma animação própria para isso.

## Causa, medida no Play
Testei em Play, por setores, com o save do Eduardo e sem gravar. As medidas estão em `tools/pedidos_2026-11-19/t21_lutas/medidas/antes_log.txt`.

Todo golpe de briga num morador perto da câmera ia para o **corpo físico do GTA4** (`CorpoAtivo`, o ragdoll), e não para as reações aprovadas. Isso causava cada um dos problemas do vídeo:

1. **Cai rápido e sem reação.** O 1º jab já punha o corpo físico em "Cambaleando". Ele chegava ao chão **0,78 s** depois desse jab.
2. **Sem as reações aprovadas.** Com o corpo físico ocupado, a `ReacaoNpc` desistia sempre. As animações aprovadas (cambalear no 1º e no 2º golpe, cair no 3º, levantar) nunca tocavam.
3. **Levanta do nada e fica flutuando.** O revide (guarda e golpes do NPC, por pose calculada) era posto por cima do corpo caído ou levantando. O morador aparecia de pé no ar.
   - Sola medida: **+7,9 cm** no ar e **−14 a −15 cm** dentro do chão.
4. **Voar.**
   - No nocaute, o corpo físico jogou o morador a **1,0 m** do chão.
   - Briga colada também levantava o morador. O raio que acha o chão sob os pés dele (`PesNoChaoNpc`) batia no esqueleto físico do jogador (camada 13) e o morador subia **7 a 12 cm**.
5. **Chutar no chão.** Os chutes aprovados (circular, teep, joelhada) batem na altura da barriga de quem está de pé. Num corpo deitado eles passam no vazio. Além disso, a cápsula de pé do morador caído barrava o passo do jogador.
6. **Não briga de volta.**
   - Quem revidava era só quem tinha a ficha "revida". Ketlen e Dona Zilda têm a ficha "foge".
   - A IA de briga tornava essas fichas "covardes": largavam a briga no 1º golpe.

**Histórico (git).** Golpes, ReacaoNpc, RevideNpc, CorpoLuta, PonteLuta e CorpoAtivo são os mesmos desde o commit de 04/11. Antes disso o código da luta não estava no git, e a única mudança depois foi +5 linhas no `CorpoAtivo.Quedas`, em 18/11, para a casa.
- Não achei um commit isolado das otimizações que tenha ligado o corpo físico na briga.
- A prova é o comportamento medido. Com o corpo físico fora dos golpes de briga, voltou exatamente o comportamento descrito como bom: cambaleia, cai no 3º, levanta e revida (rodada `semcorpo2`).
- Também vi que a t17 regerou `reacao_cambalear` e `reacao_levantar` em 16/11. Medi esses clipes no Play: a sola fica em −0,9 a −1,0 cm, então eles não causam a flutuação e ficaram como estão.

## O que mudou (cópias de antes em `tools/pedidos_2026-11-19/t21_lutas/antes/`)
- **`GTA4/Luta/PonteLuta.cs`**
  - Golpe de briga num morador com as reações aprovadas usa a `ReacaoNpc`, sem corpo físico. O nocaute vai para `ReacaoNpc.Derrubar`.
  - O jogador apanhando usa só `Golpes.Apanhar`. O corpo físico dele devolvia "congelado" no fim, e o jogador ficava travado sem conseguir bater.
  - O corpo físico continua para atropelamento, queda alta, explosão e para o nocaute do jogador.
- **`GTA4/Corpo/GatilhosCorpo.cs`:** o evento "LevouGolpe" não liga o corpo físico de morador nem do jogador.
- **`RevideNpc.cs`**
  - Espera enquanto o corpo físico cuida do morador.
  - Os golpes e a guarda do NPC pisam no chão: depois da pose, o corpo sobe ou desce o que falta para a sola encostar.
  - A sola é medida 1 vez por briga na malha visível, porque a guarda fica na ponta do pé.
- **`Avatar/PesNoChaoNpc.cs`**
  - O raio do pé não vê mais a camada 13 (esqueleto físico de outra pessoa).
  - Ganhou o `FolgaSola()`, usado pelo revide.
- **`Mundo/VidaNpc.cs`:** com `RevidarSempre` ligado, quem apanha do jogador revida, qualquer que seja a ficha. Ver de longe continua pela ficha.
- **`GTA4/Luta/IALutaNpc.cs`:** as fichas "foge" e "chama" brigam como "Normal". Só fogem com a vida abaixo de 30%.
- **`ReacaoNpc.cs`:** chutado no chão, o morador continua deitado mais um pouco.
- **`Golpes.cs`**
  - Com um morador deitado à frente, sai o chute no chão `pose_kb_chute_chao`, se o clipe existir.
  - O jogador vira para a costela do deitado.
  - O passo até o tronco ignora a cápsula de pé do caído.
- **`Mundo/CorpoLuta.cs`:** mira e contato no corpo deitado, pela lateral do tronco virada para quem chuta.
- **`GTA4/Luta/TabelaAcoesLuta.cs`:** o resultado "ChuteNoChao" (dano 20, derruba) usa o clipe próprio, e não mais o teep.

## Prova no Play (fotos em `production/qa/evidence/pedidos_2026-11-19/t21_lutas/`)
Rodadas no chão de terra da Vila (campo da amarelinha): `depois_terra2`, `final_terra3` e `final2`. Também no NPC do vídeo, a Ketlen (ficha "foge"): `depois_ketlen2`.

| | Antes | Depois |
|---|---|---|
| 1º e 2º golpe | corpo físico cambaleia e cai | **cambaleia** (`reacao_cambalear` aprovada) |
| Queda | no **1º jab**, 0,78 s até o chão | no **3º golpe** (ou nocaute), **0,58–0,67 s** até o chão (`reacao_cair` aprovada) |
| Revide | guarda por cima do corpo caído | levanta (`reacao_levantar`), parte para cima, **jab/direto/gancho**, bloqueia e acerta o jogador (jogador cambaleia) |
| Sola em pé (malha × chão) | +7,9 / −14 / −15,3 cm | média **−0,6 cm** (−2,5 a +0,8) |
| Sola nos golpes/guarda do NPC | — | média **+0,1 cm** (−2,5 a +0,8); antes da correção era −3,9 a −4,5 cm |
| Sola depois de levantar | flutuando | média **+0,3 cm** (−1,7 a +0,8); Ketlen −0,9 a −1,0 cm |
| Jogador depois da briga | ficava "congelado" sem bater | livre (conferido no fim) |

- **Fotos de cada fase:**
  - `depois_terra2_00` a `_10`: cambaleia, NPC bate, jogador apanha, queda, no chão, levantando, levantou.
  - `final_terra3_*`, `final_08_*` e `final2_*` (folha: `folha_final2.jpg`).
  - Antes: `antes_*`.
- **Medidas:** `tools/pedidos_2026-11-19/t21_lutas/medidas/*_log.txt`, uma linha a cada 0,05 s, com estados, quadril, pé e sola × chão.

## Chute no chão: animação AGUARDANDO APROVAÇÃO (não está no Unity)
- **Animação feita no Blender:** `kb_chute_chao`, chute de bico com a perna de trás.
  - O pé chega a ~0,15–0,19 m do chão, 0,6 m à frente, e a ação volta à guarda aprovada (0,0 mm em q0 e q23).
  - Biomecânica (`biomecanica.py`): 0 juntas fora; tornozelo +26°.
  - Colisão corpo × corpo: 0. Tremor: 0. Malha × chão ≥ −0,8 mm, igual à guarda aprovada.
  - Gerador: `tools/animacao/kb/golpe_chao.py` (GOLPE="chute_chao", JOELHO_FORA=0.05). Ele reproduz o teep aprovado a 0,0 mm.
  - Export pronto: `tools/pedidos_2026-11-19/t21_lutas/aguardando_aprovacao/pose_kb_chute_chao.json`.
- **Por ordem do coordenador, o Blender foi fechado.** A cópia `.blend` de aprovação foi apagada.
  - Para o Eduardo aprovar: rodar o `golpe_chao.py` numa cópia de `golpes_genies_TODAS_GTA4_APROVADO_2026-10-18.blend` e mostrar com `kb/mostrar.py`.
  - Depois do aprovado: copiar o JSON para `Assets/PipaVerse/Resources/`. O código do Unity já está pronto e o usa sozinho.
- **Mecânica provada no Play só com o clipe na memória** (`t21_injetar_chao.cs`, nada gravado em Assets, tirado no fim).
  - O chute sai quando há um morador deitado à frente, e o contato é confirmado na costela.
  - Dano: 74→58, 49→33 e 28→12; o NPC fica no chão.
  - Foto: `final_08_chute_no_chao_pose_kb_chute_chao.png`. A foto do quadro do impacto ficou coberta pelo cartão de diálogo; a prova do impacto é a medida.
- **Sem o clipe no Resources**, chutar o deitado continua passando no vazio.

## Observações
- **Erro meu.** Uma vez gravei o `PonteLuta.cs` com o editor ainda em Play, logo depois de uma rodada. Ele não recompilou: `compilando=False`. Saí do Play e compilei: 0 erros.
- **Decisão:** todo morador que apanha do jogador briga de volta. Para voltar ao comportamento antigo, pela ficha: `VidaNpc.RevidarSempre = false`.
- **Save do Eduardo:** md5 5e2f9d401ff689a8586e90df1911060b, conferido com `cmp` e md5 depois do Play. Trava do Unity solta.
- **Ferramentas de prova:**
  - `tools/pedidos_2026-11-19/t21_lutas/rodada.sh`
  - `tools/ue/rs/t21_luta_diag.cs`, `t21_listar.cs`, `t21_injetar_chao.cs`, `t21_estado_jog.cs` e `t21_compilar.cs`
- Sem commit e sem build.
