using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARTrackedImageManager))]
public class ImageTargetSpawner : MonoBehaviour
{
    public const string MarkerReferenceName = "MarkerReference";

    public enum PersistenceMode
    {
        FollowImage,
        FollowAlways,
        PlaceOnce
    }

    [System.Serializable]
    public class ImageTargetEntry
    {
        public string referenceImageName;
        public GameObject sceneObject;
    }

    [SerializeField]
    List<ImageTargetEntry> m_Targets = new();

    [SerializeField]
    PersistenceMode m_Persistence = PersistenceMode.FollowImage;

    [SerializeField]
    Vector3 m_LocalOffset = Vector3.zero;

    ARTrackedImageManager m_Manager;
    ARAnchorManager m_AnchorManager;

    readonly Dictionary<TrackableId, GameObject> m_Spawned = new();
    readonly HashSet<string> m_AlreadyPlaced = new();
    readonly Dictionary<GameObject, Transform> m_OriginalParents = new();

    bool m_ReferencesVisible;

    void Awake()
    {
        m_Manager = GetComponent<ARTrackedImageManager>();

        m_AnchorManager = GetComponent<ARAnchorManager>();
        if (m_AnchorManager == null)
            m_AnchorManager = FindAnyObjectByType<ARAnchorManager>();

        foreach (var entry in m_Targets)
        {
            if (entry == null || entry.sceneObject == null)
                continue;

            m_OriginalParents[entry.sceneObject] = entry.sceneObject.transform.parent;
            entry.sceneObject.SetActive(false);
        }
    }

    public void ToggleMarkerReferences()
    {
        m_ReferencesVisible = !m_ReferencesVisible;

        foreach (var entry in m_Targets)
        {
            if (entry == null || entry.sceneObject == null)
                continue;

            var reference = entry.sceneObject.transform.Find(MarkerReferenceName);

            if (reference != null)
                reference.gameObject.SetActive(m_ReferencesVisible);
        }
    }

    public void ClearAll()
    {
        foreach (var entry in m_Targets)
        {
            if (entry == null || entry.sceneObject == null)
                continue;

            if (m_OriginalParents.TryGetValue(entry.sceneObject, out var parent))
                entry.sceneObject.transform.SetParent(parent, false);

            entry.sceneObject.SetActive(false);
        }

        m_Spawned.Clear();

        m_AlreadyPlaced.Clear();
    }

    void OnEnable()
    {
        m_Manager.trackablesChanged.AddListener(OnTrackedImagesChanged);
    }

    void OnDisable()
    {
        m_Manager.trackablesChanged.RemoveListener(OnTrackedImagesChanged);
    }

    void OnTrackedImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var trackedImage in args.added)
            Spawn(trackedImage);

        foreach (var trackedImage in args.updated)
            UpdateVisibility(trackedImage);

        foreach (var removed in args.removed)
            Despawn(removed.Key);
    }

    void Spawn(ARTrackedImage trackedImage)
    {
        var imageName = trackedImage.referenceImage.name;

        if (m_Persistence == PersistenceMode.PlaceOnce && m_AlreadyPlaced.Contains(imageName))
            return;

        var target = FindSceneObject(imageName);

        if (target == null)
            return;

        target.transform.SetParent(trackedImage.transform, false);
        target.transform.localPosition = m_LocalOffset;
        target.transform.localRotation = Quaternion.identity;
        target.transform.localScale = Vector3.one;
        target.SetActive(true);

        m_Spawned[trackedImage.trackableId] = target;

        UpdateVisibility(trackedImage);
    }

    void UpdateVisibility(ARTrackedImage trackedImage)
    {
        if (!m_Spawned.TryGetValue(trackedImage.trackableId, out var instance) || instance == null)
            return;

        var isTracking = trackedImage.trackingState == TrackingState.Tracking;

        switch (m_Persistence)
        {
            case PersistenceMode.FollowImage:
                if (instance.activeSelf != isTracking)
                    instance.SetActive(isTracking);
                break;

            case PersistenceMode.FollowAlways:
                break;

            case PersistenceMode.PlaceOnce:
                if (isTracking)
                    DetachAndAnchor(trackedImage, instance);
                break;
        }
    }

    void DetachAndAnchor(ARTrackedImage trackedImage, GameObject instance)
    {
        instance.transform.SetParent(null, true);

        m_Spawned.Remove(trackedImage.trackableId);
        m_AlreadyPlaced.Add(trackedImage.referenceImage.name);

        if (m_AnchorManager != null)
            AnchorAsync(instance);
    }

    async void AnchorAsync(GameObject instance)
    {
        var pose = new Pose(instance.transform.position, instance.transform.rotation);

        var result = await m_AnchorManager.TryAddAnchorAsync(pose);

        if (instance == null || !result.status.IsSuccess())
            return;

        instance.transform.SetParent(result.value.transform, true);
    }

    void Despawn(TrackableId trackableId)
    {
        if (!m_Spawned.TryGetValue(trackableId, out var instance))
            return;

        if (instance != null)
        {
            instance.transform.SetParent(null, true);

            if (m_Persistence == PersistenceMode.FollowImage)
                instance.SetActive(false);
        }

        m_Spawned.Remove(trackableId);
    }

    GameObject FindSceneObject(string referenceImageName)
    {
        foreach (var entry in m_Targets)
        {
            if (entry != null && entry.sceneObject != null && entry.referenceImageName == referenceImageName)
                return entry.sceneObject;
        }

        return null;
    }
}
