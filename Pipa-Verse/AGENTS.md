# Pipa Verse — instruções para Codex

## Contexto
- O projeto Unity executável fica em `PipaVerse-Unity63/`; a raiz também contém assets-fonte, documentação e ferramentas. Não trate toda a raiz como um projeto Unity.
- O editor registrado em `PipaVerse-Unity63/ProjectSettings/ProjectVersion.txt` é a fonte de verdade da versão. Plataforma alvo conhecida: Windows.
- Inspecione o sistema e os padrões locais antes de alterar código. Não presuma que recursos mencionados no contexto do produto já existem.

## Execução
- Faça diretamente tarefas claras e autorizadas, limitadas ao pedido. Preserve alterações preexistentes e arquivos não relacionados.
- Para mudanças pequenas, trabalhe diretamente. Para mudanças especializadas, escolha apenas a skill/agente relevante. Delegue tarefas independentes, sobretudo leitura, só quando reduzir tempo ou carga de contexto; não deixe agentes editarem os mesmos arquivos.
- Em mudanças de código, localize os testes e comandos já usados pelo projeto e execute validação proporcional. Não faça builds do Unity sem necessidade: podem reimportar/gravar estado em `Library`, cenas e caches.
- Não confunda arquivos locais ignorados com o harness versionado; o `.gitignore` libera somente Skills e definições de agente Codex do projeto.
- Não manipule assets binários, cenas ou prefabs por scripts sem inspecionar o arquivo, o destino e os riscos. Faça cópia de segurança antes de transformação destrutiva de asset.

## Segurança e limites
- As políticas reais de sandbox/aprovação do Codex prevalecem. Estas instruções não autorizam escalonamento, acesso externo, credenciais, push, deploy ou exclusão irreversível.
- Nunca exponha nem copie tokens, chaves, arquivos de autenticação ou dados privados para logs, skills ou relatórios.
- Não instale dependências nem servidores MCP sem verificar origem, versão, necessidade e comandos. Não deduza que um servidor está ativo a partir de uma configuração.
- Não altere arquitetura, engine ou pacote sem necessidade demonstrável e justificativa ligada ao pedido.

## Evidência e conclusão
- Separe implementado, testado, compilado e validado funcionalmente. Informe comandos executados e limitações; nunca alegue teste/build que não ocorreu.
- Revise o diff da tarefa e relate defeitos concretos com arquivo e localização. Não invente garantia de ausência de regressões.
- Em pergunta ou alteração pequena, dispense revisão pesada.

## Continuidade
- Reutilize documentação, Git e estado existente. Registre em `docs/codex/` somente decisões duráveis, estado atual material e validação pendente que ajude uma sessão futura. Não gere relatórios por pergunta.
