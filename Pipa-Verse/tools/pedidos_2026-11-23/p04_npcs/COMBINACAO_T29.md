# Combinação P04 × T29 (sessão pipa-verse-35) — 23/11/2026

**Acertado pelo coordenador com a pipa-verse-35:**
- O **P04 é o dono do sentar em bancos E cadeiras**. É o P04 que aplica, na vez dele da fila.
- O T29 **não aplica** as etapas 3 e 4, que foram desfeitas, nem a etapa 5. O código do T29 que está no disco fica como está: a etapa 1 do levantar, já provada.
- Material do T29 que o P04 usa e não refaz:
  - medidas `tools/pedidos_2026-11-22/t29_banco_npc/medidas/e3_log.txt`, `e4_log.txt` e `volta_log.txt`;
  - etapa 5 em `tools/pedidos_2026-11-22/t29_banco_npc/etapa5/`, só `Mundo/LugaresCidade.cs`: ponto de sentar medido na borda e no topo, e os bancos fora de 0,42–0,50 m ou com a chegada a mais de 8 cm do chão saem da lista;
  - prova `etapa5/t29_banco5.cs` e `rodada5.sh` (malha × malha, pés, joelho e tornozelo).
- **Regra:** nunca dois patches no mesmo trecho.
  - Se o P04 usar a etapa 5, ela entra **pelo `aplicar.py` dela**, e o patch do P04 não mexe em `LugaresCidade.cs`.
  - Se a descartar, o P04 diz por quê no relatório.
- **Prova pedida por ela:** os 3 moradores do pedido do Eduardo, que são o morador 11 (Banco_025), o 01 (Banco_passeio_013) e o Malandro da praça (Banco_026). Alvos:
  - 0 vértices no banco e no encosto;
  - pés de 0 a 8 mm do chão;
  - tornozelo entre +20° e −35°.

  O resultado volta para ela pelo coordenador.
- Um agente da pipa-verse-35 está revisando a etapa 5. O resultado chega pelo coordenador; se mudar algo, este arquivo é atualizado.
