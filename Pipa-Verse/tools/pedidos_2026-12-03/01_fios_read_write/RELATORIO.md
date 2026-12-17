# Item 01 — Read/Write nas malhas dos fios + exceção no pipeline web (03/12/2026)

**Pedido do Eduardo:** "Fios que ainda podem virar pontinho de longe: ligar Read/Write nas malhas dos fios e colocar a exceção no pipeline web".

## Causa
- O `FiosLod.cs` engrossa o cabo a menos de 200 m (`Grossa`, lê `vertices`/`normals`), mas só se `m.isReadable`
  (Unity63 `FiosLod.cs:240`, web `FiosLod.cs:178`). A regra de fio é `EhFio` = material `Cabo_*` ou `CF_Fio*` (Unity63 `:105`, web `:78`).
- Lido do YAML no disco (`fios_varredura.py`, sem abrir o Unity):
  - **PipaVerse-Unity63:** 3.102 malhas de fio, 5.227 renderizadores, em 1.267 cenas/prefabs (ReeloCity, Gerado/Cidade + 1.084 setores,
    prefabs). **Todas já estavam com Read/Write** (são `.asset`: Gerado/MalhasSetor 2.289, RedeEletrica I11 304, P05 226, I08 92,
    I08c 48, I02 22, I08b 14, ReeloCity/MalhaViaria 75, ReeloCity/Malhas 30, LowPoly_Predios/Fios 2). Aqui não foi preciso mudar nada.
  - **PipaVerse-Web:** 4.063 malhas de fio, 5.435 renderizadores, em 1.481 cenas/prefabs (ReeloCity + 1.302 setores). **As 4.063 estavam
    SEM Read/Write** (`m_IsReadable: 0`), desligadas pelo pipeline web (WebMalhasLegiveis / WebGlbNaoLegivelCenas / WebLod).
    Por pasta: WebGerado/MalhaGlb 2.519 (cópias do `RE_Fiacao.glb` e `RE_Ramais.glb`), WebGerado/Lod 990, RedeEletrica P05 259, I08 92,
    I08c 69, I08b 15, MalhaViaria 85, ReeloCity/Malhas 32 (Vila_Casas.asset e LajeNova_v2_LN_Energia.asset), LowPoly_Predios/Fios 2.
  - Materiais: Cabo_MT_aluminio(_compr), Cabo_BT_preto(_compr), Cabo_telecom_preto(_compr), CF_Fio_compr.
  - Os 12 `.asset` do Unity63 P05 com `m_IsReadable: 0` são `Postes_ornamentais_*` (não são fio, nenhum renderizador de fio usa): não mexi.
  - Os 7 `.glb` com material de fio embutido (RE_Fiacao, RE_Ramais, CasaFavela_A–D, Fachada_G131) usam o glTFast, que não tem opção de
    Read/Write (a malha importada já é legível); nenhuma cena usa o material embutido deles (usam as cópias `Comprimido/*.mat`).
- Static batching está desligado no Standalone (`m_StaticBatching: 0`), então o FiosLod não cai em "Combined Mesh".

## O que fiz
1. **Read/Write ligado (web):** `m_IsReadable: 0 → 1` no YAML de **4.784 arquivos .asset** (`ligar_read_write.py`): as 4.063 malhas usadas (em 4.033 arquivos)
   + 751 cópias geradas de fonte de fio que nenhuma cena usa hoje (MalhaGlb do RE_Fiacao, Lod de fonte de fio), para não voltarem
   desligadas se o pipeline reusar a cópia. Nos 2 arquivos com várias malhas (Vila_Casas 1.305 malhas, LajeNova_v2_LN_Energia 111)
   só os 31 + 1 ramais de fio foram ligados; o resto ficou igual. Cópia de cada arquivo antes, em `antes/PipaVerse-Web/...` (148 MB).
2. **Exceção no pipeline web** (regra por MATERIAL, cobre fio novo sem lista), em `PipaVerse-Web/Assets/WebOtimizar/Editor/`:
   - `WebMalhasLegiveis.cs`: `PrefixosFio = { "Cabo_", "CF_Fio" }` + `EhRendererDeFio(Renderer)`; na etapa 2 do `Rodar`, todo renderizador de
     fio guarda a malha em `fica` (motivo "fio ... FiosLod.cs Grossa"). Com isso ela também não entra em `malhas_glb_candidatas.txt`
     e, pela regra idempotente que já existia, uma `.asset` de fio que uma rodada anterior desligou volta a ser ligada.
   - `WebSetoresCenas.cs`: `RecortarPisos` grava o pedaço de fio legível (`LidaPelaCorrecaoMalhas(...) || EhRendererDeFio(r)`, mesmo modelo do
     meio-fio); `ExtrairMalhasDeModelo` grava a cópia `.asset` de malha de fio legível (e religa a cópia antiga sem Read/Write).
   - `WebGlbNaoLegivel.cs` e `WebGlbNaoLegivelCenas.cs`: pulam o renderizador de fio (não trocam por cópia sem Read/Write), mesmo com uma
     lista de candidatas antiga (o `WindowsSoBuild` não roda o WebMalhasLegiveis de novo).
   - **Unity63 não tem `Assets/WebOtimizar`** (procurei a pasta e `grep` de WebMalhasLegiveis/WebSetoresCenas/WebGlb nos .cs: só um
     comentário em `Scripts/Mundo/CorrecaoMalhas.cs`). Nada a aplicar lá. `FiosLod.cs` não foi tocado em nenhum projeto.
3. **Compilação: NÃO compilado.** O Unity estava fechado e não o abri (a mudança nos .cs é pequena: um método estático e 5 chamadas;
   conferi à mão escopo de variáveis e namespace `PipaVerse.Web`). Precisa abrir a cópia web e conferir 0 `error CS` no Editor.log
   (ao abrir, o Unity reimporta as 4.784 malhas alteradas).
4. Trava do Unity não usada. Travas de arquivo (4 .cs + Vila_Casas.asset, LajeNova_v2_LN_Energia.asset, malhas_fios_web_4784_assets)
   pegas e soltas. `git status PipaVerse-Unity63/ProjectSettings` limpo (nada a desfazer).

## Arquivos alterados (para o commit)
Caminhos a partir de `D:\Pipa Verse\`.
- `PipaVerse-Web/Assets/WebOtimizar/Editor/WebMalhasLegiveis.cs`
- `PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs`
- `PipaVerse-Web/Assets/WebOtimizar/Editor/WebGlbNaoLegivel.cs`
- `PipaVerse-Web/Assets/WebOtimizar/Editor/WebGlbNaoLegivelCenas.cs`
- **4.784 arquivos `.asset`** do PipaVerse-Web, com a lista exata, um por linha, em
  `Pipa-Verse/tools/pedidos_2026-12-03/01_fios_read_write/arquivos_alterados_malhas.txt`:
  WebGerado/MalhaGlb 3.050, WebGerado/Lod 1.210, RedeEletrica/P05 259, I08 92, I08c 69, I08b 15,
  ReeloCity/MalhaViaria/LN_R1 85, ReeloCity/Malhas 2 (Vila_Casas.asset, LajeNova_v2_LN_Energia.asset), LowPoly_Predios/Fios 2.
- PipaVerse-Unity63: **nenhum arquivo alterado**.

Criados (`Pipa-Verse/tools/pedidos_2026-12-03/01_fios_read_write/`): `fios_varredura.py`, `ligar_read_write.py`,
`conferir_fios_legiveis.py`, `RELATORIO.md`, `arquivos_alterados_malhas.txt`, `conferencia_saida.txt`, `varredura_antes.txt`,
`varredura_antes.json` (estado antes: web 4.063 sem Read/Write), `antes/` (cópias, 148 MB; não é para o commit).

## Conferência contra regressão
`python tools/pedidos_2026-12-03/01_fios_read_write/conferir_fios_legiveis.py`: lê só do disco, sai com **código 1** se alguma malha de
fio (cenas/prefabs ou cópia MalhaGlb/Lod) estiver sem Read/Write nos dois projetos, se a exceção sumir de qualquer um dos 4 .cs, ou se
o `FiosLod.EhFio` mudar de regra. Antes da correção a mesma varredura dava "web ... SEM Read/Write: 4063 malhas" (`varredura_antes.txt`).
Demora uns 6 minutos. Saída de agora:

```
== 1. malhas de fio com Read/Write (lido do YAML do disco)
  [unity63] glb com material de fio embutido: 7 (Fachada_G131, CasaFavela_A..D, RE_Fiacao, RE_Ramais)
  [unity63] materiais de fio: 7 nomes / 15 arquivos .mat; cenas+prefabs varridos: 1267
  OK    [unity63] varredura achou malhas de fio (3102 malhas, 5227 renderizadores)
  OK    [unity63] malhas de fio usadas nas cenas/prefabs sem Read/Write: 0
  OK    [unity63] cópias geradas de malha de fio (MalhaGlb/Lod) fora das cenas: 0; sem Read/Write: 0
  [web] glb com material de fio embutido: 7 (os mesmos)
  [web] materiais de fio: 7 nomes / 15 arquivos .mat; cenas+prefabs varridos: 1481
  OK    [web] varredura achou malhas de fio (4063 malhas, 5435 renderizadores)
  OK    [web] malhas de fio usadas nas cenas/prefabs sem Read/Write: 0
  OK    [web] cópias geradas de malha de fio (MalhaGlb/Lod) fora das cenas: 751; sem Read/Write: 0
== 2. exceção dos fios no pipeline web (PipaVerse-Web/Assets/WebOtimizar/Editor)
  OK    WebMalhasLegiveis.PrefixosFio = { "Cabo_", "CF_Fio" }
  OK    WebMalhasLegiveis.EhRendererDeFio existe
  OK    WebMalhasLegiveis.Rodar guarda (exceção) a malha de todo renderizador de fio das cenas
  OK    WebSetoresCenas.RecortarPisos: pedaço de fio fica legível
  OK    WebSetoresCenas.ExtrairMalhasDeModelo: cópia .asset de malha de fio fica legível
  OK    WebGlbNaoLegivel.cs: não troca a malha de fio por cópia sem Read/Write
  OK    WebGlbNaoLegivelCenas.cs: não troca a malha de fio por cópia sem Read/Write
  info  PipaVerse-Unity63/Assets/WebOtimizar existe? False (o pipeline web só existe na cópia PipaVerse-Web)
== 3. regra do FiosLod.EhFio igual à da exceção
  OK    [unity63] FiosLod.EhFio = Cabo_/CF_Fio e engrossa só malha legível
  OK    [web] FiosLod.EhFio = Cabo_/CF_Fio e engrossa só malha legível

APROVADO: toda malha de fio com Read/Write nos dois projetos e a exceção no pipeline web
CODIGO=0
```
(A saída bruta está em `conferencia_saida.txt`; o console do Windows embaralha os acentos.)

## Status: APLICADO (sem compilar)
Falta: abrir a cópia web, compilar e conferir 0 `error CS`. Teste no jogo (é com ele): fios sem pontinhos de longe.
Memória: as malhas de fio legíveis na build web voltam a ter a cópia na CPU (malhas finas, poucos MB).

## Resumo para o coordenador
- Unity63: 3.102 malhas de fio (5.227 renderizadores), todas já com Read/Write. Nenhum arquivo mudou.
- Web: 4.063 malhas de fio estavam sem Read/Write. Liguei `m_IsReadable` em 4.784 .asset (usadas + cópias MalhaGlb/Lod de fio).
  A lista exata está em `arquivos_alterados_malhas.txt` e a cópia de antes em `antes/`.
- Exceção por material (`Cabo_`/`CF_Fio`, a regra do FiosLod) em 4 .cs da web: WebMalhasLegiveis, WebSetoresCenas, WebGlbNaoLegivel e WebGlbNaoLegivelCenas.
- O Unity63 não tem o WebOtimizar. FiosLod.cs não foi tocado.
- NÃO compilado (Unity fechado, não abri). Falta conferir 0 `error CS` ao abrir a cópia web.
- Conferência `conferir_fios_legiveis.py`: APROVADO, código 0.
- Travas soltas, ProjectSettings limpo, sem commit.
