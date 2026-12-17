# AVISO do P03 para o P02: Skate_deck e Skate_deck_zf (23/11, 15:20, medido no disco)

**Corrijo o que escrevi antes:** o `Skate_deck` NÃO está vazio de propósito. O `Skate_deck_zf` não é usado em nenhum lugar.

## O objeto `Skate_deck`
- Fica em `ReeloCityBairros/Bairro_Praca/Pista_skate/Skate_deck`.
  - Na fonte `Cenas/ReeloCity.unity`, o nome está na linha 268663.
  - O pai `Pista_skate` está em (665,5; 0,1; 95), sem giro.
  - O deck está em (0;0;0) local, com escala 1.
- Na cena de setor `Gerado/Cidade/Setores/Perto_13_1.unity`: GameObject fileID **130448469**, nome na linha ~553, ativo, layer 0.
  - **MeshFilter** (linha ~660): `m_Mesh: {fileID: 0}` (VAZIO).
  - **MeshCollider** (linha ~589): `m_Mesh: {fileID: 0}` (VAZIO), enabled = 1.
  - **MeshRenderer**: ligado, material `Concreto_skate.mat` (guid 1a30d3c318859b24d9b60a94f5cb8ff1). **É o piso de concreto da pista.**
  - Tem ainda LODGroup e ColisorSetor.
- `Medio_6_0.unity` e o núcleo gerado `Gerado/Cidade/ReeloCity.unity`: não há `Skate_deck`. Sem malha, o gerador não fez cópia média nem `_colisor`.
- **A malha já estava vazia no commit 920153aae (13/10)**, o mais antigo com o objeto, e continua vazia na cena de antes da O12 (5f4a2ff8a, 10/11). Então não foi a O12. No commit 77bf09ba4 (29/09) a pista ainda não existia na cena.
- Consequência: o deck não desenha nada e não tem colisão. O jogador vê e pisa o chão de baixo, a terra laranja (`Praca_piso`, y 0,10).

## A malha original: `Cenario/ReeloCity/Malhas/Pista_skate.asset`
- Guid 72255123e62cfd646922d5b9f187763f; sub-malha `Skate_deck`, localID **-5489118152189906676**.
- 222 vértices, **132 triângulos**.
- Caixa local: x −23,5…23,5; y −0,05…0,02; z −22,0…22,5. A face de cima fica em y local 0,02, ou seja, **y 0,12 no mundo: 2 cm acima do piso da praça** (y 0,10).
- Área de cima: **1.921 m²**.

## O `Skate_deck_zf.asset`
- Fica em `Cenario/ReeloCity/Recortes/`, guid c3580ec3687de3e4aab1311969473b76, criado em 07/10/2026 às 21:48 e commitado em 920153aae (13/10).
- Foi feito por `tools/ue/rs/zfight_fix2.cs` (z-fighting, item 6 do Eduardo). Esse script tira do objeto menor os triângulos deitados que ficam a menos de 2 cm da superfície do outro.
- Tem 222 vértices e **101 triângulos**: tirou **31 triângulos = 844 m² dos 1.921 m² da face de cima (44%)**, todos na altura y 0,02.
- **Não é referenciado por nenhuma cena.** O guid foi procurado e não aparece em `Cenas/ReeloCity.unity` (atual, de 13/10 e de 06/11), em `Perto_13_1`, em `Medio_6_0` nem no núcleo gerado.
- Causa provável do deck vazio:
  - O `zfight_fix2` faz `DeleteAsset` + `CreateAsset` no mesmo caminho quando o `_zf` já existe. Rodou de novo em 07/10 (o `zfight2_desfazer.json` atual só tem o lago, porque foi reescrito).
  - A referência do deck à malha apagada virou nula e foi gravada assim na cena.
  - Não consegui provar qual rodada foi: o desfazer foi sobrescrito.

## O que isso decide para o conserto
1. **NÃO religar o `_zf`.** Ele deixa 44% da pista sem piso, que são justamente os trechos sobre o chão da praça. A terra laranja continuaria aparecendo nesses buracos.
2. **Religar a malha ORIGINAL** `Pista_skate.asset#Skate_deck` (localID −5489118152189906676) no MeshFilter **e** no MeshCollider do `Skate_deck`:
   - Na fonte `Cenas/ReeloCity.unity`. Isso pede regerar os setores, que o coordenador vai juntar com o P05.
   - Ou só no `Perto_13_1` para o teste. Se for só no setor, a fonte continua vazia e a próxima geração desfaz o conserto.
3. A face de cima fica **2 cm acima** do `Praca_piso`. Foi isso que o zfight tentou evitar (piscar de longe).
   - Se piscar, suba o `Skate_deck` uns 1–2 cm (y local 0,01–0,02). Mesmo assim o topo fica mais baixo que a base dos obstáculos, que começam em y local 0.
   - Outra saída é usar no material um ajuste de profundidade (*offset*).
   - Não recorte triângulos de novo.
4. Colisor: com a malha original no MeshCollider, o skate volta a rodar no concreto. Hoje ele roda no `Praca_piso`, de terra.

Nenhum destes arquivos foi alterado por mim.
