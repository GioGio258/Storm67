using System;
using System.Collections.Generic;

// One per face and size. Only the string is reusable across frames: a dynamic
// font atlas can be rebuilt at any time, so glyph metrics are refreshed on Build.
internal sealed class FrameGlyphs67
{
    readonly Dictionary<char, int> slots = new Dictionary<char, int>(128);
    char[] chars = new char[128];
    string request = "";

    internal int Count => slots.Count;
    internal void Clear() => slots.Clear();
    internal int Index(char c) => slots[c];
    internal char Character(int i) => chars[i];

    internal void Add(string text)
    {
        foreach (char c in text)
        {
            if (slots.ContainsKey(c)) continue;
            int i = slots.Count;
            if (i == chars.Length) Array.Resize(ref chars, chars.Length * 2);
            chars[i] = c;
            slots.Add(c, i);
        }
    }

    internal string Request()
    {
        if (request.Length == Count)
        {
            int i = 0;
            while (i < Count && request[i] == chars[i]) i++;
            if (i == Count) return request;
        }
        return request = new string(chars, 0, Count);
    }
}
