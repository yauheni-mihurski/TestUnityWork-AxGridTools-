#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// При первом открытии проекта или по меню добавляет слой "Effects" в Project Settings, если его ещё нет.
    /// Нужен для отрисовки 3D-эффектов (CFXR) поверх UI в SlotBootstrap.
    /// </summary>
    public static class EnsureEffectsLayer
    {
        private const string EffectsLayerName = "Effects";
        private const int EffectsLayerIndex = 6;

        [MenuItem("Tools/Slot/Ensure Effects Layer")]
        public static void EnsureLayer()
        {
            if (LayerMask.NameToLayer(EffectsLayerName) >= 0)
            {
                Debug.Log($"Layer '{EffectsLayerName}' already exists.");
                return;
            }

            var tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            if (layers == null || EffectsLayerIndex >= layers.arraySize)
            {
                Debug.LogWarning("Could not find layers in TagManager.");
                return;
            }

            var layerEntry = layers.GetArrayElementAtIndex(EffectsLayerIndex);
            if (layerEntry != null && string.IsNullOrEmpty(layerEntry.stringValue))
            {
                layerEntry.stringValue = EffectsLayerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log($"Layer '{EffectsLayerName}' added at index {EffectsLayerIndex}. Restart Unity or recompile if needed.");
            }
            else
            {
                for (int i = 6; i < layers.arraySize; i++)
                {
                    var el = layers.GetArrayElementAtIndex(i);
                    if (el != null && string.IsNullOrEmpty(el.stringValue))
                    {
                        el.stringValue = EffectsLayerName;
                        tagManager.ApplyModifiedPropertiesWithoutUndo();
                        AssetDatabase.SaveAssets();
                        Debug.Log($"Layer '{EffectsLayerName}' added at index {i}.");
                        return;
                    }
                }
                Debug.LogWarning($"No empty layer slot found. Add '{EffectsLayerName}' manually in Edit → Project Settings → Tags and Layers.");
            }
        }
    }
}
#endif
