using Godot;

namespace Njord
{
    internal static class Debug
    {
        [System.Diagnostics.Conditional("DEBUG")]
        internal static void Assert(bool cond, string msg)
        {
            if (cond) return;

            GD.PrintErr(msg);
            throw new ApplicationException($"Assert Failed: {msg}");
        }
    }
}
