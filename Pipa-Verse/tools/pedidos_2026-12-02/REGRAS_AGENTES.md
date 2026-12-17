# Lote 02/12/2026 — 17 tarefas do Eduardo — REGRAS DOS AGENTES (um agente por tarefa)

Ordem dele (verbatim): "Pode começar, coloque um agente para cada tarefa". A lista aprovada está no seu prompt.
Projeto `D:\Pipa Verse\Pipa-Verse`, Unity 6000.3.25f1, projeto `PipaVerse-Unity63`, scripts em
`PipaVerse-Unity63/Assets/PipaVerse/Scripts`, cena principal `Assets/PipaVerse/Cenas/ReeloCity.unity`, branch `otimizacao-cidade-leve`.
Responda SEMPRE em pt-BR. Material: fotos em `tools/pedidos_2026-12-02/imagens/`, quadros dos vídeos (4 por segundo,
tempo = (N-1)/4 s) em `tools/pedidos_2026-12-02/videos/<slug>/quadros/` e folhas `folha_*.jpg`. OLHE o material do seu item (Read).
Sua pasta de trabalho: `tools/pedidos_2026-12-02/<NN_tema>/` (crie).

## Leis (memória em C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\MEMORY.md — leia as que tocam seu tema)
- Só o que ele mandou, nada além (feedback-so-o-que-ele-mandou). Alterar o que JÁ existe; nada de sistema paralelo.
- Substituído/tirado = APAGADO, nunca escondido/desligado (feedback-substituido-apagado, feedback-tirar-e-apagar).
- Cópia datada ANTES de mexer em qualquer arquivo/cena, na sua pasta `antes/` (feedback-nao-piorar-o-que-ficou-bom).
- Sem regressão: o que já foi corrigido não pode voltar. Antes de mexer, `git log -p` do arquivo para ver correções antigas
  (feedback-sem-regressao-e-sem-unity-sem-ordem). Deixe uma conferência que reprova se o defeito voltar.
- Fios sempre aéreos; poste de energia sem fio = ligar com fio (feedback-fios-sempre-aereos). Nada em cima da rua
  (feedback-nada-na-rua). Ruas sem remendo: corrigir no gerador (feedback-ruas-sem-remendo).
- Corpo: nenhum membro torcido (CLAUDE.md, LEI DO EDUARDO). Animações aprovadas NÃO mudam.
- Procurar antes de afirmar; dizer onde procurou (feedback-procurar-antes-de-afirmar).
- PROIBIDO: Blender e mcp__blender__* (só o item 08, e só depois da aprovação dele — ver prompt do 08); build; push; Play
  (quem testa é ele); medição por script de geometria para "provar" (prove pelo código e por prints do editor FORA do Play);
  `git add` amplo; commit (o coordenador commita pela sua lista de arquivos); `rm` com curinga/variável; apagar o save do Eduardo.

## Arquivos compartilhados — TRAVA DE ARQUIVO (obrigatória)
Antes de editar QUALQUER arquivo em Assets: `mkdir tools/pedidos_2026-12-02/travas/<NomeDoArquivo>` (falhou = outro agente
está nele: espere e tente de novo; nunca edite sem a trava). Grave `dono.txt` dentro (item + hora). Edição mínima, relendo o
arquivo do disco logo antes. Solte (`rm travas/<Nome>/dono.txt && rmdir travas/<Nome>`) assim que terminar aquele arquivo.
Arquivos que vários itens tocam (skate: 01, 09, 10, 12, 14; pipa cortada: 05 e 07; cena ReeloCity: 02, 03, 04, 11, 13, 15, 16, 17):
combinem por `tools/pedidos_2026-12-02/COMBINADO.md` (escreva lá o que vai mudar e em que função) para não desfazer o do outro.

## Unity — UM editor só, com TRAVA (autorizado pelo Eduardo, sem Play)
- Só abra/use o editor se o seu item precisar (cena, compilação). Trava: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"`
  + `dono.txt` (item + hora). Falhou = espere. Segure o mínimo (≤ 10 min) e solte.
- Se o Unity já estiver aberto (outro agente), use o mesmo editor quando pegar a trava; não abra outro. Abrir:
  `"/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" &`
  e esperar `bash tools/rs.sh so_play.cs 30` dizer `play=False compilando=False`. Rodar código no editor: script em
  `tools/ue/rs/<item>_*.cs` com `public static class Script { public static string Run() {...} }` via `bash tools/rs.sh <arquivo> <seg>`.
- Mudança de cena: aplicador com modo simular/aplicar; cópia da cena antes; cena salva só fora do Play. Gravou .cs: espere
  compilar e confira 0 `error CS` no Editor.log (`$LOCALAPPDATA/Unity/Editor/Editor.log`); quebrou = desfaça na hora.
- Depois de usar: `git status PipaVerse-Unity63/ProjectSettings`; mudou sem ser seu = `git checkout --` nos arquivos.
- NÃO feche o Unity se outro agente estiver na fila (o coordenador fecha no fim). Nunca mate Unity de ninguém.
- `tools/.PARAR_MEMORIA` (coordenador, 16:55, lei feedback-memoria-reiniciar-e-seguir: memória nunca para a fila): com ele
  ligado você PODE usar o editor JÁ ABERTO (trava normal, sem Play, sem abrir outro Unity/Blender) desde que a RAM livre seja
  ≥ 5 GB (`powershell -c "(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB"`). Abaixo de 5 GB: solte a trava e espere.

## Entrega
Escreva `tools/pedidos_2026-12-02/<NN_tema>/RELATORIO.md` (pt-BR): o pedido (frase dele), o que viu no material, a causa
(arquivo:linha / objeto / commit), o que fez, a lista EXATA de arquivos alterados/criados/apagados (para o commit), a conferência
contra regressão, prints do editor se tirou, e Status: APLICADO / BLOQUEADO (motivo) / AGUARDA ELE (o que ele precisa decidir).
Termine com um resumo de ≤ 12 linhas para o coordenador. Ao terminar, encerre (não deixe shell/espera aberta).
