using UnityEngine;
using UnityEngine.AI;

public class NPCNavMeshPatrol : MonoBehaviour
{
   [Header("Patrol")]
public Transform[] waypoints;

[Header("Player")]
public Transform player;

[Header("Movement")]
public float patrolSpeed = 1.5f;
public float chaseSpeed = 2.5f;

[Header("Detection")]
public float detectionRange = 10f;
public float chaseRange = 5f;
public float catchRange = 2f;
public float loseRange = 12f;

[Header("Idle")]
public float idleDuration = 2f;

[Header("Visual Correction")]
[Tooltip("Centang jika model dino berjalan mundur secara visual")]
public bool rotateModel180 = true;

[Header("Patrol Settings")]
public bool useRandomPatrol = true;
public float randomPatrolRadius = 25f;

private NavMeshAgent agent;
private Animator animator;

private int currentWaypoint = 0;
private float stuckTimer = 0f;
private float idleTimer;
private bool hasGameOver = false;
private float investigateTimer;
public float investigateTime = 1.5f;
public enum AIState
{
    Idle,
    Patrol,
    Investigasi,
    Peringatan,
    Menangkap
}

[SerializeField]
private AIState currentState = AIState.Idle;

    private void Start()
    {
        // Paksa patroli acak agar tidak menggunakan waypoints di Inspector yang mungkin hanya ada di luar labirin
        useRandomPatrol = true;

        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (agent == null)
        {
            Debug.LogError("NavMeshAgent tidak ditemukan!");
            return;
        }

        // Cari player secara otomatis jika belum di-assign
        if (player == null)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");
            if (target != null)
            {
                player = target.transform;
            }
        }

        // Perkecil radius NavMeshAgent & SEMUA kolider fisik (di root maupun anak-anaknya)
        // agar dino muat masuk lorong labirin yang sempit dan tidak terhambat fisika tabrakan.
        if (agent != null)
        {
            agent.radius = 0.2f;       // Sangat kecil agar muat di gang tersempit sekalipun
        }

        Collider[] allColliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in allColliders)
        {
            // Jangan jadikan trigger agar player tetap bisa menyentuh dino untuk game over,
            // tetapi perkecil ukurannya agar tidak menabrak tembok labirin.
            if (col is CapsuleCollider capsule)
            {
                capsule.radius = 0.2f;
            }
            else if (col is BoxCollider box)
            {
                box.size = new Vector3(0.4f, box.size.y, 0.4f);
            }
            else if (col is SphereCollider sphere)
            {
                sphere.radius = 0.2f;
            }
        }

        // Snap agent ke NavMesh terdekat agar tidak stuck melayang/di luar area
        NavMeshHit navHit;
        if (NavMesh.SamplePosition(transform.position, out navHit, 15.0f, NavMesh.AllAreas))
        {
            transform.position = navHit.position;
            agent.Warp(navHit.position);
        }

        // Koreksi rotasi visual jika model menghadap ke belakang
        if (rotateModel180)
        {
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

        agent.speed = patrolSpeed;

        // Cek konektivitas NavMesh di dalam labirin
        GameObject testTarget = GameObject.Find("One");
        if (testTarget != null)
        {
            NavMeshHit testHit;
            if (NavMesh.SamplePosition(testTarget.transform.position, out testHit, 5.0f, NavMesh.AllAreas))
            {
                Debug.Log("NavMesh OK: Terdeteksi di dalam labirin pada posisi objek 'One'.");
            }
            else
            {
                Debug.LogError("PERINGATAN: NavMesh TIDAK terdeteksi di dalam labirin! Dino TIDAK akan bisa masuk lorong. Silakan lakukan 'Bake' ulang NavMesh di Unity Editor (Window > AI > Navigation > Bake).");
            }
        }

agent.isStopped = true;
    }

private void Update()
{
    if (player == null || agent == null)
        return;

    float distanceToPlayer = Vector3.Distance(transform.position, player.position);

    if (animator != null)
    {
        animator.SetFloat("Speed", agent.velocity.magnitude);
    }

    switch (currentState)
    {
        case AIState.Idle:

            IdleState(distanceToPlayer);

            break;

        case AIState.Patrol:

            PatrolState(distanceToPlayer);

            break;

        case AIState.Investigasi:

            InvestigasiState(distanceToPlayer);

            break;

        case AIState.Peringatan:

            PeringatanState(distanceToPlayer);

            break;

        case AIState.Menangkap:

            MenangkapState();

            break;
    
    }
}
private void ChangeState(AIState newState)
{
    if (currentState == newState)
        return;

    currentState = newState;

    Debug.Log("State -> " + currentState);

    switch (currentState)
    {
        case AIState.Idle:

            agent.isStopped = true;
            idleTimer = idleDuration;

            break;

        case AIState.Patrol:

            agent.isStopped = false;
            agent.speed = patrolSpeed;
            if(animator != null)
{
    animator.SetBool("SeePlayer", false);
    animator.SetBool("LostPlayer", false);
}
            GoToNextWaypoint();

            break;

        case AIState.Investigasi:

            agent.isStopped = true;

            break;

        case AIState.Peringatan:

            agent.isStopped = false;
            agent.speed = chaseSpeed;

            break;

        case AIState.Menangkap:

            agent.isStopped = true;

            break;
    }
}
private void IdleState(float distanceToPlayer)
{
    idleTimer -= Time.deltaTime;

    if (distanceToPlayer <= detectionRange)
    {
        ChangeState(AIState.Investigasi);
        return;
    }

    if (idleTimer <= 0)
    {
        ChangeState(AIState.Patrol);
    }
}
private void PatrolState(float distanceToPlayer)
{
    // Jika player mulai terlihat, masuk investigasi
    if (distanceToPlayer <= detectionRange)
    {
        ChangeState(AIState.Investigasi);
        return;
    }

    // Cek apakah Dino stuck
    bool isStuck = false;

    if (agent.hasPath && agent.velocity.sqrMagnitude < 0.05f)
    {
        stuckTimer += Time.deltaTime;

        if (stuckTimer > 1.2f)
        {
            isStuck = true;
            stuckTimer = 0f;

            Debug.Log("Dino stuck, mencari jalur baru...");
        }
    }
    else
    {
        stuckTimer = 0f;
    }

    bool hasReached =
        !agent.pathPending &&
        agent.remainingDistance <= agent.stoppingDistance + 0.5f;

    bool invalidPath =
        agent.pathStatus == NavMeshPathStatus.PathInvalid ||
        agent.pathStatus == NavMeshPathStatus.PathPartial;

    if (hasReached || isStuck || !agent.hasPath || invalidPath)
    {
        GoToNextWaypoint();
    }
}
private void InvestigasiState(float distanceToPlayer)
{
    // Menghadap ke arah player
    Vector3 lookPos = player.position - transform.position;
    lookPos.y = 0;

    if (lookPos != Vector3.zero)
    {
        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(lookPos),
                Time.deltaTime * 5f);
    }

    // Player semakin dekat -> mulai mengejar
    if (distanceToPlayer <= chaseRange)
    {
        ChangeState(AIState.Peringatan);
        return;
    }

    // Player menjauh -> kembali patroli
    if (distanceToPlayer > detectionRange)
    {
        ChangeState(AIState.Patrol);
    }
}
private void PeringatanState(float distanceToPlayer)
{
    agent.SetDestination(player.position);

    // Jika berhasil menangkap
    if (distanceToPlayer <= catchRange)
    {
        ChangeState(AIState.Menangkap);
        return;
    }

    // Player kabur
    if (distanceToPlayer > loseRange)
    {
        if (animator != null)
        {
            animator.SetBool("SeePlayer", false);
            animator.SetBool("LostPlayer", true);
        }

        ChangeState(AIState.Patrol);
    }
}
private void MenangkapState()
{
    if (hasGameOver)
        return;

    hasGameOver = true;

    agent.isStopped = true;

    Debug.Log("Player Tertangkap!");

    GameManager gameManager = FindObjectOfType<GameManager>();

    if (gameManager != null)
    {
        gameManager.ShowGameOverUI("Kamu tertangkap oleh Dino penjaga labirin!");
    }
}
private void GoToNextWaypoint()
{
    if (agent == null)
        return;

    if (useRandomPatrol || waypoints.Length == 0)
    {
        Vector3 randomPos = GetRandomNavMeshPosition(
            transform.position,
            randomPatrolRadius,
            NavMesh.AllAreas);

        agent.SetDestination(randomPos);
        return;
    }

    if (waypoints.Length == 0)
        return;

    agent.SetDestination(waypoints[currentWaypoint].position);

    currentWaypoint++;

    if (currentWaypoint >= waypoints.Length)
    {
        currentWaypoint = 0;
    }
}

    private Vector3 GetRandomNavMeshPosition(Vector3 origin, float distance, int layermask)
    {
        // Coba cari posisi acak di NavMesh dengan toleransi vertikal yang lebih besar (10f)
        for (int i = 0; i < 30; i++)
        {
            Vector3 randomDirection = Random.insideUnitSphere * distance;
            randomDirection += origin;
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(randomDirection, out navHit, 10.0f, layermask))
            {
                // Hindari memilih posisi yang terlalu dekat dengan posisi saat ini agar dino terus bergerak
                if (Vector3.Distance(origin, navHit.position) > 3f)
                {
                    return navHit.position;
                }
            }
        }

        // Backup plan: jika gagal acak dari origin saat ini, cari titik valid terdekat dulu
        NavMeshHit fallbackHit;
        if (NavMesh.SamplePosition(origin, out fallbackHit, 50.0f, layermask))
        {
            Vector3 randomDirection = Random.insideUnitSphere * distance;
            randomDirection += fallbackHit.position;
            if (NavMesh.SamplePosition(randomDirection, out fallbackHit, 50.0f, layermask))
            {
                return fallbackHit.position;
            }
        }

        return origin;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            loseRange);
    }
}