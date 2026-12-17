# P08 — roteiro da vez do P08 (24/11). Trava do Unity na mão, RAM ≥ 6 GB, sem .PARAR_MEMORIA.
1. `bash prova_editor.sh antes`: Play por setores com save guardado. Liga o perfil da máquina fraca SÓ por reflexão
   (`Horizonte.Nivel = 0`: névoa até 108 m) e tira fotos dos pontos c11/c10 (de perto), da faixa sul (de longe) e da área vazia, no perfil
   fraco e no normal. Depois sai do Play, devolve o save (cmp) e roda `medir_cor.py antes`.
2. Fora do Play: `python aplicar_nevoa.py aplicar`, que troca só a linha do MixFog nos 4 shaders de chão (ChaoTerraGrama, ChaoNatural,
   PisoPraca, TerrenoMistura) relendo cada arquivo do disco. Esperar a reimportação; `p08_diag_editor.cs` deve dar erro=False.
3. `bash prova_editor.sh depois`, depois `medir_cor.py depois`. Critério: no perfil fraco o chão volta a ser "terra/grama (quente)"
   (R−B ≥ 20) e fica igual ao perfil normal.
4. `git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset` (caso o editor o regrave), soltar a trava e apagar a linha da fila.
Desfazer: `python aplicar_nevoa.py desfazer` (copia de volta de `antes/`). Não precisa regerar setores (só shader).
Descartadas: p08_corrigir_rug.cs e p08_corrigir_cor.cs (medida: textura e material certos).
