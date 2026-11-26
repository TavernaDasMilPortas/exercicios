using UnityEngine;

// Anexe este script ao jogador para mudar o tipo de personagem (Robô, Civil, Normal).
// O AStarStepByStep vai ler este valor toda vez que recalcular a rota.
public class PlayerRadiationData : MonoBehaviour
{
    [Tooltip("Define como o jogador reage à radiação. O A* lê este valor dinamicamente.")]
    public AStarStepByStep.CharacterType characterType = AStarStepByStep.CharacterType.Normal;
}
