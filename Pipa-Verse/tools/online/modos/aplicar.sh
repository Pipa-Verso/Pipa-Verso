#!/usr/bin/env bash
# Modo Online (01/12/2026, 2ª leva): lojas pelo servidor, entrada pelo launcher (--bilhete), missão de boas-vindas da mochila
# e o cliente online (Scripts/Online). Leva de tools/online/modos/novo/ para o Assets do Unity SÓ o que muda em relação ao
# Assets de hoje.
#
# Quem roda: SÓ quem tiver a trava do Unity (tools/.trava_unity) e com o Unity FORA do Play.
#   bash tools/online/modos/aplicar.sh --fora-do-play            aplica
#   bash tools/online/modos/aplicar.sh --fora-do-play --desfazer  volta os originais (antes/) e apaga os arquivos novos (+ .meta)
#
# antes/ = cópia do Assets de 01/12/2026 (depois da 1ª leva, Modo História × Modo Online, que JÁ está aplicada). Antes de copiar,
# confere que cada arquivo alterado no Assets ainda é igual ao de antes/; se alguém mexeu depois, para sem copiar nada
# (refazer a mudança em cima da versão nova, nunca sobrescrever).
#
# Em novo/ também ficam os arquivos da 1ª leva que NÃO mudaram de novo (IGUAIS abaixo: já estão no Assets, idênticos). O script
# não copia nenhum deles; só confere que continuam iguais (aviso, não para).
set -euo pipefail

AQUI="$(cd "$(dirname "$0")" && pwd)"
RAIZ="$(cd "$AQUI/../../.." && pwd)"
UNITY="$RAIZ/PipaVerse-Unity63"
TRAVA="$RAIZ/tools/.trava_unity"

FORA_DO_PLAY=0; DESFAZER=0
for a in "$@"; do
  case "$a" in
    --fora-do-play) FORA_DO_PLAY=1 ;;
    --desfazer) DESFAZER=1 ;;
    *) echo "argumento desconhecido: $a"; exit 2 ;;
  esac
done

[ -d "$TRAVA" ] || { echo "PARADO: sem a trava ($TRAVA). Pegue a trava (mkdir) antes de gravar no Assets."; exit 1; }
[ "$FORA_DO_PLAY" = 1 ] || { echo "PARADO: confirme que o Unity está fora do Play passando --fora-do-play."; exit 1; }

# alterados nesta leva (existem no Assets, em antes/ e em novo/)
ALTERADOS=(
  Assets/PipaVerse/Scripts/Bike/JogoRecuperarBike.cs
  Assets/PipaVerse/Scripts/Demo/Inventario.cs
  Assets/PipaVerse/Scripts/Demo/InventarioManobrasBag.cs
  Assets/PipaVerse/Scripts/Demo/InventarioManobrasPipa.cs
  Assets/PipaVerse/Scripts/Demo/InventarioRodas.cs
  Assets/PipaVerse/Scripts/Demo/MenuInicial.cs
  Assets/PipaVerse/Scripts/Demo/TelaAbertura.cs
  Assets/PipaVerse/Scripts/JogoDemo.cs
  Assets/PipaVerse/Scripts/JogoDiarias.cs
)
# novos (só em novo/): o Unity cria os .meta ao importar
NOVOS=(
  Assets/PipaVerse/Resources/Online/servidor.json
  Assets/PipaVerse/Scripts/JogoBoasVindas.cs
  Assets/PipaVerse/Scripts/Online/ArmazenamentoSessao.cs
  Assets/PipaVerse/Scripts/Online/ClienteServidor.cs
  Assets/PipaVerse/Scripts/Online/ConfigServidor.cs
  Assets/PipaVerse/Scripts/Online/ContaOnline.cs
  Assets/PipaVerse/Scripts/Online/ErroOnline.cs
  Assets/PipaVerse/Scripts/Online/ModelosOnline.cs
  Assets/PipaVerse/Scripts/Online/SessaoOnline.cs
  Assets/PipaVerse/Scripts/Online/TransporteHttp.cs
  Assets/PipaVerse/Scripts/Online/Unity/ArmazenamentoPlayerPrefs.cs
  Assets/PipaVerse/Scripts/Online/Unity/EntradaOnline.cs
  Assets/PipaVerse/Scripts/Online/Unity/LojaServidor.cs
  Assets/PipaVerse/Scripts/Online/Unity/OnlineJogo.cs
  Assets/PipaVerse/Scripts/Online/Unity/TransporteUnity.cs
)
# pastas novas (o desfazer apaga se ficarem vazias, com o .meta delas)
PASTAS_NOVAS=( Assets/PipaVerse/Scripts/Online/Unity Assets/PipaVerse/Scripts/Online Assets/PipaVerse/Resources/Online )
# 1ª leva, já no Assets e iguais (não são copiados)
IGUAIS=(
  Assets/PipaVerse/Scripts/Demo/EstadoDemo.cs
  Assets/PipaVerse/Scripts/Demo/Missao.cs
  Assets/PipaVerse/Scripts/Jogo.cs
  Assets/PipaVerse/Scripts/JogoMarcadores.cs
  Assets/PipaVerse/Scripts/ModoJogo.cs
)

if [ "$DESFAZER" = 1 ]; then
  for f in "${ALTERADOS[@]}" "${NOVOS[@]}"; do
    [ ! -e "$UNITY/$f" ] || cmp -s "$UNITY/$f" "$AQUI/novo/$f" || { echo "PARADO: $f no Assets não é o aplicado (mudou depois). Nada desfeito."; exit 1; }
  done
  for f in "${ALTERADOS[@]}"; do cp "$AQUI/antes/$f" "$UNITY/$f"; echo "voltou: $f"; done
  for f in "${NOVOS[@]}"; do rm -f "$UNITY/$f" "$UNITY/$f.meta"; echo "apagado: $f"; done
  for d in "${PASTAS_NOVAS[@]}"; do
    if [ -d "$UNITY/$d" ] && [ -z "$(ls -A "$UNITY/$d")" ]; then rmdir "$UNITY/$d"; rm -f "$UNITY/$d.meta"; echo "pasta apagada: $d"; fi
  done
  echo "DESFEITO. Volte ao Unity (fora do Play) para ele recompilar."
  exit 0
fi

for f in "${ALTERADOS[@]}"; do
  [ -f "$AQUI/novo/$f" ] || { echo "PARADO: falta novo/$f"; exit 1; }
  [ -f "$AQUI/antes/$f" ] || { echo "PARADO: falta antes/$f"; exit 1; }
  cmp -s "$UNITY/$f" "$AQUI/antes/$f" || { echo "PARADO: $f no Assets mudou desde a cópia em antes/. Nada copiado."; exit 1; }
done
for f in "${NOVOS[@]}"; do
  [ -f "$AQUI/novo/$f" ] || { echo "PARADO: falta novo/$f"; exit 1; }
  [ ! -e "$UNITY/$f" ] || cmp -s "$UNITY/$f" "$AQUI/novo/$f" || { echo "PARADO: já existe outro $f no Assets. Nada copiado."; exit 1; }
done
for f in "${IGUAIS[@]}"; do
  cmp -s "$UNITY/$f" "$AQUI/novo/$f" || echo "AVISO: $f no Assets não é mais igual ao novo/ (não é copiado por este script)."
done

for f in "${ALTERADOS[@]}" "${NOVOS[@]}"; do
  mkdir -p "$(dirname "$UNITY/$f")"
  cp "$AQUI/novo/$f" "$UNITY/$f"
  echo "copiado: $f"
done
echo "APLICADO (${#ALTERADOS[@]} alterados, ${#NOVOS[@]} novos). O Unity cria os .meta ao importar. Solte a trava (rmdir $TRAVA) depois da recompilação."
