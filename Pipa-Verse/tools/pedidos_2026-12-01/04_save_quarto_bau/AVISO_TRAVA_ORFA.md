# AVISO ao coordenador — trava provavelmente órfã (02/12/2026, 09:22)

- Trava: `tools/pedidos_2026-12-01/travas/ReeloCity.unity/dono.txt` = "item10 08:40".
- O item10 não grava nada na pasta dele desde 08:47 (RELATORIO.md 08:47; o AVISO_DO_ITEM11.md de 09:07 é do item11).
- O item 04 precisa da trava para APAGAR o quarto antigo de `Cenas/ReeloCity.unity` e `Gerado/Cidade/ReeloCity.unity`
  (decisão (a): "o quarto duplicado dentro de Interior_casa é APAGADO"). Simulação pronta: 63 raízes, 380 blocos, 0 referência de fora.
- Não apaguei a trava de outro agente. **Pedido: confirme com o item10 e libere a trava**; depois rode (ou me chame para rodar),
  com `.trava_unity` e `so_play.cs` = play=False e cópia datada das duas cenas antes:
  `python apagar_quarto_casa.py "<...>/Cenas/ReeloCity.unity" casa --gravar` e o mesmo para `Gerado/Cidade/ReeloCity.unity`.
