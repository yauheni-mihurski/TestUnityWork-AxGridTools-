using UnityEditor;
using UnityEngine;

namespace Editor
{
    [CustomEditor(typeof(Core.Infrastructure.GameLifetimeScope))]
    public class GameLifetimeScopeEditor : UnityEditor.Editor
    {
        private const string SlotSymbolsConfigPath = "Assets/Scripts/Configs/SlotSymbolsConfig.asset";

        public override void OnInspectorGUI()
        {
            var so = serializedObject;
            so.Update();
            var configProp = so.FindProperty("_slotSymbolsConfig");
            if (configProp != null && configProp.objectReferenceValue == null)
            {
                var config = AssetDatabase.LoadAssetAtPath<Core.Configs.SlotSymbolsConfig>(SlotSymbolsConfigPath);
                if (config != null)
                {
                    configProp.objectReferenceValue = config;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (target is UnityEngine.Object obj)
                        EditorUtility.SetDirty(obj);
                }
            }
            DrawDefaultInspector();
        }
    }
}
