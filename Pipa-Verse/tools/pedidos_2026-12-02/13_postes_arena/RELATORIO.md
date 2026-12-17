# Item 13 — postes repetidos em volta da Arena. RELATÓRIO (02/12/2026, agente item 13)

## Pedido (frase dele)
"tem esse monte de poste tem uma porrada de poste em volta da arena poste com luz e dai tem mais um monte quase no mesmo lugar
virado pra rua nao tem nada ver isso". Aprovado: apagar a fileira repetida e deixar uma só, com os fios certos.

## O que vi no material
`imagens/item13_postes_arena.png`: avenida curva em volta da Arena. Na calçada do lado do estádio (direita da foto) há duas
fileiras quase no mesmo lugar: postes de luz cinza (braço curvo para a rua) e os postes de energia de madeira escura (cruzeta,
fios e luminária). No lado de fora da avenida (esquerda) há uma fileira só.

## Causa (onde procurei)
Li a cena fonte do disco (`Cenas/ReeloCity.unity`, md5 db54ee11…, a de depois do item 02 de 01/12) com `ler_cena.py`/`base02.py`
e as malhas `Recortes/Bairro_Arena_Rua_asfalto.asset`, `Recortes/Bairro_Arena_Calcada_interna_001.asset`,
`MalhaViaria/Calcada_externa_T1.asset`. Posição dos postes RE: `tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl`.
Plantas: `planta_arena_ruas.png`, `planta_arena_norte.png`, `planta_arena_oeste.png`, `planta_arena_hoje.png`.

- Calçada interna do anel: fileira de energia RE `Poste_RE_0604…0631` (+ 0748–0752). Todos têm vão de fio (anel fechado
  0604→0631→0604) e uma luminária `LuzLED` cada um (33/33).
- Ao lado, na mesma calçada: 33 postes de luz `ReeloCityBairros/Bairro_Arena/Mobiliario/Poste_39…79`, a 5–17 m de um RE.
  Vêm do gerador da Arena `tools/arena/fase5_paisagismo.py`, bloco "calçada interna: postes também (lado do complexo)"
  (o próprio cabeçalho do gerador diz "postes de luz só nas calçadas externas"). A rede RE foi posta depois (19/10) na mesma
  calçada, o que dobrou a fileira. O item 02 de 01/12 só tirou os que estavam a menos de 5 m (Poste_40, 42, 43, 52, 69, 73, 25).
- Calçada externa: `Poste_00…38`, 36 postes, uma fileira só.

## O que fiz
- Fica a fileira de energia RE: ela tem os fios (a pipa enrosca, lei fios-sempre-aéreos) e já ilumina a rua. Nenhum fio muda.
- Saem os 33 postes de luz da calçada interna: Poste_39, 41, 44–51, 53–59, 61, 63–68, 70–72, 74–79.
  Aplicador `item13_aplicar.cs` (modos medir/aplicar, trava do Unity `item13`, cópia da cena antes em `antes/`).
- `obstaculos_pipa.bytes` regerado com `tools/ue/rs/p05_obstaculos_gerar.cs` (esse gerador lê `Bairro_Arena/Mobiliario`).
- Gerador `tools/arena/fase5_paisagismo.py`: tirei o bloco da calçada interna (edição de texto, sem Blender), para a fileira não
  voltar se a Arena for regerada. Cópia antes: `antes/fase5_paisagismo_antes_2026-12-02.py`.

## Resultado no Unity (02/12, 18:04–18:07, trava `item13`, sem Play, sem .PARAR_MEMORIA)
- `item13_medir.txt`: 33 a apagar, **problemas 0**; antes: 69 postes de luz em Mobiliario, 868 Poste_RE ativos, 839 vãos em RE_Fiacao.
- `item13_aplicar.txt`: **33 postes de luz apagados** (Mobiliario 69 → 36); Poste_RE e vãos não mexidos; cena gravada;
  md5 da cena 6f591c9a… → 4e8c1361…; cópia antes: `antes/ReeloCity_antes_item13_6f591c9aa9a23d768cb331d233b96672.unity`.
- Fios certos: nenhum vão foi apagado nem mexido (839). Os 33 postes RE do anel (0604–0631, 0748–0752) seguem com fio
  (anel fechado 0604→…→0631→0604) e com luminária LuzLED (33/33). Nenhum poste de energia ficou sem fio.
- `obstaculos_pipa.bytes` regerado (`p05_obstaculos_gerar.cs`, trava `travas/obstaculos_pipa`): postes **1221 → 1188** (−33,
  exatamente os apagados), fios **3536 → 3536**. md5 36593d5a… → 009f409b….
- 0 `error CS` no Editor.log; `git status PipaVerse-Unity63/ProjectSettings` sem mudança. Trava do Unity solta às 18:07.
- **Pendente do coordenador (não é meu):** regerar os derivados (Gerado/Cidade/Setores, ~16 min) UMA vez depois de todos os itens
  de cena. Até lá os postes ainda aparecem nas cenas de setor (Perto_4_*, 5_*, 6_2… 10_*), que são cópias da fonte.
- `python conferir13.py` → **APROVADO** (SAI=33 ausentes, externa=36, gerador sem o bloco).

## Conferência contra regressão
`python conferir13.py`: lê a cena do disco e REPROVA se algum dos 33 postes voltar, se a calçada externa deixar de ter 36 postes
ou se o gerador voltar a pôr poste na calçada interna.

## Arquivos (para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (33 GameObjects apagados)
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes`
- `tools/arena/fase5_paisagismo.py` (bloco da calçada interna tirado; o arquivo já tinha uma mudança antiga de caminho, de 03/11, que não é minha)
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção Item 13)

Criados (pasta `tools/pedidos_2026-12-02/13_postes_arena/`): `RELATORIO.md`, `item13_aplicar.cs`, `item13_modo.txt`, `item13_medir.txt`,
`item13_aplicar.txt`, `conferir13.py`, `ler_cena.py`, `base02.py`, `analisar.py`, `planta.py`, `planta2.py`, `postes_luz.json`,
`planta_arena_hoje.png`, `planta_arena_ruas.png`, `planta_arena_norte.png`, `planta_arena_oeste.png`,
`antes/fase5_paisagismo_antes_2026-12-02.py`.
NÃO commitar: `cena13.pkl` (15 MB, temporário) e `antes/ReeloCity_antes_item13_*.unity` (150 MB, cópia de segurança).

Apagados: nenhum arquivo.

## Status: APLICADO

## Resumo para o coordenador
- Item 13 APLICADO. Em volta da Arena, a calçada do lado do estádio tinha a fileira de energia RE (com fio e luz LED) e, ao lado,
  33 postes de luz `Bairro_Arena/Mobiliario/Poste_39..79`, que vinham do bloco "calçada interna" do gerador fase5_paisagismo.py.
- Apaguei os 33 de luz (medir 0 problemas → aplicar). Ficou a RE. Os vãos não mudaram (839) e todo RE do anel tem fio + LuzLED.
- A calçada externa (Poste_00..38, uma fileira só) não mudou.
- Cena md5 6f591c9a → 4e8c1361; cópia antes em `13_postes_arena/antes/`.
- obstaculos_pipa.bytes regerado: postes 1221 → 1188, fios 3536 iguais.
- Gerador da Arena sem o bloco (texto, sem Blender), para a fileira não voltar. `conferir13.py` = APROVADO.
- 0 error CS, ProjectSettings limpo, trava solta, sem laço em segundo plano.
- Falta só o coordenador: regerar os derivados (setores) uma vez no fim do lote e commitar a lista acima (sem o .pkl e sem a cópia .unity).
