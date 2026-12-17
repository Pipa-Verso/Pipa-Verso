# Item 03 — "faixa bugada, calçada bugada" — RELATÓRIO (02/12/2026)

Pedido (Eduardo): *"faixa bugada, calçada bugada"*. Foto: `imagens/item03_faixa_calcada.png`, com 3 marcas: (1) faixa curta/solta
depois do cruzamento, (2) faixa de pedestre no meio do cruzamento, fora do lugar, (3) pedaço de calçada entrando no asfalto ao lado de um poste.

## 1. Onde é (achado pelo minimapa e pela cena)
- O minimapa da foto bate com a foto aérea do jogo (`Resources/Mapa/foto_aerea.png`, recorte `plots/aerea_bulevarL_norte_cima.png`):
  **anel do Centro, lado LESTE (Centro_Anel_L, x ≈ 530)**, andando para o norte até o cruzamento com o **Bulevar (J059, z ≈ 407)**.
  Ficam assim: o quarteirão do Centro à esquerda com o prédio escuro na esquina, a ilha comprida de calçada à direita, a Av. Leste
  com canteiro depois dela e o canteiro do Bulevar à frente, à esquerda.
- Palmeiras da foto = `Bairro_Centro/Palmeira_187` (526; 372) e `Palmeira_207` (535; 380). Os semáforos são os do J059.

## 2. Marcas 1 e 2 (faixas) — JÁ corrigidas pelo item 09 de 01/12. Nada refeito aqui
- São exatamente as 2 faixas do J059 que o item 09 mediu na malha velha: `(529,2; 393,7)` e `(529,2; 420,0)`, **20,6° tortas, só 6
  listras (5,4 m de 7 m), centro 1,4 m fora do eixo** (`pedidos_2026-12-01/09_faixa_pedestre/verificar_jogo_antes.txt`, linhas 10–11).
  O nó estava 3 m fora do eixo. A faixa saía torta e curta: na foto, uma faixa entra no cruzamento e a outra aparece "solta".
- Hoje, conferido nos arquivos:
  * malha da cena `R1_MalhaViaria_Sinalizacao_branca.asset`: as 2 faixas retas, de guia a guia, fora do cruzamento (`plots/jogo_J059.png`);
  * cópias que os SETORES do jogo desenham (regeração de 02/12 11:43): `PisosCelula/bd73edaf…_Sinalizacao_branca_10_7_35` e `_10_8_35`
    com as faixas certas em z 391–395 e 419–423 (`plots/celula_10_7_branca.png`, `plots/celula_10_8_branca.png`).
  * NÃO sei a hora em que a foto foi tirada. Procurei: o PNG não tem metadados (PIL `info` vazio, sem EXIF nem texto), e o arquivo
    foi gravado na pasta às 16:01, o que é a hora da cópia, não da captura. A geometria da foto (faixa torta, 6 listras, dentro do
    cruzamento) é igual à da malha VELHA medida pelo item 09. Os arquivos de HOJE (cena e cópias dos setores) têm a faixa certa.
    Se ele jogou uma build/Play com os setores de depois das 11:43 e ainda viu isso, é outro defeito e o item volta. Precisa
    confirmar com ele.
  * O gerador `tools/malha/cidade_viaria.py` já tem o auditor do item 09, que barra faixa > 1°, fora do eixo ou fora de guia a guia.
    **Não mexi nele.**

## 3. Marca 3 (calçada no asfalto) — causa e correção
- Objeto: `ReeloCityBairros/MalhaViaria/Calcada_encosto_T1`. Render: `Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset`
  (guid 0d3ef26d…). Colisão: `Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Calcada_encosto_T1.asset` (guid e46a236c…).
  Achado por `cena_na_caixa.py` (renderers ativos na caixa) e `plot_jogo.py` (`plots/jogo_J059.png`, `plots/jogo_pedaco_encosto.png`):
  há uma tira de calçada de 0,55 × 3,5 m em x 527,15–527,7, z 382,5–386,0, **em cima da pista**. A guia do quarteirão fica em x 527,1.
- Causa: o gerador T1 de 20/10 (`tools/ue/rs/t1_vao_ap.cs`) fecha o "vão" entre a borda da calçada e uma parede a ≤ 1 m. Ele não
  conferia se o chão do vão era a rua. Na guia da rua, um colisor (poste, semáforo, colisor solto) contou como "parede", e o
  asfalto, 13 cm abaixo, contou como "vão". Resultado: calçada sobre a pista.
- Mesmo defeito no mapa todo (`encosto_na_rua.py` → `encosto_na_rua.txt/.json`): **58 triângulos em 7 pontos, todos no Centro**,
  iguais no render e na colisão. São (527; 382–386) e (527; 390) da foto, (225–240; 308,5) ≈ 7 m², (470; 427) e (470/477; 440)
  (`plots/jogo_enc_230.png`, `plots/jogo_enc_470.png`).
- Correção (sem remendo, pela regra do gerador):
  1. **Gerador** `tools/ue/rs/t1_vao_ap.cs` (e as cópias `t1_vao.cs`, `t1_vao_tmp2.cs`): regra nova. Se o chão do vão é o `Asfalto*`
     da MalhaViaria, não sai encosto. Assim, regerar o T1 não traz o defeito de volta.
  2. **Malhas** (render + colisão): os 58 triângulos saem do índice (`aplicar_encosto.py`). Vértices, guid, .meta, material e cena
     ficam iguais. Os triângulos caem de 814 para 756 em cada malha. Não regerei o T1 inteiro: a malha atual já tem os cortes
     posteriores (t18, i07b), e regerar desfaria esses cortes.
- Os derivados (cópias por célula `PisosCelula/0d3ef26d…_Calcada_encosto_T1_t18_*` e `Gerado/ColisorSo/e46a236c…_col`) ficam
  para a **regeração ÚNICA dos setores pelo coordenador** (COMBINADO.md).
- Observação: o item 02 apaga colisores desligados do Centro (árvores/palmeiras/ruas velhas). Eles provavelmente foram a
  "parede" falsa em 20/10. A regra nova independe disso.

## 4. Conferência contra regressão
- `python tools/pedidos_2026-12-02/03_faixa_calcada/encosto_na_rua.py --conferir` → REPROVA (saída 1) se algum triângulo do
  encosto (render ou colisão) voltar a ficar sobre o asfalto.
- Faixas: o auditor do `cidade_viaria.py` (item 09) e `pedidos_2026-12-01/09_faixa_pedestre/verificar.py asset` continuam valendo.

## 5. Aplicação (02/12 ~16h42)
- O Unity estava aberto (editor do lote) e `tools/.PARAR_MEMORIA` existia (7,3 GB livres). Por isso NÃO peguei a trava do Unity
  nem usei o editor. Só gravei 2 arquivos de texto, com as travas de arquivo e no momento em que ninguém segurava `.trava_unity`.
  Travas soltas logo depois. Nenhum Play, nenhum .cs em Assets, nada a compilar. `git status PipaVerse-Unity63/ProjectSettings` = vazio.
- `aplicar_encosto.py --aplicar` (cópias de antes em `antes/`; desfazer: `--desfazer`):
  * `Calcada_encosto_T1_t18.asset`: md5 b3f51237… → 16073d8e…; 814 → 756 triângulos.
  * `R1_MalhaViaria_Calcada_encosto_T1.asset`: md5 bf5b60b7… → f306c6ef…; 814 → 756 triângulos.
  * O git diff mostra só `indexCount`, `firstByte` e `m_IndexBuffer` (3 linhas por arquivo).
- Conferência depois: `encosto_na_rua.py --conferir` = **APROVADO, 0 triângulo sobre a pista** (`encosto_na_rua_conferir.json`).
  Planta depois: `plots/jogo_J059_depois.png` (sem a tira em x 527, z 382–386).
- Falta (coordenador): a regeração ÚNICA dos setores. Sem ela, as cópias por célula ainda desenham a tira velha no jogo por setores.

## 6. Arquivos (lista exata para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset`
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Calcada_encosto_T1.asset`
- `tools/ue/rs/t1_vao_ap.cs`, `tools/ue/rs/t1_vao.cs`, `tools/ue/rs/t1_vao_tmp2.cs` (regra nova do gerador T1)
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção Item 03)
Criados (`tools/pedidos_2026-12-02/03_faixa_calcada/`, SEM a pasta `antes/`, que tem 2 malhas de cópia):
- `RELATORIO.md`, `aplicar_encosto.py`, `encosto_na_rua.py`, `encosto_na_rua.json`, `encosto_na_rua.txt`, `encosto_na_rua_conferir.json`,
  `cena_na_caixa.py`, `cena_na_caixa*.json`, `plot_jogo.py`, `plot_malha.py`, `plot_celula.py`, `plots/*.png`
Apagados: nenhum. As cópias PisosCelula velhas do encosto (gerações 41/44/45/46) se resolvem na regeração dos setores; as órfãs saem depois, com `orfas.py`, como no item 09.

STATUS: **APLICADO** (marca 3: tira da calçada do encosto sobre a pista, 7 pontos do Centro, mais a regra no gerador). Marcas 1 e 2
já estavam corrigidas pelo item 09 (malha e setores de 02/12 11:43); a foto é de antes. **Pendente:** a regeração única dos setores
pelo coordenador, para a correção da calçada chegar às cópias por célula.

## Resumo para o coordenador (≤ 12 linhas)
- Lugar: anel do Centro, lado leste (Centro_Anel_L x≈530), chegando no Bulevar (J059 z≈407). Confirmado pelo minimapa × foto_aerea.
- Faixas (marcas 1 e 2) = as 2 faixas tortas de J059 (20,6°, curtas) do item 09. JÁ corrigidas: malha + setores (#35) conferidos. Foto antiga.
- Calçada (marca 3) = tira do `Calcada_encosto_T1` (gerador T1 de 20/10) em cima da pista. Mesmo defeito em 7 pontos do Centro (58 triângulos).
- Feito: regra no gerador `tools/ue/rs/t1_vao*.cs` (sem encosto se o chão do vão é Asfalto) + 58 triângulos tirados só do índice
  do render `Calcada_encosto_T1_t18.asset` e da colisão `R1_MalhaViaria_Calcada_encosto_T1.asset`. Guid, cena e .meta iguais.
- Conferência: `03_faixa_calcada/encosto_na_rua.py --conferir` = 0 (reprova se voltar).
- Unity não usado (PARAR_MEMORIA ligado). Nada em Play, nada compilado, ProjectSettings intacto.
- PRECISA: incluir na regeração ÚNICA dos setores (PisosCelula `0d3ef26d…encosto…` e `ColisorSo/e46a236c…_col`).
- Commit: lista exata na seção 6 (sem `antes/`).
