using UnityEngine;
public class MenuSystem : MonoBehaviour
{
    public void Jugar()
    {
        CampaignMenu.StartTutorial();
    }

    public void Salir()
    {
        Debug.Log("Salir del juego");
        Application.Quit();
    }
}
