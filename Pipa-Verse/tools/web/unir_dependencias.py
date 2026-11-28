# 16/11/2026: une a lista nova (web_medir.cs) com a anterior, só com arquivos que ainda existem — nada que já ia para a cópia some.
import os, shutil, time
AQUI = os.path.dirname(os.path.abspath(__file__)); O = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
ant = os.path.join(AQUI, 'dependencias_anterior.txt')
a = [l.strip() for l in open(ant, encoding='utf-8') if l.strip()] if os.path.exists(ant) else []
b = [l.strip() for l in open(os.path.join(AQUI, 'dependencias.txt'), encoding='utf-8') if l.strip()]
u = sorted(set(x for x in a + b if os.path.exists(os.path.join(O, x))))
open(os.path.join(AQUI, 'dependencias.txt'), 'w', encoding='utf-8').write('\n'.join(u) + '\n')
print(f'dependências: anterior {len(a)}, nova {len(b)}, união {len(u)}, novas {len(set(b) - set(a))}')
