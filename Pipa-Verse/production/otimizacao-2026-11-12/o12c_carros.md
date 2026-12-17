# O12C — Carros: modelos sob demanda, estacionados por raio, trânsito conferido (12/11/2026)

## O que mudou

**Carros estacionados (PovoarCidade).** Antes, a partida carregava os 13 modelos de `Resources/Povoamento/Carros` de uma vez
(`Resources.LoadAll`), instanciava cada um para medir e instanciava 66 carros inteiros. Agora:

1. `Resources/Povoamento/carros_medidas.json` (novo, gerado uma vez fora do Play por `tools/ue/rs/o12c_medidas.cs`, um modelo
   por vez) guarda as medidas de cada modelo: comprimento, largura, eixo e a caixa de cada peça (28–41 peças por modelo). Na
   conferência, a caixa refeita bate com o `Renderer.bounds` com erro de 1,2e-8 m.
2. O `PovoarCidade` sorteia e posiciona com essas medidas, na mesma ordem de antes. Cada `carro_<bairro>_<n>` vira só um
   **lugar** (componente `CarroEstacionado`), com a mesma posição e o mesmo giro, mas sem malha. A conferência deu o mesmo valor
   antes e depois: `66 carros S=55103,0567`.
3. O `EstacionadosPerto` (novo) põe o modelo no lugar só a até **150 m** do jogador (90 m no perfil mínimo) e tira acima de
   **180 m** (110 m no mínimo). O pool tem limite de **30** carros com modelo (12 no mínimo) e pode pôr até 2 por volta, a cada 0,25 s.
   - O modelo vem por `Resources.LoadAsync`, que não trava o quadro. A colisão é a mesma de antes (`TrafegoCidade.ColisaoUm`)
     e é feita só na 1ª vez de cada cópia; cópia devolvida vai para um pool desligado (até 2 por modelo).
   - Um modelo sem nenhum carro posto há 20 s sai do cache. Para devolver a memória:
     - na build: `StreamingSetores.PedirLimpeza()`, que usa a limpeza que já existe;
     - no editor, sem streaming: um `Resources.UnloadUnusedAssets` próprio, **no máximo 1 a cada 60 s e só se algo saiu**.
   - Só começa quando há jogador **e** o `TrafegoCidade.EstacionadosArrumados` (novo, `true` depois das etapas
     TirarEstacionados/SoOndeCabe/Colisão). Antes disso, no 2º Play, ele carregou 10 e depois 5 modelos de carros da Vila
     que o trânsito apagaria logo em seguida. No 3º Play, com a guarda: **0 cargas** até o jogador chegar perto.
   - O `NavMeshObstacle` de cada lugar sai da caixa do modelo. É o mesmo que o `ObstaculosNpc` punha pelos Renderers.
4. O `TrafegoCidade.SoOndeCabe` e o `GerenteCenarios` (cenários CarroQuebrado/PortaMalas) medem o carro por
   `CarroEstacionado.Limites`: a caixa do modelo para o lugar sem malha, e os Renderers para os outros carros, como antes.
5. A/B: `PovoarCidade.CarrosSobDemanda = false` volta ao caminho antigo, que continua inteiro no código (`tools/ue/rs/o12c_antes_flag.cs`,
   rodar no Play antes de entrar na cidade).

**Trânsito.** Nada mudou no trânsito (ver a conferência abaixo).

## Números (Play no editor, save de teste da cidade, parado na Vila (4, 0, 57))

| | ANTES (`CarrosSobDemanda=false`) | DEPOIS |
|---|---|---|
| prefabs de estacionado na memória | **13** (todos) | **0** |
| texturas + malhas de um modelo (picape89, medido com ele posto) | — | 9 texturas **90,7 MB** + 28 malhas 2,3 MB |
| memória alocada (Profiler) | 6.246 MB | 6.184 MB |
| Mesh + Texture2D carregados (soma `GetRuntimeMemorySizeLong`) | 7.616 MB | 7.636 MB |
| lugares de estacionado / com malha | 1 / 1 (com colisão, a 506 m) | 1 / 0 |
| conferência do Povoar | 66 carros S=55103,0567 | 66 carros S=55103,0567 |
| TrafegoCidade | 65 tirados de cima das faixas; 1 fica, 6 desligados; 1 vaga | igual |

**Por que a memória total do editor quase não mudou.** No Play do editor, os 6 `carro_*` de `ModelosCenario` estão na cena
aberta (núcleo), e são os mesmos modelos com as mesmas texturas. Por isso as texturas dos 13 modelos já estão vivas pela cena,
e soltar o prefab não solta a textura. A soma Mesh+Texture2D variou ±30 MB nas duas medições, que é ruído das outras sessões.

**Na build a economia é real.** Lá esses `carro_*` vão com as cenas de setor (só perto), e o que segurava os ~700 MB era o
`LoadAll`. O agente TT mediu 706 MB, e um modelo medido aqui pesa ~93 MB, o que dá 13 × ~55–93 MB.

## Achado importante (comportamento que já existia, não mudei)

Dos 66 estacionados que o PovoarCidade cria, o `TrafegoCidade.TirarEstacionadosDasFaixas` **apaga 65**: o centro do carro
está a menos de 2,6 m do eixo de uma faixa. Sobra **1** (`carro_Centro_1`, uma picape89 em (272, 0, 486)). Ou seja, o jogo
carregava os 13 modelos (~0,7 GB na build) para mostrar 1 carro. A memória de 12/10 já dizia "0 ficam".

Se o Eduardo quiser mais carros estacionados na rua, isso é uma decisão dele: muda a cidade e o trânsito. O sistema novo já
aguenta isso sem custo de memória, porque só os carros perto carregam.

## Prova no Play (andar até o Centro)

- Vila: `carro_Centro_1` a 506 m, só o lugar (malha=False, col=False); 0 prefabs na memória.
- Centro (371, 330): a 185 m, ainda sem modelo, porque o raio é 150 m.
- Perto do carro (275, 470), a 16 m: em ≤ 15 s o modelo picape89 aparece no lugar, com 27 colisores. Fica 1 prefab na memória
  (picape89), com 1 carga.
- De volta à Vila: depois de ~90 s, 0 prefabs na memória, 11 solturas e 4 limpezas (`UnloadUnusedAssets`, 1 por minuto no máximo).
- 3º Play (versão final): conferência igual (S=55103,0567); 65 tirados; 1 fica e 6 desligados; 1 vaga. Na Vila: 0 cargas
  e 0 prefabs. Perto do carro: picape89 posta, com 27 colisores.
- Trânsito normal nos três Plays: 200 carros, motoristas com avatar perto, 0 erro de compilação/exceção nova no log.
- Save do Eduardo devolvido (md5 5e2f9d40… conferido com `cmp`), `com_gravar.cs` rodado, trava solta.

## Trânsito: quantidade por perfil e carros longe (conferido no código e no Play)

- Quantidade (`TrafegoCidade.Povoar`):

  | perfil | carros | perto |
  |---|---|---|
  | PC forte | **200** | 60 |
  | `MaquinaFraca` | **90** | 30 |
  | perfil mínimo (`OrcamentoVideo.Minimo`) | **30** | 12 |
  | Web | 60 | 25 |
  | build `PV_OTIMIZADO` em PC fraco | 60 | 25 |

  No Play do editor (PC forte): `Quantidade=200 alvoPerto=60`.
- Carros longe no Play, na Vila:
  - 190–200 ligados, 9–11 acordados (< 130 m) e 181–189 **dormindo**: calculam 1 vez a cada 6 quadros, com o tempo somado.
  - As rodas giram só a < 120 m (`VeiculoRodas` pula o giro; 182–191 carros longe sem giro).
  - Motoristas com avatar: 0–2 (pool de 24); avatar a mais de 150 m: **0**. Recebe a ≤ 110 m e devolve a > 140 m.
  - Atropelamento, motorista e reciclagem não foram tocados.
- O que **não** foi feito no trânsito: os 200 GameObjects continuam existindo, e os 15 prefabs de `Trafego/Veiculos` ficam
  carregados enquanto houver carro do modelo, ou seja, sempre. Transformar o trânsito em pool por raio é o passo 8 da auditoria
  (risco médio, mexe no comportamento aprovado). Fica para uma tarefa própria, com A/B do fluxo (`MedidorFluxoTransito`).

## Arquivos

Novos:
- `Assets/PipaVerse/Scripts/Mundo/CarroEstacionado.cs` (MonoBehaviour do lugar + `MedidasCarros`, classe estática)
- `Assets/PipaVerse/Scripts/Mundo/EstacionadosPerto.cs` (MonoBehaviour do pool)
- `Assets/PipaVerse/Resources/Povoamento/carros_medidas.json`

Alterados (cópias de antes em `tools/agentes_2026-11-12/o12c_antes/`):
- `Assets/PipaVerse/Scripts/Mundo/PovoarCidade.cs`: medidas, lugar sem malha, `CarrosSobDemanda`.
- `Assets/PipaVerse/Scripts/Trafego/TrafegoCidade.cs`: `SoOndeCabe` usa `Limites`; `ColisaoUm` passa a `internal`;
  `EstacionadosArrumados` (bool estático). Fim de linha CRLF mantido.
- `Assets/PipaVerse/Scripts/GTA4/Populacao/GerenteCenarios.cs`: as 2 medições de carro usam `Limites`.

Scripts de teste (`tools/ue/rs/`): `o12c_medidas.cs`, `o12c_medir.cs`, `o12c_custo_visual.cs`, `o12c_antes_flag.cs`,
`o12c_ir_centro.cs`, `o12c_ir_carro.cs`, `o12c_ir_vila.cs`, `o12c_tipo.cs`, `o12c_refresh.cs`.

## Falta / observações

- **Medir na build** (não fiz build, regra): a RAM do PC fraco/mínimo com e sem `CarrosSobDemanda`. No editor a cena segura
  as mesmas texturas.
- Se um dia um modelo novo entrar em `Resources/Povoamento/Carros`, é preciso rodar `tools/ue/rs/o12c_medidas.cs` de novo,
  fora do Play. Sem o json, o código volta sozinho ao caminho antigo.
- No 1º Play do teste o editor ficou ~45 min sem responder na carga da cidade (Addressables, 20 GB de RAM, antes de qualquer código
  desta tarefa rodar). O 2º Play carregou em ~7 min.

---

## 13/11/2026 — Estacionados vão para a vaga em vez de sumir (APLICADO e compilado; falta a prova no Play)

Decisão do coordenador: consertar os 65 de 66 que o `TirarEstacionadosDasFaixas` apagava.

**Por que sumiam.** O `PovoarCidade` encosta o carro na guia, mas a guia da maioria das ruas fica a ~1,5 m do eixo da faixa.
O centro do carro cai a menos de 2,6 m do eixo, então o carro está *dentro* da faixa de rolamento e era apagado.

**O que a correção faz** (código em `tools/agentes_2026-11-12/o12c_novo/`; cópia datada do Assets de antes em
`tools/agentes_2026-11-12/o12c_antes_2026-11-13/`):
- `TrafegoCidade.TirarEstacionadosDasFaixas` e `SoOndeCabe`: o lugar de estacionado (`CarroEstacionado`) não é mais apagado nem
  desligado. Ele é marcado com `precisaVaga`, e o `NavMeshObstacle` dele fica desligado (não recorta a rua). Os outros carros
  (`ModelosCenario`) seguem como antes. `FOLGA_ESTACIONADO` (1,7 m) virou público para valer o mesmo critério.
- `VagasEstacionados.cs` (novo, classe estática) procura a vaga mais perto **fora das faixas**:
  - lugares tentados: dos dois lados da faixa mais perto, até ±15 m ao longo dela (de 3 em 3 m) e de 2,6 a 7 m do eixo (de 0,25
    em 0,25 m), do mais perto para o mais longe, o que dá preferência à rua sobre a calçada/garagem;
  - tamanho de cada modelo vindo do `carros_medidas.json`;
  - condições para aceitar a vaga:
    1. os 15 pontos do contorno ficam a ≥ 1,7 m de toda faixa/conversão (grade de 16 m dos segmentos);
    2. a vaga não cruza outro carro parado (teste de caixas 2D, folga de 0,8 m na frente/atrás e 0,4 m do lado);
    3. o chão sob as 4 rodas e o centro é firme e plano: desnível ≤ 12 cm, sem carro com física, perto da altura da rua;
    4. **objetos sólidos:** `Physics.CheckBox` da caixa do carro (+15 cm de folga) contra o cenário dá vazio (parede, poste, casa,
       árvore, carro com colisão).
  - Sem vaga: o lugar é apagado, como antes, e o motivo vai para o log.
- `EstacionadosPerto`: a vaga é escolhida **perto do jogador**, um carro por volta (0,25 s), só quando o cenário daquele trecho já
  está carregado:
  - com streaming: até `RaioEntra − 30 m` e sem carga de setor em andamento, porque na build as casas e postes chegam com as cenas
    de setor;
  - sem streaming: até 150 m.
  - Ao achar a vaga, o lugar vai para ela, o `NavMeshObstacle` religa e os 2 cenários de veículo daquele carro (CarroQuebrado e
    PortaMalas) vão junto.
  - O modelo só aparece depois da vaga escolhida.
  - Contadores para o teste: `EstacionadosPerto.VagasAchadas` e `SemVaga`.
  - Log de cada carro: `[Estacionados] carro_X (modelo) foi para a vaga: (antes) → (depois) (d m)`.
- Compilação fora do Assets (`scratchpad/compilar_o12c.py`, o mesmo compilador do `compilar.py` com os arquivos novos no lugar):
  **errors 0**.

**Para aplicar (com a trava, fora do Play):** `bash tools/agentes_2026-11-12/o12c_novo/aplicar_vagas.sh`. Ele confere que o Assets
ainda é a cópia de antes, copia os 4 arquivos, compila e dá Refresh. Para desfazer: `desfazer_vagas.sh`.

**Prova planejada (Play por setores, save do Eduardo copiado → save de teste, `sem_gravar`, depois devolvido e `cmp` 5e2f9d40…):**
1. Log da carga: `[Trafego] N … vão para uma vaga` no lugar de "65 tirados".
2. Visitar um bairro por vez com `o12c_ir_*.cs` (Vila, Laje Nova, Arena, Centro, Parque, Praça). Em cada um, rodar `o12c_medir.cs`
   (lugares, vagasAchadas, semVaga, precisaVaga por carro) e ler os `[Estacionados]` do log.
3. Fotos de alguns na rua: `o12c_foto.cs` com `carro <nome>` + `foto <nome>` + `fim` → `production/qa/evidence/o12c_*.png`.
   Conferir em zoom que nada entra em parede, poste ou casa e que a faixa fica livre.
4. Trânsito normal perto deles: nenhum carro do trânsito parado por causa de um estacionado (`MotivoParada`).

**Aplicado em 13/11 ~12:50** (trava passada pelo coordenador; editor fora do Play): `aplicar_vagas.sh` conferiu que o Assets era a
cópia de antes, copiou `TrafegoCidade.cs`, `EstacionadosPerto.cs`, `CarroEstacionado.cs` e `VagasEstacionados.cs` (novo), e
compilou com `compilar.py` = errors 0. Depois do Refresh, o editor compilou com 0 `error CS` no Editor.log, e `VagasEstacionados`
está carregado (`o12c_tipo2.cs`). `ReeloCity.unity` não foi gravada (md5 continua 6edea68e…). Trava solta.
**Play NÃO feito:** os setores estão desatualizados desde que a f7 gravou a ReeloCity.unity, e o Play carregaria a cidade
inteira. A prova acima espera os setores serem gerados de novo.

### Prova no Play por setores — 13/11 14:22–14:49 — **REPROVADA por mim (vaga errada), não mostrar como pronto**

Condições do teste: o log confirmou `[Cidade] Play pelo núcleo gerado (cidade em pedaços) — derivados em dia (13/11 13:45, 1085 cenas)`.
Foi usado o save de teste, com `sem_gravar`. No fim, o save do Eduardo foi devolvido (`cmp` ok, md5 5e2f9d40…) e o `com_gravar`
religado. A `ReeloCity.unity` não foi gravada (md5 c6f95043…), e a trava foi solta às 14:49.

**Contagem.** A carga deu `[Trafego] 58 carros estacionados em cima das faixas vão para uma vaga fora delas…` e
`estacionados: 8 ficam, 0 desligados`. Antes, eram 65 apagados e 1 que ficava. Bairro por bairro (`tools/ue/rs/o12c_ir_proximo.cs`
visita cada um que ainda procura vaga):

| bairro | lugares | fora da faixa | ainda procurando (desligados pelo ReguladorTransito) |
|---|---|---|---|
| Vila | 10 | 5 | 5 |
| Laje Nova | 0 | — | — |
| Arena | 14 | 11 | 3 |
| Centro | 18 | 18 | 0 |
| Parque | 12 | 10 | 2 |
| Praça | 12 | 12 | 0 |
| **total** | **66** | **56** (48 mudados + 8 que já estavam fora) | **10** |

Nenhum carro ficou sem vaga (`SemVaga 0`, 0 apagados). O deslocamento foi de 2,0 a 12,6 m (mediana 2,6 m). Nenhuma exceção no log.
Trânsito normal em todos os bairros: 200 carros, 195–200 ligados.

**Fotos** (`production/qa/evidence/o12c_carro_Centro_{3,4,10,12}.png`, visual em zoom): **o lugar escolhido está errado.**
- **Centro_12 (ônibus):** ficou em cima da ilha de calçada da **esquina**, junto da faixa de pedestres, com um morador encostado.
- **Centro_4 (picape) e Centro_3 (kia):** em cima da calçada da **esquina**, ao lado das faixas de pedestres.
- **Centro_10 (hatch):** na boca do **cruzamento**.

Quase todos os 48 subiram para y ≈ 0,2, ou seja, ficaram **em cima da calçada**.

**Causa.** As ruas daqui não têm faixa de estacionamento: a guia fica a ~1,5 m do eixo da faixa, então nenhum ponto do asfalto fica
a 1,7 m do eixo com o carro inteiro. O único lugar que passa no teste é a calçada, e a primeira calçada que cabe um carro inteiro
costuma ser a esquina, que é mais larga.

**O que precisa ser decidido antes de corrigir (Eduardo/coordenador):**
1. **Calçada no meio da quadra** (comum em bairro brasileiro): só calçada, a ≥ 10 m de qualquer cruzamento ou conversão e de faixa
   de pedestres, deixando passagem de pedestre (≥ 1,2 m entre o carro e a parede).
2. **No asfalto, encostado na guia, como antes**, e o trânsito contorna. Esse é o caso que o Eduardo tirou em 12/10 ("alguns carros
   não conseguem desviar").
3. **Só nas vias largas** (avenida/coletora) com espaço sobrando. Seriam poucos carros.

O código atual fica no Assets (aplicado e compilado), mas **com este resultado não deve ir para a build**. Se a decisão demorar,
há duas saídas:
- desfazer: `desfazer_vagas.sh` volta a apagar os 65, como antes;
- aplicar a regra 1 (meio da quadra), que é uma mudança pequena no `VagasEstacionados.Achar`: distância mínima de conversões e
  nós, e chão de calçada.

### 13/11 ~15:10 — Opção 1 (calçada no meio da quadra) — PREPARADA fora do Assets, compilada (errors 0), falta aplicar e provar

Decisão do coordenador: carro na calçada no meio da quadra; ônibus só em via larga, senão é apagado.
`VagasEstacionados.Achar` foi reescrito em `tools/agentes_2026-11-12/o12c_novo/VagasEstacionados.cs`. Cópia datada do Assets de antes
em `o12c_antes_2026-11-13b/`. Regras, todas medidas em cada candidato:
1. contorno a ≥ 1,7 m do eixo de toda faixa e conversão;
2. contorno a **≥ 10 m de toda conversão** (cruzamento/esquina) **e das pontas das faixas** (linha de retenção/faixa de pedestres);
3. não cruza outro carro parado;
4. **as 4 rodas e o centro na calçada**: chão firme, normal ≥ 0,94, desnível ≤ 12 cm, entre +6 e +45 cm acima do asfalto (subiu a
   guia; a origem do modelo vai na altura medida, sem afundar nem flutuar). Ônibus: só no asfalto (±6 cm) e só se a faixa é
   avenida/coletora;
5. nada sólido na caixa (+15 cm) e **nenhum morador** (camada Moradores);
6. não tapa **porta/vitrine** (`LugaresCidade`, a < 2 m da caixa), **portão/garagem** (colisor com porta/portão/garag/door/gate a
   1,5 m) nem **ponto de ônibus** (`Quebravel` PontoOnibus ou cenário "PontoOnibus" a < 8 m);
7. **passagem livre de 1,2 m** do lado de dentro: nada sólido até 2 m de altura e chão de calçada nos 3 pontos;
8. **nunca ilha/canteiro**: 1,5 m depois da passagem o chão não pode voltar ao nível do asfalto.

A busca vai dos dois lados da faixa mais perto, até **±30 m ao longo dela** (de 3 em 3 m, que pega a quadra seguinte), afastando
de 2,6 a 8 m do eixo, do mais perto ao mais longe da guia. Sem vaga, o carro é apagado como antes, e o log traz quantos candidatos
caíram em cada regra (faixa, esquina, carro, chão, sólido, gente, porta, ponto, passagem, ilha).
Aplicar: `tools/agentes_2026-11-12/o12c_novo/aplicar_vagas_v2.sh` (com a trava, fora do Play; troca só o `VagasEstacionados.cs`).

### 13/11 15:34–16:06 — Prova no Play por setores da opção 1 (v2 e v3)

Condições: o log confirmou "Play pelo núcleo gerado" nas 2 cargas. Foi usado o save de teste, com `sem_gravar`. No fim, o save do
Eduardo foi devolvido (`cmp` ok, md5 5e2f9d40…) e o `com_gravar` religado. A `ReeloCity.unity` não foi gravada (c6f95043…).
Trava solta às 16:06.

**v2** (o `aplicar_vagas_v2.sh` que o coordenador rodou às 14:57). Fotos `production/qa/evidence/o12c_v2_carro_*.png`. Nenhum carro
ficou mais em esquina, mas apareceram 2 defeitos:
- **Vila_7** foi colado nas portas de garagem, longe da guia, e **Centro_4** foi para o meio de uma praça.
- Os **8 que "ficavam"** nunca passavam pelas regras: Centro_1 estava a 2,1 m de uma esquina, e 7 da Praça estavam no asfalto.

**v3** (corrigido na hora e aplicado por mim):
- **O carro estaciona ENCOSTADO na guia:** o lado da rua fica a no máximo 0,6 m dela. A guia é medida em cada ponto da rua. A
  calçada de dentro fica livre para o pedestre e para as portas.
- **Todo estacionado do PovoarCidade passa pelas regras**, inclusive os que já estavam fora da faixa (`TrafegoCidade.SoOndeCabe`).
- Cópia do Assets de antes da v3: `tools/agentes_2026-11-12/o12c_antes_2026-11-13c/`.
- Compilação: errors 0 fora do editor e 0 `error CS` no editor.
- **A trava tinha sumido** (a pasta `.trava_unity` não existia) quando gravei os 2 .cs às ~15:50. Só percebi depois da compilação;
  peguei a trava às 15:51:50 e segui. Ninguém estava no Play.

**Contagem v3 por bairro.** A coluna "esperando" são vagas desligadas pelo ReguladorTransito naquele momento; ganham vaga quando
forem ligadas perto do jogador.

| bairro | criados | com vaga na calçada | esperando | apagados (motivo) |
|---|---|---|---|---|
| Vila | 10 | 8 | 1 | 1: Vila_0, sem vaga (21 longe da guia, 57 chão, 2 sólido, 2 passagem) |
| Laje Nova | 0 | — | — | — |
| Arena | 14 | 11 | 2 | 1: Arena_9, ônibus em rua sem calçada larga (458 faixa, 449 chão, 17 esquina) |
| Centro | 18 | 13 | 1 | 4: Centro_12, ônibus fora de via larga; Centro_1, Centro_8 e Centro_17, sem vaga (esquina 27–46, longe da guia 25–31, sólido 0–8) |
| Parque | 12 | 10 | 2 | 0 |
| Praça | 12 | 10 | 0 | 2: Praca_1 e Praca_9, sem faixa a 20 m (estavam longe de qualquer rua) |
| **total** | **66** | **52** | **6** | **8** |

**Conferência medida** (`tools/ue/rs/o12c_conferir_vagas.cs`), nos 52 com vaga:
- todos com a borda a **≥ 10,2 m** da conversão ou ponta de faixa mais perto;
- todos com y = 0,15–0,16 m, ou seja, em cima da calçada, com as 4 rodas no plano medido.

Nenhuma exceção no log. Trânsito normal: 200 carros, 190–200 ligados.

**Fotos v3** (`production/qa/evidence/`), conferidas em zoom:
- `o12c_v3_carro_Vila_5.png`: picape encostada na guia, meio da quadra, rodas na calçada; passagem livre até as casas.
- `o12c_v3_carro_Vila_7.png`: fusca encostado na guia, meio da quadra, passagem livre. **Ressalva:** fica na frente de um portão de
  garagem, porque as garagens da Vila fazem parte da malha da casa (`Vila_Casa1_Materiais`, sem nome de porta/portão) e o teste de
  nome não as enxerga.
- `o12c_v3_carro_Centro_3.png`: na guia, entre duas árvores, nada encostado; calçada larga livre.
- `o12c_v3_carro_Centro_10.png`: na guia, meio da quadra, poste ao lado sem tocar.
- `o12c_v3_carro_Arena_4.png`: na guia. **Ressalva:** fica a ~4 m da curva de uma esquina de uma rua lateral que não está na rede
  do trânsito, e por isso não conta como cruzamento. A cruzamentos da rede ele está a 35,8 m.
- `Centro_4` não foi fotografado na v3: ele está entre os "esperando" (desligado pelo ReguladorTransito).

**Pendências**, que precisam de dado novo, não de ajuste:
1. **Garagens da Vila:** fazem parte da malha da casa. Para respeitar "não tapar garagem" é preciso marcar os portões, por exemplo
   como `LugaresCidade` Porta a partir do gerador de casas, ou com um ponto por portão.
2. **Ruas fora da rede do trânsito** não contam como esquina. Pode-se medir a esquina também pelo contorno da calçada (curva da
   guia) em vez de só pela rede.

### 13/11 ~16:40 — Portões/portas das casas e esquina pela guia — PREPARADO fora do Assets, compilado (errors 0), falta aplicar e provar

**1. Portões de garagem e portas das casas, por dados em Resources (a cena não é gravada).**
- `tools/agentes_2026-11-12/o12c_garagens/gerar_passagens.py` lê os `.glb` dos modelos, só leitura, com o mesmo importador
  (glTFast: x → −x; conferido pela Vila_Casa3, que tem frente −x e portão no x = +2 do .glb). Ele acha cada peça de passagem:
  quad vertical fino, pé a < 0,7 m do chão, 1,8–3,0 m de altura, 0,6–6 m de largura e ≤ 12 vértices (parede com vãos fica de fora).
- Peças achadas por modelo:

  | modelo | peças |
  |---|---|
  | Vila_Casa1 | portão de enrolar de 3,09 m + porta de 1,1 m |
  | Vila_Casa2 | portão de 2,9 m + 2 laterais de 5,3 m |
  | Vila_Casa3 | portão de 4,0 m + porta de 1,3 m |
  | Praca_Casa1 | 8 portas de vidro |
  | CasaFavela_A–D e Praca_Casa2 | nenhuma |
- Cada peça é posta em cada casa pelas poses do `tools/agentes_2026-11-12/o12i/levantamento.json` (1.402 casas: pos, rotY, escala).
  A posição foi conferida pela direção da frente de cada casa.
- Saída: `o12c_novo/passagens_portas.json`, 3.921 passagens (1.981 portões ou portas largas). Vai para
  `Resources/Povoamento/passagens_portas.json`.
- `VagasEstacionados`: na frente de cada porta/portão há um **corredor de 6 m** (largura da porta + 30 cm de cada lado, da fachada
  para a rua) que a caixa do carro não pode ocupar (`TapaPassagem`, com grade de 16 m).
- Teste fora do Unity com as posições da prova v3: o fusca Vila_7 cai no corredor do portão da `CasaNova_T07_0113_Vila_Casa2_c4`, e a
  picape Vila_5 no de 3 portas da quadra 0404/0405, ou seja, os dois deixam de parar ali. Centro_3 e Centro_10 seguem livres.
- **Cuidado:** a Vila é quase toda de casas com portão, então vai perder vagas. Se uma casa for movida na cena, é preciso rodar o
  `gerar_passagens.py` de novo, depois de um novo levantamento do o12i.

**2. Esquina medida também pela guia.**
- Antes de testar as vagas de um lado da rua, a guia é medida de metro em metro ao longo da rua (até ±(30 m + carro + 10 m)).
- O carro só para onde a guia está **contínua e reta** (desvio ≤ 0,5 m) por 10 m antes e depois da caixa. Onde a guia some
  (boca de rua, mesmo fora da rede do trânsito) ou dobra (esquina arredondada), conta como esquina. Motivo no log: `esquina pela guia`.

**Arquivos:**
- Cópia do Assets de antes: `tools/agentes_2026-11-12/o12c_antes_2026-11-13d/VagasEstacionados.cs`.
- Aplicar com a trava, fora do Play: `tools/agentes_2026-11-12/o12c_novo/aplicar_vagas_v4.sh`. Copia o .cs e o .json, compila e dá
  Refresh. Não toca na cena.

### 15/11 18:29–18:48 — Prova no Play por setores do v4 (portões/portas das casas + esquina pela guia)

Condições: o log confirmou "Play pelo núcleo gerado (derivados de 13/11 16:52, 1085 cenas)" e `[Estacionados] 3921 portas/portões das
casas protegidos`. Foi usado o save de teste, com `sem_gravar`. No fim, o save do Eduardo foi devolvido (`cmp` ok, 5e2f9d40…) e o
`com_gravar` religado. A cena não foi gravada (8f38cea1). Play fechado e trava solta às 18:48.

| bairro | criados | com vaga na calçada | esperando* | apagados |
|---|---|---|---|---|
| Vila | 10 | 3 | 1 | 6 |
| Laje Nova | 0 | — | — | — |
| Arena | 14 | 11 | 2 | 1 (Arena_9, ônibus) |
| Centro | 18 | 11 | 1 | 6 |
| Parque | 12 | 8 | 2 | 2 |
| Praça | 12 | 10 | 0 | 2 |
| **total** | **66** | **43** | **6** | **17** |

\* desligados pelo ReguladorTransito naquele momento (vaga vazia); ganham vaga quando forem ligados perto do jogador.

**Motivo de cada apagado** (do log; entre parênteses, quantos candidatos caíram em cada regra):
- **Vila_0, 5, 7, 2, 9, 3**: sem vaga. Os motivos principais foram:
  - esquina pela guia (5–39 candidatos);
  - portão/porta (Vila_5: 14, Vila_7: 6, Vila_3: 4);
  - chão (calçada estreita ou irregular);
  - ilha (Vila_2: 48).
  - A Vila quase não tem trecho de calçada contínuo e sem portão.
- **Arena_9**: ônibus fora de via larga.
- **Centro_12**: ônibus fora de via larga.
- **Centro_16, 14, 5, 17, 8**: sem vaga (esquina pela guia 21–29; esquina pela rede 0–24; chão e sólido).
- **Parque_5, Parque_3**: sem vaga (esquina pela guia 27–29).
- **Praca_1, Praca_9**: sem rua a 20 m.

**Conferência medida** (`o12c_conferir_vagas.cs`): nos 43 com vaga, a borda fica a ≥ 10,2 m de conversão ou ponta de faixa, e todos
estão a y = 0,15–0,16 m (na calçada). Nenhuma exceção no log. Trânsito normal.

**Fotos v4** (`production/qa/evidence/`), conferidas em zoom:
- `o12c_v4_carro_Vila_6.png`: na guia, meio da quadra, **entre** os portões (os portões de enrolar das casas ao lado ficam livres).
- `o12c_v4_carro_Vila_8.png`: na guia, entre dois portões gradeados, que ficam livres. Fica na frente da lotérica, que não é casa e
  não tem porta nos dados; a porta continua acessível a pé pela passagem de 1,2 m atrás do carro.
- `o12c_v4_carro_Arena_4.png`: na guia ao longo do muro, sem esquina perto (a curva da rua lateral da v3 agora é recusada).
- `o12c_v4_carro_Centro_3.png`: na guia, entre árvores.
- `o12c_v4_carro_Centro_15.png`: calçada larga junto da avenida, a 10,2 m do cruzamento (no limite da regra).
- Vila_4 e Arena_2 não foram fotografados: estavam desligados pelo ReguladorTransito.

**O que ficou** (decisão, não defeito de código):
1. **A Vila ficou com 3 carros.** As ruas lá são portão atrás de portão, com calçada estreita.
2. **Porta de loja/quiosque que não é casa nova** (a lotérica da Vila) não está nos dados. Só a passagem de 1,2 m garante acesso.
