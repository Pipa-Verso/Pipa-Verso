# Pedido 12/12 (noite) — checklist (atualizado 20:25)

| # | Tarefa | Fazedor | Corretor | Estado |
|---|---|---|---|---|
| 1+4 | Linha grudando/travando/recolher + Sistema de Fatear (6 etapas) | Parte A + Rival.cs ok (10/10 cortes); regressão da rodada 3 revertida (b930e5a51, 0 error CS); rodada 4: 6/6 cortes, taxa de cruzamento normal, linha da mão com comprimento certo, mas salto de 0,59–1,28 m em 2 cortes no recolher — Assets voltou à versão provada; correção (linha da mão parte da linha desenhada) na fila; etapas 2, 3 e 5 prontas fora do Unity | confere A + B1 após a correção | ⏳ executando |
| 2 | Teto de casa bugado (triângulo laranja) | Blender: 33 lajes corrigidas (vãos fechados na cota de cima; topo em Shade Flat em 13 casas) — c1ff3f487 | APROVADO pelo corretor no Blender (3ª conferência ee241d02e): 31 casas de uma cor só | ⏳ aguarda o "aprovado" do Eduardo no APROVAR_teto_2026-12-12.blend; depois Unity (setores Perto/Medio) + Play |
| 3 | Lobby online V4 | Etapa 5 FEITA no Play (2438f8973): lobby com avatar, saldo 2.000, amigos, convite/grupo 2/4 e as telas do protótipo; 5 defeitos achados e corrigidos; servidor de PRODUÇÃO publicado 13/12 00:46 (8f495ae19): saudável, 0 erro, testes 583/583 + 52/52, sem Digo/capítulos; o jogo com o lobby chega na próxima build | REPROVADO (0e5d9eca5): conta nova herdava o avatar e peças pagas do save deste PC e pulava a criação; Esc não fecha O espelho; "Convite enviado" fica parado. Entrar no mundo → Quarto → cidade passou | ❌ corrigindo (+ bilhete do launcher) |
| 5 | Espelho: boneco vibrando ao arrastar (27 controles) + Ombros invertido | vibração CORRIGIDA (e141cfb00); Ombros: medido (39e86e589) — o traço está certo; quem abre as mãos ao contrário é o SemPenetracao com o perfil do corpo antigo; correção (remedir ao mudar o corpo, sem braço entrar no tronco) na fila | 2ª conferência APROVADA (d9a17a0ac): 0 saltos em 7 arrastes gravados (antes 95), quadros ≤24 ms, câmera ≤0,6 mm; giro da prévia por arraste real ainda sem prova (código não mexido) | ✅ vibração aprovada; ⏳ Ombros |
| 6 | Pipas novas — TODAS as 40 (Eduardo 12/12: inclusive personagens) | vez 1/3 FEITA: 40 no Unity (catálogo 321), loja (41 fotos, 25 compradas pelo botão com preço certo), bag e ícones sem compressão; cor igual às antigas do lote 2; faltam voo das 40 e salvar/voltar (vezes 2 e 3, na fila) | ACEITE para as 40 | ⏳ executando |
| 7 | APAGAR todos os capítulos/Modo História e toda missão/tutorial com o Digo (Digo só NPC na Praça do Vento; diárias ficam) | FEITO (6bdec3bea): 26 .cs apagados, cenas limpas, 0 error CS, 0 script faltando; Play: jogo novo direto à cidade, 5 saves antigos carregam sem missão, Digo só cumprimenta na praça, log sem [Historia]; cópia web igualada (F2/F3 na build) | REPROVADO: no jogo real (lobby → online) o Digo some da praça; provas feitas só no modo de teste | ❌ refazendo |

## Antes da PRÓXIMA BUILD (obrigatório — T7 F2/F3)
- F2: antes do `WebOtimizar.Windows`, apagar na cópia PipaVerse-Web `Historia/FolhasNoVento.cs` (+.meta) e levar o `JogoQuarto.cs` da fonte (senão error CS). Detalhe: t7_sem_digo/PLANO.md §9g.
- F3: depois da build, 0 `Cap1_`/`Cap2_` e 0 GUID `e7d4caf798984494b7918341f478eebd` na ReeloCity e em WebGerado/Setores/Cenas; buscar no jogo compilado "Entre no Hall", "Fale com o Digo", MotorHistoria, TirarMissoesDoDigo = 0; rodar o .exe com jogo novo e com save no Hall.

- (resolvido 23:52) CombateLinha.cs voltou à versão provada da rodada 2 (b930e5a51).

## Conferência ao vivo 12/12 23:40
- Rodando (ListAgents 23:40): T1 fazedor (etapas 2/3/6 fora do Assets) e T2 fazedor (Blender: G4, G7, G10 após o reinício da memória).
- T7 FINALIZADO 13/12 00:30: aplicado na fonte e na cópia web (só .cs/Resources), provas no Play (jogo novo, s1, Digo na praça com saudação + fala solta), saves s1–s5, save devolvido (cmp); relatório t7_sem_digo/relatorio.md; F2/F3 acima continuam para a próxima build.
- T7 fazedor estava ENCERRADO segurando a trava → retomado 23:40 para corrigir o error CS.
- T3 fazedor: confirmou vigia bstgnr49x (dispara quando t3 é 1º da fila e trava livre; só entra com 0 error CS).
- T5 corretor: vigia br0ius6ht. T6 fazedor: vigia bmb7ovgh3 (espera 1º da fila + trava livre + 0 error CS). T5 fazedor (Ombros): retomado 23:45, entra na fila.
- Vigia do coordenador bt2e0f8l5: avisa quando a trava do t7 mudar; se o t7 travar de novo, eu assumo.
- Trava Unity: t7 desde 23:09:49. Fila: t1, t3, t5, t6, t1.
- PROBLEMA achado: Unity parado desde 23:16 com error CS (CidadeSetoresCenas.cs:643 usa AlinharAoVento, apagado pela T7). T7 acordado para corrigir.
- .PARAR_MEMORIA de 23:12 removido às 23:30 (17 GB livres); T2 retomou.
- Ombros invertido no espelho: entra na T5 (corrigir, não perguntar).

- Eduardo 12/12: toda build é publicada no launcher (canal estavel) na hora.
