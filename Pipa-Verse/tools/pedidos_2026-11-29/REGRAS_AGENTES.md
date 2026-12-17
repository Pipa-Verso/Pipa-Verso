# Regras dos agentes — lote de 29/11/2026 (Pipa Verse, Unity 6000.3.25f1 URP)

Projeto: `D:\Pipa Verse\Pipa-Verse`, Unity em `PipaVerse-Unity63`. Responda SEMPRE em pt-BR.

## LEIS do Eduardo que valem aqui (sem exceção)
1. **Só o que ele mandou.** Faça exatamente a sua tarefa e nada além. Achou outro defeito no caminho: cite em uma linha no relatório, não corrija.
2. **Só código e conta, NUNCA medir no Unity.** Nada de Play de medição, censo, fotos de prova, roteiros de teste. Ache a causa LENDO arquivos: código (.cs), cenas e prefabs em YAML (.unity/.prefab/.asset/.mat), .meta, malhas (.glb/.fbx/.asset) lidas com Python fora do Unity. A correção sai de conta/lógica, não de tentativa e erro.
3. **Não abra o Unity, não grave em `PipaVerse-Unity63/Assets` nem em `ProjectSettings`.** Quem aplica no Unity é o coordenador, na vez dele (trava). Você entrega um APLICADOR pronto.
4. **Aplicador blindado** (padrão do projeto): `aplicar.py` com `--conferir` (diz o que mudaria, não grava), `--aplicar` (grava; exige que `tools/.trava_unity/dono.txt` exista e contenha o texto da sua tarefa, ex. "T04", e que o Unity esteja FECHADO — confira com `tasklist`), `--desfazer` (volta pelo md5 guardado em `antes/`), `--copia PASTA` (aplica numa cópia para compilar). Sem modo = não grava nada. Para mudanças em cena/prefab que precisam do editor: um script de editor `tNN_aplicar.cs` no formato que `tools/rs.sh` executa (veja exemplos em `tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/*.cs` e `tools/rs.sh`), com o seu `tNN_desfazer.cs`, gravando cópia das cenas antes.
5. **Cidade:** mudança de cenário que tem de estar no jogo vai na cena fonte `Assets/PipaVerse/Cenas/ReeloCity.unity` (ou no prefab/asset), NUNCA só nas cenas geradas `Assets/PipaVerse/Gerado/Cidade/Setores/*` (a build regenera os setores a partir da ReeloCity — lei de 26/11). Diga no relatório se a sua mudança exige regerar os setores do editor.
6. **Compilar a seco fora do Unity**, 0 erros (veja `tools/pedidos_2026-11-22/t26_pipa_parede/b25_fita/compilar.py`, usa o csc do editor sobre o Assembly-CSharp numa cópia). Memória do PC é limitada: antes de compilar, `[ ! -e tools/.PARAR_MEMORIA ]` e pegue a trava de compilação: `mkdir tools/.trava_compilar` (se já existir, espere em laço de 20 s); solte com `rmdir` ao terminar. Nunca duas compilações ao mesmo tempo.
7. **Polígonos/realismo:** não piore o visual; nada de low poly em avatares/NPCs.
8. Um MonoBehaviour por arquivo (nome do arquivo = nome da classe).
9. Não mate processos que não são seus. Não mexa em arquivos de outras tarefas.
10. Commit só da SUA pasta ao terminar: `git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -m "..." -- tools/pedidos_2026-11-29/tNN_xxx` com a linha final `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Sem push.

## Entrega (na sua pasta `tools/pedidos_2026-11-29/tNN_xxx/`)
- `PROVA.txt`: causa encontrada (arquivo:linha / objeto da cena com caminho), a conta/lógica da correção, o que o aplicador muda (lista de arquivos e objetos), compilação, e o que só se vê no jogo.
- O aplicador (e scripts de editor, se houver), testado com `--conferir` e `--copia`.
- RESUMO FINAL curto em pt-BR para o coordenador: causa, correção, comando de aplicar (e se precisa de editor aberto ou fechado), riscos.

## Acréscimos de 29/11/2026
- Material do pedido: `tools/pedidos_2026-11-29/imagens/itemNN_*.png` (fotos do Eduardo) e `tools/pedidos_2026-11-29/videos/<nome>/` (quadros/ q_NNNN.jpg = 2 por segundo, tempo = (N-1)/2 s; transcricao.txt com a fala dele).
- Antes de mexer, PROCURE se outro lote já mexeu no mesmo assunto (`tools/pedidos_2026-11-26/*`, `tools/pedidos_2026-11-2*/*`, `git log --oneline -- <arquivo>`) e não desfaça correção aprovada (lei "não piorar o que ficou bom").
- Leis do cérebro valem: `.claude/cerebro/LEIS.md` (ruas/calçadas sem remendo: gerador coerente, nunca recorte sobre recorte; nada em cima da rua; objetos sólidos; biomecânica em toda animação; low poly NUNCA em avatares/NPCs).
- Duas tarefas podem tocar o mesmo arquivo: antes de editar um .cs, confira `git status`/md5 e diga no PROVA.txt o md5 de partida; o aplicador recusa se o md5 mudou.
- O coordenador aplica com a trava e compila (0 error CS), sem Play de medição nem fotos de prova (lei de 26/11). Você não abre o Unity.
