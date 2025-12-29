using UnityEngine;
using UnityEngine.UIElements;

public class FpsOverlayController : MonoBehaviour
{
    private const float UpdateInterval = 0.25f;

    private UIDocument document;
    private VisualElement root;
    private Label label;

    private float accum;
    private int frames;
    private float timeleft;

    private void Awake()
    {
        document = GetComponent<UIDocument>();
        timeleft = UpdateInterval;

        if (document != null)
        {
            root = document.rootVisualElement;
            label = root?.Q<Label>("fps-label");
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        timeleft -= dt;
        accum += dt;
        frames++;

        if (timeleft <= 0f)
        {
            float fps = frames > 0 && accum > 0f ? frames / accum : 0f;
            if (label != null)
                label.text = "FPS: " + Mathf.RoundToInt(fps);

            timeleft = UpdateInterval;
            accum = 0f;
            frames = 0;
        }
    }

    public void SetVisible(bool visible)
    {
        if (root == null) return;
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
