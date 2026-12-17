# Estado da sessão — 30/09/2026 (Claude, PC do Eduardo)

Contexto: a sessão da nuvem (23–28/09) parou no limite semanal ao importar os clipes de travessia do Blender. Depois disso Codex e Grok
editaram o projeto (29–30/09) e estragaram coisas; backup dos scripts que eles alteraram em `../Backups/antes-claude-2026-09-30/`.

## Feito hoje (validado por medição, cena salva)
- **Travessia calculada** (muro, laje, carro, degrau alto): `ImportarClipesGenies` rodado (9 clipes Humanoid no Genies). `Jogador.MetaTravessia`
  lê `Resources/Travessia/*_meta.json`, escolhe o clipe da faixa (0,45 até 0,57 m; 0,85 até 0,97; 1,35 até 1,47; 2,0 acima — regra:
  clipe de altura ≥ muro − 12 cm, porque baixar a raiz é sempre possível), motion warping da raiz (horizontal até o 1º apoio; vertical
  segue o apoio que sustenta: 0 com pé no chão, 1 só com apoios no topo, rampa ≥ 8 quadros). `ContatosJogadorGenies`: IK absoluta de
  mãos (palma no topo, dedos não entram, pendurado não entra na face) e pés (chão/topo), regra "sola nunca abaixo da superfície"
  (tornozelo + ponta do pé). Medido em 10 alturas de 0,35 a 2,35 m: distorção de osso 0,05 mm, pé no chão 0 penetração, muro ≤ 1,4 cm,
  mãos 1–3 cm do topo. Evidência: `production/qa/evidence/travessia/` (relatorio.txt, fotos laterais).
- **Grok desligado**: `RevisaoVisual.Aplicar()` não é mais chamado em `Jogo.Start` (repintava escadas/campo chapado, achatava grama,
  pintava olho). `ChaoIrregular.Regerar()` refez a grama do mundo a partir dos `.bytes` originais e o campinho entre 3,008 e 3,012 m
  (pedra do terraço a 3,00, plano das linhas a 3,03): campo sem faixa de pedra e sem manchas (fotos `cena-2026-09-30/campo2_*`).
- **Vasos**: 664 ativos, 0 com folha atravessando geometria visual (critério: segmento caule→vértice contra colisores de câmera).
  158 girados, 5 afastados, 3 podados, 8 trocados pela variante "lado plano" feita no Blender (`tools/plantas_lado_plano.py` →
  `Resources/Visuals/foliage_*_plano.fbx`, prefabs `Cenario/vasos/vaso_*_plano.prefab`).
- **Escadas de laje** (13, Blender): vão sob a base 0 cm, nenhuma tapa porta/janela, 5 cm de alvenaria colada na parede.
- **Referências** (`referencia/`): 5 relatórios consolidados em `production/referencias-2026-09-30.md` com plano de aproveitamento.

## Em andamento
- **Capa da barbearia** virou tecido simulado: `Demo/CapaTecido.cs` (Cloth, gola presa no pescoço, cápsulas do corpo pelos ossos e
  da cadeira por raios), malha `Resources/Visuals/capa_tecido.fbx` (Blender `tools/capa_tecido_blender.py`). Teste de sentar em curso
  (`tools/ue/c/sentar_*.cs`, fotos `cena-2026-09-30/sentado_*.png`).

## Pendente (pedidos do Eduardo)
- Pegar do chão; Digo "correndo parado" na 1ª cena; seleção de avatar na tela inicial não muda; mochila (desligada), boné; linha da pipa
  com corte real (plano: Verlet); escadas de rua com animação calculada — validar visualmente; build Windows nova e abrir o exe.
- Aproveitamento das referências conforme `referencias-2026-09-30.md` (decisão do Eduardo sobre motion matching e ragdoll ativo).

## Como operar
- Unity 6000.3.25f1 aberto; controle por `tools/ue.sh <arquivo.cs>` (eval, 5 s) e `tools/rs.sh <arquivo.cs>` (run_script, Script.Run()).
  `tools/ciclo.sh` = sair do Play, recompilar, entrar no Play, exploração livre, esperar avatar Genies. Editor.log em
  `%LOCALAPPDATA%\Unity\Editor\Editor.log`. Blender 5.2 headless em `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`.
- Git: índice do repositório está com ~17 mil arquivos marcados como apagados (não commitar antes de `git reset`; Eduardo ainda não autorizou).

## 30/09 tarde — correções do Eduardo (lista de 9 itens), em andamento
- Regra nova: **Mixamo proibido**; animação feita à mão no Blender por lugar/objeto do cenário. Blender visível recebe comandos por
  `tools/bl.sh <arquivo.py>` (fila `tools/blender_fila.py`; abrir: blender.exe <blend> --python tools/blender_fila.py).
- **Item 4 (gari/vassoura) — feito no Blender, aprovado pelo Eduardo; falta ver no jogo.** `Animacoes/Blender/varredor_genies.blend`:
  ações `varrer_ida` (72 q: 2 varridas pancada+arremate+volta no ar, passo de 30 cm; mureta à direita), `varrer_volta` (espelho, não
  exportado), `andar_vassoura` (cmu_andar + braço direito segurando a vassoura). FBX em `Animacoes/Genies/genies_varrer_ida.fbx`,
  `genies_andar_vassoura.fbx`; importados (menu Importar clipes Genies) para `Resources/Varrer/*.anim`; vassoura por quadro no
  referencial da mão em `Resources/Varrer/*.json`.
- `Scripts/VarredorPraca.cs`: rota das muretas da praça (leste x=−46 → canto → norte até x=−30 → anda até x=−22 → varre até x=−6 →
  volta andando), toca os clipes direto no Genies visível (desliga EspelhoHumanoide). `Morador.rotaPropria`; `Objetos` escolhe
  VarredorPraca para "Gari varrendo". Compila sem erro; **não verificado em Play** (editor ficou preto após a tela ir para 1024×768).
- Observado: `cmu_andar` abre o braço esquerdo com a palma para cima (item 7 do Eduardo).
- **Item 7 (braços abertos)**: ação `andar_natural` no varredor_genies.blend (pernas CMU; braços por IK junto ao corpo, palma para a
  coxa, balanço oposto às pernas +20°/−14°, atraso 3 q). `genies_andar_natural.fbx` → `AnimacoesJogadorGenies/andar` (jogador).
  NPCs: `Avatar/AndarGenies.cs` (ordem 10001) mistura no espaço de músculos a caminhada nova sobre a pose copiada do motor enquanto
  o motor toca "andar*"; fase pela distância andada. `andar_vassoura` refeito sobre andar_natural. Compila; importado; **não visto em Play**.
- **Item 3 (vasos)**: as FBX de folhagem estavam deitadas (altura no eixo Z). Refeitas em pé no Blender
  (`Cenario/blender_revisao/plantas_vaso_em_pe.blend`, exportadas com bake_space_transform). Menu `Pipa Verse/Vasos/Plantas em pé`
  (`Editor/VasosEmPe.cs`): 795 vasos → 456 inteira, 88 lado plano, 221 menor, 21 trocadas por planta mais estreita, 9 só com terra.
  Menu `Vasos/Texturas realistas`: terracota (queima/grão/salitre), terra foto CC0, folhas com nervura (UV por folha), copa do arbusto
  com folhas fotografadas LeafSet010 (CC0). Texturas em `Cenario/vasos/tex/`. Prova: `production/qa/evidence/cena-2026-09-30/vasos_em_pe_texturas.png`.
- **Item 5a (blocos na frente das fachadas)**: `Editor/FachadasBlocos.cs`. Achados por colisão + raio das aberturas; conferidos nas fotos
  3 blocos cegos: Cuboid_585 (laranja da foto do Eduardo), Cuboid_774, Cuboid_651. Menu `Fachadas/Tirar blocos` recorta as peças
  (ilhas de faces) do bloco e do que está no telhado dele, protege fachada/sacadas do prédio de trás; malhas recortadas em
  `Cenario/FachadasSemBlocos/`. Fotos antes/depois `production/qa/evidence/fachadas/`. Chão por baixo conferido.
  CUIDADO: `Fachadas/Consertar malhas da cidade` religa malhas ao glTF (usado após um erro meu que apagou 37 malhas; consertado, nulos=0).
- **Item 5b (escadas de ferro estilo da foto)**: `Editor/EscadasFerro.cs` (menu Escadas/Planejar escadas de ferro → tools/escadas_ferro_plano.json;
  duas faixas, 8 degraus por lance, patamar a cada meio andar, pé com chão nivelado, colunas onde o chão desce) →
  `tools/escadas_ferro_blender.py` (Blender visível; `Cenario/blender_revisao/escadas_ferro.blend`, .bytes em `Cenario/EscadasFerro/`)
  → menu Escadas/Colocar escadas de ferro (`EscadasFerroImportar.cs`: colisão por degrau, guarda-corpo, registro em escadas_novas.json
  gerada_por=EscadasFerro). 6 escadas (Cuboid_286, 384, 549, 680, 705, 786); 2 delas (680, 705) começam na laje de um vizinho mais baixo.
  Fotos `production/qa/evidence/escadas_ferro/`. A cidade é densa: 116 prédios altos sem lugar livre (vizinho colado, viela estreita).
  Não testado em Play (subir com o avatar).

## 01/10 — rodada de correções com o Eduardo acompanhando (uma por vez, validar em Play)
- Item 1 (varredor) ADIADO: Eduardo está refazendo os avatares dos NPCs (Meshy ficou ruim). Feito até aqui: rig do Meshy noiado com
  polegar + dedos (32 ossos) e ação `varrer_mureta` no `varredor_genies.blend` (cópia `_antes_rig2`). VarredorPraca.cs ainda toca o clipe
  Genies por retarget humanoide no Meshy (ruim) — refazer quando os novos avatares chegarem. NPCs = por último.
- Item 2 (escadaria: textura + subir degrau a degrau) em andamento.

## 02/10 — checklist da lista de 10 correções do Eduardo (mensagem de 01/10 12:33), conferido no projeto
1. NPC da vassoura (rig/animação no Meshy) — NÃO FEITO, fica para o final com os NPCs novos (piloto modular não deu certo para ele).
2. Subir escada travado + textura da escadaria — FEITO (padrão 1461 em todas, textura nova, 24 ações aprovadas, testado).
3. Escadas de ferro nas laterais — FEITO (concreto + ferro + 89 escadas de agarrar, 110/133 telhados; testado por ele).
4. Lajes pequenas não sobem pulando — PARCIAL (≥ 2,4 m tem escada de agarrar; < 2,4 m é escalada; não validado por ele).
5. Soco, chute, rolar, pulo correndo — NÃO FEITO.
6. Grama entrando nos estabelecimentos da rua — NÃO FEITO (tentativa de 02/10 cancelada e apagada; chão igual ao de 01/10).
7. Roupa visível antes de comprar + mochila — NÃO FEITO (mochila segue desligada).
8. Loja de pipa: pipa em tamanho real na mão — NÃO FEITO.
9. Barbearia: mãos nas coxas + pés balançando + capa de tecido com colisão — 06/10 APROVADA e INTEGRADA (CapaBarbeiroGravada.cs, pose_cadeira_sentado.json, capa_barbearia.bytes); testada em Play.
10. Avatar flutuando no carro (colisor caixa) — NÃO FEITO.
Fora da lista, feito em 01/10: voz do Digo. Em 02/10: escada de agarrar 4089 (aprovada). Trabalho de favela/morro/terreno/organização de 02/10: CANCELADO por ele, apagado (scripts em Backups/reprovado_bairro_favela_2026-10-02).
