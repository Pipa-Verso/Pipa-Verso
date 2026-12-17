# Combinado item 10 x item 03 (02/12/2026 08:30)

- Item 03 segura a trava `travas/ColisaoO12_chao` e regera as 4 colisões de chão da Causa B do item 10
  (ColisaoO12A/873dc4b2 Preenchimento_frestas, ColisaoO12J/3e7fff5e Calcadas, ColisaoO12A/4f331792 Chao_grama_cidade,
  ColisaoO12J/84f8ab50 Chao_Nivel_Baixo). O item 10 NÃO toca nelas.
- Item 10 faz: (A) gerador da build `WebSetoresCenas.cs` (linha o12l) — feito; (B) apagar Bairro_Parque/Calcada_externa e as
  `Calcada_saida_*` de visual vazio + `Colisao_T14/Calcada_externa_colisao.asset` (fora das O12); (C) conferir com
  `fantasma2.py` depois do RELATORIO.md do item 03.
