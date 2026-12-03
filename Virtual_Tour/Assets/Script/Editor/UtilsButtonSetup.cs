using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

static class UtilsButtonSetup
{
    const string k_TemplateName = "ToggleMarkerRefButton";
    const string k_ScanName = "scan_etage_4";
    const string k_ScanMeshButtonName = "ToggleScanMeshButton";
    const string k_SimulateButtonName = "SimulateRouteButton";

    [MenuItem("Virtual Tour/Creer le bouton Display Scan Mesh")]
    static void CreateScanMeshButton()
    {
        var so = CreateButton<ScanMeshToggle>(k_ScanMeshButtonName, "Display Scan Mesh", k_TemplateName, out var scan);
        if (so == null)
            return;

        so.FindProperty("m_Target").objectReferenceValue = scan;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Virtual Tour/Creer le bouton Simuler")]
    static void CreateSimulateButton()
    {
        var so = CreateButton<RouteSimulator>(k_SimulateButtonName, "Simuler", k_ScanMeshButtonName, out var scan);
        if (so == null)
            return;

        so.FindProperty("m_Guide").objectReferenceValue = Object.FindAnyObjectByType<EmplacementGuide>(FindObjectsInactive.Include);
        so.FindProperty("m_Scan").objectReferenceValue = scan;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static SerializedObject CreateButton<T>(string buttonName, string text, string after, out GameObject scan) where T : MonoBehaviour
    {
        scan = null;

        var template = FindInScene(k_TemplateName);
        if (template == null)
        {
            Debug.LogError($"[Setup] Bouton \"{k_TemplateName}\" introuvable dans la scene ouverte.");
            return null;
        }

        var scanTransform = FindInScene(k_ScanName);
        if (scanTransform == null)
        {
            Debug.LogError($"[Setup] Objet \"{k_ScanName}\" introuvable dans la scene ouverte.");
            return null;
        }

        scan = scanTransform.gameObject;

        var parent = template.parent;
        var existing = parent.Find(buttonName);
        if (existing != null)
            Undo.DestroyObjectImmediate(existing.gameObject);

        var previous = parent.Find(after);
        if (previous == null)
            previous = template;

        var go = Object.Instantiate(template.gameObject, parent, false);
        go.name = buttonName;
        go.transform.SetSiblingIndex(previous.GetSiblingIndex() + 1);
        Undo.RegisterCreatedObjectUndo(go, $"Creer le bouton {text}");

        go.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();

        var label = go.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = text;

        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);

        return new SerializedObject(go.AddComponent<T>());
    }

    static Transform FindInScene(string name)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (transform.name == name && transform.gameObject.scene.IsValid())
                return transform;
        }

        return null;
    }
}
