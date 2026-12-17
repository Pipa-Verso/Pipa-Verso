# Geração única dos setores da cidade: P05 + P02 + P03 (roteiro, 23/11/2026)

Os setores são gerados **uma vez só**, depois que a fonte `Assets/PipaVerse/Cenas/ReeloCity.unity` recebe as mudanças do P05 e do P02.
Quem roda é quem estiver com a trava na rodada que o coordenador marcar. Nenhum laço pega a trava sozinho.

## Por que uma só
`GeradorCidade.Gerar(null, false)` (`tools/ue/rs/o12f_gerar_cidade.cs`):
- apaga e refaz `Gerado/Cidade` (núcleo e 1.085 cenas `Perto_*`/`Medio_*`), `Gerado/MalhasSetor`, `Gerado/PisosCelula`, `Gerado/ColisorSo` e `Gerado/PlantasCelula`;
- tudo isso sai da fonte, então qualquer mudança feita direto num setor é perdida;
- o P02 e o P05 têm de mudar **a fonte** antes. Duas gerações seguidas custariam o dobro do tempo e da memória.

## O que cada um precisa ter aplicado e gravado na fonte ANTES

| Quem | O que muda na fonte | Script | Precisa da geração? |
|---|---|---|---|
| **P05** (fios × postes) | rede `ReeloCityBairros/RedeEletrica` (4 postes RE voltam ao `.glb` e 38 malhas do O12G voltam; 218 malhas novas em `Cenario/RedeEletrica/P05/`); 9 postes `Vila_Rua/Poste_*` ComCaixa; 33 postes de luz (`Poste_rua_*`, `Poste_0xx`/`NN`, 7 deles saindo do asfalto para a calçada) | `tools/ue/rs/o12l_rs.sh` com `p05_aplicar.cs` (`medir` → `aplicar`) | **Sim** |
| **P02** (pista de concreto) | o `Bairro_Praca/Pista_skate/Skate_deck` religado à malha **original** `Pista_skate.asset#Skate_deck` (localID −5489118152189906676) no MeshFilter **e** no MeshCollider; o furo do bowl no terreno **da fonte** (malha visual `Chao_grama_cidade…` e colisor `Otimizado/ColisaoO12A/4f331792…_5215323628744088916.asset`) | `tools/ue/rs/p02_aplicar.cs`, só a parte da fonte | **Sim**. A geração refaz `Perto_13_1`, `Medio_6_0`, os `PisosCelula` 12_1/12_2/13_1/13_2 e o `ColisorSo` a partir da fonte. A parte do script que mexe direto nos setores fica sem efeito. |
| **P03** (bancos) | nada na cena: código `Scripts/GTA4/Mundo/ColisorDoSetorNoObjeto.cs` (novo) e 1 linha em `InstaladorObjetosRua.cs` | já aplicado | **Não**. O código só precisa estar compilado. A geração mantém os `<nome>_colisor` do núcleo, que é o que ele usa. A prova dele (174 objetos) pode rodar no mesmo Play depois da geração. |

**Aviso do P03 para o P02** (`p02_pista_concreto/AVISO_DO_P03.md`): religar a malha original, **nunca** o `Skate_deck_zf`, porque ele deixa 44% da pista sem piso.

Mudanças que não se cruzam:
- O P02 mexe só na Praça: pista de x 642–689 e z 72–117, terreno embaixo do bowl.
- O P05 não mexe em nada dentro disso. Os postes de luz mais perto da pista são os `Poste_rua_002/003`, em z 134,6, fora da pista.

## Roteiro (uma sessão do editor, sem Play no meio)
0. **Máquina:**
   - não existe `tools/.PARAR_MEMORIA`;
   - RAM livre **≥ 10 GB** (`powershell (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB`);
   - nenhum outro Unity/Blender/Player aberto;
   - disco D: com ≥ 30 GB livres (hoje: **256 GB**).
   - Com o editor acima de 9–10 GB, **reiniciar o Unity antes**. Hoje ele está em 12,6 GB e a vigia marca 12 GB livres.
1. Pegar `tools/.trava_unity` (dono "GERACAO_UNICA P05+P02") e conferir que **nenhuma cena suja** está aberta. O gerador recusa cena suja.
2. **Cópia de antes**, uma só para todos: `ReeloCity.unity` → `tools/pedidos_2026-11-23/p05_postes_fios/antes/ReeloCity_<hora>.unity`, mais `Gerado/Cidade/geracao.json`.
   - Conferir o md5: hoje é **048d6b26…** (igual ao que o P02 anotou).
3. **P02:** `p02_aplicar.cs`, parte da fonte. Conferir o log do P02.
4. **P05:**
   - `bash tools/ue/rs/o12l_rs.sh ../../pedidos_2026-11-23/p05_postes_fios/p05_aplicar.cs medir`, ou o caminho equivalente.
   - Esperado: 42 postes casados, 218 cabos casados, 0 não casados. Os cabos do O12G não estão na lista de deformação; eles só voltam ao `.glb`.
   - Depois, o mesmo com `aplicar`.
   - Esperado: B 4 postes, 38 malhas devolvidas, 38 apagadas; 42 postes movidos; 218 cabos deformados, 0 não casados.
5. **Gravar a fonte uma vez:** `p05_gravar.cs`, que escreve o md5 novo em `p05_postes_fios/gravado.txt`. Esperar o editor compilar e importar, sem ⟳ na barra.
6. **Gerar:** `tools/ue/rs/o12f_gerar_cidade.cs` pelo `tools/rs.sh`, com tempo-limite ≥ 1.800 s.
   - **Tempo:** 20–21 min (19/11: 20,4 min, 1.085 cenas; 15/11: 21 min). Com as cerca de 220 malhas novas do P05, prever até 25 min.
   - **RAM esperada:** a geração de 13/11 (O12F) mediu 14–16 GB privados no Unity.exe e pico de working set de 10,7 GB, partindo de ~9 GB.
   - Com a vigia fechando à força abaixo de 3 GB livres, é preciso ter ≥ 10 GB livres ao começar e nada pesado aberto ao lado.
   - Conferir `tools/vigia_maquina/vigia_maquina.log` a cada minuto durante a geração.
   - **Disco:** `Gerado` ocupa ~1,5 GB e é refeito.
   - Saída esperada: `geracao.json` com "quando" de hoje e `fonteBytes` igual ao tamanho novo da fonte.
7. **Soltar a trava** e avisar a fila. Os Plays de prova, por setores e um agente por vez, seguem a fila normal:
   - **P05**:
     - censo depois, no disco: `python cena_setores.py && python censo_re.py && python medir_superficie.py && python passa_poste.py` (mais `plano.py` como régua);
     - meta: 0 pontas a mais de 5 cm, 0 cabos colados, 0 poste de luz no asfalto;
     - depois, Play por setores com save de teste e fotos de perto e na altura do jogador.
   - **P02:** no disco, `Perto_13_1` com o Skate_deck com malha e o `PisosCelula` com o furo; depois, fotos e raios no Play.
   - **P03:** rodada dos 174 objetos (`rodada_174.sh`).

## Se algo der errado
- **Geração falhou ou o editor caiu:** a fonte já está gravada. Basta gerar de novo. Os setores velhos foram apagados pelo gerador, então o Play da cidade fica sem setores até gerar.
- **Desfazer tudo:**
  1. devolver a `ReeloCity.unity` da cópia do passo 2;
  2. apagar `Cenario/RedeEletrica/P05/`;
  3. recuperar as 38 malhas de `LowPoly_Predios/Fios` pelo git (`git checkout -- PipaVerse-Unity63/Assets/PipaVerse/Cenario/LowPoly_Predios/Fios`) e o que o P02 mudou (cópias dele em `p02_pista_concreto/antes/`);
  4. gerar de novo.
