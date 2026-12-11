using UnityEngine;

/*
 * FISH AND SHIPS - OCEAN (Brandon)
 *
 * Put this on an empty GameObject named "Ocean". On Play it:
 *   - creates a big blue water surface with rolling waves (moved by code)
 *   - hides the gray floor around the boat (Floor's own mesh, not the deck)
 *   - keeps the player on the deck with invisible edges
 */
public class OceanWater : MonoBehaviour
{
    [Header("Water")]
    public float size = 140f;
    [Range(10, 120)] public int resolution = 90;
    [Tooltip("Height of the water surface (deck is around 0)")]
    public float waterLevel = -0.45f;
    public Color waterColor = new Color(0.08f, 0.42f, 0.62f);
    public float waveHeight = 0.18f;
    public float waveLength = 6f;
    public float waveSpeed = 1.2f;

    [Header("Boat")]
    [Tooltip("Hide the gray Floor plane so only the wooden deck shows")]
    public bool hideGrayFloor = true;
    [Tooltip("Stop the player walking off the deck into the water")]
    public bool keepPlayerOnDeck = true;
    [Tooltip("How far in from the deck edge the player can go")]
    public float edgeMargin = 0.4f;

    private Mesh mesh;
    private Vector3[] baseVerts;
    private Vector3[] verts;
    private Transform player;
    private Bounds deckBounds;
    private bool haveDeck;

    void Start()
    {
        BuildMesh();

        GameObject floor = GameObject.Find("Floor");
        if (floor != null)
        {
            // Deck = renderers under Floor (the wooden planks)
            Renderer[] childRenderers = floor.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in childRenderers)
            {
                if (r.gameObject == floor) continue;
                if (!haveDeck) { deckBounds = r.bounds; haveDeck = true; }
                else deckBounds.Encapsulate(r.bounds);
            }
            if (hideGrayFloor)
            {
                MeshRenderer fr = floor.GetComponent<MeshRenderer>();
                if (fr != null) fr.enabled = false;
            }
        }

        GameObject p = GameObject.Find("Player");
        if (p != null) player = p.transform;
    }

    void BuildMesh()
    {
        mesh = new Mesh { name = "Ocean" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        int n = resolution + 1;
        baseVerts = new Vector3[n * n];
        Vector2[] uvs = new Vector2[n * n];
        int[] tris = new int[resolution * resolution * 6];

        for (int z = 0, i = 0; z < n; z++)
            for (int x = 0; x < n; x++, i++)
            {
                baseVerts[i] = new Vector3((x / (float)resolution - 0.5f) * size, 0f, (z / (float)resolution - 0.5f) * size);
                uvs[i] = new Vector2(x / (float)resolution, z / (float)resolution);
            }
        for (int z = 0, t = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int i = z * n + x;
                tris[t++] = i; tris[t++] = i + n; tris[t++] = i + 1;
                tris[t++] = i + 1; tris[t++] = i + n; tris[t++] = i + n + 1;
            }

        verts = (Vector3[])baseVerts.Clone();
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();

        GameObject water = new GameObject("Ocean Surface");
        water.transform.SetParent(transform, false);
        water.transform.position = new Vector3(transform.position.x, waterLevel, transform.position.z);
        water.AddComponent<MeshFilter>().mesh = mesh;
        MeshRenderer mr = water.AddComponent<MeshRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", waterColor); else mat.color = waterColor;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.5f);
        mr.material = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        if (mesh == null) return;
        float t = Time.time * waveSpeed;
        float k = 2f * Mathf.PI / Mathf.Max(0.5f, waveLength);
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = baseVerts[i];
            v.y = (Mathf.Sin(v.x * k + t) + Mathf.Sin(v.z * k * 0.8f + t * 1.3f) * 0.6f) * waveHeight;
            verts[i] = v;
        }
        mesh.vertices = verts;
        mesh.RecalculateNormals();
    }

    // Height of the water at a point (used to bob boats)
    public float WaterHeightAt(Vector3 worldPos)
    {
        float t = Time.time * waveSpeed;
        float k = 2f * Mathf.PI / Mathf.Max(0.5f, waveLength);
        Vector3 local = worldPos - new Vector3(transform.position.x, 0f, transform.position.z);
        return waterLevel + (Mathf.Sin(local.x * k + t) + Mathf.Sin(local.z * k * 0.8f + t * 1.3f) * 0.6f) * waveHeight;
    }

    void LateUpdate()
    {
        if (!keepPlayerOnDeck || !haveDeck || player == null) return;
        Vector3 p = player.position;
        float minX = deckBounds.min.x + edgeMargin, maxX = deckBounds.max.x - edgeMargin;
        float minZ = deckBounds.min.z + edgeMargin, maxZ = deckBounds.max.z - edgeMargin;
        Vector3 clamped = new Vector3(Mathf.Clamp(p.x, minX, maxX), p.y, Mathf.Clamp(p.z, minZ, maxZ));
        if (clamped != p)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = clamped;
            if (cc != null) cc.enabled = true;
        }
    }
}
