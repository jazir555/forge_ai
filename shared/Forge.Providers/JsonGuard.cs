using System;

namespace Forge.Providers
{
    public static class JsonGuard
    {
        public static bool IsTooDeep(string s, int maxDepth = 64)
        {
            if (string.IsNullOrEmpty(s)) return false;
            if (maxDepth <= 0) maxDepth = 64;
            int depth = 0;
            bool inStr = false;
            bool esc = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (inStr)
                {
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                    continue;
                }
                if (c == '"') { inStr = true; continue; }
                if (c == '{' || c == '[') { if (++depth > maxDepth) return true; }
                else if (c == '}' || c == ']') { if (depth > 0) depth--; }
            }
            return false;
        }
    }
}
