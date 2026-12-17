# Lote 01/12/2026 — 11 correções do Eduardo — FASE DE LEITURA (só analisar, NÃO corrigir)

Ordem do Eduardo (verbatim): "Voce vai colocar agentes pra fazer exatamente o que eu falei ... cada agente vai fazer uma leitura
de cada tarefa e descrever o que é pra fazer e aguardar o meu comando pra fazer as correções."

## Proibido nesta fase (quebrar = trabalho jogado fora)
- Abrir/usar o Unity de qualquer jeito (Unity.exe, unity.exe CLI, tools/rs.sh, run_script, trava tools/.trava_unity). Eduardo:
  "já falei pra parar de fazer coisas sem a minha autorização".
- Usar o Blender ou as ferramentas mcp__blender__* (o coordenador está usando o Blender agora).
- Editar QUALQUER arquivo fora da sua pasta tools/pedidos_2026-12-01/<NN_tema>/. Nada em PipaVerse-Unity63/, nada de commit.
- Comandos que pedem aprovação ao Eduardo: nada de `rm` com curinga/variável, nada de heredoc `python - <<EOF` que edita
  arquivo. Para extrair quadros use um .py salvo na sua pasta e rode `python arquivo.py`.

## O que fazer
1. Leia o pedido do seu item (no seu prompt) e as leis em C:\Users\Usuário\.claude\projects\D--Pipa-Verse-Pipa-Verse\memory\MEMORY.md
   (principalmente: feedback-sem-regressao-e-sem-unity-sem-ordem, feedback-substituido-apagado, feedback-so-o-que-ele-mandou,
   feedback-fios-sempre-aereos, feedback-nada-na-rua, feedback-ruas-sem-remendo, feedback-procurar-antes-de-afirmar).
2. Se o item tem vídeo: extraia quadros (2 por segundo, 960 px) com imageio_ffmpeg para
   tools/pedidos_2026-12-01/<NN_tema>/quadros/q_%04d.jpg (q_0001 = 0,0 s) e OLHE os quadros (Read). Transcrever a fala é opcional
   (faster_whisper já instalado; modelo "small", cpu, int8; não use "medium" — pesa).
3. Procure a causa no código (PipaVerse-Unity63/Assets/PipaVerse/Scripts), na cena/arquivos do disco (ler texto do .unity/.asset
   é permitido; NÃO abrir o Unity) e no histórico (git log/diff, tools/pedidos_*, tools/agentes_*). Diga ONDE procurou.
4. Escreva tools/pedidos_2026-12-01/<NN_tema>/ANALISE.md em pt-BR:
   - O que ele pediu (frase dele) e o que aparece no vídeo/imagem (com tempos/quadros).
   - Causa encontrada (arquivo:linha, objeto, commit que introduziu/reintroduziu — principalmente regressões).
   - O que corrigir, exato: alterar o que JÁ existe (não criar sistema novo em paralelo); o que for substituído/antigo = APAGAR.
   - Como provar que ficou certo e como garantir que nunca volta (regressão = lei).
   - Riscos e o que mais o conserto toca.
5. Termine com um resumo curto (≤ 15 linhas) para o coordenador. NÃO comece correção nenhuma.

Memória da máquina: se tools/.PARAR_MEMORIA existir, pare e avise. Use pouca RAM (nada de carregar a cena inteira em Python).
