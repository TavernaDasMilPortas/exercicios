using UnityEngine;

// Permite movimentacao livre do jogador no cenario, de forma fluida.
public class PlayerFreeMovement : MonoBehaviour
{
    public float speed = 5f;

    void Start()
    {
        // Centraliza o jogador no grid, caso o Dijkstra esteja na cena
        if (AIDijkstra.Instance != null)
        {
            // Calcula o centro do grid com base na quantidade de quadrados e no tamanho deles
            float centerX = (AIDijkstra.Instance.size.x * AIDijkstra.Instance.nodeSize) / 2f;
            float centerZ = (AIDijkstra.Instance.size.y * AIDijkstra.Instance.nodeSize) / 2f;
            
            // Reposiciona o jogador (mantendo a altura atual do Y)
            transform.position = new Vector3(centerX, transform.position.y, centerZ);
        }
    }

    void Update()
    {
        // Captura WASD ou Setas
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // Cria o vetor de direcao
        Vector3 direction = new Vector3(horizontal, 0f, vertical).normalized;

        // Move livremente, desconsiderando o snap da grade antiga
        transform.position += direction * speed * Time.deltaTime;
    }
}
