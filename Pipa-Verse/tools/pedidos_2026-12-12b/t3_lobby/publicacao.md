# T3: publicação do lobby no servidor de produção (13/12/2026)

Ordem aprovada pelo coordenador: passo 0 → passo 1 → passo 2 → passo 4. Conta nova começa com 2000 moedas (`coinsIniciais: 2000` no config.ts, sem mudar).

## Passo 0: conferir e fazer backup (00:29, só leitura) — OK
- `conferir.sh`:
  - banco, caddy, carteiro e nakama rodando e saudáveis (há 2 dias);
  - HTTPS do healthcheck 200 em 0,17 s;
  - 29 GB de memória livre, disco em 2%;
  - 0 erro do Nakama na última hora.
- Backup novo gerado no servidor: `nakama-2026-12-13_0029.sql.gz`. Cópia baixada em `tools/online/backups/nakama-2026-12-13_0029.sql.gz` (212K).
- Módulo em produção: `/opt/pipaverse/nakama/modules/index.js` de 06/12 às 19:09, o deploy do `b011fad24`.
- Commits que vão junto no passo 2: `9a518bb3d`, `f64a85279`, `65dd294b5` e `2438f8973`.
  - Decisão do coordenador: publicar tudo junto, MENOS o tutorial do Digo. A T7 está tirando do módulo o tutorial, as missões do Digo e o que restou de capítulo. O Otávio fica.
- Nada pediu senha nem passphrase.

## Passo 1: expectativas do teste (testes/integracao.js) — 0 FALHA (13/12, ~00:55)
Rodado depois da limpeza da T7 (`e61038814`):
- `integracao.js`: **583 de 583**;
- `lobby.js`: **52 de 52**.

As falhas antigas vinham de duas regras aprovadas em 11/12, ambas no commit `65dd294b5`:
- item 3: a rabiola comprada vai para a pipa equipada;
- item 17b: a linha não tem teto por nível no carretel, e com linha já instalada os metros somam.

Nenhuma falha real do servidor. Nenhuma checagem foi afrouxada; cada expectativa velha virou a checagem da regra nova:
- **Helper `rabiolaSolta`:** CONFERE que a rabiola comprada entra na pipa equipada e que a antiga volta solta. O montar usa a solta.
- **"não cabe no carretel 2"** passa a conferir duas coisas:
  - com a pipa nível 1, o conjunto é incompatível;
  - com uma Pipa nível 2 montada e equipada, a linha 3 entra com 80 m (sem teto).
- **"instalar outra linha: a anterior volta solta"** passa a ser "os metros somam e o rolinho some" (17b).
- **"linha 10 não cabe no carretel 9"** passa a ser "entra no carretel 9 com 300 m" (17b).
- **Checagens novas:** compra das peças, monta a Pipa nível 2, equipa a nível 2 e compra a linha 3.

## Clientes antigos (pedido do coordenador antes do passo 2)
- 0.1.0 (`a8a530221`) e 1.1.27 (`89a3f01ff`): nenhum chama `historia_*`. O `git grep` dos 6 nomes de rota não acha nada nas duas versões.
- Ninguém lê "campanha" do `conta_estado`: a campanha do cliente é a do save local, `EstadoDemo.campanha`.
- `servidor_jogador`: nenhum cliente chama.
- `tutorialFeito`, só na 1.1.27:
  - `RodaVila.cs:265` usa `?? r.tutorialFeito`, então não quebra;
  - `RodaVila.cs:266` zera o `tutorialOpcional`;
  - `JogoDesafioDigo.cs:79` exige `tutorialFeito || tutorialOpcional`, então no online o Digo da praça pode não aparecer até a próxima build. Não trava nem derruba.
- **Decisão do coordenador:** o efeito no Digo da praça na 1.1.27 é aceitável, porque não derruba e a próxima build no launcher resolve.

## Passo 2: atualizar_modulo.sh — FEITO (13/12, 00:44:52 → 00:46:05)
- Teste local dentro do script: 583 de 583.
- Módulo enviado; `modules` → `modules.anterior`; `docker compose restart nakama`.
- Nakama: "Startup done" às 00:46:04, RestartCount 0, healthy.
- `index.js` novo: 297.946 bytes, de 00:44. O anterior, de 06/12, ficou em `modules.anterior`.

## Passo 4: conferir — OK (00:46–00:48)
- `conferir.sh`:
  - serviços no ar;
  - HTTPS do healthcheck 200 em 0,019 s;
  - 29 GB livres, disco em 2%;
  - 0 erro do Nakama na última hora.
- Rotas registradas no log de partida:
  - presentes: amigos_lista/pedir/responder, grupo_estado/convidar/responder/cancelar/remover/sair, lobby_presenca, sala_entrar/sair, conta_estado, missoes_*, equip_instalar_linha;
  - nenhuma `historia_*`.
- 0 linha de error ou panic nos 5 min depois do restart.
- Teste com a conta beta (conta_estado/amigos_lista/grupo_estado): NÃO FEITO.
  - Precisa entrar com a senha guardada em `tools/online/segredos`, e a regra é parar quando algo pede senha.
  - O Eduardo faz o login: abre o jogo pelo launcher, entra no online e confere o lobby (saldo, amigos, grupo).
- Não foi preciso voltar o `modules.anterior`.

Para voltar atrás, se precisar:
1. pelo ssh, `cd /opt/pipaverse/nakama`;
2. `rm -rf modules && mv modules.anterior modules`;
3. `cd ..` e `docker compose restart nakama`.

## 2ª publicação — 13/12/2026, 03:25 (avatar_salvar, item 2b do CQ)

- **Antes:** às 03:24, `conferir.sh` OK (0 erro, HTTPS 200). Backup baixado: `tools/online/backups/nakama-2026-12-13_0300.sql.gz`.
- **Publicação:** `atualizar_modulo.sh` rodou das 03:25:21 às 03:26:31.
  - O teste local deu 583/583.
  - O Nakama voltou healthy, com 0 reinício.
  - O `index.js` novo tem 297.962 bytes e é idêntico ao build local (conferido com `cmp`).
  - O módulo anterior (00:44) ficou em `modules.anterior`.
- **Mudança:** o `avatar_salvar` agora recusa peça paga fora da posse também na primeira gravação.
  - lobby.js: 55/55.
  - integracao.js: 583/583.
- **Depois:** HTTPS 200; erros do Nakama: 0. O vigia de 5 min está abaixo.
- **Vigia 5 min (até 03:32):** restarts=0, healthy, 0 erro desde a publicação.
