using UnityEngine;
using System.Collections.Generic;

// Maquina de Estados Finitos para um inimigo de tower defense.
public class IABehavior : MonoBehaviour
{
    public enum State
    {
        Walk,
        Retreat,
        Die,
        Stunned,
        Fast
    }

    [Header("Settings")]
    public GameObject target;
    public float speed = 2f;
    public float retreatSpeed = 3f;
    public float retreatDuration = 0.5f;
    public float stunDuration = 1.5f;
    public float fastSpeed = 4.5f;
    public int health = 3;

    private State currentState;
    private Rigidbody body;
    private float retreatTimer;
    private float stunTimer;

    // --- VARIÁVEIS DE PATHFINDING (Dijkstra) ---
    private List<Vector3> currentPath;
    private int pathIndex = 0;
    private float pathUpdateTimer = 0f;
    private float pathUpdateInterval = 0.5f; // Recalcula a rota a cada meio segundo

    void Start()
    {
        body = GetComponent<Rigidbody>();

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player;
            }
        }

        ChangeState(health <= 1 ? State.Fast : State.Walk);
    }

    void FixedUpdate()
    {
        switch (currentState)
        {
            case State.Walk:
                TickWalk(speed);
                break;
            case State.Fast:
                TickWalk(fastSpeed); // Fast usa a mesma lógica, só muda a velocidade
                break;
            case State.Retreat:
                TickRetreat();
                break;
            case State.Die:
                TickDie();
                break;
            case State.Stunned:
                TickStunned();
                break;
        }
    }

    // A lógica de andar agora usa o Dijkstra e aceita a velocidade como parâmetro
    void TickWalk(float currentSpeed)
    {
        if (target == null) return;
        
        // Verifica transição para Fast caso a vida caia (se já não estiver no Fast)
        if (health <= 1 && currentState == State.Walk)
        {
            ChangeState(State.Fast);
            return;
        }

        // 1. Atualizar o caminho de tempos em tempos para perseguir o jogador
        pathUpdateTimer += Time.fixedDeltaTime;
        if (pathUpdateTimer >= pathUpdateInterval || currentPath == null)
        {
            UpdatePath();
        }

        // 2. Se houver caminho, andar até o próximo ponto
        if (currentPath != null && pathIndex < currentPath.Count)
        {
            Vector3 destination = currentPath[pathIndex];
            destination.y = body.position.y; // Mantém a altura do inimigo

            // Se chegou bem perto do centro do "nó" (quadrado), avança pro próximo nó
            if (Vector3.Distance(transform.position, destination) < 0.2f)
            {
                pathIndex++;
            }
            else
            {
                Vector3 direction = destination - transform.position;
                direction.y = 0f;
                body.linearVelocity = direction.normalized * currentSpeed;
            }
        }
        else
        {
            // Se o alvo estiver na mesma célula, ou caminho nulo, vai direto pro alvo (fallback)
            Vector3 direction = target.transform.position - transform.position;
            direction.y = 0f;
            body.linearVelocity = direction.normalized * currentSpeed;
        }
    }

    void UpdatePath()
    {
        pathUpdateTimer = 0f;
        if (AIDijkstra.Instance != null)
        {
            currentPath = AIDijkstra.Instance.GetInstantPath(transform.position, target.transform.position);
            
            // Se o caminho só tem 1 nó, significa que o inimigo e o jogador estão no MESMO quadrado!
            // Nesse caso, anulamos o caminho do grid para ele ignorar o centro do quadrado e 
            // ir em linha reta caçar o jogador fisicamente.
            if (currentPath != null && currentPath.Count <= 1)
            {
                currentPath = null;
            }
            else if (currentPath != null)
            {
                pathIndex = 1; // Ignora o nó 0 (que é onde o inimigo já está)
            }
        }
    }

    void TickRetreat()
    {
        if (target == null)
        {
            ChangeState(health <= 1 ? State.Fast : State.Walk);
            return;
        }

        Vector3 direction = transform.position - target.transform.position;
        direction.y = 0f;
        body.linearVelocity = direction.normalized * retreatSpeed;
        
        retreatTimer += Time.fixedDeltaTime;
        if (retreatTimer >= retreatDuration)
        {
            ChangeState(health <= 1 ? State.Fast : State.Walk);
        }
    }

    void TickStunned()
    {
        body.linearVelocity = Vector3.zero;
        
        stunTimer += Time.fixedDeltaTime;
        if (stunTimer >= stunDuration)
        {
            ChangeState(health <= 1 ? State.Fast : State.Walk);
        }
    }

    void TickFast()
    {
        // Removido o conteúdo original de TickFast pois agora ele é redirecionado 
        // para o TickWalk(fastSpeed) no switch case, reaproveitando a IA de grid.
    }

    void TickDie()
    {
        Destroy(gameObject);
    }

    public void TakeDamage(int damage)
    {
        health -= damage;

        if (health <= 0)
        {
            ChangeState(State.Die);
        }
        else
        {
            ChangeState(State.Stunned);
        }
    }

    void ChangeState(State newState)
    {
        if (currentState == State.Die) return;
        
        currentState = newState;

        if (newState == State.Retreat)
        {
            retreatTimer = 0f;
        }
        else if (newState == State.Stunned)
        {
            stunTimer = 0f;
        }
        else if (newState == State.Walk || newState == State.Fast)
        {
            // Força a recalcular a rota ao entrar/voltar para estados de perseguição
            pathUpdateTimer = pathUpdateInterval; 
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject == target)
        {
            ChangeState(State.Retreat);
        }
    }

    void OnParticleCollision(GameObject other)
    {
        TakeDamage(1);
    }
}
