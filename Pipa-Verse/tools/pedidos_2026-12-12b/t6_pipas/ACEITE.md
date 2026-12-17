# T6 — Pipas novas: ACEITE do CORRETOR (12/12/2026 — revisado: TODAS as 40)

**Fala do Eduardo:** "C:\Users\Usuário\Desktop\Pipa_Verso_40_Pipas_PNG Pipas para implementar."
(Pasta real: `Desktop\Pipa_Verso_40_Pipas_PNG\{Britt,Charuto,GT,Lapis}\<Formato>_NN.png`, 40 PNG RGBA. Folha: `referencias/pipas40.jpg`, linhas = Britt, Charuto, GT, Lápis.)

**Escopo — DECISÃO DO EDUARDO (12/12, via coordenador): entram TODAS as 40 pipas**, inclusive as 25 de personagem.
Britt_01…10, Charuto_01…10, GT_01…10, Lapis_01…10. (A decisão provisória anterior, só as 15 originais, foi SUBSTITUÍDA.)
Referência visual: a folha `referencias/pipas40.jpg` (40) e `antes/referencia_15_pipas.png` (as 15 originais, da revisão anterior).
O fazedor aplica em 3 vezes pela fila (`rodada4.sh`); o corretor confere quando ele avisar.

## 1. Padrão a seguir (o que já existe e foi aprovado)
Pesquisado em: memória `pipa-verse-pipas-modelos-ref.md`; `Scripts/PipasModelos.cs`, `Demo/EstadoDemo.cs` (Catalogo.Item), `Demo/Inventario.cs`,
`Demo/VitrinePrevia.cs`, `JogoEquipamento.cs`, `Pipa.cs`; `Resources/PipasModelos/` (catalogo.json, Lote2/); servidor `tools/online/servidor/modulo`.
- O precedente direto é o **lote 2 (07/12)**: pipa de desenho chapado = UMA vela curva com a textura do PNG (glTF em `Resources/PipasModelos/Lote2/`,
  material alpha BLEND, dupla face), `lote: 2`, origem no centro, `cauda: false` (o jogo põe a rabiola de fitas), fora dos NPCs, e
  `BrilhoSedaLote2` (cor no céu igual à do ícone — defeito de 08/12 "pipa escura no céu").
- O lote 2 já tem Britt (6), Charuto (20), GT (16) e Lápis (16). As 40 novas têm de ter o MESMO formato de vela dessas da mesma família.
- Skin no catálogo: `id, modelo, nome, preco, material, tipoVela, descricao, largura, altura, cauda, corA, corB, referencia, lote`.
  Faixa de preço do lote 2: 430–1140 RC (Britt 490–550, Charuto 500–570, GT 470–540, Lápis 500–580). Material: Papel/seda ou Tecido/nylon.
- **Nível:** skin NÃO tem nível próprio (Catalogo.Item.nivel é do equipamento). Aceite = a skin aplicada não muda o nível da pipa equipada,
  e o cartão mostra o mesmo padrão das skins do lote 2 (nome, preço, ícone; sem nível inventado).
- A compra passa pelo servidor (RPC `pipa_skin_comprar`): o id tem de estar em `tools/online/servidor/modulo/build/dados/pipas_modelos.json`
  (hoje é o mesmo arquivo que o catalogo.json do cliente: sha 63ed50c669c4bd01, 281 pipas, ids iguais).

## 2. ANTES (medido no disco, 12/12, sem abrir o Unity)
- Nenhuma das 40 está no jogo: 0 referências `<Formato>_NN.png` no catalogo.json; 0 arquivos Britt_/Charuto_/GT_/Lapis_ em `Assets`.
- Catálogo: 281 pipas = 44 do lote 1 + 237 do lote 2; 44 prefabs; 237 .gltf no Lote2. sha catalogo.json = 63ed50c669c4bd01;
  npc_distribuicao.json = f31b3f224cecd6db.
- Fotos ANTES no Play: não tiradas agora (ordem: não dar Play). Tirar na conferência, com o save copiado, antes de olhar as novas.

## 3. Medidas de referência de cada PNG (para conferir "sem esticar" e "cor fiel")
Proporção = largura/altura do contorno opaco (alfa > 128). Cor média = média do desenho opaco. sha = 12 primeiros do PNG original.

| Pipa | PNG | Contorno | Proporção | Cor média | sha |
|---|---|---|---|---|---|
| Britt_01 | 1267x1241 | 887x1217 | 0.729 | #A5653C | df555dfcfa5a |
| Britt_02 | 1113x1414 | 951x1377 | 0.691 | #9D556A | 589a887d94f4 |
| Britt_03 | 1254x1254 | 894x1229 | 0.727 | #707D81 | 08351bbef08c |
| Britt_04 | 1103x1426 | 978x1392 | 0.703 | #C17618 | a601f9b9950d |
| Britt_05 | 1103x1426 | 1009x1373 | 0.735 | #7B413C | c581f887bdfd |
| Britt_06 | 1254x1254 | 887x1232 | 0.720 | #9F6CC3 | b612f3e93225 |
| Britt_07 | 1254x1254 | 911x1228 | 0.742 | #938653 | 0a6e52d0c5fa |
| Britt_08 | 1136x1385 | 958x1337 | 0.717 | #AA7655 | 5be4090a6810 |
| Britt_09 | 1112x1415 | 1086x1367 | 0.794 | #7B7A33 | 7c0859e76c4b |
| Britt_10 | 1254x1254 | 840x1217 | 0.690 | #6F754C | f1d809198465 |
| Charuto_01 | 1122x1402 | 941x1370 | 0.687 | #5D577C | 117afcc7b723 |
| Charuto_02 | 1254x1254 | 873x1229 | 0.710 | #788441 | c161c4657602 |
| Charuto_03 | 1254x1254 | 902x1241 | 0.727 | #8B879F | f8c1790399a3 |
| Charuto_04 | 1254x1254 | 855x1233 | 0.693 | #A5462B | f580d3129b85 |
| Charuto_05 | 1254x1254 | 835x1227 | 0.681 | #74756A | 4319e644e086 |
| Charuto_06 | 1254x1254 | 888x1230 | 0.722 | #75729C | 6034f6d34a46 |
| Charuto_07 | 1199x1312 | 885x1281 | 0.691 | #715E3F | e2af094ce3b5 |
| Charuto_08 | 1254x1254 | 894x1234 | 0.724 | #775D88 | 7e72ce579431 |
| Charuto_09 | 1254x1254 | 889x1231 | 0.722 | #646153 | 14944a2900e2 |
| Charuto_10 | 1254x1254 | 879x1222 | 0.719 | #765D3C | ff325738a4c3 |
| GT_01 | 1254x1254 | 966x1234 | 0.783 | #7A698E | 793085c375fb |
| GT_02 | 1254x1254 | 964x1234 | 0.781 | #85524F | 3b94d2403316 |
| GT_03 | 1266x1242 | 929x1216 | 0.764 | #9C3736 | 9dcb798064ee |
| GT_04 | 1254x1254 | 939x1228 | 0.765 | #BD7937 | 95c86a38f844 |
| GT_05 | 1254x1254 | 934x1224 | 0.763 | #658585 | 38400ff175f6 |
| GT_06 | 1122x1402 | 1029x1359 | 0.757 | #8C7253 | 0e0cf7010dcb |
| GT_07 | 1254x1254 | 953x1240 | 0.769 | #B07673 | 19440911cf99 |
| GT_08 | 1254x1254 | 945x1241 | 0.761 | #7A5B52 | 3897ccb6e802 |
| GT_09 | 1254x1254 | 975x1236 | 0.789 | #CA7648 | e98e1e4cae74 |
| GT_10 | 1254x1254 | 914x1239 | 0.738 | #975F50 | 96d6c41b1141 |
| Lapis_01 | 1082x1454 | 911x1380 | 0.660 | #796969 | 7af51ae05ff7 |
| Lapis_02 | 1080x1456 | 863x1378 | 0.626 | #986E40 | e2ee4055b5ec |
| Lapis_03 | 1081x1455 | 910x1373 | 0.663 | #A48458 | 04e024800f9b |
| Lapis_04 | 1086x1448 | 896x1376 | 0.651 | #8D7C65 | fc98798cc450 |
| Lapis_05 | 1082x1454 | 895x1361 | 0.658 | #7A4A6C | 31899893222d |
| Lapis_06 | 1081x1455 | 914x1383 | 0.661 | #6C6C78 | adace47ef934 |
| Lapis_07 | 1079x1457 | 900x1412 | 0.637 | #A5785A | 7f16efb4896c |
| Lapis_08 | 1079x1458 | 881x1366 | 0.645 | #754893 | 883a612e05de |
| Lapis_09 | 1080x1456 | 869x1318 | 0.659 | #68659D | 842a1ad2cdc9 |
| Lapis_10 | 1082x1454 | 841x1344 | 0.626 | #884147 | 35bdc33f2f28 |

## 4. Checklist POR PIPA (vale para cada uma das 40 — qualquer item falho = a pipa REPROVADA)
**A. Modelo — opção A APROVADA pelo coordenador (12/12): mesma vela/malha do lote 2 já aprovada pelo Eduardo, SEM geometria nova**
(lei 08/12: proibido gerar 3D por script). Só muda a textura (o PNG dele intacto) e a proporção pelos dados. Por isso NÃO se exige APROVAR_<data>.blend.
- A1 Nenhuma malha nova: o .bin de cada pipa nova é byte a byte idêntico ao de uma pipa do lote 2 (sha256 igual) — ou o .gltf aponta para esse
  .bin já existente; mesma contagem de vértices/índices. Nenhum .blend/.glb/.fbx novo, nenhum gerador de malha rodado.
- A2 Silhueta pelo alfa: o contorno visto no jogo é o do alfa do PNG (pontas e lados do formato), sem retângulo/franja do fundo aparecendo;
  o formato bate com a família (Britt/Charuto/GT/Lápis).
- A3 Arte inteira: nada do desenho cortado nas bordas (foto de frente × PNG: rosto, coroa, pontas, contorno todos presentes).
- A4 Sem esticar NO VOO (defeito achado na rodada 3): o glTFast punha a escala do nó único na RAIZ do prefab e `PipasModelos.Construir`
  (`mod.transform.localScale = Vector3.one * s`, PipasModelos.cs:135-136) apagava a proporção. Correção aprovada: a raiz é nó vazio com escala 1
  e a escala de proporção fica no nó FILHO `<nome>_vela` (mesma malha 0). Conferir em CADA uma das 40:
  - no .gltf: raiz sem escala; filho `<nome>_vela` com X = Z e Y próprios; nenhuma outra mudança no molde;
  - DEPOIS do `Construir` (na mão e no ar, não só no prefab): o filho `_vela` mantém a escala do .gltf; razão largura/altura projetada da vela
    ÷ proporção plana do PNG = 0,9845 ±2 % (igual ao lote 2; as de escala 1,000 já davam 0,9845);
  - foto de frente: círculos do desenho redondos (ex.: olho do Britt_08, capacete do Lapis_05, sol do GT_06, rosto/olhos dos personagens).
- A5 Sem halo: sem borda branca/cinza ou serrilhado no recorte (zoom na borda).
- A6 PNG intacto: a textura no projeto tem o mesmo conteúdo do PNG original (pixels iguais / sha da tabela), sem repintar nem recortar.

**B. Unity (assets)**
- B1 Textura = o PNG original (sem repintar), importada com máximo 2048 e comprimida (não é UI); conferir o .meta (`maxTextureSize: 2048`, compressão ligada).
- B2 .gltf com o .bin (reaproveitado) ao lado — erro grave de 28/10 se faltar; nenhum .glb novo.
- B3 0 `error CS` após qualquer .cs; nenhum MonoBehaviour novo fora de arquivo próprio.

**C. Catálogo (loja)**
- C1 Entrada no catalogo.json do cliente E no `pipas_modelos.json` do servidor, com o mesmo id, preço e material.
- C2 id único, ASCII, estável; não repete id nem nome das 281 atuais nem das outras 39 novas (atenção: já existe "Lápis Carmesim com Máscara Samurai" — o GT_02 e o
  Britt_09 não podem ficar com nome igual/confundível).
- C3 Nome no padrão do lote 2: "<Formato> <descrição pt-BR>" (Britt…, Charuto…, GT…, Lápis… com acento), descrevendo o desenho.
  Para as 25 de personagem: o padrão do lote 2 é descrever o desenho; nome do personagem só se o Eduardo/coordenador mandar (ver PENDENTE).
- C4 Preço dentro da faixa da família (seção 1) e ≥ precoMinimo do servidor; descricao = a frase do material escolhido, igual ao lote 2.
- C5 `lote: 2` (ou campo equivalente que ative vela curva + rabiola de fitas + BrilhoSedaLote2), `cauda: false`, `referencia` = nome do PNG.

**D. Loja no Play (Reelo Pipas, setor da loja só)**
- D1 Aparece na aba das pipas, na ordem por preço junto das skins; ícone mostra a arte inteira, reconhecível, cor fiel ao PNG.
- D2 Nome inteiro no cartão (180×104), sem partir palavra no meio; preço certo.
- D3 Vitrine grande (prévia) mostra a pipa de frente com a arte certa (não espelhada, não de cabeça para baixo).
- D4 Comprar: Reelo Coins descontados exatamente no preço; mensagem "<nome> comprada"; sem erro no Console/servidor.

**E. Bag (inventário)**
- E1 Depois de comprar ela APARECE na bag (defeito de 08/12: "quando eu as compro elas não aparecem em lugar algum").
- E2 Equipar/aplicar: estado "Na pipa equipada"; o cartão, a vitrine grande e a pipa na mão da bag mostram ESTE modelo com o nome dele.
- E3 Desaplicar volta à aparência padrão; reaplicar funciona. Nível da pipa equipada não muda.
- E4 Persistência: sair e voltar (save de teste) — continua comprada e aplicada.

**F. Voando no Play**
- F1 Na mão (perto, ≤ 3 m): arte certa, orientação certa, sem atravessar a mão/corpo; segurada como as do lote 2 da mesma família
  (commit 5b27475a0 deu pose de segurar por modelo às 45 aprovadas — a nova não pode ficar com a mão no meio do desenho nem flutuando).
  Na build/streaming a pipa não pisca (defeito corrigido em 67f8a9225 — não pode voltar).
- F2 No ar de perto (~8–15 m) e de longe (≥ 40 m): forma certa, arte legível; cor no céu não mais escura que o ícone (BrilhoSedaLote2 ativo);
  sem sumir/piscar por ordenação do alfa BLEND contra céu, nuvens e outras pipas; LOD/longe não vira borrão de outra cor.
- F3 Os dois lados: a face de trás não fica preta/transparente.
- F4 Rabiola: a de fitas do jogo, saindo da ponta de baixo do desenho, cores do nível da rabiola, sem atravessar a vela, com física.
- F5 Linha: sai do ponto de amarração da vela, sem buraco/salto; manobras normais; corte justo continua (linha cruzada sempre corta, com som;
  criança NPC corta o jogador) — LEIS.md l.1202–1208.
- F6 Pipa cortada/caída/recuperada continua com o mesmo modelo; "(rasgada)" no nome quando rasgada.

## 5. Checklist GERAL (uma vez)
- G1 Exatamente 40 novas: catálogo 281 → 321 no cliente e no `pipas_modelos.json` do servidor (mesmos ids, preços e materiais); 40 trios
  gltf/bin/png novos no Lote2 (237 → 277 .gltf); nenhuma pipa a mais, nenhuma repetida, nenhuma das 40 faltando.
- G2 Aplicação em 3 vezes: ao fim de cada vez, as pipas daquela vez completas (catálogo cliente+servidor+trio de arquivos) e nada pela metade;
  no fim, as 40. 0 `error CS`; trava liberada; ProjectSettings limpo depois de cada vez.
- G3 Pipas antigas intactas: as 281 entradas atuais idênticas campo a campo (só entradas novas acrescentadas); `git diff` sem mudança nos 44
  prefabs/glb do lote 1, nos 237 glTF/png/bin do Lote2 e no npc_distribuicao.json (sha f31b3f224cecd6db). No Play: 1 do lote 1 (com cauda
  física) e 1 do lote 2 equipadas e voando como antes.
- G4 NPCs: as novas NÃO entram nos empinadores (padrão do lote 2; não foi pedido). npc_distribuicao.json inalterado.
- G7 PNG do Desktop intactos (sha da tabela) e a pasta do Eduardo não foi alterada.
- G5 Texturas novas ≤ 2048 (os PNG têm no máximo 1458), comprimidas, com mipmap.
- G6 `git status PipaVerse-Unity63/ProjectSettings` limpo no fim; save do Eduardo devolvido intacto; Play só no setor da loja/rua de teste.

## 6. Como o CORRETOR vai conferir (quando o coordenador mandar)
- Disco: script de comparação catalogo.json antes×depois (281 entradas iguais, +40), sha dos .bin × molde do lote 2, sha dos PNG, escala raiz/filho nos .gltf, .meta das texturas, git diff.
- Play pela fila `tools/pedidos_2026-12-12b/fila_trava.txt` + trava; save copiado; `sem_gravar`/`play_on`; teclas `a9_zb.cs`; prints `cap_tela.cs`
  (nunca câmera temporária/RenderTexture). Fotos das 40 (D/E/F); E4 (sair e voltar) com as 40 compradas. Fotos por pipa: ícone, cartão, vitrine, bag aplicada, na mão, no ar perto, no ar longe, rabiola/linha.
- Fotos em `production/qa/evidence/pedido-2026-12-12b/t6/`, veredito por pipa e geral em `tools/pedidos_2026-12-12b/t6_pipas/cq.md`.
- APROVADO só com os 40 × (A–F) e G1–G7 todos ok. Defeito que volta na 2ª rodada = refazer a peça inteira (LEIS.md l.1010–1012).

## 7. PENDENTE com o coordenador
- Nomes das 25 de personagem (C3): descrição do desenho (padrão do lote 2) ou nome do personagem? Sem ordem, o corretor aceita a descrição.
- G4 mantém as 40 fora dos NPCs (não foi pedido).
