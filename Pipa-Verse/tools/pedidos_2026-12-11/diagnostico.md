# Diagnóstico — por que as correções "feitas" não aparecem na 1.1.25 (11/12/2026, CORRETOR)

## O que foi lido
- `git log` desde 08/12, `production/session-state/active.md`, `.claude/handoff/HANDOFF-CURRENT-solo.json`,
  `tools/pedidos_2026-12-10/npc_duelos/build_rapido.sh` (o script que gerou a 1.1.25), `tools/pedidos_2026-12-11/sem_digo/build_rapido.sh` (1.1.26),
  datas dos arquivos nas duas pastas (`PipaVerse-Unity63` e `PipaVerse-Web`), `cmp` de todos os `.cs` das duas pastas.

## Achados (medidos)
1. **A 1.1.25 foi compilada com `WebOtimizar.WindowsSoBuild` ("setores da 1.1.19 reaproveitados")**, na cópia `D:\Pipa Verse\PipaVerse-Web`.
   Isso viola a LEI `feedback-build-cidade-atual` (26/11): "nunca reaproveitar setores; sempre `WebOtimizar.Windows` com a cidade do editor".
   A 1.1.26 (`sem_digo/build_rapido.sh`, iniciada 16:38 de 11/12) usa o mesmo `WindowsSoBuild`.
2. Datas:
   | Arquivo | Data |
   |---|---|
   | `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (fonte da cidade) | 09/12 08:55 |
   | `PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity` (derivada, o12f) | 09/12 12:57 |
   | `PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity` (cópia) | 09/12 15:40 |
   | `PipaVerse-Web/Assets/WebGerado/Setores/Cenas/*` (setores da build) | 09/12 15:39 |
3. **Código:** todos os `.cs` de `Assets/PipaVerse/Scripts` são iguais nas duas pastas (só `JogoRodaVila.cs` difere, de propósito: versão web).
4. **A cidade fonte não muda desde 09/12 08:55.** Nenhum commit de 09/12 a 11/12 tocou em calçada, rua, placa, árvore, lago, vitrine, escada,
   porta da casa, pedrinha, loja de rabiola/linha, mapa da pipa presa ou rabiola fina. Os commits do período são do Otávio (Blender), missões,
   NPCs empinadores, planador e puxada do Espaço.
5. Correções anteriores com o mesmo assunto que existem no repositório:
   - vidros: `3374c87ec` (02/12) cortou só a parede atrás do vidro das **12 torres** (`Torre_Tn_Corpo_elev.001`). A vitrine da img08 precisa ser
     identificada na cena; se não for torre, nunca foi corrigida.
   - calçadas: `pedidos_2026-12-06/correcoes_2005/d_calcada` tratou a calçada da **Arena** (espinhos). Os lugares das img10/img11/img14 não
     estão nessa lista.
   - rabiola: `5786c35ef` (04/12) tirou os laços; a rabiola de fitas continua desenhada grossa/preta no céu (img16).

## Conclusão
- **Para estes 19 itens, a 1.1.25 mostra exatamente o estado atual do projeto.** Não há correção perdida no caminho para a build:
  as correções ditas "feitas" não estão na fonte (`Cenas/ReeloCity.unity`) nem no código — ou não foram feitas, ou foram feitas em outro lugar
  (vidro das torres, calçada da Arena) que não é o lugar das fotos.
- Risco que continua aberto para as próximas builds: `WindowsSoBuild` reaproveita setores velhos. Qualquer correção de cidade feita agora
  só chega ao .exe com `WebOtimizar.Windows` (setores refeitos) — build não foi pedida nesta tarefa, então não compilei.
- Regra seguida nesta correção: mudança de cidade vai na fonte `Cenas/ReeloCity.unity` (ou no gerador/código de runtime) e as derivadas
  são regeradas por `tools/ue/rs/o12f_gerar_cidade.cs`; o Play/foto é tirado da cena derivada (a que o jogo carrega).
