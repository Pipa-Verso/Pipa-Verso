# Pedidos do Eduardo — lote 4 (22/11/2026). Agentes T24–T33.
Valem TODAS as regras de `production/pedidos-2026-11-18/REGRAS.md` e de `production/pedidos-2026-11-19/REGRAS.md`. Leia os dois antes. Resumo:
- trava do Unity (`tools/.trava_unity`) e trava de código (`tools/.trava_codigo`);
- save do Eduardo com md5 5e2f9d401ff689a8586e90df1911060b: use um save de teste e devolva o original idêntico;
- cópia datada antes de mexer;
- um MonoBehaviour por arquivo;
- nunca grave .cs em Assets durante o Play;
- Play só por setores;
- sem commit e sem build (o coordenador faz);
- relatório e fotos;
- não mexa no ProjectSettings.

## O Eduardo está bravo
- **LEI: objetos são sólidos. Nada atravessa nada.** Isso vale para pipa, NPC, banco, parede e poste.
- **LEI: as otimizações não podem remover nada do jogo.** Antes de dizer "arrumado", OLHE no Play, de perto e de longe, como o jogador vê. Compare com o vídeo ou a foto dele.
- **Ache a CAUSA** com `git log -p` / `git log --stat`, inclusive o que as otimizações O12 de 12–16/11 mudaram. Devolva o que era bom e não faça remendo por cima.
- Não pergunte nada óbvio. Decida pelo objetivo do pedido e relate a decisão.
- Dica para testar a cidade no Play: veja os scripts usados em `production/pedidos-2026-11-19/*/RELATORIO.md` (entrar na cidade, modo livre, teleporte).

## Onde ficam as coisas
- **Material:** `production/pedidos-2026-11-22/tNN_*/`.
  - `quadros/` tem 2 quadros por segundo (q_0001 = 0 s).
  - A fala transcrita está em `fala.txt`; nas tarefas sem vídeo há um `imagem.png`.
  - O vídeo original está em `C:\Users\Usuário\Desktop\`. Para mais quadros, use cv2 ou imageio_ffmpeg.
- **Cópias de antes e ferramentas:** `tools/pedidos_2026-11-22/<sua_tarefa>/`.
- **Relatório:** `production/pedidos-2026-11-22/<sua_tarefa>/RELATORIO.md`.
- **Provas:** `production/qa/evidence/pedidos_2026-11-22/<sua_tarefa>/`.

## Código compartilhado
Os agentes de skate (T28 teclas, T30 skate parado, T32 rampa, T33 corrimão) mexem em Skate.cs e nas manobras. Os de pipa (T25 altura/corte, T26 pipa na parede, T27 primeira pessoa) mexem na PipaRealista, na linha e na câmera.
- Use `tools/.trava_codigo` com edições pontuais, relendo o arquivo do disco logo antes.
- Nunca sobrescreva o arquivo inteiro.

## Ao terminar
Responda ao coordenador com o resumo, a causa, os arquivos alterados, as medidas e o caminho das fotos.

## LEI REFORÇADA (22/11 21:40)
Gravar QUALQUER arquivo em `PipaVerse-Unity63/Assets` (.cs, .json, .asset) exige a `tools/.trava_unity` na mão. A `.trava_codigo` sozinha NÃO basta.
O T28 gravou 16 .cs com outra sessão no Play. Enquanto espera a trava, prepare tudo em `tools/pedidos_2026-11-22/<tarefa>/`.

## FILA DA TRAVA (22/11 23:35)
A ordem está em `tools/.fila_unity.txt`, uma tarefa por linha.
- Só pegue a `tools/.trava_unity` se a SUA linha for a primeira. O T25, que está com a trava agora, termina e solta.
- Ao soltar a trava, apague a sua linha do arquivo.
- Se ainda precisar do Unity, volte para o FIM da fila.
- Quem não está na lista, ao ficar pronto, se põe no fim.

## LAÇO DE ESPERA NÃO PEGA A TRAVA (23/11 00:10)
O laço em segundo plano só AVISA quando você é o 1º da fila e a trava está livre. Quem pega a trava é você, à mão, depois de ler o aviso.
Aconteceu com o T25: o laço pegou a trava e ela ficou 1 h parada sem ninguém usar.
