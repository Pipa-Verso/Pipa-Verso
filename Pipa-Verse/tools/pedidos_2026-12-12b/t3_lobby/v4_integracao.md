# T3 · Lobby V4 · 15/12/2026

## Caminho ativo no código local

Referências do cliente relativas a `PipaVerse-Unity63/Assets/PipaVerse/`. Servidor relativo a `tools/online/servidor/`.

1. `Scripts/Demo/TelaAbertura.cs:285–288` cria e conecta o lobby. `Scripts/Online/Unity/EntradaOnline.cs:57–73,115–127` antecipa a troca do bilhete do launcher e prevê retomada da sessão.
2. `Scripts/Online/Unity/OnlineJogo.cs:19–55` lê `Resources/Online/servidor.json`. A URL configurada é `https://api.pipa-verso.com`. A substituição de teste via SessionState depende de UNITY_EDITOR.
3. `Scripts/Online/Unity/GrupoOnline.cs:23–66` chama `Scripts/Online/ClienteServidor.cs:241` em `/v2/rpc/{id}?unwrap`. A infraestrutura em `infra/instalar.sh:2,22` identifica Hostinger KVM 8 em São Paulo. O encaminhamento padrão em `infra/caddy/Caddyfile:37–38` aponta para Nakama na porta interna 7350. Em 15/12 a consulta ao Docker da Hostinger confirmou pipaverse-nakama-1 saudável. A API respondeu 200 em /healthcheck. Não foi iniciado servidor local. O pacote remoto index.js montado coincide com o build/index.js anterior às edições desta sessão. A comparação não comprova quais handlers estão carregados no processo.

## Reserva e cidade

O cliente confirma titular e modalidade antes de guardar a sala. Reutiliza pedidoId em erro transitório do mesmo pedido e muda a chave ao mudar modo ou código. GrupoOnline mantém a presença a cada 30 segundos e libera a reserva na volta à abertura. O ensaio em memória cq/renovacao_20261215_011544.txt registrou duas presenças e uma saída em 31,5 segundos.

No código TypeScript local, cidade_entrar já consulta a reserva e servidor_cidade_status aceita a associação da cidade com salaId. Estas mudanças não foram publicadas. O cliente ainda não possui transporte de simulação da cidade. Em 15/12 a consulta agregada somente leitura registrou 0 cidades ativas entre 3 cadastradas, com sinal mais recente de 1.151.738 s para um máximo de 30 s. Sem listeners UDP de 7770 a 7790. Faltam o transporte e a validação com duas contas reais em ambiente autorizado.
## Reprodução local a partir da raiz

```powershell
node tools/online/servidor/modulo/node_modules/typescript/bin/tsc -p tools/online/servidor/modulo --noEmit --pretty false
node tools/pedidos_2026-12-12b/t3_lobby/v4_offline.cjs
```

Em 15/12 os comandos passaram, com 29/29 casos em v4_resultado_20261215.txt. O script transpila config.ts, util.ts, servidor.ts e lobby.ts em memória. Usa relógio, IDs, armazenamento, amizades, usuários e elegibilidade isolados. Não valida persistência em produção, latência de rede nem clientes simultâneos.
## 15/12 01h34 · Hostinger isolada

Duas contas temporárias, amizade e recusa seguida de novo convite e aceite, grupo 2/4, Casual na mesma sala e Treino preservando grupo. Dois bilhetes autenticados pela cidade de QA. Em cq/dupla_20261215_013157.txt, dois clientes HTTP em um Editor via ponte de teste. A recebeu B com 11 renderizadores, duas posições com erro zero, troca de avatar e saída. A ponte resgata os bilhetes. Não são dois executáveis. O módulo de QA conciliou corte, três divisões, enrosco, ruptura e rabiola nas duas contas. Uma coleta concorrente venceu, repetição idempotente. Eventos de contrato gerados em qa_vps/contrato.py. Não demonstra uma partida sincronizada. Produção permaneceu intacta.

## 15/12 · Resultado da integração às 01h46

GrupoOnline.EntrarSala agora pede cidade_entrar quando sala_entrar informa uma instância e confere o titular e o destino. A validação da assinatura é do serviço de cidade na VPS de QA, acionado pela ponte. Sem vínculo, o servidor mantém as salas lógicas existentes. A presença dos colegas utiliza lobby_presenca. Não há transporte dedicado da partida no cliente.

- cq/dupla_20261215_013951.txt e dupla_20261215_014026.txt passaram nos sentidos A→B e B→A no mesmo Editor. A ponte renova a autenticação de QA. Uma execução anterior com sessão expirada foi descartada.
- cq/posse_20261215_014438.txt confirma troca da peça paga sem posse, preservação com posse e limpeza da bag na troca de conta em memória. A primeira criação completa com conta nova não foi medida neste ensaio.
- cq/fluxo.txt e qa_vps/fisica.txt registram o envio dos valores reais de pv_fluxo.cs por qa_vps/fluxo.py. O serviço reconciliou 50 → 25 → 12,5 → 6,25 → 3,125 m, enrosco, ruptura e rabiola 6 → 3 m, uma coleta vencedora e repetição idempotente. O teste reproduz eventos de física gravados. Não conecta a física das duas partidas ao vivo.
- Serviço temporário encerrado. Contêineres, rede, banco em memória, contas e diretório temporário removidos. Sem publicação.

## 15/12 10h16 · validação em duas contas temporárias

A primeira criação no espelho passou com gravação e leitura autenticada em outra sessão e isolamento da conta B em cq/persistencia_20261215_095727.txt. Em cq/linha_20261215_100448.txt o abandono ocorreu antes da resposta da queda. A resposta conciliou 18 m e uma única pipa após clique duplo.

O módulo de teste da VPS usa URL_SIMULACAO na rede privada da instância isolada. O servidor confere o bilhete, o identificador da reserva e os comandos de voo. O cliente só cria VooCidade em sala com protocoloVoo igual a comandos-v1. O serviço qa_vps/simulacao.py tem dois participantes, simula segmentos no mesmo plano e registra os eventos na autoridade da instância. É uma ferramenta de QA de uma rodada. Não habilitar essa configuração em produção. O recorte foi medido em cq/cliente_20261215_101327.txt com dois clientes HTTP no mesmo Editor, nova tentativa de comando idempotente e resposta antiga descartada no relançamento. O primeiro acesso pela interface da ponte Docker expirou. A comunicação funcionou com o serviço de simulação no mesmo namespace de rede do contêiner de teste. As simulações 100850 e 101025 não são evidência de sucesso.

Testes locais em 15/12 às 10h16 passaram com 29 casos de v4_offline.cjs, 19 de fatear_offline.cjs, 10 de tools/online/servidor/modulo/testes/pipa_caida_offline.cjs e 7 de python -B -m unittest teste_simulacao no diretório qa_vps. A simulação de teste não inclui a física completa da cidade, segunda partida nem distribuição das novas rotas em produção.
