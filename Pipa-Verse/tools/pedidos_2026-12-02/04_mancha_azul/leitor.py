"""Item 04: leitor de malha Unity .asset (texto) reaproveitado do normais_celula.py: ler(path) -> (pos, normal, cor, [tris por submalha])."""
import sys, os
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'normais_celula.py'), encoding='utf-8').read().split('out = open')[0]
exec(_src)
