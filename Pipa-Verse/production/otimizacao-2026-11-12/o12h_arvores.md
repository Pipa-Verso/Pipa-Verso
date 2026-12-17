# O12H: árvores e plantas mais leves (12–13/11/2026)

Pedido aprovado pelo Eduardo em 12/11 ("Pode prosseguir com as árvores mais leves, a troca vale sim para low poly todos os PCs").
Aplicado no Assets em 13/11, com o editor fora do Play: compilação com 0 erros, refresh feito e o código novo confirmado no editor
(`cheia=55 limitePlanta=15000`). Foi medido no Play por setores com o save de teste.
**Falta a aprovação visual do Eduardo** (imagens lado a lado abaixo).

## O que mudou (só código; a cena ReeloCity.unity NÃO foi gravada por mim)
1. **`Assets/PipaVerse/Scripts/FlorestaReelo.cs`**
   - `DistanciaCheia = 55 m`: a árvore cheia (~3,5 mil tri) só aparece até 55 m, medida árvore a árvore.
   - De 55 m até `DistanciaImpostor` (160 m na cena) entra o `Longe` decimado que já existia (567–717 tri) e nunca era usado.
   - Depois de 160 m fica o cartão, como antes.
   - **Sub-bosque (modelos 9–11, 27.680 moitas):** nunca usa a cheia. Até 55 m vai a decimada, de 55 a 160 m vai o cartão e depois
     some, como antes. Esses modelos não têm decimada na cena; ela vem do modelo de árvore com a mesma malha e os mesmos materiais
     (9 = 4, 10 = 2, 11 = 5).
   - Sombra, colisores e distâncias da cena: sem mudança.
2. **`Assets/PipaVerse/Scripts/Mundo/PlantasInstanciadas.cs`**
   - `LimiteTriPorPlanta = 15000`: cada planta usa o primeiro nível do próprio LOD que cabe nesse limite.
   - Arbustos e vincas passam a usar o **LOD2**: Arbusto_A 9.546, Arbusto_B 11.988, Vincas 12.980–13.572 tri.
     Antes usavam o LOD0 de 101–126 mil e o LOD1 de 48–82 mil.
   - Monstera, strelitzia e dypsis: sem mudança.
   - A distância em que a planta some não mudou.
3. **Para medir:** chave `ModoAntigo` (desligada no jogo) nos dois scripts, que desenha exatamente como antes, e contadores de
   triângulos (`UltTriangulos`…). Nas plantas o contador soma todas as cópias do mesmo quadro, porque no streaming há uma cópia
   por célula.

**ANOTADO PARA O BLENDER:** nenhum LOD existente dos 2 arbustos e das 3 vincas fica na meta de 300–600 tri; o mais leve que ainda
parece a planta de perto tem 9,5–13,6 mil. O low poly novo deles tem de ser feito no Blender depois, com aprovação. O LOD0 e o LOD1
continuam carregados na memória (os dados do streaming apontam para eles).

## Medido no Play (13/11, save de teste, hora 12h, câmera em 1ª pessoa)
Antes e depois foram medidos no mesmo ponto e na mesma sessão, alternando `ModoAntigo`. Cada linha é a média de 2,5 s.
"Tela" = UnityStats.triangles, que inclui a sombra. "Árvores" = o que a FlorestaReelo mandou desenhar.

| Tomada | Tela antes → depois | Árvores antes → depois | Árvores depois (cheias / decimadas / cartões) | Quadro antes → depois (ms) |
|---|---|---|---|---|
| F1 mata, de perto (840; −200) | **30,2 M → 5,7 M** | 18,4 M → 3,2 M | 352 / 3.007 / 1.844 | 20,5 → 20,5 |
| F2 mata a 30 m (840; −150) | **35,7 M → 5,3 M** | 23,9 M → 3,3 M | 198 / 4.023 / 3.204 | 20,1 → 20,0 |
| F3 a 80 m (840; −100) | **15,9 M → 2,0 M** | 10,6 M → 1,2 M | 13 / 1.828 / 1.168 | 20,9 → 20,3 |
| F4 de longe (Campão, 840; 40) | 2,74 M → 2,68 M | 1.216 → 1.216 (só cartões) | 0 / 0 / 304 | 24,4 → 25,7 |
| F5 pior ponto da mata (840; −300) | **32,9 M → 6,1 M** | 19,7 M → 3,4 M | 362 / 3.255 / 2.565 | 22,6 → 22,2 (p95 37,0 → 33,4) |
| LN1 Laje Nova (−156; 336) | **14,4 M → 4,5 M** | 7,4 M → 0,8 M | 0 / 1.254 / 1.388 | 26,4 → 26,3 |
| LN2 (0; 0) | 3,14 M → 3,19 M | 2.300 → 2.300 (só cartões) | 0 / 0 / 575 | 27,8 → 29,7 |
| P1 praça, planta a 3 m (882; 1) | **20,3 M → 4,3 M** | 6,5 M → 0,7 M | 0 / 1.115 / 1.888 | 24,1 → 25,1 |
| P2 planta a 10 m | **25,0 M → 5,4 M** | 3,0 M → 0,3 M | 0 / 511 / 906 | 24,0 → 24,0 |
| P3 planta a 30 m | **19,4 M → 4,8 M** | 5,6 M → 0,6 M | 0 / 950 / 1.187 | 24,5 → 24,8 |

Leitura:
- **Triângulos na tela:** caem de 4 a 7 vezes onde há mata ou praça (até −30 M no pior ponto).
- **Árvores:** de 85% a 90% menos onde há mata ou praça.
- **Onde nada muda (F4, LN2):** de longe só há cartões, que já eram assim; a pequena variação é ruído.
- **Tempo de quadro no editor:** ~20–30 ms, igual antes e depois. O editor neste PC é limitado pela CPU e por outras coisas, não pelos
  triângulos. O ganho em ms aparece no PC fraco (GPU integrada), que não foi testado aqui. Não houve build.
- **Plantas, números próprios:** nas tomadas P o contador das plantas deu 0. No streaming há uma cópia do componente por célula e cada
  uma sobrescrevia o número da outra. Corrigi o contador (agora soma as cópias), mas não sobrou Play para medir de novo. A queda na
  tela da praça (20–25 M → 4–5 M) é a soma de árvores e plantas; só a parte das árvores está separada (6,5 → 0,7 M). Falta medir as
  plantas separadas (é rodar P1–P3 de novo com `o12h_medir.cs`).

## Fotos para o Eduardo (antes em cima, depois embaixo, com os números)
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-12\o12h\lado_a_lado\<tomada>_antes_depois.jpg`. As melhores para julgar o visual
  são F1_perto, F2_30m e F5_pior_mata (dentro e na beira da mata) e P1/P2/P3 (praça com vincas e arbustos). De perto ficou
  visualmente igual (F1, P1).
- Fotos soltas: `tools\agentes_2026-11-12\o12h\fotos\` (1ª rodada, completa) e `fotos2\` (2ª rodada, interrompida após F2, sem o
  cartão "Clique para jogar").
- Defeitos das fotos:
  - O cartão "Clique para jogar" do editor sem foco aparece no meio das fotos da 1ª rodada. Na 2ª rodada ele é escondido (F1 e F2).
  - F3 (80 m) caiu atrás de casas, e F4 (longe) e LN2 quase não mostram mata. Para ver a mata a 80 m e de longe é preciso outro ponto
    de vista.

## Cuidados
- Cópias de antes: `tools/agentes_2026-11-12/o12h_antes/` (FlorestaReelo.cs, PlantasInstanciadas.cs).
- Save do Eduardo: copiado para `o12h/save_eduardo/`; testei com o save de teste e `sem_gravar`; devolvido e conferido com `cmp`
  (md5 5e2f9d401ff689a8586e90df1911060b).
- Play parado e trava solta.
- ReeloCity.unity: não gravei. Ela aparece como modificada no git por mudanças anteriores de outros agentes.

## O que falta
1. A aprovação visual do Eduardo pelas imagens lado a lado.
2. Medir os triângulos só das plantas (P1–P3) com o contador corrigido.
3. Fotos a 80 m e de longe de um ponto com a mata à vista.
4. O low poly dos arbustos e das vincas no Blender (meta 300–600 tri).
5. Opcional, se ele quiser mais leve: pôr o cartão a ~100 m (hoje são 160 m).

---

## Parte 2 (13/11): low poly dos arbustos e das vincas no Blender — AGUARDA APROVAÇÃO
O Eduardo aprovou as árvores leves. Esta parte foi feita só no Blender 5.2, ao vivo pelo MCP (sem `-b`). O Unity não foi tocado.
Salvei e fechei o Blender ao terminar.

### Como foi feito (sem caixa crua)
- **Textura dos tufos:** saiu do próprio modelo original (LOD0). Uma câmera ortográfica encostada na copa renderiza uma fatia de
  22–35 cm de folhas, com céu branco uniforme e as folhas do fundo um pouco mais escuras. São 9 vistas por planta; ficam as 3
  laterais e a de cima com mais folha (e mais flor, nas vincas). Elas viram um atlas de 1024² (2×2) com recorte em forma de tufo e
  alfa duro (cutout). A cor das folhas é espalhada no fundo transparente para não sair borda marrom no mipmap.
- **Arbustos:** cartões de tufo na casca da copa, achados por raios contra o original. Há um anel de cartões embaixo (a copa desce
  até o chão), alguns cartões internos para dar volume e 4–5 galhos de 5 lados com a casca original (Bark012).
  - O topo não passa da copa do original.
  - Nada entra no chão.
  - As normais das folhas apontam para fora do volume, para a luz ficar macia.
- **Vincas:** são abertas, com galhos floridos e vãos. O tufo foi posto onde estão os galhos floridos de verdade (k-médias nas faces
  do original). Em cada ponto vai um par cruzado de cartões: um em pé, que se vê de lado, e um deitado, que se vê de cima.

### Triângulos
| Planta | Original LOD0 | No jogo hoje (LOD2, o12h parte 1) | **Low poly novo** |
|---|---:|---:|---:|
| Arbusto_A | 100.992 | 9.546 | **356** |
| Arbusto_B | 126.048 | 11.988 | **442** |
| Vinca_vermelha | 111.818 | 12.980 | **300** |
| Vinca_rosa | 112.450 | 13.066 | **300** |
| Vinca_branca | 116.554 | 13.572 | **300** |

Todas ficam dentro da meta de 300–600 tri. Os .glb exportados têm 1,5–3,4 MB (os originais têm 9–11 MB), com a textura dentro.

### Arquivos
- Arquivo de aprovação: `Cenario_LowPoly/LowPoly_Arbustos_Vincas_APROVAR_2026-11-13.blend`. Os originais (LOD0) estão em y = 0 e
  o novo ao lado, em y = 4.
- Fotos antigo × novo, de perto e a 8 m, com triângulos: `tools/agentes_2026-11-12/o12h/fotos_lowpoly/<planta>_antigo_x_novo.jpg`
  e a folha com as 5 plantas, `FOLHA_arbustos.jpg`.
- Exportados, FORA do Assets: `tools/agentes_2026-11-12/o12h/exportar/<planta>_LowPoly.glb`, com material de folha cutout de 2 lados
  e um 2º material de casca nos arbustos.
- Texturas: `tools/agentes_2026-11-12/o12h/lowpoly_tex/<planta>_folhas.png`. Os recortes brutos ficam em `lowpoly_tex/brutos/`.
- Scripts para refazer:
  - No Blender: `lowpoly_recortes.py`, `lowpoly_construir.py` e `lowpoly_fotos.py`.
  - Fora dele: `atlas_folhas.py` e `montar_lowpoly.py`.

### Pontos fracos (para o Eduardo julgar)
- **De perto:** o original tem folhas soltas; o novo é feito de tufos chapados. Nos cartões vistos de lado aparecem algumas "riscas"
  (cartão de quina). Nos arbustos aparecem manchas mais escuras, que são sombras dos cartões.
- **Vincas a 8 m:** ficam um pouco mais escuras e com menos brilho de flor que o original.
- **Silhueta e cores:** batem com o original.

### Falta
1. A aprovação do Eduardo.
2. Depois do "aprovado", levar ao Unity com a trava livre. A proposta é trocar, no `PlantasInstanciadas`, o nível usado de perto pelo
   low poly, com material cutout de 2 lados, e conferir no Play.

---

## Parte 3 (13/11): low poly dos arbustos/vincas INTEGRADO no Unity (fora do Play) — aprovado pelo Eduardo
Feito com a trava e fora do Play. A cena ReeloCity.unity **não foi gravada** (md5 continua c6f950439f87b9a24021a0d9664ed900).
compilar.py: 0 erros; refresh feito. Trava solta.

### Como ficou (por código + Resources, sem mexer na cena)
- **`Assets/PipaVerse/Cenario/PlantasPraca/LowPoly/`**:
  - os 5 `<planta>_LowPoly.glb`, só malha: tirei as texturas embutidas com `glb_sem_textura.py`; o .glb ficou com 22–33 KB;
  - `<planta>_LowPoly_malha.asset`: folhas (submalha 0) + casca (1) numa malha só. As normais das folhas apontam "para fora e para
    cima", nenhuma para baixo;
  - `<planta>_folhas.png`: atlas 1024, comprimido, com mips e streaming de mip. Cada textura foi ajustada uma por uma;
  - `<planta>_LP_folhas.mat`: cópia do `Arbusto_folha.mat` (URP/Lit, cutout, 2 lados), com o atlas e sem normal map. A casca usa o
    `Arbusto_casca.mat` original.
- **`Assets/PipaVerse/Resources/PlantasLowPoly.asset`** (novo `Scripts/Mundo/PlantasLowPolyLista.cs`, ScriptableObject): liga o nome
  do tipo à malha e aos materiais.
- **`Scripts/Mundo/PlantasInstanciadas.cs`:**
  - Se o tipo tem low poly e 2 níveis ou mais, o low poly entra no lugar de TODOS os níveis menos o último. O último é o cartão de
    8 tri, que continua só de longe.
  - A distância em que a planta some não mudou.
  - Vale também nas cópias por célula do streaming: a cópia "médio" só tem o cartão e fica como está.
  - No player a cópia da malha na CPU sai (UploadMeshData).
  - `ModoAntigo` desenha os níveis originais (só para medir).
- **Cópia de antes:** `tools/agentes_2026-11-12/o12h_lowpoly_antes/PlantasInstanciadas.cs`.

### Triângulos por planta de perto
| Planta | Antes (LOD2, 12/11) | Agora |
|---|---:|---:|
| Arbusto_A | 9.546 | 356 |
| Arbusto_B | 11.988 | 442 |
| Vincas | 12.980–13.572 | 300 |

No pior ponto da praça, de 50 a 100 plantas desenhadas de perto: de ~0,6–1,2 M tri para ~20–35 mil (estimativa; a medida no Play
vem depois).

### Fotos fora do Play
Câmera temporária HideAndDontSave + RenderTexture, destruídas; a cena não ficou suja. São de 1 arbusto (Arbusto_A a 3 m e a 8 m) e
1 vinca (vermelha a 2 m e a 8 m) na praça (885; 1). Antes = níveis originais, depois = low poly.
Arquivos: `tools/agentes_2026-11-12/o12h/fotos_lowpoly_unity/<tomada>_antes_depois.jpg` (antes em cima).
- **Arbusto:** forma e cor parecidas.
- **Vinca no Unity:** aparece com mais flor do que o original, porque os tufos escolhidos são os de mais flor. As folhas, viradas para
  cima, ficam quase da cor da grama ao sol. Há uma franja vermelha fina na borda das folhas (compressão/mipmap do recorte).
- **Lado na sombra da árvore:** fica quase preto, igual ao original na mesma luz do editor.
- Se o Eduardo achar a vinca florida demais, dá para refazer o atlas com tufos de menos flor, sem mexer em malha nem em código.

### Falta
1. A prova no Play (triângulos/tempo e fotos) depois que os setores forem gerados de novo. O coordenador chama.
2. Os setores gerados (Gerado/Cidade) usam o mesmo componente e o mesmo Resources, então pegam o low poly sem mudança. É só gerar.
