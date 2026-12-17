# Correções dos itens 1 e 2: pipa do jogador (agente a_pipa_jogador), 06/12

Fonte: PipaVerse-Unity63/Assets/PipaVerse/Scripts (cópia da árvore atual; originais em `antes/`). Nada foi gravado em Assets.
O Unity, a build e o .exe não foram abertos.
Para aplicar, copie `Assets/PipaVerse/Scripts/*.cs` desta pasta por cima de `PipaVerse-Unity63/Assets/PipaVerse/Scripts/`
(são 4 arquivos, sem arquivo novo e sem .meta). Diff completo: `git diff --no-index antes Assets`.

## Arquivos mudados

| Arquivo | +/- | O que muda |
|---|---|---|
| CameraRig.cs | +105 | 3ª pessoa (item 1): faixa de pitch em que a pipa fica no quadro, calculada da posição real da câmera |
| Jogo.cs | +86 | foco da câmera também no Recolhendo (2a), pose de girar presa à linha no recolher (2b), saída curta no lugar da chegada (2e), logs |
| CarretelNaMao.cs | +22 | sem giro duplo na pose de girar (2c), carretel sai junto na saída do recolher, `RaioLinha` |
| AjustesPipaJogador.cs | +17 | campos novos de ajuste: `margemPipaTela3P` 0,8, `pitchMaxPipa3P` 1,2, `taxaQuadroPipa3P` 4, `saidaRecolher` 0,3 s |
| Entrada.cs | não mudou | não foi preciso (o mouse vertical na 3ª pessoa era opcional e não foi feito) |

### Item 1: 3ª pessoa, a pipa sempre dentro do quadro (CameraRig.cs)
- **Antes**, na linha 177 havia `pitch → clamp(elev·0,75, −0,2, 0,35)`, e isso só valia depois de 1,2 s sem mexer na câmera.
  A borda de cima da tela fica a ~40°, então a pipa alta saía do quadro.
- **Agora**, com a pipa em foco na 3ª pessoa, o código calcula a cada quadro a faixa de pitch `[pCima, pBaixo]` em que a
  pipa fica a no máximo `margemPipaTela3P` (0,8) do meio-campo vertical, em cima e embaixo.
  - A posição na tela é medida da câmera onde ela vai estar com aquele pitch (`PipaNaTela3P`). É a mesma conta do Update:
    - `elev = clamp(−0,9·p + 0,2, elevMinPipa, 1,1)` muda a altura da câmera;
    - a câmera fica em `pivô + dir(elev)·distância atual`;
    - ela mira `pivô + olhar(p)·10`;
    - a posição na tela é projetada com o FOV e o aspecto da câmera.
  - Cada limite sai por bissecção (16 passos), entre −0,75 e `pitchMaxPipa3P` (teto 1,2 rad, que é o limite do LimitarPitch).
  - A assistência de antes continua sendo o olhar preferido. A faixa só corrige o pitch quando a pipa sairia do quadro.
  - A faixa vale **sempre**, inclusive mexendo nas setas.
  - O movimento é exponencial (`taxaQuadroPipa3P` 4/s), então é suave e sem tranco.
- A 1ª pessoa não mudou: `SeguirPipaPrimeiraPessoa` está intocado e a faixa só roda com `!primeiraPessoa`.
- **Para o Eduardo decidir:** com a pipa acima de ~45–50° de elevação, manter a pipa a 0,8 faz a câmera olhar para cima, e o
  personagem sai pela parte de baixo da tela. Isso acontece porque a altura da câmera com a pipa no ar está presa em
  `elevMinPipa` (0,12). É a consequência direta do pedido. Se ele quiser o personagem e a pipa juntos, a altura/distância da
  câmera com a pipa alta tem de mudar (decisão de design, não feita).
- A guinada (pipa saindo pelo lado ao girar com as setas) continua como era: volta para a pipa após 1,2 s.

### Item 2: recolher (F)
- **(a) Jogo.cs:472.** O foco agora inclui `EstadoPipa.Recolhendo`, e a 3ª e a 1ª pessoa seguem a pipa até ela chegar à mão.
  Efeito colateral: o `jogador.Animar(..., focus)` também recebe o foco, então a cabeça olha para a pipa no recolher, como já
  fazia no voo.
- **(b) Jogo.cs:723.** O Recolhendo toca `CarretelNaMao.ClipeGirar` (pose_i14_girar, aprovada) no lugar de pose_i14_recolher.
  - O avanço é `faseGirar += voltas/s · dt`, com `q = fase · 48`.
  - A pose tem 49 quadros, e pelo `i14_carretel.json` o carretel dá exatamente 1 volta do quadro 0 ao 48 (conferido: 0°, 90°,
    180°, 90°, 0° em quaternião = 360°). Então 1 volta da pose = 1 volta do carretel.
  - `voltas/s = |pipa.lineRate| / (2π · CarretelNaMao.RaioLinha)`, limitado a `giroMaxVoltas` (8).
  - O mesmo vale para o Z (pull), que já usava a pose de girar. Antes ela rodava a 24 q/s fixos (0,5 volta/s) e o giro da linha
    era somado por cima.
- **(c) CarretelNaMao.cs:431.** Na pose de girar, `GirarCarretel` não soma mais nada (`GiroPelaPose`). O ângulo que já estava
  acumulado fica como deslocamento fixo, então não há pulo, e o disco gira só pela pose.
  Fora da pose de girar (pinça, puxada, dar linha), o giro pela linha continua como era.
- **(e) A chegada.** `Recolhendo → Guardada` não toca mais a pose_i14_chegada (1,5 s de mão vazia levantada).
  - A pose de girar fica no último quadro e o peso cai de 1 para 0 em `saidaRecolher` (0,3 s, SmoothStep). Depois vem o
    `FimPoseCena` normal.
  - O carretel sai na hora em que a saída começa (`saindoDoRecolher`), para não ficar solto no ar enquanto as mãos descem.
  - A chegada continua existindo para os NPCs (EmpinarComoJogador).
- **Raio real do carretel.** O carretel novo (Resources/Pipa/Carretel_Novo.fbx) tem abas com raio de 0,110 m e miolo com raio de
  0,088 m. São medidas da malha em tools/pedidos_2026-11-29/i14_maos_unity/RELATORIO.md e em t04 conferencia/relatorio.md.
  - O código usa `raioNovo = 0,8 × 0,110 = 0,088 m`, o miolo, onde a linha enrola. Está certo.
  - Sem o carretel novo, ele usa o tambor do nível (0,036 / 0,0375 / 0,0495 / 0,0525 m).
  - O log mostra o raio que estiver em uso.
  - **Atenção:** a 3 m/s com r = 0,088 m dá **5,4 voltas/s**. A mão da pose de girar dá 5,4 ciclos por segundo, o que é rápido de
    ver e fica abaixo do teto de estroboscópio (8). No Z (5 m/s) dá 9,0 voltas/s, então o Z fica limitado a 8 (a linha anda mais
    que o carretel). Se ficar frenético para o Eduardo, as alternativas são diminuir a velocidade ou `giroMaxVoltas`.

### (d) Velocidade do recolher a 3 m/s: fica com o agente da disputa (b_disputa)
Não editei Pipa.cs. O valor está em **Pipa.cs:582**:
```csharp
if (state == EstadoPipa.Recolhendo) lineLength -= 15f * dt;
```
Recomendo **não trocar o literal por 3f**, porque as pipas dos NPCs também usam esse código (Demo/Missao.cs:991 chama
`e.kite.Recolher()`). O melhor é:
1. Pipa.cs, junto da linha 50: `public float velocidadeRecolher = 15f;` (NPCs como eram).
2. Pipa.cs:582: `if (state == EstadoPipa.Recolhendo) lineLength -= velocidadeRecolher * dt;`
3. Pipa do jogador em 3 m/s. Os caminhos são dois:
   - b_disputa põe `velocidadeRecolher = 3f` na criação da pipa do jogador;
   - ou, depois de aplicado, o coordenador soma uma linha no `PassoFixo` do Jogo.cs, antes de `pipa.Update(dt, ...)`:
     `pipa.velocidadeRecolher = 3f;`. Melhor ainda, ler isso de um campo `velocidadeRecolher` em AjustesPipaJogador.

   Eu **não** pus essa linha no Jogo.cs para não quebrar a compilação se o campo não existir.

Minhas mudanças funcionam com qualquer velocidade, porque o avanço da pose lê `pipa.lineRate`.

## LEI do Eduardo (biomecânica, nada entra em nada)
- **Nenhum ângulo muda.** A pose de girar aprovada é a mesma (Resources/pose_i14_girar.json intocado). Só muda o quadro tocado
  por segundo.
  - Em quadro fracionário, o `PoseCalculadaGenies` interpola entre dois quadros aprovados vizinhos, como já fazia em todas as
    poses (o `q` sempre foi fracionário).
  - Não há conta de junta nova, IK novo ou osso girado por cima.
- **O carretel** na pose de girar é só o da animação (i14_carretel.json) mais o deslocamento fixo que já existia. Não há giro
  somado e a mão continua no disco.
- **Na saída de 0,3 s** o carretel sai junto, então a mão não fica fora de um carretel solto.
  - As mãos misturam da pose aprovada para a animação normal, como em toda saída de pose.
  - Ficam ~0,3 s de mão vazia na forma de segurar o carretel, contra 1,5 s antes.
- Não foi possível rodar `Biomecanica` nem medir a malha aqui, porque o Unity não foi aberto (REGRAS). O coordenador confere nas
  fotos.

## Logs de prova (jogo compilado)
- `[CAM3P] dentro=sim|não estado=… telaX=… telaY=… (margem 0,80) pitch=… alvo=… elevPipa=…°`
  - Sai a cada 0,5 s com a pipa em foco na 3ª pessoa (Voando, Caída, Cortada, Recolhendo).
  - `dentro` é medido pela câmera real (`WorldToViewportPoint`).
  - Esperado: 100% `dentro=sim` e `telaY ≤ ~0,8`, com folga de alguns centésimos enquanto a câmera alcança a pipa dibicando.
- `[RECOLHER] recolhendo|saida clipe=pose_i14_girar quadro=… velocidade=−3,00 m/s raio=0,088 m voltas/s=5,43 giroPelaPose=sim giroLinha=…° pesoCena=… camera=3P|1P pipaNaTela=sim linha=… m`
  - Sai a cada 0,5 s recolhendo, mais as linhas da saída.
  - Esperado: `clipe=pose_i14_girar`, `giroPelaPose=sim`, `giroLinha` constante (não muda durante o recolher) e `pipaNaTela=sim`.
  - Na saída: `pesoCena` caindo de 1 a 0 em 0,3 s, nunca `pose_i14_chegada`.
  - `velocidade=−15,00` = Pipa.cs ainda não mudou (b_disputa).

## Roteiro de fotos / rajada
O `-conferir` (PercursoTeste) só tem `foto/rosto/ir/esperar/censo`. O `foto` trava a câmera (`ConferirOlhar`) e não tem como
soltar ou recolher a pipa, então a prova da câmera seguindo é **manual no .exe**, com rajada de capturas (Win+PrtSc ou a
ferramenta de rajada do coordenador). Posição: Praça do Vento, aberta.
```
# 1) lugar aberto (só para posicionar; depois jogar à mão)
ir 771 - 40
esperar 5
foto pj_praca_antes 771 - 40 771 6 120 8 6
```
À mão, depois das linhas acima:
1. **F** solta a pipa. **V** até a 3ª pessoa. Dar linha (botão direito) até ~40–50 m, com a pipa alta (> 50° de elevação).
   - Rajada **pj_cam3p_alta_01..10**, 1 por 0,5 s, sem tocar no mouse: a pipa sempre no quadro, no máximo a ~90% da altura.
   - Rajada **pj_cam3p_setas_01..06**: segurar a seta ↓ por 2 s. A pipa não pode sair por cima.
2. **Segurar F** (recolher) em 3ª pessoa:
   - rajada **pj_recolher3p_01..12**, 1 por 0,5 s: a câmera acompanha a pipa descendo, a pose de girar com o carretel girando e a
     mão no disco;
   - última foto **pj_chegada3p**, logo após a pipa sumir: em ≤ 0,3 s volta para a animação normal, sem a mão levantada vazia.
3. Repetir 2 em **1ª pessoa** (V): rajada **pj_recolher1p_01..12** e **pj_chegada1p**.
4. Zoom nas juntas (punhos, cotovelos, ombros) em 2 quadros de pj_recolher3p, para conferir contra a pose aprovada.
5. Guardar o Player.log com as linhas `[CAM3P]` e `[RECOLHER]` junto das fotos em production/qa/evidence/.

## Precisa rodar no editor?
Não. Os campos novos do AjustesPipaJogador entram com o valor padrão do código, mesmo se a cena tiver o componente salvo.
Não há script .cs para o relay.
