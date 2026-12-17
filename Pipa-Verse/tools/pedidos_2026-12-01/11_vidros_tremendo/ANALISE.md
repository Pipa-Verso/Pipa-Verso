# Item 11: vidros dos prédios tremendo + regressões nas compilações (análise, 01/12/2026, agente L11)

Fase **só de leitura**. Não abri o Unity nem o Blender e não mexi em nada fora desta pasta.

## 1. O pedido

O vídeo é `C:\Users\Usuário\Desktop\Vidros dos prédios tremendo.mp4`. A frase do Eduardo:

> "Olha os videos dos prédios, eu já tinha te mandado arrumar isso algumas correções anteriores, voce arrumou, ai agora voltou de novo,
> tu ta misturando coisa antiga com coisa nova nas compilações ai por isso que ta cheio de coisa que já tinha sido corrigida voltando
> errado de novo, porra cara organiza isso, o que tava errado nunca mais pode entrar em uma compilação, as correções precisam ficar
> fixadas, o que ta errado nunca mais entra, isso é lei, não podem haver regressões nunca."

O pedido tem duas partes:
- **(a)** acabar com os vidros tremendo;
- **(b)** acabar com a mistura de coisa velha com coisa nova nas compilações (LEI: nenhuma regressão).

## 2. O que aparece no vídeo

- **Arquivo:** 9,2 s, 1920×1080, 60 fps, build b20, Centro Reelo, de skate.
- **Quadros:**
  - `quadros/q_0001.jpg` a `q_0018.jpg` (2 por segundo; q_N = (N−1)/2 s).
  - Análise quadro a quadro a 60 fps: `cintilar/` (scripts `cintilar.py` e `tira.py`).
- **Onde ele está:**
  - O HUD mostra "Centro Reelo / Torre T11 (elevador)" e "Avenida Céu Aberto" (q_0016, q_0018).
  - A zona `torre_T11` em `Resources/GTA4/zonas_nome_area.json` fica em (361; 292).
- **O que pisca:** `cintilar/vitrine_6.5.png` mostra 8 quadros seguidos a partir de 6,5 s.
  - As **duas vitrines claras do térreo do prédio cinza** em frente trocam, a cada quadro, entre o vidro (azul-claro) e a parede cinza atrás. Formam manchas e listras serrilhadas que mudam de lugar.
  - É z-fighting puro: duas superfícies quase no mesmo plano.
  - O mesmo aparece de 4,6 s a 8 s (`cintilar/geral_4.6.png`).
- **O que não pisca:**
  - os vidros das janelas dos andares;
  - o prédio da esquerda com vitrines escuras (`cintilar/esq_2.2.png`: brilho 65,0–65,1 em 6 quadros);
  - os prédios do fundo.

## 3. A causa da parte (a)

### 3.1 A correção anterior (T18, 19/11, commit `af6462993`)

- **Material:**
  - `production/pedidos-2026-11-19/t18_vidros_predios/RELATORIO.md`
  - `tools/pedidos_2026-11-19/t18_vidros_predios/`
  - vídeo daquela vez: "Textura dos vidros dos prédios bugada.mp4"
- **O que foi corrigido:**
  - **5 Predio_Q** (Q15_044, Q21_045, Q9_013, Q4_015, Q7_024): tirada a parede atrás das vitrines, em `Quadra_21/9/4/7.asset` e `Predio_Q15_044_Corpo.043_rodas.asset`.
  - **82 low poly LOD1:** atlas de 1 cm para 15 cm da parede (`lod1_vidros.py`, `glb_sobrepostos.py`).
  - **Gerador:** `gerador_predios.py` corrigido.
- **O que NÃO foi corrigido (escrito no próprio relatório):**
  - As **12 torres** (`SM_Torre_Tn`, FBX em `Environment/Centro/Elevadores/Models/Torre_Tn.fbx`) têm "janelas a 20 mm e vitrines da galeria a 10 mm do Corpo_elev, em 23.386 m²".
  - "**Não mexi por causa da LEI** [torres ficam como estão]". Ver `feedback-torres-ficam`.

### 3.2 O prédio do vídeo é uma torre (vitrine a 10 mm, nunca corrigida)

A varredura do T18 já tirada **depois** da correção (`tools/pedidos_2026-11-19/t18_vidros_predios/perto60mm_3_11_3_11_DEPOIS.tsv`) ainda tem, em volta da Torre T11:

| Objeto (setor) | Par que se cobre | Distância | Área |
|---|---|---|---|
| SM_Torre_T11 (Perto_7_5, ~353; 275), parede **bege** | Corpo_elev × Terreo_lojas_elev [Vidro_vitrine] | **10 mm** | 215 m² |
| SM_Torre_T7 (Perto_6_7, ~334; 347), parede **cinza** | Corpo_elev × Terreo_lojas_elev [Vidro_vitrine] | **10 mm** | 92 m² |
| SM_Torre_T12 (Perto_7_6, ~407; 335), parede **cinza** | Corpo_elev × Terreo_lojas_elev [Vidro_vitrine] | **10 mm** | 31 m² |
| T11 / T7 / T12 | Corpo_elev × Janelas_elev [Vidro_janela] | 20 mm | 2417 / 2070 / 1344 m² |

**Quem é o prédio:**
- Ele está na zona da T11 e olha para um prédio **cinza** do outro lado da avenida. Esse prédio tem duas vitrines e uma porta pequena no meio.
- A Torre_T11.fbx tem `Terreo_lojas_elev`, `Vidro_vitrine`, `MAT_Loja_Vidro` e `T11_Porta_Vidro_0/1`.
- Isso bate com uma torre cinza vizinha: **T7 ou T12, as duas a ~60 m da T11**. A T11 em si é bege.
- As janelas a 20 mm quase não piscam a essa distância. As vitrines a 10 mm piscam, e é exatamente o que o vídeo mostra.

**Conclusão (a):**
- O vidro que treme no vídeo **não é o que o T18 corrigiu**. É o caso que o T18 mediu, deixou de fora por causa da LEI das torres e deixou anotado como pendente.
- O que o T18 corrigiu **está presente na cópia da build**. Conferi:
  - `comparar_glb.py`: os 168 .glb low poly da cópia têm a geometria de hoje (0 com a de antes do T18).
  - `malhaglb_velha.py`: as 516 cópias `WebGerado/MalhaGlb` desses .glb têm a geometria de hoje ou não foram afetadas (0 de antes do T18).
  - `Quadra_9/21/4/7.asset` da cópia têm o tamanho do original cortado. A única diferença é `m_IsReadable: 0` (`diff`).
  - `Predio_Q15_044_Corpo.043_rodas.asset`: md5 igual nos dois.
- Para o Eduardo, porém, é o mesmo defeito ("vidro do prédio piscando") de volta. A promessa "vidros corrigidos" foi entregue incompleta e sem dizer a ele que as torres ficavam de fora.

**Ressalva:**
- Não rodei a varredura de novo (precisaria do Unity).
- A identificação exata (T7 ou T12) sai do mapa/posição. A confirmação final é uma foto parada no Play, com ordem dele.

### 3.3 O que corrigir na parte (a), sem criar nada novo

Precisa da **autorização explícita dele**, porque mexe nas torres (LEI "torres ficam como estão", 19/10 e 13/11). Proposta: o mesmo conserto do T18, que não muda a aparência.

1. Nas 12 `Torre_Tn.fbx`, tirar do `Corpo_elev` só o pedaço de parede escondido atrás de cada triângulo de `Vidro_vitrine` (10 mm) e de `Vidro_janela` (20 mm).
   - O vidro e a fachada visível ficam idênticos.
   - Ferramenta já existente: `tools/ue/rs/t18_cortar.cs`, que grava malha cortada em `.asset`, como nos Predio_Q.
   - Não reexportar FBX pelo Blender: troca nomes e IDs.
2. A cena aponta para as malhas cortadas.
3. Regerar os setores do original (`o12f_gerar_cidade.cs`) e os da cópia, que são refeitos pelo `WebOtimizar.Windows`.
4. Apagar o que for substituído, conforme a LEI. Não deixar a malha antiga referenciada em lugar nenhum.

Se ele **não** autorizar mexer nas torres, a alternativa é afastar o vidro de 10 para ≥ 60 mm só no `Terreo_lojas_elev`/`Janelas_elev`. A torre continua igual de longe, mas isso também é mexer na torre, então pede a mesma autorização.

## 4. A causa sistêmica da parte (b): por que coisa velha entra na build

**Onde procurei:**
- `tools/web/sincronizar.py`
- `tools/agentes_2026-11-12/build_o12/build20.sh` (o b20 que ele jogou)
- `D:\Pipa Verse\PipaVerse-Web\Assets\WebOtimizar\Editor\*.cs` (WebOtimizar.Windows, WebLod, WebCirurgia, WebMalhas, WebGlbNaoLegivelCenas, WebSetoresCenas)
- `PipaVerse-Web\Assets\WebGerado\*` e `web_origem.json`
- git log
- comparação por md5 e por geometria entre o original e a cópia

O b20 segue esta cadeia:
1. `build20.sh` copia o original para a cópia (`sincronizar.py`).
2. Devolve o ProjectSettings da cópia.
3. `WebOtimizar.Windows`:
   - RestaurarCena
   - ReimportarGltf → Texturas → … → WebMalhasIguais → **WebCirurgia → WebCorte → WebLod**
   - WebTexturasGpu (**WebGlbNaoLegivelCenas**)
   - setores
   - BuildWindows.Gerar

Há **quatro portas** por onde estado velho entra.

### 4.1 Os caches de malha gerada reaproveitam a versão velha (causa principal, provada)

O WebLod, o WebCirurgia, o WebMalhas e o WebGlbNaoLegivelCenas fazem todos a mesma coisa:

```csharp
// WebLod.cs:44 e :59 (cópia)
static string Destino(Mesh m, float q) => $"{Pasta}/{GUID(fonte)}_{nome}_{triângulos}_q{q}.asset";
var ja = AssetDatabase.LoadAssetAtPath<Mesh>(Destino(p.m, p.q));
if (ja != null) prontos[...] = ja;   // JÁ EXISTE → usa a velha, não refaz
// WebCirurgia.cs:114/125: mesma chave guid_nome_triângulos
// WebMalhas.cs:255/288/620 e WebGlbNaoLegivelCenas.cs:101: "if (copia == null) cria" (senão usa a que está lá)
```

**Por que isso faz a correção voltar:**
- A chave é **GUID + nome + número de triângulos**. Não leva em conta o conteúdo.
- As correções feitas "sem quebrar referências" mantêm de propósito o mesmo GUID, o mesmo nome e os mesmos triângulos. Exemplos: o T18 "só desloca as faces, o Unity mantém os IDs"; os recortes do T03b.
- Mas essas correções mudam os vértices. O passo então encontra a malha simplificada **feita antes da correção** e a coloca na build.
- A pasta `Assets/WebGerado` **nunca é limpa**: o `sincronizar.py` (linha `if rel.startswith(('Assets/WebOtimizar', 'Assets/WebGerado', ...)): continue`) pula a pasta de propósito na limpeza.

**Prova medida** (`cache_velho.py` → `cache_velho_resultado.txt`): malhas geradas na cópia que são **mais velhas que a fonte** no original, ou seja, a fonte foi corrigida depois e a gerada não foi refeita.

| Pasta da cópia | Geradas (fonte achada) | Mais velhas que a fonte | Exemplos |
|---|---|---|---|
| WebGerado/Lod | 2467 | **56** | Fachada_G131.glb (fonte 26/11, gerada 05/11; 24 arquivos); Caminhos.asset e Vila_Patamares_pedra.asset (fonte 12/11, gerada 05/11); Vila_Casas.asset, LN_Predios.asset, Casa_G*_Pedras (fonte 26/11, gerada 05–06/11); **Preenchimento_frestas_t18.asset (fonte 01/12 10:02, gerada 07/11)** |
| WebGerado/Cirurgia | 347 | **31** | 26 pipas FonteGlb (fonte 11/11, gerada 28/10); Digo2_cabeca (fonte 12/11, gerada 31/10); Preenchimento_frestas_t18 (fonte 01/12, gerada 27/11) |
| WebGerado/MalhaGlb | 7126 | **65** | Praca_Casa2_LP.glb e Fachada_G131.glb (fonte 26/11 17:17, gerada 26/11 13:06, *antes* do T03b do mesmo dia); Vila_Casa2.glb (gerada 06/11) |
| WebGerado/MalhasSetor | 15573 | **134** | Fachada_G131.glb (119, gerada 07/11); Vila_Casa2.glb (14) |

**Chave velha que bate com a malha de hoje** (`chave_lod.py`):
- Na Fachada_G131.glb, corrigida no T03b de 26/11, as malhas `Text.001` (608 tri) e `Portao_Ondulado.001` (1348 tri) **ainda têm a mesma chave**.
- Por isso o WebLod usa `Lod/…_Text.001_608_q50.asset` e `…_Portao_Ondulado.001_1348_q20/q50.asset`, de **05/11**.
- Ou seja: a build mostra de longe a versão de 05/11.
- Quando a correção muda a contagem de triângulos, a chave muda e a gerada é refeita. Exemplo: `Predio_Q15_044_Corpo.043_rodas`, de 3120 para 3459 tri, refeito em 26/11. O arquivo velho continua lá como lixo.
- Por isso umas correções "pegam" e outras "voltam". Isso explica a impressão dele: "cheio de coisa que já tinha sido corrigida voltando".
- **Risco direto no lote de hoje:** `Preenchimento_frestas_t18.asset` foi mexido hoje às 10:02, mas a Lod dele é de 07/11. Isso cai nos itens "buracos no chão" e "colisões invisíveis".

### 4.2 ProjectSettings da cópia guardado e devolvido inteiro

- `build20.sh` copia `PipaVerse-Web/ProjectSettings` para `b20_projectsettings_web`, sincroniza e depois `cp -rp "$PSB"/. "$W/ProjectSettings/"`. Do original só entra o `NavMeshAreas.asset`.
- O log imprime "config própria da cópia mantida: X" e segue em frente.
- **Hoje diferem:**
  - EditorBuildSettings
  - ProjectSettings (símbolos, D3D11, ícone)
  - **QualitySettings** (sombras 0 no original × 1–2 na cópia, nos níveis 118–277)
  - TagManager
  - VersionControlSettings
- Toda correção feita no ProjectSettings/Quality/Tags do original **nunca chega à build**, a não ser que alguém a reaplique à mão na cópia. Exemplo já acontecido: o ícone, que precisou de `aplicar.py --web`.
- O **TagManager diferente** é perigoso: camadas com nomes trocados mudam o corte por camada e a colisão.

### 4.3 Código do pipeline de build só na cópia, sem versão

- `PipaVerse-Web/Assets/WebOtimizar/Editor/*.cs` é o código que monta a build. Ele **não está no repositório do jogo**: a cópia fica em `D:\Pipa Verse`, cujo git é o do site.
- O espelho `tools/web/*.cs` está **desatualizado**: WebCirurgia, WebLod, WebMalhas, WebOtimizar e WebReporColisorChao **diferem**; PrintReport.cs só existe na cópia.
- Hoje mesmo o WebLod da cópia ganhou correções de "01/12 (bug 6/bug 8)" que não existem no versionado.
- Se a cópia for refeita ou o arquivo voltar, a correção do pipeline some sem deixar rastro.

### 4.4 Arquivos que o sincronizar.py não apaga ou não recopia

- **Pastas excluídas de propósito da limpeza:** `Assets/WebOtimizar`, `Assets/WebGerado` (tudo), prefabs `PipaRealista/*_LOD*`/`_Montagem`. O b20 tirou à mão as pipas apagadas no original. Ficam lá até alguém notar.
- **Recópia decidida pelo carimbo `tamanho mtime` do ORIGINAL, guardado em `web_origem.json`, e não pelo conteúdo da cópia.**
  - Se um passo do Unity reescreve o arquivo na cópia, ele não volta ao original enquanto o original não mudar.
  - Exemplo: o `m_IsReadable: 0` gravado nos `Quadra_*.asset` em 26/11. O registro diz que está igual e o arquivo fica.
  - Hoje isso é intencional (otimização), mas significa que a cópia pode guardar uma versão alterada de qualquer fonte, e nada confere.
- **Dependências:** a lista vem de `dependencias.txt` (feita por `web_medir.cs`). Arquivo novo fora dela só entra se cair nos remendos do script: pasta da dependência, Resources, Icone, AvatarProprio.

## 5. O mecanismo para nunca mais regredir (proposta concreta, mexendo no que já existe)

Nada de sistema paralelo novo. São mudanças nos scripts que já fazem a build.

1. **Chave de cache pelo CONTEÚDO, não pelo nome.**
   - Em `WebLod.Destino`, `WebCirurgia.Destino`, `WebMalhas.Destino` e `WebGlbNaoLegivelCenas.Arq`, incluir na chave o **hash do arquivo-fonte**: md5 do `.asset`/`.glb`/`.fbx`, ou o `AssetDatabase.GetAssetDependencyHash`.
   - Fonte corrigida = chave nova = gerada refeita. É impossível reaproveitar a malha de antes.
   - Ao fim de cada passo, **APAGAR** de `WebGerado/<pasta>` todo arquivo que nenhuma cena ou prefab usa (os órfãos de chave velha). Segue a LEI "substituído = apagado".
2. **WebGerado é derivado: nunca sobrevive entre builds com fonte diferente.**
   - Gravar em `WebGerado/fontes.json` o md5 de cada fonte usada.
   - No início do `WebOtimizar.Windows`, apagar a gerada cuja fonte mudou ou sumiu.
   - Opção mais simples e mais lenta: apagar `WebGerado/{Lod,Cirurgia,MalhaGlb,MalhasSetor,PisosCelula,PlantasCelula,ColisorSo}` antes de todo build de entrega. Custa tempo de build, nunca regressão.
3. **Lista de correções fixadas, conferida antes e depois de todo build.**
   - Arquivo `tools/web/correcoes_fixadas.tsv` (versionado), com uma linha por correção entregue: `id | data | arquivo-fonte | md5 da fonte corrigida | conferência`. Exemplo de conferência: "T18: vidro×parede < 25 mm = 0 no Centro"; "Quadra_9 sem parede atrás da vitrine".
   - **Antes de compilar**, o `build20.sh` (e os próximos) roda um conferidor que, para cada linha, exige:
     - (i) md5 da fonte no original = md5 fixado; se mudou, alguém mexeu e a correção tem de ser reconferida e a linha atualizada;
     - (ii) a cópia tem a mesma geometria do original (como `comparar_glb.py`, ignorando só `m_IsReadable` e a redução de textura);
     - (iii) nenhuma malha em `WebGerado` mais velha que a fonte (`cache_velho.py` tem de dar **0** em tudo).
   - Qualquer falha = **BUILD FALHOU**, não "atenção".
   - **Depois do build**, refazer a medida própria de cada correção, como a varredura vidro×parede do T18, nas cenas de setor da cópia, que são o que vai para o jogo.
   - Toda correção nova só é dada como entregue com a linha nessa lista.
4. **ProjectSettings: uma fonte só.**
   - As diferenças próprias da cópia (D3D11, símbolos PV_OTIMIZADO, cena da build, qualidade) viram um **aplicador versionado** que roda sobre o ProjectSettings do original a cada build. Hoje `simbolos_web()` já faz isso para os símbolos.
   - Fica proibido devolver a pasta inteira.
   - O log "config própria da cópia mantida" passa a ser uma lista fechada: diferença fora dela = build falha.
5. **Código do pipeline versionado.**
   - `tools/web/*.cs` é a fonte. O `sincronizar.py` copia de lá para `PipaVerse-Web/Assets/WebOtimizar/Editor` em todo build, ou falha se diferirem.
   - Antes disso, trazer para `tools/web` e commitar as versões atuais da cópia (WebLod, WebCirurgia, WebMalhas, WebOtimizar, WebReporColisorChao, PrintReport), que são as que geraram o b20.
6. **sincronizar.py confere o conteúdo da cópia.**
   - Para arquivo de fonte (não gerado), comparar o md5 da cópia com o esperado: o original, ou o original + a transformação conhecida.
   - Se a cópia foi alterada por fora, recopiar.
   - Apagar da cópia o que não existe no original, também dentro das exceções, a não ser o que o próprio build regenera.

## 6. Como provar

**Parte (a), depois de autorizada:**
- Varredura igual à do T18 (`perto60mm_*`), com `Vidro_vitrine`/`Vidro_janela` × `Corpo_elev` < 25 mm **= 0 m²** nas 12 torres.
- No Play por setor, com o save dele devolvido: rajada de quadros seguidos parado e andando na frente da T7, T11 e T12, de 20 a 70 m, no anel perto e no médio. Brilho da vitrine entre quadros: variação ~0, como em `t18_medidas_vitrine.txt`.
- **Na build**, o mesmo trajeto do vídeo dele: Avenida Céu Aberto, zona da T11.

**Parte (b):**
- `cache_velho.py` = 0 em Lod, Cirurgia, MalhaGlb e MalhasSetor.
- `comparar_glb.py` = 100 % igual.
- Conferidor das correções fixadas = todas OK, impresso no relatório do build.
- `diff tools/web/*.cs` × `WebOtimizar/Editor` = vazio.

## 7. Riscos e o que mais o conserto toca

- **Torres:** pedem autorização dele (LEI). Também mexem no elevador e no interior (T11_Recepcao, Moveis): o corte é só na parede escondida atrás do vidro. Antes de cortar, conferir o material `Vidro_vitrine`/`MAT_Loja_Vidro` da torre: se for transparente, sem a parede atrás aparece o vão vazio. Nesse caso a opção certa é afastar o vidro (≥ 60 mm) em vez de cortar. Nos Predio_Q do T18 o corte passou sem problema.
- **Chave por hash / apagar WebGerado:** o primeiro build depois disso refaz as simplificações. O WebLod tem um limite de 120 s por malha; a malha que estourar fica original (mais pesada, não errada). O tempo de build cresce. Lembrar a LEI da memória e o vigia.
- **ProjectSettings:** juntar os dois pode mudar sombras e qualidade na build. As diferenças atuais têm de ser listadas e aprovadas uma a uma.
- **Itens 3 (buracos) e 10 (colisões) do lote:** dependem da mesma causa (4.1: `Preenchimento_frestas_t18` com Lod/Cirurgia mais velhas que a fonte). Consertar a parte (b) antes de compilar qualquer correção do lote.

## Arquivos desta análise

- `quadros/` (2 por segundo) e `cintilar/` (mapas e tiras a 60 fps)
- `extrair.py`, `cintilar.py`, `tira.py`
- `comparar_glb.py` (cópia × original × antes do T18)
- `malhaglb_velha.py` + `malhaglb_velha_resultado.txt`
- `cache_velho.py` + `cache_velho_resultado.txt`
- `chave_lod.py`
- `chave_asset.py` (lento, interrompido: não usei o resultado)

Todos só leem.
