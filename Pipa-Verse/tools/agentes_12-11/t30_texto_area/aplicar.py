# t30: troca SÓ a classe NomeAreaHud (e põe using UnityEngine.UI) no LayoutHud.cs do disco, relido na hora.
import io, sys
alvo = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/GTA4/Mundo/LayoutHud.cs'
novo = io.open(r'D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t30_texto_area/LayoutHud_novo.cs', encoding='utf-8').read()
s = io.open(alvo, encoding='utf-8').read()
A = '    /// <summary>\n    /// MUN-13 — Nome do bairro'; B = '    /// <summary>MUN-13 — Caixa de área com nome'
if 'canto SUPERIOR ESQUERDO' in s or 'SUPERIOR ESQUERDO' in s: sys.exit('já aplicado')
i, j = s.index(A), s.index(B); ni, nj = novo.index(A), novo.index(B)
s = s[:i] + novo[ni:nj] + s[j:]
if 'using UnityEngine.UI;' not in s: s = s.replace('using UnityEngine;\n', 'using UnityEngine;\nusing UnityEngine.UI;\n', 1)
io.open(alvo, 'w', encoding='utf-8', newline='').write(s); print('aplicado')
