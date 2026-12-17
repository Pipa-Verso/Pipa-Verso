# Cidade por setores — desenho (etapa 3 do plano de otimização, 04/11/2026)

Autor: agente C "setores". Base: cópia `D:\Pipa Verse\PipaVerse-Web` (a da build). Nada disso roda no projeto principal
nStatus: Proposto (desenho técnico de pipeline; não é ADR de jogo — o coordenador decide se vira ADR).
do editor: lá não existem células (o pipeline da build é que cria), e `StreamingSetores` não faz nada sem células.

## 1. Problema medido

- A ReeloCity tem cerca de 98 mil MeshRenderers (81 mil são submalhas de .glb) e 1.611 materiais.
- A build usa 4 a 5 GB de RAM, a CPU leva 25 a 37 ms por quadro andando e são de 6 a 20 mil desenhos por quadro.
- Da posição inicial, 92% dos cerca de 5.200 objetos desenhados estão a menos de 250 m.
- Protótipo v1 (cor média por vértice, sem simplificar): 115 células, desenhos −37%, CPU quase igual, 16,8 M triângulos
  distantes. De longe as torres viraram **blocos claros lisos**, o que foi reprovado pela lei "nada com cara de lego".

## 2. Três camadas

| Camada | O que é | Onde fica | Quando aparece |
|---|---|---|---|
| **Núcleo** | Cena `ReeloCity`: chão e **todos os colisores**, scripts, portas, lojas, missões, NPCs, trânsito, UI, áudio, objetos de rua, postes, carros parados, água | sempre carregada | sempre |
| **Detalhe do setor** | Cenário VISUAL parado (MeshFilter + MeshRenderer + LODGroup, sem colisor e sem script), em cenas aditivas `Setor_a_b` de 200 × 200 m (Addressables, grupo `SetoresCidade`, um bundle por cena) | `Assets/WebGerado/Setores/Cenas` | carregada a menos de RaioEntra + 80 m e descarregada além de RaioSai + 160 m |
| **Versão distante (HLOD)** | Uma malha por célula de 100 m com textura (atlas da cidade), ~12 mil triângulos, 1 desenho | núcleo (`SetoresCidade/Setor_x_y`) | quando a célula está longe **ou** a cena do setor dela ainda não carregou |

Os raios de troca por qualidade (Baixa/Média/Alta) são 110/140, 160/200 e 210/260 m (entra/sai), com antecipação de 2,5 s
pela velocidade (de bike o setor carrega antes de chegar).

## 3. Versão distante com textura (`tools/web/WebSetores.cs`, `Shaders/SetorDistante.shader`)

1. Entrada: o LOD mais simples de cada objeto parado da célula (o `WebLod` gera LOD2 = 20%). Ficam de fora:
   - objetos menores que 3 m;
   - peças soltas menores que 1 m;
   - a camada CorteWeb e os fios (a câmera já corta essas coisas a 50 m);
   - objetos com mais de 160 m, como o chão da cidade inteira. Esses ficam sempre com o detalhe. Antes, um chão de 2 km virava
     a versão distante de uma única célula, e o chão todo mudava de cor.
2. **Atlas único da cidade** (4096², PNG importado com mip e compressão de plataforma). Cada combinação (textura de cor, cor
   do material, recorte) vira um **ladrilho** de 128 px (ou 64 px se forem mais de 1.024). A borda de 8 px continua a
   repetição da textura. O ladrilho já leva a textura × a cor do material.
3. A malha da célula é juntada com a UV original, que repete e já tem o `_ST` do material, e com uma submalha por ladrilho.
   - **Objetos leves** (≤ 4.000 triângulos no LOD mais simples) entram **inteiros**.
   - **Objetos pesados** passam pelo `WebSetoresHlod.cs`, que **solda pela posição** (2 mm), simplifica sem atributos
     (`UnityMeshSimplifier`) e depois **refaz a UV**: cada triângulo novo projeta os 3 cantos no mapeamento afim do triângulo
     original mais perto, e por isso a textura não fica espremida. A normal é refeita com quina dura acima de 50°, o que mantém
     o prédio com arestas e as curvas suaves.
   - Cada vértice leva o retângulo do ladrilho (UV1) e a cor média dele (cor do vértice).
   - Lição medida em 04/11: as malhas .glb vêm com cada face solta. Com smart link, o simplificador travava (148 mil → 91 mil
     triângulos). Com as bordas livres, as faces planas soltas **sumiam** (casas sem parede, viaduto e mural sumidos). Com as
     bordas presas, não reduzia nada. O gerador de LOD do próprio Unity (`MeshLodUtility.GenerateMeshLods`) **derrubou o
     Editor** com a malha da célula, então não deve ser usado.
4. Shader: `frac(uv)` dentro do ladrilho, com mip calculado da UV contínua (sem costura). Quando o mip passa da borda
   (`_MaxLod`), ele vai suave para a cor média do ladrilho, e assim nada cintila. Na folhagem com recorte, de longe a cobertura
   média vira pontilhado. A luz é sol + ambiente + névoa, sem sombra.
5. O resultado é 1 material, 1 textura e 1 desenho por célula (o SRP Batcher junta todos).

## 4. Cenas de setor (`tools/web/WebSetoresCenas.cs`, runtime `Mundo/CenasSetores.cs`, `SetorConteudo.cs`)

Roda depois do `WebSetores.Gerar`, na mesma sessão.

- **O que sai do núcleo:** subárvores só com Transform/MeshFilter/MeshRenderer/LODGroup, estáticas, que nenhum script da cena
  referencia (campo serializado) e cujo nome não está na lista do núcleo (veja §5). Quando há colisor, o colisor é copiado
  para um objeto `_colisor` na mesma posição, camada, tag e flags de estático, e esse objeto **fica no núcleo**. O visual vai
  para a cena. Prefab é desfeito na memória da build.
- **Referências entre cenas:** o Unity não grava. Por isso cada cena de setor tem um `SetorConteudo` que lista os renderers por
  célula. No `OnEnable` ele os entrega ao `SetorCidade` da célula (`AdicionarDetalhe`), e no `OnDisable` eles são retirados.
  O `SetorCidade.detalhe` do núcleo guarda só o que ficou no núcleo.
- **Carga:** `CenasSetores.Carregar` usa `Addressables.LoadSceneAsync(Additive)` com um handle por cena, uma operação por vez.
  A descarga usa o mesmo handle (`UnloadSceneAsync`) e é feita uma vez. Se a descarga for pedida durante a carga, ela fica
  para o fim da carga. Se a carga falhar, a célula fica na versão distante, que é sempre segura.
- **Chão antes de pisar:** colisões nunca saem do núcleo. Para teleporte ou saída de interior:
  `StreamingSetores.Fixar(dono, destino, raio)` e esperar `StreamingSetores.ProntoEm(destino)`.
- **Pinos:** pipa no ar, destino do GPS e disputa ativa usam `Fixar` (o pino é renovado enquanto vale). Na divisa de setores,
  o pino com raio = alcance máximo da linha mantém os dois lados.
- **IDs e save:** as cenas de setor não têm script nem estado. Missões, lojas, NPCs e itens continuam no núcleo, com os IDs
  de sempre, e o save não muda.

## 5. Sistemas que pegam o cenário na partida e como cada um se adapta

O levantamento foi feito no código em 04/11. A regra geral: o que algum script procura **fica no núcleo** (lista `Nucleo` no
`WebSetoresCenas`) e os demais ganham um gancho em `StreamingSetores.Registrar(SetorConteudo, entrou)`.

| Sistema | O que faz na partida | Adaptação |
|---|---|---|
| `GTA4/Mundo/ChuvaChao.cs:51,65-78,133` | Lista de ~5 mil renderers de chão/telhado com o material molhado | Gancho: ao entrar um setor, registrar os renderers dele (e aplicar o estado atual da chuva); ao sair, tirar. Chão de rua/calçada costuma ter colisor, mas o **visual** dele vai para o setor. |
| `Mundo/CortePorTamanho.cs:19-41` | LODGroup de 1 nível nos MeshRenderers sem LOD (AfterSceneLoad, uma vez) | Na build, o `WebLod` já dá LOD a quase tudo. Para o resto: aplicar o mesmo corte **no pipeline** (antes de mover) ou no gancho de entrada do setor. |
| `JogoDemo.cs:300-314` (`SombrasPequenas`) | Desliga a sombra dos MeshRenderers < 1,5 m e guarda a lista | Fazer **no pipeline** (`shadowCastingMode` gravado na cena do setor), ou no gancho de entrada conforme a qualidade atual. |
| `GTA4/Camera/ColisaoCamera.cs:68-77` | Registra colisores finos como atravessáveis | Não muda: os colisores ficam no núcleo. O `_colisor` precisa manter o nome-base (mantém) e o material é lido do Renderer: **passar a ler pelo nome ou guardar uma marca no `_colisor`**. |
| `Trafego/TrafegoCidade.cs:476-718`, `ReguladorTransito.cs:35-76`, `GerenteCenarios.cs:78-96` | `carro_*`: move até o meio-fio, desliga, põe colisor, guarda o Transform | `carro_*` fica no núcleo (lista). |
| `Trafego/TrafegoCidade.cs:1138` (`DoMapa`) | Colisor é do mapa se `root.name == "ReeloCityBairros"` | Não muda (o `_colisor` fica sob a mesma raiz). |
| `Mundo/CicloDiaNoite.cs:291-370` | Postes e lâmpadas por bounds; caixas dos `Interior_*` | `Poste*` e `Interior_*` ficam no núcleo. |
| `Mundo/LugaresCidade.cs:32-99`, `AbrigosChuva.cs`, `ChuvaGotas.cs` | Bancos, portas, vitrines, barracas, toldos e marquises por nome e bounds | Esses nomes ficam no núcleo. Toldos e marquises têm colisor, que já fica. |
| `GTA4/Mundo/InstaladorObjetosRua.cs:26-70` | Põe física nos objetos de rua por nome em Play | Os nomes de objetos de rua ficam no núcleo (lista). **Conferir** se a lista cobre todos os nomes do instalador. |
| `Jogo.cs:203-208` (biruta), `Basquete/QuadraBasquete.cs:45-75`, `FutebolPES/PeladaPES.cs:111-157`, `JogoTrabalhoPipa.cs:480-495`, `JogoPrologo.cs`/`JogoCapitulo2Resenha.cs` (caminhos `ReeloCityBairros/...`) | Objetos únicos achados por nome ou caminho | Ficam no núcleo (lista: Biruta, Quadra_piso, Trave_, Campinho, grama, crate_1, Cap2_, Porta). |
| `AguaMundo.cs:19-47` | Triângulos de `Lago_agua`/`Riacho_agua` | Ficam no núcleo (nome e shader Agua). |
| `Animais/AnimaisCidade.cs`, `PovoarCidade.cs`, `SorteioCalcada.cs` | Pontos por NavMesh, raycast e bounds | NavMesh e colisores ficam no núcleo. Os bounds de MeshRenderer de chão (`AnimaisCidade.cs:57-75`) devem passar a vir do colisor. |
| `AberturasInstanciadas`/`VegetacaoChao`/`FlorestaReelo` | Desenho instanciado | Têm script e ficam no núcleo. No futuro, cortar por setor. |
| `UI/FotoAerea.cs` | Minimapa | Usa a imagem pronta, sem mudança. |

## 6. Ordem de ligação no pipeline (coordenador)

Em `WebOtimizar.Windows()` (e `Android()`/Web), **depois** de `WebLod.Aplicar()` e **antes** de `BuildWindows.Gerar()`:

```
WebLod.Aplicar(); WebSetores.Aplicar();            // versão distante (salva a cena da cópia)
// fase 2, depois dos ganchos do §5: WebSetoresCenas.Aplicar();  e o build de conteúdo Addressables antes do player:
// UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent();
```

O `StreamingSetores.Nivel` precisa ser atualizado por `JogoDemo.Qualidade` (arquivo do agente A): `StreamingSetores.Nivel = q;`.

## 7. Medições (04/11/2026, cópia PipaVerse-Web, modo de edição, câmera própria 1280×720, FOV 60)

As contas são analíticas (frustum + LOD calculado como o Unity, sem o corte em runtime). "Submalhas" é o número de desenhos
antes de o GPU Resident Drawer agrupar. A geração leva 10,9 min para 111 células.

| Versão distante | Triângulos (todas as células) | Por célula (mediana / p90 / máx.) | Visual |
|---|---|---|---|
| v1 (protótipo: cor por vértice) | 16,8 M | — | blocos claros lisos (reprovada) |
| v2 (simplificador com bordas livres) | 2,36 M | 12 mil / 47 mil / 142 mil | casas sem parede, viaduto e mural sumidos (reprovada) |
| **v5 (leves inteiros + solda por posição + UV refeita)** | **6,76 M** | **32 mil / 148 mil / 373 mil** | silhueta, mural, estádio, casas e chão iguais; cor média da Vila igual (145,160,177 × 145,159,176) |

Da rua, com o olho em (4, y, 62) olhando para o Centro:

| Configuração | Células com detalhe | Objetos | Submalhas | Triângulos |
|---|---|---|---|---|
| só detalhe | 111/111 | 17.045 | 20.891 | 12,8 M |
| detalhe < 110 m + distante | 11 | 2.660 (−84%) | 3.203 (−85%) | 6,9 M (−46%) |
| < 160 m | 14 | 2.999 | 3.571 | 7,1 M |
| < 210 m | 25 | 3.562 | 4.286 | 7,6 M |

Do morro (256, 36, −250), 30 m acima das árvores: 18.217 → 412 objetos e 13,3 → 7,2 M triângulos com R110.
Do alto da Vila: 19.452 → 1.344 objetos e 13,4 → 7,3 M triângulos.

**O alvo de 10 a 15 mil triângulos por célula NÃO foi atingido.** Só 31 das 111 células ficaram até 15 mil. As células do Centro
e da Arena são feitas de prédios .glb pesados, e o simplificador para em 30 a 40% deles. Os próximos passos estão no relatório.

Fotos em `tools/web/prints/setores/` (`<vista>_<so_detalhe|R110|R160|R210>.png`, `zoom_*.png`). As medidas estão em
`medidas.txt` e o relatório por célula em `tools/web/relatorio_setores.txt`.

## 8. Versão distante v6 (agente C2, 04/11/2026 à noite) — `tools/web/WebSetoresV6.cs`, `WebSetores.GerarV6`

A v5 foi reprovada do alto por "cara de lego". Causas medidas e o que a v6 faz:

| Defeito da v5 | Causa medida | v6 |
|---|---|---|
| Prédios do Centro lisos e claros, assentos do estádio sumidos | simplificador nos .glb pesados | **pesados (LOD mais simples > 4.000 tri por LODGroup) ficam FORA das células**: sempre o original com o LODGroup dele (30.339 renderizadores, 10,2 M tri no último LOD) |
| Piso da praça e paredes claros | Triplanar usa `_MapaCor`/`_Cor`; a v5 procurava `_BaseMap`/`_BaseColor` e pintava de **branco** | textura e cor certas, UV refeita pela posição no mundo (mesma conta do `Triplanar.shader`) |
| Coberturas com outra cor | cor média lida do mip do atlas **comprimido** (bloco BC 4×4 cobre 4 ladrilhos de 32 px e mistura vizinhos: parede 184,55,30 → 88,62,35) | cor média exata, linear, no vértice (meia precisão) |
| Pontinhos ao longe | versão distante desenhava até o horizonte o que o original já cortou | **corte por objeto no shader** (UV2 = referência do LODGroup + distância de corte; `_SetorLodK` = lodBias/tan(fov/2), posto pelo `StreamingSetores`) |
| Fachadas borradas | ladrilho fixo de 112 px | ladrilho de 32 a 512 px pela densidade metros-por-UV de cada uso, para 1 px a 110 m em 1080p |
| Diferença de luz do Lit | sol+ambiente simples | calibração por ladrilho (material original × SetorDistante, 5 orientações, câmera própria fora do Play) |
| Recorte com pontilhado, névoa por vértice, duas faces | — | recorte igual ao Lit (alfa contra o corte do material), névoa por pixel, material de duas faces com luz do verso |

Medido (mesmas vistas, câmera própria, CorteWeb a 50 m; "dif" = % de pixels com diferença > 12/255 contra o só-detalhe):

| Vista R110 | dif v5 | dif v6 | objetos (só detalhe → v5 → v6) | submalhas |
|---|---|---|---|---|
| rua | 0,23% | 0,07% | 17.045 → 2.660 → 10.460 | 20.891 → 3.203 → 11.385 |
| morro | 3,15% | 1,71% | 18.217 → 412 → 7.437 | 25.645 → 817 → 9.448 |
| alto da Vila | 8,70% | 2,81% | 19.452 → 1.344 → 8.322 | 26.923 → 1.863 → 10.497 |

Malhas: v5 = 10,2 M vértices × 64 B ≈ **700 MB de GPU**; v6 = 10,0 M × 52 B ≈ **570 MB**. Os dois números são altos demais para a meta de 4 GB. Triângulos v6: 7,16 M (mediana 38 mil/célula, p90 150 mil, máx 500 mil). Nas vistas, a análise sem o corte do shader dá o mesmo do só-detalhe.

Cenas de setor (`Dividir(false)`, v6): 28 cenas, 11.249 subárvores e 20.004 renderizadores movidos. Medido: 0 colisores e 0 scripts nas cenas. Ficaram 40.120 renderizadores no núcleo (o motivo de cada um está no relatório). Memória exclusiva que sai ao descarregar: 1.106 MB (tamanho no editor), quase toda do Setor_0_0. Compartilhada entre setores: 3.695 MB.

## 9. Streaming de verdade em anéis (agente QQ, 06/11/2026)

Ordem do Eduardo: "carregar 50 metros da cidade apenas no campo de visão do jogador". Esta parte troca o desenho do §2/§4.

**Medido antes** (`tools/agentes_2026-11-06/QQ_streaming/medicoes/diag_nucleo.txt`):
- O detalhe das células era só 159 MB de malhas.
- Os PESADOS (o LOD mais simples com mais de 1.000 triângulos) nunca entravam em célula e ficavam sempre na memória: 46,7 mil renderizadores, 1.142 MB de malhas e 312 MB de texturas.
- MeshColliders: 23,6 mil, com 566 MB de malha.
- Na build de PC fraco, o processo usava 6,2–6,8 GB de memória privada (Unity alocado ~2,0 GB; "não rastreado" de driver/GPU 3,6–3,8 GB).

**Desenho:**

| Anel | O que é | Cena Addressables | Quando carrega |
|---|---|---|---|
| núcleo | dados, scripts, MalhaViaria/chão/coberturas (colisores), nomes que scripts procuram, o que tem script no pai | `ReeloCity` (Addressables, grupo CidadeNucleo) | sempre |
| 0 perto | detalhe + colisores de UMA célula de 50 m | `Perto_x_y` | célula do jogador e vizinhas (caixa < 50 m) + campo de visão aberto em 25°, até 50/60/75 m |
| 1 médio | cópia do LOD mais simples que o próprio modelo já tem, sem colisor e sem sombra, com o mesmo corte | `Medio_bx_by` (2×2 células) | até 80 m em volta + campo de visão aberto em 35°, até 120/150/170 m |
| 2 longe | versão distante da célula (atlas 4096², 1 desenho) | `Longe_bx_by` (2×2 células) | em volta até o fim da névoa (Horizonte: Baixa 220 m → névoa 207 m) |

- Cada célula mostra só o anel mais detalhado que já chegou (`SetorCidade.Atualizar`), então nada some enquanto o próximo carrega.
- A descarga acontece 4 s depois de a cena sair da regra. O bundle sai na hora, e `Resources.UnloadUnusedAssets` roda a cada 45 s sem carga em andamento.
- O jogador fica seguro no lugar enquanto a cena perto com colisores dele não chega (`StreamingSetores.SegurarJogador`).
- Assets usados por mais de uma cena ficam explícitos, sem duplicata:
  - com o núcleo → `CidadeCompartilhado`;
  - só entre setores → `SetoresCompartilhados`, um bundle por conjunto de cenas (rótulo `sset_<hash>`).
- Quem escuta `sceneLoaded` ignora as cenas de setor (`CenasSetores.EhSetor`).
- Ganchos de entrada: ChuvaChao, sombras pequenas, corte da máquina fraca e CAM-04 (`ColisaoCamera.Registrar/Remover` pela `ColisorSetor`).

**Pipeline** (`WebOtimizar.Windows`):
1. `RestaurarCena`.
2. Passos de sempre até o `WebLod`.
3. `PESADO = ∞`, `CELULA = 50`, `REF_DIST = 150`.
4. `WebSetoresCenas.Planejar` (as subárvores que vão; sobe sempre até o dono do LODGroup).
5. `GerarV6(false)` (a versão distante usa o centro da subárvore).
6. `Dividir(true)`.
7. `BuildWindows.CidadeEnderecavel = true`, que tira a ReeloCity das cenas do build.

`WebOtimizar.WindowsSoSetores` repete só os passos 3 a 7 sobre a cena já processada.

Os números depois estão no relatório do agente QQ e em `tools/agentes_2026-11-06/QQ_streaming/medicoes/`.
