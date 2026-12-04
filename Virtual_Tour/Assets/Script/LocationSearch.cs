using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LocationSearch : MonoBehaviour
{
    [SerializeField]
    Button m_SearchBar;

    [SerializeField]
    GameObject m_Modal;

    [SerializeField]
    Button m_CloseButton;

    [SerializeField]
    Button m_SwapButton;

    [SerializeField]
    Button m_StartField;

    [SerializeField]
    Button m_EndField;

    [SerializeField]
    Button m_ItemTemplate;

    [SerializeField]
    EmplacementGuide m_Guide;

    [SerializeField]
    EmplacementGuide.Emplacement m_DefaultStart = EmplacementGuide.Emplacement.Ritchie;

    [SerializeField]
    string m_Placeholder = "Rechercher";

    [SerializeField]
    string m_StartPlaceholder = "Votre départ";

    [SerializeField]
    string m_EndPlaceholder = "Votre destination";

    [SerializeField]
    Color m_TextColor = new(0.13f, 0.13f, 0.13f, 1f);

    [SerializeField]
    Color m_PlaceholderColor = new(0.45f, 0.45f, 0.45f, 1f);

    [SerializeField]
    Color m_ActiveFieldColor = new(0.91f, 0.95f, 1f, 1f);

    [SerializeField]
    Color m_IdleFieldColor = Color.white;

    EmplacementGuide.Emplacement? m_Start;
    EmplacementGuide.Emplacement? m_End;
    bool m_EditingEnd;

    void Awake()
    {
        if (m_Guide == null)
            m_Guide = FindAnyObjectByType<EmplacementGuide>(FindObjectsInactive.Include);

        if (m_SearchBar == null || m_Modal == null || m_CloseButton == null || m_SwapButton == null ||
            m_StartField == null || m_EndField == null || m_ItemTemplate == null || m_Guide == null)
        {
            Debug.LogError("[LocationSearch] References d'UI ou EmplacementGuide manquants : la recherche est desactivee.", this);
            return;
        }

        m_SearchBar.onClick.AddListener(Open);
        m_CloseButton.onClick.AddListener(Close);
        m_SwapButton.onClick.AddListener(Swap);
        m_StartField.onClick.AddListener(() => Edit(false));
        m_EndField.onClick.AddListener(() => Edit(true));

        foreach (EmplacementGuide.Emplacement emplacement in Enum.GetValues(typeof(EmplacementGuide.Emplacement)))
        {
            var item = Instantiate(m_ItemTemplate, m_ItemTemplate.transform.parent);
            item.gameObject.SetActive(true);
            SetText(item, DisplayName(emplacement), m_TextColor);
            item.onClick.AddListener(() => Pick(emplacement));
        }

        m_Start = m_DefaultStart;
        m_Modal.SetActive(false);
        Refresh();
    }

    void Open()
    {
        m_EditingEnd = m_Start != null;
        m_Modal.SetActive(true);
        Refresh();
    }

    void Close()
    {
        m_Modal.SetActive(false);
    }

    void Edit(bool end)
    {
        m_EditingEnd = end;
        Refresh();
    }

    void Pick(EmplacementGuide.Emplacement emplacement)
    {
        if (m_EditingEnd)
            m_End = emplacement;
        else
            m_Start = emplacement;

        if (m_Start != null && m_End != null)
        {
            Close();
            Apply();
        }
        else
        {
            m_EditingEnd = m_Start != null;
        }

        Refresh();
    }

    void Swap()
    {
        (m_Start, m_End) = (m_End, m_Start);

        if (m_Start != null && m_End != null)
            Apply();

        Refresh();
    }

    void Apply()
    {
        if (m_Start == m_End)
            m_Guide.Clear();
        else
            m_Guide.SetRoute(m_Start.Value, m_End.Value);
    }

    void Refresh()
    {
        SetField(m_StartField, m_Start, m_StartPlaceholder);
        SetField(m_EndField, m_End, m_EndPlaceholder);

        var hasRoute = m_Start != null && m_End != null;
        SetText(m_SearchBar, hasRoute ? $"{DisplayName(m_Start.Value)} → {DisplayName(m_End.Value)}" : m_Placeholder, hasRoute ? m_TextColor : m_PlaceholderColor);

        m_StartField.targetGraphic.color = m_EditingEnd ? m_IdleFieldColor : m_ActiveFieldColor;
        m_EndField.targetGraphic.color = m_EditingEnd ? m_ActiveFieldColor : m_IdleFieldColor;
    }

    void SetField(Button field, EmplacementGuide.Emplacement? emplacement, string placeholder)
    {
        if (emplacement != null)
            SetText(field, DisplayName(emplacement.Value), m_TextColor);
        else
            SetText(field, placeholder, m_PlaceholderColor);
    }

    static string DisplayName(EmplacementGuide.Emplacement emplacement)
    {
        return Regex.Replace(emplacement.ToString(), "(?<=[a-z])(?=[A-Z])", " ");
    }

    static void SetText(Button button, string text, Color color)
    {
        var label = button.GetComponentInChildren<TMP_Text>(true);

        if (label == null)
            return;

        label.text = text;
        label.color = color;
    }
}
