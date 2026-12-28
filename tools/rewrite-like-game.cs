// Puts code through the game's own rewriting step (it adds a try block to every method), so mistakes it causes show up without a launch.
// Used by check-code-mod.sh: rewrite-like-game.exe "<game>\Software Inc_Data\Managed" OUTDIR a.cs b.cs ...
// Without OUTDIR it prints the symbols that this version of the game defines, for example SWINCBETA1_8;SWINCBETA1;SWINCBETA
using System; using System.IO; using System.Reflection; using System.Text;
public static class Rewrite {
  const BindingFlags All = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  public static int Main(string[] a) {
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(a[0], new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
    var game = Assembly.LoadFrom(Path.Combine(a[0], "Assembly-CSharp.dll")); var t = game.GetType("ModController");
    // The same three as in InjectTryBlocks
    var symbols = Array.ConvertAll(new string[] { "AlmostExtremelySimpleVersionString", "ExtremelySimpleVersionString", "TypeVersionString" }, n => "SWINC" + ((string)game.GetType("Versioning").GetProperty(n, All).GetValue(null, null)).ToUpper());
    if (a.Length == 1) { Console.WriteLine(string.Join(";", symbols)); return 0; }
    string defines = "#define " + string.Join("\n#define ", symbols) + "\n";
    // InjectTryBlocks itself only runs inside the game. Since 2.0 a class of its own does the work.
    var injector = t.GetNestedType("TryBlockInjector", All);
    Func<string, object[], object> call = (n, x) => t.GetMethod(n, All).Invoke(null, x);
    for (int i = 2; i < a.Length; i++) {
      string text = defines + File.ReadAllText(a[i]), result;
      if (injector != null) { result = (string)injector.GetMethod("Run", All).Invoke(Activator.CreateInstance(injector, text, "Supply Chain Contracts"), null); }
      else {
        text = (string)call("StripComments", new object[] { text }); var o = new StringBuilder(); int at = 0, done = 0;
        while (at < text.Length) {
          var x = new object[] { text, at }; bool found = (bool)call("FindNextClassOrStruct", x); at = (int)x[1]; if (!found) continue;
          x = new object[] { text, at, '{' }; found = (bool)call("SkipTo", x); at = (int)x[1]; if (!found) continue;
          x = new object[] { text, at, done, o, "Supply Chain Contracts" }; call("HandleObjectParsing", x); at = (int)x[1]; done = (int)x[2];
        }
        result = o + text.Substring(done, at - done);
      }
      File.WriteAllText(Path.Combine(a[1], Path.GetFileName(a[i])), result);
    }
    return 0;
  }
}
