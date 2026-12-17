# Regras dos agentes — plano de otimização (04/11/2026) — LEIA ANTES DE TUDO

Projeto: `D:\Pipa Verse\Pipa-Verse` · Unity 6000.3.25f1 · projeto principal `PipaVerse-Unity63` · cópia otimizada (build)
`D:\Pipa Verse\PipaVerse-Web` (sincronizada por `tools/web/sincronizar.py`, nunca editar Assets dela à mão, exceto
`Assets/WebOtimizar/Editor`, que vem de `tools/web/*.cs`). Branch git: `otimizacao-cidade-leve` (NÃO commitar: o coordenador
revisa e commita). Responda SEMPRE em pt-BR.

Plano do Eduardo: `C:\Users\Usuário\Desktop\PipaVerse_Plano_Otimizacao_Jogo_Completo.html` e `..._Prompt_para_Claude_Otimizacao.html`
(meta: PC de 4 GB de RAM com vídeo integrado, Chrome; Android 4 GB; 30 fps, p95 ≤ 40 ms, sem travadas; cidade inteira).
Memória do projeto: `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\MEMORY.md` (leia as LEIS).
Checkpoint: `production/session-state/active.md`.

## LEIS (sem exceção)
- Proibido low poly / nada com cara de "lego"; polígonos otimizados sem facetas visíveis.
- Não piorar o que estava bom: copie os arquivos que vai mexer para `tools/agentes_2026-11-04/<seu_topico>/antes/` antes.
- Um MonoBehaviour por arquivo (nome da classe = nome do arquivo).
- Teste nunca apaga o save: `C:\Users\Usuário\AppData\LocalLow\Pipa Verse\Pipa Verse\save\jogador.json` (+ .bak) — copie antes, devolva e confira com `cmp`.
- Nunca câmera temporária/RenderTexture renderizando em Play (derruba o editor). Fotos: ScreenCapture do jogo ou fora do Play.
- Nunca gravar .cs em `Assets/` com o editor em Play. Antes de gravar: `bash tools/ue.sh c/estado.cs 15` tem que dizer "parado".
- Ao fechar o Editor, NÃO salvar: ele regrava ProjectSettings (QualitySettings/DynamicsManager/TimeManager) com valores de runtime.
  Depois de qualquer uso do Editor: `git status PipaVerse-Unity63/ProjectSettings` — só podem aparecer ProjectSettings.asset,
  TimelineSettings.asset e VersionControlSettings.asset (já estavam assim); qualquer outro → `git checkout --` dele e avisar.
- Build/.exe: SÓ o coordenador gera (`tools/web/lancar_Windows.ps1`). Agente não roda build.

## UNITY — um de cada vez (TRAVA)
Editor do projeto principal: um só. Cópia PipaVerse-Web: outro editor, trava separada.
1. Pegar: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"` (principal) ou `mkdir ".../tools/.trava_unity_web"` (cópia).
   Falhou = outro usando: espere 30 s e tente de novo; enquanto isso, prepare código/scripts. Grave seu tópico em `dono.txt` dentro.
2. Ferramentas (pasta `tools`): `bash ue.sh c/<x>.cs 30` (eval curto), `bash rs.sh <x>.cs <s>` (scripts em `tools/ue/rs`, Script.Run()),
   `bash ciclo.sh` (para o Play, recompila, entra no Play e vai à exploração). Compilação offline sem Unity:
   `PYTHONIOENCODING=utf-8 python "C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/compilar.py"`
   (0 erros obrigatório antes de abrir o Unity).
3. Erro CS: confira `"$LOCALAPPDATA/Unity/Editor/Editor.log"`; quebrou = desfaça na hora.
4. Soltar: apague `dono.txt` e `rmdir`. Segure o mínimo (≤ 10 min por vez). Saia do Play antes de soltar.
- Se o editor não estiver aberto, abra: `"/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" &`
  (só com a trava). Feche com `bash ue.sh c/sair_sem_salvar.cs 30` quando terminar e ninguém mais precisar.

## DIVISÃO DE ARQUIVOS (não mexa nos dos outros; precisa? escreva no seu relatório e o coordenador decide)
- A "menu-leve": Demo/TelaAbertura.cs, Demo/MenuInicial.cs, JogoDemo.cs (só o fluxo menu/carregamento), Cenas/Abertura.unity, cena nova do menu.
- B "travadas-npcs": Avatar/NpcsGenies*.cs, Mundo/LodPersonagens.cs, Mundo/MultidaoGenies.cs, GTA4/Populacao/*, Motorista*.cs.
- C "setores": tools/web/WebSetores*.cs (e novos tools/web/*), Mundo/SetorCidade.cs, Mundo/StreamingSetores.cs, Shaders/SetorDistante.shader. Só a cópia PipaVerse-Web.
- D "reinicio-duplicados": Mundo/PovoarCidade.cs, Mundo/PovoarArena/*, Animais/*, CaesDosBairros, Galinhas*, Gatos*, outros [RuntimeInitializeOnLoadMethod]/sceneLoaded.

## ENTREGA (relatório final)
Causa (arquivo:linha), o que fez, medição ANTES e DEPOIS (números), prints (caminho completo), arquivos alterados, pendências.
Nada de "arrumei" sem medição.
