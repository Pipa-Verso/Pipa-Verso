# Item 12 — skate entra no chão no desnível calçada→grama (lote 02/12/2026)

**Pedido do Eduardo:** "quando eu faço a manobra e vou pra subir ali no desnivel q tem da calçada para a grama tem um bug e o skate
entra do chao ali". Aprovado: o skate acompanha o desnível sem atravessar (objetos sólidos) e a colisão daquele desnível é conferida.

## O que vi no vídeo (`videos/bug_na_manobra_do_skate/quadros`, 4 quadros/s)
- q_0008 (1,75 s): saindo da grama para a calçada vermelha, o shape fica inclinado na quina, metade em cada nível.
- q_0022 → q_0023 (5,25–5,5 s): kickflip saindo da calçada vermelha para a grama mais alta. No q_0023 o shape aparece **quase
  todo enterrado na grama** (só sobra uma lasca visível). O corpo está no nível da grama. É o defeito do pedido.
- q_0015/16 (3,5–3,75 s): a câmera passa por dentro da copa de uma árvore. É outro assunto (câmera), não é o pedido; não mexi.

## Causa (Skate.cs, `Animar`, ramo Pop/Ar/Pouso)
No ollie e nas manobras, corpo e shape são desenhados **pelo clipe**, com a altura medida a partir de `yChaoOllie`:
- no voo (`Anim.Ar`), `yChaoOllie` é o chão **da decolagem**;
- no pouso (`Anim.Pouso`), é o chão **do quadro em que pousou**.

A física (CharacterController + 4 rodas) pousa certo na grama mais alta. O desenho, porém, continuava no nível da calçada:
- no fim do voo o clipe desce o shape até o chão de onde ele saiu, que fica abaixo da grama;
- no flip, o clipe assado ainda desce o shape uns centímetros enquanto ele gira.

Resultado: o shape ficava dentro da grama. Nenhuma conferência olhava o shape desenhado contra o chão nesses três estados:
- o `AssentarDepoisDoMove` (P01) confere o shape da física (`rotSolo`), não o do clipe;
- o `MedirContatos` só mede, não corrige.

## O que fiz (só Skate.cs; trava de arquivo + COMBINADO.md; itens 01 e 09 já tinham gravado antes, nada deles mudou)
1. **Pop e Pouso com as rodas no chão:** `yChaoOllie` passa a acompanhar o chão de agora (`transform.position.y − AlturaShape`, a
   mesma conta de quando pousa).
   - No chão plano o valor não muda, então nada muda.
   - Rolando para a grama mais alta durante o pouso, o desenho sobe junto.
2. **Voo e pouso:** método novo `SobeAcimaDoChao(pb, rb)`, chamado logo antes de `board.transform.SetPositionAndRotation(pb, rb)`.
   - Mede quanto qualquer ponto do shape desenhado está abaixo do chão real:
     - as 4 rodas;
     - 3 linhas × 9 pontos no baixo do shape, com as pontas levantadas como no P01 V4;
     - os mesmos pontos na lixa, porque no flip a lixa fica para baixo.
   - Usa raios de cima para baixo, na máscara do `ChaoMundo`, com janela de 30 cm (a mesma do `AssentarDepoisDoMove`).
   - Se houver ponto dentro do chão, **corpo e shape sobem juntos** o necessário (`origem` e `pb`), e os pés continuam no shape.
   - Fora do chão a subida é 0, e nada muda no ollie e nas manobras aprovadas.
   - O Pop não passa por esse método: o tail encostando no chão no pop é do clipe aprovado.

A animação aprovada não mudou: nenhum quadro, giro ou osso foi alterado, só a altura do conjunto quando ele estaria dentro do chão.

## Colisão do desnível (conferida na cena do disco, `Cenas/ReeloCity.unity`)
| objeto | MeshFilter.m_Mesh | MeshCollider.m_Mesh | Convexo | Ligado |
|---|---|---|---|---|
| `Campao_grama_terra` (grama + terra do campão) | `Recortes/Campao_sobre_piso.asset` (guid 9834175b…) | **a mesma** | não | sim |
| `Praca_piso` | `Recortes/Bairro_Praca_Praca_piso.asset` (guid 35e672ab…) | **a mesma** | não | sim |
| `Escadaria_Norte` / `Escadaria_Sul` (campão) | `Malhas/Campao.asset` | **a mesma** | não | sim |

- A colisão é a malha exata do visual, como manda a lei de 02/12. Não há colisão simplificada no desnível.
- O item 03 de 01/12 (`pares.py`/`mapa.py`) também deu 0 furo de chão no mapa.
- O defeito era só do desenho do shape no voo/pouso, não da colisão.

## Arquivos (para o commit)
- alterado: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs`
  - o diff do item 12 tem 3 trechos: o `yChaoOllie` no Pop/Pouso, a chamada `SobeAcimaDoChao`, e o `LIXA_PLANA` + `SobeAcimaDoChao`
    + `AbaixoDoChao`;
  - o resto do diff do arquivo é dos itens 01 e 09.
- criados:
  - `tools/pedidos_2026-12-02/12_skate_chao/RELATORIO.md`
  - `tools/pedidos_2026-12-02/12_skate_chao/conferir.py`
- cópias (não commitar se não quiser):
  - `12_skate_chao/antes/Skate_2026-12-02_antes_item12.cs` (cópia antes, já com o 01 e o 09);
  - `12_skate_chao/Skate_depois_item12.cs`.

## Conferência contra regressão
`python tools/pedidos_2026-12-02/12_skate_chao/conferir.py`
- **Reprova** se o voo/pouso deixar de chamar `SobeAcimaDoChao`, se corpo e shape não subirem juntos, se Pop/Pouso deixarem de
  acompanhar o chão, ou se a conferência perder rodas, baixo, lixa ou a máscara do ChaoMundo.
- Hoje: OK.

## Compilação
O Unity aberto (trava do Unity com o item 16) recompilou sozinho às ~16:23, depois da minha gravação das 16:15. O texto de Skate.cs
no disco é igual à minha cópia `Skate_depois_item12.cs`.
- Nessa compilação o Editor.log tem **0 `error CS` em Skate.cs**.
- Os únicos erros são de **Pipa.cs**, linhas 570 e 573 (`SegurarAvoadaNaCidade` e `PousoNaCidade` não existem): edição de outro item
  (pipa) ainda em andamento. Não é deste item.
- Não precisei pegar a trava do Unity nem abrir cena. Sem Play e sem build.

## Status
**APLICADO** (código).
- Falta o teste do Eduardo no Play: fazer a manobra subindo da calçada para a grama na Praça do Vento.
- A câmera entrando na copa da árvore (q_0015) não fazia parte do pedido e ficou como estava.

## Resumo para o coordenador
- **Status:** APLICADO no código. Falta o Eduardo testar no Play.
- **Pedido:** o skate entrava no chão na manobra, subindo da calçada para a grama (Praça do Vento). No vídeo, q_0023: o kickflip
  pousa com o shape quase todo dentro da grama.
- **Causa:** em `Skate.cs`, `Animar`, no voo e no pouso o clipe desenha corpo e shape a partir de `yChaoOllie`, que é o chão da
  decolagem ou do pouso. Com a grama mais alta, o shape ficava no nível da calçada.
- **Correção:**
  - no Pop e no Pouso com as rodas no chão, `yChaoOllie` acompanha o chão de agora;
  - método novo `SobeAcimaDoChao`: rodas, baixo e lixa do shape contra o chão real; se algum ponto entrar, corpo e shape sobem juntos.
- **Animações aprovadas:** intactas. No chão plano nada muda.
- **Colisão do desnível:** `Campao_grama_terra`, `Praca_piso` e as escadarias usam a malha exata do visual (o MeshCollider é a mesma
  malha do MeshFilter, não convexo, ligado). A colisão está certa.
- **Arquivos:**
  - alterado: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs` (só os trechos do item 12; o resto do diff é dos itens 01 e 09);
  - criados: `12_skate_chao/RELATORIO.md` e `12_skate_chao/conferir.py`.
- **Conferência contra regressão:** `python tools/pedidos_2026-12-02/12_skate_chao/conferir.py` dá OK.
- **Compilação:** o editor recompilou sozinho às ~16:23 com 0 erro em Skate.cs. Os erros que existem são de Pipa.cs, de outro item.
- **Travas:** a de Skate.cs foi solta e a do Unity eu nem peguei.
