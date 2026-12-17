# t07 — Janelas "bugadas" nos prédios (12/11/2026)

## Pedido
Vídeo `C:\Users\Usuário\Desktop\Prédios.mp4`. O Eduardo diz: **"As janelas aqui estão bugadas, ó. Entendeu?"** e aponta para a fileira de prédios
de 5 a 7 andares, coloridos (vinho, marrom, verde-oliva, mostarda, vermelho), do outro lado da avenida.
Nos quadros q_0001, q_0005, q_0009 e q_0014 nenhuma janela aparece como janela. São "garranchos": pedaços de caixilho claro, vidro
escuro e grade preta, esmagados uns nos outros, com formatos diferentes em cada janela.
Zoom dos quadros:
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t07_janelas_predios\fotos\zoom_q0001.png`
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t07_janelas_predios\fotos\zoom_q0009.png`
- `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t07_janelas_predios\fotos\zoom_q0014.png`

## Quais prédios
São os **prédios gerados do Centro**:
- os 45 `Predio_Q*` ("Reais", refeitos em 19/10 por `tools/predios_centro/b_predio_real.py`);
- os 11 `T31_*` (de 29/10, feitos por `t31_gerar2.py` no mesmo estilo).

Os modelos estão em `Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/Reais` e `.../T31`. As cores e o formato batem com
`tools/agentes_21-10/APROVACAO_29-10/T31_predios_feios/03_REAIS_cor_DEPOIS.jpg`: platibanda com rufo, faixa de laje e as mesmas cores.

Onde procurei antes de achar estes:
- o gerador do Centro antigo (`tools/centro/gerar_centro_blender.py`): cores pastel e prédios apagados em 19/10;
- a Laje Nova (`ln_predios.py`): 1 a 3 andares, com sacadas e janelas da biblioteca;
- os .glb do Sketchfab (`LIMPOS_1.jpg`);
- os 12 T31 antigos;
- os nomes da cena `ReeloCity.unity` (janelas e grupos);
- os relatórios do t22, t25, t18 e t06.

## Causa
- `tools/ue/rs/otimiza_lod_predios.cs` (20/10) fez o LOD1 destes prédios com o UnityMeshSimplifier, nestas condições:
  - qualidade 0,2;
  - `Agressiveness 7`;
  - `PreserveBorderEdges = false`.
- As janelas desses modelos são caixas soltas (`b_predio_real.py` `janela()`, linhas 152–173): caixilho de alumínio, 2 folhas de vidro, peitoril de granito, grade de barras de 1,6 cm e ar-condicionado. Em caixa solta o simplificador não tem aresta para colapsar. Ele junta vértices de caixas diferentes, e o vidro, o caixilho e a grade de cada janela se esmagam. Isso dá o "garrancho" do vídeo.
- Pior: quase não reduz. A Fachada do Q10_103 tem 10.632 triângulos no original e 8.672 no LOD1.
- Esse LOD1 aparece em três situações:
  - no editor, a partir de ~115 m (lodBias 2);
  - na build, no anel "médio" das células (`SetorCidade`, que usa o LOD mais simples). O vídeo é na build: os prédios estão a ~100 m;
  - na versão distante (`tools/web/WebSetores*.cs`, que também usa o LOD mais simples).
- Não é textura nem material. Também não é o mesmo defeito de outros tópicos:
  - t22: fachada lisa das torres T1, T2, T4, T6, T7, T10 e T11, que não fazem parte destes 56 prédios;
  - t25: interior aparecendo;
  - t18: metal espelhado nas Praca_Casa1.

## Correção (sem modelo novo: correção de LOD de modelo aprovado)
Arquivo: `tools/agentes_12-11/t07_janelas_predios/t07j_lod.cs`. Ao aplicar, ele vai para `tools/ue/rs/t07j_lod.cs`, com o ARG `simular`, `aplicar` ou `desfazer`.

O LOD1 é remontado por regra. **Nenhum vértice se move**: o script só escolhe triângulos do original.
- **Corpo e Cobertura**: ficam com a malha original. São leves, de 270 a 700 triângulos.
- **Fachada**:
  - sai a grade de ferro e o ar-condicionado, que de longe não se veem;
  - do caixilho de alumínio, do peitoril e da faixa de laje fica só a face da frente, a que olha para a rua;
  - o vidro e o requadro do vão ficam inteiros.
- **Térreo**: da porta de aço, da grade e do alumínio fica só a face da frente.
- **Sacadas**: da grade e do alumínio fica só a face da frente.

Também não muda:
- o LODGroup: mesmas distâncias e mesmos renderizadores;
- o LOD0 (de perto), que continua o original aprovado.

As malhas novas vão para `PrediosCentro/LOD/<glb>_LOD1j.asset`. As antigas (`<glb>_LOD1.asset`) ficam guardadas até a aprovação, para o `desfazer`.
Cópia das 56 antigas: `tools/agentes_12-11/t07_janelas_predios/antes/LOD/`.

### Medição (estimativa lida dos .glb, ANTES da aplicação)

| | Original (LOD0) | LOD1 antigo (q20) | LOD1 novo |
|---|---|---|---|
| 45 Predio_Q* | 766 mil triângulos | | 198 mil triângulos |
| 11 T31 | 172 mil triângulos | | 44 mil triângulos |
| Total | | ~755 mil (soma das malhas `__q20`) | ~242 mil |

O LOD1 novo fica cerca de 3 vezes mais leve que o antigo, e sem nenhuma janela deformada.

## Para a build
O anel médio e a versão distante da build saem do LOD1. A cópia otimizada (pipeline WebSetores/WebSetoresCenas) precisa ser gerada de novo para levar a correção. Isso é com o coordenador / o12.

## Prova (FASE B — coordenador)
Script: `tools/ue/rs/t07_prova.cs`. Roda com o Play aberto e a cidade carregada, em ~40 s. Não grava nada e devolve o jogador e a hora.

```
sed "s#@ARG@#depois#" ue/rs/t07_prova.cs > ue/rs/t07_prova_r.cs; bash rs.sh t07_prova_r.cs 60
```

Depois espere a linha `FIM` em `tools/agentes_12-11/t07_janelas_predios/fotos/registro_depois.txt`.

O que o script faz:
- Mede o LOD1 dos 56 prédios:
  - peças `__q20` contra `__j`;
  - triângulos;
  - vértices do LOD1 fora do lugar. Antes: muitos. Depois: 0.
- Tira 2 fotos de cada um dos 3 maiores prédios. Uma na distância em que o jogo já mostra o LOD1. Outra a 40 m, com o LOD1 forçado só na foto, para ver as janelas.
- As fotos ficam em `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t07_janelas_predios\fotos\t07_depois_*.png`.

Critério:
- `__q20=0`;
- vértices fora do lugar = 0;
- nas fotos, cada janela é um vidro escuro com caixilho e peitoril, sem pedaço esmagado.

Também existe o modo "antes" (`@ARG@` = `antes`), para comparar. Ele só faz sentido se rodar ANTES da aplicação, ou depois de um `desfazer`.

## Status
**PRONTO PARA APLICAR NO LOTE do coordenador** (16:40). Nada foi aplicado em Assets/cena por mim. Comandos em `tools/agentes_12-11/LOTE_status.txt`:
- aplicar: `cd "D:/Pipa Verse/Pipa-Verse/tools" && bash rs.sh t07j_aplicar.cs 280` (precisa da ReeloCity como cena aberta; se não estiver, devolve "ERRO: nenhum prédio..." sem mexer em nada);
- medir sem gravar: `t07j_simular.cs`; desfazer: `t07j_desfazer.cs`;
- prova no Play: `bash rs.sh t07_prova_depois.cs 60` → `fotos/registro_depois.txt` (FIM) + `fotos/t07_depois_*.png`.
Falta: aplicação (coordenador), prova no Play (Fase B), e refazer a cópia otimizada da build para levar ao anel médio/versão distante. Depois do "aprovado": apagar os `PrediosCentro/LOD/Predio_Q*_LOD1.asset` e `T31_*_LOD1.asset` antigos (substituído = apagado).

## Fase B (22:00) — veredito: PROVA INVÁLIDA (não mediu)
- A correção está aplicada: os 56 `PrediosCentro/LOD/*_LOD1j.asset` foram gravados às 21:36, e a `ReeloCity.unity`, salva às 21:40,
  referencia as malhas novas (guid do `Predio_Q10_103_LOD1j` presente na cena).
- A prova `t07_prova_depois.cs` (22:00:06) não deixou nada: não há linha "result" no `faseB.log`, não há `fotos/registro_depois.txt` e não há
  fotos. Causa provável: a medida dos 56 prédios (vértices LOD0 × LOD1) rodava dentro do `Run`, e o `run_script` passou dos 60 s.
  O próximo comando do coordenador saiu 65 s depois.
- Rodada 2: `tools/ue/rs/t07_prova2.cs` (0 erros no Roslyn). O `Run` só inicia a corrotina; o registro nasce na hora e cada parte tem try/catch.
  Ela fecha o diálogo (aborta se ele não fechar), esconde o cartão e termina em chão seco. Comandos em `rodada2/ORDEM.txt` e `rodada2/prova.sh`.

## Fase C (00:00) — veredito: PASSOU nas fotos; a medida numérica não saiu (rodada3 só de prova)
- `fotos/registro_depois.txt`: "ERRO na medida: There is no 'MeshFilter' attached to the "Cauda"". Um LODGroup de pipa/rabiola tem renderer sem
  MeshFilter, e o `GetComponent()?.` não pega o "null falso" da Unity. Por isso não saíram as contagens `__q20`/`__j` nem os vértices.
- Fotos com o LOD1 forçado a ~50 m:
  - `t07_depois_1_Predio_Q3_032_LOD1j_perto_LOD1_forcado.png` e `t07_depois_3_T31_53_LOD1j_perto_LOD1_forcado.png`: cada janela é um vão limpo
    (vidro e caixilho), sem nenhum dos "garranchos" de `zoom_q0009.png`.
  - Ressalva para o Eduardo: no LOD1 o vidro sai claro (reflete o céu) e sem a grade/ar-condicionado; no LOD0 ele é escuro e com grade.
    É a troca prevista no LOD1, mas dá para notar a mudança a ~115 m.
- A foto "longe" do Q3_032 saiu virada para a Arena (`..._longe_LOD_do_jogo.png`); a do T31_53 longe ficou boa.
- Rodada 3: `tools/ue/rs/t07_prova3.cs` (0 erros), com TryGetComponent e o nome do prédio tirado da malha com "__". Ver `rodada3/ORDEM.txt`.

## Fase D (01:45) — veredito: PASSOU
- `fotos/registro_depois.txt` (01:59): 56 prédios com LOD; peças do LOD1: **0 antigas (__q20)** e 834 novas (__j); **vértices esmagados 0/413.676 (0,0%)**.
  Triângulos: LOD1 com 208 mil (antes ~755 mil) contra 938 mil do LOD0.
- Fotos com o LOD1 forçado (`t07_depois_1_T31_B116_perto_LOD1_forcado.png`, Q3_032, T31_53 da Fase C): nenhuma janela esmagada.
- Ressalva para o Eduardo:
  - no LOD1 (a partir de ~115 m, e no anel médio da build) as janelas ficam mais lisas, porque sai grade, ar-condicionado e fundo de caixilho.
    No T31_B116, que é escuro, elas quase somem na fachada;
  - a foto `t07_depois_2_Predio_Q26_082_perto...` caiu num telhado (o ponto escolhido pela prova), sem efeito no veredito.
- Pendências que não são deste tópico: refazer a cópia otimizada da build e, depois do "aprovado", apagar os `*_LOD1.asset` antigos.

## Rodada LP (15/11/2026) — prédios low poly (O12G) — PROVA PRONTA, ainda NÃO rodada no Play
- A troca do O12G tirou INTEIROS os 45 `Predio_Q*` (Reais) e os 11 `T31_*` deste tópico (82 raízes `LP_*` no lugar, lista em `rodada_lp/lp_lista.txt`).
  Na cena sobraram só 12 `Predio_Q*` do gerador antigo do Centro (`rodada_lp/predios_antigos.json`), e eles não tinham LOD1 `__q20`.
  O defeito antigo (LOD1 esmagado pelo simplificador) não vale para os LP: o LOD1 deles vem do gerador (modo longe), o anel médio copia esse LOD1 e o anel longe entra inteiro (≤ 4000 tri, `CidadeSetoresHlod.INTACTO`).
- Análise fora do Unity (`rodada_lp/lp_glb_analise.py`, LOD0 e LOD1 dos 83 LP lidos de `Assets/.../LowPoly_Predios/Glb`, saída em `lp_glb_analise.txt`):
  - 0 material inexistente;
  - **0 de 31.336 triângulos do atlas com UV fora da célula**;
  - 0 z-fighting entre materiais diferentes. Só o `LP_137` tem 32 pares coplanares do mesmo reboco branco na cantaria: mesma cor, fica como observação, não é janela.
  - Os 25 `LP_*.mat` são URP/Lit opacos e têm textura.
  - O cache dos setores agora leva a versão no nome (`MalhasSetor/<guid>_<id>_v<hash>`).
- O que só aparece no Play, e a prova mede:
  - material nulo ou trocado nos setores;
  - LOD1 ou `_medio` velho;
  - UV da malha copiada para o setor;
  - `__q20` em algum LODGroup.
- Prova: `bash tools/agentes_12-11/t07_janelas_predios/rodada_lp/prova.sh`, que roda `tools/ue/rs/t07_prova_lp.cs` (0 erros CS fora do Unity).
  O resultado sai em `rodada_lp/registro.txt` (última linha `T07_LP=PASSOU|FALHOU`), com as fotos `rodada_lp/fotos/t07lp_*` (Q3_032 e T31_B116, no LOD do jogo e a 40 m com o LOD1 forçado).
  Não há aplicar.sh: não achei defeito para corrigir.
