using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    // ---------- Enemy spawning ----------
    // Each wave spawns one random enemy at every regular spawn point.

    public GameObject[] enemyPrefabs;

    public GameObject[] spawnPoints;

    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private GameObject bossSpawnPoint;
    [SerializeField] private GameObject lightningVfxPrefab;
    [SerializeField, Min(0.1f)] private float spawnHeightAboveFloor = 1f;

    public float spawnDelay = 60f; // seconds after an enemy dies before the next one spawns

    [SerializeField] private KeyCode destroyEnemyKey = KeyCode.K;
    [SerializeField] private KeyCode skipTimerKey = KeyCode.T;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Sword playerSword;
    [SerializeField, Min(0f)] private float damageIncreasePerKill = 1f;

    private readonly List<GameObject> activeEnemies = new List<GameObject>();
    private readonly List<string> activeEnemyNames = new List<string>();
    private GameObject activeBoss;
    private float timer;
    private int killCount;

    void Start()
    {
        if (playerMovement == null)
            playerMovement = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (playerSword == null && playerMovement != null)
            playerSword = playerMovement.GetComponentInChildren<Sword>(true);

        ValidateSpawnPointHeights();
        SpawnEnemy();
        SpawnBoss();
        timer = spawnDelay;
    }

    // Update is called once per frame
    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        // Testing shortcuts
        if (Input.GetKeyDown(destroyEnemyKey)) DestroyEnemy();
        if (Input.GetKeyDown(skipTimerKey)) SkipTimer();

        RemoveDestroyedEnemies();

        if (activeEnemies.Count == 0)
        {
            // Wait until the entire wave is cleared before starting the next one.
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                SpawnEnemy();
                timer = spawnDelay;
            }
        }
    }

    public void SpawnEnemy()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogWarning("GameManager: no enemy prefabs assigned.");
            SetStatusText("No regular enemy prefabs are assigned.");
            return;
        }
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("GameManager: no spawn points assigned.");
            SetStatusText("No regular enemy spawn points are assigned.");
            return;
        }

        List<GameObject> validPrefabs = new List<GameObject>();
        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab != null)
                validPrefabs.Add(prefab);
        }

        if (validPrefabs.Count == 0)
        {
            Debug.LogWarning("GameManager: no valid enemy prefabs are assigned.");
            SetStatusText("No valid regular enemy prefabs are assigned.");
            return;
        }

        int spawnedCount = 0;
        foreach (GameObject point in spawnPoints)
        {
            if (point == null)
            {
                Debug.LogWarning("GameManager: an empty slot is in the spawn point list.");
                continue;
            }

            GameObject prefab = validPrefabs[Random.Range(0, validPrefabs.Count)];
            GameObject spawnedEnemy = Instantiate(prefab, point.transform.position, point.transform.rotation);
            activeEnemies.Add(spawnedEnemy);
            activeEnemyNames.Add(spawnedEnemy.name);
            spawnedCount++;
            Debug.Log("Spawned " + prefab.name + " at " + point.name);
        }

        if (spawnedCount == 0)
        {
            Debug.LogWarning("GameManager: no valid spawn points are assigned.");
            SetStatusText("No enemies spawned: there are no valid spawn points.");
        }
        else
        {
            SetStatusText("Wave spawned: " + spawnedCount + " enemies.");
        }
    }

    public void SpawnBoss()
    {
        if (activeBoss != null)
        {
            Debug.Log("GameManager: a boss is already active.");
            return;
        }

        if (bossPrefab == null || bossSpawnPoint == null)
        {
            Debug.LogWarning("GameManager: assign both a boss prefab and boss spawn point.");
            return;
        }

        UnityEngine.Object spawnedBoss = UnityEngine.Object.Instantiate(
            (UnityEngine.Object)bossPrefab,
            bossSpawnPoint.transform.position,
            bossSpawnPoint.transform.rotation);
        activeBoss = spawnedBoss as GameObject;
        if (activeBoss == null && spawnedBoss is Component bossComponent)
            activeBoss = bossComponent.transform.root.gameObject;
        if (activeBoss == null)
        {
            Debug.LogError("GameManager: boss asset '" + bossPrefab.name + "' instantiated as " +
                           spawnedBoss.GetType().Name + ", not a GameObject.");
            Destroy(spawnedBoss);
            return;
        }

        activeEnemies.Add(activeBoss);
        activeEnemyNames.Add(activeBoss.name);
        BossController bossController = activeBoss.GetComponent<BossController>();
        if (bossController == null)
            bossController = activeBoss.AddComponent<BossController>();
        bossController.Initialize(playerMovement, lightningVfxPrefab);
        Debug.Log("Spawned boss " + bossPrefab.name + " at " + bossSpawnPoint.name);
        SetStatusText("Boss spawned: " + bossPrefab.name + ".");
    }

    private void ValidateSpawnPointHeights()
    {
        GameObject floor = GameObject.Find("Floor_Flat");
        if (floor == null)
        {
            Debug.LogWarning("GameManager: Floor_Flat was not found; spawn point heights were not adjusted.");
            return;
        }

        float minimumY = floor.transform.position.y + spawnHeightAboveFloor;
        foreach (GameObject point in spawnPoints)
            RaiseSpawnPointAboveFloor(point, minimumY);
        RaiseSpawnPointAboveFloor(bossSpawnPoint, minimumY);
    }

    private static void RaiseSpawnPointAboveFloor(GameObject point, float minimumY)
    {
        if (point == null || point.transform.position.y >= minimumY)
            return;

        Vector3 position = point.transform.position;
        position.y = minimumY;
        point.transform.position = position;
        Debug.LogWarning("Raised spawn point " + point.name + " above Floor_Flat to Y=" + minimumY + ".");
    }

    // TEST: hook this to a UI Button's OnClick, or press K
    public void DestroyEnemy()
    {
        RemoveDestroyedEnemies();
        if (activeEnemies.Count > 0)
        {
            GameObject enemy = activeEnemies[0];
            string enemyName = activeEnemyNames[0];
            Debug.Log("Defeated " + enemyName + " using the test destroy command.");
            if (enemy == activeBoss)
                activeBoss = null;
            Destroy(enemy);
            activeEnemies.RemoveAt(0);
            activeEnemyNames.RemoveAt(0);
            RewardPlayerForKill(enemyName);
        }
        else
        {
            Debug.Log("No enemy to destroy.");
        }
    }

    // TEST: hook this to a UI Button's OnClick, or press T
    public void SkipTimer()
    {
        RemoveDestroyedEnemies();
        if (activeEnemies.Count == 0)
        {
            Debug.Log("Next wave requested.");
            timer = 0f;
            SetStatusText("Next wave requested.");
        }
        else
        {
            Debug.Log("Enemies are still alive, so the next wave is not scheduled yet.");
        }
    }

    private void RemoveDestroyedEnemies()
    {
        for (int index = activeEnemies.Count - 1; index >= 0; index--)
        {
            GameObject enemy = activeEnemies[index];
            if (enemy != null)
                continue;

            string enemyName = activeEnemyNames[index];
            activeEnemies.RemoveAt(index);
            activeEnemyNames.RemoveAt(index);
            if (activeBoss == null)
                activeBoss = null;
            RewardPlayerForKill(enemyName);
        }
    }

    private void RewardPlayerForKill(string enemyName)
    {
        killCount++;

        if (playerMovement == null)
            playerMovement = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (playerSword == null && playerMovement != null)
            playerSword = playerMovement.GetComponentInChildren<Sword>(true);

        if (playerMovement != null)
            playerMovement.ChangeHealth(playerMovement.MaxHealth - playerMovement.Health);

        if (playerSword != null)
            playerSword.damage += damageIncreasePerKill;

        string damageMessage = playerSword != null
            ? " Sword damage is now " + playerSword.damage + "."
            : " Player sword was not found, so its damage was not upgraded.";
        string status = "Defeated " + enemyName + " (" + killCount + " total). Health restored to max." + damageMessage;

        Debug.Log(status);
        SetStatusText(status);
    }

    private void SetStatusText(string status)
    {
        if (timerText != null)
            timerText.text = status;
    }

    
}
