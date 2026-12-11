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

    // ---------------- FOCO EM UM ALVO (NOVO) ----------------

    /// <summary>
    /// Move o mapa para que o alvo (ex: o pino do personagem) fique no centro
    /// da área visível. Respeita os limites e a escala atual do mapa.
    /// </summary>
    public void FocusOn(RectTransform target, bool instant = true)
    {
        if (target == null || mapRect == null || viewportRect == null) return;

        Canvas.ForceUpdateCanvases();
        CalculateBounds();

        // Posição do alvo no espaço local do viewport (já considera escala e posição atuais do mapa)
        Vector3 targetInViewport = viewportRect.InverseTransformPoint(target.position);

        // Quanto o mapa precisa andar para o alvo ir ao centro do viewport
        Vector2 offset = new Vector2(-targetInViewport.x, -targetInViewport.y);

        Vector3 newPos = mapRect.localPosition + (Vector3)offset;
        newPos.x = Mathf.Clamp(newPos.x, minPos.x, maxPos.x);
        newPos.y = Mathf.Clamp(newPos.y, minPos.y, maxPos.y);

        isSnapping = false;
        mapRect.localPosition = newPos;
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
        float mapWidth = mapRect.rect.width * mapRect.localScale.x;
        float mapHeight = mapRect.rect.height * mapRect.localScale.y;

        float viewWidth = viewportRect.rect.width;
        float viewHeight = viewportRect.rect.height;

        float xLimit = Mathf.Max(0, (mapWidth - viewWidth) / 2f);
        float yLimit = Mathf.Max(0, (mapHeight - viewHeight) / 2f);

        minPos = new Vector2(-xLimit, -yLimit);
        maxPos = new Vector2(xLimit, yLimit);
    }
}