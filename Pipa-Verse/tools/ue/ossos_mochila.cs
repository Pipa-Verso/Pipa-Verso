var g = UnityEngine.Resources.Load<UnityEngine.GameObject>("MochilasGenies/mochila_azul_laranja");
var raizJ = UnityEngine.GameObject.Find("roupa_genies_mochila_azul_laranja").transform.parent;
var nomes = new System.Collections.Generic.HashSet<string>(); foreach (var t in raizJ.GetComponentsInChildren<UnityEngine.Transform>(true)) nomes.Add(t.name);
var smr = g.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)[3];
var sb = new System.Text.StringBuilder("sem par: ");
var usados = new System.Collections.Generic.HashSet<int>();
var bw = smr.sharedMesh.GetAllBoneWeights(); foreach (var w in bw) if (w.weight > 0) usados.Add(w.boneIndex);
for (int i = 0; i < smr.bones.Length; i++) if (smr.bones[i] != null && !nomes.Contains(smr.bones[i].name)) sb.Append(smr.bones[i].name + (usados.Contains(i) ? "(USADO)" : "") + ", ");
return sb.ToString();
