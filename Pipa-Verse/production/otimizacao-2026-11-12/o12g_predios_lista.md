# O12G — Prédios a substituir por low poly nosso (12/11/2026)

Fonte: caixa de cada `.glb` medida nos accessors do glTF (`tools/agentes_2026-11-12/o12g/glb_medidas.py`, só leitura), em metros, eixos do Unity (largura = X, fundo = Z, altura = Y). Os .glb estão na escala da cena (escala 1; conferido em `tools/predios_centro/distribuicao*.json`, que usa as mesmas larguras/fundos/alturas). Triângulos = LOD0 de cada arquivo. Dados brutos: `tools/agentes_2026-11-12/o12g/predios_lista.json`.

## O que fica (não é trocado)

- **As 12 torres do Centro com elevador** (`Elevadores_Centro.blend`, `Environment/Centro/Elevadores/Torre_T*.fbx`): ficam, ordem do Eduardo. Nenhuma delas está na lista abaixo.
- `ReeloCity/Malhas/LajeNova_v2_LN_Predios.asset`: são os 210 prédios da Laje Nova feitos pelo nosso gerador; média de **≈ 2,5–3,3 mil tri por prédio**, já dentro do alvo (a auditoria marca ✅). **Não entram** — trocar não reduz.
- `ReeloCity/Malhas/LN_Predios.asset` não é prédio: é a `CaixaGLB` (caixa d'água) da Vila, 4 mil tri × 114. É prop: proposta de 150–300 tri, fora desta lista (fica anotado no relatório).

## Os 10 tipos novos (gerador paramétrico: cada prédio sai na pegada e na altura exatas do que substitui; cor, nº de andares, ritmo de janelas, sacadas e térreo variam por semente para não repetir)

| Tipo | Descrição | Alvo tri | Qtd |
|---|---|---|---:|
| **A** | Sobrado comercial (térreo loja com porta de aço + 1–3 pav. residência, platibanda) | 2–3 mil | 14 |
| **B** | Predinho residencial de 5 pav. sem elevador (reboco pintado, janela de correr, caixa d'água sobre a laje) | 2,5–3,5 mil | 12 |
| **C** | Prédio misto 6–7 pav. (lojas no térreo com marquise, sacadas pequenas, reboco + faixa de pastilha) | 3–4,5 mil | 20 |
| **D** | Residencial 8 pav. (pastilha, sacadas com guarda-corpo, casa de máquinas + caixa d'água) | 3,5–5 mil | 13 |
| **E** | Residencial 9–10 pav. (pilotis/portaria, sacadas alternadas, pastilha + reboco) | 4–5,5 mil | 9 |
| **F** | Comercial/escritórios 11–12 pav. (janelas em fita de alumínio, peitoril em pastilha, térreo com lojas) | 4–6 mil | 3 |
| **G** | Edifício alto residencial 13–19 pav. (torre com sacadas, coroamento, caixa d'água) | 5–7 mil | 5 |
| **H** | Edifício comercial alto 20–30 pav. (fachada de vidro com brises, embasamento de lojas) | 6–8 mil | 1 |
| **I** | Comercial baixo e largo 1–3 pav. (loja/galeria de rua, várias portas de aço, letreiros) | 2–3,5 mil | 2 |
| **J** | Conjunto residencial em lâmina (bloco comprido 6–10 pav., circulação aberta, caixa d'água dupla) | 5–8 mil | 4 |

Regra usada para o tipo (altura h, maior lado L): h ≤ 14,5 m → A (ou I se a área ≥ 600 m²); h > 60 → H; 36–60 → G; 32–36 → F; L ≥ 30 m → J; 14,5–17 → B; 17–23 → C; 23–26 → D; 26–32 → E.

## Lista (83 prédios, 6.11 M tri no LOD0 hoje; alvo ≈ 0.35 M)

| # | Arquivo (Assets/PipaVerse/Cenario/…) | Larg × Fundo × Alt (m) | ~Pav. | Tri hoje | Tipo novo |
|---:|---|---|---:|---:|:---:|
| 1 | `ReeloCity/PrediosCentro/248_classic_argentine_corner_building_3d_iso.glb` | 16.6 × 13.1 × 8.1 | 2 | 120.000 | A |
| 2 | `ReeloCity/PrediosCentro/B154_predio_2.glb` | 17.3 × 13.2 × 8.6 | 2 | 2.051 | A |
| 3 | `ReeloCity/PrediosCentro/55_textured_3_story_plaster_building.glb` | 20.5 × 12.4 × 9.8 | 3 | 22.645 | A |
| 4 | `ReeloCity/PrediosCentro/T31/T31_B356.glb` | 19.6 × 19.3 × 10.4 | 3 | 8.674 | A |
| 5 | `ReeloCity/PrediosCentro/190_building.glb` | 17.1 × 19.5 × 12.9 | 4 | 39.276 | A |
| 6 | `ReeloCity/PrediosCentro/B75_one_facade_building.glb` | 9.0 × 6.8 × 13.0 | 4 | 175.906 | A |
| 7 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_046.glb` | 14.3 × 19.3 × 13.4 | 4 | 9.828 | A |
| 8 | `ReeloCity/PrediosCentro/Reais/Predio_Q25_052.glb` | 12.5 × 18.2 × 13.4 | 4 | 8.610 | A |
| 9 | `ReeloCity/PrediosCentro/Reais/Predio_Q25_100.glb` | 14.6 × 19.6 × 13.4 | 4 | 10.944 | A |
| 10 | `ReeloCity/PrediosCentro/Reais/Predio_Q4_041.glb` | 26.1 × 16.4 × 13.4 | 4 | 15.748 | A |
| 11 | `ReeloCity/PrediosCentro/T31/T31_B263.glb` | 13.3 × 12.8 × 13.4 | 4 | 7.264 | A |
| 12 | `ReeloCity/PrediosCentro/libertad_-_edificio_c.glb` | 24.1 × 14.4 × 14.1 | 4 | 783.505 | A |
| 13 | `CasasNovas/Predio1.glb` | 24.1 × 14.4 × 14.1 | 4 | 383.186 | A |
| 14 | `ReeloCity/PrediosCentro/3_old_residential_building_4k.glb` | 19.5 × 11.5 × 14.4 | 4 | 276.674 | A |
| 15 | `ReeloCity/PrediosCentro/Reais/Predio_Q12_028.glb` | 25.1 × 15.6 × 16.4 | 5 | 21.296 | B |
| 16 | `ReeloCity/PrediosCentro/Reais/Predio_Q13_076.glb` | 23.7 × 15.4 × 16.4 | 5 | 16.716 | B |
| 17 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_023.glb` | 14.4 × 17.8 × 16.4 | 5 | 12.458 | B |
| 18 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_047.glb` | 14.2 × 15.9 × 16.4 | 5 | 12.284 | B |
| 19 | `ReeloCity/PrediosCentro/Reais/Predio_Q22_073.glb` | 18.0 × 17.0 × 16.4 | 5 | 14.150 | B |
| 20 | `ReeloCity/PrediosCentro/Reais/Predio_Q23_120.glb` | 11.7 × 20.0 × 16.4 | 5 | 11.894 | B |
| 21 | `ReeloCity/PrediosCentro/Reais/Predio_Q26_083.glb` | 24.1 × 10.8 × 16.4 | 5 | 15.534 | B |
| 22 | `ReeloCity/PrediosCentro/Reais/Predio_Q3_030.glb` | 13.3 × 21.2 × 16.4 | 5 | 11.034 | B |
| 23 | `ReeloCity/PrediosCentro/Reais/Predio_Q4_040.glb` | 13.2 × 19.8 × 16.4 | 5 | 9.960 | B |
| 24 | `ReeloCity/PrediosCentro/T31/T31_53.glb` | 13.6 × 12.7 × 16.4 | 5 | 10.446 | B |
| 25 | `ReeloCity/PrediosCentro/T31/T31_B156.glb` | 15.1 × 14.8 × 16.4 | 5 | 11.348 | B |
| 26 | `ReeloCity/PrediosCentro/T31/T31_B261.glb` | 15.0 × 16.7 × 16.4 | 5 | 13.666 | B |
| 27 | `ReeloCity/PrediosCentro/Reais/Predio_Q10_103.glb` | 10.5 × 23.3 × 19.4 | 6 | 11.968 | C |
| 28 | `ReeloCity/PrediosCentro/Reais/Predio_Q12_081.glb` | 12.8 × 20.9 × 19.4 | 6 | 13.762 | C |
| 29 | `ReeloCity/PrediosCentro/Reais/Predio_Q15_102.glb` | 20.9 × 10.2 × 19.4 | 6 | 20.696 | C |
| 30 | `ReeloCity/PrediosCentro/Reais/Predio_Q20_029.glb` | 13.0 × 18.4 × 19.4 | 6 | 13.060 | C |
| 31 | `ReeloCity/PrediosCentro/Reais/Predio_Q3_034.glb` | 26.5 × 18.5 × 19.4 | 6 | 28.166 | C |
| 32 | `ReeloCity/PrediosCentro/Reais/Predio_Q7_086.glb` | 21.2 × 14.1 × 19.4 | 6 | 16.962 | C |
| 33 | `ReeloCity/PrediosCentro/Reais/Predio_Q7_096.glb` | 21.8 × 17.9 × 19.4 | 6 | 18.446 | C |
| 34 | `ReeloCity/PrediosCentro/Reais/Predio_Q11_098.glb` | 11.0 × 26.7 × 22.4 | 7 | 17.526 | C |
| 35 | `ReeloCity/PrediosCentro/Reais/Predio_Q14_118.glb` | 18.2 × 10.7 × 22.4 | 7 | 22.560 | C |
| 36 | `ReeloCity/PrediosCentro/Reais/Predio_Q17_077.glb` | 15.3 × 15.1 × 22.4 | 7 | 13.674 | C |
| 37 | `ReeloCity/PrediosCentro/Reais/Predio_Q18_092.glb` | 13.1 × 15.8 × 22.4 | 7 | 13.344 | C |
| 38 | `ReeloCity/PrediosCentro/Reais/Predio_Q20_113.glb` | 16.5 × 11.8 × 22.4 | 7 | 17.966 | C |
| 39 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_065.glb` | 17.7 × 17.7 × 22.4 | 7 | 20.846 | C |
| 40 | `ReeloCity/PrediosCentro/Reais/Predio_Q3_032.glb` | 19.7 × 17.2 × 22.4 | 7 | 18.050 | C |
| 41 | `ReeloCity/PrediosCentro/Reais/Predio_Q3_108.glb` | 17.0 × 19.3 × 22.4 | 7 | 21.860 | C |
| 42 | `ReeloCity/PrediosCentro/Reais/Predio_Q4_036.glb` | 14.2 × 18.5 × 22.4 | 7 | 14.472 | C |
| 43 | `ReeloCity/PrediosCentro/Reais/Predio_Q4_038.glb` | 16.7 × 15.8 × 22.4 | 7 | 19.722 | C |
| 44 | `ReeloCity/PrediosCentro/Reais/Predio_Q6_110.glb` | 13.8 × 11.3 × 22.4 | 7 | 16.558 | C |
| 45 | `ReeloCity/PrediosCentro/Reais/Predio_Q7_025.glb` | 17.6 × 13.3 × 22.4 | 7 | 15.440 | C |
| 46 | `ReeloCity/PrediosCentro/T31/T31_257.glb` | 12.4 × 15.7 × 22.4 | 7 | 13.636 | C |
| 47 | `ReeloCity/PrediosCentro/167_a_bim_solution_residential_building_mode.glb` | 25.1 × 19.5 × 23.7 | 7 | 145.502 | D |
| 48 | `ReeloCity/PrediosCentro/B58_apartamento_residencial.glb` | 16.7 × 23.5 × 23.9 | 8 | 130.719 | D |
| 49 | `ReeloCity/PrediosCentro/Reais/Predio_Q18_026.glb` | 16.7 × 18.9 × 25.4 | 8 | 18.542 | D |
| 50 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_048.glb` | 14.1 × 16.2 × 25.4 | 8 | 15.990 | D |
| 51 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_055.glb` | 17.2 × 14.3 × 25.4 | 8 | 16.850 | D |
| 52 | `ReeloCity/PrediosCentro/Reais/Predio_Q22_093.glb` | 16.8 × 15.4 × 25.4 | 8 | 17.258 | D |
| 53 | `ReeloCity/PrediosCentro/Reais/Predio_Q25_101.glb` | 17.3 × 12.2 × 25.4 | 8 | 15.940 | D |
| 54 | `ReeloCity/PrediosCentro/Reais/Predio_Q3_106.glb` | 22.4 × 21.1 × 25.4 | 8 | 30.132 | D |
| 55 | `ReeloCity/PrediosCentro/Reais/Predio_Q6_111.glb` | 15.5 × 10.0 × 25.4 | 8 | 13.592 | D |
| 56 | `ReeloCity/PrediosCentro/Reais/Predio_Q9_014.glb` | 22.7 × 10.1 × 25.4 | 8 | 21.408 | D |
| 57 | `ReeloCity/PrediosCentro/T31/T31_131.glb` | 9.5 × 12.6 × 25.4 | 8 | 10.960 | D |
| 58 | `ReeloCity/PrediosCentro/T31/T31_B143.glb` | 19.9 × 17.0 × 25.4 | 8 | 29.128 | D |
| 59 | `ReeloCity/PrediosCentro/T31/T31_B49.glb` | 13.8 × 13.6 × 25.4 | 8 | 14.030 | D |
| 60 | `ReeloCity/PrediosCentro/residencial_a_beira-mar.glb` | 22.0 × 24.8 × 27.7 | 9 | 51.928 | E |
| 61 | `ReeloCity/PrediosCentro/95_residential_complex_modern_apartment_bui.glb` | 21.2 × 15.5 × 27.9 | 9 | 85.815 | E |
| 62 | `ReeloCity/PrediosCentro/99_tower_residential_modern_apartment_build.glb` | 20.6 × 26.3 × 27.9 | 9 | 148.308 | E |
| 63 | `ReeloCity/PrediosCentro/Reais/Predio_Q11_021.glb` | 13.1 × 18.2 × 28.4 | 9 | 19.564 | E |
| 64 | `ReeloCity/PrediosCentro/Reais/Predio_Q22_067.glb` | 15.8 × 12.7 × 28.4 | 9 | 16.338 | E |
| 65 | `ReeloCity/PrediosCentro/52_residential_complex_modern_apartment_bui.glb` | 12.8 × 15.7 × 28.7 | 9 | 328.619 | E |
| 66 | `ReeloCity/PrediosCentro/Reais/Predio_Q14_116.glb` | 16.1 × 10.4 × 31.4 | 10 | 18.942 | E |
| 67 | `ReeloCity/PrediosCentro/Reais/Predio_Q21_050.glb` | 21.8 × 18.0 × 31.4 | 10 | 29.092 | E |
| 68 | `ReeloCity/PrediosCentro/T31/T31_B262.glb` | 21.5 × 21.1 × 31.4 | 10 | 29.494 | E |
| 69 | `ReeloCity/PrediosCentro/72_high_rise_office_building.glb` | 37.1 × 18.4 × 33.2 | 11 | 16.963 | F |
| 70 | `ReeloCity/PrediosCentro/15_nine_story_building_of_the_post_soviet.glb` | 14.9 × 22.8 × 34.3 | 11 | 216.738 | F |
| 71 | `ReeloCity/PrediosCentro/Reais/Predio_Q26_082.glb` | 13.7 × 15.7 × 34.4 | 11 | 27.192 | F |
| 72 | `ReeloCity/PrediosCentro/T31/T31_B116.glb` | 16.0 × 17.6 × 37.4 | 12 | 23.200 | G |
| 73 | `ReeloCity/PrediosCentro/sanzio_-_predio.glb` | 28.8 × 20.4 × 41.6 | 13 | 76.123 | G |
| 74 | `ReeloCity/PrediosCentro/83_residential_complex_modern_apartment_bui.glb` | 20.3 × 30.3 × 42.5 | 14 | 38.795 | G |
| 75 | `ReeloCity/PrediosCentro/117_kelowna_3d_residential_tower_demo_okn3d.glb` | 25.8 × 24.5 × 44.9 | 14 | 405.128 | G |
| 76 | `ReeloCity/PrediosCentro/111_residential_complex_modern_apartment_bui.glb` | 26.8 × 22.0 × 57.0 | 19 | 71.618 | G |
| 77 | `ReeloCity/PrediosCentro/70_commercial_building.glb` | 38.2 × 19.6 × 90.6 | 30 | 135.581 | H |
| 78 | `ReeloCity/PrediosCentro/137_pr_dio_para_sketchfab.glb` | 39.0 × 44.2 × 7.7 | 2 | 45.880 | I |
| 79 | `ReeloCity/PrediosCentro/203_genipabu_build.glb` | 35.2 × 22.0 × 11.0 | 3 | 911.397 | I |
| 80 | `ReeloCity/PrediosCentro/93_mega_moduler_apartment_building.glb` | 34.1 × 21.6 × 17.0 | 5 | 364.390 | J |
| 81 | `ReeloCity/PrediosCentro/118_residential_complex_modern_apartment_bui.glb` | 37.2 × 19.0 × 26.1 | 8 | 60.667 | J |
| 82 | `ReeloCity/PrediosCentro/96_background_residential_building_03.glb` | 36.3 × 18.6 × 26.6 | 8 | 85.940 | J |
| 83 | `ReeloCity/PrediosCentro/73_residential_complex_modern_apartment_bui.glb` | 32.8 × 45.6 × 28.1 | 9 | 48.371 | J |

Observações:
- `CasasNovas/Predio1.glb` tem a mesma caixa (24,1 × 14,4 × 14,1) e os mesmos 32 materiais do `libertad_-_edificio_c.glb`: é uma cópia dele. Os dois recebem o mesmo tipo A, com cores diferentes.
- Os níveis distantes (`PrediosCentro/LOD/*_LOD1.asset`, `Predio1_LOD1.glb`) e as pastas `Comprimido/` saem junto com o original. O LOD1 novo será gerado do low poly (15–25%: 500–1.500 tri).
- `PrediosCentro/Reais` (46) e `T31` (11) foram feitos por gerador nosso (b_predio_real.py / t31_gerar2), mas pesam 7–30 mil tri e repetem texturas embutidas em cada .glb; entram na troca como mandado.
- Lote A (para mostrar logo): mansão `Praca_Casa2` + 3 tipos (A em `libertad_-_edificio_c`, B em `Predio_Q21_047`, E em `52_residential_complex…`).
