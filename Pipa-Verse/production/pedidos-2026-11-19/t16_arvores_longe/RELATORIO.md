# T16: árvores de longe (19/11/2026)

## Causa
As árvores do vídeo são da `FlorestaReelo` (objeto `ReeloCityBairros/Floresta`): 42,5 mil árvores fora da perimetral.

- **Até 55 m:** aparece a árvore cheia, que está bonita.
- **De 55 a 160 m:** entra a malha "longe" (`Cenario/ReeloCity/Floresta/LOD/*_longe.asset`).
  - Ela foi feita em 07/10 pelo `floresta_tropical.cs` com "agrupamento de vértices" numa grade de cerca de 1 m.
  - Com isso, os cartões de folha viraram 5 a 10 triângulos grandes e soltos, com a UV no miolo da textura. São os "papéis" bege e os pedaços marrons de casca.
  - Antiga: 549–694 triângulos de folha e 17–23 de casca.
- **Por que só apareceu agora:** até 12/11 essa malha nunca era desenhada (cheia até 160 m). O o12h (13/11, `DistanciaCheia = 55`) passou a usá-la, e ninguém olhou de longe.
- **Moitas:** o sub-bosque (modelos 9–11) usa a mesma malha até 55 m. Por isso as moitas eram "gravetos marrons" de perto.
- **Medido no Unity, antes:** foto da árvore cheia, da antiga e da nova lado a lado em `production/qa/evidence/pedidos_2026-11-19/t16_arvores/m*_30m|80m|150m_cheia_antiga_nova.png`. A antiga são só os triângulos soltos.

## O que mudou
Refiz a malha do meio a partir da árvore cheia aprovada, sem decimar:
- **Folhas:** são os MESMOS cartões, com a mesma UV, textura e normais. Fica metade deles, cada um 1,4× maior no próprio plano, e a copa continua cheia.
- **Casca:** fica o tronco inteiro abaixo da copa mais os 350 triângulos de maior área. Os galhos finos saem.
- **Triângulos por árvore:** cheia 3.511–3.569 → antiga 567–717 → **nova 896–970**.
- **Onde foi gravado:** nos mesmos 7 arquivos `*_longe.asset`, com o mesmo GUID. A cena ReeloCity e os setores **não** foram mexidos e não é preciso regerar.
- **Código:** nenhum `.cs` em Assets foi alterado.

Arquivos alterados em `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Floresta/LOD/`:
- LIB_ArvoreGLB_3_longe
- LIB_ArvoreGLB_4_longe
- LIB_Arvore_media_claro_longe
- LIB_Arvore_media_escuro_longe
- LIB_Arvore_media2_claro_longe
- LIB_Arvore_media2_escuro_longe
- LajeNova_v2_LN_Vegetacao_longe

Todos são `.asset`.

- **Cópia de antes:** `tools/pedidos_2026-11-19/t16_arvores/antes/LOD_2026-11-19/`.
- **Ferramentas** (`tools/pedidos_2026-11-19/t16_arvores/`):
  - `t16_lod_medio.cs`: o gerador. Parâmetros usados: `fracao 0.5 fator 1.4 casca 350`.
  - `t16_medir.cs` e `prova.sh`: o Play de prova.
  - `tools/ue/rs/t16_info.cs`: o inventário.
- O `arvores.bytes` aparece modificado no git, mas a mudança é de 19/10 e não é minha.

## Prova no Play por setores (save de teste; hora 12; mesma câmera antes e depois)
- **Vistas:** câmera na avenida mirando o mesmo grupo de árvores a 30, 80, 150 e 250 m.
  - S = perimetral sul, avenida com a mata à direita, como no vídeo.
  - E = perimetral leste, avenida com canteiro e a fileira de árvores.
  - M = moitas de perto, dentro da mata.
- **"Leve"** é o jogo de verdade. **"Antigo"** é o desenho de antes do o12h (cheia até 160 m), usado só como referência de qualidade.
- **Fotos lado a lado** (antes / depois / referência): `production/qa/evidence/pedidos_2026-11-19/t16_arvores/play/lado_a_lado/*.jpg`.
- **Fotos soltas:** `.../play/*_antes_leve|_depois_leve|_depois_antigo.png`.
- **Medidas:** `.../play/medidas.txt`.

**Resultado visual:** os papéis bege e marrons sumiram. Aos 80 e 150 m a fileira fica igual à referência com a árvore cheia, com copa verde e tronco. As moitas de perto viraram arbustos verdes no lugar dos gravetos marrons.

| Vista | Tela (tri) antes → depois | Floresta (tri) antes → depois | Batches (draw calls) antes → depois | Referência (cheia até 160 m) |
|---|---|---|---|---|
| S 30 m | 3,43 M → 4,47 M | 2,36 M → 3,12 M | 318 → 388 | 22,5 M |
| S 80 m | 3,02 M → 3,65 M | 1,69 M → 2,19 M | 1.172 → 1.114 | 16,9 M |
| S 150 m | 3,16 M → 3,89 M | 1,75 M → 2,26 M | 1.071 → 1.127 | 17,0 M |
| S 250 m | 2,84 M → 3,41 M | 1,40 M → 1,75 M | 1.344 → 1.343 | 14,0 M |
| E 30 m | 1,97 M → 2,38 M | 0,82 M → 1,01 M | 702 → 781 | 8,9 M |
| E 80 m | 2,77 M → 3,31 M | 1,12 M → 1,41 M | 1.555 → 1.620 | 11,8 M |
| E 150 m | 2,10 M → 2,48 M | 0,83 M → 1,03 M | 1.203 → 1.192 | 9,0 M |
| E 250 m | 2,59 M → 2,59 M | 0,84 M → 1,02 M | 1.817 → 1.363 | 8,8 M |
| Moitas perto | 4,34 M → 5,32 M | 2,73 M → 3,45 M | 183 → 180 | 23,4 M |

- **Draw calls:** a floresta faz o mesmo número de chamadas (mesmas malhas e materiais, instanciadas). A variação da tabela é o trânsito e os NPCs.
- **Custo:** +0,4 a +1 M de triângulos na tela (+20–30%). Fica 4 a 6 vezes abaixo da árvore cheia que o Eduardo tinha antes do o12h.
- **Tempo de quadro:** no editor ficou em 24–30 ms antes e depois (o editor é limitado pela CPU, como no o12h). No PC fraco não foi medido, porque não houve build.

## Cuidados
- Save do Eduardo devolvido e conferido com cmp em cada Play (md5 5e2f9d401ff689a8586e90df1911060b).
- Play parado e trava solta.
- Sem commit e sem build.

## O que sobrou
- **Além de 160 m:** fica o cartão (impostor) antigo, que no sol aparece como silhueta clara e enevoada no fundo. Não mudei.
- **Mais leve:** se precisar, dá para refazer com `fracao 0.4`, sem mexer em código.
- **Primeira rodada de hoje:** as vistas de teste, com céu nublado e a câmera colada num muro na perimetral oeste, ficaram em `.../play/rodada1_vistas_teste/`. Lá o defeito também aparece.
