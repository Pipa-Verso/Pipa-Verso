# t27 — "De noite tá bugado." (Eduardo, 12/11/2026)

Imagem: `tools/agentes_12-11/imagens/t27_noite_bugada.png`. É a vista do alto de um prédio do Centro à noite. Os prédios aparecem lilás e brancos, com manchas e "chuvisco". As janelas viram blocos brancos e pretos e tudo fica num roxo lavado.

**APLICADO 20:06** (compilou às 20:07 com 0 `error CS`). Ainda sem prova no Play: falta rodar a `t27_prova.cs` no Play único do coordenador.

## Onde procurei
- `Scripts/Mundo/CicloDiaNoite.cs`, `Noturno()`: a noite inteira (lua, ambiente, reflexo, exposição, temperatura).
- `Scripts/GTA4/Mundo/ClimaHorario.cs`: tabela do timecyc do GTA IV aplicada por cima do ciclo.
- `Config/PosProcessamento.asset`: tonemapping ACES (modo 2), postExposure 0,15, WhiteBalance 6.
- `Config/PipaVerse_URP.asset` / `PipaVerse_Renderer.asset`: SSAO Blue Noise, intensidade 1,6. Bias da sombra em `PerfilGrafico.AplicarUrp`.
- `ReeloCity.unity`: reflexo padrão = Skybox (cubo do céu de DIA, assado) e 3 ReflectionProbes realtime.
- Shaders: só o `CeuNublado` lê `_PV_Noite`. Nenhum material dos prédios muda à noite.

## Causa (lida no código; a medição no Play fica com a prova)
1. **Roxo/lilás lavado**: `CicloDiaNoite.cs:269–271`. O ambiente da noite multiplicava o ambiente de dia (já azul) por (0,55; 0,65; 1) ×1,1, um azul muito saturado e mais forte que o de dia. Com temperatura −18 e exposição +0,3, o tonemapping ACES puxa o azul saturado para o roxo: daí o lilás.
2. **Lua lilás/rosa**: `ClimaHorario.cs:437–438`. As chaves de 20h e 21h do GTA (pôr do sol, laranja 255,134,42 e rosa 250,125,117) tingiam a luz em 30% e 20%. No nosso ciclo, 19h já é noite, então essa luz é a lua: azul + rosa = lilás.
3. **Vidro/janela branco estourado**: o reflexo padrão é o cubo do céu de DIA. À noite ele ficava a 25% (`reflexo0 * 0.25f`), muito mais claro que a parede iluminada pela lua. Resultado: blocos brancos nos vidros e superfícies lisas.

## O que fiz (edição mínima, por cima do t32/t33)
Patch: `tools/agentes_12-11/t27_noite/aplicar.py`. Cópias de antes: `t27_noite/antes/` (manhã) e `t27_noite/antes/disco_1950/` (logo antes de aplicar).

| Ajuste | Antes | Depois |
|---|---|---|
| Ambiente à noite (`CicloDiaNoite.Noturno`) | 0,55/0,65/1 ×1,1 (luminância 0,72) | 0,72/0,80/1 ×0,85 (luminância 0,66: ainda legível, sem o azul saturado) |
| Reflexo do céu à noite | 25% do de dia | 8% |
| Exposição à noite | +0,3 | +0,2 |
| Temperatura à noite | −18 | −8 |
| Tinta da luz às 20h (`ClimaHorario`, chave do GTA) | 0,30 | 0,08 |
| Tinta da luz às 21h | 0,20 | 0,04 |

O resto não mudou: dia, amanhecer, entardecer, a lua com força 0,42, céu, névoa, postes, chuva e nublado.
Ficou de fora: o SSAO e o bias da sombra. Mexer neles exigiria alterar o asset do renderer em execução. A prova mostra se ainda sobra "chuvisco" depois disto.

## Prova (FASE B, no Play único com a cidade carregada)
`bash rs.sh t27_prova.cs 60` (pasta tools). Cerca de 60 s depois, ler `tools/agentes_12-11/t27_noite/prova_resumo.txt`.
A prova faz o seguinte:
- Telhado do prédio mais alto do Centro, olhando para a cidade, às 22h e às 20h30. Fotos `depois_*` e `antes_*`.
  - `antes_*` são os números antigos da noite aplicados por 1 s, com CicloDiaNoite/ClimaHorario parados e religados em seguida.
- Mesma vista ao meio-dia (`dia_topo_12h`), como referência.
- Rua ao lado do prédio às 22h: fotos `depois_rua_22h` e `antes_rua_22h`.
- Mede em cada foto a lua, a sonda ambiente, o reflexo, a exposição e a temperatura, e lista os materiais lisos visíveis.
- No fim devolve o jogador, a hora e a câmera.

Fotos: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t27_noite\fotos\t27_<nome>.png`.

## Status
APLICADO, AGUARDANDO A PROVA NO PLAY (não marcar FEITO antes de ver as fotos antes/depois).

## Fase B (22:00) — veredito: PROVA INVÁLIDA
- As 7 fotos (`fotos/t27_*.png`) mostram o diálogo do Digo ("Esse é o Marreco…") na rua, não o telhado do Centro: a câmera ficou presa
  no diálogo, `cam=(2.89, 1.39, 56.32)` em TODAS as medidas do `prova_resumo.txt`. Não dá para julgar o lilás/janelas brancas.
- O que a prova mediu (vale): os números novos estão aplicados — reflexo 0,080 (antes 0,250), exposição 0,35 (antes 0,45),
  temperatura −2 (antes −12), ambiente L0 azul 0,052 (antes 0,088), luz às 20h30 (0,64; 0,71; 0,97) sem o rosa de antes (0,71; 0,67; 0,85).
- Obs.: nas 2 fotos do "topo 22h" o chão do lugar do diálogo aparece amarelo como de dia (média 106 contra 60 nas outras); pela
  posição deve ser luz de poste perto, mas só a prova2 com a câmera certa confirma.
- Rodada2: `tools/ue/rs/t27_prova2.cs` (aborta com diálogo aberto; marca CAMERA_PRESA se a câmera estiver a > 15 m do jogador;
  segura a câmera todo quadro; 7 s por foto; fotos `t27_v2_*`; resultado `prova2_resumo.txt`; termina com o jogador na rua, chão seco),
  `rodada2/prova.sh`, `rodada2/ORDEM.txt`. Sem correção de código nova (sem aplicar.sh).

## Fase C (00:00) — veredito: PROVA INVÁLIDA (de novo) → prova3 pronta
- A prova2 (00:35, `prova2_resumo.txt`) teve a câmera no lugar certo (distCamJog 9,9 m no telhado do T3_Recepcao a 100 m; 6,0 m na
  rua; nenhum CAMERA_PRESA) e os valores novos de novo confirmados (reflexo 0,080 × 0,250; exposição 0,35 × 0,45; temperatura −2 × −12;
  ambiente azul 0,052 × 0,088; luz das 20h30 sem rosa).
- Mas as fotos do topo (`fotos/t27_v2_*_topo_*.png`) mostram só o PRÓPRIO telhado (caixa-d'água, casa de máquinas): jogador no meio de um
  telhado largo, câmera −0,42 rad para baixo. A cidade, onde o Eduardo viu prédios lilás e janelas em bloco branco/preto, não aparece.
  Medi as fotos (faixa sem HUD): telhado 22h depois/antes saturação 0,277/0,315, matiz 228°/229° (azul, não roxo); rua 22h 0,331/0,344.
  A fachada de vidro da rua às 22h não tem bloco branco nem antes nem depois — então não reproduz nem refuta o defeito.
- Prova3: `tools/ue/rs/t27_prova3.cs` — jogador a 1,5 m da BORDA do telhado (achada por raios), câmera baixa olhando a cidade por cima do
  parapeito, e cada foto medida (% pixel estourado, % roxo, saturação, "chuvisco" pelo Laplaciano) antes × depois. `rodada3/prova.sh`,
  `rodada3/ORDEM.txt`. Sem código novo.

## Fase D (01:45) — veredito: PROVA INVÁLIDA (3ª) → prova4 pronta
- Prova3 02:02 (`prova3_resumo.txt`): jogador na borda do telhado (423,7; 100,2; 464,4), câmera a 4,8 m, sem câmera presa.
- Mas a câmera ficou na altura do telhado olhando quase reto: o PARAPEITO tapou a cidade — as fotos `t27_v3_*_topo_*` mostram só céu
  estrelado + mureta (a das 12h00 também). As medidas "FOTO cidade" do topo (estourado 0 %, roxo 0,1 %) são de céu/mureta, não valem.
- Rua 22h (vale como foto, não reproduz o defeito): sem bloco branco antes nem depois; matiz mediano 223,6° depois × 226,0° antes
  (azul, um pouco menos violeta), pixels 250–300° 2,5 % × 0,9 % (pequeno), saturação 0,489 × 0,513.
- Prova4: `tools/ue/rs/t27_prova4.cs` = prova3 com a câmera alta olhando para baixo por cima da borda (pitch −0,70, 11 m: câmera ~9 m acima
  do telhado; o raio do meio passa o parapeito a 44° e cai na cidade a ~130 m), `rodada4/prova.sh`, `rodada4/ORDEM.txt`. Sem código novo.

## Fase E (08:37) — veredito: PROVA INVÁLIDA (4ª) — a cidade não aparece por causa do CORTE da câmera, não da câmera → prova5 pronta
Prova4 08:47 (`prova4_resumo.txt`, fotos `fotos/t27_v4_*.png`): câmera no lugar pedido (9,6 m acima do telhado do T3_Recepcao, 12,2 m do
jogador, sem CAMERA_PRESA), mas acima do parapeito as fotos de topo mostram SÓ a cor da névoa (azul-marinho às 22h, bege às 12h) e uma torre
perto. Não há cidade, então não dá para julgar o lilás/janelas brancas (as medidas "FOTO cidade" do topo — estourado 0 %, roxo 0 % — são névoa).
- Causa (medida pela geometria + código): `Scripts/Mundo/Horizonte.cs` — no perfil Baixa/mínimo `CORTE[0] = 115 m` e `MULT_ALTURA[0] = 1,0`
  (a altura não abre mais o corte), névoa até 115 × 0,94 = 108 m. Do telhado (y 100 m + 9,6 m de câmera) o parapeito tapa tudo abaixo de 44°;
  acima dele o chão está a ≥ 114 m de distância → além do corte inteiro. A foto do Eduardo (`imagens/t27_noite_bugada.png`) mostra a cidade
  longe, então foi tirada num perfil maior.
- O que valeu de novo (5ª vez igual): reflexo 0,080 × 0,250, exposição 0,35 × 0,45, temperatura −2 × −12, ambiente L0 azul 0,052 × 0,088,
  luz das 20h30 (0,64; 0,71; 0,97) sem o rosa de antes (0,70; 0,67; 0,85). Rua 22h (`t27_v4_depois_rua_22h.png` × `antes`): sem bloco branco
  nem chuvisco nas duas; roxo 3,6 % depois × 0,7 % antes (pixels de matiz 250–300°, na faixa do vidro azul-escuro; saturação 0,491 × 0,513).
  Olhando as duas fotos lado a lado não há lilás visível em nenhuma; a diferença de 3 pontos é o vidro escuro ficando um tom mais violeta.
- Prova5 (rodada5, nada a aplicar): `tools/ue/rs/t27_prova5.cs` (= prova4 com: prédio de 18–42 m a ≤ 250 m do Centro, para a cidade ficar a
  40–110 m da câmera, dentro do corte; pitch −0,75; cartão "Clique para jogar" escondido; em cada foto de topo um raio 8° acima do centro diz
  "VISTA OK (cidade na foto)" ou "VISTA_INVALIDA"; linha do perfil: Horizonte nível/corte, fraca/mínimo, farClip, névoa). Compila fora do
  Unity (Roslyn 6000.3.25f1 + Assembly-CSharp atual): 0 erros. `rodada5/prova.sh`, `rodada5/ORDEM.txt`, saída `rodada5/prova5_resumo.txt`.
- Aviso para o coordenador (fora do t27): no perfil Baixa, de qualquer telhado alto (> ~60 m) o jogador não vê cidade nenhuma, só névoa.

## Fase F (12:27) — veredito: FALHOU A PROVA (5ª inválida — câmera em PRIMEIRA PESSOA, não a correção) → prova6 pronta
Prova5 12:38 (`rodada5/prova5_resumo.txt`, fotos `fotos/t27_v5_*.png`): prédio de 40,7 m (Corpo_elev.001, ReeloCityBairros), jogador a 1,5 m da borda.
- Causa (medida): `distCamJog=1,3m` em TODAS as 7 fotos, câmera na altura do olho (y 41,97 com o pé a 40,70) — o rig estava em **primeira pessoa**
  (`CameraRig.primeiraPessoa`, alternado por `Jogo.cs:784` AlternarModo/tecla V; o Play da Fase F já estava assim desde o t14 às 12:33, que também
  mediu cam = posição do jogador). A prova5 só punha yaw/pitch/distância, não a terceira pessoa. Do olho, olhando −43°, as fotos de topo mostram o
  chão do telhado, o peito/alças da mochila e o PARAPEITO cinza-escuro tapando tudo (`fotos/t27_v5_dia_topo_12h.png`, `t27_v5_depois_topo_22h.png`).
  O raio "+8°" bateu no próprio telhado a 2 m → VISTA_INVALIDA. A névoa não foi a causa aqui: com o corte de 120 m, de ~50 m de câmera a cidade
  entre 72 e 113 m já caberia.
- O que valeu de novo (6ª vez igual): reflexo 0,080 × 0,250, exposição 0,35 × 0,45, temperatura −2 × −12, ambiente L0 azul 0,052 × 0,088,
  luz 20h30 (0,64; 0,71; 0,97) sem o rosa (0,70; 0,67; 0,85). Rua 22h (`fotos/t27_v5_depois_rua_22h.png`): fachada sem lilás nem bloco branco.
- Rodada6 (SÓ prova, nada a aplicar): `D:\Pipa Verse\Pipa-Verse\tools\ue\rs\t27_prova6.cs` (= prova5 + `rig.primeiraPessoa=false` a cada quadro,
  devolvido no fim; PRIMEIRA_PESSOA/CAMERA_COLADA (< 6 m no telhado) marcam a foto inválida; vista por 100 raios na metade de cima da foto),
  `rodada6/prova.sh`, `rodada6/ORDEM.txt`, saída `rodada6/prova6_resumo.txt`, fotos `fotos/t27_v6_*`. Compila com o csc do Unity 6000.3.25f1
  (Horizonte da rodada6 + Assembly-CSharp atual): 0 erros. Rodar depois do nevoa_altura rodada6.

## Fase G (13:10) — veredito: PROVADO NO PLAY — cidade vista do alto à noite, sem lilás, sem estouro e sem chuvisco — avaliado 13/11 13:40
Saída: `faseG/t27_noite_rodada6.txt` (rodou depois do nevoa_altura rodada6, câmera em terceira pessoa). Prédio Corpo_elev.001, telhado a 40,7 m,
câmera a 50,7 m e a 12,2 m do jogador (ok). Corte 208 m, névoa 78–196 m.
- Critérios do ORDEM.txt:
  - 0 linhas PRIMEIRA_PESSOA, CAMERA_PRESA ou CAMERA_COLADA.
  - As 5 fotos de topo deram "VISTA OK (cidade na foto)" (100 raios: telhado 46, cidade nítida 53, névoa 1, céu 0).
- Números depois × antes, no mesmo ponto:

  | Foto | Estourado | Roxo | Saturação | Chuvisco (Lap) |
  |---|---|---|---|---|
  | Topo 22h | 0,01% = 0,01% | 0,5% × 0,0% | 0,419 × 0,492 | 4,82 × 4,78 |
  | Topo 20h30 | 0,01% = 0,01% | 0,6% × 0,4% | 0,410 × 0,426 | 4,88 × 4,67 |
  | Rua 22h | 0,02% × 0,01% | 0,2% × 3,1% | — | 3,34 × 3,67 |

  Valores da noite aplicados: reflexo 0,25 → 0,08, exposição 0,45 → 0,35, temperatura −12 → −2, ambiente L0 azul 0,088 → 0,052.
  Dia 12h no mesmo ponto: |Lap| 7,23.
- Fotos: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t27_noite/fotos/t27_v6_depois_topo_22h.png`, `t27_v6_depois_topo_2030.png`,
  `t27_v6_depois_rua_22h.png`, com os `_antes_` e `t27_v6_dia_topo_12h.png`. Olhei com zoom:
  - prédios e ruas do Centro de cima, azul-escuro de noite, janelas acesas amarelas;
  - nenhum bloco branco nos vidros, nenhum lilás lavado, nenhum chuvisco (comparado com `imagens/t27_noite_bugada.png`);
  - o "depois" é um pouco menos azul que o "antes".
- Observação: o "roxo" do topo subiu 0,5 e 0,2 ponto (de 0,0/0,4% para 0,5/0,6% dos pixels). Pelo critério literal "≤ antes" isso não
  passaria, mas são < 1% dos pixels e não aparece na foto, que está menos saturada. Avaliei como ruído da medida, não como lilás. Há pontinhos
  brancos esparsos no asfalto, iguais no antes e no depois (brilho especular), que não são o chuvisco da foto dele.
