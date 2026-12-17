# Pedidos do Eduardo — lote 3 (19/11/2026). Agentes T16–T21.
Valem TODAS as regras de `production/pedidos-2026-11-18/REGRAS.md`. Leia-o antes. Resumo: trava do Unity, trava de código, save do Eduardo com md5 5e2f9d401ff689a8586e90df1911060b, cópia datada antes de mexer, um MonoBehaviour por arquivo, nunca .cs em Assets durante o Play, Play só por setores, sem commit e sem build, relatório e fotos.

## O Eduardo está MUITO bravo
Ele diz que as otimizações (O12, low poly, setores de 06/11 e 12–16/11) estragaram coisas que estavam boas. Ele ficou "quase uma semana" fazendo as lutas.
- **LEI:** antes de entregar, OLHE o resultado no Play, de perto e de longe, como o jogador vê. Compare com o vídeo dele. Entregue só se estiver bonito e certo.
- **Ache a CAUSA:** veja no `git log -p` / `git log --stat` o que mudou e quando, e devolva o que era bom. Não se faz remendo por cima.
- Não perguntar nada óbvio. Decida pelo objetivo do pedido e relate.

## Onde ficam as coisas
- **Material:** `production/pedidos-2026-11-19/tNN_*/`. `quadros/` tem 2 quadros por segundo (q_0001 = 0 s); a fala transcrita está em `fala.txt` e a folha-resumo em `folha.jpg`. O vídeo original está em `C:\Users\Usuário\Desktop\`. Para mais quadros, use cv2/imageio_ffmpeg.
- **Cópias de antes e ferramentas:** `tools/pedidos_2026-11-19/<sua_tarefa>/`.
- **Relatório:** `production/pedidos-2026-11-19/<sua_tarefa>/RELATORIO.md`.
- **Provas:** `production/qa/evidence/pedidos_2026-11-19/`.

## Áudio
- Áudio SÓ grátis/CC0 (ver [[feedback-somente-free]]).
- Prova de som = nível medido no AudioListener no Play.

## Código compartilhado
T17, T19 e T20 mexem no skate (câmera, remada, som) e provavelmente nos mesmos arquivos. Para editar .cs compartilhado, use `tools/.trava_codigo` com edições pontuais, relendo o arquivo do disco antes.

## Ao terminar
Responda ao coordenador com o resumo, a lista de arquivos alterados e o caminho das fotos.
