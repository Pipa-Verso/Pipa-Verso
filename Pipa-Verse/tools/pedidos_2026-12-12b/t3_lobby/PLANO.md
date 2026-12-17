# T3 — Lobby online V4 — PLANO (FAZEDOR)

Pedido: implementar `Desktop/PIPA_VERSO_Implementacao_V4.html` com o protótipo `Desktop/PIPA_VERSO_Lobby_Online_V4.html` como referência visual.
Os dois HTML são **o mesmo arquivo**: muda só `if(1)guide()` (Implementação) × `if(0)` (Lobby). O texto extraído em
`referencias/*.html.txt` é idêntico nos dois. O mapa interativo (X/Y/L×A) está no script e foi lido inteiro (tabela abaixo).
Capturas do protótipo (1672×941) já estão em `t3_lobby/prototipo/01…25_*.png` e as imagens base64 extraídas em `prototipo/midia/`
(bg.png = rua+escadaria SEM personagem, ref.png = referência completa, hud.png = moedas da gravação 08.mp4, a_menino/b_menina, espelho0–4).

Nada foi gravado no Unity. Só leitura de código/disco.

---------------------------------------------------------------------------------------------------------------------------------

## 1. O que existe hoje (investigado, com arquivo:linha)

### 1.1 Abertura e "login"
- Cenas do build: `Abertura`, `Quarto`, `ReeloCity` (EditorBuildSettings).
- `Scripts/Demo/TelaAbertura.cs` = menu leve SEM a cidade (LEI 04/11: menu ~300 MB). `Start()` (l.~205) monta `MenuInicial` +
  `TelaCarregando` num canvas 1280×720 (`CameraECanvas`, l.~240).
- `Scripts/Demo/MenuInicial.cs` l.111–114: cartão com **"Modo História" / "Modo Online"** (+ Configurações, Sair). Esta é a
  "tela intermediária / divisão entre história e online" que o documento manda eliminar.
- Login = **launcher Tauri** (e-mail/Google no site). O jogo recebe `--bilhete=` e troca pela sessão:
  `Online/Unity/EntradaOnline.cs` (`Conectar`, bilhete de uso único, 60 s) → `conta_estado` → `LojaServidor.Aplicar` no save do
  online (`EstadoDemo.CarregarOnline`). Sem bilhete: "Abra o Pipa Verso pelo launcher" (l.~15).
- Entrar no mundo hoje: `TelaAbertura.EntrarNoOnline` → `Ir(Escolha.Online)` → `CenaDaEscolha` (l.~150): com personagem vai ao
  **Quarto** (LEI item 4 de 02/12, "todo save leva ao quarto"), sem personagem vai à cidade e a criação acontece lá.
- **Problema achado:** "Menu inicial" da cidade usa `ReinicioMenu` (reabre o .exe com os MESMOS argumentos). O bilhete já foi
  usado → o processo novo não consegue voltar ao online. Com o lobby como destino do retorno, isso precisa ser resolvido
  (retomar a sessão guardada — `ClienteServidor.CarregarSessaoGuardada()` já existe, `EntradaOnline` hoje a ignora de propósito).

### 1.2 Editor "O espelho"
- `Scripts/Demo/CriacaoGenies.cs` (1354 l.): abas Corpo/Pele/Cabelo/Rosto/Roupas (l.290), Aleatório (l.1019), prévia 3D com
  câmera própria + RenderTexture, giro/zoom. `MostrarEtapa("O espelho", "Era eu mesmo", …)` (l.1109) é chamado por
  `JogoGuardaRoupa.cs` l.60 (`Jogo.AbrirGuardaRoupa`, que guarda a ficha e devolve tudo no "Voltar").
- Depende de `AvatarJogador` (montagem pelo catálogo próprio, `MontadorAvatar.Montar`) e hoje só existe DENTRO da cidade/quarto
  (`JogoDemo.cs` l.158 cria o componente).
- **Não há filtro de posse**: o espelho mostra o catálogo inteiro. Peças pagas = `CatalogoAvatar.entradas` com `precoLoja > 0`
  (Reelo Wear, `EstadoDemo.cs` `Catalogo.AdicionarPecasAvatar`). Posse = `estado.itens`.
- ATENÇÃO: a T5 (olhos vibrando no espelho) também mexe em `CriacaoGenies.cs` → trava do arquivo obrigatória, edição mínima.

### 1.3 Carteira
- `EstadoDemo.cs` l.27: `COINS_INICIAIS = 20000, RUBIS_INICIAIS = 300` (12/12, ordem do Eduardo). Campos `reeloCoins/reeloRubis`.
- No online o saldo vem do servidor (`conta_estado` → `LojaServidor.Aplicar`).
- **Divergência achada:** servidor `tools/online/servidor/modulo/src/config.ts` l.6 `coinsIniciais: 2000`. Conta online nova nasce
  com 2000, não 20000. Não mexo sem ordem (ver §6).
- Ícones do HUD: `Resources/Hud/hud_coin.png` (pipa amarela) e `hud_rubi.png` (pipa vermelha) — os mesmos da gravação 08.mp4.
- Fontes: `Resources/Fontes/Nunito-Bold.ttf` (700) e `Nunito-ExtraBold.ttf` (800). **Falta Nunito 900 (Black)**.

### 1.4 Online / grupo / sala
- Cliente: `Scripts/Online/*` (HTTP puro, UnityWebRequest; só `ChamarRpc`). **Sem socket realtime.**
- **FishNet NÃO está no projeto** (nenhum pacote/arquivo). O servidor da cidade (build Linux) não existe; o docker-compose tem o
  serviço `cidade` só como perfil vazio.
- Servidor Nakama (`tools/online/servidor/modulo/src`, ~95 RPCs): conta, carteira, lojas, equip, história, diárias, troca,
  `cidade_entrar` (servidor.ts l.26: escolhe uma cidade com vaga, 24 por sala, e devolve bilhete HMAC — **por jogador**, sem
  grupo), `servidor_jogador`.
- **Não existe:** amigos, presença online, grupo/convite, reserva de vagas para o grupo, sala privada/código, treino solo,
  e o **avatar da conta no servidor** (o `Visual` do servidor só tem pipa/linha/rabiola/boné/bag/roupaCima/roupaBaixo —
  `inventario.ts` l.17; a ficha do avatar só existe no save local). Sem isso não dá "o mesmo visual no retrato, no grupo e na cidade".
- Missões do Otávio já existem: `Historia/RodaVila.cs` l.55 (`Titulos`: Relô de cinco … Céu da Vila) — o painel "Missões da vila"
  lê daí (desbloqueio/progresso de hoje, sem iniciar nem concluir nada).

---------------------------------------------------------------------------------------------------------------------------------

## 2. Mapa do protótipo (alvo de medida, canvas 1672×941, origem topo-esquerdo)

| Componente | X / Y | L × A |
|---|---|---|
| Marca e título | 13 / 10 | 523 × 147 |
| Nav: Lobby online / Convidar amigos / Família / Placar online (Em breve) / Personalização / Configurações | 49 / 174, 238, 302, 366, 430, 494 | 314 × 53 |
| Amigos ou grupo | 30 / 573 | 354 × 337 |
| Personagem criado (centro X 836) | 648 / 42 | 369 × 553 |
| Identificação (apelido + "Você") | 712 / 561 | 248 × 45 |
| Vaga (Convidar amigos) | 1072 / 293 | 127 × 168 |
| Perfil (retrato, apelido, Online) | 1252 / 25 | 390 × 87 |
| Carteira e avisos | 1225 / 126 | 417 × 46 |
| Evento | 1258 / 211 | 384 × 184 |
| Missões da vila | 1258 / 420 | 384 × 270 |
| Meu personagem | 1258 / 735 | 384 × 123 |
| Atalhos (F Amigos, R Emotes, engrenagem) | 1315 / 877 | 327 × 43 |
| Entrada no mundo ("Entrar no mundo do PIPA VERSO") | 488 / 626 | 696 × 79 |
| Cartões Casual / Sala privada / Treino solo | 415, 701, 987 / 736 | 269 × 174 |

Estilo (do guia + CSS do protótipo): vidro gradiente #37436B 91% → #131932 93%, contorno branco 2 px 53%, raio 23, sombra Y10 blur24
44%, luz interna Y3 8 16%; nav inclinada −13° raio 16; botão principal −18° raio 25, gradiente #FFDA00→#FF9C00→#FF6800, borda 2 px
#FFF9AC, halo 12/25 px; perfil −4° com texto +4°; evento rot −1°; cartões retos, selecionado com ✓, borda 4 px (laranja #FFA637 /
azul #45CAFF / verde #96F366); Nunito 900 38 px (botão), 26 (cartões), 23 (menu), 700 18 (descrições); ícones Lucide traço branco;
hover sobe 3 px + brilho 14% em 160 ms, pressionado 97%, foco ciano 4 px; "reduzir movimento" = só brilho.

---------------------------------------------------------------------------------------------------------------------------------

## 3. O que vai mudar

### Decisão de arquitetura (o guia pede validar no projeto)
O lobby fica **na cena Abertura** (menu leve), NÃO sobre a cidade: a LEI de 04/11 ("menu usando 4 GB é inaceitável") e a de 06/11
("carregar por partes") proíbem carregar a cidade para mostrar o lobby. Na Abertura entram só: o avatar do jogador (e até 3 do grupo),
o fundo 2D e a UI. Medir RAM antes/depois (meta: lobby ≤ menu de hoje + custo dos avatares; relatar o número).

### Fluxo novo
Abertura → (launcher já fez o login) → troca do bilhete/sessão + `conta_estado` → **lobby direto** (sem o cartão Modo História/Online).
- Sem personagem na conta → abre "O espelho" em primeira criação (catálogo inicial todo liberado, "Era eu mesmo", salva uma vez) → lobby.
- Falha ao carregar o perfil → silhueta de espera + "Tentar de novo" (nunca tratar como primeiro acesso; nada é apagado).
- Sem launcher/sessão → o lobby mostra o aviso "Abra o Pipa Verso pelo launcher" com "Tentar de novo".
- "Entrar no mundo" → mesmo caminho de hoje (`Ir(Escolha.Online)` → Quarto com personagem → porta → cidade), com a sala do servidor.
- "Menu inicial"/voltar da cidade → lobby (retomando a sessão guardada no processo reiniciado).

### Arquivos NOVOS (preparados em `tools/pedidos_2026-12-12b/t3_lobby/Assets/...`, copiados com `so_play` = play=False, 1 MonoBehaviour por arquivo)
| Arquivo | O quê |
|---|---|
| `Scripts/Lobby/LobbyOnline.cs` (MB) | monta a tela 1672×941 (Canvas Scaler Scale With Screen Size + **Expand**, fundo preenchendo bordas, área segura), nav, painéis, cartões, diálogos (amigos, convite, membro, sala privada/código, família, placar "Em breve", carteira, avisos, emotes, missões), atalhos F/R/Esc |
| `Scripts/Lobby/LobbyPalco.cs` (MB) | avatar 3D da conta no centro (X 836, pés no piso, cabeça/pés/acessórios visíveis), parado com a animação parada aprovada do jogador (sem pose inventada; biomecânica conferida), sem sombra; avatares do grupo nas laterais (posições do protótipo 558/1112 ou 493/637/1136), sombra de contato 2D; nomes projetados da posição dos personagens; clique no avatar abre O espelho |
| `Scripts/Lobby/RetratoLobby.cs` (MB) | foto do rosto do avatar para o perfil/amigos (mesmo método do retrato do HUD, `JogoVida.cs` l.99–175: câmera desligada, `Render()` uma vez, sem câmera ligada por quadro) |
| `Scripts/Lobby/EspelhoLobby.cs` (MB) | hospeda `CriacaoGenies` na Abertura (cópia do visual, Descartar = volta ao anterior, Salvar = `avatar_salvar` no servidor e só então troca no lobby/retrato/grupo) |
| `Scripts/Lobby/InclinarGrafico.cs` (BaseMeshEffect) | cisalhamento da malha (−13°/−18°/−4°) separado do texto/ícone/alvo de clique |
| `Scripts/Lobby/BotaoLobby.cs` (MB) | hover +3 px/brilho 14%/160 ms, pressionado 97%, foco ciano 4 px, "reduzir movimento" |
| `Scripts/Lobby/EstiloLobby.cs` (static) | cores, vidro, fontes Nunito, cartões |
| `Scripts/Online/Unity/GrupoOnline.cs` (static) | chamadas `amigos_*`, `grupo_*`, `sala_*`, `presenca`, `avatar_salvar`; consulta a cada 3 s só com o lobby aberto (HTTP; não há socket) |
| `Resources/Lobby/` | `fundo.png` (bg.png 1672×941), `fundo_vidro.png` (o mesmo desfocado 12 px, pré-calculado — o "vidro" sem custo de blur em tempo real), artes dos 3 cartões e do evento (recortes do ref.png nas posições do CSS), ícones Lucide em PNG branco 64 px (ISC/MIT, grátis). UI sem compressão/sem streaming (LEI) |
| `Resources/Fontes/Nunito-Black.ttf` | Nunito 900 (OFL, google/fonts — grátis) |

### Arquivos ALTERADOS (edição mínima, com trava em `tools/pedidos_2026-12-12b/travas/<Arquivo>`, cópia em `t3_lobby/antes/` ANTES)
| Arquivo | Mudança |
|---|---|
| `Demo/TelaAbertura.cs` | `Start()`: no lugar do `MenuInicial` com os dois modos, conecta a conta e abre o `LobbyOnline`; "Entrar no mundo" reusa `Ir(Escolha.Online)`. `Configurações` do lobby reusa o cartão de configurações do `MenuInicial` (o de hoje). Percurso de teste/-medir/-revisao continuam como estão |
| `Online/Unity/EntradaOnline.cs` | retomar a sessão guardada quando o processo veio do `ReinicioMenu` (volta ao lobby); gancho só no editor para o bilhete de teste (SessionState `PV_Bilhete`) |
| `Demo/CriacaoGenies.cs` (compartilhado com T5) | filtro de posse SÓ na edição posterior: mostra grátis + itens da bag; peça paga fora da bag não aparece e o Aleatório usa a mesma lista; primeira criação = catálogo inicial inteiro, como hoje |

### Servidor (`tools/online/servidor/modulo/src`, arquivo novo `lobby.ts` + registro em `main.ts`)
- `avatar_salvar {ficha}` — valida cada peça: paga só se `temItem`; grátis passa; grava em `jogador/avatar`. Nunca cobra. `conta_estado` e `servidor_jogador` passam a devolver `avatar`.
- `presenca` (batida a cada 30 s com o lobby/jogo aberto; online = visto < 60 s).
- `amigos_lista` (amigos do Nakama + presença + retrato/ficha), `amigos_pedir {apelido}` / `amigos_responder` (ver §6, pendência P3).
- `grupo_convidar {amigo}` (pendente, sem duplicata), `grupo_responder {aceitar}`, `grupo_cancelar`, `grupo_remover`, `grupo_sair`,
  `grupo_estado` (membros, pendentes, sala). Limite 4 contando o dono, validado no servidor. Convite vence (prazo = P5).
- `sala_entrar {modo: casual|privada|treino, codigo?, pedidoId}` — Casual: reserva as vagas do grupo inteiro numa só gravação na
  mesma sala pública com vaga (senão tenta outra; sem nenhuma → erro "sem vaga" e todos ficam no lobby; nunca divide). Privada:
  cria código `PVxxxx` ou valida código (inválido/vencido/cheia → fica no lobby). Treino: sala só do jogador, grupo preservado.
  Mesmo `pedidoId` repetido = mesma resposta (sem entrada dupla). Reservas vencidas liberadas.
- Silenciar = só no cliente (lista local), como no protótipo.
- Testes novos em `modulo/testes` rodando no Nakama LOCAL (`rodar_local.sh`, C:\pvteste) — nada no servidor de produção sem ordem (P6).

## 4. O que NÃO vai mudar
- Saldo: nenhum valor gravado; 250/380 da prévia NÃO entram; mostra o saldo real da conta. `COINS_INICIAIS = 20000` fica.
- Perfil sem nível/XP/barra em lugar nenhum; equipamentos continuam com o nível do catálogo na loja/bag.
- Missões do Otávio, tutorial, recompensas, desbloqueio: só leitura no painel; acompanhar não inicia nem conclui nada.
- Placar: só "Em breve" (nenhuma contagem). Família: só o espaço reservado (separada do grupo).
- Quarto ao entrar (LEI item 4 de 02/12), cidade, HUD, lojas, corte de linha, os 19 itens aprovados de 11/12: intocados.
- Digo: não aparece como avatar do jogador nem como substituto de perfil ausente.
- Nada de FishNet, build Linux ou .exe (proibido a agentes).

## 5. Etapas e prova
1. **Servidor (local):** `lobby.ts` + testes (2 contas reais no Nakama local: convite, recusa, aceite, 2/4, 5ª bloqueada, Casual
   com os dois no MESMO id de sala, treino só o jogador, privada inválida → lobby, código válido, pedidoId repetido, avatar pago fora
   da bag recusado). Meta: suíte antiga + nova 100% verde.
2. **Assets do lobby** fora do Unity: recortes, fundo desfocado, ícones, Nunito-Black; composição 2D conferida contra o protótipo.
3. **Scripts** fora do Assets → `conferir_compilacao.py`/cópia com trava + `so_play` → 0 `error CS`.
4. **Play só na cena Abertura** (nunca a cidade inteira), com fila + trava, save copiado/devolvido (`sem_gravar` … `com_gravar`), sessão
   de teste pelo gancho `PV_Bilhete` contra o servidor local.
5. **Fotos** `cap_tela.cs` (sem câmera temporária) em 1672×941 (ou 2560×1440 reduzido): lobby sem grupo, lista de amigos, convite
   pendente, 2/4, 4/4 + 5ª bloqueada, membro (silenciar/remover), Casual mesma sala, privada (inválido e válido), treino, espelho
   (5 abas, primeira criação, roupas só grátis+bag), placar Em breve, carteira com saldo real.
   Cada foto lado a lado com a do protótipo de mesmo nome (`prototipo/NN_*.png`) num quadro comparativo + **medida das RectTransforms
   pelo log** contra a tabela do §2 (tolerância ±2 px no canvas 1672×941) e RAM do lobby (antes × depois).
6. Biomecânica: o avatar do lobby usa a animação parada já aprovada; `Biomecanica` em todos os quadros do clipe e zoom nas juntas
   antes de mostrar (CLAUDE.md).
7. `relatorio.md` + fotos ANTES/DEPOIS, `git status PipaVerse-Unity63/ProjectSettings` limpo, commit por caminho (sem push).
   O que depende do servidor de produção ou do FishNet fica marcado **BLOQUEADO** com o motivo (não "confira depois").

Leis aplicadas: certo de primeira (l.46: medir antes/depois), grátis + UI sem compressão (l.54), travas/TRAVA DO UNITY/TESTE NO PLAY/
ENTREGA/fila (l.60–100), sem regressão (l.659), um MonoBehaviour por arquivo, nunca Play na cidade, nunca clicar no Unity, nunca
build, NPC/personagem sem sombra, biomecânica, menu leve (04/11) e carregar por partes (06/11).

## 6. Dependências em aberto (o coordenador precisa decidir/levar ao Eduardo)
- **P1 — Fim do "Modo História" separado.** O documento manda eliminar a divisão; a decisão de 01/12 dele era "separados". Plano:
  o lobby substitui o cartão dos dois modos; o save da história (`jogador.json`) fica no disco, sem uso e sem ser apagado. Confirmar.
- **P2 — Entrar no mundo vai ao Quarto ou direto à rua?** O guia diz "Casual abre a sala pública"; a LEI item 4 (02/12) diz que todo
  save começa no quarto. Plano: manter o quarto (sem regressão) e a sala vale ao sair pela porta. Confirmar.
- **P3 — Como alguém vira amigo?** O protótipo só mostra amigos prontos. Proposta mínima: "Adicionar pelo apelido" no diálogo de
  amigos (o outro aceita). Sem isso a lista começa vazia para todos ("sem amigos conectados" + entrada pública continua).
- **P4 — Ver o amigo na mesma sala.** Sem FishNet nem servidor da cidade, o "mesmo id de sala" é garantido no servidor, mas os dois
  jogadores NÃO se veem na cidade. Integrar o FishNet + build Linux é outra tarefa (e build é proibido a agentes).
- **P5 — Duração do convite** (proposta 60 s), **política da sala privada** e **limite do grupo** (4 da referência) — o guia deixa em aberto.
- **P6 — Publicar o módulo no servidor de produção** (`deploy/atualizar_modulo.sh`, com rollback). Sem ordem, testo só no local; o
  teste "duas contas reais" em produção depende disso.
- **P7 — Saldo inicial do servidor** `config.ts coinsIniciais: 2000` × jogo 20000. Não mexo sem ordem; aviso.
- **P8 — "Sair" do jogo**: o protótipo não tem; o menu de hoje tem. Proposta: manter "Sair" dentro de Configurações.
- **P9 — Evento/Festival**: a arte e o texto do protótipo são "exemplo de divulgação"; mostro como está até haver calendário. Confirmar.
- **P10 — T5 mexe no mesmo `CriacaoGenies.cs`**: ordem de aplicação pelas travas; eu só acrescento o filtro de posse.
