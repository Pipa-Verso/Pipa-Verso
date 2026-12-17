# Arquivos mudados em PipaVerse-Unity63 pela sessão pipa-verse-db (11/11/2026)

Tarefas: pipa quadrada (3 varetas) como única pipa comum + rabiola em todas + sorteio nos NPCs; réu (resgatar pipa do fio, volta rasgada);
perseguição da pipa caída (moradores e cães) + cães atrás do jogador (a pé às vezes; bike/skate sempre, ~50 m). Planador intocado.

## ADICIONADOS (Assets/PipaVerse/…)
- Scripts/JogoReu.cs, Scripts/ReuFisica.cs, Scripts/ReuPipa.cs, Scripts/PedraReu.cs
- Scripts/Perseguicao/ (pasta nova): AjustesPerseguicao.cs, JogoPerseguicao.cs, CorredorPipa.cs, CaoAtras.cs, PerseguicaoPipas.cs, CaesAtrasDoJogador.cs
- Resources/reu_config.json, Resources/pose_reu_pegar.json, pose_reu_girar.json, pose_reu_arremessar.json, pose_reu_puxar.json
- Resources/Reu/reu_pedra.prefab, Resources/Reu/reu_meada.prefab (otimiza_glb_resources, 12/11 00h) + malhas/materiais _compr;
  os .glb foram MOVIDOS para Assets/PipaVerse/FonteGlb/Reu/ (corrigidos: só 1 cena — com 4 cenas o glTFast não importava)
- Resources/perseguicao_pipa.json
- Resources/PipaRealista/Pipa_quadrada_fina_LOD0/1/2.glb, _Montagem.glb; Pipa_quadrada_grossa_LOD0/1/2.glb, _Montagem.glb; Pipa_quadrada_Rasgada.glb
- Resources/PipaRealista/mat/Pipa_seda_quadrada.mat, Pipa_seda_rasgada_quadrada.mat; Impermeavel/mat/Pipa_plastico_quadrada.mat, Pipa_tecido_quadrada.mat (+ texturas)
- Resources/PipaRealista/cenario_ajustes.json
- Resources/PipasModelos/npc_distribuicao.json
- PipasModelos/FonteGlb, tex, mat: as 24 pipas-modelo reexportadas (16 quadradas corrigidas + 8 personalizadas com rabiola); catálogo de 44

- 12/11 ~01h15 — animações APROVADAS da perseguição (Animacoes/Blender/perseguicao_APROVADA_2026-11-12.blend):
  - Animacoes/Animais/Cao_cur_galope_8ms.anim, Cao_germanshepherd_galope_8ms.anim, Cao_pug_galope_8ms.anim, Cao_chihuahua_galope_8ms.anim
  - Animacoes/Animais/Cao_cur_pipa_boca_latindo.anim
  - Animacoes/Genies/genies_morador_correr_pipa.fbx → Resources/AnimacoesJogadorGenies/morador_correr_pipa.anim
  - Editor/ImportarClipesGenies.cs

## ALTERADOS
- 12/11 ~01h15: Animacoes/Animais/Cao_cur/germanshepherd/pug/chihuahua .controller (estados Galope8 e GalopePipa);
  Scripts/Perseguicao/CaoAtras.cs, CorredorPipa.cs, PerseguicaoPipas.cs, AjustesPerseguicao.cs + Resources/perseguicao_pipa.json
  (galopes, bocaPipa, maoPipaCima/Costas). Compilou com 0 error CS.
- Scripts/PipaRealista.cs (PADRAO = "quadrada_fina", Formatos = {"quadrada"})
- Scripts/PipasModelos.cs (ParaNpc/SortearNpc/AplicarNpc/TingirVela — sorteio v2: quadrada predominante, personalizadas raras)
- Scripts/Demo/Missao.cs, Scripts/JogoCapitulo2Desafio.cs (missão 2.2 só com a quadrada), Scripts/Rival.cs, Scripts/Pipa.cs (CorVelaRef)
- Scripts/PipaDecorativa.cs (rabiola das pipas de cenário só até o espaço livre; vizinhas cruzadas 2 cm à frente)
- Scripts/Perseguicao/CorredorPipa.cs, PerseguicaoPipas.cs, CaesAtrasDoJogador.cs, AjustesPerseguicao.cs + Resources/perseguicao_pipa.json
  (12/11 ~00h, depois do teste em Play: pedestre do NavMesh pode correr atrás da pipa; encostou no ladrão → ele larga a pipa e briga;
  cão desiste aos 50 m, 25 s ou 45 m atrás do jogador)
- Cenas/ReeloCity.unity: SÓ m_LocalPosition de 15 Transforms do painel da Reelo Pipas (pai Pipas_Realistas), em quincôncio
- Resources/PipasModelos/catalogo.json e prefabs das 24 pipas (mesmo nome)

## APAGADOS (cópias em tools/pipas_3varetas/1B/apagados e apagados2)
- Resources/PipaRealista: Pipa_LOD0/1/2.glb, Pipa_classica_fina_Montagem.glb, Pipa_classica_grossa_LOD0/1/2 + _Montagem.glb,
  Pipa_comprida_fina/grossa_LOD0/1/2 + _Montagem.glb, Pipa_raia_fina/grossa_LOD0/1/2 + _Montagem.glb, Pipa_Rasgada.prefab,
  mat/Pipa_seda_rasgada.mat, tex/papel_PipaC_rasgada_cor.png,
  Impermeavel/mat/Pipa_plastico_comprida.mat, Pipa_tecido_comprida.mat, Pipa_plastico_raia.mat, Pipa_tecido_raia.mat (+ 8 texturas cor/normal)
- Otimizado/Pipa_Rasgada/ (Armacao_0/1, Papel_2, Rabiola_3..6 .asset e 6 .mat)
- PipasModelos: Losango_arco_iris, Losango_chevron, Losango_degrade, Losango_listrado, Losango_quatro (glb LOD0/1/2, mat, tex cor/normal, prefab)

## Ficou (de propósito)
- Planador: Resources/pipa_planador.json, mat/Pipa_seda.mat, Impermeavel/mat/Pipa_*_classica.mat — intocados.

Compilou com 0 error CS. Cena com 0 blocos `--- !u!115`.
