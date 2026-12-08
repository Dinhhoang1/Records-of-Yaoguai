using System.Threading.Tasks;
using UnityEngine.SceneManagement;

public static class CaptureThreeScreens
{
    public static Task<string> GoSum() => GoTo("sumscreen");
    public static Task<string> GoBag() => GoTo("bagscreen");

    public static async Task<string> GoTo(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
        float w = 0f;
        while (SceneManager.GetActiveScene().name != sceneName && w < 3f)
        {
            await Task.Delay(50);
            w += 0.05f;
        }
        await Task.Delay(250);
        return SceneManager.GetActiveScene().name;
    }
}
