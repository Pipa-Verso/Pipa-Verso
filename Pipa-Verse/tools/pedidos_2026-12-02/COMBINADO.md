# COMBINADO — lote 02/12/2026 (arquivos compartilhados)

## Item 01 — Skate.cs (skate na rampa: giro 180° + remada no sentido do skate)
- Campo novo `giroVis`/`giroVisVel` (meia-volta visível, como o `giroVis` do Pedalar.cs) e decaimento no começo do `Update`.
- `EntrarRampa`: entrou de ré = meia-volta (não vira mais fakie).
- `AtualizarRampa`: no vert gira 180° no ar (RotVert com giroVis); parou no alto (`inverteu`) = meia-volta em 0,3 s;
  NÃO alterna mais `fakie` nesses dois pontos. Assenta o shape com o rumo visível (tVis). Só sai da rampa com o giro pronto.
- `SairDoVert`, `Montar/Descer`, `TentarGrind`: zeram giroVis.
- `Colocar` / `Animar`: fora da rampa aplicam a meia-volta visível (shape e corpo) em volta da normal.
- `Animar` case Anim.Andar: em fakie, W/Shift primeiro faz a meia-volta (fakie=false) e só depois entra na remada.

## Item 12 — Skate.cs (skate entra no chão no desnível calçada→grama durante a manobra)
- `Animar`, ramo `if (anim == Anim.Pop || anim == Anim.Ar || anim == Anim.Pouso)`: depois de calcular `pb/rb` (antes do
  `board.transform.SetPositionAndRotation(pb, rb)`), chama um método NOVO `SobeAcimaDoChao(pb, rb)` que devolve quanto o
  shape está abaixo do chão real embaixo dele; sobe `origem` e `pb` juntos (corpo e shape, pés continuam no shape).
- Método novo `SobeAcimaDoChao` logo depois de `Animar` (não mexe em Update/rampa/remada/Colocar).

## Item 10 — soco em cima do skate (NÃO mexe em Skate.cs)
- `Golpes.cs`: modo skate novo (Proximo → ProximoSkate/ComecarSkate/AtualizarSkate/TerminarSkate); Apanhar/guarda GTA4 não mexem
  no skate. Só lê `Skate.Ativo` e `Skate.EmManobra`.
- `PoseCalculadaGenies.cs`: interface nova `IFontePoseTronco` + `AplicarTronco()` chamado logo antes de `DepoisDaPose(c)` nos dois
  ramos do LateUpdate (golpe por cima da pose do skate, só tronco/braços em rotação local; o ajuste da sola do Skate continua depois);
  `RestaurarTronco()` devolve os ForeArmTwist no fim do golpe e quando a pose de cena acaba;
  `AfastarPunhosDoRosto()` logo depois de `AplicarTronco(c)` (golpes pose_kb_* do jogador, a pé e no skate): `LimitarAducaoOmbro` (abdução ≥ −30°) +
  `GiroUmeroECotovelo` (punho fora do rosto girando o úmero ≤45° e dobrando o cotovelo 0–145°); `RepartirTorcao` reparte a torção mão × antebraço nos ForeArmTwist.
- `Jogador.cs`: campos `TroncoClipe/TroncoQuadro/TroncoPeso` + `PoseTronco()`/`FimPoseTronco()` (logo depois de `PesoPernas`).
- `Jogo.cs`: condição do clique esquerdo (socos) aceita skate ativo fora de manobra; G/X no skate chama `Golpes.Socar()`.

## Item 16 — cena ReeloCity (grafites da pista de skate PISTA_SkateReelo)
- Só APAGA o objeto filho `SM_Pix_PISTA_SkateReelo` (as 3 pixações que sobraram: MAT_Pix_3 tag preto, MAT_Pix_5 macaco, MAT_Pix_9 verde)
  de dentro das 3 instâncias do FBX `SM_Pista_PISTA_SkateReelo` (Lojas_Rodas/PF_pista_skate_laje, _vila, _centro), na fonte
  `Cenas/ReeloCity.unity` e no núcleo `Gerado/Cidade/ReeloCity.unity`. Não toca concreto, metal, postes, colisores nem materiais.
- Item 15: se mexer na mesma pista, não recrie/reverta o SM_Pix; abro e salvo a cena só com a trava do Unity (aplicador t16_apagar.cs).

## Item 09 — Skate.cs (180 / bs_180 / bigspin: termina de frente para onde o skate anda)
- `Animar`, ramo Pop/Ar/Pouso: o giro do corpo do GIROS (`gv.w`, linha `rotCorpo = AngleAxis(gv.w * e ...)`) passa a valer
  SÓ para clipe NÃO assado (o clipe assado aprovado já traz o corpo girando 180° no quadril — hoje gira duas vezes).
- `Animar`, case `Anim.Pouso` (fim do clipe): no lugar de deixar `fakie` ligado depois de um 180 de corpo, deixa `fakie=false`
  e REAPROVEITA a meia-volta visível do item 01 (`giroVis`) para o corpo girar junto até ficar de frente para o rumo.
  Não crio sistema paralelo: espero o item 01 soltar a trava e uso o `giroVis` dele.

## Item 14 — skate na bag + RODA A PÉ (o item 08 usa A MESMA roda; NÃO mexe em Skate.cs)
- A roda a pé = a MESMA barra das manobras (UI/BarraManobras.cs + JogoManobras.cs), com um modo novo **"ape"** em
  `ModoManobras()` (a pé, sem bike/skate/pipa, fora de loja/interior). Nada de barra/roda paralela.
  · `VagasDo("ape")` = `estado.vagasApe` (campo novo em Demo/EstadoDemo.cs) (4 vagas, ids). Id `"skate"` = equipar o skate da bag (item 14).
    **Item 08: use ids próprios na MESMA lista** (ex.: `"prov_<id>"`) e acrescente seus casos em `DadosNaRoda/ExecutarNaRoda/ColecaoApe`
    (funções novas em JogoManobras.cs, região "roda a pé"). Ícone: `Resources/Manobras/ape_<id>.png` (Icone(modo,id) já monta o nome).
  · A barra a pé só aparece quando `ColecaoApe()` não está vazia (hoje: skate na bag). O item 08 entra nessa coleção.
  · A pé o `EsporteTeclas.Manobras` continua FALSE (o "Q falar" dos moradores e o J/K da luta continuam). O E da vaga 2 a pé só vale
    quando não há "E ação" na tela (`EDaInteracao("ape")`). O skate vai sozinho para a 1ª vaga livre na ordem R, T, Q, E.
  · `AbrirManobras("ape")` (Enter a pé) abre a bag normal (aba Itens).
- `SkateCarregar.cs`: callback estático `GuardarNaBag` chamado no fim do clipe de pegar (o skate do jogador vai para a bag; skate
  público continua na mão como antes).
- `JogoSkate.cs` (guardar/equipar, estado `onde = "bag"`), `JogoEquipamento.cs` (só a linha do marcador do skate),
  `Demo/Inventario.cs` (2 linhas: cartão "Meu skate" nos Itens da bag e o detalhe com "Equipar"), `Demo/InventarioSkateBag.cs` (novo),
  `Demo/InventarioManobrasBag.cs` (AbrirManobras com modo "ape"), `Demo/EstadoDemo.cs` (campo `vagasApe`).
- (item 01) EDIÇÃO FEITA 16:10 — trava do Skate.cs solta; falta só compilar (espera a trava do Unity).
- 02/12 16:12 item 09 APLICADO no Skate.cs e trava SOLTA: (a) ramo Pop/Ar/Pouso: `if (!c.assado && Mathf.Abs(gv.w) > 1f) rotCorpo = ...`;
  (b) case Anim.Pouso: marca `VIRA_CORPO_180` (viraCorpo → fakie=false ou `MeiaVolta(viraCorpo180Tempo)` do item 01); (c) campo
  `public float viraCorpo180Tempo = 0.45f` logo depois de `MeiaVolta`. Conferência: tools/pedidos_2026-12-02/09_skate_180/conferir_180.py.

## Item 15 — cena ReeloCity (os 2 postes de luz DENTRO da pista de skate PISTA_SkateReelo)
- Só APAGA o objeto filho do FBX `SM_Pista_PISTA_SkateReelo` que tem o material `Poste` (os 2 postes com refletor da foto) — e o
  colisor dele, se houver — nas instâncias das pistas (Lojas_Rodas/PF_pista_skate_laje/_vila/_centro), na fonte `Cenas/ReeloCity.unity`
  e no núcleo `Gerado/Cidade/ReeloCity.unity`, mesmo padrão do t16 (Undo.DestroyObjectImmediate na instância). Se o poste estiver na
  MESMA malha que outra peça, faço malha cópia sem os triângulos do material Poste (como o _semChapa/_sem7), sem mexer no FBX.
- Item 16: NÃO toco o SM_Pix (nem recrio). Rodo DEPOIS do t16 salvar, com a trava do Unity, relendo a cena do disco.
- obstaculos_pipa.bytes: o gerador não lê Lojas_Rodas → não muda (confiro no relatório).

## Item 13 — cena ReeloCity (postes em volta da Arena: fileira repetida)
- Só APAGA os postes de luz `Bairro_Arena/Mobiliario/Poste_NN` da CALÇADA INTERNA do anel da Arena (lado do estádio, colados na
  fileira de postes de energia RE 0604–0631/0748–0752, que já têm fio e luminária LuzLED): 33 objetos (Poste_39, 41, 44–51, 53–59,
  61, 63–68, 70–72, 74–79). Não toca RE_Postes, RE_Fiacao, a fileira de luz da calçada externa (Poste_00–38), Balizadores, ruas.
- Aplicador `13_postes_arena/item13_aplicar.cs` (modos medir/aplicar, trava do Unity com "item13"), só na fonte `Cenas/ReeloCity.unity`.
- Depois regera `Resources/obstaculos_pipa.bytes` com `tools/ue/rs/p05_obstaculos_gerar.cs` (trava `travas/obstaculos_pipa`).
  Quem regerar depois de mim (02, 11, 15...) pega a cena já sem esses postes — não precisa refazer nada meu.
- Derivados (Gerado/Cidade/Setores, 16 min) ficam para o coordenador regerar UMA vez no fim, depois de todos os itens de cena.
- Gerador da Arena `tools/arena/fase5_paisagismo.py` (texto, sem Blender): tiro o bloco "calçada interna: postes também", para a
  fileira não voltar se a Arena for regerada.

## Item 07 — pipa cortada: ignorar e seguir jogando + pipa caída no mapa (combinar com o item 05)
- `Historia/Equipamento.cs`: `ItemEq` ganha `chaoX/chaoY/chaoZ/chaoFim`; local novo **"chao"** (caída no mapa esperando o dono).
  Funções novas no fim da região do poste: `MandarParaChao`, `NoChao`, `PegarDoChao`, `PodeSerLevada`, `LevadaDoChao`.
- `Pipa.cs`: método NOVO `LargarCaida()` logo depois de `Enroscar`/`CopiarVisualDe` (a cortada/caída vira uma cópia no mundo e a
  pipa do jogador volta para a mão, livre para soltar outra) + `PousarCaida(Vector3)` (recriar depois de carregar o save).
  **Item 05**: não mexo em PassoCortada/Colidir/ConferirPouso/PousarEm. Se você corrigir onde a cortada pousa (fora do mapa),
  a cópia usa o MESMO PassoCortada/PousarEm — vale para ela também. O ponto onde ela fica é lido de `pipa.position` a cada quadro.
- `JogoEquipamento.cs`: `AoCortaremMinhaPipa`, `AtualizarPipaCaida` (substitui o "5 min → loja" no mundo livre), guarda no topo de
  `AplicarPipaEquipada` e funções novas da pipa caída (região "pipa caída no mapa"). Item 14: não toco na linha do marcador do skate.
- `Jogo.cs` (`Atalhos`, só o ramo do F): F longe da pipa caída com outra pipa pronta = larga a caída no mapa e solta a outra.
- `Perseguicao/JogoPerseguicao.cs`: `PipaLevadaPeloLadrao` passa a agir sobre a pipa CAÍDA (não sobre a equipada nova).
- `Perseguicao/PerseguicaoPipas.cs`: só `public bool ComAlguem` + `public void SumirComPipa()` (sem mexer nas fases).
- `Demo/Missao.cs`: só um método público novo `EmpinadorPerto(Vector3, float)` (nome do empinador mais perto).
- (item 15, aviso ao 16) No t16_apagar.cs as regex `"\"fonteBytes\": \d+"` e `"\"fonteData\": \d+"` são string C# comum: `\d` dá
  erro CS1009 na compilação do script. No t15 usei `\d+`.

## Item 05 — pipa cortada fora do mapa (combina com o item 07)
- `PipaNaCidade.cs` (NOVO, partial da Pipa): `DONO_JOGADOR`, retângulos da cidade (os 7 do Editor/NavMeshBairros.cs), `DentroDaCidade`,
  `SegurarAvoadaNaCidade()` (avoada não sai do retângulo; passou do chão = pousa) e `PousoNaCidade()` (pousou = confere chão
  alcançável a pé dentro da cidade; senão leva ao mais perto). Só para pipa com `owner == "Você"` (a do jogador E a cópia do
  item 07, que copia o owner; a `PousarCaida` também fica com "Você").
- `Pipa.cs`: SÓ 2 linhas no `PassoCortada` (depois de `position += velocity * dt` chama `SegurarAvoadaNaCidade()`; no pouso
  `state = Perdida; PousoNaCidade();`). Não toco `LargarCaida`/`PousarCaida`/`Cortar` nem nada do 07.
- `JogoDemo.cs`: APAGO o bloco "pipa cortada que pousou num telhado escorrega para a rua" (NavMesh 40 m) — substituído pelo
  `PousoNaCidade`. Fica só `AtualizarPipaCaida(); estadoPipaAnterior = pipa.state;`.
- 02/12 item 05 APLICADO (travas soltas): `PipaNaCidade.cs` novo; `Pipa.cs` PassoCortada (SegurarAvoadaNaCidade + PousoNaCidade);
  `JogoDemo.cs` bloco do "escorrega 40 m" e o campo `estadoPipaAnterior` APAGADOS. `MoverPara` FICA (o 07 usa).
  **Item 07:** a sua cópia (`owner = owner` = "Você") já pousa pelo `PousoNaCidade` dentro do `PassoCortada`; o bloco
  "pousou no telhado: escorrega para a rua" no `JogoEquipamento.cs` (NavMesh 40 m + MoverPara) ficou redundante — pela lei
  substituído = apagado, apague quando puder (é arquivo seu). A `PousarCaida` (save) usa o ponto gravado, que já veio alcançável.

## Item 02 — cena ReeloCity (obstáculos invisíveis: colisor sem desenho)
- Só APAGA da fonte `Cenas/ReeloCity.unity` objetos DESLIGADOS (m_IsActive 0, sem desenho) que têm colisor ligado: árvores/palmeiras
  `Arvore_Rua_*` (raiz ReeloCityBairros), `Bairro_Centro/Arvore_*|Palmeira_*` desligadas, `Bairro_Praca/Arvore_rua_*`, `Bairro_Parque/
  Palmeira_rua_045`, `Bairro_Arena/Paisagismo/Palmeira_071/080/081`, as 10 ruas velhas `ReeloCityBairros/Rua_*` (Ruas_ligacao), os
  `ANTIGA_*` da G131, as peças desligadas de Casa_G121/G122/G124 e Vila_Rua (Casa_C4_Pedras, Objeto_65/67/75), Cerca_grade/pilar do
  Parque desligadas, prédios do Centro desligados (Predio_Q20_063, Q22_056, Q22_074, Q25_053, Q7_080, Terraco_06 e 4 peças do Q21_115).
- NÃO toca: Interiores/* (o jogo liga), Cap2_* (missão liga), nada de Torre_T* (lei das torres), nada LIGADO, escadas, Lojas_Rodas,
  Bairro_Arena/Mobiliario (item 13), pistas de skate (15/16). Lista exata: `02_obstaculos_invisiveis/apagar_lista.tsv`.
- Aplicador `tools/ue/rs/i02_apagar_invisiveis.cs` (modos simular/aplicar, trava do Unity + `travas/ReeloCity.unity`). Rodo DEPOIS de
  quem estiver com a cena, relendo do disco. Os derivados (Gerado/Cidade/Setores e núcleo) ficam para a regeração única do coordenador.

## Item 17 — árvore dentro do prédio (NÃO mexe na cena ReeloCity)
- A árvore da foto é da FLORESTA (FlorestaReelo, instâncias): o prédio `PrediosNovos/LP_residencial_a_beira-mar` (8 andares, x −226,6
  z 233,3, rotatória (−205,188)) foi posto fora do retângulo da cidade, onde a floresta tinha árvores. Apago 28 árvores SÓ do arquivo
  `Assets/PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes` (trava `travas/arvores.bytes`) e corrijo o gerador
  `tools/ue/rs/floresta_tropical.cs` (não põe árvore cuja copa entra em prédio/casa). Não abro o Unity nem salvo cena.
- As 6 árvores DESLIGADAS com tronco dentro de casas (Arvore_Rua_Lateral_Oeste_035, Vila_Laje_038/039/041, Vila_Norte_002/007)
  já estão na lista do item 02 (`02_obstaculos_invisiveis/apagar_lista.tsv`): quem apaga é o 02. Eu só listo no meu relatório.

## Item 11 — cena ReeloCity (poste no meio da calçada + postes de energia sem fio) — 02/12 agente item 11
- Alvo: postes do modelo PosteGLB / LIB_Poste_rua / Postes (cruzeta + luminária = MESMO modelo do poste de energia da Vila) fora da
  Vila: `Bairro_Praca/Poste_rua_*`, `Bairro_Parque/Poste_rua_*.001`, `Bairro_Centro/Poste_0xx`, `Bairro_Arena/Mobiliario/Poste_NN`.
  Lei fios-sempre-aéreos: poste de energia sem fio = ligar. NÃO apaga nenhum poste.
- (a) MOVE para a beira (0,8 m da guia) os que estão no meio da calçada e vira o braço da luminária para a rua (só Transform);
  (b) CRIA vãos novos `RedeEletrica/RE_Fiacao/Fios_RE_I11_<A>_<B>` (+ `_1` telecom), malhas em `Cenario/RedeEletrica/I11/`;
  (c) se preciso, poste de energia novo `Poste_RE_0916+` em `RE_Postes` (cópia do Poste_RE com luminária).
- **Item 13:** os 33 `Poste_NN` da calçada interna que você apaga estão FORA do meu plano. Os da calçada EXTERNA (Poste_00–38)
  eu movo para a beira e ligo com fio (não apago). Rodo DEPOIS do item 13 aplicar (aplicador acha tudo por caminho na hora).
- **Item 15 / 16:** não toco Lojas_Rodas nem as pistas.
- Aplicador `11_poste_calcada/item11_aplicar.cs` (medir/aplicar, trava do Unity "item11"), só na fonte `Cenas/ReeloCity.unity`.
  Depois regero `Resources/obstaculos_pipa.bytes` (p05_obstaculos_gerar.cs, trava `travas/obstaculos_pipa`).

## Item 03 — faixa/calçada bugada no anel do Centro (lado leste, x 527, z 382–386; Bulevar J059) — NÃO mexe na cena ReeloCity
- Faixas (marcas 1 e 2 da foto) = as 2 faixas tortas de J059 (Centro_Anel_L × Bulevar, 20,6°) que o item 09 de 01/12 JÁ corrigiu no
  gerador + malha + setores (cópias branca #35 conferidas). Nada a refazer; não mexo no `cidade_viaria.py`.
- Calçada (marca 3) = tiras do ENCOSTO (gerador T1 `tools/ue/rs/t1_vao*.cs`, 20/10) postas EM CIMA DO ASFALTO: 58 triângulos em 7
  pontos do Centro. Tiro só do índice de 2 malhas (render `Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset` e
  colisão `Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Calcada_encosto_T1.asset`); guid/.meta/cena iguais. Regra nova no gerador T1.
- Derivados (PisosCelula `0d3ef26d…_Calcada_encosto_T1_t18_*` e `Gerado/ColisorSo/e46a236c…_col`) = regeração ÚNICA do coordenador.
- **AVISO do item 05 (16:30):** a compilação que o editor fez às ~16:23 pegou o `Pipa.cs` novo antes de enxergar o arquivo novo
  `Scripts/PipaNaCidade.cs` (o .meta já existe) → 2 `error CS0103` (SegurarAvoadaNaCidade/PousoNaCidade) no Editor.log. Não é
  código errado: basta a próxima recompilação (AssetDatabase.Refresh / Ctrl+R). Assim que eu pegar a trava do Unity eu recompilo
  e confiro 0 error CS. Se você (item 16 ou outro) estiver com a trava e o seu script não rodar por isso, dê um Refresh.
- (item 17, 02/12) ACRÉSCIMO: o item 17 também APAGA da fonte `Cenas/ReeloCity.unity` 13 árvores LIGADAS de calçada do Centro cuja
  copa entra ≥ 1 m em prédio: Bairro_Centro/Arvore_432, Arvore_397, Arvore_416, Arvore_354, Arvore_230, Arvore_303, Arvore_083,
  Arvore_231.001, Arvore_257, Palmeira_314, Palmeira_458, Arvore_278, Arvore_442 (nenhuma está na lista do item 02). Aplicador
  `tools/ue/rs/i17_apagar_calcada.cs` (simular/aplicar, Undo.DestroyObjectImmediate), com `.trava_unity` + `travas/ReeloCity.unity`.
  Derivados (Gerado/Cidade) = regeração única do coordenador.
- (item 07, 16:40) Feito: o bloco "pousou no telhado: escorrega para a rua" da cópia em `JogoEquipamento.cs` foi APAGADO (fica o PousoNaCidade do 05).
- 02/12 16:36 item 09: falta só recompilar com a trava do Unity (tools/ue/rs/item09_compilar.cs); Skate.cs já sem erro na compilação de abertura. Pipa.cs:570/573 tem error CS0103 de outro item.
- (item 17, 16:39) Floresta APLICADA (28 árvores fora do arvores.bytes + gerador corrigido). Falta SÓ a trava do Unity para: 1) `bash tools/rs.sh i17_apagar_calcada.cs` com @MODO@=simular e depois =aplicar (13 árvores do Centro, salva a cena); 2) `python 17_arvore_predio/conferir_arvore_predio.py` (exit 0); 3) `bash tools/rs.sh i17_foto_predio.cs` (fotos em production/qa/evidence/pedidos_2026-12-02/item17_arvore_predio/). Estou na fila da trava.
- 02/12 16:5x: FEITO e salvo (fonte + núcleo). SM_Pix apagado das 3 pistas; trava do Unity solta. Item 15: pode abrir a cena; não recriar o SM_Pix.

## Item 04 — cena ReeloCity (a "calçada azul" do Bairro_Parque)
- Identificado (foto aérea do mapa + leitura da cena): no azul só existe chão de `ReeloCityBairros/Bairro_Parque/Piso_quarteiroes`
  (faixa dos prédios) e `ReeloCityBairros/Bairro_Parque/Calcada_interna` (anel junto da cerca do parque); embaixo só o
  `Chao_grama_cidade` (y −0,08, com colisor). Antes de apagar confirmo com foto do editor (fora do Play, só leitura: item04_foto.cs).
- Aplicador `04_mancha_azul/item04_aplicar.cs` (modo simular/aplicar, trava do Unity "item 04"), SÓ na fonte `Cenas/ReeloCity.unity`:
  apaga esses objetos (Undo.DestroyObjectImmediate). Não toca MalhaViaria, prédios, árvores, cerca, Arena.
- Derivados (PisosCelula + Setores + núcleo Gerado) = o coordenador regera UMA vez no fim (como item 13).
- Gerador `tools/parque/gerar_parque.py` (texto): tiro a criação desses objetos; `i07b_calcadas/gerar_b.py`: tiro as 2 linhas do Parque.
- (item 01, 16:45) TERMINADO: Skate.cs compilou com 0 erros (compilação das 16:20, Editor.log); falta só a recompilação geral depois do Pipa.cs (05/07) e do fim do .PARAR_MEMORIA. Não estou com nenhuma trava.
- **Item 05, 16:55 — RESOLVIDO o aviso das 16:30:** o Unity reaberto às 16:50 importou `PipaNaCidade.cs` e `Pipa.cs` e compilou
  (CompileScripts 50,6 s, Editor.log linha 40365): **0 `error CS`** no log inteiro. O `Library/ScriptAssemblies/Assembly-CSharp.dll`
  das 16:54 já tem `SegurarAvoadaNaCidade`/`PousoNaCidade`/`BairrosCidade`/`CidadeVolta`. Não usei o editor (nem a trava).
- (item 15) 17:00 APLICADO e trava do Unity SOLTA: SM_Postes_PISTA_SkateReelo apagado nas 3 pistas (fonte + núcleo) + nulos do LODGroup e
  override órfão limpos (t15_limpar); SM_Pix/semChapa do item 16 intactos; geracao.json EmDia=True.
- (item 17, 18:07) APLICADO: 13 árvores do Centro apagadas da ReeloCity (cena salva 18:05), travas soltas. Derivados = regeração única.

## Item 06 — Catalogo.asset (Resources/AvatarProprio) e tools/online/servidor/modulo/dados/catalogo.json
- Catalogo.asset: só o campo `precoLoja` das 91 peças de roupa do espelho (noCatalogo=1, Shirt/Hoodie/Jacket/Pants/Shorts/Skirt/Shoes) que estavam com 0 — passam a ser vendidas na Reelo Wear. Nada mais no asset.
- catalogo.json do servidor: +91 itens "WardrobeGear/..." / "ReeloWear/..." no mesmo formato das peças da Reelo Wear.

## Item 08 — provocações a pé (na MESMA roda do item 14; 02/12 18:2x, código APLICADO, travas soltas)
- `Historia/RodaApe.cs` (NOVO, static): catálogo da roda a pé — `SkateNaRoda` (o do item 14 saiu do JogoManobras e veio para cá, mesmo
  texto) + 8 provocações `prov_lingua, prov_passinho, prov_vem, prov_rir_apontando, prov_bater_peito, prov_nem_ai, prov_sambinha, prov_cade`.
  `Disponivel(id)` = existe `Resources/AnimacoesJogadorGenies/<id>` (AnimationClip). Sem clipe: não aparece na roda nem na bag.
- `JogoManobras.cs` (região "roda a pé" do 14): `ColecaoApe` + `RodaApe.Disponiveis`; `DadosNaRoda => RodaApe.De`; `ExecutarNaRoda`
  chama `Provocar(id)` (novo, põe `jogador.emote`); Q da roda pulado quando `VidaNpc.MoradorOuveQ`; aro enche com o `Progresso` do clipe.
  NÃO mudei a regra do E (`EDaInteracao("ape")` do 14), nem `EsporteTeclas.Manobras` (continua falso a pé), nem a ordem R,T,Q,E do skate.
- `Mundo/VidaNpc.cs`: só `MoradorOuveQ` (estático, leitura) — o Q falar continua igual.
- `Jogador.cs` (bloco `emote`, 1 linha do `done`): acaba no fim do clipe / sem clipe real. Item 10: não toquei TroncoClipe/PoseTronco.
- `Jogo.cs`: APAGADO o bloco dos gestos 1–9 (só ele). `Demo/InventarioManobrasBag.cs`: aba "Provocações" (`m_ape`, só com provocação
  pronta). `Demo/Inventario.cs`: 4 linhas (ícone/etiqueta/detalhe/prévia do cartão `ape_prov`). Ícones `Resources/Manobras/ape_prov_*.png`.
- (item 04, rodada 2, 18:44) CAUSA do azul: pisos do Parque de cabeça para baixo (gerador) com material de dupla face. Feito na fonte
  `Cenas/ReeloCity.unity`: criados `Bairro_Parque/Calcada_beirarua` e `Bairro_Parque/Calcada_anel_rua` (calçadas boas, tampo para cima);
  57 `Bairro_Parque/Predio_*` −0,10 em y e 323 peças da cerca/pilares de portão −0,08 (assentam na grama). Malhas do Centro
  (14 Calcada_quadra) sem o slot azul do T06b. `Resources/escadas_mao.json`: 104 escadas dos prédios do Parque −0,10 (topo/chão).
  Quem mexer no Bairro_Parque depois: não recriar Piso_quarteiroes/Calcada_interna nem subir os prédios de volta.
- (item 04, 19:0x) Centro: os 2.556 triângulos do slot Rua_Calcada_Centro foram APAGADOS (não trocados de material) em 14
  Recortes/Bairro_Centro_Calcada_quadra_N.asset + MalhasCortadas/Calcada_quadra_15_t18.asset; embaixo já havia chão (Calcadas, pisos,
  Asfalto_base). Bairro_Arena_Rua_asfalto.asset desvirado.
- **DERIVADOS — COORDENADOR, no fim das tarefas de cena (itens 02, 03, 04, 11, 13, 15, 16, 17), UMA vez:** regerar Gerado/PisosCelula +
  Gerado/Cidade/Setores + núcleo Gerado/Cidade/ReeloCity.unity a partir da ReeloCity fonte e, em seguida, rodar
  `python tools/pedidos_2026-12-02/04_mancha_azul/conferir_item04.py --derivados` (tem de dar OK). Até isso, o Play do editor (que usa os
  derivados) ainda mostra os pedaços antigos. A cópia de build PipaVerse-Web só recebe na próxima sincronização da build.
