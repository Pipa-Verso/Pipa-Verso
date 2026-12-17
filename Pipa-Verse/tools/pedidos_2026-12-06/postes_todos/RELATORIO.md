# Todos os postes e fios fora do mapa (06/12/2026) — RELATÓRIO

Pedido do Eduardo (06/12 19:13): "tira todos os postes também e os fios de luz ... pode tirar todos os postes, sem exceção".
Isto substitui a lei de 30/11 ("fios sempre aéreos / poste sem fio = mais postes"): não pode sobrar nenhum poste nem nenhum fio.

## Números — fonte `Assets/PipaVerse/Cenas/ReeloCity.unity`
Censo feito na cena: `censo_antes.txt` × `censo_depois.txt`, com a lista completa em `censo_antes_lista.tsv`. Cada linha da tabela conta o objeto-raiz; os filhos saem junto com ele.

| tipo | antes | depois |
|---|---|---|
| **Postes de energia**: rede RE (`RE_Postes`, glb) | 416 | **0** |
| · Laje Nova `PosteEnergia_LN` (os 5 que tinham ficado de fora) | 5 | **0** |
| · ex-luz que viraram energia no item 11 (Praça, Parque, Arena, Centro) | 45 | **0** |
| · Vila `Vila_Rua/Poste_##` (incluído o Poste_26, ligação RE↔Vila) | 32 | **0** |
| **Postes de luz**: praça 18, Praça redonda 2, alameda 7, bosque 2, contorno 10, palco 2, Vila "Liso" 4 | 45 | **0** |
| · `OF_poste` (os 4 postes de quintal da Oficina G125 que tinham ficado de fora) | 4 | **0** |
| · ornamentais da Laje Nova (malha fundida `Postes_ornamentais`, eram 20 postes) | 1 malha | **0** |
| **Torres da linha de transmissão** `Torre_LT` (com os cabos 138 kV e as esferas de sinalização) | 4 | **0** |
| **Fios**: rede (`Fios_*`, `RE_Fiacao`, vãos I06, `Vila_Fiacao`, `Cabos_LT_138kV`) | 429 | **0** |
| · fios de fachada das casas da Laje Nova (`LOD0/LOD1_CF_Fio`, 168 casas) | 336 | **0** |
| **Ramais e descidas**: `Ramal_RE` 199, `Ramal_Casa_G` 71, `Descida_RE` 10, toco `Casa_G131_Eletroduto_Ramal` 1 | 281 | **0** |
| **Enfeites pendurados**: rabiolas 13, tênis 1, `Sacola_Fio` do Cap. 1 1 (o fio dela estava preso no Vila Poste_39) | 15 | **0** |
| **Varal do Cap. 1** (`Cap1_PistasVento/Varal_Vento`: `Varal_Poste_A/B`, `Varal_Fio` e as 54 camisetas/toalhas + 8 pregadores pendurados no fio) | 1 | **0** |
| Malha de outro objeto com submalha de fio ou poste (material `Cabo_`/`CF_Fio`/`Fio_`) | 338 | **0** |

Saídas do aplicador `pt06_aplicar.cs`, registradas em `pt06_aplicar.txt`:
- **548 objetos-raiz apagados**, com todos os filhos, e **0 falhas**.
- 336 deles eram filhos de prefab (as casas da Laje Nova). Saíram como override de remoção e nenhuma casa foi desempacotada.
- 172 LODGroups foram corrigidos (168 casas + 4): 348 renderizadores tirados das listas de LOD, e nenhum LODGroup ficou vazio.
- Os grupos `RE_Postes`, `RE_Fiacao`, `RE_Ramais`, `RE_Tenis`, `RE_Rabiolas`, `RE_Linha_Transmissao` e `Vila_Fiacao` saíram inteiros.
- O `RedeEletrica` ficou só com a subestação.
- Depois (reprovação do CQ), `pt06_varal.cs` (`pt06_varal_aplicar.txt`) apagou o varal inteiro, que é uma raiz de prefab. A roupa saiu junto, porque sem o fio ela ficaria no ar. Cópia da cena antes: `antes/ReeloCity_antes_varal_210237.unity`.

## Cenas derivadas — `Assets/PipaVerse/Gerado/Cidade/**`
São 1081 cenas: 1080 setores perto/médio mais a `Gerado/Cidade/ReeloCity.unity`. Todas são **regeradas a partir da ReeloCity** (`GeradorCidade.Gerar`).
- Antes (`derivados_antes.txt`, contagem pelos nomes no YAML) havia postes e fios em **451 cenas**. Exemplos: 1674 `PosteRE_simples_lum_*`, 832 `Poste_RE_*`, 1246 `Fios_RE*`, 540 ramais, cópias "_medio" etc.
- **Regerei** com `o12f_gerar_cidade.cs` às 19:57, e levou 18,1 min. A fonte não muda na regeração ("fonte ReeloCity.unity intacta").
- **Regerei de novo** às 21:03 (17,4 min), depois de tirar o varal.
- Depois (`derivados_depois.txt`): **0 nomes de poste, fio, varal ou semáforo em todas as 1081 cenas**. O guid do `Varal_Vento.glb` aparece em 0 cenas, e o do `Semaforo.prefab` também em 0.
- No núcleo (`DadosSetoresCidade`) as lâmpadas de poste passaram de 653 para **0**. Assim não fica luz de poste acesa no ar à noite.

## Obstáculos da pipa
`Resources/obstaculos_pipa.bytes` foi regerado (`p05_obstaculos_gerar.cs`): **0 postes, 0 fios** (13 bytes, só o cabeçalho).
A pipa e a linha não enroscam em mais nada da rede. O `ObstaculosPipa` lê o arquivo vazio sem aviso.

## Código (`Assets/PipaVerse/Scripts/**`) — **1 .cs alterado: `Trafego/Semaforos.cs`**
- **`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Trafego/Semaforos.cs`**: era o **único script que criava poste em tempo de jogo**. Ele instanciava `Resources/Trafego/Semaforo` (o poste com a caixa dos focos) em cada ponto de `rede_trafego.json "postes"`.
  - O que mudou: novo `public static bool Visual = false`. Com ele, `Carregar()` monta só as fases dos cruzamentos e sai **sem instanciar nenhum poste**.
  - O que continua: `Estado()`, `Alinhar()` e as fases, a regra que `TrafegoCidade`, `GTA4/Transito/RegrasTransito` e `GTA4/Veiculos/VeiculosGTA4` perguntam. Os carros continuam parando no vermelho.
  - Sem o visual, `Update()` sai na hora (`acesos == null`). O `GTA4/Veiculos/LuzesVeiculo.Coletar()` acha 0 focos e não faz nada. Nada mais procura o objeto do poste.
  - Compilou com **0 `error CS`** no Editor.log (Assembly-CSharp recompilado às 21:0x).
  - Cópia de antes: `antes/Semaforos_antes.cs`. Para voltar: `Visual = true`.
- Nenhum outro script cria poste ou fio. Os que procuram poste ou fio continuam funcionando sem eles, sem NullReference:

| script | o que faz com poste/fio | sem postes/fios |
|---|---|---|
| `Mundo/CicloDiaNoite.cs` | acha `Poste*`/`Praca_redonda_poste*` e põe a lâmpada da noite; também lê as lâmpadas do pacote dos setores | lista vazia: cria 0 lâmpadas. As 32 spots ficam desligadas; os laços são todos `for` sobre listas vazias |
| `ObstaculosPipa.cs` | lê `obstaculos_pipa.bytes` | 0 trechos; o `Toca` nunca acerta |
| `Demo/EspacoPipas.cs`, `Demo/Missao.cs`, `Rival.cs`, `ReuFisica.cs`, `JogoReu.cs` | usam `ObstaculosPipa.Toca` (fio no caminho) | sempre "livre" |
| `JogoAparar.cs` / `JogoEquipamento.cs` / `Historia/Equipamento.cs` | pipa presa no poste vai para "no poste" e tem resgate | não há mais onde prender, então a pipa vai para a loja como antes. Um save antigo com pipa "no poste" ainda mostra o "E resgatar" no ponto salvo |
| `FiosLod.cs` | engrossa cabos `Cabo_*`/`CF_Fio*` de longe | acha 0 cabos |
| `Mundo/SemRamais.cs`, `RabiolasNosFios.cs` | desligam ramais e enfeites e trocam as rabiolas (desligado) | não acham nada |
| `Trafego/TrafegoCidade.cs`, `GTA4/Mundo/TabelaObjetosRua.cs`, `GTA4/Veiculos/Quebravel.cs` | reconhecem o colisor do poste (batida ou exclusão) | só regras de nome, sem dependência |
| `JogoCapitulo1.cs` (não mudou) | `AlvoDaPista` olha para a `Sacola_Fio` (pista 0) e para o `Varal_Vento` (pista 2) | sem a peça, `transform.Find` dá null e ele usa o ponto do interativo: + 9,8 m na sacola, + 1,5 m no varal (plano B que já existia). A raiz `Cap1_PistasVento` continua (tem as `Folhas_Secas`) |
| `Mundo/DadosSetoresCidade.cs` + editor `CidadeSetores*.cs` | guardam as lâmpadas de poste e mandam fios para o anel perto | 0 lâmpadas na regeração |

## Assets apagados
- **419 malhas .asset** que só serviam aos postes e fios apagados e que nenhuma cena, prefab, asset ou json cita mais (`orfaos.sh` → `orfaos.txt`, apagados por `pt06_apagar_assets.cs`):
  - `RedeEletrica/I06` (212, vãos novos de hoje cedo), `I11` 46, `P05` 91, `I08/I08b/I08c` 34, `I02` 13;
  - `MalhaViaria/LN_R1` 19, `LowPoly_Predios/Fios` 2;
  - `ReeloCity/Malhas/Postes.asset` e `LajeNova_v2_LN_Energia.asset`.
  - Cópias de todas em `antes/assets/` (25 MB), com o .meta.
- Mais **795 malhas .asset** de fio e poste que já estavam sem uso antes deste pedido, sobras dos vãos trocados nos itens anteriores. Ninguém cita nenhuma delas (`orfaos_resto.sh` → `orfaos_resto_malhas.txt`):
  - `RedeEletrica/I08` 84, `I08b` 9, `I08c` 49, `I11` 258, `P05` 386, `I02` 9.
  - Apagadas, com cópia em `antes/assets/`, que tem 49 MB no total. As pastas `I08`, `I08b`, `I08c` e `I11` ficaram vazias e saíram.
  - **Ficaram em `RedeEletrica/`:** os 6 glb da rede, `Comprimido/` (materiais e texturas dos glb), `I02/`, `I06/` e `P05/`, só com `Postes_ornamentais_I02/I06/P05I.asset`, e `RE_Subestacao.glb`. Todos estão fora das cenas; ver o próximo item.
- **Ficaram de propósito**, porque têm outra coisa dentro ou outros objetos ainda usam:
  - `CasaFavela_A/B/C/D.glb` (as casas), `Fachada_G131.glb`, `Oficina_Quintal_G125.glb`;
  - `cidade_lod_t30.asset` e `10_Mobiliario`, `Mobiliario`, `Alameda`, `Bosque`, `Cidade_borda`, `Contorno_urbano`, `Palco`, `Vila_Casas`, `Vila_Rua.asset` (malhas de vários objetos, compartilhadas);
  - `RE_Subestacao.glb`.
- **Também ficaram**: `RE_Postes/RE_Fiacao/RE_Ramais/RE_Tenis/RE_Rabiolas/RE_Linha_Transmissao.glb`, `Sacola_Fio.glb` e `I06/Postes_ornamentais_I06.asset`.
  - Nenhuma cena usa esses arquivos. Mesmo assim, 3440 caches velhos do gerador de setores ainda citam o guid deles (`Gerado/MalhasSetor`, `PisosCelula`, `ColisorSo`, de gerações antigas).
  - Esses caches também não são citados por nenhuma cena atual, e nenhuma dessas pastas é Addressable, então nada disso entra no jogo.
  - Não apaguei os caches do gerador porque são de outro sistema. Se quiserem limpar, é uma faxina à parte dos caches órfãos do `GeradorCidade`.

## Cópias (todas em `tools/pedidos_2026-12-06/postes_todos/antes/`, NÃO vão para o commit)
- `ReeloCity_antes_postes_todos_194653.unity` (a fonte antes de gravar)
- `Gerado_Cidade/` (as 1085 cenas derivadas + `geracao.json` antes da regeração, 292 MB)
- `obstaculos_pipa_antes.bytes`
- `assets/` (as 1214 malhas apagadas, com .meta)
- `ReeloCity_antes_varal_210237.unity` e `Gerado_Cidade_antes_varal_2102/` (antes de tirar o varal)
- `Semaforos_antes.cs`

## Buracos no chão — `bash tools/web/conferir_furos.sh`
- Antes (cena `caf126130f6e`): 42 objetos listados a ≥ 0,25 m², **0 em piso**.
- Depois (cena `efa84101a91b`): 39 objetos listados a ≥ 0,25 m², **0 em piso** (saída 0). Nenhum furo novo; a lista até caiu de 42 para 39 objetos.
- Depois do varal (cena `609426f1c9ea`, a final): 39 objetos listados a ≥ 0,25 m², **0 em piso** (saída 0).
  - Observação: a 1ª tentativa caiu num `UnicodeEncodeError` (cp1252) dentro do `pares.py`. Rodei de novo com `PYTHONIOENCODING=utf-8 PYTHONUTF8=1` e passou.

## Ficou porque não é poste nem fio de rua
- **Poste de barbeiro** da barbearia (`T22_Poste_*`): é o letreiro listrado que gira na loja, não um poste de rua.
- **Bandeirolas** do Hall da Fama (`Bandeirola_Fio_#`): cordinha de 15 cm da bandeira presa na vara, dentro da exposição. É enfeite de vara, não fio.
- **Subestação** (`RE_Subestacao`): prédio com muro e pátio. Não é poste nem fio pendurado.
- `Garagem_Luminaria` (luminária de teto dentro da garagem) e `LP_##_..._post_soviet` (prédio com "post" no nome).

## Onde procurei
- Todos os 63.770 transforms da fonte, pelo nome:
  - prefixos: Poste/poste/PosteRE/PosteEnergia/Praca_redonda_poste/OF_poste/Postes_ornamentais/Fios/Fio/Fiacao/Cabo(s)/Ramal/Descida/Rabiola/Tenis/Isolador/Transformador/Luminaria/LuzLED;
  - palavra-chave em qualquer parte do nome: poste, post, pole, fio, cabo, cable, wire, ramal, descida, isolador, transformador, luminaria, fiacao.
- Pelos materiais das submalhas (`Cabo_`, `CF_Fio`, `Fio_`, `Poste`), para achar fio ou poste fundido em outra malha.
- Pelo nome das malhas dos objetos que ficam (0 suspeitos).
- Nas 1081 cenas derivadas, pelo YAML.
- Nos scripts `Assets/PipaVerse/Scripts/**` e `Editor/**`.
- Outras cenas com nome de poste ou fio: só a fonte, a `Gerado/Cidade/ReeloCity.unity` e as cópias de recuperação em `Assets/_Recovery/` (664 arquivos de crash, fora do build; não mexi).

## Scripts deste pedido
| arquivo | o que faz |
|---|---|
| `tools/ue/rs/pt06_censo.cs` (+ `pt06_censo_rotulo.txt`) | censo, só leitura |
| `tools/ue/rs/pt06_diag.cs` | diagnóstico da estrutura, só leitura |
| `tools/ue/rs/pt06_aplicar.cs` (+ `pt06_modo.txt` medir/aplicar) | aplicador: cópia, LODGroups, apagar, gravar |
| `orfaos.sh`, `orfaos_resto.sh` | malhas que ninguém mais cita (só leitura) |
| `tools/ue/rs/pt06_apagar_assets.cs` | apaga as malhas órfãs (com cópia) |
| `tools/ue/rs/pt06_varal.cs` (+ `pt06_modo.txt`) | apaga o varal do Cap. 1 (com cópia) |
| `tools/ue/rs/pt06_sair_agora.cs` | fecha o editor na hora, se a cena estiver limpa (o `o12c_sair_se_limpo` usa `delayCall`, que não rodou com o editor em segundo plano: o editor da etapa anterior ficou 30 min "fechando") |

## Encerramento
- Editor.log: **0 `error CS`**, inclusive depois de recompilar o `Semaforos.cs`.
- O Unity da etapa anterior (PID 35928) não fechou pelo `o12c` (o `delayCall` não roda com o editor em segundo plano). Estava ocioso e respondendo.
  - Ao bater no alerta de memória (commit 87%), fechei com `pt06_sair_agora.cs` e abri um editor novo, igual ao `compilar_7.sh`.
  - Nas três vezes em que encerrei o editor, ele fechou. Nenhum Unity.exe ficou aberto.
- ProjectSettings: o editor regravou `ProjectSettings.asset` e `VersionControlSettings.asset`. Voltei com `git checkout --` a cada fechamento.
- Trava solta duas vezes: às 20:55 (`trava_solta_205527/`) e de novo depois da correção do CQ às 21:26 (`trava_solta_212645/`).
- Sem commit (o coordenador commita). Não vão para o commit: `antes/` (~760 MB) e os `_*.txt` de trabalho.
- **Não sobrou nenhum poste nem fio**, nem na cena nem criado por script.
  - O que está em "Ficou porque não é poste nem fio de rua" (letreiro de barbeiro, cordinha das bandeirolas, subestação) não é poste nem fio de rua, por isso ficou.
  - Não há pendência.
