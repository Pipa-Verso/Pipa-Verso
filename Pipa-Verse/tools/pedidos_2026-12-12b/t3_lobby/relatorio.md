# T3 — Lobby online V4 — RELATÓRIO (FAZEDOR)

Progresso por etapa (o coordenador pediu "avise ao fim de cada etapa").

## Etapa 1 — Servidor (Nakama LOCAL) — CONCLUÍDA 12/12
- Novo `tools/online/servidor/modulo/src/lobby.ts` (avatar_salvar, lobby_presenca, amigos_lista/pedir/responder,
  grupo_estado/convidar/responder/cancelar/remover/sair, sala_entrar/sair, servidor_sala_status). Registro em `main.ts`, `tsconfig.json`.
- `conta_estado` e `servidor_jogador` devolvem `avatar`. `coinsIniciais` NÃO mexido (2000 no servidor × 20000 no jogo = dependência P7).
- `npx tsc`: 0 erros. Teste novo `testes/lobby.js` com 5 contas reais no Nakama local: **52/52** (`servidor/lobby_3.log`).
- Suíte antiga `integracao.js`: antes 397 ok / 6 FALHA + parada em `integracao.js:1625` (pré-existentes, commit 65dd294b5,
  `servidor/base_antes.log`); depois idêntico (`servidor/base_depois.log`). Nada publicado em produção.

## Etapa 2 — Artes e fonte (fora do Unity) — CONCLUÍDA 12/12
- `Assets/PipaVerse/Resources/Lobby/`: fundo.png (1672×941, rua sem personagem), fundo_vidro.png (desfoque 12),
  cartao_casual/privada/treino.png, evento.png, Icones/*.png (20 ícones Lucide, ISC, brancos 96 px).
- `Resources/Fontes/Nunito-Black.ttf` (Nunito wght 900, OFL, google/fonts).

## Etapa 3 — Scripts (fora do Unity) — CONCLUÍDA 12/12
Preparados em `t3_lobby/Assets/PipaVerse/Scripts/` (nada copiado ao projeto ainda; um MonoBehaviour por arquivo):
- Novos em `Lobby/`: `LobbyOnline.cs` (tela 1672×941, painéis, diálogos, consulta a cada 3 s, fluxo da conta, F/R/Esc),
  `LobbyPalco.cs` (avatar da conta + amigos do grupo, câmera própria sem RenderTexture), `RetratoLobby.cs` (retratos),
  `EspelhoLobby.cs` (O espelho com o filtro de posse), `FormaLobby.cs` (cantos redondos, inclinação, degradê, borda tracejada),
  `InclinarGrafico.cs` (itálico), `BotaoLobby.cs` (hover/pressão/foco), `EstiloLobby.cs` (cores, fontes, montagem).
- Novo `Online/Unity/GrupoOnline.cs` (chamadas do lobby.ts).
- Edições mínimas (originais em `antes/Scripts/`): `TelaAbertura.cs` (lobby no lugar do cartão dos modos; percurso e -medir
  como antes; "Entrar" = `Ir(Escolha.Online)` → Quarto), `MenuInicial.cs` (`SoConfiguracoes()`: só o cartão de configurações),
  `EntradaOnline.cs` (bilhete de teste pelo SessionState só no editor; sessão guardada depois do ReinicioMenu),
  `OnlineJogo.cs` (servidor de teste pelo SessionState só no editor, sessão numa chave própria).
- `CriacaoGenies.cs`: patch `aplicar/filtro_posse.py` (só `filtroPosse` em `PecasDaGrade`), aplicado no arquivo do disco
  depois da T5, com a trava `travas/CriacaoGenies.cs`. Testado numa cópia: 5 linhas.
- Próximo: Etapa 4 (fila + trava, copiar com play=False, 0 `error CS`).

### Ajustes depois da Etapa 3 (avisos do coordenador)
- Um MonoBehaviour por arquivo: conferido (8 arquivos com 1, 4 estáticos com 0). Nada carrega a ReeloCity; o Play é só na Abertura.
- T7 (apagar capítulos/Modo História): o lobby não usa mais nada de `PipaVerse.Historia`. Os 6 nomes das missões da Vila
  (arco do online, pago pelo servidor `missoes.ts`, lido de `conta_estado.rodaVila`) ficam no próprio LobbyOnline. Nenhum
  arquivo de capítulo mexido. "Acompanhar no mundo" só guarda a escolha (PlayerPrefs); o lado do mundo = dependência.

## Etapa 4 — No projeto (fila + trava) — CONCLUÍDA 12/12 ~22:20
- Trava do Unity pega na vez do t3 (fila respeitada), `so_play` = play=False compilando=False antes de copiar.
- Copiados para `PipaVerse-Unity63/Assets/PipaVerse/`: 8 scripts `Lobby/`, `Online/Unity/GrupoOnline.cs`, as 4 edições mínimas
  (os 4 arquivos conferidos iguais aos de `antes/` antes de copiar), artes `Resources/Lobby/**` (26 PNG) e `Resources/Fontes/Nunito-Black.ttf`.
- `CriacaoGenies.cs`: T5 já commitada (e141cfb00) e trava dela solta; peguei `travas/CriacaoGenies.cs`, reli o arquivo do disco
  (cópia em `antes/Scripts/Demo/CriacaoGenies.cs`) e apliquei `aplicar/filtro_posse.py` (só `filtroPosse`, +4 linhas).
- Importação das artes (`tools/ue/rs/t3_importar.cs`): UI sem compressão (RGBA32), sem mipmap, sem streaming, sem redimensionar.
- **Compilação: 0 `error CS`** (Editor.log, "Reloading assemblies after finishing script compilation"); nenhum warning novo dos arquivos do T3.
- ProjectSettings.asset regravado pelo editor (ícones de plataforma) → `git checkout --` (limpo). Travas soltas; t3 de volta ao fim da fila para o Play (Etapa 5).

## Etapa 5 — Play só na Abertura, contra o Nakama LOCAL — CONCLUÍDA 13/12 00:15–00:40
- Trava pega na vez do t3; 0 `error CS` antes de entrar. Cena aberta: Abertura (a ReeloCity estava aberta no editor e foi
  reaberta no fim, sem gravar). Nakama local (`servidor/ligar_local.sh`) + contas de teste (`servidor/contas.js`): Pipeiro9377
  (conta sem avatar no servidor), Bia9377/Caio9377/Duda9377 (amigos, com avatar). Bilhete pelo `launcher_bilhete` local (60 s).
- Defeitos achados no Play e corrigidos na hora (cada um recompilado com 0 `error CS`):
  1. `conta_estado.avatar = null` derrubava a entrada ("Cannot access child value on JValue") → leitura segura do JSON.
  2. `ModoJogo.PrepararEstadoOnline` foi apagado pela T7 (sem capítulos) → chamada removida (o lobby não depende de história).
  3. Apelido mostrava o nome interno do Nakama (usn) → agora o apelido da conta, vindo do grupo.
  4. Texto do botão principal quebrava em 2 linhas → 1 linha, a letra desce só se não couber.
  5. Retrato de amigo fora do palco saía sem cabelo (catálogo baixo) → qualidade normal; amigo no palco usa o avatar montado.
- Conferido no Play (fotos em `production/qa/evidence/pedido-2026-12-12b/t3/`, lado a lado com o protótipo em `lado_*.jpg`):
  entrada direta no lobby com o avatar da conta (o avatar do save online subiu para a conta na 1ª entrada); perfil só retrato +
  apelido + Online (sem nível/XP); saldo REAL da conta 2.000 coins / 300 rubis (servidor local, `coinsIniciais` 2000 não mexido);
  amigos online com "+"; convite → "Convite enviado" → aceite pelo servidor → "Seu grupo (2/4)", Bia no palco com placa;
  Placar "Em breve", Família, Configurações, Carteira, Notificações, Festival, Missões (só a liberada: 01 Relô de cinco), Emotes,
  Perfil, Sala privada (nomes do grupo, criar/código), O espelho (Personalização, "grátis + minha bag") e Esc fecha o espelho;
  F abre a lista de amigos (teclas reais pelo a9_zb).
- Medidas no quadro 1672×941 (`t3_medir.cs`) = mapa do guia: marca 13,10 523×147; nav 49,174 314×53 (passo 64); social 30,573
  354×337; identificação 712,561 248×45; vaga 1072,293 127×168; perfil 1252,25 390×87; carteira 1225,126 417×46; missões 1258,420
  384×270; meu personagem 1258,735 384×123; atalhos 1315,877 327×43; entrar 488,626 696×79; cartões 415/701/987,736 269×174.
- Memória: editor antes (com a ReeloCity aberta) Unity 3677 MB alocados / 2594 MB gráficos; no Play do lobby 1167 MB / 639 MB.
- Não testado no Play por regra (Play só na Abertura): "Entrar no mundo" → Quarto (só a chamada `sala_entrar`, coberta pelo
  teste do servidor 52/52). Ver os amigos dentro da cidade = BLOQUEADO (FishNet, decisão 4).
- Save: os 4 arquivos (`jogador*.json*`) iguais à cópia (`cmp`). `com_gravar`, teste local desligado, ProjectSettings limpo, trava solta.
