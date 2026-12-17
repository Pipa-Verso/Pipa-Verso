# CQ pós-correção T3 — commit `0b8bbde15`

Data da inspeção: 13/12/2026. Estado: **BLOQUEADO — nenhum dos três itens aprovado nesta rodada**.

## Escopo solicitado

Validar somente:

1. Isolamento avatar/bag entre uma conta nova sem avatar e uma conta com save local legado.
2. `Esc` fecha e descarta o espelho aberto pelas entradas **Personalização** e **Meu personagem**.
3. Modal **Convite enviado** atualiza/fecha após aceite, recusa e expiração.

Não houve alteração de código, configuração do Editor, contas, saves, serviço local ou produção. Não foi acionada nenhuma mecânica de pipa.

## Leitura inicial e estado do ambiente

- Unity do projeto: `6000.3.25f1`, de `PipaVerse-Unity63/ProjectSettings/ProjectVersion.txt`.
- Há um Editor Unity aberto para `PipaVerse-Unity63`; a janela mostra `Untitled` (sem cena identificada no título). Há processos Unity auxiliares ativos.
- A fila `tools/.fila_unity.txt` está vazia (arquivo de 1 byte). A trava `tools/.trava_unity` é um diretório criado em 13/12 às 16:00 e atualizado às 16:39; está inacessível/ocupada. **Não tentei removê-la, tomar a vez ou comandar o Editor.**
- Não há listener local nas portas Nakama/HTTP de teste 7350, 7351 ou 17380. O listener observado na porta 7800 pertence ao Editor/Unity CLI e não substitui o Nakama.
- As contas de teste preparadas aparecem no arquivo local de metadados, mas nenhum valor de conta/credencial foi copiado para este relatório.
- Não iniciei Play; portanto, esta rodada não escreveu saves nem alterou o estado das contas. Como não houve Play, não foi feita uma nova comparação de hashes de save.

## Revisão estática realizada

Arquivos e roteiros lidos:

- `tools/pedidos_2026-12-12b/t3_lobby/cq.md` — critérios anteriores e reprovações.
- `tools/pedidos_2026-12-12b/t3_lobby/cq/rodada2.sh` — cenários `antigo`, `prime`, `criar` e ações de teste de convites.
- `tools/pedidos_2026-12-12b/t3_lobby/cq/passo.sh` — execução de helpers e captura.
- `tools/ue/rs/t3b_posse.cs`, `t3b_espelho.cs`, `t3b_convidar.cs` e `t3_esc.cs`.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Lobby/LobbyOnline.cs` e `EspelhoLobby.cs`.
- `tools/online/servidor/modulo/testes/lobby.js` e `tools/online/servidor/modulo/src/lobby.ts`.

`git diff --check 0b8bbde15 -- <LobbyOnline.cs> <EspelhoLobby.cs>` não reportou erro de whitespace (apenas aviso de normalização CRLF/LF). Isso é inspeção estática, não teste de comportamento.

### Diferença em relação ao commit solicitado

O `HEAD` atual é `850f548c2acbfcac2b215f4bfe6370a1c22b9ca6`, descendente do commit informado. Os dois arquivos centrais têm alterações locais posteriores a `0b8bbde15`:

- `LobbyOnline.cs`: adiciona a validação do save online antes de reutilizar o avatar local e altera a classificação de aceite/recusa/expiração do modal.
- `EspelhoLobby.cs`: altera `Voltar()` para usar a ação de cancelamento de `CriacaoGenies`.

Logo, uma futura prova no Editor deve registrar o hash/diff da versão efetivamente testada; não se deve atribuir automaticamente o resultado apenas ao commit `0b8bbde15`.

## Resultado por critério

| Critério | Evidência disponível nesta rodada | Estado |
|---|---|---|
| Conta nova sem avatar não herda avatar/itens de outra conta; conta legada mantém identidade e troca apenas itens pagos sem posse | Há código/roteiro para `prime` e `antigo`, mas Editor bloqueado e Nakama local indisponível. Nenhuma consulta de conta nem screenshot pós-correção foi feita nesta rodada. | **NÃO TESTADO / BLOQUEADO** |
| `Esc` fecha e descarta o espelho por **Personalização** | Helper de inspeção existe; não foi executado em Play. | **NÃO TESTADO / BLOQUEADO** |
| `Esc` fecha e descarta o espelho por **Meu personagem** | Não há prova pós-correção executada nesta rodada; exige entrada independente no espelho. | **NÃO TESTADO / BLOQUEADO** |
| Modal após aceite | `rodada2.sh` prevê o caso com Duda, mas não foi executado nesta rodada. | **NÃO TESTADO / BLOQUEADO** |
| Modal após recusa | `rodada2.sh` prevê o caso com Bia, mas não foi executado nesta rodada. | **NÃO TESTADO / BLOQUEADO** |
| Modal após expiração | `rodada2.sh` prevê o caso com Caio e espera o prazo, mas não foi executado nesta rodada. | **NÃO TESTADO / BLOQUEADO** |

## Próxima execução necessária

Quando a trava Unity for liberada e o Nakama local estiver ativo, executar os cenários existentes, sem tocar produção:

1. Registrar o hash dos fontes em execução e hashes dos saves antes do Play.
2. Rodar `antigo` sem a ação `comprar_save`; verificar avatar, slots gratuitos substituídos, posse/bag e estado remoto da conta.
3. Rodar `prime` com conta nova sem avatar; comprovar primeira criação e ausência de peças pagas herdadas.
4. Abrir o espelho por **Personalização**, alterar temporariamente e pressionar `Esc`; confirmar fechamento e descarte. Repetir separadamente por **Meu personagem**.
5. Repetir com o modal aberto: responder aceite, recusa e expiração; capturar o texto/estado final de cada modal e lista/grupo.
6. Parar Play pelo procedimento do roteiro, comparar hashes dos saves antes/depois e conferir logs do Editor. Registrar capturas/logs novos nesta pasta.

**Condição de aprovação:** evidência runtime legível para cada caso acima, saves preservados e nenhuma dependência de produção. Até lá, os seis subcasos permanecem pendentes; não declarar T3 aprovada.
