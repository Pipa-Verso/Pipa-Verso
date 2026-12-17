# P05 — rodada H+I em MODO PARCIAL (24/11, refeita depois da exceção negada)

A exceção para gerar a cidade inteira (pico de 11,1 GB) foi **negada**. Esta rodada **não gera setores**: ela remenda, uma por vez, só as cenas já geradas que contêm os postes e os cabos mexidos.

## 1. Por que o gerador não tem modo parcial (prova pelo código)
Um "gerar só algumas células" não é possível sem carregar a cidade inteira. Os trechos que impedem:
- `GeradorCidade.Gerar` (linhas 112–115): `File.Copy(FonteAbs, Nucleo)` + `EditorSceneManager.OpenScene(Nucleo, Single)`. **Sempre abre a cópia da cidade inteira.** A Unity não abre parte de uma cena.
- `CidadeSetoresCenas.Dividir`, linha 162: `if (AssetDatabase.IsValidFolder(PastaCenas)) AssetDatabase.DeleteAsset(PastaCenas);`. **Apaga todas as cenas de setor** antes de refazer.
  - Isolar só essa linha não basta: o resto da divisão também é da cidade inteira:
    - `DadosSetoresCidade.Coleta.De(cena)`: 1.452 lâmpadas, lugares e pisos da cidade toda, gravados no núcleo;
    - `ExtrairMalhasDeModelo(cena)` e `ColisorSoGlobal(cena)`: malhas e colisores de todos os setores;
    - a montagem dos anéis médios a partir de 2×2 células;
    - o Addressables.
  - E as subárvores de cada célula só existem dentro da cópia da cidade.
- `Gerar(area, …)` com bairro é só teste: `Area = Bairro(area)` limita o plano, mas a linha 162 apaga as cenas dos outros bairros.

## 2. O modo parcial que funciona: remendo das cenas geradas (`tools/ue/rs/p05_patch_setores.cs`, compilado a seco, 0 erros)
Abre **uma cena de setor de cada vez**, em modo aditivo, com a `Abertura` como cena ativa. Em cada cena:
1. Aplica as mesmas operações que o `p05_aplicar3/4` aplica na fonte:
   - **MOV:** poste, cópia `_medio` e `_colisor` (126 postes).
   - **DEF:** malha nova do cabo; o perto e o médio usam a mesma (158 cabos).
   - **ORN:** pedaços `Postes_ornamentais_c_*` (13 postes ornamentais).
   - **LAMP:** lâmpadas do `DadosSetoresCidade` no núcleo (126 postes).
2. Grava, fecha e mede a memória do processo depois de cada cena. **Para sozinho acima de 6.300 MB** e pede reinício; ao rodar de novo, pula o que já fez, porque não acha mais nada no lugar antigo.

- Operações em `patch_ops.txt`; cenas em `patch_cenas.txt`: **126 cenas** (89 `Perto_*`, 36 `Medio_*` e o núcleo) em **9 lotes de 15**.
- Cada cena tem 260 KB em média (máximo 4 MB); o núcleo tem 12 MB.
- **Memória estimada por lote:** Unity recém-aberto ocioso com 4,2–4,3 GB (medido em 23/11 às 15:47) + 0,3–0,8 GB do lote → **5,0–5,5 GB, abaixo de 6,5 GB**.
- Reinício do Unity entre lotes se passar de 6,0 GB.
- **Tempo:** 3–6 s por cena → **8–12 min** para as 126 cenas, mais 2–3 reinícios de 3 min.

## 3. O que NÃO cabe em 6,5 GB e o mínimo para fazer
**Gravar as mesmas mudanças na cena FONTE** (`ReeloCity.unity`), com o `p05_aplicar3.cs`, o `p05_aplicar4.cs` e o `p05_gravar.cs`.
- O `p05_aplicar4.cs` agora **reaproveita** as malhas que o remendo criou (`malhas_P05I.txt`), então a fonte e os setores ficam com a mesma malha.
- Abrir a fonte leva o Unity a **9,5–9,9 GB**, mais os 2 processos auxiliares de 1,5–1,6 GB (medido em 23/11 às 15:48–15:50).
- **Mínimo: 14 GB livres por cerca de 12 min**: abrir 3 min, aplicar e gravar 5 min, fechar e reiniciar 3 min.
- Com o Premiere aberto há cerca de 13 GB livres com o Unity fechado, o que não basta. **É preciso pedir ao Eduardo que feche o Premiere por uns 15 min.**
- **Enquanto a fonte não for gravada**, os setores remendados ficam à frente da fonte. **Qualquer geração de setores de outro agente apagaria o remendo.** Antes de qualquer geração, a fonte tem de receber o passo da fonte (aviso em `PENDENTE_FONTE.md`).

## 4. Obstáculos da pipa sem abrir a fonte
- `obstaculos_disco.py` refez o `Resources/obstaculos_pipa.bytes` pelo disco, a partir do estado final simulado. O formato (PVOB1) e as regras são os do `pipa_obstaculos_gerar.cs`: cápsula pela base do poste e linha de ~1 m por fio, separando cada fio da malha.
- Só objetos ligados entram. As torres e o que não é da rede ficam do arquivo de 30/10.
- **Resultado:** `obstaculos_pipa_P05.bytes`, com 1.360 postes (121 mantidos + 1.239 da rede) e 5.142 cabos (39 mantidos + 5.103 da rede). O de 30/10 tinha 1.322 postes e 5.188 cabos, contando postes desligados.
- Na vaga, é só copiar para `Assets/PipaVerse/Resources/obstaculos_pipa.bytes`, com a trava.

## 5. Ordem da rodada, com a trava e sem `.PARAR_MEMORIA`
1. Unity recém-aberto na `Abertura`; conferir RAM.
2. Copiar o `obstaculos_pipa_P05.bytes` para o Resources.
3. `p05_patch_setores.cs` com `medir 1` … `medir 9` (só confere) e depois `1` … `9` (aplica). Reiniciar entre lotes se passar de 6,0 GB.
4. Censo pelo disco (`cena_setores.py` + `simular_HI.py` sem mover, ou `censo_depois.py`). Meta: 0 pontas a mais de 5 cm, 0 cabos colados, pé dos 126 postes no chão.
5. Play por setores: 32 fotos em 13 células (`rodada4.sh` / `p05_fotos4.cs`), reiniciando aos 7 GB. Cerca de 25 min.
6. **P07:** `tools/pedidos_2026-11-23/p07_pipas_fio/reteste_pos_p05.sh`, logo depois do passo 2 (o arquivo de obstáculos novo) e do passo 3.
7. **Quando houver 14 GB livres:** o passo da fonte (seção 3).
