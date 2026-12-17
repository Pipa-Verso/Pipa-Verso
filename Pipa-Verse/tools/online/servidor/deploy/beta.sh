#!/usr/bin/env bash
# Códigos do beta fechado, rodando no PC (Git Bash). IP: o salvo em tools/online/segredos/servidor_ip.txt (ou BETA_IP=<ip>).
#   bash deploy/beta.sh gerar <N> <lote>       -> cria N códigos (1 a 500) no lote e acrescenta em tools/online/segredos/beta_<lote>.csv
#   bash deploy/beta.sh listar [lote]          -> códigos (só os 4 últimos caracteres), lote, usado por quem e quando
#   bash deploy/beta.sh revogar <codigo|email> -> o código (e a conta que o usou) ou a conta perdem o acesso na hora
#   bash deploy/beta.sh abrir | fechar         -> abre ou fecha o beta para todos de uma vez
#   bash deploy/beta.sh versao <x.y.z>         -> versão mínima do jogo que o launcher exige ("" = qualquer)
#   bash deploy/beta.sh estado
# O código em claro só existe na resposta do "gerar" e no CSV (a pasta segredos/ nunca vai para o Git nem para o chat).
set -euo pipefail
ACAO="${1:-}"
. "$(dirname "$0")/comum.sh" "${BETA_IP:-}"
ENV="$("${SSH[@]}" "cat /opt/pipaverse/.env")"
valor() { echo "$ENV" | grep "^$1=" | cut -d= -f2-; }
BASE="https://$(valor DOMINIO_API)"
TMP="$(mktemp)"; trap 'rm -f "$TMP"' EXIT
# corpo JSON montado pelo node (o segredo vai no arquivo temporário, não na linha de comando)
corpo() { SEGREDO="$(valor SEGREDO_SITE)" node -e 'const [acao,...r]=process.argv.slice(1);const o={segredo:process.env.SEGREDO,acao};for(const kv of r){const i=kv.indexOf("=");const k=kv.slice(0,i),v=kv.slice(i+1);o[k]=k==="quantidade"?+v:v}process.stdout.write(JSON.stringify(o))' "$@" > "$TMP"; }
chamar() { curl -sS -X POST "$BASE/v2/rpc/admin_beta?unwrap&http_key=$(valor HTTP_KEY)" --data-binary "@$TMP"; }
mostrar() { node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{let j;try{j=JSON.parse(s)}catch(e){console.log(s);process.exit(1)}if(j.code||j.error){console.log("ERRO:",j.message||JSON.stringify(j));process.exit(1)}console.log(JSON.stringify(j,null,2))})'; }
case "$ACAO" in
  gerar)
    N="${2:-}"; LOTE="${3:-}"
    [[ "$N" =~ ^[0-9]+$ ]] && [ -n "$LOTE" ] || { echo "uso: $0 gerar <N> <lote>   (lote: letras minúsculas, números, - e _)"; exit 1; }
    corpo gerar "quantidade=$N" "lote=$LOTE"
    CSV="$SEGREDOS/beta_$LOTE.csv"
    chamar | CSV="$CSV" node -e '
      const fs=require("fs");let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{const j=JSON.parse(s);
        if(!j.codigos){console.log("ERRO:",j.message||s);process.exit(1)}
        const novo=!fs.existsSync(process.env.CSV);const quando=new Date().toISOString();
        fs.appendFileSync(process.env.CSV,(novo?"codigo,lote,gerado_em\n":"")+j.codigos.map(c=>c+","+j.lote+","+quando).join("\n")+"\n",{mode:0o600});
        console.log(j.codigos.length+" códigos do lote "+j.lote+" gravados em tools/online/segredos/"+require("path").basename(process.env.CSV));})' ;;
  listar)
    if [ -n "${2:-}" ]; then corpo listar "lote=$2"; else corpo listar; fi
    chamar | node -e '
      let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{const j=JSON.parse(s);if(!j.codigos){console.log("ERRO:",j.message||s);process.exit(1)}
        const d=t=>t?new Date(t).toLocaleString("pt-BR"):"";
        console.log("beta "+(j.aberto?"ABERTO":"FECHADO")+" | versão mínima: "+(j.versao_minima||"(qualquer)"));
        const lotes={};for(const c of j.codigos){const l=lotes[c.lote]=lotes[c.lote]||{t:0,u:0,r:0};l.t++;if(c.usado)l.u++;if(c.revogado)l.r++}
        for(const [n,l] of Object.entries(lotes))console.log("  lote "+n+": "+l.t+" códigos, "+l.u+" usados, "+l.r+" revogados");
        console.log("");
        for(const c of j.codigos)console.log(("PV-…"+c.dica).padEnd(10)+c.lote.padEnd(20)+(c.revogado?"REVOGADO ":c.usado?"usado    ":"livre    ")+(c.por?(c.por.email+" ("+c.por.apelido+") em "+d(c.quando)):""));
      })' ;;
  revogar)
    ALVO="${2:-}"; [ -n "$ALVO" ] || { echo "uso: $0 revogar <PV-XXXX-XXXX|email>"; exit 1; }
    if [[ "$ALVO" == *@* ]]; then corpo revogar "email=$ALVO"; else corpo revogar "codigo=$ALVO"; fi
    chamar | mostrar ;;
  abrir|fechar|estado)
    corpo "$ACAO"; chamar | mostrar ;;
  versao)
    corpo versao_minima "versao=${2:-}"; chamar | mostrar ;;
  *) sed -n '2,9p' "$0"; exit 1 ;;
esac
