using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run-and-observe capture: Game.exe --scene Shop --screenshot C:/abs/shop.png --after 60
// Without --screenshot, --scene only opens that scene (Game.exe --scene KitchenTest) and the game keeps running.
public class ScreenshotOnArg : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Arg("--screenshot") == null && Arg("--scene") == null) return;
        var go = new GameObject(nameof(ScreenshotOnArg));
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenshotOnArg>();
    }

    static string Arg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    IEnumerator Start()
    {
        var scene = Arg("--scene");
        if (!string.IsNullOrEmpty(scene)) yield return SceneManager.LoadSceneAsync(scene);
        if (Arg("--screenshot") == null) yield break;
        if (Arg("--ui") != null)   // open a screen for the photograph: --ui how|settings|pause|confirm|win|fail
        {
            for (int i = 0; i < 20; i++) yield return null;
            foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                b.SendMessage("DebugShow", Arg("--ui"), SendMessageOptions.DontRequireReceiver);
        }
        int after = int.TryParse(Arg("--after"), out var n) ? n : 60;
        for (int i = 0; i < after; i++) yield return null;
        if (Arg("--hideui") != null)   // clean look at the world: hide every canvas (join screen, HUD)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) c.enabled = false;
            foreach (var d in FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
        }
        if (Arg("--camrel") != null)   // --camrel dx,dy,dz --lookrel dx,dy,dz: park the driver camera relative to the truck (x right, z forward)
        {
            ChaseCamera chase = FindFirstObjectByType<ChaseCamera>();
            GameObject truck = GameObject.Find("GameTruck");
            if (chase != null && truck != null)
            {
                chase.enabled = false;
                Vector3 c = Vec(Arg("--camrel")), l = Vec(Arg("--lookrel") ?? "0,1,40");
                chase.transform.position = truck.transform.TransformPoint(c);
                chase.transform.LookAt(truck.transform.TransformPoint(l));
            }
        }
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Arg("--screenshot"));
        for (int i = 0; i < 3; i++) yield return null;   // the file is written after the frame
        Application.Quit();
    }

    private static Vector3 Vec(string text)
    {
        string[] p = text.Split(',');
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return new Vector3(float.Parse(p[0], inv), float.Parse(p[1], inv), float.Parse(p[2], inv));
    }
}
