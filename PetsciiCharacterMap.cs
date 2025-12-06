namespace CaptureGame;

public static class PetsciiCharacterMap
{
    // Pet Me font specific characters (Private Use Area)
    public const char PetMeBlock = '\uE2D6';
    public const char PetMePlayer = '\uE257';
    public const char PetMeBeast = '\u002A';
    public const char PetMeBeastRvs = '\uE2AA';
    public const char PetMeWall = '\uE2A0';

    // Fallback Unicode characters if Pet Me not available
    public const char FallbackBlock = '▒';        // U+2592 MEDIUM SHADE
    public const char FallbackPlayer = '●';       // U+25CF BLACK CIRCLE  
    public const char FallbackBeast = '★';        // U+2605 BLACK STAR
    public const char FallbackBeastRvs = '☆';     // U+2606 (white star) or '★' with reverse colors
    public const char FallbackWall = '█';         // U+2588 FULL BLOCK
    public const char FallbackEmpty = ' ';        // Space

    // Color mapping for PETSCII mode
    private static readonly Dictionary<CellType, string> ColorResources = new Dictionary<CellType, string>
    {
        [CellType.Player] = "RetroGreen",
        [CellType.Beast] = "RetroGreen",
        [CellType.Wall] = "MediumGreen",
        [CellType.Block] = "RetroGreen",
        [CellType.Empty] = "RetroGreen"
    };

    // Character mapping
    private static readonly Dictionary<CellType, (char PetMeChar, char FallbackChar)> CharacterMap =
        new()
        {
            [CellType.Player] = (PetMePlayer, FallbackPlayer),
            [CellType.Beast] = (PetMeBeast, FallbackBeast),
            [CellType.Wall] = (PetMeWall, FallbackWall),
            [CellType.Block] = (PetMeBlock, FallbackBlock),
            [CellType.Empty] = (' ', ' ')
        };

    public static string GetCharacter(CellType type, bool usePetMeFont, bool reverse = false)
    {
        if (CharacterMap.TryGetValue(type, out var chars))
        {
            if (reverse && type == CellType.Beast)
            {
                // Return reverse beast character
                return usePetMeFont ? PetMeBeastRvs.ToString() : FallbackBeastRvs.ToString();
            }
            return usePetMeFont ? chars.PetMeChar.ToString() : chars.FallbackChar.ToString();
        }
        return " ";
    }

    

    public static string GetColorResourceName(CellType type)
    {
        return ColorResources.TryGetValue(type, out var color) ? color : "RetroGreen";
    }

    // Helper to check if Pet Me font is available
    public static bool IsPetMeFontAvailable()
    {
        try
        {
            // Try to create a TextBlock with Pet Me font
            var test = new System.Windows.Controls.TextBlock
            {
                FontFamily = new System.Windows.Media.FontFamily("Pet Me"),
                Text = "Test"
            };
            // If no exception, font is likely available
            return true;
        }
        catch
        {
            return false;
        }
    }
}
