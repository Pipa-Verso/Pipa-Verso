# T14: guarda-roupa e espelho da casa do jogador (18/11/2026)

**Pedido:** "a casa do jogador tem guarda-roupa e espelho faz tempo". A T10 errou ao dizer que o `Interior_casa` não tinha guarda-roupa. O móvel existe: GuardaRoupa, GuardaRoupa_Divisao, os puxadores e o Espelho com moldura, do `Casa_G129.glb`.

## Causa (confirmada pelo YAML das cenas e medida no Play)
Desde 06/11, o gerador de setores (`CidadeSetoresCenas`, raiz "Interiores") deixa no núcleo só o nó da sala `Interiores/Interior_*`. Os móveis vão soltos para a cena perto da célula deles, na raiz `Perto_x_y`, sem o pai. Isso causou dois defeitos, e o primeiro a T10 não viu.

1. **A casa ficava vazia e sem chão.**
   - As salas são gravadas DESLIGADAS na ReeloCity, e o jogo liga a da vez.
   - O gerador grava a peça movida com o `activeInHierarchy` de antes, então ela fica desligada para sempre.
   - No Play por setores, todas as 118 peças da casa estavam desligadas: piso, paredes, garagem, guarda-roupa, espelho, baú, mesa e caderno.
   - Embaixo do jogador o raio não achava nenhum colisor. Ele caía no vão e o corpo físico entrava em "queda alta" e ficava deitado na garagem.
   - Só sobravam as 41 peças que ficaram no `Interior_casa`: cama, janela, porta e pipa. Foi isso que a T10 contou.
2. **O código procurava a peça dentro da sala:**
   - `JogoGuardaRoupa.PrepararGuardaRoupaCasa` gerava o log "[GuardaRoupa] guarda-roupa não encontrado no Interior_casa".
   - `LigarEspelhos` deixava o espelho sem reflexo.
   - A caixa da câmera do `CameraInterior` era só a do quarto, sem a garagem.
   - Na barbearia, o modelo `T22_Cadeira_Modelo` não girava com a `cadeira_barbeiro`.

**Levantamento de tudo o que saiu das salas** (fonte inteira × núcleo dividido; listas em `tools/pedidos_2026-11-18b/t14_casa_guarda_roupa/`):

| Sala | Peças que saíram | Onde foram parar | O que quebrou |
|---|---|---|---|
| casa | 118 subárvores | `Perto_-17_-15` (quarto) e `Perto_-16_-15` (garagem) | tudo: desligadas; guarda-roupa sem E; espelho sem reflexo; câmera |
| roupas (Reelo Wear) | 5 do provador (espelho, moldura, lateral, testeira, trilho) e 10 manequins `roupa_*` | `Perto_0_1` | desligados: não apareciam |
| barbearia | `T22_Cadeira_Modelo` | `Perto_0_1` | desligada; não girava com a cadeira |
| pipas | nada | — | — |

- O baú usa um ponto fixo no código. Ele funcionava, mas o móvel estava invisível.
- As lâmpadas da casa não têm material `Lampada*`, então não havia nada para baixar.

O comentário "as salas Interiores/Interior_*, regra à parte" do gerador só segura o NÓ da sala. Deixei uma nota lá.

## Correção: código, sem regravar a ReeloCity e sem regerar os setores
**Por que código:** voltar as salas inteiras para o núcleo põe de volta cerca de 640 MB no núcleo, e isso fere a LEI "carregar por partes". Corrigir o gerador exigiria 25 min de regeração e ainda deixaria o código achando nada pela sala.

- **Novo `Scripts/Mundo/PecasDaSala.cs`** (classe estática, não é MonoBehaviour):
  - Cada sala `Interior_*` é registrada no `PrepararInteriores`.
  - A sala passa a mandar nas peças dela que estão nas cenas perto carregadas: subárvores da raiz `Perto_x_y` com a origem na área da sala.
    - Sala fechada: origem ±12 m, que fica a ~300 m de altura, longe da cidade.
    - Loja no mapa: a caixa do piso `colisao/chao`.
  - Quando a sala liga, essas peças ligam. Quando desliga, desligam. Uma cena que chega com a sala já ligada também liga as peças.
  - Só desliga o que ela mesma ligou.
  - Ignora `Cap2_*` e, nas lojas, `Casa_*`. Medi no Play que as portas da fachada (`Casa_G122_Porta_02`, `Casa_G121_Porta_03`, `Casa_G124_Porta_09`) são desligadas de propósito e caíam na caixa.
  - Avisa quem pediu (`AoLigar`) e refaz a caixa da câmera.
- **`Mundo/ObjetosSetorRelogio.cs`:** chama `PecasDaSala.Processar()` a cada quadro. São 4 salas, custo de cerca de zero.
- **`JogoInteriores.cs`:** registra cada sala no `PrepararInteriores`.
- **`JogoGuardaRoupa.cs`:** `CasaNoSetor`. Quando as peças da casa ligam, faz o que o `PrepararCasa` fazia com a sala inteira:
  - cria o ponto de E do guarda-roupa: um ponto só, "trocar de roupa", que abre só Roupas, como a T10 definiu;
  - liga o espelho com reflexo (`EspelhoPlanar`);
  - baixa o brilho das lâmpadas.
  - Sem setores (ReeloCity inteira no editor), continua achando tudo dentro da sala, como antes.
- **`CameraInterior.cs`:** a caixa da sala fechada conta as peças ligadas nas cenas perto. Novo `Recalcular()`.
- **`JogoCenasLoja.cs`:** o `T22_Cadeira_Modelo` gira junto com a `cadeira_barbeiro`, na pose relativa da cadeira em repouso.
- **`GTA4/Corpo/CorpoAtivo.Quedas.cs`:** jogador SEGURADO pelo `StreamingSetores` (esperando o chão da cena perto) não dispara mais a "queda alta". Antes, a gravidade entre quadros com o vão de 80 m embaixo derrubava o avatar ao entrar na casa.
- **`Editor/Cidade/CidadeSetoresCenas.cs`:** só um comentário, com a regra nova.

Cópias de antes ficam em `tools/pedidos_2026-11-18b/t14_casa_guarda_roupa/antes/`. Compilou com 0 erros.

## Prova (Play por setores, 18/11 18:24–18:59, save de teste "Teste T14" com o Prólogo concluído e sem gravar)
Fotos e medidas ficam em `production/qa/evidence/pedidos_2026-11-18b/t14_casa_guarda_roupa/`. As folhas-resumo são `folha_casa.jpg` e `folha_lojas.jpg`.

**Antes da correção** (medido às 18:36 e às 18:42; o `entrada_casa.txt` foi regravado depois, então os números ficam aqui):
- 0 colisores sob a casa.
- Ao entrar, `corpo=QuedaAlta` e `congelado=True` por mais de 12 s.

**Depois** (`entrada_casa.txt`):
- O jogador fica de pé em y 300,02, com `congelado=False` o tempo todo.
- O raio para baixo acha `Garagem_Piso` e `Piso` em y 300,00, e há 129 colisores na caixa da casa.

**Casa** (`casa_1a_entrada.txt` e `casa_2a_entrada.txt`; a 2ª é a volta, depois de as cenas da casa descarregarem): **PASSOU nas duas.**

| Item | Resultado |
|---|---|
| Guarda-roupa | peça em (−800,60; 300,02; −743,30) na `Perto_-17_-15`; ponto de E no mesmo lugar, rótulo "trocar de roupa" |
| E no guarda-roupa, 1ª e 2ª vez | E pega `casa_guarda_roupa` e abre **SÓ ROUPAS** ("O guarda-roupa", aba Roupas) |
| Espelho | `EspelhoPlanar` ligado: o jogador aparece no espelho da porta (fotos `casa_3_*`) |
| Baú | E pega "abrir o baú da casa" e o inventário "Baú da casa + bag" abre (`casa_7_bau_aberto.png`) |
| Câmera | caixa de (−803,32; 299,96; −743,72) a (−795,44; 302,80; −739,88): garagem + quarto |

- Log: "[GuardaRoupa] guarda-roupa não encontrado" aparece **0 vezes**.
- Aparecem: "casa: 61 peças chegaram com Perto_-17_-15 (1 espelho(s), guarda-roupa (GuardaRoupa_Divisao) com o E "trocar de roupa")" e "[PecasDaSala] Interior_casa: … (118 ao todo)" (`log_play.txt`).

**Lojas** (`lojas.txt`):
- **Reelo Wear:** liga exatamente as 15 peças da tabela, sem nenhuma porta.
- **Reelo Pipas:** 0.
- **Barbearia:** só a `T22_Cadeira_Modelo`. A cadeira girada a 225° leva o modelo a 225°, e de volta a 180°.
- Ao sair, as peças desligam: a casa ficou com 0 ligadas fora dela.

**Observações:**
- No save do Eduardo (Cap. 1, missão 1.2), o diálogo "O cachorro pegou o mandado!" volta aberto. O teste o fechou antes do E, porque o guarda-roupa, como antes, não abre com diálogo na tela. Isso não é desta tarefa.

**Save:**
- `jogador.json` foi devolvido: `cmp` OK e md5 **5e2f9d401ff689a8586e90df1911060b**.
- O `.bak` também foi devolvido idêntico.

**ProjectSettings:** não mexi. Os M são de antes, de 14/10 e de 16:08.

## Ferramentas
- `tools/pedidos_2026-11-18b/t14_casa_guarda_roupa/`: `hierarquia.py`, `posicoes.py` e `ativos.py` (leem o YAML das cenas), mais as listas `fonte_interiores.txt`, `nucleo_interiores.txt` e `sumiram_do_nucleo.txt`.
- `tools/ue/rs/`: `t14_casa.cs` (teste completo da casa), `t14_lojas.cs`, `t14_entrar.cs`, `t14_chao.cs`, `t14_cols.cs`, `t14_ligadas.cs`, `t14_onde.cs`, `t14_tp*.cs`, `t14_cong.cs`, `t14_seg.cs`, `t14_tipo.cs`.

## O que sobrou
- **Não testei na build:** a b14 foi gerada antes desta correção.
- **Se um dia regerarem os setores:** a regra continua valendo sem mudar nada. Se o gerador passar a gravar as peças das salas ligadas, o `PecasDaSala` simplesmente não terá nada a ligar e o resto segue funcionando.
- **`CicloDiaNoite`:** a caixa de sombra das lâmpadas por sala usa só as peças que ficaram no núcleo. Isso é custo de sombra, não aparência, e não mexi.
