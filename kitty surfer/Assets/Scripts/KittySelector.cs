using UnityEngine;

public class KittySelector : MonoBehaviour
{
    private const string KittyKey = "KittySurfer.SelectedKitty";

    [Header("Models")]
    [SerializeField] private Transform original;
    [SerializeField] private Animator fatCatPrefab;

    [Header("Fat Cat Coats")]
    [SerializeField] private Material white;
    [SerializeField] private Material black;
    [SerializeField] private Material calico;

    private PlayerController player;
    private Animator originalAnimator;
    private Animator fatCatAnimator;
    private SkinnedMeshRenderer fatCatRenderer;

    public KittyType Selected { get; private set; }
    public SkinnedMeshRenderer[] ActiveRenderers { get; private set; }

    public void Restore()
    {
        player = GetComponent<PlayerController>();
        originalAnimator = original.GetComponent<Animator>();
        fatCatAnimator = Instantiate(fatCatPrefab, transform, false);
        fatCatRenderer = fatCatAnimator.GetComponent<SkinnedMeshRenderer>();
        KittyType savedKitty = (KittyType)PlayerPrefs.GetInt(KittyKey, 0);
        Apply(savedKitty);
    }

    public void Select(KittyType kitty)
    {
        Apply(kitty);
        PlayerPrefs.SetInt(KittyKey, (int)Selected);
        PlayerPrefs.Save();
    }

    private Material GetCoat(KittyType kitty)
    {
        switch (kitty)
        {
            case KittyType.White: return white;
            case KittyType.Black: return black;
            case KittyType.Calico: return calico;
            default: return null;
        }
    }

    private void Apply(KittyType kitty)
    {
        Material coat = GetCoat(kitty);
        bool useOriginal = coat == null;
        Animator activeAnimator;
        if (useOriginal)
        {
            Selected = KittyType.Original;
            activeAnimator = originalAnimator;
        }
        else
        {
            Selected = kitty;
            fatCatRenderer.sharedMaterial = coat;
            activeAnimator = fatCatAnimator;
        }

        original.gameObject.SetActive(useOriginal);
        fatCatAnimator.gameObject.SetActive(!useOriginal);
        player.SetAnimator(activeAnimator);
        // Collect visible meshes after activation so hit flashes follow the selected model.
        ActiveRenderers = activeAnimator.GetComponentsInChildren<SkinnedMeshRenderer>();
    }

    // Only copy the visual, never the gameplay player or its shield.
    public Animator CreatePreview(KittyType kitty, Vector3 position)
    {
        Material coat = GetCoat(kitty);
        Animator source = coat == null ? originalAnimator : fatCatPrefab;
        Animator model = Instantiate(source, position, Quaternion.identity);
        if (coat != null)
            model.GetComponent<SkinnedMeshRenderer>().sharedMaterial = coat;
        model.gameObject.SetActive(true);
        model.Rebind();
        model.Update(0f);
        return model;
    }
}
