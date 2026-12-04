using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class EmplacementGuide : MonoBehaviour
{
    public enum Emplacement
    {
        Ritchie,
        StarWars,
        Toilette,
        Hipatie
    }

    [System.Serializable]
    public class EmplacementPoint
    {
        public Emplacement emplacement;
        public Transform point;
    }

    [SerializeField]
    List<EmplacementPoint> m_Points = new();

    [SerializeField]
    Emplacement m_FirstEmplacement = Emplacement.StarWars;

    [SerializeField]
    Emplacement m_GoToEmplacement = Emplacement.Ritchie;

    [SerializeField]
    LineRenderer m_Line;

    [SerializeField]
    LineRenderer m_ArrowHead;

    [SerializeField]
    float m_HeightOffset = 0.1f;

    [SerializeField]
    float m_ArrowLength = 0.4f;

    [SerializeField]
    float m_ArrowWidth = 0.25f;

    [SerializeField]
    float m_SampleDistance = 1f;

    [SerializeField]
    NavMeshSurface m_Surface;

    [SerializeField]
    bool m_CenterInPassage = true;

    [SerializeField]
    float m_SampleSpacing = 0.25f;

    [SerializeField]
    float m_MaxSideDistance = 1.5f;

    [SerializeField]
    int m_SmoothingPasses = 2;

    bool m_PendingGenerate;

    public LineRenderer Line => m_Line;

    public LineRenderer ArrowHead => m_ArrowHead;

    void OnEnable()
    {
        if (!m_PendingGenerate)
            return;

        m_PendingGenerate = false;
        Generate();
    }

    public void SetRoute(Emplacement first, Emplacement goTo)
    {
        m_FirstEmplacement = first;
        m_GoToEmplacement = goTo;

        if (isActiveAndEnabled)
            Generate();
        else
            m_PendingGenerate = true;
    }

    public void Generate()
    {
        if (m_Line == null || m_ArrowHead == null)
        {
            Debug.LogError("[EmplacementGuide] Line ou ArrowHead non assigne.", this);
            return;
        }

        if (m_FirstEmplacement == m_GoToEmplacement)
        {
            Debug.LogError($"[EmplacementGuide] Depart et destination identiques ({m_FirstEmplacement}).", this);
            return;
        }

        var start = FindPoint(m_FirstEmplacement);
        var end = FindPoint(m_GoToEmplacement);

        if (start == null || end == null)
        {
            Debug.LogError(
                $"[EmplacementGuide] Point manquant pour {(start == null ? m_FirstEmplacement : m_GoToEmplacement)} dans la liste Points.",
                this);
            return;
        }

        if (m_Surface == null)
            m_Surface = GetComponentInParent<NavMeshSurface>(true);

        if (m_Surface == null)
        {
            Debug.LogError("[EmplacementGuide] Aucun NavMeshSurface assigne ni trouve dans les parents.", this);
            return;
        }

        m_Surface.RemoveData();
        m_Surface.AddData();

        if (!NavMesh.SamplePosition(start.position, out var startHit, m_SampleDistance, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(end.position, out var endHit, m_SampleDistance, NavMesh.AllAreas))
        {
            Debug.LogError(
                $"[EmplacementGuide] Aucun NavMesh a moins de {m_SampleDistance} m d'un des points. " +
                "Le NavMesh est-il bake et les points poses au sol ?",
                this);
            return;
        }

        var path = new NavMeshPath();

        if (!NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete ||
            path.corners.Length < 2)
        {
            Debug.LogError(
                $"[EmplacementGuide] Aucun chemin complet de {m_FirstEmplacement} vers {m_GoToEmplacement} " +
                "(escalier ou passage non couvert par le NavMesh ?).",
                this);
            return;
        }

        DrawPath(m_CenterInPassage ? CenterInPassage(path.corners) : path.corners);
    }

    public void Clear()
    {
        if (m_Line != null)
            m_Line.positionCount = 0;

        if (m_ArrowHead != null)
            m_ArrowHead.positionCount = 0;
    }

    void DrawPath(Vector3[] corners)
    {
        var offset = Vector3.up * m_HeightOffset;

        m_Line.useWorldSpace = false;
        m_Line.positionCount = corners.Length;

        for (var i = 0; i < corners.Length; i++)
            m_Line.SetPosition(i, m_Line.transform.InverseTransformPoint(corners[i] + offset));

        var tip = corners[^1] + offset;
        var previous = corners[^2] + offset;
        var direction = (tip - previous).normalized;
        var length = Mathf.Min(m_ArrowLength, Vector3.Distance(tip, previous));

        m_ArrowHead.useWorldSpace = false;
        m_ArrowHead.positionCount = 2;
        m_ArrowHead.SetPosition(0, m_ArrowHead.transform.InverseTransformPoint(tip - direction * length));
        m_ArrowHead.SetPosition(1, m_ArrowHead.transform.InverseTransformPoint(tip));
        m_ArrowHead.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        m_ArrowHead.widthMultiplier = m_ArrowWidth;
    }

    Vector3[] CenterInPassage(Vector3[] corners)
    {
        var resampled = Resample(corners);
        var points = (Vector3[])resampled.Clone();
        var last = points.Length - 1;

        for (var i = 1; i < last; i++)
        {
            var direction = resampled[i + 1] - resampled[i - 1];
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                continue;

            var side = Vector3.Cross(Vector3.up, direction.normalized);
            var left = SideDistance(resampled[i], side);
            var right = SideDistance(resampled[i], -side);
            points[i] = resampled[i] + side * ((left - right) * 0.5f);
        }

        for (var pass = 0; pass < m_SmoothingPasses; pass++)
        {
            var previous = (Vector3[])points.Clone();

            for (var i = 1; i < last; i++)
                points[i] = (previous[i - 1] + previous[i] + previous[i + 1]) / 3f;
        }

        for (var i = 1; i < last; i++)
        {
            points[i] = NavMesh.SamplePosition(points[i], out var hit, m_SampleSpacing * 2f, NavMesh.AllAreas)
                ? hit.position
                : resampled[i];
        }

        return points;
    }

    Vector3[] Resample(Vector3[] corners)
    {
        var points = new List<Vector3> { corners[0] };

        for (var i = 1; i < corners.Length; i++)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(corners[i - 1], corners[i]) / m_SampleSpacing));

            for (var step = 1; step <= steps; step++)
                points.Add(Vector3.Lerp(corners[i - 1], corners[i], (float)step / steps));
        }

        return points.ToArray();
    }

    float SideDistance(Vector3 origin, Vector3 direction)
    {
        return NavMesh.Raycast(origin, origin + direction * m_MaxSideDistance, out var hit, NavMesh.AllAreas)
            ? hit.distance
            : m_MaxSideDistance;
    }

    Transform FindPoint(Emplacement emplacement)
    {
        foreach (var entry in m_Points)
        {
            if (entry != null && entry.point != null && entry.emplacement == emplacement)
                return entry.point;
        }

        return null;
    }
}
