# t36 — "Do nada tá baixando a resolução do jogo." (Eduardo, 12/11/2026)

## STATUS: AGUARDANDO FASE A (aplicar) e FASE B (prova no Play único do coordenador)
- FASE A automática: `t36_resolucao/fase_a.sh` roda em segundo plano (log `fase_a.log`): espera o t36 ser a 1ª linha da fila e a
  trava livre, relê os 4 arquivos, copia (ou aplica `t36.patch` no que mudou), compila, confere `error CS` nos 4 arquivos
  (desfaz na hora se houver) e solta a trava. Ao terminar, escreve "APLICADO <hora>" no fim deste relatório.
- FASE B (coordenador, Play já aberto com a cidade): `bash rs.sh t36_prova.cs 60` (sem ARG = 200 s no Centro, forçar subir/descer e
  depois o Automático explícito). Depois de ~205 s: `sed "s#@ARG@#ler depois#" ue/rs/t36_prova.cs > ue/rs/t36_prova_ler.cs;
  bash rs.sh t36_prova_ler.cs 30` → log em `t36_resolucao/vigia_depois.txt`; fotos `tools/historia/cap2/missao/fotos/t36_depois_*.png`.
  Esperado (máquina RTX 3060 Ti = nível 2): "render 1,00" constante nas linhas de 0 a 110 s mesmo com "simulado: Automático DESCE";
  com o explícito (110–141 s) a escala cai e o aviso aparece na foto `t36_depois_explicito_aviso.png` (= o comportamento de antes).
  No fim a prova devolve a qualidade da sessão (Automático padrão, nível inicial). Rodar com `sem_gravar` ligado (como sempre).
- Histórico: esperei a trava das 11:20 às 16:45 (editor travado/caído, cidade 12 min para carregar, o12* fora da fila).
Esperei a trava de 11:20 a 15:10: o editor travou às 11:05 (t14), caiu às 12:59, a cidade levou 12 min para carregar
com a build da outra sessão rodando no mesmo disco, e quando a fila justa começou eu fiquei em 16º lugar (a trava estava com
o `o12d`, que não está na fila). Saí da fila (`fila_trava.txt`) para não deixá-la parada quando chegasse a minha vez.
**Nada foi aplicado em `Assets/`**: os 4 arquivos do jogo estão iguais aos de antes (conferido com `cmp`).

## Causa (procurei em todos os .cs de Assets: renderScale, SetResolution, ScalableBufferManager, SetQualityLevel, dynamic resolution)
- Nada no código chama `Screen.SetResolution` nem usa Dynamic Resolution. A tela da janela não muda; o que cai é a
  **escala do render interno** (URP `renderScale`) e o antisserrilhado.
- `Demo/QualidadeAuto.cs:104-109` (Controlador): no **Automático** (que é o padrão), quando o p95 do quadro fica acima de 28 ms
  por 2 janelas de 4 s (Média) o nível desce → `JogoDemo.cs:386` → `MenuInicial.BaixarQualidade` → `JogoDemo.Qualidade` →
  `Mundo/PerfilGrafico.cs:55` `urp.renderScale = EscalaRender(q)`; na Baixa `EscalaRender` = 0,7–0,8, com teto de 720p
  (`PerfilGrafico.cs:47-49`) + FXAA (`JogoDemo.cs:301`). Numa tela de 1080p isso dá 0,67 (720p esticado por FSR) + FXAA = imagem borrada.
  Com folga (p95 < 18 ms por 32 s, 90 s depois da última troca) ele sobe para a Média (escala 1,00, SMAA) — então fica nítido
  num lugar leve e borra sozinho ao entrar no Centro.
- Medido nos logs: build `Player-reinicio.log:586` "[Qualidade] Automático sobe: folga: p95 15 ms < 18 por 32 s";
  editor (Play do Eduardo) abre sempre "nível 0 (Automático, último nível estável)" (Editor.log/Editor-prev.log, 8 vezes)
  com as preferências do editor `pipaverse.qual.manual=0`, `pipaverse.qual.seguro=0` (Baixa gravada como "estável" depois de uma
  recuperação de Play que caiu) — ou seja, no editor o jogo começa a 0,67 e o Automático fica subindo e descendo a escala.
- `OrcamentoVideo.AplicarUrp` (perfil mínimo, placa ≤ 1 GB/RAM ≤ 6 GB) também limita a escala, mas pela máquina e uma vez só —
  não é o que muda "do nada" (nesta máquina, RTX 3060 Ti 8 GB/32 GB, não é perfil mínimo).

## O que fiz (cópias prontas em `tools/agentes_12-11/t36_resolucao/novo/`, diff em `t36.patch`, originais em `antes/`)
- **Nitidez separada do nível** (`PerfilGrafico.NivelNitidez`): escala do render e antisserrilhado seguem a qualidade
  **escolhida por ele** (manual) ou, no Automático padrão, o **nível da máquina** — fixo a sessão inteira. O Automático continua
  trocando só sombras (resolução/distância/cascatas), MSAA, SSAO, bloom, sombras pequenas e raios do streaming (distância/densidade).
- **Automático explícito**: só se ele escolher "Automático" no menu Configurações (− / +) a escala volta a acompanhar o nível;
  aí cada troca aparece na tela ("Qualidade automática: resolução interna 100% → 67%. Para fixar, escolha a qualidade em
  Configurações.") — `QualidadeAuto.AutoExplicito` (preferência `pipaverse.qual.auto_explicito`, não gravada em teste/sem gravar).
- **Log de toda troca**: `PerfilGrafico.Vigiar()` a cada quadro de jogo grava `[Resolucao] render interno A → B (Np) — motivo`
  e `[Resolucao] tela WxH → WxH`, venha de onde vier; no início `[Resolucao] início: ...`; a cada troca do Automático
  `[Qualidade] agora Baixa: render interno 1,00 → 1,00 (resolução mantida)`.
- Arquivos (edições pontuais): `Demo/QualidadeAuto.cs` (+20 linhas no fim), `Mundo/PerfilGrafico.cs` (NivelNitidez, Vigiar,
  EscalaAtual; `AplicarUrp` usa a nitidez), `JogoDemo.cs` (`Qualidade`: AA pela nitidez; `AjusteAutomatico`: Vigiar + `AvisarResolucao`),
  `Demo/MenuInicial.cs` (2 linhas: `MarcarAutoExplicito` e `DefinirNitidez` antes de `aoMudarQualidade`).
- Script de prova: `tools/ue/rs/t36_vigia.cs` (ARG "segundos rotulo [forcar,explicito]"): leva ao Centro (371; 371,5), anda/corre
  mudando de rumo a cada 20 s, grava a cada 1 s escala/tela/AA/nível/fps em `t36_resolucao/vigia_<rotulo>.txt`, foto a cada
  troca de escala; com `forcar` faz as mesmas chamadas do Automático (sobe aos 40 s, desce aos 70 s); com `explicito` escolhe
  "Automático" no menu aos 110 s e repete subir/descer (deve mostrar o aviso e a escala cair = o comportamento de antes).

## Para fechar (uma vez de trava, ~12–15 min com a cidade carregando)
1. Trava + `so_play.cs` play=False → `cp novo/{QualidadeAuto,MenuInicial}.cs .../Scripts/Demo/`, `cp novo/PerfilGrafico.cs .../Scripts/Mundo/`,
   `cp novo/JogoDemo.cs .../Scripts/` (RELER antes: se algum mudou no disco, aplicar o `t36.patch` em vez de copiar) → `estado.cs` até
   compilando=False → 0 `error CS` no Editor.log.
2. Save copiado → `sem_gravar` → `play_on` → `fundo_on` → `db_entrar_cidade` → `db_modo_livre` →
   `sed "s#@ARG@#200 depois forcar,explicito#" ue/rs/t36_vigia.cs > ue/rs/t36_vigia_r.cs; bash rs.sh t36_vigia_r.cs 60`; esperar 200 s;
   ler `vigia_depois.txt` (esperado: render 1,00 constante até 110 s mesmo com "Automático DESCE"; depois do explícito cai com aviso);
   fotos `tools/historia/cap2/missao/fotos/t36_depois_*.png`.
3. `parar_play` → devolver save + `cmp` → `com_gravar` → soltar a trava → `git status PipaVerse-Unity63/ProjectSettings`.

Medição ANTES/DEPOIS no Play e prints: **ainda não feitos** (bloqueado pela trava).
APLICADO 19:45 (lote do coordenador: aplicar.sh — QualidadeAuto copiado, PerfilGrafico/JogoDemo/MenuInicial por patch, 0 error CS). fase_a.sh parado. Prova (t36_prova.cs) no Play único do coordenador.

## Fase B (22:00) — veredito: PASSOU
A prova `t36_prova.cs` rodou às 22:47 (Centro 371; 371,5). Log em `vigia_depois.txt`, fotos em
`tools/historia/cap2/missao/fotos/t36_depois_*.png`.
- **Automático padrão (0–109 s): render 1,00 em todas as linhas**, mesmo com o editor a 10–15 fps.
  - Aos 46 s o Automático DESCEU de verdade (nível 1 → 0, sombra 2048/50 m → 1024/35 m) e o render ficou em 1,00.
  - Aos 41 s (SOBE simulado) e aos 69 s (DESCE simulado) o render também ficou em 1,00.
  - Só as sombras mudaram. As linhas "762p/1477x762" aos 6, 72 e 122 s são a Game view do editor mudando de tamanho, não a escala.
- **Automático explícito (de 110 s em diante):** a escala volta a acompanhar o nível:
  - 1,00 → 0,80 aos 110 s;
  - 0,80 → 1,00 aos 121 s;
  - 1,00 → 0,80 aos 126 s (descida real, a 10 fps).

  O aviso aparece na tela. Foto `t36_depois_troca3.png`: "Qualidade automática: resolução interna 100% → 80%. Para fixar, escolha a
  qualidade em Configurações." No fim a prova devolveu o Automático padrão, nível 0, render 1,00.
- Ressalva (não muda o veredito): as fotos mostram o cartão "Clique para jogar" (mouse solto do editor) no meio da tela. O render e o
  aviso continuam visíveis. Sem rodada 2.
