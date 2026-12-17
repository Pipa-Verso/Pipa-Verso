# t10 — Campo da Praça do Vento: grama e terra (12/11/2026)

## Pedido
Fala do Eduardo: "Esse campo a grama tá estranha, não parece grama, e a terra não parece terra."
Imagem: `tools/agentes_12-11/imagens/t10_campo_grama.png`. É o campão da Praça do Vento, onde as crianças empinam. A grama é um
verde liso, com cara de feltro, e a "terra" em volta é um laranja liso.

## Onde procurei e causa
- Na cena `Assets/PipaVerse/Cenas/ReeloCity.unity`, lida do disco com `py/cena_praca.py` e `py/usos.py`, no objeto
  `ReeloCityBairros/Bairro_Praca`:
  - `Campao_grama_terra` usa o material `Campao_grama_terra.mat`. Ele está no URP Lit com Grass005 repetida a cada 2,5 m e um macro de 60 m.
    De média e longa distância isso vira uma cor só, como um carpete. A T09 de 21/10 já tinha mexido nele, mas continuava sem manchas
    naturais, sem partes secas e sem chão gasto.
  - A "terra" laranja é o `Praca_piso`, no slot do material `Piso_intertravado.mat`. A textura é procedural
    (`u_piso_intertravado.png`): blocos rosa e laranja chapados, que de longe parecem um laranja liso.
    O mesmo material é usado também por `Preenchimento_frestas` e `Praca_redonda_piso_canteiro`.
- Ficaram fora: os canteiros da praça (`Grama_canteiro`) e o `Passeio_do_campao` (concreto).

## O que foi feito (só assets, nenhuma cena mudou)
- Shader novo `Assets/PipaVerse/Shaders/ChaoNatural.shader`, com a lógica em `ChaoNatural.hlsl` e os parâmetros em `ChaoNaturalParams.hlsl`:
  - O chão é projetado de cima, em metros do mundo. Usa fotos PBR do ambientCG (CC0, que já estavam em `Texturas gratuitas`):
    Grass005 e Grass001 na grama, Ground003 (terra com capim) na transição e Ground067 (terra com pedrinhas) na terra batida.
    Cada uma tem cor e normal.
  - Para quebrar a repetição, cada foto é lida em 2 escalas, com giro, e as duas são misturadas por um ruído. Esse ruído é isotrópico,
    gerado por FFT, sem grade e repetível sem emenda. Ele é lido em 230 m (cobre o campo inteiro sem repetir) e em 41 m girado.
  - Na grama, o ruído faz manchas de grama mais escura (Grass001), partes secas amareladas, variação de claro e escuro de ±12% e cerca
    de 6% de chão gasto, com terra e capim aparecendo. A borda do gasto segue a própria foto.
  - Na terra batida, o ruído faz variação entre terra compactada e terra empoeirada, e cerca de 6% de capim invadindo.
  - A chuva continua funcionando. Os nomes `_BaseColor` e `_Smoothness` foram mantidos, então o ChuvaChao molha a terra pelo nome
    "Piso_intertravado". Também fica `_BaseMap` para a cidade distante (WebSetores).
- `Campao_grama_terra.mat` passou para o ChaoNatural no modo grama, com tinta 1,42. Esse é o mesmo brilho médio de antes, que vinha do macro ×2 do Lit.
- `Piso_intertravado.mat` passou para o ChaoNatural no modo terra (`_CHAO_TERRA`).
- Grama 3D (`GramaLamina.shader`, edição mínima feita com `patch_lamina.py`): a lâmina passa a tirar a cor do chão do mesmo
  `ChaoNatural.hlsl`, então não há emenda de cor. Onde o chão está gasto, ela baixa 85%. A tinta da lâmina foi dividida por 1,42,
  na mesma razão de antes contra o chão. Os tufos 3D já existiam (T09) e continuam até 7,5 m.
- Texturas novas em `Assets/PipaVerse/Cenario/ReeloCity/Texturas/ChaoNatural/`. Todas têm no máximo 2048, comprimidas, com streaming e aniso 8:
  - 2048: terra (cor e normal).
  - 1024: Grass001, transição (cor e normal) e ruído (BC7 linear).
  - O Grass005 foi reaproveitado.
- Calibração feita antes em `py/simular.py`, que simula o albedo em vistas de 200 m, 40 m e 6 m: `py/sim_v4.jpg`.

## Arquivos
- Novos: `Assets/PipaVerse/Shaders/ChaoNatural.shader`, `ChaoNatural.hlsl`, `ChaoNaturalParams.hlsl` e
  `Assets/PipaVerse/Cenario/ReeloCity/Texturas/ChaoNatural/ChaoN_*` (6 texturas).
- Alterados: `Campao_grama_terra.mat`, `Piso_intertravado.mat`, `GramaCurta/GramaLamina_Campao.mat` e `Shaders/GramaLamina.shader`.
- Backup de antes: `tools/agentes_12-11/t10_campo_grama/antes/`.
- Scripts:
  - `tools/ue/rs/t10_aplicar.cs`: importação e materiais.
  - `tools/ue/rs/t10_prova.cs`: prova dentro do Play já aberto.
  - `fase_a.sh`.
- Fontes: `shader/` e `texturas/`.

## Prova (FASE B, `tools/ue/rs/t10_prova.cs`)
O script roda com a cidade carregada e termina em cerca de 3 min. Em cada vista tira a foto ANTES, com o Lit antigo recriado só na memória
com as mesmas texturas e ajustes, e a foto DEPOIS, na mesma luz:
- vistas: perto, média (como o print), alto, alto longe, média às 16h30, terra perto e terra média;
- custo A/B: 120 quadros × 4.

Saída em `tools/agentes_12-11/t10_campo_grama/fotos/` (`antes_*.png`, `depois_*.png`, `prova_log.txt`).
Ressalva: na foto ANTES a grama 3D (até 7,5 m) já usa a cor nova, porque o shader antigo dela não existe mais em memória.

## Pendências e observações
- A cidade distante (HLOD, a partir de 110 m) usa um atlas gerado na build (WebSetores). Ela pega a nova `_BaseMap` só quando o
  coordenador regenerar os setores.
- `Campao_Macro.png` e `Campao_Brilho.png` (GramaCampao) só eram usados pelo material antigo. Ficam até a prova A/B terminar e
  depois devem ser apagados.
- Às 14:53 um processo meu que tinha ficado órfão pegou a trava fora da vez. Soltei às 14:55, sem ter aplicado nada.

## Status
BLOQUEADO (fila do Unity), 17:11. Tudo está preparado, mas o Unity não ficou livre: o o12c segura a trava desde 15:48 e o editor não
responde desde ~15:56. Na fila o t10 está em 3º, depois de t30 e t05.
- `fase_a.sh` está rodando em segundo plano e espera a vez do t10 na fila. Na vez dele, aplica em ≤ 5 min (texturas, shaders e
  materiais; nenhuma cena), confere `error CS` e escreve "APLICADO <hora>" abaixo. Log em `log_fase_a.txt`.
- Se esse processo tiver morrido, o coordenador pode rodar `bash tools/agentes_12-11/t10_campo_grama/fase_a.sh` (ele segue a fila).
- Ainda não há fotos ANTES/DEPOIS no Play nem medição de custo. Saem na FASE B com `bash rs.sh t10_prova.cs 60`, dentro do Play com a cidade.
- `t10_prova.cs` ainda não foi compilado: o editor não respondia.

APLICADO ~21:28. Quem aplicou foi o coordenador, no LOTE dele: o meu `fase_a.sh` foi encerrado antes de chegar a vez do t10.
Conferido no disco às 21:37:
- `Campao_grama_terra.mat` e `Piso_intertravado.mat` usam o shader ChaoNatural (guid 6460…), e o Piso_intertravado está no modo terra (`_CHAO_TERRA`).
- O GramaLamina inclui o ChaoNatural.hlsl.
- As texturas estão em `Texturas/ChaoNatural/`.
- Editor.log: 0 `error CS`.

Um ajuste para conferir na prova: a tinta da grama 3D (`GramaLamina_Campao.mat`, `_Tinta`) já era 1 antes, e não 2,3 como dizia o
registro da T09. Por isso o script não a dividiu. Agora as lâminas pegam a cor do chão já com a tinta 1,42, então podem sair 1,42×
mais claras que antes em relação ao chão. Se na foto `depois_1_perto_13h` as lâminas aparecerem claras demais, ponha `_Tinta` = 0,70.
Isso mantém a razão lâmina/chão de antes.

## Fase B (22:00) — veredito: PASSOU (com uma ressalva visual)
- Fotos válidas, na câmera do jogo e sem o diálogo: o t10 chamou `Dialogo.Cancelar()`. Só o cartão "Clique para jogar" ficou no centro.
  - `fotos/antes_2_media_13h.png`: campo verde liso, "carpete", como no print do Eduardo.
  - `fotos/depois_2_media_13h.png` e `depois_1_perto_13h.png`: grama com manchas, partes secas e chão gasto com terra aparecendo.
  - `antes_3_alto_13h.png` (verde chapado) × `depois_3_alto_13h.png` (variação natural).
  - `antes_7_terra_media_13h.png`: blocos de intertravado rosa e laranja. `depois_7_terra_media_13h.png`: terra batida com capim.
- Custo (`fotos/prova_log.txt`, 120 quadros): NOVO mediana 70,4 / 67,9 ms × ANTIGO 72,0 / 69,4 ms. Não custa mais.
- Ressalva (para o Eduardo julgar): a terra e o chão gasto saem bem alaranjados/saturados; na vista alta as manchas de terra parecem mais que
  os ~6% previstos. Se ele achar laranja demais, é só baixar o tom da terra no `ChaoNaturalParams.hlsl`. Não é defeito da prova.
- Para o coordenador apagar (substituído = apagado): `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/Campao_Macro.png`
  (+ .meta, guid 20a5b441…) e `.../GramaCampao/Campao_Brilho.png` (+ .meta, guid 66e5bef8…). Procurei referências em todos os .mat, .unity,
  .prefab e .asset. Só o `Materiais/Campao_grama_terra.mat` ainda cita os dois, em slots velhos do Lit que o shader ChaoNatural não usa
  (`_DetailAlbedoMap` linha 36 e `_MetallicGlossMap` linha 68). Ao apagar, limpe esses dois slots (m_Texture → {fileID: 0}) para não
  ficar referência pendurada. Os `Grass005_*` da mesma pasta são reaproveitados: NÃO apagar.
