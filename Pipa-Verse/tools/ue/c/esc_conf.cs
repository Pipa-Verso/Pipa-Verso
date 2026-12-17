int off=0; foreach (var c in UnityEngine.GameObject.Find("Colisao").GetComponentsInChildren<UnityEngine.BoxCollider>(true)) if(!c.enabled && c.name.StartsWith("Cuboid_14")) off++;
return "playing=" + UnityEditor.EditorApplication.isPlaying + " desligados_14xx=" + off + " cena_suja=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
