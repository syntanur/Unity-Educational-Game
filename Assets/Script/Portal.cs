using UnityEngine;

public class Portal : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.AreAllNumbersCollected())
                {
                    Debug.Log("Player memasuki portal dan mengaktifkan minigame!");
                    GameManager.Instance.ShowSortingUI();
                }
                else
                {
                    Debug.Log("Kumpulkan semua angka terlebih dahulu!");
                    // Kita bisa tambahkan feedback visual atau teks jika diperlukan
                }
            }
            else
            {
                Debug.LogWarning("GameManager tidak ditemukan!");
            }
        }
    }
}