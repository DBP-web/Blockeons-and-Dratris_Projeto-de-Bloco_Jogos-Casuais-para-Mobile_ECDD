using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class MapDragController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Referências")]
    public RectTransform mapRect;      // o objeto que contém Background + Nodes
    public RectTransform viewportRect; // a área visível (Canvas ou painel "janela")

    [Header("Drag Elástico")]
    public float elasticFactor = 0.3f;
    public float returnSpeed = 10f;

    [Header("Zoom (Pinch)")]
    public float minZoom = 1f;
    public float maxZoom = 2.5f;
    public float zoomSpeed = 0.01f;
    public float zoomElasticFactor = 0.5f;
    public float zoomReturnSpeed = 8f;

    private Vector2 pointerStartLocalPosition;
    private Vector3 mapStartPosition;
    private bool isSnapping = false;
    private bool isPinching = false;

    private Vector2 minPos;
    private Vector2 maxPos;

    private float startPinchDistance;
    private float startScale;

    void Start()
    {
        CalculateBounds();
    }

    void Update()
    {
        HandlePinch();

        if (!isPinching)
        {
            if (isSnapping) SnapToBounds();
        }
    }

    // ---------------- DRAG ----------------

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Input.touchCount >= 2) return; // ignora drag durante pinch

        isSnapping = false;
        mapStartPosition = mapRect.localPosition;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            viewportRect, eventData.position, eventData.pressEventCamera, out pointerStartLocalPosition);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (Input.touchCount >= 2) return;

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            viewportRect, eventData.position, eventData.pressEventCamera, out localPoint);

        Vector2 delta = localPoint - pointerStartLocalPosition;
        Vector3 targetPosition = mapStartPosition + (Vector3)delta;

        // Só aplica elasticidade se passar dos limites; dentro dos limites, segue o dedo livremente
        targetPosition.x = ApplyElastic(targetPosition.x, minPos.x, maxPos.x);
        targetPosition.y = ApplyElastic(targetPosition.y, minPos.y, maxPos.y);

        mapRect.localPosition = targetPosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // Só ativa o snap (efeito slingshot) se a posição estiver fora dos limites.
        // Dentro dos limites, o mapa fica parado exatamente onde foi solto.
        Vector3 pos = mapRect.localPosition;
        bool outOfBoundsX = pos.x < minPos.x || pos.x > maxPos.x;
        bool outOfBoundsY = pos.y < minPos.y || pos.y > maxPos.y;

        isSnapping = outOfBoundsX || outOfBoundsY;
    }

    float ApplyElastic(float value, float min, float max)
    {
        if (value < min)
        {
            float excess = min - value;
            return min - excess * elasticFactor;
        }
        else if (value > max)
        {
            float excess = value - max;
            return max + excess * elasticFactor;
        }
        return value;
    }

    void SnapToBounds()
    {
        Vector3 pos = mapRect.localPosition;
        Vector3 clamped = new Vector3(
            Mathf.Clamp(pos.x, minPos.x, maxPos.x),
            Mathf.Clamp(pos.y, minPos.y, maxPos.y),
            pos.z
        );

        mapRect.localPosition = Vector3.Lerp(pos, clamped, Time.deltaTime * returnSpeed);

        if (Vector3.Distance(mapRect.localPosition, clamped) < 0.5f)
        {
            mapRect.localPosition = clamped;
            isSnapping = false;
        }
    }

    // ---------------- PINCH ZOOM ----------------

    void HandlePinch()
    {
        if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
            {
                startPinchDistance = Vector2.Distance(touch0.position, touch1.position);
                startScale = mapRect.localScale.x;
                isPinching = true;
                isSnapping = false;
            }

            if (isPinching)
            {
                float currentDistance = Vector2.Distance(touch0.position, touch1.position);
                float factor = currentDistance / Mathf.Max(startPinchDistance, 0.01f);
                float targetScale = startScale * factor;

                // Resistência elástica fora dos limites de zoom
                targetScale = ApplyZoomElastic(targetScale);

                mapRect.localScale = Vector3.one * targetScale;

                // Recalcula limites de posição com a nova escala
                CalculateBounds();

                // Garante que a posição atual ainda respeite os novos limites (com elasticidade)
                Vector3 pos = mapRect.localPosition;
                pos.x = ApplyElastic(pos.x, minPos.x, maxPos.x);
                pos.y = ApplyElastic(pos.y, minPos.y, maxPos.y);
                mapRect.localPosition = pos;
            }

            if (touch0.phase == TouchPhase.Ended || touch1.phase == TouchPhase.Ended ||
                touch0.phase == TouchPhase.Canceled || touch1.phase == TouchPhase.Canceled)
            {
                isPinching = false;

                // Só ativa snap se estiver fora dos limites (zoom ou posição)
                Vector3 pos = mapRect.localPosition;
                bool outOfBoundsX = pos.x < minPos.x || pos.x > maxPos.x;
                bool outOfBoundsY = pos.y < minPos.y || pos.y > maxPos.y;
                isSnapping = outOfBoundsX || outOfBoundsY;
            }
        }
        else
        {
            isPinching = false;
        }
    }

    float ApplyZoomElastic(float value)
    {
        if (value < minZoom)
        {
            float excess = minZoom - value;
            return minZoom - excess * zoomElasticFactor;
        }
        else if (value > maxZoom)
        {
            float excess = value - maxZoom;
            return maxZoom + excess * zoomElasticFactor;
        }
        return value;
    }

    void LateUpdate()
    {
        // Snap de zoom de volta aos limites quando soltar o pinch
        if (!isPinching)
        {
            float currentScale = mapRect.localScale.x;
            float clampedScale = Mathf.Clamp(currentScale, minZoom, maxZoom);

            if (Mathf.Abs(currentScale - clampedScale) > 0.001f)
            {
                float newScale = Mathf.Lerp(currentScale, clampedScale, Time.deltaTime * zoomReturnSpeed);
                mapRect.localScale = Vector3.one * newScale;
                CalculateBounds();
            }
        }
    }

    // ---------------- BOUNDS ----------------

    void CalculateBounds()
    {
        if (mapRect == null || viewportRect == null)
            return;

        RectTransform parent = mapRect.parent as RectTransform;
        if (parent == null)
            return;

        GetRectBoundsInParent(mapRect, parent, out Vector2 mapCenter, out Vector2 mapHalfSize);
        GetRectBoundsInParent(viewportRect, parent, out Vector2 viewportCenter, out Vector2 viewportHalfSize);

        // Os limites são baseados no centro visível do mapa e do viewport.
        Vector2 mapPivot = parent.InverseTransformPoint(mapRect.position);
        Vector2 mapCenterOffsetFromPivot = mapCenter - mapPivot;
        Vector2 limit = Vector2.Max(Vector2.zero, mapHalfSize - viewportHalfSize);

        minPos = viewportCenter - mapCenterOffsetFromPivot - limit;
        maxPos = viewportCenter - mapCenterOffsetFromPivot + limit;
    }

    private void GetRectBoundsInParent(
        RectTransform rect,
        RectTransform parent,
        out Vector2 center,
        out Vector2 halfSize)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Vector3 bottomLeft = parent.InverseTransformPoint(corners[0]);
        Vector3 topRight = parent.InverseTransformPoint(corners[2]);

        center = (bottomLeft + topRight) * 0.5f;
        halfSize = new Vector2(
            Mathf.Abs(topRight.x - bottomLeft.x) * 0.5f,
            Mathf.Abs(topRight.y - bottomLeft.y) * 0.5f
        );
    }

    public void CenterOnTarget(RectTransform target)
    {
        if (target == null || mapRect == null || viewportRect == null)
            return;

        isSnapping = false;

        Vector3 viewportCenter = viewportRect.TransformPoint(viewportRect.rect.center);
        Vector3 targetCenter = target.TransformPoint(target.rect.center);

        mapRect.position += viewportCenter - targetCenter;

        CalculateBounds();

        Vector3 position = mapRect.localPosition;
        position.x = Mathf.Clamp(position.x, minPos.x, maxPos.x);
        position.y = Mathf.Clamp(position.y, minPos.y, maxPos.y);
        mapRect.localPosition = position;
    }
}