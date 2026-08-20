using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenu : MonoBehaviour
{
    [Header("Music Toggle Settings")]
    [Tooltip("Opsional: Hubungkan teks tombol musik di sini jika ingin otomatis memperbarui status ON/OFF")]
    public TMP_Text musicButtonText;

    private void Start()
    {
        UpdateMusicButtonText();
    }

    public void PlayGame()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.PlayButtonSound();

        SceneManager.LoadScene("GamePlay");
    }

    public void ToggleMusic()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ToggleMusic();
            UpdateMusicButtonText();
        }
    }

    private void UpdateMusicButtonText()
    {
        if (musicButtonText != null && GameManager.Instance != null)
        {
            musicButtonText.text = GameManager.Instance.IsMuted
                ? "MUSIC: OFF"
                : "MUSIC: ON";
        }
    }
}