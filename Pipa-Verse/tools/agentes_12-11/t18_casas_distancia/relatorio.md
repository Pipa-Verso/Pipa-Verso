# t18 — Casas "bugando" conforme a distância (12/11/2026)

## Pedido
Eduardo: "As malhas das casas estão bugando conforme a distância."
Imagem: `tools/agentes_12-11/imagens/t18_casas_distancia.png`. Num cruzamento perto do Centro, de dia, as fachadas brancas viram
superfícies metálicas ou espelhadas, cheias de manchas, e os gradis pretos aparecem "picotados" e brilhando.

## Onde procurei
- Shader da versão distante: `Shaders/SetorDistante.shader`. Só desenha além de 110 a 150 m e não tem metal: a reflexão é dielétrica, fixa em 0,04.
- `StreamingSetores.cs` e `CortePorTamanho.cs`. Fazem só troca de nível e corte; não mexem em material.
- `tools/ue/rs/NN_juntar.cs`. Junta as peças sem trocar material.
- Pipeline da cópia otimizada (`tools/web/WebOtimizar.Windows`, `WebSetoresCenas`, `WebTexturasGpu`). Copia os materiais com os mesmos valores.
- Todos os 1.000+ `.mat` de `Assets/PipaVerse/Cenario`, lidos em metálico e rugosidade. A lista está em `scan_cenario.txt`.
- Na cena, em Play: `t18cd_achar.cs`. São 167 casas Praca_Casa1, que ficam nas Quadras_T07 e na Praça, perto do Centro, com x de 588 a 640.

## Causa
Os materiais da **Praca_Casa1** vieram do .glb com `roughnessFactor = 0,2`, o que dá lisura 0,8, de verniz ou espelho. Isso vale
para as paredes brancas sem textura (`Wall_001`, `Material_001/003/004`, `material`, `Concrete`, `Tile`, `Root`) e para as 5 variantes
de cor (`CasasNovas/Materiais/Praca_Casa1_v1..v5`).
O gradil **Fer_forgé** tem `metallicFactor 0,49` e `roughness 0,17`, ou seja, é cromado. O telhado está em 0,35 e a caixa d'água em 0,29.

Uma parede lisa como espelho reflete o céu quando o olhar é rasante:
- de perto, olhando de frente, a casa parece normal;
- quanto mais longe na rua, mais rasante fica o olhar, e a fachada vira metal espelhado;
- as "manchas" são as normais da malha, sobretudo da _LOD1 dizimada a 20%, ampliadas pelo espelho;
- o gradil preto cromado reflete o céu branco e aparece "picotado".

As casas da Vila têm 0,82, e por isso não aparecem no defeito.

## Correção
Arquivo: `tools/ue/rs/t18cd_materiais.cs`. Muda só valores de material, com o mesmo shader, as mesmas palavras-chave, texturas e malhas:

| Superfície | Rugosidade | Metálico |
|---|---|---|
| Reboco pintado | 0,85 | |
| Concreto | 0,9 | |
| Telha | 0,7 | |
| Piso / azulejo | 0,5 | |
| Caixa d'água de plástico | 0,5 | |
| Ferro forjado pintado | 0,55 | 0 |

Para desfazer: copiar de volta os .mat de `antes/` (Praca_Casa1_compr → Comprimido/Praca_Casa1, Materiais → CasasNovas/Materiais) ou rodar a prova até a metade (valores antigos).

## Método novo (coordenador, 15:55): aplicar + provar no Play único
- **Nada precisa ser aplicado antes do Play**: a correção é só VALOR de material (asset `.mat`), que vale na hora, inclusive dentro de um
  Play aberto, e fica gravada (`AssetDatabase.SaveAssets`). Por isso saí da fila da trava.
- **Prova pronta: `tools/ue/rs/t18_prova.cs`** (rodar DENTRO do Play com a cidade carregada; não entra/sai do Play, não grava .cs, não
  mexe no save). Sozinha (~45 s): hora 10:30 → materiais com os valores ANTIGOS → 4 fotos → aplica os NOVOS e grava os .mat → as mesmas
  4 fotos. Pontos (rua de asfalto x = 620, casas Praca_Casa1 em x = 604): A rua olhando 15–160 m, B meio da rua, C rua longe, D perto 14 m.
  Fotos: `tools/agentes_12-11/t18_casas_distancia/fotos/prova_antes_*.png` e `prova_depois_*.png`; números por foto (batches, setpass,
  triângulos, tempo de quadro) em `prova.txt`. Chamar de novo depois de ~50 s devolve o `prova.txt`.
  Se o jogador estiver nadando/afundando, a prova tira ele da água antes de teleportar (num teste meu o lago segurou o jogador).
- Desempenho: nenhum shader, palavra-chave, textura ou malha muda → mesmos batches/setpass/tris (a prova registra antes e depois no mesmo Play).
- Build: a cópia otimizada (PipaVerse-Web) recebe os .mat pelo `sincronizar.py` normal; os materiais-cópia do pipeline herdam os valores.

## Tentativas no Play (antes do método novo)
- 13:43–14:05: Play com a cidade (carga de 8 min). Fotos no beco x = 596 (casas certas); depois o 1º ponto (z = −200) caiu no lago e o
  Mergulho/Afundar segurou o jogador (fotos inválidas, apagadas). A trava foi tomada às 14:05 (t35) e o Play parado antes do "depois".
- Save: minha cópia de 13:43 em `save/jogador.json` é o save do Eduardo (md5 5e2f9d40…). Às 16:00 o disco tem o 7a9c (save de teste
  de outro agente) — não mexi; o coordenador devolve o 5e2f.

## Status
**AGUARDA A PROVA NO PLAY ÚNICO DO COORDENADOR** (`t18_prova.cs`). Correção pronta e reversível (`antes/`). ATENÇÃO: não consegui compilar o t18_prova.cs no editor às 16:05 (editor ocupado pelo o12c); usa só APIs que já compilaram nos meus scripts t18cd_* (Teleportar/Mergulho/Afundar, CameraRig, UnityStats, DefinirHora, SetFloat nos .mat).
Prédios semitransparentes ao fundo da imagem = assunto dos prédios/horizonte (t22/t25), não destas casas.

## Fase B (22:00) — veredito: PROVA INVÁLIDA (fotos)
- `prova.txt` (22:12): 16 materiais com os valores antigos para o antes, depois 16 com os NOVOS gravados. Os .mat já estão corrigidos no disco.
  Batches e setpass ficaram iguais (4448→4425, 338→322; dentro do ruído).
- As 8 fotos (`fotos/prova_{antes,depois}_{A,B,C,D}*.png`) são o mesmo quadro: o Digo de frente e o diálogo "Esse é o Marreco...", às 10:30.
  Nenhuma mostra as casas Praca_Casa1, então não há comparação antes/depois.
- Rodada 2: `tools/ue/rs/t18_prova2.cs` (0 erros): fecha o diálogo a cada passo (aborta se ele não fechar), esconde o cartão e termina em chão seco.
  Grava `prova2.txt` e `fotos/prova2_*`. Comandos em `rodada2/ORDEM.txt` e `rodada2/prova.sh`.

## Fase C (00:00) — veredito: PROVA INVÁLIDA (fotos não mostram a peça); triângulos/tempo NÃO são do t18 (rodada3 só de prova)
- B_rua_meio: 10,55 mi de triângulos e 118 ms ANTES, contra 10,68 mi e 173,9 ms DEPOIS. Não vem do t18:
  - mudou só valor de float no .mat (metálico/rugosidade): mesmo shader, palavras-chave, texturas e malhas;
  - o antes, na mesma vista, já tinha 10,55 mi (a rua olha para o Centro);
  - a diferença de +1,2% nos triângulos é streaming/LOD; nos outros pontos ela vai para os dois lados (A +1,7%, C −0,6%, D +0,8%);
  - `UnityStats.frameTime` é um quadro só, num Play que roda a 90–150 ms; o pico de 173,9 ms veio logo depois do `AssetDatabase.SaveAssets`
    dos 16 .mat, feito entre o antes e o depois.
- Fotos: o antes e o depois de A, B e C são iguais. Nenhuma mostra fachada branca espelhada nem gradil cromado: a vista fixa por coordenada
  não enquadra as Praca_Casa1 brancas. O D depois saiu virado para a Torre T11, e o cartão "Clique para jogar" tapa o centro de todas.
  Não prova nem reprova a correção.
- Rodada 3: `tools/ue/rs/t18_prova3.cs` (gerado por `rodada3/gerar_prova3.py`, 0 erros).
  1. Confere que os renderers usam o .mat corrigido e não cópia (N > 0, K = 0).
  2. Acha as peças pelo material (parede branca Wall_001, parede de cor, gradil Fer_forgé) e escolhe ponto livre com vista.
  3. Mira a câmera do jogo e fotografa a 70 m (rasante) e a 15 m, antes e depois, sem cartão.

## Fase D (01:45) — veredito: correção APLICADA e confirmada no jogo; visual INCONCLUSIVO (rodada4 só de prova)
- `prova3.txt`: 4.016 slots de renderer usam os .mat corrigidos (instância do próprio asset).
  - As "16 cópias" são outros prédios com material de mesmo nome (`Material_001/004_compr` do 15_nine_story e do 72_high_rise,
    `material_compr` do 137/203). Não são as Praca_Casa1.
  - Valores no disco: parede rough 0,85; gradil metálico 0 / rough 0,55.
- As peças foram achadas pelo material: Praca_Casa1 c1, 334 paredes Wall_001, 436 de cor, 505 gradis.
- Mas antes (valores antigos) e depois saem IGUAIS (`prova3_{antes,depois}_gradil_15m.png`, `_parede_branca_70m.png`). Às 10h30, de frente e com o sol
  nas costas, a parede lisa não reflete nada. O defeito do print é contra o sol baixo (o sol está no quadro). A 70 m a casa ficou atrás de outras e da névoa.
- Rodada 4: `tools/ue/rs/t18_prova4.cs` (0 erros), às 17h10, com a câmera do lado oposto ao sol olhando para ele através da casa (rasante), a 60 e 30 m.
  Ver `rodada4/ORDEM.txt`.

## Fase E (08:37) — veredito: PROVADO NO PLAY (vista a 30 m contra o sol)
- `faseE/t18_casas_distancia_rodada4.txt`: 4.016 slots com o .mat do asset. No disco: Wall/Material_00x com metálico 0 e rough 0,85.
  As 18 "cópias" são outros prédios ou o ônibus, com o mesmo nome de material.
- Fotos às 17h10, com o sol à frente (rasante):
  - **Parede branca a 30 m:** `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/fotos/prova4_antes_parede_branca_30m.png` × `prova4_depois_parede_branca_30m.png`.
    No antes, a mureta e a fachada da direita refletem o céu (lilás/branco espelhado). No depois ficam fosco vermelho.
    Luma da parede: **70,6 → 46,8 (−34%)**.
  - **Gradil:** `prova4_{antes,depois}_gradil_30m.png`. O brilho dos arabescos cai, p98 **144 → 71** na sacada e **164 → 113** no gradil da direita.
- Ressalva: as 3 fotos de 60 m (`prova4_*_60m.png`) são inválidas. As árvores do parque tapam a casa e o sol fica fora do quadro.
  As de 30 m bastam como prova.
- Sem rodada5.
