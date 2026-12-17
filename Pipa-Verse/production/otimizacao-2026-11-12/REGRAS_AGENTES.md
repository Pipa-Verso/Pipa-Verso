# Regras para os agentes da otimização (12/11/2026) — LER ANTES DE TUDO

Projeto: D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63 (Unity 6000.3.25f1, URP). Dono: Eduardo. Sempre em português do Brasil.
Meta: rodar num Celeron 5ª geração / 4 GB RAM / 512 MB vídeo (720p 30 fps), como GTA San Andreas; Play do editor leve.
NADA do que foi construído pode sumir. Faça SÓ a sua tarefa; não mexa no que é dos outros agentes nem no que foi aprovado.

Relatórios de base (leia o que for da sua área): production/otimizacao-2026-11-12/
- auditoria_carregamento_mapa_npcs.md, auditoria_texturas_materiais_sombras.md, auditoria_malhas_poligonos.md
- (chegando) mapa_pesados_vegetacao_grama.md, mapa_pesados_veiculos_personagens.md

## Antes de mexer
- Cópia datada de TODO arquivo que for alterar em tools/agentes_2026-11-12/<sua_tarefa>_antes/ (cena .unity incluída).
- Nunca apagar nada sem cópia; nada de git commit/push; nada de build (.exe).

## Unity (editor aberto, compartilhado por várias sessões)
- Trava obrigatória: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"` (se falhar, outro está usando: espere e tente de novo; não force) e escreva quem é em tools/.trava_unity/dono.txt; ao terminar cada etapa: apague dono.txt e `rmdir` a pasta. Pegue a trava por etapas curtas; solte entre elas.
- Rodar código no editor: `bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" <arquivo.cs> <timeout_s>` (classe `public static class Script { public static string Run() }`); scripts ficam em tools/ue/rs/ com prefixo da sua tarefa (ex.: o12a_*.cs).
- Ajudantes em tools/ue/rs: so_play.cs (lê play/compilando), sem_gravar.cs, play_on.cs (entra no Play pela fila), db_entrar_cidade.cs (sai do menu e carrega a cidade; repita até "jogo=True"), gr_ir_centro.cs (teleporta; copie trocando a posição), parar_play.cs.
- NUNCA gravar .cs em Assets com o editor em Play (pare o Play antes). Um MonoBehaviour por arquivo .cs.
- Conferir compilação: `python C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/compilar.py` → tem de dar "errors 0".
- Memória: o editor já caiu por falta de memória várias vezes; não carregue texturas/assets em massa (LoadAssetAtPath em lote derruba). Feche o Play assim que terminar o teste.

## Save do Eduardo (LEI)
- Save: C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json (md5 5e2f9d401ff689a8586e90df1911060b).
- Antes do Play: copie o save dele para a sua pasta; ponha o save de teste da cidade
  (tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10/save_antes/jogador.json); rode sem_gravar.cs; ao terminar: devolva o dele e confira com `cmp`.

## Prova
- Toda mudança: medir ANTES e DEPOIS no Play (números: memória, triângulos, draw calls, o que for da tarefa) e fotos quando for visual; nada de "deve funcionar".
- Mudança visual (sombra, material, modelo) = mostrar antes/depois para o Eduardo aprovar; não dar como pronto sem a aprovação dele.
- Registre no fim: arquivos alterados, números antes/depois, o que falta — em production/otimizacao-2026-11-12/<sua_tarefa>.md.

## Blender (só a tarefa de low poly)
- Sempre pelo MCP (mcp__blender__*), ao vivo, nunca em segundo plano (-b). Arquivo de aprovação separado (…_APROVAR_2026-11-12.blend). Nada vai para o Unity antes do "aprovado" do Eduardo. Feche o Blender ao terminar.
