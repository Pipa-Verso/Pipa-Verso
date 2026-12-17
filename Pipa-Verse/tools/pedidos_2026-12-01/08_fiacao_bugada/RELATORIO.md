# Item 8: fiação bugada. RELATÓRIO DA CORREÇÃO (agente L08, 02/12/2026)

**Status: APLICADO.** A cena e o `FiosLod.cs` foram aplicados com a trava entre 09:58 e 10:02, antes de chegar a regra nova
"Unity fechado". Depois dela não abri mais o editor.
- O `FiosLod.cs` não gerou nenhum erro de compilação.
- O projeto não fecha com 0 `error CS` por causa de 2 erros de outros itens (ver §6).
- Play e prints não foram feitos: a lei "só código, nunca medir" proíbe.

## 1. O que o Eduardo pediu
*"Fiação bugada ainda, já cansei de te falar como era pra ter arrumado isso..."* A imagem mostra riscos de fio no céu sem poste e um
fio curto pendurado do poste até o nada. A causa está em `ANALISE.md`, seções 3 e 4.

## 2. O que foi feito

### A. Poste RE completo em todo LOD (ANALISE 6.1)
- **Cena** `ReeloCity.unity`, em todos os `Poste_RE_*` com LODGroup (871, escolhidos por padrão de nome e não por lista): o
  renderizador do próprio poste (o fuste) entrou no LOD0 e no último LOD, seguido de `RecalculateBounds`.
- O tamanho do grupo era de **4,35 a 6,70 m** e passou a **9,32 m** em todos os 871.
- Com isso o anel MÉDIO, que copia o último LOD, passa a levar fuste + cruzeta, e não mais só a cruzeta solta no ar.
- **Origem corrigida** em `tools/ue/rs/t07q_aplicar.cs:24`: o filtro agora inclui `r.transform == p`. Um LOD de poste refeito por
  esse script já sai com o fuste.

### B. Ramais que chegam no nada: APAGADOS (ANALISE 6.3; decisão do coordenador)
- **Decisão tomada fora do Unity, pela malha lida do disco** (`correcao/ramais_malha.py`):
  - a ponta na parede vem dos vértices de cada `Ramal_RE` no `RE_Ramais.glb`;
  - as malhas de hoje são 52.581 caixas (`.asset` `m_LocalAABB`, nó do glb pelo nome, nós das instâncias de glb).
- **Regra:** a ponta tem de ficar a ≤ 0,3 m de alguma malha que não seja rede elétrica, rua, chão, vegetação ou poste.
- **Conferência da ponta:** contra o plano de 19/10, mediana de 0,14 m.
- **Resultado:** dos 523 ramais, **116 foram apagados** (lista em `correcao/l08_ramais_apagar.txt`) e 407 ficam.
  - Dos 54 "fortes" da análise, 44 saíram.
  - Os outros 10 chegam de verdade em prédios grandes do Centro, cujo pivô fica longe da fachada.
- **Nenhum poste ficou sem fio:** a conta foi feita com os vãos de hoje mais os ramais que ficam (lei dos fios aéreos).
- **Como foram apagados:** como filhos da instância do `.glb` (`m_RemovedGameObjects`), igual ao T12. A instância passou de 98 para
  **214** removidos.
- O aplicador está em `correcao/l08_aplicar.cs`, com os modos medir/aplicar. Houve cópia da cena antes.

### C. O fio nunca vive mais que o poste nem que o anel (ANALISE 6.2): `Scripts/FiosLod.cs`
- O fim do cabo era 200 m fixos e passou a ser `FimEfetivo = min(200; 0,95·D_poste; Medio − 20)`, com
  `D_poste = 9,3·lodBias/(2·0,04·tan(fov/2))`.
- Os limiares são recalculados quando o lodBias, o fov ou o anel mudam, na próxima cena carregada ou no `Ligar`.
- A edição foi feita **sobre a versão do disco das 09:49**, que já trazia o "bug 6" de outra sessão: `SemRamais`, `aposentados` e
  `Cortados`. Essa parte foi preservada.
  - O ramo "cortados" (malha sem Read/Write) também passou a cortar no fim efetivo, pela função `Curto`.
- O `SemRamais` existe: conferido em `Scripts/Mundo/SemRamais.cs`, usado em `FiosLod.cs:133`.

### D. `Resources/obstaculos_pipa.bytes` regerado (`p05_obstaculos_gerar.cs`, trava `travas/obstaculos_pipa`)
| | Postes | Fios | Pontas na parede de um ramal apagado |
|---|---|---|---|
| Antes | 1.337 | 4.365 | 115 |
| Depois | 1.282 | 4.249 | **0** |

- Os postes caíram porque o p05 pula objeto desligado.
- O item 02 ainda não aplicou: os postes e fios LN continuam nele. **Depois do item 02 os obstáculos precisam ser regerados de novo.**
  Isso exige o editor, então fica BLOQUEADO para o item 02 ou para o coordenador.

### E. Não feito, de propósito
- **6.4 (pontas dos `Fios_LN`):** a rede LN inteira é apagada pelo item 02. Não toquei.
- **Regerar os setores do editor:** a build regera sozinha (lei build-cidade-atual).

## 3. A conta e a conferência por código (`correcao/conferir_l08.py`, só disco; sai 1 se o defeito voltar)

| Conferência | Antes | Depois |
|---|---|---|
| Postes RE sem fuste no último LOD | 871 | **0** |
| Ramais removidos na instância | 98 | **214** (base gravada em `l08_removidos_base.txt`) |
| FiosLod com `FimEfetivo` | não | **sim** |

Fim do cabo pela conta (FOV 65):

| lodBias | Anel | Corte do poste | Fim do cabo |
|---|---|---|---|
| 2 | 170 m | 365 m | **150 m** |
| 0,7 (PcFraco) | 110 m | 128 m | **90 m** |
| 0,7 | 170 m | 128 m | 121 m |
| 0,85 | 170 m | 155 m | 147 m |

Em todos os casos o fio some antes do poste e antes do fim do anel menos 20 m. **RESULTADO: PASSA** (`correcao/conferir_depois.txt`).

Com a pasta de setores como argumento (`python conferir_l08.py <WebGerado/Setores/Cenas>`), a conferência também reprova:
- cena `Medio_` com cruzeta sem o fuste;
- `Ramal_RE` apagado que reapareça nas cenas `Perto_`.

O coordenador deve rodar isso antes da build.

Os GUIDs da cena (3.476) são idênticos antes e depois e as 24 referências `Torre_T`/`SM_Torre` ficaram intactas (item 11).
`ProjectSettings` não mudou.

## 4. Arquivos alterados (para o commit)
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`: md5 ccac3894… → d85bd11a…
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/FiosLod.cs`: contém também o "bug 6" de outra sessão, que não é meu.
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes`
- `tools/ue/rs/t07q_aplicar.cs`
- `tools/pedidos_2026-12-01/08_fiacao_bugada/RELATORIO.md` e `correcao/*`
  - exceto `correcao/antes/ReeloCity_antes_L08_*.unity` (152 MB, só cópia de segurança) e `correcao/cena08.pkl` / `g2f.pkl`.

## 5. Desfazer
- **Cena:** copiar de volta `correcao/antes/ReeloCity_antes_L08_ccac3894ab5281892d14b4a7fa72f41b.unity`.
- **FiosLod:** `correcao/antes/FiosLod_disco_antes_L08_1000.cs`.
- **Obstáculos:** `correcao/antes/obstaculos_pipa_antes_L08.bytes`.
- **t07q:** `correcao/antes/t07q_aplicar_antes_L08.cs`.

## 6. Avisos ao coordenador
- **O projeto não compila por erros de OUTROS itens** (Editor.log, compilação das 10:01):
  - `JogoCenasLoja.cs(1295)`: `CameraNoQuarto` não existe (itens 04/05);
  - `Basquete/CorpoNpcBasquete.cs(41)`: `NavegacaoNpc.CORRER_ACIMA` não existe (item 06?).

  Nenhum erro aponta para `FiosLod.cs`.
- O `SemRamais.cs`, de outra sessão (01/12, "bug 6"), **desativa** em tempo de jogo todos os ramais restantes, sem apagar.
  Contraria a lei "substituído = apagado". Não é do item 8: só registro.
- A trava do Unity ficou com o item01 de 09:09 a 09:48 (39 min, acima dos 25).
