# Lote 01/12/2026 — FASE DE CORREÇÃO (autorizada pelo Eduardo em 02/12)

Ordem dele (verbatim, 02/12): "Aprovado, pode levar ao unity e prosseguir com as 11 tarefas que eu te passei".
LEI 02/12 (feedback-esperar-quando-ele-manda): "levar ao Unity" = SÓ copiar os arquivos para o Assets (com a trava,
Unity FECHADO) e o coordenador commita. NÃO abrir o Unity, NÃO compilar pelo editor, NÃO dar Play ("quem testa sou eu,
não você"). Conferência de erros só por código: todo símbolo usado existe (grep/git grep entre os .cs), chaves/sintaxe
conferidas, diffs revistos. Mudança de cena (.unity) só por edição de texto do YAML fora do Unity, com cópia antes; se
exigir o editor, deixe o aplicador pronto e marque BLOQUEADO (o coordenador leva ao Eduardo). Build/.exe continua PROIBIDO
(só no fim do lote inteiro, com a ordem dele — memória feedback-nunca-compilar-com-pendencia).

Projeto `D:\Pipa Verse\Pipa-Verse`, Unity 6000.3.25f1, projeto `PipaVerse-Unity63`, scripts em
`PipaVerse-Unity63/Assets/PipaVerse/Scripts`, branch `otimizacao-cidade-leve`. Responda SEMPRE em pt-BR.

## O que fazer
1. Leia a SUA `tools/pedidos_2026-12-01/<NN_tema>/ANALISE.md` (feita na fase de leitura) e as leis em
   `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\MEMORY.md` que tocam o seu tema.
2. Aplique EXATAMENTE a correção da análise: alterar o que já existe, nada de sistema novo em paralelo;
   o que for substituído/antigo = APAGAR (não esconder). Só o que ele pediu, nada além.
3. Aplicar copiando para o Assets (Unity fechado) + conferência por cálculo/código (sem compilar no editor) (LEI feedback-so-codigo-sem-medir, 26/11):
   PROIBIDO Play de medição, prints de prova, medir no Unity ou tentativa e erro. A correção sai do código, com a conta
   feita a partir dos dados lidos fora do Play (texto da cena/asset, clipes, malhas). O Unity NÃO é aberto (lei 02/12); antes era: aplicar com a
   trava e compilar. Garanta que não volta com a conferência de regressão por código citada na análise.
   Item 11: NÃO mexer em nenhuma Torre_Tn/SM_Torre (lei feedback-torres-ficam) até o Eduardo autorizar; deixar a correção
   das torres pronta numa cópia em tools/.
4. Escreva `tools/pedidos_2026-12-01/<NN_tema>/RELATORIO.md` (pt-BR): o que fez, arquivos/objetos alterados (lista exata
   de caminhos), a conta/conferência por código, e status: APLICADO (copiado, símbolos conferidos por grep) / BLOQUEADO (com o motivo).
5. NÃO faça commit (o coordenador commita só os caminhos da sua lista). NÃO faça push.

## Decisões já tomadas (não perguntar)
- Item 1: em 1ª pessoa, correndo/andando sem pipa, o corpo vira junto com a câmera (padrão de 1ª pessoa); empinar fica
  idêntico ao i01/T04 (não mexer). Balanço de câmera fraco, com chave no inspector.
- Item 2: apagar a rede LN inteira + os itens da lista da análise; os 5 becos/escadarias (LN_039/041/043/044/045) ganham
  poste de energia ligado à RE (lei fios-sempre-aéreos). Vila não mexe.
- Item 4 + 5 juntos: opção (a) — Continuar abre a cena `Quarto` (o quarto único "depois"); o baú vai para esse quarto; o quarto
  duplicado dentro de `Interior_casa` da cidade é APAGADO. Os agentes 04 e 05 combinam pela pasta: 05 cuida do quarto/cena,
  04 do save/Continuar/baú/inventário/marcador. Decidido por ele (02/12): bag "Mantem como está" (capacidade de hoje);
  baú "Inventario completo" = sem limite (constante única em `Equipamento.cs`).
- Item 11: torres AUTORIZADAS por ele (02/12, "Ta autorizado") — conserto do T18 (análise 3.3), aparência idêntica.
- Item 6: se for H3 (celular existe mas não se vê), registrar com print e NÃO mudar celular/pose (aprovados); corrigir a animação.
- Item 8: ramal sem casa/prédio pela malha = APAGAR (lei: substituído = apagado); regerar `obstaculos_pipa.bytes`.

## Unity — FECHADO (lei 02/12). A seção abaixo vale só para a trava de ARQUIVOS e o save; nada de editor, compilar ou Play.
- Regras completas da trava e do Play: `tools/AGENTES_REGRAS_2026-11-12.md` (seções "ARQUIVOS .cs COMPARTILHADOS",
  "UNITY — TRAVA", "TESTE NO PLAY"). Use a pasta de travas de arquivo `tools/pedidos_2026-12-01/travas/<NomeDoArquivo>`.
- Trava do editor: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"` + `dono.txt` (item+hora). Segure o mínimo
  (≤ 5 min gravar/compilar, ≤ 10 min Play). Um Play por vez. 0 `error CS` obrigatório; quebrou, desfaça na hora.
- .cs em Assets só com o editor fora do Play (`so_play.cs` = play=False) e com a trava do arquivo; edição mínima, relendo do disco.
- Save do Eduardo: copiar `jogador.json`/`.bak` antes, `sem_gravar.cs`, devolver e conferir com `cmp`, `com_gravar.cs`
  (lei teste-nao-apaga-save).
- Depois de usar o editor: `git status PipaVerse-Unity63/ProjectSettings`; se mudou sem ser seu, `git checkout --` e avise.
- Se `tools/.PARAR_MEMORIA` existir: pare, solte a trava e espere (não mate o Unity de ninguém).
- Blender: PROIBIDO para agentes (o coordenador está nele; scripts no Blender são proibidos por lei).
- Nada de `rm` com curinga/variável; nada de heredoc que edita arquivo.
