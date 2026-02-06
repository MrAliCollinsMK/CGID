using UnityEngine;
using System;
using System.Collections.Generic;

// --------------------------------------------------------------------------------------------------------
//
// Basic Centipede-style game implementation.
//
// --------------------------------------------------------------------------------------------------------

public class BaseGame : MonoSingleton<BaseGame>, IGame
{
    [Serializable]
    private class HighScoreData
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    [Serializable]
    private class ScoreEntry
    {
        public string name;
        public int score;
    }

    public GameObject resultsScreen;

    private const string HighScoreKey = "centipede.highscores";
    private const int MaxHighScores = 5;

    private readonly List<GameObject> centipedeSegments = new List<GameObject>();
    private readonly List<GameObject> mushrooms = new List<GameObject>();
    private readonly List<ScoreEntry> highScores = new List<ScoreEntry>();

    private GameObject player;

    private int score;
    private bool isGameOver;
    private float playerSpeed = 11f;
    private float bulletSpeed = 16f;
    private float centipedeSpeed = 3.5f;
    private float rowDrop = 1f;
    private float shootCooldown = 0.12f;
    private float nextShootTime;

    private float leftBound = -8.25f;
    private float rightBound = 8.25f;
    private float topBound = 6f;
    private float bottomBound = -5f;

    private int level = 1;
    private Vector3 centipedeDirection = Vector3.right;

    protected override void Awake()
    {
        base.Awake();
        LoadHighScores();
    }

    void Start()
    {
        SetupCamera();
        StartLevel();
    }

    void Update()
    {
        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }
            return;
        }

        HandlePlayerInput();
        MoveCentipede();

        if (centipedeSegments.Count == 0)
        {
            level += 1;
            centipedeSpeed += 0.9f;
            StartLevel();
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 300, 25), "Score: " + score);
        GUI.Label(new Rect(10, 30, 300, 25), "Level: " + level);
        GUI.Label(new Rect(10, 50, 300, 25), "High Score: " + (highScores.Count > 0 ? highScores[0].score : 0));

        if (isGameOver)
        {
            GUI.Label(new Rect(10, 85, 600, 25), "Game Over - Press R to restart");
            GUI.Label(new Rect(10, 110, 600, 25), "Top Scores:");

            for (int i = 0; i < highScores.Count; i++)
            {
                GUI.Label(new Rect(10, 130 + (22 * i), 600, 25), (i + 1) + ". " + highScores[i].name + " - " + highScores[i].score);
            }
        }
    }

    public void HandleHit(GameObject object1, GameObject object2)
    {
        if (isGameOver || object1 == null || object2 == null)
        {
            return;
        }

        CentipedeEntity first = object1.GetComponent<CentipedeEntity>();
        CentipedeEntity second = object2.GetComponent<CentipedeEntity>();

        if (first == null || second == null)
        {
            return;
        }

        ResolveCollision(object1, object2, first.entityType, second.entityType);
        ResolveCollision(object2, object1, second.entityType, first.entityType);
    }

    public void GameOver(int finalScore)
    {
        isGameOver = true;
        SaveHighScore("Player", finalScore);

        if (resultsScreen != null)
        {
            resultsScreen.SetActive(true);
        }
    }

    private void ResolveCollision(GameObject self, GameObject other, CentipedeEntityType selfType, CentipedeEntityType otherType)
    {
        if (selfType == CentipedeEntityType.Bullet && otherType == CentipedeEntityType.CentipedeSegment)
        {
            DestroySafe(self);
            RemoveCentipedeSegment(other);
            score += 10;
        }
        else if (selfType == CentipedeEntityType.Bullet && otherType == CentipedeEntityType.Mushroom)
        {
            DestroySafe(self);
            DestroySafe(other);
            mushrooms.Remove(other);
            score += 2;
        }
        else if (selfType == CentipedeEntityType.Player && otherType == CentipedeEntityType.CentipedeSegment)
        {
            GameOver(score);
        }
    }

    private void StartLevel()
    {
        CleanupDestroyedReferences();

        if (player == null)
        {
            player = CreateEntity("Player", CentipedeEntityType.Player, PrimitiveType.Cube, new Vector3(0f, bottomBound, 0f), new Vector3(1f, 0.65f, 1f), Color.cyan, true);
        }

        SpawnMushrooms(16 + (level * 2));
        SpawnCentipede(7 + Mathf.Min(level, 8));
    }

    private void SetupCamera()
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            return;
        }

        camera.transform.position = new Vector3(0f, 0f, -16f);
        camera.transform.rotation = Quaternion.identity;
        camera.orthographic = true;
        camera.orthographicSize = 6.7f;
    }

    private void HandlePlayerInput()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        Vector3 currentPos = player.transform.position;
        currentPos.x = Mathf.Clamp(currentPos.x + (moveX * playerSpeed * Time.deltaTime), leftBound, rightBound);
        player.transform.position = currentPos;

        if ((Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow)) && Time.time >= nextShootTime)
        {
            nextShootTime = Time.time + shootCooldown;
            SpawnBullet();
        }
    }

    private void SpawnBullet()
    {
        GameObject bullet = CreateEntity("Bullet", CentipedeEntityType.Bullet, PrimitiveType.Capsule, player.transform.position + new Vector3(0f, 0.8f, 0f), new Vector3(0.25f, 0.45f, 0.25f), Color.yellow, true);
        bullet.AddComponent<BulletMover>().Setup(bulletSpeed, topBound + 1.5f);
    }

    private void SpawnCentipede(int segmentCount)
    {
        centipedeSegments.Clear();

        for (int i = 0; i < segmentCount; i++)
        {
            float x = leftBound + i;
            float y = topBound;
            Color color = i == 0 ? Color.red : new Color(1f, 0.5f, 0.2f);
            GameObject segment = CreateEntity("CentipedeSegment_" + i, CentipedeEntityType.CentipedeSegment, PrimitiveType.Sphere, new Vector3(x, y, 0f), new Vector3(0.75f, 0.75f, 0.75f), color, true);
            centipedeSegments.Add(segment);
        }

        centipedeDirection = Vector3.right;
    }

    private void SpawnMushrooms(int count)
    {
        for (int i = 0; i < mushrooms.Count; i++)
        {
            DestroySafe(mushrooms[i]);
        }

        mushrooms.Clear();

        for (int i = 0; i < count; i++)
        {
            Vector3 position = new Vector3(UnityEngine.Random.Range(leftBound, rightBound), UnityEngine.Random.Range(bottomBound + 1.5f, topBound - 1f), 0f);
            GameObject mushroom = CreateEntity("Mushroom_" + i, CentipedeEntityType.Mushroom, PrimitiveType.Cylinder, position, new Vector3(0.75f, 0.4f, 0.75f), new Color(0.15f, 0.85f, 0.2f), true);
            mushrooms.Add(mushroom);
        }
    }

    private void MoveCentipede()
    {
        if (centipedeSegments.Count == 0)
        {
            return;
        }

        CleanupDestroyedReferences();

        bool shouldDrop = false;

        for (int i = 0; i < centipedeSegments.Count; i++)
        {
            GameObject segment = centipedeSegments[i];
            if (segment == null)
            {
                continue;
            }

            segment.transform.position += centipedeDirection * (centipedeSpeed * Time.deltaTime);

            if (segment.transform.position.x <= leftBound || segment.transform.position.x >= rightBound)
            {
                shouldDrop = true;
            }

            if (segment.transform.position.y <= bottomBound)
            {
                GameOver(score);
            }
        }

        if (shouldDrop)
        {
            centipedeDirection *= -1f;

            for (int i = 0; i < centipedeSegments.Count; i++)
            {
                GameObject segment = centipedeSegments[i];
                if (segment != null)
                {
                    segment.transform.position += Vector3.down * rowDrop;
                }
            }
        }
    }

    private GameObject CreateEntity(string objectName, CentipedeEntityType entityType, PrimitiveType primitiveType, Vector3 position, Vector3 localScale, Color color, bool isTrigger)
    {
        GameObject gameObject = GameObject.CreatePrimitive(primitiveType);
        gameObject.name = objectName;
        gameObject.transform.position = position;
        gameObject.transform.localScale = localScale;

        Renderer renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = color;
        }

        Collider collider = gameObject.GetComponent<Collider>();
        if (collider != null)
        {
            collider.isTrigger = isTrigger;
        }

        Rigidbody rigidbody = gameObject.GetComponent<Rigidbody>();
        if (rigidbody == null)
        {
            rigidbody = gameObject.AddComponent<Rigidbody>();
        }

        rigidbody.useGravity = false;
        rigidbody.isKinematic = true;

        gameObject.AddComponent<CollisionDetect>();

        CentipedeEntity entity = gameObject.AddComponent<CentipedeEntity>();
        entity.entityType = entityType;

        return gameObject;
    }

    private void RemoveCentipedeSegment(GameObject segment)
    {
        centipedeSegments.Remove(segment);
        DestroySafe(segment);
    }

    private void CleanupDestroyedReferences()
    {
        centipedeSegments.RemoveAll(segment => segment == null);
        mushrooms.RemoveAll(mushroom => mushroom == null);
    }

    private void RestartGame()
    {
        score = 0;
        level = 1;
        centipedeSpeed = 3.5f;
        isGameOver = false;

        CleanupDestroyedReferences();

        for (int i = 0; i < centipedeSegments.Count; i++)
        {
            DestroySafe(centipedeSegments[i]);
        }

        for (int i = 0; i < mushrooms.Count; i++)
        {
            DestroySafe(mushrooms[i]);
        }

        GameObject[] bullets = GameObject.FindGameObjectsWithTag("Untagged");
        for (int i = 0; i < bullets.Length; i++)
        {
            CentipedeEntity bulletEntity = bullets[i].GetComponent<CentipedeEntity>();
            if (bulletEntity != null && bulletEntity.entityType == CentipedeEntityType.Bullet)
            {
                DestroySafe(bullets[i]);
            }
        }

        centipedeSegments.Clear();
        mushrooms.Clear();

        if (resultsScreen != null)
        {
            resultsScreen.SetActive(false);
        }

        if (player != null)
        {
            player.transform.position = new Vector3(0f, bottomBound, 0f);
        }

        StartLevel();
    }

    private void SaveHighScore(string name, int value)
    {
        if (value <= 0)
        {
            return;
        }

        highScores.Add(new ScoreEntry { name = name, score = value });
        highScores.Sort((left, right) => right.score.CompareTo(left.score));

        if (highScores.Count > MaxHighScores)
        {
            highScores.RemoveRange(MaxHighScores, highScores.Count - MaxHighScores);
        }

        HighScoreData data = new HighScoreData();
        data.entries = highScores;
        PlayerPrefs.SetString(HighScoreKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    private void LoadHighScores()
    {
        highScores.Clear();

        string raw = PlayerPrefs.GetString(HighScoreKey, string.Empty);
        if (string.IsNullOrEmpty(raw))
        {
            return;
        }

        HighScoreData data = JsonUtility.FromJson<HighScoreData>(raw);
        if (data != null && data.entries != null)
        {
            highScores.AddRange(data.entries);
            highScores.Sort((left, right) => right.score.CompareTo(left.score));
        }
    }

    private void DestroySafe(GameObject target)
    {
        if (target != null)
        {
            Destroy(target);
        }
    }
}

public class BulletMover : MonoBehaviour
{
    private float speed;
    private float maxY;

    public void Setup(float bulletSpeed, float maxHeight)
    {
        speed = bulletSpeed;
        maxY = maxHeight;
    }

    void Update()
    {
        transform.position += Vector3.up * (speed * Time.deltaTime);

        if (transform.position.y > maxY)
        {
            Destroy(gameObject);
        }
    }
}
