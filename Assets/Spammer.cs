using UnityEngine;
using System.Collections.Generic;

public class Spammer : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform player;

    [Header("Configuracoes de Spawn")]
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private float spawnRadius = 5f;

    [Header("Limites de Spawn")]
    [Tooltip("Maximo de inimigos vivos ao mesmo tempo na cena. (0 = infinito)")]
    [SerializeField] private int maxSimultaneousSpawns = 5;
    [Tooltip("Total maximo de inimigos que esse gerador pode criar na partida inteira. (0 = infinito)")]
    [SerializeField] private int maxTotalSpawns = 0; 

    private float timer;
    private int totalSpawnedCount = 0;
    
    // Lista para rastrear os inimigos que ainda estao vivos
    private List<GameObject> activeEnemies = new List<GameObject>();

    void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    void Update()
    {
        if (enemyPrefab == null || player == null)
            return;

        // Limpa da lista os inimigos que ja foram destruidos (mortos)
        activeEnemies.RemoveAll(enemy => enemy == null);

        // Verifica se ja atingiu o limite TOTAL de spawns na partida (se for maior que 0)
        if (maxTotalSpawns > 0 && totalSpawnedCount >= maxTotalSpawns)
            return;

        // Verifica se ja atingiu o limite SIMULTANEO de inimigos vivos (se for maior que 0)
        if (maxSimultaneousSpawns > 0 && activeEnemies.Count >= maxSimultaneousSpawns)
            return;

        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            SpawnEnemy();
            timer = 0f;
        }
    }

    private void SpawnEnemy()
    {
        Vector3 spawnPosition;

        // Se o grid existir, pega um lugar seguro e aleatório no grid.
        // Se não, volta pro sistema antigo de nascer em volta do player.
        if (AIDijkstra.Instance != null)
        {
            spawnPosition = AIDijkstra.Instance.GetRandomValidPosition();
            // Mantém a altura no Y 0 (ou ajustar conforme sua preferência)
            spawnPosition.y = 0f; 
        }
        else
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spawnRadius;
            spawnPosition = player.position + new Vector3(offset.x, 0f, offset.y);
        }

        GameObject newEnemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        
        activeEnemies.Add(newEnemy);
        totalSpawnedCount++;
    }
}
