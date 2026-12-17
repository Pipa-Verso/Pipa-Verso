# T25: metros em cima da pipa e corte só na mesma altura (22–23/11/2026)

Pedido do Eduardo: "Em cima de cada pipa tem q ter a quantos metros ela tá de linha… aí uma pipa só pode corta a outra se tiver na mesma altura entende, Ou uns 5 metro de distância só."

## Causa
Não era defeito: as duas regras não existiam.
- O corte justo de 11/11 (`CombateLinha.cs`) não olhava a altura das pipas.
- Não havia nenhum rótulo com os metros de linha.

## O que mudou
As edições são pontuais e foram feitas com `tools/pedidos_2026-11-22/t25_altura_corte/aplicar.py`. As cópias de antes estão em `antes_2026-11-22/`. Compilou com **0 erros** às 06:00 de 23/11, e às 10:05 continuava compilando, mesmo depois da queda do editor.

- **`AjustesCorteLinha.cs` + `Resources/ajustes_corte_linha.json`**: campos novos, que se mudam sem mexer no código:
  - `difAlturaCorte = 5` (em metros; 0 desliga o limite e volta a ser como antes);
  - `rotuloMetros`, `rotuloDistMax = 160` m, `rotuloEsmaecer = 40` m e `rotuloMax = 16`.
- **`CombateLinha.cs`**: só corta com as duas PIPAS a até `difAlturaCorte` m na vertical (`MesmaAltura`).
  - Vale nos três caminhos: desgaste, cruzamento preso e corte forçado.
  - Com mais diferença, as linhas só se roçam, engatam e soltam, sem desgaste.
  - Um cruzamento preso cujas pipas se afastam além do limite solta sem corte.
  - O som e o resto do corte justo não mudam.
- **`Rival.cs`**: a criança que caça a pipa do jogador ficava 12% da altura abaixo dela (5,4 m a 45 m de altura). Agora fica no máximo 2,5 m abaixo, e assim as crianças continuam cortando o jogador.
- **`Demo/Missao.cs`**: o corte encenado entre crianças só acontece na mesma altura. Se não chegarem à mesma altura em 40 s, o corte desiste.
- **`JogoCapitulo2Desafio.cs`**: a dica da rodada 2 agora diz "na mesma altura da pipa dele".
- **`Pipa.cs`**: `Pipa.Todas`, a lista das pipas que já existia, agora pública e só de leitura.
- **`UI/MetrosPipa.cs`** (NOVO, um MonoBehaviour só): o rótulo "48 m" em cima de cada pipa no céu, seja do jogador, de rival ou de empinador.
  - Usa um único Canvas aninhado no HUD, com no máximo 16 pílulas reaproveitadas (as das pipas mais perto da câmera).
  - Os textos ficam guardados por número, então não aloca memória a cada quadro.
  - Some fora da tela, atrás da câmera, a mais de 160 m, em conversa e com os marcadores desligados.
  - Visual Pipaverso: pílula de papel com a fonte Lilita One. A pipa do jogador tem pílula laranja.
- **`Jogo.cs`**: cria e atualiza o `MetrosPipa` junto com os `RotulosMundo`.

## Prova
As fotos e medidas estão em `production/qa/evidence/pedidos_2026-11-22/t25_altura_corte/`.

### Fora do Play: teste de lógica (`resultado_logica.txt`, `t25_logica.cs`)

| Caso | Diferença de altura | Resultado |
|---|---|---|
| Praça × praça | 3 m | corta em 4,06 s, com som |
| Praça × praça | 10 m | nunca corta (20 s) |
| Jogador × criança | 3 m | corta em 4,04 s |
| Jogador × criança | 10 m | nunca corta |
| No limite | 5,0 m | corta |
| Logo acima do limite | 5,5 m | não corta |
| Cruzou e se afastou | 3 m → 10 m | soltou sem corte (`saidas_por_altura=1`) |
| Limite desligado (0) | 10 m | corta, como antes |

### No Play, cidade por setores, sem gravar, mundo livre

**Rótulos** (`rotulos_ceu_1.png`, `rotulos_medidas.txt`):
- 28 pipas de empinadores no céu.
- 11 rótulos à mostra na foto, com os textos certos ("72 m", "85 m", "69 m", "80 m", …): cada um é o metro de linha arredondado de cada pipa.
- `MetrosPipa.Atualizar`: **0 bytes alocados em 300 chamadas**.
- O editor rodava a cerca de 14 fps e a tela tinha 1475×715.

**Corte** (`corte_medidas.txt`; fotos `corte_1_antes.png`, `corte_2_cruzadas.png`, `corte_3_depois.png`). As linhas se cruzam exatamente num ponto, e o jogo lê os ajustes do json (`difAlturaCorte=5`).

| Medida | Par a 3 m (Leo y=54,1 × Bia y=57,1) | Par a 10 m (Caio y=54,1 × Duda y=64,1) |
|---|---|---|
| Passo fixo de 0,02 s | corta em 4,06 s | nunca corta |
| Jogador × criança, passo fixo | corta em 4,04 s | nunca corta |
| Quadro a quadro no Play | cruzou e **cortou em 4,26 s** (som pedido) | ficou em contato e **não cortou** em 12 s |

**Save do Eduardo**: md5 5e2f9d401ff689a8586e90df1911060b, `cmp` igual à cópia. Saí do Play, soltei a trava e apaguei a minha linha da fila.

## O que sobrou
- **Fotos de corte**: a câmera não subiu o bastante, então nelas aparecem só os rótulos de baixo ("50 m"). As pipas de cima dos pares de teste (54 e 64 m) ficaram fora do quadro. As medidas estão completas no txt.
- **Rótulo da pipa do jogador (laranja)**: não foi fotografado. A pipa do jogador estava caída (só aparece o "Sua pipa 13 m" antigo, no topo). O código é o mesmo das outras pipas.
- **Rótulo através da parede**: o rótulo não testa se está tapado por paredes. Uma pipa atrás de um prédio mostra o número por cima do prédio, como a pílula "Sua pipa" que já existia.
- **Trava da noite de 22/11**: um laço de espera meu ficou com a trava das 22:58 às 00:07 sem usar o editor. Foi corrigido: na vez seguinte peguei a trava à mão.
