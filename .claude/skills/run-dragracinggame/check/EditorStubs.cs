// Minimal stand-ins for the UnityEditor APIs that Assets/Editor uses; no editor DLL is on NuGet.
namespace UnityEditor {
  public class MenuItem : System.Attribute { public MenuItem(string p) {} }
}
namespace UnityEditor.Events {
  public static class UnityEventTools {
    public static void AddPersistentListener(UnityEngine.Events.UnityEvent e, UnityEngine.Events.UnityAction a) {}
    public static void AddVoidPersistentListener(UnityEngine.Events.UnityEventBase e, UnityEngine.Events.UnityAction a) {}
  }
}
namespace UnityEditor.SceneManagement {
  public static class EditorSceneManager {
    public static UnityEngine.SceneManagement.Scene GetActiveScene() => default;
    public static bool MarkSceneDirty(UnityEngine.SceneManagement.Scene s) => true;
    public static bool SaveScene(UnityEngine.SceneManagement.Scene s) => true;
  }
}
