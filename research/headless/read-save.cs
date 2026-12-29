// Reads the market out of a Software Inc. save and prints it as JSON.
// It uses the game's own deserializer, so it follows the installed game version. It only reads.
// Build: C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -out:read-save.exe read-save.cs   (.NET Framework 4; Mono fails)
// Run:   read-save.exe "<game>\Software Inc_Data\Managed" <file.sav> > market.json
using System; using System.IO; using System.IO.Compression; using System.Linq; using System.Text; using System.Reflection;
using System.Collections; using System.Collections.Generic; using System.Globalization;
public static class ReadSave {
  static string dir;
  const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
  public static int Main(string[] a) {
    dir = a[0];
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
    var o = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)); Go(a[1], o); o.Flush(); return 0;
  }
  static byte[] Body(string f) {                       // header, thumbnail, then the largest gzip stream is the game state
    var b = File.ReadAllBytes(f); byte[] best = new byte[0];
    for (int i = 0; i < b.Length - 3 && i < 2000000; i++) if (b[i] == 0x1f && b[i + 1] == 0x8b && b[i + 2] == 8) {
      try { using (var g = new GZipStream(new MemoryStream(b, i, b.Length - i), CompressionMode.Decompress)) using (var m = new MemoryStream()) { g.CopyTo(m); if (m.Length > best.Length) best = m.ToArray(); if (best.Length > b.Length) break; } } catch (InvalidDataException) { }
    }
    return best;
  }
  static object G(object o, string n) {
    for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F | BindingFlags.DeclaredOnly); if (f != null) return f.GetValue(o); }
    throw new Exception(o.GetType() + " has no field " + n);
  }
  static object Find(object o, string type, int d) {
    if (o == null || d > 4) return null; if (o.GetType().Name == type) return o;
    var di = o as IDictionary; if (di != null) { foreach (var v in di.Values) { var r = Find(v, type, d + 1); if (r != null) return r; } return null; }
    if (o.GetType().Name == "WriteDictionary") return Find(G(o, "Values"), type, d + 1);
    return null;
  }
  static string Q(object s) { if (s == null) return "null"; var b = new StringBuilder("\""); foreach (var c in s.ToString()) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append("\\u" + ((int)c).ToString("x4")); else b.Append(c); } return b.Append('"').ToString(); }
  static string N(object v) { var d = Convert.ToDouble(v); return double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("0.####", CultureInfo.InvariantCulture); }
  static string D(object t) { return ((int)G(t, "Year") + 1900 + ((int)G(t, "Month")) / 12.0).ToString("0.##", CultureInfo.InvariantCulture); }
  static void Go(string file, TextWriter o) {
    var asm = Assembly.LoadFrom(Path.Combine(dir, "Assembly-CSharp.dll"));
    var r = (IEnumerable)asm.GetType("GameReader").GetMethod("DeserializeDictionaries", F).Invoke(null, new object[] { Body(file), -1 });
    object sim = null; foreach (var w in r) if ((sim = Find(w, "MarketSimulation", 0)) != null) break;
    var types = (IDictionary)G(sim, "SoftwareTypes");
    var prods = new List<object>(); foreach (var f in new[] { "Products", "ArchivedProducts" }) prods.AddRange(((IDictionary)G(sim, f)).Values.Cast<object>());
    prods = prods.Distinct().ToList();
    o.Write("{\"file\":" + Q(Path.GetFileName(file)) + ",\"date\":" + D(G(sim, "LastCache")) + ",\"types\":{");
    o.Write(string.Join(",", types.Values.Cast<object>().Select(t => Q(G(t, "Name")) + ":[" + string.Join(",", ((IEnumerable)G(t, "Features")).Cast<object>().Select(x => x is DictionaryEntry ? ((DictionaryEntry)x).Value : x.GetType().Name.StartsWith("KeyValuePair") ? x.GetType().GetProperty("Value").GetValue(x, null) : x).Where(x => x.GetType().Name == "SpecFeature").Select(x => Q(G(x, "Name")))) + "]").ToArray()));
    o.Write("},\"companies\":[\n");
    o.Write(string.Join(",\n", ((IDictionary)G(sim, "AllCompanyDict")).Values.Cast<object>().Select(c => "{\"id\":" + G(c, "ID") + ",\"name\":" + Q(G(c, "Name")) + ",\"kind\":" + (c.GetType().Name == "SimulatedCompany" ? Q(G(c, "_type")) : "null") + ",\"player\":" + ((bool)G(c, "Player") ? "true" : "false") + ",\"bankrupt\":" + ((bool)G(c, "Bankrupt") ? "true" : "false") + ",\"founded\":" + D(G(c, "Founded")) + ",\"owner\":" + G(c, "_ownerCompany") + ",\"money\":" + N(G(c, "_money")) + "}").ToArray()));
    o.Write("],\"products\":[\n");
    bool first = true;
    foreach (var p in prods) {
      if (!first) o.Write(",\n"); first = false;
      var dev = G(p, "DevCompany"); var cat = G(p, "Category"); var tools = G(p, "_tools") as IDictionary; var q = G(p, "_quality") as double[];
      o.Write("{\"id\":" + G(p, "ID") + ",\"name\":" + Q(G(p, "Name")) + ",\"type\":" + Q(G(G(p, "Type"), "Name")) + ",\"cat\":" + Q(G(cat, "Name")) + ",\"release\":" + D(G(p, "Release")) + ",\"dev\":" + (dev == null ? "null" : G(dev, "ID").ToString()));
      o.Write(",\"price\":" + N(G(p, "Price")) + ",\"hardware\":" + N(G(p, "_hardwarePrice")) + ",\"oss\":[" + string.Join(",", ((IEnumerable)G(p, "_oss") ?? new object[0]).Cast<object>().Select(x => x.ToString()).ToArray()) + "]" + ",\"toolPaid\":" + N(tools == null ? 0.0 : tools.Values.Cast<object>().Sum(x => Convert.ToDouble(x))));
      o.Write(",\"inHouse\":" + ((bool)G(p, "InHouse") ? "true" : "false") + ",\"quality\":" + N(G(p, "RealQuality")) + ",\"users\":" + G(p, "Userbase") + ",\"units\":" + G(p, "UnitSum") + ",\"income\":" + N(G(p, "Sum")) + ",\"licence\":" + N(G(p, "LicenseCost")) + ",\"licenceIncome\":" + N(G(p, "LicenseSum")) + ",\"price\":" + N(G(p, "Price")));
      o.Write(",\"groups\":[" + string.Join(",", ((IEnumerable)G(p, "Features") ?? new object[0]).Cast<object>().Where(x => x != null && x.GetType().Name == "SpecFeature").Select(x => Q(G(x, "Name"))).ToArray()) + "]");
      o.Write(",\"tools\":[" + (tools == null ? "" : string.Join(",", tools.Keys.Cast<object>().Select(k => k.ToString()).ToArray())) + "]");
      o.Write(",\"tech\":{" + string.Join(",", ((IDictionary)G(p, "TechLevels")).Keys.Cast<object>().Select(k => { var v = ((IDictionary)G(p, "TechLevels"))[k]; return Q(k) + ":" + (v == null ? "null" : Year(v)); }).ToArray()) + "}}");
    }
    var stores = G(sim, "DistributionPlatforms");
    o.Write("],\"platforms\":[" + string.Join(",", ((IEnumerable)stores).Cast<object>().Select(x => { var s = G(x, "Software"); var t = G(s, "_tools") as IDictionary; return "{\"owner\":" + G(G(x, "Owner"), "ID") + ",\"software\":" + G(s, "ID") + ",\"founded\":" + D(G(x, "Founded")) + ",\"release\":" + D(G(s, "Release")) + ",\"users\":" + G(x, "ActualUsers") + ",\"cut\":" + N(G(x, "_cut")) + ",\"share\":" + N(G(x, "MarketShare")) + ",\"tools\":[" + (t == null ? "" : string.Join(",", t.Keys.Cast<object>().Select(k => k.ToString()).ToArray())) + "]}"; }).ToArray()));
    o.Write("],\"stores\":" + Q(Value(r, "Platforms")));
    o.Write(",\"costs\":" + Q(Value(r, "Costs")) + ",\"orders\":" + Q(Value(r, "Orders")) + ",\"community\":" + Q(Value(r, "Community")) + ",\"court\":" + Q(Value(r, "Court")) + ",\"business\":" + Q(Value(r, "Business")) + ",\"apps\":" + Q(Value(r, "Apps")) + ",\"ledger\":" + Q(Ledger(r)) + "}\n");
  }
  // A text the mod saved under this name
  static string Value(object o, string key, int d = 0) {
    if (o == null || d > 5 || o is string) return null;
    if (o.GetType().Name == "WriteDictionary") return Value(G(o, "Values"), key, d + 1);
    var di = o as IDictionary; if (di != null) { if (di.Contains(key)) { var t = di[key] as string; if (t != null && t.StartsWith("SC")) return t; } foreach (var v in di.Values) { var t = Value(v, key, d + 1); if (t != null) return t; } return null; }
    var l = o as object[]; if (l != null) foreach (var v in l) { var t = Value(v, key, d + 1); if (t != null) return t; }
    return null;
  }
  static string Ledger(IEnumerable r) { foreach (var w in r) { var s = Text(w, 0); if (s != null) return s; } return null; }
  static string Text(object o, int d) {
    var s = o as string; if (s != null) return s.StartsWith("SCLINKS1") ? s : null; if (o == null || d > 5) return null;
    var di = o as IDictionary; if (di != null) { foreach (var v in di.Values) { var t = Text(v, d + 1); if (t != null) return t; } return null; }
    return o.GetType().Name == "WriteDictionary" ? Text(G(o, "Values"), d + 1) : null;
  }
  static string Year(object t) { foreach (var n in new[] { "Year", "Level" }) { var f = t.GetType().GetField(n, F); if (f != null) return f.GetValue(t).ToString(); } return "null"; }
}
