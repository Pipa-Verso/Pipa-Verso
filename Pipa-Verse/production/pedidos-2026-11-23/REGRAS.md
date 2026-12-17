# Pedidos do Eduardo — lote 5 (23/11/2026). Agentes P01–P09.

Leia antes: `production/pedidos-2026-11-22/REGRAS.md` (e as de 18/11 e 19/11 que ele cita). TODAS valem aqui. Resumo obrigatório:
- **Trava do Unity** `tools/.trava_unity` (mkdir + dono.txt; soltar = `rm dono.txt` + `rmdir`). Gravar QUALQUER arquivo em
  `PipaVerse-Unity63/Assets` exige a trava na mão. Edição de código compartilhado: também `tools/.trava_codigo`, edições pontuais,
  relendo o arquivo do disco logo antes. Nunca sobrescrever arquivo inteiro de outro.
- **Fila** `tools/.fila_unity.txt`: OUTRA SESSÃO (lote 4: T26, T23, T31, T29) está na fila. Quando precisar do Unity, ponha a sua
  linha (`P0N`) no FIM. Só pegue a trava quando a SUA linha for a primeira e a trava estiver livre. Ao soltar, apague a sua linha.
  Laço de espera só avisa; NÃO pega a trava sozinho. Enquanto espera: investigue causa, prepare tudo em `tools/pedidos_2026-11-23/<tarefa>/`.
- **Save do Eduardo** (md5 5e2f9d401ff689a8586e90df1911060b): copie antes, teste com cópia, devolva idêntico (`cmp`).
- Cópia datada de antes de mexer em `tools/pedidos_2026-11-23/<tarefa>/antes/`.
- Um MonoBehaviour por arquivo. Nunca .cs em Assets durante o Play. Play SÓ por setores (cidade inteira derruba o editor).
- Sem build, não mexer em ProjectSettings. COMMIT (regra mudada pelo coordenador em 24/11): cada agente commita o que é seu e já está provado, SEMPRE por caminho (`git commit -m ... -- <arquivos>`), com `git -c user.name/user.email` do último commit, sem push e sem alterar a configuração do git; nunca ProjectSettings; conferir com `git status` que nada da correção ficou " M" ou "??".
- Play (regra de 24/11): UM setor por vez; guarda automática a cada 5 s: sair do Play e reiniciar o editor quando a memória LIVRE do PC cair a 6,5 GB (não pelo tamanho do Unity — entrar em Play já ocupa 6,5–10 GB); rodadas de até 10 min; perfil mínimo e só o setor da tarefa; resultado em disco a cada medida; nada com `tools/.PARAR_MEMORIA`.
- **Memória do PC (LEI 23/11):** o PC reiniciou hoje com Unity + 5 agentes. Antes de Play/Blender, confira RAM livre
  (`powershell (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB`). Abaixo de 6 GB: não abra nada novo, avise.
  Feche o Blender ao terminar. Nada de laços rápidos (espera mínima 60 s entre checagens).
- Blender: defeito de MODELO se corrige no Blender (ao vivo, não -b), depois Unity.

## O Eduardo está muito bravo. Leis que ele repetiu HOJE
- **Objetos são sólidos. Nada entra em nada** (carro em carro, NPC em cadeira, pé em skate…).
- **Nada flutua. Uma física só para o mundo inteiro**: tudo apoia no chão real.
- **As otimizações low poly (O12, 12–16/11) não podem ter quebrado nada.** Ache a CAUSA com `git log -p/--stat`
  (inclusive `tools/otimizacao*`, `otimiza_*.cs`, O12A–O12J). Devolva o que era bom; nada de remendo por cima.
- **Pente fino:** ele quer TODOS os casos corrigidos, não só o da foto. Ache todas as ocorrências no mapa e prove com números.
- **Checklist sem pendência:** nada de "confira quando jogar". Tudo visto no Play (foto em `production/qa/evidence/pedidos_2026-11-23/<tarefa>/`)
  de perto E como o jogador vê, comparado com o vídeo/foto dele. Use as skills do projeto quando couber.
- Não pergunte o óbvio; decida pelo objetivo do pedido e relate.

## Material
`production/pedidos-2026-11-23/pNN_*/`: `quadros/` (2 por segundo, q_0001 = 0 s), `folha.jpg` (todos os quadros), `fala.txt`, imagens.
Vídeos originais em `C:\Users\Usuário\Desktop\`. Relatório: `production/pedidos-2026-11-23/<tarefa>/RELATORIO.md`.

## Tarefas
- **P01 skate não sobe a rampa** — vídeo "Skate não sobe na rampa.mp4": rampinha de concreto baixa (funbox/pirâmide com corrimão)
  na pista; o skate perde força, só sobe muito embalado, "quase não sobe"; "não consigo fazer nada na pista, jogabilidade horrível".
  ATENÇÃO: o T32 de 22/11 (`production/pedidos-2026-11-22/t32_rampa/RELATORIO.md`) mexeu só nos quarters. Esta é OUTRA rampa,
  baixa. Pente fino em TODOS os obstáculos da pista (funbox, quarters, bancos, corrimão) de skate E bike.
- **P02 pista com chão de terra** — o piso da pista de skate da Praça (laranja, textura de terra) tem que ser CONCRETO.
  Conferir também outras pistas/quadras com piso trocado.
- **P03 bancos quebrados** — 3 fotos: bancos de madeira da praça com ripas soltas, atravessadas, encosto torto (malha estragada).
  Culpa da otimização low poly. Achar TODOS os objetos 3D estragados pela otimização (bancos e o resto), devolver a malha boa.
- **P04 NPCs bugados** — vídeo "NPCs bugados.mp4": (a) NPC de camisa rosa na praça desliza sem animação de andar (pernas paradas);
  o cachorro ao lado também anda errado; (b) NPC empinando pipa em pose base (T-pose, braços abertos); (c) foto: NPC sentada DENTRO
  da cadeira de plástico (piquenique na grama). Pente fino em TODOS os NPCs/animais: andar, empinar, sentar em bancos E cadeiras
  (o T29 de 22/11 corrigiu só o levantar do banco; aplicar pose/sentar certo em todo assento).
- **P05 fios fora dos postes** — foto: fio passa ao lado do poste, longe da cruzeta. "Eu tinha feito uma rede elétrica perfeita antes
  da otimização". Ver `tools/pedidos_2026-11-22/t31_postes` (T31, outra sessão, postes faltando — coordenar, não duplicar)
  e `tools/energia`. Todos os fios presos nos postes em todo o mapa.
- **P06 trânsito** — vídeo "Transito no jogo.mp4": engarrafamento enorme perto da arena (5ª vez). Regra: NO MÁXIMO 6 carros no campo
  de visão do jogador, trânsito fluido, nada de carro surgindo à toa; foto: carros entrando um no outro. Carros sólidos.
- **P07 pipas presas nos fios** — NPC que prende a pipa no fio tem que ir tirar ESSA pipa e voltar a empinar; hoje ele larga e solta
  outra, e o fio acumula dezenas de pipas (laço infinito, pesa o jogo).
- **P08 grama bugada** — foto: chão de grama/terreno baldio claro, lavado, quase branco-azulado, textura estragada.
- **P09 animais flutuando** — foto: capivara parada flutuando acima da grama (sombra longe). Vários animais. Física única do mundo
  para pessoas e animais: tudo apoiado no chão.

## Ao terminar
Responda ao coordenador: resumo, causa, arquivos alterados, medidas, caminhos das fotos. Solte trava/fila. Feche o Blender.

## SKILLS OBRIGATÓRIAS (pedido explícito do Eduardo: "use as skills de desenvolvimento de jogo, de design")
Chame cada uma com a ferramenta Skill e siga o que ela manda; cite no RELATORIO.md quais usou e o que cada uma apontou.
| Tarefa | Skills |
|---|---|
| todas | `engineering:debug` (causa raiz antes do conserto), `bug-report` (registro do defeito), `team-qa` ou `team-polish` na conferência final |
| P01 skate rampa | `3d-games` (física de veículo/rampa), `playtest-report` |
| P02 pista concreto | `asset-audit`, `design:design-critique` (olhar como o jogador vê) |
| P03 bancos/objetos | `asset-audit`, `design:design-critique` |
| P04 NPCs | `3d-games` (animação/locomoção/IK), `design:design-critique` |
| P05 postes/fios | `asset-audit`, `design:design-critique` |
| P06 trânsito | `perf-profile`, `3d-games` (colisão/IA de veículos) |
| P07 pipas no fio | `perf-profile`, `3d-games` |
| P08 grama | `asset-audit`, `design:design-critique` |
| P09 animais flutuando | `3d-games` (física única/assentar no chão) |
Vigia de RAM/CPU/GPU do coordenador: `tools/pedidos_2026-11-23/vigia_memoria.log` (confira antes de Play).

## VIGIA DA MÁQUINA (LEI, 23/11 12:40 — o PC caiu de novo às 12:31)
`tools/vigia_maquina/vigia_maquina.ps1` roda sozinha no Windows (tarefa "PipaVerse_VigiaMaquina"), log em `tools/vigia_maquina/vigia_maquina.log`.
- Se existir `tools/.PARAR_MEMORIA`: NÃO abra Unity, Play, Blender nem builds; termine o passo atual sem carregar nada novo e avise o coordenador.
- Confira esse arquivo ANTES de todo Play/Blender/rodada, e entre etapas longas.
- Abaixo de 3 GB livres a vigia FECHA à força o maior processo pesado (Unity/Blender/player). Salve antes de Play.
- Nunca carregue a cidade inteira; nada de 2 Unitys/Blenders ao mesmo tempo.

## SEM LIMITE DE 2 AGENTES (Eduardo, 23/11 15:00)
O limite de 2 agentes ativos NÃO existe: ele nunca pediu. Todos os agentes trabalham ao mesmo tempo no que não depende do Unity.
Continua valendo: 1 Play/1 trava por vez (há um editor só), a fila, e a vigia da máquina (`tools/.PARAR_MEMORIA`).
