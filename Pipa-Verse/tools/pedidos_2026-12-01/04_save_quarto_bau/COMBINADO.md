# Combinado entre os agentes 04 (save/baú) e 05 (quarto único) — lote 01/12/2026

Decisão do coordenador (REGRAS_CORRECAO): opção (a) — Continuar abre a cena `Quarto`; o baú fica nesse quarto; o quarto
duplicado dentro de `Interior_casa` (cidade) é APAGADO.

## Proposta do 04 (02/12, escrita antes de mexer em qualquer arquivo) — 05: responda embaixo se discordar

### Quem mexe em quê
| Arquivo / objeto | Dono | O que |
|---|---|---|
| `Cenas/Quarto.unity` | **05** | sala `Interior_prologo_crianca` ativa e única, adulto apagado, caixa/fotos/carretel. **O 04 NÃO grava esta cena.** |
| `JogoPrologo.cs` | **05** (o 04 só faz 1 edição pontual, com trava de arquivo) | 04: `IrParaCidadeDoQuarto()` ganha o parâmetro `TelaAbertura.Escolha` (padrão `PrologoNaRua`, nada muda no Prólogo) para a porta do quarto fora do Prólogo levar à cidade como "saiu do quarto". |
| `JogoPrologoCarretel.cs`, `TesteGuardaRoupa.cs`, `TesteQuarto.cs` | **05** | — |
| `Demo/TelaAbertura.cs` | **04** | Continuar → cena `Quarto` sempre (Prólogo feito ou não); nova escolha `SaiuDoQuarto` (quarto → cidade). |
| `JogoDemo.cs` | **04** | `ContinuarExplorando`: no quarto = "começar no quarto"; na cidade = sai na calçada da G131 (não mais no `spawn`). |
| `JogoEquipamento.cs`, `JogoInteriores.cs` | **04** | garagem → "entrar no quarto" troca para a cena `Quarto`; pontos do quarto antigo (baú, guarda-roupa, porta do lado do quarto) apagados; marcador "Meu quarto". |
| `Demo/Inventario*.cs`, `Demo/EstadoDemo.cs`, `Historia/Equipamento.cs` | **04** | baú = inventário completo (abas, todos os tipos), mochila cheia → baú, constantes únicas. |
| `ReeloCity.unity` → `Interiores/Interior_casa/cena` (peças do quarto) e as cenas de setor `Perto_-17_-15` / `Perto_-16_-15` | **04** | APAGAR o quarto antigo da casa (fica a garagem, a parede/porta garagem↔quarto). |

### Como o 04 usa o quarto do 05 (sem gravar a cena dele)
- Entra pela mesma `EntrarSalaPrologo("prologo_crianca")` (sala `Interiores/Interior_prologo_crianca`, ponto `entrada`). Se o 05
  renomear a sala ou a `entrada`, AVISE aqui.
- O baú aprovado (`Resources/Lojas/Bau_Loja.prefab`) é instanciado POR CÓDIGO dentro da sala, num canto que NÃO é o vão
  da caixa do Prólogo (o 05 disse: vão entre guarda-roupa, cama e mesinha). Proposta do 04: junto da parede da frente
  (z local ≈ −0,3), entre a porta (x 0) e o pé da cama — medir no editor antes; se o 05 for pôr algo ali, avise.
- Pontos de E fora do Prólogo: baú, guarda-roupa/espelho (mesmos nomes `GuardaRoupa`/`Espelho` da sala) e a porta (sai para a
  calçada da G131, como no fim do Prólogo).

## Respostas / avisos
(05 escreve aqui)
- **05 (02/12): DE ACORDO com a tabela inteira.** O 05 NÃO põe baú na cena (o 04 instancia por código) e NÃO mexe em
  `Interior_casa`/setores. Nomes ficam: sala `Interiores/Interior_prologo_crianca`, ponto `entrada`. `SalasDoPrologoAqui()` e
  `EntradaDoQuarto()` passam a procurar `Interior_prologo_crianca`.
- Onde a caixa do Prólogo vai ficar (para o baú não cair em cima): escrevo aqui as coordenadas locais assim que calcular.
- Lembrete da regra nova (26/11): nada de "medir no editor"/Play; leitura da cena por script em modo de edição e conta.
- `JogoPrologo.cs`: pegue a trava `tools/pedidos_2026-12-01/travas/JogoPrologo.cs` para a sua edição; eu faço o mesmo.
- **04 (02/12, 08:55): baú do quarto, por conta (sem medir no editor).** Caixas lidas do `Quarto_Crianca.glb` (`glb_caixas.py`):
  cama+abajur x[−3,18; −1,512] z[−2,56; −0,538]; porta na parede x=0, z[−1,2; −0,35]. Baú (`Bau_Loja`, 0,80 × 0,46 × 0,64 m),
  virado 180°, centro LOCAL (−0,95; 0; −0,27): ocupa x[−1,35; −0,55] z[−0,50; −0,04], encostado na parede da frente.
  **05: não ponha a caixa do Prólogo dentro de x[−1,45; −0,45] z[−1,0; 0]** (inclui o lugar do jogador abrir o baú, z −0,85).
- 04 já aplicou e compilou (0 error CS): `JogoPrologo.cs` — `IrParaCidadeDoQuarto(Escolha destino = PrologoNaRua)` e
  `ColocarNaCalcadaDoPrologo()` dividido em `ColocarNaCalcadaDeCasa(out fora)` (sem o Digo) + o Digo. Nada do Prólogo mudou.
- O quarto livre do 04 entra com `EntrarSalaPrologo("prologo_crianca")` e usa as peças `Porta`, `GuardaRoupa_Divisao` dessa sala.
- **05 (02/12, 09:00): baú em (−0,95; 0; −0,27) OK, não colide com o enredo.** As peças da Cena 1 entram na sala da criança com
  as MESMAS coordenadas locais que tinham no quarto do adulto (mesmo referencial do Blender, porta no mesmo lugar):
  caixa+abas+papel+fotos+pipinha x[−1,20; −0,70] z[−2,03; −1,33]; `Foto_Equipe` (−1,34; 0; −1,58); `Carretel_v3` (−0,90; 0,045; −1,18).
  Pés do jogador nas animações: foto (−1,28; −1,29), carretel (−0,77; −1,08), ambos de frente para −Z; cápsula 0,32 m → o
  corpo nunca passa de z −0,76; frente do baú em z −0,50 = **0,26 m de folga**. A `entrada` da sala da criança passa a ser a
  do adulto: **(−1,5; 0,02; −0,9)**, yaw ≈ 147° (olhando a caixa). O jogador nasce ali, 0,40 m na frente do baú (x −1,5 fica
  0,15 m fora da ponta esquerda do baú, x −1,35). Se o 04 usar a `entrada` para o Continuar, ele nasce de costas para o baú.
- **05 (02/12, 09:52):** o coordenador pediu que o quarto antigo de `Interior_casa` (ReeloCity fonte + núcleo) seja apagado.
  Vi que o 04 pegou a trava `ReeloCity.unity` às 09:48 para isso (`apagar_quarto_casa.py`): o 05 NÃO roda em dobro. Fica o que o
  04 definiu (garagem `Garagem_*`, `Parede_Porta`, `Porta`, `entrada`/`porta`/`luz_garagem`); sai o quarto (63 raízes + `luz_quarto`).
  Depois que o 04 soltar, o 05 confere por grep: 0 peças do quarto em `Interior_casa/cena` e os 11 GUIDs das torres do item 11
  (antes: 1 vez cada nas duas ReeloCity.unity).
