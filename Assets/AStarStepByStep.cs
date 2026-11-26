using System.Collections.Generic;
using System.Collections;
using UnityEngine;

// A* usa G (custo real) + H (estimativa ao destino) para priorizar os nos.
public class AStarStepByStep : MonoBehaviour
{
    public enum CharacterType { Normal, Robot, Civilian }

    private class Node
    {
        public int x, y;
        public int cost;
        public int g = int.MaxValue;
        public int h;
        public int radiationCost; // Nível de radiação do nó
        public Node parent;
        public State state;
        public int f { get { return g == int.MaxValue ? int.MaxValue : g + h; } }
    }

    private enum State { None, Open, Closed, Path }

    [Header("Grid")]
    public float nodeSize = 1f;
    public Vector2Int size = new Vector2Int(20, 20);
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float obstacleHeight = 1f;
    [SerializeField] private bool showGridGizmos = true;

    [Header("Navigation")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform targetPoint;
    [SerializeField] private Transform player;
    [SerializeField] private float playerMoveSpeed = 3f;
    [SerializeField] private bool automatic = true;

    private Node[,] nodes;
    private readonly List<Node> openNodes = new List<Node>();
    private readonly List<Node> pathNodes = new List<Node>();
    private Node targetNode;
    private bool finished;
    private float nextRadiationUpdateTime = 0f;
    private Coroutine playerMovement;
    
    private CharacterType lastCharacterType = CharacterType.Normal;
    
    // Variável para a expansão da radiação no tempo
    private float radiationTimer = 0f;
    private int activeRadiationRange = 3; 

    void Start()
    {
        activeRadiationRange = 0; // Começa sem radiação ou só a origem
        radiationTimer = 0f;

        CreateGrid();
        UpdateRadiationCosts();
        ResetSearch();
    }

    void Update()
    {
        // Expande o alcance da radiação em níveis inteiros com o tempo (a cada 3.3 segundos)
        if (activeRadiationRange < 3)
        {
            radiationTimer += Time.deltaTime;
            if (radiationTimer > 3.3f)
            {
                radiationTimer = 0f;
                activeRadiationRange++;
            }
        }

        CharacterType currentType = GetCurrentCharacterType();
        bool typeChanged = (currentType != lastCharacterType);
        if (typeChanged) lastCharacterType = currentType;

        // Atualiza a radiação e recalcula a rota a cada 0.5s ou se o tipo mudar
        if (Time.time >= nextRadiationUpdateTime || typeChanged)
        {
            nextRadiationUpdateTime = Time.time + 0.5f;
            UpdateRadiationCosts();
            
            if (playerMovement != null)
            {
                StopCoroutine(playerMovement);
                playerMovement = null;
            }
            ResetSearch();
        }

        if (Input.GetKey(KeyCode.Space)) StepSearch();
        if (Input.GetKeyDown(KeyCode.R)) ResetSearch();
        
        if (automatic && !finished)
        {
            while (!finished) StepSearch();
        }
    }

    private CharacterType GetCurrentCharacterType()
    {
        if (player != null)
        {
            PlayerRadiationData prd = player.GetComponent<PlayerRadiationData>();
            if (prd != null) return prd.characterType;
        }
        return CharacterType.Normal;
    }

    private Color GetPathColor()
    {
        CharacterType type = GetCurrentCharacterType();
        if (type == CharacterType.Robot) return Color.blue;
        if (type == CharacterType.Civilian) return Color.cyan; 
        return new Color(0.6f, 0f, 1f); // Roxo
    }

    void CreateGrid()
    {
        nodes = new Node[size.x, size.y];
        for (int x = 0; x < size.x; x++)
        for (int y = 0; y < size.y; y++)
        {
            Node node = new Node();
            node.x = x;
            node.y = y;
            node.cost = IsWalkable(NodeToWorld(x, y)) ? 1 : int.MaxValue;
            nodes[x, y] = node;
        }
    }

    public void UpdateRadiationCosts()
    {
        if (nodes == null) return;

        for (int x = 0; x < size.x; x++)
        for (int y = 0; y < size.y; y++)
        {
            nodes[x, y].radiationCost = 0;
        }

        // Se fora do play, radiação tem alcance total (3) para vermos no editor.
        int maxRange = Application.isPlaying ? activeRadiationRange : 3;

        RadiationSource[] sources = FindObjectsOfType<RadiationSource>();

        foreach (RadiationSource source in sources)
        {
            if (source == null) continue;
            Node sourceNode = WorldToNode(source.transform.position);

            for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
            {
                if (nodes[x, y].cost == int.MaxValue) continue;

                int dist = Distance(nodes[x, y], sourceNode);
                int danger = 0;

                // Aplica radiação EXATA (sem multiplicar por floats) apenas até o raio ativo no momento
                if (dist <= maxRange)
                {
                    if (dist == 0) danger = source.maxDanger;
                    else if (dist == 1) danger = source.dangerDist1;
                    else if (dist == 2) danger = source.dangerDist2;
                    else if (dist == 3) danger = source.dangerDist3;
                }

                nodes[x, y].radiationCost += danger;
            }
        }
    }

    [ContextMenu("Reiniciar busca")]
    public void ResetSearch()
    {
        if (nodes == null || size.x <= 0 || size.y <= 0) return;
        openNodes.Clear();
        pathNodes.Clear();
        finished = false;

        for (int x = 0; x < size.x; x++)
        for (int y = 0; y < size.y; y++)
        {
            nodes[x, y].g = int.MaxValue;
            nodes[x, y].h = 0;
            nodes[x, y].parent = null;
            nodes[x, y].state = State.None;
        }

        Transform currentStart = player != null ? player : (startPoint != null ? startPoint : transform);
        Node start = WorldToNode(currentStart.position);
        targetNode = WorldToNode(targetPoint != null ? targetPoint.position : transform.position);
        
        if (start.cost == int.MaxValue || targetNode.cost == int.MaxValue)
        {
            finished = true;
            return;
        }

        start.g = 0;
        start.h = Distance(start, targetNode);
        start.state = State.Open;
        openNodes.Add(start);
    }

    [ContextMenu("Proximo passo")]
    public void StepSearch()
    {
        if (finished) return;

        Node current = GetBestOpenNode();
        if (current == null)
        {
            finished = true;
            return;
        }

        openNodes.Remove(current);
        current.state = State.Closed;
        if (current == targetNode)
        {
            finished = true;
            CreatePath();
            MovePlayerAlongPath();
            return;
        }

        foreach (Node neighbor in GetNeighbors(current))
        {
            if (neighbor.cost == int.MaxValue || neighbor.state == State.Closed) continue;
            
            int appliedRadiation = neighbor.radiationCost;
            CharacterType currentType = GetCurrentCharacterType();
            
            if (currentType == CharacterType.Robot) appliedRadiation /= 2;
            else if (currentType == CharacterType.Civilian) appliedRadiation *= 2;

            int newG = current.g + neighbor.cost + appliedRadiation;
            
            if (newG >= neighbor.g) continue;

            neighbor.g = newG;
            neighbor.h = Distance(neighbor, targetNode);
            neighbor.parent = current;
            if (neighbor.state != State.Open)
            {
                neighbor.state = State.Open;
                openNodes.Add(neighbor);
            }
        }
    }

    Node GetBestOpenNode()
    {
        Node best = null;
        foreach (Node node in openNodes)
        {
            if (best == null || node.f < best.f || (node.f == best.f && node.h < best.h)) best = node;
        }
        return best;
    }

    IEnumerable<Node> GetNeighbors(Node node)
    {
        if (node.x > 0) yield return nodes[node.x - 1, node.y];
        if (node.x + 1 < size.x) yield return nodes[node.x + 1, node.y];
        if (node.y > 0) yield return nodes[node.x, node.y - 1];
        if (node.y + 1 < size.y) yield return nodes[node.x, node.y + 1];
    }

    int Distance(Node a, Node b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    void CreatePath()
    {
        for (Node node = targetNode; node != null; node = node.parent)
        {
            node.state = State.Path;
            pathNodes.Add(node);
        }
        pathNodes.Reverse();
    }

    public void MovePlayerAlongPath()
    {
        // Se estivermos fora do PlayMode, não podemos usar Coroutine!
        if (!Application.isPlaying) return;

        if (pathNodes.Count == 0) return;
        if (player == null) player = transform;

        if (playerMovement != null) StopCoroutine(playerMovement);
        playerMovement = StartCoroutine(MovePlayerOnPath());
    }

    IEnumerator MovePlayerOnPath()
    {
        int startIndex = 0;
        if (pathNodes.Count > 1) startIndex = 1; // ignora o nó atual
        
        for (int i = startIndex; i < pathNodes.Count; i++)
        {
            Node node = pathNodes[i];
            Vector3 destination = NodeToWorld(node.x, node.y);
            destination.y = player.position.y;

            while (Vector3.Distance(player.position, destination) > 0.01f)
            {
                player.position = Vector3.MoveTowards(player.position, destination, playerMoveSpeed * Time.deltaTime);
                yield return null;
            }
            player.position = destination;
        }
        playerMovement = null;
    }

    Node WorldToNode(Vector3 world)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(world.x / nodeSize), 0, size.x - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(world.z / nodeSize), 0, size.y - 1);
        return nodes[x, y];
    }

    Vector3 NodeToWorld(int x, int y)
    {
        return new Vector3(x * nodeSize, 0, y * nodeSize);
    }

    bool IsWalkable(Vector3 center)
    {
        Vector3 halfExtents = new Vector3(nodeSize * .45f, obstacleHeight * .5f, nodeSize * .45f);
        return !Physics.CheckBox(center, halfExtents, Quaternion.identity, obstacleMask);
    }

    void OnDrawGizmos()
    {
        if (!showGridGizmos || size.x <= 0 || size.y <= 0) return;
        
        // Se estivermos editando no Editor fora do play
        if (!Application.isPlaying)
        {
            if (nodes == null || nodes.GetLength(0) != size.x || nodes.GetLength(1) != size.y)
                CreateGrid();
            
            UpdateRadiationCosts();

            // Roda o A* instantaneamente no Editor para desenhar o caminho
            ResetSearch();
            while (!finished) StepSearch();
        }

        for (int x = 0; x < size.x; x++)
        for (int y = 0; y < size.y; y++)
        {
            Node node = nodes == null ? null : nodes[x, y];
            bool walkable = node == null ? IsWalkable(NodeToWorld(x, y)) : node.cost != int.MaxValue;
            Gizmos.color = GetColor(node, walkable);
            Gizmos.DrawCube(NodeToWorld(x, y), new Vector3(nodeSize * .9f, .05f, nodeSize * .9f));
        }

        // Desenha a linha conectando os caminhos, igual você veria no Play
        if (pathNodes != null && pathNodes.Count > 1)
        {
            Gizmos.color = GetPathColor();
            for (int i = 0; i < pathNodes.Count - 1; i++)
            {
                Vector3 p1 = NodeToWorld(pathNodes[i].x, pathNodes[i].y);
                Vector3 p2 = NodeToWorld(pathNodes[i+1].x, pathNodes[i+1].y);
                
                p1.y = 1.0f;
                p2.y = 1.0f;
                
                Gizmos.DrawLine(p1, p2);
            }
        }
    }

    Color GetColor(Node node, bool walkable)
    {
        if (!walkable) return new Color(0, 0, 0, 0.8f);
        
        if (node != null && node.state == State.Path) return GetPathColor();

        if (node == null) return new Color(0, 1, 0, .25f); 

        // Cores únicas com muito contraste para cada peso de radiação
        if (node.radiationCost == 0) 
            return new Color(0, 1, 0, 0.25f); // Verde (Seguro)
        else if (node.radiationCost <= 2) 
            return new Color(1f, 1f, 0f, 0.6f); // Amarelo (peso 1)
        else if (node.radiationCost <= 4) 
            return new Color(1f, 0.5f, 0f, 0.7f); // Laranja (peso 3)
        else if (node.radiationCost <= 7) 
            return new Color(0.8f, 0f, 0f, 0.8f); // Vermelho Escuro (peso 5)
        else 
            return new Color(0.35f, 0f, 0.2f, 0.9f); // Vinho (peso 8 ou mais)
    }
}
