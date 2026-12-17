# T33: corrimão do skate (22–23/11/2026)

Pedido do Eduardo (vídeo `Nào da pra pular no corrimao de skate.mp4`): "não tem como subir, eu bato e eu caio... mesmo se eu tentar pular, ele não deixa". Ao pular perto do corrimão, ele quer uma manobra básica de deslizar, mesmo sem nada no inventário.

## Qual corrimão é
O do vídeo é o **corrimão reto da pista de skate da Praça** (`ReeloCityBairros/Bairro_Praca/Pista_skate/Skate_corrimao_reto`, perto de (676; 80,5)). É a pista de chão vermelho, com o campo de pipa, os bancos e o quarter atrás. Ela é diferente das 3 pistas da Reelo Skate (Vila, Laje e Centro).

## Causas (são três)
1. **O grind só existia com uma manobra de grind comprada e equipada numa vaga** (`Skate.cs`, `grindArmado` vinha só de `ManobraNaVaga`). O save do Eduardo tem só `coleção=[manual]`, então o Espaço (ollie) nunca encaixava em corrimão nenhum. Isso é assim desde 17/10, e não foi causado pelas otimizações O12.
2. **A pista da Praça nunca teve gatilhos `Grind_*`.** Só as 3 pistas `Lojas_Rodas` e os `Grind_Cidade` têm. Ali não dava grind nem com manobra na vaga. Por isso ele "bate e cai".
3. Achei outros dois defeitos nas provas:
   - **Grind parado no meio do corrimão:** o jogador ficava em pé em cima do ferro, com a cápsula apoiada nele.
   - **Gatilhos `Grind_Cidade` de corrimão de escada na barra do meio da grade:** o trilho ficava 45 cm abaixo do topo, por exemplo `Entrada_Escadaria_1_corrimao_a` (topo sólido 450 mm acima da linha). Veio do `rodas_grind_cidade.cs` de 17/10, que não achava a barra de cima porque ela é soldada nos postes.

## O que mudou
Tudo foi aplicado com a trava do Unity e a trava de código, por edições pontuais.

`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs`:
- **Grind básico.** Todo ollie pelo Espaço arma o grind básico.
  - Chegando a até 50° da linha do corrimão, sai um **50-50**. Mais atravessado que isso, sai um **boardslide**. As duas animações são as aprovadas em 18/10 e já estavam no Unity; não entrou nenhuma animação nova.
  - O básico desarma ao tocar o chão. Uma manobra de grind equipada na vaga tem prioridade.
  - A velocidade da chegada segue ao longo do corrimão (85 %, no mínimo 2,5 m/s). Sem isso, chegando de lado, o skate parava logo.
  - Campos: `grindBasico`, `grindBasico5050Graus`, `grindBasicoVelRetem`.
- **Saída parado no meio do corrimão:** o skate desce para o lado de onde vinha, a 1,4 m/s de lado, com um pulinho de 12 cm. No fim do corrimão ele sai pela ponta, e com Espaço sai com um ollie. Essas duas saídas já existiam.
- **`ConferirTrilhos`:** na primeira vez que o jogador chega perto de um trilho (com o setor carregado), um raio de cima acha o topo sólido da barra fina. Se o topo estiver de 5 a 60 cm acima da linha, a linha sobe até ele. A cena não é tocada. Na prova, 3 trilhos subiram.
- **Inclinação do básico:** o básico só encaixa em trilho com **até 12° de inclinação** (barra, ledge, borda, coping, corrimão de ponte). Em corrimão de escada o grind armado pela vaga continua como antes. Ver "O que sobrou".
- **Cache dos trilhos:** a lista era montada uma vez só e valia para sempre. Agora é refeita quando a cena principal muda.
- **Trilhos extra:** o código lê `Resources/trilhos_extra.json`, com os trilhos que não têm gatilho na cena.

`PipaVerse-Unity63/Assets/PipaVerse/Resources/trilhos_extra.json` (novo) tem 8 trilhos da pista da Praça:
- o corrimão reto;
- as 2 bordas de cada ledge;
- o topo do funbox;
- o coping dos 2 quarters.

As bordas e o perfil do topo foram medidos na malha dos colisores (`tools/ue/rs/t33_praca_trilhos.cs`). A cena não foi tocada, então não é preciso regerar setores.

**O som de grind da T20** (`SomSkate`) toca sozinho, porque lê `Grindando`. Na rodada da Praça, `SomSkate.Grinds` contou **20 de 20** entradas em corrimão.

## Prova no Play
Play por setores, com "Continuar sem gravar" e mundo livre. O inventário de skate do save era **`coleção=[manual] vagas=[manual,,,]`**, sem nenhuma manobra de grind. O teste aperta só W e Espaço de verdade (`PularTeste`), nunca J/I/K/L.

A medida "prancha × corrimão" é malha do skate contra o perfil do corrimão, medida depois do quadro (`MedirContatoGrind`).

| Rodada | Casos OK | Prancha × corrimão |
|---|---|---|
| **Praça (a do vídeo)**: corrimão reto, ledge 1, ledge 2 + flatbar da Vila | **24/24** | **0,5 mm em todos os quadros** |
| Vila: flatbar, ledge, funbox rail + 2 corrimãos de escada da cidade + 1 da Vila | 23/23 | 0,5 mm nos retos |
| Laje: flatbar | 6/6 | 0,5 mm |
| Centro: flatbar | 6/6 | 0,5 mm |

No corrimão do vídeo (6,40 m, topo a 39 cm do chão):
- **Paralelo, 4 m/s:** encaixa no começo (50-50) e desliza 5,60 m em 2,0 s.
- **25° a 4,5 m/s e 45° a 5 m/s:** 50-50, desliza 4,6 m e 3,6 m.
- **75°:** boardslide, desliza 1,24 m, para e desce para o lado. Pousa no chão (y 0,099).
- **Espaço no meio:** sai com ollie e pousa.
- **Bater de lado sem pular:** não encaixa e não atravessa. O jogador montado nunca passou da linha do corrimão (ficou a −54 cm dela). A vida ficou 100 → 100.
- Em todos os casos o jogador sai, pousa e continua montado, com a vida sem mudar.

**Corrimãos de escada:** o básico não encaixa neles, como decidido acima. Na prova, o jogador pula ao lado sem cair e sem perder vida.

**Fotos** em `production/qa/evidence/pedidos_2026-11-22/t33_corrimao/`:
- `rodada_praca/`: tem a folha `t33_FOLHA_praca.jpg`, as fotos `*_encaixe/_meio/_pouso.png` de cada caso, a saída com pulo, a batida de lado, mais `t33_prova.txt` e `t33_quadros.csv` (um quadro por linha).
- `rodada_vila/`, `rodada_laje/`, `rodada_centro/`: as mesmas fotos nas outras pistas.

**Save do Eduardo:** md5 5e2f9d401ff689a8586e90df1911060b, igual à cópia por `cmp`. O `ProjectSettings` não teve mudança.

## Ocorrências
- Na 1ª rodada, **o editor caiu por um erro do meu teste**: ele teleportou o jogador para uma posição NaN, porque o setor ainda não tinha chão. Reiniciei o editor.
- O diálogo "Recovering Scene Backups" copiou 105 cenas de setor do Play para `Assets/_Recovery`. Apaguei só essas 210 (cenas e `.meta`) criadas pela queda; as 30 que já existiam ficaram. A pasta está no `.gitignore`.
- O teste foi corrigido: espera o setor carregar e pula o caso sem chão.

## O que sobrou
- **Corrimão de escada (30°+) com o básico.** As animações de grind aprovadas foram feitas num corrimão reto, então o shape fica reto num corrimão inclinado e entra 38–61 mm no ferro. Além disso, o topo desses corrimãos fica a 0,8–1,0 m da plataforma, acima do ollie de 0,35 m.
  - Para isso é preciso uma pose de grind inclinada (shape e corpo seguindo a descida) e, talvez, um ollie mais alto.
  - Como seria animação nova, precisa da aprovação do Eduardo antes de ir ao Unity.
  - O mesmo defeito já existia para o grind armado pela vaga em corrimão inclinado. Não mexi nisso.
- **Trilhos que faltam na pista da Praça:** a mureta da volta (é um contorno em U e não sai como um retângulo) e o coping do bowl (curvo).
- **Funbox da Vila de 75°:** o trilho fica em cima da caixa, então chegando de lado se bate na caixa antes de pular. Isso é a geometria da peça, não um defeito.
- **Gatilhos da cena corrigidos de vez:** os trilhos `Grind_Cidade` ficam corrigidos em tempo de jogo. Se um dia alguém quiser corrigir os gatilhos na cena (ReeloCity e setores), vale rodar a medição `tools/ue/rs/t33_trilhos_medir.cs` com cada bairro carregado.

## Ferramentas
Ficam em `tools/pedidos_2026-11-22/t33_corrimao/`:
- `antes/` (cópias do Skate.cs de antes);
- `aplicar_t33.py`;
- `rodada.sh` (entra no Play e roda a prova; dá para passar os alvos);
- `trilhos_extra.json`;
- `t33_skate_final.diff`;
- `Skate_t33_final.cs`;
- `trilhos_topo.tsv`;
- `save/`.

Os scripts ficam em `tools/ue/rs/`: `t33_corrimao_prova.cs`, `t33_diag.cs`, `t33_praca_trilhos.cs`, `t33_trilhos_medir.cs`, `t33_som.cs`.
