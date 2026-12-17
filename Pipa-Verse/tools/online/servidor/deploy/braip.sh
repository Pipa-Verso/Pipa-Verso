#!/usr/bin/env bash
# Braip (venda de Rubis), rodando no PC (Git Bash):
#   bash deploy/braip.sh configurar   -> grava tools/online/segredos/braip.json no servidor (chave do Postback + planos)
#   bash deploy/braip.sh avisos       -> mostra os últimos avisos que a Braip mandou (sem a chave e sem CPF/telefone)
#   bash deploy/braip.sh url          -> mostra a URL que vai no Postback da Braip
#   bash deploy/braip.sh fundadores   -> lista quem doou (nível, total, grupo, beta) para chamar no grupo e liberar o beta
# Desde 06/12/2026 a Braip manda o Postback para https://pipa-verso.com/api/braip (Vercel), que repassa para /braip/postback.
# braip.json (nunca vai para o Git nem para o chat):
#   { "chave": "<chave do Postback da Braip>", "planos": { "<plano>": "rubi_80", ... }, "doacoes": { "<plano>": 50, ... },
#     "grupoLink": "https://chat.whatsapp.com/..." (opcional) }  -> planos e doações saem de landing_site/site/braip.json
# Pacotes que existem: rubi_100, rubi_550, rubi_1200, rubi_2600 (config.ts).
set -euo pipefail
ACAO="${1:-avisos}"
. "$(dirname "$0")/comum.sh" "${2:-}"
ENV="$("${SSH[@]}" "cat /opt/pipaverse/.env")"
valor() { echo "$ENV" | grep "^$1=" | cut -d= -f2-; }
BASE="https://$(valor DOMINIO_API)"
chamar() {   # $1 = rota, $2 = arquivo com o corpo JSON
  curl -fsS -X POST "$BASE/v2/rpc/$1?unwrap&http_key=$(valor HTTP_KEY)" --data-binary "@$2"
}
TMP="$(mktemp)"; trap 'rm -f "$TMP"' EXIT
case "$ACAO" in
  url)
    echo "URL do Postback na Braip: $BASE/braip/postback   (método POST)" ;;
  configurar)
    ARQ="$SEGREDOS/braip.json"
    [ -f "$ARQ" ] || { echo "falta $ARQ"; exit 1; }
    node -e '
      const fs=require("fs"); const c=JSON.parse(fs.readFileSync(process.argv[1],"utf8"));
      fs.writeFileSync(process.argv[2], JSON.stringify({segredo: process.argv[3], config: c}));
    ' "$ARQ" "$TMP" "$(valor SEGREDO_SITE)"
    chamar site_braip_config "$TMP" | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>console.log(JSON.stringify(JSON.parse(s),null,2)))' ;;
  avisos)
    printf '{"segredo":"%s"}' "$(valor SEGREDO_SITE)" > "$TMP"
    chamar site_braip_avisos "$TMP" | node -e '
      let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{const r=JSON.parse(s);
        console.log("configuração:", JSON.stringify(r.config.planos), "chave:", r.config.chave || "(nenhuma)");
        for (const a of r.avisos.slice(0,15)) console.log("\n" + new Date(a.quando).toLocaleString("pt-BR") + "  ->  " + a.resultado + "\n  " + JSON.stringify(a.aviso));
        if (!r.avisos.length) console.log("nenhum aviso da Braip ainda");})' ;;
  fundadores)
    printf '{"segredo":"%s"}' "$(valor SEGREDO_SITE)" > "$TMP"
    chamar site_braip_fundadores "$TMP" | node -e '
      let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{const f=JSON.parse(s).fundadores;
        if (!f.length) { console.log("nenhum fundador ainda"); return; }
        for (const x of f) console.log("nível " + x.nivel + "  R$ " + x.total + "  " + x.apelido + " <" + x.email + ">" + (x.grupo ? "  [grupo]" : "") + (x.beta ? "  [beta]" : ""));})' ;;
  *) echo "uso: $0 configurar|avisos|url|fundadores"; exit 1 ;;
esac
