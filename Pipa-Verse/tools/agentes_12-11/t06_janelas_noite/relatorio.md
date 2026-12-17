# t06 — Janelas acesas à noite (12/11/2026)

## Pedido
Eduardo: "A noite coloca algumas janelas em algumas casas iluminadas para simular como se tivessem pessoas acordadas nas casas."
Imagem `tools/agentes_12-11/imagens/t06_janelas_noite.png`: rua da Vila à noite, sobrados coloridos, TODAS as janelas escuras.

## Causa
Não existia nada que acendesse janela. Procurei em: `Scripts/Mundo/CicloDiaNoite.cs` (só sol/lua, céu, ambiente, postes, `_PV_Noite`),
`Scripts/Mundo/NoiteCidade.cs` (carros/bichos), `GTA4/Transito/LuzesDistantes.cs` (faróis), shaders com `_PV_Noite` (só `CeuNublado.shader`),
`AberturasInstanciadas.cs` (desenha as janelas da Vila, sem emissão). Nenhum material de vidro com emissão.

## O que fiz (sem mexer no CicloDiaNoite — só LÊ `CicloDiaNoite.Hora` e `CicloDiaNoite.Noite`)
1. `tools/ue/rs/t06_janelas_bake.cs` (editor, não muda a cena): mede os VIDROS da ReeloCity
   - renderers com material de vidro (vidro/glass/vidrio/window/janela; fora guarda-corpo, caixilho, isolador de poste, vitrine/loja, carro),
     LOD0 apenas, fora de interiores; cada placa de vidro vira um retângulo (centro, normal para fora, largura, altura); fachada de vidro
     grande é dividida em "cômodos" de ~3 × 3,4 m; vidro duplo/folha de correr sobreposta é contada uma vez;
   - janelas da Vila desenhadas por instância (`AberturasInstanciadas`, peça `AbGLB_janela_casa` ×4307, sem placa de vidro): a luz vai no
     FUNDO da peça (1,2 cm à frente da face de dentro), então folhas, caixilho e grade ficam na frente da luz. Lado de fora pelo raio
     horizontal (o lado de dentro bate na parede do fundo); sem raio decisivo, vale o lado da maioria da mesma peça;
   - grava `Assets/PipaVerse/Resources/Noite/janelas_noite.bytes` (≈1,3 MB).
2. `Assets/PipaVerse/Scripts/Mundo/JanelasNoite.cs` (arquivo NOVO, 1 MonoBehaviour, criado por `CargaCidade.Sempre` só na ReeloCity):
   - sorteio fixo (hash, igual em todo Play): casa (≤10 janelas) — 26 % das casas com gente acordada, 1 ou 2 janelas; prédio — 17 % das janelas;
   - horário por janela: acende 17h48–20h; apaga 21h30–1h30 (18 % ficam a noite toda até ~6h); 8 % madrugadores 4h18–5h30 → 6h12–6h36;
   - cores: 58 % lâmpada quente amarelada, 30 % LED branco morno, 12 % TV (azulada, piscando); textura feita no código (claridade de teto,
     45 % com cortina nas laterais);
   - de dia (`Noite` < 0,15) nada é desenhado; o brilho sobe com o anoitecer;
   - SEM Light: um quad por janela, `Graphics.RenderMeshInstanced` com 6 materiais URP Unlit (≈6 desenhos), só células de 64 m no campo de
     visão e até o fim da névoa (no perfil sem anel LONGE, até o anel médio + 20 m, para não acender janela de casa não carregada).
3. Prova: `tools/ue/rs/t06_prova.cs` (dentro de um Play já aberto com a cidade: Vila e Centro às 21h com/sem, 23h, 0h30, 3h, 12h;
   fotos e medidas em `tools/agentes_12-11/t06_janelas_noite/prova.txt` e `fotos/`).

## Status
**BLOQUEADO na FASE A (aplicar)** — 17:25. Tudo pronto, falta só a minha vez no Unity:
- Peguei a trava às 14:29 (antes da fila justa) e rodei o bake: `Assets/PipaVerse/Resources/Noite/janelas_noite.bytes` JÁ ESTÁ GRAVADO
  (14:34: 26.253 vidros em 17.497 janelas, 819 casas/prédios; Centro 23.276, CasasNovas 2.566, Vila 1.009 + 4.173 das aberturas).
  Soltei a trava e entrei na fila (8º). Sem o JanelasNoite.cs esse .bytes não faz nada (1,3 MB em Resources).
- Desde 15:48 a trava está com o `o12c carros` (outra sessão), editor sem responder desde ~15:56. Esperei até 17:25 e tirei o t06
  da fila para não travar quem vem atrás.
- JanelasNoite.cs ainda NÃO está em Assets (pronto em `tools/agentes_12-11/t06_janelas_noite/JanelasNoite.cs`).

Para aplicar (≤ 3 min, sem Play, com a trava): `bash tools/agentes_12-11/t06_janelas_noite/aplicar.sh`
(refaz o bake com o lado de fora das janelas da Vila pela maioria — antes 2.686 das 4.307 ficavam sem lado —, gera spots.txt, copia o .cs,
espera compilar, desfaz sozinho se der `error CS`, escreve "APLICADO <hora>" aqui e solta a trava).
Prova (Play já aberto com a cidade, cidade carregada DEPOIS do APLICADO): `bash tools/rs.sh t06_prova.cs 60` → ~2 min →
`tools/agentes_12-11/t06_janelas_noite/prova.txt` + `fotos/t06_{vila,centro}_{21h_antes,21h_depois,23.0h,00.5h,03.0h,12h_dia}.png`.
Medidas ANTES/DEPOIS (desenhos, batches, main/render/GPU ms, marcador PV.JanelasNoite) saem no prova.txt.
Ainda não foi visto no Play: sem prints nem medidas até agora.
APLICADO 21:08 — JanelasNoite.cs em Assets/PipaVerse/Scripts/Mundo, Resources/Noite/janelas_noite.bytes gravado, 0 error CS

## Fase B (22:00) — veredito: PROVA INVÁLIDA
- `prova.txt` (22:17): o componente carregou (`JanelasNoite existe=True ligado=True vidros medidos 26253, sorteados 4064`), mas era 11h36
  (`acesos agora 0`, o certo de dia) e a prova parou em `sem ponto vila` / `sem ponto outros`. Não saiu NENHUMA foto, e nenhuma é de noite.
  Não dá para dizer que as janelas acendem à noite.
- Causa: `spots.txt` vazio. O `aplicar.sh` roda `python "$P/spots.py"` com a pasta atual em `tools/`, e o `spots.py` abre o
  `bake_vidros.csv` pelo caminho relativo, então o arquivo não é achado. O rebake das 21:07 também não refez o CSV; vale o .bytes das 14:34
  (26.253 vidros), que é o mesmo que o componente carregou.
- Além disso, a Fase B ficou com o diálogo do Digo aberto (câmera presa). Às 22:17 ele ainda estava aberto: o t10, às 22:21, foi quem o fechou.
- Rodada 2 (sem Unity): `spots.py` agora entra na própria pasta, e o `spots.txt` foi refeito (vila −28,9; 9,8; −8,2 e centro 268,6; 16,5; 278,7).
  `tools/ue/rs/t06_prova2.cs` (compila: 0 erros no Roslyn contra o Assembly-CSharp): tem pontos de reserva, fecha o diálogo a cada quadro
  e aborta se ele não fechar, e termina com o jogador em chão seco (372; 300). Comandos em `rodada2/ORDEM.txt` e `rodada2/prova.sh`.

## Fase C (00:00) — veredito: PASSOU no Centro; PROVA INVÁLIDA nas casas (rodada3 pronta)
- `prova2.txt`, mesmo Play e mesma vista: às 21h, 3.787 janelas acesas. Depois caem para 2.421 às 23h, 1.218 às 0h30 e 480 às 3h; às 12h, 0.
  Custo: marcador `PV.JanelasNoite` 0,10–0,22 ms; +7 desenhos no Centro e +70 na Vila.
- Centro: `fotos/t06p2_centro_21h_depois.png` mostra janelas amarelas e brancas acesas (algumas com cortina) no prédio e na torre.
  `t06p2_centro_21h_antes.png` é a mesma vista toda escura. PASSOU.
- Vila: `fotos/t06p2_vila_21h_depois.png` caiu num beco entre muros. Não aparece nenhuma janela, embora a contagem diga "desenhados na tela 64".
  O pedido do Eduardo é justamente sobre CASAS, então a prova da Vila é INVÁLIDA.
- Rodada 3:
  - `spots3.py` gera 20 candidatos de rua em frente a janelas de casa, fora do Centro (`spots3.txt`).
  - `tools/ue/rs/t06_prova3.cs` (0 erros) testa no jogo, para cada candidato: chão no nível da janela, cápsula livre e linha de visão. Usa os 2 primeiros que passam.
  - Comandos em `rodada3/ORDEM.txt` e `rodada3/prova.sh`.

## Fase D (01:45) — veredito: PASSOU (Centro e casas)
- `prova3.txt`: 21h com 3.787 acesas, 23h com 2.421, 0h30 com 1.218, 3h com 480, 12h com 0. Custo: marcador 0,16–0,38 ms; +32 desenhos (casa1) e +120 (casa2).
- Casas: `fotos/t06p3_casa2_21h_depois.png` × `t06p3_casa2_21h_antes.png`, uma rua da Vila de sobrados coloridos (Reelo Auto Mecânica), o mesmo tipo
  de rua do print do Eduardo. Com o componente ligado, umas 6–7 janelas de casas diferentes acendem (amarelas), e o resto continua escuro.
  É exatamente "algumas janelas em algumas casas". Diferença marcada em verde em `rodada3/dif_casa2_21h.png`.
- Centro/prédios: `rodada3/dif_casa1_21h.png` mostra ~25 janelas a mais acesas num prédio. O laranja que já aparece no antes é a textura de
  sala do próprio vidro (fica igual às 3h).
