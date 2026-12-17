#!/usr/bin/env bash
# Moderação do Modo Online (Termos, seção 11: aviso, silêncio no chat, suspensão e banimento), rodando no PC (Git Bash).
# IP: o salvo em tools/online/segredos/servidor_ip.txt (ou MODERAR_IP=<ip>). Quem modera: MODERADOR=<nome> (padrão: usuário do PC).
#   bash deploy/moderar.sh avisar    <email> "<motivo>"                         -> aviso que aparece no jogo
#   bash deploy/moderar.sh silenciar <email> <horas> "<motivo>"                 -> sem mandar mensagem no chat (0 = tira o silêncio)
#   bash deploy/moderar.sh suspender <email> <dias> "<motivo>"                  -> não entra no jogo/launcher até a data (0 = tira)
#   bash deploy/moderar.sh banir     <email> <trapaca|fraude|conduta> "<motivo>"-> bloqueia o login; trapaca/fraude perdem itens, Coins e Rubis
#   bash deploy/moderar.sh desbanir  <email> "<motivo>" [--restaurar]           -> SÓ para engano; --restaurar devolve o que o banimento tirou
#   bash deploy/moderar.sh historico <email>                                    -> situação e histórico (quem, quando, motivo)
#   bash deploy/moderar.sh oficial   <email> <sim|nao> "<motivo>"               -> marca de conta oficial (apelidos reservados do Digo)
# Tudo fica no histórico da conta no servidor. O SEGREDO_SITE é lido do servidor pelo SSH e vai num arquivo temporário (nunca na linha de comando).
set -euo pipefail
ACAO="${1:-}"
uso() { sed -n '2,11p' "$0"; exit 1; }
[ -n "$ACAO" ] || uso
. "$(dirname "$0")/comum.sh" "${MODERAR_IP:-}"
ENV="$("${SSH[@]}" "cat /opt/pipaverse/.env")"
valor() { echo "$ENV" | grep "^$1=" | cut -d= -f2-; }
BASE="https://$(valor DOMINIO_API)"
QUEM="${MODERADOR:-$(whoami 2>/dev/null || echo admin)}"
TMP="$(mktemp)"; trap 'rm -f "$TMP"' EXIT
# corpo JSON montado pelo node: chave=valor; números em horas/dias; restaurar/ligar viram booleano
corpo() { SEGREDO="$(valor SEGREDO_SITE)" QUEM="$QUEM" node -e '
  const [acao,...r]=process.argv.slice(1);const o={segredo:process.env.SEGREDO,acao,quem:process.env.QUEM};
  for(const kv of r){const i=kv.indexOf("=");const k=kv.slice(0,i),v=kv.slice(i+1);
    o[k]=(k==="horas"||k==="dias")?+v:(k==="restaurar"||k==="ligar")?v==="true":v}
  process.stdout.write(JSON.stringify(o))' "$@" > "$TMP"; }
chamar() { curl -sS -X POST "$BASE/v2/rpc/admin_moderar?unwrap&http_key=$(valor HTTP_KEY)" --data-binary "@$TMP"; }
mostrar() { node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{let j;try{j=JSON.parse(s)}catch(e){console.log(s);process.exit(1)}
  if(j.code||j.error){console.log("ERRO:",j.message||JSON.stringify(j));process.exit(1)}
  const d=t=>t?new Date(t).toLocaleString("pt-BR",{timeZone:"America/Sao_Paulo"}):"-";
  if(j.historico){
    console.log((j.apelido||"")+" <"+j.email+"> "+j.userId+(j.oficial?" [CONTA OFICIAL]":""));
    const e=j.estado||{};console.log("  banida: "+(e.banido?"SIM desde "+d(e.banidoEm):"não")+" | suspensa até: "+d(e.suspensoAte)+" | sem chat até: "+d(e.silenciadoAte)+" | avisos: "+((e.avisos||[]).length));
    for(const h of j.historico)console.log("  "+d(h.quando)+"  "+h.acao.padEnd(10)+(h.tipo?" ("+h.tipo+")":"")+(h.horas!==undefined?" "+h.horas+" h":"")+(h.dias!==undefined?" "+h.dias+" dia(s)":"")+"  por "+h.quem+": "+h.motivo+(h.confisco?"  [perdeu "+h.confisco.coins+" Coins, "+h.confisco.rubis+" Rubis"+(h.devolvido?", DEVOLVIDO":"")+"]":"")+(h.restaurado?"  [devolvido "+h.restaurado.coins+" Coins, "+h.restaurado.rubis+" Rubis]":""));
    return}
  const r=j.registro||{};console.log("feito: "+r.acao+" em "+j.userId+" por "+r.quem+(r.ate?" até "+d(r.ate):"")+(r.confisco?" | perdeu "+r.confisco.coins+" Coins e "+r.confisco.rubis+" Rubis":"")+(r.restaurado?" | devolvido "+r.restaurado.coins+" Coins e "+r.restaurado.rubis+" Rubis":""))})'; }
EMAIL="${2:-}"
[ -n "$EMAIL" ] || uso
case "$ACAO" in
  avisar)    [ -n "${3:-}" ] || uso; corpo avisar "email=$EMAIL" "motivo=$3" ;;
  silenciar) [[ "${3:-}" =~ ^[0-9]+$ ]] && [ -n "${4:-}" ] || uso; corpo silenciar "email=$EMAIL" "horas=$3" "motivo=$4" ;;
  suspender) [[ "${3:-}" =~ ^[0-9]+$ ]] && [ -n "${4:-}" ] || uso; corpo suspender "email=$EMAIL" "dias=$3" "motivo=$4" ;;
  banir)     [[ "${3:-}" =~ ^(trapaca|fraude|conduta)$ ]] && [ -n "${4:-}" ] || uso; corpo banir "email=$EMAIL" "tipo=$3" "motivo=$4" ;;
  desbanir)  [ -n "${3:-}" ] || uso; R=false; [ "${4:-}" = "--restaurar" ] && R=true; corpo desbanir "email=$EMAIL" "motivo=$3" "restaurar=$R" ;;
  historico) corpo historico "email=$EMAIL" ;;
  oficial)   [[ "${3:-}" =~ ^(sim|nao)$ ]] && [ -n "${4:-}" ] || uso; L=false; [ "$3" = sim ] && L=true; corpo oficial "email=$EMAIL" "ligar=$L" "motivo=$4" ;;
  *) uso ;;
esac
chamar | mostrar
