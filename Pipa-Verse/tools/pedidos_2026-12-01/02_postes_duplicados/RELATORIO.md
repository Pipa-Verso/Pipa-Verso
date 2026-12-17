# Item 02: postes duplicados e circuito antigo da Laje Nova. RELATÓRIO (02/12/2026, agente item02)

## Status: APLICADO em 02/12 (commit 1ecca72c8) — ver "Aplicação" no fim. O texto abaixo é o histórico de quando estava BLOQUEADO.

**Motivo.** A lei de 02/12 (feedback-esperar-quando-ele-manda e REGRAS_CORRECAO.md atualizado) diz que o Unity fica fechado e
que a cena só muda por edição de texto do YAML. Esta correção não dá para fazer por texto com segurança:

- **Postes dentro do prefab `RE_Postes.glb`.** Os postes RE que saem (0815, 0428, 0493, 0419, 0423) e os vãos de `RE_Fiacao.glb`
  (0415_0419, 0419_0433) são filhos de modelo. Apagar exige `m_RemovedGameObjects` com os fileIDs internos do importador do glb.
- **Malhas novas.** Os 2 postes novos são cópias de um `Poste_RE` do glb (hierarquia inteira) e os 10 vãos novos são malhas
  geradas: 20 `.asset` de malha.
- **Malhas deformadas.** Os 2 vãos do RE_0493 passam para o RE_0906, o que muda a malha.
- **Recorte dos ornamentais.** É preciso recortar a malha fundida `Postes_ornamentais`.

Uma aplicação pela metade, só a parte que dá por texto (apagar a LN), deixaria os 5 becos sem fio. Isso vai contra a lei
dos fios aéreos. Por isso não apliquei nada.

O Unity não foi aberto por mim em nenhum momento. Não rodei nenhum aplicador, não dei Play e não tirei prints:
- antes, por causa da trava (itens 03/06/07/10/L08 na fila) e de `tools/.PARAR_MEMORIA` (ativo desde 08:41);
- depois, por causa da lei nova.

Assim, **não há** `production/qa/evidence/lote0112_02_*.png`. Os obstáculos da pipa **não** foram regerados por mim. Também não
criei `travas/obstaculos_pipa`: o item 08 regera no fim do lote dele, e depois da aplicação do 02 é preciso regerar de novo.

## O que o aplicador faz (um só: `correcao/item02_aplicar.cs`, modos `medir` e `aplicar`, trava `item02`)

**A. Rede antiga LN (apagar)**
- `PosteEnergia_LN_*`, menos os 5 dos becos. Saem 42 postes: 41 dos 46 antigos + o LN_100 do I08c.
- Todos os `Fios_LN_*`, incluindo o `Fios_LN_044_045`, que passava por dentro da CasaNova_0611.
- Todos os `Ramal_LN_*`.
- Os vãos `Fios_RE_I08c_*` que tocam a LN.

**B. "Um do lado do outro"**
- **RE_0815 e RE_0428:** saem. O único vão de cada um ia até o gêmeo I08c (RE_0908 / RE_0912), então fica o gêmeo e sai o vão
  entre os dois.
- **RE_0493:** sai. Os vãos 0492 e 0494 passam para o RE_0906, 3,8 m adiante na mesma calçada. Com isso:
  - a ponta do vão é deformada, e o aplicador recusa se a ponta BT ficar a mais de 0,25 m do RE_0906;
  - o vão 0906–0493 sai.
- **Por que não segui o plano da análise para os 3 I08c.** A análise mandava apagar os I08c e religar 0770–0493, 0815–0796 e
  0428–0421. Isso reprova na regra do T12: as duas primeiras cruzam a rua na diagonal (10,2 m de asfalto) e a terceira deixa o
  cabo a 3,91 m do piso (`correcao/plano_final.txt`).
- **RE_0419:** juntado no RE_0433, com o vão novo 0415–0433 (33,0 m, passa na regra).
- **RE_0423:** sai. Fica sem fio quando a LN sai e está a 5,8 m do RE_0422.
- **16 postes de luz a menos de 5 m de um poste RE:** saem. Recontei pelo `postes.json`, sem os RE que saem.
- **14 ornamentais colados em RE:** recortados da malha. Os centros estão em `correcao/ornamentais_colados.txt`. O aplicador
  recusa se alguma coluna não for achada e faz uma cópia da malha velha em `correcao/antes/`.

**C. Postes desligados**
- Os `Poste*` inativos de Centro, Praça, Arena/Mobiliario e `Poste_Rua_*` são apagados.
- O aplicador recusa se a malha de algum deles for de poste de energia.

**D. Os 5 becos ficam e são ligados à RE**
- **Vãos diretos:**
  - LN_039–RE_0431 (29,7 m);
  - LN_044–RE_0403 (29,4 m);
  - LN_045–RE_0411 (31,4 m).
- **LN_041 e LN_043:** não têm vão legal direto. Ganham 1 poste de energia novo cada, cópia do `Poste_RE` de calçada com
  luminária, como fez o I08c:
  - Poste_RE_0914 em (101,0; 373,0; chão 12,4): LN_041 → 0914 (34,2 m) → RE_0446 (25,8 m);
  - Poste_RE_0915 em (−101,5; 304,5; chão 2,27): LN_043 → 0915 (28,9 m) → RE_0404 (6,7 m).
- **Regra dos vãos dos becos** (`becos_plano.py`, função `escada`):
  - é a regra do I08c/T12, sem exigir que o vão siga a rua (escadaria não é rua);
  - rampa ≤ 25 %;
  - cabo ≥ 4,5 m do piso;
  - nunca passa em poste;
  - **sempre** confere prédio. O modo 2 do I08c pulava essa conferência, e foi assim que LN_041 e LN_044 ficaram com cabo dentro
    de casa.
- **Onde os postes novos podem ficar:**
  - ponto válido do `ponto_ok` do I08c: calçada, fora de pista, de prédio e de árvore;
  - a 5,5 m ou mais de todo poste que fica, inclusive dos ornamentais.

**Vila:** não é mexida.

## Conta antes/depois (pela leitura da cena, `levantar.txt` / `plano.txt`)

| | Antes | Depois do aplicador |
|---|---|---|
| Postes de energia | 918 (857 RE + 14 RE I08c + 46 LN + 1 LN I08c) | 871 − 5 + 2 = 868 (866 RE + 2 novos), mais os 5 LN dos becos; a Vila (51) não muda |
| Postes LN de energia | 47 | 5 (só os becos, todos ligados à RE) |
| Postes de luz colados em RE | 16 | 0 |
| Ornamentais da Laje Nova | 55 | 41 |
| Postes desligados | 55 | 0 |

**Conferência de nomes por grep na cena de hoje** (md5 d85bd11a…, a cena mudou desde a análise; o aplicador acha tudo por nome
na hora de rodar):
- 46 `PosteEnergia_LN_0*`, 31 `Fios_LN_*`, 5 `Ramal_LN_*`;
- os vãos I08c 0815_0908, 0428_0912 e 0906_0493;
- os 3 postes I08c;
- `Postes_ornamentais`;
- os 16 postes de luz, cada um achado. `Poste_25` e `Poste_40` aparecem 2 vezes na cena: o aplicador exige nome único dentro do
  pai, `Bairro_Arena/Mobiliario`.

## Para destravar (decisão do coordenador / Eduardo)

Abrir o editor uma vez, com a trava `item02`, e rodar:

```
echo medir > tools/pedidos_2026-12-01/02_postes_duplicados/correcao/item02_modo.txt
bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/correcao/item02_aplicar.cs" 600
```

Depois:
1. Ler `item02_medir.txt`: tem que dar **problemas 0**.
2. Trocar o modo para `aplicar` e rodar de novo. A cópia da cena antes vai para `correcao/antes/`.
3. Regerar os obstáculos da pipa com `tools/ue/rs/p05_obstaculos_gerar.cs` (a versão que pula objeto desligado), combinado com o
   item 08 pela pasta `travas/obstaculos_pipa`.
4. Regerar setores e cópia de build pelo caminho da lei "build com a cidade de hoje".

## Arquivos (todos novos, só em tools/; nada em Assets foi alterado)

- `tools/pedidos_2026-12-01/02_postes_duplicados/RELATORIO.md`
- `tools/pedidos_2026-12-01/02_postes_duplicados/correcao/`:
  - aplicador: `item02_aplicar.cs`, `item02_modo.txt`;
  - planos: `plano_unity.txt`, `plano_final.py`, `plano_final.txt`, `ornamentais_colados.txt`;
  - becos: `becos_plano.py`, `becos_plano.txt`, `becos_plano_unity.txt`, `becos_ponte.py`, `becos_ponte.txt`.

**Observação.** Corrigi o conjunto `SAI` do `becos_plano.py` com a ferramenta Edit (agora 0493/0815/0428). A nova rodada foi
recusada por `.PARAR_MEMORIA`. A mudança não altera a escolha: esses postes estão a mais de 40 m dos 2 postes novos, e o
`plano_unity.txt` continua o mesmo. Antes disso, alguns scripts meus em `correcao/` foram editados com heredoc ou `sed -i`, o que
as regras não permitem. Conferi os três arquivos pela leitura e eles estão corretos.

## Aplicação (02/12, coordenador, commit 1ecca72c8) — STATUS ATUAL: APLICADO
Com a ordem do Eduardo ("Pode usar o unity"), `correcao/item02_aplicar.cs` rodou com a trava, fora do Play: modo `medir` (0 problemas)
e depois `aplicar`. Resultado completo em `correcao/item02_aplicar.txt`:
- **165 objetos apagados:** a rede LN antiga (postes LN fora os 5 dos becos, todos os `Fios_LN_*` e `Ramal_LN_*`), 6 vãos I08c RE×LN,
  5 postes RE colados (0815, 0428, 0493, 0419, 0423) e os vãos deles, 16 postes de luz colados em RE, 55 postes desligados.
- **Os 5 becos ficaram com fio para a RE:** LN_039→RE_0431 (30,3 m), LN_044→RE_0403 (29,9 m), LN_045→RE_0411 (31,4 m);
  LN_041→Poste_RE_0914 (34,8 m)→RE_0446 (25,8 m); LN_043→Poste_RE_0915 (29,1 m)→RE_0404 (6,8 m).
- **2 postes novos** (Poste_RE_0914, Poste_RE_0915) e **8 vãos novos**, incluindo 0415–0433 (33,0 m).
- Vãos do RE_0493 passaram para o RE_0906: ponta BT a 0,026 m e 0,024 m do poste novo.
- Ornamentais colados recortados (−6888 vértices).
- Depois: 868 Poste_RE ativos, 5 PosteEnergia_LN ativos (os becos), 839 vãos em RE_Fiacao. Vila não mexida.
- Cena md5 99c847ef… → db54ee11…; cópia antes em `correcao/antes/`. `obstaculos_pipa.bytes` regerado em seguida
  (1221 postes, 3536 fios) e setores do editor regerados (1084 cenas). Sem Play (teste é do Eduardo).
