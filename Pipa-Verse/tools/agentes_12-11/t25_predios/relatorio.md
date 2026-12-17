# t25 — "Prédio do fundo bugado e o mais da frente mostrando por dentro." (12/11/2026)

Foto: `tools/agentes_12-11/imagens/t25_predios_fundo_dentro.png`. É uma avenida com canteiro central, com um prédio de tijolo à
direita (o da frente, que deixa ver por dentro) e uma torre clara com faixas pretas ao fundo.

## STATUS: BLOQUEADO — falta ver os prédios no Play (nada foi aplicado)
- Esperei a trava do Unity das 11:05 às ~16:00 sem conseguir a vez. Antes da fila justa perdi todas as passagens de trava.
  Depois entrei na fila em 11º. Donos que seguraram a trava por mais de 25 min: t14 (11:05–11:52), t09 (12:18–12:50) e o12d (14:55–15:48).
- Pelo método novo (15:55) a vez na fila serve só para APLICAR, mas ainda não sei o que aplicar: a foto não identifica os dois
  prédios com certeza. Avisei o coordenador e saí da fila. A prova de identificação está pronta para a FASE B (abaixo).

## Script de prova (FASE B, roda num Play já aberto com a cidade carregada)
`sed "s#@ARG@#antes#" tools/ue/rs/t25_prova.cs > tools/ue/rs/t25_prova_r.cs; bash rs.sh t25_prova_r.cs 60`
- Leva o jogador por 20 pontos da avenida central do Centro (x≈379, canteiro com árvores, sentidos sul e norte) e do bulevar
  (z≈405, sentidos leste e oeste). Em cada ponto põe a câmera de 3ª pessoa do jogo e tira um print:
  `agentes_12-11/t25_predios/fotos/prova_antes_<ponto>.png`. No fim devolve o jogador ao lugar de onde saiu.
- Depois faz a "foto de raio" das fachadas dos 32 prédios da avenida, só leitura: raios horizontais de 0,25 m vindos de fora.
  Cinza = parede de frente; VERMELHO = face de costas com culling (some e mostra o interior); LARANJA = face de dentro com material
  dos dois lados; AZUL = o raio atravessa o prédio. Sai em `fotos/raio/antes_<prédio>_<lado>.png` + `fotos/raio/antes.txt`, que é o sinal de fim.
- Compilação do t25_prova.cs NÃO CONFIRMADA: entre 16:00 e 16:20 o editor não respondeu ao run_script (timeout).
  A parte de raio é o mesmo código do `t25_raio.cs`, que já rodou no Play às 15:40 (Q9_013/Q9_014).

## O que já medi (fora do Unity e numa leitura no Play de outro agente)
- Lista dos prédios do Centro com caixa, LOD e triângulos: `dump.txt`. Shaders e culling: `mats.txt`. Texturas: `tex.txt`.
- Só 3 `.glb` do Centro têm material de um lado só (`_Cull=2`): 93_mega_moduler_apartment_building, 70_commercial_building e
  55_textured_3_story_plaster_building. Todos os outros usam `_Cull=0`, nos dois lados.
- 93_mega_moduler (Bairro_Centro/PrediosNovos, caixa 398–432 × 355–377, ao lado do cruzamento da avenida com o bulevar): as janelas
  são vãos abertos e o raio atravessa o prédio inteiro (azul): 1.312–1.368 raios por fachada. Há também 25–150 raios vermelhos por
  fachada (face de costas que some). Imagem: `fotos/raio/antes_93_todas.png` (`glb_fachada.py`).
- 55_plaster: sem furo nem face sumindo. 70_commercial: sem face sumindo (os furos são as reentrâncias do volume).
- Predio_Q9_013 (loja com interior, na avenida x≈387, z 277–295): 0 vermelho e 0 laranja nas 4 fachadas.
  Predio_Q9_014: só laranja nas bordas de lajes e platibanda (faces finas, sem defeito visível).
- Normais invertidas nos .glb (`glb_normais.py`): todos com 0% de área invertida, exceto 203_genipabu (0,6%, Componente_14_* com
  material dos 2 lados, não aparece) e B58 (malha "wire", dos 2 lados).
- Suspeita sobre o "do fundo": torre bege/cinza com faixas de vidro planas no lugar das janelas (Torre_T11/T12/T6...). É o mesmo
  defeito da tarefa t22 (`agentes_12-11/t22_predio/fachada_torres.py`). Confirmar nos prints da prova antes de mexer, para não duplicar o trabalho do t22.

## Ferramentas (pasta t25_predios)
`cena_parse.py`/`cena_arvore.py` (árvore da cena lida do disco), `glb_normais.py`, `glb_vazado.py`, `glb_fachada.py` (raio nos .glb),
`tools/ue/rs/t25_raio_mod.cs` (raio na cena), `t25_dump.cs`, `t25_mats.cs`, `t25_tex.cs` (só leitura), `t25_prova.cs`.

## Arquivos/objetos alterados
Nenhum em Assets nem na cena.

## Fase B (22:00) — veredito: PROVA INVÁLIDA + diagnóstico com as medidas + correção preparada (rodada 2)
**Fotos inválidas.** As 20 `fotos/prova_antes_*.png` (21:53) são o mesmo quadro: uma parede laranja de perto, à noite (18h10–18h30),
com o diálogo "Marreco: Cheguei primeiro! O mandado é meu!". A câmera ficou presa no diálogo enquanto o jogador era teleportado (o minimapa muda).
Nenhuma mostra a avenida.

**"Foto de raio" (`fotos/raio/antes.txt`) só em parte válida.**
- Válida no 93_mega (364 mil triângulos lidos).
- Inválida nos Reais e nas Torres: o script pegava só o 1º objeto com o nome e pulava malha sem leitura (`Predio_Q10_103 tri=406`, sendo que a
  Fachada sozinha tem 10.632; `Torre_T* caixa` de 2 m a 54–100 m de altura = outro objeto com o mesmo nome).

**Diagnóstico (o que as medidas sustentam):**
1. **Predio_93_mega_moduler_apartment_building** (Bairro_Centro/PrediosNovos, x 398–432, z 355–377, na esquina da avenida central com o bulevar).
   As janelas são VÃOS ABERTOS, sem vidro e sem sala atrás, e o material tem um lado só (`_Cull=2`, `mats.txt`).
   - Por fachada, 1.308–1.368 raios atravessam o prédio inteiro e 79–150 batem em face de costas que some (`antes_93_todas.png`: azul/vermelho em TODAS as janelas).
   - De fora, pela janela se vê o céu ou a rua do outro lado e o avesso das paredes. É o "mostrando por dentro" / "bugado".
   - Fica junto da avenida do print, e é o único prédio do Centro com esse defeito medido. Os outros dois .glb com `_Cull=2` (55_plaster, 70_commercial) não têm vão vazado.
2. **Torre do fundo com faixas lisas** (torres `bege_bandas`/`vidro_cinza` T1, T2, T4, T6, T7, T10, T11): o print mostra uma torre clara com faixas
   pretas planas ao fundo. É o defeito do **t22**: modelo novo `Torres_Fachada_APROVAR_2026-11-12.blend`, que AGUARDA APROVAÇÃO do Eduardo.
   Não dupliquei.
3. As vitrines transparentes do Centro são só 5 (Q4_015, Q4_018, Q7_024, Q9_013, Q21_045, todas `Vidro_vitrine_transp`) e já são do **t12**,
   incluindo o conserto do Q4_018 na rodada 2 do t12. Os demais térreos usam `Vidro_vitrine` opaco.
   - Lido da cena no disco com `vit.py`. Procurei em `ReeloCity.unity` (Vitrines_vidro*, Terreo_lojas*, materiais por guid) e nos .mat de `Cenario/ReeloCity/Materiais`.
- Ressalva honesta: sem foto válida, não confirmei que o "da frente" do print é o 93_mega. A prova2 identifica, em cada ponto da avenida,
  quais prédios estão na tela (lado E/D, % da tela, distância). A ORDEM manda rodar a prova2 antes de aplicar.

**Correção preparada (rodada 2, sem tocar no Unity):** `tools/ue/rs/t25_fundo93.cs`, ARG simular/aplicar/desfazer, compila com 0 erros.
- Fechar buraco de modelo já aprovado, sem mexer em nenhum vértice do prédio: UM filho `Fundo_janelas_t25`, uma caixa escura de 12 triângulos
  DENTRO do prédio, a 0,55 m atrás da face da parede (medida por raio na malha, em cada lado) e do chão até 0,30 m abaixo da cornija.
- O telhado mansarda fica de fora, para não furá-lo. Pelas janelas aparece o fundo escuro de um cômodo.
- O "simular" mede os raios que atravessam antes e depois, e confere "caixa na frente de parede = 0". O `rodada2/aplicar.sh` só grava se passar.
  Ele copia a cena para `antes/`, salva com `EditorSceneManager.SaveScene` e confere 0 blocos `!u!115`.
- Prova: `tools/ue/rs/t25_prova2.cs` (0 erros): fecha o diálogo a cada quadro e aborta se ele não fechar, esconde o cartão, identifica os prédios
  na tela, faz o raio com todos os objetos do nome, termina em chão seco (372; 300). Comandos: `rodada2/ORDEM.txt`, `rodada2/prova.sh`, `rodada2/aplicar.sh`.

### Rodada 2 — correção v2 (13/11 00:30), depois da recusa das 23:53
- A v1 (uma caixa única recuada 0,55 m) foi recusada pela própria simulação, com razão. A parede não é plana, e a caixa aparecia
  na frente de sacadas e reentrâncias ("na frente de parede" 176 / 1076 / 1586 / 1586). Cópia da v1 em `rodada2/t25_fundo93_caixa_recusada.cs`.
- O critério da v1 também estava errado. Ele contava como "parede" o raio que antes atravessava o prédio pelo vão e batia na parede de dentro
  do outro lado, a ~22 m. A v2 só conta parede ou requadro até 1 m atrás da placa.
- `tools/ue/rs/t25_fundo93.cs` v2 (0 erros no Roslyn; mantive a abertura em aditivo e o SaveScene do coordenador): UMA PLACA ESCURA ATRÁS DE CADA VÃO.
  - Grade de raios de 0,25 m em cada fachada. Vão = o raio não bate em nada ou bate primeiro numa face de costas.
  - Buracos ligados que encostam no contorno ou têm mais de 16 m² são ignorados.
  - A placa fica 15 cm atrás da parede mais funda do anel em volta do vão.
  - Cada buraco vira retângulos, com 0,125 m de sobra escondida atrás da parede.
- Simulado fora do Unity, direto no .glb, com o mesmo algoritmo: `rodada2/sim93.py` → `rodada2/sim93_final.txt`.
  - 104 retângulos = 208 triângulos; vãos fechados 18 + 18 + 30 + 38.
  - "Placa na frente de parede": 0 nas 8 conferências (4 lados × grade normal e grade deslocada 0,125 m).
  - Raios que passam: de 1.312 para 1.138 (lados X) e de 1.368 para 947 (lados Z). O que sobra é o céu em volta do contorno do prédio
    (telhado, laterais, chaminés). Dentro dos vãos não sobra nenhum.
  - Imagens: `rodada2/sim93_eixo*_sin*.png` (verde = vão fechado, azul = fora do prédio, cinza = parede).
- `rodada2/aplicar.sh` novo: só grava se o simular do Unity der placa na frente de parede 0 em 8/8 linhas, "ainda abertas 0" em 4/4 e "OK".

## Fase C (00:00) — veredito: o 93_mega NÃO é o prédio do print; o print é coberto pelo t12 (feito) + t07 (feito) + t22 (aguarda aprovação)
Fotos válidas: `fotos/prova2_antes_*.png` (diálogo fechado), com a lista de prédios na tela em `fotos/prova2_antes.txt`.
- No print, o minimapa mostra o "N" atrás e à esquerda: o jogador vai no sentido +Z da avenida central, pela pista da esquerda, saindo do
  cruzamento de z≈270 (Rua da Vareta).
- Nesse sentido, à direita, aparecem em ordem:
  1. **Predio_Q9_013** (z 277–295): venezianas escuras e térreo com a vitrine da loja de roupas (`prova2_antes_av_sul_z275.png`).
     É o "mais da frente mostrando por dentro": a vitrine transparente deixava ver a sala. Isso foi corrigido pelo **t12**: vidro opaco fora,
     PASSOU na Fase C.
  2. **Predio_Q9_014** (Reais, caixilho branco + ar-condicionado), igual ao prédio "de tijolo" do print.
  3. Ao fundo, o **T31_B116** (faixas de laje brancas, ~100 m, no LOD1 que virava "garrancho" = **t07**, aplicado) e as torres de faixa lisa
     (= **t22**, modelo aguardando aprovação do Eduardo).
- O 93_mega, nessa vista, ocupa 1–3% da tela a 86–120 m (`prova2_antes.txt`, av_sul_z240/z275). Ele só fica grande no bulevar e na avenida
  sentido −Z (av_norte_z400: 14%), que não é o enquadramento do print.
  - O defeito dele (vãos vazados) é real e separado. A correção de placas está pronta e simulada (`rodada2/aplicar.sh`, 0 placa na frente de parede),
    mas NÃO entra na rodada 3 como correção do print. Fica para quando o Eduardo/coordenador quiser.
- Ressalva: em várias fotos de av_sul a câmera ficou colada nas paredes (x=386 é a calçada do lado leste).
- Rodada 3: `tools/ue/rs/t25_prova3.cs` (0 erros) repete o enquadramento do print (x 372–376, z 240–280, sentido +Z), agora com as correções do
  t12 e do t07, para fechar a comparação com o print. Ver `rodada3/ORDEM.txt`.

### Rodada 4 — placas v3 (13/11 02:40), depois da recusa no Unity às 01:42
- Causa da recusa: no anel em volta do buraco entrava célula de VÃO na diagonal (de outro buraco ou do contorno), que bate na parede do outro
  lado, a ~22 m. Assim, algumas placas do lado Z− foram parar do lado de fora do Z+: 150 "na frente" no lado 3 e 84/60 "abertas".
  - No .glb isso não aparecia; a malha do Unity é diferente (32/39 buracos contra 30/38). Não dá para ler a malha importada fora do editor,
    então a v3 é conservadora por construção.
  - Cópia da v2 em `rodada2/t25_fundo93_placas_v2_recusada.cs`.
- `tools/ue/rs/t25_fundo93.cs` v3 (0 erros):
  1. O anel só usa parede de frente.
  2. Placa mais de 1,5 m atrás da parede mais comum do lado é pulada.
  3. Cada retângulo é testado antes de entrar, numa grade de 6,25 cm alinhada com as grades da conferência. Ele é CORTADO (o vão fica como estava) se:
     - em algum ponto houver parede de frente até 1 m atrás da placa; ou
     - houver avesso antes da placa.
  4. Na conferência, placa vista de costas não conta, porque o material corta as costas (Cull Back), como no jogo.
  - Assim "na frente de parede" e "abertas" ficam 0 por construção. O que não der para fechar com segurança fica aberto e sai contado em
    "retângulos cortados".
- Simulação no .glb com a v3 (`rodada2/sim93_v3b.txt`): nada cortado, 104 retângulos, 0 na frente de parede nas 8 conferências (igual à v2).
- `rodada4/aplicar.sh` (mesmos critérios: 8/8 com 0 na frente, 4/4 com 0 abertas, OK) e `rodada4/ORDEM.txt`.

## Fase D (01:45) — veredito: PROVA INVÁLIDA (fotografou a tela de carregamento) — rodada4 pronta
- `fotos/prova3_depois.txt`: câmera parada em (−2; 9; 73) nas 6 fotos e nenhum prédio na tela. `prova3_depois_print_z258.png` mostra
  "CARREGANDO REELO CITY 87% — Chamando os moradores". A prova rodou antes de a cidade terminar de carregar.
- O diagnóstico da Fase C continua: o print é Q9_013 (vitrine, t12, PASSOU), Q9_014 e, ao fundo, T31_B116 (LOD1, t07, PASSOU) e as torres (t22, aguardando aprovação).
- Rodada 4:
  - `tools/ue/rs/t25_prova4.cs` (0 erros) espera a câmera do jogo seguir o jogador por 3 s (até 240 s) antes de fotografar; se não seguir, aborta.
  - As placas do 93_mega (defeito à parte) continuam em `rodada4/aplicar.sh`, ainda não aplicadas.
APLICADO rodada4 v3 08:36 — Fundo_janelas_t25 (placas atrás dos vãos) no Predio_93_mega (t25_fundo93.cs)

## Fase E (08:37) — veredito
**Print do Eduardo (rodada4): PROVADO NO PLAY.** `faseE/t25_predios_rodada4.txt`: 6/6 fotos com a câmera seguindo o jogador e a cidade
carregada (a Fase D tinha fotografado a tela de carregamento). Enquadramento do print (avenida central sentido +Z, z 240–280):
- Q9_013 / Q4_015 à direita: térreo com vitrine OPACA, sem sala aparecendo (zoom de `prova4_depois_print_z280.png`);
- ao fundo, as torres claras de faixa lisa = t22 (modelo aguardando aprovação do Eduardo), não é deste tópico.
- Fotos: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/prova4_depois_print_z240/z250/z258/z262_dir/z266/z280.png`.

**Placas do 93_mega (rodada2 "depois", aplicadas 08:35): PROVADO NO PLAY em 3 das 4 fachadas; sobra 1 resto pequeno.**
- Foto de raio no Play (`fotos/raio/depois2.txt`, 364.592 tri = 364.390 + 202 das placas):
  - avesso que some (vaza): 114 / 150 / 103 / 79 → **0 / 0 / 90 / 0** (−X / +X / −Z / +Z);
  - atravessa (furo): 1.312 / 1.312 / 1.308 / 1.308 → 1.138 / 1.138 / 941 / 941 (o que sobra é céu em volta do contorno/telhado, igual ao simulado).
- Fotos de jogo: `prova2_antes_bul_oeste_x440.png` × `prova2_depois_bul_oeste_x440.png` (fachada +Z): antes as janelas mostram céu/avesso,
  depois ficam escuras (fundo de cômodo).
- Resto: as 90 sobras são as **6 águas-furtadas da mansarda do lado Z−**, que a v3 pulou ("pulados por placa funda 6"). Imagem:
  `fotos/raio/depois2_Predio_93_mega_moduler_apartment_building_deMenosZ.png` (6 janelas vermelhas na faixa de cima).
  Ficam acima da cornija (o critério da rodada2 passou), mas ainda deixam ver através.
- **rodada5 (opcional):** `rodada5/t25_fundo93_v4.cs` aceita o vão fundo quando o anel é coerente (≤ 1 m de variação e ≤ 6 m da moda);
  as travas da v3 continuam iguais. Também `rodada5/aplicar.sh`, `rodada5/prova.sh` e `rodada5/ORDEM.txt`.
  O aplicar não grava nada se o simular não aceitar o vão fundo ou se der qualquer placa na frente de parede.

## Fase F (12:27) — veredito: **PROVADO NO PLAY (pelas fotos): o LP_93 não deixa ver através** (avaliação 13/11)
- A v4 (placas do 93_mega) NÃO foi aplicada: o `Predio_93_mega_moduler_apartment_building` não existe mais. A outra sessão (o12g, low poly
  aprovado pelo Eduardo) trocou-o por `ReeloCityBairros/Bairro_Centro/PrediosNovos/LP_93_mega_moduler_apartment_building` (tipo J, 2.554 tri,
  BoxCollider 33×14×20; `tools/agentes_2026-11-12/o12g/troca_todas.txt:82`, foto `o12g/fotos/LADO_A_LADO_tipoJ_93_mega_moduler_apartment_building.png`).
  As placas `Fundo_janelas_t25` saíram junto com o prédio antigo (substituído = apagado). A rodada5 (`rodada5/t25_fundo93_v4.cs`) fica obsoleta.
- O LP_93 é fechado por construção: cada janela é um requadro rebaixado com vidro/porta NO FUNDO (`o12g/gerador_predios.py:198-200`), não um vão.
- Fotos `prova2_depois5_*` (12:31–12:33), olhadas:
  - `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/prova2_depois5_bul_oeste_x440.png` — o prédio rosado/laranja de 4 andares com
    sacadas à esquerda é o LP_93 (no mesmo ponto a Fase E via a mansarda do 93_mega a 40 m, 14% da tela). Em zoom, todas as janelas são vidro escuro/
    cortina, nenhuma mostra céu, avesso ou o outro lado. Compare com `prova2_depois_bul_oeste_x440.png` (Fase E, 93_mega com placas).
  - `prova2_depois5_av_norte_z400.png`, `_av_sul_z355.png`, `_bul_leste_x430.png`: nenhuma fachada vazada.
- Limites: o raio da prova2 ainda lista os nomes antigos (20 "nao achei", inclusive o 93_mega), então o LP_93 NÃO foi medido por raio — só visto.
  Nesta prova a câmera ficou no jogador + 1 m (`cam (386, 1, 240)`), não na 3ª pessoa; as fotos servem para ver as fachadas, não o enquadramento do print.
- O print do Eduardo já estava PROVADO na Fase E (Q9_013 vitrine opaca = t12; T31_B116 = t07; torres = t22).
- rodada6: nenhuma.
