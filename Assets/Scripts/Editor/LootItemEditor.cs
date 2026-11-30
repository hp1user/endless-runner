using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LootItem))]
public class LootItemEditor : UnityEditor.Editor
{
    SerializedProperty typeProp;
    SerializedProperty amountProp;
    SerializedProperty ammoCategoryProp;
    SerializedProperty specificWeaponIDProp;
    SerializedProperty worldMoveSpeedProp;
    SerializedProperty visualModelProp;
    SerializedProperty rotateSpeedProp;
    SerializedProperty bobbingSpeedProp;
    SerializedProperty bobbingHeightProp;
    SerializedProperty customPickupSoundProp;

    private void OnEnable()
    {
        typeProp = serializedObject.FindProperty("type");
        amountProp = serializedObject.FindProperty("amount");
        ammoCategoryProp = serializedObject.FindProperty("ammoCategory");
        specificWeaponIDProp = serializedObject.FindProperty("specificWeaponID");
        worldMoveSpeedProp = serializedObject.FindProperty("worldMoveSpeed");
        visualModelProp = serializedObject.FindProperty("visualModel");
        rotateSpeedProp = serializedObject.FindProperty("rotateSpeed");
        bobbingSpeedProp = serializedObject.FindProperty("bobbingSpeed");
        bobbingHeightProp = serializedObject.FindProperty("bobbingHeight");
        customPickupSoundProp = serializedObject.FindProperty("customPickupSound");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Loot Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(typeProp);

        LootItem.LootType currentType = (LootItem.LootType)typeProp.enumValueIndex;

        switch (currentType)
        {
            case LootItem.LootType.Health:
            case LootItem.LootType.Armor:
                EditorGUILayout.PropertyField(amountProp, new GUIContent("Amount to Heal/Restore"));
                break;
            case LootItem.LootType.Ammo:
                EditorGUILayout.PropertyField(amountProp, new GUIContent("Ammo Count"));
                EditorGUILayout.PropertyField(ammoCategoryProp, new GUIContent("Ammo Category"));
                break;
            case LootItem.LootType.Weapon:
                EditorGUILayout.PropertyField(specificWeaponIDProp, new GUIContent("Specific Weapon ID"));
                break;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Movement", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(worldMoveSpeedProp);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Visual Animation & Sizing", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(visualModelProp);
        EditorGUILayout.PropertyField(rotateSpeedProp);
        EditorGUILayout.PropertyField(bobbingSpeedProp);
        EditorGUILayout.PropertyField(bobbingHeightProp);

        LootItem lootItem = (LootItem)target;
        Transform visual = lootItem.visualModel != null ? lootItem.visualModel : (lootItem.transform.childCount > 0 ? lootItem.transform.GetChild(0) : null);
        if (visual != null)
        {
            EditorGUI.BeginChangeCheck();
            Vector3 newScale = EditorGUILayout.Vector3Field("Visual Model Scale", visual.localScale);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(visual, "Change Loot Visual Scale");
                visual.localScale = newScale;
                EditorUtility.SetDirty(visual);
                if (PrefabUtility.IsPartOfAnyPrefab(visual))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
                }
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Audio SFX", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(customPickupSoundProp, new GUIContent("Custom Pickup Sound", "Overrides the default AudioDatabase pickup sound for this item"));

        serializedObject.ApplyModifiedProperties();
    }
}