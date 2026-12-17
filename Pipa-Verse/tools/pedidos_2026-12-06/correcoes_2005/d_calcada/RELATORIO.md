# Item 5 — calçada com espinhos — RELATÓRIO d_calcada (06/12/2026)

Nada foi gravado em PipaVerse-Unity63/Assets. O Unity não foi aberto. Não há .cs: a correção são 4 malhas (.asset YAML)
regravadas fora do Unity, pela conta.

## Causa
- Os "triângulos escuros" **não são degraus da borda**: são **buracos** no topo da calçada, perto da guia, cada um com uma
  paredinha em volta descendo de 0,15 até −0,08 m. Pelo buraco se vê o asfalto (y = 0) e a parede escura, e isso vira o
  "espinho". Na Calcada_externa_T1 eram 128 buracos (18,9 m²): 0,25 m de largura, 0,25 a 2,25 m de comprimento, um a cada
  ~9 m em diagonal (ex.: (207;−81,1), (216;−83,1), (225;−85,1)… e (210,7;67,3)…(284,7;136,3)). As "arestas em escada" de
  0,25 m são as bordas desses buracos. **O contorno externo da calçada é liso** (planta `mapa_antes_SO.png`).
- **O lado direito da mesma rua tem o mesmo defeito**: `Bairro_Arena/Calcada_interna.001`
  (`Recortes/Bairro_Arena_Calcada_interna_001.asset`), com 192 buracos (23,1 m²).
- Quem gerou: `tools/pedidos_2026-11-29/i07b_calcadas/gerar_b.py` (i07b, 30/11, lugares `Arena_fora`, `Arena_dentro` e as
  quadras do Centro, modo "pecas"). O gerador recorta a pegada da peça por outros pisos e remendos, e depois põe parede até −0,08
  em **todo anel do polígono, inclusive nos anéis internos** (`for anel in [exterior] + interiors`). Os recortes de 0,25 m
  (grade do Preenchimento_frestas) viraram buracos com a parede virada para dentro. O md5 de hoje é igual ao md5 "depois" do
  i07b: ninguém mexeu nessas malhas desde 30/11.
- Não rodei o gerar_b.py de novo: ele regrava 57 arquivos e depende do estado da cena de 30/11 (o i07c e o item 04 de 02/12 vieram
  depois). Corrigi direto na malha que ele gerou. **O gerador foi corrigido na cópia** (seção "Correção na origem").

## O que mudou (mesmos guid e fileID; visual E colisão, porque o MeshCollider usa a mesma malha)
| Arquivo (relativo a PipaVerse-Unity63/) | md5 de partida | md5 novo |
|---|---|---|
| Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Calcada_externa_T1.asset | fbe0105ef920863445905fe6651e8b4d | 4b7f98e66009c27dfa7cc88949f0020d |
| Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Arena_Calcada_interna_001.asset | fbb0fb2c90f6b837b990f435e20fcc77 | 0246224912edabbeac77bdf08f9caf7d |
| Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_21.asset | 4ec03ccdafefc2bf6848719dd0dda646 | 313104cb7a6502e2dfa484a6c9a7fae8 |
| Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_22.asset | 69741be61c6bcd94a3dd7e2ac1230e6e | efb2f8141de7939df05fa720925a3a3d |

As versões corrigidas estão em `d_calcada/Assets/...` e os originais em `d_calcada/antes/Assets/...`.
Só o **índice** muda (`m_IndexBuffer` e o `indexCount` da submalha). **Nenhum vértice foi criado, movido ou apagado** (o nv é o
mesmo). Cada buraco foi preenchido com triângulos (earcut) feitos com os vértices de topo que já estavam na borda dele (mesma
posição, normal, tangente e UV do mundo). Por isso não há fresta nem degrau, e a textura continua igual. Saem as paredes que têm o
topo na borda de um buraco tampado e as paredes que têm calçada dos dois lados.

Scripts (pasta `d_calcada/py/`): `corrigir_buracos.py` lê do Assets só para leitura e grava em d_calcada. `conferir.py` grava
`conferir.json`. `b1_varrer.py` grava `varredura_antes.txt`. `c1_centro.py` grava `centro_buracos.txt` e `.json`.
`a5_quem_cobre.py` faz o teste de quem cobre cada buraco da Arena.

## Prova pela conta (conferir.py, antes × depois)
| | externa antes | externa depois | interna antes | interna depois |
|---|---|---|---|---|
| buracos de 1 cm² a 5 m² | 128 (18,89 m²) | **4** (0,125 m²)* | 192 (23,12 m²) | **81** (4,00 m²)* |
| buracos nas fotos (sudoeste / noroeste) | 22 / 18 | **0 / 0** | 15 / 10 | 9* / **0** |
| paredes internas (calçada dos 2 lados) | 84 | **0** | 76 | **0** |
| triângulos de parede | 3312 | 1978 | 2688 | 1408 |
| área do topo | 10.922,41 m² | 10.941,18 m² (+0,17 %) | 5.981,09 m² | 6.000,21 m² (+0,32 %) |
| área do contorno (tamanho da calçada) | 10.941,30 | **10.941,30** | 64.096,92 | **64.096,92** |
| perímetro externo | 2.987,30 m | **2.987,30 m** | 950,56 m | **950,56 m** |
| diferença simétrica do contorno | — | **0,000000 m²** | — | **0,000000 m²** |
| sobreposição de topo (camada dupla) | 0 | **0** | 0 | **0** |
| altura do topo | 0,136–0,150 | igual | 0,140–0,150 | igual |

A área do topo só cresce o que eram os buracos. O tamanho da calçada (contorno) é idêntico, e a variação de área fica dentro de
±0,5 %.

\* **Buracos que ficam de propósito**, porque há um objeto na altura da calçada em cima (mais de 50 % do buraco coberto por um piso
ou objeto com topo ≥ 0,10 m):
- **externa:** 4 buracos de 0,031 m², em (384,7;−104,9), (357,2;−104,9), (379,8;167,9) e (362,3;167,9);
- **interna:** 79 buracos de 0,034 m² na fileira de x 273,4 a 468,6, z −78,9 a −84,6, um a cada 2,5 m. São as **bases dos
  Balizadores** (`Bairro_Arena/Mobiliario/Balizadores`, y 0,15). Os 9 que caem na caixa "sudoeste" são dessa fileira, não
  espinhos. Ficam também 2 buracos de 0,65 m², em (358,5;148,2) e (383,5;148,2), cobertos por outro piso.

## Outras calçadas do mapa (varredura_antes.txt e centro_buracos.txt)
Varredura a ≥ 1 cm² (`varredura_antes_1cm2.txt`, todas as calçadas e pisos da lista do b1_varrer.py): 0 buracos abertos fora da
Arena e das quadras 21 e 22. Ela acha buracos só nas quadras 21, 22, 23 e 9, e os das quadras 23 e 9 têm objeto em cima (tabela
abaixo). Nas Calcadas R1/R2, no Encosto, na Rua_local, nas R2 da Vila e no Parque há 0 **buracos** (isso não vale para escada de borda: ver a seção seguinte). No Centro testei cada buraco das
quadras 21, 22, 23 e 9 (o que cobre o buraco ou está em cima dele, e quantas paredes há em volta):

| Quadra | Buraco (x;z) | Área | Paredes em volta | Em cima / embaixo | Decisão |
|---|---|---|---|---|---|
| 21 | (281,14;424,23) | 0,001 m² | 2 | só asfalto (y 0) e grama | **corrigido** |
| 21 | (281,08;521,25) | < 5 cm² | 8 | só asfalto (y 0) e grama (teste com régua de 1 cm², `centro_q21_1cm2.txt`) | **corrigido** |
| 22 | (404,08;482,52) | 0,006 m² | 8 | só asfalto e grama | **corrigido** |
| 22 | (403,31;478,11) | 0,111 m² | 0 | Calcada_encosto_T1 (y 0,15) em cima | fica |
| 22 | (402,19;476,86) | 0,138 m² | 4 | Calcada_encosto_T1 (y 0,15) em cima | fica |
| 22 | (403,64;491,09) | 3,018 m² | 6 | Lotes_predios_removidos (y 0,146) cobre 93 % | fica |
| 23 | (478,37;433,27) | 0,477 m² | 6 | Calcada_encosto_T1 (y 0,15) em cima | fica |
| 9 | (392,01;320,38) | 0,003 m² | 8 | Calcada_encosto_T1 (y 0,15) em cima | fica |
| 9 | (386,67;276,64) | 0,111 m² | 10 | Calcada_encosto_T1 em cima e uma Porta | fica |

Conferência das duas quadras corrigidas:
- **quadra_21:** buracos 2 → **0**; paredes internas 6 → **0**; área do topo de 8.062,582 para 8.062,583 m²; contorno igual
  (diferença 0).
- **quadra_22:** paredes internas 2 → **0**; área do topo de 9.161,756 para 9.161,763 m²; contorno igual (diferença 0).
  Ficam os 3 buracos "fica" da tabela.

## Correção na origem (gerador)
Cópia corrigida: `d_calcada/gerador/gerar_b.py`. Original: `d_calcada/antes/gerador/gerar_b.py`. Diff: `d_calcada/gerador/gerar_b.diff`.
Não rodei o gerador. A sintaxe confere (`ast.parse`). **O coordenador troca `tools/pedidos_2026-11-29/i07b_calcadas/gerar_b.py`
por esta cópia junto com as malhas**, para que uma nova rodada não traga os buracos de volta.
- Antes de montar a peça, cada anel interno menor que 5 m² que nenhum piso com topo ≥ 0,10 m cobre (mais de 50 %) é tampado.
  O contorno externo não muda.
- Parede (saia até −0,08) só no anel externo. Anel interno nunca ganha parede virada para dentro da calçada.
```diff
--- antes/gerador/gerar_b.py	2026-12-06 21:58:23.288552700 -0300
+++ gerador/gerar_b.py	2026-12-06 21:58:23.352123400 -0300
@@ -371,6 +371,18 @@
             uvm = 0.5 if mat_topo == "Rua_Calcada" else uv_por_metro(dono["m"], dono["P"], dono["topo"])
             # malha
             V, N, TG, UV, T0, T1 = [], [], [], [], [], []
+            # 06/12/2026 item 5 (espinhos da Arena): anel interno < 5 m² que nenhum piso com topo >= 0,10 m cobre (> 50 %) é sobra de
+            # recorte (grade de 0,25 m do Preenchimento), não vão de projeto: a peça o TAMPA. O contorno externo não muda.
+            def _tampar(pg):
+                fica_h = []
+                for h in pg.interiors:
+                    hp = Polygon(h)
+                    if hp.area < 5.0:
+                        cob = sum(outros[j].intersection(hp).area for j in outros_arv.query(hp) if outros_T[j][:, 1].max() >= 0.10)
+                        if cob <= 0.5 * hp.area: continue
+                    fica_h.append(h)
+                return Polygon(pg.exterior, fica_h)
+            F = unary_union([_tampar(g) for g in geoms(F) if g.geom_type == "Polygon"])
             for p in geoms(F):
                 p = orient(p, sign=1.0); x0, z0, x1, z1 = p.bounds
                 xs = np.arange(np.floor(x0 / CEL) * CEL, x1 + CEL, CEL); zs = np.arange(np.floor(z0 / CEL) * CEL, z1 + CEL, CEL)
@@ -387,7 +399,9 @@
                             cr = (b_[0] - a_[0]) * (c_[1] - a_[1]) - (b_[1] - a_[1]) * (c_[0] - a_[0])
                             if abs(cr) < 1e-6: continue
                             T0.append((b0 + t[0], b0 + t[2], b0 + t[1]) if cr > 0 else (b0 + t[0], b0 + t[1], b0 + t[2]))
-                for anel in [np.array(p.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in p.interiors]:
+                # 06/12/2026 item 5: parede (saia até Y_BASE) SÓ no anel externo; anel interno (vão que ficou, coberto por outro piso)
+                # nunca ganha parede virada para dentro da calçada
+                for anel in [np.array(p.exterior.coords[:-1])]:
                     for i in range(len(anel)):
                         p0, p1 = anel[i], anel[(i + 1) % len(anel)]
                         mid = Point((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2)
```

## Escada de borda sem buraco (varredura completa, sem filtro: `escadas_sem_buraco.txt` e `escadas_vizinho.txt`)
"Está na cena" = algum MeshFilter ou MeshCollider da ReeloCity.unity usa o guid da malha. "Paredes em escada" = triângulos de parede
cujos 3 vértices ficam sobre as arestas-escada (axiais, múltiplas de 0,25 m) do contorno externo.

| Malha | Na cena | Arestas-escada | Paredes em escada | Veredito |
|---|---|---|---|---|
| Bairro_Arena_Calcada_externa_001 | não | 283 | 0 | malha antiga, fora da cena: sem efeito |
| Calcada_encosto_T1 (MalhaViaria) | não | 358 | 0 | fora da cena: sem efeito |
| R1_MalhaViaria_Calcadas, Calcadas_R2 | não | 182 / 163 | 210 / 172 | fora da cena: sem efeito |
| R1_MalhaViaria_Calcada_encosto_T1 | sim | 327 | **0** | escada sem parede, coplanar com a calçada vizinha: nada à vista |
| Centro quadra_10 / quadra_20 | sim | 3 / 2 | **0** | nada à vista |
| R2_NORTE_00 e R2_SUL_07 (L0–L2) | sim | 1 / 3 | **0** | nada à vista |
| R2_SUL_04 / R2_SUL_05 (L0–L2) e Calcada_Rua_local_4/5/6 | sim | 4–12 | 2–10 | peças "fresta" de relevo próprio (rampa/escada de projeto, 6–25 m²). A parede é o espelho do degrau: não é espinho |
| Bairro_Centro_Calcada_quadra_8 | sim | 199 → **0 degraus reais** | 264 (guia normal) | **sem guia serrilhada**: as 199 "arestas" eram pedaços colineares de lados retos (cortes da grade de 4 m). Sem os vértices colineares: 0 arestas de 0,25 m e 0 degraus |
| Bairro_Parque_Calcada_beirarua | sim | 104 → **11 degraus isolados** | 2 em cada | **sem guia serrilhada**: sem os colineares sobram 11 recuos isolados de 1,5–2,0 m, todos de projeto (pares simétricos em z 500, nas entradas: x 658,75/677,25, 798,75/817,25, 868,75/887,25; cantos em x 583 e 973). Nenhuma sequência de degraus (escada) |

### Decisão do coordenador (alisar as duas guias): medido, não há o que alisar
Rodei `py/alisar_guia.py`, que tira os vértices colineares e procura sequências de 4 ou mais degraus alternados de 0,25 m contra o
asfalto, para trocar por reta. Resultado nas duas malhas: **0 sequências, "nada a alisar"**. A prova está em `beirarua_degraus.txt`
e na contagem "com colineares × sem colineares": quadra_8 199 → 0 e beirarua 104 → 30 arestas, das quais 11 são recuos de projeto
isolados. A contagem de "arestas-escada" da varredura (b1_varrer.py e d1_escadas.py) contava pedaços colineares de lados retos
como se fossem degraus. Esse falso positivo só existia nessas duas malhas: na Arena, os degraus eram as bordas dos buracos, já
tampados. Por isso **nenhuma malha nova foi gravada** para a quadra_8 e a beirarua: as duas ficam como estão, sem guia
serrilhada, com o contorno e a área intactos. As paredes que elas têm são a guia normal dos lados retos, viradas para a rua.

## Cópias derivadas (streaming): o coordenador regera
Busca focada por pasta, em primeiro plano, pelos guids 24a6db2206715c04981a6ff428f2a979 (externa) e
85ad98f6ca4f75849bf7496780a481fb (interna):
- `Cenas/ReeloCity.unity`: é a cena fonte (MeshFilter e MeshCollider dos dois objetos).
- `Otimizado/`, `Mundo/`, `Cenario/`, `Gerado/Cidade/`, `Gerado/MalhasSetor/`, `Gerado/PlantasCelula/`: nenhuma cópia.
- **Há cópias** em `Gerado/ColisorSo/` (`24a6db…_4300000_col.asset`, `85ad98…_4300000_col.asset`) e em `Gerado/PisosCelula/`
  (54 células, ex.: `24a6db…_Calcada_externa_T1_10_1_1.asset`, `85ad98…_Bairro_Arena_Calcada_interna_001_10_1_2.asset`).
  Foram geradas às 21:07 de hoje por `GeradorCidade.Gerar` (CidadeSetoresCenas.cs). As cópias das quadras 21 e 22 não foram procuradas; `Gerar(null, false)` regera a cidade inteira, então as atualiza se existirem.
- **Atenção:** `GeradorCidade.EmDia` só olha se a ReeloCity.unity mudou. Trocar só as malhas **não** marca os derivados como
  desatualizados. Depois de copiar as malhas, é preciso rodar `GeradorCidade.Gerar(null, false)` à força
  (`tools/ue/rs/o12f_gerar_cidade.cs`). Senão o jogo compilado continua com os buracos.

## Para o coordenador aplicar (com a trava, Unity fechado)
1. Conferir que o md5 em Assets ainda é o de partida (tabela acima).
2. Copiar os 4 arquivos de `d_calcada/Assets/...` por cima dos de `PipaVerse-Unity63/Assets/...` (o .meta não muda).
3. Regerar os derivados da cidade à força (seção acima).
4. Log de prova: não há código novo, então não há linha de log. A prova é o `conferir.json` mais as fotos abaixo.

## Roteiro de fotos (.exe)
Formato: `foto <nome> <x> - <z> <olharX> <olharY> <olharZ> <dist> <altura>`. As 4 primeiras são as mesmas das provas de antes.
As 3 novas olham para o centro de buracos tampados de verdade, a 6 m deles na direção da rua:
- interna, sul: buraco de 0,438 m² em (312,62;−85,88);
- interna, sul: buraco de 3,53 m² em (391,69;−86,87);
- interna, noroeste: buraco de 0,062 m² em (243,75;79,88).

A lista de todos os buracos tampados da interna está em `interna_tampados.json`.
```
esperar 25
foto e5_sudoeste_a 250 - -84 210 0.2 -80 5 1.8
foto e5_sudoeste_b 225 - -80 260 0.2 -88 5 1.8
foto e5_noroeste 240 - 92 215 0.2 66 5 1.8
foto e5_sudoeste_zoom 236 - -86 230 0 -86.5 2.5 1.2
foto e5_interna_sul 318.6 - -85.4 312.62 0.15 -85.88 5 1.8
foto e5_interna_sul_b 397.7 - -86.9 391.69 0.15 -86.87 5 1.8
foto e5_interna_noroeste 248 - 84 243.75 0.15 79.88 5 1.8
```
Esperado: nenhum triângulo nem risco escuro no piso, e os balizadores inteiros na calçada interna sul.
