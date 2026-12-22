using UnityEngine;
using UnityEngine.Animations;

public class MirrorCamera : MonoBehaviour
{
    public RenderTexture mirrorRenderTexture;
    public RectTransform mirrorSize;

    [Header("反射面高度微调")]
    [Tooltip("相对于 GroundPoint/MirrorCanvas 初始世界 Y 的微调偏移（正值上移，负值下移）")]
    public float groundYOffset = 0f;

    private Transform mainCameraTrans;
    private PositionConstraint positionConstraint;
    private Camera mirrorCamera;
    private float baseGroundY;
    private bool hasCapturedGroundY;
    private float lastOrthoSize = -1f;
    private float lastAspect = -1f;
    private float lastGroundYOffset;

    private void Awake()
    {
        mirrorCamera = GetComponent<Camera>();
        positionConstraint = GetComponent<PositionConstraint>();

        if (mirrorSize != null)
        {
            baseGroundY = mirrorSize.position.y;
            hasCapturedGroundY = true;
        }
    }

    private void OnEnable()
    {
        SyncMirrorLayout(force: true);
    }

    private void Start()
    {
        Camera mainCam = Camera.main;
        mainCameraTrans = mainCam != null ? mainCam.transform : null;

        if (positionConstraint != null && mainCameraTrans != null)
        {
            if (positionConstraint.sourceCount == 0)
            {
                positionConstraint.AddSource(new ConstraintSource { sourceTransform = mainCameraTrans, weight = 1f });
            }
        }

        SyncMirrorLayout(force: true);
    }

    private void LateUpdate()
    {
        SyncMirrorLayout(force: false);
    }

    /// <summary>
    /// 保持 MirrorCamera 底边与反射面 groundY 严格重合：
    /// mirrorCamera.y = groundY + orthographicSize，MirrorCanvas 顶边（pivot.y=1）固定在 groundY。
    /// </summary>
    private void SyncMirrorLayout(bool force)
    {
        Camera mainCam = Camera.main;
        if (mirrorCamera == null || mainCam == null) return;

        float ortho = mainCam.orthographicSize;
        float aspect = mainCam.aspect;

        if (!force &&
            Mathf.Approximately(ortho, lastOrthoSize) &&
            Mathf.Approximately(aspect, lastAspect) &&
            Mathf.Approximately(groundYOffset, lastGroundYOffset))
        {
            return;
        }

        lastOrthoSize = ortho;
        lastAspect = aspect;
        lastGroundYOffset = groundYOffset;

        mirrorCamera.orthographicSize = ortho;
        mirrorCamera.aspect = aspect;
        if (mirrorRenderTexture != null)
            mirrorCamera.targetTexture = mirrorRenderTexture;

        if (mirrorSize == null) return;

        if (!hasCapturedGroundY)
        {
            baseGroundY = mirrorSize.position.y;
            hasCapturedGroundY = true;
        }

        float targetGroundY = baseGroundY + groundYOffset;
        float targetCamY = targetGroundY + ortho;

        // 更新 MirrorCamera 的世界 Y 及 PositionConstraint 静止高度，确保相机底边严格落在 targetGroundY
        Vector3 camPos = transform.position;
        transform.position = new Vector3(camPos.x, targetCamY, camPos.z);

        if (positionConstraint != null)
        {
            Vector3 rest = positionConstraint.translationAtRest;
            positionConstraint.translationAtRest = new Vector3(rest.x, targetCamY, rest.z);
        }

        // 将 MirrorCanvas 顶边（pivot.y = 1）严格对齐到 targetGroundY
        if (mirrorSize.parent != null && mirrorSize.parent != transform)
        {
            Vector3 parentLocal = mirrorSize.parent.localPosition;
            mirrorSize.parent.localPosition = new Vector3(parentLocal.x, -ortho, parentLocal.z);
        }
        else
        {
            Vector3 sizePos = mirrorSize.position;
            mirrorSize.position = new Vector3(sizePos.x, targetGroundY, sizePos.z);
        }

        // 同步 MirrorCanvas 世界尺寸与相机视口一致
        float worldHeight = ortho * 2f;
        float worldWidth = worldHeight * aspect;
        Vector3 lossyScale = mirrorSize.lossyScale;
        if (!Mathf.Approximately(lossyScale.x, 0f) && !Mathf.Approximately(lossyScale.y, 0f))
        {
            mirrorSize.sizeDelta = new Vector2(worldWidth / lossyScale.x, worldHeight / lossyScale.y);
        }
    }
}
