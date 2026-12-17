# Névoa mais forte (Eduardo 06/12: "tu não ligou a neblina" → escolheu "névoa mais forte")
- Base da névoa vem da cena ReeloCity.unity (RenderSettings): Linear, início 200 m, fim 650 m. ClimaHorario e Horizonte
  multiplicam/limitam essa base por hora e perfil. Editor e build têm os mesmos valores (conferido na cópia PipaVerse-Web).
- Mudança: m_LinearFogStart 200 → 90 e m_LinearFogEnd 650 → 450 (dado da cena, sem código).
- Aplicar DEPOIS que os agentes de postes e calçadas soltarem a trava (eles gravam a mesma cena), com mkdir tools/.trava_unity,
  por edição de texto das 2 linhas do cabeçalho; depois regerar setores uma vez e compilar.
