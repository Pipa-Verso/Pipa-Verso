# T20: som do skate (19/11/2026)

Pedido do Eduardo (vídeo `Skate sem som.mp4`): "O skate não faz barulho dele andando, quando eu pulo ele não faz barulho do pulo."

## Causa
O skate **nunca teve som**. Não foi o mixer `MixSom`/`MixerPipaVerse` de 18/11, nem o `LimitadorSaida`, nem a otimização.
- Procurei em `Skate.cs`, `Skateboard.cs`, `Scripts/Audio/*` (SonsCidade, BancoSons, SomVeiculos, MixSom), `Resources` e nos pacotes de áudio. Não existe clipe nem `AudioSource` de skate.
- No git, `git log -S/-G` por áudio no Skate em todos os ramos não acha nada. Desde 14/10 o `Skate.cs` só tem física e animação; o comentário de `Remando` já dizia "para a animação futura e o som".
- O único elo com som é o `SonsCidade.Passos()`, que cala os passos a pé quando o jogador está no skate. Por isso ficava mudo.

## O que mudou
Só arquivos **novos**. Nenhum arquivo existente foi editado: `Skate.cs` não foi tocado, então não houve conflito com T17 e T19 e a trava de código não foi necessária.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Audio/SomSkate.cs` é um MonoBehaviour só, num arquivo de mesmo nome. Ele sobe sozinho em cada carga da ReeloCity via `CargaCidade.Sempre` e lê o estado público do `Skate` do jogador (`Ativo`, `Velocidade`, `NoAr`, `Remando`, `RemadaForte`, `Grindando`):
  - **Rolagem**: laço de rodas no asfalto. Volume e tom acompanham a velocidade (tom 0,72 devagar até 1,18 rápido). Fica mudo parado, no ar e no grind.
  - **Remada**: arrasto do tênis toda vez que o pé toca o chão, um pouco mais forte com Shift. São 5 variações.
  - **Pop do ollie**: estalo do tail quando o skate sai do chão subindo (ollie, manobras do ar, saída do grind). Cair de uma beirada não estala, e subir no skate também não (0,4 s de carência). São 3 variações.
  - **Aterrissagem**: o volume acompanha a velocidade da queda (ollie no plano ≈ 3,2–3,9 m/s, vol 0,45). Acima de 5,5 m/s entra também o impacto pesado. São 4 variações mais o forte.
  - **Grind**: batida dos trucks ao encaixar, mais um laço de metal raspando, com volume e tom pela velocidade no trilho.
  - Fontes 3D no grupo **Efeitos** (`MixSom.Por`) com `MixSom.Rolloff(5 m, 35 m)`. O som abafa dentro de loja.
- `Assets/PipaVerse/Resources/SomSkate/`: 16 WAV mono de 44,1 kHz. Os laços de rolar e de grind estão em PCM para não ter emenda no laço. Também tem o `ajustes_som_skate.json` com todos os volumes e limites.
- As ferramentas ficam em `tools/pedidos_2026-11-19/t20_som_skate/`:
  - `preparar_sons.py` corta, emenda os laços, tira o grave de manuseio e iguala o volume.
  - `sons/` e `unity/` guardam as cópias.
  - `rodada.sh` faz a prova.
  - `sons_formas.png` mostra forma de onda e espectro de cada som.
- Os testes estão em `tools/ue/rs/`: `t20_som_skate_prova.cs` (com os modos sem, solo e depois), `t20_som_grind.cs` e `t20_importar.cs`.

## Fontes (todas CC0 1.0, domínio público, Freesound)
| Som | Freesound | Autor |
|---|---|---|
| Rolagem (trecho "straight rolling", 110–118 s) | https://freesound.org/people/bruno.auzet/sounds/836284/ | bruno.auzet |
| Remada (arrastos de tênis) | https://freesound.org/people/SpliceSound/sounds/170499/ | SpliceSound |
| Pop e pouso | https://freesound.org/people/nolimitkid/sounds/515229/ | nolimitkid |
| Pop e pouso | https://freesound.org/people/BlackNeon1234/sounds/348321/ | BlackNeon1234 |
| Pop e pouso | https://freesound.org/people/Sheyvan/sounds/568406/ | Sheyvan |
| Pouso forte | https://freesound.org/people/FOSSarts/sounds/740121/ | FOSSarts |
| Grind (corrimão de metal) | https://freesound.org/people/21100495/sounds/655371/ | 21100495 |

Conferi a licença `creativecommons.org/publicdomain/zero/1.0/` na página de cada som.

## Prova no Play (cidade por setores, Continuar sem gravar, mundo livre, teclas de verdade)
Medi na saída do AudioListener, em dBFS, onde 0 é o máximo. Tudo está em `production/qa/evidence/pedidos_2026-11-19/`.

**Só o skate** (`t20_solo.wav`, `t20_solo_resumo.txt`, com todas as outras fontes caladas):

| Situação | RMS | Pico |
|---|---|---|
| Parado | silêncio (−120) | — |
| Rolando ≈ 3,9 m/s | −34,4 | −19 |
| Rolando rápido ≈ 9,1 m/s | −27,4 | −4,3 |
| Remadas (RMS de 50 ms) | −22 a −32 | −13 a −22 |
| Pop do ollie (RMS de 50 ms) | −26 a −27 | −10 a −12 |
| Aterrissagem do ollie, queda 2,7–3,9 m/s (RMS de 50 ms) | −22 a −25 | −10,7 |

- Um dos três pops saiu bem mais baixo (pico −25, variação curta).
- **Grind** (`t20_grind.wav`, `t20_grind_resumo.txt`, flatbar da pista da Vila): batida de entrada com pico −9,4 e RMS de 50 ms −23,6, com o volume ainda em 0,70. Depois baixei para 0,45 (≈ −3,8 dB). Esse ajuste não foi medido de novo (ver "O que sobrou"). O laço do grind dá RMS −33,6.
- **Com a cidade** (`t20_depois.wav`, `t20_sem.wav` = mesmo roteiro com o skate mudo, como era antes):
  - Fundo parado de −33 a −43 dBFS, conforme o lugar e os carros.
  - Com o skate mudo, a rolagem não aparece acima do fundo.
  - Com o som, rolando rápido o skate soma ≈ −30 dBFS, e pop e pouso ficam claros acima do fundo.

**Equilíbrio com a cidade de 18/11.** O ambiente fica em ≈ −42 dBFS e um carro passando a 5–10 m em ≈ −28,5 (T13). O skate rápido fica no nível de um carro passando perto, e o devagar bem abaixo. Os eventos têm pico entre −10 e −12 dBFS. O limitador não atuou em nenhuma prova do skate (redução 0,0 dB). Só no grind houve −0,2 dB, por um pico de −1,3 dBFS que não é do grind: a batida de entrada tinha pico −9,4.

Também tirei fotos do ollie no ar, rolando e parado (`t20_solo_*.png`, `t20_depois_*.png`, `t20_grind.png`). O save do Eduardo ficou intacto: md5 5e2f9d401ff689a8586e90df1911060b, conferido com cmp contra a cópia em `tools/.../t20_som_skate/save/`.

## O que sobrou
- **Pop e pouso no chão não foram ouvidos por ouvido humano.** As escolhas foram feitas por envelope, espectro e medida. O Eduardo precisa ouvir no Play (`t20_solo.wav` tem só o skate).
- **A última rodada (depois com a cidade + grind) foi interrompida pelo Claude Code por pouca memória no PC.** Não a repeti. A rodada "solo" e as anteriores estão completas. O volume de entrada do grind (0,70 → 0,45) foi aplicado e compilado depois da última medida do grind.
- Parte da medida "rolando devagar" no modo solo inclui o fim do som da remada. A medida "≈ 3,9 m/s" é a que vale para a rolagem lenta.
- O som da rolagem é sempre de asfalto (não muda em grama ou terra).
- Há `ProjectSettings/*.asset` modificados no git (ProjectSettings, QualitySettings, NavMeshAreas, TimelineSettings, VersionControlSettings). Eu não mexi neles; o coordenador deve conferir antes do commit.
