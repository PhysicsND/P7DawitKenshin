using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class UI : MonoBehaviour, IPointerClickHandler //This script is attached to a Tmp Text object that is a child of the UI Canvas. It handles showing the restart screen and respawning the player when clicked.
{
    [SerializeField] private GameObject uiObject;
    [SerializeField] private GameObject HealthBar;
    public GameObject InGameUI;
    public GameObject player;

    [Header("Restart Settings")]
    [SerializeField] private string restartText = "Restart";
    // Drag an empty GameObject here to mark where the player respawns
    [SerializeField] private Transform respawnPoint;

    private TMP_Text text;
    private bool isRestartMode = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (uiObject == null)
            uiObject = GameObject.Find("UI");

        // Text on the same object this script is attached to (or a child of it)
        text = GetComponentInChildren<TMP_Text>();

        HealthBar.SetActive(false);
        InGameUI.SetActive(false);
        player.GetComponent<PlayerMovement>().enabled = false;
    }

    // Called by HealthScript when the player dies.
    // (Update can't detect the death: when uiObject is hidden, this script stops updating.)
    public void ShowRestart()
    {
        if (isRestartMode) return;
        isRestartMode = true;

        if (text == null)
            text = GetComponentInChildren<TMP_Text>(true);

        if (uiObject != null)
            uiObject.SetActive(true);

        HealthBar.SetActive(false);
        InGameUI.SetActive(false);

        if (text != null)
            text.text = restartText;
    }

    private void RespawnPlayer()
    {
        isRestartMode = false;

        player.GetComponent<PlayerMovement>().Respawn(respawnPoint);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("UI Clicked");

        if (isRestartMode)
        {
            RespawnPlayer();
        }

        if (uiObject != null)
        {
            uiObject.SetActive(false);
            HealthBar.SetActive(true);
            InGameUI.SetActive(true);
        }
        // Movement is only allowed while both the in-game UI and the health bar are visible
        bool gameplayUIVisible = InGameUI.activeSelf && HealthBar.activeSelf;
        player.GetComponent<PlayerMovement>().enabled = gameplayUIVisible;
    }
}
