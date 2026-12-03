using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ScanMeshToggle : MonoBehaviour
{
    [SerializeField]
    GameObject m_Target;

    void Awake()
    {
        if (m_Target == null)
            Debug.LogError("[ScanMeshToggle] Aucun scan assigne dans Target.", this);

        GetComponent<Button>().onClick.AddListener(Toggle);
    }

    public void Toggle()
    {
        if (m_Target == null)
            return;

        var renderers = m_Target.GetComponentsInChildren<MeshRenderer>(true);

        if (renderers.Length == 0)
            return;

        var visible = !renderers[0].enabled;

        foreach (var meshRenderer in renderers)
            meshRenderer.enabled = visible;
    }
}
