# Carteiro (e-mails do beta)

O Nakama não fala SMTP. Quando alguém se cadastra, pede outro código ou esqueceu a senha, o Nakama chama
`http://carteiro:8025/enviar` (rede interna do Docker, sem porta aberta para fora, com o segredo `SEGREDO_CARTEIRO`)
e o carteiro manda o e-mail com o código de 6 números.

## Para os e-mails saírem de verdade

No servidor, em `/opt/pipaverse/.env` (o `instalar.sh` já cria as linhas vazias):

```
SMTP_USUARIO=nao-responda@pipa-verso.com
SMTP_SENHA=<senha de app do Google, SEM espaços>
SMTP_REMETENTE=nao-responda@pipa-verso.com
```

- A senha de app sai em Conta Google > Segurança > Senhas de app (precisa da verificação em 2 etapas ligada).
  O Google mostra em 4 grupos com espaço: grave **sem os espaços** (o `.env` é lido pelo shell).
- Servidor: `smtp.gmail.com`, porta 587 (STARTTLS). Para outro provedor: `SMTP_HOST` e `SMTP_PORTA` no `.env`
  e no `docker-compose.yml`.
- Depois de mudar o `.env`: `cd /opt/pipaverse && docker compose up -d carteiro`.
- Para não cair no spam: SPF e DKIM do domínio no DNS (etapa 2 do plano do beta).

## ATENÇÃO: sem SMTP nenhum e-mail sai

Com `SMTP_USUARIO` ou `SMTP_SENHA` vazios, o carteiro **não envia nada**: só grava no log do container uma linha
`CODIGO tipo=... para=... codigo=...`. Isso serve **só para teste** (o jogador não recebe o código e não consegue
confirmar o e-mail). Ver o log: `docker compose logs carteiro`.

Endereços terminados em `@teste.pv` (contas dos testes automáticos; o domínio não existe) nunca são enviados, mesmo
com SMTP: o código vai para o log, e é de lá que o `deploy/testar_servidor.sh` lê pelo SSH.
