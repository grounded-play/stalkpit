using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class DesktopReticleInteraction : MonoBehaviour
{
    public Sprite reticleSprite;

    private GameObject reticleGo;
    private RectTransform reticleRt;
    private GameObject currentHoveredButton;

    void Start()
    {
        // Screen-space canvas for the crosshair reticle
        var canvasGo = new GameObject("DesktopReticleCanvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasGo.AddComponent<CanvasScaler>();

        reticleGo = new GameObject("ReticleDot", typeof(RectTransform));
        reticleGo.transform.SetParent(canvasGo.transform, false);

        var img = reticleGo.AddComponent<Image>();
        reticleRt = reticleGo.GetComponent<RectTransform>();

        if (reticleSprite != null)
        {
            img.sprite = reticleSprite;
            img.color = Color.white;
            reticleRt.sizeDelta = new Vector2(32f, 32f);
        }
        else
        {
            img.color = new Color(0.00f, 1.00f, 0.53f, 0.85f); // Neon Green
            reticleRt.sizeDelta = new Vector2(8f, 8f);
        }

        reticleRt.anchorMin = new Vector2(0.5f, 0.5f);
        reticleRt.anchorMax = new Vector2(0.5f, 0.5f);
        reticleRt.anchoredPosition = Vector2.zero;
    }

    void Update()
    {
        if (EventSystem.current == null) return;

        var pointerData = new PointerEventData(EventSystem.current)
        {
            position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
        };

        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        GameObject newHovered = null;

        for (int i = 0; i < results.Count; i++)
        {
            var hitTransform = results[i].gameObject.transform;
            while (hitTransform != null)
            {
                var btn = hitTransform.GetComponent<Button>();
                if (btn != null && btn.interactable)
                {
                    newHovered = hitTransform.gameObject;
                    break;
                }
                hitTransform = hitTransform.parent;
            }
            if (newHovered != null) break;
        }

        if (newHovered != currentHoveredButton)
        {
            if (currentHoveredButton != null)
            {
                ExecuteEvents.Execute(currentHoveredButton, pointerData, ExecuteEvents.pointerExitHandler);
            }
            currentHoveredButton = newHovered;
            if (currentHoveredButton != null)
            {
                ExecuteEvents.Execute(currentHoveredButton, pointerData, ExecuteEvents.pointerEnterHandler);
                reticleRt.sizeDelta = reticleSprite != null ? new Vector2(48f, 48f) : new Vector2(14f, 14f); // Scale up on hover
            }
            else
            {
                reticleRt.sizeDelta = reticleSprite != null ? new Vector2(32f, 32f) : new Vector2(8f, 8f); // Reset size
            }
        }

        if (currentHoveredButton != null && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ExecuteEvents.Execute(currentHoveredButton, pointerData, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(currentHoveredButton, pointerData, ExecuteEvents.submitHandler);
            ExecuteEvents.Execute(currentHoveredButton, pointerData, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(currentHoveredButton, pointerData, ExecuteEvents.pointerClickHandler);
        }
    }
}
