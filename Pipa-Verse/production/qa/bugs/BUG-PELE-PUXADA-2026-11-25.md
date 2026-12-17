# BUG-PELE-PUXADA-2026-11-25 — pele do braço esquerdo dentro do tronco no clipe de empinar original

## Summary
**Status**: Open — pendência para o Eduardo decidir (ordem do coordenador, 25/11 02:5x: não trabalhar mais nela no P07)
**Severity**: S3 (visível só de perto, num instante; viola a lei "nenhum membro entra no corpo")
**Encontrado por**: P07 (pedido 7, pipas no fio), medida no Play, 24–25/11

## O que é
O braço esquerdo do clipe de empinar original (`Resources/AnimacoesJogadorGenies/pipa_parado.anim` e `puxar_linha.anim`) põe a pele
da parte de dentro do braço (malha AvatarBase_recmdZ4c4ENEO817_6, vértices v1705/v1719, pesos LeftArmTwist1 0,69–0,75) dentro do tronco.
- Os dois arquivos têm as MESMAS curvas; só o nome difere. O braço também é o mesmo do `idle`/`idle_peso`.
- Músculo "Left Arm Down-Up" ≈ −0,49. Medido no Play: ombro esquerdo com abdução de 14–17°.
- Esse braço aparece:
  - em toda criança que empina a mais de 40 m da câmera (sem a pose calculada);
  - nos 0,25 s em que a pose calculada entra por cima (`EmpinarComoJogador.cs:188`, ENTRADA), por exemplo quando a criança começa
    a puxar a pipa do fio perto do jogador.

## Números (Play, por quadro, voltas sem a costura)
| Medida | Quadros | Com pele dentro | Máx. |
|---|---|---|---|
| Puxando do fio (pose do jogo), Vitor, 25/11 01:1x | 71 | 1 (a entrada da pose) | 11,6 mm |
| Puxando do fio (pose do jogo), Manu, 25/11 01:1x | 194 | 1 (a entrada da pose) | 11,1 mm |
| Só empinando (pose do jogo), Vitor + Manu | 232 | 0 | 0,0 mm |
| Clipe PURO (modo CRU, pose calculada desligada), Vitor, 25/11 02:5x | 126 | 123 | 4,1 mm |

- Confirmado fora do Unity, no .obj gravado do quadro: voltas GLOBAIS +0,96…+1,01 (`tools/pedidos_2026-11-23/p07_pipas_fio/medidas/pele_voltas_obj.txt`).
- Abrindo o braço na simulação (`pele_abrir_obj.py`, `medidas/pele_abrir_obj.txt`): Vitor chega a 0 com +2° e Manu com +4°.
- Arquivos: `medidas/CRU4_Vitor_resumo.txt`, `PUX2_Vitor_resumo.txt`, `PUX3_Manu_resumo.txt`.

## Correção preparada (NÃO aplicada)
- `tools/pedidos_2026-11-23/p07_pipas_fio/aplicar8b.py`: +5° de abdução (margem sobre os 4° da simulação) no músculo
  "Left Arm Down-Up" dos 2 clipes de empinar.
  - No lado negativo do músculo, +5° = +5/60 no valor: −0,499…−0,477 → −0,416…−0,393.
  - O ombro fica a ~19–22° de abdução, dentro da Biomecanica. O braço direito e o idle não mudam.
  - Depois de aplicar, reimporta com `tools/ue/rs/p07_reimportar.cs`. Reversível com `--desfazer`, que devolve a cópia de `antes/`.
  - Está SUSPENSO: o arquivo `NAO_APLICAR_8B` na mesma pasta faz o script sair sem gravar.
- Teste já pronto para quando o Eduardo decidir: `vaga_P07_PELE_V2.sh` (modos CRU/BASE/PUX; o critério é pele 0 em todos os quadros).
- Clipes intactos: md5 pipa_parado a5aa13f3a8fe31928a63d823ea106d7c, puxar_linha c463424d4b736696f79616c32b0ed920.

## Decisão pendente (Eduardo)
- Aplicar os +5° no braço do clipe de empinar, que muda o que se vê longe e na entrada da pose, ou deixar como está.
- O `idle` tem o mesmo braço: não foi medido no corpo das crianças paradas.

## 25/11 04:30–05:30: vaga P04_PELE_BRACO e o preparo da _2 (fora do Unity)
- **Vaga P04_PELE_BRACO** (+14° no clipe e +4° na pose, só NPC): a pele deu 0 vértice dentro em TODOS os quadros dos 4 NPCs (CRU/BASE/PUX/FOTO).
  Desfeita por causa da regressão (abaixo). Depois de desfazer, o Personagem.cs e o PoseCalculadaGenies.cs ficaram IGUAIS às cópias
  de antes do aplicar9 (diff vazio). A compilação a seco do jogo dá os mesmos 15 erros da base: o compilador a seco não acha
  NpcsGenies/MotoristaVeiculo; o Unity compila com falhou=False.
- O "erros_console=1" depois de desfazer é uma entrada no CONSOLE, não erro de compilação (falhou=False). O Editor.log daquela
  sessão foi sobrescrito pelas aberturas do P02 e não dá para dizer qual era; erros do Play continuam no console depois do Play.
- **(i) Yasmin 2 "Perdida": não é perda da pipa nem corte.**
  - Ela enroscou NATURALMENTE durante um corte (`corte=True` no log) e puxou. A pipa escapou caindo (SoltasCaindo=1,
    PipaDesenroscar.cs:73/75 → Rival.cs:328-333 SoltarDoFioPara).
  - Ao pousar, `Pipa.cs:574` (`if (Colidir(true)) state = EstadoPipa.Perdida;`) marca "Perdida" = "pousada no chão".
  - A criança vai buscar (Missao.cs:533-617, até 45 s), pega a MESMA pipa (`k.Pegar()`), volta ao posto e relança em 7 s
    (Rival.cs:393 `relaunchAt = lost ? 7f : 0f`).
  - A medida (FOTO8) acabou 35 s depois da soltura, cedo demais para a volta.
- **(ii) Por que o Vitor demora 60–90 s:** a pipa cai (~5 s), ele persegue até ela pousar e chega (≤ 45 s, Missao.cs:600), volta
  andando ao posto a 2,4 m/s, espera 7 s e relança, e a linha passa de 15 m.
  - **Caso em que NUNCA voltava:** o `aoChegar` da volta só é chamado por PersonagemMovel.Update quando o agente está na malha de
    navegação (PersonagemMovel.cs:93 sai cedo se `!agente.isOnNavMesh`). Fora da malha, a criança ficava "voltando" para sempre.
  - **Correção `aplicar10.py`:** tempo-limite de 40 s na volta (Missao.AtualizarPerseguicoes). Passou disso, termina a volta ali
    e relança a mesma pipa.
- **(iii) ≥ 60 quadros de puxada:** se der menos, a V2 faz um 2º enrosco na mesma criança (PUX8b).
- **(b) Mão × carretel 14,7–15,9 mm DENTRO:** é sobreposição, não folga (`mão_dentro_carretel` mede vértice da mão atrás da
  superfície do carretel).
  - Já era assim ANTES do +14° (CRU4_Vitor com o clipe original: 15,9 mm).
  - Causa: CarretelNaMao.cs:228-229 (ramo sem a pose calculada) põe o eixo do carretel passando pelo CENTRO da mão.
  - **Correção `aplicar11.py`:** CarretelNaMao.AjustePegadaNpc, só NPC. O valor é MEDIDO na vaga: o p07_medir grava "AJUSTE=x|y|z",
    o quanto o carretel anda para o pior vértice da mão ficar 2 mm fora. Depois o CRU8P confere 0 mm dentro, e o valor é gravado.
- **(c)** Os corpos base são 2 (recmdZ4 "menino", recmDqo "menina"). A V2 mede 2 crianças de cada (`p07_corpos.cs` lista quem usa cada um).
- **(d) Foto do pedido 7:**
  - enrosco provocado num cabo BAIXO e perto (`p07_provocar` "baixo": 2,5–7 m acima da mão, ≤ 12 m);
  - ponto a 6–30 m com campo de visão próprio de 20–60°;
  - só salva com a criança ≥ 15% da altura do quadro e a pipa ≥ 3%.
- **3 m antes × depois:** câmera de 45°, ponto livre (sem outra criança nem cenário na frente) e a criança certa com ≥ 40% da altura.
- **(e)** O jogador (112 de 112 quadros, 33 mm) fica com outro agente: `medidas/JOG8_resumo.txt`.
- **Compilação a seco** do jogo com as cópias de aplicar9+10+11 (`copias_editadas.py` + `SUBST`): os mesmos 15 erros da base, 0 novo.
  Os scripts rs (p07_medir, p07_provocar, p07_pegada, p07_corpos, p07_npc_clipes) dão 0 erros.

## 25/11 05:37–06:00: vaga P04_PELE_BRACO_2 — NÃO passou, tudo desfeito (commit da1286384)
- **1ª rodada sem medida:** o roteiro passou "João" ao p07_medir com o acento mal codificado e o \r do Python no Windows; nenhuma
  medida rodou. Corrigido no roteiro com PYTHONIOENCODING=utf-8 e tr -d '\r'. Parei às 05:47 e rodei a continuação
  (`vaga_B9_cont.sh`) com Vitor, Clara, Luna e Kaique.
- **Pele braço × tronco: 0 vértice em TODOS os quadros medidos**, nos 2 corpos.
  - CRU: Vitor 106, Kaique 78, Luna 68 (Kaique e Luna < 100: CRU de 15 s curto);
  - BASE: Vitor 140, Luna 111, Kaique 115;
  - PUX: Vitor 75, Luna 210;
  - FOTO: 432 quadros.
  - 0 junta fora da Biomecanica. Clara não foi achada empinando (0 quadros).
- **Regressão do pedido 7:** a mesma pipa voltou para as provocadas (Vitor em 81 s, deixou cair e foi buscar; Luna em 35 s), 0 presas no fim.
- **DEFEITO NOVO do pedido 7, enrosco em laço:** o Arthur (grupo 1, a 30 m do posto, linha de 9,7 m) enroscou 11 vezes no MESMO gancho
  (−9,9; 13,0; 5,0) a cada ~10 s nos 100 s da medida. Contadores do Rival desde o início do Play: Enroscos=50, Soltas=49.
  - Ele tira a pipa na mão e relança no MESMO lugar, embaixo do fio. O replanejar longe do fio só vale para o posto.
  - A correção vai à parte, como defeito do pedido 7: relançar longe do último gancho.
- **Mão × carretel:** o ajuste medido (0,0005; 0,0245; −0,0002) baixou de 15,9 para 8,4 mm dentro no Vitor, mas não zerou (um passo só não basta).
  O CRU8P da Luna não rodou (teto).
- **Foto do pedido 7:** `FOTO8_Vitor_puxando_perto_Arthur_2_1.png` e `_2_2.png` (criança 19%/17%, pipa 4%/6% do quadro): o Arthur puxando
  e a pipa presa no MESMO quadro, mas com a criança meio tapada pelo muro da escada. É o caso do laço acima, não um enrosco provocado
  (o Vitor não tinha cabo baixo a 12 m).
  - A mensagem do commit diz "fotos … 3": conta também `FOTO8_Manu_puxando_perto_Yasmin 2_2_1.png`, da rodada anterior (04:34), que não serve.
- **3 m:**
  - ANTES `BASE8A_Vitor_frente_3m_Vitor.png` (45% da altura, boa) e `BASE8A_Vitor_costas_3m_Vitor.png`;
  - DEPOIS `BASE8_Vitor_frente_3m_Vitor.png` corta o braço esquerdo embaixo (43%, mas a câmera ficou baixa): não dá para comparar o braço;
  - as de costas do DEPOIS não saíram, porque a BASE de 22 s acabou antes do passo de 22,5 s;
  - a de frente da Luna não foi salva (fora do quadro).
- Desfeito: aplicar9/10/11. Originais e jogador com md5 intacto; compilação depois de desfazer com falhou=False e erros_console=0.
