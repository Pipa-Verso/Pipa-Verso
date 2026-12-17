#!/bin/bash
# Integração completa da malha viária no Unity (07/10/2026), na ordem certa — fora do Play. Uso: bash malha/integrar_tudo.sh
# (depois de cidade_viaria.py). Cada passo imprime o resultado; para no primeiro erro de compilação/execução.
# Ordem e porquês:
#   rede_trafego.py           faixas/conexões/postes do trânsito (Resources/Trafego/rede_trafego.json)
#   exportar + raster_rede    malha e raster da rede nova
#   recorte_desfazer/exportar/recortar/aplicar   superfícies antigas recortadas sob a rede nova (devolve antes de recortar)
#   importar_malha_viaria     MalhaViaria (apaga o Preenchimento_frestas junto)
#   patamar_dump/corte_rampa/patamar_aplicar/corte_limpar   corte da Rampa Direita no Patamar_Medio (o recorte devolve o bloco
#                             inteiro: tem que refazer SEMPRE depois dele)
#   raster_asfalto, nav_assar mapa do asfalto e NavMesh
#   aberturas_restaurar + aberturas_assets (Praca, Parque, Centro) + casas_quadras + casas_detalhes + aberturas_instanciar
#                             (o instanciar refaz o grupo principal do zero: SEM o restaurar/assets antes, as janelas dos
#                             prédios dos bairros somem), abert_dist, vasos_auditar x2
#   auditar_frestas + preencher_frestas + importar_frestas   tampa frestas entre pisos (material da superfície vizinha)
# Depois das aberturas: aberturas_tirar_lojas.cs (zonas das 3 lojas novas da Vila: Wear (14;55,5), Pipas (25;55,5), Barbearia (38,65;55,2)).
# NUNCA: floresta_filtrar.py (obsoleto; a floresta é do floresta_tropical.cs).
cd "/d/Pipa Verse/Pipa-Verse/tools"
R(){ local r; r=$(timeout 1500 bash rs.sh $1 ${2:-1300} 2>&1 | grep -o '"result":"[^"]\{0,'${3:-160}'\}\|errorDetails":"[^"]\{0,300\}\|"message":"[^"]\{0,200\}'); echo "[$1] $r"; case "$r" in *errorDetails*|*ERRO*) exit 1;; esac; }
P(){ (cd malha && PYTHONIOENCODING=utf-8 python "$@" 2>&1 | tail -2) || exit 1; }
P rede_trafego.py
P exportar_malha_unity.py; P raster_rede.py
R recorte_desfazer.cs; R recorte_exportar.cs; P recortar.py; R recorte_aplicar.cs
R importar_malha_viaria.cs
R patamar_dump.cs 300; P corte_rampa.py; R patamar_aplicar.cs 300; R corte_limpar.cs 300
R raster_asfalto.cs; R nav_assar.cs
R aberturas_restaurar.cs 800
for b in Bairro_Praca Bairro_Parque Bairro_Centro; do echo $b > malha/unity/aberturas_bairro.txt; R aberturas_assets.cs 1400; done
echo 0 > malha/unity/casas_ini.txt
for i in $(seq 1 10); do R casas_quadras.cs 800; [ "$(cat malha/unity/casas_ini.txt)" = "FIM" ] && break; done
R casas_detalhes.cs 500; R aberturas_instanciar.cs 1400 300; R abert_dist.cs 200; R vasos_auditar.cs 800 300; R vasos_auditar.cs 800 300
R aberturas_tirar_lojas.cs 600 300   # 08/10 (pedido do Eduardo, sessão das fachadas): nada de vasos/janelas antigas na frente das lojas Wear, Pipas e Barbearia
R auditar_frestas.cs 1100; P preencher_frestas.py; R importar_frestas.cs 500
R auditoria_visual.cs 1400; R zfight_afundar.cs 900   # 08/10: preenchimento que encostar (< 3 mm) em piso de bairro desce 3 cm só ali
R salvar_cena.cs 200
echo "integração completa"
