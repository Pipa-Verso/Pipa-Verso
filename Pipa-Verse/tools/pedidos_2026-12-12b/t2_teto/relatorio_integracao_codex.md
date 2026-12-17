# T2 — integração offline das malhas no asset Unity

Data: 13/12/2026. Escopo: somente o teto T2, sem executar Unity, Blender, Play ou builds.

## Resultado

- O asset em `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Casas.asset` contém a correção reproduzida pelo script T2 a partir do backup original: 35 regiões em 33 malhas, incluindo G123 (dois blocos) e G75 (laje e telhado). O MD5 do asset atual coincide com a saída reproduzida pelo script.
- O `pecas.py` detectava 36 regiões sob cubos em 34 malhas, incluindo G122. Depois da integração, detecta só a G122 (4,2 m²), explicitamente excluída porque a cena usa outra malha.
- `laje_check2.py` encontra após a mudança quatro pequenos vazios já classificados no plano como fora do defeito: duas placas/aberturas da G4 (3,61 m² no total), uma da G38 (1,81 m²) e uma da G72 (1,81 m²). Nenhum está sob cubo nem contém a tampa colorida que motivou T2.
- Foram acrescentados 80 triângulos a 3.933 triângulos existentes nas 33 malhas (2,034% no agregado). As malhas e submalhas preservaram os triângulos antigos. O acréscimo por malha aparece em `evidencias_codex/verificacao_estrutural.txt`; quatro telhados pequenos partem de 11 triângulos e recebem um triângulo cada (9,1% individual, apesar do agregado dentro de 5%).
- O gerador agora remove somente faces cujos vértices estão todos dentro do volume do cubo. O caminho raiz `D:\Pipa Verse\Pipa-Verse` já era uma alteração local anterior e foi preservado.

## Proteção e hashes

- Backup anterior às alterações: `antes/Vila_Casas_antes_integracao.asset`.
- Asset antes — MD5 `b8a18044890c5d18a6d8f520cecd6089`; SHA-256 `b753a8f50e011024f3229b08eddbc34116134034abd6e350e422cae8a5daa661`.
- Asset atual — MD5 `7e4bd20710676cea71b550bc46e879f8`; SHA-256 `391b893841e10d9b7096cddb038f9120a633b7880a775c8def8e0b42f4a928e7`.
- O arquivo de referência final `APROVAR_teto_2026-12-12.blend` existe; SHA-256 `01962b38c539e1ca2bf6f4a7ca126dd0adeb11e6c8a1c98ef549ce9a5f8b84df`. O veredito CQ mais recente registra aprovação visual no Blender.

## Validações executadas

1. Analisadores T2 `pecas.py` antes (backup): 46 regiões totais, 36 sob cubos, 34 malhas, 614,5 m².
2. `pecas.py` depois (asset atual): 11 regiões totais, 1 sob cubo, 1 malha, 4,2 m² — somente G122, fora de escopo.
3. `laje_check2.py` antes: 34 malhas com topo incompleto, 619,3 m²; depois: quatro sobras de G4/G38/G72 classificadas no plano como falsos positivos/aberturas fora do alvo.
4. `verificar_asset_t2.py`: 33 malhas/35 regiões corrigidas; 1.272 outros documentos Mesh idênticos byte a byte; todos os triângulos preexistentes preservados; faces novas não degeneradas, orientadas para cima e nas cotas previstas; acréscimo total 2,034%.
5. Teste sintético do helper `faces_totalmente_dentro`: face grande com centro dentro e vértices fora é mantida; face com todos os vértices dentro é selecionada. Sintaxe do gerador e compilação sintática dos scripts T2 passaram.

Evidências reproduzíveis em `evidencias_codex/`. O gerador do candidato usa o parser/gravador de malhas existente em `tools/pedidos_2026-11-26/t03b_parciais/malha.py`; não foi instalada dependência.

## Limitações e estado do aceite

- A fila `tools/pedidos_2026-12-12b/fila_trava.txt` ainda lista outros trabalhos ativos, incluindo T1, e `tools/.trava_unity` está presente. Não foi executada importação pelo Editor, Play, colisão em runtime, comparação de setores por Unity nem validação visual no jogo.
- O `.blend` aprovado visualmente e o asset foram verificados por evidência/hash; o Blender não foi aberto nesta execução. A integração geométrica do asset passou nos analisadores offline, mas T2 ainda não tem validação funcional Unity/Play e não deve ser marcado como aceite completo.
- O limite de +5% foi atendido no conjunto das 33 malhas (2,034%). Quatro meshes de telhado com apenas 11 triângulos aumentam 9,1% cada ao receber o mínimo de um triângulo; se o limite for interpretado por mesh individual, essa parte requer decisão do aceite.
