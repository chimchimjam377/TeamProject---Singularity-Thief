using GameFramework.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ESCManager : MonoBehaviour
{

    public static ESCManager Instance { get; private set; }

    [Header("ESC Menu")]
    [SerializeField] private GameObject menuPanel;

    [Header("Scene Names")]
    [SerializeField] private string hubSceneName = "Hub";
    [SerializeField] private string titleSceneName = "Title";

    private bool isOpen;

    private void Awake()
    {

        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        if (menuPanel != null)
            menuPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isOpen)
                CloseMenu();
            else
                OpenMenu();
        }
    }

    public void OpenMenu()
    {
        isOpen = true;

        if (menuPanel != null)
            menuPanel.SetActive(true);

        Time.timeScale = 0f;
    }

    public void CloseMenu()
    {
        isOpen = false;

        if (menuPanel != null)
            menuPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void ReturnToHub()
    {
        Time.timeScale = 1f;

        if (RunManager.Instance != null)
        {
            RunManager.Instance.ReturnToHub();
        }
        else
        {
            SceneManager.LoadScene(hubSceneName);
        }
    }

    public void ReturnToTitle()
    {
        Time.timeScale = 1f;

        if (RunManager.Instance != null)
        {
            RunManager.Instance.ReturnToTitle();
        }
        else
        {
            SceneManager.LoadScene(titleSceneName);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}