# Pedido do Eduardo 12/12/2026 (noite) — REGRAS para os 10 agentes (LEIA TUDO ANTES DE AGIR)

Projeto `D:\Pipa Verse\Pipa-Verse`, Unity 6000.3.25f1 em `PipaVerse-Unity63`, scripts em `Assets/PipaVerse/Scripts`.
SEMPRE pt-BR. Ordem do Eduardo: "não faça nada além do que eu to mandando, você não é livre pra fazer as próprias escolhas".
Cada tarefa tem 2 agentes: o FAZEDOR (faz) e o CORRETOR (controle de qualidade: reproduz o defeito, define o aceite, confere no Play
e REPROVA até estar exatamente como o Eduardo mandou). Pasta da tarefa: `tools/pedidos_2026-12-12b/tN_<tema>/`.

## Leis que valem (texto completo em `.claude/cerebro/LEIS.md`)
- LEIS.md l.46 — certo de primeira: nada de tentativa e erro; meça antes, aplique uma vez, meça depois.
- LEIS.md l.54 — só recursos grátis; todo .glb novo passa por `tools/ue/rs/otimiza_glb.cs`; texturas ≤ 2048 comprimidas; UI sem compressão/streaming.
- LEIS.md l.60–100 — trava do Blender, travas de .cs compartilhado, TRAVA DO UNITY, TESTE NO PLAY (copiar e devolver o save, sem_gravar,
  play_on, fundo_on, continuar_sem_gravar; teleporte tel.sh; teclas a9_zb.cs; print cap_tela.cs; PROIBIDO câmera temporária/RenderTexture em Play),
  ENTREGA, FILA JUSTA DA TRAVA. Aqui a fila é `tools/pedidos_2026-12-12b/fila_trava.txt` e as travas de .cs são `tools/pedidos_2026-12-12b/travas/<Arquivo>`.
- LEIS.md l.659 — sem regressão: o que já foi corrigido/aprovado nunca volta (19 itens do pedido 11/12 estão aprovados — não mexa neles).
- LEIS.md l.694 — colisão de chão = malha do visual atual (se mexer em piso/telhado andável).
- LEIS.md l.1010–1012 — sem remendo: defeito que volta na 2ª rodada = refazer a peça inteira com gerador coerente.
- LEIS.md l.1202–1208 — corte justo: linhas cruzadas SEMPRE terminam em corte, com som (CombateLinha.cs, SomLinhaCortando.cs,
  Resources/ajustes_corte_linha.json); crianças NPC também cortam o jogador.
- Blender: SCRIPT DENTRO DO BLENDER PROIBIDO (nem execute_blender_code); 3D só pela interface com windows-mcp, visível. Modelo novo só vai
  ao Unity depois de APROVADO pelo Eduardo (o coordenador mostra).
- Um MonoBehaviour por arquivo. .cs novo/alterado: preparar fora de Assets e copiar só com `so_play` = play=False; 0 `error CS` depois.
- NUNCA dar Play na cidade inteira; só no setor do teste. Nada no Unity com outro agente em Play (fila + trava).
- NPC/personagem: sem sombra; orçamento leve. Membros dentro da biomecânica (CLAUDE.md).
- Nunca clicar no Unity. Nunca build/.exe. Nunca commit de ProjectSettings; commit só por caminho, sem push, Conventional Commits pt-BR.
- Ao terminar no editor: `git status PipaVerse-Unity63/ProjectSettings` — mudou? `git checkout --` e avise.

## Fluxo obrigatório (FAZEDOR)
1. Ler o pedido, os vídeos/fotos/documentos (em `tools/pedidos_2026-12-12b/referencias/` e no Desktop) e o código real.
2. Gravar `PLANO.md` na sua pasta: causa (arquivo:linha / objeto), o que vai mudar, o que NÃO vai mudar, como vai medir e provar no Play,
   quais leis acima se aplicam. PARAR e devolver o plano ao coordenador (resposta final = o plano). NÃO abrir o Unity para gravar nada antes
   de o coordenador aprovar o plano (leitura de código e do disco pode).
3. Aprovado: implementar, testar no Play, `relatorio.md` + prints ANTES/DEPOIS, commit por caminho. Devolver ao coordenador.

## Fluxo obrigatório (CORRETOR)
1. Agora: estudar o pedido e o código; escrever `ACEITE.md` (lista objetiva do que tem de acontecer no jogo para aprovar, ligada à fala do
   Eduardo) e, se possível sem atrapalhar ninguém, prova do defeito ANTES (fotos). Devolver ao coordenador.
2. Quando o coordenador mandar: conferir no Play item por item, fotos em `production/qa/evidence/pedido-2026-12-12b/tN/`,
   veredito APROVADO/REPROVADO com motivo em `cq.md`. Só aprova o que estiver exatamente como o Eduardo mandou.
