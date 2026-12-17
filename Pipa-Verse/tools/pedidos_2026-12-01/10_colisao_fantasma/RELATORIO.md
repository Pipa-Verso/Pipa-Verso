# Item 10: colisão fantasma. RELATÓRIO da correção (agente 10, 02/12/2026)

Regra seguida: lei feedback-so-codigo-sem-medir (aviso do coordenador às 08:3x). Sem Play, sem prints, sem medir no Unity.
A correção sai do código, conferida por conta nos dados do disco. O Unity foi usado só para aplicar, com a trava.

## 1. Causa A (a do vídeo): gerador de setores da BUILD

O que mudou: `WebSetoresCenas.Separar()` ganhou a mesma linha o12l que o gerador do projeto (`CidadeSetoresCenas.cs:1245`) já
tinha desde 15/11:

    if (!col.gameObject.activeInHierarchy || !col.enabled) continue;

O comentário T14 de 18/11 também foi levado; nessa parte a lógica já era igual, só faltava o comentário. Agora os dois geradores
diferem apenas em nomes e pastas, na área de teste, nas versões de malha e no `SoEntradasDeCena`. A regra da colisão ficou igual
nos dois.

- `D:/Pipa Verse/PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs` é o arquivo que a build usa.
- `tools/web/WebSetoresCenas.cs` é o espelho e ficou idêntico (`cmp` igual). Ele também recebeu a mudança de 01/12 17:09 que
  só existia na cópia (`WebMalhasLegiveis.LidaPelaCorrecaoMalhas`). Assim, um `cp` antigo de tools/web não apaga essa mudança.
  - **Atenção (não é meu):** `tools/web/WebMalhasLegiveis.cs` continua sem `LidaPelaCorrecaoMalhas`, que só existe na cópia.
    Se algum script copiar tools/web/WebMalhasLegiveis.cs por cima da cópia, a compilação quebra.

Conta (sem build): rodei `scripts/fantasmas_build.py` sobre a fonte e o núcleo da b20 (`conferencia/fantasmas_b20.tsv`).

| Situação no núcleo da b20 | Quantidade |
|---|---|
| ORIGEM DESLIGADA | 123 |
| ok (origem ligada) | 779 |
| sem par na fonte | 11 |

- As 123 paredes têm a origem com `activeInHierarchy` falso na fonte. A linha nova pula exatamente esse caso, então a próxima
  divisão (`WebOtimizar.Windows` restaura a ReeloCity do projeto e refaz os setores) gera 0.
- Entre elas estão os 2 troncos no anel da rotatória (180, 188) do vídeo: Arvore_Rua_Lateral_Oeste_010 e 013.
- Os 779 ligados continuam iguais.
- Compilação: o arquivo é do projeto da cópia (PipaVerse-Web), que não abri porque a build é proibida. A linha é idêntica, com
  os mesmos símbolos, à que já compila no `CidadeSetoresCenas.cs` do projeto. Ela compila na próxima abertura da cópia.

Contra regressão:
- Novo `tools/pedidos_2026-12-01/10_colisao_fantasma/conferir_colisor_fantasma.sh`. Ele indexa a fonte e o núcleo da cópia,
  roda o `fantasmas_build.py` e dá "BUILD FALHOU" se houver 1 ou mais. Rodar a mão sobre a b20 dá 123, como esperado.
- `tools/agentes_2026-11-12/build_o12/build20.sh` passou a chamar esse conferidor no fim, como passo obrigatório.

## 2. Causa B: colisão de piso velha (combinado com o item 03)

As 4 colisões de chão (ColisaoO12A 873dc4b2 Preenchimento_frestas, ColisaoO12J 3e7fff5e Calcadas, ColisaoO12A 4f331792
Chao_grama_cidade, ColisaoO12J 84f8ab50 Chao_Nivel_Baixo) ficaram com o **item 03**. Ele segura a trava
`travas/ColisaoO12_chao` e regera todas as colisões de chão O12 a partir do visual atual; o combinado está em `COMBINADO_03.md`.
O item 10 não tocou nelas.

Do item 10, ficou só o que não é O12: os "membros esvaziados" do i07b no Bairro_Parque.
- **Calcada_externa:** visual com 0 triângulo e colisão órfã `Colisao_T14/Calcada_externa_colisao.asset` (2.068 tri, sem visual).
- **9 Calcada_saida_* (S1 S2 E5 E6 N7 N8 N9 W3 W4):** visual e colisão na mesma malha, com 0 triângulo.

Lei "substituído = apagado": esses objetos, as 10 malhas vazias e a colisão órfã são apagados pelo aplicador
`tools/ue/rs/lote0112_10_calcada_externa.cs` (modo em `lote0112_10_modo.txt`).
- O aplicador recusa se o visual não tiver exatamente 0 triângulo, se o objeto tiver filhos ou se a malha não for a esperada.
- Nenhum script cita esses nomes (procurei em Scripts e Editor).
- Só a ReeloCity e as cenas que o gerador produz (Gerado/Cidade/...) usam essas malhas.

Aplicado às 09:46, com a trava do editor e a trava de arquivo `travas/ReeloCity.unity`, fora do Play. O resultado do aplicador:
"10 objetos apagados, cena salva=True, 11 assets apagados".
- **Cena lida do disco.** A cópia de antes ficou em `antes_0212/ReeloCity.unity` (152 MB, NÃO commitar). Pelo `diff` com a cópia, saíram
  só as 1.141 linhas dos 10 objetos e nada entrou.
- **Item 11 preservado.** Os 11 GUIDs de `MalhasCortadas/Torre_T*_Corpo_elev.001` aparecem 1 vez na fonte e 1 vez no núcleo
  `Gerado/Cidade/ReeloCity.unity`, então não precisei do v11_apontar_*.
- **ProjectSettings.** O `SaveAssets` do editor regravou `ProjectSettings.asset` (os ícones vazios de iPhone) e
  `VersionControlSettings.asset`. Desfiz com `git checkout --`, como manda a regra.
- **0 `error CS`** no Editor.log.

## 4. Conferência por conta (fora do Unity), cena de 02/12 09:47

`scripts/fantasma2.py` sobre o índice novo `conferencia/fonte_0212.pkl` deu `conferencia/fantasma2_0212.txt`:

| piso | colisão sem visual: antes (01/12) | depois (02/12) |
|---|---|---|
| MalhaViaria/Preenchimento_frestas | 73.913 tri, 11.036 acima do chão (até 0,87 m) | **0 reais**: colisão = visual, 7.277 = 7.277 tri e 0 tri sem par |
| MalhaViaria/Calcadas | 16.090 | **ok (0)** |
| Chao_grama_cidade (morro da praia, até 2,5 m) | 7 | **ok (0)** |
| LajeNova/Chao_Nivel_Baixo (laje a 1,15 m) | 4 | **ok (0)** |
| Bairro_Parque/Calcada_externa (colisor órfão) | 2.068 | **objeto e colisão apagados** |

O script ainda marca 3 triângulos no Preenchimento. A comparação triângulo a triângulo mostra que eles existem no visual. A malha
tem 16 triângulos de área zero, iguais no visual e na colisão, e eles não colidem. É limite do script, não colisão invisível.

A Causa A foi conferida pela conta na seção 1: as 123 paredes têm a origem desligada, e a linha nova pula exatamente esse caso.

## 5. Pendências (não são erro meu, só registro)

- **Setores do editor** (`Gerado/Cidade/Setores` e o núcleo `Gerado/Cidade/ReeloCity.unity`) são de 26/11 e ainda carregam as
  colisões velhas e os 10 objetos, estes agora com malha vazia (sem efeito).
  - Regerar UMA vez depois dos itens 03 e 10, com o gerador do projeto. É pesado (memória a 87%), então fica para o coordenador
    encaixar na fila.
  - A build refaz tudo no `WebOtimizar.Windows`.
- Outro agente (item 11) gravou a ReeloCity às 08:44 sem a trava de arquivo, que estava comigo. Já foi avisado e conferido.

## 6. Arquivos alterados (lista exata para o commit)

- `D:/Pipa Verse/PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs` (cópia, fora do repositório)
- `tools/web/WebSetoresCenas.cs`
- `tools/agentes_2026-11-12/build_o12/build20.sh` (chama a conferência no fim)
- `tools/pedidos_2026-12-01/10_colisao_fantasma/conferir_colisor_fantasma.sh` (novo)
- `tools/ue/rs/lote0112_10_calcada_externa.cs` + `tools/ue/rs/lote0112_10_modo.txt` (aplicador; o modo voltou a "simular")
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`: só os 10 objetos a menos
- Apagados (`.asset` + `.meta`):
  - `PipaVerse-Unity63/Assets/PipaVerse/Cenario/Colisao_T14/Calcada_externa_colisao.asset`
  - `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_externa.asset`
  - `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_saida_{S1,S2,E5,E6,N7,N8,N9,W3,W4}.asset`
- Nesta pasta: `RELATORIO.md`, `COMBINADO_03.md`, `scripts/calcada_externa_inv.py`, `conferencia/`
  - `conferencia/*.pkl` são índices grandes, sem necessidade de commit.
  - `antes_0212/` é a cópia de segurança e NÃO vai para o commit.

**Status: APLICADO E COMPILADO (0 error CS).** Sem Play e sem prints, pela lei feedback-so-codigo-sem-medir. Build não rodada
(proibida). A Causa A só some do jogo compilado na próxima build autorizada, e o build20.sh confere isso.

## 3. O que NÃO foi feito (fica para o Eduardo decidir, como a análise pede)

- Apagar da `ReeloCity.unity` as árvores, os postes, as 8 `Rua_*` e os toldos `ANTIGA_*` que estão desligados (análise §4.2):
  só com a ordem dele. Com a Causa A corrigida, eles já não viram parede.
- Unificar os dois geradores (a build chamar o gerador do projeto e o gêmeo ser apagado): proposta para ele.
- Build: proibida. A correção A só aparece no jogo compilado depois da próxima build autorizada. O build20.sh já confere.
