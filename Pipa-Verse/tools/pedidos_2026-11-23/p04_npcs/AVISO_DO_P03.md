# AVISO do P03 para o P04: bancos e cadeiras que o P03 muda (24/11)

**O P03 não move, não gira e não troca a malha de nenhum banco nem cadeira.** Ele muda só o COLISOR no Play:
- O objeto de rua da cena do setor que chegava sem colisor (o colisor dele ficou no núcleo como `<nome>_colisor`) passa a ter uma CÓPIA desse colisor: mesma malha, mesma posição, mesmo giro.
- O `<nome>_colisor` do núcleo é DESLIGADO enquanto o objeto existe e volta quando a cena do setor sai (`ColisorDoSetorNoObjeto.cs`, chamado pelo `InstaladorObjetosRua.Instalar`).
- Para quem mede o assento por raio: o sólido continua no mesmo lugar e com a mesma forma. Só deixa de haver dois (antes havia a caixa nova + o fantasma).
- Banco quebrado: o colisor do núcleo fica desligado. Ninguém pode sentar no lugar vazio (antes, a NPC sentava no ar).
- **Cadeiras: nenhuma** (nenhuma cadeira tem colisor no núcleo).

## Os 92 bancos afetados (nome, célula, posição no mundo)

| banco | célula | posição |
|---|---|---|
| Banco.003 | Perto_10_5 | (521.077;6.150;303.512) |
| Banco_bosque_10 | Perto_12_8 | (642.701;0.000;408.535) |
| Banco_passeio_016 | Perto_13_-1 | (694.709;0.120;-3.700) |
| Banco_passeio_014 | Perto_13_0 | (675.686;0.120;43.895) |
| Banco_passeio_015 | Perto_13_0 | (670.655;0.120;18.661) |
| Banco_027 | Perto_13_1 | (681.000;0.100;70.200) |
| Banco_026 | Perto_13_1 | (671.000;0.100;70.200) |
| Banco_passeio_012 | Perto_13_1 | (679.031;0.120;68.796) |
| Banco_passeio_013 | Perto_13_1 | (675.212;0.120;56.635) |
| Banco_025 | Perto_13_1 | (661.000;0.100;70.200) |
| Banco_bosque_04 | Perto_13_5 | (695.691;0.000;280.234) |
| Banco_bosque_03 | Perto_13_6 | (670.474;0.000;314.043) |
| Banco_bosque_02 | Perto_13_7 | (680.947;0.000;358.859) |
| Banco_palco_2 | Perto_13_7 | (683.213;0.000;394.626) |
| Banco_palco_1 | Perto_13_7 | (668.255;0.000;396.276) |
| Banco_bosque_01 | Perto_13_7 | (651.997;0.000;395.962) |
| Banco_bosque_08 | Perto_13_7 | (681.429;0.000;383.506) |
| Banco_palco_5 | Perto_13_8 | (693.904;0.000;431.201) |
| Banco_bosque_09 | Perto_13_8 | (652.055;0.000;411.364) |
| Banco_palco_3 | Perto_13_8 | (695.732;0.000;402.978) |
| Banco_palco_4 | Perto_13_8 | (699.954;0.000;417.422) |
| Banco_passeio_011 | Perto_14_1 | (720.677;0.120;93.147) |
| Banco_passeio_010 | Perto_14_1 | (733.136;0.120;89.503) |
| Banco_passeio_009 | Perto_14_1 | (745.729;0.120;86.356) |
| Banco_bosque_05 | Perto_14_5 | (734.353;0.000;284.390) |
| Banco_bosque_06 | Perto_14_6 | (742.367;0.000;318.106) |
| Banco_alameda_12 | Perto_14_7 | (712.051;0.000;398.372) |
| Banco_alameda_14 | Perto_14_7 | (739.797;0.000;356.777) |
| Banco_alameda_13 | Perto_14_7 | (745.121;0.000;360.328) |
| Banco_bosque_07 | Perto_14_7 | (714.162;0.000;350.499) |
| Banco_alameda_2 | Perto_14_7 | (725.924;0.000;377.574) |
| Banco_alameda_1 | Perto_14_7 | (731.248;0.000;381.126) |
| Banco_alameda_11 | Perto_14_8 | (717.375;0.000;401.923) |
| Banco_035 | Perto_15_-1 | (772.500;0.100;-32.000) |
| Banco_passeio_017 | Perto_15_-1 | (754.572;0.120;-19.878) |
| Banco_034 | Perto_15_-1 | (751.500;0.100;-38.000) |
| Banco_036 | Perto_15_-1 | (772.500;0.100;-38.000) |
| Banco_passeio_019 | Perto_15_-1 | (792.622;0.120;-17.402) |
| Banco_passeio_018 | Perto_15_-1 | (767.226;0.120;-17.524) |
| Banco_033 | Perto_15_-1 | (751.500;0.100;-32.000) |
| Banco_037 | Perto_15_1 | (759.000;0.100;97.000) |
| Banco_passeio_007 | Perto_15_1 | (784.555;0.120;82.794) |
| Banco_038 | Perto_15_1 | (781.000;0.100;97.000) |
| Banco_passeio_006 | Perto_15_1 | (797.543;0.120;82.260) |
| Banco_passeio_008 | Perto_15_1 | (758.644;0.120;84.911) |
| Banco_alameda_18 | Perto_15_5 | (795.290;0.000;273.587) |
| Banco_alameda_6 | Perto_15_5 | (781.417;0.000;294.385) |
| Banco_alameda_5 | Perto_15_5 | (786.741;0.000;297.936) |
| Banco_alameda_15 | Perto_15_6 | (772.868;0.000;318.734) |
| Banco_alameda_4 | Perto_15_6 | (753.670;0.000;335.979) |
| Banco_alameda_16 | Perto_15_6 | (767.544;0.000;315.182) |
| Banco_alameda_3 | Perto_15_6 | (758.995;0.000;339.531) |
| Banco_passeio_022 | Perto_16_-1 | (830.110;0.120;-9.880) |
| Banco_passeio_021 | Perto_16_-1 | (818.333;0.120;-15.123) |
| Banco_passeio_020 | Perto_16_-1 | (805.515;0.120;-17.229) |
| Banco_passeio_005 | Perto_16_1 | (810.466;0.120;81.263) |
| Banco_passeio_004 | Perto_16_1 | (843.497;0.120;66.054) |
| Banco_alameda_17 | Perto_16_5 | (800.614;0.000;277.139) |
| Banco_passeio_001 | Perto_17_0 | (876.004;0.120;48.953) |
| Banco_032 | Perto_17_0 | (889.000;0.100;14.000) |
| Banco_passeio_024 | Perto_17_0 | (879.580;0.120;28.755) |
| Banco_passeio_023 | Perto_17_0 | (853.871;0.120;0.443) |
| Banco_031 | Perto_17_0 | (889.000;0.100;42.000) |
| Banco_028 | Perto_17_1 | (869.800;0.100;90.000) |
| Banco_passeio_003 | Perto_17_1 | (856.304;0.120;63.895) |
| Banco_passeio_002 | Perto_17_1 | (868.279;0.120;59.184) |
| Banco_029 | Perto_17_1 | (869.800;0.100;98.000) |
| Banco_030 | Perto_17_2 | (869.800;0.100;106.000) |
| Banco.001 | Perto_4_4 | (248.161;6.150;247.662) |
| Banco_madeira2.004 | Perto_6_5 | (329.146;0.150;282.076) |
| Banco_madeira2.003 | Perto_6_5 | (329.146;0.150;280.876) |
| Banco_madeira1.007 | Perto_6_5 | (322.986;0.150;284.427) |
| Banco_madeira1.006 | Perto_6_5 | (322.986;0.150;283.627) |
| Banco_madeira1.009 | Perto_6_5 | (322.986;0.150;286.027) |
| Banco_madeira1.008 | Perto_6_5 | (322.986;0.150;285.227) |
| Banco_madeira2.006 | Perto_6_5 | (329.146;0.150;289.578) |
| Banco_madeira1.010 | Perto_6_5 | (322.986;0.150;286.827) |
| Banco_madeira2.005 | Perto_6_5 | (329.146;0.150;288.378) |
| Banco_madeira2 | Perto_7_5 | (397.173;0.150;262.580) |
| Banco_madeira2.001 | Perto_7_5 | (397.173;0.150;261.680) |
| Banco_madeira1.002 | Perto_7_5 | (393.509;0.150;253.804) |
| Banco_madeira2.002 | Perto_7_5 | (397.173;0.150;260.780) |
| Banco_madeira1 | Perto_7_5 | (386.181;0.150;253.804) |
| Banco_madeira1.001 | Perto_7_5 | (386.981;0.150;253.804) |
| Banco_madeira1.003 | Perto_7_5 | (394.309;0.150;253.804) |
| Banco.006 | Perto_7_7 | (392.014;3.150;360.107) |
| Banco.002 | Perto_8_6 | (439.826;3.150;321.204) |
| Banco.004 | Perto_8_8 | (427.564;3.150;441.656) |
| Banco | Perto_8_9 | (421.720;3.150;485.805) |
| Banco_madeira1.004 | Perto_9_5 | (465.409;0.150;258.912) |
| Banco_madeira1.005 | Perto_9_5 | (466.609;0.150;258.912) |
| Banco.007 | Perto_9_8 | (481.927;6.150;451.613) |

Total: 92 bancos. Também 82 postes de rua (não são assento). A tabela completa está em `tools/pedidos_2026-11-23/p03_bancos/pares_disco.tsv`.
