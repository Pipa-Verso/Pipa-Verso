#!/bin/bash
# Põe o motorista no Unity (só com o Unity FORA do Play): copia MotoristaVeiculo.cs, liga no TrafegoCidade, refaz prefabs.
set -e
S="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Trafego"
cp MotoristaVeiculo.cs "$S/MotoristaVeiculo.cs"
python - "$S/TrafegoCidade.cs" <<'PY'
import sys
p = sys.argv[1]; s = open(p, encoding='utf-8').read()
if "MotoristaVeiculo" not in s:
    old = "                motoristas.Add(m); criados++;"
    new = old + "\n#if GENIES_SDK\n                if (MotoristaVeiculo.Tem(modelo)) go.AddComponent<MotoristaVeiculo>().Configurar(m, modelo);   // 06/10: motorista ao volante\n#endif"
    assert old in s; s = s.replace(old, new); open(p, 'w', encoding='utf-8').write(s); print("TrafegoCidade ligado")
PY
