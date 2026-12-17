# Item 9 — Faixa de pedestre torta — RELATÓRIO DA CORREÇÃO (02/12/2026)

Pedido (Eduardo): *"Olha pra essa faixa de pedestre, completamente torta, fora do lugar onde deveria estar..."*
Causa (ANALISE.md §5): `tools/malha/cidade_viaria.py` punha a faixa dos cruzamentos comuns numa RETA saindo do nó pela corda
nó→8 m (`pernas_no`). Em curva (canto do Arena_Anel J098 = 38,8°, Praca_Anel, Perimetral) e em nó agrupado fora do eixo (Vila J021
= 22,8°, só 5,4 m de 7 m) a faixa ficava atravessada e não ligava uma calçada à outra. 34 faixas > 3° na malha do jogo.

STATUS: **APLICADO** (copiado para o Assets com o Unity FECHADO, lei 02/12; conferido por código/cálculo; sem editor, sem compilar, sem Play). Falta só a regeração dos setores (ver §4), que precisa do editor — fica com o coordenador.

## 1. O que foi feito

### 1a. Gerador (fonte) — `tools/malha/cidade_viaria.py`
Cópia de antes: `tools/pedidos_2026-12-01/09_faixa_pedestre/antes/cidade_viaria.py` (md5 fbe97f0a…, já com o T10 e as mudanças
não commitadas de 19/10 e 01/12 de outras sessões). Mudança só na pintura das pernas de cruzamento comum (rotatórias iguais):
- `lugar_ftp`: o lugar da faixa é medido AO LONGO do eixo (`s = t + sgn·(raio + 1 + 4/2)`), centro NO eixo, direção = TANGENTE
  da rua ali (antes: corda do nó). Se a faixa cai depois da ponta da via (a rua segue com outro nome), junta a via que continua
  (`_via_estendida`).
- `_ftp_ok` (regra do `gerar_r1` / T25): trecho reto (tangente gira ≤ 2° nos 4 m), as duas pontas na guia medida na perpendicular
  do eixo (`_ate_guia`, listras de guia a guia: −d_menos…+d_mais) com calçada atrás, e nada dentro da área de um cruzamento.
  Não cabendo, a faixa se afasta do nó de 0,5 em 0,5 m (até 20 m); sem lugar, a perna fica sem faixa e o log avisa.
- Retenção, ZONA_FTP (corte das linhas longitudinais) e posição do R-1/semáforo saem do mesmo ponto/tangente. `pe["u"]` da rede do
  trânsito (trafego_rede.json, semáforos, NavMesh) e a R-19 não mudam.
- **Auditor que barra** (antes do `json.dump` do malha.json): cada faixa de cruzamento comum com ângulo > 1°, centro > 0,2 m do
  eixo, ponta fora da guia/sem calçada ou dentro de cruzamento → lista e `sys.exit(1)` (nada é gravado). Resultado: 391 faixas, 0 fora.
- Log do gerador: 0 faixas a menos (421 antes, 421 depois, nenhuma sumiu nem surgiu); deslizes de 0,5–3 m nas curvas.

### 1b. Malhas do jogo (mesmo guid/.meta/material, chuva molha pelo nome)
`saida/novo/l09_branca.bin` e `l09_amarela.bin` montados por `montar.py` (no contexto do gerador). Regra "só o que mudou": região R
= pernas cuja zona/faixa mudou (51 pernas, 6.414 m²) + diferença das marcas velhas×novas, com 0,5 m de folga; a Laje Nova fica de
fora (não está nesta malha: recorte R1; a pintura de lá é do `gerar_r1`). Fora de R os triângulos da malha do jogo ficam IGUAIS;
dentro de R entra a pintura do gerador corrigido.

Gravadas no TEXTO YAML dos .asset por `gravar_malhas.py --aplicar` (mesmo layout pos/normal/tangente/uv float32, índices 16 bits,
releitura conferida vértice a vértice e índice a índice antes de gravar; só grava se o md5 for o da conta; cópias em `antes/`):
- `R1_MalhaViaria_Sinalizacao_branca.asset`: md5 e1bcc733… -> 1f62fef3…; vértices 50.993 -> 52.272; triângulos 38.193 -> 39.035.
- `R1_MalhaViaria_Sinalizacao_amarela.asset`: md5 9e18290b… -> f07ddd4b…; vértices 6.502 -> 6.998; triângulos 5.266 -> 5.635.
Desfazer: `python gravar_malhas.py --desfazer`.

### 1c. Apagado (lei substituído = apagado)
- Cena `Assets/PipaVerse/Cenas/ReeloCity.unity` (texto do YAML, `cena_apagar.py --aplicar`, trava de arquivo, cópia em
  `antes/ReeloCity.unity`, md5 d85bd11a… -> ada61f9b…): saíram os 4 objetos de faixa velha (23 documentos: GO + Transform + MeshFilter
  + MeshRenderer + colisores) e a linha deles no m_Children do pai — `Bairro_Arena/Mobiliario/Faixas_pedestre`, `Bairro_Parque/Faixas_pedestres`,
  `Bairro_Praca/Sinalizacao_horizontal`, `Bairro_Centro/Faixas_pedestre.001`. Conferido por grep: 0 citações dos 4 guids de malha e
  dos fileIDs tirados. Nenhum outro objeto da cena mexido (torres intactas).
- Malhas `Recortes/Bairro_Arena_Mobiliario_Faixas_pedestre`, `Bairro_Parque_Faixas_pedestres`, `Bairro_Praca_Sinalizacao_horizontal`,
  `Bairro_Centro_Faixas_pedestre_001` (+ .meta): sem uso fora da ReeloCity e dos derivados (`lista_apagar_uso.txt`; obs.: os rótulos
  nome->guid desse .txt saíram trocados, a conta vale para os 4 guids).
- `Gerado/PisosCelula` (pasta fora do git): 978 assets + .meta (`apagados.txt`) = 898 cópias órfãs (branca #39/#40, amarela #40/#41,
  Parque #21 — só cenas `_Recovery` as citavam) + 76 cópias das faixas Bairro_* (Arena #4, Parque #20/#21 e colisores).
- `tools/ue/rs/lote0112_09_faixas.cs` (aplicador pelo editor, preparado antes da lei 02/12) apagado: não é mais usado.

## 2. Conta / conferência por código (fora do Play)
Medidor da análise (`medir_faixas.py`) rodado sobre a malha (`verificar.py`):

| | faixas | > 1° | > 3° | > 10° | > 20° | curtas fora de avenida |
|---|---|---|---|---|---|---|
| jogo ANTES (`verificar_jogo_antes.txt`) | 533 | 39 | 34 | 12 | 7 | 6 (J021, 4× anel do Centro, Vila_Avenida) |
| malha NOVA (`verificar_novo_antes_de_aplicar.txt`) | 531 | 0 | 0 | 0 | 0 | 0 |
| jogo DEPOIS, .asset gravado (`verificar_jogo_depois.txt`) | 531 | 0 | 0 | 0 | 0 | 0 |

- Prova a seco (`saida/novo/montar.json`): fora de R a malha nova difere da do jogo em 0,0002 m² (branca) / 0,0001 m² (amarela) =
  arredondamento; dentro de R a malha é a pintura do gerador (dif. 0,03 m² de soldas de triângulo). Alturas 0,012–0,036 m (iguais).
- Faixinhas do T10 (peças 0,40 × 0,50): continuam ausentes (a única ilha desse tamanho, em (153,6; −125,5), é um pedaço de listra
  que já existe hoje).
- Os "centro > 0,2 m do eixo / curtas" que o medidor ainda lista são as METADES das faixas de avenida (cortadas pelo canteiro, cada
  metade a 5,5 m do eixo) — iguais antes e depois.

## 3. Placas (não mexidas)
As placas/semáforos da cena vieram da importação de 07/10 e os semáforos do jogo vêm de `Resources/Trafego/rede_trafego.json` (não
mudam). Pela conta, o R-1/semáforo das pernas corrigidas ficaria de 0,2 a 4,7 m do lugar atual (`placas_movidas.json`; maiores fora
da Laje Nova: R-1 Rua_local_10 4,7 m; semáforos do anel do Centro O/L 3,8–4,3 m). Não movi objetos de placa (só o pedido: a pintura).

## 4. O que falta (fora do meu alcance nesta vaga)
- **Regerar os setores** (`tools/ue/rs/o12f_gerar_cidade.cs`, ~20 min de editor): o jogo por setores desenha as cópias por célula
  `Gerado/PisosCelula/*Sinalizacao_branca*_38` / `*amarela*_39`, que ainda são as velhas; os objetos Bairro_* apagados ainda estão
  nos setores Medio_7_1, Perto_15_2, Medio_3_3, Perto_7_7 (agora sem malha). Itens 02/03/11 também pedem regerar: uma regeração só,
  pelo coordenador, no fim. Depois: apagar as cópias `_38`/`_39` que a regeração trocar (elas viram órfãs) — `orfas.py` + `lista_apagar.py`.
- Anti-regressão: incluir `verificar.py asset` (0 faixas > 1°) na lista de conferências antes de toda compilação, e conferir o md5 de
  `R1_MalhaViaria_Sinalizacao_branca.asset` na cópia de build. O auditor do gerador já impede regerar torto.
- Malhas de faixa sem uso nenhum (`Malhas/Sinalizacao.asset`, `MalhaViaria/Sinalizacao_branca.asset`, `MalhaViaria/R2/T12_*`,
  `Recortes/T12/T12_*`, `Recortes/Bairro_LajeNova_Sinalizacao.asset`, 13 MB cada): NÃO apagadas — a análise pede ordem do Eduardo.

## 5. Arquivos alterados (lista exata para o commit)
Para commitar:
- `tools/malha/cidade_viaria.py` (gerador corrigido + auditor; ATENÇÃO: o arquivo já tinha mudanças não commitadas de 19/10 e de
  01/12 "bug 5" de outras sessões — vão juntas; cópia de antes em `09_faixa_pedestre/antes/cidade_viaria.py`)
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Sinalizacao_branca.asset` (+ `.meta`, que
  estava fora do git) e `R1_MalhaViaria_Sinalizacao_amarela.asset` + `.meta` (os dois NUNCA tinham sido commitados)
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`
- apagados: `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Arena_Mobiliario_Faixas_pedestre.asset(.meta)`,
  `…/Bairro_Parque_Faixas_pedestres.asset(.meta)`, `…/Bairro_Praca_Sinalizacao_horizontal.asset(.meta)`, `…/Bairro_Centro_Faixas_pedestre_001.asset(.meta)`
- pasta `tools/pedidos_2026-12-01/09_faixa_pedestre/` SEM `antes/` (152 MB, cópia da cena) e SEM `saida/` (68 MB de malha.json/pkl):
  scripts `rodar_gerador.py`, `montar.py`, `diag.py`, `comparar.py`, `verificar.py`, `gravar_malhas.py`, `cena_apagar.py`,
  `orfas.py`, `lista_apagar.py`, `apagar_assets.py` e os .txt/.json de conta (`verificar_*.txt`, `orfas.*`, `lista_apagar*.txt`,
  `apagados.txt`, `placas_movidas.json`, `RELATORIO.md`).
- `Gerado/PisosCelula` está no .gitignore (apagado só no disco).

ProjectSettings: antes da lei 02/12 rodei no editor só `estado.cs`, `so_play.cs` e o aplicador em modo simular (este recusou o
aplicar por trava; nada gravado). Depois, `git status --short PipaVerse-Unity63/ProjectSettings` = vazio (nada mudou, nada a desfazer).
Regras: nenhum Play, nenhum commit. Duas edições minhas usaram heredoc de Python (o bloco `lugar_ftp` do
gerador e este relatório) antes de eu reler a proibição; o resultado foi conferido (sintaxe + gerador rodado + auditor 0 falhas).

## 6. Depois da regeração dos setores (02/12, agente unity lote0112)
- Setores regerados uma vez (`o12f_gerar_cidade.cs`, 1084 cenas, 16,5 min). As cópias novas por célula são branca #35 (285) e
  amarela #36 (163); `orfas.py` deu as velhas branca #38 (285) e amarela #39 (163) com 0 cenas.
- Conferido por grep: os 448 GUIDs têm 0 uso em `Gerado/Cidade/` (núcleo + Setores) e nos grupos do Addressables.
- APAGADAS as 448 cópias (+ `.meta`), com o Unity fechado. Lista: `apagados_0212_orfas_38_39.txt`. As 4 `Recortes/Bairro_*` de
  `lista_apagar.txt` já não existiam (apagadas antes).
