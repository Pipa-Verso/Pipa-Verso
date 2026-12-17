# t22 — "Esse prédio ta todo bugado." (12/11/2026)

**Status: AGUARDA APROVAÇÃO DO EDUARDO (modelo novo no Blender).** O Unity ainda NÃO foi alterado. A prova no Play não foi feita: o editor caiu.

## O que ele pediu
Foto `tools/agentes_12-11/imagens/t22_predio_bugado.png`: a torre bege/laranja do Centro tem faixas cinza lisas no lugar das janelas, sem profundidade nenhuma.

## Causa (procurei no código, na cena e nos assets)
- Não é LOD, HLOD nem textura faltando: o MODELO é assim mesmo. As torres com estilo `bege_bandas` e `vidro_cinza` (`tools/centro/gerar_centro_blender.py`, função `torre()`, ~linha 858) fazem as "janelas" com UM quad de vidro plano a 2 cm da parede (faixa de 1,7 m por andar) e pilastras a cada 6 m. Não há esquadria, peitoril nem recuo. É exatamente o que aparece na foto.
- No Unity essas faixas são a `Janelas_elev` do `Assets/PipaVerse/Environment/Centro/Elevadores/Models/Torre_Tn.fbx`. Quando os elevadores foram integrados em 09/10 (`tools/ue/rs/elev_integrar.cs`), o script desligou o Corpo e as Janelas originais e pôs no lugar as cópias do gerador procedural (`Torre_Tn.json`, campo `substitui`). Essa troca também desfez a fachada de escritório que tinha sido aplicada em 07/10 (`tools/ue/rs/fachada_escritorio.cs`).
- Torres com o mesmo defeito, conferidas pela planta (`tools/centro/planta_centro.py`) e pelas malhas:
  - bege: T1 (28 andares, a da foto: Torre_T1_NO_torre_bege, x≈303 z≈467), T4, T6, T10 e T11;
  - cinza: T2 e T7.
  - Ficam como estão: T3 e T9 (cortina de vidro com montantes), T5 e T12 (janelas individuais com moldura) e T8 (redonda).
- Não precisei mexer em streaming/setores. As torres não têm LODGroup, então o que se vê de perto já era o próprio modelo.

## O que fiz (Blender via MCP, Blender visível, com a trava do Blender, que já foi solta e o Blender fechado)
- Arquivo de aprovação: **`D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Centro\Torres_Fachada_APROVAR_2026-11-12.blend`**. Nele estão as 7 torres, importadas do mesmo `Torre_Tn.fbx` que está no Unity, nas coordenadas do jogo.
- Gerador: `tools/agentes_12-11/t22_predio/fachada_torres.py` (`refazer("T1")` etc.). Em cada torre ele:
  - apaga as faixas planas da `Janelas_elev`. As pilastras ficam, já com o corte da entrada do elevador;
  - cria a `Fachada_Tn` com:
    - vigas e peitoris salientes 0,25 m entre os andares, com o vidro recuado (profundidade real);
    - pingadeira de granito;
    - esquadria de alumínio de correr, com 2 folhas em trilhos diferentes e bandeira fixa, em módulos de ~1,5 m;
    - vidro semitransparente com o fundo da sala atrás (escuro, persiana ou cortina);
    - cerca de 14% das folhas abertas e cerca de 7% de splits de ar-condicionado com mão-francesa;
  - cria a `Fachada_Tn_LOD1` para longe: a mesma volumetria, só com vidro e fundo.
- Entrada, recepção, marquise, letreiro "TORRE Tn" e saída do topo ficam intactos. Medi:
  - nenhum módulo bateu na recepção ou na marquise (0 pulados);
  - a fachada termina exatamente na laje, 1,2 m abaixo do topo da platibanda, nas 7 torres;
  - a quina fecha sem fresta;
  - o peitoril não entra na pilastra;
  - nada flutua: tudo está apoiado na face do Corpo.
- Polígonos LOD0 / LOD1:

  | Torre | LOD0 | LOD1 |
  |---|---|---|
  | T1 | 93 mil | 3,1 mil |
  | T6 | 79 mil | 2,6 mil |
  | T10 | 65 mil | 2,2 mil |
  | T4 | 49 mil | 1,9 mil |
  | T11 | 47 mil | 1,6 mil |
  | T7 | 42 mil | 1,5 mil |
  | T2 | 33 mil | 1,3 mil |

## Medição antes / depois
- ANTES: 1 quad liso por andar por face (T1: 486 faces de faixa plana), 0 mm de recuo, sem esquadria.
- DEPOIS (Blender): T1 com 1.728 módulos de esquadria, vidro recuado 0,15–0,23 m atrás da viga, 243 folhas abertas e 105 splits.

## Prints
- ANTES (foto do Eduardo no jogo): `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t22_predio\fotos\antes_foto_do_eduardo.png`
- DEPOIS, no Blender, para aprovação (pasta `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t22_predio\fotos\`):
  - `blender_T1_como_foto_do_eduardo.png`: mesmo ângulo da foto, de baixo
  - `blender_T1_janelas_perto.png`
  - `blender_T1_quina.png`
  - `blender_T1_entrada.png`: entrada do elevador intacta
  - `blender_T2_cinza.png`
  - `blender_todas_7_torres.png`
- Play: NÃO houve print.
  - Peguei a trava às 12:55 e entrei no Play (`db_entrar_cidade`).
  - O EDITOR CAIU às 12:59 durante a carga da ReeloCity: crash Vulkan sem memória de vídeo (`vk::ImageManager::Upload`, centenas de "Suboptimal memory type ... low memory"). Dump em `C:/Users/USURIO~2/AppData/Local/Temp/Unity/Editor/Crashes/Crash_2026-11-12_155942620`.
  - É o mesmo tipo de queda das 10:00 (Crash_2026-11-12_130004579).
  - Na hora rodava junto um build em lote do PipaVerse-Web (PID 28548) dividindo a GPU.
  - Nada meu tinha sido aplicado no Unity, então não houve código ou cena para desfazer.
  - O save foi conferido com `cmp`: jogador.json e .bak iguais. A trava foi solta às 13:15.
  - **O editor do PipaVerse-Unity63 está FECHADO: o coordenador precisa reabri-lo.**
- ProjectSettings: há Quality/ProjectSettings/NavMeshAreas modificados, mas são de antes da minha sessão (00:27 e 09:33). Não mexi.
- Trava do Unity: t14 ficou com ela das 11:05 às ~12:07 (o editor travou às 11:13, segundo a nota dele) e t09 das 12:18 às 12:55. As duas passaram de 25 min.

## Depois do "aprovado" (preparado, NÃO rodado)
1. No Blender (MCP), com o arquivo de aprovação aberto, rodar `tools/agentes_12-11/t22_predio/exportar_fachadas.py`. Ele gera `tools/agentes_12-11/t22_predio/unity/Torre_Tn_Fachada.fbx` com a fachada, o LOD1 e as pilastras.
2. Copiar os FBX para `Assets/PipaVerse/Environment/Centro/Elevadores/Models/Fachadas/` e passar pelo otimiza.
3. Rodar `tools/agentes_12-11/t22_predio/t22_fachada_integrar.cs` (copiar para `tools/ue/rs/`), fora do Play, com a trava. Ele:
   - APAGA a `Janelas_elev` das 7 torres;
   - instancia a fachada no `Elevador_Tn` com LODGroup (perto LOD0, longe LOD1);
   - reaproveita a parede do Corpo_elev e a esquadria antiga e cria os materiais novos `Fachada_*`.
4. Prova no Play: `tools/ue/rs/t22_torres.cs` (lista as torres e as peças) e `tools/ue/rs/t22_olhar.cs` (câmera do jogo olhando a torre, sem câmera temporária). Teleporte T1: `bash tel.sh pos "330;0.2;452"`, olhar `305;40;467;6`.

## Arquivos criados ou alterados
- Novo: `cenarios/Mapa Relo City/Centro/Torres_Fachada_APROVAR_2026-11-12.blend`
- Novos:
  - `tools/agentes_12-11/t22_predio/{fachada_torres.py, exportar_fachadas.py, t22_fachada_integrar.cs, play_ini.sh, play_fim.sh, fotos/*}`
  - `tools/ue/rs/t22_torres.cs`
  - `tools/ue/rs/t22_olhar.cs`
- Unity/Assets: nada alterado.
