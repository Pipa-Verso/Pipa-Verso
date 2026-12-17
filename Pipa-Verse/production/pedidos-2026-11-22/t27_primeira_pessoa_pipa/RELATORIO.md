# T27: ver a pipa empinando em primeira pessoa (22–23/11/2026)

Fala do Eduardo: "como é que eu vejo a pipa pra soltar... não consigo mexer". No vídeo, a câmera fica olhando para a frente, com a mão enorme no alto da tela. A linha sobe e sai pela borda de cima, e a pipa nunca aparece.

## Causa (git log -p do CameraRig.cs)
- **Commit ec0e29d3b (03–04/11)**, pedido "com a pipa no ar a câmera joga pra baixo, travada", feito para a **terceira** pessoa: a assistência que vira a câmera para a pipa passou a prender o pitch entre `pitchMinAssist = -0,2` e `pitchMaxAssist = 0,35 rad` (20°). Essa trava também valia na **primeira** pessoa.
- **Empinando, o mouse não mexe a câmera** (regra de 05/10): ele só guia a pipa (`Entrada.Ler`, `flying`). As setas até mexem, mas a assistência devolve a câmera aos 20° em 1,2 s.
- Resultado: em primeira pessoa a câmera ficava presa olhando a 20°, e a pipa voa a 50–65° de elevação. Fica sempre acima da tela, atrás da mão.
- A T17 de 19/11 (tirou o `Enquadrar`) **não** tem relação: ela só mexeu no skate.

Medida no Play (antes): `camPitch = 20,1°` em todas as fotos, com a pipa a 49–66° de elevação e a posição na tela y = 1,10…1,32 (acima do quadro). Na foto alta, a pipa ficou fora da tela.

## Decisão
Em primeira pessoa com a pipa no ar (voando, caída ou cortada), a **câmera olha para a pipa**, como quem empina olhando para cima:
- A mira acompanha a pipa vista do olho do avatar, com guinada e elevação inteiras, sem o limite de 20°. A rapidez é de 8/s, e a câmera entra deslizando até a pipa.
- **O mouse continua guiando a pipa** e os botões continuam dando e puxando linha (Z recolhe, F segurado recolhe). Os controles não mudaram.
- **As setas/analógico olham em volta** com folga de até 60% do meio campo de visão, para a pipa nunca sair da tela. Soltou as setas, a mira volta para a pipa em ~1 s.
- Com a pipa no ar, o olho recua **7 cm** (suave). Medido no Play: a mão da linha ficava a 11–14 cm à frente do olho, e o antebraço passava ao lado dele. Com a pipa baixa ou de lado, a manga preta enchia a tela esticada pela perspectiva (foto `depois_a_5_mouse_esquerda.png`). Na terceira pessoa a mesma pose está normal (`depois_c_5b_terceira_pessoa.png` e `zoom_5b_terceira.png`): é a perspectiva, não malha torcida. A pose aprovada da animação não foi tocada.
- A terceira pessoa, o andar sem pipa em primeira pessoa e o Prólogo ficaram exatamente como eram.

## Arquivo alterado (edição pontual, com as travas do Unity e de código)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/CameraRig.cs`:
  - novo `SeguirPipaPrimeiraPessoa()`;
  - campos `taxaPrimeiraPessoa`, `folgaPrimeiraPessoa`, `recuoOlhoPipa`;
  - a assistência antiga (20°) agora vale só na terceira pessoa.
  - Compilou com 0 erros.
- Cópias de antes: `tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/antes/` (`CameraRig_2026-11-22.cs`, original, e `CameraRig_2026-11-23_antes_recuo.cs`).
- Ferramentas em `tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/`:
  - `aplicar.py`;
  - `voo.sh` + `t27pp_voo.cs`: piloto de voo dentro do editor, com teclas e mouse reais do Input System;
  - `t27pp_prova.cs`, `t27pp_braco.cs`, `t27pp_tp.cs`, `t27pp_olho.cs`, `t27pp_pitch.cs`, `t27pp_compilar.cs`, `rodada.sh`.

## Prova no Play por setores (cidade pelo Continuar, sem gravar; Parque Solto, gramado aberto em 778, 354)
Rodada final `depois_d`, com teclas e mouse de verdade:

| Fase | Pitch da câmera | Elevação da pipa | Pipa na tela (x, y) | O comando mexeu a pipa |
|---|---|---|---|---|
| soltou (F), 7 m | 58,8° | 61,5° | 0,50 / 0,54 | — |
| dando linha, 18 m | 19,7° | 24,3° | 0,49 / 0,56 | linha 6→18 m |
| alta, 45 m de linha, 36 m de altura | 45,9° | 49,1° | 0,50 / 0,54 | linha 18→45 m |
| mouse para a direita | 32,8° | 29,0° | 0,53 / 0,45 | 24,1 m |
| mouse para a esquerda (caiu) | 3,6° | 3,1° | 0,50 / 0,49 | 25,3 m |
| puxou (botão esquerdo) | 1,2° | −0,5° | 0,51 / 0,48 | 9,5 m (voltou a voar) |
| recolheu (Z) | 15,6° | 28,5° | 0,49 / 0,68 | 22,7 m, linha 45,2→39,5 m |
| setas (olhar em volta) | 20,6° | 40,8° | 0,68 / 0,87 (no quadro) | — |
| soltou as setas | 56,1° | 57,1° | 0,50 / 0,51 | — |

- **Pipa na tela em 100% dos quadros de voo**, em 4 voos medidos: 1.779, 599, 1.248 e 1.052 quadros. O erro da mira fica abaixo de 15° depois de entrar.
- Antes: a pipa ficava fora da tela nas fotos de pipa alta. Comparação em `antes_x_depois.jpg`.
- Braço × câmera com a pipa no ar: o osso mais próximo ficou a **0,204 m** (era 0,168 m).
- **Save do Eduardo:** md5 5e2f9d401ff689a8586e90df1911060b, igual ao original pelo `cmp`.

Fotos e medidas em `production/qa/evidence/pedidos_2026-11-22/t27_primeira_pessoa_pipa/`:
- `folha_depois_d.jpg`: final, 10 fases;
- `antes_x_depois.jpg`;
- `antes_*.png`: as 9 fases antes;
- `depois_d_*.png`;
- `depois_d.txt` e `braco_depois_d.txt`: números quadro a quadro;
- `folha_depois_a.jpg` e `depois_a_5_mouse_esquerda.png`: a manga esticada antes do recuo do olho.

## O que sobrou (achados que não mexi)
- **Corte pelas crianças na Praça do Vento:** em 2 de 2 voos lá, os meninos cortaram a pipa do jogador em 25 s e em 85 s (regra "crianças cortam o jogador", 11/11). Por isso a prova final foi no Parque Solto. A primeira pessoa continuou mostrando a pipa cortada caindo.
- **Fiação na rua da mecânica (4, 0, 56):** a pipa enroscou no fio de novo. A T2 já tinha relatado; precisa de decisão do Eduardo.
- **Editor caiu uma vez** no Play da cidade (03:49), sem erro no log. Reiniciei e respondi "No" na janela "Recovering Scene Backups", como no precedente de 12/11. Nada foi para `Assets/_Recovery`.
- **Diálogo de missão por cima:** depois do Continuar, o save do Eduardo abre um diálogo ("Marreco / cachorro com o mandado") que trava o F até o `db_modo_livre`. Isso é do teste, não do jogo livre.
- **ProjectSettings aparece modificado no git status** (NavMeshAreas, ProjectSettings, QualitySettings, TimelineSettings, VersionControlSettings). Não mexi neles. Pode ser o editor regravando ao reabrir. O coordenador deve conferir o `git diff` antes de commitar.
