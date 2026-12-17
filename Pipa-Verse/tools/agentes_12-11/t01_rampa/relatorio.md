# t01 — Rampa com a lateral aberta (12/11/2026)

**O pedido do Eduardo:** "A rampa ta bugada, tem uma abertura na malha nessa lateral ai, corrija isso." (imagem `tools/agentes_12-11/imagens/t01_rampa.png`)

## Causa (medida, só leitura)
- O modelo é `Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx`, o mesmo nas 3 pistas
  (`PF_pista_skate_vila`, `PF_pista_skate_laje`, `PF_pista_skate_centro` na ReeloCity).
- Na malha `SM_Concreto_PISTA_SkateReelo` (submalha 0, MAT_Pista_ConcretoLiso) há **172 arestas abertas**, que formam 4 laços
  fechados: as **duas laterais dos dois quarter pipes faltam inteiras** (QP_Leste em z=±4: 43 vértices, perímetro de 8,27 m;
  QP_Oeste em z=±5: 43 vértices, perímetro de 7,45 m). O mesmo acontece no LOD1 (87 arestas) e no LOD2 (56 arestas).
  Ou seja, não é normal invertida nem backface culling: a face lateral não existe. (scripts `ue/rs/t01_diag2.cs` e `t01_diag3.cs`;
  saídas em `diag_fbx.txt` e `diag_bordas.txt`)
- Origem: no gerador `tools/lojas_rodas/gerar_pista.py`, a lateral do quarter é um n-gono côncavo (arco de 40 segmentos mais chanfro),
  e o pé do chanfro desce cerca de 1 cm abaixo da base, de modo que o polígono se cruza. O exportador mandava esse n-gono sem
  triangular, e ele sumiu na importação do FBX no Unity. As outras peças (funbox, bank, escada, ledge) estão fechadas.

## Correção (preparada; o coordenador aplica no lote)
- `ue/rs/t01_cena.cs` (fonte: `agentes_12-11/t01_rampa/t01_fechar_lateral.cs`, modo `aplicar`):
  - cria `Models/SM_Concreto_PISTA_SkateReelo_lateral.asset`, `..._LOD1_lateral.asset` e `..._LOD2_lateral.asset`: são cópias das malhas
    com as 4 laterais fechadas. A triangulação é feita por orelhas sobre o próprio laço, então os vértices ficam exatamente na borda
    e não fica fresta. A normal aponta para fora, o UV é planar na mesma densidade do concreto liso (0,32/m) e o material é o
    mesmo do Blender (ConcretoLiso);
  - troca o MeshFilter e o MeshCollider das 3 pistas para essas malhas, salva a cena e não toca no FBX.
- Teste seco (sem gravar), feito no editor:
  - LOD0: +156 triângulos (8,46 m²); LOD1: +79; LOD2: +48;
  - LOD1 e LOD2 ficam com 0 laços abertos;
  - no LOD0 sobra só a lasca do pé do chanfro do QP_Oeste, entre y −9 mm e +10 mm, no nível do piso da laje e escondida por ele.
- Fonte para o futuro: `tools/lojas_rodas/exportar_rodas_unity.py` agora triangula (EAR_CLIP) as faces com mais de 4 lados antes
  de exportar, para que uma nova exportação não perca a lateral de novo. A cópia de antes está em `antes/exportar_rodas_unity.py`.
- O "antes" de objetos da cena é o próprio FBX, que fica intocado: para desfazer, basta voltar o MeshFilter/MeshCollider para as
  malhas do FBX.

## Prova (Play único do coordenador)
`bash rs.sh t01_prova.cs 60`, rodado dentro do Play com a cidade carregada. Ele percorre 4 quarter pipes (vila L+, vila O−,
laje L+, centro O+). Em cada um:
- foto ANTES, com a malha original do FBX trocada só na memória;
- foto DEPOIS, com a malha corrigida;
- um raio da câmera até o centro da lateral (antes ele atravessa; depois bate na lateral).

O resultado sai em `prova.txt` e as fotos em `t01_rampa/fotos/`. Atenção: as pistas têm o flag *Batching Static*. Se o editor fizer
static batching no Play, a troca feita na memória não aparece na foto ANTES (o prova.txt mostra `staticBatch=True`). Nesse caso o
antes fica provado pela medição das arestas abertas e pela imagem do Eduardo.

## Status
NÃO APLICADO por mim: não peguei a trava. Entrei na fila e o coordenador assumiu o lote. O comando está em `LOTE_status.txt`.
Falta: o coordenador rodar `t01_cena.cs` (ainda sem Play) e depois `t01_prova.cs` no Play único.

## Fase B (22:00) — veredito: **PROVA INVÁLIDA** (avaliação 12/11, 23:xx)
- Aplicação OK: as 4 pistas medidas já usam `SM_Concreto_PISTA_SkateReelo_lateral` (prova.txt, linhas DEPOIS).
- Raios: lados OESTE PASSARAM (vila O−, centro O+: ANTES "nada até 8,55 m (atravessa)", DEPOIS bate em 8,05 m = exatamente a lateral).
- Lados LESTE NÃO MEDIRAM: ANTES e DEPOIS bateram a 7,68 m (lateral a 7,57 m). O alvo (x 14,0; y 0,6) fica NO AR, acima da curva do
  QP_Leste (perfil x 12,61…15,68), então o raio passa pelo plano da lateral sem tocá-la e bate na curva atrás (`ue/rs/t01_prova.cs`, Por()).
- FOTOS: TODAS as fotos da fase B deste tópico mostram o rosto do Digo ("Esse é o Marreco..."), não o alvo: o Dialogo.LateUpdate (Scripts/Demo/Dialogo.cs:326-367) toma a Camera.main enquanto a fala está aberta, por cima do ConferirOlhar/CameraCinema.
- Conclusão: o conserto está certo pela causa medida (172 arestas abertas → laços fechados) e pelos 2 lados Oeste, mas os 2 Leste e TODAS
  as fotos ficaram sem prova.
- Rodada 2: `tools/ue/rs/t01_prova2.cs` — alvo dentro do perfil (x 14,9 / −15,3; y 0,3), 6 quarters (os 4 + laje L− e vila O+), conta as
  arestas abertas da malha que está na cena (antes FBX / depois _lateral). A prova2 aborta se a fala continuar aberta, ainda desliga o Dialogo (e esconde o cartão) só durante as fotos, anota em cada foto onde a câmera estava e o ângulo do alvo ("FORA DO QUADRO" = foto não vale) e devolve o jogador em chão seco. Ordem em `rodada2/ORDEM.txt`, `rodada2/prova.sh`.

## Fase C (00:00) — veredito: **PROVA INVÁLIDA (só as fotos; números PASSARAM)** (avaliação 13/11)
- Números PASSARAM (t01_rampa/prova2.txt 00:20): nos 6 quarters (vila L+/O−/O+, laje L+/L−, centro O+) ANTES o raio "ATRAVESSA = lateral
  aberta" e DEPOIS "BATEU NA LATERAL" com erro 0 (7,53 m Leste / 7,85 m Oeste); arestas abertas na malha da cena 172 (FBX) → 12 (_lateral:
  a lasca do pé do chanfro, ±1 cm no nível do piso, já prevista no teste seco).
- FOTOS NÃO VALEM: a própria prova2 acusou "câmera na foto anterior: 3,6–826 m do lugar pedido" — com o CameraCinema desligado, o rig da
  câmera do jogo continuou mandando na Camera.main; as fotos r2_* mostram a câmera atrás do jogador, sem a lateral. E O cartão "Clique para jogar" (HudUI.start, aparece quando o editor perde o foco) cobre o centro de TODAS as fotos da fase C; a prova3 deixa o cartão transparente (CanvasGroup) só durante as fotos.
- Rodada 3 (só foto): `tools/ue/rs/t01_prova3.cs` — câmera pelo próprio jogo (Jogo.ConferirOlhar, a que funcionou no t05/t20/t21), alvo dentro
  do perfil da lateral, ANTES/DEPOIS no mesmo enquadramento, cartão transparente. Sem correção. `rodada3/prova.sh`, `rodada3/ORDEM.txt`.

## Fase D (01:45) — veredito: **PASSOU** (avaliação 13/11)
- Números (fase C, prova2.txt): nos 6 quarters o raio ATRAVESSA a lateral antes e BATE nela depois, erro 0; arestas abertas 172 → 12
  (a lasca do pé do chanfro, ±1 cm no nível do piso).
- Fotos válidas (prova3.txt 01:53, alvo a 3° do centro, câmera do próprio jogo, sem o cartão): `fotos/r3_antes_vila_O_m.png` × `r3_depois_vila_O_m.png`
  e `r3_antes_laje_L_p.png` × `r3_depois_laje_L_p.png` — ANTES se vê a curva do quarter por dentro (lateral aberta); DEPOIS a lateral é uma
  parede de concreto fechada, no mesmo enquadramento. Idem vila L+ e centro O+.
