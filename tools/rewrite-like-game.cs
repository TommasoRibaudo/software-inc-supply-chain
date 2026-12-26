// Puts code through the game's own rewriting step (it adds a try block to every method), so mistakes it causes show up without a launch.
// Used by check-code-mod.sh: rewrite-like-game.exe "<game>\Software Inc_Data\Managed" OUTDIR a.cs b.cs ...
using System; using System.IO; using System.Reflection; using System.Text;
public static class Rewrite {
  public static int Main(string[] a) {
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(a[0], new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
    var t = Assembly.LoadFrom(Path.Combine(a[0], "Assembly-CSharp.dll")).GetType("ModController");
    Func<string, object[], object> call = (n, x) => t.GetMethod(n, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, x);
    for (int i = 2; i < a.Length; i++) {                   // the same steps as InjectTryBlocks, which itself only runs inside the game
      var text = (string)call("StripComments", new object[] { File.ReadAllText(a[i]) }); var o = new StringBuilder(); int at = 0, done = 0;
      while (at < text.Length) {
        var x = new object[] { text, at }; bool found = (bool)call("FindNextClassOrStruct", x); at = (int)x[1]; if (!found) continue;
        x = new object[] { text, at, '{' }; found = (bool)call("SkipTo", x); at = (int)x[1]; if (!found) continue;
        x = new object[] { text, at, done, o, "Supply Chain Contracts" }; call("HandleObjectParsing", x); at = (int)x[1]; done = (int)x[2];
      }
      File.WriteAllText(Path.Combine(a[1], Path.GetFileName(a[i])), o + text.Substring(done, at - done));
    }
    return 0;
  }
}
