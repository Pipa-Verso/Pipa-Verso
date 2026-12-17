# O12G — Low poly: mansão + prédios, lote A (12/11/2026)

**Status: lote A pronto no Blender e AGUARDANDO A APROVAÇÃO do Eduardo.** Nada foi ao Unity e nada foi exportado. Não toquei em Assets, na cena, em travas nem no Play.
O Blender 5.2 continua aberto (usei só o MCP) com o arquivo de aprovação carregado:
**`D:\Pipa Verse\Pipa-Verse\Cenario_LowPoly\LowPoly_Mansao_Predios_APROVAR_2026-11-12.blend`** (73,5 MB, texturas embutidas).
A tela de boas-vindas do Blender ficou por cima da vista: um clique fora dela fecha.

Lista de prédios a substituir, com as pegadas e os 10 tipos: `production/otimizacao-2026-11-12/o12g_predios_lista.md` (83 prédios, 6,11 M tri hoje).

## Como está montado no Blender
Cada original está ao lado do seu low poly, com o original à esquerda (x = 0) e o low poly à direita (x = +40/+42 m). Cada um tem a sua coleção:

| Coleção original | Coleção low poly | Onde |
|---|---|---|
| `Original_Mansao` | `LowPoly_Mansao` | y = 0 |
| `Original_libertad_-_edificio_c` | `LowPoly_libertad_-_edificio_c` (tipo A) | y = −55 |
| `Original_Predio_Q21_047` | `LowPoly_Predio_Q21_047` (tipo B) | y = −100 |
| `Original_52_residential` | `LowPoly_52_residential` (tipo E) | y = −145 |
| — | `Previa_outros_tipos` (C, D, F, G, H, I, J, sem original ao lado) | y = −200 |

## Triângulos antes × depois

| Peça | Original | Low poly | Redução | Medidas (m) |
|---|---:|---:|---:|---|
| Mansão `CasasNovas/Praca_Casa2.glb` (4 cópias) | 304.547 | **6.980** | −97,7% | lote 35,5 × 28,8 × 10,9, idêntico |
| Prédio tipo A (no lugar de `libertad_-_edificio_c.glb`; serve também para `Predio1.glb`, que é cópia dele) | 783.505 | **1.670** | −99,8% | 24,14 × 14,44 × 14,10, exato |
| Prédio tipo B (no lugar de `Reais/Predio_Q21_047.glb`) | 12.284 | **1.936** | −84% | 13,86 × 15,86 × 16,41 (0,3 m mais estreito, por dentro da pegada) |
| Prédio tipo E (no lugar de `52_residential_complex…glb`) | 328.619 | **2.856** | −99,1% | 12,76 × 15,71 × 28,70, exato |
| Prévia C (pegada do `Q3_032`) | 18.050 | 2.618 | | 19,7 × 17,2 × 22,4 |
| Prévia D (`Q21_048`) | 15.990 | 2.218 | | 14,1 × 16,2 × 25,4 |
| Prévia F (`72_high_rise_office`) | 16.963 | 1.972 | | 37,1 × 18,4 × 33,2 |
| Prévia G (`83_residential`) | 38.795 | 6.554 | | 20,3 × 30,3 × 42,5 |
| Prévia H (`70_commercial`, 90 m) | 135.581 | 5.002 | | 38,2 × 19,6 × 90,6 |
| Prévia I (`203_genipabu`) | 911.397 | 1.886 | | 35,2 × 22,0 × 11,0 |
| Prévia J (`93_mega_moduler`) | 364.390 | 3.726 | | 34,1 × 21,6 × 17,0 |

As medidas do low poly são a caixa da malha, conferida por código (propriedade `o12g_caixa` em cada objeto).
**Tudo fica dentro da pegada do original:** marquise, sacada, ar-condicionado e letreiro cabem no lote, porque o corpo do prédio recua o tanto que cada lado projeta. Chão em z = 0 e o topo na altura exata do original. A frente do prédio é o −Y do Blender.

## Mansão: o que foi feito (mesma silhueta, medidas, lote, muro, piscina, aberturas e cores)
- **Ficaram iguais**, com os mesmos materiais e as mesmas texturas (a grama aprovada `Grama_mansao_real` inclusive): a casa, as lajes de mármore, o pilar preto, o muro de pedra, a piscina, o deck, o pergolado, o cascalho e as janelas de vidro. São 29 peças, 5.470 tri no total. A grama é a mesma malha e o mesmo material.
- **Trocadas** (eram 299 mil dos 305 mil tri):
  - Porta dupla de madeira (82 mil tri): caixa de 12 tri, com cor e normal 512 assadas do original. Almofadas e maçanetas continuam visíveis.
  - Janela de correr com persiana (106 mil tri): caixa de 16 tri com o caixilho assado, mais o vidro original (4 tri), posto na frente.
  - Portão de ferro trabalhado (2,7 mil tri): plano de 2 tri com cor + alfa 1024×512 assados do original (recorte). É dupla face no material.
  - 3 árvores (51 mil tri): 3 planos cruzados por árvore (6 tri), com cor + alfa assados do original em 1024.
  - Sofá, poltronas e pufe (54 mil tri): decimados para 79–260 tri cada. Continuam lisos, sem ficar facetados.
  - Fogueira (2,5 mil tri): a lenha foi decimada (445 tri) e o anel de pedras virou um anel de 178 tri, com cor + normal das pedras assadas do original.
- Fotos lado a lado de 3 ângulos: `LADO_A_LADO_mansao_0/1/2.png`.
- Observações honestas:
  - As árvores em planos ficam um pouco mais "cheias" que as originais vistas bem de perto.
  - O caixilho da janela ficou um pouco mais fino que no original, porque o vidro está na frente dele.

## Prédios novos: gerador paramétrico nosso (nada do Sketchfab)
- `tools/agentes_2026-11-12/o12g/gerador_predios.py`. Cada prédio sai na pegada e na altura exatas do que substitui.
- Térreo, número de andares (pé-direito de 2,85–3,10 m), ritmo de janelas, sacadas, cores e coroamento variam por tipo e por semente, para não repetir.
- **Cara de Brasil:**
  - reboco pintado (10 cores de paleta) e faixas/pilares de pastilha (6 cores);
  - janelas de correr de alumínio com cortina, persiana ou veneziana de enrolar, e basculante de banheiro;
  - grade de ferro nas janelas do térreo;
  - ar-condicionado de janela;
  - peitoril saliente;
  - sacadas com guarda-corpo de alumínio (individuais, ou corridas nos tipos D e G);
  - lojas no térreo com porta de aço de enrolar ou vitrine, marquise de concreto e letreiro;
  - porta de entrada de vidro com grade;
  - platibanda com friso;
  - caixa d'água azul de fibra (prédios pequenos) ou casa de máquinas + reservatório (prédios com elevador).
- Janelas e portas são vãos rebaixados de verdade (12–25 cm, com requadro e peitoril), não desenho chapado. O detalhe fino vem do atlas com normal map.
- **Materiais compartilhados entre TODOS os prédios** (bom para lotes no Unity): `LP_Fachada_Atlas` (cor + normal + máscara metal/rugosidade 1024; 16 células: janelas, portas de aço, vitrine, entrada, fita de escritório, letreiro, ar-condicionado), `LP_Reboco_<cor>`, `LP_Pastilha_<cor>`, `LP_Concreto`, `LP_GuardaCorpo` (alfa), `LP_CaixaDagua_Azul`, `LP_Telha_Fibrocimento`.
  - As texturas são geradas por código (`texturas_predios.py`) e ficam em PNG em `tools/agentes_2026-11-12/o12g/texturas/`.
  - Cada prédio usa 5–7 materiais.
- Fotos lado a lado (frente e fundos): `LADO_A_LADO_predioA_libertad_0/1.png`, `LADO_A_LADO_predioB_Q21_047_0/1.png`, `LADO_A_LADO_predioE_52_residential_0/1.png`. A prévia dos outros 7 tipos está em `previa_tipos_C_D_F_G_H_I_J.png`.
- **Atenção na comparação:** vários originais do Sketchfab estão "achatados" na escala do jogo. O `libertad`, por exemplo, tem 6 andares em 14 m, ou seja 2,3 m por andar. Os nossos seguem o pé-direito real: 4 pavimentos em 14,1 m. Na altura total são iguais, mas a contagem de andares muda.

Todas as fotos estão em `tools/agentes_2026-11-12/o12g/fotos/` (os pares `*_original.png` / `*_lowpoly.png` e as montagens `LADO_A_LADO_*.png` com os triângulos).

## Arquivos criados (nenhum arquivo existente foi alterado)
- `Cenario_LowPoly/LowPoly_Mansao_Predios_APROVAR_2026-11-12.blend`
- `production/otimizacao-2026-11-12/o12g_predios_lista.md` (lista + tipos) e este relatório
- Em `tools/agentes_2026-11-12/o12g/`:
  - `glb_medidas.py`, `lista_tipos.py`, `medidas_predios.tsv`, `predios_lista.json`, `inst.txt` (levantamento, só leitura);
  - `texturas_predios.py`, `gerador_predios.py`, `lote_a_predios.py` (Blender);
  - `texturas/*.png`, `fotos/*.png`.

## O que falta (depois do "aprovado" ou dos ajustes do Eduardo)
1. Ajustar o que ele apontar no lote A.
2. Gerar os outros 79 prédios da lista (os tipos C, D, F, G, H, I e J já estão prontos no gerador), cada um na pegada do seu original, com cor e semente próprias e sem repetir variante a menos de ~50 m.
   - Mostrar por lotes, lado a lado com o original.
   - Os prédios em quadra fechada podem usar `empenas_cegas=True` (empena sem janela).
3. LOD1 de cada low poly (15–25%: 500–1.500 tri) e colisor de caixa.
4. Mansão para o Unity:
   - juntar as peças por material (hoje são 41 objetos e ~36 materiais, quase todos os originais);
   - regerar o `Praca_Casa2_LOD1`.
5. Só com o "aprovado": exportar `.glb` (passando por `otimiza_glb.cs` + `otimiza_lod_predios.cs`, como manda a regra) e trocar na cena, com a trava, cópia datada da cena e Play com medição antes/depois.
6. Fora desta tarefa, para quem cuidar dos props: a `LN_Predios.asset` não é prédio. É a `CaixaGLB` (caixa d'água) da Vila, com 4 mil tri × 114 cópias, e o alvo seria 150–300 tri. Os `LajeNova_v2_LN_Predios` (210 prédios, ≈ 2,5–3,3 mil tri cada) já estão no alvo e ficam.

## 13/11 — Lote A APROVADO; lote B (os 80 prédios restantes) gerado; exportação PARADA (Blender travado)

**Lote A aprovado pelo Eduardo (13/11).** Exportação preparada mas ainda NÃO gerada (ver bloqueio abaixo).

### Lote B — 80 prédios novos (gerados no Blender ao vivo pelo MCP, um por vez: original importado no estúdio, medido, low poly na mesma pegada/altura, foto dos dois no mesmo ângulo)
- Pegada medida **só do prédio**: o script ignora calçada/chão (peça < 0,6 m de altura) e postes/placas (< 2 m²) que vinham dentro de alguns .glb do Sketchfab (coluna *calçada fora*). O tipo foi recalculado com essa pegada.
- Posição do prédio dentro do .glb original guardada em `predios_params.json` (`centro_no_glb_blender`) para a troca no Unity cair no lugar certo.
- Fotos: `tools/agentes_2026-11-12/o12g/fotos/LADO_A_LADO_tipo<X>_<prédio>.png` (80, com triângulos e medidas) e uma folha por tipo `FOLHA_tipoA…J.jpg`.

| Tipo | Qtd | Tri originais (soma) | Tri low poly (soma) |
|---|---:|---:|---:|
| A | 14 | 1.126.686 | 16.302 |
| B | 11 | 148.502 | 22.800 |
| C | 20 | 348.714 | 39.676 |
| D | 13 | 480.051 | 31.172 |
| E | 8 | 399.481 | 33.380 |
| F | 3 | 260.893 | 4.468 |
| G | 5 | 614.864 | 28.286 |
| H | 1 | 135.581 | 5.002 |
| I | 1 | 911.397 | 1.956 |
| J | 4 | 559.368 | 27.726 |
| **Total** | 80 | **4.985.537** | **210.768** |

| Tipo | Prédio | Larg × Fundo × Alt (m) | Tri original | Tri low poly | Calçada fora (m) |
|:---:|---|---|---:|---:|---:|
| A | `137_pr_dio_para_sketchfab` | 14.1 × 14.1 × 7.2 | 45.880 | 366 | 30.12 |
| A | `190_building` | 17.1 × 19.5 × 12.3 | 39.276 | 1.674 | 0.0 |
| A | `248_classic_argentine_corner_building_3d_iso` | 16.6 × 13.1 × 8.1 | 120.000 | 818 | 0.0 |
| A | `3_old_residential_building_4k` | 19.5 × 11.5 × 14.4 | 276.674 | 1.254 | 0.0 |
| A | `55_textured_3_story_plaster_building` | 20.1 × 12.0 × 9.0 | 22.645 | 796 | 0.41 |
| A | `B154_predio_2` | 13.4 × 7.2 × 8.1 | 2.051 | 498 | 6.04 |
| A | `B75_one_facade_building` | 9.0 × 5.4 × 13.0 | 175.906 | 636 | 1.35 |
| A | `Predio1` | 24.1 × 14.4 × 14.1 | 383.186 | 1.660 | 0.0 |
| A | `Predio_Q21_046` | 14.3 × 19.3 × 13.4 | 9.828 | 1.444 | 0.0 |
| A | `Predio_Q25_052` | 12.5 × 18.1 × 13.4 | 8.610 | 1.268 | 0.0 |
| A | `Predio_Q25_100` | 14.6 × 19.6 × 13.4 | 10.944 | 1.520 | 0.0 |
| A | `Predio_Q4_041` | 26.1 × 16.4 × 13.4 | 15.748 | 1.966 | 0.0 |
| A | `T31_B263` | 13.3 × 12.8 × 13.4 | 7.264 | 1.142 | 0.0 |
| A | `T31_B356` | 19.6 × 19.3 × 10.4 | 8.674 | 1.260 | 0.0 |
| B | `Predio_Q12_028` | 25.1 × 15.6 × 16.4 | 21.296 | 2.646 | 0.0 |
| B | `Predio_Q13_076` | 23.7 × 15.4 × 16.4 | 16.716 | 2.696 | 0.0 |
| B | `Predio_Q21_023` | 14.3 × 17.8 × 16.4 | 12.458 | 2.144 | 0.0 |
| B | `Predio_Q22_073` | 18.1 × 17.0 × 16.4 | 14.150 | 2.160 | 0.0 |
| B | `Predio_Q23_120` | 11.7 × 20.0 × 16.4 | 11.894 | 1.876 | 0.0 |
| B | `Predio_Q26_083` | 24.1 × 10.8 × 16.4 | 15.534 | 2.094 | 0.0 |
| B | `Predio_Q3_030` | 13.3 × 21.2 × 16.4 | 11.034 | 2.124 | 0.0 |
| B | `Predio_Q4_040` | 13.2 × 19.8 × 16.4 | 9.960 | 1.916 | 0.0 |
| B | `T31_53` | 13.6 × 12.7 × 16.4 | 10.446 | 1.510 | 0.0 |
| B | `T31_B156` | 15.1 × 14.8 × 16.4 | 11.348 | 1.708 | 0.0 |
| B | `T31_B261` | 15.0 × 16.7 × 16.4 | 13.666 | 1.926 | 0.0 |
| C | `Predio_Q10_103` | 10.5 × 23.3 × 19.4 | 11.968 | 1.832 | 0.0 |
| C | `Predio_Q11_098` | 11.0 × 26.7 × 22.4 | 17.526 | 2.566 | 0.0 |
| C | `Predio_Q12_081` | 12.8 × 20.9 × 19.4 | 13.762 | 1.858 | 0.0 |
| C | `Predio_Q14_118` | 18.2 × 10.7 × 22.4 | 22.560 | 1.814 | 0.0 |
| C | `Predio_Q15_102` | 20.9 × 10.2 × 19.4 | 20.696 | 1.638 | 0.0 |
| C | `Predio_Q17_077` | 15.3 × 15.1 × 22.4 | 13.674 | 1.810 | 0.0 |
| C | `Predio_Q18_092` | 13.1 × 15.8 × 22.4 | 13.344 | 1.760 | 0.0 |
| C | `Predio_Q20_029` | 13.0 × 18.4 × 19.4 | 13.060 | 1.632 | 0.0 |
| C | `Predio_Q20_113` | 16.5 × 11.8 × 22.4 | 17.966 | 1.784 | 0.0 |
| C | `Predio_Q21_065` | 17.7 × 17.7 × 22.4 | 20.846 | 2.340 | 0.0 |
| C | `Predio_Q3_032` | 19.7 × 17.1 × 22.4 | 18.050 | 2.638 | 0.0 |
| C | `Predio_Q3_034` | 26.5 × 18.5 × 19.4 | 28.166 | 2.544 | 0.0 |
| C | `Predio_Q3_108` | 17.0 × 19.3 × 22.4 | 21.860 | 2.380 | 0.0 |
| C | `Predio_Q4_036` | 14.2 × 18.5 × 22.4 | 14.472 | 2.018 | 0.0 |
| C | `Predio_Q4_038` | 16.7 × 15.8 × 22.4 | 19.722 | 2.052 | 0.0 |
| C | `Predio_Q6_110` | 13.8 × 11.3 × 22.4 | 16.558 | 1.532 | 0.0 |
| C | `Predio_Q7_025` | 17.6 × 13.3 × 22.4 | 15.440 | 2.002 | 0.0 |
| C | `Predio_Q7_086` | 21.2 × 14.1 × 19.4 | 16.962 | 1.854 | 0.0 |
| C | `Predio_Q7_096` | 21.8 × 17.9 × 19.4 | 18.446 | 2.110 | 0.0 |
| C | `T31_257` | 12.4 × 15.7 × 22.4 | 13.636 | 1.512 | 0.0 |
| D | `167_a_bim_solution_residential_building_mode` | 25.1 × 19.5 × 23.7 | 145.502 | 2.874 | 0.0 |
| D | `B58_apartamento_residencial` | 16.7 × 23.1 × 23.9 | 130.719 | 2.752 | 0.34 |
| D | `Predio_Q18_026` | 16.7 × 18.9 × 25.4 | 18.542 | 2.896 | 0.0 |
| D | `Predio_Q21_048` | 14.1 × 16.2 × 25.4 | 15.990 | 2.218 | 0.0 |
| D | `Predio_Q21_055` | 17.2 × 14.3 × 25.4 | 16.850 | 2.452 | 0.0 |
| D | `Predio_Q22_093` | 16.8 × 15.4 × 25.4 | 17.258 | 2.472 | 0.0 |
| D | `Predio_Q25_101` | 17.3 × 12.2 × 25.4 | 15.940 | 2.058 | 0.0 |
| D | `Predio_Q3_106` | 22.4 × 21.1 × 25.4 | 30.132 | 3.668 | 0.0 |
| D | `Predio_Q6_111` | 15.5 × 10.0 × 25.4 | 13.592 | 1.440 | 0.0 |
| D | `Predio_Q9_014` | 22.7 × 10.1 × 25.4 | 21.408 | 2.182 | 0.0 |
| D | `T31_131` | 9.5 × 12.6 × 25.4 | 10.960 | 1.600 | 0.0 |
| D | `T31_B143` | 19.9 × 17.0 × 25.4 | 29.128 | 2.726 | 0.0 |
| D | `T31_B49` | 13.8 × 13.6 × 25.4 | 14.030 | 1.834 | 0.0 |
| E | `95_residential_complex_modern_apartment_bui` | 20.6 × 14.6 × 27.9 | 85.815 | 3.772 | 0.85 |
| E | `99_tower_residential_modern_apartment_build` | 20.6 × 26.3 × 27.9 | 148.308 | 5.150 | 0.0 |
| E | `Predio_Q11_021` | 13.1 × 18.2 × 28.4 | 19.564 | 3.382 | 0.0 |
| E | `Predio_Q14_116` | 16.1 × 10.4 × 31.4 | 18.942 | 3.288 | 0.0 |
| E | `Predio_Q21_050` | 21.8 × 18.0 × 31.4 | 29.092 | 4.750 | 0.0 |
| E | `Predio_Q22_067` | 15.8 × 12.7 × 28.4 | 16.338 | 2.884 | 0.0 |
| E | `T31_B262` | 21.5 × 21.1 × 31.4 | 29.494 | 5.268 | 0.0 |
| E | `residencial_a_beira-mar` | 22.0 × 24.8 × 27.7 | 51.928 | 4.886 | 0.0 |
| F | `15_nine_story_building_of_the_post_soviet` | 14.9 × 22.8 × 34.3 | 216.738 | 1.292 | 0.0 |
| F | `72_high_rise_office_building` | 37.1 × 18.4 × 33.2 | 16.963 | 1.972 | 0.0 |
| F | `Predio_Q26_082` | 13.7 × 15.7 × 34.4 | 27.192 | 1.204 | 0.0 |
| G | `111_residential_complex_modern_apartment_bui` | 26.8 × 22.0 × 57.0 | 71.618 | 7.728 | 0.0 |
| G | `117_kelowna_3d_residential_tower_demo_okn3d` | 25.8 × 24.5 × 44.9 | 405.128 | 5.638 | 0.0 |
| G | `83_residential_complex_modern_apartment_bui` | 20.3 × 30.3 × 42.5 | 38.795 | 6.544 | 0.0 |
| G | `T31_B116` | 16.0 × 17.6 × 37.4 | 23.200 | 3.396 | 0.0 |
| G | `sanzio_-_predio` | 28.7 × 19.7 × 41.3 | 76.123 | 4.980 | 0.7 |
| H | `70_commercial_building` | 38.2 × 19.6 × 90.6 | 135.581 | 5.002 | 0.0 |
| I | `203_genipabu_build` | 35.2 × 22.0 × 11.0 | 911.397 | 1.956 | 0.0 |
| J | `118_residential_complex_modern_apartment_bui` | 37.2 × 19.0 × 26.1 | 60.667 | 6.642 | 0.0 |
| J | `73_residential_complex_modern_apartment_bui` | 32.8 × 45.6 × 28.1 | 48.371 | 10.974 | 0.0 |
| J | `93_mega_moduler_apartment_building` | 33.9 × 21.4 × 17.0 | 364.390 | 3.548 | 0.23 |
| J | `96_background_residential_building_03` | 36.3 × 18.6 × 26.6 | 85.940 | 6.562 | 0.0 |

### Pendências conhecidas do lote B (antes de pedir aprovação)
- `73_residential…` (tipo J) saiu com 10.974 tri (acima de 8 mil): o ritmo do tipo J já foi aliviado no gerador (módulo 3,6 m), falta regerar os 4 do tipo J.
- `137_pr_dio_para_sketchfab`: o original é um **sobrado colonial de azulejo azul** (39 × 44 m com a praça em volta); a pegada só do prédio deu 13,5 × 13,8 × 8,45 m e o low poly (tipo A, 366 tri) ficou pobre e sem as janelas de cima — refazer como sobrado colonial (proposta: tipo próprio “K – sobrado histórico”) ou manter o original; decidir com o Eduardo.
- Tipos F com fachada estreita (`15_nine_story…`, `Predio_Q26_082`) ficaram com ~1,2–1,3 mil tri: leves, mas conferir se não ficaram pobres de perto.

### Exportação para o Unity (pronta em código, NÃO gerada)
- `tools/agentes_2026-11-12/o12g/exportar_o12g.py` → `tools/agentes_2026-11-12/o12g/exportar/` (fora do Assets):
  - prédios: `LP_<nome>.glb` (LOD0, sem textura embutida — materiais `LP_*` compartilhados, manifesto `materiais_lp.json` + `texturas/`) com nó `LP_<nome>_COL` (caixa do corpo, 12 tri → BoxCollider) e `LP_<nome>_LOD1.glb` (mesmo gerador em modo longe: 230–450 tri, ~15%; testado nos 3 do lote A).
  - mansão: `Praca_Casa2_LP.glb` (peças juntadas por material, texturas embutidas, como o `exportar_unity_v2.py` das casas) + nó `Praca_Casa2_LP_COL` (malha de colisão simplificada sem árvores/móveis/portão/vidro) e `Praca_Casa2_LP_LOD1.glb` (dizimado 20%).
- No Unity (só com a trava passada pelo coordenador): `otimiza_glb.cs`, LODGroup com o `_LOD1`, nó `_COL` vira BoxCollider/MeshCollider sem renderer.

### BLOQUEIO (13/11, ~09:00)
O Blender (pid 73956) parou de responder logo depois do último lote (80/80 gerados) e ficou mais de 30 min como "Not Responding" (CPU subindo, MCP com timeout em localhost:9876). **O .blend NÃO foi salvo depois do lote A** — o arquivo em disco tem o lote A aprovado; os 80 prédios do lote B estão só na memória do Blender travado. Eles são reproduzíveis: `predios_params.json` guarda medidas, tipo, cor, pastilha e semente de cada um (gerador determinístico) e as fotos já estão no disco. Não matei o processo nem abri outro Blender (regra). Para seguir: o Blender voltar a responder (então salvar na hora) ou o Eduardo/coordenador fechar o pid 73956 e reabrir o arquivo; depois eu regero o lote B por `predios_params.json` (~10 min), regero os 4 J, salvo e rodo a exportação.

## 13/11 (tarde) — RETOMADO e CONCLUÍDO: lote B refeito, tipo K, "nada dentro", exportação pronta

O Blender travado foi fechado pelo coordenador; reabri o .blend de aprovação ao vivo (GUI + MCP) e salvei depois de CADA etapa. O bloqueio acima está resolvido.

### O que foi feito
1. **Lote B refeito** a partir de `predios_params.json` (`regerar_lote_b.py`, determinístico).
2. **Tipo J aliviado** (módulo de janela 4,2 m, sacadas só na frente): o `73_residential` caiu de 10.974 para dentro do teto de 8 mil.
3. **Pegada sem placa/praça/pódio do Sketchfab** (`pegada_alta.py`): 9 originais traziam a praça ou um pódio baixo dentro do .glb e o prédio novo estava ocupando a praça inteira. Agora a pegada é só das peças altas do prédio (≥ 5 m ou acima do térreo). Mudaram: `B58` 16,7×23,1→12,1×21,0; `99_tower` 20,6×26,3→16,0×24,1; `residencial_a_beira-mar` 22,0×24,8→15,6×20,9; `111` 26,8×22,0→23,5×17,9; `83` 20,3×30,3→16,3×23,2; `203_genipabu` 35,2×22,0→34,6×15,6 (vira tipo A); `118` 37,2×19,0→22,8×9,0, `73` 32,8×45,6→16,3×22,7 e `96` 36,3×18,6→27,6×11,9 (os três viram tipo E). Os nossos (Reais/T31) ficam com a pegada inteira (sacadas e marquises fazem parte). A posição do prédio dentro do .glb antigo foi gravada para a troca cair no lugar.
4. **Tipo K — sobrado histórico** (`tipo_k_sobrado.py`, decisão do Eduardo) no lugar do `137_pr_dio_para_sketchfab`: fachada de azulejo azul cobalto (textura 15 cm), cantaria branca (embasamento, faixa entre pisos, cimalha, cunhais, pilastras na entrada), vãos rebaixados em arco com bandeira em leque (janelas e portas de madeira no térreo, porta-janela com balcão de ferro no meio), platibanda com balaústres, telhado de 4 águas de telha colonial velha. 14,12 × 14,10 × 7,22 m, **930 tri** (original 45.880). Foto: `LADO_A_LADO_tipoK_137_pr_dio_para_sketchfab.png`.
5. **Tipo F estreitos** (`15_nine_story`, `Predio_Q26_082`) conferidos de perto: fita de vidro rebaixada + peitoril de pastilha estavam bons, mas repetitivos; ganharam ar-condicionado de janela no peitoril (F e H). Ficaram com 1,4 mil e 1,3 mil tri.
6. **"Nada dentro" (condição do Eduardo)** — `limpar_interno.py`: cada face é testada por raios (BVH) a partir do centro e de perto de cada canto, na normal e num cone de 75°; se TODOS batem na casca opaca, a face está fechada e sai. Resultado:
   - Prédios (83 + K): **199.698 → 198.936 tri**, 279 faces internas/escondidas removidas (topos/fundos de pilastras e frisos encostados, lajes sob telhado, partes de marquise encostadas). Os geradores já não faziam interior (nem piso, nem parede interna, nem móvel); o teste confirma por contagem.
   - Mansão (teste dos dois lados e alcance de 4 m, porque a malha baixada tem normais trocadas e o pátio é murado): **6.980 → 5.960 tri**; saíram as faces escondidas da casa (marcenaria/faixas encostadas, almofadas encostadas dos sofás, base da fogueira) e **a porta dupla interna** (ficava atrás do pano de vidro opaco do 2º andar). Antes/depois em 3 ângulos sem diferença visível (fotos `_mansao_limpa_*` conferidas).
   - LOD1 também passa pela limpeza na exportação.
   - **Na troca no Unity: a instância antiga sai INTEIRA** (filhos, LOD1, interiores, colisores) — escrito em `exportar/integracao_lp.json`.
7. **Exportação pronta, FORA do Assets** — `tools/agentes_2026-11-12/o12g/exportar/` (32 MB, 172 arquivos):
   - 83 prédios: `LP_<nome>.glb` (LOD0, **198.936 tri** no total, sem textura embutida, nó `LP_<nome>_COL` = caixa do corpo 12 tri → BoxCollider) + `LP_<nome>_LOD1.glb` (**30.396 tri** no total). Nomes de nó limpos (sem .001), conferidos.
   - Mansão: `Praca_Casa2_LP.glb` (5.960 tri, 39 malhas por material, 36 texturas embutidas, 10,9 MB) + nó `Praca_Casa2_LP_COL` (malha de colisão 1.606 tri: casa, lote, muro, piscina; sem árvores, móveis, portão e vidro) + `Praca_Casa2_LP_LOD1.glb` (2.352 tri, 243 KB, sem textura: usa os materiais do LOD0 por nome).
   - `materiais_lp.json` + `texturas/` (19 PNG 1024) para criar no Unity UM material por nome, compartilhado por todos os prédios.
   - `integracao_lp.json`: para cada prédio, o .glb antigo a trocar, os arquivos novos, o colisor, a pegada e o centro do prédio dentro do .glb antigo (glTF).
   - Nada foi gravado em Assets; sem trava; sem Play.

### Tabela por tipo (depois da limpeza interna)

| Tipo | Qtd | Tri originais | Tri low poly |
|---|---:|---:|---:|
| A | 15 | 2.775.708 | 19.042 |
| B | 12 | 160.786 | 24.616 |
| C | 20 | 348.714 | 39.458 |
| D | 13 | 480.051 | 30.722 |
| E | 12 | 923.078 | 45.524 |
| F | 3 | 260.893 | 4.922 |
| G | 5 | 614.864 | 25.442 |
| H | 1 | 135.581 | 5.726 |
| J | 1 | 364.390 | 2.554 |
| K | 1 | 45.880 | 930 |
| **Total (83 prédios)** | 83 | **6.109.945** | **198.936** |
| Mansão Praca_Casa2 (×4 cópias) | 1 | 304.547 | 5.960 |

### Fotos para o Eduardo aprovar (em `tools/agentes_2026-11-12/o12g/fotos/`)
- `FOLHA_tipoA.jpg … FOLHA_tipoK.jpg` — uma folha por tipo com todos os pares antigo × novo e os triângulos.
- `LADO_A_LADO_tipo<X>_<prédio>.png` — cada um dos prédios do lote B + K; lote A em `LADO_A_LADO_mansao_*` e `LADO_A_LADO_predio*`.
- No Blender (aberto, salvo): fileira `Comparacao_Tipos_LowPoly` em y = −1000 com um original de cada tipo (C, D, F, G, H, E-118) na frente e o low poly atrás; K em (−60/−30, −260); todos os 79 do lote B em `LowPoly_Predios_Novos` (linhas por tipo a partir de y = −260); lote A e mansão nos lugares de ontem.

### O que falta
- Aprovação do Eduardo do lote B + K (as folhas acima).
- Integração no Unity (só com a trava passada pelo coordenador): seguir `exportar/integracao_lp.json`; `otimiza_glb.cs` em todo .glb; NavMesh do Centro; medir antes/depois no Play.
- Observação: as 12 torres com elevador e os 210 prédios da Laje Nova não foram tocados; nada de avatar/NPC entrou.

## 13/11 (10:23–10:45) — INTEGRADO NO UNITY (aprovado pelo Eduardo: lote A, lote B, tipo K e mansão)

Trava recebida do coordenador ("O12G integração"), tudo FORA do Play; trava solta no fim (dono.txt apagado, pasta removida).

- **Cópia datada da cena antes**: `tools/agentes_2026-11-12/o12g_antes/2026-11-13/ReeloCity.unity` (+ .meta), md5 **42eb7591363d528e857fc597a4f6c3f6** (conferido = o que o O12A gravou). NavMesh antigos em `o12g_antes/2026-11-13/NavMeshBairros/` (Centro, Praca, LajeNova).
- O editor estava com a `Abertura.unity` aberta; abri a `ReeloCity.unity` (sem gravar nada na Abertura).
- **Assets novos**: `Assets/PipaVerse/Cenario/LowPoly_Predios/` — `Glb/` (168 .glb: 83 prédios × LOD0/LOD1 + mansão × 2), `Texturas/` (19 PNG, uma a uma: cor sRGB, normal map, máscara URP linear; 1024, comprimidas, mips + streaming), `Materiais/` (25 `LP_*.mat` URP/Lit compartilhados, com instancing; guarda-corpo com recorte e 2 faces). A mansão passou pelo `otimiza_glb.cs` (36 texturas → 8 novas + 28 reaproveitadas; placa 173 MB → 5 MB).
- **Troca** (`tools/ue/rs/o12g_trocar.cs`, ARG `lista`/`teste:`/`todas`):
  - cada prédio antigo saiu **INTEIRO** (raiz `Predio_<nome>` / `CasaNova_*`: peças, LOD1, `_LOD1j`, `lod_t30`, colisores) — **86 raízes trocadas**: 82 prédios + 4 mansões (`CasaNova_Quadras_0435/0436/0437_Praca_Casa2` e `CasaNova_Praca_0521_Praca_Casa2`). Conferido depois: nenhuma malha dos .glb antigos sobrou na cena. A raiz `Predio_3_old_residential_building_4k` já estava vazia (só Transform, prédio tirado antes) e foi apagada.
  - o novo entra no mesmo pai, no centro das peças altas VISÍVEIS do antigo (sem placa/praça), girado como o antigo (giro conferido pela caixa), no chão achado por raio com o antigo desligado (centro + 4 cantos): **nenhum prédio sem chão por baixo** (inclusive os 9 que tinham praça/pódio dentro do .glb).
  - LODGroup (LOD0 até 30% da tela — mansão 25% —, LOD1 até 0,6%), BoxCollider da caixa `_COL` nos 82 prédios, MeshCollider da malha `_COL` (1.606 tri) nas 4 mansões; camada e flags estáticas do antigo; materiais trocados pelos `LP_*` compartilhados (LOD1 da mansão usa os do LOD0).
  - Mansão: posição conferida — caixa nova × antiga com 0,37 m de diferença de centro (as árvores em plano são um pouco mais largas).
- **Triângulos dos prédios na cena** (todas as malhas, todas as cópias): **antes 9.820.591 → depois 261.166** (LOD0 221.538 + LOD1 39.628) = **−97,3%**.
- **NavMesh refeito**: Centro (999 fontes), Praca (2.350; mansão da Praça) e LajeNova (1.614; `Predio1`). As 3 mansões das Quadras (z ≈ 520) ficam fora dos bairros do NavMesh. Conferência no Centro (`gr_nav_centro.cs`): calçada livre 1.312/1.312 com NavMesh; calçada sob outra coisa 816/840.
- **Torres com elevador**: `Elevadores_Torres` com 12 filhos, intactas. **Laje Nova (210 prédios)**: não tocada (só o `CasaNova_LajeNova_0579_Predio1` trocado, como pedido).
- **Cena gravada**: `ReeloCity.unity` md5 **eb60ef01bdf12c608c64e845503833b0** (148,7 MB; antes 181,9 MB). `compilar.py`: **errors 0**. Nenhum .cs novo em Assets. Play não foi aberto.
- Fotos no editor (câmera temporária fora do Play, não gravada): `production/qa/evidence/o12g_unity_*.png`.

### Atenção — sobreposições que JÁ EXISTIAM com os prédios antigos (mesma posição/pegada), para o Eduardo decidir
`tools/agentes_2026-11-12/o12g/sobreposicao.txt` (OverlapBox na caixa de cada prédio novo):
- prédio × prédio (os antigos já se cruzavam no mesmo lugar): `T31_B263` × `190_building`; `95_residential` × `Predio_Q3_032`; `Predio_Q10_103` × `93_mega`.
- `93_mega` cruza a **pista de skate do Centro** (`PF_pista_skate_centro`); `203_genipabu` cruza `Predio_Q4_015` (prédio protegido); `117_kelowna` cruza o `Terraco_02`; `Predio_Q22_073` encosta nas marquises das entradas das torres T3/T5 (não mexi nas torres).
- árvores/palmeiras/postes com colisor dentro de 14 pegadas (ex.: `Palmeira_449` no libertad, `Poste_RE_0509` no 52, `Poste_RE_0576` no 93). Não apaguei (são de outros agentes/rede elétrica).
- Proposta: encolher no Blender os 3 pares que se cruzam e o 93 (pista de skate) até a divisa, e tirar as árvores que ficaram dentro dos prédios — só com ordem.
- Observação: `residencial_a_beira-mar` está de fato em (−209; 233), longe do Centro (é onde o antigo aparecia).
- `git diff ProjectSettings` mostra 4 arquivos alterados (NavMeshAreas, ProjectSettings, QualitySettings, VersionControlSettings...). Não editei nenhum de propósito; o editor regrava ProjectSettings sozinho (memória "Editor regrava ProjectSettings") — conferir antes de qualquer build.

## 13/11 (12h) — Sobreposições corrigidas no Blender (LEI objetos sólidos); Unity NÃO mexido

Decisão do coordenador: encolher até a divisa quem cruza outro prédio, a pista de skate, o Terraco_02, o Predio_Q4_015 (protegido) e as marquises das torres T3/T5. Tudo calculado SÓ lendo o disco (a trava estava com o O12E; não peguei):
- `cena_disco.py` lê a `ReeloCity.unity` gravada (md5 eb60ef01…) com matriz de mundo de cada objeto; `divisas.py` cruza a pegada dos prédios novos com: .asset (m_LocalAABB) do Terraco_02 e do Predio_Q4_015, nós do `RE_Postes.glb` (raiz girada 180°; conferido com o OverlapBox do Unity: 0509/0480/0576 batem), marquises das torres e pista de skate medidas no Blender a partir dos próprios FBX (Torre_T3/T5.fbx, SM_Pista_PISTA_SkateReelo.fbx; Unity x = Blender x, Unity z = Blender y).
- `encolher.py`: pegada INTEIRA (com marquise/sacada); obstáculo fixo → o prédio recua o lado que mais preserva área, com 0,10 m de folga; prédio × prédio → a divisa é o meio da faixa cruzada, cada um recua até ela.

| Prédio | Cruzava | Antes (m) | Depois (m) | Tri depois |
|---|---|---|---|---:|
| 93_mega_moduler | pista de skate (10 m) + Predio_Q10_103 | 33,9 × 21,4 | 33,9 × 8,1 | 1.930 |
| Predio_Q10_103 | 93_mega | 10,5 × 23,3 | 10,5 × 21,4 | 1.622 |
| Predio_Q22_073 | marquises T3/T5 | 18,1 × 17,0 | 17,1 × 16,1 | 2.086 |
| T31_B263 | 190_building | 13,3 × 12,8 | 12,0 × 12,8 | 1.132 |
| 190_building | T31_B263 | 17,1 × 19,5 | 15,7 × 19,5 | 1.652 |
| 117_kelowna | Terraco_02 | 25,8 × 24,5 | 25,8 × 14,5 | 4.154 |
| 203_genipabu | Predio_Q4_015 (protegido, não mexe) | 34,6 × 15,6 | 33,7 × 15,6 | 1.550 |
| 95_residential | Predio_Q3_032 | 20,6 × 14,6 | 18,5 × 14,6 | 3.770 |
| Predio_Q3_032 | 95_residential | 19,7 × 17,1 | 17,5 × 17,1 | 2.386 |

- Refeitos no Blender (ao vivo, MCP, mesmo tipo/cor/semente, "nada dentro" de novo), salvo a cada etapa; coleção `Divisas_antes_depois` em y = −1150 (antes na frente, depois atrás). Fotos: `tools/agentes_2026-11-12/o12g/fotos/DIVISA_ANTES_DEPOIS_<prédio>.png` e `FOLHA_DIVISAS.jpg`.
- Re-exportados SÓ esses 9 para `o12g/exportar/` (`LP_<nome>.glb` + `_LOD1.glb`, mesmos nomes). `integracao_lp.json` ganhou `divisa_13_11` em cada um: **na cena já trocada, mover a raiz `LP_<nome>` para `centro_mundo_unity`** (mesmo y e giro) e reimportar os .glb. Também em `exportar/encolher.json`.
- Observação: o 93 virou uma lâmina de 8 m de fundo (a pista de skate ocupava 10 m do lote dele).

### Árvores, palmeiras e postes dentro das pegadas — `exportar/dentro_das_pegadas.json` (69 itens, nome + caminho + posição + prédio + ação)
- Conta feita com a pegada INTEIRA (com a faixa da marquise/sacada), não só o corpo — por isso dá mais que os 14 prédios do OverlapBox (que olhou só o corpo):
  - árvores/palmeiras: **16 dentro do corpo** + 34 na faixa da marquise/sacada (até 1,5 m da borda) → **APAGAR** (a copa cruzaria a marquise/sacada);
  - postes de iluminação do Centro (`Bairro_Centro/Poste_0xx`): 3 no corpo + 12 na faixa → mover para fora (destino proposto = borda + 0,8 m);
  - postes da rede elétrica (`RE_Postes`): **Poste_RE_0480** (15_nine), **Poste_RE_0509** (52_residential), **Poste_RE_0565** e **Poste_RE_0576** (93_mega) → mover para a calçada mais perto (`destino_proposto`), religando os fios (o `RE_Fiacao` tem de ser refeito nesses vãos).
  - Nenhum destino proposto cai dentro de outro prédio. Conferir a calçada por raio no Unity na hora da troca.
- Cuidado: ~70 postes da rede têm posição mudada na cena (override por instância) que não dá para ligar ao nome lendo o disco; os 4 acima batem com o OverlapBox do Unity. Na troca, ler a posição real no editor.

Unity não foi tocado (sem trava). Blender salvo e FECHADO. `.blend`: 168,5 MB.

## 13/11 (12:50–13:40) — Divisas no Unity (aprovado pelo Eduardo), fora do Play

Trava "O12G lote cena" recebida; cópia datada da cena ATUAL (md5 6edea68ebe531c6b4a20d93249e1dccb, gravada pela f7) em `tools/agentes_2026-11-12/o12g_antes/2026-11-13_divisas/` (+ NavMesh do Centro antigo em `NavMeshBairros/`). A cena aberta no editor era a ReeloCity, sem mudança não salva. Trava solta no fim.

1. **9 prédios encolhidos** (`tools/ue/rs/o12g_div_predios.cs`): .glb novos copiados e reimportados; cada raiz `LP_<nome>` refeita (LOD0/LOD1 novos, LODGroup, BoxCollider do `_COL`, materiais `LP_*`) e posta no `centro_mundo_unity` (mesmo y e giro). Texturas: os prédios não têm textura embutida (materiais `LP_*`), nada para o `otimiza_glb`.
2. **Árvores/palmeiras** (`o12g_div_arvores.cs`): as 50 da lista conferidas pela posição REAL no editor (todas dentro da pegada) e **apagadas**.
3. **Postes** (`o12g_div_postes.cs`): os 15 de iluminação e os 4 da rede foram para a **calçada de superfície** mais perto (raio para baixo acha "Calcadas" na altura do chão, ignorando telhados; cápsula do poste livre; fora de toda pegada — poste da rede a ≥1,6 m por causa da cruzeta; ≥3 m de outro poste). Os da rede só aceitaram lugar de onde **nenhum vão passa por prédio** (cabos na ponta da cruzeta, ±1,3 m):
   - Poste_RE_0480 → (417,72; 531,75) 8,0 m; Poste_RE_0509 → (526,64; 392,55) 7,0 m; Poste_RE_0565 → (430,43; 352,27) 11,8 m; Poste_RE_0576 → (431,62; 355,05) 11,0 m (os dois saíram do lote do 93 para a esquina leste dele).
   - **Fios**: 35 malhas de vão/ramal (`Fios_RE_<a>_<b>`, `Ramal_RE_<id>`, MT/BT/telecom) refeitas: cada vértice anda o deslocamento da ponta, proporcional à posição ao longo do vão (mantém a catenária e a ligação na cruzeta); malhas novas em `Assets/PipaVerse/Cenario/LowPoly_Predios/Fios/`. Conferência: **0 fios atravessando prédio**.
   - Poste_053 (iluminação, B58): o braço entrava no prédio → girado 180° (braço para a rua).
4. **Conferência** (`o12g_div_bracos.cs`, `o12g_div_conferir.cs`): os 19 postes livres (nada cruzando). Prédios: **1 cruzamento restante — LP_93_mega × escada externa do `Terraco_07` (EscadaLaje.006/Corrimao.006, x 397,9–402,4)**, que não estava na lista de antes (só o Terraco_02 tinha aparecido). Correção calculada: recuar o oeste do 93 até x = 402,6 → pegada 29,1 × 8,1 m, centro (417,15; 361,01) — já gravada em `encolher.json`, `predios_params.json` e `exportar/integracao_lp.json`. **NÃO feita**: o Blender com o MCP (porta 9876) é o de outra sessão (`bike_genies_parado_tenis_APROVAR_2026-11-13.blend`); o meu Blender abriu sem MCP e foi fechado sem mudança. Pela regra (Blender só ao vivo pelo MCP) parei e reporto. Falta: gerar o 93 com 29,1 m, exportar, trocar na cena (mesmo script `o12g_div_predios.cs`).
5. **NavMesh do Centro** refeito (952 fontes); calçada livre 1.323/1.323 com NavMesh, sob outra coisa 805/829.
6. **Cena gravada**: md5 **c6f950439f87b9a24021a0d9664ed900**; 86 prédios/mansões novos (LOD0 218.844 + LOD1 39.340 tri); `compilar.py` errors 0; Play não aberto. Fotos (câmera temporária fora do Play): `production/qa/evidence/o12g_divisas_LP_93_mega…png`, `…LP_117_kelowna…png`, `…Poste_RE_0480.png`.

## 13/11 (15:30–16:10) — Defeito do 117 (visual × caixa) achado; 93 refeito; UMA troca pronta (sem trava)

**Causa (lida do disco: cena c6f95043, .glb, .meta e o cache dos setores `Gerado/MalhasSetor`)**:
- Os .glb exportados e importados estão CERTOS (117: LOD0 25,77 × 14,5 m, LOD1 25,03 × 14,5 m; os outros 8 também batem com a medida nova). A cena gravada aponta para as malhas novas.
- O problema está nas **cenas de setor** (geradas 13:26–13:45): o gerador guarda cada malha em `Gerado/MalhasSetor/<guid do .glb>_<fileID>.asset` e **reaproveita o que já existe pelo nome**, sem ver se o .glb mudou. No LOD0 o nome da malha mudou (`….003`), então ele refez; no **LOD1 o fileID ficou igual ao do .glb antigo → ficou o LOD1 VELHO** (117: 25 × 24,5 m, de 10:53). É o que aparece no Play (prédio desenhado com 24,5 m e caixa de 12 m).
- Os mesmos LOD1 velhos estão nos setores dos **9 encolhidos** (todos com data 10:53): 117 (24,5 m em vez de 14,5), Predio_Q10_103 (23,3 em vez de 21,4), 95_residential (19,9 em vez de 18,5), Predio_Q3_032 (19,3 em vez de 17,5), 190 (16,3 em vez de 15,7), T31_B263 (12,5 em vez de 12,0), 203 (33,8 em vez de 33,4), Q22_073 (17,3 em vez de 17,1), 93 (19,8–21 em vez de 8,1).
- Sugestão para quem cuida do gerador de setores: a chave do cache precisa considerar a versão do .glb (hash/data do artefato), senão qualquer .glb reimportado com o mesmo fileID continua velho.

**93_mega** refeito no Blender (MCP livre, ao vivo; salvo; Blender fechado): recuo a oeste até x = 402,6 (escada do Terraco_07 vai até 402,4) → **29,1 × 8,1 × 17,0 m, 1.696 tri**; exportado (`exportar/LP_93_…glb` + `_LOD1`). Foto: `fotos/DIVISA_ANTES_DEPOIS_93_mega_moduler_apartment_building.png`. Os postes 0565/0576 continuam fora (1,9 m do 93 novo).

**Troca única pronta** (não peguei a trava): `tools/agentes_2026-11-12/o12g/troca_final.sh` — cópia datada da cena → .glb do 93 no Assets → `o12g_div_predios.cs` (refaz as 9 raízes, 93 no centro novo 417,149 / 361,014) → `o12g_limpar_cache_setor.cs` (apaga do cache dos setores TODAS as malhas dos 18 .glb dos encolhidos) → `o12g_div_conferir.cs` + `o12g_div_bracos.cs` (lista tem de vir vazia) → NavMesh do Centro → gravar/medir → compilar. **Depois: gerar os setores de novo.**

## 13/11 16:07–16:15 — troca final INTERROMPIDA: o Unity caiu
- Trava recebida 16:07; cópia datada feita (`o12g_antes/2026-11-13_final/ReeloCity.unity`, md5 c6f95043…); os 2 .glb novos do 93 copiados para `Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/` (16:08).
- No passo 2 (`o12g_div_predios.cs`, que reimporta os .glb) o editor deixou de responder: o Editor.log termina com os processos de importação (workers 0 e 2) caindo ("possible crash", erro 10054), erro interno do compilador de shader e o relay do pipeline desligando; o processo Unity.exe não existe mais (16:11). Nenhuma pasta nova em Crashes.
- **A cena NÃO foi gravada**: ReeloCity continua md5 **c6f950439f87b9a24021a0d9664ed900**. Nada do passo 2 em diante foi aplicado (cache dos setores não foi apagado).
- Trava solta. Não reabri o Unity (protocolo de reinício é do coordenador). Para retomar: abrir o editor (ele vai importar os .glb novos do 93), passar a trava e rodar de novo `tools/agentes_2026-11-12/o12g/troca_final.sh` (o `set -e` dele parou porque o rs.sh não respondeu).

## 13/11 16:21–16:35 — troca final APLICADA (Unity reaberto)
- Trava recebida 16:21; editor com a ReeloCity aberta (c6f95043, sem mudança), Unity.exe ~1,65 GB.
- .glb do 93 importados UM POR VEZ (`o12g_importar_um.cs`; memória entre eles 4,0 GB alocada / 5,3 GB reservada, estável); depois `o12g_div_predios_semimport.cs` (mesmo script sem reimportar): 9 raízes refeitas, **93_mega em (417,15; 361,01), 29,1 × 8,1 m**.
- `o12g_limpar_cache_setor.cs`: **117 malhas velhas apagadas** do cache dos setores (`Gerado/MalhasSetor`, LOD0 e LOD1 dos 9 encolhidos) — os setores têm de ser gerados de novo.
- Conferência: prédios 82 com **0** cruzamentos (inclui 93 × Terraco_07); 19 postes com **0** cruzamentos.
- NavMesh do Centro refeito (calçada livre 1.323/1.323; sob outra coisa 805/829).
- **Cena gravada: md5 8f38cea19dc75946ffd9320c107860df**; tri dos prédios LOD0 218.610 + LOD1 39.314; `compilar.py` errors 0; Play não aberto; trava solta. (O "5 malhas antigas" da medição é falso positivo: é o próprio `LP_Predio1.glb`, cujo nome termina em "Predio1.glb".)
