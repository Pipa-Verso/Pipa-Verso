# Modo História × Modo Online

Código do jogo escrito FORA do Assets: `novo/` (versão nova), `antes/` (cópia do Assets de HOJE de cada arquivo que muda),
`aplicar.sh` (leva ao Assets só com a trava e fora do Play). Nada foi gravado no Assets, o Unity não foi aberto, nada foi visto no Play.

## Rodada 1 (01/12/2026, manhã) — JÁ APLICADA ao Assets

Separação Modo História × Modo Online (`ModoJogo.cs`, `MenuInicial.cs`, `TelaAbertura.cs`, `EstadoDemo.cs`, `JogoDemo.cs`, `Jogo.cs`,
`JogoMarcadores.cs`, `Missao.cs`). Esses 8 continuam em `novo/` iguais ao Assets; 5 deles (`EstadoDemo`, `Missao`, `Jogo`,
`JogoMarcadores`, `ModoJogo`) não mudaram de novo e o `aplicar.sh` não os copia. Os outros 3 mudaram na rodada 2 (abaixo).

## Rodada 2 (01/12/2026, tarde) — decisões do Eduardo de 01/12 — ESPERANDO "leve ao Unity"

| Decisão | O que foi feito |
|---|---|
| 1. Só Windows | Entrada pelo launcher com `--bilhete` (Windows). Nada de outra plataforma. |
| 3. Online sem o Digo; nome reservado | Servidor: cadastro e troca de apelido recusam "Digo do Rélo", "Digo do Relo", "DigoDoRelo", "Digo", "Rélo" e disfarces (normalizador do filtro do chat: sem acento, 0/1/3/4/5/7/@/$ como letras, sem espaço/ponto/underline/hífen, letras repetidas juntas, números tirados). Marca `contaOficial` no perfil (só `deploy/moderar.sh oficial`), sem tela. |
| 4. Salas 20–24 | Servidor: `CONFIG.salaMinJogadores = 20`, `salaMaxJogadores = 24`, `jogadoresPorCidade = 24` (era 64). As salas FishNet não existem. |
| 6. Mochila por missão | Servidor: conta nova sem mochila (nem a básica nem a coelhinho); missão de boas-vindas da Dona Cida (`boas_vindas_aceitar`/`boas_vindas_concluir`, ≥ 60 s entre as duas, uma vez por conta). Sem a básica, nenhuma mochila se compra/veste. Jogo: a 1ª fala da Dona Cida no online é a missão (buscar a encomenda dela na Reelo Wear, como a tarefa "roupa"); a encomenda é a mochila, que aparece nas costas. |
| 7. Moderação (Termos §11) | Servidor: `admin_moderar` + `deploy/moderar.sh` (avisar, silenciar X h, suspender X dias, banir trapaca/fraude/conduta, desbanir com ou sem restaurar, historico, oficial). Ban do Nakama + sessões derrubadas; trapaça/fraude zera Coins e Rubis e apaga itens, equipamento e compras das lojas (guardado no histórico). Jogo: avisos aparecem ao entrar; suspensão/ban aparecem como mensagem na entrada. |
| 8. Lojas no online pelo servidor | Jogo: toda compra, venda, serviço e equipamento das lojas (Reelo Pipas, Reelo Wear, Reelo Bikes, Reelo Skate, aba Manobras, bag/baú, recuperar bike) vai para a rota do servidor quando `ModoJogo.Online`; a História continua com a carteira local. Servidor: catálogo completado (122 peças da Reelo Wear, 24 roupas Genies grátis, mochilas), cores do carretel e pipa grátis. |

Escolha da missão (decisão 6): encaixada nas diárias da Dona Cida porque ela já é a única missão do online, já tem marcador "C",
GPS e o caminho até a Reelo Wear (tarefa "roupa"); a Bíblia diz "conquista a mochila básica em uma missão" sem dizer qual.
Espaços antes da mochila: o jogo e o servidor só têm a regra "uma pipa a mais além da equipada" (`Equip.CabeNaBag`); a capacidade
total da bag é pendência da Bíblia (`Equipamento.cs:88-89`). Nenhuma regra nova foi inventada: sem mochila os espaços são os de hoje.
Na História a mochila continua vindo no começo (Prólogo/criação, `JogoPrologo.cs:947`, `JogoDemo.cs:641/688`); a missão 3.6 "A mochila" é só marcador "em breve".
Marcadores das lojas: no online elas já aparecem pelo GPS (pois "loja" de `Mundo/reelo_city.json` e Reelo Bikes/Skate do
`JogoLojasRodas`) e a única trava é `introConcluida`, que o online liga — nada a mudar no `JogoMarcadores`.
Ficou local (de propósito): vestir peça do avatar (ficha), barbearia (hoje não cobra nada com o Genies), retirar bike/skate largado.

### O que vai ao Unity (`bash tools/online/modos/aplicar.sh --fora-do-play`, com a trava)

Alterados (9) — `antes/` = Assets de hoje; o script para se algum mudou depois:
`Scripts/Bike/JogoRecuperarBike.cs`, `Scripts/Demo/Inventario.cs`, `Scripts/Demo/InventarioManobrasBag.cs`,
`Scripts/Demo/InventarioManobrasPipa.cs`, `Scripts/Demo/InventarioRodas.cs`, `Scripts/Demo/MenuInicial.cs`,
`Scripts/Demo/TelaAbertura.cs`, `Scripts/JogoDemo.cs`, `Scripts/JogoDiarias.cs`.

Novos (15): `Resources/Online/servidor.json`, `Scripts/JogoBoasVindas.cs` (parte do `Jogo`, não é MonoBehaviour),
`Scripts/Online/` (ArmazenamentoSessao, ClienteServidor, ConfigServidor, ContaOnline, ErroOnline, ModelosOnline, SessaoOnline,
TransporteHttp) e `Scripts/Online/Unity/` (ArmazenamentoPlayerPrefs, EntradaOnline, LojaServidor, OnlineJogo, TransporteUnity).
Nenhum MonoBehaviour novo. Desfazer: `aplicar.sh --fora-do-play --desfazer`.

Compilação offline: `python tools/online/modos/conferir_compilacao.py` → 547 arquivos (14 trocados, 14 .cs novos), **0 erros**.

### Servidor (já no ar em api.pipa-verso.com)

Arquivos: `servidor/modulo/src/online.ts` (novo), `moderacao.ts` (novo), `config.ts`, `inventario.ts`, `loja.ts`, `conta.ts`, `beta.ts`,
`chat.ts`, `equip.ts`, `bau.ts`, `main.ts`, `tsconfig.json`, `dados/catalogo.json` (59 → 205 itens), `testes/integracao.js`,
`servidor/deploy/moderar.sh` (novo), `CONTRATO_BETA.md`. Originais em `tools/online/antes_online_2026-12-01/`.
Testes: local 518/518; VPS 473/473 (as conferências que adiantam o relógio só rodam no local).

### Para ver no Play depois (por setor, nunca a cidade inteira; combinar horário; cópia do save antes)

1. Menu (cena Abertura): sem `--bilhete`, "Modo Online" mostra "Abra o Pipa Verso pelo launcher"; com bilhete vencido/sem beta,
   a mensagem do servidor no cartão; com bilhete bom (launcher), entra na cidade. Modo História sem conta, igual a hoje.
2. Online, Vila (G131/G132): saldo/itens da conta; sem mochila nas costas; avisos da moderação aparecem uma vez.
3. Online, Dona Cida: missão de boas-vindas → Reelo Wear (encomenda) → volta → mochila nas costas (≥ 60 s); depois a diária normal.
4. Online, Reelo Pipas: pipa grátis, peças Coins/Rubis, skin, cor do carretel, baú (3 ofertas do servidor, sem "outras"),
   vender, completar linha, recuperar, restaurar, aba Manobras.
5. Online, Reelo Wear: bonés (comprar/vestir/tirar), mochilas recusadas antes da missão, roupas Genies "Pegar", peças do avatar.
6. Online, Reelo Bikes e Reelo Skate: manobras, peças, "Pegs e equipar", cores/estampa; recuperar bike (taxa no servidor).
7. Online, casa: bag e baú (equipar, montar, desmontar, instalar linha, mover), teclas de manobra.
8. Modo História (regressão): lojas, carteira local, mochila de começo, Prólogo — tudo igual a hoje.

### Riscos e pendências

- Nada foi testado no Play nem contra o servidor a partir do jogo (só compilação offline e os testes do servidor).
- No online, prêmios de corte e das diárias ainda caem só no save local e somem na próxima resposta do servidor: pagar pela
  cidade (`servidor_corte`/`servidor_cida`) depende do servidor da cidade (FishNet), que não existe.
- Capacidade total da bag sem/com mochila: decisão pendente da Bíblia.
- `tools/online/unity/.../ClienteServidor.cs` e `ErroOnline.cs` também ganharam `TrocarBilhete` e a leitura do erro do beta
  (iguais aos de `novo/`; `tools/online/unity/conferir_compilacao.py` com 0 erros).
