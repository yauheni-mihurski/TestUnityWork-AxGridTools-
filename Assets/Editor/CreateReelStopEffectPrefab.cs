#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Editor
{
    public static class CreateReelStopEffectPrefab
    {
        private const string PrefabPath = "Assets/TASK3/ReelStopEffect.prefab";

        [MenuItem("Tools/Slot/Create Reel Stop Effect Prefab")]
        public static void Create()
        {
            var go = new GameObject("ReelStopEffect");
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(162f, 180f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(40f, 90f);
            main.startSize = new ParticleSystem.MinMaxCurve(45f, 99f);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24, 32) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1f, 1f, 1f);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.9f, 1f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            if (!AssetDatabase.IsValidFolder("Assets/TASK3"))
                AssetDatabase.CreateFolder("Assets", "TASK3");
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.Refresh();
            Debug.Log($"Reel Stop Effect prefab created: {PrefabPath}. Assign it to GameLifetimeScope → Reel Stop Effect Prefab.");
        }
    }
}
#endif
