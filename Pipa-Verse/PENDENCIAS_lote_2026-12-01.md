# Pendências do lote de correções de 01/12/2026

Escrito em 03/12/2026, para continuar de outro computador.

**Projetos:**
- `PipaVerse-Web` (cópia web): onde as correções foram feitas.
- `Pipa-Verse\PipaVerse-Unity63` (Unity principal): recebeu tudo.

**Nada foi compilado depois da ordem de 01/12, e nada foi testado no jogo.**

---

## 1. O que já está nos dois projetos

| # | Tarefa | Situação |
|---|---|---|
| 1 | Avatar deitando no meio-fio (skate) | Código pronto |
| 2 | Andar zoado | Código pronto. O andar novo é o Walk_Loop do Quaternius, a 1,6 m/s. O clipe `Resources/AnimacoesJogadorGenies/andar_natural.anim` é gerado sozinho pelo `Editor/ExtrairAndarQuaternius.cs` quando o Unity abre o projeto: no Unity63 ele já existe, e na cópia web vai ser gerado na próxima abertura. |
| 3 | Obstáculos invisíveis | Código pronto |
| 4 | Escada (só a parte de código) | Código pronto: trava ao soltar a tecla, W/S sem depender da câmera, saída do topo de ~1,8 s (1,3 s com Shift), descida travada, S+Shift desliza, perna indo na cabeça ao soltar a escada |
| 5 | Meio-fio sem lateral, e toldos com espessura | Código pronto |
| 6 | Pontinhos nos fios e fios ligando as casas | Código pronto (tem um resíduo, ver item 2.3) |
| 7 | NPCs deslizando parados | Código pronto |
| 8 | Buraco na praça da vila | Código pronto: chão corrigido e proteção contra cair do mapa |
| 9 | Primeira pessoa no quarto | Código pronto: câmera por cima do ombro, `JogoPrologo.CameraOmbro` |
| 11 | Pose parada do Digo | Código pronto |
| 12 | Rabiolas sem física | Código pronto |

**Malhas do Digo.** As 13 malhas trocadas por script em 02/12 voltaram para as originais de 12/11 nos dois projetos (cabeça, bonés N1/N3, camisetas, bermudas, calças, moletom, meia, tênis). As versões trocadas, que foram reprovadas, estão guardadas em:
- `PipaVerse-Web\_X_backup\digo_malhas_script_reprovadas_2026-12-02\`
- `PipaVerse-Unity63\Backups\digo_malhas_script_reprovadas_2026-12-02\`

No Blender, o original é `Pipa-Verse\Avatar\Digo_Genies_maos_APROVADA_2026-11-11.blend`, que não foi tocado.

**Backups de tudo como estava antes das correções:**
- `PipaVerse-Web\_X_backup\antes_correcoes_2026-12-01\`
- `PipaVerse-Unity63\Backups\antes_correcoes_2026-12-01\`. O registro do que foi copiado está em `registro_porte.txt`.

**Atenção no Unity63.** Outra pessoa editou o projeto em 02/12 e juntou as nossas correções do jeito dela em alguns arquivos. Nesses arquivos a versão do Unity63 é diferente da web, mas já tem as correções. **Não copie por cima a versão da web**, senão ficam funções duplicadas e a compilação quebra:
- `NavegacaoNpc.cs` e `PesNoChao.cs`;
- `Jogo.cs`, `Jogador.cs`, `Missao.cs`, `Pipa.cs`, `Skate.cs`, `EmpinarComoJogador.cs` e `FiosLod.cs`.

---

## 2. O que NÃO foi feito, e como fazer

### 2.1 Item 4: animações novas da escada (subir, descer e deslizar)

**O que você reclamou:** a animação de subir não está boa. Vídeo de referência: `C:\Users\USER\Desktop\Animação de subir escada zoada.mp4`, no PC DESKTOP-BQJ15K6. A demora e o travamento já foram corrigidos no código. Falta a qualidade da animação e o clipe de deslizar.

**Como o jogo lê as animações:**
- São arquivos JSON de pose em `Assets/PipaVerse/Resources/` (nos dois projetos), lidos pelo `Scripts/EscadasMao.cs`:
  - `pose_escada_mao_subir.json`: ciclo de subir, 37 quadros a 30 fps;
  - `pose_escada_mao_subir_rapido.json`;
  - `pose_escada_mao_descer.json`;
  - `pose_escada_mao_sair_topo.json` (saída pelo topo; o código toca até o quadro 120);
  - `pose_escada_mao_entrar_topo.json` (o código começa no quadro 12);
  - `pose_escada_mao_deslizar.json`: **novo, ainda não existe**. Enquanto não existir, o jogo usa uma pose parada (o último quadro da descida).
- Campos do JSON:
  - `acao`;
  - `fps` (30);
  - `quadros`;
  - `ossos`: a lista de ossos do Genies (Hips, Spine, Spine1, Spine2, Neck, Head, braços, pernas e dedos);
  - `rot`: as rotações por quadro e por osso;
  - `quadril`: a posição do Hips por quadro.
- O deslizar precisa ter **exatamente os mesmos ossos da descida** e o mesmo referencial do ciclo de subir. Se tiver mais de 1 quadro, ele roda em loop a 30 fps.

**Arquivos aprovados no Blender (fonte):**
- `Pipa-Verse\Animacoes\Blender\escadas_genies_APROVADAS_2026-10-08.blend`
- `Pipa-Verse\Animacoes\Blender\varredor_genies_escada_mao_rapida_aprovada_2026-10-08.blend` (o subir rápido)

**Como fazer:**
1. Abra o `escadas_genies_APROVADAS_2026-10-08.blend` e salve uma cópia como `escadas_genies_v2_<data>.blend`. Nunca salve por cima do aprovado.
2. Selecione o esqueleto do Genies e entre no Pose Mode. Refaça as poses-chave do ciclo de subir:
   - mão e pé opostos juntos no degrau;
   - corpo perto da escada;
   - quadril subindo sem tranco;
   - mesmo espaçamento de degraus do ciclo aprovado, para mãos e pés continuarem caindo nos degraus.
3. Faça o descer do mesmo jeito, no mesmo referencial.
4. Faça o deslizar (bombeiro):
   - mãos soltas nas laterais, com os dedos meio fechados;
   - pernas um pouco dobradas, pés por fora dos degraus ou nas laterais;
   - corpo levemente afastado.
   Pode ser 1 quadro só, ou um loop curto.
5. Mantenha 30 fps e uma ação separada para cada animação.
6. Para levar ao jogo **sem script no Blender**:
   - exporte pela interface: File → Export → FBX, só o esqueleto, com Bake Animation;
   - importe o FBX no Unity, no mesmo padrão dos outros clipes Genies. O menu `Pipa Verse/Animações/Importar clipes Genies do Blender` (`Editor/ImportarClipesGenies.cs`) mostra o mapa Humanoid usado.
   - O Unity ainda não tem ferramenta que transforme um clipe nesse JSON. É preciso criar uma ferramenta de Editor em C# que amostre o clipe quadro a quadro no esqueleto Genies e grave o JSON no formato acima. Isso é código no Unity, rodado pelo menu, e não script no Blender.
   - A outra opção é trocar o `EscadasMao.cs` para tocar um AnimationClip em vez do JSON.
7. Grave os JSON nos dois projetos (`PipaVerse-Web` e `PipaVerse-Unity63`).

**Testar depois:**
- soltar o W no meio da subida: o passo termina e para;
- câmera de lado ou de costas para a parede: W continua subindo e S descendo;
- saída do topo rápida, sem ficar travado no fim;
- entrar pelo topo sem estalo de 180° e descer;
- S+Shift desliza e freia perto do chão;
- soltar embaixo: as pernas não dobram e o corpo não gira de repente.

### 2.2 Item 10: malha do Digo serrilhada e pontuda

**Situação:** está tudo no original (Blender e Unity). As 3 tentativas de 02/12 foram reprovadas.

**O que você quer:**
- tudo redondo, com poucos polígonos e nada pontudo;
- cabelo **cacheado** (cachos soltos e alongados, deitados indo para trás), **não crespo**;
- careca em cima, com cabelo só nas laterais e atrás, em ferradura, atrás e acima da orelha;
- **nada entre a orelha e a mandíbula**: a costeleta da frente da orelha tem que sair;
- sem buracos na malha (hoje tem buracos embaixo da orelha);
- não achatar a testa;
- manter as shape keys do rosto, os pesos do esqueleto e as UVs.

Referências: `Pipa-Verse\Npcs\DIgo 2\` (Frente.jpg, Direita.jpg, Costas.jpg e Esquerda.jpg).

**O que já foi tentado e reprovado:**
- operações em massa no Edit Mode (encolher pontas, inflar, suavizar fatias grandes): ficou derretido e com caroços;
- capa nova com Remesh, Smooth e Displace com textura Voronoi: virou bolinhas, com cara de crespo;
- capa nova com Remesh, Smooth e Decimate, cortando o cabelo velho: ficou com buracos, fresta e cachos velhos sobrando;
- pincel de Sculpt pelo controle remoto (windows-mcp): o mouse simulado não deforma a malha. Com mouse ou mesa de verdade funciona.

**Como fazer (recomendado):**
1. Trabalhe numa cópia do `Digo_Genies_maos_APROVADA_2026-11-11.blend`.
2. **Cabeça e cabelo, no Sculpt Mode, à mão:**
   - pincel Smooth com força baixa (0,2 a 0,4) só nas pontas e espinhos;
   - Inflate leve nos cachos que ficarem finos;
   - não aumente nem apague vértices: assim shape keys, pesos e UVs continuam valendo sozinhos.
3. **Costeleta na frente da orelha e região até a mandíbula:**
   - alise até virar pele, com Smooth/Flatten no Sculpt;
   - pinte a cor de pele na textura dessa região (Texture Paint), porque a UV dali aponta para a cor do cabelo.
4. **Buracos embaixo da orelha:**
   - no Edit Mode, use Select → Select All by Trait → Non Manifold para achar as bordas abertas;
   - feche com Face → Fill ou Grid Fill, e depois alise.
5. **Roupas, boné e tênis** (o serrilhado vem de poucos polígonos):
   - primeiro Object → Shade Auto Smooth, que tira as facetas sem mudar a malha;
   - se o contorno ainda ficar quadrado, Subdivision Surface nível 1. Antes de aplicar, confira as shape keys "Forte" e "Digo": tem que sair no Unity com elas.
6. **Levar ao Unity sem script:**
   - o jogo carrega o prefab `Resources/DigoGenies2/Digo_genies2`, que usa as malhas de `Assets/PipaVerse/Personagens/digo_genies2/Malhas/` (`Digo2_cabeca.asset`, `Camiseta_Digo.asset` etc.);
   - exporte pelo File → Export → FBX (malha e esqueleto, com shape keys) e importe no Unity;
   - troque a malha no SkinnedMeshRenderer da peça e confira que os ossos batem e que as blendshapes vieram;
   - faça nos dois projetos.

### 2.3 Item 6 (resíduo): fios que ainda podem virar pontinho de longe

**Causa:** o `FiosLod.cs` engrossa os fios a menos de 200 m. Mas ele só consegue mexer em malha com **Read/Write** ligado (`m.isReadable`), e as malhas dos fios estão sem. São os renderers com material `Cabo_*` ou `CF_Fio*`.

**Como fazer:**
1. No Unity, ligue **Read/Write** nas malhas dos fios (Inspector do asset → Read/Write → Apply).
2. Na cópia web, coloque essas malhas como exceção em `Assets/WebOtimizar/Editor/WebMalhasLegiveis.cs` e `WebSetoresCenas.cs`, senão o pipeline web desliga o Read/Write de novo. Foi o mesmo feito para o meio-fio: a lista de modelo está em `_X_backup/antes_correcoes_2026-12-01/legiveis_bug5.txt`.

### 2.4 Compilar e testar

- **Compilar** os dois projetos. Nada foi compilado depois da ordem de 01/12.
- **Testar no jogo:**
  - **1:** subir o meio-fio de skate devagar e de frente vira parede; rápido (≥1,5 m/s) e em ângulo, sobe.
  - **2:** andar.
  - **3:** passar onde batia no invisível.
  - **4:** escada (lista acima).
  - **5:** laterais do meio-fio e toldos.
  - **6:** fios sem pontinhos e sem ramais para as casas.
  - **7:** NPCs andando, sem deslizar.
  - **8:** pisar na praça da vila sem cair.
  - **9:** cena do quarto sem ver dentro do avatar.
  - **11:** pose parada do Digo.
  - **12:** rabiolas com o vento.
- **Ajustes prováveis depois do teste:**
  - **Andar:** se parecer apressado, baixe `andar` de 1,6 para 1,3 em `Jogador.cs` e em `GTA4/Jogador/ParametrosMovimento.cs`.
  - **Pipeline web e meio-fio:** um recorte completo (`WebOtimizar.Windows` ou `WindowsSoSetores`) desligaria o Read/Write das calçadas. A exceção já foi colocada, mas confira depois de rodar.

### 2.5 Limpeza (opcional)
Os arquivos `Pipa-Verse\Avatar\Digo_Genies_suave_2026-12-02.blend` e `Digo_Genies_redondo_2026-12-02.blend`, com os `.blend1`, são das tentativas reprovadas. Podem ser apagados.
