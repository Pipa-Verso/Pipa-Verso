# Ordem do coordenador — pós-queda de 24/11 15:40 (vale para P01, P02, P04, P05, P07, P08, P09)

O PC caiu com tela azul às 15:40:15 (0x3B) e voltou 15:40:36. Não foi falta de memória (10,3 GB livres).
Unity e Blender estão FECHADOS. A trava do Unity é do P03. Save do Eduardo intacto (md5 5e2f9d401ff689a8586e90df1911060b).

## Proibido até novo aviso do coordenador
- Abrir o Unity, entrar em Play, abrir o Blender, pegar a trava, mexer na fila.
- Gravar em PipaVerse-Unity63/Assets (cópias de trabalho ficam em tools/).
- Fechar processo de terceiros (Premiere, wildrig, MCPs, outras sessões).
- Laço de espera: quando acabar o trabalho sem Unity, PARE e devolva o relatório.

## Fazer agora, sem Unity
1. Integridade pós-queda dos SEUS arquivos: git status/diff do que você tocou (scripts, cenas, prefabs, materiais, shaders, .meta),
   md5 dos seus patches e das cópias "antes", arquivo truncado/0 bytes/tamanho estranho, compilação a seco com 0 erros.
   Tudo o que for da sua correção já provada e estiver " M" ou "??" → commite (sem push, nunca ProjectSettings).
2. Adiantar TUDO o que não precisa de Play: correção escrita e compilada a seco, medições pelo disco (YAML de cena/prefab/malha),
   scripts de medida e de foto prontos, lista exata de setores.
3. Plano da sua rodada no formato novo (lei "carregar por partes"): NUNCA a cidade inteira; UM setor por vez; sair do Play e
   reiniciar o editor aos 7 GB; resultado gravado em disco a cada medida; quantos minutos por setor e quantos setores.
4. Vigiar a memória: se o livre cair abaixo de 8 GB ou existir tools/.PARAR_MEMORIA, pare o que estiver pesado e avise.
5. Remada/Blender: frente P01c PARADA e P01d SUSPENSA por ordem do Eduardo. Nada de animação nova no Blender.

## Devolver (curto, com números)
integridade (ok / o que estava quebrado) · o que adiantou · o que só o Play resolve · setores e minutos da sua rodada · hash do commit.
