using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class RouteSimulator : MonoBehaviour
{
    [SerializeField]
    EmplacementGuide m_Guide;

    [SerializeField]
    GameObject m_Scan;

    [SerializeField]
    float m_Speed = 1.2f;

    [SerializeField]
    float m_EyeHeight = 1.5f;

    [SerializeField]
    float m_TurnSpeed = 180f;

    [SerializeField]
    float m_FieldOfView = 70f;

    [SerializeField]
    float m_EndPause = 1f;

    [SerializeField]
    string m_StopLabel = "Arreter";

    Camera m_Camera;
    Coroutine m_Routine;
    TMP_Text m_Label;
    string m_StartLabel;
    MeshRenderer[] m_ScanRenderers;
    bool[] m_ScanStates;

    void Awake()
    {
        if (m_Guide == null)
            m_Guide = FindAnyObjectByType<EmplacementGuide>(FindObjectsInactive.Include);

        if (m_Guide == null)
            Debug.LogError("[RouteSimulator] Aucun EmplacementGuide dans la scene.", this);

        m_Label = GetComponentInChildren<TMP_Text>(true);

        if (m_Label != null)
            m_StartLabel = m_Label.text;

        GetComponent<Button>().onClick.AddListener(Toggle);
    }

    void OnDisable()
    {
        Stop();
    }

    public void Toggle()
    {
        if (m_Camera != null)
            Stop();
        else
            Play();
    }

    void Play()
    {
        if (m_Guide == null || m_Guide.Line == null)
            return;

        var line = m_Guide.Line;

        if (!line.gameObject.activeInHierarchy || line.positionCount < 2)
        {
            Debug.LogError("[RouteSimulator] Aucun trajet affiche : scanne l'image puis choisis un depart et une arrivee.", this);
            return;
        }

        var path = new Vector3[line.positionCount];
        line.GetPositions(path);

        if (!line.useWorldSpace)
        {
            for (var i = 0; i < path.Length; i++)
                path[i] = line.transform.TransformPoint(path[i]);
        }

        m_Camera = new GameObject("SimulationCamera").AddComponent<Camera>();
        m_Camera.depth = 100f;
        m_Camera.fieldOfView = m_FieldOfView;
        m_Camera.nearClipPlane = 0.05f;

        m_ScanRenderers = m_Scan != null ? m_Scan.GetComponentsInChildren<MeshRenderer>(true) : new MeshRenderer[0];
        m_ScanStates = new bool[m_ScanRenderers.Length];

        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;

        SetLabel(m_StopLabel);
        m_Routine = StartCoroutine(Follow(path));
    }

    void Stop()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

        if (m_Routine != null)
        {
            StopCoroutine(m_Routine);
            m_Routine = null;
        }

        if (m_Camera != null)
        {
            Destroy(m_Camera.gameObject);
            m_Camera = null;
        }

        SetLabel(m_StartLabel);
    }

    IEnumerator Follow(Vector3[] path)
    {
        var eye = Vector3.up * m_EyeHeight;
        var cameraTransform = m_Camera.transform;

        cameraTransform.position = path[0] + eye;
        cameraTransform.rotation = Heading(path[1] - path[0], cameraTransform.rotation);

        for (var i = 1; i < path.Length; i++)
        {
            var target = path[i] + eye;

            while ((cameraTransform.position - target).sqrMagnitude > 0.0001f)
            {
                var heading = Heading(target - cameraTransform.position, cameraTransform.rotation);
                cameraTransform.rotation = Quaternion.RotateTowards(cameraTransform.rotation, heading, m_TurnSpeed * Time.deltaTime);
                cameraTransform.position = Vector3.MoveTowards(cameraTransform.position, target, m_Speed * Time.deltaTime);
                yield return null;
            }
        }

        yield return new WaitForSeconds(m_EndPause);

        m_Routine = null;
        Stop();
    }

    static Quaternion Heading(Vector3 direction, Quaternion fallback)
    {
        direction.y = 0f;
        return direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction, Vector3.up) : fallback;
    }

    void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != m_Camera)
            return;

        for (var i = 0; i < m_ScanRenderers.Length; i++)
        {
            m_ScanStates[i] = m_ScanRenderers[i].enabled;
            m_ScanRenderers[i].enabled = true;
        }
    }

    void OnEndCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != m_Camera)
            return;

        for (var i = 0; i < m_ScanRenderers.Length; i++)
            m_ScanRenderers[i].enabled = m_ScanStates[i];
    }

    void SetLabel(string text)
    {
        if (m_Label != null)
            m_Label.text = text;
    }
}
