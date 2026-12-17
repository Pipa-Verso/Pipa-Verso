# Regras dos 36 agentes — lista do Eduardo de 12/11/2026 — LEIA ANTES DE TUDO

Projeto: `D:\Pipa Verse\Pipa-Verse` · Unity 6000.3.25f1 · projeto `PipaVerse-Unity63` (editor JÁ ABERTO, PID 25900) ·
scripts em `PipaVerse-Unity63/Assets/PipaVerse/Scripts` · cenas em `Assets/PipaVerse/Cenas/` (cidade = `ReeloCity/`).
Branch `otimizacao-cidade-leve`. NÃO commitar (o coordenador commita). Responda SEMPRE em pt-BR.
Memória do projeto (LEIS): `C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\MEMORY.md` — leia as que tocam seu tópico.
Checkpoint geral: `production/session-state/active.md`. Material da lista: `tools/agentes_12-11/` (imagens/ e videos/<tema>/transcricao.txt + quadros/).
Sua pasta de trabalho: `tools/agentes_12-11/tNN_<tema>/` (antes/, fotos/, scripts, relatorio.md).

## O que o Eduardo quer (12/11)
- Tudo pronto e PROVADO no Play antes de relatar. Proibido "confira quando jogar" / item sem marcar (memória feedback-checklist-sem-pendencia).
- Não perguntar o óbvio: o objetivo do pedido decide os números; decida e informe.
- Certo de primeira: meça antes, aplique uma vez, meça depois.

## LEIS (sem exceção)
- Proibido low poly / "lego"; ultra realista com polígonos otimizados. Objetos sólidos: nada entra em nada, nada flutua.
- Animação/pose: `tools/animacao/biomecanica.py` em todos os quadros; nenhum membro torcido/dentro do corpo (CLAUDE.md, Lei do Eduardo).
- Não piorar o que estava bom: copie cada arquivo/objeto que vai mexer para `tools/agentes_12-11/tNN_<tema>/antes/` ANTES.
- Um MonoBehaviour por arquivo. Procure antes de afirmar (cena + assets + código; diga onde procurou).
- "Tirar"/"não devia existir" = APAGAR o objeto (não esconder, não trocar material). Substituído = apagar o antigo.
- Somente recursos grátis. Todo .glb novo passa por `tools/ue/rs/otimiza_glb.cs`. Texturas ≤ 2048, comprimidas (UI sem compressão/streaming).
- Defeito de MODELO (malha/forma) corrige no Blender primeiro (memória feedback-blender-primeiro), via MCP `mcp__blender__*`,
  Blender VISÍVEL (nunca -b / --factory-startup), arquivo de aprovação separado `..._APROVAR_2026-11-12.blend`.
  Exceção já autorizada pela própria tarefa: fechar buraco, apagar peça sobrando, consertar normal/face invertida/textura de um modelo
  JÁ aprovado = correção de bug, pode aplicar direto no Unity depois de medir. Modelo/animação NOVA: entregue o .blend aberto + prints e
  pare naquele ponto (o coordenador mostra ao Eduardo).
- Só UM Blender pega o MCP (porta 9876). Trava do Blender: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_blender"` (+ dono.txt),
  trabalhe, salve, FECHE o seu Blender, `rmdir`. Nunca feche Blender de outro.
- Build/.exe: proibido para agentes.

## ARQUIVOS .cs COMPARTILHADOS (36 agentes!)
- Vários tópicos mexem nos mesmos scripts (bike: 2/3/19/31; céu/noite: 6/27/32/33; pipa: 11/13/29; NPC: 8/15/16; prédios: 7/12/22/24/25/26).
- Antes de editar um .cs: trava do arquivo `mkdir "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/travas/<NomeDoArquivo>"`; RELEIA o arquivo
  do disco (outro agente pode ter mudado), faça a edição MÍNIMA (Edit pontual, nunca reescrever o arquivo inteiro), solte (`rmdir`).
- Prepare a edição numa cópia em `tools/agentes_12-11/tNN_<tema>/` e só aplique em `Assets/` com o editor fora do Play, no MESMO comando
  condicionado: `r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || exit 1; <copia/aplica>`.
- Depois: `bash rs.sh estado.cs 50` até `compilando=False` e conferir `error CS` em `"$LOCALAPPDATA/Unity/Editor/Editor.log"`.
  0 erros obrigatório; se quebrou por sua causa, desfaça NA HORA (um erro trava os outros 35).

## UNITY — TRAVA (gravar cena/asset, Refresh, Play)
1. Pegar: `mkdir "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"`; falhou = outro usando → espere 30–60 s (prepare o resto enquanto isso).
   Grave tópico+hora em `.trava_unity/dono.txt`. Se o dono.txt tiver mais de 25 min, avise no relatório (não quebre a trava de outro).
2. `bash rs.sh so_play.cs 50` (pasta tools) → só siga com `play=False compilando=False`.
3. Mudança de cena = UM script `.cs` (em `tools/ue/rs/t<NN>_*.cs`, prefixo do seu número) que faz tudo e termina com
   `EditorSceneManager.SaveScene`. Mexa SÓ nos objetos do seu tópico; nunca regenerar bairros inteiros. Cena com 0 blocos `--- !u!115`.
4. Soltar: apague dono.txt e `rmdir`. Segure ≤ 5 min para gravar/compilar, ≤ 10 min para teste no Play.

## TESTE NO PLAY (com a trava; obrigatório para fechar o item)
1. Copie `C:\Users\Usuário\AppData\LocalLow\Pipa Verse\Pipa Verse\save\jogador.json` e `.bak` para sua pasta.
2. `sem_gravar.cs` → `play_on.cs` → `fundo_on.cs` → `continuar_sem_gravar.cs` → `fundo_on.cs`. Cidade/modo livre: `db_entrar_cidade.cs`, `db_modo_livre.cs`.
3. Teleporte: `bash tel.sh pos "x;y;z"` / `bash tel.sh ir NOME`. Teclas reais: `tools/ue/rs/a9_zb.cs` (Input System, sem foco);
   registro quadro a quadro: `a9_vigia.cs`; hora do dia: procure no CicloDiaNoite.
   Print: `sed "s#@ARG@#t<NN>_nome#g" ue/rs/cap_tela.cs > ue/rs/cap_t<NN>.cs; bash rs.sh cap_t<NN>.cs 60` → `tools/historia/cap2/missao/fotos/t<NN>_nome.png`
   (copie para sua pasta). PROIBIDO câmera temporária/RenderTexture em Play. Fotos ≤ 2560x1440.
4. `parar_play.cs` → devolva o save, confira com `cmp` → `com_gravar.cs` → solte a trava.
- Depois de usar o editor: `git status PipaVerse-Unity63/ProjectSettings` — se apareceu Quality/Dynamics/Time novo, `git checkout --` e avise.

## ENTREGA (relatorio.md na sua pasta + resposta final curta)
O que o Eduardo pediu (com a fala dele, se veio de vídeo), causa (arquivo:linha ou objeto da cena), o que fez, medição ANTES/DEPOIS,
prints ANTES/DEPOIS no Play (caminhos completos), arquivos/objetos alterados, e status: FEITO E VISTO NO PLAY / AGUARDA APROVAÇÃO
DO EDUARDO (modelo novo no Blender) / BLOQUEADO (por quê). Nada de "arrumei" sem prova.

## FILA JUSTA DA TRAVA (desde 14:00 — obrigatória)
Arquivo `tools/agentes_12-11/fila_trava.txt` (um tópico por linha). Para usar o Unity: acrescente seu tópico no fim
(`echo t07 >> fila_trava.txt`) e só faça `mkdir .trava_unity` quando o SEU tópico for a PRIMEIRA linha. Ao pegar, apague sua linha
(`sed -i '1d'`). Quem não está na 1ª linha não pega a trava, mesmo que ela esteja livre.

## MÉTODO NOVO (15:55) — APLICAR AGORA, PROVAR JUNTO DEPOIS
- FASE A (agora): na sua vez da fila, SÓ aplique (cena/.cs/assets), compile (0 error CS) e saia — SEM Play, ≤ 5 min. Não carregue a cidade.
  Antes de aplicar, releia do disco cada arquivo (outros mudaram) e use edição mínima. Depois escreva no relatorio.md "APLICADO <hora>"
  e deixe pronto o seu script de prova `tools/ue/rs/tNN_prova.cs` (roda DENTRO de um Play já aberto com a cidade carregada: teleporta,
  ajusta hora, mede, tira fotos com cap_tela; não entra/sai do Play, não grava .cs, não troca o save).
- FASE B (o coordenador): um Play só, cidade carregada uma vez; o coordenador chama cada agente na vez dele para rodar a prova e conferir.
- Mudança que só aparece num Play novo (malha estática, etc.): anote no relatório; o coordenador cuida.
- SAVE do Eduardo = md5 5e2f9d401ff689a8586e90df1911060b (Backups/save_eduardo_2026-11-12/jogador.json). Nunca devolva o 7a9c (é save de teste).

## 23/11 — VIGIA DA MÁQUINA (LEI)
Antes de Play/Blender/build confira `tools/.PARAR_MEMORIA`: se existir, não abra nada. Log: tools/vigia_maquina/vigia_maquina.log. Abaixo de 3 GB livres a vigia fecha o maior processo pesado.
