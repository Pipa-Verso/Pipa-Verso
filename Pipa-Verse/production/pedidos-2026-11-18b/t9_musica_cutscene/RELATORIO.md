# T9: música na cutscene em vez dos barulhos do jogo (18/11/2026)

## Qual cutscene é e o que tocava nela
- O vídeo do Eduardo (`Cutscene com o barulho do jogo.mp4`, 17 s, filmado da tela) mostra a **Cutscene 1, "O Adulto"**: o escritório, o computador e o celular vibrando, com as legendas "Reunião, prazo…", "Faz tempo que os dias…" e "O telefone vibra de novo…". Ela toca no Jogo Novo (Começar e Começar de novo), antes do Prólogo. O código é `Scripts/JogoCutscene.cs`.
- Os quadros estão em `quadros/` (1 por segundo), com a folha `folha.jpg`. A fala dele está em `fala.txt`: *"A cutscene está com um barulho de passarinho no fundo, não tem uma música, não tem nada… barulho de passarinho de ambiente, daí tem barulho dos elementos, beleza, mas nada a ver barulho de pássaro."*
- **Causa:** a Cutscene 1 tocava o vídeo com a cidade carregada por baixo e não abaixava nada. O `SonsCidade` continuava tocando o ambiente de dia: cidade, **passarinhos**, crianças, vento e motores. O som do próprio vídeo (teclado, celular vibrando, os "elementos") está certo e foi mantido.
- **Outras cutscenes do mesmo sistema:** as 5 de introdução (`JogoCutscenesIntro.cs`: P3, 21a, 21b, 25 e o take 2 de cada uma) **não têm o problema**. Elas já pausam todo o som do jogo (`AudioListener.pause`) e só o vídeo toca. Por isso não mexi nelas. Se ele quiser música também nelas, é uma linha em cada uma (`MusicaCutscene.Iniciar`/`Parar`).

## Música (grátis, livre de direitos)
- **"Bossa Nova" (arquivo `8bit Bossa.mp3`), de Joth**, OpenGameArt: https://opengameart.org/content/bossa-nova
- **Licença: CC0 1.0 (domínio público)**: http://creativecommons.org/publicdomain/zero/1.0/. Pode ser usada comercialmente, sem atribuição obrigatória e sem custo.
- É uma bossa nova a 129 bpm, alegre, com cara de Brasil e um toque cômico ("música de elevador") que combina com o escritório chato antes do sonho com a pipa.
- Para o jogo: cortei em 44 s (a cutscene tem 40 s), com 4 s de fade no fim, normalizei para −18 LUFS e converti em OGG Vorbis estéreo 44,1 kHz q3 (**495 KB**). No Unity ela tem Load Type **Streaming**, Vorbis q 0,5, sem preload e com load in background, então não fica inteira na memória (PC de 4 GB). O arquivo está em `Assets/PipaVerse/Resources/Musica/Cutscene_BossaNova.ogg`. O original baixado está em `tools/pedidos_2026-11-18b/t9_musica_cutscene/musica/`.

## O que mudou
- **Novo** `Scripts/Audio/MusicaCutscene.cs` (um MonoBehaviour, no arquivo de mesmo nome):
  - `Iniciar` abaixa o volume do ouvinte para **3 % (≈ −30 dB)**, o que deixa todos os sons do jogo quase mudos sem mexer em nenhum script de som (SonsCidade, carros, NPCs, passos). A música entra com fade de 1,5 s.
  - `Proteger(fonte)` faz o som do vídeo e as falas ignorarem esse volume, então continuam inteiros por cima.
  - `Parar` tira a música com fade e devolve o volume de antes. Se a cutscene sumir sem chamar `Parar`, ou se a cena trocar, o volume volta sozinho: o jogo nunca fica mudo.
- `Scripts/JogoCutscene.cs`: 3 linhas pontuais (com a trava de código).
  - `Proteger(fonte)` no som do vídeo.
  - `MusicaCutscene.Iniciar(volume: 0.35f, dono: go)` quando o vídeo começa.
  - `MusicaCutscene.Parar(1.0f)` no fade final.
- Cópia de antes: `tools/pedidos_2026-11-18b/t9_musica_cutscene/antes/JogoCutscene.cs.2026-11-18_1535`. O aplicador é `aplicar.py`, na mesma pasta. Compilou com 0 erros.
- `SonsCidade.cs`, `BancoSons` e o mixer **não foram tocados** (T11 e T13 mexem neles).

## Prova no Play (editor, cidade pelo Continuar, sem gravar)
Medi o RMS da saída final no AudioListener com `tools/ue/rs/t9_medir_cutscene.cs`. O resultado completo está em `production/qa/evidence/pedidos_2026-11-18b/t9_medicao.txt`.

| Medida | Nível |
|---|---|
| **Antes**: sons do jogo sozinhos, que tocavam inteiros por baixo da cutscene | **−35,1 dBFS** |
| Durante: **sons do jogo** (música e vídeo silenciados 1,5 s, duas vezes) | **−61,8 dBFS** (−26,7 dB; quase mudos) |
| Durante: **música** | −28,1 dBFS |
| Durante: som do próprio vídeo (elementos) | −32,3 dBFS |
| Durante: total no ouvinte | −26,6 dBFS |
| **Depois** (música saiu, volume do ouvinte de volta a 1,00) | −30,6 dBFS (o jogo voltou) |

- Durante a cutscene a música fica **~34 dB acima** dos sons do jogo. O som do vídeo fica 4 dB abaixo da música e continua audível.
- Fotos (com as legendas a 3, 12, 22 e 33 s, e o jogo depois): `production/qa/evidence/pedidos_2026-11-18b/t9_cutscene_03s.png`, `t9_cutscene_12s.png`, `t9_cutscene_22s.png`, `t9_cutscene_33s.png` e `t9_depois.png`. A folha com todas é `t9_folha.jpg`.
- Save do Eduardo: md5 **5e2f9d401ff689a8586e90df1911060b**. O `cmp` deu igual na cópia, e o `.bak` também. ProjectSettings não mudaram no meu Play. Saí do Play e soltei a trava às 16:48.

## O que sobrou
- O volume da música (0,35) e o nível do jogo (3 %) são as constantes em `MusicaCutscene`/`JogoCutscene`, se ele quiser mais alto ou mais baixo.
- A música só entra na build depois que o coordenador sincronizar e compilar (sem build e sem commit da minha parte).
