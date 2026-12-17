# ATENÇÃO antes de qualquer geração de setores (o12f_gerar_cidade.cs)
O P05 remendou as cenas de setor já geradas (commit d19df38e8): 7 postes de luz no lado da praça, 119 postes assentados, 158 cabos e 13 ornamentais.
FALTA gravar isso na fonte `Assets/PipaVerse/Cenas/ReeloCity.unity` (o passo P05_FONTE, 2º da fila depois do P07).
Se alguém gerar os setores antes disso, o remendo se perde.

Como rodar, com a trava na mão e 14 GB livres:
1. `bash tools/pedidos_2026-11-23/p05_postes_fios/p05_fonte.sh`
   - Faz cópia de segurança e anota o md5 antes e depois.
   - Guarda: se o livre cair abaixo de 4 GB, descarta sem gravar.
   - Usa as mesmas malhas _P05I do remendo.
   - No fim, roda `conferir_fonte.py`: fonte × setores, 126 postes e 158 cabos.
2. Fotos de Play dos 7 postes de luz: `bash tools/pedidos_2026-11-23/p05_postes_fios/rodada7.sh 13_2 14_2 16_2 17_2 9_9`.
