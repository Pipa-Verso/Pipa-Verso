# Item 9 — Faixa de pedestre torta (lote 01/12/2026) — ANÁLISE (só leitura, nada corrigido)

## 1. O pedido
Eduardo: *"Olha pra essa faixa de pedestre, completamente torta, fora do lugar onde deveria estar, eu já tinha te mandado
arrumar isso, toda a vez a mesma merda, te mandei arrumar um monte de coisa, tu fala que arrumou ai eu vou ver e nada ta arrumado."*

A imagem dele (descrição do coordenador, eu não vi a imagem): cruzamento visto de cima, placa PARE na esquina, semáforo.
As listras da faixa estão em diagonal no meio do cruzamento, desalinhadas da rua e da calçada, e não ligam uma esquina à
outra. A linha amarela do meio e as bordas brancas seguem a rua normalmente.

## 2. Onde procurei
- Memórias: pipa-verse-malha-viaria, pipa-verse-ruas-laje-nova-r1, pipa-verse-ruas-texturas, feedback-ruas-sem-remendo,
  feedback-nada-na-rua, feedback-sem-regressao-e-sem-unity-sem-ordem. Também `.claude/cerebro/LEIS.md`.
- Histórico: `git log` (procurei faixa, zebra, pedestre, sinalização), `tools/pedidos_*` e `tools/agentes_*` (zebra, faixa de
  pedestre, torta), e as transcrições das sessões em `~/.claude/projects/.../*.jsonl` (mensagens dele com "faixa").
- Código: `PipaVerse-Unity63/Assets/PipaVerse/Scripts` e `Editor`. Nenhum script C# desenha faixa. A faixa é malha estática.
  O `NavMeshBairros.cs` só usa a rede do trânsito para as travessias.
- Cena do disco (`Cenas/ReeloCity.unity`, lida como texto pelo `cena_faixas.py`), os setores `Gerado/Cidade/Setores/*.unity`,
  as cópias por célula `Gerado/PisosCelula/` e as malhas `.asset` de faixa (lidas pelo `medir_faixas.py`).
- Geradores: `tools/malha/cidade_viaria.py` (cidade), `tools/agentes_20-10/R1/py/gerar_r1.py` e `preparar_unity.py`
  (Laje Nova), e `tools/pedidos_2026-11-26/t09_t10_rua/PROVA.txt` (T10, a última vez que alguém mexeu nessa malha).

## 3. De onde vem a faixa que aparece no jogo
- Gerador: `tools/malha/cidade_viaria.py`, linhas 546–587. Ele desenha uma faixa (FTP-1, 4 m, listras de 0,40 m a cada
  1,0 m) em cada perna de cada cruzamento.
- O resultado vai para `malha.json` (Sinalizacao_branca) e de lá para a malha do Unity.
- Na Laje Nova o recorte R1 (`preparar_unity.py:82`) troca o trecho do bairro pelas faixas do `gerar_r1.py`.
- O resultado final é **uma malha só**: `Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Sinalizacao_branca.asset`
  (guid `bd73edaf…`), objeto `ReeloCityBairros/MalhaViaria/Sinalizacao_branca`. A última alteração foi em 26/11 (T10,
  regravação de índices).
- No jogo (setores), o que é desenhado são as cópias por célula `Gerado/PisosCelula/bd73edaf…_R1_MalhaViaria_Sinalizacao_branca_*_38.asset`
  (285 arquivos de 26/11, todos usados pelos setores).

## 4. Medição — as faixas tortas estão na própria malha do jogo
O `medir_faixas.py` separa as listras da malha do jogo, junta em faixas e mede cada uma contra o eixo real da rua
(`tools/malha/unity/trafego_rede.json`). O resultado completo está em `medir_faixas.txt`.

- **533 faixas** na malha. **34 ficam tortas mais de 3°** em relação à rua, **12 mais de 10°** e **7 mais de 20°**.
- O `auditar_pernas.py` refaz a conta do gerador perna por perna (`auditar_pernas.txt`). Ele dá **as mesmas 34 faixas, nas
  mesmas coordenadas e com os mesmos ângulos**. Então o erro nasce no gerador, não no Unity.

As piores (x, z do mundo):

| ângulo com a rua | onde (centro da faixa) | rua | cruzamento | sinais a < 25 m | o que acontece |
|---|---|---|---|---|---|
| **38,8°** | (529,9 ; 60,1) | Arena_Anel (canto curvo) | J098 (531,0 ; 51,7), T | **PARE + semáforo** | rua faz curva de 46° entre o nó e a faixa |
| **22,8°** | (−103,3 ; 78,8) | Rua_local_10 (Vila) | J021 (−98,4 ; 65,9), cruz | **2 PARE + semáforo** | nó 3,4 m fora do eixo; só 6 listras, não chega à guia |
| 21,4° | (627,5 ; 132,6) | Praca_Anel (canto) | J104 | 2 PARE | canto do anel |
| 20,6° ×4 | (212,8 ; 393,7/420,0) e (529,2 ; 393,7/420,0) | Centro_Anel_O / _L | J058 / J059 (Bulevar) | semáforos | nó 3,0 m fora do eixo |
| 19,0° | (913,0 ; 132,8) | Praca_Anel | J103 | 2 PARE | canto |
| 15,5° ×3 | (−192,4 ; 70,0) (−162,8 ; 69,8) (−187,6 ; 79,3) | Av. Perimetral (curva) | J014 | PARE | curva da perimetral |
| 11,7° | (929,3 ; 128,3) | Ligação Praça do Vento 10 | J103 | | |
| 7–9° ×13 | cantos do anel do Centro (N, S, L, O) | Centro_Anel_* | J063–J080 | | |
| 3,8–6,3° ×6 | Praça do Vento | Praca_Anel / ligações | J099, J103, J104 | | |

A imagem dele (PARE + semáforo no mesmo cruzamento, faixa atravessada no meio) bate com **J098 (Arena, 38,8°)** ou
**J021 (Vila, 22,8°)**: são os dois únicos dos piores que têm PARE e semáforo a menos de 25 m (`sinais_perto.txt`).
A correção abaixo pega as 34.

## 5. Causa (arquivo:linha)
`tools/malha/cidade_viaria.py`:
- **:346–358 `pernas_no`**: a direção da perna `u` é a **corda** que vai do ponto do nó até um ponto 8 m adiante na rua.
  Isso não é a direção da rua no lugar onde a faixa é pintada.
- **:568–570**: o centro da faixa é posto numa **reta** saindo do nó por `u`, a `raio + 3 m`. Ele não segue o eixo da rua.
- **:585–587**: as listras são retângulos alinhados a esse `u`.

Isso entorta a faixa de dois jeitos (medido em `curva_j098.txt`):
- **A) Cruzamento numa curva** (canto do Arena_Anel, Praca_Anel, Perimetral). Em J098 a rua gira 46,5° entre o nó e a
  faixa. A corda de 8 m fica 7,7° fora no nó e **38,8°** fora no lugar da faixa. A faixa sai da rua em linha reta e fica
  atravessada no meio da curva.
- **B) Nó fora do eixo** (nós agrupados, `pernas_no(..., 3 + dist dos pontos agrupados)` na :367). Em J021 o nó está 3,37 m
  fora do eixo da Rua_local_10, então a corda fica 22,8° torta. O centro da faixa sai 1,6 m do eixo e ela atravessa só
  5,4 m dos 7 m (6 listras): **não liga uma calçada à outra**.

Nas rotatórias isso já tinha sido corrigido ("direção DA RUA, não radial", :374–376), mas nos cruzamentos comuns não.
A Laje Nova está certa porque o `gerar_r1.py:821–823` faz do jeito correto: põe a faixa **no eixo**, no ponto `sc` ao longo
da rua, com a tangente da rua ali, e só pinta se as **duas pontas chegam numa guia com calçada** (`_faixa_ok`, :801–816).

## 6. Por que ele "mandou arrumar e não ficou arrumado"
Mexeram em faixa de pedestre três vezes, e nenhuma delas mediu se a faixa estava alinhada com a rua:
- **07/10**: pôr faixa em toda perna.
- **19/10**: tirar as linhas que passavam por cima da faixa (ZONAS_FTP).
- **26/11 (T10)**: tirar as faixinhas depois da faixa.

O auditor do gerador (`cidade_viaria.py:862–883`) só conta faixa repetida ou perto demais de outra. Ele não confere ângulo
nem se a faixa vai de guia a guia. Por isso as 34 tortas existem desde 07/10 e passaram em todas as revisões.

Não achei no disco, nas memórias nem nas transcrições um pedido anterior escrito como "faixa torta". O que existe são esses
três pedidos sobre a sinalização das faixas. Se ele mandou por imagem em outro lote, ela não está nas pastas `tools/pedidos_*`.

Risco de regressão já presente:
- **(a)** O T10 foi feito regravando a malha direto. A mudança no gerador **não está commitada**: `git status` mostra
  `M tools/malha/cidade_viaria.py`. Regerar a partir do git traria as faixinhas de volta.
- **(b)** Há **572 cópias velhas por célula** da mesma malha que ninguém usa mais: `*_39` (23/11, 286 arquivos) e `*_40`
  (12/11, 286 arquivos) em `Gerado/PisosCelula`. Os setores usam só as `_38`. É estado velho guardado, que pode voltar numa
  regeração ou sincronização.

## 7. Sobras antigas de faixa ainda ligadas (substituído = apagar)
Faixas dos bairros de antes da malha viária de 07/10. Ainda estão **ativas** na cena e nos setores (`cena_faixas.json`,
`ilhas_velhas.txt`):

| objeto | malha (Recortes/) | o que sobrou | nos setores |
|---|---|---|---|
| ReeloCityBairros/Bairro_Arena/Mobiliario/Faixas_pedestre | Bairro_Arena_Mobiliario_Faixas_pedestre.asset | 30 cacos de listra a ~7 m do eixo (na guia) | 20 cópias PisosCelula |
| ReeloCityBairros/Bairro_Parque/Faixas_pedestres | Bairro_Parque_Faixas_pedestres.asset | 119 ilhas (112 quadrados 0,5 m + 7 barras 7,6 m) | 28 usadas + 28 órfãs |
| ReeloCityBairros/Bairro_Praca/Sinalizacao_horizontal | Bairro_Praca_Sinalizacao_horizontal.asset | 4 listras 3,0 × 0,4 a 5–6 m do eixo do Praca_Anel; não coincidem com nenhuma faixa atual | Medio_7_1, Perto_15_2 |
| ReeloCityBairros/Bairro_Centro/Faixas_pedestre.001 | Bairro_Centro_Faixas_pedestre_001.asset | malha vazia (0 vértices), objeto ainda na cena | Medio_3_3, Perto_7_7 |

Elas não são a faixa diagonal da imagem, mas são faixa antiga misturada com a nova. Pela lei, saem junto.

## 8. O que corrigir (exato, mexendo no que já existe)
1. **Commitar antes** o `cidade_viaria.py` atual (que tem o T10), para a base ficar fixa.
2. **`cidade_viaria.py`, faixa de pedestre e retenção dos cruzamentos comuns (:566–608).** Fazer como o `gerar_r1.py`:
   - O lugar da faixa passa a ser medido **ao longo do eixo da rua**: `s = t_proj + sgn·(raio + 1,0 + FTP_LARG/2)`.
     `t` e `sgn` já saem do `pernas_no`. O centro é `ln.interpolate(s)`, sempre no eixo.
   - A direção é a **tangente da rua em `s`** (±0,5 m), e não a corda do nó. `n` é a perpendicular.
   - As listras vão de guia a guia (`−w/2 + 0,3` … `w/2 − 0,3`).
   - As duas pontas têm que encostar numa guia com calçada (regra `_faixa_ok` do R1 / T25). Se o ponto cai em curva (a
     tangente gira > 2° ao longo dos 4 m da faixa) ou uma ponta não encosta, a faixa **desliza para longe do nó de 0,5 em
     0,5 m (até 20 m)** até achar trecho reto. Se não achar, a perna fica sem faixa e o gerador avisa no log.
   - A linha de retenção, a ZONA_FTP (corte das linhas longitudinais) e a posição do R-1/semáforo dessa perna saem do mesmo
     ponto e da mesma tangente.
   - `pe["u"]` da rede do trânsito (trafego_rede.json, semáforos, NavMesh) **não muda**: só a pintura. Assim fica só o que
     ele pediu.
3. **Auditor que barra** no fim do gerador, substituindo o atual de faixa. Para cada faixa: ângulo com o eixo ≤ 1°, centro
   a ≤ 0,2 m do eixo, as duas pontas a ≤ 0,35 m de uma guia com calçada, e nada dentro da área do cruzamento. Se qualquer uma
   falhar, `sys.exit(1)` e nada é exportado.
4. **Regerar só as camadas de sinalização** (branca e amarela, porque a ZONA_FTP muda o corte das linhas). Não regerar
   asfalto, calçada nem lote: o `malha.json` é de 19/10 e o resto da cidade mudou desde então.
   - Recortar a Laje Nova igual ao `preparar_unity.py:82` e juntar as faixas do `gerar_r1` (que já estão certas).
   - Gravar por cima do **mesmo** `R1_MalhaViaria_Sinalizacao_branca.asset` / `_amarela.asset`, com o mesmo guid e o mesmo
     `.meta`. Os nomes de material ficam iguais (a chuva molha pelo nome).
   - Prova a seco antes de gravar: diferença de polígonos entre a malha nova e a atual **fora** das 34 pernas = 0 m², e as
     faixinhas do T10 continuam ausentes (0 peças 0,40 × 0,50).
5. **Apagar o antigo**, sem desligar:
   - os 4 objetos Bairro_* do item 7, mais as malhas `Recortes/Bairro_*_Faixas*`, `Bairro_Praca_Sinalizacao_horizontal`
     e as cópias PisosCelula deles;
   - as 572 cópias órfãs `*_R1_MalhaViaria_Sinalizacao_branca_*_39/_40` (e as `_amarela` equivalentes, se houver);
   - as referências nos setores.
   - Conferir também as malhas de faixa que nenhuma cena usa (`Malhas/Sinalizacao.asset`, `MalhaViaria/Sinalizacao_branca.asset`,
     `MalhaViaria/R2/T12_*`, `Recortes/T12/T12_*`, `Recortes/Bairro_LajeNova_Sinalizacao.asset`). Têm 0 referências na cena
     e nos setores, então são candidatas a apagar. Isso precisa da ordem dele, porque são arquivos grandes (13 MB cada).
6. **Regerar as células e os setores** (`Editor/Cidade/GeradorCidade.cs` / `CidadeSetoresCenas.cs`), para as `_38` darem
   lugar às novas, e apagar as que forem trocadas. **Só com Unity autorizado pelo Eduardo.**

## 9. Como provar e garantir que nunca volta
- Rodar de novo o `medir_faixas.py` na malha nova e nas cópias por célula. Tem que dar **0 faixas > 1°, 0 com centro > 0,2 m
  do eixo, 0 que não vão de guia a guia, 0 objetos Bairro_* de faixa** na cena e nos setores.
- Fotos de cima (só com o Play autorizado) dos 34 lugares da tabela, principalmente J098 e J021, antes e depois, em
  `production/qa/evidence/pedidos_2026-12-01/09_faixa_pedestre/`.
- Anti-regressão (lei de 01/12): incluir o `medir_faixas.py` na lista de correções fixadas que roda antes de toda compilação,
  e conferir o md5 da `R1_MalhaViaria_Sinalizacao_branca.asset` e das PisosCelula na cópia de build (PipaVerse-Web) contra
  o original. O auditor que barra no gerador impede regerar torto.
- Commitar o gerador e a malha juntos, com a referência "lote 01/12 item 9".

## 10. Riscos e o que mais o conserto toca
- As 34 retenções e as placas R-1/semáforo dessas pernas mudam de lugar junto com a faixa: centímetros até ~2 m. Os
  semáforos do jogo vêm de `Resources/Trafego/rede_trafego.json` e não mudam. Se um poste ficar longe da faixa nova, avisar.
- As travessias dos NPCs no NavMesh vêm da rede do trânsito, não da pintura. Elas continuam onde estão. O desencontro entre
  travessia e listras, que já existia, não piora, mas também não é resolvido aqui.
- Uma faixa que deslizar para fugir da curva pode encostar em outra ou numa entrada de garagem. O auditor tem que barrar isso.
- Regerar as células toca centenas de arquivos em `Gerado/`. Tem que ser feito numa vaga do Unity com trava, fora do Play e
  com cópia de antes.
- Nada foi alterado. Os scripts desta pasta só leem.

## Arquivos desta análise
`auditar_pernas.py/.txt` (conta do gerador), `cena_faixas.py/.json` (objetos de faixa na cena), `medir_faixas.py/.txt/.json`
(medida da malha do jogo), `ilhas_velhas.py/.txt` (sobras Bairro_*), `curva_j098.py/.txt` (mecanismo), `sinais_perto.py/.txt`.
