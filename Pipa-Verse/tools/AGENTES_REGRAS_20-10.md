# Regras para os 15 agentes (20/10/2026) — LEIA ANTES DE TUDO

Projeto: `D:\Pipa Verse\Pipa-Verse` · Unity 6000.3.25f1 em `PipaVerse-Unity63` · scripts em `Assets/PipaVerse/Scripts` · cena `Assets/PipaVerse/Cenas/ReeloCity.unity`.
Responda SEMPRE em pt-BR. O dono (Eduardo) está furioso com trabalho pela metade: termine o SEU tópico por completo, meça, prove com print no jogo. Nunca diga que arrumou sem print/medição que prove.
Memória do projeto (ler as relevantes): `C:\Users\Usuário\.claude\projects\C--Users-Usu-rio-Documents-Pipa-Verse\memory\` (MEMORY.md é o índice).

## LEIS (sem exceção)
- PROIBIDO LOW POLY: curvas suaves (segmentos ≤ 0,5 m ou ≤ 5°), nada quadrado/serrilhado, nada de faceta visível. Ultra realista.
- Objetos sólidos: nada entra em nada; nada flutuando; nada de cabeça para baixo.
- Não piorar o que estava bom: cópia/backup antes de mexer (em `tools/agentes_20-10/<seu_topico>/antes/`).
- Um MonoBehaviour por arquivo. Procure antes de afirmar.
- Blender: SEMPRE visível (nunca `-b`, nunca `--factory-startup`), um Blender seu, FECHE assim que terminar. Não feche Blenders de outros.
- Modelo NOVO (casa, pneu, animação) só vai para o Unity depois de aprovado pelo Eduardo: entregue prints do Blender e PARE; o coordenador mostra a ele. Correção de bug/posição/remoção/código pode ser aplicada direto.
- Otimização é LEI: todo .glb novo passa por `tools/ue/rs/otimiza_glb.cs` (cena) ou `otimiza_glb_resources.cs` (Resources); texturas comprimidas ≤ 2048; LOD em malhas grandes.

## UNITY — um de cada vez (TRAVA)
O editor é UM só, compartilhado por 15 agentes. Toda ação que grava algo no Unity (cena, .cs, assets, Refresh, Play) precisa da trava:
1. Pegar: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"` — se falhar, outro está usando: espere 20–40 s e tente de novo (não fique parado sem fazer o resto do trabalho; prepare scripts enquanto espera). Ao pegar, grave seu tópico em `.trava_unity/dono.txt`.
2. Confirmar fora do Play: (pasta tools) `bash rs.sh so_play.cs 50` → só siga se `play=False compilando=False`.
3. Fazer a mudança (scripts de editor via `bash rs.sh <arquivo.cs> <timeout>`; os scripts ficam em `tools/ue/rs/`; ARG via sed de `@ARG@`, ver `tools/tel.sh`). Mudou cena → `EditorSceneManager.SaveScene`. Mudou .cs → `bash rs.sh estado.cs 50` e espere `compilando=False`; confira `error CS` em `"$LOCALAPPDATA/Unity/Editor/Editor.log"` (0 erros obrigatório; se quebrou, desfaça na hora).
4. Soltar: `rmdir` da pasta (apague dono.txt antes). Segure a trava o MÍNIMO possível: no máximo 5 min para gravar/compilar e 10 min para um teste no Play. Prepare TUDO antes (scripts prontos, um comando só) e solte entre etapas — são 15 agentes na fila.
- Leitura pura (consultar cena sem gravar) pode ser feita sem trava, mas nunca durante Refresh/compilação.
- Cena ReeloCity tem que continuar com 0 blocos `--- !u!115`.

## TESTE NO PLAY (com a trava)
1. Copie `C:\Users\Usuário\AppData\LocalLow\Pipa Verse\Pipa Verse\save\jogador.json` e `.bak`.
2. `sem_gravar.cs` ANTES de `play_on.cs`; depois de entrar: `fundo_on.cs` (senão pausa sem foco); `continuar_sem_gravar.cs`; de novo `fundo_on.cs`.
3. Teleporte: `tel.sh pos x;y;z` / `tel.sh ir NOME`. Print: `sed "s#@ARG@#nome#g" ue/rs/cap_tela.cs > ue/rs/cap_<seu>.cs` → sai em `tools/historia/cap2/missao/fotos/nome.png`. Câmera temporária/RenderTexture em Play: PROIBIDO.
4. `parar_play.cs`; devolva o save e confira com `cmp`; `com_gravar.cs`; solte a trava.

## ENTREGA
Causa (arquivo:linha ou objeto da cena), o que fez, medição, prints ANTES e DEPOIS no jogo (caminhos completos), arquivos/objetos alterados, pendências. Sem enrolação.

## MUDANÇA 18:35 — SEM FILA (ordem do Eduardo: "para de fazer fila, corrijam tudo de uma vez do jeito certo")
- A TRAVA ACABOU para mudanças em modo de edição. O editor executa um `rs.sh` por vez no thread principal, então cada chamada é atômica.
- Regra: cada mudança de cena = UM script `.cs` que faz tudo e termina com `EditorSceneManager.SaveScene` na mesma chamada (nada de editar num passo e salvar noutro). Antes de cada chamada, `so_play.cs` → só se `play=False`.
- PLAY PROIBIDO para os agentes a partir de agora (o Play de um quebra o trabalho de todos). Prova = prints em MODO DE EDIÇÃO (câmera da cena/SceneView renderizando para PNG fora do Play é permitido) + medições por raio. O coordenador faz UM teste geral no Play no fim, com todos os tópicos juntos.
- `.cs` em Assets: grave só com play=False, rode `estado.cs`, confira `error CS` NA HORA; se quebrou, desfaça na hora (o erro trava os outros 15).
- Faça certo da primeira vez: meça antes de aplicar (dump da cena, simulação no script), aplique UMA vez, meça depois. Nada de tentativa e erro no Unity.
- Mexa SÓ nos objetos do seu tópico (por nome/caminho); nunca recarregue/reimporte a cena inteira nem regenere bairros inteiros.
