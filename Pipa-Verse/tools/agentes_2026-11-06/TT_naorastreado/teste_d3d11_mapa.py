# -*- coding: utf-8 -*-
"""Agente TT: cria 1 GB de texturas D3D11 IMMUTABLE e mapeia o PROPRIO processo (familias de blocos do driver)."""
import os, sys, subprocess, runpy
sys.argv = ['x']
g = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'teste_d3d11_copia.py'), run_name='lib')
