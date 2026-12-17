# Contrato do beta: servidor x site x launcher x jogo

Servidor: Nakama 3.41 (`tools/online/servidor/modulo/src/beta.ts`). Plano: `PipaVerse_Plano_Beta.html`, etapa 3.
Endereço provisório: `https://187-53-112-93.sslip.io` (depois `https://api.pipa-verso.com`). Abaixo, `<api>`.

## Erros (todas as rotas do beta e a trava geral)

**Mudança forçada em relação ao combinado:** o Nakama não deixa a rota escolher o corpo do erro. Ele sempre devolve o
envelope dele, e o `message` é um **texto JSON** com o erro do contrato:

```
HTTP 400 | 403 | 429
{"code": 3, "error": ..., "message": "{\"erro\":\"codigo_invalido\",\"mensagem\":\"Código do beta inválido. Confira e tente de novo.\"}"}
```

O cliente faz `JSON.parse(corpo.message)` e obtém `{"erro":"<slug>","mensagem":"<texto pt-BR para o jogador>"}`.
`erro` é para o programa decidir; `mensagem` pode ir direto na tela. HTTP: 400 = pedido/código errado (code 3),
403 = proibido (code 7), 429 = espere (code 8). Fora disso: 401 = sessão vencida/inválida (do próprio Nakama, sem JSON
dentro do `message`), 5xx = servidor fora do ar.

## Rotas públicas (sem sessão)

`POST https://<api>/publico/<nome>`, corpo JSON, `Content-Type: application/json`. O Caddy reescreve para
`/v2/rpc/publico_<nome>?unwrap&http_key=...` (a http_key nunca sai do servidor; não existe nenhuma outra rota em
`/publico/`, e GET dá 404). Chamada com sessão (direto em `/v2/rpc/publico_*` com `Authorization: Bearer`) é recusada
com `rota_publica` (403). CORS liberado (`Access-Control-Allow-Origin: *`), então o site pode chamar do navegador.

| Rota | Pedido | Resposta 200 | Erros |
|---|---|---|---|
| `apelido_disponivel` | `{apelido}` | `{disponivel:true}` ou `{disponivel:false, motivo:"em_uso"|"reservado"}` | `apelido_invalido` (400) |
| `cadastrar` | `{apelido, email, senha, nascimento:"AAAA-MM-DD", telefone? , aceite:true, turnstile}` | `{ok:true}` | `apelido_invalido`, `apelido_reservado`, `email_invalido`, `senha_curta`, `senha_longa`, `nascimento_invalido`, `aceite_obrigatorio`, `robo`, `idade_minima`, `email_em_uso`, `cadastro_falhou` (400) |
| `confirmar_email` | `{email, codigo:"123456"}` | `{ok:true}` | `codigo_invalido`, `codigo_vencido` (400), `tentativas_esgotadas` (429) |
| `reenviar_codigo` | `{email}` | `{ok:true}` | `email_invalido`, `email_indisponivel` (400), `aguarde`, `limite_diario` (429) |
| `senha_esqueci` | `{email}` | `{ok:true}` (sempre, tenha conta ou não) | `email_invalido` (400) |
| `senha_trocar` | `{email, codigo, senha_nova}` | `{ok:true}` | `senha_curta`, `senha_longa`, `codigo_invalido`, `codigo_vencido` (400), `tentativas_esgotadas` (429) |
| `bilhete_trocar` | `{bilhete}` | `{token, refresh_token, expira}` | `bilhete_invalido`, `bilhete_vencido` (403), `sem_beta`, `beta_fechado`, `email_nao_confirmado`, `conta_suspensa`, `conta_banida` (403), `sessao_indisponivel` (400) |

Regras:
- **cadastrar**: apelido 3 a 20 letras/números/espaço/`_.-`, sem palavrão (mesmo filtro do chat); e-mail de 10 a 255
  caracteres (limite do Nakama), guardado em minúsculas; senha de 8 a 72 caracteres; idade mínima `IDADE_MINIMA_BETA`
  (vazio = 18); `aceite` precisa ser `true` (guarda a data do aceite). A conta nasce com o e-mail **não confirmado** e o
  código de 6 números sai por e-mail (esse envio conta no limite de 5 por dia). A data de nascimento vira a faixa de
  idade do jogo e não muda depois.
- `telefone` é opcional no cadastro e, quando informado, é validado e guardado em `beta_acesso/estado` com leitura privada.
  Para doar, a conta precisa salvar um telefone; o convite futuro pelo WhatsApp tem consentimento independente e opcional.
- **turnstile**: token do widget Cloudflare Turnstile, conferido no servidor com `TURNSTILE_SEGREDO`. Com o segredo
  vazio, só o token `"teste-local"` passa (e o servidor avisa no log). Os testes automáticos usam um token assinado com
  o SEGREDO_SITE (`pv-teste.<exp>.<hmac>`), que só quem tem o segredo consegue fazer.
- **Código do e-mail**: 6 números, vale 30 min, 5 tentativas (a 6ª dá `tentativas_esgotadas` até pedir outro). Novo
  código: no máximo 1 por minuto e 5 por dia (dia de São Paulo). `confirmar_email` de e-mail já confirmado: `{ok:true}`.
  `reenviar_codigo` de e-mail sem conta ou já confirmado: `{ok:true}` sem mandar nada.
- **senha_trocar** confirma o e-mail também (o código chegou nele) e derruba todas as sessões abertas da conta.
- **bilhete_trocar**: bilhete de uso único, vence em 60 s. Reusado ou forjado: `bilhete_invalido`. `expira` = fim do
  token em segundos Unix (o token vale 2 h; o `refresh_token` renova pelo `/v2/account/session/refresh` normal do
  Nakama, por 30 dias). A sessão é uma sessão comum do Nakama.

## Login do launcher (nativo do Nakama)

`POST https://<api>/v2/account/authenticate/email?create=false`, `Authorization: Basic base64(<server_key>:)`,
corpo `{"email":"...","password":"..."}` -> `{token, refresh_token, created:false}`.

| Situação | Resposta |
|---|---|
| `create=true` | 403 `cadastro_pelo_site` (conta nova só pelo site) |
| e-mail ou senha errados, ou e-mail sem conta | 400 `credenciais_invalidas` |
| senha certa, e-mail não confirmado | 403 `email_nao_confirmado` |
| ok | 200 com a sessão |

Sem o parâmetro `create` funciona igual a `create=false` (nunca cria conta). Login por usuário (sem e-mail) é recusado.
Ligar/trocar e-mail pela API do Nakama (`/v2/account/link/email`, `unlink/email`) é proibido.

## Rotas com sessão (`Authorization: Bearer <token>`), fora da trava

`POST https://<api>/v2/rpc/<rota>?unwrap`, corpo JSON (`{}` quando não tem pedido).

| Rota | Pedido | Resposta 200 | Erros |
|---|---|---|---|
| `conta_situacao` | — | `{apelido, email_confirmado, beta, versao_minima, beta_aberto}` | — |
| `conta_apoiador_telefone` | `{}` para ler; `{telefone, conviteWhatsapp}` para salvar; `{remover:true}` para apagar | `{telefone, conviteWhatsapp}` | `telefone_obrigatorio`, `telefone_invalido`, `convite_invalido` (400) |
| `download_link` | — | `{url, expira}` | `email_nao_confirmado` (403), `downloads_indisponiveis` (400) |
| `beta_ativar` | `{codigo}` | `{ok:true}` | `codigo_invalido`, `codigo_usado` (400), `tentativas_esgotadas` (429), `beta_fechado`, `email_nao_confirmado`, `conta_revogada` (403) |
| `launcher_bilhete` | — | `{bilhete, expira_em_s: 60}` | `email_nao_confirmado`, `beta_fechado`, `sem_beta` (403) |

- `conta_situacao`: `beta` = a conta tem código ativo (não revogado); `versao_minima` = texto (`""` = qualquer), gravado
  por `deploy/beta.sh versao`. **Acréscimo:** `beta_aberto` (false quando o beta foi fechado para todos).
- `conta_apoiador_telefone`: exige sessão, lê e altera apenas o telefone da própria conta. Aceita telefone brasileiro com DDD e
  salva no formato `+55...`, em `beta_acesso/estado` com leitura e gravação privadas. `conviteWhatsapp` é consentimento opcional,
  independente do telefone; `{remover:true}` apaga telefone e consentimento.
- `download_link`: URL GET pré-assinada (S3 SigV4) do Cloudflare R2, `https://<R2_CONTA>.r2.cloudflarestorage.com/<R2_BALDE>/<R2_OBJETO_INSTALADOR>?X-Amz-...`,
  válida 15 min; `expira` em segundos Unix. Sem as variáveis `R2_*`: `downloads_indisponiveis`.
- `beta_ativar`: formato `PV-XXXX-XXXX`, alfabeto de 31 (`23456789ABCDEFGHJKMNPQRSTUVWXYZ`, sem 0 O 1 I L); aceita
  minúsculas, sem traço e sem o `PV`. Código revogado ou que não existe: `codigo_invalido`. 5 erros (inválido ou usado)
  por conta na mesma hora: a partir daí `tentativas_esgotadas` por 1 hora, mesmo com código bom. Conta que já é do beta
  recebe `{ok:true}` sem gastar o código. **Acréscimo:** `conta_revogada` (conta tirada do beta pelo admin não ativa outro).
- `launcher_bilhete`: o launcher abre o jogo com o bilhete (ex.: `--bilhete <bilhete>`); o jogo chama `bilhete_trocar`.
  Um bilhete vivo por conta (pedir outro invalida o anterior).

## Moderação (01/12/2026, Termos seção 11)

Na trava geral, no login do launcher (`/v2/account/authenticate/email`), no `launcher_bilhete` e no `bilhete_trocar`, depois do
e-mail confirmado: `conta_suspensa` (403, a `mensagem` traz a data e o motivo) e `conta_banida` (403; o ban é o do próprio Nakama).
Silenciado: o chat recusa mandar mensagem. `apelido_reservado` (400, cadastro): nome do Digo e disfarces (só a conta oficial).
Administração: `admin_moderar` (http_key + SEGREDO_SITE), só pelo `deploy/moderar.sh` (avisar, silenciar, suspender, banir,
desbanir, historico, oficial). O jogo vê `moderacao {avisos, silenciadoAte, suspensoAte}` no `conta_estado`.

## Trava geral

Toda rota do jogo que já existia (conta_estado, lojas, carteira, equipamento, história, diárias, cidade, troca...) e o
chat em tempo real recusam, nesta ordem:
1. e-mail não confirmado -> 403 `email_nao_confirmado`
2. beta fechado -> 403 `beta_fechado`
3. conta sem código do beta (ou revogada) -> 403 `sem_beta`

Fica fora da trava: as rotas acima, as de servidor (`servidor_*`, `site_*`, `braip_postback`) e `admin_beta`.

## admin_beta (só `deploy/beta.sh`)

`POST /v2/rpc/admin_beta?unwrap&http_key=...` com `{segredo: SEGREDO_SITE, acao, ...}`:
`gerar {quantidade 1..500, lote}` -> `{lote, codigos}` (o código em claro só aparece aqui; o servidor guarda só o HMAC),
`listar {lote?}`, `revogar {codigo}` ou `{email}`, `abrir`, `fechar`, `versao_minima {versao}`, `estado`.

## Variáveis no servidor (`/opt/pipaverse/.env`, criadas vazias pelo instalar.sh)

| Variável | Vazia | Para que serve |
|---|---|---|
| `TURNSTILE_SEGREDO` | cadastro só com o token `teste-local` | segredo do Cloudflare Turnstile (a chave do site vai no HTML do site) |
| `IDADE_MINIMA_BETA` | 18 | idade mínima do cadastro |
| `R2_CONTA`, `R2_CHAVE_ID`, `R2_CHAVE_SEGREDO`, `R2_BALDE`, `R2_OBJETO_INSTALADOR` | `downloads_indisponiveis` | link do instalador |
| `SMTP_USUARIO`, `SMTP_SENHA`, `SMTP_REMETENTE` | nenhum e-mail sai; o código só vai para o log do carteiro | e-mail pelo Google Workspace (`smtp.gmail.com:587`) |
| `SEGREDO_CARTEIRO` | (gerada sozinha) | Nakama -> carteiro |

Depois de preencher: `bash deploy/enviar.sh <ip> auto <email>` (reinstalação segura) ou, no servidor,
`cd /opt/pipaverse && bash instalar.sh auto <email>`. O SMTP sozinho: `docker compose up -d carteiro`.

## Painel web das chaves

`https://pipa-verso.com/admin/chaves` (`landing_site/public/admin/chaves.html`, reescrita por `landing_site/vercel.json`) ->
`/api/admin-beta` (função em `landing_site/api/admin-beta.js`) -> `admin_beta`. O painel usa login próprio (`auth_admin_token`),
com senha conferida por hash scrypt e sessão assinada em cookie HttpOnly; `PAINEL_USUARIO`, `PAINEL_SENHA_HASH` e `PAINEL_SEGREDO`
ficam nas variáveis protegidas da Vercel.
`BETA_HTTP_KEY` e `BETA_SEGREDO_SITE` também ficam só na Vercel (copiados do `.env` do servidor). Ao trocar os segredos no
servidor, atualizar as variáveis correspondentes na Vercel.
