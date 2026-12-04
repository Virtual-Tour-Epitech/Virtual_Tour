using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

static class LocationSearchSetup
{
    const string k_UndoName = "Creer l'UI de recherche";
    const string k_SafeAreaName = "SafeAreaContainer";
    const string k_SearchBarName = "SearchBar";
    const string k_ModalName = "RouteModal";
    const string k_FloatingName = "FloatingButtons";
    const float k_Margin = 40f;
    const float k_RowHeight = 130f;
    const float k_FontSize = 46f;

    static readonly string[] k_KeptButtons = { "ToggleScanMeshButton", "SimulateRouteButton" };
    static readonly string[] k_Obsolete = { "CanvasContainer", "Crosshair", k_SearchBarName, k_ModalName, k_FloatingName };
    static readonly Color k_White = Color.white;
    static readonly Color k_Text = new(0.13f, 0.13f, 0.13f, 1f);
    static readonly Color k_Hint = new(0.45f, 0.45f, 0.45f, 1f);
    static readonly Color k_Border = new(0.75f, 0.75f, 0.75f, 1f);

    [MenuItem("Virtual Tour/Creer l'UI de recherche")]
    static void Create()
    {
        var safeArea = FindInScene(k_SafeAreaName);
        if (safeArea == null)
        {
            Debug.LogError($"[Setup] \"{k_SafeAreaName}\" introuvable dans la scene ouverte.");
            return;
        }

        var kept = new Transform[k_KeptButtons.Length];
        for (var i = 0; i < kept.Length; i++)
        {
            kept[i] = FindInScene(k_KeptButtons[i]);
            if (kept[i] == null)
            {
                Debug.LogError($"[Setup] Bouton \"{k_KeptButtons[i]}\" introuvable dans la scene ouverte.");
                return;
            }

            Undo.SetTransformParent(kept[i], safeArea, k_UndoName);
        }

        foreach (var name in k_Obsolete)
        {
            var obsolete = FindInScene(name);
            if (obsolete != null)
                Undo.DestroyObjectImmediate(obsolete.gameObject);
        }

        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) > 0)
            {
                Undo.RegisterCompleteObjectUndo(transform.gameObject, k_UndoName);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
            }
        }

        var searchBar = CreateButton(k_SearchBarName, safeArea, k_White, "Rechercher", k_Hint);
        var searchRect = (RectTransform)searchBar.transform;
        searchRect.anchorMin = new Vector2(0f, 1f);
        searchRect.anchorMax = Vector2.one;
        searchRect.pivot = new Vector2(0.5f, 1f);
        searchRect.offsetMin = new Vector2(k_Margin, -k_Margin - k_RowHeight);
        searchRect.offsetMax = new Vector2(-k_Margin, -k_Margin);

        var floating = CreateRect(k_FloatingName, safeArea);
        floating.anchorMin = new Vector2(1f, 0f);
        floating.anchorMax = new Vector2(1f, 0f);
        floating.pivot = new Vector2(1f, 0f);
        floating.anchoredPosition = new Vector2(-k_Margin, k_Margin);
        var floatingLayout = floating.gameObject.AddComponent<VerticalLayoutGroup>();
        floatingLayout.spacing = 30f;
        floatingLayout.childAlignment = TextAnchor.LowerRight;
        floatingLayout.childControlWidth = false;
        floatingLayout.childControlHeight = false;
        floatingLayout.childForceExpandWidth = false;
        floatingLayout.childForceExpandHeight = false;
        floating.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        foreach (var button in kept)
        {
            Undo.SetTransformParent(button, floating, k_UndoName);
            Undo.RecordObject(button, k_UndoName);
            ((RectTransform)button).sizeDelta = new Vector2(320f, 110f);
        }

        var modal = CreateRect(k_ModalName, safeArea);
        modal.anchorMin = Vector2.zero;
        modal.anchorMax = Vector2.one;
        modal.offsetMin = Vector2.zero;
        modal.offsetMax = Vector2.zero;
        modal.gameObject.AddComponent<Image>().color = k_White;
        var modalLayout = modal.gameObject.AddComponent<VerticalLayoutGroup>();
        modalLayout.padding = new RectOffset((int)k_Margin, (int)k_Margin, (int)k_Margin, (int)k_Margin);
        modalLayout.spacing = 24f;
        modalLayout.childControlWidth = true;
        modalLayout.childControlHeight = true;
        modalLayout.childForceExpandWidth = true;
        modalLayout.childForceExpandHeight = false;

        var inputs = CreateRect("Inputs", modal);
        var inputsLayout = inputs.gameObject.AddComponent<HorizontalLayoutGroup>();
        inputsLayout.spacing = 24f;
        inputsLayout.childAlignment = TextAnchor.MiddleCenter;
        inputsLayout.childControlWidth = true;
        inputsLayout.childControlHeight = true;
        inputsLayout.childForceExpandWidth = false;
        inputsLayout.childForceExpandHeight = false;

        var closeButton = CreateIconButton("BackButton", inputs, "<");

        var fields = CreateRect("Fields", inputs);
        fields.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var fieldsLayout = fields.gameObject.AddComponent<VerticalLayoutGroup>();
        fieldsLayout.spacing = 24f;
        fieldsLayout.childControlWidth = true;
        fieldsLayout.childControlHeight = true;
        fieldsLayout.childForceExpandWidth = true;
        fieldsLayout.childForceExpandHeight = false;

        var startField = CreateField("StartField", fields);
        var endField = CreateField("EndField", fields);

        var swapButton = CreateIconButton("SwapButton", inputs, "↑↓");

        var list = CreateRect("List", modal);
        var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        listLayout.spacing = 12f;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        var itemTemplate = CreateButton("ItemTemplate", list, k_White, "Emplacement", k_Text);
        SetHeight(itemTemplate.transform, k_RowHeight);
        itemTemplate.gameObject.SetActive(false);

        modal.gameObject.SetActive(false);

        var so = new SerializedObject(searchBar.gameObject.AddComponent<LocationSearch>());
        so.FindProperty("m_SearchBar").objectReferenceValue = searchBar;
        so.FindProperty("m_Modal").objectReferenceValue = modal.gameObject;
        so.FindProperty("m_CloseButton").objectReferenceValue = closeButton;
        so.FindProperty("m_SwapButton").objectReferenceValue = swapButton;
        so.FindProperty("m_StartField").objectReferenceValue = startField;
        so.FindProperty("m_EndField").objectReferenceValue = endField;
        so.FindProperty("m_ItemTemplate").objectReferenceValue = itemTemplate;
        so.FindProperty("m_Guide").objectReferenceValue = Object.FindAnyObjectByType<EmplacementGuide>(FindObjectsInactive.Include);
        so.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = searchBar.gameObject;
        EditorSceneManager.MarkSceneDirty(searchBar.gameObject.scene);
    }

    static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, k_UndoName);

        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);

        return rect;
    }

    static Button CreateButton(string name, Transform parent, Color background, string text, Color textColor)
    {
        var rect = CreateRect(name, parent);

        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = background;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        CreateText("Text (TMP)", rect, text, textColor);

        return button;
    }

    static Button CreateField(string name, Transform parent)
    {
        var field = CreateButton(name, parent, k_White, string.Empty, k_Text);
        SetHeight(field.transform, k_RowHeight);

        var outline = field.gameObject.AddComponent<Outline>();
        outline.effectColor = k_Border;
        outline.effectDistance = new Vector2(3f, -3f);

        return field;
    }

    static Button CreateIconButton(string name, Transform parent, string icon)
    {
        var button = CreateButton(name, parent, k_White, icon, k_Text);
        var layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 100f;
        layout.preferredHeight = 100f;

        var label = button.GetComponentInChildren<TMP_Text>();
        ((RectTransform)label.transform).offsetMin = Vector2.zero;
        ((RectTransform)label.transform).offsetMax = Vector2.zero;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = k_FontSize * 1.4f;

        return button;
    }

    static TextMeshProUGUI CreateText(string name, Transform parent, string text, Color color)
    {
        var rect = CreateRect(name, parent);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(k_Margin, 0f);
        rect.offsetMax = new Vector2(-k_Margin, 0f);

        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
        label.fontSize = k_FontSize;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        return label;
    }

    static void SetHeight(Transform target, float height)
    {
        target.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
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
