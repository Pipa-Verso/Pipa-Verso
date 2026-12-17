UnityEditor.AssetDatabase.Refresh();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "cena=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " mao=" + (UnityEngine.GameObject.Find("EscadasMao") != null) + " mureta1111=" + (UnityEngine.GameObject.Find("Colisao/Cuboid_1111") != null);
