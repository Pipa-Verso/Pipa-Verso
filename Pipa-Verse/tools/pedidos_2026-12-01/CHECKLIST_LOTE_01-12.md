# Checklist do lote 01/12/2026 (11 itens + item 14) — 02/12/2026, fim da tarde

Estado geral: tudo aplicado no projeto `PipaVerse-Unity63`; compilação de hoje 14:45 = **0 `error CS`**; Unity e Blender fechados;
sem push; nada testado em Play (o teste é do Eduardo); build só com a ordem dele. A cópia de build `PipaVerse-Web` recebe o lote
inteiro na sincronização da build (o item 05 já foi levado a ela hoje).

| # | Pedido | O que foi feito | Arquivos principais | Commit | Status |
|---|---|---|---|---|---|
| 01 | Braços na 1ª pessoa ao correr | Braços do clipe `correr` aparecem na tela com IK limitado pela lei (cotovelo 5–140°, punho ±70/±25, torção ≤36°); corpo vira com a câmera a pé; balanço fraco (rolagem ≤2°, FOV +5° correndo, afunda 3 cm no pouso) com chave no inspector; empinar idêntico | MaosPipaPrimeiraPessoa.cs, CarretelNaMao.cs, JogoPipaJogabilidade.cs, Jogo.cs, CameraRig.cs, AjustesPipaJogador.cs | e678f1463 | APLICADO, compilado |
| 02 | Postes duplicados / circuito LN | 165 objetos apagados (rede LN antiga, 5 RE colados, 16 postes de luz colados, 55 desligados); 5 becos ligados à RE por fio aéreo; 2 postes e 8 vãos novos; ornamentais recortados; obstáculos da pipa refeitos | ReeloCity.unity, correcao/item02_aplicar.cs | 1ecca72c8, e2bc8fb35 | APLICADO |
| 03 | Buracos no chão | Colisões de chão voltaram à malha exata do desenho; riacho sul conferido na tela (leito contínuo, colisor = malha); NavMesh Vila (13.663 fontes) e Laje Nova (3.449) refeitos; colisão dos .glb conferida na tela bairro por bairro (nenhum modelo sem colisão) | ReeloCity.unity, NavMeshBairros/Vila.asset, LajeNova.asset | 97d006153, c0fd9f994, ec948d959 | APLICADO, conferido na tela |
| 04 | Save no quarto + baú + marcador | Continuar abre sempre o quarto; porta leva à calçada da G131 (missão, pergunta do Digo ou mundo livre seguem iguais); online também; baú aprovado no quarto, sem limite; bag como estava; marcador "Meu quarto"; quarto antigo da Interior_casa apagado | TelaAbertura.cs, JogoDemo.cs, JogoQuartoDoJogador.cs, InventarioBau.cs, Equipamento.cs, cenas | 9343f8319 | APLICADO, compilado |
| 05 | Quarto único desde a 1ª cena | Cena 1 passa no quarto do "Quarto depois" (caixa, fotos, pipinha, carretel com as mesmas posições); sala do adulto apagada (230 objetos, glb e materiais); conferência de regressão; hoje levado também à cópia de build | Quarto.unity, JogoPrologo.cs, JogoPrologoCarretel.cs, TesteQuarto.cs, TesteGuardaRoupa.cs, Caixa_Prologo/ | f5cb842be, 039dd4e74 | APLICADO, `QUARTO ÚNICO: OK` no projeto e na cópia |
| 06 | NPC flutuando sem animação + celular | Animação pela velocidade real em todos os ramos (histerese 0,15/0,25 m/s); parar zera o agente; acompanhante não "chega" com o líder andando; celular fora do corte de malha pequena (não sumia mais) | NavegacaoNpc.cs, GrupoNpc.cs, GestosNpc.cs | 2eb8a247b, 1ecca72c8 | APLICADO, compilado hoje |
| 07 | Pernas tortas no pouso planando | IK esquece o chão da laje ao desligar; chão do pé preso numa faixa; joelho nunca passa de 140° (conta: 179,7° → 37,6°) | PesNoChao.cs | 4ba02dba0 | APLICADO, compilado |
| 08 | Fiação bugada | 871 postes RE com o fuste em todo LOD; 116 ramais que chegavam no nada apagados; fio nunca vive mais que o poste; obstáculos da pipa regerados | ReeloCity.unity, FiosLod.cs, obstaculos_pipa.bytes | c781fd492, 1ecca72c8 | APLICADO |
| 09 | Faixa de pedestre torta | Gerador põe a faixa na tangente da rua, de guia a guia, com auditor que barra (0 faixas fora); malhas do jogo trocadas só onde mudou; setores regerados; 448 cópias velhas apagadas | cidade_viaria.py, R1_MalhaViaria_Sinalizacao_*.asset | 639cb26d6, 1ecca72c8, 348277a6c | APLICADO |
| 10 | Colisão fantasma | Gerador da build pula colisor desligado (igual ao do projeto); calçada externa do Parque e 9 saídas com 0 triângulo + colisão órfã apagadas | WebSetoresCenas.cs, ReeloCity.unity | 6f74f9aa8 | APLICADO, compilado |
| 11 | Vidros tremendo | Parede atrás do vidro cortada nas 12 torres (23.389 m² → 0); aparência e colisão iguais; conferências que impedem o velho de voltar na build | MalhasCortadas/*.asset, ReeloCity.unity | 3374c87ec | APLICADO, compilado |
| 14 | Mãos na pipa | 8 poses i14 no Unity, FBX das mãos, carretel corrigido na malha; 2 quedas do carretel abaixo do chão tiradas no Graph Editor | Animações i14, i14_carretel.json | 9a4d64a3a, 2fce8639b, 1ecca72c8 | APLICADO |

## Limpeza feita hoje
- Malhas órfãs `Rampa_LN_Sul_CalcadaL/O` (sobra do T03 de 21/10, 0 vértices, nenhuma cena/prefab usa) apagadas: 38b28d519.

## O que falta (só com o Eduardo)
- Teste em Play de cada item.
- Build (sincroniza o resto do lote na cópia PipaVerse-Web) — só com a ordem dele.
