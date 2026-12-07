using System.Linq;
using UnityEditor;
using UnityEngine;

// Xbox D-pad'i eski girdi sisteminde ayrı eksenlerdir (6. ve 7.), tarayıcıda ise 12-15. düğmeler. Horizontal/Vertical adıyla eklenince
// menüler (StandaloneInputModule) ve oyun içi yürüme-tırmanma D-pad'i de okur.
// Eksenler ProjectSettings/InputManager.asset içinde durur; Unity açıkken dosyanın eski hâli
// üstüne yazılırsa bu betik derlemeden sonra eksikleri yeniden ekler.
[InitializeOnLoad]
static class InputAxesSetup
{
    static InputAxesSetup() => EditorApplication.delayCall += Ensure;

    static void Ensure()
    {
        Object manager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset").FirstOrDefault();
        if (!manager)
            return;
        SerializedObject so = new SerializedObject(manager);
        SerializedProperty axes = so.FindProperty("m_Axes");
        bool changed = Ensure(axes, "Horizontal", 5) | Ensure(axes, "Vertical", 6) // D-pad: sağ +1, yukarı +1
            // Tarayıcıda (WebGL) D-pad eksen değil, standart düzende 12-15. düğmelerdir
            | EnsureButtons(axes, "Horizontal", "joystick button 14", "joystick button 15")
            | EnsureButtons(axes, "Vertical", "joystick button 13", "joystick button 12");
        if (!changed)
            return;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("InputAxesSetup: D-pad eksenleri InputManager'a eklendi.");
    }

    const int JoystickAxis = 2, KeyOrButton = 0;

    static bool EnsureButtons(SerializedProperty axes, string name, string negative, string positive)
    {
        for (int i = 0; i < axes.arraySize; i++)
        {
            SerializedProperty a = axes.GetArrayElementAtIndex(i);
            if (a.FindPropertyRelative("m_Name").stringValue == name &&
                a.FindPropertyRelative("type").intValue == KeyOrButton &&
                a.FindPropertyRelative("positiveButton").stringValue == positive)
                return false;
        }

        axes.arraySize++;
        SerializedProperty e = axes.GetArrayElementAtIndex(axes.arraySize - 1);
        e.FindPropertyRelative("m_Name").stringValue = name;
        foreach (string field in new[] { "descriptiveName", "descriptiveNegativeName", "altNegativeButton", "altPositiveButton" })
            e.FindPropertyRelative(field).stringValue = "";
        e.FindPropertyRelative("negativeButton").stringValue = negative;
        e.FindPropertyRelative("positiveButton").stringValue = positive;
        e.FindPropertyRelative("gravity").floatValue = 1000f;
        e.FindPropertyRelative("dead").floatValue = 0.001f;
        e.FindPropertyRelative("sensitivity").floatValue = 1000f;
        e.FindPropertyRelative("snap").boolValue = true;
        e.FindPropertyRelative("invert").boolValue = false;
        e.FindPropertyRelative("type").intValue = KeyOrButton;
        e.FindPropertyRelative("axis").intValue = 0;
        e.FindPropertyRelative("joyNum").intValue = 0;
        return true;
    }

    static bool Ensure(SerializedProperty axes, string name, int axis)
    {
        for (int i = 0; i < axes.arraySize; i++)
        {
            SerializedProperty a = axes.GetArrayElementAtIndex(i);
            if (a.FindPropertyRelative("m_Name").stringValue == name &&
                a.FindPropertyRelative("type").intValue == JoystickAxis &&
                a.FindPropertyRelative("axis").intValue == axis)
                return false;
        }

        axes.arraySize++;
        SerializedProperty e = axes.GetArrayElementAtIndex(axes.arraySize - 1);
        e.FindPropertyRelative("m_Name").stringValue = name;
        foreach (string field in new[] { "descriptiveName", "descriptiveNegativeName", "negativeButton", "positiveButton", "altNegativeButton", "altPositiveButton" })
            e.FindPropertyRelative(field).stringValue = "";
        e.FindPropertyRelative("gravity").floatValue = 0f;
        e.FindPropertyRelative("dead").floatValue = 0.19f;
        e.FindPropertyRelative("sensitivity").floatValue = 1f;
        e.FindPropertyRelative("snap").boolValue = false;
        e.FindPropertyRelative("invert").boolValue = false;
        e.FindPropertyRelative("type").intValue = JoystickAxis;
        e.FindPropertyRelative("axis").intValue = axis;
        e.FindPropertyRelative("joyNum").intValue = 0;
        return true;
    }
}
