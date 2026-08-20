using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDeath : MonoBehaviour
{
    private bool isDead = false;

    private void OnTriggerEnter(Collider other)
    {
        CheckCollision(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        CheckCollision(collision.gameObject);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        CheckCollision(hit.gameObject);
    }

    private void CheckCollision(GameObject other)
    {
        if (isDead) return;

        if (GameManager.Instance != null && GameManager.Instance.IsSortingActive)
            return;

        // Cek jika menabrak Dino (memiliki tag Enemy atau namanya mengandung 'dino')
        if (other.CompareTag("Enemy") || other.name.ToLower().Contains("dino"))
        {
            isDead = true;
            Debug.Log("Player Mati! Menampilkan Game Over...");

            // Sembunyikan visual player agar terlihat seperti hancur/hilang
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                r.enabled = false;
            }

            // Tampilkan UI Game Over melalui GameManager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ShowGameOverUI();
            }
            else
            {
                // Fallback jika GameManager tidak ada di scene
                PlayerMovement.canMove = false;
                MouseLook.canLook = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}