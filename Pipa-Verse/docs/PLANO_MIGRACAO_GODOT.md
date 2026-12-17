# Plano de Migração — Pipa Verse: Unity → Godot

Data: 29/11/2026
Regra principal: a cópia nasce em `D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\`. O projeto Unity
(`PipaVerse-Unity63`) é usado só para leitura/referência — nada dele é alterado, movido ou apagado.

## Levantamento do projeto Unity (6000.3.25)

- 534 scripts C# (~133 mil linhas) em `PipaVerse-Unity63/Assets/PipaVerse/Scripts`
  (Mundo, GTA4, Avatar, Demo, Historia, UI, Trafego, Bike, Basquete, FutebolPES, Audio, Animais...)
- Cenas: Abertura, Quarto, ReeloCity + setores (`Gerado/Cidade/Setores/Medio_x_y`)
- Assets: 510 glb, 108 gltf, 368 fbx, 23 blend, ~3.000 áudios (wav/mp3/ogg), 4.166 `.mat`,
  346 prefabs, 198 `.anim`, 13 shaders HLSL + 15 Shader Graph
- `Assets/PipaVerse` ocupa ~20 GB — conferir espaço livre no D: antes da Fase 1
- Avatares: já são 100% próprios (engenharia reversa), sem nenhum pacote Genies no jogo. O
  `using Genies.Sdk` só existe dentro de `#if GENIES_PACOTE`, que está desligado. Nomes como
  `NpcsGenies.cs`/`AndarGenies.cs` são só nomes antigos — no Godot os scripts ganham nomes novos
- Dependências só do Unity: URP, Cinemachine, Timeline, Addressables, TextMeshPro, NavMesh
- Godot 4.7.2 já instalado em `C:\Program Files\Godot`

## Fases

| Fase | O que é feito | Pronto quando |
|---|---|---|
| 0. Base | Projeto Godot 4.7.2 com física Jolt; pastas `cenas/ scripts/ modelos/ materiais/ shaders/ audio/` espelhando o Unity; convenções de nome; `project.yaml` apontando para Godot | Projeto abre vazio e roda |
| 1. Conversores | Scripts Python em `tools/godot/` que leem os arquivos do Unity: `.mat` → materiais Godot, prefabs → `.tscn`, setores → cenas. glb/gltf/fbx/blend importados direto (blend usa o Blender instalado). Áudios copiados como estão | Uma cena convertida abre no Godot com malhas, texturas e posições certas |
| 2. Núcleo | Controle, câmera (no lugar do Cinemachine), estado do jogo (`Jogo.cs`), save (`Persistencia`) com o mesmo JSON para os saves continuarem valendo | Digo provisório anda pela cena |
| 3. Primeira parte jogável | Abertura + Quarto + pipa completa: `Pipa`, linha, vento, rabiola, carretel, corte de linha | Dá para jogar o começo do prólogo e empinar a pipa |
| 4. Avatares | Portar o sistema próprio que já existe (`AvatarProprio`: montador, catálogo, forma do corpo, peças/roupas; `AvataresOffline`) em GLB, com retargeting humanoide do Godot. Limites de junta em GDScript; `tools/animacao/biomecanica.py` continua obrigatório em todas as animações (Lei do Eduardo) | Digo e NPCs aparecem, trocam roupa e animam igual ao Unity |
| 5. Reelo City | Carregamento dos setores em segundo plano, chão, céu, ciclo dia/noite, água, chuva; os 28 shaders reescritos na linguagem de shader do Godot | Cidade inteira carrega e dá para andar por ela |
| 6. Sistemas do mundo | Bike, skate, veículos, trânsito, semáforos, NPCs com agenda, população, animais, luta, perseguição | Cada sistema testado no jogo comparando com o Unity |
| 7. História e interface | Motor de história, capítulos, missões, diárias, lojas, guarda-roupa, HUD, GPS, diálogos, cutscenes, basquete, futebol | Campanha roda do prólogo ao capítulo 2 |
| 8. Fechamento | Mixagem de áudio, online (Supabase), exportação PC e Web, lista de equivalência item por item com o Unity | Todos os itens jogados e confirmados |

## Metas de desempenho (da Fase 5 em diante)

Hoje (`desempenho.txt`): ReeloCity a 10–13 fps, ~8.300 draw calls, 16,6 milhões de triângulos.
Cada setor terá limite medido no Godot: até 2.000 draw calls na tela, MultiMesh para grama, postes e
janelas, distância de visibilidade (LOD) nos prédios e oclusão. Setor só passa depois de medido.

## Pontos de atenção

1. A pasta `Assets/Genies` e os `Genies.*.csproj` que sobraram no Unity não são copiados para o Godot.
2. Pacotes da Asset Store (Animals!, Kevin Iglesias, Footsteps etc.): conferir a licença de cada um
   para uso fora do Unity (lista será montada para revisão).
3. `.anim` do Unity não importam no Godot → exportar de novo a partir dos FBX/Blender de origem.
4. Vídeos de cutscene: Godot só toca Ogg Theora (`.ogv`) → converter.

## Decisões (29/11/2026)

1. Linguagem: GDScript — aprovado pelo Eduardo.
2. Fase 0 — aprovada e FEITA em 29/11/2026: `PipaVerse-Godot/` criado (Godot 4.7.2, Jolt, Forward+,
   GDScript), pastas e convenções em `PipaVerse-Godot/LEIA-ME.md`. Prova: import e execução sem erro
   (Vulkan Forward+, RTX 3060 Ti). Próxima: Fase 1 (conversores).
