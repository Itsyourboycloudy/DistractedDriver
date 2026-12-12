using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuHandCursor : MonoBehaviour
{
    [Header("Cursor")]
    public RectTransform handCursor;
    private readonly Vector3[] corners = new Vector3[4];

    [Header("Animation")]
    public float bobDistance = 8f;
    public float bobSpeed = 4f;

    [Header("Buttons")]
    public Button[] buttons;

    private int currentIndex = 0;

    private void OnEnable()
    {
        currentIndex = 0;
        StartCoroutine(InitializeCursorNextFrame());
    }

    private IEnumerator InitializeCursorNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();

        if (buttons != null && buttons.Length > 0)
        {
            SelectButton(currentIndex);
        }
    }

    private void Update()
    {
        if (buttons == null || buttons.Length == 0 || handCursor == null)
            return;

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
        {
            currentIndex--;
            if (currentIndex < 0)
                currentIndex = buttons.Length - 1;

            SelectButton(currentIndex);
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            currentIndex++;
            if (currentIndex >= buttons.Length)
                currentIndex = 0;

            SelectButton(currentIndex);
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            buttons[currentIndex].onClick.Invoke();
        }

    }

    public void SetIndex(int index)
    {
        if (buttons == null || buttons.Length == 0)
            return;

        if (index < 0 || index >= buttons.Length)
            return;

        currentIndex = index;
        SelectButton(currentIndex);
    }

    private void SelectButton(int index)
    {
        if (buttons[index] == null || handCursor == null)
            return;

        handCursor.SetAsLastSibling();
        PositionHand((RectTransform)buttons[index].transform);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttons[index].gameObject);
    }

    private void LateUpdate()
    {
        if (handCursor && buttons != null && currentIndex < buttons.Length && buttons[currentIndex])
            PositionHand((RectTransform)buttons[currentIndex].transform);
    }

    public void PositionHand(RectTransform button)
    {
        // Work in canvas space so nested scales and rotated buttons don't change the gap.
        button.GetWorldCorners(corners);
        float left = Mathf.Min(corners[0].x, corners[1].x);
        float height = Vector3.Distance(corners[0], corners[1]);
        handCursor.GetWorldCorners(corners);
        float halfWidth = Mathf.Abs(corners[2].x - corners[0].x) * .5f;
        float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobDistance * .01f;
        Vector3 center = button.TransformPoint(button.rect.center);
        handCursor.position = new Vector3(left - halfWidth - height * (.22f + bob),
            center.y, handCursor.position.z);
    }
}
