using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// On pointer enter: squash/stretch + white flash, then the text stays highlighted
/// (translucent white) and your animation loops until the pointer leaves.
/// </summary>
public class ButtonHoverSquash : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

    [Header("1. Squash & Stretch")]
    [Tooltip("Scale at the peak of the squash. X > 1 stretches, Y < 1 squashes.")]
    [SerializeField] private Vector2 peakScale = new Vector2(1.12f, 0.88f);

    [Tooltip("Length of the squash in seconds (0.12 is about 7 frames at 60 FPS).")]
    [SerializeField] private float squashDuration = 0.12f;

    [Header("2. Flash + Highlight")]
    [Tooltip("Material using the UI/Flash shader. A private copy is made per button.")]
    [SerializeField] private Material flashMaterial;

    [Tooltip("How long the flash takes to fade down to the highlight level, in seconds.")]
    [SerializeField] private float flashDuration = 0.1f;

    [Tooltip("How white the text stays while hovered (0 = none, 1 = solid white).")]
    [Range(0f, 1f)]
    [SerializeField] private float highlightAmount = 0.35f;

    [Tooltip("How long the highlight takes to fade out after the pointer leaves, in seconds.")]
    [SerializeField] private float fadeOutDuration = 0.08f;

    [Header("3. Your animation (loops while hovered)")]
    [Tooltip("Animator on this object (auto-filled if left empty).")]
    [SerializeField] private Animator animator;

    [Tooltip("Exact name of the Animator state that holds your looping bounce clip.")]
    [SerializeField] private string bounceStateName = "Bounce";

    [Tooltip("Exact name of the empty/default state to return to when the pointer leaves.")]
    [SerializeField] private string idleStateName = "Idle";

    [Tooltip("Extra wait after the flash before the animation starts, in seconds.")]
    [SerializeField] private float animationDelay = 0f;

    [Header("4. Pointer arrow")]
    [Tooltip("The arrow next to this button. It stretches in on hover and hides on exit.")]
    [SerializeField] private PointerArrow arrow;

    private RectTransform rect;
    private Graphic graphic;
    private Material runtimeMaterial;
    private Vector3 baseScale;
    private int bounceStateHash;
    private int idleStateHash;
    private float currentFlash;
    private Coroutine routine;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        rect = (RectTransform)transform;
        graphic = GetComponent<Graphic>();
        baseScale = rect.localScale;
        bounceStateHash = Animator.StringToHash(bounceStateName);
        idleStateHash = Animator.StringToHash(idleStateName);

        if (animator == null) animator = GetComponent<Animator>();

        // Each button gets its own material instance so flashing one doesn't flash them all.
        if (graphic != null && flashMaterial != null)
        {
            runtimeMaterial = new Material(flashMaterial);
            graphic.material = runtimeMaterial;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        StopRoutines();
        ResetScale();
        PlayIdle();
        if (arrow != null) arrow.Show();
        routine = StartCoroutine(Play());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Cancel anything pending, stop the loop, and fade the highlight out.
        StopRoutines();
        ResetScale();
        PlayIdle();
        if (arrow != null) arrow.Hide();
        fadeRoutine = StartCoroutine(FadeOutHighlight());
    }

    private IEnumerator Play()
    {
        float t = 0f;
        float effectLength = Mathf.Max(squashDuration, flashDuration);

        // Squash/stretch + flash (fades from full white down to the highlight level)
        while (t < effectLength)
        {
            t += Time.unscaledDeltaTime;

            float n = Mathf.Clamp01(t / squashDuration);
            float amount = Mathf.Sin(n * Mathf.PI);   // 0 -> 1 -> 0
            SetScale(Mathf.Lerp(1f, peakScale.x, amount), Mathf.Lerp(1f, peakScale.y, amount));

            float f = 1f - Mathf.Clamp01(t / flashDuration);
            SetFlash(Mathf.Lerp(highlightAmount, 1f, f));

            yield return null;
        }

        ResetScale();
        SetFlash(highlightAmount);   // hold the highlight while hovered

        if (animationDelay > 0f)
            yield return new WaitForSecondsRealtime(animationDelay);

        // Start your spritesheet animation. The clip's Loop Time keeps it going
        // until OnPointerExit sends the Animator back to Idle.
        if (animator != null && animator.isActiveAndEnabled)
            animator.Play(bounceStateHash, 0, 0f);

        routine = null;
    }

    private IEnumerator FadeOutHighlight()
    {
        float start = currentFlash;
        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            SetFlash(Mathf.Lerp(start, 0f, Mathf.Clamp01(t / fadeOutDuration)));
            yield return null;
        }

        SetFlash(0f);
        fadeRoutine = null;
    }

    private void PlayIdle()
    {
        if (animator != null && animator.isActiveAndEnabled)
            animator.Play(idleStateHash, 0, 0f);
    }

    private void StopRoutines()
    {
        if (routine != null) StopCoroutine(routine);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        routine = null;
        fadeRoutine = null;
    }

    private void SetScale(float x, float y)
    {
        rect.localScale = new Vector3(baseScale.x * x, baseScale.y * y, baseScale.z);
    }

    private void SetFlash(float amount)
    {
        currentFlash = Mathf.Clamp01(amount);
        if (runtimeMaterial != null) runtimeMaterial.SetFloat(FlashAmountId, currentFlash);
    }

    private void ResetScale()
    {
        if (rect != null) rect.localScale = baseScale;
    }

    private void OnDisable()
    {
        if (arrow != null) arrow.HideImmediate();
        StopRoutines();
        ResetScale();
        SetFlash(0f);
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }
}