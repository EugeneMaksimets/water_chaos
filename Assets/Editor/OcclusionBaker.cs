using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WaterChaos.EditorTools
{
    /// <summary>
    /// Bakes occlusion culling for the game scene, so what is hidden behind house walls is not drawn.
    /// Occluders are the objects marked Occluder Static (the house shells). Bake again after moving or adding buildings.
    /// Menu: Water Chaos/Bake Occlusion. Batch mode: -executeMethod WaterChaos.EditorTools.OcclusionBaker.Bake
    /// </summary>
    public static class OcclusionBaker
    {
        private const string ScenePath = "Assets/WaterChaos/Scenes/WaterChaos_MiniVillage.unity";

        [MenuItem("Water Chaos/Bake Occlusion")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            bool baked = StaticOcclusionCulling.Compute();
            if (baked)
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"Occlusion bake {(baked ? "finished" : "FAILED")}: {ScenePath}");
            if (Application.isBatchMode)
                EditorApplication.Exit(baked ? 0 : 1);
        }
    }
}
