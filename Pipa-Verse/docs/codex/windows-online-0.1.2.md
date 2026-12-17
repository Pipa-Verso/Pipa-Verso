# Windows Online 0.1.2 · 15/12/2026

Candidata local em `D:\Pipa Verse\PipaVerse-Web\Build\Windows-Online1512`. O canal estável continua em 0.1.1. A pasta do launcher foi restaurada após a abertura da candidata. A atualização real de 0.1.0 para 0.1.1 teve 2.521 hashes válidos. Backup anterior em `windows2025/backup010`.

## Checklist de validação

- [x] Compilação Windows IL2CPP com zero erros e 43 avisos. [Relatório local](../../tools/pedidos_2026-12-12b/builds/modos1512/windows2025/report.txt). Assinatura e hashes conferidos com empacotar.py. São 6 arquivos alterados e 408.947.004 bytes para atualizar da 0.1.1.
- [x] Launcher com sessão já conectada, troca do bilhete, menu, lobby, rosto, prévias de camisa masculina e vestido feminino, descarte e restauração do visual. Nenhuma confirmação de edição da conta.
- [x] 32 testes de contrato em `node tools/pedidos_2026-12-12b/t3_lobby/v4_offline.cjs`. Testes locais de C# com dependências simuladas cobriram 13 verificações de voo/avatar e 23 cenários de reserva.
- [x] Servidor isolado na Hostinger com módulo atual, duas contas, grupo, posições e fichas recíprocas, cache, saída, recusa de posição antiga com código 9, nova autenticação, persistência e ausência de duplicatas. Recursos removidos. [Teste local de integração](../../tools/pedidos_2026-12-12b/builds/modos1512/windows2025/qaonline/contrato-utf8.py) exige Python em UTF-8 e autorização de infraestrutura.
- [ ] Validar login de Eduardo e partida completa. A sessão disponível pertence a outra conta.
- [ ] Verificar simultaneamente dois clientes gráficos na mesma cidade, montagem remota, interrupção, perda de reserva e retorno ao lobby. Treino solo não exercita GrupoCidade.
- [ ] Medir cidade e separar carregamento, CPU, GPU e rede. Na cena Abertura da candidata houve quadros de 768 e 211 ms. As últimas 13 janelas tiveram médias de 176 a 180 FPS e pior quadro de 28 ms. Não usar essas médias para aprovar ReeloCity.
- [ ] Confirmar o relançamento no serviço de simulação. O cliente preserva sequência e ignora cortes antigos, mas comandos-v1 não oferece reinício explícito da pipa cortada.
- [ ] Avaliar corrida entre conferência e liberação da reserva em duas sessões da mesma conta. O servidor atual não condiciona sala_sair à versão.
- [ ] Publicação da candidata e atualização real do launcher após aprovação funcional. Preservar canal anterior para rollback.

## Alterações

GrupoOnline.cs confere conta, modo, sala e instante antes de liberar uma reserva após falha definitiva. Falhas transitórias preservam a reserva. JogoGrupoCidade.cs só confirma a versão do avatar montado e agenda nova tentativa após falha. Uma reserva perdida na cidade leva à Abertura pelo fluxo de TelaAbertura.cs com retomada da sessão em memória. O fluxo não envia saída de uma reserva já substituída.
