# T2 — Pipa carregando, jogabilidade e linhas grossas (18/11/2026)

Fala do Eduardo: "minha linha está muito grossa… ficou pior do que estava, lento… a jogabilidade… tá todo travado".

## Causas encontradas
1. **Pipa "carregando" (não aparece)**: na build b11 (16/11), que é a do vídeo, a pipa do jogador **não tinha corpo**. O Player.log mostra `[PipaRealista] falta Resources/PipaRealista/Pipa_quadrada_fina_LOD0/1/2`. Quando a pipa virou só a quadrada (11/11), a cópia da build não ganhou os prefabs da quadrada. O coordenador já corrigiu isso na **b12** (log da b12: "prefabs de pipa: 9 | faltas no log: 0"). No editor, com o código de hoje, o F põe a pipa à vista em **73–85 ms** (1 a 2 quadros). O único quadro longo foi de 3,4 s, no primeiro F depois de abrir o editor (shader compilando). Ele não se repetiu nas outras 3 vezes.
2. **Linhas grossas**: desde 11/11 (item 5), toda linha, inclusive as ~100 do céu, tem no mínimo **1,2 px**, com cor escura e alfa 0,75 em qualquer distância. Antes, as linhas longe ficavam abaixo de 1 px e quase sumiam. Sem antisserrilhado, 1,2 px vira 2 px em metade dos pontos. A 1600x900 esticada no monitor, chega a uns 3 px pretos. Isso é o "ficou pior".
3. **Travado**: a física da pipa roda em passos fixos de 1/60 s. A pipa e a câmera, que segue a pipa, eram desenhadas só nesses passos. Com a build a 35–45 fps (desempenho.txt da b11), cada quadro tinha 1 ou 2 passos alternados, e o resultado eram trancos.

## O que mudou (edições pontuais, cópias em `tools/pedidos_2026-11-18/t2_pipa_jogabilidade/antes/`)
- `Scripts/Pipa.cs`
  - `LINHA_PX` passou de 1,2 para **1 px**. O pixel agora é medido no render **interno** (`renderScale` do URP).
  - Transparência pela distância: a cor é inteira até 8 m (`FIO_CHEIO_M`) e cai com a distância. O mínimo (`AlfaMinLinha`) é 0,3 nas crianças e 0,7 no jogador.
  - Pipa do jogador **suavizada entre os passos fixos** (`GuardarVista`, `Apresentar`, `PosicaoVista`, `Rabiola.Deslocar`). A física, o corte e o combate continuam iguais.
- `Scripts/Jogo.cs`
  - `pipa.LinhaPx = Pipa.LINHA_PX` e `AlfaMinLinha = 0.7`.
  - Chama `pipa.Apresentar(accumulator/FIXED_DT)` depois dos passos fixos.
  - A câmera segue `pipa.PosicaoVista`.
- Scripts de aplicar: `aplicar_linha.py` e `aplicar_suave.py`, nesta mesma pasta de tools. Compilou com 0 error CS.

## Prova no Play (editor, cidade pelo Continuar, save sem gravar; teclas e mouse reais pelo Input System)
| Medida | Antes | Depois |
|---|---|---|
| F → pipa à vista | 85 ms / 73 ms | 75 ms |
| Linha no print, a 10 m (FWHM) | 1,5 px | **1,0 px** |
| Linha no print, a 30 m | 1,0–2,25 px | **1,0 px** |
| Linha no print, a 60 m: contraste | 72/255 | **10/255** (some como fio) |
| Largura teórica | 1,20 px | 1,00 px |
| `PV.PipaJogador` (controle da pipa) | 0,14–0,19 ms/quadro | 0,08–0,20 ms/quadro |
| `PV.EmpinadoresFixo` (pipas das crianças) | 2,0–2,4 ms | 2,3–2,5 ms (ruído) |
| fps do editor (cidade inteira) | ~20 | ~19–20 |

O tranco não dá para provar no editor: ele roda a ~20 fps e sempre dá 3 passos por quadro. A medida no mesmo voo deu 29% contra 27% de salto de velocidade quadro a quadro. Na build a 35–45 fps a alternância de 1 e 2 passos é que dá o tranco, e lá a suavização tira isso.

Fotos e medidas estão em `production/qa/evidence/pedidos_2026-11-18/t2_pipa_jogabilidade/`:
- linhas antes e depois: `antes_voo_tela.png` e `depois_voo_tela.png`;
- sequência empinando (soltar → subir dando linha → 50 m): `depois_sequencia.jpg`;
- números de cada medida nos `.txt` (vigia e linha).

Save do Eduardo conferido no fim: md5 5e2f9d40… (cmp igual, .bak igual).

## O que sobrou (achados que não mexi)
- **A pipa se perde em segundos ao virar**: na rua da mecânica (4, 0, 56), 3 de 3 testes virando com o mouse a ~37 m de altura enroscaram a linha nos fios. A pipa foi para a loja em 3,9 s, 4,4 s e 8,5 s. Há 949 trechos de fio a até 40 m dali. É a regra de 30/10 (linha no fio = perde a pipa), mas no meio da fiação ficou dura demais. Precisa de decisão do Eduardo.
- **Dar linha segurando o botão direito faz a pipa cair** quando ela está baixa: ela roda sem sustentação, como na regra de 16/10. Em toques curtos ela sobe, de 6 a 50 m em ~25 s.
- **Abaixo de 20 fps o jogo fica em câmera lenta**: com `MAX_STEPS = 3` o acumulador é zerado.
- A pipa do jogador e as do céu aparecem **escuras/pretas** contra o céu, também no vídeo. Isso pode ser assunto da T1/T4.
- Ferramenta de teste: o `a9_segura.cs` antigo deixa a tecla **presa** no Play. O `t2p_entrada.cs` novo solta a tecla no buffer do jogo.
