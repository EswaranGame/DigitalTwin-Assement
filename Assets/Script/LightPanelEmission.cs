using UnityEngine;

public class LightPanelEmission : MonoBehaviour
{
    public Renderer panelRenderer;
    public Color emissionColor = Color.white;
    public float intensity = 2.5f;

    private void OnEnable() { SetEmission(true); }
    private void OnDisable() { SetEmission(false); }

    private void SetEmission(bool on)
    {
        var mat = panelRenderer.material;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", on ? emissionColor * intensity : Color.black);
    }
}