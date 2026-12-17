# T3 — Lobby online V4 — CONFERÊNCIA DO CORRETOR (cq)

Data: 13/12/2026, Play das 01:25:46 às 01:34:52 (9 min). Trava pega na vez (fila) às 01:21:23 e solta às 01:35:20.
Commit conferido: 2438f8973. O critério é o meu `ACEITE.md`, comparado com as 37 telas do protótipo em `prototipo/`.

## Como conferi
- Nakama **LOCAL** (`servidor/ligar_local.sh`, banco zerado; produção não foi tocada). Usei contas reais de teste em
  `cq/contas_cq.js`, que é uma cópia do `contas.js` do fazedor com um 5º amigo para o teste da 5ª pessoa: Pipeiro4472 (eu),
  Bia/Caio/Duda/Eva4472 (amigos). Bilhete do launcher → `t3_teste_on` → Play na cena **Abertura**.
- Para entrar no jogo, ligar sem gravar e voltar a gravar no fim, usei `sem_gravar`, `play_on`, `parar_play` e `com_gravar`.
  O clique foi pelo `onClick` (`t3_clicar`) e as teclas pelo `a9_zb`. Prints com `cap_tela` e medidas pelo `t3_medir` + `t3cq_medir2`.
  A posse no espelho foi conferida pelo `t3cq_posse` (peças vestidas × preço do catálogo × bag).
- Fotos: `production/qa/evidence/pedido-2026-12-12b/t3/cq/cq_*.jpg` (originais em `t3_lobby/cq/fotos/`).
- Depois do Play, o save foi conferido com `cmp`: os 4 `jogador*.json*` estavam iguais à cópia. Também rodei `com_gravar` e
  `t3_teste_off`; ProjectSettings ficou limpo; reabri a ReeloCity (estava aberta antes); o Nakama local foi desligado.

## Veredito: **REPROVADO** (3 itens)

> Correção 13/12 (coordenador): o antigo item 1 (conta nova com 2.000 Coins) **NÃO reprova**: o Eduardo mandou hoje "conta nova
> começando com 2000 moedas". F4 do ACEITE foi corrigido para 2000, e o que vi no Play (2.000 no lobby, no Quarto e na cidade) **passa**.
O caminho principal funciona: lobby → grupo → Casual → Quarto → cidade. Os itens 2 a 4 abaixo, porém, não estão como o
documento manda.

### Falhas (motivo de reprovação)
2. **E4/E9/A3 — Conta nova recebe o personagem do save local de outra conta, com peças pagas que não estão na bag.**
   `LobbyOnline.cs:745-751` (AposConectar): se a conta não tem avatar no servidor, o lobby envia o `avatarGenies` do
   `jogador_online.json` deste PC (o save "Eduardo") como avatar da conta nova.
   - A conta Pipeiro4472, recém-criada e com a bag vazia, ficou vestindo `ReeloWear/Moletom_M1` (90), `WardrobeGear/d506d6266ee70d95` (80)
     e `ReeloWear/Tenis_T2` (120). A partir daí elas passam como "posse", porque o filtro aceita "já no avatar salvo"
     (`t3cq_posse`: `pagas=3`).
   - Por causa disso, neste PC a primeira criação ("Se faltar o personagem, encaminhar para criação") nunca acontece.
   - Isso fere: "O editor recebe o personagem da conta", "Se uma opção exigir compra e estiver ausente da bag, impedir seu uso"
     e "registra a posse na bag antes de liberar a opção".
3. **Esc não fecha O espelho no lobby.** O botão diz "Voltar (Esc)". Mandei Esc pelo `a9_zb` duas vezes com o espelho aberto
   (aberto por Personalização e por Meu personagem) e ele continuou aberto (`cq_18d_depois_descartar2`, `cq_18f_esc_no_espelho`).
   A mesma ferramenta fechou e voltou as janelas do lobby. O botão "Voltar (Esc)" clicado funciona e descarta certo.
   O relatório do fazedor diz "Esc fecha o espelho".
4. **Janela "Convite enviado" fica velha.** Com a janela aberta, o amigo aceitou (Duda) ou recusou (Bia) e ela continuou dizendo
   "Convite enviado / Aguardando resposta… / Cancelar convite" para quem já estava no grupo ou já tinha recusado
   (`cq_07_grupo_cheio_4de4`, `cq_04_convite_recusado`). A lista por trás atualiza certo; só a janela não muda.

### Passou (conferido no Play)
- **A1/A2**: depois da abertura a primeira tela é o lobby; não aparece o cartão "Modo História / Modo Online" (`cq_01_sem_grupo`).
- **Caminho real "Entrar no mundo"**: Casual com Caio no grupo → janela "Na mesma sala • Pública 01 / Pipeiro4472 (você) / Caio4472"
  → **Quarto** (HUD 2000/300, mesmo avatar no retrato) → porta (`t07_sair_quarto`) → **ReeloCity** carregou (38 moradores) com o
  mesmo avatar e o mesmo saldo (`cq_11_casual_mesma_sala`, `cq_40`, `cq_41`, `cq_42`, `cq_43`). Memória no pico: 4,7 GB alocados / 3,6 GB gráficos.
- **B1/B4/B5**: avatar da conta no centro (X ≈ 836); perfil só com retrato, apelido e "Online"; nenhum nível/XP/barra (busca nos textos).
  Identificação com "Você".
- **B3**: cada amigo tem o próprio retrato e o próprio avatar no palco (Bia pele escura, Duda clara; `cq_07c_zoom_retratos`).
- **C1, C4, C5, C6, C7, C8, C9**:
  - "Amigos online" com + e convite com "Convite enviado"; o 2º clique não cria 2º convite (o servidor tem 1 pendente).
  - Recusa libera o +. Aceite muda o painel para "Seu grupo (2/4)" e depois (4/4), com os avatares nas posições do protótipo
    (X 493/637/1136 na referência).
  - Silenciar/Ativar áudio e Remover do grupo funcionam.
  - 5ª pessoa → "Grupo cheio / Libere uma vaga antes de fazer outro convite."
  - Remover todos → "Amigos online" de novo (`cq_05`, `cq_07b`, `cq_08`, `cq_10`, `cq_11_removidos_amigos_online`).
- **D1/D2**: o texto do botão muda com o cartão ("Entrar no mundo do PIPA VERSO" / "Abrir sala privada" / "Entrar no treino solo");
  sempre 1 ✓ (`cq_12`, `cq_16`).
- **D6**: a sala privada mostra os integrantes, "Criar e entrar", "Convidar amigos" e o campo de código. O código inválido AB1234
  dá "Código inválido." e todos continuam no lobby (`cq_13`, `cq_14`).
- **E1/E2/E5/E6**:
  - Personalização e Meu personagem abrem O espelho do jogo, com as 5 abas e os controles originais.
  - Aleatório (6 sorteios): nenhuma peça paga fora da posse.
  - "Voltar (Esc)" clicado devolve o visual de antes (o cabelo voltou a recnwFj2R1lC6rJhF).
- **F4**: conta online nova com **2.000** Coins / 300 Rubis no lobby, no Quarto e na cidade (= ordem do Eduardo de 13/12).
- **F1/F2/F3**:
  - Os ícones de pipa amarela e vermelha são os mesmos do HUD.
  - O saldo é o real da conta, igual no lobby, no Quarto e na cidade; não aparece 250/380.
  - Nada mudou o saldo durante o roteiro.
- **G1/G2**: "Família" no menu (janela reservada); Placar "EM BREVE" no menu e "Em breve" na janela, sem números (`cq_25`, `cq_26`).
- **H2 (medidas no quadro 1672×941)**: marca 13,10 523×147; nav 49,174…494 314×53; social 30,573 354×337; identificação 712,561 248×45;
  vaga 1072,293 127×168; perfil 1252,25 390×87; carteira 1225,126 417×46; evento 384×184 girado 1° (= −1° do CSS); missões
  1258,420 384×270; meu personagem 1258,735 384×123; atalhos 1315,877 327×43; botão 488,626 696×79; cartões 415/701/987,736 269×174.
  Tudo dentro de ±4 px. Canvas: Scale With Screen Size + Expand (1920×1080, s = 1,148).

### Não conferido nesta rodada (motivo)
- A3 primeira criação: não dispara neste PC por causa da falha 2.
- A4 falha de carregamento, D4 sala sem vaga, D5 rede caindo e "Entrar juntos" com 2 clientes reais: precisam de um 2º jogo
  conectado ou de derrubar o servidor no meio. Só existe o teste do servidor do fazedor (52/52).
- D7 treino por dentro e código privado válido: a entrada leva ao Quarto/cidade e eu tinha 10 min; o código válido do servidor
  (PV9051, criado pela Eva) foi gerado, mas não usei.
- A6 volta da cidade ao lobby: não testei (a volta reinicia o processo).
- Ver os amigos dentro da cidade: BLOQUEADO (FishNet), como o fazedor já informou.

### Observações (não reprovam sozinhas)
- O título do espelho "Editar personagem • grátis + minha bag" quebra em 2 linhas grandes; no protótipo o título é "O espelho".
- Silenciar continua valendo depois de remover e convidar a pessoa de novo (Caio voltou "Silenciado").
- Com `sem_gravar`, o estado do jogo no Quarto/cidade ficou com `nome=Eduardo` (do save local), não com o apelido da conta.
- A presença dos amigos de teste cai para "Offline" em ~1 min sem `lobby_presenca` (é do cliente do amigo; usei um laço de presença).

## Para aprovar
2. Não subir o avatar do save local para outra conta com peça paga sem posse. Regra nova 13/12 (coordenador) para o "jogador antigo"
   (save local com personagem, conta sem avatar): manter o personagem e trocar só as peças pagas sem posse pela grátis padrão do mesmo
   slot; não ir para a criação nem vestir peça paga sem posse (ACEITE E11). Sem personagem no save → primeira criação (A3).
3. Esc fecha O espelho no lobby (como o botão diz).
4. A janela "Convite enviado" fecha ou se atualiza quando o amigo aceita, recusa ou o convite vence.
Próxima conferência (quando o fazedor avisar): os itens 2 (pela regra E11, testado SEM `comprar_save` = caso real e depois com ele), 3 e 4 + o que ficou sem conferir — primeira criação (A3), falha de
carregamento (A4), sala sem vaga (D4), rede caindo (D5), código privado válido (D6), volta da cidade ao lobby (A6) e a troca cedo
do bilhete (`aplicar/troca_cedo.py` em `EntradaOnline.cs`: o bilhete de 60 s é trocado na partida, antes da 1ª cena).

Preparo da próxima rodada (13/12): `cq/contas_cq.js` agora compra as peças pagas (`loja_comprar`, coins) antes do `avatar_salvar`
dos amigos, como o `servidor/contas.js` da T3, porque o servidor passa a recusar peça paga fora da bag também na primeira gravação.
Ação nova `comprar_save` para o caso "jogador antigo com personagem".
