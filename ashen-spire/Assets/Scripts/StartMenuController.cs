using UnityEngine;
using UnityEngine.SceneManagement;

public class StartMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "MainWorld";
    [SerializeField] private GameObject howToPlayPanel;

    public void StartGame()
    {
        if (!string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    public void ToggleHowToPlay()
    {
        if (howToPlayPanel == null)
        {
            return;
        }

        howToPlayPanel.SetActive(!howToPlayPanel.activeSelf);
    }

    public void CloseHowToPlay()
    {
        if (howToPlayPanel == null)
        {
            return;
        }

        howToPlayPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
