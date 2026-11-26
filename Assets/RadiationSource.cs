using UnityEngine;

// Anexe este script aos objetos que vão emitir radiação.
// O AStar vai buscar automaticamente todos os objetos na cena que tiverem este script!
public class RadiationSource : MonoBehaviour
{
    [Tooltip("Define a força da radiação na distância 0.")]
    public int maxDanger = 8;
    
    [Tooltip("Define o perigo a 1 nó de distância.")]
    public int dangerDist1 = 5;
    
    [Tooltip("Define o perigo a 2 nós de distância.")]
    public int dangerDist2 = 3;
    
    [Tooltip("Define o perigo a 3 nós de distância.")]
    public int dangerDist3 = 1;
}
