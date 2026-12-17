# t21 — objeto estranho em cima do asfalto (12/11/2026)

**Pedido do Eduardo:** "Tem um objeto estranho em cima do asfalto, precisa limpar isso e deixar só o asfalto."
Imagem: `tools/agentes_12-11/imagens/t21_objeto_asfalto.png`. Mostra um cruzamento com faixa de pedestres, um plano
liso cinza-azulado por cima da rua e um triângulo da mesma cor recortando a calçada.

## Como procurei
1. Li `ReeloCity.unity` direto do disco (`py/cena_mats.py`, `py/sobras_disco.py`) para listar os materiais de rua e as
   malhas `.asset` da MalhaViaria.
2. Varredura na cena aberta no editor, só leitura (`tools/ue/rs/t21_sobras.cs`, resultado em `sobras_v1.txt`):
   - montei uma grade de 0,5 m com a altura do asfalto da MalhaViaria (submalhas `Rua_Asfalto*`, 182.677 m²);
   - rasterizei os triângulos virados para cima dos 81.991 renderers da cena;
   - marquei tudo o que fica de −2 cm a +80 cm acima do asfalto.
3. O que fica legitimamente por cima foi descartado: faixas pintadas (+5 a +7 mm), LODs da Laje Nova R1, carros parados,
   ruas antigas desligadas (`Rua_Lateral_Oeste`, `Rua_Vila_Norte` e outras, todas com ativo=False) e o `Asfalto_base`
   do Centro, que fica 2 cm **abaixo** da rua.
4. Sobraram os **planos de chão dos modelos de prédio baixados (Sketchfab)**: placas lisas que o modelo traz embaixo do
   prédio e que avançam por cima da rua, 3 a 50 cm acima do asfalto:

| Local (x, z) | Objeto (LOD0 + LOD1) | Material | Área sobre o asfalto | Altura sobre o asfalto |
|---|---|---|---|---|
| (−209,6; 233,3) | Predio_residencial_a_beira-mar/…/Object_16_Material7_0 | Material7_compr | 146,5 m² | +0,16 m |
| (217,2; 434,4) | Predio_99_tower…/RootNode/Plane002/Plane002_Material #2_0 | Material_2_compr | 71,8 m² | +0,13 m |
| (214,7; 429,1) | Predio_99_tower…/RootNode/Line196/Line196_23 - Default_0 | 23___Default_compr | 18,5 m² | +0,055 m |
| (232,8; 326,9) | Predio_72_high_rise_office…/Office Building_Material.004_0 | Material_004_compr | 34,3 m² | +0,05 m |
| (501,3; 302,7) | Predio_B154_predio_2/…/pCube21_calçada_0 (laje de 0,49 m) | calada_compr | 26,3 m² | +0,49 m |

Ficaram de fora deste item, porque são **partes do próprio prédio** (paredes/volumes de 3 a 27 m que encostam na rua)
e não planos soltos: Predio_52 Object_10, Predio_B58 Object_178 e Box*, Predio_sanzio "piso garagem" (2,8 m²). Tópico de prédios.
Também anotado: `Bairro_Parque/Piso_quarteiroes` (Rua_Calcada) fica +0,10 m acima de 1.176 m² de asfalto da MalhaViaria
no Parque. Ali a rua visível é a do próprio Parque (`Rua_anel_asfalto`), então isso não aparece como objeto estranho.

## Método de aplicação (regra das 15:55: aplicar agora, provar no Play do coordenador)
- `tools/agentes_12-11/t21_asfalto/alvos.txt` lista os 10 objetos (5 planos × LOD0/LOD1).
- `tools/ue/rs/t21_apagar_aplicar.cs`: para cada alvo, confere se existe 1 só, se não é prefab e se não tem filhos.
  Mede a área e lança raios para baixo para ver se existe **outro chão a até 0,6 m embaixo**. Só apaga quando no máximo
  15% da área fica sem chão (assim não abre buraco). Depois limpa os LODGroups e salva a cena.
  O relatório da execução fica em `apagar_aplicar.txt`.
- Cópia da cena antes: `tools/agentes_12-11/t21_asfalto/antes/ReeloCity_antes_t21.unity`.
- Prova no Play: `tools/ue/rs/t21_prova.cs`. Confere 0 renderers restantes; em cada área faz uma grade de raios de 1 m para
  medir buracos e a superfície de cima; tira as fotos `fotos/depois_<local>.png`; grava o resultado em `prova.txt`.

## Status: BLOQUEADO — NÃO APLICADO (16:55)
O Unity ficou travado/ocupado quase a tarde inteira. Às 11:05–11:52 o editor travou com o t14 (foi reiniciado às 11:43).
Depois a trava passou por vários tópicos, e desde 15:48 está com o `o12c carros` (outra sessão, fora da fila). O dono.txt
diz "editor sem responder desde ~15:56", ou seja, mais de 1 h parado. Na fila justa o t21 é o 4º, atrás de t30, t05 e t10.
Usei a trava 1 vez (11:52–12:00) só para a varredura de leitura. **Nada foi gravado na cena.** Não entrei em Play, o save
não foi tocado (cópia md5 5e2f em `save/`) e nenhum .cs foi mudado em Assets.

**Sem foto no Play, ainda não sei qual dos 5 planos é exatamente o do print.** O mais provável é o de 146 m² do
residencial à beira-mar (coqueiros) ou o Plane002 do Predio_99. Os 5 são o mesmo tipo de sobra e todos ficam por cima
do asfalto. Por isso o script apaga os 5, mas só onde houver chão embaixo.

**Para aplicar (FASE A, ≤ 5 min, sem Play), na vez do t21:** com a trava pegada, rodar
`bash tools/agentes_12-11/t21_asfalto/aplicar.sh`. Ele confere play/compilando, copia a cena para `antes/`, roda
`t21_apagar_aplicar.cs`, solta a trava e mostra `apagar_aplicar.txt`. Nenhum .cs muda em Assets, então não há compilação.
Depois anotar "APLICADO <hora>" aqui.
**Prova (FASE B, Play do coordenador com a cidade carregada):** `bash tools/rs.sh t21_prova.cs 60`. Esperar ~25 s e ler
`tools/agentes_12-11/t21_asfalto/prova.txt`. Precisa dar 0 renderers restantes e 0 buracos. As fotos ficam em
`tools/agentes_12-11/t21_asfalto/fotos/depois_*.png`. A foto "antes" é o próprio print do Eduardo, porque não consegui Play antes.

## 21:25 — 1ª aplicação (coordenador rodou aplicar.sh)
"APAGADOS 5, LODGroups ajustados 4, salvo True". Saíram só os 5 LOD1. Para todos eles a medição deu 0 pontos sem chão
embaixo (0/88, 0/160, 0/32, 0/492, 0/16), então tem asfalto/calçada sob as placas e não abre buraco.
Os 5 LOD0 visíveis foram pulados com "É PREFAB" (estão dentro da instância do modelo FBX de cada prédio).
Detalhe em `apagar_aplicar.txt`.

## CENA2 (pronta, aguardando o coordenador)
`tools/ue/rs/t21_cena2.cs`: relê a cena e acha as 5 placas LOD0. Se o t24 já tiver apagado alguma, só registra.
Mantém a mesma checagem de chão (≤ 15% sem chão). Quando a placa é parte de prefab, desempacota SÓ a instância daquele
prédio: a raiz mais externa, que precisa estar dentro de um `Predio_*`. Depois apaga, ajusta os LODGroups e salva a cena.
A saída vai para `cena2.txt`. O comando está em `LOTE_status.txt` (linha "t21 CENA2").

## Fase B (22:00) — veredito: **PROVA INVÁLIDA (só as fotos; os números passaram)** (avaliação 12/11, 23:xx)
- Números PASSARAM (prova.txt 22:05): renderers das placas apagadas 0; nas 4 áreas 0 buracos e a superfície de cima é Asfalto/Calçadas/
  Canteiros. Aplicação: LOD1 (21:25) + LOD0 de beira-mar, prédio 72 e B154 pelo t21_cena2 (21:40); as 2 do prédio 99 saíram pelo t24.
- FOTOS: TODAS as fotos da fase B deste tópico mostram o rosto do Digo ("Esse é o Marreco..."), não o alvo: o Dialogo.LateUpdate (Scripts/Demo/Dialogo.cs:326-367) toma a Camera.main enquanto a fala está aberta, por cima do ConferirOlhar/CameraCinema. Além disso o jogador do "predio72" foi posto no TELHADO (y 33,23): o raio de 300 m para baixo bate no prédio
  (`ue/rs/t21_prova.cs`, R()).
- Falta de medida: o raio de física não vê placa só com malha (sem colisor); a prova2 lista também os renderers chatos que ainda cobrem cada área.
- Ainda não se sabe qual dos 5 é o do print (provavelmente o de beira-mar, coqueiros ao fundo) — por isso a foto r2_beiramar é a chave.
- Rodada 2: `tools/ue/rs/t21_prova2.cs`. A prova2 aborta se a fala continuar aberta, ainda desliga o Dialogo (e esconde o cartão) só durante as fotos, anota em cada foto onde a câmera estava e o ângulo do alvo ("FORA DO QUADRO" = foto não vale) e devolve o jogador em chão seco. Sem correção. `rodada2/ORDEM.txt`, `rodada2/prova.sh`.

## Fase C (00:00) — veredito: **PASSOU** (avaliação 13/11)
- Números (prova2.txt 00:24): placas apagadas restantes 0; nas 4 áreas 0 buracos; superfície de cima = Asfalto/Calçadas/Canteiros.
- Foto válida do lugar do print: `fotos/r2_predio99.png` (faixa de pedestres, coqueiros, calçada de areia, prédio alto — o mesmo cruzamento
  da imagem do Eduardo) mostra só o asfalto, sem o plano azul-acinzentado nem o triângulo na calçada.
- As "placas sem colisor" listadas são falsos positivos da caixa (malhas da MalhaViaria inteira: Ilhas_rotatorias, Sinalizacao, Quadras_novas_lotes)
  e o `Object_18_Material9_0` do prédio de beira-mar (y 0,18): ele não tem triângulo sobre o asfalto — a varredura por triângulo de 12/11
  (`sobras_v1.txt`) não o acusou; a foto r2_beiramar mostra o pátio do próprio prédio. Sem rodada 3.

## Fase D (01:45) — veredito: **PASSOU (veredito da fase C mantido)** (avaliação 13/11)
- Sem mudança desde a fase C (0 placas, 0 buracos, foto `fotos/r2_predio99.png`).
