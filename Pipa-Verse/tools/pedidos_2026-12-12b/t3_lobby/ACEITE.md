# T3 — Lobby online V4 — ACEITE (CORRETOR / controle de qualidade)

Data: 12/12/2026 (noite). Autor: CORRETOR da T3. Nada foi gravado no Unity e não houve Play.

## Fontes (o que manda)
- Documento do Eduardo: `C:\Users\Usuário\Desktop\PIPA_VERSO_Implementacao_V4.html` (abre no Guia técnico) e
  `C:\Users\Usuário\Desktop\PIPA_VERSO_Lobby_Online_V4.html` (o MESMO arquivo, só muda a última linha: abre no protótipo).
  Texto: `tools/pedidos_2026-12-12b/referencias/PIPA_VERSO_Implementacao_V4.html.txt`. Citações abaixo entre aspas = texto do documento.
- Ordem do coordenador para a T3: moedas reais (o lobby NÃO muda saldo). **Correção 13/12 (Eduardo): conta online nova começa com 2000
  Reelo Coins** (servidor `config.ts coinsIniciais: 2000`); o 20000 de `EstadoDemo.COINS_INICIAIS` é do jogo offline e não é critério do lobby.
- Capturas do protótipo (1672 × 941, escala 1, sem a barra do navegador) em `t3_lobby/prototipo/NN_*.png`;
  guia técnico inteiro em `prototipo/99_guia_tecnico_inteiro.png`; imagens embutidas no HTML em `prototipo/midia/`
  (`espelho0..4_*.jpg` = O espelho real do jogo, gravação 06.mp4; `hud.png` = carteira do HUD, gravação 08.mp4 s12;
  `bg.png` = cenário; `ref.png` = referência inteira do lobby).
- Código atual lido (sem mexer): `Demo/MenuInicial.cs` (hoje tem "Modo História" × "Modo Online", 01/12), `Demo/CriacaoGenies.cs` +
  `JogoGuardaRoupa.cs` (O espelho, "Era eu mesmo", "Aleatório"), `Demo/EstadoDemo.cs:25-29` (`COINS_INICIAIS = 20000`,
  `RUBIS_INICIAIS = 300`, commit 3b25c081b), `Online/*` (ContaOnline, SessaoOnline, ModelosOnline: SaldoOnline/VisualOnline/EquipamentoOnline).

## Como a conferência vai ser feita (vale para todos os itens)
- Play só no setor do lobby/abertura (nunca a cidade inteira), com a fila e a trava (`fila_trava.txt`), save copiado antes e
  devolvido com `cmp` depois (REGRAS.md / LEIS.md l.60–100). Prints com `cap_tela.cs` → `production/qa/evidence/pedido-2026-12-12b/t3/`.
- Comparação visual: cada print do Play é posto lado a lado com a captura do protótipo indicada (mesmo estado). Posições medidas no
  print convertidas para a referência 1672 × 941 pela escala `s = min(largura/1672, altura/941)` (doc: "Escala uniforme pelo menor valor").
  Tolerância de posição/tamanho: ±4 px na referência. Cores conferidas por amostra de pixel (tolerância ±8 por canal, fora de áreas com
  desfoque/brilho).
- Saldo: ler `reeloCoins`/`reeloRubis` do save/estado ANTES e DEPOIS de cada roteiro (log ou leitura do `jogador.json` de teste).
- Item com "(2 contas)" exige duas contas reais conectadas (doc: "Testar com duas contas reais a entrada na mesma instância e a
  atualização do visual entre jogadores"). Se o servidor ainda não tiver o serviço (amigos/grupo/salas), o item só passa se o FAZEDOR
  tiver reportado a dependência por escrito no relatorio.md (doc: "Validar os serviços existentes antes de integrar e reportar
  dependências") — e ele fica marcado PENDENTE-SERVIDOR no cq.md, nunca APROVADO.
- Qualquer item ✗ = T3 REPROVADA. Sem regressão: os 19 itens aprovados do pedido 11/12 continuam iguais (LEIS.md l.659).

---

## A. Fluxo de entrada (abertura → lobby)
| # | Exigência (fala do documento) | Como testar no Play | Comparar com |
|---|---|---|---|
| A1 | "Após a abertura e a identificação da conta, carregar o perfil e entrar diretamente no lobby." O lobby é "a primeira tela interativa". | Play na cena Abertura com conta que já tem avatar. Registrar cada tela até o primeiro clique possível. A primeira tela clicável depois da abertura tem de ser o lobby. | `01_sem_grupo.png` |
| A2 | "Eliminar a tela intermediária, a divisão entre história e online, a busca competitiva e as classificações." | Conferir que NÃO aparece o cartão "Modo História / Modo Online" do `MenuInicial.cs` (l.112–113) entre abertura e lobby, nem tela de busca de partida/ranking. **Atenção coordenador:** hoje o jogo tem essa divisão (ordem do Eduardo de 01/12); o documento V4 manda eliminar — confirmar com o Eduardo antes de o FAZEDOR apagar. | `01_sem_grupo.png` |
| A3 | "Se faltar o personagem, encaminhar para criação." | Conta/save de teste sem avatar → depois da abertura abre O espelho em modo primeira criação (botão "Era eu mesmo"); ao confirmar, segue ao lobby. | `23_espelho_primeira_criacao.png` |
| A4 | "Se o carregamento falhar, manter a silhueta de espera, oferecer nova tentativa e preservar os dados anteriores." "Uma falha ao carregar o perfil não caracteriza primeiro acesso." | Simular falha (servidor desligado/URL inválida na cópia de teste). Esperado: silhueta + botão de nova tentativa; NÃO abre criação; save/conta intactos (md5 igual antes/depois). | — |
| A5 | "Preservar a abertura e os gatilhos existentes." Cenas habilitadas continuam Abertura e ReeloCity. | Abertura igual ao print ANTES (mesmos textos/animação); `EditorBuildSettings` sem cena nova ou removida (git diff). | print ANTES da abertura |
| A6 | Retorno: "Manter esta tela como destino da abertura e do retorno da cidade." | Entrar no mundo, sair (Voltar/Esc conforme implementado) → volta ao lobby com grupo e equipamento preservados. | `01_sem_grupo.png` / `05_com_grupo_2de4.png` |

## B. Centro, perfil e identidade (sem nível)
| # | Exigência | Como testar | Comparar com |
|---|---|---|---|
| B1 | Centro = "o avatar criado pelo jogador e os itens equipados", centralizado em X 836, pés no piso, cabeça/pés/acessórios visíveis. | Print do lobby; medir centro do personagem (X 836 ±4 na referência), conferir que é o avatar do save (mesmo corpo/cabelo/roupa da cidade). | `01_sem_grupo.png` (Personagem criado 648,42 / 369×553) |
| B2 | "Nunca usar o Digo como substituto automático para perfis ausentes." O Digo só na marca/papel no mundo. | Com conta sem avatar e com falha de carregamento: em nenhum caso aparece o Digo no centro, no retrato ou no grupo. | — |
| B3 | Mesmo visual "no retrato, na lista do grupo e na cidade". | Comparar retrato do perfil, rosto na lista e o avatar na cidade (prints lado a lado). (2 contas: o amigo vê o meu visual igual.) | `05_com_grupo_2de4.png` |
| B4 | Perfil (canto sup. dir.): "somente o retrato do avatar, o apelido da conta e a presença online". "O jogador não tem nível, XP ou barra de experiência." A seta abre a ficha. | Print: só retrato + apelido + "● Online" + seta. Procurar no lobby inteiro (e na ficha, grupo, amigos, placas sobre os personagens) qualquer "Nv", "nível", "XP", barra — tem de ser zero. Clicar na seta → abre a ficha. | `01_sem_grupo.png`, `27_perfil_ficha.png` |
| B5 | Identificação sob o personagem: "apenas o apelido e a marca Você". Clique abre o perfil. | Print + clique. | `01_sem_grupo.png` (712,561 / 248×45) |
| B6 | Equipamento evolui, jogador não: "Na integração, trocar a linha de 50 m pela de 60 m e verificar que apenas o equipamento muda. O perfil deve continuar sem nível ou barra." Nível/atributo do item aparece só na loja e na bag, junto ao item; não soma em pontuação do perfil. | Na bag (`Inventario.cs`) trocar linha 50 m → 60 m; voltar ao lobby: perfil idêntico ao print anterior (diferença de pixels só no cartão Meu personagem/equipamento, se houver). Saldo não muda por equipar item já comprado. | `01_sem_grupo.png` |
| B7 | Cartão "Meu personagem": mostra o conjunto equipado + "Equipado" e abre a mesma Personalização. | Print + clique abre O espelho. | `01_sem_grupo.png` (1258,735 / 384×123) |

## C. Amigos e grupo
| # | Exigência | Como testar | Comparar com |
|---|---|---|---|
| C1 | Sem grupo: "Exibir amigos online com um botão + por nome." Painel "Amigos online". | Print do painel inferior esquerdo. | `01_sem_grupo.png` (30,573 / 354×337) |
| C2 | "O menu, a vaga central, o atalho F e o botão inferior abrem a mesma lista." | Abrir por: menu "Convidar amigos", vaga tracejada "Convidar amigos", tecla F (a9_zb.cs), botão "+ Convidar amigos" do painel e botão "F Amigos" da barra. As 5 abrem a MESMA janela. | `02_lista_amigos.png` |
| C3 | "Sem amigos conectados, mostrar uma mensagem e manter a entrada pública disponível." | Conta sem amigos online → mensagem no painel; botão "Entrar no mundo do PIPA VERSO" continua ativo. | — |
| C4 | Convite enviado: "Marcar o contato como pendente e impedir duplicatas." | Clicar + num amigo → estado pendente; clicar de novo não gera 2º convite (2 contas: o amigo recebe 1 só). | `03_convite_pendente.png` |
| C5 | "Recusa, expiração ou cancelamento libera o botão." Teste de aceite: "Recusar um convite e conferir a lista." | Recusar (2 contas) → amigo volta a "Online" com + livre; lista sem o recusado no grupo. | `04_convite_recusado.png` |
| C6 | "Aceite adiciona o amigo ao grupo." Após o 1º aceite o painel vira "Seu grupo (2/4)", contando o próprio jogador; avatar do amigo ao lado do meu com o nome. | Aceitar (2 contas) → título "Seu grupo (2/4)", amigo "No grupo", avatar lateral + placa com nome. | `05_com_grupo_2de4.png`, `06_com_grupo_3de4.png` |
| C7 | "Permitir silenciar e remover." | Clicar no membro → janela com Silenciar/Ativar áudio e Remover do grupo; silenciado mostra "Silenciado" + ícone. | `10_membro_silenciar_remover.png` |
| C8 | Grupo cheio = 4 ("Quatro pessoas é o limite visual"); "testar bloqueio da quinta pessoa". | Com 4/4, convidar um 5º → bloqueado com aviso "Grupo cheio / Libere uma vaga antes de fazer outro convite". Vaga central mostra "Grupo cheio". | `07_grupo_cheio_4de4.png`, `08_quinta_pessoa_bloqueada.png` |
| C9 | "Ao sair o último convidado, reexibir os amigos online." | Remover todos → painel volta a "Amigos online" com +. | `01_sem_grupo.png` |
| C10 | Família ≠ grupo: "Manter a separação entre Família e o grupo temporário de amigos." | Formar/desfazer grupo não altera nada em Família e vice-versa. | `26_familia.png` |

## D. Entrada nas salas (cartões e botão principal)
| # | Exigência | Como testar | Comparar com |
|---|---|---|---|
| D1 | Botão padrão: "Entrar no mundo do PIPA VERSO" (Casual selecionado por padrão). Texto muda com o cartão: "Abrir sala privada" / "Entrar no treino solo". | Print com cada cartão selecionado. | `01_sem_grupo.png`, `12_sala_privada_cartao.png`, `16_treino_cartao.png` |
| D2 | "Seleção exclusiva nos três cartões, com ✓, borda de 4 px e brilho." Só um selecionado por vez. | Clicar em cada cartão; contar ✓ (sempre 1). | idem D1 |
| D3 | Casual: "colocar o grupo inteiro na mesma sala pública"; "Todos recebem o mesmo identificador de sala". Teste: "Aceitar outro, conferir 2/4 e entrar em Casual. Conferir os dois nomes sob a mesma sala." | (2 contas) Grupo 2/4 → Entrar. As duas contas mostram o MESMO id de sala e os dois nomes "Na mesma sala"; cada um vê o outro na cidade. | `11_casual_mesma_sala.png` |
| D4 | "Se não couberem juntos, testar outra sala pública. Se não houver disponibilidade, informar o grupo e oferecer nova tentativa. Nunca dividir os amigos silenciosamente." | Sala pública com vagas < tamanho do grupo (forçar no servidor de teste) → vão todos para outra sala, ou aviso + nova tentativa; nunca um dentro e outro fora. | — |
| D5 | Falha de conexão: "bloquear o duplo clique"; repetir "com o mesmo identificador para evitar duas entradas"; ao reconectar consultar sala e grupo. | Duplo clique rápido no botão principal → 1 entrada só (log). Cortar a rede durante a entrada → sem entrada dupla; ao voltar, cai na sala certa. | — |
| D6 | Sala privada ("proposta sob validação"): criar sala ou entrar por código; "Código inválido, expirado ou sala cheia mantém todos no lobby." Teste: "código inválido e depois PV3026". | Abrir sala privada → janela com integrantes, "Criar e entrar", "Convidar amigos", campo "Código da sala" (6 caracteres) + Entrar. Código inválido → mensagem de erro e todos continuam no lobby; código válido → entra na sala privada. | `13_sala_privada_dialogo.png`, `14_sala_privada_codigo_invalido.png`, `15_sala_privada_PV3026.png` |
| D7 | Treino solo: "Somente quem iniciou"; "Preservar grupo e convites dos demais. Ao sair, retornar ao lobby e sincronizar o grupo." Teste: "Com o grupo formado, entrar no treino e confirmar que apenas o jogador aparece." | Com grupo 2/4 → Treino: só eu na cena/lista ("Apenas você. Seu grupo fica no lobby."); voltar → grupo continua 2/4. | `17_treino_dentro_so_jogador.png` |
| D8 | Mundo sem disputa: "A experiência não exige adversário, disputa, rodada, resultado ou classificação." | Dentro do Casual não há placar, rodada, cronômetro de partida nem resultado. | `33_mundo_exploracao_livre.png` |

## E. O espelho (Personalização) e posse de itens
| # | Exigência | Como testar | Comparar com |
|---|---|---|---|
| E1 | "Reutilizar o editor de criação que já existe no jogo" (CriacaoGenies/JogoGuardaRoupa). "Personalização, o cartão Meu personagem e o clique no avatar abrem a mesma interface." | Abrir pelos 3 caminhos → mesma tela "O espelho" do jogo (não a prévia 2D do HTML). | `midia/espelho0..4_*.jpg` (jogo real) |
| E2 | Abas "Corpo, Pele, Cabelo, Rosto e Roupas com os controles originais, incluindo cores, ajustes faciais, rotação e zoom." "Conferir as cinco abas." | Abrir cada aba: sub-abas e controles iguais à gravação 06 (ex.: Cabelo / Cor do cabelo / Barba / Cor da barba); arrastar gira, rolar dá zoom. | `midia/espelho0_corpo.jpg` … `espelho4_roupas.jpg`; layout de abas em `18_…22_espelho_*.png` |
| E3 | Primeira criação: "manter todo o catálogo inicial liberado hoje no editor", sem exigir compra; confirmar em "Era eu mesmo", "salvar o avatar uma vez e seguir ao lobby". | Conta sem avatar: todas as opções de hoje disponíveis; "Era eu mesmo" grava 1 vez (log) e abre o lobby. Saldo inalterado. | `23_espelho_primeira_criacao.png`, `24_espelho_primeira_roupas.png` |
| E4 | Alterações posteriores: carregar a aparência atual; oferecer "todos os ajustes e itens gratuitos, mais as skins e itens adquiridos que a conta possui na bag"; item pago fora da bag não pode ser usado. | Conta com item comprado X e sem item pago Y: X aparece ("Na bag"), Y não aparece/está bloqueado; clicar em Y não veste. Título "Editar personagem • grátis + minha bag" (ou equivalente), botão "Salvar alterações". | `22_espelho_roupas_bag.png` |
| E5 | "A opção Aleatório deve respeitar o mesmo filtro." Teste: "testar Aleatório e garantir que um item pago fora da bag não seja equipado." | Apertar Aleatório 30 vezes (registrar peças sorteadas): nenhuma é item pago fora da bag. | `22_espelho_roupas_bag.png` |
| E6 | "Experimentar outra skin e descartar." "Descartar ou fechar mantém o avatar anterior." Trabalha sobre cópia. | Trocar roupa → Descartar alterações / fechar / Esc → avatar do lobby igual ao print anterior; save idêntico (md5). | `22_espelho_roupas_bag.png` |
| E7 | "Repetir, equipar e entrar no mundo. Voltar e verificar o mesmo visual." Atualiza "lobby, retrato, grupo e mundo com o mesmo avatar". | Salvar alterações → lobby, retrato, cidade e (2 contas) a tela do amigo mostram a roupa nova; voltar ao lobby continua igual. | — |
| E8 | "Alternar perfis e verificar independência." | Duas contas/perfis: mudar o visual de um não muda o do outro. | `28_perfil_outro_PiperaRaiz.png` |
| E9 | Cobrança: "Equipar novamente um item comprado não gera nova cobrança. Não cobrar por abrir o editor, experimentar opções permitidas ou salvar um ajuste gratuito." Compra usa moeda/preço do catálogo e registra posse na bag antes de liberar; bag atualizada ao reabrir. | Saldo antes/depois de: abrir editor, experimentar, salvar ajuste grátis, re-equipar comprado → todos iguais. Comprar 1 item na loja → débito do preço do catálogo uma vez; reabrir O espelho → item aparece. | — |
| E10 | "A edição nunca deve reiniciar o progresso ou criar outra conta." Erro na confirmação preserva o último estado confirmado. | Progresso (missões, itens) e id da conta iguais antes/depois de salvar; simular erro de servidor ao salvar → visual anterior mantido. | — |
| E11 | Regra nova 13/12 (coordenador): "jogador antigo" = save local com personagem e conta online sem avatar. "Manter o personagem e trocar só as peças pagas sem posse pela grátis padrão do mesmo slot — não pode ir para a criação nem vestir peça paga sem posse." | Testar **sem** `comprar_save` (caso real): save com Moletom_M1 (90), d506d6266ee70d95 (80) e Tenis_T2 (120) fora da bag → entra direto no lobby, sem O espelho de primeira criação; corpo/pele/cabelo/rosto e peças grátis iguais ao save; cada peça paga sem posse vira a peça grátis padrão (preço 0) do MESMO slot (`t3cq_posse ver`: pagas=0); saldo inalterado; nada pago na bag. Repetir COM `comprar_save`: as 3 peças compradas ficam vestidas. | — |

## F. Moedas e saldo (ordem: moedas reais, não mudar saldo; conta online nova = 2000 — correção do Eduardo 13/12)
| # | Exigência | Como testar | Comparar com |
|---|---|---|---|
| F1 | Ícones: "Reutilizar os ícones de pipa amarela e vermelha do HUD para Réelo Coin e Réelo Rubi" — "os mesmos sprites e dados da carteira do HUD da cidade". | Print da carteira do lobby × HUD da cidade: mesmo sprite (pipa amarela = Coin, pipa vermelha = Rubi). | `01_sem_grupo.png` (1225,126 / 417×46), `midia/hud.png` |
| F2 | Saldos REAIS: "Exibir 250 e 380 apenas como dados da prévia, com saldos reais vindos da conta"; "não devem sobrescrever os saldos de nenhuma conta nem definir bônus de criação". | Save de teste com Coins = N e Rubis = M (valores diferentes de 250/380/20000/300) → lobby mostra exatamente N e M, igual ao HUD da cidade. Procurar no código novo literais 250/380 ligados a saldo: zero. | — |
| F3 | O lobby NÃO muda saldo (ordem do coordenador). | `reeloCoins`/`reeloRubis` iguais antes e depois de: abrir lobby, convidar, entrar/sair de Casual, treino, sala privada, abrir carteira, abrir O espelho e salvar ajuste grátis. | — |
| F4 | Conta online nova = **2000 Reelo Coins** e 300 Rubis (Eduardo, 13/12: "conta nova começando com 2000 moedas"; servidor `coinsIniciais: 2000`). Conta existente mantém o saldo que tem. | Conta nova no Nakama local → lobby, Quarto e HUD da cidade mostram 2.000 Coins e 300 Rubis. Conta com saldo diferente → mostra o dela, sem virar 2000. | — |
| F5 | Notificações: sino com contador; "A leitura remove o aviso." | Abrir o sino → contador some. | `01_sem_grupo.png`, `37_notificacoes.png` |

## G. Família, placar, missões, evento, atalhos
| # | Exigência | Como testar | Comparar com |
|---|---|---|---|
| G1 | "Usar Família em todo o menu" (não "Clã", "Guilda" etc.). Reservado até haver regras. | Varrer textos do lobby/menus: item "Família" (ícone escudo); abrir → espaço reservado, sem regras inventadas. | `26_familia.png` |
| G2 | Placar: "segue em 'Em breve'". "Não criar contagem, classificação nem prêmios até a aprovação." Teste: "Abrir o placar e confirmar a indicação Em breve." | Menu "Placar online" com selo "EM BREVE"; abrir → "Em breve" sem nenhuma tabela/número. Código novo sem contador/ranking/prêmio. | `01_sem_grupo.png`, `25_placar_em_breve.png` |
| G3 | Missões da vila opcionais; "obedecer ao desbloqueio, tutorial, progresso e recompensas já definidos"; "O acompanhamento não inicia nem conclui uma missão automaticamente." Teste: "Acompanhar um objetivo, entrar no mundo e suspender a orientação. Confirmar que a exploração livre permanece disponível." | Painel "Missões da vila" lista só as liberadas pelo progresso do save; Acompanhar → no mundo aparece a orientação; Parar de acompanhar → "Exploração livre"; estado da missão no save igual (não iniciou/concluiu sozinha). | `30_missoes.png`, `31_missao_acompanhar.png`, `32_mundo_missao_acompanhada.png`, `33_mundo_exploracao_livre.png` |
| G4 | Evento da temporada: exemplo de divulgação; datas dependem do calendário aprovado. | Painel presente, sem prometer data/prêmio. | `01_sem_grupo.png`, `36_festival.png` |
| G5 | Atalhos: "F para amigos, R para emotes e engrenagem para opções"; Esc volta. Configurações: som dos botões e reduzir movimento. | Teclas reais via a9_zb.cs; Configurações com volume e "Reduzir movimento". | `35_emotes.png`, `34_configuracoes.png` |

## H. Visual — medidas e cores (referência 1672 × 941, origem no topo esquerdo)
H1. Canvas: Canvas Scaler "Scale With Screen Size" e "Expand", referência 1672×941; cenário separado dos painéis, preenche as bordas em
tela larga; área segura respeitada. Testar em 1920×1080, 2560×1440 e 2560×1080: painéis nas posições abaixo × s, sem corte, bordas preenchidas.

H2. Posições e tamanhos (X / Y — L × A), tolerância ±4 px:
| Componente | X / Y | L × A |
|---|---|---|
| Marca e título | 13 / 10 | 523 × 147 |
| Menu: Lobby online / Convidar amigos / Família / Placar online / Personalização / Configurações | 49 / 174, 238, 302, 366, 430, 494 | 314 × 53 cada |
| Amigos ou grupo | 30 / 573 | 354 × 337 |
| Personagem criado (centro X 836) | 648 / 42 | 369 × 553 |
| Identificação (apelido + Você) | 712 / 561 | 248 × 45 |
| Vaga "Convidar amigos" | 1072 / 293 | 127 × 168 |
| Perfil | 1252 / 25 | 390 × 87 |
| Carteira e avisos | 1225 / 126 | 417 × 46 |
| Evento | 1258 / 211 | 384 × 184 |
| Missões da vila | 1258 / 420 | 384 × 270 |
| Meu personagem | 1258 / 735 | 384 × 123 |
| Atalhos (F Amigos, R Emotes, engrenagem) | 1315 / 877 | 327 × 43 |
| Botão principal | 488 / 626 | 696 × 79 |
| Cartões Casual / Sala privada / Treino solo | 415, 701, 987 / 736 | 269 × 174 cada |
| Avatares do grupo (1 amigo) | centros X 558 e 1112, pés em Y 557, altura 394 | — |
| Avatares do grupo (3 amigos) | centros X 493, 637, 1136, altura 338 | — |

H3. Ordem das camadas: rua e céu → sombra de contato → amigos → avatar local → placas → painéis → selo e foco → fundo escurecido → janela
ativa. Teste: com janela aberta, fundo escurecido/desfocado por cima de tudo (como `14_…png`); avatar local na frente dos amigos.

H4. Vidro dos painéis: gradiente #37436B (91%) → #131932 (93%), fundo desfocado 12 px, contorno branco 2 px a 53%, raio 23 px, sombra
externa Y 10 / desfoque 24 / 44%, luz interna Y 3 / desfoque 8 / 16%. Qualidade baixa: material translúcido com brilho na moldura.
Teste: amostra de cor no centro-topo e na base de um painel; zoom no canto (raio) e na borda.

H5. Inclinações: menu lateral cisalhado −13° raio 16 px; botão principal −18° raio 25 px; Perfil −4° com texto compensado +4° (texto
reto); Evento rotação −1°; cartões de acesso retos. Fundo deformado separado de texto/ícone/alvo de clique (o clique acerta a área do
botão, não a ponta inclinada). Teste: medir ângulo das bordas laterais no print (±1°); texto sem inclinação no perfil.

H6. Destaques: ação principal gradiente #FFDA00 → #FF9C00 → #FF6800, borda 2 px #FFF9AC, halo laranja 12 e 25 px; item atual do menu
("Lobby online") com o mesmo laranja. Borda dos cartões: Casual laranja (#FFA637), Sala privada azul (#45CAFF), Treino verde (#96F366);
selecionado com ✓ (cantinho laranja), borda 4 px #FFF39A e brilho. Estado não só pela cor (✓ + texto do botão muda).

H7. Texto: Nunito 900 — 38 px no botão principal (itálico), 26 px nos cartões, 23 px no menu; Nunito 700 18 px nas descrições
(fonte grátis, OFL — LEIS.md l.54). Ícones de traço branco. Selo "EM BREVE" no Placar. Textos exatos: "Lobby online",
"Chame a galera e solte pipa!", "Amigos online", "Seu grupo (N/4)", "Convidar amigos", "Família", "Placar online", "Personalização",
"Configurações", "Entrar no mundo do PIPA VERSO", "Casual — Solte pipa com a galera.", "Sala privada — Só com seus convidados.",
"Treino solo — Pratique no seu ritmo.", "Meu personagem", "Missões da vila", "Réelo Coin", "Réelo Rubi".

H8. Interação: ponteiro em cima = sobe 3 px e brilho +14% em 160 ms; pressionado = 97%; foco ciano 4 px (navegação por teclado/controle);
"Reduzir movimento" ligado = só a resposta luminosa (sem subir). Teste: 2 prints (normal × hover) e medir deslocamento; ligar a opção e repetir.

H9. UI sem compressão/streaming de mip (LEIS.md l.54; memória "UI sem streaming"): conferir import das texturas novas do lobby.

## I. Leis/processo que o CORRETOR também confere
- 0 `error CS` no Editor.log; um MonoBehaviour por arquivo; .cs copiado só com `play=False` e trava do arquivo em `travas/`.
- `git status PipaVerse-Unity63/ProjectSettings` limpo depois do teste; commit por caminho, sem push, sem ProjectSettings.
- Save do Eduardo devolvido idêntico (`cmp`).
- Nada além do documento (REGRAS.md: "não faça nada além do que eu to mandando"): sem pontuação, nível, ranking, prêmio, regra de Família,
  bônus de criação ou saldo fixo inventados.

## Pontos para o coordenador decidir com o Eduardo ANTES do FAZEDOR implementar
1. A2 — o documento manda eliminar a divisão "Modo História × Modo Online"; o menu de 01/12 (ordem dele) tem essa divisão. Qual vale?
2. Itens com servidor (C4–C6, D3–D5, E7–E8 com 2 contas): o projeto tem `Online/ContaOnline`, `SessaoOnline` (conta, saldo, visual,
   equipamento), mas não achei serviço de amigos, grupo ou salas/instâncias. O documento manda reportar dependências; sem o serviço,
   esses itens ficam PENDENTE-SERVIDOR.
3. Sala privada e Família são "proposta"/"em aberto" no próprio documento — implementar só como o protótipo mostra.

## Capturas do protótipo (referência) — `t3_lobby/prototipo/`
01_sem_grupo · 02_lista_amigos · 03_convite_pendente · 04_convite_recusado · 05_com_grupo_2de4 · 06_com_grupo_3de4 ·
07_grupo_cheio_4de4 · 08_quinta_pessoa_bloqueada · 09_lista_amigos_com_grupo · 10_membro_silenciar_remover · 11_casual_mesma_sala ·
12_sala_privada_cartao · 13_sala_privada_dialogo · 14_sala_privada_codigo_invalido · 15_sala_privada_PV3026 · 16_treino_cartao ·
17_treino_dentro_so_jogador · 18–22_espelho_corpo/pele/cabelo/rosto/roupas_bag · 23_espelho_primeira_criacao ·
24_espelho_primeira_roupas · 25_placar_em_breve · 26_familia · 27_perfil_ficha · 28_perfil_outro_PiperaRaiz · 29_carteira ·
30_missoes · 31_missao_acompanhar · 32_mundo_missao_acompanhada · 33_mundo_exploracao_livre · 34_configuracoes · 35_emotes ·
36_festival · 37_notificacoes · 99_guia_tecnico_inteiro · midia/ (espelho real 0–4, hud, bg, ref, personagens a/b).
Gerado com Chrome headless sobre cópia do HTML (estado por `#hash`), janela 1672×941; o arquivo do Desktop não foi alterado.
