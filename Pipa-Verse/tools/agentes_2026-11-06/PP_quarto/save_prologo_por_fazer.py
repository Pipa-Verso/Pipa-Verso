# PP: troca no save (cópia de teste; o original fica em save_orig e volta depois) prologoConcluido true -> false
import sys
p = sys.argv[1]; s = open(p, encoding='utf-8').read()
open(p, 'w', encoding='utf-8').write(s.replace('"prologoConcluido": true', '"prologoConcluido": false', 1)); print('save de teste: prólogo por fazer')
