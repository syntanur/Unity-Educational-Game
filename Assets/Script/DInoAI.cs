using UnityEngine;
using UnityEngine.AI;

public class DinoAI : MonoBehaviour
{
    public Transform player;
    
    [Header("Visual Correction")]
    [Tooltip("Centang jika model dino berjalan mundur secara visual")]
    public bool rotateModel180 = true;

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (player == null)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");

            if (target != null)
            {
                player = target.transform;
            }
        }

        // Koreksi rotasi visual jika model menghadap ke belakang
        if (rotateModel180)
        {
            Animator animator = GetComponentInChildren<Animator>();
            Transform modelTransform = null;
            if (animator != null && animator.gameObject != gameObject)
            {
                modelTransform = animator.transform;
            }
            else if (transform.childCount > 0)
            {
                modelTransform = transform.GetChild(0);
            }

            if (modelTransform != null)
            {
                modelTransform.Rotate(0, 180f, 0, Space.World);
            }
        }
    }

    void Update()
    {
        if (player != null)
        {
            agent.SetDestination(player.position);
        }
    }
}