# P12 — braço do JOGADOR empinando pipa — fase 1 (25/11/2026, sem Unity e sem Blender)

**Estado: nada mudou no jogo.** Nenhum arquivo de `Assets`, `ProjectSettings`, fila ou trava foi tocado. O que existe é análise,
simulação pelo disco, um medidor novo compilado a seco e os roteiros prontos. Falta a vaga no Unity (`P12_JOGADOR`, já na fila) e
a decisão/aprovação do Eduardo.

## Resumo
- **A medida "pele 33,0 mm" NÃO é pele.** É a manga do moletom do jogador (`ReeloWear_Moletom_M1_0`) dentro do tronco do próprio moletom.
- **Causa da medida errada:** o medidor só tira da conta as malhas cujo nome começa por `WardrobeGear`
  (`tools/ue/rs/p07_jogador_pele.cs:31`). No avatar do jogador cada malha se chama `<peça>_<parte>`
  (`AvatarMontado.cs:436`), e o save do Eduardo veste `ReeloWear/Moletom_M1` e `ReeloWear/Tenis_T2`. Elas entram como "pele".
- **Pele de verdade, pela simulação:** 0 vértices em 31 de 31 quadros com o recorte que o jogo faz debaixo do moletom; sem o recorte
  (roupa sem manga), 1 vértice (v1719, 12,8 mm) só nos quadros 29–30 da varredura.
- **Correção mínima da pele:** +0,5° de abdução no ombro esquerdo já zera; com a margem pedida de 2° fica **+2,5°** (arredondo a **+4°**
  só se o Play pedir). Silhueta: 3,3 mm por grau na mão e 3,2 mm por grau no cotovelo (+2,5° ≈ 8 mm; +4° = 13,3 mm e 12,7–14,0 mm).
- **O moletom não se conserta abrindo o braço:** com +40° ainda sobram 10 vértices e 13,6 mm. É defeito da peça (pesos/forma da axila),
  da mesma família do `BUG-ROUPA-NPC-AXILA` e do P11, mas em OUTRA peça (`ReeloWear_Moletom_M1`, não a `rec7sgn6`).

## 1. A medida é válida?
Não, do jeito que foi lida. Com arquivo:linha:

| O que o medidor faz | Onde | Consequência |
|---|---|---|
| Percorre todo `SkinnedMeshRenderer` ligado debaixo de `jog.transform`, menos os de nome `WardrobeGear*` | `p07_jogador_pele.cs:30-31` | `ReeloWear_Moletom_M1_0`, `ReeloWear_Tenis_T2_*`, a regata/cueca do corpo base (`AvatarBase_*_7/_8`, papel "roupa") e a mochila contam como pele |
| "Braço" = osso de maior peso com `Arm` ou `Hand` no nome, sem `Shoulder` | `:22`, `:35` | Soma os DOIS braços; "braço esquerdo" era suposição (a abdução é que é só do esquerdo, `:54-56`) |
| "Tronco" = `Spine`/`Hips`/`Chest`/`Neck`; testa braço × tronco só dentro da MESMA malha | `:23`, `:41-51` | Nunca testa pele do braço × tronco da roupa, que é o que se vê com roupa de manga |
| Testa todo vértice de braço, mesmo o que ficou sem triângulo | `:45-46` | Com o recorte da pele (`AvatarMontado.cs:636-654`) os vértices ficam e os triângulos somem |
| Grava só o total por quadro | `:57`, `:60` | O `JOG8_resumo.txt` não diz de que malha são os 69–71 vértices |

Prova de que os 33 mm são do moletom (`tools/pedidos_2026-11-23/p12_braco_jogador/medidas/sim_base.txt`): simulei a pose aprovada nas
malhas do disco com o mesmo teste. No quadro central (q15) o moletom dá **32,9 mm, 75 vértices (70 esq., 5 dir.)**; o Play deu
**32,9–33,0 mm, 69–71 vértices**. A abdução simulada é 19,5–27,1° e a do Play 20–25°. A pele, no mesmo quadro, dá 0.

O save usado (`jogador.json`, md5 `5e2f9d40…`) tem `genero: Male`, corpo `AvatarBase/recmdZ4c4ENEO817`, `ReeloWear/Moletom_M1`,
`ReeloWear/Tenis_T2`, `WardrobeGear/recnwFj2R1lC6rJhF`, `WardrobeGear/d506d6266ee70d95` e mochila `mochila_azul_laranja`.
Correção ao enunciado: o corpo do jogador é o **avatar próprio** (`AvatarJogador`/`AvatarMontado`), não o `DigoNovoVisual`, que é o Digo NPC.

**Medida certa** (está no medidor novo, item 4):
- pele = só as malhas `AvatarBase_*`; cada roupa na linha dela; esquerdo e direito separados;
- vértice "visível" = ainda tem triângulo depois do recorte;
- teste cruzado: pele visível do antebraço/mão × tronco de cada roupa e × tronco/quadril/coxa da pele;
- quadro da pose, juntas e distância mão esquerda → eixo do carretel em cada amostra.

## 2. De onde vem a pose do jogador empinando
| Camada | Onde | Peso parado empinando |
|---|---|---|
| Clipe do Animator: `pipa_parado` (segurando), `puxar_linha` (puxando), `recolher` | `Jogador.cs:758-760` | Aparece só nos 0,25 s da entrada. Depois fica coberto em todos os 52 ossos |
| `SemPenetracao` (abre o braço no ombro se entra no perfil do corpo) | ordem 10005, `SemPenetracao.cs:19` | Roda antes da pose calculada e é sobrescrito |
| **Pose calculada `pose_empinar_lados.json`** (61 quadros, 52 ossos; rotação de mundo relativa à pose de ligação) | `Jogo.cs:685-745`, `PoseCalculadaGenies.cs:247-316` (ordem 20000) | **100 %** (`PesoCena` chega a 1 em 0,25 s, `Jogo.cs:735`). Quadro = 15 − 15 × mão da linha, sempre entre 0 e 30 (`Jogo.cs:713`) |
| `ContatosJogadorGenies` | `ContatosJogadorGenies.cs:31` | Sai logo: não roda com pose ativa |
| `CarretelNaMao.OmbrosDoBlender` (IK de 2 ossos, leva as mãos à clavícula do Blender) e `PuxarLinha` (só a mão direita, até 6 cm) | `CarretelNaMao.cs:240-279` (ordem 21000) | Por cima da pose. Mão e dedos mantêm a rotação |

- Andando com a pipa, quadril e pernas voltam para o clipe de andar (`PesoPernas`, `Jogo.cs:716-717`); tronco e braços continuam 100 % na pose.
- Recolhendo, a pose é `pose_recolher_pipa.json`. **Não foi medida** (o JOG8 só mediu a pipa voando).
- Os ossos `*TwistBind` são filhos fixos de `LeftArm`/`LeftForeArm` no prefab e nada os gira em tempo de execução (procurei "Twist" em
  `Scripts/`: só montagem de esqueleto, forma do corpo e roupa). Então a pose não põe torção nova na pele.

Ângulo do ombro esquerdo (abdução no plano frontal do tronco, a conta do medidor):
| Fonte | Abdução | Como sei |
|---|---|---|
| `pose_empinar_lados.json`, quadros 0–30 | **19,5° (q30) a 27,1° (q0)**; 24,4° no q15 | simulação, `sim_base.txt` |
| Jogador no Play | 20–25° | `JOG8_resumo.txt` |
| Clipes `pipa_parado` / `puxar_linha` | músculo "Left Arm Down-Up" −0,477 a −0,499; **16–17°** medido nos NPCs | li as curvas; o ângulo é do relatório do P07 (não remedi) |
| `recolher.anim` e `pose_recolher_pipa.json` | **não medido** | — |

`pipa_parado.anim` e `puxar_linha.anim` são o mesmo arquivo com outro nome (`diff` vazio trocando o nome).

## 3. Correção mínima (simulação pelo disco; estimativa até o Play confirmar)
Varredura só no ombro esquerdo, quadros 0–30 (`medidas/varredura_abrir.txt`, `varredura_abrir_fina.txt`, `varredura_giro*.txt`):

| Abdução a mais | Pele inteira (sem recorte) | Moletom manga × tronco | Cotovelo esq. anda | Mão esq. anda |
|---|---|---|---|---|
| 0° | 1 v, 12,8 mm (q29–30) | 86 v, 39,9 mm | 0 | 0 |
| +0,5° | **0** | 86 v, 39,4 mm | 1,6 mm | 1,7 mm |
| +2° | 0 | 82 v, 37,9 mm | 6,3–7,0 mm | 6,6 mm |
| +4° | 0 | 79 v, 35,8 mm | 12,7–14,0 mm | 13,3 mm |
| +10° | 0 | 67 v, 30,0 mm | 35,1 mm | 33,1 mm |
| +40° | 0 | 10 v, 13,6 mm | 137,6 mm | 130,1 mm |

- **Pele:** some com +0,5°. Com a margem de 2° pedida: **+2,5°** (≈ 8 mm na mão e no cotovelo). Juntas depois: abdução 22–29,6°,
  longe dos limites de `biomecanica.py` (ombro_abd −30…180). Punho, cotovelo e Twist não mudam (giro rígido do braço no ombro).
- **Só o lado esquerdo.** O direito deu 0 na pele em todos os quadros.
- **Ressalva do carretel:** a mão esquerda segura o eixo do carretel, que fica num ponto fixo da pose (`CarretelNaMao.cs:212-218`). Abrir
  o ombro afasta a mão dele 3,3 mm por grau; +2,5° ≈ 8 mm, no limite da lei de contato (≤ 8 mm); +4° passa (13,3 mm). Alternativa
  simulada: girar o braço em volta do eixo ombro→punho (só o cotovelo sai, a mão não anda): +1° já zera a pele, +4° dá a mesma folga
  com cotovelo 9,0 mm e mão 0. Não é "abdução pura" como o pedido mandou, por isso fica como opção para o coordenador.
- **Com o moletom do save a pele já dá 0** em 31 de 31 quadros (o recorte tira 1.785 triângulos da pele debaixo dele), e a pele
  visível do antebraço/mão × tronco do moletom também dá 0 (`medidas/cruzado.txt`). Em repouso, pele e moletom dão 0.
- **Moletom:** não zera com ângulo nenhum. Precisa de trabalho na peça.

Limites da simulação (`p12_simular.py`): pose de ligação e forma "menino" exatas (cópia de `FormaCorpo.cs` feita pelo P11); o IK do
carretel é aproximado; as voltas são contra o tronco inteiro (o medidor usa grade de 15 cm). Bateu com o Play em 0,1 mm no q15, mas
continua sendo simulação.

## 4. O que está pronto (nada aplicado)
Em `tools/pedidos_2026-11-23/p12_braco_jogador/`:
- **`p12_jogador_medir.cs`** — medidor novo, por malha. Compilado a seco com o Roslyn do Unity: **0 erros** (e acusa um erro posto de
  propósito). Num Play só: 30 s ao vivo; os 31 quadros da pose com 0°, +2° e +4° postos nos ossos e devolvidos; 15 s com a prévia de
  +4° (gancho no PlayerLoop depois do LateUpdate, só durante a medida); 8 fotos pela câmera do jogo (`rig.retrato`, sem câmera nova):
  frente e costas a 3 m e zoom da axila, antes × prévia. Só salva a foto com o corpo ≥ 40 % da altura, alvo no quadro e vista livre.
  **Nunca rodou no Unity.** Na prévia, o fio do carretel sai do lugar antigo da mão (até 13 mm), porque é calculado antes do gancho.
- **`vaga_P12_JOGADOR.sh`** — roteiro da vaga, teto 8 min. Confere fila, trava, Unity fechado, memória ≥ 8 GB e a compilação a seco;
  copia e devolve o save (`cmp`); guarda de memória a cada 5 s; confere o md5 dos 5 originais antes e depois; fecha o Unity, solta a
  trava, apaga a linha da fila e commita por caminho. `bash -n` ok. **Não foi ensaiado.**
- **`p12_aplicar.py`** — aplicar/desfazer com cópia em `antes/` e md5. `--seco` gera `novo/pose_empinar_lados.json` (testado: 18 de 52
  ossos mudam, só o braço esquerdo; +4,00° nos 61 quadros; os outros números ficam iguais). `--aplicar` recusa sem
  `--aprovado-eduardo`, sem a trava com o P12 ou se o md5 do arquivo não for o original (testei as duas primeiras recusas).
  `--desfazer` devolve e confere o md5. O padrão é 4°; o valor final sai da vaga.
- **`p12_simular.py`, `p12_varrer.py`, `p12_cruzado.py`, `p12_esqueleto.py`** — a simulação e as tabelas de `medidas/`.
- md5 dos originais, conferidos no fim (`medidas/md5_originais.txt`): `pose_empinar_lados.json` `cb344ec73d6295027a537364a2f0d8dc`.

**Atenção para quem aplicar:** os NPCs que empinam leem o mesmo `pose_empinar_lados.json`. Se a cópia `_npc` do P04 estiver aplicada, só
o jogador muda; se não, os NPCs mudam junto. A fila tem `P04_PELE_BRACO_2` antes do `P12_JOGADOR`: combinar a ordem.

## 5. Como mostrar ao Eduardo (plano; o Blender não foi aberto)
1. Depois da vaga, com o valor fechado, abrir o Blender ao vivo pelo MCP (nunca `-b`), num arquivo novo
   `Animacoes/Blender/APROVAR_2026-11-25_empinar_braco.blend`, copiado do arquivo que tem a ação `empinar_lados_APROVADA`.
   Não sei qual .blend é; procurar antes de afirmar.
2. Duas ações lado a lado no mesmo avatar com o moletom do save: `empinar_lados_APROVADA` (intacta) e `empinar_lados_P12` (abdução a
   mais só no osso `LeftArm`, todos os quadros). Carretel na mão para ele ver o contato.
3. Antes de mostrar: `Biomecanica` em todos os quadros, pele × tronco e mão × carretel na malha, zoom de ombro, cotovelo e punho.
   Só mostra se passar.
4. Ele assiste no Blender. Aprovou: `p12_aplicar.py --aplicar --aprovado-eduardo` na vaga seguinte, medida de novo no Play e fotos.
   Não aprovou: nada entra.

## Registro dos defeitos (modelo do `/bug-report`; sem arquivo em `production/qa/bugs/`)
| | BUG A — medidor conta roupa como pele | BUG B — manga do moletom dentro do tronco |
|---|---|---|
| Severidade / prioridade | S3-Minor / P1 (ferramenta; gerou um defeito que não existe) | S3-Minor / P2 (a confirmar pela foto de zoom na vaga) |
| Sistema | `tools/ue/rs/p07_jogador_pele.cs` (e a linha PELE do `p07_medir.cs:437,533,565` para avatar com peça `ReeloWear`) | peça `ReeloWear_Moletom_M1` (malhas `Moletom_M1_M/F.asset`) |
| Frequência | sempre que o avatar veste peça que não começa por `WardrobeGear` | 31 de 31 quadros simulados; 112 de 112 no Play |
| Esperado × real | pele = `AvatarBase_*` × toda malha sem `WardrobeGear` | 0 mm × 28–40 mm (33 mm no centro), 62–86 vértices, quase todos do lado esquerdo |
| Causa | filtro por prefixo de nome | pesos/forma da axila da peça com o braço a 20–27°; em repouso dá 0; não some com ângulo |
| Não sei | — | se aparece por fora (fica dentro do volume da peça); a vaga tira o zoom |
| Correção proposta | medidor novo `p12_jogador_medir.cs` | Blender primeiro, como o P11 faz na `rec7sgn6`. Não abri frente nova: é decisão do coordenador |

Skills: `engineering:debug` (reproduzir → isolar → causa → proposta, seguido acima) e `bug-report` (este registro).
`team-qa` fica para a conferência depois da vaga.

## Falta
- **Vaga no Unity `P12_JOGADOR`** (≤ 8 min): confirmar no jogo pele 0 / moletom 33 mm por malha, a varredura real 0/+2/+4°, mão × carretel e as fotos.
- **Decisão do coordenador:** (a) aplicar a abertura de +2,5° (ou o giro) mesmo com a pele em 0 no save atual, para as roupas sem manga;
  (b) abrir ou não o conserto do `ReeloWear_Moletom_M1`.
- **Aprovação do Eduardo no Blender** antes de qualquer mudança na pose do jogador.
- Não medidos: pose de recolher, os 0,25 s de entrada, o jogador andando com a pipa e outras roupas.
