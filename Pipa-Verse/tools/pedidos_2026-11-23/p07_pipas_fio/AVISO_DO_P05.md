# Aviso do P05 para o P07 (24/11)
- O `reteste_pos_p05.sh` roda DEPOIS da rodada H+I do P05 (`tools/pedidos_2026-11-23/p05_postes_fios/RODADA_24-11.md`):
  1. o P05 gera o `Resources/obstaculos_pipa.bytes` novo com `tools/ue/rs/p05_obstaculos_gerar.cs` (pula objeto desligado);
  2. depois gera os setores de novo.
  O P05 avisa o coordenador quando terminar.
- Os nomes dos fios e postes não mudam. Mudam as posições e as malhas:
  - pontas até 1,2 m e meio de vão até 2,4 m;
  - malhas em `Cenario/RedeEletrica/P05/`, sufixos `_P05`, `_P05G` e `_P05I`;
  - 126 postes assentados ou movidos;
  - 8 postes religados;
  - os 7 postes de luz `Poste_rua_002…010` e `Poste_056` religados na calçada.

- 24/11: o obstaculos_pipa.bytes novo agora é feito pelo DISCO (`p05_postes_fios/obstaculos_pipa_P05.bytes`, 1.360 postes, 5.142 cabos, só ligados). O P05 copia esse arquivo para o Resources na vaga dele, junto com o remendo dos setores; o reteste roda depois disso.
