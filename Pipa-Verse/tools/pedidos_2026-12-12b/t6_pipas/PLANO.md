# T6 — Pipas novas (15 artes originais) — PLANO do FAZEDOR (12/12/2026)

Pedido do Eduardo: "C:\Users\Usuário\Desktop\Pipa_Verso_40_Pipas_PNG Pipas para implementar."
Decisão do coordenador (provisória, direito autoral): só as 15 originais —
Britt_02, Britt_08, Britt_09, Charuto_01, Charuto_02, Charuto_06, Charuto_07, Charuto_10, GT_02, GT_06, GT_10,
Lapis_02, Lapis_05, Lapis_08, Lapis_10. As outras 25 (personagens de anime/jogos/Coringa e as duvidosas Charuto_09/GT_05) NÃO entram.

Nada foi gravado no Unity. Só leitura de código, de assets e dos PNG.

## 1. O que existe hoje (onde procurei)

### 1.1 As artes (pasta `C:\Users\Usuário\Desktop\Pipa_Verso_40_Pipas_PNG\<Britt|Charuto|GT|Lapis>\`)
- Os PNG são RGBA, mas **não têm todos 1267×1241**: cada um tem um tamanho. Os 15 vão de 1079 a 1254 px de largura e de 1254 a 1458 px de altura.
  Todos ficam abaixo de 2048.
- O alfa já recorta a silhueta da pipa: fora dela é 0, dentro fica entre 251 e 254, e a borda é suavizada.
  As 237 do lote 2 que já estão no jogo têm o mesmo alfa (medido: Britt com leão dourado-18).
- Silhueta medida pelo alfa (largura em 0…100 % da altura):
  - Britt: losango alongado, mais largo a 30 % da altura.
  - Charuto: igual à Britt em cima e com mais "ombro" embaixo.
  - GT: mais larga a 40 %.
  - Lápis: hexágono com laterais paralelas de 30 a 60 %.

| Arte | PNG (px) | Tema (nome proposto na loja) |
|---|---|---|
| Britt_02 | 1113×1414 | Britt Monstro Roxo |
| Britt_08 | 1136×1385 | Britt Olho Hipnótico |
| Britt_09 | 1112×1415 | Britt Elmo Dourado |
| Charuto_01 | 1122×1402 | Charuto Robô DJ |
| Charuto_02 | 1254×1254 | Charuto Piloto Xadrez |
| Charuto_06 | 1254×1254 | Charuto Garoto do Fone |
| Charuto_07 | 1199×1312 | Charuto Motocross |
| Charuto_10 | 1254×1254 | Charuto Moleque de Boné |
| GT_02 | 1254×1254 | GT Samurai |
| GT_06 | 1122×1402 | GT Sol Rei |
| GT_10 | 1254×1254 | GT Rei da Quebrada |
| Lapis_02 | 1080×1456 | Lápis Skatista |
| Lapis_05 | 1082×1454 | Lápis Astronauta |
| Lapis_08 | 1079×1458 | Lápis Gato Robô |
| Lapis_10 | 1082×1454 | Lápis Armadura Vermelha |

### 1.2 Os modelos 3D de cada formato (memórias pipas-modelos-ref / pipa-realista + disco)
- **Nenhum dos 4 formatos (Britt, Charuto, GT, Lápis) existe como modelo 3D com armação** (varetas, linha da borda).
  - As únicas pipas com armação de verdade são:
    - a pipa realista de 17/10 (quadrada, `Resources/PipaRealista`);
    - as 49 pipas-modelo de 28/10 (`Resources/PipasModelos/*.prefab`): Delta, Raia/quadrada, Andorinha, Patang, Plástico, Cobra…
  - Nenhuma das 49 tem a silhueta Britt, Charuto, GT ou Lápis.
- **Os 4 formatos já estão à venda no jogo, pelo "lote 2"** (07/12/2026, código em `Scripts/PipasModelos.cs` linhas 66–70, 86–87, 113, 138–143, 287 e 299).
  - São 237 pipas em `Assets/PipaVerse/Resources/PipasModelos/Lote2/`. Entre elas: 6 Britt, 20 Charuto, 16 GT, 16 Lápis, mais Veloster, morcego, peixinho e outras.
  - Cada uma tem 3 arquivos: `<nome>.gltf`, `<nome>.bin` e `<nome>.png`. O gerador do glTF é "Khronos glTF Blender I/O v5.2.41" (Pipas_Lote2.blend).
  - **A malha é a mesma para todos os formatos.** É uma vela curva:
    - grade de 17×17 vértices (544 vértices, 512 triângulos), UV de 0 a 1 na imagem inteira;
    - curvada no eixo X com o mesmo ângulo em todas: flecha = 0,077 × largura;
    - área plana constante de 1,30 m², com largura/altura = proporção do PNG.
  - Material glTF: `alphaMode BLEND`, `doubleSided`, roughness 0,5. **A silhueta é o alfa do PNG**, não a malha.
    É por isso que a arte não estica nem é cortada: a imagem inteira vai na vela, na proporção dela.
  - No catálogo: `"lote": 2`, `modelo = "Lote2/<nome>"`, `largura`/`altura` = medidas planas da vela, `cauda: false`.
  - O código já trata tudo:
    - escala: altura 1,1 no Corpo e largura no máximo 1,6 (`EscalaModelo`);
    - a borda de baixo fica em −0,5, e a rabiola de fitas sai em −0,45;
    - `BrilhoSedaLote2` faz a seda acender contra o sol no voo;
    - o lote 2 fica fora dos NPCs (`ForaDosNpc`) e não fica preso na memória (`SoltarIcone`).
- **Conclusão:** o "modelo 3D do formato certo que já existe no jogo" é a vela curva do lote 2. As 58 Britt, Charuto, GT e Lápis à venda hoje usam exatamente ela.
  Ver a pergunta ao coordenador na seção 6.

### 1.3 Textura (medido no .meta das PNG do lote 2)
- `maxTextureSize 2048`, `textureCompression 1` (Normal; formato automático vira DXT5/BC3 com alfa), mipmaps ligados.
- `streamingMipmaps 0`, `nPOTScale 1` (o lado vai para a potência de 2 mais próxima: 1254 vira 1024).
- Como a UV é de 0 a 1, o redimensionamento **não estica a arte na tela**: a proporção é a da malha.
- Ícone da loja e da bag: `VitrinePrevia.cs:285-287` fotografa a pipa numa `RenderTexture` ARGB32 de 160×160 (e a grande, de 640×560, na linha 131).
  **Não há compressão nem streaming** no ícone. Não precisa de PNG de ícone.

### 1.4 Loja, bag, preço e nível
- **Catálogo:** `Resources/PipasModelos/catalogo.json`, hoje com 281 pipas.
  - `PipasModelos.AdicionarAoCatalogo` (`PipasModelos.cs:459`) é chamado em `Catalogo` estático (`Demo/EstadoDemo.cs:324-327`).
  - Cada pipa vira um `Catalogo.Item` com `tipo = "skin"`, `modeloRef`, `preco`, `material` e `descricao`.
- **Loja (Reelo Pipas, aba "pipas"):** `Demo/Inventario.cs:330-346` lista todas as skins com preço > 0, ordenadas por preço e depois por nome.
  - A compra está em `Inventario.cs:1052-1067`: debita os RC, faz `Eq.skins.Add` e aplica a skin na pipa equipada.
- **Bag:** `Demo/InventarioPipasBag.cs:33-55` lista as skins compradas e equipa a escolhida.
- **Voo:** `JogoEquipamento.cs:213-218` chama `Pipa.TrocarModeloRef(skin.modeloRef)` (`Pipa.cs:283-304`), que chama `PipasModelos.Construir`.
  - `pipa.tail = !TemCauda` põe a rabiola de fitas.
- Na mão, na loja: `JogoCenasLoja.cs:770-790`.
- **Nível:** skin de pipa **não tem nível** no catálogo atual.
  - Nenhuma das 281 tem campo de nível. O nível (Street/Pro/Lendário) é das peças de equipamento: armação, cabresto, linha, carretel.
  - "Nível no padrão do catálogo atual" = sem nível. Só preço em Reelo Coins, material e descrição.
- **Preço do padrão atual:** a faixa de cada formato no lote 2, todas de papel de seda.

  | Formato | Preço no lote 2 | Média |
  |---|---|---|
  | Britt | 490–550 RC | 530 |
  | Charuto | 500–570 RC | ~540 |
  | GT | 470–540 RC | ~505 |
  | Lápis | 500–580 RC | ~555 |

## 2. O que vai mudar (só dados e assets; NENHUM .cs)

### 2.1 Os 15 trios gltf/bin/png
Vão para `Assets/PipaVerse/Resources/PipasModelos/Lote2/`, preparados FORA de Assets, em `t6_pipas/novos/`, por um script Python comum (`t6_pipas/gerar.py`). Não há script no Blender.
- **PNG:** cópia byte a byte do arquivo do Eduardo, sem redimensionar nem mexer no alfa. É o mesmo padrão das 237 do lote 2.
  - Nome: `Pipa <Formato> <tema>-P40_<nn>.png` (ex.: `Pipa Britt Monstro Roxo-P40_02.png`).
- **gltf/bin:** cópia da vela de um gltf do lote 2 da grade 17×17 (modelo: `Pipa Charuto Pop Art Vermelha e Ciano-28`, grade 17×17 medida).
  - Os vértices são reescalados para a proporção exata do PNG, com área plana de 1,30 m².
  - X e Z (a curva) ganham o mesmo fator, então o ângulo da curva é o mesmo. Y fica com o fator dele.
  - As normais continuam válidas: X e Z com o mesmo fator, e Y não entra na normal da curva.
  - Os UV, os índices, o material (BLEND, doubleSided, roughness 0,5) e o sampler ficam iguais. Só mudam o nome do nó, da malha e do material, e o `uri` da imagem.
  - **Não é modelo novo:** é a vela aprovada e já em uso nas 237. Cada pipa do lote 2 já tem a sua medida pela proporção da imagem.
- **Conferência no gerador** (antes de qualquer Unity):
  - largura/altura projetada da malha vs proporção do PNG: erro ≤ 2 %. O lote 2 tem 1,5 % por causa da curva.
  - UV de 0 a 1 nos 4 cantos;
  - flecha / largura = 0,077;
  - folha de contato com a vela vista de frente (projeção com a textura) ao lado do PNG original.

### 2.2 `catalogo.json`: +15 entradas no fim
De 281 para 296 pipas, no formato das do lote 2:
```
{"id":"pipa_p40_britt_02","modelo":"Lote2/Pipa Britt Monstro Roxo-P40_02","nome":"Britt Monstro Roxo","preco":490,
 "material":"Papel","tipoVela":"seda","descricao":"Papel de seda e varetas de bambu, linha na borda e aba colada por trás. Não é impermeável.",
 "largura":<plana>,"altura":<plana>,"cauda":false,"corA":"#…","corB":"#…","referencia":"Britt_02.png","lote":2}
```
- **Preço:** fica dentro da faixa do formato no lote 2 e cresce com a complexidade do desenho.
  - A complexidade é a densidade de bordas dentro da silhueta, medida no PNG.
  - Valores calculados (o coordenador pode trocar):

  | Formato | Preços |
  |---|---|
  | Britt | 02 = 490, 08 = 550, 09 = 520 |
  | Charuto | 01 = 530, 02 = 570, 06 = 500, 07 = 550, 10 = 500 |
  | GT | 02 = 540, 06 = 470, 10 = 470 |
  | Lápis | 02 = 580, 05 = 540, 08 = 500, 10 = 570 |

- **corA/corB:** as 2 cores mais presentes do desenho, na paleta usada no lote 2 (11 cores). São calculadas pelo gerador.
- O JSON é gravado em UTF-8, como o atual. A edição é só acrescentar ao fim da lista. A trava do arquivo fica em `tools/pedidos_2026-12-12b/travas/catalogo.json`.

### 2.3 No Unity (na vez da fila, com a trava, fora do Play)
Um script só, `tools/ue/rs/t6_pipas_aplicar.cs`:
1. Copia os 45 arquivos e o `catalogo.json` e faz `AssetDatabase.Refresh`.
2. Põe no `TextureImporter` de cada PNG nova os MESMOS valores do lote 2, lidos do `.meta` de uma PNG do lote 2:
   max 2048, compressão Normal, mipmaps, sem streaming, nPOT ToNearest, sRGB.
3. Confere e devolve:
   - `Resources.Load<GameObject>("PipasModelos/"+modelo)` diferente de null nas 15;
   - material com `mainTexture` igual ao PNG certo;
   - formato da textura DXT5/BC7, com lado ≤ 2048;
   - 296 entradas em `PipasModelos.Todas`;
   - 0 `error CS` no Editor.log (não muda .cs, mas a conferência é obrigatória).

Depois: `git status PipaVerse-Unity63/ProjectSettings`. Se mudou, `git checkout --` e aviso.

## 3. O que NÃO vai mudar
- Nenhum .cs: `PipasModelos.cs`, `Pipa.cs`, `Inventario.cs`, `JogoEquipamento.cs`, `VitrinePrevia.cs` ficam como estão. O caminho do lote 2 já faz tudo.
- As 281 pipas atuais: nem preço, nem ordem, nem arquivo.
- As 237 do lote 2 e os .meta delas.
- Os NPCs continuam sem pipas do lote 2 (`ForaDosNpc`, decisão de 07/12).
- As 28 pipas expostas na parede/teto da Reelo Pipas (`JogoInteriores.cs:493`) usam as primeiras 28 da lista. As novas entram no fim, então nada muda ali.
- Rabiola, linha, corte (CombateLinha, ajustes_corte_linha.json), voo e física: nada.
- As 25 artes fora da decisão: não são copiadas para o projeto.

## 4. Como medir e provar no Play
Com a fila (`tools/pedidos_2026-12-12b/fila_trava.txt`) e a trava do Unity. Só o setor da Reelo Pipas, nunca a cidade inteira.

1. Copiar `jogador.json` e `.bak` para `t6_pipas/save/`.
2. Ligar o Play: `sem_gravar.cs`, `play_on.cs`, `fundo_on.cs`, `continuar_sem_gravar.cs`, `fundo_on.cs`. Depois `db_entrar_cidade.cs` e `db_modo_livre.cs`.
3. **Loja:** `a9_ir_loja.cs` com ARG = id da Reelo Pipas e `cq1112_loja.cs` com ARG = `pipas`.
   - Para cada uma das 15: selecionar o cartão e tirar a foto do detalhe, com prévia grande, nome, preço e botão "Comprar por N RC".
   - Conferir o ícone 160×160 no cartão.
   - Fotos: `production/qa/evidence/pedido-2026-12-12b/t6/loja_<arte>.png`. Mais uma de cada formato com a lista rolada até a pipa.
4. **Compra e bag:** com SemGravar, comprar pelas funções reais. É a mesma rotina do botão (`Inventario.Selecionar` e depois a ação "Comprar"), e a conferência é saldo − preço.
   - Abrir a bag com uma variante de `tools/pedidos_2026-12-08/lista5/play/sonda_bag1.cs` (filtrando `P40_`).
   - Foto dos cartões e do detalhe na bag: `bag_<formato>.png`.
5. **Voando:** equipar cada uma pela bag. Foto em 3ª pessoa com a pipa no ar, a variante de `lista5/play/foto_pipa.cs` (piloto de teste, 6 s): `voo_<arte>.png`, as 15.
   - **Medida no voo** (texto no relatório):
     - renderer da vela com a textura certa (nome do PNG);
     - largura/altura do bounds local da vela vs proporção do PNG, erro ≤ 2 %: não esticou;
     - UV de 0 a 1 (a imagem inteira na vela): a arte não é cortada;
     - `pipa.tail == true` (rabiola de fitas);
     - `BrilhoSedaLote2` presente.
   - Mais uma foto em zoom (câmera do jogo, sem câmera temporária) de 1 por formato, para ver a borda da silhueta.
6. `parar_play.cs`, devolver o save, conferir com `cmp`, `com_gravar.cs`, soltar a trava, `git status ProjectSettings`.

Prints ANTES: a aba "pipas" da loja hoje, sem as 15. Prints DEPOIS: os de cima. O `relatorio.md` traz tudo isso e o status.
Commit só por caminho (os 45 arquivos + .meta + `catalogo.json` + `t6_pipas/`), sem push, Conventional Commits em pt-BR:
`feat(pipas): 15 pipas novas (Britt/Charuto/GT/Lápis) na Reelo Pipas`.

## 5. Leis que se aplicam
- **LEIS l.46 (certo de primeira):** o gerador confere a proporção, a UV e a curva antes do Unity. Uma aplicação só, e a medida depois no Play.
- **LEIS l.54:**
  - recursos grátis: as artes são do Eduardo;
  - não há .glb novo (é .gltf + PNG externa, igual ao lote 2). O `otimiza_glb.cs` trata textura embutida em .glb e não se aplica; a compressão vem do TextureImporter, conferida no script;
  - textura ≤ 2048 e comprimida;
  - ícone de UI sem compressão (RenderTexture ARGB32).
- **LEIS l.60–100:** trava do Unity, fila justa (`fila_trava.txt` desta pasta), teste no Play com o save copiado e devolvido, sem câmera temporária nem RenderTexture criada por mim em Play, `cap_tela` e `tel.sh`.
- **LEIS l.659 (sem regressão):** nada das 281 nem dos 19 itens aprovados em 11/12 é tocado. Os arquivos só são acrescentados.
- **Blender:** nenhum uso. Se o coordenador escolher a opção B (seção 6), entra a regra: só pela interface, visível, com aprovação do Eduardo antes do Unity.
- **Um MonoBehaviour por arquivo / .cs:** não se aplica, nenhum .cs muda. A conferência de 0 `error CS` fica.
- **Somente o que ele mandou:** só as 15 da decisão. NPCs, parede da loja e preços das antigas ficam como estão.

## 6. Perguntas ao coordenador (decidir antes de aprovar)
1. **Modelo do formato.**
   - **A (recomendada):** usar a vela curva do lote 2. É o "modelo 3D que já existe" para Britt, Charuto, GT e Lápis no jogo, aprovado e à venda em 58 pipas desses formatos. Sai sem Blender e sem aprovação nova.
   - **B:** se o Eduardo quiser cada formato com armação 3D de verdade (varetas e linha na silhueta Britt/Charuto/GT/Lápis, como as 49 de 28/10), são **4 modelos novos** no Blender, pela interface, com aprovação dele antes do Unity. Aí a T6 para no Blender.
2. **Preço:** os valores da 2.2, dentro da faixa do formato, servem? Ou um preço fixo por formato?
3. **Nomes:** os da tabela 1.1 servem?

## 7. Situação (12/12, 21h10)
- O coordenador mandou uma mensagem aprovando a opção A, os preços e os nomes. Ela veio com 3 condições:
  1. nenhuma geometria nova: reaproveitar o .bin do lote 2;
  2. as 15 também em `tools/online/servidor/modulo/build/dados/pipas_modelos.json`;
  3. cumprir o ACEITE.md.
- Com base nela preparei RASCUNHOS, todos FORA de Assets e sem tocar no Unity:
  - `gerar.py` gera `novos/Lote2/` (45 arquivos):
    - o PNG é cópia byte a byte;
    - o .bin é cópia byte a byte da vela de uma Britt/Charuto/GT/Lápis do lote 2 com a proporção mais próxima;
    - o .gltf é o JSON do molde, só com nomes novos, a uri nova e o `scale` do nó (X=Z, Y), sem vértice novo;
    - conferência em `conferencia.txt`: proporção plana com erro de 0,00 %, flecha/largura de 0,077 nas 15, UV de 0 a 1.
  - `mesclar.py` gera `novos/catalogo.json`: as 281 entradas byte a byte e mais 15 (296), com `antes/catalogo.json` como cópia de segurança.
  - `tools/ue/rs/t6_pipas_aplicar.cs` (aplicador) e `tools/ue/rs/t6_prova.cs` (prova no Play): **não foram rodados**.
- O controle de qualidade reprovou a passagem à execução. Tirei o t6 da `fila_trava.txt` e parei a espera da trava.
- Conferido no fim:
  - 0 arquivos P40 em Assets;
  - `catalogo.json` do jogo intacto (sha 63ed50c669c4bd01);
  - o Unity não foi tocado.
- **Nada vai ao Unity até o coordenador confirmar de novo que pode aplicar.**

## 8. DECISÃO DO EDUARDO (13/12, via coordenador): entram TODAS as 40
- As 25 que estavam de fora entram, nenhuma excluída. O método é o mesmo:
  - opção A, com a vela do lote 2;
  - .bin copiado byte a byte, sem criar vértice;
  - PNG sem alteração;
  - a escala no nó FILHO `<nome>_vela`, como na correção do defeito.
- **Preparado fora do Unity**:
  - `gerar.py` gera `novos_v2/Lote2/` com 120 arquivos (40 trios) e `mesclar.py` gera `novos_v2/catalogo.json`, com 281 → 321 entradas.
  - As 281 antigas estão iguais byte a byte; as 15 primeiras P40 mantêm as posições e os preços.
  - Conferência: PNG igual ao original 40/40; .bin igual a um .bin do lote 2 40/40; proporção plana com erro 0,00 %; flecha/largura 0,077; UV de 0 a 1.
  - Ids e nomes são únicos (321/321).
- **Nomes das 25**: só descritivos, "<Formato> <descrição>", sem nome de personagem ou marca (C3). Tirei também termos que lembram personagem conhecido, como chapéu de palha, três espadas, capa de nuvens, ouriço e príncipe.
- **Preços das 25**: mesma regra das 15 (complexidade da arte, dentro da faixa da família).

| Arte | Nome | Preço |
|---|---|---|
| Britt_01 | Britt Espadachim de Cabelo Laranja | 510 |
| Britt_03 | Britt Lutador de Cabelo Azul | 550 |
| Britt_04 | Britt Ninja da Aura Laranja | 540 |
| Britt_05 | Britt Ninja da Capa Preta | 490 |
| Britt_06 | Britt Vilão Branco e Roxo | 510 |
| Britt_07 | Britt Guerreiro de Cabelo Verde | 550 |
| Britt_10 | Britt Espadachim Verde | 550 |
| Charuto_03 | Charuto Lutador da Aura Azul | 570 |
| Charuto_04 | Charuto Ninja da Capa Vermelha | 560 |
| Charuto_05 | Charuto Ninja Mascarado | 500 |
| Charuto_08 | Charuto Lutador do Raio Roxo | 520 |
| Charuto_09 | Charuto Garoto do Cachecol Amarelo | 520 |
| GT_01 | GT Espadachim de Jaqueta | 540 |
| GT_03 | GT Lutador da Aura Laranja | 500 |
| GT_04 | GT Ninja em Oração | 470 |
| GT_05 | GT Lutador Mascarado Verde-Água | 530 |
| GT_07 | GT Garoto Lutador Dourado | 540 |
| GT_08 | GT Espadachim Xadrez | 470 |
| GT_09 | GT Herói da Luva Vermelha | 470 |
| Lapis_01 | Lápis Palhaço Roxo | 580 |
| Lapis_03 | Lápis Lutador da Esfera Azul | 580 |
| Lapis_04 | Lápis Ninja da Esfera Azul | 580 |
| Lapis_06 | Lápis Lutador de Braços Cruzados | 580 |
| Lapis_07 | Lápis Pirata Sorridente | 580 |
| Lapis_09 | Lápis Corredor Azul | 500 |

- **Servidor local:** `copiar_dados.js` copia o catálogo do cliente (321) para `build/dados/pipas_modelos.json`, e o aplicador confere com `cmp`. Nada é publicado.
- **Aplicação, `rodada4.sh`, cada Play ≤ 10 min, dividida em vezes na fila:**
  - **vez 1:**
    - `aplicar`: copia os 120 arquivos e o catálogo, reimporta as 40 PNG com os ajustes do lote 2 e as 40 .gltf, e gera o servidor local;
    - `loja`: entra na loja com +21000 RC de teste (SemGravar). Tira a foto das 40 e compra as 25 novas pelo botão; as 15 já foram compradas pelo botão no 1º Play. Mede a cor de 8 P40 contra 2 antigas do lote 2, a bag (coleção, Empinar esta, aplicada) e os ícones (ARGB32);
    - `fechar`.
  - **vez 2:** `voo 1 20` + `fechar`.
  - **vez 3:** `voo 21 40` + `e4` (save de TESTE com as 40 + 1 aplicada → sair → voltar → conferir) + `fechar`, com o save do Eduardo devolvido byte a byte.
- **ACEITE G1/G2** ("exatamente 15", "25 de fora") foram SUBSTITUÍDOS pela decisão do Eduardo: agora são 40 e 321, e nenhuma fica de fora.
