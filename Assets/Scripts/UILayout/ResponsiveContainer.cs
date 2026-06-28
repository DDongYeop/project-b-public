using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class ResponsiveContainer : MonoBehaviour
{
    [Header("Responsive Type")]
    [SerializeField] private UpdateType updateType = UpdateType.None;
    [SerializeField] private LayoutFitType layoutFitType = LayoutFitType.None;
    [SerializeField] private LayoutDirectionType layoutDirectionType = LayoutDirectionType.Vertical;
    [SerializeField] private AlignmentAnchorType anchorType = AlignmentAnchorType.None;

    [Header("Distance")]
    [SerializeField] private float spacing = 0;
    [SerializeField] private MarginData margin;

    private RectTransform _rectTransform;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    private void OnValidate()
    {
        UpdateLayout();  
    } 

    private void Update()
    {
        if (updateType == UpdateType.Update)
            UpdateLayout();
    }

    private void OnDrawGizmos()
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();

        var corners = new Vector3[4];
        _rectTransform.GetWorldCorners(corners);

        Vector3 bl = corners[0] + new Vector3(margin.left, margin.bottom);
        Vector3 tl = corners[1] + new Vector3(margin.left, -margin.top);
        Vector3 tr = corners[2] + new Vector3(-margin.right, -margin.top);
        Vector3 br = corners[3] + new Vector3(-margin.right, margin.bottom);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(bl, tl);
        Gizmos.DrawLine(tl, tr);
        Gizmos.DrawLine(tr, br);
        Gizmos.DrawLine(br, bl);
    }

    public void UpdateLayout()
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();

        switch (layoutFitType)
        {
            case LayoutFitType.FitToChildren:
                FitToChildren(); 
                break;
            case LayoutFitType.FitToParent:   
                FitToParent();   
                break;
        }
    }

    private void FitToChildren()
    {
        if (transform.childCount == 0) return;

        bool isVertical = layoutDirectionType == LayoutDirectionType.Vertical;
        float cursor = 0f;
        float crossSize = 0f;

        for (int i = 0; i < transform.childCount; i++)
        {
            if (!transform.GetChild(i).TryGetComponent<RectTransform>(out var child)) continue;

            Vector2 size = child.rect.size;

            // 자식을 항상 top-left 기준으로 고정 → pivot 변경 영향 없음
            child.anchorMin = new Vector2(0f, 1f);
            child.anchorMax = new Vector2(0f, 1f);
            child.pivot = new Vector2(0f, 1f);

            if (isVertical)
            {
                child.anchoredPosition = new Vector2(margin.left, -(margin.top + cursor));
                cursor += size.y + spacing;
                crossSize = Mathf.Max(crossSize, size.x);
            }
            else
            {
                child.anchoredPosition = new Vector2(margin.left + cursor, -margin.top);
                cursor += size.x + spacing;
                crossSize = Mathf.Max(crossSize, size.y);
            }
        }

        if (cursor > 0f) cursor -= spacing;

        // anchorType은 parent의 pivot(어느 방향으로 늘어날지)만 제어
        _rectTransform.pivot = AnchorToVector2(anchorType);
        _rectTransform.sizeDelta = isVertical
            ? new Vector2(crossSize + margin.left + margin.right, cursor + margin.top + margin.bottom)
            : new Vector2(cursor + margin.left + margin.right, crossSize + margin.top + margin.bottom);
    }

    private void FitToParent()
    {
        if (transform.childCount == 0) return;

        Vector2 anchor = AnchorToVector2(anchorType);
        Vector2 offset = GetMarginOffset(anchor);

        for (int i = 0; i < transform.childCount; i++)
        {
            if (!transform.GetChild(i).TryGetComponent<RectTransform>(out var child)) continue;
            child.anchorMin = anchor;
            child.anchorMax = anchor;
            child.pivot = anchor;
            child.anchoredPosition = offset;
        }
    }

    private Vector2 GetMarginOffset(Vector2 anchor)
    {
        float x = anchor.x == 0f ? margin.left : anchor.x == 1f ? -margin.right : 0f;
        float y = anchor.y == 0f ? margin.bottom : anchor.y == 1f ? -margin.top : 0f;
        return new Vector2(x, y);
    }

    private static Vector2 AnchorToVector2(AlignmentAnchorType type) => type switch
    {
        AlignmentAnchorType.TopLeft => new Vector2(0f, 1f),
        AlignmentAnchorType.TopCenter => new Vector2(0.5f, 1f),
        AlignmentAnchorType.TopRight => new Vector2(1f, 1f),
        AlignmentAnchorType.MiddleLeft => new Vector2(0f, 0.5f),
        AlignmentAnchorType.MiddleCenter => new Vector2(0.5f, 0.5f),
        AlignmentAnchorType.MiddleRight => new Vector2(1f, 0.5f),
        AlignmentAnchorType.BottomLeft => new Vector2(0f,0f),
        AlignmentAnchorType.BottomCenter => new Vector2(0.5f, 0f),
        AlignmentAnchorType.BottomRight => new Vector2(1f,0f),
        _ => new Vector2(0.5f, 0.5f),
    };
}
