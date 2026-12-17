# Playtest Report — P01 pista de skate da Praça (skate e bike)

## Session Info
- **Date**: 23/11/2026
- **Build**: editor, ramo `otimizacao-cidade-leve`, sem commit. Correções P01 aplicadas em `Skate.cs`, `Pedalar.cs`, `RampaSuperficie.cs` e `Bicicleta.cs`.
- **Duration**: 5 rodadas automáticas no Play da cidade por setores, cada uma com 15–29 percursos de 15–25 s.
- **Tester**: agente P01, com teste automático em `tools/ue/rs/p01_pista_teste.cs`.
  - A entrada é W/Shift/Espaço pelos campos de teste do Skate/Pedalar (FrenteTeste/CorrerTeste/PularTeste); A/D para mirar no bowl.
  - Fotos com o enquadramento do vídeo do Eduardo: atrás e de cima.
- **Platform**: PC (Windows 11), editor Unity 6000.3.
- **Session Type**: targeted test (reprodução do vídeo "Skate não sobe na rampa.mp4" + pente fino da pista).

## Test Focus
- Subir e descer a funbox (a rampinha do vídeo) de skate e de bike: remando normal, parado no pé, embalado e sem tecla, ida e volta.
- Todos os outros obstáculos da pista: quarters leste e sul, bowl (entrar e sair), plataforma com escada, ledge e corrimão.
- LEI do CLAUDE.md:
  - juntas: tornozelo e giro do pé;
  - pé × shape ≤ 1 mm;
  - membro × corpo;
  - shape/rodas × cenário.

## First Impressions (o vídeo dele)
- **Antes:** com o piso faltando, havia um degrau de 20 cm no pé; e a gravidade do pulo (22) era usada no rolar. Resultado:
  - parado no pé, o skate não chegava ao topo e voltava;
  - remando pelo lado leste ele **caía**;
  - embalado a 10 m/s **rebatia** no topo.
- Bate com a fala dele: "não tem força", "tem que vir muito embalado", "quase não sobe".

## Gameplay Flow
### What worked well (depois)
- A funbox sobe e desce em todas as velocidades de remada, nos dois sentidos:
  - remando: chega ao pé a ~7,5 m/s, sai do outro lado a 8,4 m/s, e a velocidade mínima sobre a rampa fica em ~6,3 m/s;
  - parado no pé: cruza.
- Sem tecla a 3,7 m/s não alcança o topo e volta rolando de costas, sem cair. É o que a física pede: a 3,7 m/s não dá para subir 0,8 m.
- Quarters: o skate sobe até 1,8–2,0 m (antes 1,43). A bike chega a 1,13 m (antes 0,63).
- Bowl: entra colado na transição (drop-in), ganha velocidade no fundo (~8 m/s), sobe do outro lado e sai com o Espaço. Antes ficava preso.
- Bike: desce ganhando velocidade sem pedalar e volta de ré se parar na subida. Antes ficava parada no meio da rampa.

### Pain points (restantes)
- Escada da plataforma: subir rolando não dá (skate rebate, bike para no degrau), como no de verdade. Precisa de pulo. Severidade: Low.
- Remada do skate: em 1–2 quadros por percurso a ponta do pé que empurra encosta 6–12 mm no outro pé (MEMBRO×CORPO). É do clipe da remada (vale no chão plano também), não da rampa. Severidade: Medium (LEI) — tarefa de animação separada.

## Bugs Encountered
| # | Description | Severity | Reproducible |
|---|-------------|----------|-------------|
| BUG-0001 | Skate sem força / rebate na funbox (gravidade 22 no rolar + topo lido como degrau + piso faltando) | S2 | Sempre (antes) — corrigido |
| — | Remada: ponta do pé × outro pé 6–12 mm em 1–2 quadros | S3 | Sempre na remada |

## Quantitative Data
Tabela completa antes × depois no `production/pedidos-2026-11-23/p01_skate_rampa/RELATORIO.md`. Medidas por quadro em
`tools/pedidos_2026-11-23/p01_skate_rampa/medidas/*_quadros.csv`.

## Overall Assessment
- **Difficulty**: antes "Too Hard" (impossível sair do bowl; a funbox derrubava); depois "Just Right" — o embalo se mantém e a gravidade age ao longo da rampa.

## Action Routing
- **Bug:** BUG-0001 corrigido no P01.
- **Polish/animação:** o pé da remada vai para o Blender primeiro (LEI), como tarefa à parte.
- **Design:** sair do bowl e ir ao deck do quarter com o Espaço no lábio. Sem Espaço volta pela mesma rampa, como o T32 pediu.
- CD-PLAYTEST: não chamado — modo solo.
