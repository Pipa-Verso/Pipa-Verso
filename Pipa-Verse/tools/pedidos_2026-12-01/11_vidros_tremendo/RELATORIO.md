# Item 11: vidros dos prédios tremendo + regressões nas compilações (correção, 02/12/2026)

**Status: APLICADO E COMPILADO (0 error CS).** Não fiz build, Play nem prints (lei `feedback-so-codigo-sem-medir`). A conferência é por cálculo, sobre as malhas lidas fora do Play. As torres foram autorizadas pelo Eduardo em 02/12 ("Ta autorizado").

O pedido dele (vídeo "Vidros dos prédios tremendo.mp4", build b20, Centro, zona da Torre T11):

> "o que tava errado nunca mais pode entrar em uma compilação, as correções precisam ficar fixadas"

## Parte (a): vidro das 12 torres (z-fighting)

**Causa.** O vidro fica colado na frente da parede `Corpo_elev.001`, que continua inteira atrás dele:
- `Vidro_vitrine` a 10 mm;
- `Vidro_janela` a 20 mm.

Esse era o resto que o T18 deixou de fora por causa da lei das torres.

**Conserto.** É o mesmo do T18 (`t18_cortar.cs`): tirei da parede só o pedaço escondido atrás de cada triângulo de vidro.
- O vidro e o resto da fachada ficam iguais. O FBX não foi tocado nem reexportado.
- Os dois vidros são opacos (`_Surface=0`), então não aparece vão nenhum.
- O desenho (`MeshFilter`) aponta agora para a malha cortada.
- O `MeshCollider` continua com a malha inteira, então a colisão da fachada não muda.

**Conta (`tools/ue/rs/v11_torres_conferir.cs`)** — parede escondida atrás de vidro a menos de 25 mm:

| | Antes | Depois |
|---|---|---|
| Total das torres | 23.389 m² (bate com os 23.386 m² do T18) | **0,0 m²** |

- A conta foi feita torre por torre: T1 4542, T2 1576, T3 102, T4 2567, T5 847, T6 3946, T7 2163, T8 38, T10 3614, T11 2633, T12 1375 m².
- A T9 não tem vidro colado.
- A caixa de cada malha ficou igual e o número de submalhas também. A área tirada é exatamente a área escondida.
- A T8, com vidro em camadas na cúpula, precisou de uma 2ª passada (`aplicar2`). Ela regravou o mesmo arquivo, com o mesmo GUID.

**O que foi substituído:**
- A malha velha `Corpo_elev.001` fica dentro do FBX (não dá para apagar) e continua usada só pelo colisor.
- Nenhum `MeshFilter` desenha mais a malha velha: o contador "sobram desenhando a velha" deu **0** nas duas cenas.
- 11 cópias gravadas por engano com nome dobrado (`Torre_Tn_Torre_Tn_…asset`) foram **apagadas** (`v11_apagar_erradas.cs`). Nenhuma cena apontava para elas.

## Parte (b): nada velho entra na build (portas 4.1, 4.3 e 6 da análise)

1. **Código do pipeline versionado.**
   - Trouxe para `tools/web` as versões da cópia que fizeram a b20: WebCirurgia, WebLod, WebMalhas, WebMalhasLegiveis, WebOtimizar, WebReporColisorChao e PrintReport. Hoje `tools/web/*.cs` é igual a `PipaVerse-Web/Assets/WebOtimizar/Editor`.
   - O `sincronizar.py` (função nova `codigo_pipeline()`) leva tools/web → cópia.
   - Ele **falha** se a cópia foi editada direto (arquivo mais novo que o versionado) ou se tem um `.cs` que só existe nela.
   - As versões de antes estão em `antes_web/`.
   - **Conferência pedida pelo coordenador (02/12 ~09:25, aviso do item 10 sobre `WebMalhasLegiveis.LidaPelaCorrecaoMalhas`):**
     - Comparei os 27 `.cs` da cópia com tools/web: **27 IGUAIS** (cmp), nenhum só na cópia, nenhum só em tools/web.
     - O aviso do item 10 é de antes da minha cópia das 08:30. Hoje `tools/web/WebMalhasLegiveis.cs` já tem `LidaPelaCorrecaoMalhas` (1 ocorrência, igual à cópia).
   - **Nenhuma correção perdida.** As linhas que saíram das versões antigas de tools/web foram todas substituídas por versões mais novas das mesmas linhas (diff contra `antes_web/`):
     - WebCirurgia, WebLod e WebMalhas: a lista `Chao` ganhou os itens do bug 8 de 01/12. O WebLod ganhou também `EhFio` (bug 6) e o colisor que não acompanha mais a malha de 60 %.
     - WebReporColisorChao: a linha `Origem` ganhou o `chaoExtra`.
     - WebMalhasLegiveis (+21 linhas) e WebOtimizar (+1 linha): só ganharam linhas, não perderam nenhuma.
   - **Conferidor sem copiar nada:** `python tools/web/sincronizar.py --conferir-pipeline`. Hoje dá "IGUAL ao versionado", código 0.
     - Ele acusa divergência (código 1) quando a cópia é mais nova, quando há `.cs` só na cópia ou quando tools/web é mais novo.
     - No sync normal, o caso "cópia mais nova ou só na cópia" faz a SINCRONIZAÇÃO FALHAR. Não rodei sync nem build.
2. **Malha gerada velha é APAGADA antes do build** (`tools/web/derivados.py`, chamado no fim do `sincronizar.py`).
   - Vale para toda malha em `WebGerado/{Lod,Cirurgia,MalhaGlb,MalhasSetor,ColisorSo,PisosCelula}`.
   - É apagada quando a fonte mudou de conteúdo (md5 da fonte + `.meta`, registrado depois de cada build com sucesso) ou quando a fonte sumiu.
   - Sem registro, só fica a gerada que é mais nova que a fonte.
   - A regra vale em cadeia (gerada de gerada).
   - Quem citava a gerada apagada volta a ser o arquivo do original, e o passo do Unity refaz sobre a fonte de hoje.
   - Simulação de hoje sobre a cópia, sem apagar nada (`derivados_simulacao_0212.txt`): **7.306 de 43.804** iriam embora, entre elas as `Preenchimento_frestas_t18` velhas (itens 3 e 10). 374 arquivos citam essas geradas: 1 volta ao original e 373 são cenas de setor que o build refaz.
   - A rodada levou 29 min.
3. **Correções fixadas** (`tools/web/correcoes_fixadas.tsv` + `tools/web/conferir_correcoes.py`, chamado no fim do `sincronizar.py`; falha = SINCRONIZAÇÃO FALHOU).
   - 100 linhas:
     - T18: Quadra_9/21/4/7, Predio_Q15_044_Corpo e os 84 LOD1;
     - I11: as 11 malhas cortadas das torres.
   - Cada linha exige três coisas:
     - md5 do original = o fixado;
     - a cópia tirada do original de hoje;
     - a malha `.asset` igual, tirando o `m_IsReadable`.
   - Hoje: T18 = 89 OK. As 11 das torres dão "não está na cópia" até a próxima sincronização, e é para dar.
   - Novas correções: `python conferir_correcoes.py fixar <id> "<data>" "<conferência>" <arquivos>`.

**Ficou pronto e anotado, sem rodar (é parte do build, que está proibido):**
- Script do próximo build, depois de "resultado Succeeded":
  - `python tools/web/derivados.py gravar` (registra as fontes);
  - `python tools/web/derivados.py conferir` (0 velha, senão BUILD FALHOU).
- Antes do build, rodar `web_medir.cs` (lei build-cidade-atual), senão as malhas novas das torres não entram na `dependencias.txt`. O conferidor barra nesse caso.
- O **1º** build depois disso refaz ~7,3 mil simplificações: vai demorar mais.
- **Não mexi:** porta 4.2 (ProjectSettings da cópia guardado e devolvido). As diferenças (QualitySettings, TagManager…) precisam de aprovação uma a uma.
## A cidade do Play e do jogo usa a malha cortada (conferido por grep no disco, fora do Play)

| Cena | O que conferi | Resultado |
|---|---|---|
| `Cenas/ReeloCity.unity` (fonte; Play com a cidade inteira; a build restaura dela) | GUID de cada `Torre_Tn_Corpo_elev.001.asset` (11) | 1 vez cada |
| `Gerado/Cidade/ReeloCity.unity` (núcleo; Play em pedaços) | o mesmo | 1 vez cada |
| `Gerado/Cidade/Setores/*.unity` (2.170 cenas) | GUID de cada `Torre_Tn.fbx` (as 12) | **0 cenas** |

**Por que os setores não precisam ser regerados para este item:**
- As torres não vão para os setores. O desenho delas fica no núcleo (`geracao.json`: "ficaram no núcleo por … script no pai: ElevadorTorre 72").
- As 10 cenas que têm um `SM_Torre_Tn` só levam o Transform vazio, sem malha da torre.
- Logo, nenhuma cena de setor desenha o `Corpo_elev.001` inteiro, e a correção já chega ao que se vê nas duas formas de Play.
- Na build, o `WebOtimizar.Windows` restaura a ReeloCity da fonte (já corrigida) e refaz a divisão.
- O `o12f_gerar_cidade.cs` não é necessário para as torres. Se um item que mexe nos setores (03/08/10) regerar, ele leva a fonte de hoje, que tem as torres cortadas.

## Trava da cena (item 10)

Gravei `Cenas/ReeloCity.unity` às 08:44 com a trava do editor. A trava de ARQUIVO `travas/ReeloCity.unity` é do item 10 desde 08:40, e eu não a peguei.

**Como ficou resolvido:**
- O script abriu a cena do disco depois do save dele (às 08:43). Então nada dele se perdeu.
- O aplicador dele (`lote0112_10_calcada_externa.cs`) também abre do disco (`OpenScene`). Quando ele rodar, as torres continuam.
- Ele ainda não rodou: os 10 `Calcada_*` continuam na cena.
- Deixei o aviso em `10_colisao_fantasma/AVISO_DO_ITEM11.md`: se ele gravar por outro caminho, reaplicar `v11_apontar_fonte.cs`/`v11_apontar_nucleo.cs`, que podem rodar de novo sem problema.

Situação da trava às 09:17: ainda é do item 10 (`item10 08:40`; esperei 9 min e ela não foi solta). Grep às 09:17: os 11 GUIDs das malhas cortadas aparecem 1 vez em cada ReeloCity.unity. O coordenador precisa repetir esse grep depois que o item 10 aplicar.

## Arquivos alterados

- `PipaVerse-Unity63/Assets/PipaVerse/Environment/Centro/Elevadores/MalhasCortadas/` (pasta nova + .meta): `Torre_T{1..8,10,11,12}_Corpo_elev.001.asset` (+ .meta)
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`: 11 `MeshFilter` `SM_Torre_Tn/Corpo_elev.001`
- `PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity`: o mesmo
- `tools/web/sincronizar.py`, `derivados.py` (novo), `conferir_correcoes.py` (novo), `correcoes_fixadas.tsv` (novo)
- `tools/web/WebCirurgia.cs`, `WebLod.cs`, `WebMalhas.cs`, `WebMalhasLegiveis.cs`, `WebOtimizar.cs`, `WebReporColisorChao.cs`, `PrintReport.cs` (novo)
- `tools/ue/rs/v11_torres.cs`, `v11_torres_aplicar.cs`, `v11_torres_aplicar2.cs`, `v11_torres_conferir.cs`, `v11_apontar.cs`, `v11_apontar_fonte.cs`, `v11_apontar_nucleo.cs`, `v11_apagar_erradas.cs`
- `tools/pedidos_2026-12-01/10_colisao_fantasma/AVISO_DO_ITEM11.md` (aviso para o item 10)
- `tools/pedidos_2026-12-01/11_vidros_tremendo/`: `RELATORIO.md`, `antes_web/`, `derivados_simulacao_0212.txt`, `conferencia_torres_1a_passada.txt`

`PipaVerse-Web` não foi tocado (nenhum arquivo da cópia mudou). Nenhum `.cs` foi gravado em Assets. Também:
- 0 blocos `!u!115` nas duas cenas;
- ProjectSettings sem mudança;
- 0 `error CS` no Editor.log.

Não fiz commit.
