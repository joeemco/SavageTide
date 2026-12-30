using UnityEditor; public static class Bye { public static string Go(){ EditorApplication.delayCall+=()=>EditorApplication.Exit(0); return "bye"; } }
