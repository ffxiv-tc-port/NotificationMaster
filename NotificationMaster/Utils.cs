using System.Reflection;

namespace NotificationMaster;
public static unsafe class Utils
{
    public static bool IsApplicationActivated => P.ThreadUpdActivated.IsApplicationActivated;
    public static Type GetTypeFromRuntimeAssembly(string assemblyName, string type)
    {
        try
        {
            var fType = Assembly.Load(assemblyName);
            var t = fType.GetType(type);
            return t;
        }
        catch(Exception e)
        {
            e.Log();
        }
        return null;
    }

    /// <summary>開關一個通知模組：開＝沒有才建，關＝有才拆；重複開關只記一行 log。</summary>
    internal static void SetupModule<T>(ref T module, bool enable, Func<T> create, string name) where T : class, IDisposable
    {
        if(enable == (module != null))
        {
            PluginLog.Information($"{name} module already {(enable ? "enabled" : "disabled")}");
            return;
        }
        if(enable)
        {
            module = create();
            PluginLog.Information($"Enabling {name} module");
        }
        else
        {
            module.Dispose();
            module = null;
            PluginLog.Information($"Disabling {name} module");
        }
    }
}
