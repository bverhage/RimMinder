// Checks that RimMinder's Harmony targets still look the way the postfixes expect.
// The compiler only checks the method names (nameof); Harmony binds postfix arguments by parameter
// name and needs a bool return for __result, and a mismatch only shows up when the game loads.
//
//   dotnet run tools/check-patch-targets.cs [path/to/Assembly-CSharp.dll]
//
// Reads metadata only (System.Reflection.Metadata); never loads or runs game code.
// Exit code 0 = all targets match, 1 = mismatch, 2 = DLL not found.
using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

string dll = args.Length > 0
    ? args[0]
    : Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? "",
        "Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Contents/MacOS/Assembly-CSharp.dll");
if (!File.Exists(dll))
{
    Console.Error.WriteLine($"Not found: {dll}");
    return 2;
}

// type, method, expected return type, expected parameters ("Type name"), as the postfixes in Source/RimMinder use them.
var expected = new (string Type, string Method, string Returns, string[] Params)[]
{
    ("RimWorld.PlaySettings", "DoPlaySettingsGlobalControls", "System.Void", new[] { "Verse.WidgetRow row", "System.Boolean worldView" }),
    ("RimWorld.IncidentWorker", "TryExecute", "System.Boolean", new[] { "RimWorld.IncidentParms parms" }),
};

using var stream = File.OpenRead(dll);
using var pe = new PEReader(stream);
MetadataReader md = pe.GetMetadataReader();
var provider = new NameProvider();
int failures = 0;

foreach (var e in expected)
{
    var found = new List<string>();
    foreach (TypeDefinitionHandle th in md.TypeDefinitions)
    {
        TypeDefinition type = md.GetTypeDefinition(th);
        if (md.GetString(type.Namespace) + "." + md.GetString(type.Name) != e.Type)
            continue;
        foreach (MethodDefinitionHandle mh in type.GetMethods())
        {
            MethodDefinition m = md.GetMethodDefinition(mh);
            if (md.GetString(m.Name) != e.Method)
                continue;
            MethodSignature<string> sig = m.DecodeSignature(provider, null);
            var names = new string[sig.ParameterTypes.Length];
            foreach (ParameterHandle ph in m.GetParameters())
            {
                Parameter p = md.GetParameter(ph);
                if (p.SequenceNumber > 0 && p.SequenceNumber <= names.Length)
                    names[p.SequenceNumber - 1] = md.GetString(p.Name);
            }
            string[] actual = sig.ParameterTypes.Select((t, i) => t + " " + names[i]).ToArray();
            found.Add($"{sig.ReturnType} {e.Method}({string.Join(", ", actual)})");
        }
    }

    string want = $"{e.Returns} {e.Method}({string.Join(", ", e.Params)})";
    // Harmony patches the single overload nameof points at; more than one would make the attribute ambiguous.
    bool ok = found.Count == 1 && found[0] == want;
    if (!ok)
        failures++;
    Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {e.Type}");
    Console.WriteLine($"     expected: {want}");
    foreach (string f in found.DefaultIfEmpty("(method not found)"))
        Console.WriteLine($"     found:    {f}");
}

Console.WriteLine(failures == 0 ? "All Harmony targets match." : $"{failures} target(s) changed: update the postfix in Source/RimMinder.");
return failures == 0 ? 0 : 1;

/// <summary>Turns signature types into "Namespace.Name" strings.</summary>
sealed class NameProvider : ISignatureTypeProvider<string, object?>
{
    public string GetPrimitiveType(PrimitiveTypeCode code) => "System." + code switch
    {
        PrimitiveTypeCode.Boolean => "Boolean",
        PrimitiveTypeCode.Int32 => "Int32",
        PrimitiveTypeCode.Single => "Single",
        PrimitiveTypeCode.String => "String",
        PrimitiveTypeCode.Void => "Void",
        PrimitiveTypeCode.Object => "Object",
        _ => code.ToString(),
    };
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte kind)
    {
        TypeDefinition t = r.GetTypeDefinition(h);
        return r.GetString(t.Namespace) + "." + r.GetString(t.Name);
    }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte kind)
    {
        TypeReference t = r.GetTypeReference(h);
        return r.GetString(t.Namespace) + "." + r.GetString(t.Name);
    }
    public string GetTypeFromSpecification(MetadataReader r, object? ctx, TypeSpecificationHandle h, byte kind) => "?spec";
    public string GetSZArrayType(string element) => element + "[]";
    public string GetArrayType(string element, ArrayShape shape) => element + "[,]";
    public string GetByReferenceType(string element) => element + "&";
    public string GetPointerType(string element) => element + "*";
    public string GetGenericInstantiation(string generic, ImmutableArray<string> args) => generic + "<" + string.Join(",", args) + ">";
    public string GetGenericMethodParameter(object? ctx, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? ctx, int index) => "!" + index;
    public string GetFunctionPointerType(MethodSignature<string> sig) => "fnptr";
    public string GetModifiedType(string modifier, string unmodified, bool isRequired) => unmodified;
    public string GetPinnedType(string element) => element;
}
