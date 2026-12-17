# Item 03 do lote de 03/12/2026: compilação limpa

**Pedido:** "Fazer a compilação limpa do jogo para subir no servidor e baixar ele através do launcher."

**Status: PREPARADO e AGUARDANDO LIBERAÇÃO.** Não compilei, não subi nada e não abri o Unity. Pela LEI `nunca-compilar-com-pendencia`, a compilação espera os itens 01 e 02 de hoje. O passo a passo completo está em `PLANO.md`.

## O que encontrei

- **A b20 (01/12) não era limpa.** A pasta `PipaVerse-Web/Build/Windows` (8,9 GB) tinha:
  - 2 bundles órfãos de 06/11, com 2,44 GB, que o `catalog.bin` não cita;
  - cerca de 320 MB de testes (`conferir_*`, `teste_*.png`, `desempenho.txt`).
- **O `empacotar.py` levaria ao jogador a pasta `..._BackUpThisFolder_ButDontShipItWithYourGame`, de 2,3 GB.** O filtro `*_DoNotShip*` não pega "DontShip".
- **O `empacotar.py` também caía no console do Windows** (erro de codificação cp1252 com o "→"). Corrigi os dois defeitos. Testei com uma build falsa no scratchpad: o lixo ficou fora e a assinatura bateu.
- **Pacote limpo estimado:** cerca de 4,25 GB.
- **R2:**
  - `canal/estavel.json` dá 404: nenhuma versão do jogo foi publicada. A primeira será a 0.1.0.
  - A chave privada do manifesto existe e bate com a pública do launcher.
  - As credenciais R2 do servidor existem, mas são **só leitura**. **Não há credencial de escrita nem ferramenta de envio.**
- **Disco:** D: tem 74 GB livres; dá.
- **Sincronização:**
  - Os 46 `.cs` diferentes entre os projetos são todos mais novos no Unity63. O `Toque`/`Puxada` que só existe na web foi tirado de propósito pelo i14 no Unity63. A sincronização Unity63 → web está certa.
  - Hoje ela pararia sozinha: `WebMalhasLegiveis.cs` diverge, porque o item 01 ainda não levou o arquivo para `tools/web`.
  - Hoje a conferência das correções fixadas dá 11 falhas, nas malhas das torres. Elas entram depois do `web_medir`.

## Arquivos alterados/criados (para o commit)

- **Alterado:** `tools/distribuicao/empacotar.py` (`EXCLUIR` e `stdout` em utf-8).
- **Criados:**
  - `tools/pedidos_2026-12-03/03_build_limpa/PLANO.md`
  - `RELATORIO.md`
  - `rodar_build_limpa.sh`
  - `build_limpa.sh`
  - `subir_r2.py`
  - `antes/empacotar_2026-12-03.py` (cópia de antes)
- **Assets:** nada mexido.

## Conferência contra regressão

O `build_limpa.sh` reprova a build se acontecer qualquer uma destas coisas:
- bundle fora do catálogo;
- lixo de teste ao lado do `.exe`;
- `GENIES_PACOTE` diferente de False;
- `error CS`;
- setor velho;
- bloco 115 na cena;
- disco abaixo de 30 GB;
- colisor fantasma;
- correção fixada quebrada (pela `sincronizar.py`).

## Resumo para o coordenador (≤ 12 linhas)

1. Item 03 PREPARADO, sem compilar, enviar nem abrir o Unity. Espera `03_build_limpa/LIBERADO`, que só deve ser criado com os itens 01 e 02 prontos.
2. Para executar: `nohup bash tools/pedidos_2026-12-03/03_build_limpa/rodar_build_limpa.sh >> …/build.log &` com vigia até "TUDO FIM". Leva cerca de 3,5 h.
3. "Limpa" = a `Build/Windows` antiga sai do lugar e o Unity grava numa pasta vazia. Isso tira 2,44 GB de bundles órfãos de 06/11 e cerca de 320 MB de testes.
4. `empacotar.py` corrigido: levaria a pasta BackUp do IL2CPP (2,3 GB) e caía com cp1252.
5. Pacote limpo estimado: cerca de 4,25 GB, versão 0.1.0 (a primeira; o canal no R2 dá 404).
6. **Falta a credencial de ESCRITA do R2** (token Object Read & Write em `segredos/r2_escrita.env`) e o `pip install boto3`.
7. Bloqueio proposital: o item 01 precisa levar `WebMalhasLegiveis.cs` para `tools/web`, senão a sincronização falha.
8. Sincronização Unity63 → web segura: os 46 `.cs` são mais novos no Unity63, sem correção da web perdida.
9. Teste do launcher com downloads locais (`servidor_downloads.py`, porta 8791) antes de subir. Plano nos passos 5 a 9.
10. Disco D: 74 GB livres; o uso previsto é de cerca de 25 GB.
