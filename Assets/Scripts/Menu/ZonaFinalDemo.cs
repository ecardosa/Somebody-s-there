using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class ZonaFinalDemo : MonoBehaviour
{
    public string escenaFinal = "FinalDemo";
    public string tagJugador = "";
    public float duradaFosa = 1.5f;

    bool fet;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (fet) return;

        bool esJugador = !string.IsNullOrEmpty(tagJugador)
            ? other.CompareTag(tagJugador)
            : other.GetComponentInParent<CharacterController>() != null;
        if (!esJugador) return;

        fet = true;
        StartCoroutine(Fosa());
    }

    IEnumerator Fosa()
    {
        GameObject go = new GameObject("FosFinal");
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 500;
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = new Color(0f, 0f, 0f, 0f);
        DontDestroyOnLoad(go);

        float vol = AudioListener.volume;
        float t = 0f;
        while (t < duradaFosa)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duradaFosa);
            img.color = new Color(0f, 0f, 0f, k);
            AudioListener.volume = vol * (1f - k);
            yield return null;
        }

        img.color = Color.black;
        SceneManager.LoadScene(escenaFinal);
        AudioListener.volume = vol;
        Destroy(go, 0.1f);
    }
}
