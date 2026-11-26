using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Tooltip("O jogador que a camera deve seguir. Se ficar vazio, ela procura automaticamente pela tag 'Player'.")]
    public Transform target;
    
    [Tooltip("A posicao da camera em relacao ao jogador. Y = altura.")]
    public Vector3 offset = new Vector3(0f, 15f, 0f); // 15 metros acima
    
    [Tooltip("Velocidade da suavizacao da camera.")]
    public float smoothSpeed = 10f;

    void Start()
    {
        // Tenta achar o jogador automaticamente se nao tiver sido arrastado no Inspector
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }
        
        // Como você quer a visão de cima como um tabuleiro, garantimos que a câmera aponte 90 graus para o chão
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Calcula onde a câmera quer estar (posição do jogador + deslocamento de altura)
        Vector3 desiredPosition = target.position + offset;
        
        // Interpola suavemente a câmera da posição atual para a posição desejada
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}
