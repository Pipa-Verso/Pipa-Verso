# Pedidos do Eduardo (18/11/2026): regras dos 6 agentes. Ler antes de tudo.

Projeto: `D:\Pipa Verse\Pipa-Verse`, Unity 6000.3.25f1 em `PipaVerse-Unity63`. Scripts ficam em `Assets/PipaVerse/Scripts`. A cena da cidade é `Assets/PipaVerse/Cenas/ReeloCity.unity`, e o quarto é `Cenas/Quarto.unity`.
**Responda sempre em pt-BR.** O Eduardo está furioso com trabalho pela metade. Faça o SEU pedido por completo, com prova no Play (foto e medida). Nunca diga que arrumou sem essa prova.

## Material do pedido
- Os quadros de cada vídeo estão em `production/pedidos-2026-11-18/tN_*/quadros/`, um por segundo.
- A folha-resumo de cada vídeo é `folha.jpg`, e a fala transcrita do Eduardo está em `fala.txt`.
- O vídeo original está na Área de Trabalho. Para mais quadros, use cv2: `python -c "import cv2"` funciona.
- Memória do projeto: `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\`. O índice é `MEMORY.md`. Leia as que tocam o seu tema, porque muitas são LEI dele.

## Unity: uma sessão por vez (6 agentes + coordenador)
- **Trava:** use `mkdir tools/.trava_unity` e escreva `dono.txt` com o seu nome, a tarefa e a hora. Se a pasta já existe, espere e tente de novo a cada 30 s. Solte com `rm dono.txt` e `rmdir`. Fique com a trava o MÍNIMO possível: aplicar, compilar, testar e soltar.
- **Antes das 09:40 de 18/11** a build b12 do coordenador segura a trava com o editor fechado. Até lá, estude o código e prepare tudo em `tools/pedidos_2026-11-18/<sua_tarefa>/`.
- **Rodar código no editor:** `bash tools/rs.sh <script.cs> <timeout_s>`. Os scripts ficam em `tools/ue/rs/`. A classe é `public static class Script { public static string Run() }`.
- **LEI: nunca grave .cs em Assets durante o Play.** Saia do Play, grave e espere compilar com 0 erros. Confira com `tools/ue/rs/so_play.cs` (ele diz play=…, compilando=…).
- **LEI: um MonoBehaviour por arquivo**, com o arquivo e a classe de mesmo nome.
- **Editor travado, sem memória ou caído:** reinicie você mesmo, sem perguntar e sem parar. Use `"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" -force-d3d11`. Matar um editor travado: `taskkill //PID <pid> //T //F`, e só o do PipaVerse-Unity63 que não for AssetImportWorker.
- **Gravar ReeloCity.unity exige refazer os setores** com `tools/ue/rs/o12f_gerar_cidade.cs`, que leva cerca de 25 min. Prefira código ou Resources em vez de mexer na cena. Se mexer, registre em `tools/agentes_2026-11-12/regerar_pendente.txt`.
- **Play da cidade inteira derruba o editor.** Teste no Play por setores, que é o padrão Automático.
- Não mexa no `ProjectSettings`.

## Save do Eduardo (LEI)
- `C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json` tem md5 **5e2f9d401ff689a8586e90df1911060b**.
- **Antes do Play:** copie o arquivo para a sua pasta e use um save de teste.
- **Depois:** devolva o original e confira com `cmp` e com o md5. Nunca o deixe alterado.

## Cópia antes de mexer (LEI)
Antes de alterar qualquer arquivo, guarde uma cópia datada em `tools/pedidos_2026-11-18/<sua_tarefa>/antes/`.

## Arquivos que outro agente também mexe
- **Tarefas 1 e 2** mexem nas pipas: PipaRealista, Missao, empinadores, linha e controle da pipa.
- **Tarefas 3, 4 e 5** mexem na loja e no inventário.
- **Regra:** para EDITAR um arquivo .cs que outro agente também pode editar, pegue a trava curta `mkdir tools/.trava_codigo` (com `dono.txt`). Releia o arquivo do disco logo antes de editar, edite e solte. Nunca sobrescreva o arquivo inteiro com uma versão antiga: use edições pontuais.

## Blender
Só se precisar de modelo. Use o MCP (`mcp__blender__*`), com o Blender aberto e visível. Feche-o ao terminar.

## Fim
- Escreva o relatório em `production/pedidos-2026-11-18/tN_*/RELATORIO.md`, em pt-BR curto: causa, o que mudou (arquivos), prova (fotos em `production/qa/evidence/pedidos_2026-11-18/`) e o que sobrou.
- **Não faça commit nem build.** O coordenador faz.
- Responda ao coordenador com o resumo e a lista de arquivos alterados.
