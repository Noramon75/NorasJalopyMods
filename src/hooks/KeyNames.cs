namespace JalopyMod
{
    // Key names the game's key binding page knows, with the 1-based index of the key's picture
    // in the menu's keyboardInputUI sprite array. Taken from mainMenu.UpdateKeyboardInputChange
    // of game version 1.0 (103 keys).
    public static class KeyNames
    {
        public static readonly string[] Names = new string[] {
            "backspace", "delete", "tab", "clear", "return", "pause", "escape", "space",
            "up", "down", "right", "left", "insert", "home", "end", "page up",
            "page down", "f1", "f2", "f3", "f4", "f5", "f6", "f7",
            "f8", "f9", "f10", "f11", "f12", "0", "1", "2",
            "3", "4", "5", "6", "7", "8", "9", "!",
            "\"", "#", "$", "&", "(", ")", "*", "+",
            ",", "-", ".", "/", ":", ";", "<", "=",
            ">", "?", "@", "[", "\\\\", "]", "^", "_",
            "`", "a", "b", "c", "d", "e", "f", "g",
            "h", "i", "j", "k", "l", "m", "n", "o",
            "p", "q", "r", "s", "t", "u", "v", "w",
            "x", "y", "z", "numlock", "caps lock", "scroll lock", "right shift", "left shift",
            "right ctrl", "left ctrl", "right alt", "left alt", "mouse 0", "mouse 1", "mouse 2"
        };

        // Sprite indices as text: a static int[] initializer would make the C# compiler emit a
        // helper type with a random name, which the merge into the game DLL cannot copy.
        const string SpriteList = "1 3 5 7 9 11 13 15 17 19 21 23 25 27 29 31 33 35 37 39 41 43 45 47 49 51 53 55 57 59 61 63 65 67 69 71 73 75 77 79 81 83 85 87 91 93 95 97 99 101 103 105 107 109 111 113 115 117 119 121 123 125 127 129 131 133 135 137 139 141 143 145 147 149 151 153 155 157 159 161 163 165 167 169 171 173 175 177 179 181 183 185 187 189 191 193 195 197 199 201 203 205 207";
        static int[] sprites;

        // 1-based sprite index, 0 for an unknown or empty key.
        public static int SpriteIndex(string key)
        {
            if (sprites == null)
            {
                string[] parts = SpriteList.Split(' ');
                sprites = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++) { sprites[i] = int.Parse(parts[i]); }
            }
            for (int i = 0; i < Names.Length; i++) { if (Names[i] == key) { return sprites[i]; } }
            return 0;
        }

        public static bool IsKnown(string key) { return SpriteIndex(key) > 0; }
    }
}
