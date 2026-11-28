using UnityEngine;
using UnityEngine.SceneManagement;

public static class CampaignMenu
{
    private const string MainMenuScene = "Menu";
    private const string TutorialScene = "Tutorial";

    public static void StartTutorial() => SceneManager.LoadScene(TutorialScene);

    public static bool CanReturnToMenu => Application.CanStreamedLevelBeLoaded(MainMenuScene);

    public static void ReturnToMenu()
    {
        if (CanReturnToMenu)
            SceneManager.LoadScene(MainMenuScene);
    }
}
