# P09: 2ª rodada no Unity, à prova de queda (ordem 24/11 17:20)

**Script:** `bash tools/pedidos_2026-11-23/p09_animais_flutuando/rodada2.sh` (ou `rodada2.sh S3` para um passo só).
- **Retomada:** cada medida, foto e setor grava `estado/<item>.ok` DEPOIS de o resultado estar no disco. Rodar de novo pula o que já está pronto.
- **Ao começar:** devolve o save do Eduardo se o md5 não for `5e2f…` (cópia `save/jogador_105859.json`), faz `git checkout` do `QualitySettings.asset` e para se não houver `tools/.trava_unity` ou se existir `tools/.PARAR_MEMORIA`.
- **Guarda:** um vigia mede a memória LIVRE do PC a cada 5 s durante o Play. Abaixo de 6,5 GB, `parar_play.cs` + `estado/ABORTOU`, e o setor fica incompleto. Não usa mais o tamanho do Unity.
- **Editor reiniciado entre setores** (fora do Play). Cada setor dura ≤ 10 min de Play.
- **Commit por caminho ao fim de cada setor** (só `medidas/`, `estado/` e a pasta de fotos do P09), sem push.
- **Modo leve** (`tools/ue/rs/p09_play_leve.cs`, cópia do `t26_play_leve.cs` com a lista por argumento):
  - streaming no nível 0 sempre;
  - `TrafegoCidade` desligado sempre: carro não é medido aqui;
  - `MultidaoCidade` e `MultidaoGenies` desligados SÓ no setor só de bichos (S1). Nos setores de pessoas, a multidão e os moradores são o próprio objeto da medida.
- O Play nasce na Vila (~10 GB). O script teleporta para o setor e espera 30 s a Vila descarregar antes de medir.

| Passo | O quê | Leve | Min |
|---|---|---|---|
| S0 (fora do Play) | `p09_nav_vila "rodada Vila LajeNova Arena"`: NavMesh leve da Vila com `Pedras_lago` NÃO andáveis (5 s em vez de 25 min) + o "antes" de Laje Nova e Arena; `aplicar_volta2.py` (ApoioNoChao: a barriga não entra em pedra); compilar (0 `error CS`); commit | — | ~6 |
| S1 margem do lago + mata | 3 censos na margem (2 lugares + o das pedras), foto da capivara junto das pedras, mata às 10h e às 21h | multidão e trânsito fora | ~10 |
| S3 Vila | 2 censos (pessoas: clipe, agenda, assento, LOD, `res`; DENTRO DE OBJETO), `seguir` do cão na `Escada_1462` correndo e andando, fotos de pessoas, cão e galinha | só trânsito fora | ~10 |
| S4 Laje Nova | censo (pessoas, vendedor do balcão, gatos, galinhas), fotos | só trânsito fora | ~8 |
| S5 Arena | censo (pessoas, cão do dono), fotos | só trânsito fora | ~8 |
| S6 Praça do Vento | censo, foto | só trânsito fora | ~8 |

**Total:** ~50 min, 5 setores de Play + 1 passo fora do Play, com o editor reiniciado entre eles.

**Critério para fechar:**
- todo bicho e pessoa com |contato malha × chão| ≤ 10 mm;
- nenhum ponto da malha DENTRO de objeto (≤ 1 mm);
- cão: o mínimo da folga em cada passada de 0,5 s ≤ 8 mm.

Defeito achado: sair do Play, corrigir em `novo/` com as travas, aplicar, compilar e repetir SÓ aquele setor (apagar o `estado/<setor>.ok`).
