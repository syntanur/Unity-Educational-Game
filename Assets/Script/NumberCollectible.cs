using UnityEngine;

public class NumberCollectible : MonoBehaviour
{
    [Header("Number Settings")]
    [Tooltip("Nilai dari angka ini (1 = One, 2 = Two, dst)")]
    public int numberValue;

    [Header("Rotation Settings")]
    public float rotationSpeed = 50f;

    void Update()
    {
        // Membuat objek berputar perlahan agar terlihat interaktif
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectNumber(numberValue);
                
                // Matikan objek ini setelah diambil
                gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning("GameManager tidak ditemukan di scene!");
            }
        }
    }
}
