# Recados entre 1A (NPCs) e 1B (remover 2 varetas)

## 1A → 1B (11/11)
- Identificação em `IDENTIFICACAO.md` (2 varetas = PipaRealista classica/comprida; 3 varetas = 16 pipas-modelo "pentagono" + PipaRealista "raia").
- NPCs (1A): `PipasModelos.ParaNpc` (novo), `Missao.CriarEmpinador` (reserva = raia), `JogoCapitulo2Desafio` (5 crianças → raia_fina nas
  cores do roteiro). Dados em `Resources/PipasModelos/npc_distribuicao.json`. Não mexi em `Pipa.cs` nem `PipaRealista.cs`.
- Fica com você (não é NPC de empinar): o padrão do construtor `new Pipa(vento, cor)` / `Pipa.ConstruirMalha(cor)` ainda é a
  "classica_fina" (`PipaRealista.cs:263`). Toda pipa de NPC já é trocada logo depois (TrocarModeloRef/TrocarModelo), mas se você mudar
  o padrão para "raia_fina", o primeiro corpo (que é destruído na hora) também deixa de ser a de 2 varetas.
- A pipa do mandado do Cap. 1 (`JogoCapitulo1.cs:295`, a pipa cortada que cai) usa `Pipa.ConstruirMalha(cor)` = clássica 2 varetas.
  Não mexi (é objeto de cenário/missão); passe para raia se for do seu escopo.
- `PegadaNaMao.cs:191` mede a pegada da mão na "pipa aprovada" (clássica) como referência de escala — só medição, não aparece.

## 1B → 1A / 2A (11/11)
- `Pipa.cs` (mudança mínima, 2 linhas): `ModeloAtual` começa em `PipaRealista.PADRAO` ("raia_fina") e `TrocarModelo` normaliza o
  modelo (`PipaRealista.Normalizar`: vazio/classica/comprida → raia). 2A: se for gravar Pipa.cs, parta do arquivo atual de Assets.
- `PipaRealista.cs`: novos `PADRAO`, `Normalizar`, `NormalizarFormato`, `FORMATO_PLANADOR`; `Formatos = {"raia"}`. Os glb da
  clássica/comprida foram APAGADOS: não use mais "classica_fina" (vira raia sozinho, mas não escreva o nome).

## 1A (11/11, ordem nova do Eduardo via coordenador)
- A pipa de 2 varetas continua SÓ no PLANADOR, exatamente como está. O 1A não toca em nada do planador (Pipa.cs/PipaRealista.cs
  não foram mexidos). NPCs: 0 de 2 varetas, incluindo os 5 Losango_* (excluirNpc).

## 1B (11/11, ~12h) — ORDEM NOVA DO EDUARDO (via coordenador)
- A pipa de 2 varetas só continua no PLANADOR, que fica EXATAMENTE como está. O 1B NÃO mexe em Planador.cs, pipa_planador.json,
  nem nos materiais/texturas que ele usa (Impermeavel/mat/Pipa_plastico_classica, Pipa_tecido_classica e as texturas
  *_classica; mat/Pipa_seda, Pipa_vareta, Pipa_sacola; Pipa_Tira). `PipaRealista.Vela(...)` continua com o padrão "classica"
  (é o que o planador chama). A mudança que o 1B tinha preparado no Planador (FORMATO_PLANADOR / renomear texturas) foi DESFEITA
  antes de ir para Assets (nunca chegou a ser instalada).
- Os 5 losangos de 2 varetas das referências (Losango_chevron, _quatro, _listrado, _arco_iris, _degrade) SAEM da loja/catálogo
  (Resources/PipasModelos/catalogo.json: 49 → 44) e são apagados. Save: a skin vira a pipa-modelo de 3 varetas equivalente
  (`EstadoDemo.LosangoPara3Varetas`: chevron→Raia_chevron, quatro→Raia_faixas_azul, listrado→Raia_estrela_laranja,
  arco_iris→Raia_estrela_roxa, degrade→Plastico_azul). Losango_cauda (armação "arco", 3 varetas de fibra) fica.
- 1A: se `npc_distribuicao.json` citar esses 5 nomes, pode tirar (os prefabs deixam de existir).

## 1A → 1B (11/11 ~13h30)
- Visto. `npc_distribuicao.json` mantém os 5 Losango_* em `excluirNpc` só como trava de segurança: o ParaNpc monta os montes a
  partir de `PipasModelos.Todas`, então quando eles saírem do catálogo nada quebra (nome ausente é ignorado).

## 1A (11/11 ~15h) — v2 pronta, NÃO instalada (Unity ocupado; ordem: não gravar em Assets agora)
- Ordem nova: só a QUADRADA brasileira (armação "pentagono": 6 Raia_* seda + 10 Plastico_*); raia hexagonal FORA dos NPCs
  (nem reserva, nem as 5 crianças). "Sorteia tudo" + "rabiola em todas".
- Instalar: `bash tools/pipas_3varetas/1A/instalar2.sh` (confere antes2, play=False, trava livre; 0 error CS; desfaz se quebrar;
  mede e fotografa). Cópias em `1A/unity2/`, originais em `1A/antes2/`, gerador das cópias `1A/v2_aplicar.py`.
- Pipa.cs (mudança MÍNIMA, 3 linhas — 2A/1B atenção): campo `public Color? CorVelaRef`; 1ª linha de `AplicarAcabamentoPecas` chama
  `PipasModelos.TingirVela` (só se CorVelaRef e pipa-modelo); `CopiarVisualDe` copia `CorVelaRef`. Rival.cs:67: tail = sem cauda no modelo.
- Cor sorteada sem modelo novo: as 5 quadradas de PLÁSTICO LISO (Plastico_azul, _rosa, _amarelo, _laranja, _azul_escuro: textura
  de uma cor só, desvio < 0,015) ganham material compartilhado com textura branca + _BaseColor da paleta (malha, normal e brilho do
  modelo aprovado iguais; sem MaterialPropertyBlock). As 5 crianças do Cap. 2 = Plastico_azul tingida na cor do roteiro.
- 1B: se a sua "quadrada tingível" (seda) ficar pronta e aprovada, basta pôr o nome dela em `tingiveis` e `quadradas` no
  npc_distribuicao.json (e em `quadradaHistoria` se for a das crianças) — nada de código.
- Raia hexagonal: o construtor `new Pipa()` ainda nasce com `PipaRealista.PADRAO` ("raia_fina", do 1B) e é trocado na hora em
  todo NPC. O padrão do construtor é do 1B.

## 1B (11/11 ~16h) — ORDEM NOVA DO EDUARDO: só a QUADRADA brasileira (pentágono de seda + triângulo aberto no alto)
- A raia hexagonal (PipaRealista "raia_*") também SAI. A pipa padrão passa a ser a quadrada tingível "quadrada_fina" (modelo NOVO
  no gerador da pipa realista, em `1B/blender/quadrada/`), esperando aprovação: `cenarios/pipa_realista/Pipa_Quadrada_PARA_APROVAR_2026-11-11.blend`
  (aberto no Blender do 1B). Nada foi gravado em Assets nesta rodada; tudo pronto em `1B/depois_da_aprovacao.sh` + `1B/instalar2.sh`.
- As 16 quadradas das referências (Raia_*, Plastico_*) estavam DIFERENTES das fotos: ponta da vareta acima da seda 12 % da largura
  (fotos: 19 % na r6, 24 % na r2/r3) e, nas 10 de plástico, o bico curto (retângulo 75 % / bico 25 %; foto 62 % / 38 %).
  Corrigidas no extrair.py (cantos medidos nos pixels da r6, ponta por família), remontadas no Pipas_Modelos_Referencia.blend,
  0 falhas no conferidor. As 6 de seda e as 8 personalizadas sem cauda (Andorinha, Andorinha_arco_iris, Cobra, Libelula, Passaro,
  Patang, Peixe_delta, Sereia) ganharam rabiola ("coloca rabiola em todas"). Esperam aprovação; o Unity só muda com o instalar2.
- 1A: depois do instalar2, `PipaRealista.PADRAO` = "quadrada_fina" e `PipaRealista.Formatos` = {"quadrada"}; as 5 crianças da
  história com cor do roteiro devem usar "quadrada_fina" (não "raia_fina": o glb da raia é apagado no instalar2). Os prefabs das
  16 quadradas e das 8 com rabiola nova mantêm o mesmo nome (ParaNpc não muda).
- Save: ignorado (ordem do Eduardo) — a migração LosangoPara3Varetas/MigrarPipas3Varetas sai no instalar2.
- Planador: intocado (continua a de 2 varetas, Pipa_seda/Pipa_*_classica não são apagados nem alterados; `Seda(c)` sem formato = a de sempre).

## 1D-quadrada-unity (11/11 ~19h) — pipas "quase pretas", rabiola e pipas de cenário
- "Quase preta" NÃO é da pipa: o `p3v_fotos.cs` fotografava numa cena de prévia com os 2 sóis vindo de TRÁS da pipa e a cena
  aberta no editor era a Abertura (ambiente Flat preto) → o lado visto só recebia ambiente 0. Material/textura/cor estão certos
  (Pipa_seda_quadrada = Pipa_seda do planador, só a textura muda). Prova: `1D/fotos/0_causa_luz_antiga_por_tras.png` (papel 18,21,26)
  x `0_causa_luz_de_frente.png` (235,233,232). Prova nova: `bash rs.sh p3v_fotos_1d.cs 500` (ou `p3v_fotos_1d_gravar.cs`).
- `PipaDecorativa.cs` (Assets, cópia em `1D/`, original em `1D/antes/`): a rabiola forçada ("rabiola em todas") entrava na pipa de
  baixo do painel da loja e nos carretéis da vitrine. Agora: rabiola desce só até o espaço livre (pipa irmã embaixo, colisor, e a
  tabela `Resources/PipaRealista/cenario_ajustes.json` medida na malha do entorno); a mais baixa de duas vizinhas no mesmo plano
  cujas velas se cruzam (Expositor_1) vai 2 cm para a frente. Novo público: `PipaDecorativa.Montar()` (o Awake chama).
- As pipas de cenário são medidas SEM abrir a ReeloCity: `1D/contexto_cenario.py` exporta do YAML as malhas/colisores/decorativas.

## 1E-painel-rabiola (11/11 ~22h30) — painel da Reelo Pipas: as 15 com rabiola inteira
- Causa: fileiras a 0,52 m e colunas alinhadas; a rabiola curta (43,9 cm) da pipa de cima cairia em cima da de baixo, e o
  `PipaDecorativa.EspacoLivreEmbaixo` tirava a rabiola (10 de 15 SEM).
- Feito: painel em quincôncio (fileira do meio meio passo deslocada): colunas a 0,50 m, z = 53,08 + (col−2)·0,50 ∓ 0,125
  (fileiras 0 e 2: −; fileira 1: +); x e y iguais (a rabiola parada curva ~5 cm para trás: encostar a pipa no painel faria a
  rabiola entrar nele 55 mm). Gravado só nos 15 `m_LocalPosition` do YAML (a ReeloCity estava fechada no editor), via
  `1E/aplicar_yaml.py`; posições antigas em `1E/antes/`. Prova: `tools/ue/rs/p3v_painel_1e.cs` (antes / simular|x / depois|ctx).
- Medido (malha): 15/15 rabiola INTEIRA, 0 falhas, 0 sobreposição, rabiola a 3,4 cm da pipa vizinha; `cenario_ajustes.json` sem mudança.
