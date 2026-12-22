using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 背景集中控制器（挂在背景根物体上）：
/// 1. 在单个 LateUpdate 中统一驱动所有背景层的视差景深；
/// 2. 统一驱动每层子图的 O(1) 无缝无限循环（同时兼容两份拼图与单份 Tiled 平铺图）；
/// 3. 自动停用子物体上旧的 Parallax / BackGround_test，消除每层挂脚本的开销。
/// </summary>
[DefaultExecutionOrder(50)]
public class SpriteGroupAlphaController : MonoBehaviour
{
    [Serializable]
    public class ParallaxLayerItem
    {
        public Transform layerRoot;

        [Tooltip("视差系数 [0~1]：0=贴近前景随世界静止，1=极远景随相机同步（远景大、近景小）")]
        [Range(0f, 1f)]
        public float parallaxFactor = 0.5f;

        [Tooltip("可选垂直视差系数（默认 0）")]
        [Range(0f, 1f)]
        public float verticalParallaxFactor = 0f;

        [NonSerialized] public Transform[] tiles;
        [NonSerialized] public float wrapStep;
    }

    [Header("背景层列表（留空时启动自动收集直接子物体）")]
    public List<ParallaxLayerItem> layers = new List<ParallaxLayerItem>();

    [Tooltip("单帧相机位移超过此值视为传送，仅对齐循环背景不做视差位移")]
    [Min(1f)] public float teleportThreshold = 15f;

    private Transform camTrans;
    private Vector3 lastCamPos;
    private bool hasInitializedCam;

    private void Awake()
    {
        DisableLegacyChildScripts();
        InitializeLayers();
    }

    private void OnEnable()
    {
        hasInitializedCam = false;
    }

    private void LateUpdate()
    {
        if (camTrans == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null) return;
            camTrans = mainCam.transform;
        }

        Vector3 currentCamPos = camTrans.position;

        if (!hasInitializedCam)
        {
            lastCamPos = currentCamPos;
            hasInitializedCam = true;
            WrapAllLayersToCamera(currentCamPos.x);
            return;
        }

        Vector3 delta = currentCamPos - lastCamPos;
        lastCamPos = currentCamPos;

        bool isTeleport = Mathf.Abs(delta.x) > teleportThreshold || Mathf.Abs(delta.y) > teleportThreshold;
        bool hasDelta = !Mathf.Approximately(delta.x, 0f) || !Mathf.Approximately(delta.y, 0f);

        for (int i = 0; i < layers.Count; i++)
        {
            ParallaxLayerItem layer = layers[i];
            if (layer == null || layer.layerRoot == null) continue;

            if (!isTeleport && hasDelta)
            {
                layer.layerRoot.position += new Vector3(
                    delta.x * layer.parallaxFactor,
                    delta.y * layer.verticalParallaxFactor,
                    0f
                );
            }

            WrapLayerTiles(layer, currentCamPos.x);
        }
    }

    private void DisableLegacyChildScripts()
    {
        var oldParallaxes = GetComponentsInChildren<Parallax>(true);
        for (int i = 0; i < oldParallaxes.Length; i++)
            oldParallaxes[i].enabled = false;

        var oldLoops = GetComponentsInChildren<BackGround_test>(true);
        for (int i = 0; i < oldLoops.Length; i++)
            oldLoops[i].enabled = false;
    }

    private void InitializeLayers()
    {
        if (layers == null)
            layers = new List<ParallaxLayerItem>();

        if (layers.Count == 0)
            AutoPopulateLayersFromChildren();

        for (int i = 0; i < layers.Count; i++)
            CacheLayerTiles(layers[i]);
    }

    private void AutoPopulateLayersFromChildren()
    {
        layers.Clear();
        int childCount = transform.childCount;

        for (int i = 0; i < childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.GetComponentInChildren<SpriteRenderer>(true) == null)
                continue;

            float factor = 0.5f;
            var legacyParallax = child.GetComponent<Parallax>();
            if (legacyParallax != null)
            {
                float raw = legacyParallax.ParallaxSpeed;
                factor = raw > 1f
                    ? Mathf.Clamp(raw * 0.08f, 0.05f, 0.9f)
                    : Mathf.Clamp01(raw);
            }

            layers.Add(new ParallaxLayerItem
            {
                layerRoot = child,
                parallaxFactor = factor
            });
        }
    }

    private static void CacheLayerTiles(ParallaxLayerItem item)
    {
        if (item == null || item.layerRoot == null) return;

        var srList = new List<SpriteRenderer>(4);
        int directChildren = item.layerRoot.childCount;
        for (int i = 0; i < directChildren; i++)
        {
            var sr = item.layerRoot.GetChild(i).GetComponent<SpriteRenderer>();
            if (sr != null)
                srList.Add(sr);
        }

        if (srList.Count == 0)
        {
            var selfSr = item.layerRoot.GetComponent<SpriteRenderer>();
            if (selfSr != null)
                srList.Add(selfSr);
        }

        item.tiles = new Transform[srList.Count];

        if (srList.Count >= 2)
        {
            // 两份（或多份）拼图模式：按相邻图初始间距 × 张数作为循环步长，保留防漏缝重叠量
            srList.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            for (int i = 0; i < srList.Count; i++)
                item.tiles[i] = srList[i].transform;

            float spacing = Mathf.Abs(item.tiles[1].position.x - item.tiles[0].position.x);
            if (spacing <= 0.01f)
                spacing = srList[0].bounds.size.x;

            item.wrapStep = spacing * srList.Count;
        }
        else if (srList.Count == 1)
        {
            // 单份背景图模式：仅当使用 Tiled 平铺模式时，按单个纹理单元宽度做无缝回弹
            item.tiles[0] = srList[0].transform;
            SpriteRenderer sr = srList[0];
            if (sr.drawMode == SpriteDrawMode.Tiled && sr.sprite != null && sr.sprite.pixelsPerUnit > 0f)
                item.wrapStep = (sr.sprite.rect.width / sr.sprite.pixelsPerUnit) * Mathf.Abs(sr.transform.lossyScale.x);
            else
                item.wrapStep = 0f;
        }
    }

    private void WrapAllLayersToCamera(float camX)
    {
        for (int i = 0; i < layers.Count; i++)
            WrapLayerTiles(layers[i], camX);
    }

    private static void WrapLayerTiles(ParallaxLayerItem layer, float camX)
    {
        if (layer == null || layer.tiles == null || layer.wrapStep <= 0.01f)
            return;

        float step = layer.wrapStep;
        for (int i = 0; i < layer.tiles.Length; i++)
        {
            Transform tile = layer.tiles[i];
            if (tile == null) continue;

            float dist = camX - tile.position.x;
            float wraps = Mathf.Round(dist / step);
            if (wraps != 0f)
            {
                Vector3 pos = tile.position;
                pos.x += wraps * step;
                tile.position = pos;
            }
        }
    }
}
