#!/bin/bash
# 11/11/2026 (agente 1B): SÓ DEPOIS DO "APROVADO" do Eduardo para (a) a quadrada nova tingível + rasgada
# (cenarios/pipa_realista/Pipa_Quadrada_PARA_APROVAR_2026-11-11.blend) e (b) as 16 quadradas das referências corrigidas
# (cenarios/pipa_realista/Pipas_Modelos_Referencia.blend: ponta da vareta e formato da r6 iguais às fotos, rabiola nas de seda).
# Exporta tudo no Blender visível (fila do modelos_ref; precisa de um Blender aberto com tools/historia/cap2/pipa/modelos_ref/blender_fila.py)
# e prepara os arquivos que o instalar2.sh leva ao Unity. Não mexe no Unity.
set -e
M="D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref"; B="D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B"
EXPM="D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/export"
# 11/11 (1C): as 16 quadradas + as 8 personalizadas que ganharam rabiola nova
Q24="['Raia_estrela_laranja','Raia_raios_rosa','Raia_faixas_azul','Raia_chevron','Raia_cruz_azul','Raia_estrela_roxa','Plastico_rosa_preto','Plastico_azul','Plastico_amarelo_preto','Plastico_verde_preto','Plastico_rosa','Plastico_amarelo','Plastico_laranja','Plastico_preto_laranja','Plastico_azul_escuro','Plastico_azul_laranja','Andorinha','Andorinha_arco_iris','Cobra','Libelula','Passaro','Patang','Peixe_delta','Sereia']"
cd "$M"
# 11/11 (1C): só guarda o "antes" se o relatorio do export tem as 49 (numa 2ª rodada ele pode ter só as 24 de um export parcial)
python -c "import json,sys; sys.exit(0 if len(json.load(open(r'$EXPM/relatorio.json', encoding='utf-8'))) >= 49 else 1)" && { cp "$EXPM/relatorio.json" "$B/relatorio_antes.json"; cp "$EXPM/materiais.json" "$B/materiais_antes.json"; } || echo "relatorio_antes mantido"
# 11/11 (1C): o open_mainfile vai num item SEPARADO da fila. No mesmo script o bpy.context fica sem janela/view layer
# (sem active_object): foi isso que derrubou cauda_ossos.py:70 (mode_set) e exportar_quadrada.py:60 na 1ª rodada.
cat > _abrir_ref.py <<XEOF
import bpy
bpy.ops.wm.open_mainfile(filepath="D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/Pipas_Modelos_Referencia_APROVADO_2026-11-11.blend")
XEOF
bash bl.sh _abrir_ref.py 300 | tail -2
cat > _exp24.py <<XEOF
import bpy
exec(compile(open("$M/exportar_unity.py", encoding="utf-8").read(), "exportar_unity.py", "exec"), {"__name__": "__fila__", "bpy": bpy, "SO": $Q24})
XEOF
bash bl.sh _exp24.py 2400 | grep -v INFO | tail -30
python - <<XEOF
import json
a = json.load(open(r"$B/relatorio_antes.json", encoding="utf-8")); n = json.load(open(r"$EXPM/relatorio.json", encoding="utf-8"))
a.update(n); json.dump(a, open(r"$EXPM/relatorio.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1); print("relatorio", len(a))
a = json.load(open(r"$B/materiais_antes.json", encoding="utf-8")); n = json.load(open(r"$EXPM/materiais.json", encoding="utf-8"))
a.update(n); json.dump(a, open(r"$EXPM/materiais.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1); print("materiais", len(a))
XEOF
cat > _abrir_quad.py <<XEOF
import bpy
bpy.ops.wm.open_mainfile(filepath="D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/Pipa_Quadrada_APROVADO_2026-11-11.blend")
XEOF
bash bl.sh _abrir_quad.py 300 | tail -2
cat > _expquad.py <<XEOF
import bpy
exec(compile(open("$B/blender/quadrada/exportar_quadrada.py", encoding="utf-8").read(), "exportar_quadrada.py", "exec"), {"__name__": "__fila__", "bpy": bpy})
XEOF
bash bl.sh _expquad.py 1500 | grep -v INFO | tail -15
bash bl.sh _abrir_quad.py 300 | tail -2
python preparar_unity.py | tail -3
python - <<XEOF
import json
d = json.load(open(r"D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/unity/catalogo.json", encoding="utf-8"))
sai = {"Losango_chevron", "Losango_quatro", "Losango_listrado", "Losango_arco_iris", "Losango_degrade"}
d["pipas"] = [p for p in d["pipas"] if p["modelo"] not in sai]
import os; os.makedirs(r"$B/unity2/Resources/PipasModelos", exist_ok=True)
open(r"$B/unity2/Resources/PipasModelos/catalogo.json", "wb").write(json.dumps(d, ensure_ascii=False, indent=1).replace("\n", "\r\n").encode("utf-8"))
print("catálogo", len(d["pipas"]))
XEOF
echo "PRONTO: agora (com ordem) bash pipas_3varetas/1B/instalar2.sh"
