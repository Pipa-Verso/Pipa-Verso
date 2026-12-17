# t15 — NPCs à noite (12/11/2026)

APLICADO 19:48 (pelo lote do coordenador, via aplicar.sh; 0 error CS segundo o coordenador). Conferido às 21:55: os arquivos em Assets são idênticos às cópias desta pasta, e o Missao.cs tem o patch.

## Pedido
Vídeo `C:\Users\Usuário\Desktop\NPCs a noite.mp4` (quadros em `videos/npcs_a_noite/quadros`). O lugar é o **Campão da Praça do Vento**: de noite, molecada empinando e famílias de piquenique com cadeira e toalha.
> "Ficou de noite, essa galera tem que pegar e ir pra casa, ficar um ou dois só e esvaziar aqui, entendeu? Ficar mais vazio, não ficar com gente aqui dentro, algum animal só andando por ali, mas essa galera tinha que diminuir a quantidade de gente aqui porque tá de noite."

## Causa (onde procurei: Scripts/Mundo, Scripts/GTA4/Populacao, Demo/Missao.cs, Morador.cs, Editor/PovoarArena.cs)
- Quem anda já ia para casa à noite: AgendaNpc.cs (peso Casa ×14), mais o ReguladorPedestres com a tabela de noite do PopCiclo.
- **Os empinadores da Missao** (`Demo/Missao.cs`, 20–30 por lugar mais os soltos) não olhavam a hora. Só recolhiam a pipa na chuva (`ChuvaEmpinadores`).
- **Os moradores PARADOS** (`MoradorInfo.kind == "parado"`) não têm agenda e ficavam a noite toda. Entram aqui as famílias de piquenique e os cães do PovoarArena (PontoPovoar, no Campão e na Arena), as crianças do chafariz e quem fica parado na amarelinha ou no ponto.

## O que fiz
- `Scripts/Mundo/RecolherNoite.cs` (novo, MonoBehaviour): criado em cada carga da ReeloCity.
  - Usa a hora do jogo (`CicloDiaNoite.Hora`), e não um tempo fixo. Por isso continua certo com o ciclo novo do t33.
  - Divide a cidade em áreas:
    - cada lugar de empinar (grupos 0–3 da Missao) é uma área, e entram nela os parados a até 130 m do centro;
    - fora disso, quadrados de 150 m.
  - Quantos ficam à noite em cada área:
    - lugar com 4 pessoas ou mais: no máximo 2;
    - trecho de rua: 1.
  - Quem sai é decidido por um sorteio fixo por pessoa, e cada um sai no seu tempo (0–25 s).
  - **Parado**: se está sentado, levanta com a animação "levantar" aprovada. Depois anda pelo NavMesh até uma porta de casa (LugaresCidade) e entra. Se sai da vista no caminho, some ali. A cadeira e a toalha somem junto, só fora da vista. Usa ControleMorador.Visivel e Recolhido, então o cão com dono some junto e a remontagem do Genies respeita.
  - **Manhã** (6h–8h): cada um volta ao seu lugar aos poucos, sempre aparecendo fora da vista.
  - **Animais**: em cada lugar que esvaziou andam 2 cães de rua (CaoDeRua), que nascem e somem fora da vista.
  - Em missão ou cena (`ChuvaPopulacao.Bloqueado`) ninguém sai.
- `Scripts/Mundo/AjustesNoitePopulacao.cs` (novo) e `Resources/noite_populacao.json`: todos os números ficam no arquivo de dados.
  - Horários: saída 17h–18,6h, volta 6h–8h.
  - Quantos ficam: 2 por lugar, 1 por rua.
  - Andar: 1,15 m/s; porta procurada até 220 m.
  - Distância mínima para sumir: 25 m.
  - Animais: 2 por lugar.
  - Listas `nomesQueFicam` e `objetosDoLugar`.
- `Scripts/Demo/Missao.cs`: edição mínima em `ChuvaEmpinadores`, com o original em `antes/Missao.cs`. À noite, a criança escolhida recolhe a pipa pela mesma saída da chuva. Em vez de ir para o abrigo, anda até uma porta e entra, ou some fora da vista. De manhã volta ao posto fora da vista e solta a pipa de novo.

## Prova (FASE B, no Play do coordenador)
`tools/ue/rs/t15_prova.cs`: roda dentro do Play já aberto com a cidade carregada e leva cerca de 6 min.
- Teleporta para a beira do Campão, em (735; 36), olhando o campo.
- Conta quem está visível num raio de 110 m em volta de (775; 36), em quatro momentos:
  - dia, às 10h;
  - 23h com `RecolherNoite.Ativo=false`, como era antes;
  - 23h com o RecolherNoite ligado, 60 s e depois cerca de 160 s;
  - manhã, às 7h e às 10h.
- Separa a contagem em empinando, parados, pedestres e bichos.
- Tira 6 fotos em `tools/agentes_12-11/t15_npcs_noite/fotos/t15_1_dia.png … t15_6_dia_volta.png`.
- Escreve os números em `tools/agentes_12-11/t15_npcs_noite/prova.txt`; a última linha é FIM.
- Devolve a hora de antes. Não grava nada.

Esperado: de noite, depois de ligar, no máximo 2 pessoas no Campão (mais pedestres de passagem), cães andando e menos de 10% das pessoas do dia.

## Status
APLICADO, AGUARDANDO A PROVA NO PLAY (FASE B, coordenador). Ainda não foi visto no Play por mim, porque não tive a trava. Não há números ANTES/DEPOIS até a prova rodar.

## Fase B (22:00) — veredito: FALHOU (avaliado 12/11 ~23:30, sem Unity)
- Prova: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/prova.txt` e fotos `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/fotos/t15_*.png`. Com o RecolherNoite=LIGADO, o Campão
  continuou com 17–20 pessoas (10–13 empinando, 7 parados) e **fração 0,00** o tempo todo. Na foto `t15_4_noite_depois.png`
  (05:00) as crianças continuam empinando.
- **Causa:** `Scripts/Mundo/RecolherNoite.cs:70` `Bloqueado => GTA4.ChuvaPopulacao.Bloqueado`, e esse bloqueio inclui
  `MotorHistoria.EmMissao` (`GTA4/Chuva/ChuvaPopulacao.cs:51-58`). O `Orcamento` (linha 145) zera a fração quando está bloqueado.
  - O save do Eduardo (md5 5e2f) está em `campanha.missao = "1.2"`, passo 1 (evento "mandado", andando livre pela cidade).
    Por isso `EmMissao` fica true o tempo todo e a missão seguinte começa direto (`MotorHistoria.cs:216`).
  - Na Fase B não rodou o db_modo_livre, e segundo o coordenador o diálogo do Digo ficou aberto.
  - Resultado: **no jogo do Eduardo à noite ninguém sai nunca.** Não é só um defeito da prova.
- **A janela de horários NÃO é a causa.** `FracaoFora` dá 1,0 em qualquer hora de 18,6h a 6h, e as horas medidas foram 0,1 / 2,2 / 3,8 / 5,0.
  - Com o ciclo do t33, a saída de 17h a 18,6h leva 1,6 h × 128,6 s = 206 s reais (ainda é dia).
  - A volta de 6h a 8h leva 257 s, e a noite toda leva 300 s. O `noite_populacao.json` fica como está.
- **A prova também foi atropelada:**
  - às 22:45:12 a t32 varreu as 24 h (daí os pulos de hora);
  - às 22:47:24 a t36 levou o jogador ao Centro. Por isso o "DIA 10h de volta" deu GENTE 1, e a foto `t15_6_dia_volta.png` é do Centro.
- **Correção (rodada 2)** em `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/rodada2/`:
  - O `patch_recolher.py` faz a edição mínima com asserts, e o `aplicar.sh` relê o arquivo de Assets, aplica e grava `antes/`.
    O `desfazer.sh` volta o arquivo, se for preciso.
  - O congelamento passa a ser só em cena, Prólogo, diálogo ou fora do jogo (`Jogo.MundoLivreParaCaes`, a mesma regra dos cães de rua).
    Missão da campanha não congela mais.
  - Congelado agora **mantém** o estado: ninguém começa a sair e quem saiu não volta. Antes zerava a fração e todo mundo voltava.
  - Ganhou `RecolherNoite.Congelado` público, para o teste.
  - Compilei fora do Unity (Roslyn do Unity 6000.3.25f1 + Assembly-CSharp.dll atual): 0 erros, tanto o arquivo de antes quanto o corrigido.
- **Prova nova:** `tools/ue/rs/t15_prova2.cs` (compila: 0 erros).
  - Aborta se houver diálogo aberto.
  - Liga `EmMissao=True` durante o teste (é o estado real do save), segura a hora (23h, 7h, 10h) com DefinirHora a cada 1 s
    e registra por que estaria congelado.
  - Tira o cartão "Clique para jogar" das fotos, que cobria o centro de todas as fotos da Fase B.
  - O jogador termina no Campão (chão seco).
- Arquivos para o coordenador: `rodada2/ORDEM.txt`, `rodada2/aplicar.sh` e `rodada2/prova.sh`.
- Status: **FALHOU → correção pronta, aguardando o coordenador aplicar e rodar a prova2.**

## Fase C (00:00) — veredito: a noite PASSOU; a volta de manhã FALHOU em parte → rodada 3 pronta
- Prova: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/rodada2/prova2.txt`, com o diálogo fechado e a missão da campanha LIGADA (EmMissao=True, como no save do Eduardo).
  - Mesmo com `ChuvaPopulacao.Bloqueado=True`, a fração foi 1,00 (o `Congelado` ficou False).
  - **Pedido do Eduardo (noite) resolvido.** No Campão (raio de 110 m), contando a gente:
    - dia: 30;
    - noite com o recolher desligado (como era): 29;
    - noite depois, com o recolher ligado: **2** (1 empinador + "Mãe no piquenique 2").
  - Na cidade inteira saíram 107 empinadores e 49 parados, e entraram 12 cães nos lugares que esvaziaram.
  - Fotos:
    - `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/rodada2/fotos/t15r2_2_noite_antes.png`: o campo cheio, com pipas no céu.
    - `t15r2_4_noite_depois.png`: o campo vazio, com 1 criança e 2 cães.
    - `t15r2_6_dia_volta.png`: o campo cheio de novo às 10h.
- **Volta de manhã incompleta.**
  - Às 7h (fração 0,50) estavam fora 25 parados e 51 empinadores. Está certo: metade volta.
  - Às 10h (fração 0,00) ainda estavam **4 parados fora**, e são exatamente os 4 que faltavam no piquenique do Campão (3 de 7 voltaram).
  - Causa: `RecolherNoite.cs:237` só deixava voltar com o lugar dele E o ponto onde ele sumiu fora da vista.
    - Quem foi andando até uma porta a oeste ficava na frente da câmera quando ela olhava para fora (lado da porta). Quando a câmera
      olhava para o campo, o lugar dele ficava à vista.
    - Com o jogador parado ali, a volta trava nas duas direções.
  - Correção: só o lugar precisa estar fora da vista. A pessoa já está invisível, e a volta a põe direto no lugar dela.
- **Rodada 3** em `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/rodada3/`:
  - `patch_volta.py`: troca 1 linha, com conferência de que a linha é a esperada.
  - Também `aplicar.sh`, `prova.sh` e `ORDEM.txt`; o `aplicar.sh` grava a cópia de antes em `antes/`.
  - Compilei fora do Unity: 0 erros.
  - A prova é `tools/ue/rs/t15_prova3.cs`, igual à prova2, com saída em `rodada3/`.
  - Esperado: "fora: parados" perto de 0 no "DIA 10h de volta".

## Fase E (08:37) — veredito: NOITE = PROVADO NO PLAY · VOLTA DE MANHÃ = FALHOU NA PROVA (causa = ponto da prova, código certo) → prova5 pronta
Prova3 08:58–09:03 (`rodada3/prova3.txt`, fotos `rodada3/fotos/t15r3_*.png`), sem diálogo, missão da campanha LIGADA (EmMissao=True, Bloqueado=True,
Congelado=False — o estado do save do Eduardo). RecolherNoite.cs da rodada3 confirmado em Assets (idêntico a `rodada3/RecolherNoite.cs`).
- Noite (pedido do Eduardo): Campão r110 m — dia **20**, 23h sem recolher **25**, +33 s **16**, +93 s **7**, depois **2** (Empinador_Laura 2 e
  Empinador_Lívia); na cidade saíram 107 empinadores e 50 parados, 12 cães nos lugares vazios. Foto `rodada3/fotos/t15r3_4_noite_depois.png`:
  campo vazio, 1 criança e 1 cão. Antes: `t15r3_2_noite_antes.png` cheio. PROVADO.
- Manhã: 7h (fração 0,50) GENTE 6, fora 49 empinadores/30 parados (certo: metade). 10h (fração 0,00) GENTE **10** × 20 do dia, fora 1 empinador
  e **4 parados** — de novo os 4 da família do **Piquenique_3** (Pai/Mãe/Filho/Filha no piquenique 3 não estão na lista das 10h). Foto
  `t15r3_6_dia_volta.png`: molecada de volta empinando, piquenique 3 vazio. Critério "fora: parados ≈ 0" NÃO cumprido.
- Causa: o lugar do Piquenique_3 é (742,9; 53,4) (ReeloCity.unity, objeto Piquenique_3 em PracaDoVento). O jogador da prova fica em (735; 36):
  o lugar fica a 17–22 m da câmera olhando para qualquer lado, dentro dos 25 m de `distanciaSumir`; `GTA4/Populacao/ZonasCidade.cs:100`
  (`VistaCamera.Escondido`) devolve false perto de 25 m, então `RecolherNoite.cs:239` nunca deixa voltar enquanto o jogador está ali.
  A rodada3 tirou a outra trava certa; o que sobrou é a regra "ninguém aparece a menos de 25 m", que é a pedida. No jogo, quando o jogador
  sai de perto eles voltam; a prova só virava a câmera, sem sair do lugar.
- Rodada5 (SÓ prova, nada a aplicar): `tools/ue/rs/t15_prova5.cs` (= prova3 + às 7h e às 10h, enquanto a câmera olha para fora, o jogador vai a
  (705; 36), a ~40 m do piquenique, e volta ao ponto de ver antes de contar; lista cada parado ainda fora com estado, distância do lugar à
  câmera e escondido?). Compila fora do Unity: 0 erros. `rodada5/prova.sh`, `rodada5/ORDEM.txt`, saída `rodada5/prova5.txt`, fotos `rodada5/fotos/t15r5_*`.
- DECISÃO DO EDUARDO (opcional): se ele quiser ver a família voltar mesmo parado a menos de 25 m do lugar, ela tem que chegar ANDANDO
  de fora da vista e sentar (a cadeira/toalha também teriam que aparecer na frente dele). Hoje volta só sem ninguém olhando de perto.

## Fase F (12:27) — veredito: PROVADO NO PLAY (noite + volta de manhã)
Prova5 12:42–12:47 (`rodada5/prova5.txt`, cópia em `faseF/t15_npcs_noite_rodada5.txt`), missão da campanha LIGADA (EmMissao=True, Bloqueado=True,
Congelado=False — o estado do save do Eduardo), RecolherNoite LIGADO. Campão r110 m (gente):
- Noite 23h depois: **1** (Empinador_Laura 2) — critério ≤ 2 cumprido; na cidade saíram 106 empinadores e 48 parados, 12 cães nos lugares vazios,
  1 bicho no Campão. Foto `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t15_npcs_noite\rodada5\fotos\t15r5_4_noite_depois.png`: campo vazio à noite.
- 7h (fração 0,50): GENTE **7**, fora 51 empinadores/22 parados (metade voltando, fora da vista). Foto `t15r5_5_manha_7h.png`: molecada empinando.
- 10h de volta (fração 0,00): GENTE **16**, fora **0 empinadores, 0 parados, 0 cães**; "parados fora (10h de volta, no ponto de ver): 0".
  A família do Piquenique_3 voltou (Pai, Mãe, Filho e Filha no piquenique 3 na lista das 10h) depois que o jogador saiu de perto (705; 36).
  Foto `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t15_npcs_noite\rodada5\fotos\t15r5_6_dia_volta.png`: Campão cheio de novo, ~20 linhas de pipa.
- Observação: o "dia 1" do começo não serve de comparação (a prova abriu às 19h33 e pulou para 10h antes da população nascer); a comparação
  válida de dia continua a da Fase E (dia 20) × volta 16 + os que estão fora do raio de 110 m.
- Obs. fora do tópico: a câmera estava em PRIMEIRA pessoa no Play inteiro (não afeta a contagem) e o retrato do HUD aparece vazio nas 6 fotos.
Nada a aplicar. Sem rodada6.
